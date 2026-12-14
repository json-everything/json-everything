using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using NUnit.Framework;
using static Json.Schema.Generation.Tests.AssertionExtensions;
// ReSharper disable InconsistentNaming
// ReSharper disable ClassNeverInstantiated.Local

namespace Json.Schema.Generation.Tests;

public class SchemaGenerationTests
{
	public static IEnumerable<TestCaseData> SimpleTypeCases
	{
		get
		{
			yield return new TestCaseData(typeof(bool), SchemaValueType.Boolean);
			yield return new TestCaseData(typeof(string), SchemaValueType.String);
			yield return new TestCaseData(typeof(byte), SchemaValueType.Integer);
			yield return new TestCaseData(typeof(short), SchemaValueType.Integer);
			yield return new TestCaseData(typeof(ushort), SchemaValueType.Integer);
			yield return new TestCaseData(typeof(int), SchemaValueType.Integer);
			yield return new TestCaseData(typeof(uint), SchemaValueType.Integer);
			yield return new TestCaseData(typeof(long), SchemaValueType.Integer);
			yield return new TestCaseData(typeof(ulong), SchemaValueType.Integer);
			yield return new TestCaseData(typeof(float), SchemaValueType.Number);
			yield return new TestCaseData(typeof(double), SchemaValueType.Number);
			yield return new TestCaseData(typeof(decimal), SchemaValueType.Number);
			yield return new TestCaseData(typeof(bool?), SchemaValueType.Boolean);
			yield return new TestCaseData(typeof(byte?), SchemaValueType.Integer);
			yield return new TestCaseData(typeof(short?), SchemaValueType.Integer);
			yield return new TestCaseData(typeof(ushort?), SchemaValueType.Integer);
			yield return new TestCaseData(typeof(int?), SchemaValueType.Integer);
			yield return new TestCaseData(typeof(uint?), SchemaValueType.Integer);
			yield return new TestCaseData(typeof(long?), SchemaValueType.Integer);
			yield return new TestCaseData(typeof(ulong?), SchemaValueType.Integer);
			yield return new TestCaseData(typeof(float?), SchemaValueType.Number);
			yield return new TestCaseData(typeof(double?), SchemaValueType.Number);
			yield return new TestCaseData(typeof(decimal?), SchemaValueType.Number);
		}
	}

	[TestCaseSource(nameof(SimpleTypeCases))]
	public void CheckSimpleTypes(Type dotnetType, SchemaValueType schemaType)
	{
		JsonSchema expected = new JsonSchemaBuilder().Schema(MetaSchemas.Draft202012Id).Type(schemaType);

		JsonSchema actual = new JsonSchemaBuilder().FromType(dotnetType);

		AssertEqual(expected, actual);
	}

	[Test]
	public void IntArray()
	{
		JsonSchema expected = new JsonSchemaBuilder().Schema(MetaSchemas.Draft202012Id).Type(SchemaValueType.Array)
			.Items(new JsonSchemaBuilder().Type(SchemaValueType.Integer));

		JsonSchema actual = new JsonSchemaBuilder().FromType<int[]>();

		AssertEqual(expected, actual);
	}

	[Test]
	public void NullableIntArray()
	{
		JsonSchema expected = new JsonSchemaBuilder().Schema(MetaSchemas.Draft202012Id).Type(SchemaValueType.Array)
			.Items(new JsonSchemaBuilder().Type(SchemaValueType.Integer));

		JsonSchema actual = new JsonSchemaBuilder().FromType<int?[]>();

		AssertEqual(expected, actual);
	}

	[Test]
	// ReSharper disable once InconsistentNaming
	public void IEnumerableOfListOfStrings()
	{
		JsonSchema expected = new JsonSchemaBuilder()
			.Schema(MetaSchemas.Draft202012Id)
			.Type(SchemaValueType.Array)
			.Items(new JsonSchemaBuilder()
				.Type(SchemaValueType.Array)
				.Items(new JsonSchemaBuilder().Type(SchemaValueType.String))
			);

		JsonSchema actual = new JsonSchemaBuilder().FromType<IEnumerable<List<string>>>();

		AssertEqual(expected, actual);
	}

	[Test]
	public void GeneralArrayOfThings()
	{
		JsonSchema expected = new JsonSchemaBuilder().Schema(MetaSchemas.Draft202012Id).Type(SchemaValueType.Array);

		JsonSchema actual = new JsonSchemaBuilder().FromType<Array>();

		AssertEqual(expected, actual);
	}

