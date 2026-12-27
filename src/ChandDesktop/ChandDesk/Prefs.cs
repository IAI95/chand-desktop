using System.Collections.Generic;

namespace ChandDesk;

public class Prefs
{
	public List<string> Watch { get; set; }

	public bool List { get; set; }

	public bool Light { get; set; }

	public int Refresh { get; set; }

	public double ManualToman { get; set; }

	public List<WidgetPrefs> Widgets { get; set; }

	public bool UsdMigrated { get; set; }

	public bool GoldMigrated { get; set; }

	public string ThemeMode { get; set; }

	public string Language { get; set; }

	public TrendPalette TrendDefault { get; set; }

	public Dictionary<string, TrendPalette> Trends { get; set; }

	public List<string> Taskbar { get; set; }

	public bool AlertsEnabled { get; set; }

	public double AlertPercent { get; set; }

	public int AlertMinutes { get; set; }

	public Prefs()
	{
		Watch = new List<string>
		{
			"USD-IRT", "USDT-IRT", "BTC-IRT", "ETH-IRT", "EUR", "GBP", "GOLD18", "XAU", "BTC", "AED",
			"TRY"
		};
		Refresh = 60;
		Widgets = new List<WidgetPrefs>();
		Taskbar = new List<string>();
		ThemeMode = "system";
		Language = "fa";
		TrendDefault = new TrendPalette();
		Trends = new Dictionary<string, TrendPalette>();
		AlertsEnabled = true;
		AlertPercent = 2.0;
		AlertMinutes = 5;
	}
}
