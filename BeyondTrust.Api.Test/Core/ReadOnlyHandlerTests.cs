using System.Net;
using BeyondTrust.Api.Handlers;

namespace BeyondTrust.Api.Test.Core;

public class ReadOnlyHandlerTests
{
	private const string Base = "https://beyondtrust.test/api/1.0/";

	/// <summary>The read-only POSTs of these tests: one literal path and one with a placeholder.</summary>
	private static bool IsReadOnlyPost(string relativePath) => relativePath is "tags/search" || relativePath.StartsWith("source/", StringComparison.Ordinal);

	/// <summary>The GET of these tests that changes something.</summary>
	private static bool IsSideEffectGet(string relativePath) => relativePath is "keys/regenerate";

	private static HandlerHarness Harness() => new(new ReadOnlyHandler(new Uri(Base), IsReadOnlyPost, IsSideEffectGet));

	private static async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path)
	{
		using var harness = Harness();
		harness.Stub.Enqueue(HttpStatusCode.OK);
		return await harness.SendAsync(method, Base + path);
	}

	[Theory]
	[InlineData("GET", "assets")]
	[InlineData("HEAD", "assets")]
	[InlineData("GET", "tag/5/delete")]
	[InlineData("POST", "tags/search")]
	[InlineData("POST", "tags/search/")]
	[InlineData("POST", "tags/search?limit=0")]
	[InlineData("POST", "source/a%2Fb")]
	[InlineData("GET", "keys")]
	[InlineData("GET", "keys/regenerate/x")]
	public async Task Allows_ReadOnlyOperations(string method, string path)
	{
		using var response = await SendAsync(new HttpMethod(method), path);

		response.StatusCode.Should().Be(HttpStatusCode.OK);
	}

	[Theory]
	[InlineData("PATCH", "tags/search")]
	[InlineData("DELETE", "tags/search")]
	[InlineData("PUT", "tags/search")]
	[InlineData("OPTIONS", "tags/search")]
	[InlineData("POST", "tag/create")]
	[InlineData("POST", "Tags/Search")]
	[InlineData("POST", "TAGS/SEARCH")]
	[InlineData("POST", "tags/search/x")]
	[InlineData("POST", "tags/search/../../tag/create")]
	[InlineData("POST", "tags%2Fsearch")]
	[InlineData("GET", "keys/regenerate")]
	[InlineData("GET", "keys/regenerate/")]
	[InlineData("HEAD", "keys/regenerate")]
	public async Task Refuses_EverythingElse_WithoutTheQuery(string method, string path)
	{
		var act = () => SendAsync(new HttpMethod(method), path + "?secret=1");

		var thrown = await act.Should().ThrowAsync<BeyondTrustReadOnlyException>();
		thrown.Which.Method.Should().Be(method);
		thrown.Which.Path.Should().NotContain("?").And.NotContain("secret");
	}

	[Theory]
	[InlineData("https://beyondtrust.test/tags/search")]
	[InlineData("https://beyondtrust.test/api/1.0tags/search")]
	[InlineData("https://other.test/api/1.0/tags/search")]
	[InlineData("http://beyondtrust.test/api/1.0/tags/search")]
	[InlineData("https://beyondtrust.test:8443/api/1.0/tags/search")]
	public async Task Refuses_APostOutsideTheBaseAddress(string url)
	{
		using var harness = Harness();

		var act = () => harness.SendAsync(HttpMethod.Post, url + "?q=x");

		var thrown = await act.Should().ThrowAsync<BeyondTrustReadOnlyException>();
		thrown.Which.Path.Should().Be(url);
		thrown.Which.Message.Should().Be($"The BeyondTrust client is read-only and refused POST {url}.");
		harness.Stub.Calls.Should().BeEmpty();
	}

	[Fact]
	public async Task Allows_APostToTheSameHost_InAnyCase()
	{
		using var harness = Harness();
		harness.Stub.Enqueue(HttpStatusCode.OK);

		using var response = await harness.SendAsync(HttpMethod.Post, "https://BEYONDTRUST.test/api/1.0/tags/search");

		response.StatusCode.Should().Be(HttpStatusCode.OK);
	}

	[Fact]
	public async Task Allows_AGetOutsideTheBaseAddress()
	{
		using var harness = Harness();
		harness.Stub.Enqueue(HttpStatusCode.OK);

		using var response = await harness.SendAsync(HttpMethod.Get, "https://other.test/report");

		response.StatusCode.Should().Be(HttpStatusCode.OK);
	}


	[Fact]
	public async Task Client_IsReadOnly_RefusesBeforeSending_AndBeforeAuthenticating()
	{
		var stub = new StubHandler();
		using var client = TestClient.Create<PraClient>(stub, o => o.IsReadOnly = true);

		var act = () => client.For<IProbe>().DeleteAsync("api/config/v1/jump-group/5", TestContext.Current.CancellationToken);

		var thrown = await act.Should().ThrowAsync<BeyondTrustReadOnlyException>();
		thrown.Which.Path.Should().Be("https://beyondtrust.test/api/config/v1/jump-group/5");
		thrown.Which.ToString().Should().NotContain("fake-");
		stub.Calls.Should().BeEmpty();
		stub.AuthorityCalls.Should().BeEmpty();
	}

	public static TheoryData<Type> ReadOnlyClients => [.. TestClient.ClientTypes];

	[Theory]
	[MemberData(nameof(ReadOnlyClients))]
	public async Task EveryClient_IsReadOnly_RefusesAnUnlistedPost(Type clientType)
	{
		var stub = new StubHandler();
		using var client = TestClient.Create(clientType, stub, o => o.IsReadOnly = true);

		var act = () => client.For<IProbe>().PostAsync("not/a/read", new Dictionary<string, string?>(), TestContext.Current.CancellationToken);

		await act.Should().ThrowAsync<BeyondTrustReadOnlyException>();
		stub.Calls.Should().BeEmpty();
		stub.AuthorityCalls.Should().BeEmpty();
	}

	[Fact]
	public async Task Client_IsReadOnly_SendsAnAllowListedPost()
	{
		var stub = TestClient.Stub("{}");
		using var client = TestClient.Create<PasswordSafeClient>(stub, o => o.IsReadOnly = true);

		await client.For<IProbe>().PostAsync("api/public/v3/auth/signout", new Dictionary<string, string?> { ["keyword"] = new string('a', 5000) }, TestContext.Current.CancellationToken);

		stub.AuthorityCalls.Select(c => c.Uri.AbsolutePath).Should().Equal("/BeyondTrust/api/public/v3/auth/signappin", "/BeyondTrust/api/public/v3/auth/signout");
	}

	[Fact]
	public async Task Client_NotReadOnly_SendsWrites()
	{
		var stub = TestClient.Stub("{}");
		using var client = TestClient.Create<RsClient>(stub);

		await client.For<IProbe>().DeleteAsync("api/config/v1/jump-group/5", TestContext.Current.CancellationToken);

		stub.Calls.Should().ContainSingle().Which.Method.Should().Be(HttpMethod.Delete);
	}

	public static TheoryData<BeyondTrustClientOptions, string, bool, bool> OptionsRoutes => new()
	{
		{ new PraClientOptions(), "api/start_session", false, true },
		{ new RsClientOptions(), "api/config/v1/user", false, false },
		{ new PasswordSafeClientOptions(), "api/public/v3/auth/signappin", true, false },
		{ new PasswordSafeClientOptions(), "api/public/v3/managed-accounts", false, false },
		{ new EpmClientOptions(), "v3/Computers", false, false },
		{ new EpmLinuxClientOptions(), "hosts", false, false },
		{ new InsightsClientOptions(), "detections", false, false },
		{ new WorkloadCredentialsClientOptions(), "secrets", false, false },
		{ new PathfinderClientOptions(), "users", false, false },
		{ new EntitleClientOptions(), "v1/bundles", false, false }
	};

	[Theory]
	[MemberData(nameof(OptionsRoutes))]
	public void EachOptionsClass_AsksItsOwnTable(BeyondTrustClientOptions options, string path, bool readOnlyPost, bool sideEffectGet)
	{
		options.IsReadOnlyPost(path).Should().Be(readOnlyPost);
		options.IsSideEffectGet(path).Should().Be(sideEffectGet);
	}
}
