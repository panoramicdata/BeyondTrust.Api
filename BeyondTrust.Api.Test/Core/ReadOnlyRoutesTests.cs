using BeyondTrust.Api.ReadOnly;

namespace BeyondTrust.Api.Test.Core;

public class ReadOnlyRoutesTests
{
	[Theory]
	[InlineData("source/{#}", "source/42", true)]
	[InlineData("source/{#}", "source/add", false)]
	[InlineData("scans/{scan_id}/search", "scans/abc-1/search", true)]
	[InlineData("scans/{scan_id}/search", "scans/a/b/search", false)]
	[InlineData("tags/search", "tags/search/more", false)]
	[InlineData("tags/search", "x/tags/search", false)]
	[InlineData("v1.0/search", "v1x0/search", false)]
	[InlineData("v1.0/search", "v1.0/search", true)]
	public void Templates_MatchWholePathsSegmentBySegment(string template, string path, bool expected)
		=> new ReadOnlyRoutes([template], [template]).IsReadOnlyPost(path).Should().Be(expected);

	[Fact]
	public void SideEffectGets_AreMatchedSeparatelyFromReadOnlyPosts()
	{
		var routes = new ReadOnlyRoutes(["search"], ["send/{id}"]);

		routes.IsReadOnlyPost("search").Should().BeTrue();
		routes.IsReadOnlyPost("send/1").Should().BeFalse();
		routes.IsSideEffectGet("send/1").Should().BeTrue();
		routes.IsSideEffectGet("search").Should().BeFalse();
	}

	[Fact]
	public void NoTemplates_MatchNothing()
	{
		var routes = new ReadOnlyRoutes([], []);

		routes.IsReadOnlyPost(string.Empty).Should().BeFalse();
		routes.IsSideEffectGet("anything").Should().BeFalse();
	}

	[Fact]
	public void Sra_StartingASession_IsASideEffectGet()
	{
		ReadOnlyRouteTable.Sra.IsSideEffectGet("api/start_session").Should().BeTrue();
		ReadOnlyRouteTable.Sra.IsSideEffectGet("api/command/v2/health").Should().BeFalse();
		ReadOnlyRouteTable.Sra.IsReadOnlyPost("oauth2/token").Should().BeFalse("the token request never passes the read-only guard");
	}

	[Theory]
	[InlineData("api/public/v3/auth/signappin")]
	[InlineData("api/public/v3/auth/signout")]
	[InlineData("api/public/v3/auth/connect/token")]
	public void PasswordSafe_SigningInAndOut_AreReadOnlyPosts(string path)
		=> ReadOnlyRouteTable.PasswordSafe.IsReadOnlyPost(path).Should().BeTrue();

	public static TheoryData<string> EmptyTables => ["Epm", "EpmLinux", "Insights", "WorkloadCredentials", "Pathfinder", "Entitle"];

	[Theory]
	[MemberData(nameof(EmptyTables))]
	public void TablesWithoutExceptions_TreatEveryPostAsAWrite_AndEveryGetAsARead(string table)
	{
		var routes = table switch
		{
			"Epm" => ReadOnlyRouteTable.Epm,
			"EpmLinux" => ReadOnlyRouteTable.EpmLinux,
			"Insights" => ReadOnlyRouteTable.Insights,
			"WorkloadCredentials" => ReadOnlyRouteTable.WorkloadCredentials,
			"Pathfinder" => ReadOnlyRouteTable.Pathfinder,
			_ => ReadOnlyRouteTable.Entitle
		};

		routes.IsReadOnlyPost("anything").Should().BeFalse();
		routes.IsSideEffectGet("anything").Should().BeFalse();
	}
}
