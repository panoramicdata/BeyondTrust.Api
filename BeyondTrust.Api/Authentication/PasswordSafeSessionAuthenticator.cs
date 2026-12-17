namespace BeyondTrust.Api.Authentication;

/// <summary>
/// Authenticates to Password Safe with an API key: signs in once (<c>POST Auth/SignAppIn</c> with a <c>PS-Auth</c>
/// <c>Authorization</c> header), then sends the session cookie on every request, signing in again after a 401 (sessions
/// expire after 20 minutes idle).
/// </summary>
/// <param name="sender">Sends the sign-in and sign-out requests (through the retry handler).</param>
/// <param name="baseAddress">The client's base address.</param>
/// <param name="psAuth">The full <c>PS-Auth key=...; runas=...;</c> header value.</param>
/// <param name="timeProvider">The clock (sessions have no fixed expiry).</param>
internal sealed class PasswordSafeSessionAuthenticator(HttpMessageInvoker sender, Uri baseAddress, string psAuth, TimeProvider timeProvider)
	: CachedCredentialAuthenticator(timeProvider)
{
	/// <summary>The sign-in path, relative to the base address.</summary>
	internal const string SignInPath = "api/public/v3/auth/signappin";

	/// <summary>The sign-out path, relative to the base address.</summary>
	internal const string SignOutPath = "api/public/v3/auth/signout";

	/// <summary>Ends the current session, if there is one. Failures are ignored: the session then expires on its own.</summary>
	public async Task SignOutAsync(CancellationToken cancellationToken)
	{
		if (Current is not { } session)
		{
			return;
		}

		Forget();
		using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(baseAddress, SignOutPath));
		Apply(request, session.Value);
		try
		{
			using var response = await sender.SendAsync(request, cancellationToken).ConfigureAwait(false);
		}
		catch (Exception exception) when (exception is HttpRequestException or TimeoutException)
		{
			// Best effort: an unreachable server has nothing to sign out of.
		}
	}

	/// <inheritdoc />
	protected override async Task<Credential> AcquireAsync(CancellationToken cancellationToken)
	{
		using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(baseAddress, SignInPath));
		HeaderWriter.Set(request, [new("Authorization", psAuth)]);
		using var response = await sender.SendAsync(request, cancellationToken).ConfigureAwait(false);
		if (await BeyondTrustErrorMapper.CreateAsync(response).ConfigureAwait(false) is { } error)
		{
			throw error;
		}

		return new Credential(CookieHeader(response), null);
	}

	/// <inheritdoc />
	protected override void Apply(HttpRequestMessage request, string value) => HeaderWriter.Set(request, [new("Cookie", value)]);

	/// <summary>The <c>Cookie</c> header that returns every cookie <paramref name="response"/> set.</summary>
	internal static string CookieHeader(HttpResponseMessage response)
	{
		var cookies = response.Headers.TryGetValues("Set-Cookie", out var values)
			? values.Select(v => v.Split(';', 2)[0].Trim()).Where(c => c.Contains('=', StringComparison.Ordinal)).ToList()
			: [];
		return cookies.Count > 0
			? string.Join("; ", cookies)
			: throw new InvalidOperationException("Password Safe signed in but set no session cookie.");
	}
}
