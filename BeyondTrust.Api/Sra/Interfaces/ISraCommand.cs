using Refit;
using BeyondTrust.Api.Sra.Models;

namespace BeyondTrust.Api.Sra.Interfaces;

/// <summary>The Command API (v2, JSON) PRA and RS share: API metadata, appliance health, connected clients, sessions and users.</summary>
public interface ISraCommand
{
	/// <summary>Returns the Command API version, the latest versions of the other APIs, and the API account's permissions.</summary>
	/// <param name="cancellationToken">Cancels the request.</param>
	[Get("api/command/v2/info")]
	Task<CommandApiInfo> GetInfoAsync(CancellationToken cancellationToken);

	/// <summary>
	/// Returns the appliance's health and failover status. The appliance may return a cached result when asked more than
	/// once a minute; an unhealthy appliance answers 500, raised as <see cref="BeyondTrustApiException"/>.
	/// </summary>
	/// <param name="cancellationToken">Cancels the request.</param>
	[Get("api/command/v2/health")]
	Task<ApplianceHealth> GetHealthAsync(CancellationToken cancellationToken);
}
