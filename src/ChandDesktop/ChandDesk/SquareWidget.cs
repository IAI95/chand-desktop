using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace ChandDesk;

public class SquareWidget : Window
{
	private readonly MainWindow app;

	private readonly WidgetPrefs prefs;

	private TextBlock date;

	private TextBlock name;

	private TextBlock price;

	private TextBlock change;

	private TextBlock source;

	private Plot plot;

	private Border card;

	private Grid grid;

	private Viewbox view;

	private HwndSource hwndSource;

	private DispatcherTimer clock;

	private StackPanel multiRows;

	private bool pressed;

	private Point pressPoint;

	private bool resizing;

	private WidgetEdge resizeEdge;

	private Point resizeScreen;

	private double resizeLeft;

	private double resizeTop;

	private double resizeSize;

	private static readonly string[] Months = new string[12]
	{
		"فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور", "مهر", "آبان", "آذر", "دی",
		"بهمن", "اسفند"
	};

	private static readonly string[] Days = new string[7] { "یکشنبه", "دوشنبه", "سه\u200cشنبه", "چهارشنبه", "پنجشنبه", "جمعه", "شنبه" };

	private static readonly string[] EnMonths = new string[12]
	{
		"Farvardin", "Ordibehesht", "Khordad", "Tir", "Mordad", "Shahrivar", "Mehr", "Aban", "Azar", "Dey",
		"Bahman", "Esfand"
	};

	private static readonly string[] EnDays = new string[7] { "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday" };

	private static string Fa(string s)
	{
		for (int i = 0; i < 10; i++)
		{
			s = s.Replace((char)(48 + i), (char)(1776 + i));
		}
		return s;
	}

	private static string Today()
	{
		DateTime now = DateTime.Now;
		PersianCalendar persianCalendar = new PersianCalendar();
		if (Appearance.English)
		{
			return Appearance.TodayLong(now);
		}
		return Days[(int)now.DayOfWeek] + "  " + Fa(persianCalendar.GetDayOfMonth(now).ToString()) + " " + Months[persianCalendar.GetMonth(now) - 1] + " " + Fa(persianCalendar.GetYear(now).ToString());
	}

	private TextBlock Text(string s, double size, string color, bool bold = false)
	{
		TextBlock textBlock = new TextBlock();
		textBlock.Text = Appearance.L(s);
		textBlock.FontSize = size;
		textBlock.Foreground = Theme.B(color);
		textBlock.FontWeight = (bold ? FontWeights.SemiBold : FontWeights.Normal);
		textBlock.TextAlignment = TextAlignment.Center;
		return textBlock;
	}

