using System.Net;
using System.Text;

namespace UBumper.GitHub.Tests.TestSupport;

internal sealed class StubHttpHandler : HttpMessageHandler
{
    private readonly HttpStatusCode _status;
    private readonly string _body;
    private readonly Exception? _failure;

    public StubHttpHandler(HttpStatusCode status, string body = "", Exception? failure = null)
    {
        _status = status;
        _body = body;
        _failure = failure;
    }

    public string? UserAgent { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        UserAgent = request.Headers.UserAgent.ToString();
        if (_failure is not null)
        {
            return Task.FromException<HttpResponseMessage>(_failure);
        }

        HttpResponseMessage response = new(_status) { Content = new StringContent(_body, Encoding.UTF8, "application/json") };
        return Task.FromResult(response);
    }
}
