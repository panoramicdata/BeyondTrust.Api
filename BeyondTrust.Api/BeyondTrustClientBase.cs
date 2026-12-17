using Refit;
using BeyondTrust.Api.Authentication;
using BeyondTrust.Api.Handlers;
using BeyondTrust.Api.Serialization;

namespace BeyondTrust.Api;

/// <summary>
/// The shared base of every BeyondTrust client: one HTTP pipeline (optional read-only guard, authentication, retries) and
/// the Refit settings every endpoint group is created with.
/// </summary>
/// <remarks>
/// Non-success responses raise <see cref="BeyondTrustApiException"/>; a failure to send raises the transport's own
/// exception (such as <see cref="HttpRequestException"/>, or <see cref="TimeoutException"/> when an attempt exceeds the
/// timeout). A client is thread-safe and intended to be long-lived; dispose it when done.
/// </remarks>
public abstract class BeyondTrustClientBase : IDisposable
{
	private readonly HttpMessageHandler _pipeline;
	private readonly HttpMessageInvoker _tokenSender;
	private readonly HttpClient _httpClient;

	private protected BeyondTrustClientBase(BeyondTrustClientOptions options, HttpMessageHandler innerHandler)
	{
		ArgumentNullException.ThrowIfNull(innerHandler);
		Validated(options);
		BaseAddress = CreateBaseAddress(options.EffectiveBaseUrl);
		var retry = new RetryHandler(options) { InnerHandler = innerHandler };
		// Token and sign-in requests are retried and timed like any request, but skip authentication and the read-only guard.
		_tokenSender = new HttpMessageInvoker(retry, disposeHandler: false);
		Authenticator = options.CreateAuthenticator(_tokenSender, BaseAddress);
		_pipeline = CreatePipeline(options, BaseAddress, retry, Authenticator);
		_httpClient = new HttpClient(_pipeline, disposeHandler: false)
		{
			BaseAddress = BaseAddress,
			// The per-attempt timeout is applied inside RetryHandler so retries and Retry-After waits are not cut short.
			Timeout = System.Threading.Timeout.InfiniteTimeSpan
		};
		Settings = CreateSettings(options.JsonOptions);
	}

	/// <summary>The base address every endpoint path is appended to, always ending in <c>/</c>.</summary>
	public Uri BaseAddress { get; }

	/// <summary>The client's authenticator.</summary>
	private protected BeyondTrustAuthenticator Authenticator { get; }

	/// <summary>The Refit settings shared by every endpoint group of this client.</summary>
	internal RefitSettings Settings { get; }

	internal T For<T>() => RestService.For<T>(_httpClient, Settings);

	/// <inheritdoc />
	public void Dispose()
	{
		Dispose(true);
		GC.SuppressFinalize(this);
	}

	/// <summary>Releases the HTTP pipeline and the authenticator.</summary>
	protected virtual void Dispose(bool disposing)
	{
		if (disposing)
		{
			_httpClient.Dispose();
			_tokenSender.Dispose();
			_pipeline.Dispose();
			Authenticator.Dispose();
		}
	}

	/// <summary>The Refit settings for a client whose payloads use <paramref name="json"/>.</summary>
	internal static RefitSettings CreateSettings(System.Text.Json.JsonSerializerOptions json) => new()
	{
		ContentSerializer = new BeyondTrustContentSerializer(json),
		// Interface paths are relative (no leading slash) so they append to a path-prefixed BaseUrl.
		UrlResolution = UrlResolutionMode.Rfc3986,
		UrlParameterFormatter = new BeyondTrustUrlParameterFormatter(),
		// OpenAPI's default for a query array (style form, explode true) is one parameter per item (ids=1&ids=2).
		CollectionFormat = CollectionFormat.Multi,
		FormUrlEncodedParameterFormatter = new BeyondTrustFormFormatter(),
		// Unbuffered, Refit sends a serialized body as a read-once push stream, which cannot be retried.
		Buffered = true,
		ExceptionFactory = response => new ValueTask<Exception?>(BeyondTrustErrorMapper.CreateAsync(response)),
		// Refit would wrap every exception thrown while sending in its ApiRequestException; surface them as themselves.
		TransportExceptionFactory = static (_, exception, _) => exception
	};

	// Validation comes before the transport is created, so invalid options do not leave an undisposed network handler.
	private protected static TOptions Validated<TOptions>(TOptions options)
		where TOptions : BeyondTrustClientOptions
	{
		ArgumentNullException.ThrowIfNull(options);
		options.Validate();
		return options;
	}

	// Trimmed as validation parsed it: appending the slash to untrimmed text would put a %20 segment in every path.
	private static Uri CreateBaseAddress(string baseUrl)
	{
		var trimmed = baseUrl.Trim();
		return new(trimmed.EndsWith('/') ? trimmed : trimmed + "/");
	}

	private static HttpMessageHandler CreatePipeline(BeyondTrustClientOptions options, Uri baseAddress, RetryHandler retry, BeyondTrustAuthenticator authenticator)
	{
		HttpMessageHandler handler = new AuthenticationHandler(authenticator, options.DefaultHeaders()) { InnerHandler = retry };
		if (options.IsReadOnly)
		{
			handler = new ReadOnlyHandler(baseAddress, options.IsReadOnlyPost, options.IsSideEffectGet) { InnerHandler = handler };
		}

		return handler;
	}
}
