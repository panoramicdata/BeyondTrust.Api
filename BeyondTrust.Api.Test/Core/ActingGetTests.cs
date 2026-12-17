using BeyondTrust.Api.Sra.Models;

namespace BeyondTrust.Api.Test.Core;

/// <summary>GETs that act (start a session) are refused by a read-only client like any write; GETs that read are sent.</summary>
public class ActingGetTests
{
	[Fact]
	public Task Pra_StartSession_IsRefusedWhenReadOnly()
		=> ShouldBeRefusedWhenReadOnlyAsync<PraClient>(
			(c, ct) => c.For<IProbe>().GetAnyAsync("api/start_session", ct), "GET", "api/start_session");

	[Fact]
	public Task Rs_StartSession_IsRefusedWhenReadOnly()
		=> ShouldBeRefusedWhenReadOnlyAsync<RsClient>(
			(c, ct) => c.For<IProbe>().GetAnyAsync("api/start_session", ct), "GET", "api/start_session");

	[Fact]
	public async Task Sra_TheCommandApiHealth_IsStillSentWhenReadOnly()
	{
		var health = await ReadWhenReadOnlyAsync<RsClient, ApplianceHealth>((c, ct) => c.Command.GetHealthAsync(ct), """{"version":"25.1.1"}""");

		health.Version.Should().Be("25.1.1");
	}

	[Fact]
	public async Task PasswordSafe_SignsIn_AndReads_WhenReadOnly()
	{
		var stub = TestClient.Stub("""{"name":"x"}""");
		using var client = TestClient.Create<PasswordSafeClient>(stub, o => o.IsReadOnly = true);

		(await client.For<IProbe>().GetAsync("1", TestContext.Current.CancellationToken)).Name.Should().Be("x");

		stub.AuthorityCalls.Should().ContainSingle();
	}
}