	[Test]
	public void StringDictionaryOfInt()
	{
		JsonSchema expected = new JsonSchemaBuilder()
			.Schema(MetaSchemas.Draft202012Id)
			.Type(SchemaValueType.Object)
			.AdditionalProperties(new JsonSchemaBuilder().Type(SchemaValueType.Integer));

		JsonSchema actual = new JsonSchemaBuilder().FromType<Dictionary<string, int>>();

		AssertEqual(expected, actual);
	}

	[Test]
	public void EmptyObject()
	{
		JsonSchema expected = new JsonSchemaBuilder().Schema(MetaSchemas.Draft202012Id);

		JsonSchema actual = new JsonSchemaBuilder().FromType<object>();

		AssertEqual(expected, actual);
	}

	private enum GenerationTargetEnumeration
	{
		[JsonIgnore]
		IgnoreThis,

		[JsonIgnore(Condition = JsonIgnoreCondition.Never)]
		DontIgnoreThis,

		[JsonExclude]
		IgnoreThisWithJsonExclude,

		[JsonIgnore]
		[JsonExclude]
		IgnoreAndExcludeThis,

		[JsonIgnore(Condition = JsonIgnoreCondition.Never)]
		[JsonExclude]
		ExcludeTrumpsIgnore,

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
		[JsonExclude]
		ExcludeTrumpsIgnoreWhenWritingDefault,

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
		DontIgnoreThisWhenWritingDefault,

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		DontIgnoreThisWhenWritingNull,
	}

	// ReSharper disable once ClassNeverInstantiated.Local
	// ReSharper disable UnusedMember.Local
	private class GenerationTarget
	{
		[JsonInclude]
#pragma warning disable 169
		private int _value;

		private int _notIncluded;
#pragma warning restore 169

		public GenerationTargetEnumeration EnumProp { get; set; }

		[Required]
		[Minimum(5)]
		[ExclusiveMinimum(4)]
		[Maximum(10)]
		[ExclusiveMaximum(11)]
		[MultipleOf(1.5)]
		public int Integer { get; set; }

		[MaxLength(10)]
		[Pattern("^[a-z0-9_]$")]
		public string String { get; set; }

		[Required]
		public string RequiredString { get; set; }

		[JsonPropertyName("rename-this-required-string")]
		[Required]
		public string RenameThisRequiredString { get; set; }

		[MinItems(5)]
		[MaxItems(10)]
		public List<bool> ListOfBool { get; set; }

		[MinLength(5, GenericParameter = 0)]
		[UniqueItems(true)]
		[Obsolete]
		public List<string> ListOfString { get; set; }

		[Maximum(100)]
		public int Duplicated1 { get; set; }

		[Maximum(100)]
		public int Duplicated2 { get; set; }

		public GenerationTarget Target { get; set; }

		[JsonIgnore]
		public int IgnoreThis { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.Never)]
		public string DontIgnoreThis { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
		public string DontIgnoreThisWhenWritingDefault { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public string DontIgnoreThisWhenWritingNull { get; set; }

		[JsonExclude]
		public string IgnoreThisWithJsonExclude { get; set; }

		[JsonIgnore]
		[JsonExclude]
		public double IgnoreAndExcludeThis { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.Never)]
		[JsonExclude]
		public double ExcludeTrumpsIgnore { get; set; }

		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
		[JsonExclude]
		public double ExcludeTrumpsIgnoreWhenWritingDefault { get; set; }


		[JsonPropertyName("rename-this")]
		public string RenameThis { get; set; }

		public float StrictNumber { get; set; }
		public float OtherStrictNumber { get; set; }

		[ReadOnly]
		public float ReadOnlyNumber { get; set; }

		[WriteOnly]
		public float WriteOnlyNumber { get; set; }

		[JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
		public float StringyNumber { get; set; }

		[JsonNumberHandling(JsonNumberHandling.AllowNamedFloatingPointLiterals)]
		public float NotANumber { get; set; }

		[JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.AllowNamedFloatingPointLiterals)]
		public float StringyNotANumber { get; set; }

		[Title("title")]
		[Description("description")]
		public string Metadata { get; set; }
	}
	// ReSharper restore UnusedMember.Local

