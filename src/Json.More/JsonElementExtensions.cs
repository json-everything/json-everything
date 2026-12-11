using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Json.More;

/// <summary>
/// Provides extension functionality for <see cref="JsonElement"/>.
/// </summary>
public static class JsonElementExtensions
{
	/// <summary>
	/// Determines JSON-compatible equivalence.
	/// </summary>
	/// <param name="a">The first element.</param>
	/// <param name="b">The second element.</param>
	/// <returns>`true` if the element are equivalent; `false` otherwise.</returns>
	/// <exception cref="ArgumentOutOfRangeException">The <see cref="JsonElement.ValueKind"/> is not valid.</exception>
	public static bool IsEquivalentTo(this JsonElement a, JsonElement b)
	{
		if (a.ValueKind != b.ValueKind) return false;
		switch (a.ValueKind)
		{
			case JsonValueKind.Object:
				return ObjectsAreEquivalent(a, b);
			case JsonValueKind.Array:
				if (a.GetArrayLength() != b.GetArrayLength()) return false;
				var bItems = b.EnumerateArray();
				foreach (var aItem in a.EnumerateArray())
				{
					bItems.MoveNext();
					if (!aItem.IsEquivalentTo(bItems.Current)) return false;
				}
				return true;
			case JsonValueKind.String:
				return StringsAreEqual(a, b);
			case JsonValueKind.Number:
				return a.GetDecimal() == b.GetDecimal();
			case JsonValueKind.Undefined:
				return false;
			case JsonValueKind.True:
			case JsonValueKind.False:
			case JsonValueKind.Null:
				return true;
			default:
				throw new ArgumentOutOfRangeException();
		}
	}

	// source: https://stackoverflow.com/a/60592310/878701, modified for netstandard2.0
	// license: https://creativecommons.org/licenses/by-sa/4.0/
	/// <summary>
	/// Generate a consistent JSON-value-based hash code for the element.
	/// </summary>
	/// <param name="element">The element.</param>
	/// <param name="maxHashDepth">Maximum depth to calculate.  Default is -1 which utilizes the entire structure without limitation.</param>
	/// <returns>The hash code.</returns>
	/// <remarks>
	/// See the following for discussion on why the default implementation is insufficient:
	///
	/// - https://github.com/json-everything/json-everything/issues/76
	/// - https://github.com/dotnet/runtime/issues/33388
	/// </remarks>
	public static int GetEquivalenceHashCode(this JsonElement element, int maxHashDepth = -1) => 
		ComputeHashCode(element, 0, maxHashDepth);

	private static int ComputeHashCode(JsonElement element, int depth, int maxHashDepth)
	{
		var hash = Combine(0, (int)element.ValueKind);

		switch (element.ValueKind)
		{
			case JsonValueKind.Null:
			case JsonValueKind.True:
			case JsonValueKind.False:
			case JsonValueKind.Undefined:
				break;

			case JsonValueKind.Number:
				// Equivalence compares numbers as decimals, so equal decimals must give equal hashes.
				hash = Combine(hash, element.TryGetDecimal(out var number)
					? number.GetHashCode()
					: element.GetRawText().GetHashCode());
				break;

			case JsonValueKind.String:
				hash = Combine(hash, GetStringHashCode(element));
				break;

			case JsonValueKind.Array:
				if (depth != maxHashDepth)
					foreach (var item in element.EnumerateArray())
						hash = Combine(hash, ComputeHashCode(item, depth + 1, maxHashDepth));
				else
					hash = Combine(hash, element.GetArrayLength());
				break;

			case JsonValueKind.Object:
				// Adding the property hashes makes the result independent of property order, as equivalence is.
				var properties = 0;
				foreach (var property in element.EnumerateObject())
				{
					var propertyHash = GetPropertyNameHashCode(property);
					if (depth != maxHashDepth)
						propertyHash = Combine(propertyHash, ComputeHashCode(property.Value, depth + 1, maxHashDepth));
					unchecked
					{
						properties += propertyHash;
					}
				}
				hash = Combine(hash, properties);
				break;

			default:
				throw new JsonException($"Unknown JsonValueKind {element.ValueKind}");
		}

		return hash;
	}

	private static int Combine(int current, int value)
	{
		unchecked
		{
			return current * 397 ^ value;
		}
	}

	/// <summary>
	/// Just a shortcut for calling `JsonSerializer.Serialize()` because `.ToString()` doesn't do what you might expect.
	/// </summary>
	/// <param name="element">The value to convert.</param>
	/// <returns>A JSON string.</returns>
	/// <remarks>
	/// See https://github.com/dotnet/runtime/issues/42502
	/// </remarks>
	public static string ToJsonString(this JsonElement element)
	{
		return JsonSerializer.Serialize(element, MoreSerializerContext.Default.JsonElement);
	}

	/// <summary>
	/// Converts a <see cref="long"/> to a <see cref="JsonElement"/>.
	/// </summary>
	/// <param name="value">The value to convert.</param>
	/// <returns>A <see cref="JsonElement"/> representing the value.</returns>
	/// <remarks>This is a workaround for lack of native support in the System.Text.Json namespace.</remarks>
	public static JsonElement AsJsonElement(this long value)
	{
		using var doc = JsonDocument.Parse(value.ToString(CultureInfo.InvariantCulture));
		return doc.RootElement.Clone();
	}

