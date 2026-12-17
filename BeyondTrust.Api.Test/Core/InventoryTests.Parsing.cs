using Refit;
using System.Reflection;
using System.Text.RegularExpressions;

namespace BeyondTrust.Api.Test.Core;

public partial class InventoryTests
{
	[Theory]
	[InlineData("/scans/{scan_id}/hosts/{host_id}/", "scans/{}/hosts/{}")]
	[InlineData("api/ad-objects/{id}?perPage=1", "api/ad-objects/{}")]
	[InlineData("/api/v1/importsession/<id>/approve_all", "api/v1/importsession/{}/approve_all")]
	[InlineData("columns", "columns")]
	[InlineData("api/command?action=check_health", "api/command?action=check_health")]
	[InlineData("/api/reporting?generate_report=Team&start_time={start}", "api/reporting?generate_report=Team")]
	[InlineData("api/command?lsid={lsid}&action=terminate_session", "api/command?action=terminate_session")]
	[InlineData("api/command?action={action}", "api/command")]
	public void Normalize_IgnoresSlashesQueriesAndPlaceholderNames_ButKeepsTheXmlApiSelector(string path, string expected)
		=> Normalize(path).Should().Be(expected);

	/// <summary>
	/// The path without its query string and leading or trailing slashes, with every placeholder (<c>{name}</c> or the
	/// reference's <c>&lt;name&gt;</c>) reduced to <c>{}</c>. The <c>/api/vN/</c> prefix is kept, and so is the literal
	/// <c>action=</c> or <c>generate_report=</c> of the XML Command and Reporting APIs, which picks the operation.
	/// </summary>
	internal static string Normalize(string path)
	{
		var parts = path.Split('?', 2);
		var normalized = PlaceholderRegex().Replace(parts[0].Trim('/'), "{}");
		var selector = parts.Length > 1 ? parts[1].Split('&').FirstOrDefault(SelectorRegex().IsMatch) : null;
		return selector is null ? normalized : normalized + "?" + selector;
	}

	[GeneratedRegex(@"\{[^}]*\}|<[^>]*>")]
	private static partial Regex PlaceholderRegex();

	[GeneratedRegex(@"^(action|generate_report)=\w+$")]
	private static partial Regex SelectorRegex();

	/// <summary>Documented operations served by something other than a Refit method: the real-time state web socket and Password Safe's sign-in and sign-out.</summary>
	/// <remarks>A property, not a field: static field initializers in different partial files run in no defined order.</remarks>
	private static IEnumerable<Operation> NonRefitOperations =>
	[
		new(nameof(RsRealTimeStateClient), nameof(RsRealTimeStateClient.ConnectAsync), "GET", "nw"),
		new(nameof(PasswordSafeClient), nameof(PasswordSafeClient.SignInAsync), "POST", "api/public/v3/auth/signappin"),
		new(nameof(PasswordSafeClient), nameof(PasswordSafeClient.SignInAsync), "POST", "api/public/v3/auth/connect/token"),
		new(nameof(PasswordSafeClient), nameof(PasswordSafeClient.SignOutAsync), "POST", "api/public/v3/auth/signout")
	];

	[GeneratedRegex(@"^\| (GET|POST|PATCH|DELETE|PUT) \| `([^`]+)` \|([^|]*)\|([^|]*)\|$")]
	private static partial Regex RowRegex();

	private static List<Row> ParseRows()
	{
		var rows = new List<Row>();
		foreach (var file in Directory.GetFiles(Path.Combine(RepoRoot, "docs", "endpoints"), "*.md").Order(StringComparer.Ordinal))
		{
			var lines = File.ReadAllLines(file);
			for (var i = 0; i < lines.Length; i++)
			{
				if (RowRegex().Match(lines[i].TrimEnd()) is { Success: true } match)
				{
					rows.Add(new Row(
						Path.GetFileName(file),
						i + 1,
						Path.GetFileNameWithoutExtension(file),
						match.Groups[1].Value,
						match.Groups[2].Value,
						SplitCell(match.Groups[3].Value),
						SplitCell(match.Groups[4].Value)));
				}
			}
		}

		return rows;
	}

	private static string[] SplitCell(string cell)
		=> [.. cell.Replace("`", string.Empty, StringComparison.Ordinal).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];

	private static HashSet<string> ReadPendingCategories()
		=> [.. File.ReadAllLines(Path.Combine(RepoRoot, "docs", "pending-categories.txt"))
			.Select(l => l.Trim())
			.Where(l => l.Length > 0 && !l.StartsWith('#'))];

	private static List<Operation> FindOperations()
		=> [.. typeof(BeyondTrustClientBase).Assembly.GetExportedTypes()
			.Where(t => t.IsInterface)
			.SelectMany(t => t.GetMethods()
				.Select(m => (Method: m, Attribute: m.GetCustomAttribute<HttpMethodAttribute>()))
				.Where(x => x.Attribute is not null)
				.Select(x => new Operation(t.Name, x.Method.Name, x.Attribute!.Method.Method, Normalize(x.Attribute.Path))))
			.Concat(NonRefitOperations)];

	private static string FindRepoRoot()
	{
		var directory = new DirectoryInfo(AppContext.BaseDirectory);
		while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "BeyondTrust.Api.slnx")))
		{
			directory = directory.Parent;
		}

		return directory?.FullName ?? throw new InvalidOperationException("Could not find the repository root (BeyondTrust.Api.slnx).");
	}
}
