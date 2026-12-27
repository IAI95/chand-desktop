using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace ChandDesk;

public class Plot : FrameworkElement
{
	public List<PointValue> Points = new List<PointValue>();

	public string Color = "#50D6B0";

	public bool Mini;

	public bool Neon;

	public bool Modern;

	private int hoverIndex = -1;

	private PointValue lastPoint;

	private List<PointValue> drawn = new List<PointValue>();

	private List<PointValue> cachedInput;

	private int cachedCount = -1;

	public event Action<PointValue> HoverPointChanged;

	public Plot()
	{
		// Modern plots receive the entire chart area's input from the detail panel.
		MouseMove += (sender, e) =>
		{
			if (!Modern && !Mini) HoverAt(e.GetPosition(this).X);
		};
		MouseLeave += delegate { if (!Modern) ClearHover(); };
	}

	internal void HoverAt(double x)
	{
		int index = ChartTimeline.AtX(drawn, x, ActualWidth, Modern || Mini ? ChartTimeline.Inset : 76.0);
		SetHover(index);
	}

	internal void ClearHover() => SetHover(-1);

	private void SetHover(int index)
	{
		PointValue point = index < 0 ? null : drawn[index];
		if (index == hoverIndex && point == lastPoint) return;
		hoverIndex = index;
		lastPoint = point;
		HoverPointChanged?.Invoke(point);
		InvalidateVisual();
	}

	protected override void OnRender(DrawingContext dc)
	{
		if (Modern)
		{
			// A transparent rectangle makes the blank area above the line hit-testable too.
			dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
			RenderModern(dc);
			return;
		}
		double actualWidth = base.ActualWidth;
		double actualHeight = base.ActualHeight;
		if (actualWidth < 5.0 || actualHeight < 5.0)
		{
			return;
		}
		Brush brush = Theme.B(Color);
		Pen pen = new Pen(brush, Mini ? 1.5 : 2.2);
		pen.Freeze();
		double left = ChartTimeline.Inset;
		double num = (Mini ? 4 : 76);
		double top = (Mini ? 4 : 12);
		double num2 = (Mini ? 4 : 25);
		double pw = Math.Max(1.0, actualWidth - left - num);
		double ph = Math.Max(1.0, actualHeight - top - num2);
		Pen pen2 = new Pen(Theme.B(Theme.Border), 0.7);
		if (!Mini)
		{
			for (int i = 0; i < 5; i++)
			{
				double y = top + ph * (double)i / 4.0;
				dc.DrawLine(pen2, new Point(left, y), new Point(left + pw, y));
			}
		}
		if (cachedInput != Points || cachedCount != Points.Count)
		{
			drawn = (from x in Points
				where x.Value > 0.0 && !double.IsNaN(x.Value)
				orderby x.Time
				select x).ToList();
			cachedInput = Points;
			cachedCount = Points.Count;
		}
		List<PointValue> p = drawn;
		if (p.Count < 2)
		{
			if (p.Count == 1)
			{
				dc.DrawEllipse(brush, null, new Point(left + pw / 2.0, top + ph / 2.0), 3.0, 3.0);
			}
			if (!Mini)
			{
				Label(dc, "داده\u0654 نمودار در دسترس نیست", actualWidth / 2.0 - 80.0, actualHeight / 2.0 - 10.0, Theme.Muted, 13.0);
			}
			return;
		}
		double min = p.Min((PointValue x) => x.Value);
		double num3 = p.Max((PointValue x) => x.Value);
		double span = num3 - min;
		if (span < 1E-08)
		{
			span = Math.Max(1.0, num3 * 0.001);
		}
		long first = p[0].Time.Ticks;
		long elapsed = p[p.Count - 1].Time.Ticks - first;
		Func<int, double> fraction = (int num10) => (elapsed <= 0) ? ((double)num10 / (double)(p.Count - 1)) : ((double)(p[num10].Time.Ticks - first) / (double)elapsed);
		Func<int, Point> func = (int num10) => new Point(left + pw * fraction(num10), top + ph - (p[num10].Value - min) / span * ph);
		StreamGeometry streamGeometry = new StreamGeometry();
		using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
		{
			streamGeometryContext.BeginFigure(func(0), isFilled: false, isClosed: false);
			for (int num4 = 1; num4 < p.Count; num4++)
			{
				streamGeometryContext.LineTo(func(num4), isStroked: true, isSmoothJoin: false);
			}
		}
		streamGeometry.Freeze();
		if (!Mini)
		{
			StreamGeometry streamGeometry2 = new StreamGeometry();
			using (StreamGeometryContext streamGeometryContext2 = streamGeometry2.Open())
			{
				streamGeometryContext2.BeginFigure(new Point(left, top + ph), isFilled: true, isClosed: true);
				streamGeometryContext2.LineTo(func(0), isStroked: true, isSmoothJoin: false);
				for (int num5 = 1; num5 < p.Count; num5++)
				{
					streamGeometryContext2.LineTo(func(num5), isStroked: true, isSmoothJoin: false);
				}
				streamGeometryContext2.LineTo(new Point(left + pw, top + ph), isStroked: true, isSmoothJoin: false);
			}
			streamGeometry2.Freeze();
			LinearGradientBrush brush2 = new LinearGradientBrush(ColorFrom(Color, 75), ColorFrom(Color, 0), 90.0);
			dc.DrawGeometry(brush2, null, streamGeometry2);
			for (int num6 = 0; num6 < 5; num6++)
			{
				double v = num3 - span * (double)num6 / 4.0;
				Label(dc, Format(v), left + pw + 7.0, top + ph * (double)num6 / 4.0 - 7.0, Theme.Muted, 10.0);
			}
			bool timeOnly = elapsed < 1728000000000L;
			Label(dc, AxisLabel(p[0].Time, timeOnly), left, top + ph + 6.0, Theme.Muted, 10.0);
			Label(dc, AxisLabel(p[p.Count / 2].Time, timeOnly), left + pw / 2.0 - 15.0, top + ph + 6.0, Theme.Muted, 10.0);
			Label(dc, AxisLabel(p[p.Count - 1].Time, timeOnly), left + pw - 30.0, top + ph + 6.0, Theme.Muted, 10.0);
		}
		if (Neon)
		{
			var array = new[]
			{
				new
				{
					A = (byte)22,
					W = (Mini ? 8.0 : 15.0)
				},
				new
				{
					A = (byte)42,
					W = (Mini ? 5.5 : 9.0)
				},
				new
				{
					A = (byte)85,
					W = (Mini ? 3.2 : 5.0)
				}
			};
			foreach (var anon in array)
			{
				Pen pen3 = new Pen(new SolidColorBrush(ColorFrom(Color, anon.A)), anon.W);
				pen3.LineJoin = PenLineJoin.Round;
				dc.DrawGeometry(null, pen3, streamGeometry);
			}
		}
		dc.DrawGeometry(null, pen, streamGeometry);
		if (!Mini && hoverIndex >= 0 && hoverIndex < p.Count)
		{
			int num8 = hoverIndex;
			Point center = func(num8);
			dc.DrawLine(new Pen(Theme.B(Theme.Muted), 1.0), new Point(center.X, top), new Point(center.X, top + ph));
			dc.DrawEllipse(brush, null, center, 4.0, 4.0);
			string s = Format(p[num8].Value) + "  ·  " + DateLabel(p[num8].Time, withTime: true);
			double num9 = Math.Max(2.0, Math.Min(actualWidth - 224.0, center.X - 108.0));
			dc.DrawRoundedRectangle(Theme.B(Theme.Raised), null, new Rect(num9, 1.0, 220.0, 23.0), 5.0, 5.0);
			Label(dc, s, num9 + 5.0, 5.0, Theme.Text, 10.0);
		}
	}