	public SquareWidget(MainWindow app, WidgetPrefs prefs)
	{
		SquareWidget squareWidget = this;
		this.app = app;
		this.prefs = prefs;
		base.Title = Appearance.L("چند") + " · " + ((app.FindAsset(prefs.Id) == null) ? prefs.Id : Appearance.L(app.FindAsset(prefs.Id).Name));
		base.WindowStyle = WindowStyle.None;
		base.AllowsTransparency = true;
		base.Background = Brushes.Transparent;
		base.ResizeMode = ResizeMode.NoResize;
		base.ShowInTaskbar = false;
		base.Topmost = prefs.Topmost;
		base.Width = (base.Height = Math.Max(90.0, Math.Min(500.0, (prefs.Size > 0.0) ? prefs.Size : 220.0)));
		base.Opacity = Math.Max(0.3, Math.Min(1.0, (prefs.Opacity > 0.0) ? prefs.Opacity : 0.92));
		Rect workArea = SystemParameters.WorkArea;
		base.Left = ((prefs.Left >= SystemParameters.VirtualScreenLeft && prefs.Left + base.Width <= SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth) ? prefs.Left : Math.Max(workArea.Left, workArea.Right - base.Width - 20.0));
		base.Top = ((prefs.Top >= SystemParameters.VirtualScreenTop && prefs.Top + base.Height <= SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight) ? prefs.Top : (workArea.Top + 20.0));
		date = Text(Today(), 12.0, Theme.Muted);
		date.Margin = new Thickness(0.0, 0.0, 0.0, 9.0);
		name = Text("", 19.0, Theme.Text, bold: true);
		price = Text("", 28.0, Theme.Text, bold: true);
		view = new Viewbox
		{
			Stretch = Stretch.Uniform,
			StretchDirection = StretchDirection.DownOnly,
			Child = price,
			MaxHeight = 36.0
		};
		change = Text("", 12.0, Theme.Accent);
		plot = new Plot
		{
			Mini = true,
			Color = Theme.Accent,
			Margin = new Thickness(3.0, 2.0, 3.0, 2.0)
		};
		source = Text("تومان", 11.0, Theme.Muted);
		if (app.WidgetAssets(prefs).Count > 1)
		{
			multiRows = new StackPanel();
			Grid grid = new Grid
			{
				Margin = new Thickness(12.0, 10.0, 12.0, 8.0)
			};
			grid.RowDefinitions.Add(new RowDefinition
			{
				Height = GridLength.Auto
			});
			grid.RowDefinitions.Add(new RowDefinition());
			grid.Children.Add(date);
			ScrollViewer element = new ScrollViewer
			{
				Content = multiRows,
				VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
				HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
			};
			Grid.SetRow(element, 1);
			grid.Children.Add(element);
			this.grid = null;
			card = new Border
			{
				Background = Theme.B(Theme.Panel),
				BorderBrush = Theme.B(Theme.Border),
				BorderThickness = new Thickness(1.0),
				CornerRadius = new CornerRadius(22.0),
				Child = grid
			};
		}
		else
		{
			this.grid = new Grid
			{
				Margin = new Thickness(12.0, 12.0, 12.0, 10.0)
			};
			for (int i = 0; i < 5; i++)
			{
				this.grid.RowDefinitions.Add(new RowDefinition
				{
					Height = ((i == 3) ? new GridLength(1.0, GridUnitType.Star) : GridLength.Auto)
				});
			}
			this.grid.Children.Add(date);
			Grid.SetRow(name, 1);
			this.grid.Children.Add(name);
			Grid.SetRow(view, 2);
			this.grid.Children.Add(view);
			Grid grid2 = new Grid
			{
				RowDefinitions =
				{
					new RowDefinition
					{
						Height = GridLength.Auto
					},
					new RowDefinition()
				},
				Children = { (UIElement)change }
			};
			Grid.SetRow(plot, 1);
			grid2.Children.Add(plot);
			Grid.SetRow(grid2, 3);
			this.grid.Children.Add(grid2);
			Grid.SetRow(source, 4);
			this.grid.Children.Add(source);
			card = new Border
			{
				Background = Theme.B(Theme.Panel),
				BorderBrush = Theme.B(Theme.Border),
				BorderThickness = new Thickness(1.0),
				CornerRadius = new CornerRadius(22.0),
				Child = this.grid
			};
		}
		base.Content = card;
		FadingMenu fadingMenu = new FadingMenu();
		fadingMenu.Add(() => Appearance.L("نمایش برنامه"), delegate
		{
			app.OpenDashboard();
		});
		if (prefs.AssetIds != null && prefs.AssetIds.Count > 1)
		{
			fadingMenu.Add(() => Appearance.L("انتخاب و ترتیب دارایی\u200cها"), delegate
			{
				app.EditCombinedWidget(prefs);
			});
		}
		fadingMenu.Add(() => Appearance.L("تنظیم شفافیت و اندازه"), Configure);
		fadingMenu.Add(() => Appearance.L("نمایش کنار ساعت"), delegate
		{
			app.ToggleTaskbar(prefs.Id);
		}, () => app.HasTaskbar(prefs.Id));
		fadingMenu.Add(() => Appearance.L("بستن این ویجت"), delegate
		{
			Close();
		});
		fadingMenu.Add(() => Appearance.L("خروج از چند"), delegate
		{
			app.ExitApp();
		});
		fadingMenu.Attach(this);
		base.ToolTip = Appearance.L("برای تنظیمات کلیک راست کنید");
		base.PreviewMouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
		{
			Point position = e.GetPosition(this);
			WidgetEdge widgetEdge = WidgetResize.Hit(position, base.ActualWidth, base.ActualHeight);
			if (widgetEdge != WidgetEdge.None)
			{
				resizeEdge = widgetEdge;
				resizeScreen = PointToScreen(position);
				resizeLeft = base.Left;
				resizeTop = base.Top;
				resizeSize = base.Width;
				resizing = Mouse.Capture(this);
				pressed = false;
				if (resizing)
				{
					base.Cursor = WidgetResize.CursorFor(widgetEdge);
					e.Handled = true;
					return;
				}
			}
			if (!IsScrollControl(e.OriginalSource))
			{
				pressed = true;
				pressPoint = position;
			}
		};
		base.PreviewMouseMove += delegate(object s, MouseEventArgs e)
		{
			if (squareWidget.resizing)
			{
				Point point = squareWidget.PointToScreen(e.GetPosition(squareWidget));
				Vector vector = point - squareWidget.resizeScreen;
				PresentationSource presentationSource = PresentationSource.FromVisual(squareWidget);
				if (presentationSource != null && presentationSource.CompositionTarget != null)
				{
					vector = presentationSource.CompositionTarget.TransformFromDevice.Transform(vector);
				}
				double num2 = WidgetResize.Size(squareWidget.resizeSize, squareWidget.resizeEdge, vector);
				SquareWidget squareWidget2 = squareWidget;
				double width = (squareWidget.Height = num2);
				squareWidget2.Width = width;
				if ((squareWidget.resizeEdge & WidgetEdge.Left) != WidgetEdge.None)
				{
					squareWidget.Left = squareWidget.resizeLeft + squareWidget.resizeSize - num2;
				}
				if ((squareWidget.resizeEdge & WidgetEdge.Top) != WidgetEdge.None)
				{
					squareWidget.Top = squareWidget.resizeTop + squareWidget.resizeSize - num2;
				}
				prefs.Size = num2;
				squareWidget.ApplySizeStyle();
				squareWidget.RefreshDisplay();
				e.Handled = true;
			}
			else
			{
				if (e.LeftButton == MouseButtonState.Released)
				{
					squareWidget.Cursor = WidgetResize.CursorFor(WidgetResize.Hit(e.GetPosition(squareWidget), squareWidget.ActualWidth, squareWidget.ActualHeight));
				}
				if (squareWidget.pressed && e.LeftButton == MouseButtonState.Pressed)
				{
					Point position = e.GetPosition(squareWidget);
					if (!(Math.Abs(position.X - squareWidget.pressPoint.X) < SystemParameters.MinimumHorizontalDragDistance) || !(Math.Abs(position.Y - squareWidget.pressPoint.Y) < SystemParameters.MinimumVerticalDragDistance))
					{
						squareWidget.pressed = false;
						try
						{
							squareWidget.DragMove();
							app.FinishWidgetDrag(squareWidget);
						}
						catch (InvalidOperationException)
						{
						}
					}
				}
			}
		};
		base.PreviewMouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
		{
			if (squareWidget.resizing)
			{
				squareWidget.FinishResize();
				e.Handled = true;
			}
			else if (squareWidget.pressed)
			{
				squareWidget.pressed = false;
				squareWidget.Dispatcher.BeginInvoke((Action)delegate
				{
					app.OpenDashboard();
				});
			}
		};
		base.LostMouseCapture += delegate
		{
			if (resizing && Mouse.Captured != this)
			{
				FinishResize();
			}
		};
		base.MouseLeave += delegate
		{
			if (!resizing)
			{
				base.Cursor = Cursors.Arrow;
			}
			if (Mouse.LeftButton != MouseButtonState.Pressed)
			{
				pressed = false;
			}
		};
		ApplySizeStyle();
		clock = new DispatcherTimer
		{
			Interval = TimeSpan.FromSeconds(30.0)
		};
		clock.Tick += delegate
		{
			date.Text = Today();
			RefreshDisplay();
		};
		clock.Start();
		base.Closed += delegate
		{
			clock.Stop();
			if (hwndSource != null && !hwndSource.IsDisposed)
			{
				hwndSource.RemoveHook(MovingHook);
			}
		};
		RefreshDisplay();
	}

