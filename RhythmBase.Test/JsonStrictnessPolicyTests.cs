using System.Text;
using System.Text.Json;
using RhythmBase.Global.Serialization;

namespace RhythmBase.Test;

[TestClass]
public sealed class JsonStrictnessPolicyTests
{
	private static MetadataJsonSerializerOptions Options(JsonStrictness strictness) => new()
	{
		JsonSerializerOptions = new(),
		Strictness = strictness,
	};

	private static int ReadInt(string json, JsonStrictness strictness)
	{
		Utf8JsonReader reader = new(Encoding.UTF8.GetBytes(json));
		reader.Read();
		return JsonStrictnessPolicy.ReadInt32(ref reader, Options(strictness), "value", 7, 0, 100);
	}

	[TestMethod]
	public void ReadInt32_Strict_ThrowsOnWrongTypeAndRange()
	{
		Assert.Throws<JsonException>(() => ReadInt("\"50\"", JsonStrictness.Strict));
		Assert.Throws<JsonException>(() => ReadInt("150", JsonStrictness.Strict));
		Assert.AreEqual(50, ReadInt("50", JsonStrictness.Strict));
	}

	[TestMethod]
	public void ReadInt32_Corrective_ParsesAndClamps()
	{
		Assert.AreEqual(50, ReadInt("\"50\"", JsonStrictness.Corrective));
		Assert.AreEqual(100, ReadInt("150", JsonStrictness.Corrective));
		Assert.AreEqual(0, ReadInt("-5", JsonStrictness.Corrective));
	}

	[TestMethod]
	public void ReadInt32_Fallback_UsesDefault()
	{
		Assert.AreEqual(7, ReadInt("\"abc\"", JsonStrictness.Fallback));
		Assert.AreEqual(7, ReadInt("150", JsonStrictness.Fallback));
	}

	private static string ReadStringValue(string json, JsonStrictness strictness)
	{
		Utf8JsonReader reader = new(Encoding.UTF8.GetBytes(json));
		reader.Read();
		return JsonStrictnessPolicy.ReadString(ref reader, Options(strictness), "s", "", 3);
	}

	private static JsonStrictness ReadEnumValue(string json, JsonStrictness strictness)
	{
		Utf8JsonReader reader = new(Encoding.UTF8.GetBytes(json));
		reader.Read();
		return JsonStrictnessPolicy.ReadEnum(ref reader, Options(strictness), "e", JsonStrictness.Corrective);
	}

	[TestMethod]
	public void ReadString_StrictAndNonStrict()
	{
		Assert.Throws<JsonException>(() => ReadStringValue("\"abcdef\"", JsonStrictness.Strict));
		Assert.AreEqual("abc", ReadStringValue("\"abcdef\"", JsonStrictness.Corrective));
		Assert.AreEqual("abc", ReadStringValue("\"abcdef\"", JsonStrictness.Fallback));
		Assert.AreEqual("123", ReadStringValue("123", JsonStrictness.Corrective));
		Assert.AreEqual("", ReadStringValue("123", JsonStrictness.Fallback));
	}

	[TestMethod]
	public void ReadEnum_StrictAndNonStrict()
	{
		Assert.Throws<JsonException>(() => ReadEnumValue("\"NotAValue\"", JsonStrictness.Strict));
		Assert.AreEqual(JsonStrictness.Corrective, ReadEnumValue("\"NotAValue\"", JsonStrictness.Corrective));
		Assert.AreEqual(JsonStrictness.Corrective, ReadEnumValue("\"NotAValue\"", JsonStrictness.Fallback));
	}

	private static JsonStrictness ReadNumericEnumValue(string json, JsonStrictness strictness)
	{
		Utf8JsonReader reader = new(Encoding.UTF8.GetBytes(json));
		reader.Read();
		return JsonStrictnessPolicy.ReadNumericEnum(ref reader, Options(strictness), "e", JsonStrictness.Corrective);
	}

	[TestMethod]
	public void ReadNumericEnum_AppliesStrictness()
	{
		Assert.AreEqual(JsonStrictness.Strict, ReadNumericEnumValue("0", JsonStrictness.Strict));
		Assert.Throws<JsonException>(() => ReadNumericEnumValue("\"Strict\"", JsonStrictness.Strict));
		Assert.AreEqual(JsonStrictness.Corrective, ReadNumericEnumValue("\"Strict\"", JsonStrictness.Corrective));
		Assert.AreEqual(JsonStrictness.Corrective, ReadNumericEnumValue("99", JsonStrictness.Fallback));
	}

	[TestMethod]
	public void SkipValue_HandlesCompositeAndPrimitiveTokens()
	{
		byte[] input = Encoding.UTF8.GetBytes("[{\"a\":[1,2]},3]");
		Utf8JsonReader reader = new(input);
		reader.Read(); // StartArray
		reader.Read(); // StartObject
		JsonStrictnessPolicy.SkipValue(ref reader);
		Assert.AreEqual(JsonTokenType.EndObject, reader.TokenType);
		reader.Read(); // Number 3
		Assert.AreEqual(JsonTokenType.Number, reader.TokenType);
		JsonStrictnessPolicy.SkipValue(ref reader);
		Assert.AreEqual(JsonTokenType.Number, reader.TokenType);
	}

	[TestMethod]
	public void HandleUnknownProperty_AppliesMode()
	{
		byte[] input = Encoding.UTF8.GetBytes("{\"x\":1}");
		Utf8JsonReader reader = new(input);
		reader.Read();
		reader.Read();
		bool strictThrew = false;
		try
		{
			JsonStrictnessPolicy.HandleUnknownProperty(ref reader, Options(JsonStrictness.Strict), "x", "Test");
		}
		catch (JsonException)
		{
			strictThrew = true;
		}
		Assert.IsTrue(strictThrew);
		reader = new(input);
		reader.Read();
		reader.Read();
		KeyValuePair<string, JsonElement>? preserved = null;
		JsonStrictnessPolicy.HandleUnknownProperty(ref reader, Options(JsonStrictness.Corrective), "x", "Test", (k, v) => preserved = new(k, v));
		Assert.IsNotNull(preserved);
		Assert.AreEqual("x", preserved.Value.Key);
		reader = new(input);
		reader.Read();
		reader.Read();
		JsonStrictnessPolicy.HandleUnknownProperty(ref reader, Options(JsonStrictness.Fallback), "x", "Test");
	}
}
