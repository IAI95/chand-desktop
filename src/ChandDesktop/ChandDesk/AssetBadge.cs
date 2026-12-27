using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace ChandDesk;

public sealed class AssetBadge : FrameworkElement
{
	private readonly Asset asset;

	public AssetBadge(Asset a, double size)
	{
		asset = a;
		base.Width = size;
		base.Height = size;
		base.SnapsToDevicePixels = true;
	}

	private static Brush B(string c)
	{
		return Theme.B(c);
	}

	private static void Rect(DrawingContext d, string c, double x, double y, double w, double h)
	{
		d.DrawRectangle(B(c), null, new Rect(x, y, w, h));
	}

	private static void Star(DrawingContext d, string c, double x, double y, double r)
	{
		StreamGeometry streamGeometry = new StreamGeometry();
		using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
		{
			for (int i = 0; i < 10; i++)
			{
				double num = -Math.PI / 2.0 + (double)i * Math.PI / 5.0;
				double num2 = ((i % 2 == 0) ? r : (r * 0.42));
				Point point = new Point(x + Math.Cos(num) * num2, y + Math.Sin(num) * num2);
				if (i == 0)
				{
					streamGeometryContext.BeginFigure(point, isFilled: true, isClosed: true);
				}
				else
				{
					streamGeometryContext.LineTo(point, isStroked: true, isSmoothJoin: false);
				}
			}
		}
		d.DrawGeometry(B(c), null, streamGeometry);
	}

	private static void Stripes(DrawingContext d, string[] colors, bool vertical = false)
	{
		for (int i = 0; i < colors.Length; i++)
		{
			if (vertical)
			{
				Rect(d, colors[i], (double)i * 100.0 / (double)colors.Length, 0.0, 100.0 / (double)colors.Length, 100.0);
			}
			else
			{
				Rect(d, colors[i], 0.0, (double)i * 100.0 / (double)colors.Length, 100.0, 100.0 / (double)colors.Length);
			}
		}
	}

	protected override void OnRender(DrawingContext d)
	{
		double num = Math.Min(base.ActualWidth, base.ActualHeight);
		if (num <= 0.0)
		{
			return;
		}
		d.PushTransform(new ScaleTransform(num / 100.0, num / 100.0));
		d.PushClip(new EllipseGeometry(new Point(50.0, 50.0), 50.0, 50.0));
		string code = asset.Code;
		switch (code)
		{
		case "USD":
		{
			Stripes(d, (from num5 in Enumerable.Range(0, 13)
				select (num5 % 2 != 0) ? "#FFFFFF" : "#C82D43").ToArray());
			Rect(d, "#254477", 0.0, 0.0, 53.0, 54.0);
			for (int num3 = 0; num3 < 5; num3++)
			{
				for (int num4 = 0; num4 < 6; num4++)
				{
					Star(d, "#FFFFFF", 5.0 + (double)num4 * 8.2, num3 * 10 + 5, 2.4);
				}
			}
			break;
		}
		case "EUR":
		{
			Rect(d, "#1746A2", 0.0, 0.0, 100.0, 100.0);
			for (int i = 0; i < 12; i++)
			{
				double num2 = (double)i * Math.PI / 6.0 - Math.PI / 2.0;
				Star(d, "#FFD544", 50.0 + 29.0 * Math.Cos(num2), 50.0 + 29.0 * Math.Sin(num2), 4.8);
			}
			break;
		}
		case "GBP":
			Rect(d, "#204480", 0.0, 0.0, 100.0, 100.0);
			d.DrawLine(new Pen(B("#FFFFFF"), 19.0), new Point(0.0, 0.0), new Point(100.0, 100.0));
			d.DrawLine(new Pen(B("#FFFFFF"), 19.0), new Point(100.0, 0.0), new Point(0.0, 100.0));
			d.DrawLine(new Pen(B("#C72942"), 7.0), new Point(0.0, 0.0), new Point(100.0, 100.0));
			d.DrawLine(new Pen(B("#C72942"), 7.0), new Point(100.0, 0.0), new Point(0.0, 100.0));
			Rect(d, "#FFFFFF", 35.0, 0.0, 30.0, 100.0);
			Rect(d, "#FFFFFF", 0.0, 35.0, 100.0, 30.0);
			Rect(d, "#C72942", 41.0, 0.0, 18.0, 100.0);
			Rect(d, "#C72942", 0.0, 41.0, 100.0, 18.0);
			break;
		case "CAD":
			Stripes(d, new string[3] { "#D22636", "#FFFFFF", "#D22636" }, vertical: true);
			Star(d, "#D22636", 50.0, 49.0, 19.0);
			break;
		case "AED":
			Stripes(d, new string[3] { "#15995B", "#FFFFFF", "#171717" });
			Rect(d, "#D92C39", 0.0, 0.0, 30.0, 100.0);
			break;
		case "TRY":
			Rect(d, "#D92D38", 0.0, 0.0, 100.0, 100.0);
			d.DrawEllipse(B("#FFFFFF"), null, new Point(43.0, 50.0), 23.0, 23.0);
			d.DrawEllipse(B("#D92D38"), null, new Point(50.0, 47.0), 18.0, 18.0);
			Star(d, "#FFFFFF", 68.0, 47.0, 10.0);
			break;
		case "JPY":
			Rect(d, "#FFFFFF", 0.0, 0.0, 100.0, 100.0);
			d.DrawEllipse(B("#BC2544"), null, new Point(50.0, 50.0), 24.0, 24.0);
			break;
		default:
			Rect(d, asset.Color, 0.0, 0.0, 100.0, 100.0);
			if (code == "GRAM" || code == "XAU")
			{
				d.DrawEllipse(B("#F8CD48"), new Pen(B("#C58D19"), 3.0), new Point(50.0, 50.0), 42.0, 42.0);
				Star(d, "#DCA525", 50.0, 50.0, 22.0);
			}
			else
			{
				FormattedText formattedText = new FormattedText(asset.Symbol, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface("Segoe UI Semibold"), 43.0, Brushes.White, 1.0);
				d.DrawText(formattedText, new Point((100.0 - formattedText.Width) / 2.0, (100.0 - formattedText.Height) / 2.0));
			}
			break;
		}
		d.Pop();
		d.Pop();
	}
}