	[Test]
	public void GeneratorForObject()
	{
		JsonSchema expected = new JsonSchemaBuilder()
			.Schema(MetaSchemas.Draft202012Id)
			.Type(SchemaValueType.Object)
			.Properties(
				("_value", new JsonSchemaBuilder().Type(SchemaValueType.Integer)),
				("EnumProp", new JsonSchemaBuilder()
					.Enum("DontIgnoreThis", "DontIgnoreThisWhenWritingDefault", "DontIgnoreThisWhenWritingNull")),
				("Integer", new JsonSchemaBuilder()
					.Type(SchemaValueType.Integer)
					.Minimum(5)
					.ExclusiveMinimum(4)
					.Maximum(10)
					.ExclusiveMaximum(11)
					.MultipleOf(1.5m)
				),
				("String", new JsonSchemaBuilder()
					.Type(SchemaValueType.String)
					.MaxLength(10)
					.Pattern("^[a-z0-9_]$")
				),
				("RequiredString", new JsonSchemaBuilder()
					.Type(SchemaValueType.String)
				),
				("rename-this-required-string", new JsonSchemaBuilder()
					.Type(SchemaValueType.String)
				),
				("ListOfBool", new JsonSchemaBuilder()
					.Type(SchemaValueType.Array)
					.Items(new JsonSchemaBuilder().Type(SchemaValueType.Boolean))
					.MinItems(5)
					.MaxItems(10)
				),
				("ListOfString", new JsonSchemaBuilder()
					.Type(SchemaValueType.Array)
					.Items(new JsonSchemaBuilder()
						.Type(SchemaValueType.String)
						.MinLength(5))
					.UniqueItems(true)
					.Deprecated(true)
				),
				("Duplicated1", new JsonSchemaBuilder()
					.Type(SchemaValueType.Integer)
					.Maximum(100)
				),
				("Duplicated2", new JsonSchemaBuilder()
					.Type(SchemaValueType.Integer)
					.Maximum(100)
				),
				("Target", JsonSchemaBuilder.RefRoot()),
				("DontIgnoreThis", new JsonSchemaBuilder().Type(SchemaValueType.String)),
				("DontIgnoreThisWhenWritingDefault", new JsonSchemaBuilder().Type(SchemaValueType.String)),
				("DontIgnoreThisWhenWritingNull", new JsonSchemaBuilder().Type(SchemaValueType.String)),
				("rename-this", new JsonSchemaBuilder().Type(SchemaValueType.String)),
				("StrictNumber", new JsonSchemaBuilder().Type(SchemaValueType.Number)),
				("OtherStrictNumber", new JsonSchemaBuilder().Type(SchemaValueType.Number)),
				("ReadOnlyNumber", new JsonSchemaBuilder()
					.Type(SchemaValueType.Number)
					.ReadOnly(true)
				),
				("WriteOnlyNumber", new JsonSchemaBuilder()
					.Type(SchemaValueType.Number)
					.WriteOnly(true)
				),
				("StringyNumber", new JsonSchemaBuilder().Type(SchemaValueType.String | SchemaValueType.Number)),
				("NotANumber", new JsonSchemaBuilder()
					.AnyOf(new JsonSchemaBuilder().Type(SchemaValueType.Number),
						new JsonSchemaBuilder().Enum("NaN", "Infinity", "-Infinity")
					)
				),
				("StringyNotANumber", new JsonSchemaBuilder()
					.AnyOf(new JsonSchemaBuilder().Type(SchemaValueType.String | SchemaValueType.Number),
						new JsonSchemaBuilder().Enum("NaN", "Infinity", "-Infinity")
					)
				),
				("Metadata", new JsonSchemaBuilder()
					.Type(SchemaValueType.String)
					.Title("title")
					.Description("description")
				)
			)
			.Required(nameof(GenerationTarget.Integer), "RequiredString", "rename-this-required-string");

		JsonSchema actual = new JsonSchemaBuilder().FromType<GenerationTarget>();

		AssertEqual(expected, actual);
	}

	private class InitializedType
	{
		[Default(46)]
		public int FortySix { get; set; } = 46;
		[Default(2)]
		public int Two { get; set; } = 2;
	}

