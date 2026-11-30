using System.Text.Json;
using Json.More;

namespace Json.Logic;

internal static class RuleArgumentReader
{
	/// <summary>
	/// Reads a rule's arguments.
	/// </summary>
	public static Rule[] ReadArguments(this JsonSerializerOptions options, ref Utf8JsonReader reader)
	{
		if (reader.TokenType == JsonTokenType.StartArray)
			return options.ReadArray(ref reader, JsonLogicSerializerContext.Default.Rule) ?? [];

		return [options.Read(ref reader, JsonLogicSerializerContext.Default.Rule)!];
	}
}
