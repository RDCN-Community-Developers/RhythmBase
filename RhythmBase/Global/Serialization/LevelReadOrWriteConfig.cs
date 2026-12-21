namespace RhythmBase.Global.Serialization;

/// <summary>
/// Controls how ZIP archives are processed during import.
/// </summary>
public enum ZipProcessingMode
{
	/// <summary>
	/// Process only entries at the archive root level.
	/// </summary>
	RootEntriesOnly,

	/// <summary>
	/// Extract and process all entries recursively.
	/// </summary>
	AllEntries,
}
/// <summary>
/// Event arguments for an inactive event encounter.
/// </summary>
public class InactiveEventArgs(IEvent Item) : EventArgs
{
	/// <summary>
	/// The inactive event that was encountered.
	/// </summary>
	public IEvent Item { get; } = Item;
}
/// <summary>
/// Event arguments for a file reference encounter.
/// </summary>
public class FileReferenceArgs(FileReference Reference) : EventArgs
{
	/// <summary>
	/// The file reference that was encountered.
	/// </summary>
	public FileReference Reference { get; } = Reference;
}
/// <summary>
/// Settings used when reading or writing level data.
/// </summary>
/// <remarks>
/// Controls asset preloading, handling of inactive or unreadable events, collection of file
/// references, and arbitrary custom data. JSON-specific options are provided by
/// <see cref="JsonLevelReadConfig"/> and <see cref="JsonLevelWriteConfig"/>.
/// </remarks>
public class LevelReadOrWriteConfig
{
	private readonly object _customDataSync = new();
	private readonly Dictionary<string, object?> _customData = [];
	/// <summary>
	/// Gets or sets a custom data value by key.
	/// </summary>
	/// <remarks>
	/// Returns <c>null</c> when the key does not exist. Set operations overwrite any existing value.
	/// Implementations may use this indexer to expose additional per-operation metadata.
	/// </remarks>
	/// <param name="key">Custom data key. Must not be <c>null</c>.</param>
	public object? this[string key]
	{
		get
		{
			lock (_customDataSync)
			{
				return _customData.TryGetValue(key, out object? value) ? value : null;
			}
		}
		set
		{
			lock (_customDataSync)
			{
				_customData[key] = value;
			}
		}
	}
	/// <summary>
	/// When <c>true</c>, referenced resources (images, audio, etc.) will be preloaded during read operations.
	/// </summary>
	/// <remarks>
	/// Enabling this may increase read time and memory usage but ensures assets are available immediately
	/// after import for consumers that require them.
	/// </remarks>
	public bool LoadAssets { get; set; }
	/// <summary>
	/// Specifies how inactive events should be treated during read/write operations.
	/// </summary>
	/// <remarks>
	/// Typical values include retaining inactive events, discarding them, or storing them for later inspection.
	/// Default behavior is to retain them unless otherwise configured.
	/// </remarks>
	public InactiveEventsHandling InactiveEventsHandling { get; set; }
	/// <summary>
	/// Defines how unreadable events (malformed or unknown data) are handled.
	/// </summary>
	/// <remarks>
	/// Common behaviors are to throw an exception, ignore the event, or store the raw content for later analysis.
	/// Default is to throw an exception unless configured otherwise.
	/// </remarks>
	public UnreadableEventHandling UnreadableEventsHandling { get; set; }
	/// <summary>
	/// Apply handling logic for a single inactive event according to <see cref="InactiveEventsHandling"/>.
	/// </summary>
	/// <param name="level">The level containing the inactive event.</param>
	/// <param name="item">The inactive event to process.</param>
	/// <returns><c>true</c> if the event was handled (stored, removed, or otherwise processed); otherwise <c>false</c>.</returns>
	public void OnInactiveEventEncountered(ILevel level, IEvent item)
			=> InactiveEventEncountered?.Invoke(level, new InactiveEventArgs(item));
	/// <summary>
	/// Raises the <see cref="FileReferenceEncountered"/> event when a file reference is encountered during read/write.
	/// </summary>
	/// <param name="level">The level containing the file reference.</param>
	/// <param name="reference">The file reference that was encountered.</param>
	public void OnFileReferenceEncountered(ILevel level, FileReference reference)
			=> FileReferenceEncountered?.Invoke(level, new FileReferenceArgs(reference));
	/// <summary>
	/// Occurs when an inactive event is encountered during read/write operations.
	/// </summary>
	public event EventHandler<InactiveEventArgs>? InactiveEventEncountered;
	/// <summary>
	/// Occurs when a file reference is encountered during read/write operations.
	/// </summary>
	public event EventHandler<FileReferenceArgs>? FileReferenceEncountered;
}
/// <summary>
/// Level export settings.
/// </summary>
public class LevelWriteConfig : LevelReadOrWriteConfig
{
	/// <summary>
	/// Gets or sets the directory used to locate referenced asset files when writing a ZIP archive.
	/// Takes precedence over the level's own <c>ResolvedDirectory</c> when specified.
	/// </summary>
	public string ResolvedDirectory { get; set; } = "";
	/// <summary>
	/// When <c>true</c>, the referenced assets of charts referenced via <c>GoToLevel</c> are also
	/// included when the level is packed to a ZIP archive. The referenced charts themselves are always
	/// serialized. When <c>false</c>, only the main chart's assets are packed.
	/// </summary>
	public bool PackReferencedCharts { get; set; }
}
/// <summary>
/// Level import settings.
/// </summary>
public class LevelReadConfig : LevelReadOrWriteConfig
{
	/// <summary>
	/// Gets or sets the method used to process zip files.
	/// </summary>
	public ZipProcessingMode ZipProcessingMode { get; set; }
	/// <summary>
	/// When <c>true</c>, charts referenced via <c>GoToLevel</c> are loaded recursively into the
	/// level's chart collection, resolving each referenced chart only once to avoid cycles and duplication.
	/// </summary>
	public bool LoadReferencedCharts { get; set; }
}