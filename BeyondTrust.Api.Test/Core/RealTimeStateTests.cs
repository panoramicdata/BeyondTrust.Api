using System.Net;
using BeyondTrust.Api.Rs.Models;
using BeyondTrust.Api.Rs.RealTime;

namespace BeyondTrust.Api.Test.Core;

/// <summary>The Remote Support real-time state client over a fake socket: handshake, framing and updates.</summary>
public class RealTimeStateTests
{
	private const string Authenticated = """{"type":"authenticate_response","success":true}""";

	private const string Subscribed = """{"type":"subscribe_response","success":true,"timestamp":1767225600}""";

	private static CancellationToken Ct => TestContext.Current.CancellationToken;

	/// <summary>A socket that receives the queued chunks (a <see langword="null"/> chunk, or none left, closes it).</summary>
	private sealed class FakeSocket(params string?[] chunks) : IRealTimeSocket
	{
		private readonly Queue<string?> _incoming = new(chunks);

		public List<string> Sent { get; } = [];

		public bool Disposed { get; private set; }

		public Task SendAsync(string text, CancellationToken cancellationToken)
		{
			cancellationToken.ThrowIfCancellationRequested();
			Sent.Add(text);
			return Task.CompletedTask;
		}

		public Task<string?> ReceiveAsync(CancellationToken cancellationToken)
		{
			cancellationToken.ThrowIfCancellationRequested();
			return Task.FromResult(_incoming.Count > 0 ? _incoming.Dequeue() : null);
		}

		public ValueTask DisposeAsync()
		{
			Disposed = true;
			return ValueTask.CompletedTask;
		}
	}

	private sealed class FakeConnector(FakeSocket socket) : IRealTimeSocketConnector
	{
		public Uri? Uri { get; private set; }

		public Task<IRealTimeSocket> ConnectAsync(Uri uri, CancellationToken cancellationToken)
		{
			cancellationToken.ThrowIfCancellationRequested();
			Uri = uri;
			return Task.FromResult<IRealTimeSocket>(socket);
		}
	}

	private static RsClientOptions Options(string baseUrl = TestClient.SraBaseUrl)
		=> new() { BaseUrl = baseUrl, ClientId = TestClient.ClientId, ClientSecret = TestClient.ClientSecret, MaxRetries = 0 };

	private static Task<RsRealTimeStateClient> OpenAsync(FakeSocket socket, IReadOnlyList<string>? tables = null, StubHandler? stub = null, FakeConnector? connector = null)
		=> RsRealTimeStateClient.ConnectAsync(Options(), tables ?? [], connector ?? new FakeConnector(socket), stub ?? new StubHandler(), Ct);

