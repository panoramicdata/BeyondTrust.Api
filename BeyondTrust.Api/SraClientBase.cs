namespace BeyondTrust.Api;

/// <summary>
/// The endpoints BeyondTrust Privileged Remote Access (<see cref="PraClient"/>) and Remote Support (<see cref="RsClient"/>)
/// share: the Secure Remote Access appliance APIs. Each group of endpoints is a property, created on first use.
/// </summary>
/// <remarks>
/// Authenticates with an API account's OAuth client credentials (<see cref="SraClientOptions"/>). The appliance allows 20
/// requests a second; a 429 is retried after its <c>Retry-After</c>. See <see cref="BeyondTrustClientBase"/>.
/// </remarks>
public abstract partial class SraClientBase : BeyondTrustClientBase
{
	private protected SraClientBase(SraClientOptions options, HttpMessageHandler innerHandler) : base(options, innerHandler)
	{
	}

	/// <summary>A current OAuth access token, obtaining one first if needed (the real-time state API authenticates with it).</summary>
	internal Task<string> GetAccessTokenAsync(CancellationToken cancellationToken)
		=> ((Authentication.CachedCredentialAuthenticator)Authenticator).GetValueAsync(cancellationToken);
}
