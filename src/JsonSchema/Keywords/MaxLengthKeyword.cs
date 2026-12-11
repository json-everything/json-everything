using System;
using System.Globalization;
using System.Text.Json;

namespace Json.Schema.Keywords;

/// <summary>
/// Handles `maxLength`.
/// </summary>
/// <remarks>
/// This keyword specifies the maximum length of a string.
/// </remarks>
public class MaxLengthKeyword : IKeywordHandler
{
	/// <summary>
	/// Gets the singleton instance of the <see cref="MaxLengthKeyword"/>.
	/// </summary>
	public static MaxLengthKeyword Instance { get; } = new();

	/// <summary>
	/// Gets the name of the handled keyword.
	/// </summary>
	public string Name => "maxLength";

	/// <summary>
	/// Initializes a new instance of the <see cref="MaxLengthKeyword"/> class.
	/// </summary>
	protected MaxLengthKeyword()
	{
	}

	/// <summary>
	/// Validates the specified JSON element as a keyword value and optionally returns a value to be shared across the other methods.
	/// </summary>
	/// <param name="value">The JSON element to validate and convert. Represents the value to be checked for keyword compliance.</param>
	/// <returns>An object that is shared with the other methods.  This object is saved to <see cref="KeywordData.Value"/>.</returns>
	public virtual object? ValidateKeywordValue(JsonElement value)
	{
		if (value.ValueKind is not JsonValueKind.Number)
			throw new JsonSchemaException($"'{Name}' value must be a number, found {value.ValueKind}");

		var number = value.GetDouble();
		var rounded = Math.Truncate(number);
		if (number != rounded)
			throw new JsonSchemaException($"'{Name}' value must be a integer, found {value.ValueKind}");

		var max = (long)rounded;
		if (max < 0)
			throw new JsonSchemaException($"'{Name}' value must be non-negative, found {max}");

		return max;
	}

	/// <summary>
	/// Builds and registers subschemas based on the specified keyword data within the provided build context.
	/// </summary>
	/// <param name="keyword">The keyword data used to determine which subschemas to build. Cannot be null.</param>
	/// <param name="context">The context in which subschemas are constructed and registered. Cannot be null.</param>
	public virtual void BuildSubschemas(KeywordData keyword, BuildContext context)
	{
	}

	/// <summary>
	/// Evaluates the specified keyword using the provided evaluation context and returns the result of the evaluation.
	/// </summary>
	/// <param name="keyword">The keyword data to be evaluated. Cannot be null.</param>
	/// <param name="context">The context in which the keyword evaluation is performed. Cannot be null.</param>
	/// <returns>A KeywordEvaluation object containing the results of the evaluation.</returns>
	public virtual KeywordEvaluation Evaluate(KeywordData keyword, EvaluationContext context)
	{
		if (context.Instance.ValueKind is not JsonValueKind.String) return KeywordEvaluation.Ignore;

		var max = (long)keyword.Value!;
		if (context.Instance.GetTextElementCountUpperBound() <= max)
			return new KeywordEvaluation
			{
				Keyword = Name,
				IsValid = true
			};

		var length = context.Instance.GetTextElementCount();
		if (length <= max)
			return new KeywordEvaluation
			{
				Keyword = Name,
				IsValid = true
			};

		return new KeywordEvaluation
		{
			Keyword = Name,
			IsValid = false,
			Error = context.Options.OutputFormat == OutputFormat.Flag ? null : ErrorMessages.GetMaxLength(context.Options.Culture)
				.ReplaceToken("received", length)
				.ReplaceToken("limit", max)
		};
	}
}
