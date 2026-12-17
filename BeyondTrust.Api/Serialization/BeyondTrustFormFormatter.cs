using Refit;

namespace BeyondTrust.Api.Serialization;

/// <summary>
/// Formats form-encoded (<c>application/x-www-form-urlencoded</c>) field values as the query string does: lowercase
/// booleans, enum wire names and ISO 8601 dates.
/// </summary>
internal sealed class BeyondTrustFormFormatter : IFormUrlEncodedParameterFormatter
{
	/// <inheritdoc />
	public string? Format(object? value, string? formatString)
		=> value is null ? null : BeyondTrustFormatting.FormatScalar(value);
}
