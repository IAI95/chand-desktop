using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;

namespace ChandDesk;

public static class ChartEffects
{
	public static void Transition(TextBlock block, string text)
	{
		if (!(block.Text == text))
		{
			block.Text = text;
			if (SystemParameters.ClientAreaAnimation)
			{
				block.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.55, 1.0, TimeSpan.FromMilliseconds(85.0)));
			}
		}
	}
}
