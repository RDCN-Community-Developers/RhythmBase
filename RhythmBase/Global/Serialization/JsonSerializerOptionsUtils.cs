using System.Text.Encodings.Web;

namespace RhythmBase.Global.Serialization;

/// <summary>
/// Provides factory methods for creating <see cref="MetadataJsonSerializerOptions"/> configured for
/// reading or writing level files.
/// </summary>
public static class JsonSerializerOptionsUtils
{
    /// <summary>
    /// Creates <see cref="MetadataJsonSerializerOptions"/> configured for deserializing a level file.
    /// </summary>
    /// <param name="settings">The level read settings.</param>
    /// <returns>A new <see cref="MetadataJsonSerializerOptions"/> instance.</returns>
    public static MetadataJsonSerializerOptions GetJsonSerializerOptionsForRead(LevelReadConfig settings)
    {
        JsonLevelReadConfig? jsonSettings = settings as JsonLevelReadConfig;
        MetadataJsonSerializerOptions options = new()
        {
            JsonSerializerOptions = new(),
            Strictness = jsonSettings?.Strictness ?? JsonStrictness.Strict,
            UpgradeToLatest = jsonSettings?.UpgradeToLatest ?? true,
        };
        if (jsonSettings is not null)
            options.CopyUserHandlersFrom(jsonSettings);
        options.ReadSettings = settings;
        return options;
    }
    /// <summary>
    /// Creates <see cref="MetadataJsonSerializerOptions"/> configured for serializing a level file.
    /// </summary>
    /// <param name="settings">The level write settings.</param>
    /// <returns>A new <see cref="MetadataJsonSerializerOptions"/> instance.</returns>
    public static MetadataJsonSerializerOptions GetJsonSerializerOptionsForWrite(LevelWriteConfig settings)
    {
        JsonLevelWriteConfig? jsonSettings = settings as JsonLevelWriteConfig;
        MetadataJsonSerializerOptions options = new() { JsonSerializerOptions = new(), WriteAligned = jsonSettings?.WriteAligned ?? false };
        options.JsonSerializerOptions.WriteIndented = jsonSettings?.WriteIndented ?? false;
        if (jsonSettings?.EnableUnsafeRelaxedJsonEscaping == true)
            options.JsonSerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
        options.WriteSettings = settings;
        return options;
    }
}
