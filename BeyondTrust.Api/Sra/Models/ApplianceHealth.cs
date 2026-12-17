using System.Text.Json.Serialization;

namespace BeyondTrust.Api.Sra.Models;

/// <summary>An appliance's health and failover status.</summary>
public sealed class ApplianceHealth
{
	/// <summary>The product version.</summary>
	[JsonPropertyName("version")]
	public string? Version { get; init; }

	/// <summary>The product build number.</summary>
	[JsonPropertyName("build")]
	public string? Build { get; init; }

	/// <summary>The appliance's host name.</summary>
	[JsonPropertyName("appliance_hostname")]
	public string? ApplianceHostname { get; init; }

	/// <summary>The appliance's GUID (32 hex digits).</summary>
	[JsonPropertyName("appliance_id")]
	public string? ApplianceId { get; init; }

	/// <summary>The appliance's role in a cluster (<see cref="SraClusterRole.Standalone"/> when not clustered).</summary>
	[JsonPropertyName("cluster_role")]
	public SraClusterRole ClusterRole { get; init; }

	/// <summary>The appliance's role in a failover pair (<see cref="SraFailoverRole.None"/> when failover is not configured).</summary>
	[JsonPropertyName("failover_role")]
	public SraFailoverRole FailoverRole { get; init; }

	/// <summary>The IP addresses shared between the primary and backup appliances; empty when none is enabled.</summary>
	[JsonPropertyName("enabled_shared_ips")]
	public IReadOnlyList<string> EnabledSharedIps { get; init; } = [];

	/// <summary>When the last data sync between the failover pair happened, on the primary; otherwise <see langword="null"/>.</summary>
	[JsonPropertyName("last_data_sync")]
	public DateTimeOffset? LastDataSync { get; init; }

	/// <summary>The status of the last data sync, on the primary; otherwise <see langword="null"/>.</summary>
	[JsonPropertyName("last_data_sync_status")]
	public string? LastDataSyncStatus { get; init; }

	/// <summary>The error message of an unhealthy appliance, when given.</summary>
	[JsonPropertyName("message")]
	public string? Message { get; init; }
}
