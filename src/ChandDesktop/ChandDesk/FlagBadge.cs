using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace ChandDesk;

public class FlagBadge : FrameworkElement
{
	public string Code { get; set; }

	public static bool Supports(string code)
	{
		return new string[8] { "USD", "EUR", "GBP", "JPY", "CNY", "AED", "TRY", "INR" }.Contains(code);
	}

	private static Brush C(string hex)
	{
		return Theme.B(hex);
	}

	private static void RectFill(DrawingContext dc, string c, double x, double y, double w, double h)
	{
		dc.DrawRectangle(C(c), null, new Rect(x, y, w, h));
	}

	private static void Dot(DrawingContext dc, string c, double x, double y, double r)
	{
		dc.DrawEllipse(C(c), null, new Point(x, y), r, r);
	}

	private static void Star(DrawingContext dc, string c, double x, double y, double r)
	{
		StreamGeometry streamGeometry = new StreamGeometry();
		using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
		{
			for (int i = 0; i < 10; i++)
			{
				double num = -Math.PI / 2.0 + (double)i * Math.PI / 5.0;
				double num2 = ((i % 2 == 0) ? r : (r * 0.42));
				Point point = new Point(x + num2 * Math.Cos(num), y + num2 * Math.Sin(num));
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
		streamGeometry.Freeze();
		dc.DrawGeometry(C(c), null, streamGeometry);
	}

	protected override void OnRender(DrawingContext dc)
	{
		dc.PushTransform(new ScaleTransform(base.ActualWidth / 32.0, base.ActualHeight / 32.0));
		dc.PushClip(new EllipseGeometry(new Point(16.0, 16.0), 16.0, 16.0));
		switch (Code)
		{
		case "USD":
		{
			RectFill(dc, "#FFFFFF", 0.0, 0.0, 32.0, 32.0);
			for (int j = 0; j < 13; j += 2)
			{
				RectFill(dc, "#D52B3E", 0.0, (double)j * 32.0 / 13.0, 32.0, 2.4615384615384617);
			}
			RectFill(dc, "#163F8A", 0.0, 0.0, 17.0, 17.0);
			for (int k = 0; k < 5; k++)
			{
				for (int l = 0; l < 5; l++)
				{
					Dot(dc, "#FFFFFF", 2 + l * 3, 2 + k * 3, 0.65);
				}
			}
			break;
		}
		case "EUR":
		{
			RectFill(dc, "#17459C", 0.0, 0.0, 32.0, 32.0);
			for (int m = 0; m < 12; m++)
			{
				double num = (double)m * Math.PI / 6.0 - Math.PI / 2.0;
				Star(dc, "#FFD34D", 16.0 + 9.0 * Math.Cos(num), 16.0 + 9.0 * Math.Sin(num), 1.35);
			}
			break;
		}
		case "GBP":
			RectFill(dc, "#163F8A", 0.0, 0.0, 32.0, 32.0);
			dc.DrawLine(new Pen(C("#FFFFFF"), 7.0), new Point(0.0, 0.0), new Point(32.0, 32.0));
			dc.DrawLine(new Pen(C("#FFFFFF"), 7.0), new Point(32.0, 0.0), new Point(0.0, 32.0));
			dc.DrawLine(new Pen(C("#D52B3E"), 2.5), new Point(0.0, 0.0), new Point(32.0, 32.0));
			dc.DrawLine(new Pen(C("#D52B3E"), 2.5), new Point(32.0, 0.0), new Point(0.0, 32.0));
			RectFill(dc, "#FFFFFF", 12.0, 0.0, 8.0, 32.0);
			RectFill(dc, "#FFFFFF", 0.0, 12.0, 32.0, 8.0);
			RectFill(dc, "#D52B3E", 14.0, 0.0, 4.0, 32.0);
			RectFill(dc, "#D52B3E", 0.0, 14.0, 32.0, 4.0);
			break;
		case "JPY":
			RectFill(dc, "#FFFFFF", 0.0, 0.0, 32.0, 32.0);
			Dot(dc, "#BC002D", 16.0, 16.0, 7.0);
			break;
		case "CNY":
		{
			RectFill(dc, "#DE2910", 0.0, 0.0, 32.0, 32.0);
			Star(dc, "#FFD34D", 11.0, 11.0, 5.0);
			for (int i = 0; i < 4; i++)
			{
				Star(dc, "#FFD34D", 18.0 + 2.0 * Math.Sin((double)i * 0.9), 6 + i * 3, 1.3);
			}
			break;
		}
		case "AED":
			RectFill(dc, "#007A3D", 0.0, 0.0, 32.0, 11.0);
			RectFill(dc, "#FFFFFF", 0.0, 11.0, 32.0, 10.0);
			RectFill(dc, "#111111", 0.0, 21.0, 32.0, 11.0);
			RectFill(dc, "#D52B3E", 0.0, 0.0, 9.0, 32.0);
			break;
		case "TRY":
			RectFill(dc, "#E30A17", 0.0, 0.0, 32.0, 32.0);
			Dot(dc, "#FFFFFF", 14.0, 16.0, 8.0);
			Dot(dc, "#E30A17", 17.0, 14.5, 6.5);
			Star(dc, "#FFFFFF", 23.0, 16.0, 3.0);
			break;
		case "INR":
			RectFill(dc, "#FF9933", 0.0, 0.0, 32.0, 11.0);
			RectFill(dc, "#FFFFFF", 0.0, 11.0, 32.0, 10.0);
			RectFill(dc, "#138808", 0.0, 21.0, 32.0, 11.0);
			Dot(dc, "#000080", 16.0, 16.0, 3.0);
			Dot(dc, "#FFFFFF", 16.0, 16.0, 1.8);
			break;
		}
		dc.Pop();
		dc.Pop();
	}
}
