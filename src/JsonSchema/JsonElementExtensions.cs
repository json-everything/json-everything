using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json;
using Json.More;

namespace Json.Schema;

/// <summary>
/// Provides some schema-related functionality for <see cref="JsonElement"/>.
/// </summary>
public static class JsonElementExtensions
{
	/// <summary>
	/// Represents a JSON element with the boolean value <see langword="true"/>.
	/// </summary>
	public static JsonElement True = true.AsJsonElement();
	/// <summary>
	/// Represents a JSON Boolean value of <see langword="false"/> as a <see cref="JsonElement"/>.
	/// </summary>
	public static JsonElement False = false.AsJsonElement();

	/// <summary>
	/// Provides the JSON Schema type for a value.
	/// </summary>
	/// <param name="element">The node.</param>
	/// <returns>The <see cref="SchemaValueType"/> of the value.</returns>
	/// <exception cref="ArgumentOutOfRangeException"></exception>
	public static SchemaValueType GetSchemaValueType(this JsonElement element) =>
		element.ValueKind switch
		{
			JsonValueKind.Object => SchemaValueType.Object,
			JsonValueKind.Array => SchemaValueType.Array,
			JsonValueKind.String => SchemaValueType.String,
			JsonValueKind.Number => JsonMath.IsInteger(element)
				? SchemaValueType.Integer
				: SchemaValueType.Number,
			JsonValueKind.True => SchemaValueType.Boolean,
			JsonValueKind.False => SchemaValueType.Boolean,
			JsonValueKind.Null => SchemaValueType.Null,
			_ => throw new ArgumentOutOfRangeException(nameof(element.ValueKind), element.ValueKind, null)
		};

	/// <summary>
	/// Gets a number that is never less than the count of text elements in a string element.
	/// </summary>
	/// <remarks>
	/// Where the raw UTF-8 value is available, this is its byte count. Each text element takes at least one UTF-16 code
	/// unit, and each code unit takes at least one byte of raw JSON, so the byte count is never less than the text element
	/// count. Without the raw value, this is <see cref="long.MaxValue"/>.
	/// </remarks>
	internal static long GetTextElementCountUpperBound(this JsonElement element)
	{
#if NET9_0_OR_GREATER || NETSTANDARD2_0
		// The raw value includes the enclosing quotes.
		return JsonMarshal.GetRawUtf8Value(element).Length - 2;
#else
		return long.MaxValue;
#endif
	}

	/// <summary>
	/// Counts the text elements in a string element, as <see cref="StringInfo.LengthInTextElements"/> does.
	/// </summary>
	internal static long GetTextElementCount(this JsonElement element)
	{
#if NET9_0_OR_GREATER || NETSTANDARD2_0
		// JSON requires control characters in a string to be escaped, so a raw value with no escape sequence and no
		// byte above 0x7F holds only printable ASCII characters, each its own text element.
		var raw = JsonMarshal.GetRawUtf8Value(element);
		raw = raw[1..^1];
		var isPlainAscii = true;
		foreach (var b in raw)
		{
			if (b < 0x80 && b != '\\') continue;

			isPlainAscii = false;
			break;
		}
		if (isPlainAscii) return raw.Length;
#endif

		var value = element.GetString()!;
#if NET5_0_OR_GREATER
		var remaining = value.AsSpan();
		long count = 0;
		while (!remaining.IsEmpty)
		{
			remaining = remaining[StringInfo.GetNextTextElementLength(remaining)..];
			count++;
		}
		return count;
#else
		return new StringInfo(value).LengthInTextElements;
#endif
	}
}