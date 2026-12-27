using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace ChandDesk;

public static class WindowCaption
{
	[DllImport("user32.dll")]
	private static extern int GetWindowLong(IntPtr hwnd, int index);

	[DllImport("user32.dll")]
	private static extern int SetWindowLong(IntPtr hwnd, int index, int value);

	[DllImport("user32.dll")]
	private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);

	public static void HideIcon(Window window)
	{
		IntPtr handle = new WindowInteropHelper(window).Handle;
		if (!(handle == IntPtr.Zero))
		{
			SetWindowLong(handle, -20, GetWindowLong(handle, -20) | 1);
			SetWindowPos(handle, IntPtr.Zero, 0, 0, 0, 0, 39u);
		}
	}
}
