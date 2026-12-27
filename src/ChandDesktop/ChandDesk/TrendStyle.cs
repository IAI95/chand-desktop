using System;
using System.Collections.Generic;
using System.Linq;

namespace ChandDesk;

public static class TrendStyle
{
	public static void UpdateFromHistory(Asset a)
	{
		if (!a.Change.HasValue && a.Price.HasValue && a.History != null && a.History.Count >= 2)
		{
			DateTime now = DateTime.UtcNow;
			DateTime target = now.AddHours(-24.0);
			PointValue pointValue = (from x in a.History
				where x.Value > 0.0 && x.Time.ToUniversalTime() <= now.AddHours(-18.0) && x.Time.ToUniversalTime() >= now.AddHours(-72.0)
				orderby Math.Abs((x.Time.ToUniversalTime() - target).Ticks)
				select x).FirstOrDefault();
			if (pointValue != null)
			{
				a.Change = (a.Price.Value / pointValue.Value - 1.0) * 100.0;
			}
		}
	}

	public static string Color(Asset a, Prefs p, bool chart)
	{
		TrendPalette trendPalette = p.TrendDefault ?? new TrendPalette();
		if (p.Trends != null && p.Trends.TryGetValue(a.Id, out var value) && value != null)
		{
			trendPalette = value;
		}
		double? num = a.Change;
		if (chart && a.History != null && a.History.Count >= 2)
		{
			List<PointValue> list = a.History.OrderBy((PointValue x) => x.Time).ToList();
			num = list[list.Count - 1].Value - list[0].Value;
		}
		if (!num.HasValue || num.Value == 0.0)
		{
			if (!Theme.Light)
			{
				return "#9AABBA";
			}
			return "#687785";
		}
		string text = ((num.HasValue && num.Value < 0.0) ? trendPalette.Down : trendPalette.Up);
		if (!(text == "red"))
		{
			if (!Theme.Light)
			{
				return "#35C978";
			}
			return "#168448";
		}
		if (!Theme.Light)
		{
			return "#F07884";
		}
		return "#C33E52";
	}
}
