using System.Text.Json.Nodes;

namespace Json.Logic;

/// <summary>
/// Defines functionality for a model-less approach to evaluating JSON Logic rules.
/// </summary>
public interface IRule
{
	/// <summary>
	/// Applies the rule.
	/// </summary>
	/// <param name="args">The rule's arguments.</param>
	/// <param name="context">The context.</param>
	/// <returns>The result.</returns>
	JsonNode? Apply(JsonArray args, EvaluationContext context);
}