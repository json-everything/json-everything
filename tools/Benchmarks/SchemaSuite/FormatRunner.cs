using System.Text.Json;
using BenchmarkDotNet.Attributes;
using Json.Schema;

namespace Json.Benchmarks.SchemaSuite;

[MemoryDiagnoser]
public class FormatRunner
{
	private static readonly JsonElement _date = Parse("2023-12-15");
	private static readonly JsonElement _time = Parse("14:22:00.123+01:00");
	private static readonly JsonElement _timeZulu = Parse("14:22:00Z");
	private static readonly JsonElement _dateTime = Parse("2023-12-15T14:22:00.123+01:00");
	private static readonly JsonElement _dateTimeZulu = Parse("2023-12-15T14:22:00Z");

	[Benchmark]
	public bool Date() => Formats.Date.Validate(_date, out _);

	[Benchmark]
	public bool Time() => Formats.Time.Validate(_time, out _);

	[Benchmark]
	public bool TimeZulu() => Formats.Time.Validate(_timeZulu, out _);

	[Benchmark]
	public bool DateTime() => Formats.DateTime.Validate(_dateTime, out _);

	[Benchmark]
	public bool DateTimeZulu() => Formats.DateTime.Validate(_dateTimeZulu, out _);

	private static JsonElement Parse(string value) =>
		JsonDocument.Parse(JsonSerializer.Serialize(value)).RootElement.Clone();
}
