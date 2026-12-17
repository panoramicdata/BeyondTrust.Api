using System.Runtime.CompilerServices;
using System.Text.Json;
using BeyondTrust.Api.Rs.Models;
using BeyondTrust.Api.Rs.RealTime;

namespace BeyondTrust.Api;

/// <summary>
/// A connection to the Remote Support real-time state API (a web socket at <c>wss://host/nw</c>): after
/// <see cref="ConnectAsync(RsClientOptions, IReadOnlyList{string}, CancellationToken)"/> authenticates and subscribes, the
/// appliance sends a full copy of the subscribed tables, then every change, which <see cref="ReadUpdatesAsync"/> yields.
/// </summary>
/// <remarks>
/// The API account needs the real-time state permission. An appliance serves at most thirty connected integrations, and
/// disconnects one that falls too far behind, so read the updates promptly. Dispose to close the socket.
/// </remarks>
public sealed class RsRealTimeStateClient : IAsyncDisposable
{
	private readonly IRealTimeSocket _socket;
	private readonly RealTimeStateProtocol _protocol;

	internal RsRealTimeStateClient(IRealTimeSocket socket, RealTimeStateProtocol protocol, DateTimeOffset? serverTime)
	{
		_socket = socket;
		_protocol = protocol;
		ServerTime = serverTime;
	}

	/// <summary>The appliance's clock when the subscription began, for correcting a skewed local clock.</summary>
	public DateTimeOffset? ServerTime { get; }

	/// <summary>
	/// Obtains an OAuth token with <paramref name="options"/>, connects, authenticates and subscribes to
	/// <paramref name="tables"/> (every table when empty).
	/// </summary>
	/// <param name="options">The Remote Support connection options.</param>
	/// <param name="tables">The tables to subscribe to, such as <c>customer_client</c>; empty for all.</param>
	/// <param name="cancellationToken">Cancels the connection.</param>
	/// <exception cref="RealTimeStateException">The appliance refused the credentials or the subscription.</exception>
	public static Task<RsRealTimeStateClient> ConnectAsync(RsClientOptions options, IReadOnlyList<string> tables, CancellationToken cancellationToken)
		=> ConnectAsync(options, tables, new ClientWebSocketConnector(options), null, cancellationToken);

	internal static async Task<RsRealTimeStateClient> ConnectAsync(
		RsClientOptions options,
		IReadOnlyList<string> tables,
		IRealTimeSocketConnector connector,
		HttpMessageHandler? innerHandler,
		CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(tables);
		string token;
		Uri socketUri;
		using (var rest = innerHandler is null ? new RsClient(options) : new RsClient(options, innerHandler))
		{
			token = await rest.GetAccessTokenAsync(cancellationToken).ConfigureAwait(false);
			socketUri = SocketUri(rest.BaseAddress);
		}

		var socket = await connector.ConnectAsync(socketUri, cancellationToken).ConfigureAwait(false);
		var ready = false;
		try
		{
			var protocol = new RealTimeStateProtocol(socket);
			var serverTime = await protocol.HandshakeAsync(token, tables, cancellationToken).ConfigureAwait(false);
			ready = true;
			return new RsRealTimeStateClient(socket, protocol, serverTime);
		}
		finally
		{
			if (!ready)
			{
				await socket.DisposeAsync().ConfigureAwait(false);
			}
		}
	}

	/// <summary>Yields each message the appliance sends, until it closes the connection.</summary>
	/// <param name="cancellationToken">Stops reading.</param>
	/// <exception cref="RealTimeStateException">The appliance sent a message that is not JSON.</exception>
	public async IAsyncEnumerable<RealTimeStateUpdate> ReadUpdatesAsync([EnumeratorCancellation] CancellationToken cancellationToken)
	{
		while (await _protocol.ReceiveLineAsync(cancellationToken).ConfigureAwait(false) is { } line)
		{
			yield return ParseUpdate(line);
		}
	}

	/// <inheritdoc />
	public ValueTask DisposeAsync() => _socket.DisposeAsync();

	/// <summary>The web socket address on the appliance at <paramref name="baseAddress"/>: <c>wss</c> (or <c>ws</c> for http), path <c>nw</c>.</summary>
	internal static Uri SocketUri(Uri baseAddress)
		=> new UriBuilder(new Uri(baseAddress, "nw")) { Scheme = baseAddress.Scheme == Uri.UriSchemeHttp ? "ws" : "wss" }.Uri;

	internal static RealTimeStateUpdate ParseUpdate(string line)
	{
		try
		{
			return JsonSerializer.Deserialize<RealTimeStateUpdate>(line, BeyondTrustJson.Options)
				?? throw new RealTimeStateException("The appliance sent null.");
		}
		catch (JsonException exception)
		{
			throw new RealTimeStateException("The appliance sent a message that is not valid model JSON.", exception);
		}
	}
}
