using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace ChandDesk;

public static class HistoryStore
{
	private static readonly Dictionary<string, List<PointValue>> cache = new Dictionary<string, List<PointValue>>();

	private static string FileFor(string id)
	{
		return Path.Combine(Data.Folder, "history", new string(id.Where((char c) => char.IsLetterOrDigit(c) || c == '-').ToArray()) + ".csv");
	}

	private static List<PointValue> Load(string id)
	{
		if (cache.TryGetValue(id, out var value))
		{
			return value;
		}
		value = new List<PointValue>();
		string path = FileFor(id);
		try
		{
			if (File.Exists(path))
			{
				foreach (string item in File.ReadLines(path))
				{
					string[] array = item.Split(',');
					if (array.Length == 2 && long.TryParse(array[0], out var result) && result >= DateTime.MinValue.Ticks && result <= DateTime.MaxValue.Ticks && double.TryParse(array[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var result2) && result2 > 0.0 && !double.IsInfinity(result2))
					{
						value.Add(new PointValue(new DateTime(result, DateTimeKind.Utc).ToLocalTime(), result2));
					}
				}
			}
		}
		catch
		{
		}
		DateTime cutoff = DateTime.Now.AddDays(-365.0);
		value = (from p in value
			where p.Time >= cutoff
			orderby p.Time
			select p).ToList();
		cache[id] = value;
		return value;
	}

	public static void Record(IEnumerable<Asset> assets)
	{
		DateTime utcNow = DateTime.UtcNow;
		foreach (Asset item2 in from x in assets
			group x by x.Id into g
			select g.First())
		{
			if (!item2.Price.HasValue || item2.Price.Value <= 0.0)
			{
				continue;
			}
			List<PointValue> list = Load(item2.Id);
			if (list.Count > 0 && (utcNow - list[list.Count - 1].Time.ToUniversalTime()).TotalSeconds < 25.0)
			{
				continue;
			}
			PointValue item = new PointValue(utcNow.ToLocalTime(), item2.Price.Value);
			list.Add(item);
			try
			{
				string text = FileFor(item2.Id);
				Directory.CreateDirectory(Path.GetDirectoryName(text));
				string text2 = utcNow.Ticks.ToString(CultureInfo.InvariantCulture) + "," + item2.Price.Value.ToString("R", CultureInfo.InvariantCulture);
				File.AppendAllText(text, text2 + Environment.NewLine);
				if (new FileInfo(text).Length > 2097152)
				{
					DateTime cutoff = DateTime.Now.AddDays(-365.0);
					DateTime fine = DateTime.Now.AddDays(-2.0);
					list = (from p in list
						where p.Time >= cutoff
						group p by (!(p.Time >= fine)) ? (p.Time.Ticks / 36000000000L) : (p.Time.Ticks / 600000000) into g
						select g.Last() into p
						orderby p.Time
						select p).ToList();
					cache[item2.Id] = list;
					File.WriteAllLines(text, list.Select((PointValue p) => p.Time.ToUniversalTime().Ticks.ToString(CultureInfo.InvariantCulture) + "," + p.Value.ToString("R", CultureInfo.InvariantCulture)).ToArray());
				}
			}
			catch
			{
			}
		}
	}

	public static List<PointValue> Read(string id, string period)
	{
		DateTime start = DateTime.Now.AddDays(-(period switch
		{
			"1Y" => 365,
			"3M" => 90,
			"1M" => 30,
			"1W" => 7,
			"1D" => 1,
			_ => 10000,
		}));
		return (from p in Load(id)
			where p.Time >= start
			select new PointValue(p.Time, p.Value)).ToList();
	}
}
