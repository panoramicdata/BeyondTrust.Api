using System.Text;
using System.Text.Json;
using BeyondTrust.Api.Rs.Models;

namespace BeyondTrust.Api.Rs.RealTime;

/// <summary>
/// The real-time state protocol over a socket: newline-terminated JSON messages (one may span several socket messages),
/// the authenticate and subscribe handshake, then model updates.
/// </summary>
/// <param name="socket">The connected socket.</param>
internal sealed class RealTimeStateProtocol(IRealTimeSocket socket)
{
	private readonly StringBuilder _pending = new();
	private readonly Queue<string> _lines = new();

	/// <summary>Authenticates with <paramref name="token"/>, subscribes to <paramref name="tables"/> (all when empty), and returns the appliance's time.</summary>
	public async Task<DateTimeOffset?> HandshakeAsync(string token, IReadOnlyList<string> tables, CancellationToken cancellationToken)
	{
		await SendAsync(new HandshakeMessage("authenticate") { Credentials = new Credentials(token) }, cancellationToken).ConfigureAwait(false);
		await ExpectAsync("authenticate_response", cancellationToken).ConfigureAwait(false);
		var subscribe = new HandshakeMessage("subscribe") { Tables = tables.Count == 0 ? "all" : tables };
		await SendAsync(subscribe, cancellationToken).ConfigureAwait(false);
		var response = await ExpectAsync("subscribe_response", cancellationToken).ConfigureAwait(false);
		return response.Timestamp is { } seconds ? DateTimeOffset.FromUnixTimeSeconds(seconds) : null;
	}

	/// <summary>The next message, or <see langword="null"/> when the server closed the socket.</summary>
	public async Task<string?> ReceiveLineAsync(CancellationToken cancellationToken)
	{
		while (_lines.Count == 0)
		{
			if (await socket.ReceiveAsync(cancellationToken).ConfigureAwait(false) is not { } chunk)
			{
				return null;
			}

			_pending.Append(chunk);
			SplitLines();
		}

		return _lines.Dequeue();
	}

	private Task SendAsync(HandshakeMessage message, CancellationToken cancellationToken)
		=> socket.SendAsync(JsonSerializer.Serialize(message, BeyondTrustJson.Options) + "\n", cancellationToken);

	private async Task<HandshakeResponse> ExpectAsync(string type, CancellationToken cancellationToken)
	{
		var line = await ReceiveLineAsync(cancellationToken).ConfigureAwait(false)
			?? throw new RealTimeStateException($"The appliance closed the connection before its {type}.");
		var response = Parse(line);
		if (response.Type != type)
		{
			throw new RealTimeStateException($"Expected {type} from the appliance but received {response.Type ?? "a message without a type"}.");
		}

		return response.Success
			? response
			: throw new RealTimeStateException($"The appliance refused the request ({type}): {response.Reason ?? "no reason given"}.");
	}

	private static HandshakeResponse Parse(string line)
	{
		try
		{
			return JsonSerializer.Deserialize<HandshakeResponse>(line, BeyondTrustJson.Options)
				?? throw new RealTimeStateException("The appliance sent null.");
		}
		catch (JsonException exception)
		{
			throw new RealTimeStateException("The appliance sent a message that is not JSON.", exception);
		}
	}

	private void SplitLines()
	{
		var text = _pending.ToString();
		var start = 0;
		int end;
		while ((end = text.IndexOf('\n', start)) >= 0)
		{
			var line = text[start..end].Trim();
			if (line.Length > 0)
			{
				_lines.Enqueue(line);
			}

			start = end + 1;
		}

		_pending.Clear().Append(text, start, text.Length - start);
	}

	private sealed record Credentials(string BearerToken);

	private sealed record HandshakeMessage(string Type)
	{
		public Credentials? Credentials { get; init; }

		public object? Tables { get; init; }
	}

	private sealed record HandshakeResponse(string? Type, bool Success, string? Reason, long? Timestamp);
}
