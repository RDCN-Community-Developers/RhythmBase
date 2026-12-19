using RhythmBase.Global.Serialization;
using RhythmBase.RhythmDoctor;
using RhythmBase.RhythmDoctor.Components;
using RhythmBase.RhythmDoctor.Events;
using System.Text.Json;
using VfxAttribute = RhythmBase.RhythmDoctor.Constants.VfxAttribute;

namespace RhythmBase.Test;

[TestClass]
public sealed class SetVfxPresetSerializationTests
{
	private static string BuildLevel(string eventJson) => $$"""
		{
			"settings":{
				"version":68,
				"rankMaxMistakes":[8,16,32,1000],
				"rankDescription":["","","","","",""]
			},
			"rows":[],
			"decorations":[],
			"events":[{{eventJson}}]
		}
		""";

	[TestMethod]
	public void VfxAttributes_MatchGameCapabilitiesForXYSpeedPresets()
	{
		VfxAttribute tileN = Constants.VfxAttributes[VfxPreset.TileN];
		Assert.IsTrue(tileN.HasFlag(VfxAttribute.EnableXY));
		Assert.IsFalse(tileN.HasFlag(VfxAttribute.EnableXYSpeed));

		VfxAttribute customScreenScroll = Constants.VfxAttributes[VfxPreset.CustomScreenScroll];
		Assert.IsTrue(customScreenScroll.HasFlag(VfxAttribute.EnableXYSpeed));
		Assert.IsFalse(customScreenScroll.HasFlag(VfxAttribute.EnableXY));

		foreach (VfxPreset preset in new[] { VfxPreset.EyesBig, VfxPreset.EyesSmall })
		{
			VfxAttribute attributes = Constants.VfxAttributes[preset];
			Assert.IsTrue(attributes.HasFlag(VfxAttribute.EnableXYSpeed));
			Assert.IsFalse(attributes.HasFlag(VfxAttribute.EnableXY));
			Assert.IsFalse(attributes.HasFlag(VfxAttribute.EnableSpeed));
		}

		Assert.IsFalse(Constants.VfxAttributes[VfxPreset.ScreenWaves].HasFlag(VfxAttribute.EnablePosition));
	}

	[TestMethod]
	public void TileN_WritesAmountAndNeverXYSpeed()
	{
		Chart chart = Chart.FromJsonString(BuildLevel(
			"""{"bar":1,"beat":1,"type":"SetVFXPreset","preset":"TileN","enable":true,"amount":[1,1],"xySpeed":[2,3]}"""));

		string json = chart.ToJsonString();
		using JsonDocument doc = JsonDocument.Parse(json);
		JsonElement eventElement = doc.RootElement.GetProperty("events")[0];
		Assert.IsTrue(eventElement.TryGetProperty("amount", out _));
		Assert.IsFalse(eventElement.TryGetProperty("xySpeed", out _));
	}

	[TestMethod]
	public void CustomScreenScroll_WritesXYSpeedAndNeverAmount()
	{
		Chart chart = Chart.FromJsonString(BuildLevel(
			"""{"bar":1,"beat":1,"type":"SetVFXPreset","preset":"CustomScreenScroll","enable":true,"xySpeed":[2,3]}"""));

		string json = chart.ToJsonString();
		using JsonDocument doc = JsonDocument.Parse(json);
		JsonElement eventElement = doc.RootElement.GetProperty("events")[0];
		Assert.IsFalse(eventElement.TryGetProperty("amount", out _));
		Assert.IsTrue(eventElement.TryGetProperty("xySpeed", out JsonElement xySpeed));
		Assert.AreEqual(2f, xySpeed[0].GetSingle());
		Assert.AreEqual(3f, xySpeed[1].GetSingle());
	}
}