	private void RenderModern(DrawingContext dc)
	{
		double actualWidth = base.ActualWidth;
		double actualHeight = base.ActualHeight;
		if (actualWidth < 20.0 || actualHeight < 45.0)
		{
			return;
		}
		if (cachedInput != Points || cachedCount != Points.Count)
		{
			drawn = (from x in Points
				where x.Value > 0.0 && !double.IsNaN(x.Value) && !double.IsInfinity(x.Value)
				orderby x.Time
				select x).ToList();
			cachedInput = Points;
			cachedCount = Points.Count;
		}
		List<PointValue> p = drawn;
		double left = ChartTimeline.Inset;
		double right = actualWidth - ChartTimeline.Inset;
		double top = 12.0;
		double bottom = actualHeight - 34.0;
		if (p.Count < 2)
		{
			Label(dc, "داده\u0654 نمودار در دسترس نیست", Math.Max(4.0, actualWidth / 2.0 - 80.0), actualHeight / 2.0 - 8.0, MarketVisuals.Subtle, 13.0);
			return;
		}
		double min = p.Min((PointValue x) => x.Value);
		double num = p.Max((PointValue x) => x.Value);
		double range = num - min;
		if (range < 1E-06)
		{
			range = Math.Max(1.0, num * 0.001);
		}
		long first = p[0].Time.Ticks;
		long elapsed = p[p.Count - 1].Time.Ticks - first;
		Func<int, Point> func = (int i) => new Point(left + (right - left) * ((elapsed > 0) ? ((double)(p[i].Time.Ticks - first) / (double)elapsed) : ((double)i / (double)(p.Count - 1))), bottom - (bottom - top) * (p[i].Value - min) / range);
		StreamGeometry streamGeometry = new StreamGeometry();
		using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
		{
			streamGeometryContext.BeginFigure(func(0), isFilled: false, isClosed: false);
			for (int num2 = 1; num2 < p.Count - 1; num2++)
			{
				Point point = func(num2);
				Point point2 = func(num2 + 1);
				streamGeometryContext.QuadraticBezierTo(point, new Point((point.X + point2.X) / 2.0, (point.Y + point2.Y) / 2.0), isStroked: true, isSmoothJoin: false);
			}
			streamGeometryContext.LineTo(func(p.Count - 1), isStroked: true, isSmoothJoin: false);
		}
		streamGeometry.Freeze();
		StreamGeometry streamGeometry2 = new StreamGeometry();
		using (StreamGeometryContext streamGeometryContext2 = streamGeometry2.Open())
		{
			streamGeometryContext2.BeginFigure(new Point(left, bottom), isFilled: true, isClosed: true);
			streamGeometryContext2.LineTo(func(0), isStroked: true, isSmoothJoin: false);
			for (int num3 = 1; num3 < p.Count - 1; num3++)
			{
				Point point3 = func(num3);
				Point point4 = func(num3 + 1);
				streamGeometryContext2.QuadraticBezierTo(point3, new Point((point3.X + point4.X) / 2.0, (point3.Y + point4.Y) / 2.0), isStroked: true, isSmoothJoin: false);
			}
			streamGeometryContext2.LineTo(func(p.Count - 1), isStroked: true, isSmoothJoin: false);
			streamGeometryContext2.LineTo(new Point(right, bottom), isStroked: true, isSmoothJoin: false);
		}
		streamGeometry2.Freeze();
		dc.DrawGeometry(new LinearGradientBrush(ColorFrom(Color, 62), ColorFrom(Color, 0), 90.0), null, streamGeometry2);
		Pen pen = new Pen(Theme.B(Color), 2.2);
		pen.LineJoin = PenLineJoin.Round;
		Pen pen2 = pen;
		dc.DrawGeometry(null, pen2, streamGeometry);
		bool timeOnly = elapsed < 1728000000000L;
		int num4 = ((actualWidth < 350.0) ? 3 : 6);
		for (int num5 = 0; num5 < num4; num5++)
		{
			int index = ChartTimeline.Nearest(p, (double)num5 / (double)(num4 - 1));
			string textToFormat = AxisLabel(p[index].Time, timeOnly);
			double num6 = left + (right - left) * (double)num5 / (double)(num4 - 1);
			FormattedText formattedText = new FormattedText(textToFormat, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface("Segoe UI"), 12.0, Theme.B(MarketVisuals.Subtle), 1.0);
			dc.DrawText(formattedText, new Point(Math.Max(2.0, Math.Min(actualWidth - formattedText.Width - 2.0, num6 - formattedText.Width / 2.0)), bottom + 10.0));
		}
		if (hoverIndex >= 0 && hoverIndex < p.Count)
		{
			Point center = func(hoverIndex);
			dc.DrawLine(new Pen(Theme.B(MarketVisuals.Subtle), 0.8), new Point(center.X, top), new Point(center.X, bottom));
			dc.DrawEllipse(Theme.B(Color), null, center, 4.0, 4.0);
		}
	}

