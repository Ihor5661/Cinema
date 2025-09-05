using WebApplication1.Configuration;
using WebApplication1.Services;
using WebApplication1.Services.Resilience;
using WebApplication1.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.Configure<UpstreamFeedOptions>(
    builder.Configuration.GetSection("UpstreamFeed"));

builder.Services.AddMemoryCache();

builder.Services.AddHttpClient("SeatFeed", (sp, client) =>
{
    var opts = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<UpstreamFeedOptions>>().Value;
    client.Timeout = TimeSpan.FromSeconds(Math.Max(1, opts.TimeoutSeconds));
})
.AddHttpMessageHandler(sp => new RetryHandler(sp.GetRequiredService<ILogger<RetryHandler>>()));

builder.Services.AddScoped<ICinemaService, CinemaService>();

var app = builder.Build();

// Pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<ProblemDetailsMiddleware>();

app.UseHttpsRedirection();
app.MapControllers();
app.Run();
