using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Soenneker.Validators.Email.Disposable.Online.Tests;

internal sealed class DomainListHandler : DelegatingHandler
{
    private static readonly string _domains = """["temp.invalid","duplicate.invalid","DUPLICATE.INVALID","caf\u00e9.invalid",null,"""
        + string.Join(",", Enumerable.Range(0, 9000).Select(i => $"\"domain{i}.invalid\"")) + "]";

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
        Task.FromResult(new HttpResponseMessage
        {
            Content = new StringContent(_domains, System.Text.Encoding.UTF8, "application/json")
        });
}
