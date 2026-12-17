namespace BeyondTrust.Api.IntegrationTest;

/// <summary>
/// Shares one <see cref="BeyondTrustFixture"/> across every integration test class. Collections run one at a time
/// (<c>xunit.runner.json</c>), which also keeps the tests inside BeyondTrust's per-user rate limits.
/// </summary>
[CollectionDefinition(Name)]
public sealed class BeyondTrustTestGroup : ICollectionFixture<BeyondTrustFixture>
{
	internal const string Name = "BeyondTrust";
}
