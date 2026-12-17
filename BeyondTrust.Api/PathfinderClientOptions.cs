using System.Text.Json;
using BeyondTrust.Api.ReadOnly;

namespace BeyondTrust.Api;

/// <summary>Configuration for <see cref="PathfinderClient"/>, the Pathfinder platform authentication API (<c>platform/auth</c>).</summary>
public sealed class PathfinderClientOptions : PathfinderTokenClientOptions
{
	/// <inheritdoc />
	private protected override string ApiPath => "platform/auth/";

	internal override bool IsReadOnlyPost(string relativePath) => ReadOnlyRouteTable.Pathfinder.IsReadOnlyPost(relativePath);

	internal override bool IsSideEffectGet(string relativePath) => ReadOnlyRouteTable.Pathfinder.IsSideEffectGet(relativePath);
}

/// <summary>Configuration for <see cref="EpmLinuxClient"/>, the Endpoint Privilege Management for Linux API.</summary>
public sealed class EpmLinuxClientOptions : PathfinderSiteClientOptions
{
	/// <inheritdoc />
	private protected override string ApiPath => $"site/{EscapedSiteId}/epm/linux/";

	internal override bool IsReadOnlyPost(string relativePath) => ReadOnlyRouteTable.EpmLinux.IsReadOnlyPost(relativePath);

	internal override bool IsSideEffectGet(string relativePath) => ReadOnlyRouteTable.EpmLinux.IsSideEffectGet(relativePath);
}

/// <summary>Configuration for <see cref="InsightsClient"/>, the Identity Security Insights public API.</summary>
public sealed class InsightsClientOptions : PathfinderSiteClientOptions
{
	/// <inheritdoc />
	private protected override string ApiPath => $"sites/{EscapedSiteId}/insights/";

	internal override JsonSerializerOptions JsonOptions => BeyondTrustJson.Options;

	internal override bool IsReadOnlyPost(string relativePath) => ReadOnlyRouteTable.Insights.IsReadOnlyPost(relativePath);

	internal override bool IsSideEffectGet(string relativePath) => ReadOnlyRouteTable.Insights.IsSideEffectGet(relativePath);
}

/// <summary>
/// Configuration for <see cref="WorkloadCredentialsClient"/>, the Workload Credentials (secrets) API. Every request carries
/// the <c>bt-wlc-api-version</c> header.
/// </summary>
public sealed class WorkloadCredentialsClientOptions : PathfinderSiteClientOptions
{
	/// <summary>The API version this library was written against.</summary>
	public static string DefaultApiVersion { get; } = "2026-04-28";

	/// <summary>The value of the <c>bt-wlc-api-version</c> header.</summary>
	public string ApiVersion { get; set; } = DefaultApiVersion;

	/// <inheritdoc />
	private protected override string ApiPath => $"site/{EscapedSiteId}/wlc/";

	internal override IReadOnlyList<KeyValuePair<string, string>> DefaultHeaders() => [new("bt-wlc-api-version", ApiVersion)];

	internal override bool IsReadOnlyPost(string relativePath) => ReadOnlyRouteTable.WorkloadCredentials.IsReadOnlyPost(relativePath);

	internal override bool IsSideEffectGet(string relativePath) => ReadOnlyRouteTable.WorkloadCredentials.IsSideEffectGet(relativePath);

	private protected override void ValidateCredentials()
	{
		base.ValidateCredentials();
		Require(ApiVersion, nameof(ApiVersion));
	}
}
