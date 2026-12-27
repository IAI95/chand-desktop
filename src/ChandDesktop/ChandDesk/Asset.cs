using System;
using System.Collections.Generic;

namespace ChandDesk;

public class Asset
{
	public string Id;

	public string Name;

	public string Code;

	public string Unit;

	public string Kind;

	public string Color;

	public string Symbol;

	public double? Price;

	public double? Change;

	public double Conversion = 1.0;

	public DateTime? Updated;

	public string Source = "";

	public string HistoryNote = "";

	public string HistoryPeriod = "1M";

	public string HistoryProvider = "";

	public bool HistoryObserved;

	public bool HistoryAssumedPeg;

	public List<PointValue> History = new List<PointValue>();

	public Asset(string id, string name, string code, string unit, string kind, string color, string symbol)
	{
		Id = id;
		Name = name;
		Code = code;
		Unit = unit;
		Kind = kind;
		Color = color;
		Symbol = symbol;
	}
}
