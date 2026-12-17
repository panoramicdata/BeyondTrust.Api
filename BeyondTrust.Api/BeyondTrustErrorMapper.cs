using System.Text.Json;
using System.Xml;
using System.Xml.Linq;

namespace BeyondTrust.Api;

/// <summary>
/// Turns a non-success response into a <see cref="BeyondTrustApiException"/>. The BeyondTrust APIs return errors in several
/// shapes, so the message is read tolerantly: from a JSON object's <c>message</c>, <c>error_description</c> (OAuth),
/// <c>detail</c> or <c>title</c> (ProblemDetails), <c>error</c>, <c>reason</c> or <c>error_message</c> (a string, or an
/// object holding one of those); from a JSON string (Password Safe); from the text of an XML <c>&lt;error&gt;</c> element
/// (the legacy Command API); else from a plain-text body; else a fallback naming the status. HTML pages are not used.
/// </summary>
internal static class BeyondTrustErrorMapper
{
	/// <summary>The longest plain-text body used as a message.</summary>
	internal const int MaxTextLength = 500;

	private static readonly string[] MessageProperties = ["message", "error_description", "detail", "title", "error", "reason", "error_message"];

	public static async Task<Exception?> CreateAsync(HttpResponseMessage response)
	{
		if (response.IsSuccessStatusCode)
		{
			return null;
		}

		var body = await ReadBodyAsync(response).ConfigureAwait(false);
		var text = ParseMessage(body)
			?? $"HTTP {(int)response.StatusCode} ({response.ReasonPhrase ?? response.StatusCode.ToString()})";
		return new BeyondTrustApiException(response.StatusCode, text, RetryAfter(response));
	}

	/// <summary>The error text in <paramref name="body"/>, or <see langword="null"/> when it holds none.</summary>
	internal static string? ParseMessage(string body)
	{
		var trimmed = body.Trim();
		if (trimmed.Length == 0)
		{
			return null;
		}

		var message = trimmed[0] switch
		{
			'<' => XmlError(trimmed),
			'{' or '[' or '"' => ParseJson(trimmed),
			_ => trimmed
		};
		return message is null ? null : Truncate(message);
	}

	// A JSON message is capped as plain text is: some APIs put a stack trace or the whole request in it.
	private static string Truncate(string text) => text.Length > MaxTextLength ? text[..MaxTextLength] + "..." : text;

	private static string? ParseJson(string body)
	{
		try
		{
			using var document = JsonDocument.Parse(body);
			return document.RootElement.ValueKind == JsonValueKind.String ? Text(document.RootElement) : FindMessage(document.RootElement, 0);
		}
		catch (JsonException)
		{
			return null;
		}
	}

	private static string? FindMessage(JsonElement element, int depth)
	{
		if (element.ValueKind != JsonValueKind.Object)
		{
			return null;
		}

		foreach (var name in MessageProperties)
		{
			// One level down: {"error": {"message": "..."}}.
			if (element.TryGetProperty(name, out var property)
				&& (Text(property) ?? (depth == 0 ? FindMessage(property, 1) : null)) is { } found)
			{
				return found;
			}
		}

		return depth == 0 ? null : FirstDetail(element);
	}

	/// <summary>Within an error object, <c>{"error": {"details": [{"message": "..."}]}}</c>: the first detail's message.</summary>
	private static string? FirstDetail(JsonElement error)
		=> error.TryGetProperty("details", out var details) && details.ValueKind == JsonValueKind.Array
			? details.EnumerateArray().Select(DetailMessage).FirstOrDefault(m => m is not null)
			: null;

	private static string? DetailMessage(JsonElement detail)
		=> detail.ValueKind == JsonValueKind.Object && detail.TryGetProperty("message", out var message) ? Text(message) : null;

	/// <summary>The text of an XML document whose root is <c>&lt;error&gt;</c>, or <see langword="null"/> (an HTML page, say).</summary>
	private static string? XmlError(string body)
	{
		try
		{
			using var reader = XmlReader.Create(new StringReader(body), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
			var root = XDocument.Load(reader).Root!;
			return root.Name.LocalName == "error" && root.Value.Trim() is { Length: > 0 } text ? text : null;
		}
		catch (XmlException)
		{
			return null;
		}
	}

	/// <summary>The trimmed text of a JSON string, or <see langword="null"/> when it is not a string or is blank.</summary>
	private static string? Text(JsonElement value)
		=> value.ValueKind == JsonValueKind.String && value.GetString()!.Trim() is { Length: > 0 } text ? text : null;

	/// <summary>The wait the response asks for: a <c>Retry-After</c> delta, or the time until its date (never negative).</summary>
	internal static TimeSpan? RetryAfter(HttpResponseMessage response)
	{
		var header = response.Headers.RetryAfter;
		if (header?.Delta is { } delta)
		{
			return delta;
		}

		if (header?.Date is { } date)
		{
			var wait = date - DateTimeOffset.UtcNow;
			return wait > TimeSpan.Zero ? wait : TimeSpan.Zero;
		}

		return null;
	}

	private static async Task<string> ReadBodyAsync(HttpResponseMessage response)
	{
		try
		{
			return await response.Content.ReadAsStringAsync().ConfigureAwait(false);
		}
		catch (Exception exception) when (exception is InvalidOperationException or HttpRequestException or IOException)
		{
			// An unsupported charset in Content-Type, or a connection lost while reading: report the status, not the read.
			return string.Empty;
		}
	}
}
