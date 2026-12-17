using System.Net;

namespace BeyondTrust.Api.Test.Support;

/// <summary>
/// Creates any of the BeyondTrust clients over a <see cref="StubHandler"/>, with fake credentials and no retries, and runs one
/// call against a canned response. Tokens and sign-ins are answered by the stub's fake authority.
/// </summary>
internal static class TestClient
{
	/// <summary>The appliance base URL of the PRA and RS test clients.</summary>
	public const string SraBaseUrl = "https://beyondtrust.test/";

	/// <summary>The Password Safe test base URL; its path prefix proves endpoint paths are appended, not rooted.</summary>
	public const string PasswordSafeBaseUrl = "https://beyondtrust.test/BeyondTrust/";

	/// <summary>The EPM test base URL; the token endpoint is rooted at the host, beside it.</summary>
	public const string EpmBaseUrl = "https://beyondtrust.test/management-api/";

	/// <summary>The site of the site-scoped Pathfinder test clients.</summary>
	public const string SiteId = "site-1";

	public const string PathfinderBaseUrl = "https://api.beyondtrust.io/platform/auth/";
	public const string EpmLinuxBaseUrl = "https://api.beyondtrust.io/site/site-1/epm/linux/";
	public const string InsightsBaseUrl = "https://api.beyondtrust.io/sites/site-1/insights/";
	public const string WorkloadCredentialsBaseUrl = "https://api.beyondtrust.io/site/site-1/wlc/";
	public const string EntitleBaseUrl = "https://api.entitle.io/";

	public const string ClientId = "fake-client";
	public const string ClientSecret = "fake-secret";
	public const string ApiKey = "fake-api-key";
	public const string RunAsUserName = "fake-user";
	public const string AccessToken = "fake-pat";
	public const string EntitleToken = "fake-entitle-token";

	public const string BearerAuthorization = "Bearer " + StubHandler.Token;

	/// <summary>The base URL a client of type <typeparamref name="TClient"/> is created with.</summary>
	public static string BaseUrlOf<TClient>() where TClient : BeyondTrustClientBase => BaseUrlOf(typeof(TClient));

	/// <summary>The base URL a client of type <paramref name="clientType"/> is created with.</summary>
	public static string BaseUrlOf(Type clientType)
		=> clientType.Name switch
		{
			nameof(PraClient) or nameof(RsClient) => SraBaseUrl,
			nameof(PasswordSafeClient) => PasswordSafeBaseUrl,
			nameof(EpmClient) => EpmBaseUrl,
			nameof(EpmLinuxClient) => EpmLinuxBaseUrl,
			nameof(InsightsClient) => InsightsBaseUrl,
			nameof(WorkloadCredentialsClient) => WorkloadCredentialsBaseUrl,
			nameof(PathfinderClient) => PathfinderBaseUrl,
			nameof(EntitleClient) => EntitleBaseUrl,
			_ => throw new ArgumentOutOfRangeException(nameof(clientType), clientType, "Not a BeyondTrust client.")
		};

	/// <summary>The authentication header a client of type <paramref name="clientType"/> sends, as (name, value).</summary>
	public static (string Name, string Value) AuthenticationOf(Type clientType)
		=> clientType.Name switch
		{
			nameof(PraClient) or nameof(RsClient) or nameof(EpmClient) => ("Authorization", BearerAuthorization),
			nameof(PasswordSafeClient) => ("Cookie", StubHandler.SessionCookie),
			nameof(EpmLinuxClient) or nameof(InsightsClient) or nameof(WorkloadCredentialsClient) or nameof(PathfinderClient)
				=> ("Authorization", "Bearer " + AccessToken),
			nameof(EntitleClient) => ("Authorization", "Bearer " + EntitleToken),
			_ => throw new ArgumentOutOfRangeException(nameof(clientType), clientType, "Not a BeyondTrust client.")
		};

	/// <summary>Every client type.</summary>
	public static IReadOnlyList<Type> ClientTypes { get; } =
	[
		typeof(PraClient),
		typeof(RsClient),
		typeof(PasswordSafeClient),
		typeof(EpmClient),
		typeof(EpmLinuxClient),
		typeof(InsightsClient),
		typeof(WorkloadCredentialsClient),
		typeof(PathfinderClient),
		typeof(EntitleClient)
	];

	/// <summary>Creates a client of type <typeparamref name="TClient"/> sending through <paramref name="transport"/>.</summary>
	public static TClient Create<TClient>(HttpMessageHandler transport, Action<BeyondTrustClientOptions>? tweak = null)
		where TClient : BeyondTrustClientBase
		=> (TClient)Create(typeof(TClient), transport, tweak);

