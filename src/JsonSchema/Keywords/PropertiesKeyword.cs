using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Json.Pointer;

namespace Json.Schema.Keywords;

/// <summary>
/// Handles `properties`.
/// </summary>
/// <remarks>
/// This keyword validates properties against subschemas.
/// </remarks>
public class PropertiesKeyword : IKeywordHandler
{
	private class PropertyData
	{
		public required string[] Names { get; init; }
		public required bool HasDuplicateNames { get; init; }
		public required JsonElement AllPresentAnnotation { get; init; }
	}

	private const int _maxStackStates = 256;
	private const byte _absent = 0;
	private const byte _valid = 1;
	private const byte _invalid = 2;

	/// <summary>
	/// Gets the singleton instance of the <see cref="PropertiesKeyword"/>.
	/// </summary>
	public static PropertiesKeyword Instance { get; } = new();

	/// <summary>
	/// Gets the name of the handled keyword.
	/// </summary>
	public string Name => "properties";

	/// <summary>
	/// Initializes a new instance of the <see cref="PropertiesKeyword"/> class.
	/// </summary>
	protected PropertiesKeyword()
	{
	}

	/// <summary>
	/// Validates the specified JSON element as a keyword value and optionally returns a value to be shared across the other methods.
	/// </summary>
	/// <param name="value">The JSON element to validate and convert. Represents the value to be checked for keyword compliance.</param>
	/// <returns>An object that is shared with the other methods.  This object is saved to <see cref="KeywordData.Value"/>.</returns>
	public virtual object? ValidateKeywordValue(JsonElement value)
	{
		if (value.ValueKind != JsonValueKind.Object)
			throw new JsonSchemaException($"'{Name}' value must be an object, found {value.ValueKind}");

		if (value.EnumerateObject().Any(x => x.Value.ValueKind is not (JsonValueKind.Object or JsonValueKind.True or JsonValueKind.False)))
			throw new JsonSchemaException("Values must be valid schemas");

		var names = value.EnumerateObject().Select(x => x.Name).ToArray();
		var distinctNames = names.Distinct().ToArray();
		return new PropertyData
		{
			Names = names,
			HasDuplicateNames = distinctNames.Length != names.Length,
			AllPresentAnnotation = JsonSerializer.SerializeToElement(distinctNames, JsonSchemaSerializerContext.Default.StringArray)
		};
	}

	/// <summary>
	/// Builds and registers subschemas based on the specified keyword data within the provided build context.
	/// </summary>
	/// <param name="keyword">The keyword data used to determine which subschemas to build. Cannot be null.</param>
	/// <param name="context">The context in which subschemas are constructed and registered. Cannot be null.</param>
	public virtual void BuildSubschemas(KeywordData keyword, BuildContext context)
	{
		var subschemas = new List<JsonSchemaNode>();
		foreach (var property in keyword.RawValue.EnumerateObject())
		{
			var defContext = context with
			{
				LocalSchema = property.Value,
				RelativePath = JsonPointer.Create(property.Name)
			};
			subschemas.Add(JsonSchema.BuildNode(defContext));
		}

		keyword.Subschemas = subschemas.ToArray();
	}

	/// <summary>
	/// Evaluates the specified keyword using the provided evaluation context and returns the result of the evaluation.
	/// </summary>
	/// <param name="keyword">The keyword data to be evaluated. Cannot be null.</param>
	/// <param name="context">The context in which the keyword evaluation is performed. Cannot be null.</param>
	/// <returns>A KeywordEvaluation object containing the results of the evaluation.</returns>
	public virtual KeywordEvaluation Evaluate(KeywordData keyword, EvaluationContext context)
	{
		if (context.Instance.ValueKind != JsonValueKind.Object) return KeywordEvaluation.Ignore;

		var data = (PropertyData)keyword.Value!;
		var subschemas = keyword.Subschemas;
		var details = new EvaluationResults[subschemas.Length];
		var count = 0;
		var isValid = true;

		var states = subschemas.Length <= _maxStackStates
			? stackalloc byte[subschemas.Length]
			: new byte[subschemas.Length];
		states.Clear();

		for (int i = 0; i < subschemas.Length; i++)
		{
			var subschema = subschemas[i];
			var instance = subschema.RelativePath.Evaluate(context.Instance);
			if (!instance.HasValue) continue;

			var propContext = context with
			{
				InstanceLocation = context.InstanceLocation.Combine(subschema.RelativePath),
				Instance = instance.Value,
				EvaluationPath = context.Options.OutputFormat == OutputFormat.Flag ? JsonPointer.Empty : context.EvaluationPath.Combine(Name, data.Names[i])
			};

			var local = subschema.Evaluate(propContext);
			details[count++] = local;
			states[i] = local.IsValid ? _valid : _invalid;
			isValid &= local.IsValid;

			if (context.CanOptimize && !local.IsValid)
				return new KeywordEvaluation
				{
					Keyword = Name,
					IsValid = false
				};
		}

		JsonElement annotation;
		if (count == subschemas.Length)
			annotation = data.AllPresentAnnotation;
		else
		{
			Array.Resize(ref details, count);
			var evaluatedNames = new string[count];
			var n = 0;
			for (int i = 0; i < subschemas.Length; i++)
			{
				if (states[i] != _absent) evaluatedNames[n++] = data.Names[i];
			}
			if (data.HasDuplicateNames)
				evaluatedNames = evaluatedNames.Distinct().ToArray();
			annotation = JsonSerializer.SerializeToElement(evaluatedNames, JsonSchemaSerializerContext.Default.StringArray);
		}

		string? error = null;
		if (!isValid && context.Options.IncludeApplicatorErrors && context.Options.OutputFormat != OutputFormat.Flag)
		{
			var failedProperties = new HashSet<string>();
			for (int i = 0; i < subschemas.Length; i++)
			{
				if (states[i] == _invalid) failedProperties.Add(data.Names[i]);
			}
			error = ErrorMessages.GetProperties(context.Options.Culture)
				.ReplaceToken("failed", failedProperties, JsonSchemaSerializerContext.Default.HashSetString);
		}

		return new KeywordEvaluation
		{
			Keyword = Name,
			IsValid = isValid,
			Details = details,
			Annotation = annotation,
			Error = error
		};
	}
}