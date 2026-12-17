namespace BeyondTrust.Api.ReadOnly;

/// <summary>
/// Every API's exceptions to the read-only rule (see <see cref="ReadOnlyRoutes"/> for the template syntax). Add a POST
/// here only when it changes nothing (sign-in, a search, a count, a query with a filter body), and a GET when it acts
/// (sends something, starts a session, or generates or rotates a credential). A GET that only returns something the caller
/// can already reach, credentials included, is a read.
/// </summary>
internal static class ReadOnlyRouteTable
{
	/// <summary>Privileged Remote Access and Remote Support (paths from the host root).</summary>
	public static ReadOnlyRoutes Sra { get; } = new([], ["api/start_session"]);

	/// <summary>Password Safe (paths below the <c>BeyondTrust/</c> base).</summary>
	public static ReadOnlyRoutes PasswordSafe { get; } = new(
		["api/public/v3/auth/signappin", "api/public/v3/auth/signout", "api/public/v3/auth/connect/token"],
		[]);

	/// <summary>EPM for Windows and Mac (paths below <c>management-api/</c>).</summary>
	public static ReadOnlyRoutes Epm { get; } = new([], []);

	/// <summary>EPM for Linux (paths below <c>site/{siteId}/epm/linux/</c>).</summary>
	public static ReadOnlyRoutes EpmLinux { get; } = new([], []);

	/// <summary>Identity Security Insights (paths below <c>sites/{siteId}/insights/</c>).</summary>
	public static ReadOnlyRoutes Insights { get; } = new([], []);

	/// <summary>Workload Credentials (paths below <c>site/{siteId}/wlc/</c>).</summary>
	public static ReadOnlyRoutes WorkloadCredentials { get; } = new([], []);

	/// <summary>The Pathfinder platform (paths below <c>platform/auth/</c>).</summary>
	public static ReadOnlyRoutes Pathfinder { get; } = new([], []);

	/// <summary>Entitle (paths below the API host).</summary>
	public static ReadOnlyRoutes Entitle { get; } = new([], []);
}
