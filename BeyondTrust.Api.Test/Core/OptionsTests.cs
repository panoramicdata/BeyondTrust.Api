namespace BeyondTrust.Api.Test.Core;

/// <summary>Validation and defaults of the nine options classes and their shared bases.</summary>
public class OptionsTests
{
	private const string Thumbprint = "AB:CD:EF:01:23:45:67:89:ab:cd:ef:01:23:45:67:89:AB:CD:EF:01:23:45:67:89:AB:CD:EF:01:23:45:67:89";

	/// <summary>Valid options of every client, keyed by name.</summary>
	private static BeyondTrustClientOptions Valid(string client) => client switch
	{
		"Pra" => new PraClientOptions { BaseUrl = "https://access.example.test", ClientId = "i", ClientSecret = "s" },
		"Rs" => new RsClientOptions { BaseUrl = "https://support.example.test", ClientId = "i", ClientSecret = "s" },
		"PasswordSafe" => new PasswordSafeClientOptions { BaseUrl = "https://pws.example.test/BeyondTrust", ApiKey = "k", RunAsUserName = "u" },
		"PasswordSafeOAuth" => new PasswordSafeClientOptions { BaseUrl = "https://pws.example.test/BeyondTrust", AuthenticationMode = PasswordSafeAuthenticationMode.OAuth, ClientId = "i", ClientSecret = "s" },
		"Epm" => new EpmClientOptions { BaseUrl = "https://epm.example.test/management-api", ClientId = "i", ClientSecret = "s" },
		"EpmLinux" => new EpmLinuxClientOptions { SiteId = "s", AccessToken = "t" },
		"Insights" => new InsightsClientOptions { SiteId = "s", AccessToken = "t" },
		"WorkloadCredentials" => new WorkloadCredentialsClientOptions { SiteId = "s", AccessToken = "t" },
		"Pathfinder" => new PathfinderClientOptions { AccessToken = "t" },
		_ => new EntitleClientOptions { ApiToken = "t" }
	};

	private static readonly string[] Clients =
		["Pra", "Rs", "PasswordSafe", "PasswordSafeOAuth", "Epm", "EpmLinux", "Insights", "WorkloadCredentials", "Pathfinder", "Entitle"];

	public static TheoryData<string, Action<BeyondTrustClientOptions>> InvalidCommonOptions => new()
	{
		{ "BaseUrl", o => o.BaseUrl = "beyondtrust.test/x" },
		{ "BaseUrl", o => o.BaseUrl = "/relative/path" },
		{ "BaseUrl", o => o.BaseUrl = "ftp://beyondtrust.test/" },
		{ "BaseUrl", o => o.BaseUrl = "https://analyst:secret@beyondtrust.test/" },
		{ "BaseUrl", o => o.BaseUrl = "https://beyondtrust.test/?api_key=x" },
		{ "BaseUrl", o => o.BaseUrl = "https://beyondtrust.test/#top" },
		{ "TrustedServerCertificateThumbprint", o => o.TrustedServerCertificateThumbprint = "ABCD" },
		{ "MaxRetries", o => o.MaxRetries = -1 },
		{ "Timeout", o => o.Timeout = TimeSpan.Zero },
		{ "Timeout", o => o.Timeout = TimeSpan.MaxValue },
		{ "RetryBaseDelay", o => o.RetryBaseDelay = TimeSpan.FromTicks(-1) },
		{ "MaxRetryDelay", o => o.MaxRetryDelay = TimeSpan.Zero },
		{ "MaxRetryDelay", o => o.MaxRetryDelay = TimeSpan.FromDays(30) }
	};

	[Theory]
	[MemberData(nameof(InvalidCommonOptions))]
	public void Validate_RejectsInvalidCommonOptions_ForEveryClient(string parameter, Action<BeyondTrustClientOptions> tweak)
	{
		foreach (var client in Clients)
		{
			var options = Valid(client);
			tweak(options);

			var act = options.Validate;

			act.Should().Throw<ArgumentException>(client).Which.ParamName.Should().Be(parameter, client);
		}
	}

