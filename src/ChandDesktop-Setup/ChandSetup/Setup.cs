using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ChandSetup;

internal static class Setup
{
	private const string RunKey = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";

	private const string UnKey = "Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\ChandDesktop";

	public static string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "ChandDesktop");

	public static string App = Path.Combine(Folder, "ChandDesktop.exe");

	public static string Uninstall = Path.Combine(Folder, "ChandUninstall.exe");

	public static string StartLink = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Chand Desktop.lnk");

	public static string DesktopLink = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Chand Desktop.lnk");

	[STAThread]
	private static void Main(string[] args)
	{
		Application.EnableVisualStyles();
		Application.SetCompatibleTextRenderingDefault(defaultValue: false);
		bool flag = Path.GetFileName(Assembly.GetExecutingAssembly().Location).Equals("ChandUninstall.exe", StringComparison.OrdinalIgnoreCase);
		if (args.Length > 0 && args[0] == "--remove")
		{
			if (args.Length > 1 && int.TryParse(args[1], out var result))
			{
				try
				{
					using Process process = Process.GetProcessById(result);
					process.WaitForExit(10000);
				}
				catch
				{
				}
			}
			Application.Run(new Wizard(remove: true));
			return;
		}
		if (flag)
		{
			string text = Path.Combine(Path.GetTempPath(), "ChandRemove-" + Guid.NewGuid().ToString("N") + ".exe");
			try
			{
				File.Copy(Assembly.GetExecutingAssembly().Location, text);
				ProcessStartInfo processStartInfo = new ProcessStartInfo(text, "--remove " + Process.GetCurrentProcess().Id);
				processStartInfo.UseShellExecute = true;
				Process.Start(processStartInfo);
				return;
			}
			catch (Exception ex)
			{
				MessageBox.Show(ex.Message, "Chand", MessageBoxButtons.OK, MessageBoxIcon.Hand);
				return;
			}
		}
		Application.Run(new Wizard(remove: false));
	}

	public static bool Running()
	{
		Process[] processesByName = Process.GetProcessesByName("ChandDesktop");
		int num = 0;
		if (num < processesByName.Length)
		{
			Process process = processesByName[num];
			process.Dispose();
			return true;
		}
		return false;
	}

	private static void Shortcut(string link, string target)
	{
		Type typeFromProgID = Type.GetTypeFromProgID("WScript.Shell");
		object obj = Activator.CreateInstance(typeFromProgID);
		object obj2 = typeFromProgID.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, obj, new object[1] { link });
		Type type = obj2.GetType();
		string[][] array = new string[3][]
		{
			new string[2] { "TargetPath", target },
			new string[2] { "WorkingDirectory", Folder },
			new string[2]
			{
				"IconLocation",
				target + ",0"
			}
		};
		foreach (string[] array2 in array)
		{
			type.InvokeMember(array2[0], BindingFlags.SetProperty, null, obj2, new object[1] { array2[1] });
		}
		type.InvokeMember("Save", BindingFlags.InvokeMethod, null, obj2, null);
		Marshal.FinalReleaseComObject(obj2);
		Marshal.FinalReleaseComObject(obj);
	}

	public static void Install(bool startup, bool desktop)
	{
		if (Running())
		{
			throw new Exception("ابتدا با گزینه خروج در برنامه چند را به\u200cطور کامل ببندید.");
		}
		Directory.CreateDirectory(Folder);
		using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("ChandApp"))
		{
			using FileStream destination = File.Create(App);
			if (stream == null)
			{
				throw new Exception("فایل برنامه در نصب\u200cکننده یافت نشد.");
			}
			stream.CopyTo(destination);
		}
		File.Copy(Assembly.GetExecutingAssembly().Location, Uninstall, overwrite: true);
		Shortcut(StartLink, App);
		if (desktop)
		{
			Shortcut(DesktopLink, App);
		}
		using (RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run"))
		{
			if (startup)
			{
				registryKey.SetValue("ChandDesktop", "\"" + App + "\" --startup");
			}
			else
			{
				registryKey.DeleteValue("ChandDesktop", throwOnMissingValue: false);
			}
		}
		using RegistryKey registryKey2 = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\ChandDesktop");
		registryKey2.SetValue("DisplayName", "Chand Desktop");
		registryKey2.SetValue("DisplayVersion", "1.2");
		registryKey2.SetValue("Publisher", "Chand Desktop");
		registryKey2.SetValue("InstallLocation", Folder);
		registryKey2.SetValue("DisplayIcon", App + ",0");
		registryKey2.SetValue("UninstallString", "\"" + Uninstall + "\"");
		registryKey2.SetValue("NoModify", 1, RegistryValueKind.DWord);
		registryKey2.SetValue("NoRepair", 1, RegistryValueKind.DWord);
	}

	public static void Remove()
	{
		if (Running())
		{
			throw new Exception("ابتدا با گزینه خروج در برنامه چند را به\u200cطور کامل ببندید.");
		}
		using (RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run"))
		{
			string text = Convert.ToString(registryKey.GetValue("ChandDesktop"));
			if (text.Contains(App))
			{
				registryKey.DeleteValue("ChandDesktop", throwOnMissingValue: false);
			}
		}
		Registry.CurrentUser.DeleteSubKeyTree("Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\ChandDesktop", throwOnMissingSubKey: false);
		string[] array = new string[4] { StartLink, DesktopLink, App, Uninstall };
		foreach (string path in array)
		{
			if (File.Exists(path))
			{
				File.Delete(path);
			}
		}
		if (Directory.Exists(Folder) && Directory.GetFileSystemEntries(Folder).Length == 0)
		{
			Directory.Delete(Folder);
		}
	}

	public static void InitialLanguage(bool english)
	{
		string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ChandDesk");
		string path = Path.Combine(text, "settings.json");
		if (!File.Exists(path))
		{
			Directory.CreateDirectory(text);
			File.WriteAllText(path, english ? "{\"Language\":\"en\",\"ThemeMode\":\"system\"}" : "{\"Language\":\"fa\",\"ThemeMode\":\"system\"}");
		}
	}
}
