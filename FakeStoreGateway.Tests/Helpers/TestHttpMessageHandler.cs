using System.Net;

namespace FakeStoreGateway.Tests.Helpers;

public class TestHttpMessageHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler)
    : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        return handler(request, cancellationToken);
    }

    public static HttpClient CreateClient(HttpStatusCode statusCode, string content, TimeSpan? timeout = null)
    {
        var messageHandler = new TestHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(content)
            }));

        return new HttpClient(messageHandler)
        {
            BaseAddress = new Uri("https://fakestoreapi.com"),
            Timeout = timeout ?? TimeSpan.FromSeconds(2)
        };
    }
}
