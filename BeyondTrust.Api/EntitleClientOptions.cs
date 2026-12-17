using System.Text.Json;
using BeyondTrust.Api.Authentication;
using BeyondTrust.Api.ReadOnly;

namespace BeyondTrust.Api;

/// <summary>The Entitle region a tenant is hosted in.</summary>
public enum EntitleRegion
{
	/// <summary><c>https://api.entitle.io/</c>.</summary>
	Default,

	/// <summary><c>https://api.us.entitle.io/</c>.</summary>
	UnitedStates,

	/// <summary><c>https://api.ca.entitle.io/</c>.</summary>
	Canada
}

/// <summary>Configuration for <see cref="EntitleClient"/>, the Entitle public API, authenticated with an API token.</summary>
public sealed class EntitleClientOptions : BeyondTrustClientOptions
{
	/// <summary>The Entitle API token (or a user token), sent as a bearer token.</summary>
	public string? ApiToken { get; set; }

	/// <summary>The region, which picks the default base URL. Ignored when <see cref="BeyondTrustClientOptions.BaseUrl"/> is set.</summary>
	public EntitleRegion Region { get; set; }

	/// <inheritdoc />
	private protected override string DefaultBaseUrl => Region switch
	{
		EntitleRegion.UnitedStates => "https://api.us.entitle.io/",
		EntitleRegion.Canada => "https://api.ca.entitle.io/",
		_ => "https://api.entitle.io/"
	};

	internal override JsonSerializerOptions JsonOptions => BeyondTrustJson.CamelCaseOptions;

	internal override BeyondTrustAuthenticator CreateAuthenticator(HttpMessageInvoker sender, Uri baseAddress)
		=> new StaticHeaderAuthenticator([new("Authorization", "Bearer " + ApiToken)]);

	internal override bool IsReadOnlyPost(string relativePath) => ReadOnlyRouteTable.Entitle.IsReadOnlyPost(relativePath);

	internal override bool IsSideEffectGet(string relativePath) => ReadOnlyRouteTable.Entitle.IsSideEffectGet(relativePath);

	private protected override void ValidateCredentials() => Require(ApiToken, nameof(ApiToken));
}
