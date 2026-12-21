using System;
using System.IO;
using System.Linq;

namespace RhythmBase.Rizline;

public static partial class Constants
{
	public static partial float DefaultBpm => 100f;

	/// <summary>
	/// File extensions recognized as Rizline level archives.
	/// </summary>
	public static readonly string[] LevelZipExtensions = [".zip", ".rlz"];

	/// <summary>
	/// Determines whether the specified file path has a Rizline level archive extension.
	/// </summary>
	/// <param name="filename">The file path to check.</param>
	/// <returns><see langword="true"/> if the file has a recognized level archive extension; otherwise, <see langword="false"/>.</returns>
	public static bool IsLevelZip(string filename)
	{
		string extension = Path.GetExtension(filename).ToLowerInvariant();
		return LevelZipExtensions.Contains(extension);
	}
}
