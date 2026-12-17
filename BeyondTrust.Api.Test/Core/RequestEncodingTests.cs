using System.Text.Json;
using BeyondTrust.Api.Models;
using BeyondTrust.Api.Serialization;

namespace BeyondTrust.Api.Test.Core;

/// <summary>Pins how Refit and the BeyondTrust serializer encode paths, query strings and request bodies.</summary>
public class RequestEncodingTests
{
	private static CancellationToken Ct => TestContext.Current.CancellationToken;

	/// <summary>Runs <paramref name="call"/> through a Password Safe client (whose base URL has a path prefix) and returns the request.</summary>
	private static async Task<RecordedCall> SendAsync(Func<IProbe, CancellationToken, Task> call, string response = "{}")
	{
		var stub = TestClient.Stub(response);
		using var client = TestClient.Create<PasswordSafeClient>(stub);
		await call(client.For<IProbe>(), Ct);
		return stub.Calls.Should().ContainSingle().Subject;
	}

	[Fact]
	public async Task QueryOptions_AreFlattened_ListsRepeatedUnlessCsv_ScalarsFormattedInvariantly()
	{
		var call = await SendAsync((p, ct) => p.ListAsync(
			new ProbeListOptions
			{
				Ids = [1, 2],
				Names = ["a b", "c"],
				Enabled = false,
				Colour = ProbeColour.DarkRed,
				Since = new DateTimeOffset(2026, 1, 2, 4, 4, 5, TimeSpan.FromHours(1)),
				Day = new DateOnly(2026, 3, 4),
				Score = 1.5,
				Query = "x>=1&y"
			},
			ct));

		call.Uri.AbsolutePath.Should().Be("/BeyondTrust/probe");
		Uri.UnescapeDataString(call.Uri.Query).Should().Be(
			"?ids=1&ids=2&names=a b,c&enabled=false&colour=dark-red&since=2026-01-02T03:04:05Z&day=2026-03-04&score=1.5&q=x>=1&y");
		call.Uri.Query.Should().Contain("q=x%3E%3D1%26y", "a query value is escaped as one value");
	}

	[Fact]
	public async Task NullQueryOptions_SendNoQuery()
		=> (await SendAsync((p, ct) => p.ListAsync(null, ct))).ShouldBe(HttpMethod.Get, "/BeyondTrust/probe");

	[Theory]
	[InlineData("a/b c", "/BeyondTrust/probe/a%2Fb%20c")]
	[InlineData("café", "/BeyondTrust/probe/caf%C3%A9")]
	[InlineData("a?b#c", "/BeyondTrust/probe/a%3Fb%23c")]
	[InlineData("50%", "/BeyondTrust/probe/50%25")]
	public async Task PathValues_AreOneEscapedSegment_UnderTheBasePrefix(string id, string path)
		=> (await SendAsync((p, ct) => p.GetAsync(id, ct))).Uri.AbsolutePath.Should().Be(path);

	[Theory]
	[InlineData("..")]
	[InlineData(".")]
	public async Task DotSegmentValues_AreRefused_SinceTheUriWouldResolveThemToAnotherEndpoint(string id)
	{
		var stub = new StubHandler();
		using var client = TestClient.Create<PasswordSafeClient>(stub);

		var act = () => client.For<IProbe>().GetAsync(id, Ct);

		await act.Should().ThrowAsync<ArgumentException>().WithMessage("*another endpoint*");
		stub.Calls.Should().BeEmpty();
	}

	[Theory]
	[InlineData("...", "/BeyondTrust/probe/...")]
	[InlineData("..a", "/BeyondTrust/probe/..a")]
	[InlineData("a/..", "/BeyondTrust/probe/a%2F..")]
	public async Task OtherDottedValues_AreSent(string id, string path)
		=> (await SendAsync((p, ct) => p.GetAsync(id, ct))).Uri.AbsolutePath.Should().Be(path);

	[Fact]
	public async Task Body_IsSentAsJson()
	{
		var call = await SendAsync((p, ct) => p.PostAsync("probe", new Dictionary<string, string?> { ["name"] = "x", ["none"] = null }, ct));

		call.ShouldBe(HttpMethod.Post, "/BeyondTrust/probe", body: """{"name":"x","none":null}""");
	}

	[Fact]
	public async Task FormBody_FormatsEveryScalarKind_AndOmitsNulls()
	{
		var call = await SendAsync((p, ct) => p.PostFormAsync(
			new ProbeForm
			{
				Name = "a b",
				Enabled = true,
				Colour = ProbeColour.DarkRed,
				Day = new DateOnly(2026, 3, 4),
				Since = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero),
				Score = 0.25,
				Ids = [1, 2],
				Names = ["x", "y"]
			},
			ct));

