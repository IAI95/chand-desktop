using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Animation;

namespace ChandDesk;

public static class WindowFade
{
	public static void ConfigureResources(Application app)
	{
		if (SystemParameters.ClientAreaAnimation)
		{
			app.Resources[SystemParameters.MenuPopupAnimationKey] = PopupAnimation.Fade;
			app.Resources[SystemParameters.ComboBoxPopupAnimationKey] = PopupAnimation.Fade;
		}
	}

	public static void ShowDialog(Window window)
	{
		if (SystemParameters.ClientAreaAnimation)
		{
			bool closing = false;
			window.Closed += delegate
			{
				closing = true;
			};
			window.Opacity = 0.0;
			window.ContentRendered += delegate
			{
				window.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(160.0)));
			};
			window.Closing += delegate(object s, CancelEventArgs e)
			{
				if (!closing)
				{
					e.Cancel = true;
					DoubleAnimation doubleAnimation = new DoubleAnimation(window.Opacity, 0.0, TimeSpan.FromMilliseconds(140.0));
					doubleAnimation.Completed += delegate
					{
						if (!closing)
						{
							closing = true;
							window.BeginAnimation(UIElement.OpacityProperty, null);
							window.Opacity = 0.0;
							window.Close();
						}
					};
					window.BeginAnimation(UIElement.OpacityProperty, doubleAnimation);
				}
			};
		}
		window.ShowDialog();
	}
}
