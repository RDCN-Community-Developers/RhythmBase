using RhythmBase.Adofai.Components;
using RhythmBase.Adofai.Serialization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RhythmBase.Adofai.Serialization;

[JsonConverterFor(typeof(ValueRange))]
internal class ValueRangeConverter : JsonConverter<ValueRange>
{
	public override ValueRange Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
	{
		JsonException.ThrowIfNotMatch(ref reader, JsonTokenType.StartArray);
		reader.Read();
		float min = ReadValue(ref reader);
		reader.Read();
		JsonException.ThrowIfNotMatch(ref reader, JsonTokenType.Number);
		float max = ReadValue(ref reader);
		reader.Read();
		JsonException.ThrowIfNotMatch(ref reader, JsonTokenType.EndArray);
		return new ValueRange(min, max);
	}

	private static float ReadValue(ref Utf8JsonReader reader)
	{
		if (reader.TokenType == JsonTokenType.Null)
			return float.NaN;
		JsonException.ThrowIfNotMatch(ref reader, JsonTokenType.Number);
		return reader.GetSingle();
	}

	public override void Write(Utf8JsonWriter writer, ValueRange value, JsonSerializerOptions options)
	{
		writer.WriteStartArray();
		WriteValue(writer, value.Min);
		WriteValue(writer, value.Max);
		writer.WriteEndArray();
	}

	private static void WriteValue(Utf8JsonWriter writer, float value)
	{
		if (float.IsNaN(value))
			writer.WriteNullValue();
		else
			writer.WriteNumberValue(value);
	}
}

[JsonConverterFor(typeof(ValueRangePair))]
internal class ValueRangePairConverter : JsonConverter<ValueRangePair>
{
	public override ValueRangePair Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
	{
		JsonException.ThrowIfNotMatch(ref reader, JsonTokenType.StartArray);
		reader.Read();
		ValueRange x = ReadRange(ref reader);
		reader.Read();
		ValueRange y = ReadRange(ref reader);
		reader.Read();
		JsonException.ThrowIfNotMatch(ref reader, JsonTokenType.EndArray);
		return new ValueRangePair(x, y);
	}

	private static ValueRange ReadRange(ref Utf8JsonReader reader)
	{
		JsonException.ThrowIfNotMatch(ref reader, JsonTokenType.StartArray);
		reader.Read();
		float min = ReadValue(ref reader);
		reader.Read();
		float max = ReadValue(ref reader);
		reader.Read();
		JsonException.ThrowIfNotMatch(ref reader, JsonTokenType.EndArray);
		return new ValueRange(min, max);
	}

	private static float ReadValue(ref Utf8JsonReader reader)
	{
		if (reader.TokenType == JsonTokenType.Null)
			return float.NaN;
		JsonException.ThrowIfNotMatch(ref reader, JsonTokenType.Number);
		return reader.GetSingle();
	}

	public override void Write(Utf8JsonWriter writer, ValueRangePair value, JsonSerializerOptions options)
	{
		writer.WriteStartArray();
		WriteRange(writer, value.X);
		WriteRange(writer, value.Y);
		writer.WriteEndArray();
	}

	private static void WriteRange(Utf8JsonWriter writer, ValueRange value)
	{
		writer.WriteStartArray();
		WriteValue(writer, value.Min);
		WriteValue(writer, value.Max);
		writer.WriteEndArray();
	}

	private static void WriteValue(Utf8JsonWriter writer, float value)
	{
		if (float.IsNaN(value))
			writer.WriteNullValue();
		else
			writer.WriteNumberValue(value);
	}
}
