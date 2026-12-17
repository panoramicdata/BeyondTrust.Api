using Refit;

namespace BeyondTrust.Api.Serialization;

/// <summary>
/// Formats query and path parameters as <see cref="BeyondTrustFormatting.FormatScalar(object)"/> does: booleans as
/// lowercase <c>true</c>/<c>false</c>, enums by their wire name, dates as UTC ISO 8601, numbers in the invariant culture.
/// A value of <c>.</c> or <c>..</c> is refused: as a path segment, the URI would resolve it (escaped or not) and the
/// request would go to another endpoint, such as <c>tag/../delete</c> becoming <c>delete</c>.
/// </summary>
internal sealed class BeyondTrustUrlParameterFormatter : DefaultUrlParameterFormatter
{
	/// <inheritdoc />
	public override string? Format(object? value, IParameterAttributeProvider attributeProvider, Type type)
		=> value switch
		{
			null => null,
			"." or ".." => throw new ArgumentException($"'{value}' cannot be sent as a path or query value: as a path segment it would address another endpoint.", nameof(value)),
			bool or Enum or DateOnly or DateTimeOffset or DateTime => BeyondTrustFormatting.FormatScalar(value),
			_ => base.Format(value, attributeProvider, type)
		};
}
