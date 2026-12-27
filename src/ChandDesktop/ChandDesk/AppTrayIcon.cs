using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace ChandDesk;

public sealed class AppTrayIcon : IDisposable
{
	private readonly NotifyIcon icon;

	private readonly FadingTrayMenu menu;

	private readonly Icon image;

	public AppTrayIcon(MainWindow app)
	{
		using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("ChandIcon"))
		{
			using Icon icon = new Icon(stream);
			image = (Icon)icon.Clone();
		}
		menu = new FadingTrayMenu();
		ToolStripItem open = menu.Items.Add("", null, delegate
		{
			app.OpenDashboard();
		});
		ToolStripItem alerts = menu.Items.Add("", null, delegate
		{
			app.ShowRecentAlerts();
		});
		ToolStripItem exit = menu.Items.Add("", null, delegate
		{
			app.ExitApp();
		});
		menu.Opening += delegate
		{
			open.Text = Appearance.L("نمایش برنامه");
			alerts.Text = Appearance.L("هشدارهای اخیر");
			exit.Text = Appearance.L("خروج");
		};
		this.icon = new NotifyIcon
		{
			Icon = image,
			Text = "Chand Desktop",
			ContextMenuStrip = menu
		};
		this.icon.MouseClick += delegate(object s, MouseEventArgs e)
		{
			if (e.Button == MouseButtons.Left)
			{
				app.OpenDashboard();
			}
		};
		this.icon.BalloonTipClicked += delegate
		{
			app.ShowRecentAlerts();
		};
		this.icon.Visible = true;
	}

	public void Notify(List<PriceAlert> alerts)
	{
		if (alerts.Count != 0)
		{
			string text = string.Join("  |  ", from a in alerts.Take(4)
				select a.Summary());
			if (alerts.Count > 4)
			{
				text = text + "  ·  " + Appearance.Digits("+" + (alerts.Count - 4));
			}
			if (text.Length > 240)
			{
				text = text.Substring(0, 240);
			}
			icon.ShowBalloonTip(5000, Appearance.L("هشدار تغییر ناگهانی قیمت"), text, ToolTipIcon.Warning);
		}
	}

	public void Dispose()
	{
		icon.Visible = false;
		icon.Dispose();
		menu.Dispose();
		image.Dispose();
	}
}
