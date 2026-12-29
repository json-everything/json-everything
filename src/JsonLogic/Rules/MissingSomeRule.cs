using System;
using System.Linq;
using System.Runtime.InteropServices.ComTypes;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Json.More;
using Json.Pointer;

namespace Json.Logic.Rules;

/// <summary>
/// Handles the `missing_some` operation.
/// </summary>
[Operator("missing_some")]
[JsonConverter(typeof(MissingSomeRuleJsonConverter))]
public class MissingSomeRule : Rule, IRule
{
	private static readonly JsonNode EmptyString = JsonValue.Create(string.Empty);


	/// <summary>
	/// The minimum number of keys that are required.
	/// </summary>
	protected internal Rule RequiredCount { get; }
	
	/// <summary>
	/// The sequence of keys to search for.
	/// </summary>
	protected internal Rule Components { get; }

	/// <summary>
	/// Creates a new instance of <see cref="MissingSomeRule"/> when 'missing_some' operator is detected within json logic.
	/// </summary>
	/// <param name="requiredCount">The minimum number of data keys that are required.</param>
	/// <param name="components">A sequence of keys to search for.</param>
	protected internal MissingSomeRule(Rule requiredCount, Rule components)
	{
		RequiredCount = requiredCount;
		Components = components;
	}
	/// <summary>
	/// Creates a new instance for model-less processing.
	/// </summary>
	protected internal MissingSomeRule(){}

	/// <summary>
	/// Applies the rule to the input data.
	/// </summary>
	/// <param name="data">The input data.</param>
	/// <returns>The result of the rule.</returns>
	public override JsonNode? Apply(JsonNode? data)
	{
		var requiredCount = RequiredCount.Apply(data).Numberify() ?? 1;
		var components = Components.Apply(data);
		if (components is not JsonArray arr)
			arr = new JsonArray(components?.DeepClone());

		var expected = MissingRule.SelectKeys(arr).ToList();

		if (data is not JsonObject)
			return expected.ToJsonArray();

		var paths = expected
			.Select(p =>
			{
				if (p is JsonValue v && v.TryGetValue(out string? s))
					return new
					{
						Path = p, Pointer = (JsonPointer?) (s == string.Empty
							? JsonPointer.Empty
							: JsonPointer.Parse($"/{s.Replace('.', '/')}"))
					};
				return new { Path = p, Pointer = (JsonPointer?)null }!;
			})
			.Select(p =>
			{
				if (p.Pointer.HasValue && p.Pointer.Value.TryEvaluate(data, out var value))
					return new { Path = p.Path, Value = value };
				return new { Path = p.Path, Value = (JsonNode?)null };
			})
			.ToList();

		var missing = paths.Where(p => p.Value == null || p.Value.IsEquivalentTo(EmptyString))
			.Select(k => (JsonNode?)k.Path);
		var found = paths.Count(p => p.Value != null && !p.Value.IsEquivalentTo(EmptyString));

		if (found < requiredCount)
			return missing.ToJsonArray();

		return new JsonArray();
	}

	JsonNode? IRule.Apply(JsonArray args, EvaluationContext context)
	{
		if (args is not { Count: 2 })
			throw new JsonLogicException("The 'missing_some' rule needs an array with 2 parameters");

		var requiredCount = JsonLogic.Apply(args[0], context).Numberify() ?? 1;
		var components = JsonLogic.Apply(args[1], context);
		if (components is not JsonArray arr)
			arr = new JsonArray(components?.DeepClone());

		var expected = MissingRule.SelectKeys(arr).ToList();

		if (context.CurrentValue is not JsonObject)
			return expected.ToJsonArray();

		var paths = expected
			.Select(p =>
			{
				string? path = null;
				(p as JsonValue)?.TryGetValue(out path);
				context.TryFind(path, out var value);
				return new { Path = path ?? p, Value = value };
			})
			.ToArray();

		var missing = paths.Where(p => p.Value == null || p.Value.IsEquivalentTo(EmptyString))
			.Select(k => k.Path);
		var found = paths.Count(p => p.Value != null && !p.Value.IsEquivalentTo(EmptyString));

		if (found < requiredCount)
			return missing.ToJsonArray();

		return new JsonArray();
	}
}

internal class MissingSomeRuleJsonConverter : WeaklyTypedJsonConverter<MissingSomeRule>
{
	public override MissingSomeRule? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
	{
		var parameters = options.ReadArguments(ref reader);

		if (parameters is not { Length: 2 })
			throw new JsonException("The missing_some rule needs an array with 2 parameters.");

		return new MissingSomeRule(parameters[0], parameters[1]);
	}

	public override void Write(Utf8JsonWriter writer, MissingSomeRule value, JsonSerializerOptions options)
	{
		writer.WriteStartObject();
		writer.WritePropertyName("missing_some");
		writer.WriteStartArray();
		options.Write(writer, value.RequiredCount, JsonLogicSerializerContext.Default.Rule);
		options.Write(writer, value.Components, JsonLogicSerializerContext.Default.Rule);
		writer.WriteEndArray();
		writer.WriteEndObject();
	}
}
