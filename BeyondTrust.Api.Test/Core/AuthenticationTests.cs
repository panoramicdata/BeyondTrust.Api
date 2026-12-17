using System.Net;
using System.Text;
using System.Text.Json;
using BeyondTrust.Api.Authentication;

namespace BeyondTrust.Api.Test.Core;

/// <summary>Every authentication scheme: OAuth client credentials, Password Safe sessions and static bearer tokens.</summary>
public class AuthenticationTests
{
	private static CancellationToken Ct => TestContext.Current.CancellationToken;

	private static readonly string BasicCredentials = "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes("fake-client:fake-secret"));

	private static StubHandler Ok(int count)
	{
		var stub = new StubHandler();
		for (var i = 0; i < count; i++)
		{
			stub.Enqueue(HttpStatusCode.OK);
		}

		return stub;
	}

	private static void UseOAuth(BeyondTrustClientOptions options, string? runAs)
	{
		var passwordSafe = (PasswordSafeClientOptions)options;
		passwordSafe.AuthenticationMode = PasswordSafeAuthenticationMode.OAuth;
		passwordSafe.ApiKey = null;
		passwordSafe.RunAsUserName = runAs;
		passwordSafe.ClientId = TestClient.ClientId;
		passwordSafe.ClientSecret = TestClient.ClientSecret;
	}

	[Theory]
	[InlineData(typeof(PraClient))]
	[InlineData(typeof(RsClient))]
	public async Task Sra_ObtainsATokenWithBasicCredentials_AndReusesIt(Type clientType)
	{
		var stub = Ok(2);
		using var client = TestClient.Create(clientType, stub);

		await client.For<IProbe>().GetAsync("1", Ct);
		await client.For<IProbe>().GetAsync("2", Ct);

		var token = stub.AuthorityCalls.Should().ContainSingle().Subject;
		token.ShouldBe(HttpMethod.Post, "/oauth2/token", body: "grant_type=client_credentials", contentType: RecordedCallAssertions.Form);
		token.Authorization.Should().Be(BasicCredentials);
		token.Header("Accept").Should().Be("application/json");
		stub.Calls.Should().AllSatisfy(c => c.Authorization.Should().Be(TestClient.BearerAuthorization));
	}

	[Fact]
	public async Task Epm_PostsFormCredentialsAndTheScope_ToTheHostRoot()
	{
		var stub = Ok(1);
		using var client = TestClient.Create<EpmClient>(stub);

		await client.For<IProbe>().GetAsync("1", Ct);

		var token = stub.AuthorityCalls.Should().ContainSingle().Subject;
		token.ShouldBe(
			HttpMethod.Post,
			"/oauth/connect/token",
			body: "grant_type=client_credentials&client_id=fake-client&client_secret=fake-secret&scope=urn%3Amanagement%3Aapi",
			contentType: RecordedCallAssertions.Form);
		token.Authorization.Should().BeNull();
		stub.Calls.Single().ShouldBe(HttpMethod.Get, "/management-api/probe/1");
	}

	[Theory]
	[InlineData("DOMAIN\\analyst", "DOMAIN\\analyst")]
	[InlineData(null, null)]
	public async Task PasswordSafe_OAuth_PostsFormCredentials_AndSendsRunAsWhenSet(string? runAs, string? expected)
	{
		var stub = Ok(1);
		using var client = TestClient.Create<PasswordSafeClient>(stub, o => UseOAuth(o, runAs));

		await client.For<IProbe>().GetAsync("1", Ct);

		stub.AuthorityCalls.Should().ContainSingle().Which.ShouldBe(
			HttpMethod.Post,
			"/BeyondTrust/api/public/v3/auth/connect/token",
			body: "grant_type=client_credentials&client_id=fake-client&client_secret=fake-secret",
			contentType: RecordedCallAssertions.Form);
		var call = stub.Calls.Single();
		call.Authorization.Should().Be(TestClient.BearerAuthorization);
		call.Header("RunAs").Should().Be(expected);
		call.Header("Cookie").Should().BeNull();
	}

