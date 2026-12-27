using System;
using System.Collections.Generic;
using System.Linq;

namespace ChandDesk;

public sealed class PriceAlertMonitor
{
	private sealed class State
	{
		public string Source;

		public DateTime LastAlert = DateTime.MinValue;

		public List<PointValue> Samples = new List<PointValue>();
	}

	private readonly Dictionary<string, State> states = new Dictionary<string, State>();

	public void Reset()
	{
		states.Clear();
	}

	public List<PriceAlert> Observe(IEnumerable<Asset> assets, DateTime nowUtc, Prefs prefs)
	{
		List<PriceAlert> list = new List<PriceAlert>();
		if (!prefs.AlertsEnabled)
		{
			Reset();
			return list;
		}
		double alertPercent = prefs.AlertPercent;
		if (double.IsNaN(alertPercent) || double.IsInfinity(alertPercent) || alertPercent <= 0.0)
		{
			return list;
		}
		int num = Math.Max(1, Math.Min(60, prefs.AlertMinutes));
		TimeSpan timeSpan = TimeSpan.FromMinutes(num);
		DateTime cutoff = nowUtc - timeSpan;
		List<Asset> list2 = (from a in assets
			group a by a.Id into g
			select g.First()).ToList();
		HashSet<string> ids = new HashSet<string>(list2.Select((Asset a) => a.Id));
		foreach (string item in states.Keys.Where((string id) => !ids.Contains(id)).ToList())
		{
			states.Remove(item);
		}
		foreach (Asset item2 in list2)
		{
			if (!item2.Price.HasValue || item2.Price.Value <= 0.0 || double.IsNaN(item2.Price.Value) || double.IsInfinity(item2.Price.Value))
			{
				states.Remove(item2.Id);
				continue;
			}
			if (!states.TryGetValue(item2.Id, out var value) || value.Source != item2.Source)
			{
				State state = new State();
				state.Source = item2.Source;
				value = state;
				states[item2.Id] = value;
			}
			value.Samples.RemoveAll((PointValue p) => p.Time < cutoff || p.Time > nowUtc);
			if (value.Samples.Count > 0)
			{
				double value2 = value.Samples[0].Value;
				double num2 = (item2.Price.Value / value2 - 1.0) * 100.0;
				if (Math.Abs(num2) >= alertPercent && nowUtc - value.LastAlert >= timeSpan)
				{
					list.Add(new PriceAlert
					{
						Id = item2.Id,
						Name = item2.Name,
						Previous = value2,
						Current = item2.Price.Value,
						Percent = num2,
						TimeUtc = nowUtc
					});
					value.LastAlert = nowUtc;
					value.Samples.Clear();
				}
			}
			value.Samples.Add(new PointValue(nowUtc, item2.Price.Value));
		}
		return list;
	}
}