		call.ContentType.Should().Be(RecordedCallAssertions.Form);
		Uri.UnescapeDataString(call.Body!.Replace('+', ' ')).Should().Be(
			"name=a b&enabled=true&colour=dark-red&day=2026-03-04&since=2026-01-02T03:04:05Z&score=0.25&ids=1&ids=2&names=x,y");
		(await SendAsync((p, ct) => p.PostFormAsync(new ProbeForm { Name = "only" }, ct))).Body.Should().Be("name=only");
	}

	[Fact]
	public async Task MultipartRequest_IsSentPartByPart()
	{
		var call = await SendAsync((p, ct) => p.UploadAsync(
			new ProbeUpload
			{
				File = new BeyondTrustFile("iocs.csv", "value\n192.0.2.4\n"u8.ToArray(), "text/csv"),
				Classification = "private",
				Confidence = 80,
				RemoveExisting = false,
				Ids = [10, 20],
				Expires = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero),
				Day = new DateOnly(2026, 3, 4),
				Colour = ProbeColour.DarkRed,
				Tags = [new("t", ProbeColour.Green)],
				Extra = JsonElement.Parse("""{"k":1}"""),
				NotSent = "x",
				WriteOnly = "y",
				AdditionalFields = { ["notes"] = "from a test" }
			},
			ct));

		call.Parts.Select(p => (p.Name, p.FileName, p.ContentType, p.Text)).Should().Equal(
			("file", "iocs.csv", "text/csv", "value\n192.0.2.4\n"),
			("classification", null, null, "private"),
			("confidence", null, null, "80"),
			("remove_existing", null, null, "false"),
			("ids", null, null, "10,20"),
			("expires", null, null, "2026-01-02T03:04:05Z"),
			("day", null, null, "2026-03-04"),
			("colour", null, null, "dark-red"),
			("tags", null, null, """[{"name":"t","colour":"Green"}]"""),
			("extra", null, null, """{"k":1}"""),
			("notes", null, null, "from a test"));
	}

	[Fact]
	public async Task MultipartRequest_OmitsNullProperties_AndDefaultsTheFileType()
	{
		var call = await SendAsync((p, ct) => p.UploadAsync(new ProbeUpload { File = new BeyondTrustFile("a.bin", new byte[] { 1 }) }, ct));

		call.Parts.Should().ContainSingle().Which.ContentType.Should().Be("application/octet-stream");
	}

	[Theory]
	[InlineData("a\"b.csv", "a%22b.csv")]
	[InlineData("a\\b.csv", "a\\b.csv")]
	[InlineData("line\r\nbreak.csv", "line%0D%0Abreak.csv")]
	public async Task MultipartRequest_EscapesQuotesAndLineBreaksInNames_AsBrowsersDo(string fileName, string sent)
	{
		var call = await SendAsync((p, ct) => p.UploadAsync(
			new ProbeUpload { File = new BeyondTrustFile(fileName, new byte[] { 1 }), AdditionalFields = { [fileName] = "v" } },
			ct));

		call.Parts.Select(p => (p.Name, p.FileName)).Should().Equal(("file", sent), (sent, null));
	}

	[Fact]
	public async Task MultipartRequest_AdditionalFieldRepeatingAProperty_IsRefused()
	{
		var stub = new StubHandler();
		using var client = TestClient.Create<PasswordSafeClient>(stub);

		var act = () => client.For<IProbe>().UploadAsync(new ProbeUpload { Confidence = 1, AdditionalFields = { ["confidence"] = "2" } }, Ct);

		await act.Should().ThrowAsync<ArgumentException>().WithMessage("*'confidence'*");
		stub.Calls.Should().BeEmpty();
	}

	[Fact]
	public async Task TextResponse_IsReturnedAsIs()
	{
		using var client = TestClient.Create<PasswordSafeClient>(TestClient.Stub("value,notes\n192.0.2.4,x\n"));

		(await client.For<IProbe>().ExportAsync(Ct)).Should().Be("value,notes\n192.0.2.4,x\n");
	}

	[Theory]
	[InlineData(new[] { "a", "b" }, "a,b")]
	[InlineData(new string[0], "")]
	public void Multipart_StringListsAreCommaSeparated(string[] values, string expected)
		=> MultipartEncoder.FormatValue(values).Should().Be(expected);

	[Fact]
	public void Multipart_ListsWithNullsSkipThem_AndMixedListsAreJson()
	{
		MultipartEncoder.FormatValue(new List<long?> { 1, null, 3 }).Should().Be("1,3");
		MultipartEncoder.FormatValue(new List<object> { 1, new ProbeTag("t", ProbeColour.DarkRed) }).Should().Be("""[1,{"name":"t","colour":"dark-red"}]""");
		MultipartEncoder.FormatValue(true).Should().Be("true");
		MultipartEncoder.FormatValue(new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc)).Should().Be("2026-01-02T03:04:05Z");
	}
}
