using System.Reflection;
using Microsoft.Win32;

namespace ChandDesk;

public static class Startup
{
	private const string Key = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";

	public static bool Enabled()
	{
		try
		{
			using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run");
			return registryKey != null && registryKey.GetValue("ChandDesktop") != null;
		}
		catch
		{
			return false;
		}
	}

	public static void Set(bool enabled)
	{
		using RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run");
		if (enabled)
		{
			registryKey.SetValue("ChandDesktop", "\"" + Assembly.GetEntryAssembly().Location + "\" --startup");
		}
		else
		{
			registryKey.DeleteValue("ChandDesktop", throwOnMissingValue: false);
		}
	}
}
