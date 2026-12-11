using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using Json.Pointer;

namespace Json.Schema.Keywords;

/// <summary>
/// Handles `patternProperties`.
/// </summary>
/// <remarks>
/// This keyword validates properties that match a regular expression against a subschema.  A property whose name matches a
/// regular expression key must have a value that validates against that regular expression's subschema.  A given property may match
/// multiple regular expressions and may also be validated by the `properties` keyword.
/// </remarks>
public class PatternPropertiesKeyword : IKeywordHandler
{
	/// <summary>
	/// Gets the singleton instance of the <see cref="PatternPropertiesKeyword"/>.
	/// </summary>
	public static PatternPropertiesKeyword Instance { get; } = new();

	/// <summary>
	/// Gets the name of the handled keyword.
	/// </summary>
	public string Name => "patternProperties";

	/// <summary>
	/// Initializes a new instance of the <see cref="PatternPropertiesKeyword"/> class.
	/// </summary>
	protected PatternPropertiesKeyword()
	{
	}

	/// <summary>
	/// Validates the specified JSON element as a keyword value and optionally returns a value to be shared across the other methods.
	/// </summary>
	/// <param name="value">The JSON element to validate and convert. Represents the value to be checked for keyword compliance.</param>
	/// <returns>The regular expressions as a <see cref="Regex"/> array, in the order <see cref="BuildSubschemas"/> builds their
	/// subschemas.  This object is saved to <see cref="KeywordData.Value"/>.</returns>
	public virtual object? ValidateKeywordValue(JsonElement value)
	{
		if (value.ValueKind != JsonValueKind.Object)
			throw new JsonSchemaException($"'{Name}' value must be an object, found {value.ValueKind}");

		var regexes = new List<Regex>();

		foreach (var x in value.EnumerateObject())
		{
			if (x.Value.ValueKind is not (JsonValueKind.Object or JsonValueKind.True or JsonValueKind.False))
				throw new JsonSchemaException("Values must be valid schemas");

			regexes.Add(RegexOrPattern.CreateRegex(x.Name, true));
		}

		return regexes.ToArray();
	}

	/// <summary>
	/// Builds and registers subschemas based on the specified keyword data within the provided build context.
	/// </summary>
	/// <param name="keyword">The keyword data used to determine which subschemas to build. Cannot be null.</param>
	/// <param name="context">The context in which subschemas are constructed and registered. Cannot be null.</param>
	public virtual void BuildSubschemas(KeywordData keyword, BuildContext context)
	{
		var subschemas = new List<JsonSchemaNode>();
		foreach (var definition in keyword.RawValue.EnumerateObject())
		{
			var defContext = context with
			{
				LocalSchema = definition.Value,
				RelativePath = JsonPointer.Create(definition.Name)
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

		var regexes = (Regex[])keyword.Value!;
		var subschemaEvaluations = new List<EvaluationResults>();
		var propertyNames = new HashSet<string>();
		var failedProperties = new HashSet<string>();

		var properties = context.Instance.EnumerateObject().Select(x => (x.Name, x.Value)).ToArray();

		for (int i = 0; i < keyword.Subschemas.Length; i++)
		{
			var subschema = keyword.Subschemas[i];
			var regex = regexes[i];

			var evaluationPath = context.Options.OutputFormat == OutputFormat.Flag
				? JsonPointer.Empty
				: context.EvaluationPath.Combine(Name, subschema.RelativePath[subschema.RelativePath.SegmentCount - 1].ToString());

			foreach (var (propertyName, propertyValue) in properties)
			{
				if (!regex.IsMatch(propertyName)) continue;

				propertyNames.Add(propertyName);

				var propContext = context with
				{
					InstanceLocation = context.InstanceLocation.Combine(propertyName),
					Instance = propertyValue,
					EvaluationPath = evaluationPath
				};

				var local = subschema.Evaluate(propContext);
				subschemaEvaluations.Add(local);
				if (!local.IsValid) failedProperties.Add(propertyName);

				if (context.CanOptimize && !local.IsValid)
					return new KeywordEvaluation
					{
						Keyword = Name,
						IsValid = false
					};
			}
		}

		var isValid = subschemaEvaluations.Count == 0 || subschemaEvaluations.All(x => x.IsValid);
		return new KeywordEvaluation
		{
			Keyword = Name,
			IsValid = isValid,
			Details = subschemaEvaluations.ToArray(),
			Annotation = JsonSerializer.SerializeToElement(propertyNames, JsonSchemaSerializerContext.Default.HashSetString),
			Error = isValid || !context.Options.IncludeApplicatorErrors || context.Options.OutputFormat == OutputFormat.Flag
				? null
				: ErrorMessages.GetPatternProperties(context.Options.Culture)
					.ReplaceToken("failed", failedProperties, JsonSchemaSerializerContext.Default.HashSetString)
		};
	}
}
