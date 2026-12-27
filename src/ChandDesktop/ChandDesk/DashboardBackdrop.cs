using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;

namespace ChandDesk;

public partial class MainWindow
{
	private bool? backdropLight;
	private bool hasBackdrop;

	private void UpdateBackdrop()
	{
		if (root == null) return;
		IntPtr handle = new WindowInteropHelper(this).Handle;
		if (handle != IntPtr.Zero && backdropLight != Theme.Light)
		{
			backdropLight = Theme.Light;
			hasBackdrop = DashboardBackdrop.TryEnable(handle, Theme.Light);
		}

		// Apply opacity only once, to the gradient. Cards, text and controls stay solid.
		Brush surface = MarketVisuals.Background;
		surface.Opacity = hasBackdrop && !SystemParameters.HighContrast ? 0.88 : 1;
		surface.Freeze();
		root.Background = surface;
	}
}

internal static class DashboardBackdrop
{
	private const int UseImmersiveDarkMode = 20;
	private const int SystemBackdropType = 38;
	private const int TransientWindow = 3; // DWMSBT_TRANSIENTWINDOW (Desktop Acrylic)
	private const int WindowAccentPolicy = 19;
	private const int BlurBehind = 3;

	[StructLayout(LayoutKind.Sequential)]
	private struct AccentPolicy
	{
		internal int State, Flags, GradientColor, AnimationId;
	}

	[StructLayout(LayoutKind.Sequential)]
	private struct AttributeData
	{
		internal int Attribute;
		internal IntPtr Data;
		internal UIntPtr Size;
	}

	[DllImport("dwmapi.dll")]
	private static extern int DwmIsCompositionEnabled(out bool enabled);

	[DllImport("dwmapi.dll")]
	private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

	[DllImport("user32.dll", ExactSpelling = true)]
	private static extern bool SetWindowCompositionAttribute(IntPtr hwnd, ref AttributeData data);

	internal static bool TryEnable(IntPtr hwnd, bool light)
	{
		try
		{
			if (SystemParameters.HighContrast || DwmIsCompositionEnabled(out bool enabled) != 0 || !enabled)
				return false;
			using (var settings = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
			{
				if (settings?.GetValue("EnableTransparency") is int pref && pref == 0)
					return false;
			}
			int dark = light ? 0 : 1;
			DwmSetWindowAttribute(hwnd, UseImmersiveDarkMode, ref dark, sizeof(int));
			int material = TransientWindow;
			if (DwmSetWindowAttribute(hwnd, SystemBackdropType, ref material, sizeof(int)) == 0)
				return true;

			// Windows 10 and Windows 11 prior to 22H2 use the older composition API.
			using (var os = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
			{
				if (!int.TryParse(os?.GetValue("CurrentBuildNumber") as string, out int build) || build < 10240)
					return false;
			}
			int size = Marshal.SizeOf(typeof(AccentPolicy));
			var buffer = Marshal.AllocHGlobal(size);
			try
			{
				Marshal.StructureToPtr(new AccentPolicy { State = BlurBehind }, buffer, false);
				var data = new AttributeData { Attribute = WindowAccentPolicy, Data = buffer, Size = (UIntPtr)(uint)size };
				return SetWindowCompositionAttribute(hwnd, ref data);
			}
			finally { Marshal.FreeHGlobal(buffer); }
		}
		catch (Exception ex) when (ex is EntryPointNotFoundException || ex is DllNotFoundException ||
			ex is System.Security.SecurityException || ex is UnauthorizedAccessException || ex is System.IO.IOException)
		{
			return false;
		}
	}
}
