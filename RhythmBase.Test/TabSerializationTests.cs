using RhythmBase.Global.Serialization;
using RhythmBase.RhythmDoctor;
using RhythmBase.RhythmDoctor.Components;
using RhythmBase.RhythmDoctor.Events;
using RhythmBase.RhythmDoctor.Serialization;
using System.Text.Json;

namespace RhythmBase.Test;

[TestClass]
public sealed class TabSerializationTests
{
	private static string BuildLevel(int version, string tab) => $$"""
		{
			"settings":{
				"version":{{version}},
				"rankMaxMistakes":[8,16,32,1000],
				"rankDescription":["","","","","",""]
			},
			"rows":[],
			"decorations":[],
			"events":[
				{"bar":1,"beat":1,"type":"Comment","tab":"{{tab}}","text":"hello","show":true}
			]
		}
		""";

	[TestMethod]
	public void TabEnum_SerializesCanonicalNames()
	{
		Assert.AreEqual("Decorations", Tab.Decorations.ToEnumString());
		Assert.AreEqual("Song", Tab.Sounds.ToEnumString());
	}

	[TestMethod]
	public void Upgrader_MapsLegacySpritesTabBeforeVersion68()
	{
		Chart chart = Chart.FromJsonString(BuildLevel(67, "Sprites"));
		Comment comment = chart.OfType<Comment>().Single();
		Assert.AreEqual(Tab.Decorations, comment.CustomTab);
		Assert.AreEqual(Tab.Decorations, comment.Tab);

		string json = chart.ToJsonString();
		using JsonDocument doc = JsonDocument.Parse(json);
		JsonElement commentElement = doc.RootElement.GetProperty("events")[0];
		Assert.AreEqual("Decorations", commentElement.GetProperty("tab").GetString());
		Assert.IsFalse(json.Contains("Sprites", StringComparison.Ordinal));
	}

	[TestMethod]
	public void CurrentVersion_DoesNotAcceptLegacySpritesInStrictMode()
	{
		Assert.Throws<JsonException>(() => Chart.FromJsonString(BuildLevel(68, "Sprites")));
	}

	[TestMethod]
	public void CurrentVersion_FallbackUsesDefaultTabAndStillWritesCanonicalName()
	{
		JsonLevelReadConfig settings = new() { Strictness = JsonStrictness.Fallback };
		Chart chart = Chart.FromJsonString(BuildLevel(68, "Sprites"), settings);
		Comment comment = chart.OfType<Comment>().Single();
		Assert.AreEqual(Tab.Actions, comment.CustomTab);
		string json = chart.ToJsonString();
		Assert.IsFalse(json.Contains("Sprites", StringComparison.Ordinal));
		Assert.IsTrue(json.Contains("\"tab\":\"Actions\"", StringComparison.Ordinal) ||
			json.Contains("\"tab\": \"Actions\"", StringComparison.Ordinal));
	}

	[TestMethod]
	public void CommentTabDecorations_RoundTripsThroughModel()
	{
		Chart chart = Chart.FromJsonString(BuildLevel(68, "Decorations"));
		Comment comment = chart.OfType<Comment>().Single();
		Assert.AreEqual(Tab.Decorations, comment.CustomTab);
		string json = chart.ToJsonString();
		Assert.IsFalse(json.Contains("Sprites", StringComparison.Ordinal));
		using JsonDocument doc = JsonDocument.Parse(json);
		Assert.AreEqual("Decorations", doc.RootElement.GetProperty("events")[0].GetProperty("tab").GetString());
	}
}
