using System.Text.Json;
using System.Text.Json.Serialization;

namespace BeyondTrust.Api.Test.Core;

/// <summary>A JSON <c>null</c> for a collection property keeps the model's <c>[]</c> default.</summary>
public class CollectionDefaultsTests
{
	private sealed class Lists
	{
		[JsonPropertyName("list")]
		public IReadOnlyList<string> List { get; init; } = [];

		[JsonPropertyName("ilist")]
		public IList<int> MutableList { get; init; } = [];

		[JsonPropertyName("sequence")]
		public IEnumerable<string> Sequence { get; init; } = [];

		[JsonPropertyName("array")]
		public string[] Array { get; init; } = [];

		[JsonPropertyName("map")]
		public IReadOnlyDictionary<string, string> Map { get; init; } = new Dictionary<string, string>();

		[JsonPropertyName("unset")]
		public IReadOnlyList<string>? Unset { get; init; }

		[JsonPropertyName("text")]
		public string? Text { get; init; } = "initial";

		[JsonPropertyName("count")]
		public int Count { get; init; } = 7;

		[JsonPropertyName("computed")]
		public IReadOnlyList<string> Computed => List;

		[JsonExtensionData]
		public Dictionary<string, JsonElement>? Extra { get; set; }
	}

	private static Lists Read(string json) => JsonSerializer.Deserialize<Lists>(json, BeyondTrustJson.Options)!;

	[Fact]
	public void Null_KeepsTheInitialiser()
	{
		var lists = Read("""{"list":null,"ilist":null,"sequence":null,"array":null,"map":null,"unset":null,"computed":null}""");

		lists.List.Should().BeEmpty();
		lists.MutableList.Should().BeEmpty();
		lists.Sequence.Should().BeEmpty();
		lists.Array.Should().BeEmpty();
		lists.Map.Should().BeEmpty();
		lists.Unset.Should().BeNull();
	}

	[Fact]
	public void Values_AreStillRead()
	{
		var lists = Read("""{"list":["a"],"ilist":[1],"sequence":["s"],"array":["x"],"map":{"k":"v"},"unset":["u"],"count":"3"}""");

		lists.List.Should().Equal("a");
		lists.MutableList.Should().Equal(1);
		lists.Sequence.Should().Equal("s");
		lists.Array.Should().Equal("x");
		lists.Map.Should().Equal(new Dictionary<string, string> { ["k"] = "v" });
		lists.Unset.Should().Equal("u");
		lists.Count.Should().Be(3);
	}

	[Fact]
	public void NullStrings_AreStillNull()
		=> Read("""{"text":null}""").Text.Should().BeNull();

	[Fact]
	public void ExtensionData_KeepsUnmodelledProperties_IncludingNulls()
	{
		var lists = Read("""{"list":["a"],"extra":null,"other":[1]}""");

		lists.Extra!.Keys.Should().BeEquivalentTo("extra", "other");
	}
}
