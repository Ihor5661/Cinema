using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using WebApplication1.Middleware;

namespace WebApplication1.Tests.Middleware
{
    public class ProblemDetailsMiddlewareTests
    {
        private static async Task<(int Status, string Body)> InvokeAndReadAsync(Exception ex)
        {
            var context = new DefaultHttpContext();
            context.Response.Body = new MemoryStream();

            RequestDelegate next = _ => throw ex;

            var mw = new ProblemDetailsMiddleware(next, NullLogger<ProblemDetailsMiddleware>.Instance);
            await mw.Invoke(context);

            context.Response.Body.Seek(0, SeekOrigin.Begin);
            using var reader = new StreamReader(context.Response.Body);
            var body = await reader.ReadToEndAsync();
            return (context.Response.StatusCode, body);
        }

        [Fact]
        public async Task Maps_NotFound()
        {
            var (status, body) = await InvokeAndReadAsync(new KeyNotFoundException());
            status.Should().Be(StatusCodes.Status404NotFound);
            JsonDocument.Parse(body).RootElement.GetProperty("title").GetString().Should().Contain("Seat");
        }

        [Fact]
        public async Task Maps_BadGateway_ForHttpRequestException()
        {
            var (status, _) = await InvokeAndReadAsync(new HttpRequestException("boom"));
            status.Should().Be(StatusCodes.Status502BadGateway);
        }

        [Fact]
        public async Task Maps_GatewayTimeout_ForTaskCanceled()
        {
            var (status, _) = await InvokeAndReadAsync(new TaskCanceledException("timeout"));
            status.Should().Be(StatusCodes.Status504GatewayTimeout);
        }

        [Fact]
        public async Task Maps_BadGateway_ForJsonException()
        {
            var (status, _) = await InvokeAndReadAsync(new JsonException("bad json"));
            status.Should().Be(StatusCodes.Status502BadGateway);
        }
    }
}
