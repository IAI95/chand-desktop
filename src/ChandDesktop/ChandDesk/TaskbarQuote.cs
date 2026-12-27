using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ChandDesk;

public sealed class TaskbarQuote : IDisposable
{
	private readonly MainWindow app;

	public readonly string Id;

	private NotifyIcon icon;

	private ContextMenuStrip menu;

	private Icon image;

	private string imageKey;

	private bool closed;

	public event EventHandler Closed;

	[DllImport("user32.dll")]
	private static extern bool DestroyIcon(IntPtr handle);

	public TaskbarQuote(MainWindow app, string id)
	{
		TaskbarQuote taskbarQuote = this;
		this.app = app;
		Id = id;
		menu = new FadingTrayMenu();
		ToolStripItemCollection items = menu.Items;
		EventHandler onClick = delegate
		{
			app.OpenDashboard();
		};
		items.Add("", null, onClick).Name = "dashboard";
		menu.Items.Add("", null, delegate
		{
			app.OpenWidget(id);
		}).Name = "widget";
		menu.Items.Add("", null, delegate
		{
			app.ConfigureTrend(id);
		}).Name = "trend";
		menu.Items.Add(new ToolStripSeparator());
		menu.Items.Add("", null, delegate
		{
			Close();
		}).Name = "remove";
		menu.Items.Add("", null, delegate
		{
			app.ExitApp();
		}).Name = "exit";
		menu.Opening += delegate
		{
			LocalizeMenu();
		};
		icon = new NotifyIcon
		{
			ContextMenuStrip = menu
		};
		icon.DoubleClick += delegate
		{
			app.OpenDashboard();
		};
		RefreshDisplay();
	}

	private void LocalizeMenu()
	{
		menu.Items["dashboard"].Text = Appearance.L("نمایش برنامه");
		menu.Items["widget"].Text = Appearance.L("ساخت ویجت");
		menu.Items["trend"].Text = Appearance.L("تنظیم رنگ روند");
		menu.Items["remove"].Text = Appearance.L("حذف از کنار ساعت");
		menu.Items["exit"].Text = Appearance.L("خروج");
	}

	public static string Short(double n)
	{
		if (n >= 1000000000000.0)
		{
			return (n / 1000000000000.0).ToString("0.#", CultureInfo.InvariantCulture) + "T";
		}
		if (n >= 1000000000.0)
		{
			return (n / 1000000000.0).ToString("0.#", CultureInfo.InvariantCulture) + "B";
		}
		if (n >= 1000000.0)
		{
			return (n / 1000000.0).ToString("0.#", CultureInfo.InvariantCulture) + "M";
		}
		if (n >= 1000.0)
		{
			return (n / 1000.0).ToString("0.#", CultureInfo.InvariantCulture) + "K";
		}
		return n.ToString("0.##", CultureInfo.InvariantCulture);
	}

	public static Icon MakeIcon(string symbol, string color)
	{
		using Bitmap bitmap = new Bitmap(64, 64, PixelFormat.Format32bppArgb);
		using (Graphics graphics = Graphics.FromImage(bitmap))
		{
			graphics.SmoothingMode = SmoothingMode.AntiAlias;
			using GraphicsPath graphicsPath = new GraphicsPath();
			using FontFamily family = new FontFamily("Segoe UI Symbol");
			using StringFormat format = StringFormat.GenericTypographic;
			graphicsPath.AddString(string.IsNullOrEmpty(symbol) ? "?" : symbol, family, 1, 48f, new PointF(0f, 0f), format);
			RectangleF bounds = graphicsPath.GetBounds();
			if (bounds.Width > 0f && bounds.Height > 0f)
			{
				float num = Math.Min(53f / bounds.Width, 53f / bounds.Height);
				using (Matrix matrix = new Matrix())
				{
					matrix.Translate(32f, 32f);
					matrix.Scale(num, num);
					matrix.Translate(0f - bounds.X - bounds.Width / 2f, 0f - bounds.Y - bounds.Height / 2f);
					graphicsPath.Transform(matrix);
				}
				using (Pen pen = new Pen(Color.FromArgb(180, 20, 25, 30), 2.5f))
				{
					pen.LineJoin = LineJoin.Round;
					graphics.DrawPath(pen, graphicsPath);
				}
				using SolidBrush brush = new SolidBrush(ColorTranslator.FromHtml(color));
				graphics.FillPath(brush, graphicsPath);
			}
		}
		IntPtr hicon = bitmap.GetHicon();
		try
		{
			using Icon icon = Icon.FromHandle(hicon);
			return (Icon)icon.Clone();
		}
		finally
		{
			DestroyIcon(hicon);
		}
	}

	public void Show()
	{
		if (!closed)
		{
			icon.Visible = true;
		}
	}

	public void RefreshDisplay()
	{
		if (closed)
		{
			return;
		}
		Asset asset = app.FindAsset(Id);
		if (asset != null)
		{
			string text = (asset.Price.HasValue ? Plot.Format(asset.Price.Value) : "—");
			string text2 = asset.Code + " · " + text + " " + Appearance.L("تومان") + " | Chand";
			if (text2.Length > 63)
			{
				text2 = text2.Substring(0, 63);
			}
			this.icon.Text = text2;
			string text3 = CurrencyGlyph.For(asset.Code, asset.Symbol);
			string text4 = app.TrendColor(asset, chart: false);
			string text5 = text3 + "|" + text4;
			if (text5 != imageKey)
			{
				Icon icon = MakeIcon(text3, text4);
				Icon icon2 = image;
				this.icon.Icon = icon;
				image = icon;
				imageKey = text5;
				icon2?.Dispose();
			}
		}
	}

	public void Close()
	{
		Dispose();
	}

	public void Dispose()
	{
		if (!closed)
		{
			closed = true;
			icon.Visible = false;
			icon.Dispose();
			menu.Dispose();
			if (image != null)
			{
				image.Dispose();
			}
			this.Closed?.Invoke(this, EventArgs.Empty);
		}
	}
}
