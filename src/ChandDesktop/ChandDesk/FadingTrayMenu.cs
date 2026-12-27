using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows.Forms;

namespace ChandDesk;

public sealed class FadingTrayMenu : ContextMenuStrip
{
	private readonly Timer timer = new Timer
	{
		Interval = 15
	};

	private readonly Stopwatch elapsed = new Stopwatch();

	private bool fadingOut;

	private bool allowClose;

	public FadingTrayMenu()
	{
		Timer obj = timer;
		EventHandler value = delegate
		{
			double num = Math.Min(1.0, (double)elapsed.ElapsedMilliseconds / 150.0);
			base.Opacity = (fadingOut ? (1.0 - num) : num);
			if (num >= 1.0)
			{
				timer.Stop();
				if (fadingOut)
				{
					allowClose = true;
					Close(ToolStripDropDownCloseReason.CloseCalled);
				}
			}
		};
		obj.Tick += value;
	}

	protected override void OnOpening(CancelEventArgs e)
	{
		timer.Stop();
		fadingOut = false;
		allowClose = false;
		base.Opacity = ((!SystemInformation.IsMenuAnimationEnabled) ? 1 : 0);
		base.OnOpening(e);
	}

	protected override void OnOpened(EventArgs e)
	{
		base.OnOpened(e);
		if (SystemInformation.IsMenuAnimationEnabled)
		{
			elapsed.Restart();
			timer.Start();
		}
	}

	protected override void OnClosing(ToolStripDropDownClosingEventArgs e)
	{
		base.OnClosing(e);
		if (!allowClose && base.Visible && SystemInformation.IsMenuAnimationEnabled && e.CloseReason != ToolStripDropDownCloseReason.CloseCalled)
		{
			e.Cancel = true;
			if (!fadingOut)
			{
				fadingOut = true;
				elapsed.Restart();
				timer.Start();
			}
		}
	}

	protected override void OnClosed(ToolStripDropDownClosedEventArgs e)
	{
		timer.Stop();
		base.OnClosed(e);
	}

	protected override void Dispose(bool disposing)
	{
		allowClose = true;
		if (disposing)
		{
			timer.Dispose();
		}
		base.Dispose(disposing);
	}
}
