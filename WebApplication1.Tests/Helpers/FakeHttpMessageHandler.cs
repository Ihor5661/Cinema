using System.Net;

namespace WebApplication1.Tests.Helpers
{
    public sealed class FakeHttpMessageHandler : HttpMessageHandler
    {
        private readonly Queue<Func<HttpResponseMessage>> _responses = new();

        public int CallCount { get; private set; }

        public void Enqueue(Func<HttpResponseMessage> factory) => _responses.Enqueue(factory);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            CallCount++;
            if (_responses.Count == 0)
                throw new InvalidOperationException("No fake responses enqueued.");
            return Task.FromResult(_responses.Dequeue().Invoke());
        }

        public static HttpResponseMessage OkJson(string json) =>
            new(HttpStatusCode.OK)
            {
                Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
            };

        public static HttpResponseMessage Fail(HttpStatusCode code = HttpStatusCode.ServiceUnavailable) =>
            new(code);
    }
}