	[Theory]
	[InlineData(null, "PS-Auth key=fake-api-key; runas=fake-user;")]
	[InlineData("", "PS-Auth key=fake-api-key; runas=fake-user;")]
	[InlineData("p@ss; word", "PS-Auth key=fake-api-key; runas=fake-user; pwd=[p@ss; word];")]
	public async Task PasswordSafe_ApiKey_SignsInWithPsAuth_ThenSendsTheSessionCookie(string? password, string expected)
	{
		var stub = Ok(2);
		using var client = TestClient.Create<PasswordSafeClient>(stub, o => ((PasswordSafeClientOptions)o).RunAsPassword = password);

		await client.For<IProbe>().GetAsync("1", Ct);
		await client.For<IProbe>().GetAsync("2", Ct);

		var signIn = stub.AuthorityCalls.Should().ContainSingle().Subject;
		signIn.ShouldBe(HttpMethod.Post, "/BeyondTrust/api/public/v3/auth/signappin");
		signIn.Header("Authorization").Should().Be(expected);
		stub.Calls.Should().AllSatisfy(c =>
		{
			c.Header("Cookie").Should().Be(StubHandler.SessionCookie);
			c.Authorization.Should().BeNull();
		});
	}

	[Fact]
	public void PasswordSafe_TheSessionCookie_ReturnsEveryCookieTheSignInSet()
	{
		using var response = new HttpResponseMessage(HttpStatusCode.OK);
		response.Headers.Add("Set-Cookie", ["ASP.NET_SessionId=abc; path=/; HttpOnly", "XSRF=def; secure", "flag-only; path=/"]);

		PasswordSafeSessionAuthenticator.CookieHeader(response).Should().Be("ASP.NET_SessionId=abc; XSRF=def");
	}

	[Theory]
	[InlineData(null)]
	[InlineData("flag-only; path=/")]
	public void PasswordSafe_ASignInThatSetsNoCookie_Fails(string? setCookie)
	{
		using var response = new HttpResponseMessage(HttpStatusCode.OK);
		if (setCookie is not null)
		{
			response.Headers.Add("Set-Cookie", setCookie);
		}

		var act = () => PasswordSafeSessionAuthenticator.CookieHeader(response);

		act.Should().Throw<InvalidOperationException>().WithMessage("Password Safe signed in but set no session cookie.");
	}

	[Theory]
	[InlineData(typeof(PraClient), "{\"error\":\"invalid_client\",\"error_description\":\"Client authentication failed\"}", "Client authentication failed")]
	[InlineData(typeof(EpmClient), "{\"error\":\"invalid_scope\"}", "invalid_scope")]
	[InlineData(typeof(PasswordSafeClient), "\"User not authenticated\"", "User not authenticated")]
	public async Task ARefusedTokenOrSignIn_IsRaisedAsAnApiException_AndNothingElseIsSent(Type clientType, string body, string message)
	{
		var stub = new StubHandler { AnswersAuthority = false };
		stub.Enqueue(HttpStatusCode.Unauthorized, body);
		using var client = TestClient.Create(clientType, stub);

		var thrown = await FluentActions.Awaiting(() => client.For<IProbe>().GetAsync("1", Ct)).Should().ThrowAsync<BeyondTrustApiException>();

		thrown.Which.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
		thrown.Which.Message.Should().Be(message);
		stub.Calls.Should().ContainSingle("only the token or sign-in request was sent");
	}

	[Fact]
	public async Task ASignInWithoutACookie_FailsTheRequest()
	{
		var stub = new StubHandler { AnswersAuthority = false };
		stub.Enqueue(HttpStatusCode.OK);
		using var client = TestClient.Create<PasswordSafeClient>(stub);

		await FluentActions.Awaiting(() => client.For<IProbe>().GetAsync("1", Ct)).Should().ThrowAsync<InvalidOperationException>();
	}

