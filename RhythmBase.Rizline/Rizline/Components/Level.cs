using RhythmBase.Rizline.Events;

namespace RhythmBase.Rizline.Components;

/// <summary>
/// Guide line that contains line points, notes and optional color overlays for the line
/// and its judge rings.
/// </summary>
public class Line
{
	/// <summary>
	/// Ordered list of guide line points defining the shape and color stops. 
	/// </summary>
	public List<LinePoint> LinePoints { get; } = [];

	/// <summary>
	/// Notes placed on this guide line, ordered by time. 
	/// </summary>
	public List<BaseNote> Notes { get; } = [];

	/// <summary>
	/// Judge ring color transitions for this line. 
	/// </summary>
	public List<JudgeRingColor> JudgeRingColor { get; } = [];

	/// <summary>
	/// Overall line color overlays that are mixed with node colors. 
	/// </summary>
	public List<LineColor> LineColor { get; } = [];
}

/// <summary>
/// Stores canvas-specific movement and flow-speed key points.
/// </summary>
public class CanvasMove
{
	/// <summary>
	/// Index of the canvas/track this entry applies to. 
	/// </summary>
	public int Index { get; set; }

	/// <summary>
	/// Horizontal position key points for canvas movement. 
	/// </summary>
	public List<CanvasPosition> XPosition { get; } = [];

	/// <summary>
	/// Canvas speed (flow) key points. 
	/// </summary>
	public List<CanvasSpeed> Speed { get; } = [];
}

/// <summary>
/// Camera movement and zoom key points used by the level. 
/// </summary>
public class CameraMove
{
	/// <summary>
	/// Scale (zoom) key points for the camera. 
	/// </summary>
	public List<CameraScale> Scales { get; } = [];

	/// <summary>
	/// Horizontal position key points for camera panning. 
	/// </summary>
	public List<CameraPosition> XPosition { get; } = [];
}
/// <summary>
/// Represents a single chart (difficulty) within a Rizline level, containing timing,
/// guide lines, notes, and camera/canvas movement data.
/// </summary>
public partial class Chart : IChart<Chart, TickTime>
{
	/// <summary>
	/// Gets or sets the name of the chart (e.g. the file name within a level).
	/// </summary>
	public string Name { get; set; } = string.Empty;
	/// <inheritdoc/>
	public string? ResolvedPath { get; internal set; }
	/// <summary>
	/// Level file version identifier.
	/// </summary>
	public int FileVersion { get; set; }
	/// <summary>
	/// The name of the song.
	/// </summary>
	public string SongsName { get; set; } = string.Empty;
	/// <summary>
	/// Chart delay relative to the song, represented as a <see cref="TimeSpan"/>.
	/// </summary>
	public TimeSpan Delay { get; set; }
	/// <summary>
	/// Offset applied to the level timing.
	/// </summary>
	public TimeSpan Offset { get; set; }
	/// <summary>
	/// The collection of themes used by this level.
	/// </summary>
	public ThemeCollection Themes { get; set; } = new();
	/// <summary>
	/// List of Riztime challenge time ranges.
	/// </summary>
	public List<ChallengeTime> ChallengeTimes { get; set; } = [];
	/// <summary>
	/// Base BPM of the song.
	/// </summary>
	public float Bpm { get; set; }
	/// <summary>
	/// Ordered BPM shift key points.
	/// </summary>
	public List<BpmShift> BpmShifts { get; set; } = [];
	/// <summary>
	/// All guide lines contained in the level.
	/// </summary>
	public List<Line> Lines { get; set; } = [];
	/// <summary>
	/// Canvas movement entries for each canvas/track.
	/// </summary>
	public List<CanvasMove> CanvasMoves { get; set; } = [];
	/// <summary>
	/// Camera movement and zoom key points for this chart.
	/// </summary>
	public CameraMove CameraMove { get; set; } = new();
	/// <summary>
	/// The calculator used for timing and tick calculations in this chart.
	/// </summary>
	public BeatCalculator Calculator => new(this);
}

/// <summary>
/// Built-in difficulty presets for Rizline levels.
/// </summary>
public enum Difficulty
{
	/// <summary>
	/// Easy difficulty.
	/// </summary>
	Easy,
	/// <summary>
	/// Hard difficulty.
	/// </summary>
	Hard,
	/// <summary>
	/// Insane difficulty.
	/// </summary>
	Insane,
	/// <summary>
	/// Another difficulty.
	/// </summary>
	Another,
}

/// <summary>
/// Core Rizline level representation with metadata, timing and content lists.
/// </summary>
public partial class Level :
		ILevel<Level, Chart>,
		IArchiveLevel<Level, Chart>
{
	/// <summary>
	/// Charts of the level keyed by chart name, as required by <see cref="ILevel{TSelf, TChart}"/>.
	/// </summary>
	ChartDictionary<Chart> ILevel<Level, Chart>.Charts => ChartsDictionary;
	/// <summary>
	/// Gets the charts of the level keyed by chart name.
	/// </summary>
	public ChartDictionary<Chart> ChartsDictionary
	{
		get
		{
			ChartDictionary<Chart> dictionary = [];
			foreach (Chart chart in Charts)
				dictionary.Add(chart.Name, chart);
			return dictionary;
		}
	}
	/// <summary>
	/// Title of the song.
	/// </summary>
	public string Title { get; set; } = string.Empty;
	/// <summary>
	/// Composer of the song.
	/// </summary>
	public string Composer { get; set; } = string.Empty;
	/// <summary>
	/// Difficulty index of the level.
	/// </summary>
	public int Difficulty { get; set; }
	/// <summary>
	/// Level number or rating.
	/// </summary>
	public int Lv { get; set; }
	/// <summary>
	/// Maximum number of hit objects in the level.
	/// </summary>
	public int MaxHit { get; set; }
	/// <summary>
	/// Maximum achievable score for the level.
	/// </summary>
	public int MaxScore { get; set; }
	/// <summary>
	/// Preview time used when selecting the level.
	/// </summary>
	public TimeSpan PreviewTime { get; set; }
	/// <summary>
	/// List of charts (difficulties) contained in this level.
	/// </summary>
	public List<Chart> Charts { get; } = [];
	private string? extractedDirectory;
	/// <inheritdoc/>
	public string? Filepath { get; internal set; }

	/// <inheritdoc/>
	public string? ResolvedPath { get; internal set; }

	/// <inheritdoc/>
	public string? ResolvedDirectory =>
		!string.IsNullOrEmpty(ResolvedPath) ? Path.GetDirectoryName(ResolvedPath) : null;

	/// <summary>
	/// Default instance used as a fallback. 
	/// </summary>
	public static Level Default => new();

	/// <summary>
	/// Dispose resources held by the level. 
	/// </summary>
	public void Dispose()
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
		GC.SuppressFinalize(this);
	}

}