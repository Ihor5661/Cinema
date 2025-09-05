using System.Net;

namespace WebApplication1.Services.Resilience
{
    /// <summary>
    /// Simple retry with exponential backoff + jitter for transient failures.
    /// </summary>
    public sealed class RetryHandler : DelegatingHandler
    {
        private readonly ILogger<RetryHandler> _logger;
        private readonly int _maxRetries;
        private readonly int _baseDelayMs;

        public RetryHandler(ILogger<RetryHandler> logger, int maxRetries = 3, int baseDelayMs = 200)
        {
            _logger = logger;
            _maxRetries = Math.Max(1, maxRetries);
            _baseDelayMs = Math.Max(50, baseDelayMs);
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            int attempt = 0;
            Exception? lastEx = null;

            while (attempt < _maxRetries)
            {
                attempt++;
                try
                {
                    var response = await base.SendAsync(request, ct);

                    if (IsTransient(response))
                    {
                        if (attempt == _maxRetries)
                            throw new HttpRequestException($"Transient upstream failure after {_maxRetries} retries. Status: {(int)response.StatusCode}");

                        await Delay(attempt, ct);
                        continue;
                    }

                    return response; // non-transient
                }
                catch (HttpRequestException ex) when (attempt < _maxRetries)
                {
                    lastEx = ex;
                    await Delay(attempt, ct);
                }
                catch (TaskCanceledException ex) when (!ct.IsCancellationRequested && attempt < _maxRetries)
                {
                    lastEx = ex; // timeout
                    await Delay(attempt, ct);
                }
            }

            _logger.LogWarning(lastEx, "RetryHandler exhausted retries ({Retries})", _maxRetries);
            throw lastEx ?? new HttpRequestException("Transient failure after retries.");
        }

        private static bool IsTransient(HttpResponseMessage r)
            => (int)r.StatusCode >= 500 || r.StatusCode is HttpStatusCode.RequestTimeout or (HttpStatusCode)429;

        private async Task Delay(int attempt, CancellationToken ct)
        {
            var jitter = Random.Shared.Next(0, 100);
            var delay = _baseDelayMs * Math.Pow(2, attempt - 1) + jitter;
            _logger.LogDebug("Retry {Attempt} after {Delay}ms", attempt, (int)delay);
            await Task.Delay((int)delay, ct);
        }
    }
}