	public static TheoryData<string, BeyondTrustClientOptions> MissingCredentials => new()
	{
		{ "BaseUrl", new PraClientOptions { ClientId = "i", ClientSecret = "s" } },
		{ "BaseUrl", new RsClientOptions { BaseUrl = " ", ClientId = "i", ClientSecret = "s" } },
		{ "BaseUrl", new PasswordSafeClientOptions { ApiKey = "k", RunAsUserName = "u" } },
		{ "BaseUrl", new EpmClientOptions { ClientId = "i", ClientSecret = "s" } },
		{ "ClientId", new PraClientOptions { BaseUrl = "https://a.test", ClientSecret = "s" } },
		{ "ClientSecret", new RsClientOptions { BaseUrl = "https://a.test", ClientId = "i", ClientSecret = "" } },
		{ "ClientId", new EpmClientOptions { BaseUrl = "https://a.test", ClientSecret = "s" } },
		{ "Scope", new EpmClientOptions { BaseUrl = "https://a.test", ClientId = "i", ClientSecret = "s", Scope = " " } },
		{ "ApiKey", new PasswordSafeClientOptions { BaseUrl = "https://a.test", RunAsUserName = "u" } },
		{ "RunAsUserName", new PasswordSafeClientOptions { BaseUrl = "https://a.test", ApiKey = "k" } },
		{ "ClientId", new PasswordSafeClientOptions { BaseUrl = "https://a.test", AuthenticationMode = PasswordSafeAuthenticationMode.OAuth, ClientSecret = "s" } },
		{ "ClientSecret", new PasswordSafeClientOptions { BaseUrl = "https://a.test", AuthenticationMode = PasswordSafeAuthenticationMode.OAuth, ClientId = "i" } },
		{ "AccessToken", new PathfinderClientOptions() },
		{ "AccessToken", new EpmLinuxClientOptions { SiteId = "s" } },
		{ "SiteId", new EpmLinuxClientOptions { AccessToken = "t" } },
		{ "SiteId", new InsightsClientOptions { AccessToken = "t", SiteId = " " } },
		{ "SiteId", new WorkloadCredentialsClientOptions { AccessToken = "t" } },
		{ "ApiVersion", new WorkloadCredentialsClientOptions { AccessToken = "t", SiteId = "s", ApiVersion = "" } },
		{ "ApiToken", new EntitleClientOptions() },
		// A line break or other control character cannot travel in a header (a CR LF would inject a header line of its own).
		{ "ClientSecret", new PraClientOptions { BaseUrl = "https://a.test", ClientId = "i", ClientSecret = "s\r\nX-Injected: yes" } },
		{ "ApiKey", new PasswordSafeClientOptions { BaseUrl = "https://a.test", ApiKey = "k\n", RunAsUserName = "u" } },
		{ "RunAsPassword", new PasswordSafeClientOptions { BaseUrl = "https://a.test", ApiKey = "k", RunAsUserName = "u", RunAsPassword = "p\u0000" } },
		{ "RunAsUserName", new PasswordSafeClientOptions { BaseUrl = "https://a.test", AuthenticationMode = PasswordSafeAuthenticationMode.OAuth, ClientId = "i", ClientSecret = "s", RunAsUserName = "u\r" } },
		{ "AccessToken", new PathfinderClientOptions { AccessToken = "t\tu" } },
		{ "ApiToken", new EntitleClientOptions { ApiToken = "t\n" } },
		// A ';' would end a PS-Auth field early and a ']' the bracketed password.
		{ "ApiKey", new PasswordSafeClientOptions { BaseUrl = "https://a.test", ApiKey = "k; runas=admin", RunAsUserName = "u" } },
		{ "RunAsUserName", new PasswordSafeClientOptions { BaseUrl = "https://a.test", ApiKey = "k", RunAsUserName = "u; pwd=[x]" } },
		{ "RunAsPassword", new PasswordSafeClientOptions { BaseUrl = "https://a.test", ApiKey = "k", RunAsUserName = "u", RunAsPassword = "p]; x=[y" } }
	};

