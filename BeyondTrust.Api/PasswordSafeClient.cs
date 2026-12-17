using BeyondTrust.Api.Authentication;

namespace BeyondTrust.Api;

/// <summary>
/// Client for the BeyondInsight and Password Safe public API (v3). Each group of endpoints is a property, created on first
/// use.
/// </summary>
/// <remarks>
/// Authenticates as described on <see cref="PasswordSafeClientOptions"/>. With an API key the client signs in on first use
/// and keeps the session; <see cref="DisposeAsync"/> (or <see cref="SignOutAsync"/>) ends it, while
/// <see cref="BeyondTrustClientBase.Dispose()"/> leaves it to expire. Retries, read-only mode and errors are described on
/// <see cref="BeyondTrustClientBase"/>.
/// </remarks>
public sealed partial class PasswordSafeClient : BeyondTrustClientBase, IAsyncDisposable
{
	/// <summary>Creates a client.</summary>
	/// <param name="options">Connection options.</param>
	public PasswordSafeClient(PasswordSafeClientOptions options) : base(options, BeyondTrustTransport.Create(Validated(options)))
	{
	}

	/// <summary>
	/// Creates a client that sends requests through <paramref name="innerHandler"/> (for example a proxy-aware or
	/// instrumented handler). The client takes ownership of the handler and disposes it. Certificate options are ignored:
	/// configure certificate validation on the handler instead.
	/// </summary>
	/// <param name="options">Connection options.</param>
	/// <param name="innerHandler">The handler that sends requests to the network.</param>
	public PasswordSafeClient(PasswordSafeClientOptions options, HttpMessageHandler innerHandler) : base(options, innerHandler)
	{
	}

	/// <summary>
	/// Signs in now rather than on the first request, so bad credentials surface at once: with an API key, opens the
	/// session (<c>POST api/public/v3/auth/signappin</c>); with OAuth, obtains a token
	/// (<c>POST api/public/v3/auth/connect/token</c>). Does nothing when already signed in.
	/// </summary>
	/// <param name="cancellationToken">Cancels the sign-in.</param>
	/// <exception cref="BeyondTrustApiException">Password Safe refused the credentials.</exception>
	public Task SignInAsync(CancellationToken cancellationToken)
		=> ((CachedCredentialAuthenticator)Authenticator).GetValueAsync(cancellationToken);

	/// <summary>
	/// Ends the API-key session (<c>POST api/public/v3/auth/signout</c>), if one is open (a failure to reach the server is ignored, since the session then expires on
	/// its own). The next request signs in again. Does nothing with OAuth.
	/// </summary>
	/// <param name="cancellationToken">Cancels the sign-out.</param>
	public Task SignOutAsync(CancellationToken cancellationToken)
		=> Authenticator is PasswordSafeSessionAuthenticator session ? session.SignOutAsync(cancellationToken) : Task.CompletedTask;

	/// <summary>Signs out (see <see cref="SignOutAsync"/>), then disposes the client.</summary>
	public async ValueTask DisposeAsync()
	{
		await SignOutAsync(CancellationToken.None).ConfigureAwait(false);
		Dispose();
	}
}
