using BeyondTrust.Api.Sra.Models;

namespace BeyondTrust.Api.IntegrationTest.Sra;

/// <summary>The shared Command API (v2) against live PRA and RS appliances. Read-only.</summary>
[Collection(BeyondTrustTestGroup.Name)]
public sealed class SraCommandTests(BeyondTrustFixture fixture)
{
	private static CancellationToken Ct => TestContext.Current.CancellationToken;

	[Fact]
	public async Task Pra_GetInfoAsync_ReportsAPraAppliance()
	{
		var info = await fixture.Pra.Command.GetInfoAsync(Ct);

		info.Product.Should().Be(SraProduct.Pra);
		info.CommandApiVersion.Should().NotBeNullOrWhiteSpace();
		info.Permissions.Should().NotBeEmpty();
	}

	[Fact]
	public async Task Rs_GetInfoAsync_ReportsAnRsAppliance()
	{
		var info = await fixture.Rs.Command.GetInfoAsync(Ct);

		info.Product.Should().Be(SraProduct.Rs);
		info.CommandApiVersion.Should().NotBeNullOrWhiteSpace();
	}

	[Fact]
	public async Task Pra_GetHealthAsync_ReportsTheVersion()
	{
		var health = await fixture.Pra.Command.GetHealthAsync(Ct);

		health.Version.Should().NotBeNullOrWhiteSpace();
		health.ClusterRole.Should().NotBe(SraClusterRole.Unknown);
	}

	[Fact]
	public async Task Rs_GetHealthAsync_ReportsTheVersion()
	{
		var health = await fixture.Rs.Command.GetHealthAsync(Ct);

		health.Version.Should().NotBeNullOrWhiteSpace();
		health.FailoverRole.Should().NotBe(SraFailoverRole.Unknown);
	}
}
