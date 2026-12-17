using System.Text.Json;
using System.Text.Json.Serialization;

namespace BeyondTrust.Api.Serialization;

/// <summary>
/// Reads and writes a non-nullable <see cref="DateTimeOffset"/> as <see cref="TolerantDateTimeOffsetConverter"/> does a
/// nullable one (offset-less ISO text as UTC, epoch seconds; written as UTC ISO 8601 with a <c>Z</c>), except that JSON
/// <c>null</c>, an empty string and 0 read as <see langword="default"/>. Without it, System.Text.Json would read
/// offset-less text in the local time zone and write <c>+00:00</c> rather than <c>Z</c>.
/// </summary>
internal sealed class TolerantNonNullableDateTimeOffsetConverter : JsonConverter<DateTimeOffset>
{
	/// <inheritdoc />
	public override bool HandleNull => true;

	/// <inheritdoc />
	public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
		=> TolerantDateTimeOffsetConverter.ReadMoment(ref reader) ?? default;

	/// <inheritdoc />
	public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options)
		=> writer.WriteStringValue(BeyondTrustFormatting.FormatDate(value));
}
