using System.Text.Json;
using BeyondTrust.Api.Authentication;

namespace BeyondTrust.Api;

/// <summary>
/// The options of a client of the Pathfinder platform (<c>https://api.beyondtrust.io</c>), which authenticates with a
/// personal access token (or JWT) sent as a bearer token: <see cref="PathfinderClientOptions"/> and the site-scoped
/// <see cref="PathfinderSiteClientOptions"/>.
/// </summary>
public abstract class PathfinderTokenClientOptions : BeyondTrustClientOptions
{
	/// <summary>The Pathfinder API host.</summary>
	public static string DefaultApiHost { get; } = "https://api.beyondtrust.io/";

	private protected PathfinderTokenClientOptions()
	{
	}

	/// <summary>The personal access token (or JWT).</summary>
	public string? AccessToken { get; set; }

	/// <summary>The API's path below the host, ending in <c>/</c>.</summary>
	private protected abstract string ApiPath { get; }

	/// <inheritdoc />
	private protected override string DefaultBaseUrl => DefaultApiHost + ApiPath;

	internal override JsonSerializerOptions JsonOptions => BeyondTrustJson.CamelCaseOptions;

	internal override BeyondTrustAuthenticator CreateAuthenticator(HttpMessageInvoker sender, Uri baseAddress)
		=> new StaticHeaderAuthenticator([new("Authorization", "Bearer " + AccessToken)]);

	private protected override void ValidateCredentials() => Require(AccessToken, nameof(AccessToken));
}

/// <summary>
/// The options of a Pathfinder client scoped to one site: <see cref="EpmLinuxClientOptions"/>,
/// <see cref="InsightsClientOptions"/> and <see cref="WorkloadCredentialsClientOptions"/>. The base URL is built from
/// <see cref="SiteId"/> unless <see cref="BeyondTrustClientOptions.BaseUrl"/> is set.
/// </summary>
public abstract class PathfinderSiteClientOptions : PathfinderTokenClientOptions
{
	private protected PathfinderSiteClientOptions()
	{
	}

	/// <summary>The site id (shown on the Pathfinder Status page). Required unless <see cref="BeyondTrustClientOptions.BaseUrl"/> is set.</summary>
	public string? SiteId { get; set; }

	/// <summary>The site id escaped as one path segment.</summary>
	private protected string EscapedSiteId => Uri.EscapeDataString(SiteId ?? string.Empty);

	private protected override void ValidateCredentials()
	{
		base.ValidateCredentials();
		if (string.IsNullOrWhiteSpace(BaseUrl))
		{
			Require(SiteId, nameof(SiteId));
		}
	}
}
