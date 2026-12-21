using RhythmBase.Global;
using RhythmBase.Global.Extensions;
using RhythmBase.Global.Serialization;
using RhythmBase.RhythmDoctor.Components;
using System.Collections.Concurrent;
using System.Text.Json;

namespace RhythmBase.Test;

[TestClass]
[DoNotParallelize]
public sealed class ConcurrentReadTests
{
	private static string SampleLevelPath => Path.Combine(AppContext.BaseDirectory, "your", "level.rdlevel");

	private static JsonLevelReadConfig CreateSettings(bool loadAssets, Action<FileReferenceArgs>? onFile = null)
	{
		JsonLevelReadConfig settings = new()
		{
			LoadAssets = loadAssets,
			Strictness = JsonStrictness.Fallback,
			UpgradeToLatest = true,
			UnreadableEventsHandling = UnreadableEventHandling.Store,
			InactiveEventsHandling = InactiveEventsHandling.Ignore,
		};
		if (onFile != null)
			settings.FileReferenceEncountered += (_, args) => onFile(args);
		return settings;
	}

	private static string CreateTempRoot()
	{
		string root = Path.Combine(Path.GetTempPath(), "RhythmBaseConcurrentTests_" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(root);
		return root;
	}

	private static string CopyLevelTo(string directory, bool createPreviewAsset)
	{
		Directory.CreateDirectory(directory);
		string destination = Path.Combine(directory, "level.rdlevel");
		File.Copy(SampleLevelPath, destination, overwrite: true);
		if (createPreviewAsset)
			File.WriteAllBytes(Path.Combine(directory, "RhythmToolkit.png"), Array.Empty<byte>());
		return destination;
	}

	[TestMethod]
	public void ChartStreamAndJsonReadsDoNotInheritPreviousFileDirectory()
	{
		string root = CreateTempRoot();
		try
		{
			string path = CopyLevelTo(Path.Combine(root, "A"), createPreviewAsset: true);
			int fileCallbacks = 0;
			JsonLevelReadConfig fileSettings = CreateSettings(true, _ => Interlocked.Increment(ref fileCallbacks));
			using (Level level = Level.FromFile(path, fileSettings))
			{
				Assert.IsTrue(fileCallbacks > 0);
			}

			List<FileReferenceArgs> streamCallbacks = [];
			JsonLevelReadConfig streamSettings = CreateSettings(true, args => streamCallbacks.Add(args));
			using (FileStream stream = File.OpenRead(path))
			{
				Chart chart = Chart.FromStream(stream, streamSettings);
				Assert.AreEqual(6, chart.Count);
			}
			Assert.AreEqual(0, streamCallbacks.Count, "Stream reads must not reuse the previous file directory.");

			List<FileReferenceArgs> jsonCallbacks = [];
			JsonLevelReadConfig jsonSettings = CreateSettings(true, args => jsonCallbacks.Add(args));
			Chart jsonChart = Chart.FromJsonString(File.ReadAllText(path), jsonSettings);
			Assert.AreEqual(6, jsonChart.Count);
			Assert.AreEqual(0, jsonCallbacks.Count, "JSON string reads must not reuse the previous file directory.");
		}
		finally
		{
			if (Directory.Exists(root))
				Directory.Delete(root, true);
		}
	}

	[TestMethod]
	public void ConcurrentFileReadsKeepSettingsAndDirectoriesIsolated()
	{
		string root = CreateTempRoot();
		try
		{
			const int iterations = 32;
			string[] paths = new string[iterations];
			for (int i = 0; i < iterations; i++)
				paths[i] = CopyLevelTo(Path.Combine(root, "L" + i), createPreviewAsset: i % 2 == 0);

			int expectedCallbacksPerRead;
			{
				int baselineCallbacks = 0;
				JsonLevelReadConfig baselineSettings = CreateSettings(true, _ => Interlocked.Increment(ref baselineCallbacks));
				using (Level baseline = Level.FromFile(paths[0], baselineSettings))
					expectedCallbacksPerRead = baselineCallbacks;
				Assert.AreEqual(1, expectedCallbacksPerRead);
			}

			ConcurrentQueue<string> callbacksA = new();
			ConcurrentQueue<string> callbacksB = new();
			JsonLevelReadConfig settingsA = CreateSettings(true, args => callbacksA.Enqueue(args.Reference.Path));
			JsonLevelReadConfig settingsB = CreateSettings(true, args => callbacksB.Enqueue(args.Reference.Path));

			Parallel.For(0, iterations, i =>
			{
				bool useA = i % 2 == 0;
				string path = paths[i];
				JsonLevelReadConfig settings = useA ? settingsA : settingsB;
				using Level level = Level.FromFile(path, settings);
				Assert.AreEqual(6, level.MainChart.Count);
			});

			Assert.AreEqual(expectedCallbacksPerRead * (iterations / 2), callbacksA.Count);
			Assert.AreEqual(0, callbacksB.Count, "Reads without assets must not receive callbacks from another directory/settings instance.");
		}
		finally
		{
			if (Directory.Exists(root))
				Directory.Delete(root, true);
		}
	}

	[TestMethod]
	public void ConcurrentOldVersionUpgradesProduceIdenticalResults()
	{
		string json = File.ReadAllText(SampleLevelPath);
		JsonLevelReadConfig baselineSettings = CreateSettings(false);
		string expected = Chart.FromJsonString(json, baselineSettings).ToJsonString();

		ConcurrentBag<string> actual = new();
		Parallel.For(0, 48, _ =>
		{
			JsonLevelReadConfig settings = CreateSettings(false);
			Chart chart = Chart.FromJsonString(json, settings);
			actual.Add(chart.ToJsonString());
		});

		Assert.AreEqual(48, actual.Count);
		foreach (string output in actual)
			Assert.AreEqual(expected, output);
	}

	[TestMethod]
	public void ConcurrentHandlerRegistrationAndOptionsCreationDoesNotThrow()
	{
		JsonLevelReadConfig config = new();
		Parallel.For(0, 200, i =>
		{
			config.RegisterIgnore<object>("field_" + i);
			MetadataJsonSerializerOptions options = JsonSerializerOptionsUtils.GetJsonSerializerOptionsForRead(config);
			Assert.AreSame(config, options.ReadSettings);
		});

		object target = new();
		Parallel.For(0, 200, i =>
		{
			UnhandledFieldRegistry.Register<object>("registry_field_" + i, (ref object _, JsonElement _) => true);
			object localTarget = target;
			bool handled = UnhandledFieldRegistry.TryHandle(ref localTarget, "missing_field", default, 0);
			Assert.IsFalse(handled);
		});
	}

	[TestMethod]
	public void CacheDirectoryLeaseProtectsActiveDirectoriesFromClearCache()
	{
		string root = CreateTempRoot();
		string oldCachePath = Config.CachePath;
		string oldPrefix = Config.CacheDirectoryPrefix;
		try
		{
			Config.CachePath = root;
			Config.CacheDirectoryPrefix = "RhythmBaseLeaseTest_";

			ConcurrentBag<string> paths = new();
			Parallel.For(0, 16, _ =>
			{
				DirectoryInfo dir = Config.CreateTempDirectory();
				paths.Add(dir.FullName);
				Config.ReleaseTempDirectory(dir.FullName);
				dir.Delete(true);
			});
			Assert.AreEqual(16, paths.Distinct().Count());

			DirectoryInfo active = Config.CreateTempDirectory();
			Config.ClearCache();
			Assert.IsTrue(Directory.Exists(active.FullName), "Active temporary directories must survive ClearCache.");

			Config.ReleaseTempDirectory(active.FullName);
			active.Delete(true);
			Config.ClearCache();
			Assert.IsFalse(Directory.Exists(active.FullName));
		}
		finally
		{
			Config.CachePath = oldCachePath;
			Config.CacheDirectoryPrefix = oldPrefix;
			if (Directory.Exists(root))
				Directory.Delete(root, true);
		}
	}
}
