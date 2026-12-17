using Refit;
using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Xml;
using System.Xml.Serialization;
using BeyondTrust.Api.Models;

namespace BeyondTrust.Api.Serialization;

/// <summary>
/// Refit content serializer for BeyondTrust: request bodies are written as JSON with the client's options, or as
/// <c>multipart/form-data</c> for a <see cref="BeyondTrustMultipartRequest"/>. Responses are read as JSON, except that an
/// XML response (the legacy PRA and RS Command and Reporting APIs) is read with <see cref="XmlSerializer"/>. Bodies are
/// buffered, so a request can be retried.
/// </summary>
/// <param name="options">The JSON options of the client.</param>
internal sealed class BeyondTrustContentSerializer(JsonSerializerOptions options) : IHttpContentSerializer, IReflectionFieldNameProvider
{
	private static readonly ConcurrentDictionary<Type, XmlSerializer> XmlSerializers = new();

	private static readonly XmlReaderSettings XmlSettings = new()
	{
		DtdProcessing = DtdProcessing.Prohibit,
		XmlResolver = null,
		IgnoreWhitespace = true
	};

	private readonly SystemTextJsonContentSerializer _json = new(options);

	/// <summary>The JSON options requests are written and responses read with.</summary>
	public JsonSerializerOptions Options { get; } = options;

	/// <inheritdoc />
	public HttpContent ToHttpContent<T>(T item)
	{
		ArgumentNullException.ThrowIfNull(item);
		if (item is BeyondTrustMultipartRequest multipart)
		{
			return MultipartEncoder.Encode(multipart);
		}

		// StringContent is a ByteArrayContent: buffered, so it can be replayed on retry or with a renewed token.
		return new StringContent(
			JsonSerializer.Serialize(item, item.GetType(), Options),
			Encoding.UTF8,
			new MediaTypeHeaderValue("application/json"));
	}

	/// <inheritdoc />
	public async Task<T?> FromHttpContentAsync<T>(HttpContent content, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(content);
		if (!IsXml(content.Headers.ContentType?.MediaType))
		{
			return await _json.FromHttpContentAsync<T>(content, cancellationToken).ConfigureAwait(false);
		}

		var stream = await content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
		await using (stream.ConfigureAwait(false))
		{
			using var reader = XmlReader.Create(stream, XmlSettings);
			return (T?)XmlSerializers.GetOrAdd(typeof(T), static t => new XmlSerializer(t)).Deserialize(reader);
		}
	}

	/// <inheritdoc />
	public string? GetFieldNameForProperty(PropertyInfo propertyInfo)
		=> propertyInfo.GetCustomAttribute<System.Text.Json.Serialization.JsonPropertyNameAttribute>()?.Name;

	/// <summary>Whether <paramref name="mediaType"/> is XML (<c>text/xml</c>, <c>application/xml</c> or <c>+xml</c>).</summary>
	internal static bool IsXml(string? mediaType)
		=> mediaType is not null
			&& (mediaType.EndsWith("/xml", StringComparison.OrdinalIgnoreCase) || mediaType.EndsWith("+xml", StringComparison.OrdinalIgnoreCase));
}
