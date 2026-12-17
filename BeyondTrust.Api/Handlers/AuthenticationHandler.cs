using System.Net;
using BeyondTrust.Api.Authentication;

namespace BeyondTrust.Api.Handlers;

/// <summary>
/// Adds the client's fixed headers and credentials to every request. After a 401 it asks the authenticator to renew the
/// credential and, when it can and the body can be replayed, sends the request once more.
/// </summary>
/// <param name="authenticator">The client's authenticator.</param>
/// <param name="defaultHeaders">Headers sent on every request (an API version, say), copied at construction.</param>
internal sealed class AuthenticationHandler(BeyondTrustAuthenticator authenticator, IReadOnlyList<KeyValuePair<string, string>> defaultHeaders)
	: DelegatingHandler
{
	private readonly KeyValuePair<string, string>[] _defaultHeaders = [.. defaultHeaders];

	/// <inheritdoc />
	protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
	{
		HeaderWriter.Set(request, _defaultHeaders);
		var applied = await authenticator.ApplyAsync(request, cancellationToken).ConfigureAwait(false);
		var response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
		if (response.StatusCode != HttpStatusCode.Unauthorized
			|| !RetryHandler.IsReplayable(request.Content)
			|| !await authenticator.InvalidateAsync(applied, cancellationToken).ConfigureAwait(false))
		{
			return response;
		}

		response.Dispose();
		await authenticator.ApplyAsync(request, cancellationToken).ConfigureAwait(false);
		return await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
	}
}
