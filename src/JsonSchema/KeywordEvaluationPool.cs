using System;
using System.Collections.Generic;

namespace Json.Schema;

/// <summary>
/// Holds the keyword evaluation arrays of one schema evaluation so that nodes with the same number of keywords reuse them.
/// </summary>
/// <remarks>
/// A node rents an array when it starts evaluating its keywords and returns it when it finishes. Nested nodes rent while
/// their parent still holds its array, so the pool keeps a stack of free arrays for each length. A returned array is
/// cleared, so the next node finds every entry at its default value, as in a new array.
/// </remarks>
internal class KeywordEvaluationPool
{
	private Stack<KeywordEvaluation[]>?[] _free = [];

	public KeywordEvaluation[] Rent(int length)
	{
		if (length == 0) return [];
		if (length < _free.Length && _free[length] is { Count: > 0 } free) return free.Pop();

		return new KeywordEvaluation[length];
	}

	public void Return(KeywordEvaluation[] array)
	{
		var length = array.Length;
		if (length == 0) return;

		Array.Clear(array, 0, length);
		if (length >= _free.Length)
			Array.Resize(ref _free, length + 1);
		(_free[length] ??= new()).Push(array);
	}
}
