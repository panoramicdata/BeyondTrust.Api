using Refit;
using System.Reflection;
using static BeyondTrust.Api.Test.Support.Offenders;

namespace BeyondTrust.Api.Test.Core;

/// <summary>
/// Enforces the rules of docs/IMPLEMENTING.md on every public interface, client property and model in the library, so
/// each category added later is held to them.
/// </summary>
public partial class ApiSurfaceTests
{
	private static readonly Type[] ExportedTypes = typeof(BeyondTrustClientBase).Assembly.GetExportedTypes();

	private static readonly List<Type> Interfaces = [.. ExportedTypes.Where(t => t.IsInterface)];

	private static readonly List<(Type Interface, MethodInfo Method, HttpMethodAttribute? Attribute)> Operations =
		[.. Interfaces.SelectMany(t => t.GetMethods().Select(m => (t, m, m.GetCustomAttribute<HttpMethodAttribute>())))];

	private static string NameOf((Type Interface, MethodInfo Method, HttpMethodAttribute? Attribute) operation)
		=> $"{operation.Interface.FullName}.{operation.Method.Name}";

	[Fact]
	public void TheAssembly_HasEndpointsToCheck()
		=> Operations.Should().NotBeEmpty("the Sra Command exemplar is implemented, so a rule that sees nothing is broken");

	[Fact]
	public void PublicApi_HasNoOptionalParameters()
	{
		const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

		var optional = ExportedTypes
			.SelectMany(t => t.GetMethods(flags).Cast<MethodBase>().Concat(t.GetConstructors(flags))
				.Where(m => m.IsPublic || (!t.IsSealed && (m.IsFamily || m.IsFamilyOrAssembly)))
				.SelectMany(m => m.GetParameters()
					.Where(p => p.IsOptional || p.HasDefaultValue)
					.Select(p => $"{t.FullName}.{m.Name}({p.Name})")));

		AssertNone(optional, "the public API takes no optional parameters (Sonar S2360): pass CancellationToken.None or a null options object instead");
	}

	[Fact]
	public void InterfaceMethods_AreRefitOperations_EndingWithARequiredCancellationToken()
		=> AssertNone(
			Operations.Where(o => o.Attribute is null
					|| o.Method.GetParameters() is not [.., { ParameterType: var last } token]
					|| last != typeof(CancellationToken)
					|| token.IsOptional)
				.Select(NameOf),
			"every interface method has a Refit verb attribute and takes a required CancellationToken as its last parameter");

	[Fact]
	public void AttributePaths_AreRelative()
		=> AssertNone(
			Operations.Where(o => o.Attribute is { } attribute && !IsRelative(attribute.Path))
				.Select(o => $"{NameOf(o)}: {o.Attribute!.Path}"),
			"paths are relative (no leading slash, scheme or authority) so they append to a base URL with a path prefix, such as Password Safe's BeyondTrust/");

	/// <summary>
	/// Whether <paramref name="path"/> resolves under the base URL: no leading slash, and no colon in the first segment,
	/// which RFC 3986 resolution would read as a scheme.
	/// </summary>
	private static bool IsRelative(string path)
		=> !path.StartsWith('/') && !path.StartsWith('\\') && !path.Split(FirstSegmentEnd)[0].Contains(':', StringComparison.Ordinal);

	private static readonly char[] FirstSegmentEnd = ['/', '?'];

	[Fact]
	public void InterfaceMethods_ReturnModels_NotRawResponses()
		=> AssertNone(
			Operations.Where(o => !IsAllowedReturnType(o.Method.ReturnType)).Select(o => $"{NameOf(o)}: {o.Method.ReturnType}"),
			"methods return Task or Task<T>, never HttpResponseMessage or ApiResponse<T>, which bypass the error mapping");

	private static bool IsAllowedReturnType(Type type)
		=> type == typeof(Task)
			|| (type.IsGenericType
				&& type.GetGenericTypeDefinition() == typeof(Task<>)
				&& type.GetGenericArguments()[0] is var result
				&& result != typeof(HttpResponseMessage)
				&& !typeof(IApiResponse).IsAssignableFrom(result));

	[Fact]
	public void InterfaceShortNames_AreUniqueAcrossTheAssembly()
		=> AssertNone(
			Interfaces.GroupBy(i => i.Name).Where(g => g.Count() > 1).Select(g => $"{g.Key}: {string.Join(", ", g.Select(i => i.FullName))}"),
			"InventoryTests resolves docs/endpoints rows by interface short name, so two interfaces of one name would merge");

	/// <summary>The clients and their shared bases, whose properties are the endpoint groups.</summary>
	private static readonly List<Type> GroupOwners =
		[.. ExportedTypes.Where(t => t.IsClass && t.IsSubclassOf(typeof(BeyondTrustClientBase)))];


	[Fact]
	public void PropertyNames_AreUniqueWithinEachClient()
	{
		GroupOwners.Should().HaveCount(10, "nine clients and SraClientBase, the endpoints PRA and RS share");

		AssertNone(
			GroupOwners.SelectMany(t => t.GetProperties(BindingFlags.Public | BindingFlags.Instance)
				.GroupBy(p => p.Name)
				.Where(g => g.Count() > 1)
				.Select(g => $"{t.Name}.{g.Key}")),
			"each endpoint group is one property of its client (a property hiding another with new would shadow it)");
	}
}