	[Theory]
	[MemberData(nameof(MissingCredentials))]
	public void Validate_NamesTheMissingOrInvalidSetting(string parameter, BeyondTrustClientOptions options)
	{
		var act = options.Validate;

		act.Should().Throw<ArgumentException>().Which.ParamName.Should().Be(parameter);
	}

	[Fact]
	public void Validate_ARequiredBaseUrl_SaysSo()
	{
		var act = new PraClientOptions { ClientId = "i", ClientSecret = "s" }.Validate;

		act.Should().Throw<ArgumentException>().WithMessage("BaseUrl is required for this client.*");
	}

	[Fact]
	public void Validate_AForbiddenPsAuthCharacter_SaysWhy()
	{
		var act = new PasswordSafeClientOptions { BaseUrl = "https://a.test", ApiKey = "k;", RunAsUserName = "u" }.Validate;

		act.Should().Throw<ArgumentException>().WithMessage("ApiKey must not contain ';': the PS-Auth header cannot carry it.*");
	}

	[Fact]
	public void Validate_AnUndefinedPasswordSafeMode_IsRejected()
	{
		var act = new PasswordSafeClientOptions { BaseUrl = "https://a.test", AuthenticationMode = (PasswordSafeAuthenticationMode)7 }.Validate;

		act.Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("AuthenticationMode");
	}

	[Fact]
	public void Validate_ASiteClient_NeedsNoSiteId_WhenGivenABaseUrl()
	{
		var act = new EpmLinuxClientOptions { BaseUrl = "https://proxy.test/site/s/epm/linux", AccessToken = "t" }.Validate;

		act.Should().NotThrow();
	}

	public static TheoryData<Action<BeyondTrustClientOptions>> ValidCommonOptions => new()
	{
		o => { },
		o => o.BaseUrl = "http://beyondtrust.test/prefix/",
		o => o.BaseUrl = "https://beyondtrust.test:8443",
		o => o.TrustedServerCertificateThumbprint = Thumbprint,
		o => o.TrustedServerCertificateThumbprint = " ",
		o => (o.MaxRetries, o.RetryBaseDelay) = (0, TimeSpan.Zero),
		o => (o.Timeout, o.MaxRetryDelay) = (TimeSpan.FromMilliseconds(int.MaxValue), TimeSpan.FromMilliseconds(int.MaxValue))
	};

	[Theory]
	[MemberData(nameof(ValidCommonOptions))]
	public void Validate_AcceptsValidOptions_ForEveryClient(Action<BeyondTrustClientOptions> tweak)
	{
		foreach (var client in Clients)
		{
			var options = Valid(client);
			tweak(options);

			var act = options.Validate;

			act.Should().NotThrow(client);
		}
	}

	[Theory]
	[InlineData("Pathfinder", "https://api.beyondtrust.io/platform/auth/")]
	[InlineData("EpmLinux", "https://api.beyondtrust.io/site/s/epm/linux/")]
	[InlineData("Insights", "https://api.beyondtrust.io/sites/s/insights/")]
	[InlineData("WorkloadCredentials", "https://api.beyondtrust.io/site/s/wlc/")]
	[InlineData("Entitle", "https://api.entitle.io/")]
	public void EmptyBaseUrl_UsesTheClientsDefault(string client, string expected)
	{
		var options = Valid(client);
		options.EffectiveBaseUrl.Should().Be(expected);
		options.BaseUrl = " ";
		options.EffectiveBaseUrl.Should().Be(expected);
		options.BaseUrl = "https://proxy.test/api";
		options.EffectiveBaseUrl.Should().Be("https://proxy.test/api");
	}

