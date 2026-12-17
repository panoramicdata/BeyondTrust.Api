namespace BeyondTrust.Api.Authentication;

/// <summary>Adds fixed headers (a bearer token, say) to every request, replacing any value already set.</summary>
/// <param name="headers">The headers, copied at construction.</param>
internal sealed class StaticHeaderAuthenticator(IReadOnlyList<KeyValuePair<string, string>> headers) : BeyondTrustAuthenticator
{
	private readonly KeyValuePair<string, string>[] _headers = [.. headers];

	/// <inheritdoc />
	public override ValueTask<object?> ApplyAsync(HttpRequestMessage request, CancellationToken cancellationToken)
	{
		HeaderWriter.Set(request, _headers);
		return ValueTask.FromResult<object?>(null);
	}
}