	/// <summary>
	/// Converts a <see cref="int"/> to a <see cref="JsonElement"/>.
	/// </summary>
	/// <param name="value">The value to convert.</param>
	/// <returns>A <see cref="JsonElement"/> representing the value.</returns>
	/// <remarks>This is a workaround for lack of native support in the System.Text.Json namespace.</remarks>
	public static JsonElement AsJsonElement(this int value)
	{
		using var doc = JsonDocument.Parse(value.ToString(CultureInfo.InvariantCulture));
		return doc.RootElement.Clone();
	}

	/// <summary>
	/// Converts a <see cref="short"/> to a <see cref="JsonElement"/>.
	/// </summary>
	/// <param name="value">The value to convert.</param>
	/// <returns>A <see cref="JsonElement"/> representing the value.</returns>
	/// <remarks>This is a workaround for lack of native support in the System.Text.Json namespace.</remarks>
	public static JsonElement AsJsonElement(this short value)
	{
		using var doc = JsonDocument.Parse(value.ToString(CultureInfo.InvariantCulture));
		return doc.RootElement.Clone();
	}

	/// <summary>
	/// Converts a <see cref="bool"/> to a <see cref="JsonElement"/>.
	/// </summary>
	/// <param name="value">The value to convert.</param>
	/// <returns>A <see cref="JsonElement"/> representing the value.</returns>
	/// <remarks>This is a workaround for lack of native support in the System.Text.Json namespace.</remarks>
	public static JsonElement AsJsonElement(this bool value)
	{
		using var doc = JsonDocument.Parse(value ? "true" : "false");
		return doc.RootElement.Clone();
	}

	/// <summary>
	/// Converts a <see cref="long"/> to a <see cref="JsonElement"/>.
	/// </summary>
	/// <param name="value">The value to convert.</param>
	/// <returns>A <see cref="JsonElement"/> representing the value.</returns>
	/// <remarks>This is a workaround for lack of native support in the System.Text.Json namespace.</remarks>
	public static JsonElement AsJsonElement(this decimal value)
	{
		using var doc = JsonDocument.Parse(value.ToString(CultureInfo.InvariantCulture));
		return doc.RootElement.Clone();
	}

	/// <summary>
	/// Converts a <see cref="double"/> to a <see cref="JsonElement"/>.
	/// </summary>
	/// <param name="value">The value to convert.</param>
	/// <returns>A <see cref="JsonElement"/> representing the value.</returns>
	/// <remarks>This is a workaround for lack of native support in the System.Text.Json namespace.</remarks>
	public static JsonElement AsJsonElement(this double value)
	{
		using var doc = JsonDocument.Parse(value.ToString(CultureInfo.InvariantCulture));
		return doc.RootElement.Clone();
	}

	/// <summary>
	/// Converts a <see cref="float"/> to a <see cref="JsonElement"/>.
	/// </summary>
	/// <param name="value">The value to convert.</param>
	/// <returns>A <see cref="JsonElement"/> representing the value.</returns>
	/// <remarks>This is a workaround for lack of native support in the System.Text.Json namespace.</remarks>
	public static JsonElement AsJsonElement(this float value)
	{
		using var doc = JsonDocument.Parse(value.ToString(CultureInfo.InvariantCulture));
		return doc.RootElement.Clone();
	}

	/// <summary>
	/// Converts a <see cref="string"/> to a <see cref="JsonElement"/>.  Can also be used to get a `null` element.
	/// </summary>
	/// <param name="value">The value to convert.</param>
	/// <returns>A <see cref="JsonElement"/> representing the value.</returns>
	/// <remarks>This is a workaround for lack of native support in the System.Text.Json namespace.</remarks>
	public static JsonElement AsJsonElement(this string? value)
	{
		using var doc = JsonDocument.Parse(JsonSerializer.Serialize(value, MoreSerializerContext.Default.String!));
		return doc.RootElement.Clone();
	}

	/// <summary>
	/// Converts a <see cref="long"/> to a <see cref="JsonElement"/>.
	/// </summary>
	/// <param name="values">The array of values to convert.</param>
	/// <returns>A <see cref="JsonElement"/> representing the value.</returns>
	/// <remarks>This is a workaround for lack of native support in the System.Text.Json namespace.</remarks>
	public static JsonElement AsJsonElement(this IEnumerable<JsonElement> values)
	{
		using var doc = JsonDocument.Parse($"[{string.Join(",", values.Select(v => v.ToJsonString()))}]");
		return doc.RootElement.Clone();
	}

