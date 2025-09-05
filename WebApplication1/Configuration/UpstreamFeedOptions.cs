namespace WebApplication1.Configuration
{
    public class UpstreamFeedOptions
    {
        public string Url { get; set; } = string.Empty;
        public int TimeoutSeconds { get; set; } = 3;
        public int CacheTtlSeconds { get; set; } = 5;
    }
}