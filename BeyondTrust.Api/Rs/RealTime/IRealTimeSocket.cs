namespace BeyondTrust.Api.Rs.RealTime;

/// <summary>A connected real-time state web socket, as text messages.</summary>
internal interface IRealTimeSocket : IAsyncDisposable
{
	/// <summary>Sends <paramref name="text"/> as one text message.</summary>
	Task SendAsync(string text, CancellationToken cancellationToken);

	/// <summary>Receives one whole message as text, or <see langword="null"/> when the server closed the socket.</summary>
	Task<string?> ReceiveAsync(CancellationToken cancellationToken);
}

/// <summary>Opens real-time state web sockets.</summary>
internal interface IRealTimeSocketConnector
{
	/// <summary>Connects to <paramref name="uri"/> with the real-time state sub-protocol.</summary>
	Task<IRealTimeSocket> ConnectAsync(Uri uri, CancellationToken cancellationToken);
}
