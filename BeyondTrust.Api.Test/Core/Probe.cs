using Refit;
using System.Text.Json;
using System.Text.Json.Serialization;
using BeyondTrust.Api.Models;

namespace BeyondTrust.Api.Test.Core;

/// <summary>Sends any request shape through a client's full pipeline (via <c>client.For&lt;IProbe&gt;()</c>).</summary>
public interface IProbe
{
	[Get("probe/{id}")]
	Task<ProbeObject> GetAsync(string id, CancellationToken cancellationToken);

	[Get("probe/{**path}")]
	Task<ProbeObject> GetPathAsync(string path, CancellationToken cancellationToken);

	[Get("{**path}")]
	Task<ProbeObject> GetAnyAsync(string path, CancellationToken cancellationToken);

	[Get("probe")]
	Task<ProbeObject> ListAsync([Query] ProbeListOptions? options, CancellationToken cancellationToken);

	[Post("{**path}")]
	Task PostAsync(string path, [Body] IDictionary<string, string?> body, CancellationToken cancellationToken);

	[Post("probe")]
	Task PostFormAsync([Body(BodySerializationMethod.UrlEncoded)] ProbeForm form, CancellationToken cancellationToken);

	[Post("probe/upload")]
	Task UploadAsync([Body] ProbeUpload request, CancellationToken cancellationToken);

	[Post("probe/raw")]
	Task<HttpResponseMessage> PostContentAsync([Body] HttpContent content, CancellationToken cancellationToken);

	[Put("{**path}")]
	Task PutAsync(string path, CancellationToken cancellationToken);

	[Delete("{**path}")]
	Task DeleteAsync(string path, CancellationToken cancellationToken);

	[Get("probe/export")]
	Task<string> ExportAsync(CancellationToken cancellationToken);

	[Get("probe/header")]
	Task<ProbeObject> GetWithHeaderAsync([Header("Authorization")] string authorization, [Header("Cookie")] string cookie, CancellationToken cancellationToken);
}

/// <summary>Any BeyondTrust object, for probes.</summary>
public sealed class ProbeObject
{
	[JsonPropertyName("name")]
	public string? Name { get; init; }

	[JsonPropertyName("count")]
	public int? Count { get; init; }
}

public enum ProbeColour
{
	Unknown = 0,

	[JsonStringEnumMemberName("dark-red")]
	DarkRed = 1,

	Green = 2
}

/// <summary>Query options of every scalar kind, as the category agents write them.</summary>
public sealed class ProbeListOptions
{
	[AliasAs("ids")]
	public IReadOnlyList<long>? Ids { get; init; }

	[AliasAs("names")]
	[Query(CollectionFormat.Csv)]
	public IReadOnlyList<string>? Names { get; init; }

	[AliasAs("enabled")]
	public bool? Enabled { get; init; }

	[AliasAs("colour")]
	public ProbeColour? Colour { get; init; }

	[AliasAs("since")]
	public DateTimeOffset? Since { get; init; }

	[AliasAs("day")]
	public DateOnly? Day { get; init; }

	[AliasAs("score")]
	public double? Score { get; init; }

	[AliasAs("q")]
	public string? Query { get; init; }
}

/// <summary>A form body of every scalar kind.</summary>
public sealed class ProbeForm
{
	[AliasAs("name")]
	[JsonPropertyName("name")]
	public string? Name { get; init; }

	[AliasAs("enabled")]
	[JsonPropertyName("enabled")]
	public bool? Enabled { get; init; }

	[AliasAs("colour")]
	[JsonPropertyName("colour")]
	public ProbeColour? Colour { get; init; }

	[AliasAs("day")]
	[JsonPropertyName("day")]
	public DateOnly? Day { get; init; }

	[AliasAs("since")]
	[JsonPropertyName("since")]
	public DateTimeOffset? Since { get; init; }

	[AliasAs("score")]
	[JsonPropertyName("score")]
	public double? Score { get; init; }

	[AliasAs("ids")]
	[JsonPropertyName("ids")]
	public IReadOnlyList<int>? Ids { get; init; }

	[AliasAs("names")]
	[JsonPropertyName("names")]
	[Query(CollectionFormat.Csv)]
	public IReadOnlyList<string>? Names { get; init; }
}

public sealed record ProbeTag([property: JsonPropertyName("name")] string Name, [property: JsonPropertyName("colour")] ProbeColour Colour);

/// <summary>A multipart request of every part kind.</summary>
public sealed class ProbeUpload : BeyondTrustMultipartRequest
{
	[JsonPropertyName("file")]
	public BeyondTrustFile? File { get; init; }

	public string? Classification { get; init; }

	[JsonPropertyName("confidence")]
	public int? Confidence { get; init; }

	[JsonPropertyName("remove_existing")]
	public bool? RemoveExisting { get; init; }

	[JsonPropertyName("ids")]
	public IReadOnlyList<long>? Ids { get; init; }

	[JsonPropertyName("expires")]
	public DateTimeOffset? Expires { get; init; }

	[JsonPropertyName("day")]
	public DateOnly? Day { get; init; }

	[JsonPropertyName("colour")]
	public ProbeColour? Colour { get; init; }

	[JsonPropertyName("tags")]
	public IReadOnlyList<ProbeTag>? Tags { get; init; }

	[JsonPropertyName("extra")]
	public JsonElement? Extra { get; init; }

	[JsonIgnore]
	public string? NotSent { get; init; }

	public string this[int index] => index.ToString(System.Globalization.CultureInfo.InvariantCulture);

	public string? WriteOnly { private get; set; }
}