	[Fact]
	public async Task Connect_AuthenticatesWithAnOAuthToken_AndSubscribesToEveryTable()
	{
		var socket = new FakeSocket(Authenticated + "\n", Subscribed + "\n");
		var stub = new StubHandler();
		var connector = new FakeConnector(socket);

		await using var client = await OpenAsync(socket, stub: stub, connector: connector);

		connector.Uri.Should().Be(new Uri("wss://beyondtrust.test/nw"));
		stub.AuthorityCalls.Should().ContainSingle().Which.Uri.AbsolutePath.Should().Be("/oauth2/token");
		socket.Sent.Should().Equal(
			"""{"type":"authenticate","credentials":{"bearer_token":"fake-token"}}""" + "\n",
			"""{"type":"subscribe","tables":"all"}""" + "\n");
		client.ServerTime.Should().Be(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
	}

	[Fact]
	public async Task Connect_SubscribesToTheNamedTables_AndToleratesAMissingTimestamp()
	{
		var socket = new FakeSocket(Authenticated + "\n", """{"type":"subscribe_response","success":true}""" + "\n");

		await using var client = await OpenAsync(socket, ["customer_client", "support_session"]);

		socket.Sent[1].Should().Be("""{"type":"subscribe","tables":["customer_client","support_session"]}""" + "\n");
		client.ServerTime.Should().BeNull();
	}

	[Fact]
	public async Task Messages_AreSplitAtNewlines_WhateverTheSocketMessageBoundaries()
	{
		var socket = new FakeSocket(
			"""{"type":"authenticate_res""",
			"ponse\",\"success\":true}\n\n" + Subscribed + "\n{\"type\":\"truncate_model\"}\n{\"type\":",
			"\"model_update\",\"delete\":{\"customer_client\":[\"1\",\"2\"]}}\n",
			"   \n");

		await using var client = await OpenAsync(socket);
		var updates = new List<RealTimeStateUpdate>();
		await foreach (var update in client.ReadUpdatesAsync(Ct))
		{
			updates.Add(update);
		}

		updates.Select(u => u.Kind).Should().Equal(RealTimeStateUpdateKind.TruncateModel, RealTimeStateUpdateKind.ModelUpdate);
		updates[1].Deletes["customer_client"].Should().Equal("1", "2");
	}

	[Fact]
	public void ParseUpdate_ReadsInsertsUpdatesAndDeletes()
	{
		var update = RsRealTimeStateClient.ParseUpdate("""
			{"type":"model_update",
			 "insert":{"support_session":{"7":{"lsid":"abc","priority":2}}},
			 "update":{"customer_client":{"3":{"hostname":"pc-1"}}}}
			""");

		update.Type.Should().Be("model_update");
		update.Kind.Should().Be(RealTimeStateUpdateKind.ModelUpdate);
		update.Inserts["support_session"]["7"]["lsid"].GetString().Should().Be("abc");
		update.Inserts["support_session"]["7"]["priority"].GetInt32().Should().Be(2);
		update.Updates["customer_client"]["3"]["hostname"].GetString().Should().Be("pc-1");
		update.Deletes.Should().BeEmpty();
	}

	[Theory]
	[InlineData("""{"type":"something_new"}""")]
	[InlineData("{}")]
	public void ParseUpdate_AnUnknownMessage_IsKeptAsUnknown(string line)
	{
		var update = RsRealTimeStateClient.ParseUpdate(line);

		update.Kind.Should().Be(RealTimeStateUpdateKind.Unknown);
		update.Inserts.Should().BeEmpty();
		update.Updates.Should().BeEmpty();
	}

	[Theory]
	[InlineData("null", "The appliance sent null.")]
	[InlineData("{not json", "The appliance sent a message that is not valid model JSON.")]
	public void ParseUpdate_AMessageThatIsNotAModel_IsAProtocolError(string line, string message)
	{
		var act = () => RsRealTimeStateClient.ParseUpdate(line);

		act.Should().Throw<RealTimeStateException>().WithMessage(message);
	}

	public static TheoryData<string?[], string> FailedHandshakes => new()
	{
		{ [], "The appliance closed the connection before its authenticate_response." },
		{ [Authenticated + "\n"], "The appliance closed the connection before its subscribe_response." },
		{ ["""{"type":"subscribe_response","success":true}""" + "\n"], "Expected authenticate_response from the appliance but received subscribe_response." },
		{ ["""{"success":true}""" + "\n"], "Expected authenticate_response from the appliance but received a message without a type." },
		{ ["""{"type":"authenticate_response","success":false,"reason":"bad token"}""" + "\n"], "The appliance refused the request (authenticate_response): bad token." },
		{ [Authenticated + "\n", """{"type":"subscribe_response","success":false}""" + "\n"], "The appliance refused the request (subscribe_response): no reason given." },
		{ ["null\n"], "The appliance sent null." },
		{ ["<html>\n"], "The appliance sent a message that is not JSON." }
	};

	[Theory]
	[MemberData(nameof(FailedHandshakes))]
	public async Task AFailedHandshake_IsRaised_AndClosesTheSocket(string?[] chunks, string message)
	{
		var socket = new FakeSocket(chunks);

		var act = () => OpenAsync(socket);

		await act.Should().ThrowAsync<RealTimeStateException>().WithMessage(message);
		socket.Disposed.Should().BeTrue();
	}

	[Fact]
	public async Task ARefusedToken_IsRaisedBeforeConnecting()
	{
		var stub = new StubHandler { AnswersAuthority = false };
		stub.Enqueue(HttpStatusCode.Unauthorized, """{"error":"invalid_client"}""");
		var socket = new FakeSocket();
		var connector = new FakeConnector(socket);

		var act = () => OpenAsync(socket, stub: stub, connector: connector);

		await act.Should().ThrowAsync<BeyondTrustApiException>().WithMessage("invalid_client");
		connector.Uri.Should().BeNull();
	}

	[Fact]
	public async Task Dispose_ClosesTheSocket()
	{
		var socket = new FakeSocket(Authenticated + "\n", Subscribed + "\n");
		var client = await OpenAsync(socket);

		await client.DisposeAsync();

		socket.Disposed.Should().BeTrue();
	}

	[Fact]
	public async Task Connect_RequiresTables()
	{
		var act = () => RsRealTimeStateClient.ConnectAsync(Options(), null!, Ct);

		(await act.Should().ThrowAsync<ArgumentNullException>()).Which.ParamName.Should().Be("tables");
	}

	[Fact]
	public async Task Connect_OverTheNetwork_ObtainsTheTokenFirst()
	{
		// Nothing listens on port 1, so the token request fails before any socket is opened.
		var act = () => RsRealTimeStateClient.ConnectAsync(Options("http://127.0.0.1:1/"), [], Ct);

		await act.Should().ThrowAsync<HttpRequestException>();
	}

	[Theory]
	[InlineData("https://support.example.test/", "wss://support.example.test/nw")]
	// Asserts the plain-http mapping a caller opts into with an http BaseUrl.
	[InlineData("http://support.example.test:8080/", "ws://support.example.test:8080/nw")] // nosemgrep
	[InlineData("https://proxy.test/rs/", "wss://proxy.test/rs/nw")]
	public void SocketUri_IsNwOnTheApplianceOverWebSocket(string baseAddress, string expected)
		=> RsRealTimeStateClient.SocketUri(new Uri(baseAddress)).Should().Be(new Uri(expected));

	[Fact]
	public void RealTimeStateException_CarriesItsCause()
	{
		var cause = new InvalidOperationException("x");

		new RealTimeStateException("m", cause).InnerException.Should().BeSameAs(cause);
	}
}
