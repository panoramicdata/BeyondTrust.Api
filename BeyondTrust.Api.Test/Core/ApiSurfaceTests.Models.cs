using Refit;
using System.Reflection;
using System.Text.Json.Serialization;
using System.Xml.Serialization;
using BeyondTrust.Api.Models;
using static BeyondTrust.Api.Test.Support.Offenders;

namespace BeyondTrust.Api.Test.Core;

public partial class ApiSurfaceTests
{
	/// <summary>
	/// Every public class in a <c>Models</c> namespace (any segment, so <c>Sra.Models</c> and <c>Rs.Models</c>
	/// count), except <see cref="BeyondTrustFile"/>, a multipart part rather than a JSON model.
	/// </summary>
	private static List<Type> ModelTypes =>
		[.. ExportedTypes.Where(t => t.IsClass && t.Namespace!.Split('.').Contains("Models") && t != typeof(BeyondTrustFile))];

	/// <summary>The form request types: every <c>[Body(BodySerializationMethod.UrlEncoded)]</c> parameter.</summary>
	private static List<Type> FormTypes => ParameterTypes(p => p.GetCustomAttribute<BodyAttribute>() is { SerializationMethod: BodySerializationMethod.UrlEncoded });

	/// <summary>The query option types: every <c>[Query]</c> parameter that is a class other than string.</summary>
	private static List<Type> QueryTypes => ParameterTypes(p => p.GetCustomAttribute<QueryAttribute>() is not null && p.ParameterType.IsClass && p.ParameterType != typeof(string));

	private static List<Type> ParameterTypes(Func<ParameterInfo, bool> predicate)
		=> [.. Operations.SelectMany(o => o.Method.GetParameters()).Where(predicate).Select(p => p.ParameterType).Distinct()];

	private static PropertyInfo[] DeclaredProperties(Type type)
		=> type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

	private static bool Has<TAttribute>(PropertyInfo property) where TAttribute : Attribute => property.GetCustomAttribute<TAttribute>() is not null;

	private static bool IsIgnored(PropertyInfo property) => Has<JsonIgnoreAttribute>(property) || Has<JsonExtensionDataAttribute>(property);

	/// <summary>Whether <paramref name="property"/> is named or ignored for <see cref="XmlSerializer"/>, as the XML Command and Reporting API models are.</summary>
	private static bool IsXmlMapped(PropertyInfo property)
		=> Has<XmlElementAttribute>(property) || Has<XmlAttributeAttribute>(property) || Has<XmlTextAttribute>(property)
			|| Has<XmlArrayAttribute>(property) || Has<XmlIgnoreAttribute>(property);

	[Fact]
	public void TheAssembly_HasModelsToCheck()
	{
		// Form and query option types join the checks below as the endpoint groups add them.
		ModelTypes.Should().NotBeEmpty();
	}

	[Fact]
	public void ModelProperties_NameTheirWireField()
		=> AssertNone(
			ModelTypes.SelectMany(t => DeclaredProperties(t)
				.Where(p => !Has<JsonPropertyNameAttribute>(p) && !Has<AliasAsAttribute>(p) && !IsIgnored(p) && !IsXmlMapped(p))
				.Select(p => $"{t.FullName}.{p.Name}")),
			"every model property carries [JsonPropertyName] ([AliasAs] on query options, [XmlElement] or [XmlAttribute] on XML API models)");

	[Fact]
	public void FormRequestProperties_CarryBothNames()
		=> AssertNone(
			FormTypes.SelectMany(t => DeclaredProperties(t)
				.Where(p => !IsIgnored(p) && (!Has<JsonPropertyNameAttribute>(p) || !Has<AliasAsAttribute>(p)))
				.Select(p => $"{t.FullName}.{p.Name}")),
			"a form request property carries [AliasAs] (the form field) and [JsonPropertyName] (the same wire name)");

	[Fact]
	public void QueryOptionProperties_CarryAliasAs()
		=> AssertNone(
			QueryTypes.SelectMany(t => DeclaredProperties(t)
				.Where(p => !Has<AliasAsAttribute>(p))
				.Select(p => $"{t.FullName}.{p.Name}")),
			"a query option property carries [AliasAs(\"wire_name\")], or Refit would send its C# name");

	[Fact]
	public void ModelEnumMembers_NameTheirWireValue()
		=> AssertNone(
			ExportedTypes.Where(t => t.IsEnum && t.Namespace!.Split('.').Contains("Models"))
				.SelectMany(t => t.GetFields(BindingFlags.Public | BindingFlags.Static)
					.Where(f => f.Name != "Unknown" && f.GetCustomAttribute<JsonStringEnumMemberNameAttribute>() is null)
					.Select(f => $"{t.FullName}.{f.Name}")),
			"every model enum member but Unknown carries [JsonStringEnumMemberName]: writes and query values use it, never the naming style");
}
