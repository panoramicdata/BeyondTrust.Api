using System.Net.Security;
using System.Security.Cryptography.X509Certificates;

namespace BeyondTrust.Api.Test.Core;

/// <summary>The network handler a client creates for itself: certificate validation, pooling and redirects.</summary>
public sealed class TransportTests : IDisposable
{
	private readonly X509Certificate2 _pinned = TestCertificates.Create();
	private readonly X509Certificate2 _other = TestCertificates.Create("CN=other.test");
	// SocketsHttpHandler passes the SslStream as the sender; the callback must not depend on it.
	private readonly object _sender = new();

	public void Dispose()
	{
		_pinned.Dispose();
		_other.Dispose();
	}

	private static PraClientOptions Options(Action<PraClientOptions>? tweak = null)
	{
		var options = new PraClientOptions { BaseUrl = "https://a.test", ClientId = "i", ClientSecret = "s" };
		tweak?.Invoke(options);
		return options;
	}

	/// <summary>The transport's TLS validation, as SocketsHttpHandler invokes it.</summary>
	private static Func<object, X509Certificate?, X509Chain?, SslPolicyErrors, bool> ValidationOf(BeyondTrustClientOptions options)
	{
		using var handler = BeyondTrustTransport.Create(options);
		var validate = handler.SslOptions.RemoteCertificateValidationCallback!;
		return (sender, certificate, chain, errors) => validate(sender, certificate, chain, errors);
	}

	private static Func<object, X509Certificate?, X509Chain?, SslPolicyErrors, bool> PinnedCallback(string thumbprint)
		=> ValidationOf(Options(o => o.TrustedServerCertificateThumbprint = thumbprint));

	[Fact]
	public void NoThumbprintOrCallback_LeavesDefaultValidation()
	{
		using var handler = BeyondTrustTransport.Create(Options());

		handler.SslOptions.RemoteCertificateValidationCallback.Should().BeNull();
		BeyondTrustTransport.CertificateCallback(Options()).Should().BeNull();
	}

	[Fact]
	public void PooledConnections_AreDroppedBeforeTheServerClosesThem()
	{
		using var handler = BeyondTrustTransport.Create(Options());

		handler.PooledConnectionIdleTimeout.Should().BeLessThan(TimeSpan.FromSeconds(12), "servers and load balancers close idle keep-alive connections after a few seconds");
		handler.PooledConnectionLifetime.Should().Be(TimeSpan.FromMinutes(5));
	}

	public static TheoryData<BeyondTrustClientOptions, bool> RedirectPolicies => new()
	{
		{ new PraClientOptions(), true },
		{ new RsClientOptions(), true },
		{ new EpmClientOptions(), true },
		{ new PasswordSafeClientOptions(), false },
		{ new PasswordSafeClientOptions { AuthenticationMode = PasswordSafeAuthenticationMode.OAuth }, false },
		{ new EpmLinuxClientOptions(), true },
		{ new InsightsClientOptions(), true },
		{ new WorkloadCredentialsClientOptions(), true },
		{ new PathfinderClientOptions(), true },
		{ new EntitleClientOptions(), true }
	};

	[Theory]
	[MemberData(nameof(RedirectPolicies))]
	public void Redirects_AreFollowedOnlyWhenTheCredentialIsTheAuthorizationHeader_WhichTheHandlerDrops(BeyondTrustClientOptions options, bool followed)
	{
		using var handler = BeyondTrustTransport.Create(options);

		handler.AllowAutoRedirect.Should().Be(followed, "SocketsHttpHandler forwards a Cookie to the redirect target, which may be another host, but drops Authorization");
	}

	[Fact]
	public void CustomCallback_TakesPrecedenceOverThumbprint_AndReceivesTheCertificate()
	{
		X509Certificate2? seen = null;
		var validate = ValidationOf(Options(o =>
		{
			o.ServerCertificateValidationCallback = (certificate, _, _) =>
			{
				seen = certificate;
				return false;
			};
			o.TrustedServerCertificateThumbprint = TestCertificates.Sha256(_pinned);
		}));

		validate(_sender, _pinned, null, SslPolicyErrors.RemoteCertificateChainErrors).Should().BeFalse("the custom callback rejects, although the thumbprint would trust it");
		seen.Should().BeSameAs(_pinned);
	}

	[Fact]
	public void Pinned_TrustsThePinnedCertificate_HandedOverAsTheBaseType()
	{
		using var plain = new X509Certificate(_pinned);

		PinnedCallback(TestCertificates.Sha256(_pinned))(_sender, plain, null, SslPolicyErrors.RemoteCertificateChainErrors).Should().BeTrue();
	}

	[Theory]
	[InlineData(SslPolicyErrors.RemoteCertificateChainErrors)]
	[InlineData(SslPolicyErrors.RemoteCertificateNameMismatch | SslPolicyErrors.RemoteCertificateChainErrors)]
	public void Pinned_TrustsThePinnedCertificateDespiteErrors(SslPolicyErrors errors)
		=> PinnedCallback(TestCertificates.Sha256(_pinned))(_sender, _pinned, null, errors).Should().BeTrue();

	[Fact]
	public void Pinned_MatchesIgnoringCaseAndSeparators()
	{
		var hex = TestCertificates.Sha256(_pinned).ToLowerInvariant();
		var separated = string.Join(':', Enumerable.Range(0, 32).Select(i => hex.Substring(i * 2, 2)));

		PinnedCallback(separated)(_sender, _pinned, null, SslPolicyErrors.RemoteCertificateChainErrors).Should().BeTrue();
	}

	[Fact]
	public void Pinned_RejectsAnotherCertificateWithErrors()
		=> PinnedCallback(TestCertificates.Sha256(_pinned))(_sender, _other, null, SslPolicyErrors.RemoteCertificateChainErrors).Should().BeFalse();

	[Fact]
	public void Pinned_RejectsAMissingCertificateWithErrors()
		=> PinnedCallback(TestCertificates.Sha256(_pinned))(_sender, null, null, SslPolicyErrors.RemoteCertificateNotAvailable).Should().BeFalse();

	[Fact]
	public void Pinned_StillTrustsOtherCertificatesThatPassNormalValidation()
		=> PinnedCallback(TestCertificates.Sha256(_pinned))(_sender, _other, null, SslPolicyErrors.None).Should().BeTrue();

	[Fact]
	public void Create_RequiresOptions()
	{
		var act = () => BeyondTrustTransport.Create(null!);

		act.Should().Throw<ArgumentNullException>();
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("  ")]
	public void NormalizeThumbprint_NoneIsNull(string? thumbprint)
		=> BeyondTrustTransport.NormalizeThumbprint(thumbprint).Should().BeNull();

	[Fact]
	public void NormalizeThumbprint_KeepsOnlyHexDigits()
		=> BeyondTrustTransport.NormalizeThumbprint(" 01-23:45 67" + new string('a', 56)).Should().Be("01234567" + new string('a', 56));

	[Fact]
	public void AsCertificate2_KeepsOrLoadsTheCertificate()
	{
		using var plain = new X509Certificate(_pinned);

		BeyondTrustTransport.AsCertificate2(null).Should().BeNull();
		BeyondTrustTransport.AsCertificate2(_pinned).Should().BeSameAs(_pinned);
		using var loaded = BeyondTrustTransport.AsCertificate2(plain)!;
		loaded.Thumbprint.Should().Be(_pinned.Thumbprint);
	}
}
