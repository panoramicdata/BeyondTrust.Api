namespace BeyondTrust.Api.Authentication;

/// <summary>Adds a client's credentials to each request, and renews them when the server rejects them.</summary>
internal abstract class BeyondTrustAuthenticator : IDisposable
{
	/// <summary>
	/// Adds the credentials to <paramref name="request"/> and returns a marker for the credential applied, which
	/// <see cref="InvalidateAsync"/> is later given when the server rejects it.
	/// </summary>
	public abstract ValueTask<object?> ApplyAsync(HttpRequestMessage request, CancellationToken cancellationToken);

	/// <summary>
	/// Called after a 401 for a request sent with the credential <paramref name="applied"/>; returns whether a renewed
	/// credential could succeed, so the request is worth sending once more.
	/// </summary>
	public virtual ValueTask<bool> InvalidateAsync(object? applied, CancellationToken cancellationToken) => ValueTask.FromResult(false);

	/// <inheritdoc />
	public void Dispose()
	{
		Dispose(true);
		GC.SuppressFinalize(this);
	}

	/// <summary>Releases resources held by a derived authenticator.</summary>
	protected virtual void Dispose(bool disposing)
	{
	}
}
