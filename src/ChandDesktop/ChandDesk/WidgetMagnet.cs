using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace ChandDesk;

public static class WidgetMagnet
{
	public struct Rect
	{
		public int Left;

		public int Top;

		public int Right;

		public int Bottom;

		public int Width => Right - Left;

		public int Height => Bottom - Top;

		public void Move(int x, int y)
		{
			int width = Width;
			int height = Height;
			Left = x;
			Top = y;
			Right = x + width;
			Bottom = y + height;
		}
	}

	public struct Choice
	{
		public Rect Position;

		public int Index;

		public bool Vertical;

		public double Score;
	}

	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
	private struct MonitorInfo
	{
		public int Size;

		public Rect Monitor;

		public Rect Work;

		public uint Flags;
	}

	[DllImport("user32.dll")]
	private static extern bool GetWindowRect(IntPtr hwnd, out Rect rect);

	[DllImport("user32.dll")]
	private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);

	[DllImport("user32.dll")]
	private static extern IntPtr MonitorFromRect(ref Rect rect, uint flags);

	[DllImport("user32.dll", CharSet = CharSet.Auto)]
	private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);

	[DllImport("user32.dll")]
	private static extern uint GetDpiForWindow(IntPtr hwnd);

	private static IntPtr Handle(Window w)
	{
		return new WindowInteropHelper(w).Handle;
	}

	public static double Scale(Window w)
	{
		try
		{
			uint dpiForWindow = GetDpiForWindow(Handle(w));
			return (dpiForWindow != 0) ? ((double)dpiForWindow / 96.0) : 1.0;
		}
		catch
		{
			return 1.0;
		}
	}

	public static bool Bounds(Window w, out Rect r)
	{
		r = default(Rect);
		IntPtr intPtr = Handle(w);
		if (intPtr != IntPtr.Zero)
		{
			return GetWindowRect(intPtr, out r);
		}
		return false;
	}

	private static Rect Work(Rect r)
	{
		IntPtr monitor = MonitorFromRect(ref r, 2u);
		MonitorInfo info = new MonitorInfo
		{
			Size = Marshal.SizeOf(typeof(MonitorInfo))
		};
		if (!GetMonitorInfo(monitor, ref info))
		{
			return r;
		}
		return info.Work;
	}

	private static int Gap(int a, int b, int c, int d)
	{
		return Math.Max(0, Math.Max(c - b, a - d));
	}

	public static Choice? Choose(Rect r, Rect[] neighbors, double scale)
	{
		int num = (int)Math.Round(6.0 * scale);
		double num2 = 48.0 * scale;
		double num3 = 72.0 * scale;
		Choice? result = null;
		for (int i = 0; i < neighbors.Length; i++)
		{
			Rect rect = neighbors[i];
			int[][] array = new int[4][]
			{
				new int[2]
				{
					rect.Left - num - r.Width,
					rect.Top
				},
				new int[2]
				{
					rect.Right + num,
					rect.Top
				},
				new int[2]
				{
					rect.Left,
					rect.Top - num - r.Height
				},
				new int[2]
				{
					rect.Left,
					rect.Bottom + num
				}
			};
			for (int j = 0; j < 4; j++)
			{
				bool flag = j >= 2;
				int num4 = array[j][0];
				int num5 = array[j][1];
				double num6 = Math.Abs((double)r.Left - (double)num4);
				double num7 = Math.Abs((double)r.Top - (double)num5);
				if (!((flag ? num7 : num6) > num2) && !((flag ? num6 : num7) > num3))
				{
					double num8 = num6 * num6 + num7 * num7;
					if (!result.HasValue || num8 < result.Value.Score)
					{
						Rect position = r;
						position.Move(num4, num5);
						result = new Choice
						{
							Position = position,
							Index = i,
							Vertical = flag,
							Score = num8
						};
					}
				}
			}
		}
		return result;
	}

	public static void Snap(SquareWidget self, ref Rect r, IEnumerable<SquareWidget> windows)
	{
		List<Rect> list = new List<Rect>();
		foreach (SquareWidget window in windows)
		{
			if (window != self && Bounds(window, out var r2))
			{
				list.Add(r2);
			}
		}
		Choice? choice = Choose(r, list.ToArray(), Scale(self));
		if (choice.HasValue)
		{
			Rect position = choice.Value.Position;
			Rect rect = Work(position);
			if (position.Left >= rect.Left && position.Right <= rect.Right && position.Top >= rect.Top && position.Bottom <= rect.Bottom)
			{
				r = position;
			}
		}
	}

	public static int[] RowPositions(int[] widths, int anchor, int anchorLeft, int gap, int workLeft, int workRight)
	{
		if (widths == null || widths.Length == 0 || anchor < 0 || anchor >= widths.Length || gap < 0 || widths.Any((int w) => w <= 0))
		{
			return null;
		}
		int num = widths.Sum() + gap * (widths.Length - 1);
		if (num > workRight - workLeft)
		{
			return null;
		}
		int num2 = anchorLeft;
		for (int num3 = 0; num3 < anchor; num3++)
		{
			num2 -= widths[num3] + gap;
		}
		num2 = Math.Max(workLeft, Math.Min(workRight - num, num2));
		int[] array = new int[widths.Length];
		for (int num4 = 0; num4 < widths.Length; num4++)
		{
			array[num4] = num2;
			num2 += widths[num4] + gap;
		}
		return array;
	}

	public static void Finish(SquareWidget self, IEnumerable<SquareWidget> all, bool newWidget = false)
	{
		List<SquareWidget> list = all.Where((SquareWidget w) => w != self).ToList();
		if (!Bounds(self, out var r))
		{
			return;
		}
		List<SquareWidget> valid = new List<SquareWidget>();
		List<Rect> rects = new List<Rect>();
		foreach (SquareWidget item in list)
		{
			if (Bounds(item, out var r2))
			{
				valid.Add(item);
				rects.Add(r2);
			}
		}
		if (valid.Count == 0)
		{
			return;
		}
		double num = Scale(self);
		Choice? choice = Choose(r, rects.ToArray(), num);
		int num2 = ((!newWidget) ? (choice.HasValue ? choice.Value.Index : (-1)) : 0);
		if (num2 < 0)
		{
			return;
		}
		bool vertical = !newWidget && choice.Value.Vertical;
		SquareWidget near = valid[num2];
		Rect r3 = rects[num2];
		List<int> list2 = new List<int>();
		list2.Add(num2);
		List<int> list3 = list2;
		int tolerance = (int)Math.Ceiling(36.0 * num);
		int num3 = (int)Math.Ceiling(4.0 * num);
		bool flag;
		do
		{
			flag = false;
			for (int num4 = 0; num4 < valid.Count; num4++)
			{
				if (!list3.Contains(num4))
				{
					Rect v = rects[num4];
					if (Math.Abs(vertical ? (v.Left - r3.Left) : (v.Top - r3.Top)) <= num3 && list3.Any((int j) => (!vertical) ? (Gap(v.Left, v.Right, rects[j].Left, rects[j].Right) <= tolerance) : (Gap(v.Top, v.Bottom, rects[j].Top, rects[j].Bottom) <= tolerance)))
					{
						list3.Add(num4);
						flag = true;
					}
				}
			}
		}
		while (flag);
		int num5 = (int)Math.Round(6.0 * num);
		Rect rect = Work(r3);
		if (newWidget)
		{
			r.Move(r3.Right + num5, r3.Top);
			if (r.Right > rect.Right)
			{
				r.Move(r3.Left - num5 - r.Width, r3.Top);
			}
		}
		var list4 = list3.Select((int i) => new
		{
			Window = valid[i],
			Rect = rects[i]
		}).ToList();
		list4.Add(new
		{
			Window = self,
			Rect = r
		});
		list4 = list4.OrderBy(e => (!vertical) ? ((long)e.Rect.Left + (long)e.Rect.Right) : ((long)e.Rect.Top + (long)e.Rect.Bottom)).ToList();
		int anchor = list4.FindIndex(e => e.Window == near);
		int[] array = RowPositions(list4.Select(e => (!vertical) ? e.Rect.Width : e.Rect.Height).ToArray(), anchor, vertical ? r3.Top : r3.Left, num5, vertical ? rect.Top : rect.Left, vertical ? rect.Bottom : rect.Right);
		if (array == null)
		{
			return;
		}
		int num6 = (vertical ? Math.Max(rect.Left, Math.Min(rect.Right - list4.Max(e => e.Rect.Width), r3.Left)) : Math.Max(rect.Top, Math.Min(rect.Bottom - list4.Max(e => e.Rect.Height), r3.Top)));
		for (int num7 = 0; num7 < list4.Count; num7++)
		{
			SetWindowPos(Handle(list4[num7].Window), IntPtr.Zero, vertical ? num6 : array[num7], vertical ? array[num7] : num6, 0, 0, 21u);
		}
		foreach (var item2 in list4)
		{
			item2.Window.RememberPosition();
		}
	}
}
