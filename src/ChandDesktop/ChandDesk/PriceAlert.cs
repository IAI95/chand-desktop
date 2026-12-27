using System;
using System.Globalization;

namespace ChandDesk;

public sealed class PriceAlert
{
	public string Id;

	public string Name;

	public double Previous;

	public double Current;

	public double Percent;

	public DateTime TimeUtc;

	public string Summary()
	{
		return Appearance.L(Name) + "  " + Appearance.Number(((Percent >= 0.0) ? "+" : "") + Percent.ToString("0.##", CultureInfo.InvariantCulture) + "%");
	}
}