	private static Color ColorFrom(string c, byte a)
	{
		Color result = (Color)ColorConverter.ConvertFromString(c);
		result.A = a;
		return result;
	}

	private static string FaDigits(string s)
	{
		for (int i = 0; i < 10; i++)
		{
			s = s.Replace((char)(48 + i), (char)(1776 + i));
		}
		return s;
	}

	private static string AxisLabel(DateTime time, bool timeOnly)
	{
		if (timeOnly)
		{
			string text = time.ToString("HH:mm", CultureInfo.InvariantCulture);
			if (!Appearance.English)
			{
				return FaDigits(text);
			}
			return text;
		}
		return DateLabel(time, withTime: false);
	}

	public static string DateLabel(DateTime time, bool withTime)
	{
		if (Appearance.English)
		{
			return time.ToString(withTime ? "yyyy-MM-dd HH:mm" : "MM/dd", CultureInfo.InvariantCulture);
		}
		PersianCalendar persianCalendar = new PersianCalendar();
		string text = (withTime ? string.Format(CultureInfo.InvariantCulture, "{0:0000}/{1:00}/{2:00}", persianCalendar.GetYear(time), persianCalendar.GetMonth(time), persianCalendar.GetDayOfMonth(time)) : string.Format(CultureInfo.InvariantCulture, "{0:00}/{1:00}", persianCalendar.GetMonth(time), persianCalendar.GetDayOfMonth(time)));
		return FaDigits(withTime ? (text + " " + time.ToString("HH:mm", CultureInfo.InvariantCulture)) : text);
	}

	public static string Format(double v)
	{
		return Appearance.Number(v.ToString((v >= 1000.0) ? "N0" : ((v >= 10.0) ? "N2" : "N4"), CultureInfo.InvariantCulture));
	}

	private static void Label(DrawingContext dc, string s, double x, double y, string color, double size)
	{
		FormattedText formattedText = new FormattedText(Appearance.L(s), CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface("Segoe UI"), size, Theme.B(color), 1.0);
		dc.DrawText(formattedText, new Point(x, y));
	}
}
