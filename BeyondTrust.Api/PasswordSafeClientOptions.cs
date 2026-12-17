using System.Text.Json;
using BeyondTrust.Api.Authentication;
using BeyondTrust.Api.ReadOnly;

namespace BeyondTrust.Api;

/// <summary>How <see cref="PasswordSafeClient"/> authenticates.</summary>
public enum PasswordSafeAuthenticationMode
{
	/// <summary>
	/// An API registration key and a run-as user (and, if the registration requires it, the user's password), sent as a
	/// <c>PS-Auth</c> header to sign in; the session cookie is used after that.
	/// </summary>
	ApiKey,

	/// <summary>An API registration's OAuth client id and secret, exchanged for a bearer token.</summary>
	OAuth
}

/// <summary>
/// Configuration for <see cref="PasswordSafeClient"/>, the BeyondInsight and Password Safe public API (v3). Set
/// <see cref="BeyondTrustClientOptions.BaseUrl"/> to the instance's <c>BeyondTrust</c> path, such as
/// <c>https://pws.example.com/BeyondTrust/</c> (on premises) or the cloud instance URL with the same path.
/// </summary>
/// <remarks>Redirects are never followed: the session cookie would go to whichever host a redirect names.</remarks>
public sealed class PasswordSafeClientOptions : BeyondTrustClientOptions
{
	/// <summary>The OAuth token endpoint, relative to the base URL.</summary>
	internal const string TokenPath = "api/public/v3/auth/connect/token";

	/// <summary>How the client authenticates. Defaults to <see cref="PasswordSafeAuthenticationMode.ApiKey"/>.</summary>
	public PasswordSafeAuthenticationMode AuthenticationMode { get; set; }

	/// <summary>The API registration key (<see cref="PasswordSafeAuthenticationMode.ApiKey"/>).</summary>
	public string? ApiKey { get; set; }

	/// <summary>
	/// The user the API acts as (<see cref="PasswordSafeAuthenticationMode.ApiKey"/>, required; optional with
	/// <see cref="PasswordSafeAuthenticationMode.OAuth"/>, where it is sent as the <c>RunAs</c> header), such as
	/// <c>DOMAIN\user</c>.
	/// </summary>
	public string? RunAsUserName { get; set; }

	/// <summary>The run-as user's password, when the API registration requires it (<see cref="PasswordSafeAuthenticationMode.ApiKey"/>).</summary>
	public string? RunAsPassword { get; set; }

	/// <summary>The API registration's OAuth client id (<see cref="PasswordSafeAuthenticationMode.OAuth"/>).</summary>
	public string? ClientId { get; set; }

	/// <summary>The API registration's OAuth client secret (<see cref="PasswordSafeAuthenticationMode.OAuth"/>).</summary>
	public string? ClientSecret { get; set; }

	/// <inheritdoc />
	private protected override string? DefaultBaseUrl => null;

	internal override JsonSerializerOptions JsonOptions => BeyondTrustJson.PascalCaseOptions;

	internal override bool AllowRedirects => false;

	internal override bool IsReadOnlyPost(string relativePath) => ReadOnlyRouteTable.PasswordSafe.IsReadOnlyPost(relativePath);

	internal override bool IsSideEffectGet(string relativePath) => ReadOnlyRouteTable.PasswordSafe.IsSideEffectGet(relativePath);

	/// <summary>The <c>PS-Auth</c> header value; the password is wrapped in brackets as the API requires.</summary>
	internal string PsAuthHeader()
		=> RunAsPassword is { Length: > 0 }
			? $"PS-Auth key={ApiKey}; runas={RunAsUserName}; pwd=[{RunAsPassword}];"
			: $"PS-Auth key={ApiKey}; runas={RunAsUserName};";

	internal override BeyondTrustAuthenticator CreateAuthenticator(HttpMessageInvoker sender, Uri baseAddress)
		=> AuthenticationMode == PasswordSafeAuthenticationMode.OAuth
			? new ClientCredentialsAuthenticator(
				sender,
				new ClientCredentialsGrant(
					new Uri(baseAddress, TokenPath),
					ClientId!,
					ClientSecret!,
					ClientCredentialsStyle.FormBody,
					null,
					RunAsUserName is { Length: > 0 } runAs ? [new("RunAs", runAs)] : []),
				TimeProvider)
			: new PasswordSafeSessionAuthenticator(sender, baseAddress, PsAuthHeader(), TimeProvider);

	private protected override void ValidateCredentials()
	{
		if (AuthenticationMode == PasswordSafeAuthenticationMode.OAuth)
		{
			Require(ClientId, nameof(ClientId));
			Require(ClientSecret, nameof(ClientSecret));
			Optional(RunAsUserName, nameof(RunAsUserName));
			return;
		}

		if (AuthenticationMode != PasswordSafeAuthenticationMode.ApiKey)
		{
			throw new ArgumentOutOfRangeException(nameof(AuthenticationMode), AuthenticationMode, "Not a Password Safe authentication mode.");
		}

		Require(ApiKey, nameof(ApiKey));
		Require(RunAsUserName, nameof(RunAsUserName));
		Optional(RunAsPassword, nameof(RunAsPassword));
		// A ';' would end the PS-Auth field early and a ']' the bracketed password, letting the value inject fields.
		RejectCharacters(ApiKey!, nameof(ApiKey), ';');
		RejectCharacters(RunAsUserName!, nameof(RunAsUserName), ';');
		RejectCharacters(RunAsPassword ?? string.Empty, nameof(RunAsPassword), ']');
	}

	private static void Optional(string? value, string name)
	{
		if (value is { Length: > 0 })
		{
			Require(value, name);
		}
	}

	private static void RejectCharacters(string value, string name, char forbidden)
	{
		if (value.Contains(forbidden, StringComparison.Ordinal))
		{
			throw new ArgumentException($"{name} must not contain '{forbidden}': the PS-Auth header cannot carry it.", name);
		}
	}
}
