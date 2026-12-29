using System.Text.Json.Nodes;
using Json.More;
using NUnit.Framework;
using TestHelpers;

namespace Json.JsonE.Tests;

public class ClientTests
{
	[Test]
	public void Issue931_NegativeIndex()
	{
		var template = JsonNode.Parse(
			""" 
			{ 
			   "$eval": "array[-1]"
			} 
			""");

		var context = JsonNode.Parse(
			""" 
			{ 
			   "array": [1]
			} 
			""");

		// throws InterpreterException "index out of bounds"
		var output = JsonE.Evaluate(template, context);
		Assert.That(output.AsJsonString(), Is.EqualTo("1"));
	}

	[SetCulture("de-DE")]
	[TestCase("""{"$eval":"1.5 + 1"}""", null, "2.5")]
	[TestCase("""{"$eval":"number('1.5')"}""", null, "1.5")]
	[TestCase("""{"$eval":"str(x)"}""", """{"x":1.5}""", "\"1.5\"")]
	[TestCase("""{"$eval":"join([x, 2], ',')"}""", """{"x":1.5}""", "\"1.5,2\"\t")]
	[TestCase("\"v=${x}\"", """{"x":1.5}""", "\"v=1.5\"")]
	public void Issue1113_NumbersInCultures(string templateValue, string? dataValue, string expectedValue)
	{
		var template = JsonNode.Parse(templateValue);
		var data = dataValue is null ? null : JsonNode.Parse(dataValue);
		var expected = JsonNode.Parse(expectedValue);
		
		var actual = JsonE.Evaluate(template, data);

		JsonAssert.AreEquivalent(expected, actual);
	}
}