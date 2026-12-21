using RhythmBase.Global.Components;

namespace RhythmBase.BeatBlock.Components;

/// <summary>
/// BeatBlock level.
/// </summary>
public partial class Level :
		//OrderedEventCollection<IBaseEvent, EventType, BBBeat>,
		ILevel<Level, Chart>,
		IArchiveLevel<Level, Chart>,
		IDisposable
{
	private string? extractedDirectory;
	///<inheritdoc/>
	public static Level Default => new();
	/// <summary>
	/// Gets or sets the properties of the level.
	/// </summary>
	public Properties Properties { get; set; } = new Properties();
	/// <summary>
	/// Gets or sets the default variant of the level.
	/// </summary>
	public string? DefaultVariant { get; set; }
	/// <summary>
	/// Gets or sets the metadata of the level.
	/// </summary>
	public Metadata Metadata { get; set; } = new Metadata();
	/// <summary>
	/// Gets the dictionary of tag event collections for the level.
	/// </summary>
	public Dictionary<string, TagEventCollection> TagEvents { get; } = [];
	/// <summary>
	/// Gets the collection of variants for the level.
	/// </summary>
	public ChartCollection Variants { get; }
	/// <summary>
	/// Gets the charts contained in this level, keyed by chart name.
	/// </summary>
	public ChartDictionary<Chart> Charts
	{
		get
		{
			ChartDictionary<Chart> dictionary = [];
			foreach (Chart variant in Variants)
				dictionary.Add(variant.Name, variant);
			return dictionary;
		}
	}
	/// <inheritdoc/>
	public string? ResolvedPath { get; internal set; }
	/// <inheritdoc/>
	public string? Filepath { get; internal set; }
	/// <inheritdoc/>
	public string? ResolvedDirectory =>
		!string.IsNullOrEmpty(ResolvedPath) ? Path.GetDirectoryName(ResolvedPath) : null;
	/// <summary>
	/// Initializes a new instance of the <see cref="Level"/> class.
	/// </summary>
	public Level()
	{
		Variants = new ChartCollection(this);
	}
	/// <summary>
	/// Releases the unmanaged resources used by the <see cref="Level"/> and optionally releases the managed resources.
	/// </summary>
	/// <param name="disposing"><see langword="true"/> to release both managed and unmanaged resources; <see langword="false"/> to release only unmanaged resources.</param>
	protected internal void Dispose(bool disposing)
	{
		if (disposing)
		{
			string? directory = extractedDirectory;
			if (directory is not null)
			{
				try
				{
					if (Directory.Exists(directory))
						Directory.Delete(directory, true);
				}
				catch (IOException)
				{
					// Cleanup is best-effort; do not throw from Dispose.
				}
				catch (UnauthorizedAccessException)
				{
					// Cleanup is best-effort; do not throw from Dispose.
				}
				RhythmBase.Global.Config.ReleaseTempDirectory(directory);
				extractedDirectory = null;
			}
		}
	}

	/// <summary>
	/// Releases all resources used by the <see cref="Level"/>.
	/// </summary>
	public void Dispose()
	{
		Dispose(disposing: true);
		GC.SuppressFinalize(this);
	}
}
