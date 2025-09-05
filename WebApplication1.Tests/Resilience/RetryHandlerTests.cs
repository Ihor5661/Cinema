using System.Net;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using WebApplication1.Services.Resilience;
using WebApplication1.Tests.Helpers;

namespace WebApplication1.Tests.Resilience
{
    public class RetryHandlerTests
    {
        [Fact]
        public async Task Retries_On_5xx_And_Succeeds()
        {
            // arrange: 2x 503 then OK
            var inner = new FakeHttpMessageHandler();
            inner.Enqueue(() => FakeHttpMessageHandler.Fail(HttpStatusCode.ServiceUnavailable));
            inner.Enqueue(() => FakeHttpMessageHandler.Fail(HttpStatusCode.ServiceUnavailable));
            inner.Enqueue(() => FakeHttpMessageHandler.OkJson("{}"));

            var retry = new RetryHandler(NullLogger<RetryHandler>.Instance, maxRetries: 3, baseDelayMs: 1)
            {
                InnerHandler = inner
            };

            var client = new HttpClient(retry);

            // act
            var resp = await client.GetAsync("http://test/");

            // assert
            resp.IsSuccessStatusCode.Should().BeTrue();
            inner.CallCount.Should().BeGreaterThanOrEqualTo(3);
        }

        [Fact]
        public async Task Throws_After_Exhausted_Retries()
        {
            // arrange: always fail (2 attempts)
            var inner = new FakeHttpMessageHandler();
            inner.Enqueue(() => FakeHttpMessageHandler.Fail(HttpStatusCode.ServiceUnavailable));
            inner.Enqueue(() => FakeHttpMessageHandler.Fail(HttpStatusCode.ServiceUnavailable));

            var retry = new RetryHandler(NullLogger<RetryHandler>.Instance, maxRetries: 2, baseDelayMs: 1)
            {
                InnerHandler = inner
            };

            var client = new HttpClient(retry);

            // act + assert
            await FluentActions.Invoking(() => client.GetAsync("http://test/"))
                .Should().ThrowAsync<HttpRequestException>();
        }

        [Fact]
        public async Task Retries_On_TaskCanceled_As_Timeout()
        {
            // arrange: first throws TaskCanceled (timeout), then OK
            var inner = new FakeHttpMessageHandler();
            inner.Enqueue(() => throw new TaskCanceledException("timeout"));
            inner.Enqueue(() => FakeHttpMessageHandler.OkJson("{}"));

            var retry = new RetryHandler(NullLogger<RetryHandler>.Instance, maxRetries: 2, baseDelayMs: 1)
            {
                InnerHandler = inner
            };

            var client = new HttpClient(retry);

            // act
            var resp = await client.GetAsync("http://test/");

            // assert
            resp.StatusCode.Should().Be(HttpStatusCode.OK);
            inner.CallCount.Should().BeGreaterThanOrEqualTo(2);
        }
    }
}
