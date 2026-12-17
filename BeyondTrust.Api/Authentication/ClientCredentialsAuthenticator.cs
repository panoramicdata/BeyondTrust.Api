using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace BeyondTrust.Api.Authentication;

/// <summary>How a client sends its id and secret to an OAuth 2.0 token endpoint.</summary>
internal enum ClientCredentialsStyle
{
	/// <summary>In an HTTP Basic <c>Authorization</c> header (PRA and RS).</summary>
	BasicHeader,

	/// <summary>As <c>client_id</c> and <c>client_secret</c> form fields (EPM and Password Safe).</summary>
	FormBody
}

/// <summary>The settings of an OAuth 2.0 client credentials grant.</summary>
/// <param name="TokenUri">The absolute token endpoint.</param>
/// <param name="ClientId">The client id.</param>
/// <param name="ClientSecret">The client secret.</param>
/// <param name="Style">How the id and secret are sent.</param>
/// <param name="Scope">The scope to request, or <see langword="null"/> for none.</param>
/// <param name="ExtraHeaders">Headers sent with every API request beside the bearer token (Password Safe's <c>RunAs</c>).</param>
internal sealed record ClientCredentialsGrant(
	Uri TokenUri,
	string ClientId,
	string ClientSecret,
	ClientCredentialsStyle Style,
	string? Scope,
	IReadOnlyList<KeyValuePair<string, string>> ExtraHeaders);

/// <summary>
/// Authenticates with an OAuth 2.0 client credentials grant: obtains a bearer token, sends it on every request, and obtains
/// a new one before it expires or after the server rejects it. Token requests skip the read-only guard and are retried
/// like any other request.
/// </summary>
/// <param name="sender">Sends the token request (through the retry handler, not the authentication handler).</param>
/// <param name="grant">The grant settings.</param>
/// <param name="timeProvider">The clock expiry is judged by.</param>
internal sealed class ClientCredentialsAuthenticator(HttpMessageInvoker sender, ClientCredentialsGrant grant, TimeProvider timeProvider)
	: CachedCredentialAuthenticator(timeProvider)
{
	private readonly TimeProvider _timeProvider = timeProvider;

	/// <inheritdoc />
	protected override async Task<Credential> AcquireAsync(CancellationToken cancellationToken)
	{
		using var request = new HttpRequestMessage(HttpMethod.Post, grant.TokenUri) { Content = new FormUrlEncodedContent(Fields()) };
		request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
		if (grant.Style == ClientCredentialsStyle.BasicHeader)
		{
			request.Headers.Authorization = new AuthenticationHeaderValue(
				"Basic",
				Convert.ToBase64String(Encoding.UTF8.GetBytes($"{grant.ClientId}:{grant.ClientSecret}")));
		}

		using var response = await sender.SendAsync(request, cancellationToken).ConfigureAwait(false);
		if (await BeyondTrustErrorMapper.CreateAsync(response).ConfigureAwait(false) is { } error)
		{
			throw error;
		}

		var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
		return Parse(body, _timeProvider.GetUtcNow());
	}

	/// <inheritdoc />
	protected override void Apply(HttpRequestMessage request, string value)
	{
		HeaderWriter.Set(request, grant.ExtraHeaders);
		request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", value);
	}

	/// <summary>Reads a token response: <c>access_token</c>, and <c>expires_in</c> seconds when given.</summary>
	internal static Credential Parse(string body, DateTimeOffset now)
	{
		try
		{
			using var document = JsonDocument.Parse(body);
			var root = document.RootElement;
			return new Credential(AccessToken(root), ExpiresAt(root, now));
		}
		catch (JsonException exception)
		{
			throw new InvalidOperationException("The token endpoint did not return JSON.", exception);
		}
	}

	private static string AccessToken(JsonElement root)
	{
		var token = root.ValueKind == JsonValueKind.Object
			&& root.TryGetProperty("access_token", out var element)
			&& element.ValueKind == JsonValueKind.String
				? element.GetString()
				: null;
		return string.IsNullOrWhiteSpace(token)
			? throw new InvalidOperationException("The token endpoint returned no access_token.")
			: token;
	}

	private static DateTimeOffset? ExpiresAt(JsonElement root, DateTimeOffset now)
		=> root.TryGetProperty("expires_in", out var expiresIn) && expiresIn.ValueKind == JsonValueKind.Number
			? now.AddSeconds(expiresIn.GetDouble())
			: null;

	private List<KeyValuePair<string, string>> Fields()
	{
		List<KeyValuePair<string, string>> fields = [new("grant_type", "client_credentials")];
		if (grant.Style == ClientCredentialsStyle.FormBody)
		{
			fields.Add(new("client_id", grant.ClientId));
			fields.Add(new("client_secret", grant.ClientSecret));
		}

		if (grant.Scope is not null)
		{
			fields.Add(new("scope", grant.Scope));
		}

		return fields;
	}
}
