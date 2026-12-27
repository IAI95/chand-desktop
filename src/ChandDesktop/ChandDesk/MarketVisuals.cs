using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace ChandDesk;

public static class MarketVisuals
{
	public static Brush Background
	{
		get
		{
			LinearGradientBrush linearGradientBrush = new LinearGradientBrush();
			linearGradientBrush.StartPoint = new Point(0.0, 0.0);
			linearGradientBrush.EndPoint = new Point(1.0, 1.0);
			linearGradientBrush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(Theme.Light ? "#D8D5D2" : "#17181D"), 0.0));
			linearGradientBrush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(Theme.Light ? "#E8CCC2" : "#332A30"), 0.62));
			linearGradientBrush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(Theme.Light ? "#D8D6D4" : "#1C2028"), 1.0));
			return linearGradientBrush;
		}
	}

	public static string Card
	{
		get
		{
			if (!Theme.Light)
			{
				return "#26262D";
			}
			return "#F7F5F3";
		}
	}

	public static string Ink
	{
		get
		{
			if (!Theme.Light)
			{
				return "#F5F3F1";
			}
			return "#111112";
		}
	}

	public static string Subtle
	{
		get
		{
			if (!Theme.Light)
			{
				return "#AAA9AF";
			}
			return "#62605F";
		}
	}

	public static string Line
	{
		get
		{
			if (!Theme.Light)
			{
				return "#414149";
			}
			return "#DAD7D4";
		}
	}

	public static string Amount(double value)
	{
		double num = Math.Abs(value);
		string text = "";
		double num2 = value;
		if (num >= 1000000000.0)
		{
			num2 = value / 1000000000.0;
			text = "B";
		}
		else if (num >= 1000000.0)
		{
			num2 = value / 1000000.0;
			text = "M";
		}
		return Appearance.Number(num2.ToString((text == "") ? "N0" : "0.##", CultureInfo.InvariantCulture)) + text;
	}

	public static string Delta(Asset a, bool compact = false)
	{
		if (!a.Price.HasValue || !a.Change.HasValue || a.Change.Value <= -100.0)
		{
			return "—";
		}
		double num = a.Price.Value - a.Price.Value / (1.0 + a.Change.Value / 100.0);
		double num2 = Math.Abs(num);
		string text = ((compact && num2 >= 1000.0 && num2 < 1000000.0) ? (Appearance.Number((num2 / 1000.0).ToString("0.##", CultureInfo.InvariantCulture)) + "K") : Amount(num2));
		return ((num > 0.0) ? "↑" : ((num < 0.0) ? "↓" : "")) + text;
	}

	public static string Clock(DateTime t)
	{
		if (Appearance.English)
		{
			return t.ToString("M/d/yy, h:mm tt", CultureInfo.InvariantCulture);
		}
		return Appearance.Digits(Appearance.TodayLong(t) + "، " + t.ToString("HH:mm", CultureInfo.InvariantCulture));
	}
}
