using System.Net;
using System.Net.Http.Headers;

namespace BeyondTrust.Api.Test.Support;

/// <summary>One part of a recorded multipart/form-data body.</summary>
internal sealed record RecordedPart(string? Name, string? FileName, string? ContentType, byte[] Bytes)
{
	public string Text => System.Text.Encoding.UTF8.GetString(Bytes);
}

internal sealed record RecordedCall(HttpMethod Method, Uri Uri, string? Body, HttpRequestHeaders Headers)
{
	/// <summary>The request Content-Type media type, or <see langword="null"/> without a body.</summary>
	public string? ContentType { get; init; }

	/// <summary>
	/// The Authorization header as it was when the request arrived. <see cref="Headers"/> is the live collection, which a
	/// handler that resends the same request (retry, re-login) changes afterwards.
	/// </summary>
	public string? Authorization { get; init; }

	/// <summary>The raw bytes of a non-multipart body, or <see langword="null"/>.</summary>
	public byte[]? BodyBytes { get; init; }

	/// <summary>The parts of a multipart body, in order; empty for other bodies.</summary>
	public IReadOnlyList<RecordedPart> Parts { get; init; } = [];
}

/// <summary>
/// A transport that answers each API request with the next queued response, recording it in <see cref="Calls"/>. Token,
/// sign-in and sign-out requests are answered by a fake authority and recorded in <see cref="AuthorityCalls"/> instead,
/// unless <see cref="AnswersAuthority"/> is turned off.
/// </summary>
internal sealed class StubHandler : HttpMessageHandler
{
	/// <summary>The access token the fake authority issues.</summary>
	public const string Token = "fake-token";

	/// <summary>The session cookie the fake Password Safe sign-in sets.</summary>
	public const string SessionCookie = "ASP.NET_SessionId=fake-session";

	private static readonly string[] TokenPaths = ["/oauth2/token", "/oauth/connect/token", "/api/public/v3/auth/connect/token"];

	private readonly Queue<Func<HttpResponseMessage>> _responses = new();

	public List<RecordedCall> Calls { get; } = [];

	/// <summary>The token, sign-in and sign-out requests the fake authority answered.</summary>
	public List<RecordedCall> AuthorityCalls { get; } = [];

	/// <summary>Whether token, sign-in and sign-out requests are answered by the fake authority (the default).</summary>
	public bool AnswersAuthority { get; set; } = true;

	public void Enqueue(HttpStatusCode status, string json = "{}", Action<HttpResponseMessage>? configure = null)
		=> _responses.Enqueue(() =>
		{
			var response = new HttpResponseMessage(status)
			{
				Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
			};
			configure?.Invoke(response);
			return response;
		});

	/// <summary>Queues a binary download: the given bytes, media type and <c>attachment; filename=...</c> disposition.</summary>
	public void EnqueueFile(byte[] bytes, string contentType, string fileName)
		=> _responses.Enqueue(() =>
		{
			var content = new ByteArrayContent(bytes);
			content.Headers.ContentType = new MediaTypeHeaderValue(contentType);
			content.Headers.ContentDisposition = new ContentDispositionHeaderValue("attachment") { FileName = fileName };
			return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
		});

	protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
	{
		var call = await RecordAsync(request, cancellationToken);
		if (AnswersAuthority && Authority(request) is { } answer)
		{
			AuthorityCalls.Add(call);
			return answer;
		}

		Calls.Add(call);
		return _responses.Dequeue()();
	}

	private static async Task<RecordedCall> RecordAsync(HttpRequestMessage request, CancellationToken cancellationToken)
	{
		// Each body is read exactly once, as a real transport would, so non-seekable streams work.
		// A multipart body is recorded part by part (Body and BodyBytes stay null); any other body as bytes and UTF-8 text.
		var content = request.Content;
		var parts = content is MultipartContent multipart ? await RecordPartsAsync(multipart, cancellationToken) : [];
		var bytes = content is null or MultipartContent ? null : await content.ReadAsByteArrayAsync(cancellationToken);
		var body = bytes is null ? null : System.Text.Encoding.UTF8.GetString(bytes);
		return new RecordedCall(request.Method, request.RequestUri!, body, request.Headers)
		{
			ContentType = content?.Headers.ContentType?.MediaType,
			Authorization = request.Headers.Authorization?.ToString(),
			BodyBytes = bytes,
			Parts = parts
		};
	}

	private static HttpResponseMessage? Authority(HttpRequestMessage request)
	{
		var path = request.RequestUri!.AbsolutePath;
		if (request.Method != HttpMethod.Post)
		{
			return null;
		}

		if (TokenPaths.Any(p => path.EndsWith(p, StringComparison.Ordinal)))
		{
			return new HttpResponseMessage(HttpStatusCode.OK)
			{
				Content = new StringContent($$"""{"access_token":"{{Token}}","token_type":"Bearer","expires_in":3600}""", System.Text.Encoding.UTF8, "application/json")
			};
		}

		if (path.EndsWith("/api/public/v3/auth/signappin", StringComparison.Ordinal))
		{
			var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json") };
			response.Headers.Add("Set-Cookie", SessionCookie + "; path=/; secure; HttpOnly");
			return response;
		}

		return path.EndsWith("/api/public/v3/auth/signout", StringComparison.Ordinal) ? new HttpResponseMessage(HttpStatusCode.OK) : null;
	}

	private static async Task<List<RecordedPart>> RecordPartsAsync(MultipartContent multipart, CancellationToken cancellationToken)
	{
		var parts = new List<RecordedPart>();
		foreach (var part in multipart)
		{
			var disposition = part.Headers.ContentDisposition;
			parts.Add(new RecordedPart(
				disposition?.Name?.Trim('"'),
				disposition?.FileName?.Trim('"'),
				part.Headers.ContentType?.MediaType,
				await part.ReadAsByteArrayAsync(cancellationToken)));
		}

		return parts;
	}
}
