namespace BeyondTrust.Api.Test.Support;

/// <summary>Exact request assertions shared by every group's tests.</summary>
internal static class RecordedCallAssertions
{
	public const string NoQuery = "";

	public const string Json = "application/json";

	public const string Form = "application/x-www-form-urlencoded";

	/// <summary>
	/// Asserts the method, the escaped path (including any base path prefix), the query (with its leading <c>?</c>, or
	/// <see cref="NoQuery"/>), the body text and, when there is a body, its media type.
	/// </summary>
	public static void ShouldBe(this RecordedCall call, HttpMethod method, string path, string query = NoQuery, string? body = null, string contentType = Json)
	{
		call.Method.Should().Be(method);
		call.Uri.AbsolutePath.Should().Be(path);
		call.Uri.Query.Should().Be(query);
		call.Body.Should().Be(body);
		if (body is not null)
		{
			call.ContentType.Should().Be(contentType);
		}
	}

	/// <summary>The single value of request header <paramref name="name"/>, or <see langword="null"/>.</summary>
	public static string? Header(this RecordedCall call, string name)
		=> call.Headers.TryGetValues(name, out var values) ? string.Join(",", values) : null;
}