	[Test]
	public void InitializedTypeGeneration()
	{
		JsonSchema expected = new JsonSchemaBuilder()
			.Schema(MetaSchemas.Draft202012Id)
			.Type(SchemaValueType.Object)
			.Properties(
				("FortySix", new JsonSchemaBuilder()
					.Type(SchemaValueType.Integer)
					.Default(46)
				),
				("Two", new JsonSchemaBuilder()
					.Type(SchemaValueType.Integer)
					.Default(2)
				)
			);

		JsonSchema actual = new JsonSchemaBuilder().FromType<InitializedType>();

		AssertEqual(expected, actual);
	}

	private class LinkedList
	{
		public int Value { get; set; }
		public LinkedList Next { get; set; }
	}

	[Test]
	public void RecursiveDefinition()
	{
		JsonSchema expected = new JsonSchemaBuilder()
			.Schema(MetaSchemas.Draft202012Id)
			.Type(SchemaValueType.Object)
			.Properties(
				("Value", new JsonSchemaBuilder().Type(SchemaValueType.Integer)),
				("Next", new JsonSchemaBuilder().Ref("#"))
			);

		JsonSchema actual = new JsonSchemaBuilder().FromType<LinkedList>();

		AssertEqual(expected, actual);
	}

	private class NestedGenericProperties
	{
		public List<List<int>> First { get; set; }
		public List<List<int>> Second { get; set; }
	}

	[Test]
	public void NestedGenericDefinitionName_ContainsEachTypeArgumentOnce()
	{
		JsonSchema expected = new JsonSchemaBuilder()
			.Schema(MetaSchemas.Draft202012Id)
			.Type(SchemaValueType.Object)
			.Properties(
				("First", new JsonSchemaBuilder().Ref("#/$defs/listOfListOfInt32")),
				("Second", new JsonSchemaBuilder().Ref("#/$defs/listOfListOfInt32"))
			)
			.Defs(
				("listOfListOfInt32", new JsonSchemaBuilder()
					.Type(SchemaValueType.Array)
					.Items(new JsonSchemaBuilder()
						.Type(SchemaValueType.Array)
						.Items(new JsonSchemaBuilder().Type(SchemaValueType.Integer))
					)
				)
			);

		JsonSchema actual = new JsonSchemaBuilder().FromType<NestedGenericProperties>();

		AssertEqual(expected, actual);
	}

	private class GenericOuter<T>
	{
		public class Inner
		{
			public T Value { get; set; }
		}

		public class GenericInner<U>
		{
			public T OuterValue { get; set; }
			public U InnerValue { get; set; }
		}
	}

	private class TypesNestedInGenericTypeProperties
	{
		public GenericOuter<int>.Inner First { get; set; }
		public GenericOuter<int>.Inner Second { get; set; }
		public GenericOuter<int>.GenericInner<string> Third { get; set; }
		public GenericOuter<int>.GenericInner<string> Fourth { get; set; }
	}

	[Test]
	public void TypeNestedInGenericTypeDefinitionName_NamesEachTypeWithItsOwnArguments()
	{
		JsonSchema expected = new JsonSchemaBuilder()
			.Schema(MetaSchemas.Draft202012Id)
			.Type(SchemaValueType.Object)
			.Properties(
				("First", new JsonSchemaBuilder().Ref("#/$defs/innerInGenericOuterOfInt32InSchemaGenerationTests")),
				("Second", new JsonSchemaBuilder().Ref("#/$defs/innerInGenericOuterOfInt32InSchemaGenerationTests")),
				("Third", new JsonSchemaBuilder().Ref("#/$defs/genericInnerOfStringInGenericOuterOfInt32InSchemaGenerationTests")),
				("Fourth", new JsonSchemaBuilder().Ref("#/$defs/genericInnerOfStringInGenericOuterOfInt32InSchemaGenerationTests"))
			)
			.Defs(
				("innerInGenericOuterOfInt32InSchemaGenerationTests", new JsonSchemaBuilder()
					.Type(SchemaValueType.Object)
					.Properties(
						("Value", new JsonSchemaBuilder().Type(SchemaValueType.Integer))
					)
				),
				("genericInnerOfStringInGenericOuterOfInt32InSchemaGenerationTests", new JsonSchemaBuilder()
					.Type(SchemaValueType.Object)
					.Properties(
						("OuterValue", new JsonSchemaBuilder().Type(SchemaValueType.Integer)),
						("InnerValue", new JsonSchemaBuilder().Type(SchemaValueType.String))
					)
				)
			);

		JsonSchema actual = new JsonSchemaBuilder().FromType<TypesNestedInGenericTypeProperties>();

		AssertEqual(expected, actual);
	}
}