	[Theory]
	[InlineData("[]")]
	[InlineData("{}")]
	[InlineData("""{"access_token":5}""")]
	[InlineData("""{"access_token":" "}""")]
	public void ATokenResponseWithoutAToken_IsRejected(string body)
	{
		var act = () => ClientCredentialsAuthenticator.Parse(body, DateTimeOffset.UnixEpoch);

		act.Should().Throw<InvalidOperationException>().WithMessage("The token endpoint returned no access_token.");
	}

	[Fact]
	public void ATokenResponseThatIsNotJson_IsRejected()
	{
		var act = () => ClientCredentialsAuthenticator.Parse("<html/>", DateTimeOffset.UnixEpoch);

		act.Should().Throw<InvalidOperationException>().WithMessage("The token endpoint did not return JSON.")
			.WithInnerException<JsonException>();
	}

	[Theory]
	[InlineData("""{"access_token":"t","expires_in":3600}""", 3600.0)]
	[InlineData("""{"access_token":"t","expires_in":"3600"}""", null)]
	[InlineData("""{"access_token":"t"}""", null)]
	public void ATokenExpires_OnlyWhenTheResponseSaysWhen(string body, double? seconds)
	{
		var credential = ClientCredentialsAuthenticator.Parse(body, DateTimeOffset.UnixEpoch);

		credential.Value.Should().Be("t");
		credential.ExpiresAt.Should().Be(seconds is { } s ? DateTimeOffset.UnixEpoch.AddSeconds(s) : null);
	}

	[Fact]
	public async Task AToken_IsRenewedAMinuteBeforeItExpires()
	{
		var time = new ManualTimeProvider();
		var stub = Ok(3);
		using var client = TestClient.Create<PraClient>(stub, o => o.TimeProvider = time);

		await client.For<IProbe>().GetAsync("1", Ct);
		time.Advance(TimeSpan.FromSeconds(3599 - 60));
		await client.For<IProbe>().GetAsync("2", Ct);
		stub.AuthorityCalls.Should().ContainSingle();
		time.Advance(TimeSpan.FromSeconds(1));
		await client.For<IProbe>().GetAsync("3", Ct);

		stub.AuthorityCalls.Should().HaveCount(2);
	}

	[Fact]
	public async Task ASession_IsKeptUntilTheServerRejectsIt()
	{
		var time = new ManualTimeProvider();
		var stub = Ok(2);
		using var client = TestClient.Create<PasswordSafeClient>(stub, o => o.TimeProvider = time);

		await client.For<IProbe>().GetAsync("1", Ct);
		time.Advance(TimeSpan.FromDays(1));
		await client.For<IProbe>().GetAsync("2", Ct);

		stub.AuthorityCalls.Should().ContainSingle();
	}

	[Theory]
	[InlineData(typeof(PraClient))]
	[InlineData(typeof(EpmClient))]
	[InlineData(typeof(PasswordSafeClient))]
	public async Task AfterA401_TheCredentialIsRenewed_AndTheRequestSentOnceMore(Type clientType)
	{
		var stub = new StubHandler();
		stub.Enqueue(HttpStatusCode.Unauthorized);
		stub.Enqueue(HttpStatusCode.OK, """{"name":"renewed"}""");
		using var client = TestClient.Create(clientType, stub);

		await client.For<IProbe>().PostAsync("probe", new Dictionary<string, string?> { ["name"] = "x" }, Ct);

		stub.AuthorityCalls.Should().HaveCount(2);
		stub.Calls.Should().HaveCount(2).And.AllSatisfy(c => c.Body.Should().Be("""{"name":"x"}"""));
	}

	[Fact]
	public async Task ASecond401_IsRaised()
	{
		var stub = new StubHandler();
		stub.Enqueue(HttpStatusCode.Unauthorized);
		stub.Enqueue(HttpStatusCode.Unauthorized, """{"message":"Not permitted"}""");
		using var client = TestClient.Create<RsClient>(stub);

		var thrown = await FluentActions.Awaiting(() => client.For<IProbe>().GetAsync("1", Ct)).Should().ThrowAsync<BeyondTrustApiException>();

		thrown.Which.Message.Should().Be("Not permitted");
		stub.AuthorityCalls.Should().HaveCount(2);
		stub.Calls.Should().HaveCount(2);
	}

