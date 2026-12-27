using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using System.Windows.Threading;

namespace ChandDesk;

public partial class MainWindow : Window
{
	private sealed class HistoryResult
	{
		public List<PointValue> Points;

		public bool Observed;

		public bool AssumedPeg;

		public string Period;

		public string Provider;

		public string Note;

		public void Apply(Asset a)
		{
			a.History = Points;
			a.HistoryObserved = Observed;
			a.HistoryAssumedPeg = AssumedPeg;
			a.HistoryPeriod = Period;
			a.HistoryProvider = Provider;
			a.HistoryNote = Note;
		}
	}

	private List<Asset> assets = Data.Catalog();

	private Prefs prefs = Data.Load();

	private Asset selected;

	private string period = "1M";

	private bool busy;

	private bool historyBusy;

	private bool preview;

	private int generation;

	private Dictionary<string, DateTime> historyAttempts = new Dictionary<string, DateTime>();

	private DockPanel root;

	private StackPanel body;

	private TextBlock status;

	private TextBlock todayBanner;

	private DispatcherTimer timer;

	private DispatcherTimer appearanceTimer;

	private Dictionary<string, SquareWidget> widgets = new Dictionary<string, SquareWidget>();

	private bool exiting;

	private Dictionary<string, TaskbarQuote> taskbars = new Dictionary<string, TaskbarQuote>();

	private Style buttonStyle;

	private AppTrayIcon appTray;

	private readonly PriceAlertMonitor alertMonitor = new PriceAlertMonitor();

	private readonly List<PriceAlert> recentAlerts = new List<PriceAlert>();

	private Border heroPanel;

	private bool fadeHero;

	private bool cardDragActive;

	private bool renderPending;

	private Asset loadingAsset;

	private string loadingPeriod;

	private static readonly string[] periods = new string[8] { "1D", "1W", "1M", "3M", "1Y", "5Y", "10Y", "Max" };

	private Window detailWindow;

	private Grid detailHost;

	private bool detailClosing;

	private bool searchVisible;

	private string marketQuery = "";

	public IEnumerable<SquareWidget> WidgetWindows => widgets.Values;

