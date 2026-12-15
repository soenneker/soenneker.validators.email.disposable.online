using System.Collections.Generic;
using System.Net.Http;
using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Soenneker.Extensions.Enumerable;
using Soenneker.Extensions.HttpClient;
using Soenneker.Extensions.ValueTask;
using Soenneker.Utils.AsyncSingleton;
using Soenneker.Utils.HttpClientCache.Abstract;
using Soenneker.Utils.String.Abstract;
using Soenneker.Validators.Email.Disposable.Online.Abstract;

namespace Soenneker.Validators.Email.Disposable.Online;

/// <inheritdoc cref="IEmailDisposableOnlineValidator" />
public sealed class EmailDisposableOnlineValidator : Validator.Validator, IEmailDisposableOnlineValidator
{
    private readonly AsyncSingleton<HashSet<string>?> _disposableDomains;
    private readonly IStringUtil _stringUtil;
    private readonly IHttpClientCache _httpClientCache;
    private readonly IConfiguration _config;

    [System.Diagnostics.CodeAnalysis.RequiresDynamicCode("The HTTP client serializes or deserializes JSON using runtime type metadata.")]
    [System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("The HTTP client serializes or deserializes JSON using runtime type metadata.")]
    public EmailDisposableOnlineValidator(ILogger<Validator.Validator> logger, IHttpClientCache httpClientCache,
        IConfiguration config, IStringUtil stringUtil) : base(logger)
    {
        _stringUtil = stringUtil;
        _httpClientCache = httpClientCache;
        _config = config;

        _disposableDomains = new AsyncSingleton<HashSet<string>?>(this,
            static (state, token) => ((EmailDisposableOnlineValidator)state).CreateDisposableDomains(token));
    }

    [System.Diagnostics.CodeAnalysis.RequiresDynamicCode("The HTTP client serializes or deserializes JSON using runtime type metadata.")]
    [System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("The HTTP client serializes or deserializes JSON using runtime type metadata.")]
    private async ValueTask<HashSet<string>?> CreateDisposableDomains(CancellationToken token)
    {
        string? disposableJsonUri = _config["Validators:Email:Disposable:Uri"];

        if (disposableJsonUri.IsNullOrEmpty())
            disposableJsonUri = "https://raw.githubusercontent.com/disposable/disposable-email-domains/master/domains.json";

        if (Logger.IsEnabled(LogLevel.Debug))
            Logger.LogDebug("Getting list of disposable email domains from uri ({uri})...", disposableJsonUri);

        HttpClient client = await _httpClientCache.Get(nameof(EmailDisposableOnlineValidator), cancellationToken: token).NoSync();

        List<string> downloadedDomains = await client.SendToTypeWithRetry<List<string>>(disposableJsonUri, 3, logger: Logger, cancellationToken: token).NoSync();
        var domains = new HashSet<string>(downloadedDomains, StringComparer.OrdinalIgnoreCase);

        if (Logger.IsEnabled(LogLevel.Debug))
            Logger.LogDebug("Finished retrieving list of disposable domains, count {domains}", domains.Count);

        return domains;
    }

    public async ValueTask WarmUp(CancellationToken cancellationToken = default)
    {
        await _disposableDomains.Get(cancellationToken).NoSync();
    }

    public async ValueTask<bool?> Validate(string? email, CancellationToken cancellationToken = default)
    {
        HashSet<string>? disposableDomains = await _disposableDomains.Get(cancellationToken).NoSync();

        if (disposableDomains.IsNullOrEmpty())
        {
            Logger.LogWarning("Disposable email domains are not populated; validation is indeterminate");
            return null;
        }

        string? domain = email is null ? null : _stringUtil.GetDomainFromEmail(email);

        if (domain == null)
            return true;

        if (disposableDomains.Contains(domain))
            return false;

        return true;
    }

    /// <summary>
    /// Asynchronously releases resources used by the current instance.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async ValueTask DisposeAsync()
    {
        await _httpClientCache.Remove(nameof(EmailDisposableOnlineValidator)).NoSync();

        await _disposableDomains.DisposeAsync().NoSync();
    }

    /// <summary>
    /// Releases resources used by the current instance.
    /// </summary>
    public void Dispose()
    {
        _httpClientCache.RemoveSync(nameof(EmailDisposableOnlineValidator));

        _disposableDomains.Dispose();
    }
}
