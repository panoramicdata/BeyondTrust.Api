using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using BeyondTrust.Api.Serialization;

namespace BeyondTrust.Api;

/// <summary>Shared <see cref="JsonSerializerOptions"/> for BeyondTrust payloads, one set per naming style.</summary>
/// <remarks>
/// The BeyondTrust APIs name properties differently: snake_case (PRA, RS and Insights), PascalCase (Password Safe) and
/// camelCase (EPM, EPM for Linux, Entitle, Workload Credentials and the Pathfinder platform). Every set reads property
/// names case-insensitively and reads loose types tolerantly: booleans as <c>1</c>, <c>"1"</c>, <c>"true"</c> or
/// <c>"yes"</c>, numbers as strings, unknown enum names as the enum's default (<c>Unknown</c>) value, and timestamps as ISO
/// 8601 text or epoch seconds. A JSON <c>null</c> for a collection property keeps its initial value (typically <c>[]</c>).
/// A property whose wire name differs from the style carries <see cref="JsonPropertyNameAttribute"/>.
/// </remarks>
public static class BeyondTrustJson
{
	/// <summary>snake_case options, used by <see cref="PraClient"/>, <see cref="RsClient"/> and <see cref="InsightsClient"/>.</summary>
	public static JsonSerializerOptions Options { get; } = Create(JsonNamingPolicy.SnakeCaseLower);

	/// <summary>camelCase options, used by the EPM, EPM for Linux, Entitle, Workload Credentials and Pathfinder clients.</summary>
	public static JsonSerializerOptions CamelCaseOptions { get; } = Create(JsonNamingPolicy.CamelCase);

	/// <summary>PascalCase options (property names as declared), used by <see cref="PasswordSafeClient"/>.</summary>
	public static JsonSerializerOptions PascalCaseOptions { get; } = Create(null);

	private static JsonSerializerOptions Create(JsonNamingPolicy? namingPolicy)
	{
		var options = new JsonSerializerOptions
		{
			PropertyNamingPolicy = namingPolicy,
			PropertyNameCaseInsensitive = true,
			DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
			NumberHandling = JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.AllowNamedFloatingPointLiterals,
			TypeInfoResolver = new DefaultJsonTypeInfoResolver
			{
				Modifiers = { CollectionDefaults.KeepOnNull }
			},
		};
		options.Converters.Add(new TolerantBooleanConverter());
		options.Converters.Add(new TolerantNullableBooleanConverter());
		options.Converters.Add(new TolerantStringConverter());
		options.Converters.Add(new TolerantInt32Converter());
		options.Converters.Add(new TolerantNullableInt32Converter());
		options.Converters.Add(new TolerantInt64Converter());
		options.Converters.Add(new TolerantNullableInt64Converter());
		options.Converters.Add(new TolerantDoubleConverter());
		options.Converters.Add(new TolerantNullableDoubleConverter());
		options.Converters.Add(new TolerantDateTimeOffsetConverter());
		options.Converters.Add(new TolerantNonNullableDateTimeOffsetConverter());
		options.Converters.Add(new TolerantEnumConverterFactory());
		// Shared and static: lock it so no caller can change serialization for every client.
		options.MakeReadOnly();
		return options;
	}
}
