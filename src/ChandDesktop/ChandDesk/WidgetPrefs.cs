using System.Collections.Generic;

namespace ChandDesk;

public class WidgetPrefs
{
	public string Id { get; set; }

	public double Left { get; set; }

	public double Top { get; set; }

	public double Opacity { get; set; }

	public double Size { get; set; }

	public bool Topmost { get; set; }

	public List<string> AssetIds { get; set; }

	public WidgetPrefs()
	{
		Left = -1.0;
		Top = -1.0;
		Opacity = 0.92;
		Size = 220.0;
		Topmost = true;
		AssetIds = new List<string>();
	}
}
