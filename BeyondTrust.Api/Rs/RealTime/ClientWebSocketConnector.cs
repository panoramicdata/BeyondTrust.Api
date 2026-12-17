using System.Diagnostics.CodeAnalysis;
using System.Net.WebSockets;
using System.Text;

namespace BeyondTrust.Api.Rs.RealTime;

/// <summary>Opens real-time state web sockets with <see cref="ClientWebSocket"/>, applying the options' certificate trust.</summary>
/// <param name="options">The client options.</param>
[ExcludeFromCodeCoverage(Justification = "A thin adapter over ClientWebSocket, which needs a live appliance; the protocol it carries is unit-tested through IRealTimeSocket.")]
internal sealed class ClientWebSocketConnector(BeyondTrustClientOptions options) : IRealTimeSocketConnector
{
	/// <summary>The sub-protocol, URL-encoded as the appliance requires ("ingredi state api").</summary>
	internal const string SubProtocol = "ingredi%20state%20api";

	/// <inheritdoc />
	public async Task<IRealTimeSocket> ConnectAsync(Uri uri, CancellationToken cancellationToken)
	{
		var socket = new ClientWebSocket();
		var connected = false;
		try
		{
			socket.Options.AddSubProtocol(SubProtocol);
			if (BeyondTrustTransport.CertificateCallback(options) is { } callback)
			{
				socket.Options.RemoteCertificateValidationCallback = (_, certificate, chain, errors)
					=> callback(BeyondTrustTransport.AsCertificate2(certificate), chain, errors);
			}

			await socket.ConnectAsync(uri, cancellationToken).ConfigureAwait(false);
			connected = true;
			return new Socket(socket);
		}
		finally
		{
			if (!connected)
			{
				socket.Dispose();
			}
		}
	}

	private sealed class Socket(ClientWebSocket socket) : IRealTimeSocket
	{
		public Task SendAsync(string text, CancellationToken cancellationToken)
			=> socket.SendAsync(Encoding.UTF8.GetBytes(text), WebSocketMessageType.Text, true, cancellationToken);

		public async Task<string?> ReceiveAsync(CancellationToken cancellationToken)
		{
			using var message = new MemoryStream();
			var buffer = new byte[16 * 1024];
			while (true)
			{
				var result = await socket.ReceiveAsync(buffer, cancellationToken).ConfigureAwait(false);
				if (result.MessageType == WebSocketMessageType.Close)
				{
					return null;
				}

				message.Write(buffer, 0, result.Count);
				if (result.EndOfMessage)
				{
					return Encoding.UTF8.GetString(message.GetBuffer(), 0, (int)message.Length);
				}
			}
		}

		public async ValueTask DisposeAsync()
		{
			try
			{
				if (socket.State == WebSocketState.Open)
				{
					await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, CancellationToken.None).ConfigureAwait(false);
				}
			}
			catch (WebSocketException)
			{
				// Already gone: nothing to close.
			}
			finally
			{
				socket.Dispose();
			}
		}
	}
}
