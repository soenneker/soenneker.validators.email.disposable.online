using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Soenneker.Validators.Email.Disposable.Online.Tests;

internal sealed class DomainListHandler : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
        Task.FromResult(new HttpResponseMessage
        {
            Content = new StringContent("""["temp.invalid"]""", System.Text.Encoding.UTF8, "application/json")
        });
}
