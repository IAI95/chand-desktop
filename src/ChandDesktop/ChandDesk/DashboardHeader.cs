using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Shell;

namespace ChandDesk;

public partial class MainWindow
{
	private const double HeaderHeight = 82;
	private Button maximizeButton;
	private Button refreshButton;
	private RotateTransform refreshRotation;
	private const string ExitIcon = "M10 2V10 M5.2 4.4A7.4 7.4 0 1 0 14.8 4.4";
	private const string SettingsIcon = "M8 2L8.5 1.5H11.5L12.2 3.7L14.1 4.5L16.1 3.6L18 6.7L16.5 8.4V11.6L18 13.3L16.1 16.4L14.1 15.5L12.2 16.3L11.5 18.5H8.5L7.8 16.3L5.9 15.5L3.9 16.4L2 13.3L3.5 11.6V8.4L2 6.7L3.9 3.6L5.9 4.5L7.8 3.7Z M13 10A3 3 0 1 1 7 10A3 3 0 1 1 13 10";
	private const string CombinedIcon = "M2 2H8V8H2Z M12 2H18V8H12Z M2 12H8V18H2Z M12 15H18 M15 12V18";
	private const string WidgetIcon = "M4 2H16Q18 2 18 4V16Q18 18 16 18H4Q2 18 2 16V4Q2 2 4 2Z M6.5 10H13.5 M10 6.5V13.5";
	private const string RefreshIcon = "M17.5 3V8H12.5 M2.5 17V12H7.5 M17.2 8A7.4 7.4 0 0 0 3.6 6.3 M2.8 12A7.4 7.4 0 0 0 16.4 13.7";
	private const string MaximizeIcon = "M5 5H15V15H5Z";
	private const string RestoreIcon = "M4.5 7.5H12.5V15.5H4.5Z M7.5 7.5V4.5H15.5V12.5H12.5";

	private static ControlTemplate HeaderTemplate(int radius, string hover, string pressed, bool close = false)
	{
		string onHover = close ? "<Setter Property='Foreground' Value='White'/>" : "";
		return (ControlTemplate)XamlReader.Parse(
			"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>" +
			"<Border x:Name='surface' Background='Transparent' CornerRadius='" + radius + "' Padding='{TemplateBinding Padding}'>" +
			"<ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>" +
			"<ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'>" +
			"<Setter TargetName='surface' Property='Background' Value='" + hover + "'/>" + onHover + "</Trigger>" +
			"<Trigger Property='IsPressed' Value='True'><Setter TargetName='surface' Property='Background' Value='" + pressed + "'/></Trigger>" +
			"</ControlTemplate.Triggers></ControlTemplate>");
	}

	private static readonly ControlTemplate MenuTemplate = HeaderTemplate(9, "#1B909098", "#33909098");
	private static readonly ControlTemplate CaptionTemplate = HeaderTemplate(0, "#25909098", "#40909098");
	private static readonly ControlTemplate CloseTemplate = HeaderTemplate(0, "#C42B1C", "#A82016", true);

