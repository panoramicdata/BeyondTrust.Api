using System.Text.Json;
using BeyondTrust.Api.Authentication;
using BeyondTrust.Api.ReadOnly;

namespace BeyondTrust.Api;

/// <summary>
/// The options PRA and RS share (Secure Remote Access): the appliance or cloud site URL, such as
/// <c>https://access.example.com/</c>, and an API account's OAuth client id and secret (/login, Management, API
/// Configuration). Tokens come from <c>oauth2/token</c> and last an hour; the client renews them.
/// </summary>
public abstract class SraClientOptions : BeyondTrustOAuthClientOptions
{
	private protected SraClientOptions()
	{
	}

	/// <inheritdoc />
	private protected override string TokenPath => "oauth2/token";

	/// <inheritdoc />
	private protected override ClientCredentialsStyle CredentialsStyle => ClientCredentialsStyle.BasicHeader;

	internal override JsonSerializerOptions JsonOptions => BeyondTrustJson.Options;

	internal override bool IsReadOnlyPost(string relativePath) => ReadOnlyRouteTable.Sra.IsReadOnlyPost(relativePath);

	internal override bool IsSideEffectGet(string relativePath) => ReadOnlyRouteTable.Sra.IsSideEffectGet(relativePath);
}

/// <summary>Configuration for <see cref="PraClient"/>, BeyondTrust Privileged Remote Access.</summary>
public sealed class PraClientOptions : SraClientOptions;

/// <summary>Configuration for <see cref="RsClient"/> and <see cref="RsRealTimeStateClient"/>, BeyondTrust Remote Support.</summary>
public sealed class RsClientOptions : SraClientOptions;
