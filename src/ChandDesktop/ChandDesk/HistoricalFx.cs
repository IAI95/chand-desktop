using System;
using System.Collections.Generic;
using System.Linq;

namespace ChandDesk;

public static class HistoricalFx
{
	private static long Stamp(DateTime t)
	{
		return t.ToUniversalTime().Ticks;
	}

	private static PointValue Nearest(List<PointValue> points, DateTime time, TimeSpan tolerance)
	{
		if (points.Count == 0)
		{
			return null;
		}
		long num = Stamp(time);
		int num2 = 0;
		int num3 = points.Count;
		while (num2 < num3)
		{
			int num4 = num2 + (num3 - num2) / 2;
			if (Stamp(points[num4].Time) < num)
			{
				num2 = num4 + 1;
			}
			else
			{
				num3 = num4;
			}
		}
		PointValue pointValue = ((num2 < points.Count) ? points[num2] : null);
		if (num2 > 0 && (pointValue == null || Math.Abs(Stamp(points[num2 - 1].Time) - num) < Math.Abs(Stamp(pointValue.Time) - num)))
		{
			pointValue = points[num2 - 1];
		}
		if (pointValue == null || Math.Abs(Stamp(pointValue.Time) - num) > tolerance.Ticks)
		{
			return null;
		}
		return pointValue;
	}

	public static List<PointValue> Convert(List<PointValue> usd, List<PointValue> local, List<PointValue> peg, TimeSpan tolerance)
	{
		List<PointValue> points = local.OrderBy((PointValue p) => Stamp(p.Time)).ToList();
		List<PointValue> list = peg.OrderBy((PointValue p) => Stamp(p.Time)).ToList();
		List<PointValue> list2 = new List<PointValue>();
		foreach (PointValue item in usd.OrderBy((PointValue x) => Stamp(x.Time)))
		{
			PointValue pointValue = Nearest(points, item.Time, tolerance);
			PointValue pointValue2 = ((list.Count == 0) ? null : Nearest(list, item.Time, tolerance));
			if (pointValue != null && (list.Count <= 0 || pointValue2 != null))
			{
				double num = item.Value * pointValue.Value / (pointValue2?.Value ?? 1.0);
				if (num > 0.0 && !double.IsNaN(num) && !double.IsInfinity(num))
				{
					list2.Add(new PointValue(item.Time, num));
				}
			}
		}
		return list2;
	}
}
