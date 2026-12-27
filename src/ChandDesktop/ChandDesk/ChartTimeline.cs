using System;
using System.Collections.Generic;

namespace ChandDesk;

internal static class ChartTimeline
{
	// Use the same horizontal scale for the curve, the cursor and the time labels.
	public const double Inset = 4.0;

	public static int AtX(List<PointValue> points, double x, double width, double rightInset)
	{
		double span = width - Inset - rightInset;
		if (points.Count < 2 || span <= 0 || double.IsNaN(x)) return -1;
		return Nearest(points, (x - Inset) / span);
	}

	public static int Nearest(List<PointValue> points, double fraction)
	{
		int last = points.Count - 1;
		if (last < 0) return -1;
		if (last == 0 || fraction <= 0) return 0;
		if (fraction >= 1) return last;
		long first = points[0].Time.Ticks;
		long duration = points[last].Time.Ticks - first;
		if (duration <= 0)
			return (int)Math.Round(fraction * last);

		// Work in relative ticks, including when two quotes are very close together.
		double target = duration * fraction;
		int lo = 0, hi = last;
		while (hi - lo > 1)
		{
			int mid = lo + (hi - lo) / 2;
			if (points[mid].Time.Ticks - first < target) lo = mid;
			else hi = mid;
		}
		return target - (points[lo].Time.Ticks - first) <=
			(points[hi].Time.Ticks - first) - target ? lo : hi;
	}
}
