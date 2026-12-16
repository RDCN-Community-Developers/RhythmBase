using RhythmBase.RhythmDoctor.Components;
using RhythmBase.RhythmDoctor.Events;
using RhythmBase.RhythmDoctor.Extensions;

namespace RhythmBase.Test;

[TestClass]
public sealed class EventEnumerableTests
{
	private interface ITestMarker { }

	[TestMethod]
	public void OfType_UsesSpecializedEventEnumerable()
	{
		Chart chart = new();
		chart.Add(new MoveRow { TickTime = new TickTime(2) });
		chart.Add(new MoveRow { TickTime = new TickTime(4) });
		chart.Add(new Comment { TickTime = new TickTime(3) });

		IEventEnumerable<MoveRow> moves = chart.OfType<MoveRow>();
		Assert.AreEqual(2, moves.Count());
		Assert.AreEqual(1, moves.InRange(new TickTime(3), new TickTime(5)).Count());
		Assert.AreEqual(1, chart.OfType<MoveRow>().AtBeat(new TickTime(4)).Count());
	}

	[TestMethod]
	public void OfType_OnInterfaceVariable_UsesSpecializedMethod()
	{
		Chart chart = new();
		chart.Add(new MoveRow { TickTime = new TickTime(2) });
		IEventEnumerable<IBaseEvent> events = chart;

		IEventEnumerable<MoveRow> moves = events.OfType<MoveRow>();
		Assert.AreEqual(1, moves.Count());
	}

	[TestMethod]
	public void OfType_NonEventType_FallsBackToLinq()
	{
		Chart chart = new();
		chart.Add(new MoveRow { TickTime = new TickTime(2) });

		IEnumerable<ITestMarker> markers = chart.OfType<ITestMarker>();
		Assert.AreEqual(0, markers.Count());
	}

	[TestMethod]
	public void OfEvent_RemainsCompatibleAlias()
	{
		Chart chart = new();
		chart.Add(new MoveRow { TickTime = new TickTime(2) });

#pragma warning disable CS0618
		IEventEnumerable<MoveRow> moves = chart.OfEvent<MoveRow>();
#pragma warning restore CS0618
		Assert.AreEqual(1, moves.Count());
	}

	[TestMethod]
	public void Level_OfType_ForwardsToMainChart()
	{
		Level level = new();
		level.MainChart.Add(new MoveRow { TickTime = new TickTime(2) });

		IEventEnumerable<MoveRow> moves = level.OfType<MoveRow>();
		Assert.AreEqual(1, moves.Count());
		Assert.AreSame(level.MainChart, level.Charts[Level.DefaultChartName]);
	}
}
