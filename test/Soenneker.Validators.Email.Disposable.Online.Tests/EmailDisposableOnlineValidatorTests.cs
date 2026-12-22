using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using Soenneker.Tests.HostedUnit;
using Soenneker.Validators.Email.Disposable.Online.Abstract;

namespace Soenneker.Validators.Email.Disposable.Online.Tests;

[ClassDataSource<Host>(Shared = SharedType.PerTestSession)]
public class EmailDisposableOnlineValidatorTests : HostedUnitTest
{
    private readonly IEmailDisposableOnlineValidator _validator;

    public EmailDisposableOnlineValidatorTests(Host host) : base(host)
    {
        _validator = Resolve<IEmailDisposableOnlineValidator>();
    }

    [Test]
    public async ValueTask Validate_on_known_temporary_should_be_false(CancellationToken cancellationToken)
    {
        bool? result = await _validator.Validate("blah@10minutemail.com", cancellationToken);
        result.Should().BeFalse();
    }

    [Test]
    public async ValueTask Validate_on_uppercase_known_temporary_should_be_false(CancellationToken cancellationToken)
    {
        bool? result = await _validator.Validate("BLAH@10MINUTEMAIL.COM", cancellationToken);
        result.Should().BeFalse();
    }

    [Test]
    public async ValueTask Validate_on_known_google_should_be_true(CancellationToken cancellationToken)
    {
        bool? result = await _validator.Validate("blah@gmail.com", cancellationToken);
        result.Should().BeTrue();
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async ValueTask Cached_domain_lookup_preserves_malformed_and_mixed_case_results(bool asciiOnly, CancellationToken cancellationToken)
    {
        await using var cache = new Soenneker.Utils.HttpClientCache.HttpClientCache();
        await cache.Get(nameof(EmailDisposableOnlineValidator), () => new Soenneker.Dtos.HttpClientOptions.HttpClientOptions
        {
            DelegatingHandlerFactories = [() => new DomainListHandler(asciiOnly)]
        }, cancellationToken);

        using var config = new Microsoft.Extensions.Configuration.ConfigurationManager();
        config["Validators:Email:Disposable:Uri"] = "https://example.invalid/domains.json";
        await using var validator = new EmailDisposableOnlineValidator(
            Microsoft.Extensions.Logging.Abstractions.NullLogger<Validator.Validator>.Instance, cache, config, new Soenneker.Utils.String.StringUtil());

        if (!asciiOnly)
        {
            (await validator.Validate("a@b@TEMP.INVALID", cancellationToken)).Should().BeFalse();
            (await validator.Validate("user@CAF\u00c9.invalid", cancellationToken)).Should().BeFalse();
            (await validator.Validate("user@duplicate.invalid", cancellationToken)).Should().BeFalse();
        }

        (await validator.Validate("user@DOMAIN10.INVALID", cancellationToken)).Should().BeFalse();
        (await validator.Validate("user@domain8999.invalid.extra", cancellationToken)).Should().BeTrue();
        (await validator.Validate("user@domain8999.invalid", cancellationToken)).Should().BeFalse();
        (await validator.Validate("user@domain4096.invalid", cancellationToken)).Should().BeFalse();
        foreach (string? email in new string?[] {null, "a@", "@temp.invalid", "user@other.invalid"})
            (await validator.Validate(email, cancellationToken)).Should().BeTrue();
    }
}
