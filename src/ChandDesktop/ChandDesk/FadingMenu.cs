using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;

namespace ChandDesk;

public sealed class FadingMenu
{
	private sealed class Entry
	{
		public Func<string> Label;

		public Action Run;

		public Func<bool> Checked;
	}

	private readonly List<Entry> entries = new List<Entry>();

	private Popup popup;

	public void Add(Func<string> label, Action action, Func<bool> check = null)
	{
		entries.Add(new Entry
		{
			Label = label,
			Run = action,
			Checked = check
		});
	}

	public void Attach(UIElement owner)
	{
		owner.PreviewMouseRightButtonUp += delegate(object s, MouseButtonEventArgs e)
		{
			e.Handled = true;
			Open(owner);
		};
	}

	public void ShowAt(UIElement owner)
	{
		if (popup != null && popup.IsOpen)
		{
			popup.IsOpen = false;
		}
		popup = BuildPopup(owner);
		popup.Placement = PlacementMode.Top;
		popup.IsOpen = true;
	}

	private void Open(UIElement owner)
	{
		if (popup != null && popup.IsOpen)
		{
			popup.IsOpen = false;
		}
		popup = BuildPopup(owner);
		popup.IsOpen = true;
	}

	private Popup BuildPopup(UIElement owner)
	{
		StackPanel stackPanel = new StackPanel();
		Border border = new Border();
		border.Background = Theme.B(Theme.Panel);
		border.BorderBrush = Theme.B(Theme.Border);
		border.BorderThickness = new Thickness(1.0);
		border.CornerRadius = new CornerRadius(10.0);
		border.Padding = new Thickness(5.0);
		border.Child = stackPanel;
		Border border2 = border;
		Style style = new Style(typeof(Button));
		style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
		style.Setters.Add(new Setter(Control.ForegroundProperty, Theme.B(Theme.Text)));
		style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0.0)));
		style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
		style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(12.0, 8.0, 12.0, 8.0)));
		style.Setters.Add(new Setter(Control.TemplateProperty, XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'><Border Background='{TemplateBinding Background}' CornerRadius='6' Padding='{TemplateBinding Padding}'><ContentPresenter/></Border></ControlTemplate>")));
		Trigger trigger = new Trigger();
		trigger.Property = UIElement.IsMouseOverProperty;
		trigger.Value = true;
		Trigger trigger2 = trigger;
		trigger2.Setters.Add(new Setter(Control.BackgroundProperty, Theme.B(Theme.Raised)));
		style.Triggers.Add(trigger2);
		Popup current = new Popup
		{
			PlacementTarget = owner,
			Placement = PlacementMode.MousePoint,
			AllowsTransparency = true,
			StaysOpen = false,
			PopupAnimation = (SystemParameters.ClientAreaAnimation ? PopupAnimation.Fade : PopupAnimation.None),
			Child = border2
		};
		foreach (Entry entry2 in entries)
		{
			Entry entry = entry2;
			string text = ((entry.Checked == null) ? "" : (entry.Checked() ? "✓  " : "    "));
			Button button = new Button();
			button.Content = text + entry.Label();
			button.Style = style;
			button.FontSize = 14.0;
			button.FlowDirection = ((!Appearance.English) ? FlowDirection.RightToLeft : FlowDirection.LeftToRight);
			Button button2 = button;
			button2.Click += delegate
			{
				current.IsOpen = false;
				if (SystemParameters.ClientAreaAnimation)
				{
					owner.Dispatcher.BeginInvoke(DispatcherPriority.Background, (Action)delegate
					{
						entry.Run();
					});
				}
				else
				{
					entry.Run();
				}
			};
			stackPanel.Children.Add(button2);
		}
		border2.PreviewKeyDown += delegate(object s, KeyEventArgs e)
		{
			if (e.Key == Key.Escape)
			{
				current.IsOpen = false;
				e.Handled = true;
			}
		};
		return current;
	}
}
