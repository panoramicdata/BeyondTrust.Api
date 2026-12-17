using System.Text.Json;
using System.Text.Json.Serialization;

namespace BeyondTrust.Api.Rs.Models;

/// <summary>What a real-time state message asks the integration to do to its copy of the model.</summary>
public enum RealTimeStateUpdateKind
{
	/// <summary>A message this library does not recognise; see <see cref="RealTimeStateUpdate.Type"/>.</summary>
	Unknown,

	/// <summary>Insert, update or delete rows (<c>model_update</c>).</summary>
	[JsonStringEnumMemberName("model_update")]
	ModelUpdate,

	/// <summary>Delete every row of every table (<c>truncate_model</c>).</summary>
	[JsonStringEnumMemberName("truncate_model")]
	TruncateModel
}

/// <summary>One message of the Remote Support real-time state stream.</summary>
public sealed class RealTimeStateUpdate
{
	/// <summary>The message type as sent, such as <c>model_update</c>.</summary>
	[JsonPropertyName("type")]
	public string? Type { get; init; }

	/// <summary>What the message asks for.</summary>
	[JsonIgnore]
	public RealTimeStateUpdateKind Kind => Type switch
	{
		"model_update" => RealTimeStateUpdateKind.ModelUpdate,
		"truncate_model" => RealTimeStateUpdateKind.TruncateModel,
		_ => RealTimeStateUpdateKind.Unknown
	};

	/// <summary>Rows to insert: table name, then row id, then field name and value.</summary>
	[JsonPropertyName("insert")]
	public IReadOnlyDictionary<string, IReadOnlyDictionary<string, IReadOnlyDictionary<string, JsonElement>>> Inserts { get; init; }
		= new Dictionary<string, IReadOnlyDictionary<string, IReadOnlyDictionary<string, JsonElement>>>();

	/// <summary>Rows to update, shaped as <see cref="Inserts"/>; only the fields given change.</summary>
	[JsonPropertyName("update")]
	public IReadOnlyDictionary<string, IReadOnlyDictionary<string, IReadOnlyDictionary<string, JsonElement>>> Updates { get; init; }
		= new Dictionary<string, IReadOnlyDictionary<string, IReadOnlyDictionary<string, JsonElement>>>();

	/// <summary>Rows to delete: table name, then the ids of its rows to delete.</summary>
	[JsonPropertyName("delete")]
	public IReadOnlyDictionary<string, IReadOnlyList<string>> Deletes { get; init; } = new Dictionary<string, IReadOnlyList<string>>();
}

/// <summary>Raised when the real-time state API refuses a connection or breaks its protocol.</summary>
public sealed class RealTimeStateException : Exception
{
	/// <summary>Creates the exception.</summary>
	/// <param name="message">What went wrong.</param>
	public RealTimeStateException(string message) : base(message)
	{
	}

	/// <summary>Creates the exception with its cause.</summary>
	/// <param name="message">What went wrong.</param>
	/// <param name="innerException">The cause.</param>
	public RealTimeStateException(string message, Exception innerException) : base(message, innerException)
	{
	}
}
