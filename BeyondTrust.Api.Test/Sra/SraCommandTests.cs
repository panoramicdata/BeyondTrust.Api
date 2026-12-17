using System.Net;
using BeyondTrust.Api.Sra.Models;

namespace BeyondTrust.Api.Test.Sra;

/// <summary>The Command API (v2) PRA and RS share, on both clients.</summary>
public class SraCommandTests
{
	private const string Info = """
		{
			"permissions": {"perm_command": "full_access", "perm_reporting_session": "deny", "perm_backup": true},
			"current_time": "2026-12-17T10:20:30+00:00",
			"command_api_version": "1.0.0",
			"config_api_version": "1.2.3",
			"reporting_api_version": "4.5.0",
			"backup_api_version": "1.0.0",
			"product": "pra"
		}
		""";

	private const string Health = """
		{
			"version": "25.1.1",
			"build": "123",
			"appliance_hostname": "access.example.test",
			"appliance_id": "0123456789abcdef0123456789abcdef",
			"cluster_role": "single",
			"failover_role": "primary",
			"enabled_shared_ips": ["192.0.2.10"],
			"last_data_sync": "2026-12-17T10:00:00Z",
			"last_data_sync_status": "success",
			"message": null
		}
		""";

	[Fact]
	public async Task GetInfoAsync_OnPra_SendsTheRequest()
		=> (await TestClient.CaptureAsync<PraClient>((c, ct) => c.Command.GetInfoAsync(ct), Info))
			.ShouldBe(HttpMethod.Get, "/api/command/v2/info");

	[Fact]
	public async Task GetInfoAsync_OnRs_SendsTheRequest()
		=> (await TestClient.CaptureAsync<RsClient>((c, ct) => c.Command.GetInfoAsync(ct), Info))
			.ShouldBe(HttpMethod.Get, "/api/command/v2/info");

	[Fact]
	public async Task GetInfoAsync_ReadsTheVersionsAndPermissions()
	{
		var info = await TestClient.ReadAsync<PraClient, CommandApiInfo>((c, ct) => c.Command.GetInfoAsync(ct), Info);

		info.Product.Should().Be(SraProduct.Pra);
		info.CurrentTime.Should().Be(new DateTimeOffset(2026, 12, 17, 10, 20, 30, TimeSpan.Zero));
		(info.CommandApiVersion, info.ConfigApiVersion, info.ReportingApiVersion, info.BackupApiVersion)
			.Should().Be(("1.0.0", "1.2.3", "4.5.0", "1.0.0"));
		info.Permissions.Should().Contain("perm_command", "full_access").And.Contain("perm_reporting_session", "deny").And.Contain("perm_backup", "true");
	}

	[Fact]
	public async Task GetInfoAsync_AnUnknownProductAndNoPermissions_AreTolerated()
	{
		var info = await TestClient.ReadAsync<RsClient, CommandApiInfo>((c, ct) => c.Command.GetInfoAsync(ct), """{"product":"future","permissions":null}""");

		info.Product.Should().Be(SraProduct.Unknown);
		info.Permissions.Should().BeEmpty();
	}

	[Fact]
	public async Task GetHealthAsync_OnPra_SendsTheRequest()
		=> (await TestClient.CaptureAsync<PraClient>((c, ct) => c.Command.GetHealthAsync(ct), Health))
			.ShouldBe(HttpMethod.Get, "/api/command/v2/health");

	[Fact]
	public async Task GetHealthAsync_OnRs_SendsTheRequest()
		=> (await TestClient.CaptureAsync<RsClient>((c, ct) => c.Command.GetHealthAsync(ct), Health))
			.ShouldBe(HttpMethod.Get, "/api/command/v2/health");

	[Fact]
	public async Task GetHealthAsync_ReadsTheFailoverStatus()
	{
		var health = await TestClient.ReadAsync<RsClient, ApplianceHealth>((c, ct) => c.Command.GetHealthAsync(ct), Health);

		health.Version.Should().Be("25.1.1");
		health.Build.Should().Be("123");
		health.ApplianceHostname.Should().Be("access.example.test");
		health.ApplianceId.Should().Be("0123456789abcdef0123456789abcdef");
		health.ClusterRole.Should().Be(SraClusterRole.Standalone);
		health.FailoverRole.Should().Be(SraFailoverRole.Primary);
		health.EnabledSharedIps.Should().Equal("192.0.2.10");
		health.LastDataSync.Should().Be(new DateTimeOffset(2026, 12, 17, 10, 0, 0, TimeSpan.Zero));
		health.LastDataSyncStatus.Should().Be("success");
		health.Message.Should().BeNull();
	}

	[Theory]
	[InlineData("primary", SraClusterRole.Primary, "backup", SraFailoverRole.Backup)]
	[InlineData("traffic", SraClusterRole.Traffic, "none", SraFailoverRole.None)]
	[InlineData("new-role", SraClusterRole.Unknown, "new-role", SraFailoverRole.Unknown)]
	public async Task GetHealthAsync_ReadsEveryRole(string cluster, SraClusterRole clusterRole, string failover, SraFailoverRole failoverRole)
	{
		var health = await TestClient.ReadAsync<PraClient, ApplianceHealth>(
			(c, ct) => c.Command.GetHealthAsync(ct),
			$$"""{"cluster_role":"{{cluster}}","failover_role":"{{failover}}","enabled_shared_ips":null}""");

		health.ClusterRole.Should().Be(clusterRole);
		health.FailoverRole.Should().Be(failoverRole);
		health.EnabledSharedIps.Should().BeEmpty();
	}

	[Fact]
	public Task GetHealthAsync_AnUnhealthyAppliance_IsRaised()
		=> TestClient.ShouldFailAsync<PraClient>(
			(c, ct) => c.Command.GetHealthAsync(ct),
			HttpStatusCode.InternalServerError,
			"""{"message":"Failover data sync failed"}""",
			"Failover data sync failed");
}
