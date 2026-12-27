using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using Microsoft.Win32;

namespace ChandDesk;

public static class Appearance
{
	public static bool English;

	private static readonly Dictionary<string, string> en = new Dictionary<string, string>
	{
		{ "نمایش فهرست", "List view" },
		{ "مرتب\u200cسازی ارزها", "Reorder assets" },
		{ "انتخاب و ترتیب دارایی\u200cها", "Choose and order assets" },
		{ "بالا", "Up" },
		{ "پایین", "Down" },
		{ "دارایی\u200cهای انتخاب\u200cشده", "Selected assets" },
		{ "این ترکیب قبلا\u064b ساخته شده است.", "This combination already exists." },
		{ "انتخاب دست\u200cکم یک دارایی.", "Choose at least one asset." },
		{ "جابه\u200cجایی به بالا", "Move up" },
		{ "جابه\u200cجایی به پایین", "Move down" },
		{ "چند", "Chand" },
		{ "تومان", "Toman" },
		{ "تتر", "Tether" },
		{ "بیت\u200cکوین", "Bitcoin" },
		{ "اتریوم", "Ethereum" },
		{ "یورو", "Euro" },
		{ "پوند انگلیس", "British pound" },
		{ "درهم امارات", "UAE dirham" },
		{ "لیر ترکیه", "Turkish lira" },
		{ "ین ژاپن", "Japanese yen" },
		{ "دلار کانادا", "Canadian dollar" },
		{ "فرانک سوئیس", "Swiss franc" },
		{ "یوان چین", "Chinese yuan" },
		{ "دلار استرالیا", "Australian dollar" },
		{ "روپیه هند", "Indian rupee" },
		{ "ریال عربستان", "Saudi riyal" },
		{ "اونس طلا", "Gold ounce" },
		{ "سولانا", "Solana" },
		{ "ریپل", "XRP" },
		{ "دلار آمریکا", "US dollar" },
		{ "وون کره", "South Korean won" },
		{ "دلار هنگ\u200cکنگ", "Hong Kong dollar" },
		{ "دلار نیوزیلند", "New Zealand dollar" },
		{ "دلار سنگاپور", "Singapore dollar" },
		{ "کرون سوئد", "Swedish krona" },
		{ "کرون نروژ", "Norwegian krone" },
		{ "کرون دانمارک", "Danish krone" },
		{ "زلوتی لهستان", "Polish zloty" },
		{ "کرون چک", "Czech koruna" },
		{ "فورینت مجارستان", "Hungarian forint" },
		{ "لئوی رومانی", "Romanian leu" },
		{ "رئال برزیل", "Brazilian real" },
		{ "پزوی مکزیک", "Mexican peso" },
		{ "رند آفریقای جنوبی", "South African rand" },
		{ "بات تایلند", "Thai baht" },
		{ "روپیه اندونزی", "Indonesian rupiah" },
		{ "رینگیت مالزی", "Malaysian ringgit" },
		{ "پزوی فیلیپین", "Philippine peso" },
		{ "دونگ ویتنام", "Vietnamese dong" },
		{ "روپیه پاکستان", "Pakistani rupee" },
		{ "تاکای بنگلادش", "Bangladeshi taka" },
		{ "پوند مصر", "Egyptian pound" },
		{ "ریال قطر", "Qatari riyal" },
		{ "دینار کویت", "Kuwaiti dinar" },
		{ "ریال عمان", "Omani rial" },
		{ "دینار بحرین", "Bahraini dinar" },
		{ "دینار عراق", "Iraqi dinar" },
		{ "افغانی", "Afghani" },
		{ "درام ارمنستان", "Armenian dram" },
		{ "لاری گرجستان", "Georgian lari" },
		{ "منات آذربایجان", "Azerbaijani manat" },
		{ "روبل روسیه", "Russian ruble" },
		{ "گریونای اوکراین", "Ukrainian hryvnia" },
		{ "تنگه قزاقستان", "Kazakhstani tenge" },
		{ "دلار تایوان", "Taiwan dollar" },
		{ "بازارها", "Markets" },
		{ "به\u200cروزرسانی", "Refresh" },
		{ "ساخت ویجت", "Create widget" },
		{ "تنظیمات چند", "Chand settings" },
		{ "تنظیمات", "Settings" },
		{ "نمای بازار", "Market view" },
		{ "در انتظار داده", "Waiting for data" },
		{ "نمودار با نرخ تاریخی تتر به تومان برآورد می\u200cشود.", "Chart is estimated using historical Tether/Toman rates." },
		{ "نمودار با فرض برابری تاریخی تتر و دلار برآورد شده است.", "Historical Tether/USD parity is assumed." },
		{ "ویجت ترکیبی", "Combined widget" },
		{ "انتخاب دست\u200cکم دو دارایی.", "Choose at least two assets." },
		{ "ساخت ویجت ترکیبی", "Create combined widget" },
		{ "منبع تاریخچه", "History source" },
		{ "طلای ۱۸ عیار (گرم)", "18K gold (gram)" },
		{ "دارایی\u200cهای ویجت", "Widget assets" },
		{ "دو یا چند دارایی انتخاب کنید. ترتیب انتخاب، ترتیب ردیف\u200cها است.", "Choose two or more assets. Selection order determines row order." },
		{ "فهرست پیگیری", "Watchlist" },
		{ "برای دیدن نمودار، یک مورد را انتخاب کنید", "Select an asset to view its chart" },
		{ "مدیریت", "Manage" },
		{ "جست\u200cوجوی نام یا نماد…", "Search by name or symbol…" },
		{ "جست\u200cوجوی نام یا نماد", "Search by name or symbol" },
		{ "موردی پیدا نشد.", "No matching assets." },
		{ "ساخت ویجت برای", "Create widget for" },
		{ "نرخ دستی · نمودار برای نرخ دستی موجود نیست", "Manual rate · no historical chart available" },
		{ "در حال دریافت نمودار…", "Loading chart…" },
		{ "در حال بروزرسانی", "Updating" },
		{ "نمودار به\u200cروز شد", "Chart updated" },
		{ "نمودار این بازه در دسترس نیست", "Chart unavailable for this period" },
		{ "در حال دریافت نرخ\u200cها…", "Loading rates…" },
		{ "آخرین تلاش برای دریافت", "Last refresh attempt" },
		{ "نرخ ارزها ممکن است روزانه باشند", "Currency reference rates may be daily" },
		{ "اتصال به منابع برقرار نشد. اینترنت یا محدودیت سرویس را بررسی کنید.", "Could not reach data sources. Check your connection or service availability." },
		{ "دریافت داده با خطا روبه\u200cرو شد.", "Could not retrieve data." },
		{ "نمایش و منابع نرخ", "Display and rate sources" },
		{ "پوسته روشن", "Light theme" },
		{ "اجرای خودکار هنگام ورود به ویندوز", "Start when I sign in to Windows" },
		{ "فاصله\u0654 به\u200cروزرسانی", "Refresh interval (seconds)" },
		{ "نرخ دستی تتر به تومان (اختیاری)", "Manual Tether rate in Toman (optional)" },
		{ "صفر یعنی دریافت خودکار از نوبیتکس.", "Zero uses the automatic Nobitex rate." },
		{ "دارایی\u200cهای فهرست", "Watchlist assets" },
		{ "ذخیره", "Save" },
		{ "انصراف", "Cancel" },
		{ "نرخ دستی معتبر نیست.", "Enter a valid manual rate." },
		{ "حداقل یک دارایی انتخاب کنید.", "Select at least one asset." },
		{ "ذخیره اجرای خودکار ممکن نشد.", "Could not save the startup setting." },
		{ "داده\u0654 نمونه", "Sample data" },
		{ "پیش\u200cنمایش · داده\u200cهای نمونه", "Preview · sample data" },
		{ "آماده", "Ready" },
		{ "نرخ دستی", "Manual rate" },
		{ "برآورد از تتر", "Estimated from Tether" },
		{ "تبدیل با تتر", "Converted using Tether" },
		{ "نرخ مبنای تومان در دسترس نیست", "Toman reference rate unavailable" },
		{ "داده\u0654 نمودار در دسترس نیست", "Chart data unavailable" },
		{ "نمایش برنامه", "Show dashboard" },
		{ "تنظیم شفافیت و اندازه", "Adjust opacity and size" },
		{ "بستن این ویجت", "Close this widget" },
		{ "خروج از چند", "Exit Chand" },
		{ "برای تنظیمات کلیک راست کنید", "Right-click for settings" },
		{ "تنظیم ویجت", "Widget settings" },
		{ "شفافیت", "Opacity" },
		{ "اندازه", "Size" },
		{ "همیشه بالای پنجره\u200cها", "Always on top" },
		{ "انجام شد", "Done" },
		{ "پوسته", "Theme" },
		{ "زبان", "Language" },
		{ "هماهنگ با ویندوز", "Follow Windows" },
		{ "تاریک", "Dark" },
		{ "روشن", "Light" },
		{ "نمایش در نوار وظیفه", "Show in taskbar" },
		{ "کوچک کردن", "Minimize" },
		{ "حذف از نوار وظیفه", "Remove from taskbar" },
		{ "خروج", "Exit" },
		{ "مدیریت دارایی‌ها", "Manage assets" },
		{ "بستن نمودار", "Close chart" },
		{ "بستن پنجره", "Close window" },
		{ "بزرگ کردن", "Maximize" },
		{ "بازگرداندن اندازه", "Restore" },
		{ "کمینه کردن", "Minimize" },
		{ "تنظیم رنگ روند", "Trend colors" },
		{ "رنگ پیش\u200cفرض روند", "Default trend colors" },
		{ "رنگ پیش\u200cفرض همه ارزها", "Default for all assets" },
		{ "سبز", "Green" },
		{ "قرمز", "Red" },
		{ "هنگام افزایش قیمت", "When price rises" },
		{ "هنگام کاهش قیمت", "When price falls" },
		{ "بازگشت به پیش\u200cفرض", "Reset to default" },
		{ "نمایش کنار ساعت", "Show in notification area" },
		{ "حذف از کنار ساعت", "Remove from notification area" },
		{ "نمودار از نرخ\u200cهای ثبت\u200cشده در این برنامه است.", "Chart uses rates recorded by this app." },
		{ "هشدار تغییر ناگهانی قیمت", "Sudden price change alert" },
		{ "هشدارهای اخیر", "Recent alerts" },
		{ "تاریخچه", "History" },
		{ "هنوز هشداری ثبت نشده است.", "No alerts recorded yet." },
		{ "آستانه تغییر قیمت (درصد)", "Price change threshold (percent)" },
		{ "بازه بررسی تغییر (دقیقه)", "Change detection window (minutes)" },
		{ "برای بررسی هشدار، فاصله به\u200cروزرسانی در صورت نیاز کوتاه\u200cتر می\u200cشود.", "The refresh interval is shortened when needed to check for alerts." },
		{ "آستانه باید بین ۰٫۱ و ۱۰۰ درصد باشد.", "Enter a threshold between 0.1 and 100 percent." },
		{ "پوشش منبع کمتر از بازه انتخابی است.", "The source covers less than the selected period." },
		{ "در حال جمع\u200cآوری نرخ\u200cهای واقعی برای نمودار…", "Collecting actual rates for the chart…" }
	};