	private static string WidgetKey(WidgetPrefs w)
	{
		List<string> list = (w.AssetIds ?? new List<string>()).Where((string x) => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();
		if (list.Count <= 1)
		{
			return "single:" + w.Id;
		}
		return "multi:" + string.Join("|", list);
	}

	public List<Asset> WidgetAssets(WidgetPrefs w)
	{
		List<string> list2;
		if (w.AssetIds == null || w.AssetIds.Count <= 1)
		{
			List<string> list = new List<string>();
			list.Add(w.Id);
			list2 = list;
		}
		else
		{
			list2 = w.AssetIds;
		}
		List<string> source = list2;
		return (from a in source.Distinct().Select(FindAsset)
			where a != null
			select a).ToList();
	}

	public MainWindow(bool demo, bool englishDemo = false, bool lightDemo = false)
	{
		if (demo)
		{
			prefs = new Prefs();
		}
		preview = demo;
		if (prefs.Widgets == null)
		{
			prefs.Widgets = new List<WidgetPrefs>();
		}
		if (prefs.Taskbar == null)
		{
			prefs.Taskbar = new List<string>();
		}
		if (prefs.Trends == null)
		{
			prefs.Trends = new Dictionary<string, TrendPalette>();
		}
		if (demo && englishDemo)
		{
			prefs.Language = "en";
			prefs.ThemeMode = "dark";
		}
		if (demo && lightDemo)
		{
			prefs.ThemeMode = "light";
			prefs.Watch = new List<string> { "USD-IRT", "EUR", "GOLD18", "BTC-IRT", "GBP", "CAD", "AED", "TRY" };
			if (englishDemo)
			{
				prefs.Language = "en";
			}
		}
		if (prefs.Watch == null || prefs.Watch.Count == 0)
		{
			prefs.Watch = new Prefs().Watch;
		}
		if (!prefs.UsdMigrated)
		{
			if (!prefs.Watch.Contains("USD-IRT"))
			{
				prefs.Watch.Insert(0, "USD-IRT");
			}
			prefs.UsdMigrated = true;
			if (!demo)
			{
				try
				{
					Data.Save(prefs);
				}
				catch
				{
				}
			}
		}
		if (!prefs.GoldMigrated)
		{
			if (!prefs.Watch.Contains("GOLD18"))
			{
				prefs.Watch.Add("GOLD18");
			}
			prefs.GoldMigrated = true;
			if (!demo)
			{
				try
				{
					Data.Save(prefs);
				}
				catch
				{
				}
			}
		}
		foreach (Asset asset in assets)
		{
			asset.Unit = "تومان";
		}
		Appearance.Apply(prefs);
		selected = assets.FirstOrDefault((Asset a) => a.Id == prefs.Watch[0]) ?? assets[0];
		base.Title = "Chand Desktop";
		base.Width = Math.Min(1240.0, SystemParameters.WorkArea.Width * 0.94);
		base.Height = Math.Min(720.0, SystemParameters.WorkArea.Height * 0.94);
		base.MinWidth = 740.0;
		base.MinHeight = 540.0;
		base.WindowStartupLocation = WindowStartupLocation.CenterScreen;
		base.WindowStyle = WindowStyle.None;
		WindowChrome.SetWindowChrome(this, new WindowChrome
		{
			CaptionHeight = HeaderHeight - 6.0,
			UseAeroCaptionButtons = false,
			ResizeBorderThickness = new Thickness(6.0),
			GlassFrameThickness = new Thickness(-1.0),
			CornerRadius = new CornerRadius(0.0)
		});
		base.Background = Brushes.Transparent;
		SourceInitialized += delegate { UpdateBackdrop(); };
		StateChanged += delegate { UpdateCaption(); };
		base.FontFamily = new FontFamily("Segoe UI");
		BuildStyle();
		Render();
		timer = new DispatcherTimer();
		timer.Tick += delegate
		{
			RequestRefresh();
		};
		SetTimer();
		appearanceTimer = new DispatcherTimer
		{
			Interval = TimeSpan.FromSeconds(5.0)
		};
		appearanceTimer.Tick += delegate
		{
			if (Appearance.Apply(prefs))
			{
				BuildStyle();
				Render();
			}
			if (todayBanner != null)
			{
				todayBanner.Text = MarketVisuals.Clock(DateTime.Now);
			}
		};
		appearanceTimer.Start();
		base.Loaded += async delegate
		{
			if (preview)
			{
				Demo();
				Render();
			}
			else
			{
				if (appTray == null)
				{
					appTray = new AppTrayIcon(this);
				}
				await RefreshData();
			}
		};
		base.Closing += delegate(object s, CancelEventArgs e)
		{
			if (!exiting && (appTray != null || widgets.Count > 0 || taskbars.Count > 0))
			{
				e.Cancel = true;
				detailWindow?.Close();
				Hide();
			}
		};
		base.Closed += delegate
		{
			timer.Stop();
			appearanceTimer.Stop();
		};
	}

	private void BuildStyle()
	{
		string xamlText = "<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>\n <Setter Property='Foreground' Value='" + Theme.Text + "'/><Setter Property='Background' Value='" + Theme.Raised + "'/><Setter Property='BorderBrush' Value='" + Theme.Border + "'/><Setter Property='BorderThickness' Value='1'/><Setter Property='Padding' Value='12,7'/><Setter Property='Cursor' Value='Hand'/>\n <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'><Border x:Name='b' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='9' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Opacity' Value='0.78'/></Trigger><Trigger Property='IsPressed' Value='True'><Setter TargetName='b' Property='Opacity' Value='0.6'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>";
		buttonStyle = (Style)XamlReader.Parse(xamlText);
	}

	private TextBlock T(string s, double size, string color, bool bold = false)
	{
		TextBlock textBlock = new TextBlock();
		textBlock.Text = Appearance.L(s);
		textBlock.FontSize = size;
		textBlock.Foreground = Theme.B(color);
		textBlock.FontWeight = (bold ? FontWeights.SemiBold : FontWeights.Normal);
		textBlock.VerticalAlignment = VerticalAlignment.Center;
		textBlock.FlowDirection = ((!Appearance.English) ? FlowDirection.RightToLeft : FlowDirection.LeftToRight);
		return textBlock;
	}

	private Button Btn(string s, Action action, bool active = false)
	{
		Button button = new Button();
		button.Content = Appearance.L(s);
		button.Style = buttonStyle;
		button.Margin = new Thickness(3.0);
		button.FontSize = 13.0;
		Button button2 = button;
		if (active)
		{
			button2.Background = Theme.B(Theme.Accent);
			button2.Foreground = Theme.B(Theme.Bg);
		}
		button2.Click += delegate
		{
			action();
		};
		return button2;
	}

	private Border Box(UIElement child, string color = null, double pad = 16.0)
	{
		Border border = new Border();
		border.Background = Theme.B(color ?? Theme.Panel);
		border.BorderBrush = Theme.B(Theme.Border);
		border.BorderThickness = new Thickness(1.0);
		border.CornerRadius = new CornerRadius(16.0);
		border.Padding = new Thickness(pad);
		border.Child = child;
		return border;
	}

	private UIElement Logo()
	{
		try
		{
			using Stream bitmapStream = Assembly.GetEntryAssembly().GetManifestResourceStream("ChandIcon");
			BitmapDecoder bitmapDecoder = BitmapDecoder.Create(bitmapStream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
			Image image = new Image();
			image.Width = 42.0;
			image.Height = 42.0;
			image.Source = bitmapDecoder.Frames.OrderByDescending((BitmapFrame f) => f.PixelWidth).First();
			return image;
		}
		catch
		{
			TextBlock textBlock = new TextBlock();
			textBlock.Text = "◈";
			textBlock.FontSize = 25.0;
			textBlock.Foreground = Theme.B(Theme.Accent);
			return textBlock;
		}
	}

	private StackPanel Row()
	{
		StackPanel stackPanel = new StackPanel();
		stackPanel.Orientation = Orientation.Horizontal;
		return stackPanel;
	}

	private StackPanel Col()
	{
		return new StackPanel();
	}

	private void Save()
	{
		try
		{
			Data.Save(prefs);
		}
		catch
		{
		}
	}

	private void SetTimer()
	{
		int num = Math.Max(30, prefs.Refresh);
		if (prefs.AlertsEnabled)
		{
			num = Math.Min(num, Math.Max(30, Math.Max(1, Math.Min(60, prefs.AlertMinutes)) * 30));
		}
		timer.Interval = TimeSpan.FromSeconds(num);
		timer.Start();
	}

	private static void PreviewCardPosition(WrapPanel panel, Border dragging, Point point)
	{
		List<Border> list = panel.Children.Cast<Border>().ToList();
		if (list.Count < 2)
		{
			return;
		}
		int num = list.IndexOf(dragging);
		int num2 = num;
		double num3 = double.MaxValue;
		for (int i = 0; i < list.Count; i++)
		{
			Border border = list[i];
			Point point2 = border.TranslatePoint(new Point(border.ActualWidth / 2.0, border.ActualHeight / 2.0), panel);
			Vector vector = point2 - point;
			double num4 = vector.X * vector.X + vector.Y * vector.Y;
			if (num4 < num3)
			{
				num3 = num4;
				num2 = i;
			}
		}
		if (num >= 0 && num2 != num)
		{
			panel.Children.Remove(dragging);
			panel.Children.Insert(num2, dragging);
			panel.UpdateLayout();
		}
	}

	private void WireCardDrag(WrapPanel panel)
	{
		Border dragging = null;
		bool accepted = false;
		bool dragged = false;
		panel.DragOver += delegate(object s, DragEventArgs e)
		{
			if (dragging == null || !e.Data.GetDataPresent("ChandAssetId"))
			{
				e.Effects = DragDropEffects.None;
				e.Handled = true;
			}
			else
			{
				PreviewCardPosition(panel, dragging, e.GetPosition(panel));
				e.Effects = DragDropEffects.Move;
				e.Handled = true;
			}
		};
		panel.Drop += delegate(object s, DragEventArgs e)
		{
			if (dragging != null && e.Data.GetDataPresent("ChandAssetId"))
			{
				accepted = true;
				e.Effects = DragDropEffects.Move;
			}
			else
			{
				e.Effects = DragDropEffects.None;
			}
			e.Handled = true;
		};
		foreach (Border card in panel.Children)
		{
			Point start = default(Point);
			bool down = false;
			card.PreviewMouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
			{
				start = e.GetPosition(card);
				down = true;
				dragged = false;
			};
			card.PreviewMouseMove += delegate(object s, MouseEventArgs e)
			{
				if (down && dragging == null && e.LeftButton == MouseButtonState.Pressed)
				{
					Vector vector = e.GetPosition(card) - start;
					if (!(Math.Abs(vector.X) < SystemParameters.MinimumHorizontalDragDistance) || !(Math.Abs(vector.Y) < SystemParameters.MinimumVerticalDragDistance))
					{
						down = false;
						dragged = true;
						dragging = card;
						accepted = false;
						cardDragActive = true;
						List<UIElement> list = panel.Children.Cast<UIElement>().ToList();
						card.Opacity = 0.38;
						try
						{
							DragDrop.DoDragDrop(card, new DataObject("ChandAssetId", card.Tag), DragDropEffects.Move);
						}
						finally
						{
							card.Opacity = 1.0;
							dragging = null;
							cardDragActive = false;
							if (accepted)
							{
								HashSet<string> hashSet = new HashSet<string>(from Border c in list
									select (string)c.Tag);
								Queue<string> queue = new Queue<string>(from Border c in panel.Children
									select (string)c.Tag);
								for (int num = 0; num < prefs.Watch.Count; num++)
								{
									if (hashSet.Contains(prefs.Watch[num]))
									{
										prefs.Watch[num] = queue.Dequeue();
									}
								}
								Save();
								renderPending = false;
								Render();
							}
							else
							{
								panel.Children.Clear();
								foreach (UIElement item in list)
								{
									panel.Children.Add(item);
								}
								if (renderPending)
								{
									renderPending = false;
									Render();
								}
							}
						}
					}
				}
			};
			card.MouseLeftButtonUp += delegate
			{
				down = false;
				if (!dragged)
				{
					SelectAsset(FindAsset((string)card.Tag));
				}
			};
		}
	}

	private void MoveWatch(string id, int delta)
	{
		int num = prefs.Watch.IndexOf(id);
		int num2 = num + delta;
		if (num >= 0 && num2 >= 0 && num2 < prefs.Watch.Count)
		{
			prefs.Watch.RemoveAt(num);
			prefs.Watch.Insert(num2, id);
			Save();
			Render();
		}
	}

	private void MoveWatchTo(string id, string target)
	{
		int num = prefs.Watch.IndexOf(id);
		int num2 = prefs.Watch.IndexOf(target);
		if (num >= 0 && num2 >= 0 && num != num2)
		{
			prefs.Watch.RemoveAt(num);
			prefs.Watch.Insert(num2, id);
			Save();
			Render();
		}
	}

	private async void LoadSelected()
	{
		int token = ++generation;
		Asset a = selected;
		string p = period;
		if (preview && a.Price.HasValue)
		{
			double days = p switch
			{
				"5Y" => 1825,
				"1Y" => 365,
				"3M" => 90,
				"1M" => 30,
				"1W" => 7,
				"1D" => 1,
				_ => 3650,
			};
			double v = a.Price.Value;
			bool down = a.Change.HasValue && a.Change.Value < 0.0;
			double delta = ((a.Change.HasValue && a.Change.Value > -100.0) ? Math.Abs(v - v / (1.0 + a.Change.Value / 100.0)) : (v * 0.01));
			double[] curve = Enumerable.Range(0, 100).Select(delegate(int i)
			{
				double num = (double)i / 99.0;
				return (1.0 - num) * 0.65 + 0.9 * Math.Exp(0.0 - Math.Pow((num - 0.13) / 0.045, 2.0)) + 0.95 * Math.Exp(0.0 - Math.Pow((num - 0.96) / 0.025, 2.0));
			}).ToArray();
			double end = curve[99];
			double peak = curve.Max() - end;
			DateTime now = DateTime.Now;
			a.History = (from i in Enumerable.Range(0, 100)
				select new PointValue(now.AddDays(0.0 - days + days * (double)i / 99.0), v + (double)(down ? 1 : (-1)) * delta * Math.Max(0.0, (curve[i] - end) / peak))).ToList();
			a.HistoryPeriod = p;
		}
		if (!preview)
		{
			loadingAsset = a;
			loadingPeriod = p;
		}
		Render();
		if (preview)
		{
			return;
		}
		status.Text = Appearance.L("در حال دریافت نمودار…");
		try
		{
			await Dispatcher.Yield(DispatcherPriority.Background);
			if (token == generation && selected == a && !(period != p))
			{
				HistoryResult history = await GetHistory(a, p);
				if (token == generation && selected == a && !(period != p))
				{
					history.Apply(a);
					TrendStyle.UpdateFromHistory(a);
					status.Text = Appearance.L((history.Points.Count > 1) ? "نمودار به\u200cروز شد" : "نمودار این بازه در دسترس نیست");
				}
			}
		}
		catch (Exception)
		{
			if (token == generation && selected == a && !(period != p))
			{
				a.History = new List<PointValue>();
				a.HistoryNote = Appearance.L("دریافت داده با خطا روبه\u200cرو شد.");
				status.Text = a.HistoryNote;
			}
		}
		finally
		{
			if (token == generation && selected == a && period == p)
			{
				loadingAsset = null;
				loadingPeriod = null;
				Render();
			}
		}
	}

	protected virtual Task<List<PointValue>> FetchHistoryPoints(Asset request, string period)
	{
		return Data.History(request, period);
	}

	private async Task<HistoryResult> GetHistory(Asset a, string p)
	{
		Asset request = new Asset(a.Id, a.Name, a.Code, a.Unit, a.Kind, a.Color, a.Symbol);
		bool manual = prefs.ManualToman > 0.0 && (a.Id == "USDT-IRT" || a.Id == "USD-IRT");
		List<PointValue> h;
		try
		{
			List<PointValue> list = (manual ? new List<PointValue>() : (await FetchHistoryPoints(request, p)));
			h = list;
		}
		catch
		{
			h = new List<PointValue>();
		}
		bool observed = h.Count < 2;
		if (observed)
		{
			h = HistoryStore.Read(a.Id, p);
			request.HistoryProvider = "";
		}
		int days = p switch
		{
			"10Y" => 3650,
			"5Y" => 1825,
			"1Y" => 365,
			"3M" => 90,
			"1M" => 30,
			"1W" => 7,
			"1D" => 1,
			_ => 10000,
		};
		string note = ((!observed) ? ((h.Count >= 2 && (h.Max((PointValue x) => x.Time) - h.Min((PointValue x) => x.Time)).TotalDays < (double)days * 0.65) ? "پوشش منبع کمتر از بازه انتخابی است." : "") : ((h.Count >= 2) ? "نمودار از نرخ\u200cهای ثبت\u200cشده در این برنامه است." : "در حال جمع\u200cآوری نرخ\u200cهای واقعی برای نمودار…"));
		if (!observed && request.HistoryAssumedPeg)
		{
			note = note + (string.IsNullOrEmpty(note) ? "" : " · ") + "نمودار با فرض برابری تاریخی تتر و دلار برآورد شده است.";
		}
		if (!string.IsNullOrEmpty(request.HistoryProvider))
		{
			note = note + (string.IsNullOrEmpty(note) ? "" : " · ") + "منبع تاریخچه · " + request.HistoryProvider;
		}
		return new HistoryResult
		{
			Points = h,
			Observed = observed,
			AssumedPeg = request.HistoryAssumedPeg,
			Period = p,
			Provider = request.HistoryProvider,
			Note = note
		};
	}

	private async void RequestRefresh()
	{
		await RefreshData();
	}

	private async Task RefreshData()
	{
		if (busy || preview)
		{
			return;
		}
		busy = true;
		UpdateRefreshButton();
		status.Text = Appearance.L("در حال دریافت نرخ\u200cها…");
		try
		{
			int num = default(int);
			_ = num;
			_ = 0;
			try
			{
				DateTime start = DateTime.Now;
				await Data.Refresh(assets, prefs, delegate
				{
					Render();
				});
				List<Asset> tracked = (from id in prefs.Watch.Concat(prefs.Widgets.SelectMany((WidgetPrefs w) => from a in WidgetAssets(w)
						select a.Id)).Concat(prefs.Taskbar).Distinct()
					select FindAsset(id) into a
					where a != null
					select a).ToList();
				HistoryStore.Record(tracked);
				List<Asset> watch = (from a in prefs.Watch.Select(FindAsset)
					where a != null
					select a).ToList();
				List<PriceAlert> alerts = alertMonitor.Observe(watch, DateTime.UtcNow, prefs);
				if (alerts.Count > 0)
				{
					alerts = alerts.OrderByDescending((PriceAlert a) => Math.Abs(a.Percent)).ToList();
					recentAlerts.InsertRange(0, alerts);
					if (recentAlerts.Count > 100)
					{
						recentAlerts.RemoveRange(100, recentAlerts.Count - 100);
					}
					if (appTray != null)
					{
						appTray.Notify(alerts);
					}
				}
				foreach (Asset item in tracked.Where((Asset a) => a.HistoryObserved))
				{
					item.History = HistoryStore.Read(item.Id, item.HistoryPeriod);
				}
				int updated = assets.Count((Asset a) => a.Updated.HasValue && a.Updated.Value >= start.AddDays(-4.0) && !string.IsNullOrEmpty(a.Source));
				Render();
				status.Text = Appearance.L((updated > 0) ? ("آخرین تلاش برای دریافت · " + DateTime.Now.ToString("HH:mm:ss") + "  |  نرخ ارزها ممکن است روزانه باشند") : "اتصال به منابع برقرار نشد. اینترنت یا محدودیت سرویس را بررسی کنید.");
				LoadSelected();
				WarmHistories();
			}
			catch (Exception)
			{
				status.Text = Appearance.L("دریافت داده با خطا روبه\u200cرو شد.");
			}
		}
		finally
		{
			busy = false;
			UpdateRefreshButton();
		}
	}

	private async void WarmHistories()
	{
		if (historyBusy)
		{
			return;
		}
		historyBusy = true;
		try
		{
			int num = default(int);
			_ = num;
			_ = 0;
			try
			{
				SemaphoreSlim gate = new SemaphoreSlim(3);
				List<Asset> list = (from id in prefs.Watch.Concat(prefs.Widgets.SelectMany((WidgetPrefs w) => from a in WidgetAssets(w)
						select a.Id)).Concat(prefs.Taskbar).Distinct()
					select assets.FirstOrDefault((Asset a) => a.Id == id) into a
					where a != null && a != selected && (a.History.Count == 0 || a.HistoryObserved) && (!historyAttempts.ContainsKey(a.Id) || DateTime.Now - historyAttempts[a.Id] > TimeSpan.FromMinutes(5.0))
					select a).ToList();
				Task[] tasks = ((IEnumerable<Asset>)list).Select((Func<Asset, Task>)async delegate(Asset a)
				{
					await gate.WaitAsync();
					try
					{
						if (a != selected)
						{
							historyAttempts[a.Id] = DateTime.Now;
							HistoryResult h = await GetHistory(a, "1M");
							if (a != selected)
							{
								h.Apply(a);
								TrendStyle.UpdateFromHistory(a);
							}
						}
					}
					finally
					{
						gate.Release();
					}
				}).ToArray();
				await Task.WhenAll(tasks);
				Render();
			}
			catch
			{
			}
		}
		finally
		{
			historyBusy = false;
		}
	}

	public Asset FindAsset(string id)
	{
		return assets.FirstOrDefault((Asset a) => a.Id == id);
	}

	public string TrendColor(Asset a, bool chart)
	{
		return TrendStyle.Color(a, prefs, chart);
	}

	public void ConfigureTrend(string id)
	{
		Asset asset = FindAsset(id);
		TrendPalette trendPalette = prefs.TrendDefault ?? new TrendPalette();
		if (id != null && prefs.Trends != null && prefs.Trends.TryGetValue(id, out var _))
		{
			trendPalette = prefs.Trends[id];
		}
		Window win = new Window
		{
			Title = Appearance.L("تنظیم رنگ روند"),
			Width = 360.0,
			Height = 285.0,
			WindowStartupLocation = WindowStartupLocation.CenterScreen,
			Background = Theme.B(Theme.Panel),
			Foreground = Theme.B(Theme.Text),
			ResizeMode = ResizeMode.NoResize
		};
		StackPanel panel = new StackPanel
		{
			Margin = new Thickness(20.0)
		};
		win.Content = panel;
		panel.Children.Add(T((asset == null) ? "رنگ پیش\u200cفرض همه ارزها" : (asset.Name + " · " + asset.Code), 17.0, Theme.Text, bold: true));
		Func<string, ComboBox> func = delegate(string label)
		{
			panel.Children.Add(T(label, 13.0, Theme.Muted));
			ComboBox comboBox = new ComboBox
			{
				ItemsSource = new string[2]
				{
					Appearance.L("سبز"),
					Appearance.L("قرمز")
				},
				Margin = new Thickness(0.0, 4.0, 0.0, 8.0)
			};
			Appearance.StyleCombo(comboBox);
			panel.Children.Add(comboBox);
			return comboBox;
		};
		ComboBox up = func("هنگام افزایش قیمت");
		up.SelectedIndex = ((trendPalette.Up == "red") ? 1 : 0);
		ComboBox down = func("هنگام کاهش قیمت");
		down.SelectedIndex = ((!(trendPalette.Down == "green")) ? 1 : 0);
		StackPanel stackPanel = Row();
		stackPanel.Children.Add(Btn("ذخیره", delegate
		{
			TrendPalette trendPalette2 = new TrendPalette
			{
				Up = ((up.SelectedIndex == 1) ? "red" : "green"),
				Down = ((down.SelectedIndex == 0) ? "green" : "red")
			};
			if (id == null)
			{
				prefs.TrendDefault = trendPalette2;
			}
			else
			{
				prefs.Trends[id] = trendPalette2;
			}
			Save();
			win.Close();
			Render();
		}, active: true));
		if (id != null)
		{
			stackPanel.Children.Add(Btn("بازگشت به پیش\u200cفرض", delegate
			{
				prefs.Trends.Remove(id);
				Save();
				win.Close();
				Render();
			}));
		}
		panel.Children.Add(stackPanel);
		WindowFade.ShowDialog(win);
	}

	public void Persist()
	{
		Save();
	}

	public void ShowRecentAlerts()
	{
		OpenDashboard();
		Window window = new Window();
		window.Title = Appearance.L("هشدارهای اخیر");
		window.Owner = this;
		window.Width = 480.0;
		window.Height = 380.0;
		window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
		window.Background = Theme.B(Theme.Bg);
		window.Foreground = Theme.B(Theme.Text);
		Window window2 = window;
		StackPanel stackPanel = Col();
		stackPanel.Margin = new Thickness(20.0);
		window2.Content = new ScrollViewer
		{
			Content = stackPanel,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto
		};
		stackPanel.Children.Add(T("هشدارهای اخیر", 22.0, Theme.Text, bold: true));
		if (recentAlerts.Count == 0)
		{
			stackPanel.Children.Add(T("هنوز هشداری ثبت نشده است.", 14.0, Theme.Muted));
		}
		foreach (PriceAlert recentAlert in recentAlerts)
		{
			StackPanel stackPanel2 = Col();
			stackPanel2.Children.Add(T(recentAlert.Summary(), 16.0, Theme.Text, bold: true));
			stackPanel2.Children.Add(T(Plot.Format(recentAlert.Previous) + "  →  " + Plot.Format(recentAlert.Current) + "  ·  " + Plot.DateLabel(recentAlert.TimeUtc.ToLocalTime(), withTime: true), 12.0, Theme.Muted));
			Border border = Box(stackPanel2, null, 10.0);
			border.Margin = new Thickness(0.0, 6.0, 0.0, 0.0);
			stackPanel.Children.Add(border);
		}
		WindowFade.ShowDialog(window2);
	}

	public void OpenDashboard()
	{
		Show();
		if (WindowState == WindowState.Minimized) SystemCommands.RestoreWindow(this);
		Activate();
	}

	public void ExitApp()
	{
		exiting = true;
		Save();
		if (appTray != null)
		{
			appTray.Dispose();
			appTray = null;
		}
		foreach (TaskbarQuote item in taskbars.Values.ToList())
		{
			item.Dispose();
		}
		Application.Current.Shutdown();
	}

	public bool HasTaskbar(string id)
	{
		return taskbars.ContainsKey(id);
	}

	public void ToggleTaskbar(string id)
	{
		if (taskbars.ContainsKey(id))
		{
			taskbars[id].Close();
		}
		else
		{
			OpenTaskbar(id);
		}
	}

	private void OpenTaskbar(string id)
	{
		if (FindAsset(id) == null || taskbars.ContainsKey(id))
		{
			return;
		}
		if (!prefs.Taskbar.Contains(id))
		{
			prefs.Taskbar.Add(id);
		}
		TaskbarQuote taskbarQuote = new TaskbarQuote(this, id);
		taskbars[id] = taskbarQuote;
		taskbarQuote.Closed += delegate
		{
			taskbars.Remove(id);
			if (!exiting)
			{
				prefs.Taskbar.Remove(id);
				Save();
				if (widgets.Count == 0 && taskbars.Count == 0 && !base.IsVisible)
				{
					OpenDashboard();
				}
			}
		};
		taskbarQuote.Show();
		Save();
	}

	public void FinishWidgetDrag(SquareWidget w)
	{
		WidgetMagnet.Finish(w, widgets.Values);
		w.RememberPosition();
		Save();
	}

	public void OpenWidget(string id)
	{
		if (FindAsset(id) != null)
		{
			WidgetPrefs candidate = new WidgetPrefs
			{
				Id = id
			};
			WidgetPrefs widgetPrefs = prefs.Widgets.FirstOrDefault((WidgetPrefs entry) => WidgetKey(entry) == WidgetKey(candidate));
			if (widgetPrefs == null)
			{
				widgetPrefs = candidate;
			}
			OpenWidget(widgetPrefs);
		}
	}

	private void OpenWidget(WidgetPrefs wp)
	{
		string key = WidgetKey(wp);
		if (widgets.ContainsKey(key))
		{
			widgets[key].Activate();
			return;
		}
		bool flag = !prefs.Widgets.Contains(wp);
		if (flag)
		{
			prefs.Widgets.Add(wp);
		}
		SquareWidget squareWidget = new SquareWidget(this, wp);
		widgets[key] = squareWidget;
		squareWidget.Closed += delegate
		{
			widgets.Remove(WidgetKey(wp));
			if (!exiting)
			{
				prefs.Widgets.Remove(wp);
				Save();
				if (widgets.Count == 0 && taskbars.Count == 0 && !base.IsVisible)
				{
					OpenDashboard();
				}
			}
		};
		squareWidget.Show();
		if (flag)
		{
			WidgetMagnet.Finish(squareWidget, widgets.Values, newWidget: true);
		}
		Save();
	}

	private void CreateCombinedWidget()
	{
		ChooseAssets("ساخت ویجت ترکیبی", new List<string> { selected.Id }, 2, null, delegate(List<string> ids)
		{
			OpenWidget(new WidgetPrefs
			{
				Id = ids[0],
				AssetIds = ids,
				Size = 300.0
			});
		});
	}

	public void EditCombinedWidget(WidgetPrefs wp)
	{
		ChooseAssets("انتخاب و ترتیب دارایی\u200cها", (from a in WidgetAssets(wp)
			select a.Id).ToList(), 2, delegate(List<string> ids)
		{
			string key = WidgetKey(new WidgetPrefs
			{
				Id = ids[0],
				AssetIds = ids
			});
			return (!prefs.Widgets.Any((WidgetPrefs w) => w != wp && WidgetKey(w) == key)) ? null : "این ترکیب قبلا\u064b ساخته شده است.";
		}, delegate(List<string> ids)
		{
			string key = WidgetKey(wp);
			widgets.TryGetValue(key, out var value);
			wp.Id = ids[0];
			wp.AssetIds = ids;
			if (value != null)
			{
				widgets.Remove(key);
				widgets[WidgetKey(wp)] = value;
				value.RefreshDisplay();
			}
			Save();
			WarmHistories();
		});
	}

	private void ReorderWatch()
	{
		ChooseAssets("مرتب\u200cسازی ارزها", prefs.Watch, 1, null, delegate(List<string> ids)
		{
			prefs.Watch = ids;
			if (!ids.Contains(selected.Id))
			{
				selected = FindAsset(ids[0]);
				generation++;
			}
			Save();
			Render();
			LoadSelected();
			WarmHistories();
		});
	}

	private void ChooseAssets(string title, List<string> initial, int minimum, Func<List<string>, string> validate, Action<List<string>> apply)
	{
		Window win = new Window
		{
			Title = Appearance.L(title),
			Width = 680.0,
			Height = 560.0,
			MinWidth = 560.0,
			MinHeight = 400.0,
			WindowStartupLocation = WindowStartupLocation.CenterScreen,
			Background = Theme.B(Theme.Bg),
			Foreground = Theme.B(Theme.Text)
		};
		if (base.IsVisible)
		{
			win.Owner = this;
		}
		if (preview && base.Left < -1000.0)
		{
			win.WindowStartupLocation = WindowStartupLocation.Manual;
			win.Left = -12000.0;
			win.Top = -12000.0;
		}
		DockPanel dockPanel = new DockPanel();
		dockPanel.Margin = new Thickness(18.0);
		DockPanel dockPanel2 = dockPanel;
		win.Content = dockPanel2;
		TextBlock textBlock = T(title, 21.0, Theme.Text, bold: true);
		textBlock.Margin = new Thickness(0.0, 0.0, 0.0, 12.0);
		DockPanel.SetDock(textBlock, Dock.Top);
		dockPanel2.Children.Add(textBlock);
		StackPanel stackPanel = Col();
		stackPanel.Margin = new Thickness(0.0, 10.0, 0.0, 0.0);
		DockPanel.SetDock(stackPanel, Dock.Bottom);
		dockPanel2.Children.Add(stackPanel);
		TextBlock error = T("", 12.0, "#F07884");
		stackPanel.Children.Add(error);
		Grid grid = new Grid();
		grid.ColumnDefinitions.Add(new ColumnDefinition());
		grid.ColumnDefinitions.Add(new ColumnDefinition());
		dockPanel2.Children.Add(grid);
		Grid grid2 = new Grid();
		grid2.RowDefinitions.Add(new RowDefinition
		{
			Height = GridLength.Auto
		});
		grid2.RowDefinitions.Add(new RowDefinition());
		grid2.Children.Add(T("دارایی\u200cهای فهرست", 15.0, Theme.Text, bold: true));
		Dictionary<string, CheckBox> dictionary = new Dictionary<string, CheckBox>();
		List<string> ids = initial.Where((string id2) => FindAsset(id2) != null).Distinct().ToList();
		StackPanel stackPanel2 = Col();
		ScrollViewer scrollViewer = new ScrollViewer();
		scrollViewer.Content = stackPanel2;
		scrollViewer.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
		ScrollViewer element = scrollViewer;
		Grid.SetRow(element, 1);
		grid2.Children.Add(element);
		grid.Children.Add(grid2);
		StackPanel stackPanel3 = Col();
		stackPanel3.Margin = new Thickness(14.0, 0.0, 0.0, 0.0);
		Grid.SetColumn(stackPanel3, 1);
		grid.Children.Add(stackPanel3);
		stackPanel3.Children.Add(T("دارایی\u200cهای انتخاب\u200cشده", 15.0, Theme.Text, bold: true));
		ListBox list = new ListBox
		{
			Background = Theme.B(Theme.Panel),
			Foreground = Theme.B(Theme.Text),
			BorderBrush = Theme.B(Theme.Border),
			MinHeight = 120.0,
			Height = 230.0,
			Margin = new Thickness(0.0, 7.0, 0.0, 7.0)
		};
		list.Resources[SystemColors.HighlightBrushKey] = Theme.B(Theme.Raised);
		list.Resources[SystemColors.HighlightTextBrushKey] = Theme.B(Theme.Text);
		list.Resources[SystemColors.InactiveSelectionHighlightBrushKey] = Theme.B(Theme.Raised);
		list.Resources[SystemColors.InactiveSelectionHighlightTextBrushKey] = Theme.B(Theme.Text);
		stackPanel3.Children.Add(list);
		Action<int> refresh = delegate(int position)
		{
			list.Items.Clear();
			foreach (string item2 in ids)
			{
				Asset asset = FindAsset(item2);
				list.Items.Add(new ListBoxItem
				{
					Content = Appearance.L(asset.Name) + "  ·  " + Appearance.Digits(asset.Code),
					Tag = item2,
					FontSize = 14,
					Padding = new Thickness(8, 4, 8, 4),
					Foreground = Theme.B(Theme.Text),
					FlowDirection = ((!Appearance.English) ? FlowDirection.RightToLeft : FlowDirection.LeftToRight)
				});
			}
			if (ids.Count > 0)
			{
				list.SelectedIndex = Math.Max(0, Math.Min(position, ids.Count - 1));
			}
		};
		foreach (Asset asset2 in assets)
		{
			string id = asset2.Id;
			CheckBox checkBox = new CheckBox();
			checkBox.Content = T(asset2.Name + "  ·  " + asset2.Code, 13.0, Theme.Text);
			checkBox.IsChecked = ids.Contains(id);
			checkBox.Foreground = Theme.B(Theme.Text);
			checkBox.FlowDirection = FlowDirection.LeftToRight;
			checkBox.Margin = new Thickness(3.0, 5.0, 3.0, 5.0);
			CheckBox checkBox2 = checkBox;
			checkBox2.Checked += delegate
			{
				if (!ids.Contains(id))
				{
					ids.Add(id);
				}
				refresh(ids.IndexOf(id));
			};
			checkBox2.Unchecked += delegate
			{
				ids.Remove(id);
				refresh(Math.Max(0, list.SelectedIndex));
			};
			dictionary[id] = checkBox2;
			stackPanel2.Children.Add(checkBox2);
		}
		StackPanel stackPanel4 = Row();
		stackPanel3.Children.Add(stackPanel4);
		Action<int> move = delegate(int delta)
		{
			int selectedIndex = list.SelectedIndex;
			int num = selectedIndex + delta;
			if (selectedIndex >= 0 && num >= 0 && num < ids.Count)
			{
				string item = ids[selectedIndex];
				ids.RemoveAt(selectedIndex);
				ids.Insert(num, item);
				refresh(num);
			}
		};
		stackPanel4.Children.Add(Btn("↑ بالا", delegate
		{
			move(-1);
		}));
		stackPanel4.Children.Add(Btn("↓ پایین", delegate
		{
			move(1);
		}));
		refresh(0);
		StackPanel stackPanel5 = Row();
		stackPanel.Children.Add(stackPanel5);
		stackPanel5.Children.Add(Btn("ذخیره", delegate
		{
			if (ids.Count < minimum)
			{
				error.Text = Appearance.L((minimum == 1) ? "انتخاب دست\u200cکم یک دارایی." : "انتخاب دست\u200cکم دو دارایی.");
			}
			else
			{
				string text = ((validate == null) ? null : validate(ids));
				if (!string.IsNullOrEmpty(text))
				{
					error.Text = Appearance.L(text);
				}
				else
				{
					apply(ids.ToList());
					win.Close();
				}
			}
		}, active: true));
		stackPanel5.Children.Add(Btn("انصراف", delegate
		{
			win.Close();
		}));
		WindowFade.ShowDialog(win);
	}

	public void RestoreWidgets(bool startup)
	{
		foreach (WidgetPrefs item in (from g in prefs.Widgets.GroupBy(WidgetKey)
			select g.First()).ToList())
		{
			OpenWidget(item);
		}
		foreach (string item2 in prefs.Taskbar.Distinct().ToList())
		{
			OpenTaskbar(item2);
		}
		if (startup && widgets.Count == 0 && taskbars.Count == 0)
		{
			OpenWidget(selected.Id);
		}
		if (startup)
		{
			Hide();
		}
	}

	private void UpdateWidgets()
	{
		foreach (SquareWidget item in widgets.Values.ToList())
		{
			item.RefreshDisplay();
		}
		foreach (TaskbarQuote item2 in taskbars.Values.ToList())
		{
			item2.RefreshDisplay();
		}
	}

	private void Settings()
	{
		Window win = new Window
		{
			Title = Appearance.L("تنظیمات چند"),
			Width = 460.0,
			Height = 650.0,
			MinHeight = 420.0,
			Owner = this,
			WindowStartupLocation = WindowStartupLocation.CenterOwner,
			Background = Theme.B(Theme.Bg),
			Foreground = Theme.B(Theme.Text)
		};
		StackPanel stackPanel = Col();
		stackPanel.Margin = new Thickness(22.0);
		ScrollViewer scrollViewer = new ScrollViewer();
		scrollViewer.Content = stackPanel;
		scrollViewer.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
		ScrollViewer content = scrollViewer;
		win.Content = content;
		stackPanel.Children.Add(T("تنظیمات", 25.0, Theme.Text, bold: true));
		stackPanel.Children.Add(T("نمایش و منابع نرخ", 13.0, Theme.Muted));
		stackPanel.Children.Add(T("پوسته", 14.0, Theme.Text, bold: true));
		stackPanel.Children.Add(Btn("رنگ پیش\u200cفرض روند", delegate
		{
			ConfigureTrend(null);
		}));
		ComboBox themeChoice = new ComboBox
		{
			ItemsSource = new string[3]
			{
				Appearance.L("هماهنگ با ویندوز"),
				Appearance.L("تاریک"),
				Appearance.L("روشن")
			},
			SelectedIndex = ((prefs.ThemeMode == "dark") ? 1 : ((prefs.ThemeMode == "light") ? 2 : 0)),
			Margin = new Thickness(0.0, 6.0, 0.0, 10.0)
		};
		stackPanel.Children.Add(themeChoice);
		Appearance.StyleCombo(themeChoice);
		stackPanel.Children.Add(T("زبان", 14.0, Theme.Text, bold: true));
		ComboBox languageChoice = new ComboBox
		{
			ItemsSource = new string[2] { "فارسی", "English" },
			SelectedIndex = (Appearance.English ? 1 : 0),
			Margin = new Thickness(0.0, 6.0, 0.0, 10.0)
		};
		stackPanel.Children.Add(languageChoice);
		Appearance.StyleCombo(languageChoice);
		CheckBox startup = new CheckBox
		{
			Content = Appearance.L("اجرای خودکار هنگام ورود به ویندوز"),
			IsChecked = (!preview && Startup.Enabled()),
			Foreground = Theme.B(Theme.Text),
			Margin = new Thickness(0.0, 6.0, 0.0, 10.0)
		};
		stackPanel.Children.Add(startup);
		stackPanel.Children.Add(T("فاصله\u0654 به\u200cروزرسانی", 14.0, Theme.Text, bold: true));
		int[] refreshValues = new int[5] { 30, 60, 120, 300, 600 };
		ComboBox refresh = new ComboBox
		{
			Margin = new Thickness(0.0, 6.0, 0.0, 12.0),
			ItemsSource = refreshValues.Select(n => Appearance.Digits(n.ToString(CultureInfo.InvariantCulture)) + (Appearance.English ? "" : " ثانیه")).ToArray(),
			SelectedIndex = Math.Max(0, Array.IndexOf(refreshValues, prefs.Refresh))
		};
		stackPanel.Children.Add(refresh);
		Appearance.StyleCombo(refresh);
		CheckBox alertsEnabled = new CheckBox
		{
			Content = Appearance.L("هشدار تغییر ناگهانی قیمت"),
			IsChecked = prefs.AlertsEnabled,
			Foreground = Theme.B(Theme.Text),
			Margin = new Thickness(0.0, 6.0, 0.0, 8.0)
		};
		stackPanel.Children.Add(alertsEnabled);
		stackPanel.Children.Add(T("آستانه تغییر قیمت (درصد)", 14.0, Theme.Text, bold: true));
		TextBox alertPercent = new TextBox
		{
			Text = Appearance.Number(prefs.AlertPercent.ToString("0.##", CultureInfo.InvariantCulture)),
			Margin = new Thickness(0.0, 6.0, 0.0, 8.0),
			Padding = new Thickness(6.0),
			Background = Theme.B(Theme.Raised),
			Foreground = Theme.B(Theme.Text),
			BorderBrush = Theme.B(Theme.Border)
		};
		Appearance.LocalizeInput(alertPercent);
		stackPanel.Children.Add(alertPercent);
		stackPanel.Children.Add(T("بازه بررسی تغییر (دقیقه)", 14.0, Theme.Text, bold: true));
		int[] alertWindows = new int[6] { 1, 5, 10, 15, 30, 60 };
		ComboBox alertWindow = new ComboBox
		{
			ItemsSource = alertWindows.Select((int n) => Appearance.Digits(n.ToString(CultureInfo.InvariantCulture))).ToArray(),
			SelectedIndex = Math.Max(0, Array.IndexOf(alertWindows, prefs.AlertMinutes)),
			Margin = new Thickness(0.0, 6.0, 0.0, 8.0)
		};
		Appearance.StyleCombo(alertWindow);
		stackPanel.Children.Add(alertWindow);
		stackPanel.Children.Add(T("برای بررسی هشدار، فاصله به\u200cروزرسانی در صورت نیاز کوتاه\u200cتر می\u200cشود.", 11.0, Theme.Muted));
		stackPanel.Children.Add(T("نرخ دستی تتر به تومان (اختیاری)", 14.0, Theme.Text, bold: true));
		stackPanel.Children.Add(T("صفر یعنی دریافت خودکار از نوبیتکس.", 11.0, Theme.Muted));
		TextBox manual = new TextBox
		{
			Text = Appearance.Digits(prefs.ManualToman.ToString("0.########", CultureInfo.InvariantCulture)),
			Margin = new Thickness(0.0, 6.0, 0.0, 12.0),
			Padding = new Thickness(6.0)
		};
		stackPanel.Children.Add(manual);
		Appearance.LocalizeInput(manual);
		manual.Background = Theme.B(Theme.Raised);
		manual.Foreground = Theme.B(Theme.Text);
		manual.BorderBrush = Theme.B(Theme.Border);
		stackPanel.Children.Add(T("دارایی\u200cهای فهرست", 17.0, Theme.Text, bold: true));
		TextBox filter = new TextBox
		{
			Margin = new Thickness(0.0, 7.0, 0.0, 7.0),
			Padding = new Thickness(6.0),
			ToolTip = Appearance.L("جست\u200cوجوی نام یا نماد")
		};
		stackPanel.Children.Add(filter);
		Appearance.LocalizeInput(filter);
		filter.Background = Theme.B(Theme.Raised);
		filter.Foreground = Theme.B(Theme.Text);
		filter.BorderBrush = Theme.B(Theme.Border);
		Dictionary<string, CheckBox> checks = new Dictionary<string, CheckBox>();
		foreach (Asset asset in assets)
		{
			CheckBox checkBox = new CheckBox();
			checkBox.Content = T(asset.Name + "   ·   " + asset.Code, 13.0, Theme.Text);
			checkBox.IsChecked = prefs.Watch.Contains(asset.Id);
			checkBox.FlowDirection = FlowDirection.LeftToRight;
			checkBox.Foreground = Theme.B(Theme.Text);
			checkBox.Margin = new Thickness(2.0, 5.0, 2.0, 5.0);
			CheckBox checkBox2 = checkBox;
			checks[asset.Id] = checkBox2;
			stackPanel.Children.Add(checkBox2);
		}
		filter.TextChanged += delegate
		{
			foreach (Asset asset2 in assets)
			{
				checks[asset2.Id].Visibility = ((Appearance.NormalizeDigits(asset2.Name + " " + Appearance.L(asset2.Name) + " " + asset2.Code).IndexOf(Appearance.NormalizeDigits(filter.Text), StringComparison.OrdinalIgnoreCase) < 0) ? Visibility.Collapsed : Visibility.Visible);
			}
		};
		TextBlock error = T("", 12.0, "#F07884");
		stackPanel.Children.Add(error);
		StackPanel stackPanel2 = Row();
		stackPanel2.Margin = new Thickness(0.0, 12.0, 0.0, 0.0);
		stackPanel2.Children.Add(Btn("ذخیره", delegate
		{
			string text = manual.Text.Trim().Replace("٬", "").Replace(",", "")
				.Replace("٫", ".");
			for (int i = 0; i < 10; i++)
			{
				text = text.Replace((char)(1776 + i), (char)(48 + i)).Replace((char)(1632 + i), (char)(48 + i));
			}
			if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var result) || double.IsNaN(result) || double.IsInfinity(result) || result < 0.0)
			{
				error.Text = Appearance.L("نرخ دستی معتبر نیست.");
			}
			else
			{
				string s = Appearance.NormalizeDigits(alertPercent.Text.Trim()).Replace("٫", ".");
				if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var result2) || double.IsNaN(result2) || double.IsInfinity(result2) || result2 < 0.1 || result2 > 100.0)
				{
					error.Text = Appearance.L("آستانه باید بین ۰٫۱ و ۱۰۰ درصد باشد.");
				}
				else
				{
					int num = alertWindows[Math.Max(0, alertWindow.SelectedIndex)];
					List<string> list = (from a in assets
						where checks[a.Id].IsChecked == true
						select a.Id).ToList();
					if (list.Count == 0)
					{
						error.Text = Appearance.L("حداقل یک دارایی انتخاب کنید.");
					}
					else
					{
						prefs.Watch = prefs.Watch.Where(list.Contains).Concat(list.Where((string id) => !prefs.Watch.Contains(id))).ToList();
						prefs.Refresh = ((refresh.SelectedIndex >= 0) ? refreshValues[refresh.SelectedIndex] : 60);
						prefs.ManualToman = result;
						if (prefs.AlertsEnabled != (alertsEnabled.IsChecked == true) || prefs.AlertPercent != result2 || prefs.AlertMinutes != num)
						{
							alertMonitor.Reset();
						}
						prefs.AlertsEnabled = alertsEnabled.IsChecked == true;
						prefs.AlertPercent = result2;
						prefs.AlertMinutes = num;
						try
						{
							Startup.Set(startup.IsChecked == true);
						}
						catch (Exception)
						{
							error.Text = Appearance.L("ذخیره اجرای خودکار ممکن نشد.");
							return;
						}
						prefs.ThemeMode = ((themeChoice.SelectedIndex == 1) ? "dark" : ((themeChoice.SelectedIndex == 2) ? "light" : "system"));
						prefs.Language = ((languageChoice.SelectedIndex == 1) ? "en" : "fa");
						Appearance.Apply(prefs);
						prefs.Light = Theme.Light;
						BuildStyle();
						Save();
						SetTimer();
						if (!prefs.Watch.Contains(selected.Id))
						{
							selected = assets.First((Asset a) => a.Id == prefs.Watch[0]);
							generation++;
						}
						win.Close();
						Render();
						if (!preview)
						{
							RequestRefresh();
						}
					}
				}
			}
		}, active: true));
		stackPanel2.Children.Add(Btn("انصراف", delegate
		{
			win.Close();
		}));
		stackPanel.Children.Add(stackPanel2);
		WindowFade.ShowDialog(win);
	}

	private void Demo()
	{
		Dictionary<string, double> dictionary = new Dictionary<string, double>();
		dictionary.Add("USD-IRT", 287000.0);
		dictionary.Add("USDT-IRT", 289000.0);
		dictionary.Add("BTC-IRT", 14480000000.0);
		dictionary.Add("ETH-IRT", 459000000.0);
		dictionary.Add("GOLD18", 24660000.0);
		dictionary.Add("EUR", 307350.0);
		dictionary.Add("GBP", 367450.0);
		dictionary.Add("XAU", 1059404266.0);
		dictionary.Add("BTC", 14480000000.0);
		dictionary.Add("ETH", 459000000.0);
		dictionary.Add("USDT", 289000.0);
		dictionary.Add("AED", 78150.0);
		dictionary.Add("TRY", 5560.0);
		dictionary.Add("CAD", 200150.0);
		Dictionary<string, double> dictionary2 = dictionary;
		Dictionary<string, double> dictionary3 = new Dictionary<string, double>();
		dictionary3.Add("USD-IRT", -1200.0);
		dictionary3.Add("EUR", -1300.0);
		dictionary3.Add("GOLD18", -136200.0);
		dictionary3.Add("BTC-IRT", 229000000.0);
		dictionary3.Add("BTC", 229000000.0);
		dictionary3.Add("GBP", -1550.0);
		dictionary3.Add("CAD", -800.0);
		dictionary3.Add("AED", -350.0);
		dictionary3.Add("TRY", -25.0);
		Dictionary<string, double> dictionary4 = dictionary3;
		for (int j = 0; j < assets.Count; j++)
		{
			Asset asset = assets[j];
			if (!dictionary2.TryGetValue(asset.Id, out var v))
			{
				v = 286750.0 / (1.0 + (double)j * 0.12);
			}
			asset.Price = v;
			asset.Change = (dictionary4.TryGetValue(asset.Id, out var value) ? (value / (v - value) * 100.0) : ((double)((j % 4 != 2) ? 1 : (-1)) * (0.4 + (double)j * 0.21)));
			asset.Source = "داده\u0654 نمونه";
			asset.Updated = DateTime.Now;
			asset.History = (from i in Enumerable.Range(0, 80)
				select new PointValue(DateTime.Now.AddDays(-30.0 + 30.0 * (double)i / 79.0), v * (0.93 + 0.07 * (double)i / 79.0 + 0.012 * Math.Sin((double)i * 0.31 + (double)j) + 0.006 * Math.Sin((double)i * 1.7)))).ToList();
		}
	}

	private Border MarketPanel(UIElement child, double radius, string color)
	{
		Border border = new Border();
		border.Background = Theme.B(color);
		border.CornerRadius = new CornerRadius(radius);
		border.Child = child;
		return border;
	}

	private Button MarketButton(string text, Action action, double size = 20.0)
	{
		Button button = Btn(text, action);
		button.FontSize = size;
		button.Margin = new Thickness(0.0);
		button.Background = Brushes.Transparent;
		button.BorderThickness = new Thickness(0.0);
		button.Foreground = Theme.B(MarketVisuals.Ink);
		button.Padding = new Thickness(12.0, 5.0, 12.0, 5.0);
		return button;
	}

	private void Render()
	{
		if (cardDragActive)
		{
			renderPending = true;
			return;
		}
		UpdateWidgets();
		root = new DockPanel { LastChildFill = true };
		base.Content = root;
		UpdateBackdrop();
		status = T(preview ? "پیش‌نمایش · داده‌های نمونه" : "آماده", 11.0, MarketVisuals.Subtle);
		status.Visibility = Visibility.Collapsed;
		var header = DashboardHeader();
		DockPanel.SetDock(header, Dock.Top);
		root.Children.Add(header);
		Grid grid3 = new Grid();
		grid3.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid3.ColumnDefinitions.Add(new ColumnDefinition());
		grid3.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid3.Children.Add(status);
		Button button = MarketButton("+", Settings, 28.0);
		button.ToolTip = Appearance.L("مدیریت دارایی\u200cها");
		grid3.Children.Add(button);
		Button button2 = MarketButton("↻", RequestRefresh, 23.0);
		button2.SetBinding(FrameworkElement.ToolTipProperty, new Binding("Text")
		{
			Source = status
		});
		button2.HorizontalAlignment = HorizontalAlignment.Center;
		Grid.SetColumn(button2, 1);
		grid3.Children.Add(button2);
		Button more = null;
		more = MarketButton("···", delegate
		{
			FadingMenu fadingMenu = new FadingMenu();
			fadingMenu.Add(() => Appearance.L("تنظیمات"), Settings);
			fadingMenu.Add(() => Appearance.L("ساخت ویجت ترکیبی"), CreateCombinedWidget);
			fadingMenu.Add(() => Appearance.L("ساخت ویجت"), delegate
			{
				OpenWidget(selected.Id);
			});
			fadingMenu.Add(() => Appearance.L("مرتب\u200cسازی ارزها"), ReorderWatch);
			fadingMenu.Add(() => Appearance.L("جست\u200cوجوی نام یا نماد…"), delegate
			{
				searchVisible = !searchVisible;
				marketQuery = "";
				Render();
			});
			fadingMenu.Add(() => Appearance.L("نمایش فهرست"), delegate
			{
				prefs.List = !prefs.List;
				Save();
				Render();
			}, () => prefs.List);
			fadingMenu.Add(() => Appearance.L("هشدارهای اخیر"), ShowRecentAlerts);
			fadingMenu.Add(() => Appearance.L("کمینه کردن"), delegate
			{
				base.WindowState = WindowState.Minimized;
			});
			fadingMenu.Add(() => Appearance.L("خروج"), ExitApp);
			fadingMenu.ShowAt(more);
		}, 24.0);
		more.ToolTip = Appearance.L("تنظیمات");
		Grid.SetColumn(more, 2);
		grid3.Children.Add(more);
		Border border = MarketPanel(grid3, 22.0, Theme.Light ? "#DFD9D5" : "#303037");
		border.Padding = new Thickness(10.0, 2.0, 10.0, 2.0);
		border.Margin = new Thickness(24.0, 10.0, 24.0, 16.0);
		DockPanel.SetDock(border, Dock.Bottom);
		root.Children.Add(border);
		ScrollViewer scrollViewer = new ScrollViewer();
		scrollViewer.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
		scrollViewer.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
		ScrollViewer scrollViewer2 = scrollViewer;
		body = Col();
		body.Margin = new Thickness(18.0, 0.0, 18.0, 8.0);
		scrollViewer2.Content = body;
		root.Children.Add(scrollViewer2);
		StackPanel cards = Col();
		if (searchVisible)
		{
			TextBox searchBox = new TextBox
			{
				Text = marketQuery,
				FlowDirection = Appearance.English ? FlowDirection.LeftToRight : FlowDirection.RightToLeft,
				FontSize = 16.0,
				Padding = new Thickness(12.0, 8.0, 12.0, 8.0),
				Background = Theme.B(MarketVisuals.Card),
				Foreground = Theme.B(MarketVisuals.Ink),
				BorderBrush = Theme.B(MarketVisuals.Line),
				Margin = new Thickness(6.0, 0.0, 6.0, 8.0),
				ToolTip = Appearance.L("جست\u200cوجوی نام یا نماد…")
			};
			Appearance.LocalizeInput(searchBox);
			body.Children.Add(searchBox);
			searchBox.TextChanged += delegate
			{
				marketQuery = searchBox.Text;
				FillCards(cards);
			};
		}
		body.Children.Add(cards);
		FillCards(cards);
		if (detailWindow != null)
		{
			RenderDetail();
		}
	}

	private void FillCards(StackPanel host)
	{
		host.Children.Clear();
		List<Asset> list = (from a in prefs.Watch.Select(FindAsset)
			where a != null && (string.IsNullOrWhiteSpace(marketQuery) || Appearance.NormalizeDigits(a.Name + " " + Appearance.L(a.Name) + " " + a.Code).IndexOf(Appearance.NormalizeDigits(marketQuery), StringComparison.OrdinalIgnoreCase) >= 0)
			select a).ToList();
		WrapPanel panel = new WrapPanel
		{
			AllowDrop = true,
			Background = Brushes.Transparent
		};
		host.Children.Add(panel);
		foreach (Asset item in list)
		{
			Border border = Card(item);
			border.Tag = item.Id;
			border.Margin = new Thickness(6.0);
			border.Width = 240.0;
			border.Height = 180.0;
			panel.Children.Add(border);
		}
		WireCardDrag(panel);
		Action<double> resize = delegate(double width)
		{
			if (width <= 24.0)
			{
				return;
			}
			if (prefs.List)
			{
				foreach (FrameworkElement child in panel.Children)
				{
					child.Width = width - 12.0;
					child.Height = 76.0;
				}
				return;
			}
			int num = ((width >= 880.0) ? 4 : ((width >= 620.0) ? 3 : ((!(width >= 380.0)) ? 1 : 2)));
			double num2 = Math.Max(1.0, (width - (double)(num * 12)) / (double)num);
			foreach (FrameworkElement child2 in panel.Children)
			{
				child2.Width = num2;
				child2.Height = Math.Max(145.0, Math.Min(265.0, num2 * 0.74));
			}
		};
		panel.SizeChanged += delegate(object s, SizeChangedEventArgs e)
		{
			resize(e.NewSize.Width);
		};
		if (list.Count == 0)
		{
			host.Children.Add(T("موردی پیدا نشد.", 15.0, MarketVisuals.Subtle));
		}
	}

	private Border Card(Asset a)
	{
		if (prefs.List)
		{
			return ListCard(a);
		}
		Grid grid = new Grid();
		grid.Margin = new Thickness(18.0, 16.0, 18.0, 16.0);
		Grid grid2 = grid;
		grid2.RowDefinitions.Add(new RowDefinition
		{
			Height = GridLength.Auto
		});
		grid2.RowDefinitions.Add(new RowDefinition());
		Grid grid3 = new Grid();
		grid3.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid3.ColumnDefinitions.Add(new ColumnDefinition());
		AssetBadge assetBadge = new AssetBadge(a, 40.0);
		assetBadge.VerticalAlignment = VerticalAlignment.Top;
		AssetBadge element = assetBadge;
		grid3.Children.Add(element);
		StackPanel stackPanel = Col();
		stackPanel.HorizontalAlignment = HorizontalAlignment.Right;
		stackPanel.Margin = new Thickness(8.0, 0.0, 0.0, 0.0);
		TextBlock textBlock = T(a.Name, 16.0, MarketVisuals.Ink, bold: true);
		textBlock.TextAlignment = TextAlignment.Right;
		textBlock.TextTrimming = TextTrimming.CharacterEllipsis;
		TextBlock textBlock2 = T(a.Code, 13.0, MarketVisuals.Subtle);
		textBlock2.TextAlignment = TextAlignment.Right;
		stackPanel.Children.Add(textBlock);
		stackPanel.Children.Add(textBlock2);
		Grid.SetColumn(stackPanel, 1);
		grid3.Children.Add(stackPanel);
		grid2.Children.Add(grid3);
		StackPanel stackPanel2 = Col();
		stackPanel2.VerticalAlignment = VerticalAlignment.Bottom;
		stackPanel2.Children.Add(T(MarketVisuals.Delta(a, compact: true), 23.0, TrendColor(a, chart: false), bold: true));
		TextBlock child = T(a.Price.HasValue ? MarketVisuals.Amount(a.Price.Value) : "—", 40.0, MarketVisuals.Ink, bold: true);
		stackPanel2.Children.Add(new Viewbox
		{
			Stretch = Stretch.Uniform,
			StretchDirection = StretchDirection.DownOnly,
			HorizontalAlignment = HorizontalAlignment.Left,
			MaxHeight = 52.0,
			Child = child
		});
		Grid.SetRow(stackPanel2, 1);
		grid2.Children.Add(stackPanel2);
		return WireCard(MarketPanel(grid2, 24.0, MarketVisuals.Card), a);
	}

	private Border ListCard(Asset a)
	{
		Grid grid = new Grid();
		grid.Margin = new Thickness(16.0, 8.0, 16.0, 8.0);
		Grid grid2 = grid;
		grid2.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid2.ColumnDefinitions.Add(new ColumnDefinition());
		grid2.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid2.Children.Add(new AssetBadge(a, 40.0));
		StackPanel stackPanel = Col();
		stackPanel.Margin = new Thickness(14.0, 0.0, 22.0, 0.0);
		stackPanel.HorizontalAlignment = HorizontalAlignment.Left;
		stackPanel.VerticalAlignment = VerticalAlignment.Center;
		stackPanel.Children.Add(T(a.Name, 17.0, MarketVisuals.Ink, bold: true));
		stackPanel.Children.Add(T(a.Code, 13.0, MarketVisuals.Subtle));
		Grid.SetColumn(stackPanel, 1);
		grid2.Children.Add(stackPanel);
		StackPanel stackPanel2 = Col();
		stackPanel2.VerticalAlignment = VerticalAlignment.Center;
		stackPanel2.Children.Add(T(a.Price.HasValue ? MarketVisuals.Amount(a.Price.Value) : "—", 20.0, MarketVisuals.Ink, bold: true));
		stackPanel2.Children.Add(T(MarketVisuals.Delta(a, compact: true), 14.0, TrendColor(a, chart: false), bold: true));
		Grid.SetColumn(stackPanel2, 2);
		grid2.Children.Add(stackPanel2);
		return WireCard(MarketPanel(grid2, 18.0, MarketVisuals.Card), a);
	}

	private Border WireCard(Border b, Asset a)
	{
		b.Cursor = Cursors.Hand;
		AutomationProperties.SetName(b, Appearance.L(a.Name) + " · " + a.Code);
		b.ToolTip = Appearance.L(a.Name) + " · " + a.Code + " · " + Appearance.L("تومان");
		FadingMenu fadingMenu = new FadingMenu();
		fadingMenu.Add(() => Appearance.L("ساخت ویجت برای " + a.Name), delegate
		{
			OpenWidget(a.Id);
		});
		fadingMenu.Add(() => Appearance.L("نمایش کنار ساعت"), delegate
		{
			ToggleTaskbar(a.Id);
		}, () => HasTaskbar(a.Id));
		fadingMenu.Add(() => Appearance.L("تنظیم رنگ روند"), delegate
		{
			ConfigureTrend(a.Id);
		});
		fadingMenu.Add(() => Appearance.L("جابه\u200cجایی به بالا"), delegate
		{
			MoveWatch(a.Id, -1);
		});
		fadingMenu.Add(() => Appearance.L("جابه\u200cجایی به پایین"), delegate
		{
			MoveWatch(a.Id, 1);
		});
		fadingMenu.Attach(b);
		return b;
	}

	private void SelectAsset(Asset a)
	{
		if (a == null)
		{
			return;
		}
		fadeHero = detailWindow != null && selected != a;
		selected = a;
		period = "1D";
		if (detailWindow == null)
		{
			double width = Math.Min(650.0, Math.Max(390.0, SystemParameters.WorkArea.Width - 50.0));
			double height = Math.Min(700.0, Math.Max(430.0, SystemParameters.WorkArea.Height - 50.0));
			detailWindow = new Window
			{
				Title = Appearance.L(a.Name),
				Owner = this,
				Width = width,
				Height = height,
				WindowStyle = WindowStyle.None,
				AllowsTransparency = true,
				Background = Brushes.Transparent,
				ResizeMode = ResizeMode.NoResize,
				ShowInTaskbar = false,
				WindowStartupLocation = WindowStartupLocation.CenterOwner
			};
			if (preview && base.Left < -1000.0)
			{
				detailWindow.WindowStartupLocation = WindowStartupLocation.Manual;
				detailWindow.Left = -12000.0;
				detailWindow.Top = -12000.0;
			}
			detailHost = new Grid();
			detailWindow.Content = detailHost;
			Window opened = detailWindow;
			opened.Closed += delegate
			{
				if (detailWindow == opened)
				{
					detailWindow = null;
					detailHost = null;
					heroPanel = null;
					detailClosing = false;
				}
			};
			opened.KeyDown += delegate(object s, KeyEventArgs e)
			{
				if (e.Key == Key.Escape)
				{
					e.Handled = true;
					CloseDetail();
				}
			};
			opened.ContentRendered += delegate
			{
				if (SystemParameters.ClientAreaAnimation)
				{
					opened.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(160.0)));
				}
			};
		}
		detailWindow.Title = Appearance.L(a.Name);
		LoadSelected();
		if (!detailWindow.IsVisible)
		{
			detailWindow.Show();
		}
		else
		{
			detailWindow.Activate();
		}
	}

	public Window PreviewDetail(string id)
	{
		if (!preview)
		{
			throw new InvalidOperationException("Preview mode required.");
		}
		SelectAsset(FindAsset(id));
		return detailWindow;
	}

	private void CloseDetail()
	{
		if (detailWindow == null || detailClosing)
		{
			return;
		}
		Window window = detailWindow;
		detailClosing = true;
		if (!SystemParameters.ClientAreaAnimation)
		{
			window.Close();
			return;
		}
		DoubleAnimation doubleAnimation = new DoubleAnimation(window.Opacity, 0.0, TimeSpan.FromMilliseconds(130.0));
		doubleAnimation.Completed += delegate
		{
			window.Close();
		};
		window.BeginAnimation(UIElement.OpacityProperty, doubleAnimation);
	}

	private void RenderDetail()
	{
		if (detailWindow == null || detailHost == null)
		{
			return;
		}
		detailHost.Children.Clear();
		Grid grid = new Grid();
		grid.Margin = new Thickness(20.0, 18.0, 20.0, 18.0);
		Grid grid2 = grid;
		grid2.RowDefinitions.Add(new RowDefinition
		{
			Height = GridLength.Auto
		});
		grid2.RowDefinitions.Add(new RowDefinition
		{
			Height = GridLength.Auto
		});
		grid2.RowDefinitions.Add(new RowDefinition());
		grid2.RowDefinitions.Add(new RowDefinition
		{
			Height = GridLength.Auto
		});
		Grid grid3 = new Grid();
		grid3.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid3.ColumnDefinitions.Add(new ColumnDefinition());
		grid3.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid3.Children.Add(new AssetBadge(selected, 46.0));
		StackPanel stackPanel = Col();
		stackPanel.Margin = new Thickness(12.0, 0.0, 22.0, 0.0);
		stackPanel.VerticalAlignment = VerticalAlignment.Center;
		var title = T(selected.Name, 21.0, MarketVisuals.Ink, bold: true);
		title.TextTrimming = TextTrimming.CharacterEllipsis;
		title.ToolTip = title.Text;
		var symbol = T(selected.Code, 15.0, MarketVisuals.Subtle);
		symbol.TextTrimming = TextTrimming.CharacterEllipsis;
		stackPanel.Children.Add(title);
		stackPanel.Children.Add(symbol);
		Grid.SetColumn(stackPanel, 1);
		grid3.Children.Add(stackPanel);
		Button close = MarketButton("×", CloseDetail, 26.0);
		close.ToolTip = Appearance.L("بستن نمودار");
		AutomationProperties.SetName(close, (string)close.ToolTip);
		close.Template = (ControlTemplate)XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'>\n   <Border Background='{TemplateBinding Background}' CornerRadius='24'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>\n  </ControlTemplate>");
		close.Background = Theme.B(Theme.Light ? "#EAE8E6" : "#34343B");
		close.Width = 42.0;
		close.Height = 42.0;
		grid3.Background = Brushes.Transparent;
		grid3.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
		{
			if (!close.IsMouseOver && e.LeftButton == MouseButtonState.Pressed)
			{
				detailWindow.DragMove();
			}
		};
		Grid.SetColumn(close, 2);
		grid3.Children.Add(close);
		grid2.Children.Add(grid3);
		StackPanel stackPanel2 = Col();
		stackPanel2.Margin = new Thickness(0.0, 18.0, 0.0, 8.0);
		stackPanel2.Children.Add(T(MarketVisuals.Delta(selected), 22.0, TrendColor(selected, chart: false), bold: true));
		TextBlock price = T(selected.Price.HasValue ? Plot.Format(selected.Price.Value) : "—", 46.0, MarketVisuals.Ink, bold: true);
		stackPanel2.Children.Add(price);
		string text = "—";
		string text2 = "—";
		if (loadingAsset != selected && selected.History != null && selected.History.Count >= 2)
		{
			text = MarketVisuals.Amount(selected.History.Max((PointValue x) => x.Value));
			text2 = MarketVisuals.Amount(selected.History.Min((PointValue x) => x.Value));
		}
		string bounds = Appearance.English ? "H: " + text + "   L: " + text2
			: "بیشترین " + text + "     کمترین " + text2;
		TextBlock extremes = T(bounds, 15.0, MarketVisuals.Subtle, bold: true);
		extremes.Margin = new Thickness(0.0, 6.0, 0.0, 0.0);
		stackPanel2.Children.Add(extremes);
		Grid.SetRow(stackPanel2, 1);
		grid2.Children.Add(stackPanel2);
		UIElement element;
		if (loadingAsset == selected && loadingPeriod == period)
		{
			element = new ChartLoadingIndicator();
		}
		else
		{
			Plot plot = new Plot();
			plot.Modern = true;
			plot.Points = selected.History;
			plot.Color = TrendColor(selected, chart: true);
			Plot plot2 = plot;
			string current = price.Text;
			string rangeLabel = extremes.Text;
			plot2.HoverPointChanged += delegate(PointValue pointValue)
			{
				ChartEffects.Transition(price, (pointValue == null) ? current : Plot.Format(pointValue.Value));
				extremes.Text = ((pointValue == null) ? rangeLabel : Plot.DateLabel(pointValue.Time, withTime: true));
			};
			symbol.ToolTip = (string.IsNullOrEmpty(selected.HistoryNote) ? selected.Source : selected.HistoryNote);
			element = plot2;
		}
		Grid grid4 = new Grid();
		grid4.MinHeight = 80.0;
		grid4.Margin = new Thickness(0.0, 6.0, 0.0, 8.0);
		Grid grid5 = grid4;
		grid5.Background = Brushes.Transparent;
		grid5.Children.Add(element);
		Grid.SetRow(grid5, 2);
		grid2.Children.Add(grid5);
		Grid grid6 = new Grid();
		string[] array = { "1D", "1W", "1M", "1Y", "5Y", "Max" };
		string[] captions = Appearance.English
			? new[] { "1D", "1W", "1M", "1Y", "5Y", "All" }
			: new[] { "روز", "هفته", "ماه", "سال", "۵ سال", "همه" };
		for (int num = 0; num < array.Length; num++)
		{
			string p = array[num];
			grid6.ColumnDefinitions.Add(new ColumnDefinition());
			Button button = MarketButton(captions[num], delegate
			{
				if (period != p)
				{
					period = p;
					LoadSelected();
				}
			}, 15.0);
			button.Padding = new Thickness(3, 5, 3, 5);
			button.FlowDirection = Appearance.English ? FlowDirection.LeftToRight : FlowDirection.RightToLeft;
			button.FontWeight = ((period == p) ? FontWeights.SemiBold : FontWeights.Normal);
			if (period == p)
			{
				button.Background = Theme.B(MarketVisuals.Card);
				button.BorderThickness = new Thickness(1.0);
				button.BorderBrush = Theme.B(MarketVisuals.Line);
			}
			Grid.SetColumn(button, num);
			grid6.Children.Add(button);
		}
		Border border = MarketPanel(grid6, 12.0, Theme.Light ? "#E9E7E5" : "#34343B");
		border.Padding = new Thickness(3.0);
		Grid.SetRow(border, 3);
		grid2.Children.Add(border);
		Border border2 = (heroPanel = MarketPanel(grid2, 24.0, Theme.Light ? "#FAFAF9" : "#24242B"));
		border2.ClipToBounds = true;
		if (element is Plot historyPlot)
		{
			// The chart and its margins are a single horizontal time selector.
			// Keep the title bar and period controls available for dragging/clicking.
			border2.PreviewMouseMove += (sender, e) =>
			{
				var position = e.GetPosition(historyPlot);
				var inHeader = e.GetPosition(grid3).Y <= grid3.ActualHeight;
				var inControls = e.GetPosition(border).Y >= 0;
				if (inHeader || inControls || e.LeftButton == MouseButtonState.Pressed)
					historyPlot.ClearHover();
				else
					historyPlot.HoverAt(position.X);
			};
			border2.MouseLeave += delegate { historyPlot.ClearHover(); };
		}
		detailHost.Children.Add(border2);
		if (fadeHero && SystemParameters.ClientAreaAnimation)
		{
			border2.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.65, 1.0, TimeSpan.FromMilliseconds(130.0)));
		}
		fadeHero = false;
	}
}
