using System.Globalization;
using System.Text;
using System.Text.Json.Serialization;
using System.Xml.Serialization;
using BeyondTrust.Api.Serialization;

namespace BeyondTrust.Api.Test.Core;

public class SerializerTests
{
	private readonly BeyondTrustContentSerializer _serializer = new(BeyondTrustJson.Options);

	private sealed class Named
	{
		[JsonPropertyName("wire.name")]
		public string? Renamed { get; init; }

		public string? PlainName { get; init; }

		public DateTimeOffset? ModifiedTs { get; init; }
	}

	[Fact]
	public async Task ToHttpContent_IsBufferedJson_WithSnakeCaseNamesAndUtcDates()
	{
		using var content = _serializer.ToHttpContent(new Named
		{
			Renamed = "x",
			PlainName = "y",
			ModifiedTs = new DateTimeOffset(2026, 1, 2, 4, 4, 5, TimeSpan.FromHours(1))
		});

		content.Should().BeAssignableTo<ByteArrayContent>();
		content.Headers.ContentType!.MediaType.Should().Be("application/json");
		(await content.ReadAsStringAsync(TestContext.Current.CancellationToken)).Should().Be("""{"wire.name":"x","plain_name":"y","modified_ts":"2026-01-02T03:04:05Z"}""");
	}

	[Fact]
	public async Task ToHttpContent_OmitsNulls()
	{
		using var content = _serializer.ToHttpContent(new Named());

		(await content.ReadAsStringAsync(TestContext.Current.CancellationToken)).Should().Be("{}");
	}

	[Fact]
	public void ToHttpContent_RequiresABody()
	{
		var act = () => _serializer.ToHttpContent<object?>(null);

		act.Should().Throw<ArgumentNullException>();
	}

	[Fact]
	public async Task FromHttpContent_ReadsWithBeyondTrustJsonOptions()
	{
		using var content = new StringContent("""{"WIRE.NAME":"x","plain_name":5}""", Encoding.UTF8, "application/json");

		var value = await _serializer.FromHttpContentAsync<Named>(content, TestContext.Current.CancellationToken);

		value!.Renamed.Should().Be("x");
		value.PlainName.Should().Be("5");
	}

	[Fact]
	public async Task ToHttpContent_UsesTheClientsNamingStyle()
	{
		using var camel = new BeyondTrustContentSerializer(BeyondTrustJson.CamelCaseOptions).ToHttpContent(new Named { PlainName = "y" });
		using var pascal = new BeyondTrustContentSerializer(BeyondTrustJson.PascalCaseOptions).ToHttpContent(new Named { PlainName = "y" });

		(await camel.ReadAsStringAsync(TestContext.Current.CancellationToken)).Should().Be("""{"plainName":"y"}""");
		(await pascal.ReadAsStringAsync(TestContext.Current.CancellationToken)).Should().Be("""{"PlainName":"y"}""");
	}

	/// <summary>A legacy Command API response shape.</summary>
	[XmlRoot("session_list", Namespace = "http://www.beyondtrust.com/sra/namespaces/API/command")]
	public sealed class XmlSessions
	{
		[XmlElement("session")]
		public List<XmlSession> Sessions { get; init; } = [];
	}

	public sealed class XmlSession
	{
		[XmlAttribute("lsid")]
		public string? Lsid { get; set; }

		[XmlElement("queue")]
		public string? Queue { get; set; }
	}

	[Theory]
	[InlineData("text/xml")]
	[InlineData("application/xml")]
	[InlineData("application/atom+xml")]
	[InlineData("TEXT/XML")]
	public async Task FromHttpContent_ReadsXmlResponsesWithXmlSerializer(string mediaType)
	{
		const string xml = """
			<?xml version="1.0" encoding="UTF-8"?>
			<session_list xmlns="http://www.beyondtrust.com/sra/namespaces/API/command">
				<session lsid="abc"><queue>general</queue></session>
				<session lsid="def" />
			</session_list>
			""";
		using var content = new StringContent(xml, Encoding.UTF8, mediaType);

		var value = await _serializer.FromHttpContentAsync<XmlSessions>(content, TestContext.Current.CancellationToken);

		value!.Sessions.Select(s => (s.Lsid, s.Queue)).Should().Equal(("abc", "general"), ("def", null));
	}