	[Theory]
	[InlineData(EntitleRegion.Default, "https://api.entitle.io/")]
	[InlineData(EntitleRegion.UnitedStates, "https://api.us.entitle.io/")]
	[InlineData(EntitleRegion.Canada, "https://api.ca.entitle.io/")]
	public void EntitleRegion_PicksTheDefaultBaseUrl(EntitleRegion region, string expected)
		=> new EntitleClientOptions { Region = region }.EffectiveBaseUrl.Should().Be(expected);

	[Fact]
	public void ASiteId_IsEscapedAsOnePathSegment()
		=> new InsightsClientOptions { SiteId = "a/b c" }.EffectiveBaseUrl.Should().Be("https://api.beyondtrust.io/sites/a%2Fb%20c/insights/");

	[Fact]
	public void Defaults_AreDocumentedValues()
	{
		PathfinderTokenClientOptions.DefaultApiHost.Should().Be("https://api.beyondtrust.io/");
		EpmClientOptions.ManagementScope.Should().Be("urn:management:api");
		new EpmClientOptions().Scope.Should().Be("urn:management:api");
		WorkloadCredentialsClientOptions.DefaultApiVersion.Should().Be("2026-04-28");
		new WorkloadCredentialsClientOptions().ApiVersion.Should().Be("2026-04-28");
		new PasswordSafeClientOptions().AuthenticationMode.Should().Be(PasswordSafeAuthenticationMode.ApiKey);
		new EntitleClientOptions().Region.Should().Be(EntitleRegion.Default);
		new PraClientOptions().EffectiveBaseUrl.Should().BeEmpty();
		new RsClientOptions().EffectiveBaseUrl.Should().BeEmpty();
		new EpmClientOptions().EffectiveBaseUrl.Should().BeEmpty();
		new PasswordSafeClientOptions().EffectiveBaseUrl.Should().BeEmpty();

		var options = new PraClientOptions();
		options.BaseUrl.Should().BeNull();
		options.Timeout.Should().Be(TimeSpan.FromSeconds(100));
		options.MaxRetries.Should().Be(3);
		options.RetryBaseDelay.Should().Be(TimeSpan.FromSeconds(1));
		options.MaxRetryDelay.Should().Be(TimeSpan.FromSeconds(60));
		options.IsReadOnly.Should().BeFalse();
		options.Logger.Should().BeNull();
		options.ServerCertificateValidationCallback.Should().BeNull();
		options.TrustedServerCertificateThumbprint.Should().BeNull();
		options.TimeProvider.Should().BeSameAs(TimeProvider.System);
	}

	[Fact]
	public void OnlyPasswordSafe_RefusesRedirects()
	{
		Clients.Select(c => (c, Valid(c).AllowRedirects)).Should().AllSatisfy(x => x.AllowRedirects.Should().Be(!x.c.StartsWith("PasswordSafe", StringComparison.Ordinal), x.c));
	}

	[Fact]
	public void OnlyWorkloadCredentials_SendsDefaultHeaders()
	{
		Clients.Where(c => c != "WorkloadCredentials").Should().AllSatisfy(c => Valid(c).DefaultHeaders().Should().BeEmpty(c));
		Valid("WorkloadCredentials").DefaultHeaders().Select(h => (h.Key, h.Value)).Should().Equal(("bt-wlc-api-version", "2026-04-28"));
	}

	[Fact]
	public void ToString_NeverShowsCredentials()
	{
		BeyondTrustClientOptions[] all =
		[
			new PraClientOptions { ClientId = "secret-1", ClientSecret = "secret-2" },
			new PasswordSafeClientOptions { ApiKey = "secret-3", RunAsPassword = "secret-4" },
			new PathfinderClientOptions { AccessToken = "secret-5" },
			new EntitleClientOptions { ApiToken = "secret-6" }
		];

		all.Select(o => o.ToString()).Should().NotContain(s => s!.Contains("secret", StringComparison.Ordinal));
	}
}
