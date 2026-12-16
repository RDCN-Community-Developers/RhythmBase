using System.Collections.ObjectModel;
using System.Text.Encodings.Web;
using System.Text.Json;
using RhythmBase.Global.Serialization;
namespace RhythmBase.RhythmDoctor.Utils;

/// <summary>
/// Static class providing utility methods.
/// </summary>
public static class Utils
{

	/// <summary>
	/// Gets the <see cref="JsonSerializerOptions"/> configured for serializing or deserializing a level, and sets the file path for the converter.
	/// </summary>
	/// <param name="dirPath">
	/// The file path to associate with the level converter.
	/// </param>
	/// <param name="settings">
	/// The <see cref="LevelReadConfig"/> to use for serialization options. If <c>null</c>, a new instance is used.
	/// </param>
	/// <returns>
	/// A <see cref="JsonSerializerOptions"/> instance configured with converters, indentation settings, and file path.
	/// </returns>
	internal static JsonSerializerOptions GetJsonSerializerOptions(string? dirPath = null, LevelReadConfig? settings = null)
	{
		settings ??= new LevelReadConfig();
		JsonSerializerOptions options = new();
		//LevelConverter levelConverter = new()
		//{
		//	ReadSettings = settings,
		//	DirectoryName = dirPath,
		//};
		//options.Converters.Add(levelConverter);
		return options;
	}
	/// <summary>
	/// Gets the <see cref="JsonSerializerOptions"/> configured for serializing or deserializing a level, and sets the file path for the converter.
	/// </summary>
	/// <param name="dirPath">
	/// The file path to associate with the level converter.
	/// </param>
	/// <param name="settings">
	/// The <see cref="LevelWriteConfig"/> to use for serialization options. If <c>null</c>, a new instance is used.
	/// </param>
	/// <returns>
	/// A <see cref="JsonSerializerOptions"/> instance configured with converters, indentation settings, and file path.
	/// </returns>
	internal static JsonSerializerOptions GetJsonSerializerOptions(string? dirPath = null, LevelWriteConfig? settings = null)
	{
		settings ??= new LevelWriteConfig();
		JsonSerializerOptions options = new();
		JsonLevelWriteConfig? jsonSettings = settings as JsonLevelWriteConfig;
		options.WriteIndented = jsonSettings?.WriteIndented ?? false;
		if (jsonSettings?.EnableUnsafeRelaxedJsonEscaping == true)
			options.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
		//LevelConverter levelConverter = new()
		//{
		//	WriteSettings = settings,
		//	DirectoryName = dirPath,
		//};
		//options.Converters.Add(levelConverter);
		return options;
	}
	/// <summary>
	/// The default beats per minute.
	/// </summary>
	public const float DefaultBPM = 100f;
	/// <summary>
	/// The default crotchets per bar.
	/// </summary>
	public const int DefaultCPB = 8;
	/// <summary>
	/// Gets a read-only collection of default expressions.
	/// </summary>
	public static ReadOnlyCollection<string> DefaultExpressions { get; } = new([
			"neutral",
			"happy",
			"barely",
			"missed",
			"prehit",
			"beep",
		]);
}
