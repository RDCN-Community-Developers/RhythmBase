using RhythmBase.Global.Serialization;
using RhythmBase.RhythmDoctor.Serialization;
using System.Text.Json;

namespace RhythmBase.Test;

[TestClass]
public sealed class ConfigSplitTests
{
	[TestMethod]
	public void JsonLevelReadConfigAppliesJsonOptions()
	{
		JsonLevelReadConfig settings = new()
		{
			Strictness = JsonStrictness.Fallback,
			UpgradeToLatest = false,
			LoadAssets = true,
		};

		MetadataJsonSerializerOptions options = JsonSerializerOptionsUtils.GetJsonSerializerOptionsForRead(settings);
		Assert.AreEqual(JsonStrictness.Fallback, options.Strictness);
		Assert.IsFalse(options.UpgradeToLatest);
		Assert.AreSame(settings, options.ReadSettings);
		Assert.IsTrue(settings.LoadAssets);
	}

	[TestMethod]
	public void BaseLevelReadConfigUsesJsonDefaults()
	{
		LevelReadConfig settings = new();
		MetadataJsonSerializerOptions options = JsonSerializerOptionsUtils.GetJsonSerializerOptionsForRead(settings);
		Assert.AreEqual(JsonStrictness.Strict, options.Strictness);
		Assert.IsTrue(options.UpgradeToLatest);
		Assert.AreSame(settings, options.ReadSettings);
	}

	[TestMethod]
	public void JsonLevelWriteConfigAppliesJsonOptions()
	{
		JsonLevelWriteConfig settings = new()
		{
			WriteIndented = true,
			WriteAligned = true,
			EnableUnsafeRelaxedJsonEscaping = true,
		};

		MetadataJsonSerializerOptions options = JsonSerializerOptionsUtils.GetJsonSerializerOptionsForWrite(settings);
		Assert.IsTrue(options.WriteIndented);
		Assert.IsTrue(options.WriteAligned);
		Assert.IsNotNull(options.JsonSerializerOptions.Encoder);
		Assert.AreSame(settings, options.WriteSettings);
	}

	[TestMethod]
	public void BaseLevelWriteConfigUsesJsonDefaults()
	{
		LevelWriteConfig settings = new();
		MetadataJsonSerializerOptions options = JsonSerializerOptionsUtils.GetJsonSerializerOptionsForWrite(settings);
		Assert.IsFalse(options.WriteIndented);
		Assert.IsFalse(options.WriteAligned);
		Assert.AreSame(settings, options.WriteSettings);
	}

	[TestMethod]
	public void AdapterGeneratedReadConfigRaisesTypedUnreadableEvent()
	{
		RhythmDoctorReadConfig settings = new();
		RhythmDoctorUnreadableEventArgs? captured = null;
		settings.UnreadableEventEncountered += (_, args) => captured = args;

		using JsonDocument document = JsonDocument.Parse("{\"foo\":1}");
		JsonElement element = document.RootElement.Clone();
		settings.OnUnreadableEventEncountered(null, element, "parse failed");

		Assert.IsNotNull(captured);
		Assert.AreEqual(1, captured.Item.Value.GetProperty("foo").GetInt32());
		Assert.IsFalse(captured.Item.IsEmpty);
		Assert.AreEqual("parse failed", captured.Reason);
		Assert.IsTrue(settings is JsonLevelReadConfig);
	}

	[TestMethod]
	public void AdapterGeneratedReadConfigDispatchesFromBaseSettings()
	{
		RhythmDoctorReadConfig settings = new();
		RhythmDoctorUnreadableEventArgs? captured = null;
		settings.UnreadableEventEncountered += (_, args) => captured = args;

		using JsonDocument document = JsonDocument.Parse("[1,2,3]");
		LevelReadConfig baseSettings = settings;
		baseSettings.OnUnreadableEventEncountered(null, document.RootElement.Clone(), "via base");

		Assert.IsNotNull(captured);
		Assert.AreEqual(3, captured.Item.Value.GetArrayLength());
		Assert.AreEqual("via base", captured.Reason);
	}
}
