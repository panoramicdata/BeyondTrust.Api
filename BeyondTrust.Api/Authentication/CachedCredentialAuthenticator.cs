namespace BeyondTrust.Api.Authentication;

/// <summary>A credential obtained from the server (an access token or a session cookie) and when it expires, if known.</summary>
/// <param name="Value">The token or cookie text.</param>
/// <param name="ExpiresAt">When the server stops accepting it, or <see langword="null"/> when it did not say.</param>
internal sealed record Credential(string Value, DateTimeOffset? ExpiresAt);

/// <summary>
/// Obtains a credential on first use, shares it between concurrent requests, renews it a minute before it expires, and
/// drops it when the server rejects it so the next request obtains a fresh one.
/// </summary>
/// <param name="timeProvider">The clock expiry is judged by.</param>
internal abstract class CachedCredentialAuthenticator(TimeProvider timeProvider) : BeyondTrustAuthenticator
{
	/// <summary>How long before its expiry a credential is renewed, so it does not lapse in flight.</summary>
	internal static readonly TimeSpan RenewalMargin = TimeSpan.FromMinutes(1);

	private readonly SemaphoreSlim _lock = new(1, 1);
	private Credential? _current;

	/// <summary>The credential in use, or <see langword="null"/> before the first request or after it was dropped.</summary>
	internal Credential? Current => Volatile.Read(ref _current);

	/// <inheritdoc />
	public override async ValueTask<object?> ApplyAsync(HttpRequestMessage request, CancellationToken cancellationToken)
	{
		var credential = await CurrentAsync(cancellationToken).ConfigureAwait(false);
		Apply(request, credential.Value);
		return credential;
	}

	/// <inheritdoc />
	public override async ValueTask<bool> InvalidateAsync(object? applied, CancellationToken cancellationToken)
	{
		await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
		try
		{
			// Another request may already have replaced it: keep the newer credential.
			if (ReferenceEquals(_current, applied))
			{
				Volatile.Write(ref _current, null);
			}

			return true;
		}
		finally
		{
			_lock.Release();
		}
	}

	/// <summary>The current credential's value, obtaining one first if needed.</summary>
	public async Task<string> GetValueAsync(CancellationToken cancellationToken)
		=> (await CurrentAsync(cancellationToken).ConfigureAwait(false)).Value;

	/// <summary>Obtains a new credential from the server.</summary>
	protected abstract Task<Credential> AcquireAsync(CancellationToken cancellationToken);

	/// <summary>Adds <paramref name="value"/> to <paramref name="request"/>.</summary>
	protected abstract void Apply(HttpRequestMessage request, string value);

	/// <summary>Forgets the credential, so the next request obtains a new one.</summary>
	protected void Forget() => Volatile.Write(ref _current, null);

	/// <inheritdoc />
	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			_lock.Dispose();
		}

		base.Dispose(disposing);
	}

	private async Task<Credential> CurrentAsync(CancellationToken cancellationToken)
	{
		if (Current is { } current && !IsExpiring(current))
		{
			return current;
		}

		await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
		try
		{
			if (_current is { } shared && !IsExpiring(shared))
			{
				return shared;
			}

			var acquired = await AcquireAsync(cancellationToken).ConfigureAwait(false);
			Volatile.Write(ref _current, acquired);
			return acquired;
		}
		finally
		{
			_lock.Release();
		}
	}

	private bool IsExpiring(Credential credential)
		=> credential.ExpiresAt is { } expiresAt && timeProvider.GetUtcNow() >= expiresAt - RenewalMargin;
}
