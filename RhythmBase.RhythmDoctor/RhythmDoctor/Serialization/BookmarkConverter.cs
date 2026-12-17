using RhythmBase.RhythmDoctor.Components;
using System.Text.Json;
using RhythmBase.Global.Serialization;

namespace RhythmBase.RhythmDoctor.Serialization;

[JsonConverterFor(typeof(Bookmark))]
internal class BookmarkConverter() : MetadataJsonConverter<Bookmark>
{
	public override void Write(Utf8JsonWriter writer, Bookmark value, MetadataJsonSerializerOptions serializer)
	{
		(int bar, float beat) = value.Tick;
		writer.WriteStartObject();
		writer.WriteNumber("bar", bar);
		writer.WriteNumber("beat", beat);
		writer.WriteNumber("color", (int)value.Color);
		writer.WriteEndObject();
	}
	public override Bookmark Read(ref Utf8JsonReader reader, Type objectType, MetadataJsonSerializerOptions serializer)
	{
		int bar = 1;
		float beat = 1;
		Bookmark.BookmarkColors color = Bookmark.BookmarkColors.Blue;
		while (reader.Read())
		{
			if (reader.TokenType == JsonTokenType.EndObject)
				break;
			if (reader.TokenType == JsonTokenType.PropertyName)
			{
				if (reader.ValueTextEquals("bar"u8))
				{
					reader.Read();
					bar = JsonStrictnessPolicy.ReadInt32(ref reader, serializer, "bar", bar);
				}
				else if (reader.ValueTextEquals("beat"u8))
				{
					reader.Read();
					beat = JsonStrictnessPolicy.ReadSingle(ref reader, serializer, "beat", beat);
				}
				else if (reader.ValueTextEquals("color"u8))
				{
					reader.Read();
					color = (Bookmark.BookmarkColors)JsonStrictnessPolicy.ReadInt32(ref reader, serializer, "color", (int)color);
				}
				else
				{
					string field = reader.GetString() ?? "";
					reader.Read();
					JsonStrictnessPolicy.HandleUnknownProperty(ref reader, serializer, field, "Bookmark object");
				}
			}
		}
		return new Bookmark
		{
			Tick = new(bar, beat),
			Color = color,
		};
	}
}
