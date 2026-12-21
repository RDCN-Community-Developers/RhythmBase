namespace RhythmBase.Global.Serialization;

/// <summary>
/// Per-operation read state passed through serialization helpers instead of storing it on shared converters.
/// </summary>
/// <param name="Settings">The read settings for the current operation.</param>
/// <param name="DirectoryName">The asset directory for the current operation, if any.</param>
public readonly record struct LevelReadContext(
	LevelReadConfig Settings,
	string? DirectoryName);

/// <summary>
/// Per-operation write state passed through serialization helpers instead of storing it on shared converters.
/// </summary>
/// <param name="Settings">The write settings for the current operation.</param>
/// <param name="DirectoryName">The asset directory for the current operation, if any.</param>
public readonly record struct LevelWriteContext(
	LevelWriteConfig Settings,
	string? DirectoryName);