	private void FinishResize()
	{
		if (resizing)
		{
			resizing = false;
			pressed = false;
			base.Cursor = Cursors.Arrow;
			if (Mouse.Captured == this)
			{
				Mouse.Capture(null);
			}
			prefs.Size = base.Width;
			RememberPosition();
			app.Persist();
		}
	}

	private static bool IsScrollControl(object source)
	{
		for (DependencyObject dependencyObject = source as DependencyObject; dependencyObject != null; dependencyObject = ((dependencyObject is Visual) ? VisualTreeHelper.GetParent(dependencyObject) : LogicalTreeHelper.GetParent(dependencyObject)))
		{
			if (dependencyObject is ScrollBar || dependencyObject is Thumb)
			{
				return true;
			}
		}
		return false;
	}

	protected override void OnSourceInitialized(EventArgs e)
	{
		base.OnSourceInitialized(e);
		hwndSource = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
		if (hwndSource != null)
		{
			hwndSource.AddHook(MovingHook);
		}
	}

	private IntPtr MovingHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
	{
		if (msg == 534 && lParam != IntPtr.Zero)
		{
			WidgetMagnet.Rect r = (WidgetMagnet.Rect)Marshal.PtrToStructure(lParam, typeof(WidgetMagnet.Rect));
			WidgetMagnet.Snap(this, ref r, app.WidgetWindows);
			Marshal.StructureToPtr(r, lParam, fDeleteOld: false);
		}
		return IntPtr.Zero;
	}

