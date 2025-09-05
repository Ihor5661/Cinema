using System.Net;
using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Moq;
using WebApplication1.Configuration;
using WebApplication1.Services;
using WebApplication1.Tests.Helpers;

namespace WebApplication1.Tests.Services
{
    public class CinemaServiceTests
    {
        private const string SampleJsonWithTrailingComma = """
        [
          {
            "auditorium": "Main-Hall",
            "filmTitle":  "Space Odyssey",
            "startTime":  "1753804800",
            "seatRows": { "A": "1100", "B": "01", }
          }
        ]
        """;

        [Fact]
        public async Task GetSeatPlan_MapsAndReturnsData()
        {
            var handler = new FakeHttpMessageHandler();
            handler.Enqueue(() => FakeHttpMessageHandler.OkJson(SampleJsonWithTrailingComma));

            var client = new HttpClient(handler);
            var factory = new Mock<IHttpClientFactory>();
            factory.Setup(f => f.CreateClient("SeatFeed")).Returns(client);

            var opts = Options.Create(new UpstreamFeedOptions
            {
                Url = "http://fake",
                TimeoutSeconds = 2,
                CacheTtlSeconds = 5
            });

            var cache = new MemoryCache(new MemoryCacheOptions());
            var svc = new CinemaService(factory.Object, opts, cache);

            var resp = await svc.GetSeatPlan();

            resp.Auditorium.Should().Be("Main-Hall");
            resp.Seats.Should().NotBeEmpty();
            resp.Seats.Any(s => s.Row == "A" && s.Seat == 1 && s.Status == "booked").Should().BeTrue();
        }

        [Fact]
        public async Task GetSeatPlan_UsesStaleCacheWhenUpstreamFails()
        {
            // first OK then fail -> must serve cached copy
            var handler = new FakeHttpMessageHandler();
            handler.Enqueue(() => FakeHttpMessageHandler.OkJson(SampleJsonWithTrailingComma));
            handler.Enqueue(() => FakeHttpMessageHandler.Fail(HttpStatusCode.ServiceUnavailable));

            var client = new HttpClient(handler);
            var factory = new Mock<IHttpClientFactory>();
            factory.Setup(f => f.CreateClient("SeatFeed")).Returns(client);

            var opts = Options.Create(new UpstreamFeedOptions { Url = "http://fake", CacheTtlSeconds = 5 });
            var cache = new MemoryCache(new MemoryCacheOptions());
            var svc = new CinemaService(factory.Object, opts, cache);

            var first = await svc.GetSeatPlan();   // seed cache
            var second = await svc.GetSeatPlan();  // fallback to stale

            second.Seats.Count.Should().Be(first.Seats.Count);
        }

        [Fact]
        public async Task SeatAvailability_ReturnsCorrectBoolean()
        {
            var handler = new FakeHttpMessageHandler();
            handler.Enqueue(() => FakeHttpMessageHandler.OkJson("""
            [
              { "auditorium": "H", "filmTitle": "T", "startTime": "1753804800", "seatRows": { "B": "10" } }
            ]
            """));

            var client = new HttpClient(handler);
            var factory = new Mock<IHttpClientFactory>();
            factory.Setup(f => f.CreateClient("SeatFeed")).Returns(client);

            var opts = Options.Create(new UpstreamFeedOptions { Url = "http://fake" });
            var cache = new MemoryCache(new MemoryCacheOptions());
            var svc = new CinemaService(factory.Object, opts, cache);

            var b1 = await svc.SeatAvailability("B", 1); // '1' booked
            var b2 = await svc.SeatAvailability("B", 2); // '0' available

            b1.Available.Should().BeFalse();
            b2.Available.Should().BeTrue();
        }
    }
}
