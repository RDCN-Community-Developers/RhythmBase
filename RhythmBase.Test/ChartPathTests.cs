using RhythmBase.Global.Serialization;
using RhythmBase.RhythmDoctor.Components;

namespace RhythmBase.Test;

[TestClass]
[DoNotParallelize]
public sealed class ChartPathTests
{
	private static JsonLevelReadConfig CreateSettings() => new()
	{
		LoadAssets = false,
		Strictness = JsonStrictness.Fallback,
		UpgradeToLatest = true,
		UnreadableEventsHandling = UnreadableEventHandling.Store,
		InactiveEventsHandling = InactiveEventsHandling.Ignore,
	};

	[TestMethod]
	public void ChartResolvedPath_IsSetOnlyForFileLoads()
	{
		string levelPath = Path.Combine(AppContext.BaseDirectory, "your", "level.rdlevel");
		string fullPath = Path.GetFullPath(levelPath);

		Chart fromFile = Chart.FromFile(levelPath, CreateSettings());
		Assert.AreEqual(fullPath, fromFile.ResolvedPath);

		using FileStream stream = File.OpenRead(levelPath);
		Chart fromStream = Chart.FromStream(stream, CreateSettings());
		Assert.IsNull(fromStream.ResolvedPath);

		Chart fromJson = Chart.FromJsonString(File.ReadAllText(levelPath), CreateSettings());
		Assert.IsNull(fromJson.ResolvedPath);
	}

	[TestMethod]
	public void LevelPaths_DistinguishOriginalAndResolvedFiles()
	{
		string levelPath = Path.Combine(AppContext.BaseDirectory, "your", "level.rdlevel");
		string fullPath = Path.GetFullPath(levelPath);
		using (Level direct = Level.FromFile(levelPath, CreateSettings()))
		{
			Assert.AreEqual(fullPath, direct.Filepath);
			Assert.AreEqual(fullPath, direct.ResolvedPath);
			Assert.AreEqual(Path.GetDirectoryName(fullPath), direct.ResolvedDirectory);
			Assert.AreEqual(fullPath, direct.MainChart.ResolvedPath);
		}

		string zipPath = Path.Combine(AppContext.BaseDirectory, "your", "level.rdzip");
		string fullZipPath = Path.GetFullPath(zipPath);
		JsonLevelReadConfig settings = CreateSettings();
		settings.ZipProcessingMode = ZipProcessingMode.AllEntries;
		Level zipped = Level.FromZip(zipPath, settings);
		string? resolvedPath = zipped.ResolvedPath;
		string? resolvedDirectory = zipped.ResolvedDirectory;
		try
		{
			Assert.AreEqual(fullZipPath, zipped.Filepath);
			Assert.IsNotNull(resolvedPath);
			Assert.IsTrue(Path.IsPathFullyQualified(resolvedPath));
			Assert.IsTrue(File.Exists(resolvedPath));
			Assert.AreEqual(Path.GetDirectoryName(resolvedPath), resolvedDirectory);
			Assert.AreEqual(resolvedPath, zipped.MainChart.ResolvedPath);
		}
		finally
		{
			zipped.Dispose();
		}
		Assert.IsFalse(Directory.Exists(resolvedDirectory));
	}
}