	public void RememberPosition()
	{
		prefs.Left = base.Left;
		prefs.Top = base.Top;
	}

	private void ApplySizeStyle()
	{
		if (multiRows != null)
		{
			card.CornerRadius = new CornerRadius((base.Width <= 150.0) ? 13 : 22);
			return;
		}
		bool flag = base.Width <= 150.0;
		grid.Margin = (flag ? new Thickness(6.0) : new Thickness(12.0, 12.0, 12.0, 10.0));
		date.FontSize = (flag ? 10 : 12);
		date.Margin = new Thickness(0.0, 0.0, 0.0, flag ? 3 : 9);
		name.FontSize = (flag ? 13 : 19);
		name.TextTrimming = TextTrimming.CharacterEllipsis;
		price.FontSize = (flag ? 18 : 28);
		view.MaxHeight = (flag ? 23 : 36);
		change.FontSize = (flag ? 10 : 12);
		source.FontSize = (flag ? 9 : 11);
		plot.Visibility = (flag ? Visibility.Collapsed : Visibility.Visible);
		card.CornerRadius = new CornerRadius(flag ? 13 : 22);
	}

	public void RefreshDisplay()
	{
		Asset asset = app.FindAsset(prefs.Id);
		if (asset != null)
		{
			card.Background = Theme.B(Theme.Panel);
			card.BorderBrush = Theme.B(Theme.Border);
			date.Foreground = Theme.B(Theme.Muted);
			TextBlock textBlock = name;
			Brush foreground = (price.Foreground = Theme.B(Theme.Text));
			textBlock.Foreground = foreground;
			source.Foreground = Theme.B(Theme.Muted);
			base.Title = Appearance.L("چند") + " · " + Appearance.L(asset.Name);
			base.ToolTip = Appearance.L("برای تنظیمات کلیک راست کنید");
			date.Text = ((base.Width <= 150.0) ? CompactDate() : Today());
			List<Asset> list = app.WidgetAssets(prefs);
			if (list.Count > 1)
			{
				RefreshComposite(list);
				return;
			}
			name.Text = ((base.Width <= 150.0) ? asset.Code : (Appearance.L(asset.Name) + "  ·  " + asset.Code));
			price.Text = (asset.Price.HasValue ? Plot.Format(asset.Price.Value) : "—");
			change.Text = (asset.Change.HasValue ? Appearance.Number(((asset.Change.Value >= 0.0) ? "+" : "") + asset.Change.Value.ToString("N2", CultureInfo.InvariantCulture) + "%") : "");
			change.Foreground = Theme.B(app.TrendColor(asset, chart: false));
			plot.Points = asset.History;
			plot.Color = app.TrendColor(asset, chart: true);
			plot.InvalidateVisual();
			source.Text = Appearance.L("تومان");
		}
	}

