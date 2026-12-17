using BeyondTrust.Api.Authentication;

namespace BeyondTrust.Api;

/// <summary>
/// The options of a client that authenticates with an OAuth 2.0 client credentials grant (an API account's client id and
/// secret): <see cref="PraClientOptions"/>, <see cref="RsClientOptions"/> and <see cref="EpmClientOptions"/>. The client
/// obtains a bearer token on first use and renews it before it expires.
/// </summary>
public abstract class BeyondTrustOAuthClientOptions : BeyondTrustClientOptions
{
	private protected BeyondTrustOAuthClientOptions()
	{
	}

	/// <summary>The OAuth client id of the API account.</summary>
	public string? ClientId { get; set; }

	/// <summary>The OAuth client secret of the API account.</summary>
	public string? ClientSecret { get; set; }

	/// <summary>The token endpoint, relative to the base URL (or rooted, from the host).</summary>
	private protected abstract string TokenPath { get; }

	/// <summary>How the id and secret are sent to the token endpoint.</summary>
	private protected abstract ClientCredentialsStyle CredentialsStyle { get; }

	/// <summary>The scope requested, or <see langword="null"/>.</summary>
	private protected virtual string? RequestedScope => null;

	/// <inheritdoc />
	private protected override string? DefaultBaseUrl => null;

	internal override BeyondTrustAuthenticator CreateAuthenticator(HttpMessageInvoker sender, Uri baseAddress)
		=> new ClientCredentialsAuthenticator(
			sender,
			new ClientCredentialsGrant(new Uri(baseAddress, TokenPath), ClientId!, ClientSecret!, CredentialsStyle, RequestedScope, []),
			TimeProvider);

	private protected override void ValidateCredentials()
	{
		Require(ClientId, nameof(ClientId));
		Require(ClientSecret, nameof(ClientSecret));
	}
}
