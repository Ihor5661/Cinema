using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using WebApplication1.Configuration;
using WebApplication1.Services.Contracts.Responses;
using WebApplication1.Services.Domain;
using WebApplication1.Services.Mappers;
using WebApplication1.Services.UpstreamDtos;

namespace WebApplication1.Services
{
    public class CinemaService : ICinemaService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly UpstreamFeedOptions _options;
        private readonly IMemoryCache _cache;

        private const string CacheKey = "seatplan_domain";

        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            PropertyNameCaseInsensitive = true,
            AllowTrailingCommas = true,
            ReadCommentHandling = JsonCommentHandling.Skip
        };

        public CinemaService(
            IHttpClientFactory httpClientFactory,
            IOptions<UpstreamFeedOptions> options,
            IMemoryCache cache)
        {
            _httpClientFactory = httpClientFactory;
            _options = options.Value;
            _cache = cache;
        }

        public async Task<SeatPlanResponse> GetSeatPlan(CancellationToken ct = default)
        {
            var plan = await GetSeatPlanDomainAsync(ct);
            return plan.ToResponse();
        }

        public async Task<SeatAvailabilityResponse> SeatAvailability(string row, int seatNumber, CancellationToken ct = default)
        {
            var plan = await GetSeatPlanDomainAsync(ct);

            var seat = plan.Seats.FirstOrDefault(s =>
                string.Equals(s.Row, row, StringComparison.OrdinalIgnoreCase) &&
                s.Number == seatNumber);

            if (seat is null)
                throw new KeyNotFoundException($"Seat {row}{seatNumber} not found.");

            return seat.Status.ToAvailabilityResponse();
        }

        // short-lived cache + stale fallback
        private async Task<SeatPlan> GetSeatPlanDomainAsync(CancellationToken ct)
        {
            if (_cache.TryGetValue(CacheKey, out SeatPlan cached) && cached is not null)
                return cached;

            try
            {
                var dto = await FetchShowAsync(ct);
                var plan = dto.ToDomain();

                _cache.Set(CacheKey, plan, new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(
                        _options.CacheTtlSeconds > 0 ? _options.CacheTtlSeconds : 5)
                });

                return plan;
            }
            catch
            {
                if (_cache.TryGetValue(CacheKey, out SeatPlan stale) && stale is not null)
                    return stale;

                throw;
            }
        }

        private async Task<ShowDto> FetchShowAsync(CancellationToken ct)
        {
            var client = _httpClientFactory.CreateClient("SeatFeed");

            using var req = new HttpRequestMessage(HttpMethod.Get, _options.Url);
            using var resp = await client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);

            if (resp.StatusCode == HttpStatusCode.NotFound)
                throw new HttpRequestException("Upstream returned 404.");

            resp.EnsureSuccessStatusCode();

            await using var stream = await resp.Content.ReadAsStreamAsync(ct);
            var items = await JsonSerializer.DeserializeAsync<List<ShowDto>>(stream, JsonOpts, ct)
                        ?? throw new InvalidOperationException("Upstream payload is null.");

            if (items.Count == 0)
                throw new InvalidOperationException("Upstream payload is empty.");

            return items[0];
        }
    }
}
