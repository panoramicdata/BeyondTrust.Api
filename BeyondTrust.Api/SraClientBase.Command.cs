using BeyondTrust.Api.Sra.Interfaces;

namespace BeyondTrust.Api;

public abstract partial class SraClientBase
{
	/// <summary>The Command API (v2): API metadata, appliance health, connected clients, sessions and users.</summary>
	public ISraCommand Command => field ??= For<ISraCommand>();
}
