using Microsoft.Extensions.Logging;
using System.Diagnostics.CodeAnalysis;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;

namespace BeyondTrust.Api;

/// <summary>
/// The settings every BeyondTrust client shares: where to connect, read-only mode, certificate trust, timeouts, retries and
/// logging. Each client has its own derived options class that adds its credentials. The values are read once when the
/// client is constructed; changing this object afterwards does not affect an existing client.
/// </summary>
[SuppressMessage("Major Bug", "S3928:Parameter names used into ArgumentException constructors should match an existing one", Justification = "The options object is the argument: Validate names the invalid option property in ParamName, a contract OptionsTests pin.")]
public abstract class BeyondTrustClientOptions
{
	private static readonly TimeSpan MaxTimerDuration = TimeSpan.FromMilliseconds(int.MaxValue);

	private protected BeyondTrustClientOptions()
	{
	}

	/// <summary>
	/// The absolute base URL endpoint paths are appended to (a path prefix is kept). Leave it empty to use the client's
	/// default, where it has one. It must not contain credentials, a query string or a fragment.
	/// </summary>
	public string? BaseUrl { get; set; }

	/// <summary>
	/// When <see langword="true"/>, the client refuses (with <see cref="BeyondTrustReadOnlyException"/>, before anything is sent)
	/// every request that could change BeyondTrust or send something: any method other than GET and HEAD, except the
	/// client's documented read-only POSTs (sign-in, searches and queries), and the few GETs that act.
	/// </summary>
	public bool IsReadOnly { get; set; }

	/// <summary>
	/// The SHA-256 thumbprint (hex, case and separators ignored) of a server certificate to trust even when it fails normal
	/// validation, such as an on-premises deployment's self-signed certificate. Other certificates are still validated
	/// normally. Ignored when <see cref="ServerCertificateValidationCallback"/> is set, and when an inner
	/// <see cref="HttpMessageHandler"/> is supplied to the client.
	/// </summary>
	public string? TrustedServerCertificateThumbprint { get; set; }

	/// <summary>
	/// Full control over server certificate validation. Takes precedence over <see cref="TrustedServerCertificateThumbprint"/>.
	/// Ignored when an inner <see cref="HttpMessageHandler"/> is supplied to the client.
	/// </summary>
	public Func<X509Certificate2?, X509Chain?, SslPolicyErrors, bool>? ServerCertificateValidationCallback { get; set; }

	/// <summary>
	/// HTTP timeout per attempt, covering sending the request and receiving the response headers. It does not include retry
	/// back-off. An attempt that exceeds it raises a <see cref="TimeoutException"/>; caller cancellation still raises
	/// <see cref="OperationCanceledException"/>. Must be greater than zero and at most <see cref="int.MaxValue"/> milliseconds.
	/// </summary>
	public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(100);

	/// <summary>
	/// Maximum retries of a transient failure. Any verb is retried on 429 (rate limited) and 503; other 5xx responses are
	/// retried only for idempotent verbs (GET, HEAD, PUT, DELETE), never POST or PATCH. A connection that could not be
	/// established is retried for any verb, since nothing was sent. Requests with a stream body are never retried.
	/// </summary>
	public int MaxRetries { get; set; } = 3;

	/// <summary>Initial back-off, doubled on each retry (up to <see cref="MaxRetryDelay"/>). Must not be negative.</summary>
	public TimeSpan RetryBaseDelay { get; set; } = TimeSpan.FromSeconds(1);

	/// <summary>
	/// The longest single wait before a retry. A 429 or 503 whose <c>Retry-After</c> asks for longer is not retried: it
	/// raises <see cref="BeyondTrustApiException"/> at once, carrying <see cref="BeyondTrustApiException.RetryAfter"/>. Must be greater
	/// than zero and at most <see cref="int.MaxValue"/> milliseconds.
	/// </summary>
	public TimeSpan MaxRetryDelay { get; set; } = TimeSpan.FromSeconds(60);

	/// <summary>Optional logger. Credentials and query strings are never logged; only the method and path are.</summary>
	public ILogger? Logger { get; set; }

	/// <summary>The base URL used when <see cref="BaseUrl"/> is empty, or <see langword="null"/> when one must be given.</summary>
	private protected abstract string? DefaultBaseUrl { get; }

	/// <summary>The base URL the client uses.</summary>
	internal string EffectiveBaseUrl => string.IsNullOrWhiteSpace(BaseUrl) ? DefaultBaseUrl ?? string.Empty : BaseUrl;

	/// <summary>The clock token expiry is judged by; replaced only by tests.</summary>
	internal TimeProvider TimeProvider { get; set; } = TimeProvider.System;

