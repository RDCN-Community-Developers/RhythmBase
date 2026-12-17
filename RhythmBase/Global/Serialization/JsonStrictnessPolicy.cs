using System.Buffers;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace RhythmBase.Global.Serialization;

/// <summary>
/// Shared JSON reading policies implementing the <see cref="JsonStrictness"/> contract.
/// Strict fails on model contract violations; Corrective coerces/clamps/truncates when possible;
/// Fallback uses defaults for invalid scalar values.
/// </summary>
public static class JsonStrictnessPolicy
{
	public static JsonException UnexpectedProperty(string fieldName, string owner)
		=> new($"Unexpected property '{fieldName}' in {owner}.");

	public static string ReadString(ref Utf8JsonReader reader, MetadataJsonSerializerOptions options, string fieldName, string defaultValue = "", int maxLength = 0)
	{
		if (reader.TokenType == JsonTokenType.String)
		{
			string value = reader.GetString() ?? defaultValue;
			return ApplyLength(value, options, fieldName, maxLength);
		}
		if (options.Strictness == JsonStrictness.Strict)
			throw new JsonException($"Expected String token for '{fieldName}', got {reader.TokenType}.");
		string converted = reader.TokenType switch
		{
			JsonTokenType.Number or JsonTokenType.True or JsonTokenType.False => Encoding.UTF8.GetString(reader.HasValueSequence ? reader.ValueSequence.ToArray() : reader.ValueSpan),
			_ => defaultValue,
		};
		SkipComposite(ref reader);
		return options.Strictness == JsonStrictness.Corrective
			? ApplyLength(converted, options, fieldName, maxLength)
			: defaultValue;
	}