	[Theory]
	[InlineData(typeof(EntitleClient))]
	[InlineData(typeof(PathfinderClient))]
	public async Task AStaticCredential_IsNotResentAfterA401(Type clientType)
	{
		var stub = new StubHandler();
		stub.Enqueue(HttpStatusCode.Unauthorized);
		using var client = TestClient.Create(clientType, stub);

		await FluentActions.Awaiting(() => client.For<IProbe>().GetAsync("1", Ct)).Should().ThrowAsync<BeyondTrustApiException>();

		stub.Calls.Should().ContainSingle();
	}

	[Fact]
	public async Task AStreamBody_IsNotResentAfterA401()
	{
		var stub = new StubHandler();
		stub.Enqueue(HttpStatusCode.Unauthorized);
		using var client = TestClient.Create<PraClient>(stub);

		using var response = await client.For<IProbe>().PostContentAsync(new StreamContent(new MemoryStream("x"u8.ToArray())), Ct);

		response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
		stub.Calls.Should().ContainSingle();
		stub.AuthorityCalls.Should().ContainSingle();
	}

	[Fact]
	public async Task ConcurrentRequests_ShareOneTokenRequest()
	{
		var tokenRequested = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		var handler = new DelegateHandler(async (request, ct) =>
		{
			if (request.RequestUri!.AbsolutePath == "/oauth2/token")
			{
				tokenRequested.TrySetResult();
				await release.Task.WaitAsync(ct);
				return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("""{"access_token":"shared","expires_in":3600}""") };
			}

			return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{}") };
		});
		using var client = TestClient.Create<PraClient>(handler);

		var first = client.For<IProbe>().GetAsync("1", Ct);
		await tokenRequested.Task.WaitAsync(Ct);
		var second = client.For<IProbe>().GetAsync("2", Ct);
		await Task.Delay(50, Ct);
		release.SetResult();
		await Task.WhenAll(first, second);