	private void RefreshComposite(List<Asset> list)
	{
		multiRows.Children.Clear();
		double num = Math.Max(24.0, (base.Height - 64.0 - (double)(3 * Math.Max(0, list.Count - 1))) / (double)Math.Max(1, list.Count));
		double num2 = Math.Max(16.0, Math.Min(38.0, num * 0.62));
		double num3 = Math.Max(9.0, Math.Min(17.0, num * 0.28));
		double fontSize = Math.Max(10.0, Math.Min(22.0, num * 0.37));
		foreach (Asset item in list)
		{
			Grid grid = new Grid();
			grid.Height = num;
			grid.Margin = new Thickness(0.0, 1.0, 0.0, 1.0);
			Grid grid2 = grid;
			grid2.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(num2 + 7.0)
			});
			grid2.ColumnDefinitions.Add(new ColumnDefinition());
			grid2.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = GridLength.Auto
			});
			FrameworkElement element;
			if (FlagBadge.Supports(item.Code))
			{
				FlagBadge flagBadge = new FlagBadge();
				flagBadge.Code = item.Code;
				flagBadge.Width = num2;
				flagBadge.Height = num2;
				flagBadge.VerticalAlignment = VerticalAlignment.Center;
				element = flagBadge;
			}
			else
			{
				Border border = new Border();
				border.Width = num2;
				border.Height = num2;
				border.CornerRadius = new CornerRadius(num2 / 2.0);
				border.Background = Theme.B(item.Color);
				border.VerticalAlignment = VerticalAlignment.Center;
				border.Child = new TextBlock
				{
					Text = item.Symbol,
					FontFamily = new FontFamily("Segoe UI Symbol"),
					FontWeight = FontWeights.Bold,
					FontSize = Math.Max(9.0, num2 * 0.46),
					Foreground = Brushes.White,
					HorizontalAlignment = HorizontalAlignment.Center,
					VerticalAlignment = VerticalAlignment.Center
				};
				element = border;
			}
			grid2.Children.Add(element);
			StackPanel stackPanel = new StackPanel();
			stackPanel.VerticalAlignment = VerticalAlignment.Center;
			StackPanel stackPanel2 = stackPanel;
			stackPanel2.Children.Add(new TextBlock
			{
				Text = Appearance.Digits(item.Code),
				FontSize = num3,
				FontWeight = FontWeights.SemiBold,
				Foreground = Theme.B(Theme.Text),
				TextTrimming = TextTrimming.CharacterEllipsis
			});
			if (base.Width > 145.0)
			{
				stackPanel2.Children.Add(new TextBlock
				{
					Text = Appearance.L(item.Name),
					FontSize = Math.Max(8.0, num3 * 0.68),
					Foreground = Theme.B(Theme.Muted),
					TextTrimming = TextTrimming.CharacterEllipsis
				});
			}
			Grid.SetColumn(stackPanel2, 1);
			grid2.Children.Add(stackPanel2);
			StackPanel stackPanel3 = new StackPanel();
			stackPanel3.VerticalAlignment = VerticalAlignment.Center;
			stackPanel3.HorizontalAlignment = HorizontalAlignment.Right;
			StackPanel stackPanel4 = stackPanel3;
			double v = AbsoluteChange(item);
			string text = ((!item.Change.HasValue) ? "·" : ((item.Change.Value > 0.0) ? "↑" : ((item.Change.Value < 0.0) ? "↓" : "→")));
			string text2 = ((item.Price.HasValue && item.Change.HasValue) ? CompactValue(v) : "—");
			TextBlock textBlock = new TextBlock();
			textBlock.Text = text + " " + text2;
			textBlock.FontSize = Math.Max(9.0, num3 * 0.76);
			textBlock.FontWeight = FontWeights.SemiBold;
			textBlock.Foreground = Theme.B(app.TrendColor(item, chart: false));
			textBlock.HorizontalAlignment = HorizontalAlignment.Right;
			TextBlock element2 = textBlock;
			stackPanel4.Children.Add(element2);
			stackPanel4.Children.Add(new TextBlock
			{
				Text = (item.Price.HasValue ? CompactValue(item.Price.Value) : "—"),
				FontSize = fontSize,
				FontWeight = FontWeights.Bold,
				Foreground = Theme.B(Theme.Text),
				HorizontalAlignment = HorizontalAlignment.Right
			});
			grid2.ToolTip = item.Code + "  ·  " + (item.Price.HasValue ? Plot.Format(item.Price.Value) : "—") + " " + Appearance.L("تومان");
			Grid.SetColumn(stackPanel4, 2);
			grid2.Children.Add(stackPanel4);
			multiRows.Children.Add(grid2);
			if (item != list[list.Count - 1])
			{
				multiRows.Children.Add(new Border
				{
					Height = 1.0,
					Background = Theme.B(Theme.Border),
					Margin = new Thickness(0.0, 1.0, 0.0, 1.0)
				});
			}
		}
	}

	private static double AbsoluteChange(Asset a)
	{
		if (!a.Price.HasValue || !a.Change.HasValue || a.Change.Value <= -100.0)
		{
			return 0.0;
		}
		return Math.Abs(a.Price.Value - a.Price.Value / (1.0 + a.Change.Value / 100.0));
	}

	private static string CompactValue(double v)
	{
		if (v >= 1000000000.0)
		{
			return Appearance.Number((v / 1000000000.0).ToString("0.##", CultureInfo.InvariantCulture) + "B");
		}
		if (v >= 1000000.0)
		{
			return Appearance.Number((v / 1000000.0).ToString("0.##", CultureInfo.InvariantCulture) + "M");
		}
		return Plot.Format(v);
	}

	private static string CompactDate()
	{
		DateTime now = DateTime.Now;
		if (Appearance.English)
		{
			return now.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture);
		}
		PersianCalendar persianCalendar = new PersianCalendar();
		string s = $"{persianCalendar.GetYear(now):0000}/{persianCalendar.GetMonth(now):00}/{persianCalendar.GetDayOfMonth(now):00}";
		return Fa(s);
	}

	private void Configure()
	{
		Window win = new Window
		{
			Title = Appearance.L("تنظیم ویجت"),
			Owner = this,
			Width = 340.0,
			Height = 285.0,
			WindowStartupLocation = WindowStartupLocation.CenterOwner,
			ResizeMode = ResizeMode.NoResize,
			Background = Theme.B(Theme.Panel)
		};
		StackPanel stackPanel = new StackPanel();
		stackPanel.Margin = new Thickness(18.0);
		StackPanel stackPanel2 = stackPanel;
		stackPanel2.Children.Add(Text("شفافیت", 16.0, Theme.Text, bold: true));
		Slider slider = new Slider();
		slider.Minimum = 30.0;
		slider.Maximum = 100.0;
		slider.Value = base.Opacity * 100.0;
		slider.TickFrequency = 1.0;
		slider.Margin = new Thickness(0.0, 4.0, 0.0, 10.0);
		Slider slider2 = slider;
		TextBlock label = Text(Appearance.Number((int)slider2.Value + "%"), 12.0, Theme.Muted);
		stackPanel2.Children.Add(slider2);
		stackPanel2.Children.Add(label);
		slider2.ValueChanged += delegate(object s, RoutedPropertyChangedEventArgs<double> e)
		{
			base.Opacity = e.NewValue / 100.0;
			prefs.Opacity = base.Opacity;
			label.Text = Appearance.Number((int)e.NewValue + "%");
		};
		stackPanel2.Children.Add(Text("اندازه", 16.0, Theme.Text, bold: true));
		Slider slider3 = new Slider();
		slider3.Minimum = 90.0;
		slider3.Maximum = 500.0;
		slider3.Value = base.Width;
		slider3.TickFrequency = 5.0;
		slider3.IsSnapToTickEnabled = true;
		slider3.Margin = new Thickness(0.0, 4.0, 0.0, 8.0);
		Slider slider4 = slider3;
		stackPanel2.Children.Add(slider4);
		TextBlock sizeLabel = Text((int)base.Width + (Appearance.English ? " px" : " پیکسل"), 11.0, Theme.Muted);
		stackPanel2.Children.Add(sizeLabel);
		slider4.ValueChanged += delegate(object s, RoutedPropertyChangedEventArgs<double> e)
		{
			SquareWidget squareWidget = this;
			double width = (base.Height = e.NewValue);
			squareWidget.Width = width;
			prefs.Size = e.NewValue;
			ApplySizeStyle();
			RefreshDisplay();
			sizeLabel.Text = Appearance.Digits((int)e.NewValue + (Appearance.English ? " px" : " پیکسل"));
		};
		CheckBox checkBox = new CheckBox();
		checkBox.Content = Appearance.L("همیشه بالای پنجره\u200cها");
		checkBox.IsChecked = base.Topmost;
		checkBox.Foreground = Theme.B(Theme.Text);
		checkBox.Margin = new Thickness(0.0, 6.0, 0.0, 8.0);
		CheckBox checkBox2 = checkBox;
		checkBox2.Checked += delegate
		{
			base.Topmost = true;
			prefs.Topmost = true;
		};
		checkBox2.Unchecked += delegate
		{
			base.Topmost = false;
			prefs.Topmost = false;
		};
		stackPanel2.Children.Add(checkBox2);
		Button button = new Button();
		button.Content = Appearance.L("انجام شد");
		button.Padding = new Thickness(6.0);
		Button button2 = button;
		button2.Click += delegate
		{
			win.Close();
		};
		stackPanel2.Children.Add(button2);
		win.Content = stackPanel2;
		win.Height = 315.0;
		win.Closed += delegate
		{
			app.FinishWidgetDrag(this);
		};
		WindowFade.ShowDialog(win);
	}
}
