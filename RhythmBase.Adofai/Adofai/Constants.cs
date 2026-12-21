using System;
using System.IO;
using System.Linq;

namespace RhythmBase.Adofai;

/// <summary>
/// Provides constants and utility methods for A Dance of Fire and Ice level files.
/// </summary>
public static partial class Constants
{
	public static partial float DefaultBpm => 100f;
	/// <summary>
	/// The minimum Adofai format version RhythmBase accepts after upgrading. Aligned with the game's
	/// current format (<c>ADOFAI.EditorConstants.adofaiFileVersion</c>).
	/// </summary>
	public const int MinimumSupportedVersion = 19;

	/// <summary>
	/// The default Adofai format version assumed when creating or exporting content.
	/// Aligned with the game's <c>ADOFAI.EditorConstants.adofaiFileVersion</c>.
	/// </summary>
	public const int DefaultVersion = 19;

	/// <summary>
	/// File extensions recognized as A Dance of Fire and Ice level files.
	/// </summary>
	public static readonly string[] LevelFileExtensions = [".adofai"];

	/// <summary>
	/// File extensions recognized as A Dance of Fire and Ice level archives.
	/// </summary>
	public static readonly string[] LevelZipExtensions = [".zip", ".adozip"];

	/// <summary>
	/// Determines whether the specified file path has an Adofai level file extension.
	/// </summary>
	/// <param name="filename">The file path to check.</param>
	/// <returns><see langword="true"/> if the file has a recognized level file extension; otherwise, <see langword="false"/>.</returns>
	public static bool IsLevelFile(string filename)
	{
		string extension = Path.GetExtension(filename).ToLowerInvariant();
		return LevelFileExtensions.Contains(extension);
	}

	/// <summary>
	/// Determines whether the specified file path has an Adofai level archive extension.
	/// </summary>
	/// <param name="filename">The file path to check.</param>
	/// <returns><see langword="true"/> if the file has a recognized level archive extension; otherwise, <see langword="false"/>.</returns>
	public static bool IsLevelZip(string filename)
	{
		string extension = Path.GetExtension(filename).ToLowerInvariant();
		return LevelZipExtensions.Contains(extension);
	}
}
