using System;
using System.Collections.Generic;
using System.Linq;
using ChandDesk;

static class TimelineTests
{
	static int checks;
	static void Equal(int value, int expected)
	{
		if (value != expected) throw new Exception($"Expected {expected}, got {value}");
		checks++;
	}

	static void Main()
	{
		var first = new DateTime(2025, 1, 1);
		var points = new List<PointValue>();
		Equal(ChartTimeline.AtX(points, 55, 108, 4), -1);
		points.Add(new PointValue(first, 21));
		Equal(ChartTimeline.AtX(points, 55, 108, 4), -1);
		points.Add(new PointValue(first.AddMinutes(10), 22));
		points.Add(new PointValue(first.AddMinutes(100), 23));
		Equal(ChartTimeline.AtX(points, 5, 8, 4), -1);
		Equal(ChartTimeline.AtX(points, -30, 108, 4), 0);
		Equal(ChartTimeline.AtX(points, 4, 108, 4), 0);
		Equal(ChartTimeline.AtX(points, 9, 108, 4), 0);
		Equal(ChartTimeline.AtX(points, 14, 108, 4), 1);
		Equal(ChartTimeline.AtX(points, 58, 108, 4), 1);
		Equal(ChartTimeline.AtX(points, 60, 108, 4), 2);
		Equal(ChartTimeline.AtX(points, 104, 108, 4), 2);
		Equal(ChartTimeline.AtX(points, 120, 108, 4), 2);
		var duplicate = Enumerable.Range(0, 5).Select(i => new PointValue(first, i)).ToList();
		Equal(ChartTimeline.AtX(duplicate, 54, 108, 4), 2);
		var ticks = new [] { 0, 1, 17, 79, 201, 255, 556, 899, 1024 };
		var irregular = ticks.Select(i => new PointValue(first.AddTicks(i), i)).ToList();
		for(int x = -50; x < 1100; x++)
		{
			int expected = Enumerable.Range(0, ticks.Length).OrderBy(i => Math.Abs(ticks[i] - (x - 4))).First();
			Equal(ChartTimeline.AtX(irregular, x, 1032, 4), expected);
		}
		Console.WriteLine($"{checks} timeline checks passed.");
	}
}
