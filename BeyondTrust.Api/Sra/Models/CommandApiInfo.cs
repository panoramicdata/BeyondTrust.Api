using System.Text.Json.Serialization;

namespace BeyondTrust.Api.Sra.Models;

/// <summary>Command API metadata: API versions and the calling API account's permissions.</summary>
public sealed class CommandApiInfo
{
	/// <summary>
	/// The API account's permissions, keyed by name (such as <c>perm_command</c> or <c>perm_reporting_session</c>), each
	/// with its level as text (such as <c>full_access</c> or <c>deny</c>).
	/// </summary>
	[JsonPropertyName("permissions")]
	public IReadOnlyDictionary<string, string> Permissions { get; init; } = new Dictionary<string, string>();

	/// <summary>The appliance's current time.</summary>
	[JsonPropertyName("current_time")]
	public DateTimeOffset? CurrentTime { get; init; }

	/// <summary>The version of the Command API that answered.</summary>
	[JsonPropertyName("command_api_version")]
	public string? CommandApiVersion { get; init; }

	/// <summary>The latest Configuration API version the appliance supports.</summary>
	[JsonPropertyName("config_api_version")]
	public string? ConfigApiVersion { get; init; }

	/// <summary>The latest Reporting API version the appliance supports.</summary>
	[JsonPropertyName("reporting_api_version")]
	public string? ReportingApiVersion { get; init; }

	/// <summary>The latest Backup API version the appliance supports.</summary>
	[JsonPropertyName("backup_api_version")]
	public string? BackupApiVersion { get; init; }

	/// <summary>The appliance's product.</summary>
	[JsonPropertyName("product")]
	public SraProduct Product { get; init; }
}
