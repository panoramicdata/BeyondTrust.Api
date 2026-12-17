using System.Text.RegularExpressions;

namespace BeyondTrust.Api.ReadOnly;

/// <summary>
/// One API's exceptions to the read-only rule: the POSTs that only read (a read-only client sends them) and the GETs that
/// act (a read-only client refuses them). Each is a path template relative to the base URL, with no leading or trailing
/// slash: <c>{name}</c> stands for any one segment and <c>{#}</c> for a numeric one.
/// </summary>
internal sealed partial class ReadOnlyRoutes(IReadOnlyList<string> readOnlyPosts, IReadOnlyList<string> sideEffectGets)
{
	private static readonly TimeSpan MatchTimeout = TimeSpan.FromSeconds(1);

	private readonly Regex _readOnlyPosts = Build(readOnlyPosts);
	private readonly Regex _sideEffectGets = Build(sideEffectGets);

	/// <summary>Whether a POST to <paramref name="relativePath"/> only reads.</summary>
	public bool IsReadOnlyPost(string relativePath) => _readOnlyPosts.IsMatch(relativePath);

	/// <summary>Whether a GET to <paramref name="relativePath"/> acts, so a read-only client refuses it.</summary>
	public bool IsSideEffectGet(string relativePath) => _sideEffectGets.IsMatch(relativePath);

	/// <summary>A regex matching any of <paramref name="templates"/> exactly, or nothing when there are none.</summary>
	internal static Regex Build(IReadOnlyList<string> templates)
		=> templates.Count == 0
			? Never()
			: new Regex("^(?:" + string.Join('|', templates.Select(ToPattern)) + ")$", RegexOptions.CultureInvariant, MatchTimeout);

	/// <summary>Escapes a path template, then turns <c>{#}</c> into a numeric segment and any other <c>{name}</c> into one segment.</summary>
	internal static string ToPattern(string template)
		=> AnySegment().Replace(NumericSegment().Replace(Regex.Escape(template), "[0-9]+"), "[^/]+");

	// Regex.Escape escapes '{' and '#' but not '}'.
	[GeneratedRegex(@"\\\{\\#\}", RegexOptions.CultureInvariant)]
	private static partial Regex NumericSegment();

	[GeneratedRegex(@"\\\{[^}]*\}", RegexOptions.CultureInvariant)]
	private static partial Regex AnySegment();

	[GeneratedRegex("(?!)", RegexOptions.CultureInvariant)]
	private static partial Regex Never();
}