	/// <summary>The JSON options of this API's naming style.</summary>
	internal abstract System.Text.Json.JsonSerializerOptions JsonOptions { get; }

	/// <summary>
	/// Whether the client may follow redirects. Only when every credential travels in <c>Authorization</c>, which
	/// <see cref="SocketsHttpHandler"/> drops on a redirect; it forwards a <c>Cookie</c> or custom header to any host.
	/// </summary>
	internal virtual bool AllowRedirects => true;

	/// <summary>Headers sent on every request beside the credentials (an API version, say).</summary>
	internal virtual IReadOnlyList<KeyValuePair<string, string>> DefaultHeaders() => [];

	/// <summary>
	/// Creates the authenticator. <paramref name="sender"/> sends token and sign-in requests through the retry handler only,
	/// and <paramref name="baseAddress"/> is the client's base address.
	/// </summary>
	internal abstract Authentication.BeyondTrustAuthenticator CreateAuthenticator(HttpMessageInvoker sender, Uri baseAddress);

	/// <summary>
	/// Whether a POST to <paramref name="relativePath"/> (relative to the base URL, no leading slash) only reads, so a
	/// read-only client may send it.
	/// </summary>
	internal abstract bool IsReadOnlyPost(string relativePath);

	/// <summary>
	/// Whether a GET (or HEAD) to <paramref name="relativePath"/> (relative to the base URL, no leading or trailing slash)
	/// changes something, such as sending a test message, so a read-only client refuses it.
	/// </summary>
	internal abstract bool IsSideEffectGet(string relativePath);

	/// <summary>Throws when the credentials are missing or incomplete.</summary>
	private protected abstract void ValidateCredentials();

	internal void Validate()
	{
		ValidateBaseUrl();
		ValidateCredentials();
		if (BeyondTrustTransport.NormalizeThumbprint(TrustedServerCertificateThumbprint) is { Length: not 64 })
		{
			throw new ArgumentException(
				"TrustedServerCertificateThumbprint must be a SHA-256 thumbprint (64 hex digits).",
				nameof(TrustedServerCertificateThumbprint));
		}


		ArgumentOutOfRangeException.ThrowIfNegative(MaxRetries);
		// The upper bounds are those of CancellationTokenSource.CancelAfter and Task.Delay, which would otherwise throw on
		// the first request rather than here.
		ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(Timeout, TimeSpan.Zero);
		ArgumentOutOfRangeException.ThrowIfGreaterThan(Timeout, MaxTimerDuration);
		ArgumentOutOfRangeException.ThrowIfLessThan(RetryBaseDelay, TimeSpan.Zero);
		ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(MaxRetryDelay, TimeSpan.Zero);
		ArgumentOutOfRangeException.ThrowIfGreaterThan(MaxRetryDelay, MaxTimerDuration);
	}

	private void ValidateBaseUrl()
	{
		var baseUrl = EffectiveBaseUrl;
		if (baseUrl.Length == 0)
		{
			throw new ArgumentException("BaseUrl is required for this client.", nameof(BaseUrl));
		}

		// Absolute alone is not enough: on Linux a rooted path such as "/relative/path" parses as a file:// URI.
		if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var baseUri)
			|| (baseUri.Scheme != Uri.UriSchemeHttp && baseUri.Scheme != Uri.UriSchemeHttps))
		{
			throw new ArgumentException("BaseUrl must be an absolute http or https URL.", nameof(BaseUrl));
		}

		// HttpClient never sends user info, and it would appear in logs and exception messages that show the URL.
		if (baseUri.UserInfo.Length > 0)
		{
			throw new ArgumentException("BaseUrl must not contain credentials: set them on the options instead.", nameof(BaseUrl));
		}

		// Endpoint paths are appended to BaseUrl, which a query string or fragment would swallow.
		if (baseUri.Query.Length > 0 || baseUri.Fragment.Length > 0)
		{
			throw new ArgumentException("BaseUrl must not have a query string or fragment.", nameof(BaseUrl));
		}
	}

	/// <summary>
	/// Throws naming <paramref name="name"/> when <paramref name="value"/>, a credential sent in a header, is empty or holds
	/// a control character: the header is added without validation (PS-Auth needs that), so a CR LF in a key would
	/// inject a header line of its own into every request.
	/// </summary>
	private protected static void Require(string? value, string name)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			throw new ArgumentException($"{name} is required.", name);
		}

		if (value.Any(char.IsControl))
		{
			throw new ArgumentException($"{name} must not contain line breaks or other control characters.", name);
		}
	}
}
