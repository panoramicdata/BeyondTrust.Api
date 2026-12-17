using Microsoft.Extensions.Configuration;

namespace BeyondTrust.Api.IntegrationTest;

/// <summary>
/// Shared live clients, one per BeyondTrust API, configured from user secrets or environment variables (see docs/TESTING.md).
/// Every client is read-only: the instances these tests run against are real and cannot be reset, so live tests only read.
/// A client whose settings are missing fails its tests with a message naming the setting; it never skips.
/// </summary>
public sealed class BeyondTrustFixture : IDisposable
{
	private readonly Lazy<PraClient> _pra;
	private readonly Lazy<RsClient> _rs;
	private readonly Lazy<PasswordSafeClient> _passwordSafe;
	private readonly Lazy<EpmClient> _epm;
	private readonly Lazy<EpmLinuxClient> _epmLinux;
	private readonly Lazy<InsightsClient> _insights;
	private readonly Lazy<WorkloadCredentialsClient> _workloadCredentials;
	private readonly Lazy<PathfinderClient> _pathfinder;
	private readonly Lazy<EntitleClient> _entitle;

	public BeyondTrustFixture()
	{
		Configuration = new ConfigurationBuilder()
			.AddUserSecrets<BeyondTrustFixture>()
			.AddEnvironmentVariables()
			.Build();
		_pra = new(() => new PraClient(RsOrPra(new PraClientOptions(), "Pra")));
		_rs = new(() => new RsClient(RsOrPra(new RsClientOptions(), "Rs")));
		_passwordSafe = new(() => new PasswordSafeClient(PasswordSafeOptions()));
		_epm = new(() => new EpmClient(Common(
			new EpmClientOptions { BaseUrl = Required("BeyondTrust:Epm:BaseUrl"), ClientId = Required("BeyondTrust:Epm:ClientId"), ClientSecret = Required("BeyondTrust:Epm:ClientSecret") },
			"Epm")));
		_epmLinux = new(() => new EpmLinuxClient(Common(new EpmLinuxClientOptions { SiteId = Required("BeyondTrust:Pathfinder:SiteId"), AccessToken = PathfinderToken() }, "EpmLinux")));
		_insights = new(() => new InsightsClient(Common(new InsightsClientOptions { SiteId = Required("BeyondTrust:Pathfinder:SiteId"), AccessToken = PathfinderToken() }, "Insights")));
		_workloadCredentials = new(() => new WorkloadCredentialsClient(Common(new WorkloadCredentialsClientOptions { SiteId = Required("BeyondTrust:Pathfinder:SiteId"), AccessToken = PathfinderToken() }, "WorkloadCredentials")));
		_pathfinder = new(() => new PathfinderClient(Common(new PathfinderClientOptions { AccessToken = PathfinderToken() }, "Pathfinder")));
		_entitle = new(() => new EntitleClient(Common(new EntitleClientOptions { ApiToken = Required("BeyondTrust:Entitle:ApiToken") }, "Entitle")));
	}

	public IConfiguration Configuration { get; }

	public PraClient Pra => _pra.Value;

	public RsClient Rs => _rs.Value;

	public PasswordSafeClient PasswordSafe => _passwordSafe.Value;

	public EpmClient Epm => _epm.Value;

	public EpmLinuxClient EpmLinux => _epmLinux.Value;

	public InsightsClient Insights => _insights.Value;

	public WorkloadCredentialsClient WorkloadCredentials => _workloadCredentials.Value;

	public PathfinderClient Pathfinder => _pathfinder.Value;

	public EntitleClient Entitle => _entitle.Value;

	private TOptions RsOrPra<TOptions>(TOptions options, string section)
		where TOptions : SraClientOptions
	{
		options.BaseUrl = Required($"BeyondTrust:{section}:BaseUrl");
		options.ClientId = Required($"BeyondTrust:{section}:ClientId");
		options.ClientSecret = Required($"BeyondTrust:{section}:ClientSecret");
		return Common(options, section);
	}

	private PasswordSafeClientOptions PasswordSafeOptions()
	{
		var options = new PasswordSafeClientOptions { BaseUrl = Required("BeyondTrust:PasswordSafe:BaseUrl") };
		if (Configuration["BeyondTrust:PasswordSafe:ClientId"] is { Length: > 0 } clientId)
		{
			options.AuthenticationMode = PasswordSafeAuthenticationMode.OAuth;
			options.ClientId = clientId;
			options.ClientSecret = Required("BeyondTrust:PasswordSafe:ClientSecret");
		}
		else
		{
			options.ApiKey = Required("BeyondTrust:PasswordSafe:ApiKey");
			options.RunAsUserName = Required("BeyondTrust:PasswordSafe:RunAsUserName");
			options.RunAsPassword = Configuration["BeyondTrust:PasswordSafe:RunAsPassword"];
		}

		return Common(options, "PasswordSafe");
	}

	private string PathfinderToken() => Required("BeyondTrust:Pathfinder:AccessToken");

	private TOptions Common<TOptions>(TOptions options, string section)
		where TOptions : BeyondTrustClientOptions
	{
		if (Configuration[$"BeyondTrust:{section}:BaseUrl"] is { Length: > 0 } baseUrl)
		{
			options.BaseUrl = baseUrl;
		}

		options.TrustedServerCertificateThumbprint = Configuration[$"BeyondTrust:{section}:TrustedServerCertificateThumbprint"];
		options.IsReadOnly = true;
		options.MaxRetries = 2;
		return options;
	}

	private string Required(string key)
		=> Configuration[key] is { Length: > 0 } value
			? value
			: throw new InvalidOperationException(
				$"Integration tests need '{key}'. Set it with 'dotnet user-secrets set {key} <value> --project BeyondTrust.Api.IntegrationTest', "
				+ $"or as the environment variable {key.Replace(":", "__", StringComparison.Ordinal)}. See docs/TESTING.md.");

	public void Dispose()
	{
		DisposeIfCreated(_pra);
		DisposeIfCreated(_rs);
		DisposeIfCreated(_passwordSafe);
		DisposeIfCreated(_epm);
		DisposeIfCreated(_epmLinux);
		DisposeIfCreated(_insights);
		DisposeIfCreated(_workloadCredentials);
		DisposeIfCreated(_pathfinder);
		DisposeIfCreated(_entitle);
	}

	private static void DisposeIfCreated<T>(Lazy<T> client)
		where T : IDisposable
	{
		if (client.IsValueCreated)
		{
			client.Value.Dispose();
		}
	}
}