	[Fact]
	public async Task FromHttpContent_RefusesAnXmlDtd()
	{
		const string xml = """<?xml version="1.0"?><!DOCTYPE session_list [<!ENTITY x "expanded">]><session_list xmlns="http://www.beyondtrust.com/sra/namespaces/API/command"><session lsid="&x;" /></session_list>""";
		using var content = new StringContent(xml, Encoding.UTF8, "text/xml");

		var act = () => _serializer.FromHttpContentAsync<XmlSessions>(content, TestContext.Current.CancellationToken);

		await act.Should().ThrowAsync<InvalidOperationException>().WithInnerException(typeof(System.Xml.XmlException));
	}

	[Fact]
	public async Task FromHttpContent_RequiresContent()
	{
		var act = () => _serializer.FromHttpContentAsync<Named>(null!, TestContext.Current.CancellationToken);

		await act.Should().ThrowAsync<ArgumentNullException>();
	}

	[Theory]
	[InlineData(null, false)]
	[InlineData("application/json", false)]
	[InlineData("application/xml-dtd2", false)]
	[InlineData("text/xml", true)]
	[InlineData("application/soap+xml", true)]
	public void IsXml_RecognisesXmlMediaTypes(string? mediaType, bool expected)
		=> BeyondTrustContentSerializer.IsXml(mediaType).Should().Be(expected);

	[Theory]
	[InlineData(nameof(Named.Renamed), "wire.name")]
	[InlineData(nameof(Named.PlainName), null)]
	public void GetFieldNameForProperty_UsesJsonPropertyName(string property, string? expected)
		=> _serializer.GetFieldNameForProperty(typeof(Named).GetProperty(property)!).Should().Be(expected);

	private enum Tlp
	{
		Unknown = 0,

		[JsonStringEnumMemberName("amber+strict")]
		AmberStrict = 1
	}

	public static TheoryData<object?, string?> UrlValues => new()
	{
		{ null, null },
		{ true, "true" },
		{ false, "false" },
		{ Tlp.AmberStrict, "amber+strict" },
		{ new DateTimeOffset(2026, 1, 2, 4, 4, 5, TimeSpan.FromHours(1)), "2026-01-02T03:04:05Z" },
		{ new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Unspecified), "2026-01-02T03:04:05Z" },
		{ new DateTime(2026, 1, 2, 3, 4, 5, 500, DateTimeKind.Utc), "2026-01-02T03:04:05.5Z" },
		{ 1.5, "1.5" },
		{ 12, "12" },
		{ new DateOnly(2026, 3, 4), "2026-03-04" },
		{ "text", "text" }
	};

	[Theory]
	[MemberData(nameof(UrlValues))]
	public void UrlAndFormFormatters_FormatInvariantly(object? value, string? expected)
	{
		var previous = CultureInfo.CurrentCulture;
		CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
		try
		{
			new BeyondTrustUrlParameterFormatter().Format(value, Refit.GeneratedParameterAttributeProvider.Empty, value?.GetType() ?? typeof(object)).Should().Be(expected);
			new BeyondTrustFormFormatter().Format(value, null).Should().Be(expected);
		}
		finally
		{
			CultureInfo.CurrentCulture = previous;
		}
	}

	[Fact]
	public void FormatScalar_ConvertsLocalTimesToUtc()
	{
		var local = new DateTime(2026, 6, 1, 12, 0, 0, DateTimeKind.Local);

		BeyondTrustFormatting.FormatScalar(local).Should().Be(BeyondTrustFormatting.FormatDate(new DateTimeOffset(local)));
	}

	[Fact]
	public void FormatScalar_UsesToStringForOtherValues()
	{
		BeyondTrustFormatting.FormatScalar(new Uri("https://x.test/a")).Should().Be("https://x.test/a");
		BeyondTrustFormatting.FormatScalar(new object()).Should().Be("System.Object");
		BeyondTrustFormatting.FormatScalar(new NoText()).Should().BeEmpty();
	}

	private sealed class NoText
	{
		public override string? ToString() => null;
	}
}
