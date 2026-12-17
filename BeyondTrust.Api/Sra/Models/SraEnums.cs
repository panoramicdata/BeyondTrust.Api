using System.Text.Json.Serialization;

namespace BeyondTrust.Api.Sra.Models;

/// <summary>A Secure Remote Access appliance's product.</summary>
public enum SraProduct
{
	/// <summary>Not recognised.</summary>
	Unknown,

	/// <summary>Remote Support.</summary>
	[JsonStringEnumMemberName("rs")]
	Rs,

	/// <summary>Privileged Remote Access.</summary>
	[JsonStringEnumMemberName("pra")]
	Pra
}

/// <summary>An appliance's role in a cluster.</summary>
public enum SraClusterRole
{
	/// <summary>Not recognised.</summary>
	Unknown,

	/// <summary>Not part of a cluster (<c>single</c>).</summary>
	[JsonStringEnumMemberName("single")]
	Standalone,

	/// <summary>The cluster's primary.</summary>
	[JsonStringEnumMemberName("primary")]
	Primary,

	/// <summary>A traffic node.</summary>
	[JsonStringEnumMemberName("traffic")]
	Traffic
}

/// <summary>An appliance's role in a failover pair.</summary>
public enum SraFailoverRole
{
	/// <summary>Not recognised.</summary>
	Unknown,

	/// <summary>Failover is not configured.</summary>
	[JsonStringEnumMemberName("none")]
	None,

	/// <summary>The primary appliance.</summary>
	[JsonStringEnumMemberName("primary")]
	Primary,

	/// <summary>The backup appliance.</summary>
	[JsonStringEnumMemberName("backup")]
	Backup
}
