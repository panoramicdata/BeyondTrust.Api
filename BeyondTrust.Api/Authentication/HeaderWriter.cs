namespace BeyondTrust.Api.Authentication;

/// <summary>Sets request headers, replacing any value already present.</summary>
internal static class HeaderWriter
{
	/// <summary>Sets each header on <paramref name="request"/>.</summary>
	public static void Set(HttpRequestMessage request, IEnumerable<KeyValuePair<string, string>> headers)
	{
		foreach (var (name, value) in headers)
		{
			request.Headers.Remove(name);
			// Without validation: PS-Auth is not a scheme the header parser knows. Options reject control characters.
			request.Headers.TryAddWithoutValidation(name, value);
		}
	}
}
