using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace ChandDesk;

public static class Program
{
	[STAThread]
	public static void Main(string[] args)
	{
		ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
		if (args.Length > 1 && args[0] == "--detail-snapshot")
		{
			Application appPreview = new Application
			{
				ShutdownMode = ShutdownMode.OnExplicitShutdown
			};
			appPreview.DispatcherUnhandledException += delegate(object s, DispatcherUnhandledExceptionEventArgs e)
			{
				File.WriteAllText(args[1] + ".error.txt", e.Exception.ToString());
				e.Handled = true;
				appPreview.Shutdown(1);
			};
			MainWindow main = new MainWindow(demo: true, args.Contains("--english"), args.Contains("--light"))
			{
				ShowInTaskbar = false,
				Left = -12000.0,
				Top = -12000.0
			};
			EventHandler capture = null;
			capture = delegate
			{
				main.ContentRendered -= capture;
				Window detail = main.PreviewDetail("USD-IRT");
				detail.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, (Action)delegate
				{
					try
					{
						FrameworkElement frameworkElement = (FrameworkElement)detail.Content;
						RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap((int)frameworkElement.ActualWidth, (int)frameworkElement.ActualHeight, 96.0, 96.0, PixelFormats.Pbgra32);
						renderTargetBitmap.Render(frameworkElement);
						PngBitmapEncoder pngBitmapEncoder = new PngBitmapEncoder
						{
							Frames = { BitmapFrame.Create(renderTargetBitmap) }
						};
						using FileStream stream = File.Create(args[1]);
						pngBitmapEncoder.Save(stream);
					}
					finally
					{
						appPreview.Shutdown();
					}
				});
			};
			main.ContentRendered += capture;
			appPreview.Run(main);
			return;
		}
		if (args.Length > 1 && (args[0] == "--widget-snapshot" || args[0] == "--combined-snapshot"))
		{
			Application previewApp = new Application();
			MainWindow mainWindow = new MainWindow(demo: true, args.Contains("--english"));
			Asset asset = mainWindow.FindAsset("USD-IRT");
			asset.Price = 93000.0;
			asset.Change = 1.25;
			asset.History = (from i in Enumerable.Range(0, 60)
				select new PointValue(DateTime.Now.AddHours(i - 60), (double)(90000 + i * 50) + 500.0 * Math.Sin((double)i * 0.3))).ToList();
			WidgetPrefs widgetPrefs = new WidgetPrefs();
			widgetPrefs.Id = "USD-IRT";
			widgetPrefs.Opacity = 1.0;
			widgetPrefs.Size = (args.Contains("--small") ? 110 : 220);
			WidgetPrefs widgetPrefs2 = widgetPrefs;
			if (args[0] == "--combined-snapshot")
			{
				asset.Price = 287300.0;
				asset.Change = -0.76;
				Asset asset2 = mainWindow.FindAsset("EUR");
				asset2.Price = 307700.0;
				asset2.Change = -0.76;
				Asset asset3 = mainWindow.FindAsset("GOLD18");
				asset3.Price = 24670000.0;
				asset3.Change = -1.1;
				widgetPrefs2.AssetIds = new List<string> { "USD-IRT", "EUR", "GOLD18" };
				widgetPrefs2.Size = 300.0;
			}
			SquareWidget widget = new SquareWidget(mainWindow, widgetPrefs2);
			widget.ShowInTaskbar = false;
			widget.Left = -12000.0;
			widget.Top = -12000.0;
			widget.ContentRendered += delegate
			{
				widget.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, (Action)delegate
				{
					try
					{
						RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap((int)widget.ActualWidth, (int)widget.ActualHeight, 96.0, 96.0, PixelFormats.Pbgra32);
						renderTargetBitmap.Render(widget);
						PngBitmapEncoder pngBitmapEncoder = new PngBitmapEncoder
						{
							Frames = { BitmapFrame.Create(renderTargetBitmap) }
						};
						using FileStream stream = File.Create(args[1]);
						pngBitmapEncoder.Save(stream);
					}
					finally
					{
						previewApp.Shutdown();
					}
				});
			};
			previewApp.Run(widget);
			return;
		}
		bool flag = args.Contains("--demo") || args.Contains("--snapshot");
		bool createdNew;
		Mutex mutex = new Mutex(initiallyOwned: true, "Local\\ChandDesktopV2", out createdNew);
		if (!createdNew && !flag)
		{
			if (!args.Contains("--startup"))
			{
				try
				{
					using EventWaitHandle eventWaitHandle = EventWaitHandle.OpenExisting("Local\\ChandDesktopV2Open");
					eventWaitHandle.Set();
				}
				catch
				{
				}
			}
			mutex.Dispose();
			return;
		}
		EventWaitHandle eventWaitHandle2 = new EventWaitHandle(initialState: false, EventResetMode.AutoReset, "Local\\ChandDesktopV2Open");
		Application app = new Application();
		WindowFade.ConfigureResources(app);
		bool flag2 = args.Length > 1 && args[0] == "--snapshot";
		bool flag3 = flag2 || (args.Length > 0 && args[0] == "--demo");
		MainWindow win = new MainWindow(flag3, args.Contains("--english"), args.Contains("--light"));
		RegisteredWaitHandle registeredWaitHandle = ThreadPool.RegisterWaitForSingleObject(eventWaitHandle2, delegate(object state, bool timeout)
		{
			if (!timeout)
			{
				app.Dispatcher.BeginInvoke((Action)delegate
				{
					win.OpenDashboard();
				});
			}
		}, null, -1, executeOnlyOnce: false);
		bool startup = args.Contains("--startup");
		if (!flag2 && !flag3)
		{
			EventHandler restore = null;
			restore = delegate
			{
				win.ContentRendered -= restore;
				win.RestoreWidgets(startup);
			};
			win.ContentRendered += restore;
		}
		if (flag2)
		{
			app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
			win.ShowInTaskbar = false;
			win.Left = -12000.0;
			win.Top = -12000.0;
			win.ContentRendered += delegate
			{
				win.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, (Action)delegate
				{
					try
					{
						RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap((int)win.ActualWidth, (int)win.ActualHeight, 96.0, 96.0, PixelFormats.Pbgra32);
						renderTargetBitmap.Render(win);
						PngBitmapEncoder pngBitmapEncoder = new PngBitmapEncoder
						{
							Frames = { BitmapFrame.Create(renderTargetBitmap) }
						};
						using FileStream stream = File.Create(args[1]);
						pngBitmapEncoder.Save(stream);
					}
					finally
					{
						win.Close();
						app.Shutdown();
					}
				});
			};
		}
		app.Run(win);
		registeredWaitHandle.Unregister(null);
		eventWaitHandle2.Dispose();
		if (createdNew)
		{
			mutex.ReleaseMutex();
		}
		mutex.Dispose();
	}
}