		handler.Requests.Count(r => r.RequestUri!.AbsolutePath == "/oauth2/token").Should().Be(1);
		handler.Authorizations.Where(a => a?.StartsWith("Bearer", StringComparison.Ordinal) == true).Should().Equal("Bearer shared", "Bearer shared");
	}

	[Fact]
	public async Task Invalidating_KeepsACredentialAnotherRequestAlreadyRenewed()
	{
		using var invoker = new HttpMessageInvoker(new StubHandler());
		using var authenticator = new ClientCredentialsAuthenticator(
			invoker,
			new ClientCredentialsGrant(new Uri("https://beyondtrust.test/oauth2/token"), "i", "s", ClientCredentialsStyle.BasicHeader, null, []),
			TimeProvider.System);
		using var request = new HttpRequestMessage();

		var stale = await authenticator.ApplyAsync(request, Ct);
		(await authenticator.InvalidateAsync(stale, Ct)).Should().BeTrue();
		authenticator.Current.Should().BeNull();
		var renewed = await authenticator.ApplyAsync(request, Ct);
		(await authenticator.InvalidateAsync(stale, Ct)).Should().BeTrue();

		authenticator.Current.Should().BeSameAs(renewed).And.NotBeSameAs(stale);
	}

	[Fact]
	public async Task PasswordSafe_SignOut_EndsTheSession_AndTheNextRequestSignsInAgain()
	{
		var stub = Ok(2);
		using var client = TestClient.Create<PasswordSafeClient>(stub);

		await client.SignOutAsync(Ct);
		stub.AuthorityCalls.Should().BeEmpty("there was no session to end");
		await client.For<IProbe>().GetAsync("1", Ct);
		await client.SignOutAsync(Ct);
		await client.For<IProbe>().GetAsync("2", Ct);

		stub.AuthorityCalls.Select(c => c.Uri.AbsolutePath).Should().Equal(
			"/BeyondTrust/api/public/v3/auth/signappin",
			"/BeyondTrust/api/public/v3/auth/signout",
			"/BeyondTrust/api/public/v3/auth/signappin");
		stub.AuthorityCalls[1].Header("Cookie").Should().Be(StubHandler.SessionCookie);
	}

	[Fact]
	public async Task PasswordSafe_SignIn_OpensTheSessionOnce()
	{
		var stub = new StubHandler();
		using var client = TestClient.Create<PasswordSafeClient>(stub);

		await client.SignInAsync(Ct);
		await client.SignInAsync(Ct);

		stub.AuthorityCalls.Should().ContainSingle().Which.ShouldBe(HttpMethod.Post, "/BeyondTrust/api/public/v3/auth/signappin");
		stub.Calls.Should().BeEmpty();
	}

	[Fact]
	public async Task PasswordSafe_OAuth_SignIn_ObtainsAToken()
	{
		var stub = new StubHandler();
		using var client = TestClient.Create<PasswordSafeClient>(stub, o => UseOAuth(o, null));

		await client.SignInAsync(Ct);

		stub.AuthorityCalls.Should().ContainSingle().Which.ShouldBe(
			HttpMethod.Post,
			"/BeyondTrust/api/public/v3/auth/connect/token",
			body: "grant_type=client_credentials&client_id=fake-client&client_secret=fake-secret",
			contentType: RecordedCallAssertions.Form);
	}

	[Fact]
	public async Task PasswordSafe_DisposeAsync_SignsOut_ThenDisposes()
	{
		var stub = Ok(1);
		var client = TestClient.Create<PasswordSafeClient>(stub);
		var probe = client.For<IProbe>();
		await probe.GetAsync("1", Ct);

		await client.DisposeAsync();

		stub.AuthorityCalls.Last().Uri.AbsolutePath.Should().EndWith("/auth/signout");
		await FluentActions.Awaiting(() => probe.GetAsync("2", Ct)).Should().ThrowAsync<ObjectDisposedException>();
	}

	[Fact]
	public async Task PasswordSafe_OAuth_HasNoSessionToSignOutOf()
	{
		var stub = Ok(1);
		var client = TestClient.Create<PasswordSafeClient>(stub, o => UseOAuth(o, null));
		await client.For<IProbe>().GetAsync("1", Ct);

		await client.SignOutAsync(Ct);
		await client.DisposeAsync();

		stub.AuthorityCalls.Should().ContainSingle().Which.Uri.AbsolutePath.Should().EndWith("/auth/connect/token");
	}

	public static TheoryData<Exception> Unreachable => [new HttpRequestException("refused"), new TimeoutException("slow")];

	[Theory]
	[MemberData(nameof(Unreachable))]
	public async Task PasswordSafe_SignOut_IgnoresAnUnreachableServer(Exception failure)
	{
		using var client = TestClient.Create<PasswordSafeClient>(SigningOutFails(failure));
		await client.For<IProbe>().GetAsync("1", Ct);

		await FluentActions.Awaiting(() => client.SignOutAsync(Ct)).Should().NotThrowAsync();
	}

	[Fact]
	public async Task PasswordSafe_SignOut_RaisesOtherFailures()
	{
		using var client = TestClient.Create<PasswordSafeClient>(SigningOutFails(new InvalidOperationException("bug")));
		await client.For<IProbe>().GetAsync("1", Ct);

		await FluentActions.Awaiting(() => client.SignOutAsync(Ct)).Should().ThrowAsync<InvalidOperationException>();
	}

	private static DelegateHandler SigningOutFails(Exception failure)
		=> new((request, _) =>
		{
			var path = request.RequestUri!.AbsolutePath;
			if (path.EndsWith("/auth/signout", StringComparison.Ordinal))
			{
				throw failure;
			}

			var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{}") };
			if (path.EndsWith("/auth/signappin", StringComparison.Ordinal))
			{
				response.Headers.Add("Set-Cookie", StubHandler.SessionCookie);
			}

			return Task.FromResult(response);
		});
}