	/// <summary>Creates a client of type <paramref name="clientType"/> sending through <paramref name="transport"/>.</summary>
	public static BeyondTrustClientBase Create(Type clientType, HttpMessageHandler transport, Action<BeyondTrustClientOptions>? tweak = null)
		=> clientType.Name switch
		{
			nameof(PraClient) => new PraClient(Tweaked(new PraClientOptions { BaseUrl = SraBaseUrl, ClientId = ClientId, ClientSecret = ClientSecret }, tweak), transport),
			nameof(RsClient) => new RsClient(Tweaked(new RsClientOptions { BaseUrl = SraBaseUrl, ClientId = ClientId, ClientSecret = ClientSecret }, tweak), transport),
			nameof(PasswordSafeClient) => new PasswordSafeClient(Tweaked(new PasswordSafeClientOptions { BaseUrl = PasswordSafeBaseUrl, ApiKey = ApiKey, RunAsUserName = RunAsUserName }, tweak), transport),
			nameof(EpmClient) => new EpmClient(Tweaked(new EpmClientOptions { BaseUrl = EpmBaseUrl, ClientId = ClientId, ClientSecret = ClientSecret }, tweak), transport),
			nameof(EpmLinuxClient) => new EpmLinuxClient(Tweaked(new EpmLinuxClientOptions { SiteId = SiteId, AccessToken = AccessToken }, tweak), transport),
			nameof(InsightsClient) => new InsightsClient(Tweaked(new InsightsClientOptions { SiteId = SiteId, AccessToken = AccessToken }, tweak), transport),
			nameof(WorkloadCredentialsClient) => new WorkloadCredentialsClient(Tweaked(new WorkloadCredentialsClientOptions { SiteId = SiteId, AccessToken = AccessToken }, tweak), transport),
			nameof(PathfinderClient) => new PathfinderClient(Tweaked(new PathfinderClientOptions { AccessToken = AccessToken }, tweak), transport),
			nameof(EntitleClient) => new EntitleClient(Tweaked(new EntitleClientOptions { ApiToken = EntitleToken }, tweak), transport),
			_ => throw new ArgumentOutOfRangeException(nameof(clientType), clientType, "Not a BeyondTrust client.")
		};

	public static StubHandler Stub(string json, HttpStatusCode status = HttpStatusCode.OK)
	{
		var stub = new StubHandler();
		stub.Enqueue(status, json);
		return stub;
	}

	/// <summary>Runs <paramref name="call"/> against <paramref name="response"/> and returns the one API request it sent.</summary>
	public static async Task<RecordedCall> CaptureAsync<TClient>(Func<TClient, CancellationToken, Task> call, string response)
		where TClient : BeyondTrustClientBase
	{
		var stub = Stub(response);
		using var client = Create<TClient>(stub);
		await call(client, TestContext.Current.CancellationToken);
		var recorded = stub.Calls.Should().ContainSingle().Subject;
		var (name, value) = AuthenticationOf(typeof(TClient));
		recorded.Header(name).Should().Be(value, "every request carries the client's authentication header");
		return recorded;
	}

	/// <summary>Runs <paramref name="call"/> against <paramref name="response"/> and returns what it read.</summary>
	public static async Task<T> ReadAsync<TClient, T>(Func<TClient, CancellationToken, Task<T>> call, string response)
		where TClient : BeyondTrustClientBase
	{
		using var client = Create<TClient>(Stub(response));
		return await call(client, TestContext.Current.CancellationToken);
	}

	/// <summary>Runs <paramref name="call"/> against an XML <paramref name="response"/> and returns what it read.</summary>
	public static async Task<T> ReadXmlAsync<TClient, T>(Func<TClient, CancellationToken, Task<T>> call, string response)
		where TClient : BeyondTrustClientBase
	{
		var stub = new StubHandler();
		stub.Enqueue(HttpStatusCode.OK, response, r => r.Content = new StringContent(response, System.Text.Encoding.UTF8, "text/xml"));
		using var client = Create<TClient>(stub);
		return await call(client, TestContext.Current.CancellationToken);
	}

	/// <summary>Asserts that <paramref name="call"/> raises <see cref="BeyondTrustApiException"/> for an error response.</summary>
	public static async Task ShouldFailAsync<TClient>(Func<TClient, CancellationToken, Task> call, HttpStatusCode status, string response, string message)
		where TClient : BeyondTrustClientBase
	{
		using var client = Create<TClient>(Stub(response, status));
		var thrown = await FluentActions.Awaiting(() => call(client, TestContext.Current.CancellationToken)).Should().ThrowAsync<BeyondTrustApiException>();
		thrown.Which.StatusCode.Should().Be(status);
		thrown.Which.Message.Should().Be(message);
	}

	private static TOptions Tweaked<TOptions>(TOptions options, Action<BeyondTrustClientOptions>? tweak)
		where TOptions : BeyondTrustClientOptions
	{
		options.MaxRetries = 0;
		tweak?.Invoke(options);
		return options;
	}
}
