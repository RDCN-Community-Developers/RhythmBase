using RhythmBase.Adofai.Components;
using RhythmBase.Global.Serialization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RhythmBase.Adofai.Serialization;

[JsonConverterFor(typeof(ColorGradient))]
internal class ColorGradientConverter : MetadataJsonConverter<ColorGradient>
{
	public override ColorGradient? Read(ref Utf8JsonReader reader, Type typeToConvert, MetadataJsonSerializerOptions options)
	{
		if (reader.TokenType == JsonTokenType.String)
		{
			return new ColorGradient { Mode = ColorMode.Color, Color1 = Color.FromRgba(reader.GetString() ?? "ffffff") };
		}
		JsonException.ThrowIfNotMatch(ref reader, JsonTokenType.StartObject);
		ColorGradient value = new();
		while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
		{
			JsonException.ThrowIfNotMatch(ref reader, JsonTokenType.PropertyName);
			if (reader.ValueTextEquals("mode"u8) && reader.Read())
			{
				if (!EnumConverter.TryParse(ref reader, out ColorMode mode))
					throw new JsonException($"Invalid ColorMode value.");
				value.Mode = mode;
			}
			else if (reader.ValueTextEquals("color1"u8) && reader.Read())
				value.Color1 = ReadColor(ref reader);
			else if (reader.ValueTextEquals("color2"u8) && reader.Read())
				value.Color2 = ReadColor(ref reader);
			else if (reader.ValueTextEquals("gradient1"u8) && reader.Read())
				value.Gradient1 = ReadGradient(ref reader, options);
			else if (reader.ValueTextEquals("gradient2"u8) && reader.Read())
				value.Gradient2 = ReadGradient(ref reader, options);
			else
			{
				reader.Read();
				reader.Skip();
			}
		}
		return value;
	}

	private static Color ReadColor(ref Utf8JsonReader reader)
	{
		if (reader.TokenType != JsonTokenType.String)
			throw new JsonException($"Expected color string, got {reader.TokenType}.");
		return Color.FromRgba(reader.GetString() ?? "ffffff");
	}

	private static Gradient ReadGradient(ref Utf8JsonReader reader, MetadataJsonSerializerOptions options)
	{
		JsonException.ThrowIfNotMatch(ref reader, JsonTokenType.StartObject);
		Gradient gradient = new();
		while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
		{
			JsonException.ThrowIfNotMatch(ref reader, JsonTokenType.PropertyName);
			if (reader.ValueTextEquals("mode"u8) && reader.Read())
			{
				if (!EnumConverter.TryParse(ref reader, out GradientMode mode))
					throw new JsonException($"Invalid GradientMode value.");
				gradient.Mode = mode;
			}
			else if (reader.ValueTextEquals("alphaKeys"u8) && reader.Read())
			{
				JsonException.ThrowIfNotMatch(ref reader, JsonTokenType.StartArray);
				while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
				{
					JsonException.ThrowIfNotMatch(ref reader, JsonTokenType.StartObject);
					float time = 0f, alpha = 0f;
					while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
					{
						JsonException.ThrowIfNotMatch(ref reader, JsonTokenType.PropertyName);
						if (reader.ValueTextEquals("time"u8) && reader.Read())
							time = JsonStrictnessPolicy.ReadSingle(ref reader, options, "gradient.alphaKeys.time", time);
						else if (reader.ValueTextEquals("alpha"u8) && reader.Read())
							alpha = JsonStrictnessPolicy.ReadSingle(ref reader, options, "gradient.alphaKeys.alpha", alpha);
						else
						{
							reader.Read();
							reader.Skip();
						}
					}
					gradient.AlphaKeys.Add(new AlphaKey(alpha, time));
				}
			}
			else if (reader.ValueTextEquals("colorKeys"u8) && reader.Read())
			{
				JsonException.ThrowIfNotMatch(ref reader, JsonTokenType.StartArray);
				while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
				{
					JsonException.ThrowIfNotMatch(ref reader, JsonTokenType.StartObject);
					float time = 0f;
					Color color = Color.White;
					while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
					{
						JsonException.ThrowIfNotMatch(ref reader, JsonTokenType.PropertyName);
						if (reader.ValueTextEquals("time"u8) && reader.Read())
							time = JsonStrictnessPolicy.ReadSingle(ref reader, options, "gradient.colorKeys.time", time);
						else if (reader.ValueTextEquals("color"u8) && reader.Read())
							color = ReadColor(ref reader);
						else
						{
							reader.Read();
							reader.Skip();
						}
					}
					gradient.ColorKeys.Add(new ColorKey(time, color));
				}
			}
			else
			{
				reader.Read();
				reader.Skip();
			}
		}
		return gradient;
	}

	public override void Write(Utf8JsonWriter writer, ColorGradient value, MetadataJsonSerializerOptions options)
	{
		writer.WriteStartObject();
		writer.WriteString("mode"u8, value.Mode.ToEnumString());
		switch (value.Mode)
		{
			case ColorMode.Color:
				WriteColor(writer, "color1"u8, value.Color1);
				break;
			case ColorMode.TwoColors:
				WriteColor(writer, "color1"u8, value.Color1);
				WriteColor(writer, "color2"u8, value.Color2);
				break;
			case ColorMode.RandomColor:
			case ColorMode.Gradient:
				writer.WritePropertyName("gradient1"u8);
				WriteGradient(writer, value.Gradient1);
				break;
			case ColorMode.TwoGradients:
				writer.WritePropertyName("gradient1"u8);
				WriteGradient(writer, value.Gradient1);
				writer.WritePropertyName("gradient2"u8);
				WriteGradient(writer, value.Gradient2);
				break;
		}
		writer.WriteEndObject();
	}

	private static void WriteColor(Utf8JsonWriter writer, ReadOnlySpan<byte> name, Color color)
	{
		writer.WriteString(name, $"{color.R:x2}{color.G:x2}{color.B:x2}");
	}

	private static void WriteGradient(Utf8JsonWriter writer, Gradient gradient)
	{
		writer.WriteStartObject();
		writer.WriteString("mode"u8, gradient.Mode.ToEnumString());
		writer.WriteStartArray("alphaKeys"u8);
		foreach (AlphaKey key in gradient.AlphaKeys)
		{
			writer.WriteStartObject();
			writer.WriteNumber("time"u8, key.Time);
			writer.WriteNumber("alpha"u8, key.Alpha);
			writer.WriteEndObject();
		}
		writer.WriteEndArray();
		writer.WriteStartArray("colorKeys"u8);
		foreach (ColorKey key in gradient.ColorKeys)
		{
			writer.WriteStartObject();
			writer.WriteNumber("time"u8, key.Time);
			WriteColor(writer, "color"u8, key.Color);
			writer.WriteEndObject();
		}
		writer.WriteEndArray();
		writer.WriteEndObject();
	}
}
