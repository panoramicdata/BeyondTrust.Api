namespace BeyondTrust.Api;

/// <summary>
/// Client for the Pathfinder platform authentication API (IP allowlist). Each group of endpoints is a property, created on first use.
/// </summary>
/// <remarks>
/// Authenticates as described on <see cref="PathfinderClientOptions"/>. Retries, read-only mode, errors and disposal are described on
/// <see cref="BeyondTrustClientBase"/>.
/// </remarks>
public sealed partial class PathfinderClient : BeyondTrustClientBase
{
	/// <summary>Creates a client.</summary>
	/// <param name="options">Connection options.</param>
	public PathfinderClient(PathfinderClientOptions options) : base(options, BeyondTrustTransport.Create(Validated(options)))
	{
	}

	/// <summary>
	/// Creates a client that sends requests through <paramref name="innerHandler"/> (for example a proxy-aware or
	/// instrumented handler). The client takes ownership of the handler and disposes it. Certificate options are ignored:
	/// configure certificate validation on the handler instead.
	/// </summary>
	/// <param name="options">Connection options.</param>
	/// <param name="innerHandler">The handler that sends requests to the network.</param>
	public PathfinderClient(PathfinderClientOptions options, HttpMessageHandler innerHandler) : base(options, innerHandler)
	{
	}
}
