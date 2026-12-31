using System.Text.Json;
using Json.More;
using NUnit.Framework;
using TestHelpers;

namespace Json.Schema.Tests;

public class CreationTests
{
	[Test]
	public void FromText()
	{
		var schema = JsonSchema.FromText("{\"$id\":\"https://json-everything.test/FromText\",\"minimum\":5}");

		var results = schema.Evaluate(10.AsJsonElement());

		results.AssertValid();
	}

	[Test]
	public void FromTextIgnoringComments()
	{
		var options = new JsonDocumentOptions
		{
			CommentHandling = JsonCommentHandling.Skip
		};
		var schema = JsonSchema.FromText(
			"""
			{
			  "$id":"https://json-everything.test/FromTextIgnoringComments",
			  // comment here, just passing through
			  "minimum":5
			}
			""", jsonOptions: options);

		using var json = JsonDocument.Parse("10");

		var results = schema.Evaluate(json.RootElement);

		results.AssertValid();
	}

	[Test]
	public void FromSchemaCopiesAllKeywords()
	{
		var schema = JsonSchema.FromText(
			"""
			{
			  "type": "object",
			  "properties": {
			    "foo": { "$ref": "#/$defs/positive" },
			    "bar": true
			  },
			  "$defs": {
			    "positive": { "type": "integer", "exclusiveMinimum": 0 }
			  }
			}
			""");

		var copy = new JsonSchemaBuilder()
			.FromSchema(schema)
			.Build();

		Assert.That(copy, Is.Not.SameAs(schema));
		JsonAssert.AreEquivalent(schema.Root.Source, copy.Root.Source);
	}

	[Test]
	public void FromSchemaLeavesOriginalUnchangedWhenCopyIsEdited()
	{
		var schema = JsonSchema.FromText("""{ "minimum": 5 }""");

		var copy = new JsonSchemaBuilder()
			.FromSchema(schema)
			.Minimum(20)
			.Build();

		schema.Evaluate(10.AsJsonElement()).AssertValid();
		copy.Evaluate(10.AsJsonElement()).AssertInvalid();
	}

	[Test]
	public void FromSchemaClearsExistingKeywords()
	{
		var schema = JsonSchema.FromText("""{ "minimum": 5 }""");

		var copy = new JsonSchemaBuilder()
			.Minimum(1)
			.Maximum(7)
			.FromSchema(schema)
			.Build();

		JsonAssert.AreEquivalent(schema.Root.Source, copy.Root.Source);
	}

	[Test]
	public void FromSchemaThrowsForStaticBuilder()
	{
		var schema = JsonSchema.FromText("""{ "minimum": 5 }""");

		Assert.That(() => JsonSchemaBuilder.Empty.FromSchema(schema), Throws.InvalidOperationException);
	}

	[TestCase(true)]
	[TestCase(false)]
	public void FromSchemaReturnsReadOnlyBooleanBuilderForBooleanSchema(bool value)
	{
		JsonSchema schema = value;

		var copy = new JsonSchemaBuilder().FromSchema(schema);

		Assert.That(copy, Is.SameAs(value ? JsonSchemaBuilder.True : JsonSchemaBuilder.False));
		Assert.That(() => copy.Minimum(5), Throws.InvalidOperationException);
	}
}