	private static Path Glyph(string data, double thickness, Brush stroke = null)
	{
		var icon = new Path
		{
			Width = 20, Height = 20, Data = Geometry.Parse(data),
			Stretch = Stretch.None, StrokeThickness = thickness,
			StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round,
			StrokeEndLineCap = PenLineCap.Round, VerticalAlignment = VerticalAlignment.Center,
			RenderTransformOrigin = new Point(.5, .5)
		};
		if (stroke != null) icon.Stroke = stroke;
		else icon.SetBinding(Shape.StrokeProperty, new Binding("Foreground")
		{
			RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(Button), 1)
		});
		return icon;
	}

	private Button HeaderAction(string label, string icon, Action action, string tint = null)
	{
		var button = new Button
		{
			Height = 38, Padding = new Thickness(11, 0, 11, 0), Cursor = Cursors.Hand,
			Template = MenuTemplate, Foreground = Theme.B(MarketVisuals.Ink)
		};
		var row = Row();
		var glyph = Glyph(icon, 1.65, Theme.B(tint ?? MarketVisuals.Subtle));
		glyph.Margin = new Thickness(0, 0, 7, 0);
		if (icon == RefreshIcon) glyph.RenderTransform = refreshRotation = new RotateTransform();
		row.Children.Add(glyph);
		row.Children.Add(T(label, 14, MarketVisuals.Ink, bold: true));
		button.Content = row;
		button.Click += delegate { action(); };
		WindowChrome.SetIsHitTestVisibleInChrome(button, true);
		AutomationProperties.SetName(button, Appearance.L(label));
		return button;
	}

	private void UpdateRefreshButton()
	{
		if (refreshButton == null) return;
		refreshButton.IsEnabled = !busy;
		refreshButton.Opacity = busy ? .74 : 1;
		DoubleAnimation spin = null;
		if (busy && SystemParameters.ClientAreaAnimation)
			spin = new DoubleAnimation(0, 360, TimeSpan.FromSeconds(1.1)) { RepeatBehavior = RepeatBehavior.Forever };
		refreshRotation.BeginAnimation(RotateTransform.AngleProperty, spin);
	}

	private Button CaptionButton(string name, string data, Action action, bool close = false)
	{
		var button = new Button
		{
			Width = 46, Height = 34, Padding = new Thickness(0),
			Foreground = Theme.B(MarketVisuals.Ink), Template = close ? CloseTemplate : CaptionTemplate,
			Content = Glyph(data, 1.1), ToolTip = Appearance.L(name)
		};
		AutomationProperties.SetName(button, Appearance.L(name));
		WindowChrome.SetIsHitTestVisibleInChrome(button, true);
		button.Click += delegate { action(); };
		return button;
	}

	private void UpdateCaption()
	{
		if (maximizeButton == null) return;
		bool maximized = WindowState == WindowState.Maximized;
		string title = Appearance.L(maximized ? "بازگرداندن اندازه" : "بزرگ کردن");
		maximizeButton.ToolTip = title;
		AutomationProperties.SetName(maximizeButton, title);
		((Path)maximizeButton.Content).Data = Geometry.Parse(maximized ? RestoreIcon : MaximizeIcon);
	}

	private Grid DashboardHeader()
	{
		// Fixed physical order even for Persian. Each text label keeps its own direction.
		var header = new Grid
		{
			Height = HeaderHeight, FlowDirection = FlowDirection.LeftToRight,
			Background = Brushes.Transparent, UseLayoutRounding = true
		};
		header.ColumnDefinitions.Add(new ColumnDefinition());
		header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		var actions = Row();
		actions.Children.Add(HeaderAction("خروج", ExitIcon, ExitApp, Theme.Light ? "#BD3446" : "#FF838E"));
		actions.Children.Add(new Border { Width = 1, Height = 18, Margin = new Thickness(3, 0, 3, 0), Background = Theme.B(MarketVisuals.Line) });
		actions.Children.Add(HeaderAction("تنظیمات", SettingsIcon, Settings));
		actions.Children.Add(HeaderAction("ساخت ویجت ترکیبی", CombinedIcon, CreateCombinedWidget));
		var create = HeaderAction("ساخت ویجت", WidgetIcon, () => OpenWidget(selected.Id));
		create.ToolTip = Appearance.L("ساخت ویجت برای " + selected.Name);
		actions.Children.Add(create);
		refreshButton = HeaderAction("به‌روزرسانی", RefreshIcon, RequestRefresh, Theme.Light ? "#12745D" : "#65E0BA");
		refreshButton.SetBinding(ToolTipProperty, new Binding("Text") { Source = status });
		ToolTipService.SetShowOnDisabled(refreshButton, true);
		actions.Children.Add(refreshButton);
		UpdateRefreshButton();
		var toolbar = new Border
		{
			CornerRadius = new CornerRadius(14), Padding = new Thickness(4),
			Background = Theme.B(Theme.Light ? "#DBFAF9F8" : "#D92C2C33"),
			BorderBrush = Theme.B(Theme.Light ? "#16000000" : "#16FFFFFF"),
			BorderThickness = new Thickness(1), Child = actions
		};
		header.Children.Add(new Viewbox
		{
			Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly,
			HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(24, 6, 10, 0), Child = toolbar
		});
		var right = Col();
		right.HorizontalAlignment = HorizontalAlignment.Right;
		var controls = Row();
		controls.HorizontalAlignment = HorizontalAlignment.Right;
		controls.Children.Add(CaptionButton("کوچک کردن", "M5 10.5H15", () => SystemCommands.MinimizeWindow(this)));
		maximizeButton = CaptionButton("بزرگ کردن", MaximizeIcon, () =>
		{
			if (WindowState == WindowState.Maximized) SystemCommands.RestoreWindow(this);
			else SystemCommands.MaximizeWindow(this);
		});
		controls.Children.Add(maximizeButton);
		controls.Children.Add(CaptionButton("بستن پنجره", "M5 5L15 15 M5 15L15 5", Close, true));
		UpdateCaption();
		right.Children.Add(controls);
		todayBanner = T(MarketVisuals.Clock(DateTime.Now), 15, MarketVisuals.Subtle, bold: true);
		todayBanner.HorizontalAlignment = HorizontalAlignment.Right;
		todayBanner.Margin = new Thickness(0, 9, 24, 0);
		right.Children.Add(todayBanner);
		Grid.SetColumn(right, 1);
		header.Children.Add(right);
		return header;
	}
}
