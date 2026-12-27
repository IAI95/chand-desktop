using System;
using System.Windows;
using System.Windows.Input;

namespace ChandDesk;

public static class WidgetResize
{
	public const double Min = 90.0;

	public const double Max = 500.0;

	public static WidgetEdge Hit(Point p, double width, double height)
	{
		if (p.X < 0.0 || p.Y < 0.0 || p.X > width || p.Y > height)
		{
			return WidgetEdge.None;
		}
		if ((p.X <= 15.0 || p.X >= width - 15.0) && (p.Y <= 15.0 || p.Y >= height - 15.0))
		{
			return (WidgetEdge)(((p.X <= 15.0) ? 1 : 2) | ((p.Y <= 15.0) ? 4 : 8));
		}
		WidgetEdge widgetEdge = WidgetEdge.None;
		if (p.X <= 8.0)
		{
			widgetEdge |= WidgetEdge.Left;
		}
		else if (p.X >= width - 8.0)
		{
			widgetEdge |= WidgetEdge.Right;
		}
		if (p.Y <= 8.0)
		{
			widgetEdge |= WidgetEdge.Top;
		}
		else if (p.Y >= height - 8.0)
		{
			widgetEdge |= WidgetEdge.Bottom;
		}
		return widgetEdge;
	}

	public static double Size(double original, WidgetEdge edge, Vector delta)
	{
		double num = (((edge & WidgetEdge.Left) != WidgetEdge.None) ? (0.0 - delta.X) : (((edge & WidgetEdge.Right) != WidgetEdge.None) ? delta.X : 0.0));
		double num2 = (((edge & WidgetEdge.Top) != WidgetEdge.None) ? (0.0 - delta.Y) : (((edge & WidgetEdge.Bottom) != WidgetEdge.None) ? delta.Y : 0.0));
		double num3 = ((Math.Abs(num) >= Math.Abs(num2)) ? num : num2);
		return Math.Max(90.0, Math.Min(500.0, original + num3));
	}

	public static Cursor CursorFor(WidgetEdge edge)
	{
		switch (edge)
		{
		case WidgetEdge.Left:
		case WidgetEdge.Right:
			return Cursors.SizeWE;
		case WidgetEdge.Top:
		case WidgetEdge.Bottom:
			return Cursors.SizeNS;
		case WidgetEdge.Left | WidgetEdge.Top:
		case WidgetEdge.Right | WidgetEdge.Bottom:
			return Cursors.SizeNWSE;
		case WidgetEdge.Right | WidgetEdge.Top:
		case WidgetEdge.Left | WidgetEdge.Bottom:
			return Cursors.SizeNESW;
		default:
			return Cursors.Arrow;
		}
	}
}