	/// <summary>
	/// Converts a <see cref="long"/> to a <see cref="JsonElement"/>.
	/// </summary>
	/// <param name="values">The value to convert.</param>
	/// <returns>A <see cref="JsonElement"/> representing the value.</returns>
	/// <remarks>This is a workaround for lack of native support in the System.Text.Json namespace.</remarks>
	public static JsonElement AsJsonElement(this IDictionary<string, JsonElement> values)
	{
		using var doc = JsonDocument.Parse($"{{{string.Join(",", values.Select(v => $"{JsonSerializer.Serialize(v.Key, MoreSerializerContext.Default.String)}:{v.Value.ToJsonString()}"))}}}");
		return doc.RootElement.Clone();
	}

	/// <summary>
	/// Converts a <see cref="JsonElement"/> to a <see cref="JsonNode"/>.
	/// </summary>
	/// <param name="element">The element.</param>
	/// <returns>An equivalent node.</returns>
	/// <remarks>
	/// This provides a single point of conversion as one is not provided by .Net.
	/// See https://github.com/dotnet/runtime/issues/70427 for more information.
	/// </remarks>
	public static JsonNode? AsNode(this JsonElement element) => element.ValueKind switch
	{
		JsonValueKind.Array => JsonArray.Create(element),
		JsonValueKind.Object => JsonObject.Create(element),
		_ => JsonValue.Create(element)
	};

	[RequiresDynamicCode("Calls System.Text.Json.JsonSerializer.Deserialize<TValue>(JsonSerializerOptions)")]
	[RequiresUnreferencedCode("Calls System.Text.Json.JsonSerializer.Deserialize<TValue>(JsonSerializerOptions)")]
	internal static T? ReadValue<T>(ref JsonElement.ArrayEnumerator enumerator, JsonSerializerOptions options)
	{
		enumerator.MoveNext();
		return enumerator.Current.Deserialize<T>(options);
	}

	private static bool ObjectsAreEquivalent(JsonElement a, JsonElement b)
	{
		var count = 0;
		foreach (var _ in a.EnumerateObject()) count++;
		foreach (var _ in b.EnumerateObject()) count--;
		if (count != 0) return false;

		foreach (var aProperty in a.EnumerateObject())
		{
#if NET10_0_OR_GREATER || NETSTANDARD2_0
			// The raw name is the decoded name unless it contains an escape sequence.
			var rawName = JsonMarshal.GetRawUtf8PropertyName(aProperty);
			var name = rawName.IndexOf((byte)'\\') == -1 ? null : aProperty.Name;
#else
			var name = aProperty.Name;
#endif
			var found = false;
			foreach (var bProperty in b.EnumerateObject())
			{
#if NET10_0_OR_GREATER || NETSTANDARD2_0
				var matches = name is null ? bProperty.NameEquals(rawName) : bProperty.NameEquals(name);
#else
				var matches = bProperty.NameEquals(name);
#endif
				if (!matches) continue;
				if (!aProperty.Value.IsEquivalentTo(bProperty.Value)) return false;

				found = true;
				break;
			}

			if (!found) return false;
		}

		return true;
	}

	private static bool StringsAreEqual(JsonElement a, JsonElement b)
	{
#if NET9_0_OR_GREATER || NETSTANDARD2_0
		// The raw value is the decoded value, in quotes, unless it contains an escape sequence.
		var aRaw = JsonMarshal.GetRawUtf8Value(a);
		var bRaw = JsonMarshal.GetRawUtf8Value(b);
		if (aRaw.IndexOf((byte)'\\') == -1 && bRaw.IndexOf((byte)'\\') == -1)
			return aRaw.SequenceEqual(bRaw);
#endif
		return a.ValueEquals(b.GetString());
	}

	private static int GetStringHashCode(JsonElement element)
	{
#if NET9_0_OR_GREATER || NETSTANDARD2_0
		var raw = JsonMarshal.GetRawUtf8Value(element);
		raw = raw[1..^1];
		return raw.IndexOf((byte)'\\') == -1
			? HashUtf8(raw)
			: HashUtf8(Encoding.UTF8.GetBytes(element.GetString()!));
#else
		return HashUtf16(element.GetString().AsSpan());
#endif
	}

	private static int GetPropertyNameHashCode(JsonProperty property)
	{
#if NET10_0_OR_GREATER || NETSTANDARD2_0
		var raw = JsonMarshal.GetRawUtf8PropertyName(property);
		return raw.IndexOf((byte)'\\') == -1
			? HashUtf8(raw)
			: HashUtf8(Encoding.UTF8.GetBytes(property.Name));
#else
		return HashUtf16(property.Name.AsSpan());
#endif
	}

	// FNV-1a
	private static int HashUtf8(ReadOnlySpan<byte> bytes)
	{
		unchecked
		{
			var hash = (int)2166136261;
			foreach (var b in bytes)
			{
				hash = (hash ^ b) * 16777619;
			}
			return hash;
		}
	}

	// FNV-1a
	private static int HashUtf16(ReadOnlySpan<char> chars)
	{
		unchecked
		{
			var hash = (int)2166136261;
			foreach (var c in chars)
			{
				hash = (hash ^ c) * 16777619;
			}
			return hash;
		}
	}

}

[JsonSerializable(typeof(JsonElement))]
[JsonSerializable(typeof(string))]
internal partial class MoreSerializerContext : JsonSerializerContext;
