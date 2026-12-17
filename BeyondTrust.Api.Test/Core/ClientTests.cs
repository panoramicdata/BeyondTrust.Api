using System.Net;
using BeyondTrust.Api.Models;

namespace BeyondTrust.Api.Test.Core;

/// <summary>Construction, authentication headers, base addresses and disposal of the nine REST clients.</summary>
public class ClientTests
{
	private static CancellationToken Ct => TestContext.Current.CancellationToken;

	private sealed class TrackingHandler : HttpMessageHandler
	{
		public bool Disposed { get; private set; }

		protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
		{
			cancellationToken.ThrowIfCancellationRequested();
			return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("""{"name":"x"}"""), RequestMessage = request });
		}

		protected override void Dispose(bool disposing)
		{
			Disposed = true;
			base.Dispose(disposing);
		}
	}

	/// <summary>Each client's two constructors, as (with its own transport, with a given handler).</summary>
	public static TheoryData<string, Func<BeyondTrustClientBase>, Func<HttpMessageHandler, BeyondTrustClientBase>> Constructors => new()
	{
		{ "https://access.example.test/", () => new PraClient(Pra()), h => new PraClient(Pra(), h) },
		{ "https://support.example.test/", () => new RsClient(Rs()), h => new RsClient(Rs(), h) },
		{ "https://pws.example.test/BeyondTrust/", () => new PasswordSafeClient(PasswordSafe()), h => new PasswordSafeClient(PasswordSafe(), h) },
		{ "https://epm.example.test/management-api/", () => new EpmClient(Epm()), h => new EpmClient(Epm(), h) },
		{ "https://api.beyondtrust.io/site/site%201/epm/linux/", () => new EpmLinuxClient(EpmLinux()), h => new EpmLinuxClient(EpmLinux(), h) },
		{ "https://api.beyondtrust.io/sites/site%201/insights/", () => new InsightsClient(Insights()), h => new InsightsClient(Insights(), h) },
		{ "https://api.beyondtrust.io/site/site%201/wlc/", () => new WorkloadCredentialsClient(Wlc()), h => new WorkloadCredentialsClient(Wlc(), h) },
		{ "https://api.beyondtrust.io/platform/auth/", () => new PathfinderClient(Pathfinder()), h => new PathfinderClient(Pathfinder(), h) },
		{ "https://api.ca.entitle.io/", () => new EntitleClient(Entitle()), h => new EntitleClient(Entitle(), h) }
	};

	private static PraClientOptions Pra() => new() { BaseUrl = "https://access.example.test", ClientId = "i", ClientSecret = "s" };

	private static RsClientOptions Rs() => new() { BaseUrl = "https://support.example.test", ClientId = "i", ClientSecret = "s" };

	private static PasswordSafeClientOptions PasswordSafe() => new() { BaseUrl = "https://pws.example.test/BeyondTrust", ApiKey = "k", RunAsUserName = "u" };

	private static EpmClientOptions Epm() => new() { BaseUrl = "https://epm.example.test/management-api", ClientId = "i", ClientSecret = "s" };

	private static EpmLinuxClientOptions EpmLinux() => new() { SiteId = "site 1", AccessToken = "t" };

	private static InsightsClientOptions Insights() => new() { SiteId = "site 1", AccessToken = "t" };

	private static WorkloadCredentialsClientOptions Wlc() => new() { SiteId = "site 1", AccessToken = "t" };

	private static PathfinderClientOptions Pathfinder() => new() { AccessToken = "t" };

	private static EntitleClientOptions Entitle() => new() { ApiToken = "t", Region = EntitleRegion.Canada };

	[Theory]
	[MemberData(nameof(Constructors))]
	public void BothConstructors_CreateAClient_AtTheEffectiveBaseAddress(string baseAddress, Func<BeyondTrustClientBase> own, Func<HttpMessageHandler, BeyondTrustClientBase> given)
	{
		using var withOwnTransport = own();
		using var withGivenHandler = given(new StubHandler());

		withOwnTransport.BaseAddress.AbsoluteUri.Should().Be(baseAddress);
		withGivenHandler.BaseAddress.AbsoluteUri.Should().Be(baseAddress);
	}

	[Fact]
	public void Constructors_RequireArguments()
	{
		var handler = new StubHandler();
		Action[] nullOptions =
		[
			() => _ = new PraClient(null!),
			() => _ = new PraClient(null!, handler),
			() => _ = new RsClient(null!),
			() => _ = new RsClient(null!, handler),
			() => _ = new PasswordSafeClient(null!),
			() => _ = new PasswordSafeClient(null!, handler),
			() => _ = new EpmClient(null!),
			() => _ = new EpmClient(null!, handler),
			() => _ = new EpmLinuxClient(null!),
			() => _ = new EpmLinuxClient(null!, handler),
			() => _ = new InsightsClient(null!),
			() => _ = new InsightsClient(null!, handler),
			() => _ = new WorkloadCredentialsClient(null!),
			() => _ = new WorkloadCredentialsClient(null!, handler),
			() => _ = new PathfinderClient(null!),
			() => _ = new PathfinderClient(null!, handler),
			() => _ = new EntitleClient(null!),
			() => _ = new EntitleClient(null!, handler)
		];

		nullOptions.Should().AllSatisfy(a => a.Should().Throw<ArgumentNullException>().Which.ParamName.Should().Be("options"));
		FluentActions.Invoking(() => new EntitleClient(Entitle(), null!))
			.Should().Throw<ArgumentNullException>().Which.ParamName.Should().Be("innerHandler");
	}

	[Fact]
	public void Constructors_ValidateOptions_BeforeCreatingATransport()
	{
		FluentActions.Invoking(() => new PraClient(new PraClientOptions { BaseUrl = "https://a.test", ClientId = "i" }))
			.Should().Throw<ArgumentException>().Which.ParamName.Should().Be("ClientSecret");
		FluentActions.Invoking(() => new RsClient(new RsClientOptions { ClientId = "i", ClientSecret = "s" }, new StubHandler()))
			.Should().Throw<ArgumentException>().Which.ParamName.Should().Be("BaseUrl");
	}

	[Theory]
	[InlineData("https://beyondtrust.test", "https://beyondtrust.test/")]
	[InlineData("https://beyondtrust.test/", "https://beyondtrust.test/")]
	[InlineData("http://proxy.test/beyondtrust", "http://proxy.test/beyondtrust/")]
	[InlineData("  https://beyondtrust.test/x  ", "https://beyondtrust.test/x/")]
	[InlineData("https://beyondtrust.test/x/ ", "https://beyondtrust.test/x/")]
	public void BaseAddress_AlwaysEndsWithOneSlash(string baseUrl, string expected)
	{
		using var client = TestClient.Create<EntitleClient>(new StubHandler(), o => o.BaseUrl = baseUrl);

		client.BaseAddress.AbsoluteUri.Should().Be(expected);
	}

	public static TheoryData<Type> ClientTypes => [.. TestClient.ClientTypes];

	[Theory]
	[MemberData(nameof(ClientTypes))]
	public async Task EveryRequest_CarriesTheClientsAuthenticationHeader_ReplacingAnySetByTheCaller(Type clientType)
	{
		var stub = new StubHandler();
		stub.Enqueue(HttpStatusCode.OK);
		stub.Enqueue(HttpStatusCode.OK);
		using var client = TestClient.Create(clientType, stub);
		var (name, value) = TestClient.AuthenticationOf(clientType);

		await client.For<IProbe>().GetAsync("1", Ct);
		await client.For<IProbe>().GetWithHeaderAsync("forged", "forged", Ct);

		stub.Calls.Should().AllSatisfy(c => c.Header(name).Should().Be(value));
		stub.Calls.Should().AllSatisfy(c => c.Uri.ToString().Should().StartWith(TestClient.BaseUrlOf(clientType)).And.NotContain("fake"));
		stub.AuthorityCalls.Should().HaveCountLessThanOrEqualTo(1, "a credential is obtained once and reused");
	}

	[Fact]
	public async Task Retries_ReplayJsonFormAndMultipartBodies_AndLogNoCredentials()
	{
		var logger = new CapturingLogger();
		var stub = new StubHandler();
		for (var i = 0; i < 3; i++)
		{
			stub.Enqueue(HttpStatusCode.TooManyRequests);
			stub.Enqueue(HttpStatusCode.OK);
		}

		using var client = TestClient.Create<EntitleClient>(stub, o => (o.MaxRetries, o.RetryBaseDelay, o.Logger) = (1, TimeSpan.Zero, logger));
		var probe = client.For<IProbe>();

		await probe.PostAsync("probe", new Dictionary<string, string?> { ["name"] = "x" }, Ct);
		await probe.PostFormAsync(new ProbeForm { Name = "x" }, Ct);
		await probe.UploadAsync(new ProbeUpload { File = new BeyondTrustFile("a.csv", "a"u8.ToArray()), Classification = "c" }, Ct);

		stub.Calls.Select(c => c.Body).Should().Equal("""{"name":"x"}""", """{"name":"x"}""", "name=x", "name=x", null, null);
		stub.Calls.Skip(4).Should().AllSatisfy(c => c.Parts.Select(p => p.Text).Should().Equal("a", "c"));
		logger.Messages.Should().HaveCount(9).And.NotContain(m => m.Contains("fake-", StringComparison.Ordinal));
	}

	[Fact]
	public async Task ARedirectTheTransportDoesNotFollow_IsRaisedAsAnError()
	{
		using var client = TestClient.Create<PasswordSafeClient>(TestClient.Stub("", HttpStatusCode.Found));

		var thrown = await FluentActions.Awaiting(() => client.For<IProbe>().GetAsync("5", Ct)).Should().ThrowAsync<BeyondTrustApiException>();

		thrown.Which.StatusCode.Should().Be(HttpStatusCode.Found);
		thrown.Which.Message.Should().Be("HTTP 302 (Found)");
	}

	[Fact]
	public void SraGroups_AreCreatedOnce_OnBothClients()
	{
		using var pra = TestClient.Create<PraClient>(new StubHandler());
		using var rs = TestClient.Create<RsClient>(new StubHandler());

		pra.Command.Should().BeSameAs(pra.Command);
		rs.Command.Should().BeSameAs(rs.Command);
	}

	[Fact]
	public async Task DisposingTheClient_DisposesTheTransport_AndIsIdempotent()
	{
		var handler = new TrackingHandler();
		var client = TestClient.Create<EntitleClient>(handler);
		var probe = client.For<IProbe>();

		(await probe.GetAsync("x", Ct)).Name.Should().Be("x");
		client.Dispose();
		client.Dispose();
		var act = () => probe.GetAsync("x", Ct);

		handler.Disposed.Should().BeTrue();
		await act.Should().ThrowAsync<ObjectDisposedException>();
	}

	[Fact]
	public async Task WorkloadCredentials_SendsTheApiVersionHeader_ReplacingAnySetByTheCaller()
	{
		var stub = new StubHandler();
		stub.Enqueue(HttpStatusCode.OK);
		using var client = TestClient.Create<WorkloadCredentialsClient>(stub, o => ((WorkloadCredentialsClientOptions)o).ApiVersion = "2027-01-01");

		await client.For<IProbe>().GetAsync("1", Ct);

		stub.Calls.Single().Header("bt-wlc-api-version").Should().Be("2027-01-01");
	}

	[Fact]
	public void EachClient_UsesItsApisNamingStyle()
	{
		using var insights = TestClient.Create<InsightsClient>(new StubHandler());
		using var passwordSafe = TestClient.Create<PasswordSafeClient>(new StubHandler());
		using var epm = TestClient.Create<EpmClient>(new StubHandler());

		insights.Settings.ContentSerializer.Should().BeOfType<Serialization.BeyondTrustContentSerializer>()
			.Which.Options.Should().BeSameAs(BeyondTrustJson.Options);
		passwordSafe.Settings.ContentSerializer.Should().BeOfType<Serialization.BeyondTrustContentSerializer>()
			.Which.Options.Should().BeSameAs(BeyondTrustJson.PascalCaseOptions);
		epm.Settings.ContentSerializer.Should().BeOfType<Serialization.BeyondTrustContentSerializer>()
			.Which.Options.Should().BeSameAs(BeyondTrustJson.CamelCaseOptions);
	}
}
