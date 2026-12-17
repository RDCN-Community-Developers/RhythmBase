using RhythmBase.Global.Serialization;
using RhythmBase.RhythmDoctor.Components;
using System.Text.Json;

namespace RhythmBase.RhythmDoctor.Serialization;

[JsonConverterFor(typeof(Row))]
internal class RowConverter : MetadataJsonConverter<Row>
{
	public override Row? Read(ref Utf8JsonReader reader, Type typeToConvert, MetadataJsonSerializerOptions options)
	{
		Row value = [];
		while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
		{
			JsonException.ThrowIfNotMatch(ref reader, JsonTokenType.PropertyName);
			var checkpoint = reader;
			if (reader.ValueTextEquals("character"u8) && reader.Read())
			{
				string character = JsonStrictnessPolicy.ReadString(ref reader, options, "character", "");
				if (character.StartsWith("custom:"))
					value.Character = character[7..];
				else if (EnumConverter.TryParse(character, out GameCharacter rdc))
					value.Character = rdc;
			}
			else if (reader.ValueTextEquals("cpuMarker"u8) && reader.Read())
				value.CpuMarker = JsonStrictnessPolicy.ReadEnum(ref reader, options, "cpuMarker", value.CpuMarker);
			else if (reader.ValueTextEquals("rowType"u8) && reader.Read())
				value.RowType = JsonStrictnessPolicy.ReadEnum(ref reader, options, "rowType", value.RowType);
			else if (reader.ValueTextEquals("rooms"u8) && reader.Read())
				value.Room = TypeConverterRegistry.Read<SingleRoom>(ref reader, options);
			else if (reader.ValueTextEquals("hideAtStart"u8) && reader.Read())
				value.HideAtStart = JsonStrictnessPolicy.ReadBoolean(ref reader, options, "hideAtStart");
			else if (reader.ValueTextEquals("player"u8) && reader.Read())
				value.Player = JsonStrictnessPolicy.ReadEnum(ref reader, options, "player", value.Player);
			else if (reader.ValueTextEquals("muteBeats"u8) && reader.Read())
				value.MuteBeats = JsonStrictnessPolicy.ReadBoolean(ref reader, options, "muteBeats");
			else if (reader.ValueTextEquals("rowToMimic"u8) && reader.Read())
				value.RowToMimic = (sbyte)JsonStrictnessPolicy.ReadInt32(ref reader, options, "rowToMimic", value.RowToMimic, sbyte.MinValue, sbyte.MaxValue);
			else if (reader.ValueTextEquals("pulseSound"u8) && reader.Read())
				value.Sound.Filename = JsonStrictnessPolicy.ReadString(ref reader, options, "pulseSound", "");
			else if (reader.ValueTextEquals("pulseSoundVolume"u8) && reader.Read())
				value.Sound.Volume = JsonStrictnessPolicy.ReadInt32(ref reader, options, "pulseSoundVolume", value.Sound.Volume, 0, 300);
			else if (reader.ValueTextEquals("pulseSoundPitch"u8) && reader.Read())
				value.Sound.Pitch = JsonStrictnessPolicy.ReadInt32(ref reader, options, "pulseSoundPitch", value.Sound.Pitch, 0, 300);
			else if (reader.ValueTextEquals("pulseSoundPan"u8) && reader.Read())
				value.Sound.Pan = JsonStrictnessPolicy.ReadInt32(ref reader, options, "pulseSoundPan", value.Sound.Pan, -100, 100);
			else if (reader.ValueTextEquals("pulseSoundOffset"u8) && reader.Read())
				value.Sound.Offset = TimeSpan.FromMilliseconds(JsonStrictnessPolicy.ReadDouble(ref reader, options, "pulseSoundOffset", value.Sound.Offset.TotalMilliseconds));
			else if (reader.ValueTextEquals("length"u8) && reader.Read())
				value.Length = JsonStrictnessPolicy.ReadInt32(ref reader, options, "length", value.Length, 1, 7);
			else if (reader.ValueTextEquals("row"u8) && reader.Read())
				reader.Skip();
			else
			{
				string fieldName = reader.GetString() ?? "";
				reader.Read();
				JsonStrictnessPolicy.HandleUnknownProperty(ref reader, options, fieldName, "Row object", (key, element) => value[key] = element);
#if DEBUG
				if (options.Strictness == JsonStrictness.Corrective)
					Console.WriteLine($"{options.Version}\t| Row\t| {fieldName} => ({value[fieldName].ValueKind}){value[fieldName]}");
#endif
			}
		}
		return value;
	}
	public override void Write(Utf8JsonWriter writer, Row value, MetadataJsonSerializerOptions options)
	{
		writer.WriteStartObject();

		writer.WritePropertyName("character"u8);
		if (value.Character.IsCustom)
			writer.WriteStringValue($"custom:{value.Character}");
		else
			writer.WriteStringValue(value.Character.EnumName.ToEnumString());
		if (value.Player == PlayerType.Cpu)
			writer.WriteString("cpuMarker"u8, value.CpuMarker.ToEnumString());
		writer.WriteString("rowType"u8, value.RowType.ToEnumString());
		writer.WriteNumber("row"u8, value.Index);

		TypeConverterRegistry.Write(writer, "rooms"u8, value.Room, options);
		if (value.HideAtStart)
			writer.WriteBoolean("hideAtStart"u8, value.HideAtStart);
		writer.WriteString("player"u8, value.Player.ToEnumString());
		if (value.MuteBeats)
			writer.WriteBoolean("muteBeats"u8, value.MuteBeats);
		if (value.RowToMimic >= 0)
			writer.WriteNumber("rowToMimic"u8, value.RowToMimic);
		writer.WriteString("pulseSound"u8, value.Sound.Filename);
		if (value.Sound.Volume != 100)
			writer.WriteNumber("pulseSoundVolume"u8, value.Sound.Volume);
		if (value.Sound.Pitch != 100)
			writer.WriteNumber("pulseSoundPitch"u8, value.Sound.Pitch);
		if (value.Sound.Pan != 0)
			writer.WriteNumber("pulseSoundPan"u8, value.Sound.Pan);
		if (value.Sound.Offset != TimeSpan.Zero)
			writer.WriteNumber("pulseSoundOffset"u8, (int)value.Sound.Offset.TotalMilliseconds);
		foreach (var kvp in value.ExtraData)
		{
			writer.WritePropertyName(kvp.Key);
			kvp.Value.WriteTo(writer);
		}
		writer.WriteEndObject();
	}
}