	private static readonly string[] keys = en.Keys.OrderByDescending((string k) => k.Length).ToArray();

	public static string NormalizeDigits(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return text;
		}
		for (int i = 0; i < 10; i++)
		{
			text = text.Replace((char)(1776 + i), (char)(48 + i)).Replace((char)(1632 + i), (char)(48 + i));
		}
		return text;
	}

	public static string Digits(string text)
	{
		text = NormalizeDigits(text);
		if (English || string.IsNullOrEmpty(text))
		{
			return text;
		}
		for (int i = 0; i < 10; i++)
		{
			text = text.Replace((char)(48 + i), (char)(1776 + i));
		}
		return text;
	}

	public static string Number(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return text;
		}
		if (!English)
		{
			return Digits(text).Replace(',', '٬').Replace('.', '٫').Replace('%', '٪');
		}
		return Digits(text).Replace('٬', ',').Replace('٫', '.').Replace('٪', '%');
	}

	public static void LocalizeInput(TextBox box)
	{
		bool changing = false;
		box.TextChanged += delegate
		{
			if (!changing)
			{
				string text = Digits(box.Text);
				if (!(text == box.Text))
				{
					int selectionStart = box.SelectionStart;
					int selectionLength = box.SelectionLength;
					changing = true;
					box.Text = text;
					box.Select(Math.Min(selectionStart, box.Text.Length), Math.Min(selectionLength, Math.Max(0, box.Text.Length - selectionStart)));
					changing = false;
				}
			}
		};
	}

	public static string TodayLong(DateTime t)
	{
		if (English)
		{
			return t.ToString("dddd, MMMM d, yyyy", CultureInfo.InvariantCulture);
		}
		PersianCalendar persianCalendar = new PersianCalendar();
		string[] array = new string[7] { "یکشنبه", "دوشنبه", "سه\u200cشنبه", "چهارشنبه", "پنجشنبه", "جمعه", "شنبه" };
		string[] array2 = new string[12]
		{
			"فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور", "مهر", "آبان", "آذر", "دی",
			"بهمن", "اسفند"
		};
		return Digits(array[(int)t.DayOfWeek] + "، " + persianCalendar.GetDayOfMonth(t) + " " + array2[persianCalendar.GetMonth(t) - 1] + " " + persianCalendar.GetYear(t));
	}

	public static bool WindowsLight()
	{
		try
		{
			using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize");
			object obj = registryKey?.GetValue("AppsUseLightTheme");
			return obj == null || Convert.ToInt32(obj) != 0;
		}
		catch
		{
			return true;
		}
	}

	public static bool Apply(Prefs p)
	{
		bool flag = p.ThemeMode == "light" || (p.ThemeMode != "dark" && WindowsLight());
		bool flag2 = p.Language == "en";
		bool result = Theme.Light != flag || English != flag2;
		Theme.Light = flag;
		English = flag2;
		return result;
	}

	public static void StyleCombo(ComboBox box)
	{
		box.Background = Theme.B(Theme.Raised);
		box.Foreground = Theme.B(Theme.Text);
		box.BorderBrush = Theme.B(Theme.Border);
		box.Template = (ControlTemplate)XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='{x:Type ComboBox}'>\n <Grid>\n  <Border Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1' CornerRadius='6'/>\n  <ToggleButton Focusable='False' IsChecked='{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}'>\n   <ToggleButton.Template><ControlTemplate TargetType='ToggleButton'><Border Background='Transparent'><TextBlock Text='⌄' FontSize='16' Foreground='{Binding Foreground, RelativeSource={RelativeSource AncestorType=ComboBox}}' HorizontalAlignment='Right' VerticalAlignment='Center' Margin='0,0,9,0'/></Border></ControlTemplate></ToggleButton.Template>\n  </ToggleButton>\n  <ContentPresenter Content='{TemplateBinding SelectionBoxItem}' ContentTemplate='{TemplateBinding SelectionBoxItemTemplate}' IsHitTestVisible='False' TextElement.Foreground='{TemplateBinding Foreground}' Margin='9,5,27,5' VerticalAlignment='Center'/>\n  <Popup x:Name='PART_Popup' Placement='Bottom' IsOpen='{TemplateBinding IsDropDownOpen}' AllowsTransparency='True' Focusable='False' PopupAnimation='Fade'>\n   <Border Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1' CornerRadius='6' MinWidth='{Binding ActualWidth, RelativeSource={RelativeSource TemplatedParent}}'>\n    <ScrollViewer MaxHeight='260' CanContentScroll='True'><ItemsPresenter/></ScrollViewer>\n   </Border>\n  </Popup>\n </Grid></ControlTemplate>");
		Style style = new Style(typeof(ComboBoxItem));
		style.Setters.Add(new Setter(Control.BackgroundProperty, Theme.B(Theme.Panel)));
		style.Setters.Add(new Setter(Control.ForegroundProperty, Theme.B(Theme.Text)));
		style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(9.0, 5.0, 9.0, 5.0)));
		Trigger trigger = new Trigger();
		trigger.Property = ComboBoxItem.IsHighlightedProperty;
		trigger.Value = true;
		Trigger trigger2 = trigger;
		trigger2.Setters.Add(new Setter(Control.BackgroundProperty, Theme.B(Theme.Raised)));
		style.Triggers.Add(trigger2);
		box.ItemContainerStyle = style;
	}

	public static void StyleMenu(ContextMenu menu)
	{
		menu.Background = Theme.B(Theme.Panel);
		menu.Foreground = Theme.B(Theme.Text);
		menu.BorderBrush = Theme.B(Theme.Border);
	}

	public static string L(string text)
	{
		if (!English || string.IsNullOrEmpty(text))
		{
			return Digits(text);
		}
		if (en.TryGetValue(text, out var value))
		{
			return Digits(value);
		}
		string[] array = keys;
		foreach (string text2 in array)
		{
			if (text.Contains(text2))
			{
				text = text.Replace(text2, en[text2]);
			}
		}
		return Digits(text);
	}
}
