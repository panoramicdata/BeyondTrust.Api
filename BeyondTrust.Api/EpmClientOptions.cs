using System.Text.Json;
using BeyondTrust.Api.Authentication;
using BeyondTrust.Api.ReadOnly;

namespace BeyondTrust.Api;

/// <summary>
/// Configuration for <see cref="EpmClient"/>, the Endpoint Privilege Management for Windows and Mac management API. Set
/// <see cref="BeyondTrustClientOptions.BaseUrl"/> to the tenant's API base, such as
/// <c>https://example-services.pm.beyondtrustcloud.com/management-api/</c>, and the API account's client id and secret
/// (Configuration, API Settings). Tokens come from <c>/oauth/connect/token</c> on the same host.
/// </summary>
public sealed class EpmClientOptions : BeyondTrustOAuthClientOptions
{
	/// <summary>The scope every management API token needs.</summary>
	public static string ManagementScope { get; } = "urn:management:api";

	/// <summary>The scope requested with each token.</summary>
	public string Scope { get; set; } = ManagementScope;

	/// <inheritdoc />
	private protected override string TokenPath => "/oauth/connect/token";

	/// <inheritdoc />
	private protected override ClientCredentialsStyle CredentialsStyle => ClientCredentialsStyle.FormBody;

	/// <inheritdoc />
	private protected override string RequestedScope => Scope;

	internal override JsonSerializerOptions JsonOptions => BeyondTrustJson.CamelCaseOptions;

	internal override bool IsReadOnlyPost(string relativePath) => ReadOnlyRouteTable.Epm.IsReadOnlyPost(relativePath);

	internal override bool IsSideEffectGet(string relativePath) => ReadOnlyRouteTable.Epm.IsSideEffectGet(relativePath);

	private protected override void ValidateCredentials()
	{
		base.ValidateCredentials();
		Require(Scope, nameof(Scope));
	}
}
