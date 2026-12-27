using System;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

namespace ChandSetup;

internal class Wizard : Form
{
	private bool remove;

	private bool english;

	private CheckBox startup;

	private CheckBox desktop;

	private CheckBox launch;

	private Button go;

	private Button cancel;

	private Label info;

	private Label title;

	private ComboBox language;

	public Wizard(bool remove)
	{
		this.remove = remove;
		base.AutoScaleMode = AutoScaleMode.Dpi;
		Font = new Font("Segoe UI", 14f, FontStyle.Regular);
		Text = (remove ? "حذف چند" : "نصب چند برای ویندوز");
		base.ClientSize = new Size(680, 430);
		base.FormBorderStyle = FormBorderStyle.FixedDialog;
		base.MaximizeBox = false;
		base.StartPosition = FormStartPosition.CenterScreen;
		RightToLeft = RightToLeft.Yes;
		RightToLeftLayout = true;
		BackColor = Color.FromArgb(246, 248, 251);
		try
		{
			base.Icon = Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
		}
		catch
		{
		}
		title = new Label
		{
			Text = (remove ? "حذف چند دسکتاپ" : "نصب چند دسکتاپ"),
			Font = new Font("Segoe UI", 24f, FontStyle.Bold),
			AutoSize = true,
			Location = new Point(32, 22),
			ForeColor = Color.FromArgb(30, 48, 68)
		};
		base.Controls.Add(title);
		info = new Label
		{
			Text = (remove ? "برنامه حذف می\u200cشود. تنظیمات شخصی حفظ خواهند شد." : "نصب برای حساب کاربری فعلی ویندوز انجام می\u200cشود."),
			Font = new Font("Segoe UI", 14f),
			AutoSize = true,
			Location = new Point(32, 88)
		};
		base.Controls.Add(info);
		startup = new CheckBox
		{
			Text = "اجرای خودکار هنگام ورود به ویندوز",
			Checked = true,
			AutoSize = true,
			Location = new Point(34, 137)
		};
		desktop = new CheckBox
		{
			Text = "ساخت میانبر روی دسکتاپ",
			Checked = true,
			AutoSize = true,
			Location = new Point(34, 180)
		};
		launch = new CheckBox
		{
			Text = "اجرای برنامه پس از نصب",
			Checked = true,
			AutoSize = true,
			Location = new Point(34, 223)
		};
		if (!remove)
		{
			base.Controls.Add(startup);
			base.Controls.Add(desktop);
			base.Controls.Add(launch);
		}
		language = new ComboBox
		{
			DropDownStyle = ComboBoxStyle.DropDownList,
			Size = new Size(175, 38),
			Location = new Point(34, 273)
		};
		language.Items.Add("فارسی");
		language.Items.Add("English");
		go = new Button
		{
			Text = (remove ? "حذف برنامه" : "نصب برنامه"),
			Size = new Size(170, 50),
			Location = new Point(32, 352),
			BackColor = Color.FromArgb(34, 110, 94),
			ForeColor = Color.White,
			FlatStyle = FlatStyle.Flat
		};
		cancel = new Button
		{
			Text = "انصراف",
			Size = new Size(120, 50),
			Location = new Point(218, 352)
		};
		base.Controls.Add(go);
		base.Controls.Add(cancel);
		cancel.Click += delegate
		{
			Close();
		};
		go.Click += delegate
		{
			Execute();
		};
		base.AcceptButton = go;
		base.CancelButton = cancel;
		base.Controls.Add(language);
		language.SelectedIndex = 0;
		language.SelectedIndexChanged += delegate
		{
			SetLanguage(language.SelectedIndex == 1);
		};
	}

	private void SetLanguage(bool en)
	{
		english = en;
		RightToLeft = ((!en) ? RightToLeft.Yes : RightToLeft.No);
		RightToLeftLayout = !en;
		Text = ((!en) ? (remove ? "حذف چند" : "نصب چند برای ویندوز") : (remove ? "Uninstall Chand" : "Install Chand for Windows"));
		title.Text = ((!en) ? (remove ? "حذف چند دسکتاپ" : "نصب چند دسکتاپ") : (remove ? "Uninstall Chand Desktop" : "Install Chand Desktop"));
		info.Text = ((!en) ? (remove ? "برنامه حذف می\u200cشود. تنظیمات شخصی حفظ خواهند شد." : "نصب برای حساب کاربری فعلی ویندوز انجام می\u200cشود.") : (remove ? "The app will be removed. Your settings will be kept." : "Install for the current Windows account."));
		startup.Text = (en ? "Start when I sign in to Windows" : "اجرای خودکار هنگام ورود به ویندوز");
		desktop.Text = (en ? "Create a desktop shortcut" : "ساخت میانبر روی دسکتاپ");
		launch.Text = (en ? "Launch after installation" : "اجرای برنامه پس از نصب");
		go.Text = ((!en) ? (remove ? "حذف برنامه" : "نصب برنامه") : (remove ? "Uninstall" : "Install"));
		cancel.Text = (en ? "Cancel" : "انصراف");
	}

	private string ErrorText(string message)
	{
		if (!english)
		{
			return message;
		}
		if (message.Contains("ابتدا با گزینه خروج"))
		{
			return "Exit Chand completely using the Exit command first.";
		}
		if (message.Contains("فایل برنامه"))
		{
			return "The application payload is missing.";
		}
		return message;
	}

	private void Execute()
	{
		try
		{
			go.Enabled = false;
			if (remove)
			{
				Setup.Remove();
				MessageBox.Show(english ? "Chand was removed." : "برنامه حذف شد.", "Chand", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
			}
			else
			{
				Setup.Install(startup.Checked, desktop.Checked);
				Setup.InitialLanguage(english);
				if (launch.Checked)
				{
					ProcessStartInfo processStartInfo = new ProcessStartInfo(Setup.App);
					processStartInfo.UseShellExecute = true;
					Process.Start(processStartInfo);
				}
				MessageBox.Show(english ? "Installation completed." : "نصب با موفقیت انجام شد.", "Chand", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
			}
			Close();
		}
		catch (Exception ex)
		{
			MessageBox.Show(ErrorText(ex.Message), "Chand", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
			go.Enabled = true;
		}
	}
}
