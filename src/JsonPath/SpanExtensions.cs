using System;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Json.Path;

internal static class SpanExtensions
{
	public static bool IsPathWhitespace(this char ch) => ch is ' ' or '\t' or '\n' or '\r';

	public static bool ConsumeWhitespace(this ReadOnlySpan<char> span, ref int i)
	{
		while (i < span.Length && span[i].IsPathWhitespace())
		{
			i++;
		}
		return i != span.Length;
	}

	public static bool EnsureValidNameCharacter(this ReadOnlySpan<char> span, int i)
	{
		return span[i] >= 0x20;
	}

	private const long _minInteger = -(2L << 52); // -(2^53)
	private const long _maxInteger = 2L << 52; // 2^53

	public static bool TryGetInt(this ReadOnlySpan<char> span, ref int index, out int value)
	{
		var negative = false;
		var i = index;
		if (span[i] == '-')
		{
			negative = true;
			i++;
		}

		// Now move past digits
		var foundNumber = false;
		var zeroStart = false;
		long parsedValue = 0;
		var overflowed = false;
		value = 0;
		while (i < span.Length && char.IsDigit(span[i]))
		{
			if (zeroStart) return false;

			if (!foundNumber && span[i] == '0')
				zeroStart = true;

			foundNumber = true;
			if (!overflowed)
			{
				parsedValue = parsedValue * 10 + span[i] - '0';
				overflowed = parsedValue is <= _minInteger or >= _maxInteger;
			}

			i++;
		}

		if (overflowed) return false;

		if (negative)
		{
			if (parsedValue == 0) return false;
			parsedValue = -parsedValue;
		}

		index = i;
		value = (int)Math.Min(int.MaxValue, Math.Max(int.MinValue, parsedValue));
		return foundNumber;
	}

	public static bool TryParseJson(this ReadOnlySpan<char> span, ref int i, out JsonNode? node)
	{
		if (!span.ConsumeWhitespace(ref i))
		{
			node = null;
			return false;
		}

		try
		{
			int end = i;
			char endChar;
			switch (span[i])
			{
				case 'f':
					end += 5;
					break;
				case 't':
				case 'n':
					end += 4;
					break;
				case '.':
				case '-':
				case '0':
				case '1':
				case '2':
				case '3':
				case '4':
				case '5':
				case '6':
				case '7':
				case '8':
				case '9':
					end = i;
					var allowDash = true;
					while (end < span.Length && (span[end].In('0'..('9' + 1)) ||
												 span[end].In('e', 'E', '.', '-', '+')))
					{
						if (!allowDash && span[end] is '-' or '+') break;
						allowDash = span[end] is 'e' or 'E';
						end++;
					}
					break;
				case '\'':
				case '"':
					end = i + 1;
					endChar = span[i];
					while (end < span.Length && span[end] != endChar)
					{
						if (span[end] == '\\')
						{
							end++;
							if (end >= span.Length) break;
						}
						end++;
					}

					end++;
					break;
				case '{':
				case '[':
					end = i + 1;
					endChar = span[i] == '{' ? '}' : ']';
					var inString = false;
					while (end < span.Length)
					{
						var escaped = false;
						if (span[end] == '\\')
						{
							escaped = true;
							end++;
							if (end >= span.Length) break;
						}
						if (!escaped && span[end] == '"')
						{
							inString = !inString;
						}
						else if (!inString && span[end] == endChar) break;

						end++;
					}

					end++;
					break;
				default:
					node = null;
					return false;
			}

			var block = span[i..end];
			if (block[0] == '\'' && block[^1] == '\'')
				block = $"\"{block[1..^1].ToString().Replace("\"", "\\\"").Replace("\\'", "'")}\"".AsSpan();
			node = JsonNode.Parse(block.ToString());
			// JsonNode defers string decoding, so reading the string here rejects unpaired surrogate escapes.
			if (node is JsonValue value && value.GetValueKind() == JsonValueKind.String)
				_ = value.GetValue<string>();
			i = end;
			return true;
		}
		catch
		{
			node = null;
			return false;
		}
	}
}