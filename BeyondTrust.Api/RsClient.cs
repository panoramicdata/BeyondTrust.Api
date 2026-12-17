namespace BeyondTrust.Api;

/// <summary>
/// Client for BeyondTrust Remote Support (the Configuration, Command, Reporting, Backup and session generation APIs; the endpoints RS shares with Privileged Remote Access are on <see cref="SraClientBase"/>). Each group of endpoints is a property, created on first use.
/// </summary>
/// <remarks>
/// Authenticates as described on <see cref="RsClientOptions"/>. Retries, read-only mode, errors and disposal are described on
/// <see cref="BeyondTrustClientBase"/>.
/// </remarks>
public sealed partial class RsClient : SraClientBase
{
	/// <summary>Creates a client.</summary>
	/// <param name="options">Connection options.</param>
	public RsClient(RsClientOptions options) : base(options, BeyondTrustTransport.Create(Validated(options)))
	{
	}

	/// <summary>
	/// Creates a client that sends requests through <paramref name="innerHandler"/> (for example a proxy-aware or
	/// instrumented handler). The client takes ownership of the handler and disposes it. Certificate options are ignored:
	/// configure certificate validation on the handler instead.
	/// </summary>
	/// <param name="options">Connection options.</param>
	/// <param name="innerHandler">The handler that sends requests to the network.</param>
	public RsClient(RsClientOptions options, HttpMessageHandler innerHandler) : base(options, innerHandler)
	{
	}
}