	public static bool ReadBoolean(ref Utf8JsonReader reader, MetadataJsonSerializerOptions options, string fieldName, bool defaultValue = false)
	{
		if (reader.TokenType is JsonTokenType.True or JsonTokenType.False)
			return reader.GetBoolean();
		if (options.Strictness == JsonStrictness.Strict)
			throw new JsonException($"Expected Boolean token for '{fieldName}', got {reader.TokenType}.");
		if (options.Strictness == JsonStrictness.Corrective)
		{
			if (reader.TokenType == JsonTokenType.String)
			{
				string text = reader.GetString() ?? "";
				if (bool.TryParse(text, out bool parsed)) return parsed;
				if (text == "1" || string.Equals(text, "Enabled", StringComparison.OrdinalIgnoreCase)) return true;
				if (text == "0" || string.Equals(text, "Disabled", StringComparison.OrdinalIgnoreCase)) return false;
			}
			else if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out int number))
				return number != 0;
		}
		SkipComposite(ref reader);
		return defaultValue;
	}

	public static int ReadInt32(ref Utf8JsonReader reader, MetadataJsonSerializerOptions options, string fieldName, int defaultValue = 0, int min = int.MinValue, int max = int.MaxValue)
	{
		if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out int value))
			return ApplyRange(value, options, fieldName, min, max, defaultValue);
		if (options.Strictness == JsonStrictness.Strict)
			throw new JsonException($"Expected Int32 number for '{fieldName}', got {reader.TokenType}.");
		if (options.Strictness == JsonStrictness.Corrective)
		{
			if (reader.TokenType == JsonTokenType.String && int.TryParse(reader.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
				return ApplyRange(parsed, options, fieldName, min, max, defaultValue);
			if (reader.TokenType == JsonTokenType.Number && reader.TryGetDouble(out double d))
				return ApplyRange((int)Clamp(Math.Round(d), int.MinValue, int.MaxValue), options, fieldName, min, max, defaultValue);
		}
		return defaultValue;
	}

	public static long ReadInt64(ref Utf8JsonReader reader, MetadataJsonSerializerOptions options, string fieldName, long defaultValue = 0)
	{
		if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt64(out long value))
			return value;
		if (options.Strictness == JsonStrictness.Strict)
			throw new JsonException($"Expected Int64 number for '{fieldName}', got {reader.TokenType}.");
		if (options.Strictness == JsonStrictness.Corrective)
		{
			if (reader.TokenType == JsonTokenType.String && long.TryParse(reader.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out long parsed))
				return parsed;
			if (reader.TokenType == JsonTokenType.Number && reader.TryGetDouble(out double d))
				return (long)Math.Round(d);
		}
		return defaultValue;
	}

	public static float ReadSingle(ref Utf8JsonReader reader, MetadataJsonSerializerOptions options, string fieldName, float defaultValue = 0f, float min = float.NegativeInfinity, float max = float.PositiveInfinity)
	{
		if (reader.TokenType == JsonTokenType.Number && reader.TryGetSingle(out float value))
			return ApplyRange(value, options, fieldName, min, max, defaultValue);
		if (options.Strictness == JsonStrictness.Strict)
			throw new JsonException($"Expected Single number for '{fieldName}', got {reader.TokenType}.");
		if (options.Strictness == JsonStrictness.Corrective)
		{
			if (reader.TokenType == JsonTokenType.String && float.TryParse(reader.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed))
				return ApplyRange(parsed, options, fieldName, min, max, defaultValue);
			if (reader.TokenType == JsonTokenType.Number && reader.TryGetDouble(out double d))
				return ApplyRange((float)d, options, fieldName, min, max, defaultValue);
		}
		return defaultValue;
	}

	public static double ReadDouble(ref Utf8JsonReader reader, MetadataJsonSerializerOptions options, string fieldName, double defaultValue = 0d)
	{
		if (reader.TokenType == JsonTokenType.Number && reader.TryGetDouble(out double value))
			return value;
		if (options.Strictness == JsonStrictness.Strict)
			throw new JsonException($"Expected Double number for '{fieldName}', got {reader.TokenType}.");
		if (options.Strictness == JsonStrictness.Corrective)
		{
			if (reader.TokenType == JsonTokenType.String && double.TryParse(reader.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed))
				return parsed;
			if (reader.TokenType == JsonTokenType.Number && reader.TryGetDouble(out double d))
				return d;
		}
		return defaultValue;
	}

	/// <summary>Skips the current value if it is an object or array; primitive tokens are already positioned on their value.</summary>
	public static void SkipValue(ref Utf8JsonReader reader)
	{
		if (reader.TokenType is JsonTokenType.StartObject or JsonTokenType.StartArray)
			reader.Skip();
	}

	/// <summary>Reads an enum whose JSON representation is numeric.</summary>
	public static T ReadNumericEnum<T>(ref Utf8JsonReader reader, MetadataJsonSerializerOptions options, string fieldName, T defaultValue = default) where T : struct, Enum
	{
		if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt64(out long number))
		{
			T value = (T)Enum.ToObject(typeof(T), number);
			bool flags = typeof(T).IsDefined(typeof(FlagsAttribute), false);
			if (flags || Enum.IsDefined(typeof(T), value))
				return value;
			if (options.Strictness == JsonStrictness.Strict)
				throw new JsonException($"Invalid numeric enum value '{number}' for '{fieldName}' ({typeof(T).Name}).");
			return defaultValue;
		}
		if (options.Strictness == JsonStrictness.Strict)
			throw new JsonException($"Expected numeric enum token for '{fieldName}' ({typeof(T).Name}), got {reader.TokenType}.");
		SkipValue(ref reader);
		return defaultValue;
	}

	public static T ReadEnum<T>(ref Utf8JsonReader reader, MetadataJsonSerializerOptions options, string fieldName, T defaultValue = default) where T : struct, Enum
	{
		if (reader.TokenType == JsonTokenType.String)
		{
			string? text = reader.GetString();
			if (Enum.TryParse(text, ignoreCase: true, out T parsed) && (text is not null && !int.TryParse(text, out _)))
				return parsed;
			if (options.Strictness == JsonStrictness.Strict)
				throw new JsonException($"Invalid enum value '{text}' for '{fieldName}' ({typeof(T).Name}).");
			return defaultValue;
		}
		if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt64(out long number))
		{
			T numeric = (T)Enum.ToObject(typeof(T), number);
			if (options.Strictness == JsonStrictness.Strict && !Enum.IsDefined(typeof(T), numeric))
				throw new JsonException($"Invalid numeric enum value '{number}' for '{fieldName}' ({typeof(T).Name}).");
			return options.Strictness == JsonStrictness.Fallback && !Enum.IsDefined(typeof(T), numeric) ? defaultValue : numeric;
		}
		if (options.Strictness == JsonStrictness.Strict)
			throw new JsonException($"Expected enum token for '{fieldName}', got {reader.TokenType}.");
		SkipComposite(ref reader);
		return defaultValue;
	}

	/// <summary>Apply strictness to an unknown property token already positioned on the property value.</summary>
	public static void HandleUnknownProperty(ref Utf8JsonReader reader, MetadataJsonSerializerOptions options, string fieldName, string owner, Action<string, JsonElement>? preserve = null)
	{
		switch (options.Strictness)
		{
			case JsonStrictness.Strict:
				throw UnexpectedProperty(fieldName, owner);
			case JsonStrictness.Corrective:
				if (preserve is not null)
				{
					JsonElement element = JsonElement.ParseValue(ref reader);
					preserve(fieldName, element);
				}
				else
				{
					reader.Skip();
				}
				break;
			case JsonStrictness.Fallback:
				reader.Skip();
				break;
		}
	}

	private static string ApplyLength(string value, MetadataJsonSerializerOptions options, string fieldName, int maxLength)
	{
		if (maxLength <= 0 || value.Length <= maxLength) return value;
		if (options.Strictness == JsonStrictness.Strict)
			throw new JsonException($"String '{fieldName}' length {value.Length} exceeds maximum {maxLength}.");
		return value[..maxLength];
	}

	private static int ApplyRange(int value, MetadataJsonSerializerOptions options, string fieldName, int min, int max, int fallback)
	{
		if (value >= min && value <= max) return value;
		if (options.Strictness == JsonStrictness.Strict)
			throw new JsonException($"Value {value} for '{fieldName}' is outside range [{min}, {max}].");
		return options.Strictness == JsonStrictness.Corrective ? Clamp(value, min, max) : fallback;
	}

	private static float ApplyRange(float value, MetadataJsonSerializerOptions options, string fieldName, float min, float max, float fallback)
	{
		if (value >= min && value <= max) return value;
		if (options.Strictness == JsonStrictness.Strict)
			throw new JsonException($"Value {value} for '{fieldName}' is outside range [{min}, {max}].");
		return options.Strictness == JsonStrictness.Corrective ? Clamp(value, min, max) : fallback;
	}

	private static int Clamp(int value, int min, int max) => value < min ? min : value > max ? max : value;
	private static double Clamp(double value, double min, double max) => value < min ? min : value > max ? max : value;
	private static float Clamp(float value, float min, float max) => value < min ? min : value > max ? max : value;

	private static void SkipComposite(ref Utf8JsonReader reader)
	{
		if (reader.TokenType is JsonTokenType.StartObject or JsonTokenType.StartArray)
			reader.Skip();
	}
}
