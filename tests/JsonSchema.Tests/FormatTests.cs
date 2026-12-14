using System;
using System.Text.Json;
using NUnit.Framework;
using TestHelpers;

namespace Json.Schema.Tests;

public class FormatTests
{
	//private static readonly Uri _formatAssertionMetaSchemaId = new("https://json-everything/test/format-assertion");
	//private static readonly JsonSchema _formatAssertionMetaSchema =
	//	new JsonSchemaBuilder()
	//		.Schema(MetaSchemas.Draft202012Id)
	//		.Id(_formatAssertionMetaSchemaId)
	//		.Vocabulary(
	//			(Vocabulary.Draft201909_Core.Id, true),
	//			(Vocabulary.Draft202012_Applicator.Id, true),
	//			(Vocabulary.Draft202012_MetaData.Id, true),
	//			(Vocabulary.Draft202012_FormatAssertion.Id, false)
	//		)
	//		.DynamicAnchor("meta")
	//		.Title("format assertion meta-schema")
	//		.AllOf(
	//			new JsonSchemaBuilder().Ref(MetaSchemas.Core202012Id),
	//			new JsonSchemaBuilder().Ref(MetaSchemas.Applicator202012Id),
	//			new JsonSchemaBuilder().Ref(MetaSchemas.Metadata202012Id),
	//			new JsonSchemaBuilder().Ref(MetaSchemas.FormatAssertion202012Id)
	//		)
	//		.Type(SchemaValueType.Object | SchemaValueType.Boolean);

	[Test]
	public void UnknownFormat_Annotation_ReportsFormat()
	{
		var schemaText = $@"{{
	""$schema"": ""{MetaSchemas.Draft202012Id}"",
	""type"": ""string"",
	""format"": ""something-dumb""
}}";
		var buildOptions = new BuildOptions { Dialect = Dialect.Draft202012 };
		var schema = JsonSchema.FromText(schemaText, buildOptions);
		var instance = JsonDocument.Parse("\"a value\"").RootElement;

		var results = schema.Evaluate(instance, new EvaluationOptions { OutputFormat = OutputFormat.Hierarchical });

		results.AssertValid();
		var serialized = JsonSerializer.Serialize(results, TestEnvironment.SerializerOptions);
		Assert.That(serialized, Contains.Substring("something-dumb"));
	}

	//[Test]
	//public void UnknownFormat_Assertion_FailsValidation()
	//{
	//	var options = new EvaluationOptions
	//	{
	//		OutputFormat = OutputFormat.Hierarchical,
	//		OnlyKnownFormats = true
	//	};

	//	var schemaText = $@"{{
	//	""$schema"": ""{_formatAssertionMetaSchemaId}"",
	//	""type"": ""string"",
	//	""format"": ""something-dumb""
	//}}";
	//	var buildOptions = new BuildOptions { Dialect = Dialect.Draft202012 };
	//	var schema = JsonSchema.FromText(schemaText, buildOptions);
	//	var instance = JsonDocument.Parse("\"a value\"").RootElement;

	//	var results = schema.Evaluate(instance, options);

	//	results.AssertInvalid();
	//	var serialized = JsonSerializer.Serialize(results, TestEnvironment.SerializerOptions);
	//	Assert.That(serialized, Contains.Substring("something-dumb"));
	//}

	//[Test]
	//public void UnknownFormat_AnnotationWithAssertionOption_FailsValidation()
	//{
	//	var schemaText = $@"{{
	//	""$schema"": ""{MetaSchemas.Draft202012Id}"",
	//	""type"": ""string"",
	//	""format"": ""something-dumb""
	//}}";
	//	var buildOptions = new BuildOptions { Dialect = Dialect.Draft202012 };
	//	var schema = JsonSchema.FromText(schemaText, buildOptions);
	//	var instance = JsonDocument.Parse("\"a value\"").RootElement;

	//	var results = schema.Evaluate(instance, new EvaluationOptions
	//	{
	//		OutputFormat = OutputFormat.Hierarchical,
	//		RequireFormatValidation = true,
	//		OnlyKnownFormats = true
	//	});

	//	results.AssertInvalid();
	//	var serialized = JsonSerializer.Serialize(results, TestEnvironment.SerializerOptions);
	//	Assert.That(serialized, Contains.Substring("something-dumb"));
	//}

	private class RegexBasedFormat : RegexFormat
	{
		public RegexBasedFormat()
			: base("hexadecimal", "^[0-9a-fA-F]+$")
		{
		}
	}

	[TestCase("\"1dd7fe33f97f42cf89c5789018bae64d\"", true)]
	[TestCase("\"nwvoiwe;oiabe23oi32\"", false)]
	[TestCase("true", true)]
	public void RegexBasedFormatWorksProperly(string jsonText, bool isValid)
	{
		FormatRegistry.Global.Register(new RegexBasedFormat());

		var json = JsonDocument.Parse(jsonText).RootElement;
		JsonSchema schema = new JsonSchemaBuilder()
			.Format("hexadecimal");

		var results = schema.Evaluate(json, new EvaluationOptions
		{
			OutputFormat = OutputFormat.Hierarchical,
			RequireFormatValidation = true
		});

		TestConsole.WriteLine(JsonSerializer.Serialize(results, TestEnvironment.TestOutputSerializerOptions));
		Assert.That(results.IsValid, Is.EqualTo(isValid));
	}

	[TestCase("\"12:00:00.5+01:00\"", true)]
	[TestCase("\"12:00:00.5Z\"", true)]
	[TestCase("\"12:00:00.5.x+01:00\"", false)]
	[TestCase("\"12:00:00.5.Z\"", false)]
	[TestCase("\"12:00:00.5.6Z\"", false)]
	public void TimeFractionAllowsOnlyOneDot(string jsonText, bool isValid)
	{
		var json = JsonDocument.Parse(jsonText).RootElement;
		JsonSchema schema = new JsonSchemaBuilder()
			.Format(Formats.Time);

		var results = schema.Evaluate(json, new EvaluationOptions
		{
			RequireFormatValidation = true
		});

		Assert.That(results.IsValid, Is.EqualTo(isValid));
	}

	// Regression tests for RFC 3986 syntactic-only URI validation (issue #1043)
	// file://../../path has authority=".." (valid reg-name) and path="/../path" — syntactically valid
	[TestCase("\"file://../../oblx-service-template\"", true)]
	// Absolute URIs require a scheme
	[TestCase("\"//foo.bar/?baz=qux#quux\"", false)]
	[TestCase("\"/abc\"", false)]
	// Non-numeric port is a structural violation
	[TestCase("\"http://example.com:abc/path\"", false)]
	// Non-ASCII must be percent-encoded in URIs
	[TestCase("\"https://example.org/foobar\\u00AE.txt\"", false)]
	// IPv4-looking hosts that fail strict parsing are still valid as reg-names
	[TestCase("\"http://999.999.999.999/\"", true)]
	[TestCase("\"http://087.10.0.1/\"", true)]
	public void UriFormatSyntacticValidation(string jsonText, bool isValid)
	{
		var json = JsonDocument.Parse(jsonText).RootElement;
		JsonSchema schema = new JsonSchemaBuilder().Format("uri");

		var results = schema.Evaluate(json, new EvaluationOptions
		{
			OutputFormat = OutputFormat.Hierarchical,
			RequireFormatValidation = true
		});

		Assert.That(results.IsValid, Is.EqualTo(isValid));
	}
}