using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Json.More;
using Json.Pointer;

namespace Json.Schema.Keywords;

/// <summary>
/// Handles `propertyNames`.
/// </summary>
/// <remarks>
/// This keyword validates property names against a subschema.
/// </remarks>
public class PropertyNamesKeyword : IKeywordHandler
{
	/// <summary>
	/// Gets the singleton instance of the <see cref="PropertyNamesKeyword"/>.
	/// </summary>
	public static PropertyNamesKeyword Instance { get; } = new();

	/// <summary>
	/// Gets the name of the handled keyword.
	/// </summary>
	public string Name => "propertyNames";

	/// <summary>
	/// Initializes a new instance of the <see cref="PropertyNamesKeyword"/> class.
	/// </summary>
	protected PropertyNamesKeyword()
	{
	}

	/// <summary>
	/// Validates the specified JSON element as a keyword value and optionally returns a value to be shared across the other methods.
	/// </summary>
	/// <param name="value">The JSON element to validate and convert. Represents the value to be checked for keyword compliance.</param>
	/// <returns>An object that is shared with the other methods.  This object is saved to <see cref="KeywordData.Value"/>.</returns>
	public virtual object? ValidateKeywordValue(JsonElement value)
	{
		if (value.ValueKind is not (JsonValueKind.Object or JsonValueKind.True or JsonValueKind.False))
			throw new JsonSchemaException($"'{Name}' value must be a valid schema, found {value.ValueKind}");

		return null;
	}

	/// <summary>
	/// Builds and registers subschemas based on the specified keyword data within the provided build context.
	/// </summary>
	/// <param name="keyword">The keyword data used to determine which subschemas to build. Cannot be null.</param>
	/// <param name="context">The context in which subschemas are constructed and registered. Cannot be null.</param>
	public virtual void BuildSubschemas(KeywordData keyword, BuildContext context)
	{
		var defContext = context with
		{
			LocalSchema = keyword.RawValue
		};

		var node = JsonSchema.BuildNode(defContext);
		keyword.Subschemas = [node];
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

		var subschemaEvaluations = new List<EvaluationResults>();
		var failedNames = new HashSet<string>();
		var subschema = keyword.Subschemas[0];

		var evaluationPath = context.Options.OutputFormat == OutputFormat.Flag ? JsonPointer.Empty : context.EvaluationPath.Combine(Name);
		foreach (var instance in context.Instance.EnumerateObject())
		{
			var itemContext = context with
			{
				InstanceLocation = context.InstanceLocation.Combine(instance.Name),
				Instance = instance.Name.AsJsonElement(),
				EvaluationPath = evaluationPath
			};

			var local = subschema.Evaluate(itemContext);
			subschemaEvaluations.Add(local);
			if (!local.IsValid) failedNames.Add(instance.Name);

			if (context.CanOptimize && !local.IsValid)
				return new KeywordEvaluation
				{
					Keyword = Name,
					IsValid = false
				};
		}

		var isValid = subschemaEvaluations.Count == 0 || subschemaEvaluations.All(x => x.IsValid);
		return new KeywordEvaluation
		{
			Keyword = Name,
			IsValid = isValid,
			Details = subschemaEvaluations.ToArray(),
			Error = isValid || context.Options.OutputFormat == OutputFormat.Flag
				? null
				: ErrorMessages.GetPropertyNames(context.Options.Culture)
					.ReplaceToken("failed", failedNames, JsonSchemaSerializerContext.Default.HashSetString)
		};
	}
}