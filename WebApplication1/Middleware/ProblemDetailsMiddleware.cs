using System.Net;
using System.Text.Json;

namespace WebApplication1.Middleware
{
    public sealed class ProblemDetailsMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ProblemDetailsMiddleware> _logger;

        public ProblemDetailsMiddleware(RequestDelegate next, ILogger<ProblemDetailsMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task Invoke(HttpContext ctx)
        {
            try
            {
                await _next(ctx);
            }
            catch (Exception ex)
            {
                await WriteProblem(ctx, ex);
            }
        }

        private async Task WriteProblem(HttpContext ctx, Exception ex)
        {
            var (status, title) = ex switch
            {
                KeyNotFoundException => (StatusCodes.Status404NotFound, "Seat not found"),
                HttpRequestException => (StatusCodes.Status502BadGateway, "Upstream error"),
                TaskCanceledException tce when !ctx.RequestAborted.IsCancellationRequested
                                             => (StatusCodes.Status504GatewayTimeout, "Upstream timeout"),
                JsonException => (StatusCodes.Status502BadGateway, "Bad upstream payload"),
                _ => (StatusCodes.Status500InternalServerError, "Server error")
            };

            _logger.LogWarning(ex, "Error handled: {Title} ({Status})", title, status);

            var problem = new
            {
                type = $"https://httpstatuses.io/{status}",
                title,
                status,
                traceId = ctx.TraceIdentifier
            };

            ctx.Response.StatusCode = status;
            ctx.Response.ContentType = "application/problem+json";
            await ctx.Response.WriteAsync(JsonSerializer.Serialize(problem));
        }
    }
}
