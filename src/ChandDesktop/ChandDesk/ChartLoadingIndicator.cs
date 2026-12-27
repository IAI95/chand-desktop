using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;

namespace ChandDesk;

public sealed class ChartLoadingIndicator : Border
{
	private readonly TextBlock message;

	public ChartLoadingIndicator()
	{
		message = new TextBlock
		{
			Text = Appearance.L("در حال بروزرسانی"),
			FontSize = 28.0,
			FontWeight = FontWeights.SemiBold,
			Foreground = Theme.B(Theme.Muted),
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		};
		Child = message;
		RoutedEventHandler value = delegate
		{
			if (SystemParameters.ClientAreaAnimation)
			{
				DoubleAnimation animation = new DoubleAnimation(0.35, 1.0, TimeSpan.FromSeconds(2.5))
				{
					AutoReverse = true,
					RepeatBehavior = RepeatBehavior.Forever
				};
				message.BeginAnimation(UIElement.OpacityProperty, animation);
			}
		};
		base.Loaded += value;
		base.Unloaded += delegate
		{
			message.BeginAnimation(UIElement.OpacityProperty, null);
		};
	}
}
