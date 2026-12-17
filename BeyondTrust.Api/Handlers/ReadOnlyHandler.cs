namespace BeyondTrust.Api.Handlers;

/// <summary>
/// Refuses, before anything is sent, every request a read-only client must not make: anything but GET and HEAD, except a
/// POST the client's options name as read-only; and a GET or HEAD the options name as having a side effect (one that sends a message
/// or replaces a certificate, say).
/// </summary>
/// <param name="baseUri">The client's base address; paths are matched relative to it.</param>
/// <param name="isReadOnlyPost">Whether a POST to a relative path (no trailing slash) only reads.</param>
/// <param name="isSideEffectGet">Whether a GET to a relative path (no trailing slash) changes something.</param>
internal sealed class ReadOnlyHandler(Uri baseUri, Func<string, bool> isReadOnlyPost, Func<string, bool> isSideEffectGet) : DelegatingHandler
{
	/// <inheritdoc />
	protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
	{
		if (!IsAllowed(request))
		{
			throw new BeyondTrustReadOnlyException(request.Method.Method, request.RequestUri!.GetLeftPart(UriPartial.Path));
		}

		return base.SendAsync(request, cancellationToken);
	}

	private bool IsAllowed(HttpRequestMessage request)
	{
		var relative = RelativePath.Of(baseUri, request.RequestUri!)?.TrimEnd('/');
		if (request.Method == HttpMethod.Get || request.Method == HttpMethod.Head)
		{
			// A GET outside the base address is not to BeyondTrust's API, so none of its GETs can act.
			return relative is null || !isSideEffectGet(relative);
		}

		return request.Method == HttpMethod.Post && relative is not null && isReadOnlyPost(relative);
	}
}
