using System;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;
using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;

namespace ChandDesk {
public static class Appearance {
 public static bool English;
 public static string NormalizeDigits(string text){
  if(String.IsNullOrEmpty(text))return text;
  for(int i=0;i<10;i++)text=text.Replace((char)('۰'+i),(char)('0'+i)).Replace((char)('٠'+i),(char)('0'+i));
  return text;
 }
 public static string Digits(string text){
  text=NormalizeDigits(text);if(English||String.IsNullOrEmpty(text))return text;
  for(int i=0;i<10;i++)text=text.Replace((char)('0'+i),(char)('۰'+i));return text;
 }
 public static string Number(string text){
  if(String.IsNullOrEmpty(text))return text;
  return English?Digits(text).Replace('٬',',').Replace('٫','.').Replace('٪','%'):
   Digits(text).Replace(',','٬').Replace('.','٫').Replace('%','٪');
 }
 public static void LocalizeInput(TextBox box){
  bool changing=false;
  box.TextChanged+=(s,e)=>{
   if(changing)return;string next=Digits(box.Text);if(next==box.Text)return;
   int caret=box.SelectionStart,length=box.SelectionLength;changing=true;
   box.Text=next;box.Select(Math.Min(caret,box.Text.Length),Math.Min(length,Math.Max(0,box.Text.Length-caret)));changing=false;
  };
 }
 public static string TodayLong(DateTime t){
  if(English)return t.ToString("dddd, MMMM d, yyyy",CultureInfo.InvariantCulture);
  var p=new PersianCalendar();
  string[] days={"یکشنبه","دوشنبه","سه‌شنبه","چهارشنبه","پنجشنبه","جمعه","شنبه"};
  string[] months={"فروردین","اردیبهشت","خرداد","تیر","مرداد","شهریور","مهر","آبان","آذر","دی","بهمن","اسفند"};
  return Digits(days[(int)t.DayOfWeek]+"، "+p.GetDayOfMonth(t)+" "+months[p.GetMonth(t)-1]+" "+p.GetYear(t));
 }
 public static bool WindowsLight(){
 try{using(var k=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")){
 object v=k==null?null:k.GetValue("AppsUseLightTheme");return v==null||Convert.ToInt32(v)!=0;
 }}catch{return true;}
 }
 public static bool Apply(Prefs p){
 bool light=p.ThemeMode=="light"||(p.ThemeMode!="dark"&&WindowsLight());
 bool english=p.Language=="en";bool changed=Theme.Light!=light||English!=english;
 Theme.Light=light;English=english;return changed;
 }
 public static void StyleCombo(ComboBox box){
 box.Background=Theme.B(Theme.Raised);box.Foreground=Theme.B(Theme.Text);box.BorderBrush=Theme.B(Theme.Border);
 box.Template=(ControlTemplate)XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='{x:Type ComboBox}'>
 <Grid>
  <Border Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1' CornerRadius='6'/>
  <ToggleButton Focusable='False' IsChecked='{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}'>
   <ToggleButton.Template><ControlTemplate TargetType='ToggleButton'><Border Background='Transparent'><TextBlock Text='⌄' FontSize='16' Foreground='{Binding Foreground, RelativeSource={RelativeSource AncestorType=ComboBox}}' HorizontalAlignment='Right' VerticalAlignment='Center' Margin='0,0,9,0'/></Border></ControlTemplate></ToggleButton.Template>
  </ToggleButton>
  <ContentPresenter Content='{TemplateBinding SelectionBoxItem}' ContentTemplate='{TemplateBinding SelectionBoxItemTemplate}' IsHitTestVisible='False' TextElement.Foreground='{TemplateBinding Foreground}' Margin='9,5,27,5' VerticalAlignment='Center'/>
  <Popup x:Name='PART_Popup' Placement='Bottom' IsOpen='{TemplateBinding IsDropDownOpen}' AllowsTransparency='True' Focusable='False' PopupAnimation='Fade'>
   <Border Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1' CornerRadius='6' MinWidth='{Binding ActualWidth, RelativeSource={RelativeSource TemplatedParent}}'>
    <ScrollViewer MaxHeight='260' CanContentScroll='True'><ItemsPresenter/></ScrollViewer>
   </Border>
  </Popup>
 </Grid></ControlTemplate>");
 var items=new Style(typeof(ComboBoxItem));items.Setters.Add(new Setter(Control.BackgroundProperty,Theme.B(Theme.Panel)));
 items.Setters.Add(new Setter(Control.ForegroundProperty,Theme.B(Theme.Text)));
 items.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(9,5,9,5)));
 var highlight=new Trigger{Property=ComboBoxItem.IsHighlightedProperty,Value=true};
 highlight.Setters.Add(new Setter(Control.BackgroundProperty,Theme.B(Theme.Raised)));items.Triggers.Add(highlight);
 box.ItemContainerStyle=items;
 }
 public static void StyleMenu(ContextMenu menu){
 menu.Background=Theme.B(Theme.Panel);menu.Foreground=Theme.B(Theme.Text);menu.BorderBrush=Theme.B(Theme.Border);
 }
 static readonly Dictionary<string,string> en=new Dictionary<string,string>{
 {"مرتب‌سازی ارزها","Reorder assets"},{"انتخاب و ترتیب دارایی‌ها","Choose and order assets"},
 {"بالا","Up"},{"پایین","Down"},{"دارایی‌های انتخاب‌شده","Selected assets"},
 {"این ترکیب قبلاً ساخته شده است.","This combination already exists."},
 {"انتخاب دست‌کم یک دارایی.","Choose at least one asset."},
 {"جابه‌جایی به بالا","Move up"},{"جابه‌جایی به پایین","Move down"},
 {"چند","Chand"},{"تومان","Toman"},{"تتر","Tether"},{"بیت‌کوین","Bitcoin"},{"اتریوم","Ethereum"},
 {"یورو","Euro"},{"پوند انگلیس","British pound"},{"درهم امارات","UAE dirham"},{"لیر ترکیه","Turkish lira"},
 {"ین ژاپن","Japanese yen"},{"دلار کانادا","Canadian dollar"},{"فرانک سوئیس","Swiss franc"},
 {"یوان چین","Chinese yuan"},{"دلار استرالیا","Australian dollar"},{"روپیه هند","Indian rupee"},
 {"ریال عربستان","Saudi riyal"},{"اونس طلا","Gold ounce"},{"سولانا","Solana"},{"ریپل","XRP"},{"دلار آمریکا","US dollar"},
 {"وون کره","South Korean won"},{"دلار هنگ‌کنگ","Hong Kong dollar"},{"دلار نیوزیلند","New Zealand dollar"},
 {"دلار سنگاپور","Singapore dollar"},{"کرون سوئد","Swedish krona"},{"کرون نروژ","Norwegian krone"},
 {"کرون دانمارک","Danish krone"},{"زلوتی لهستان","Polish zloty"},{"کرون چک","Czech koruna"},
 {"فورینت مجارستان","Hungarian forint"},{"لئوی رومانی","Romanian leu"},{"رئال برزیل","Brazilian real"},
 {"پزوی مکزیک","Mexican peso"},{"رند آفریقای جنوبی","South African rand"},{"بات تایلند","Thai baht"},
 {"روپیه اندونزی","Indonesian rupiah"},{"رینگیت مالزی","Malaysian ringgit"},{"پزوی فیلیپین","Philippine peso"},
 {"دونگ ویتنام","Vietnamese dong"},{"روپیه پاکستان","Pakistani rupee"},{"تاکای بنگلادش","Bangladeshi taka"},
 {"پوند مصر","Egyptian pound"},{"ریال قطر","Qatari riyal"},{"دینار کویت","Kuwaiti dinar"},
 {"ریال عمان","Omani rial"},{"دینار بحرین","Bahraini dinar"},{"دینار عراق","Iraqi dinar"},
 {"افغانی","Afghani"},{"درام ارمنستان","Armenian dram"},{"لاری گرجستان","Georgian lari"},
 {"منات آذربایجان","Azerbaijani manat"},{"روبل روسیه","Russian ruble"},{"گریونای اوکراین","Ukrainian hryvnia"},
 {"تنگه قزاقستان","Kazakhstani tenge"},{"دلار تایوان","Taiwan dollar"},
 {"بازارها","Markets"},{"به‌روزرسانی","Refresh"},{"ساخت ویجت","Create widget"},{"تنظیمات چند","Chand settings"},
 {"تنظیمات","Settings"},{"نمای بازار","Market view"},{"در انتظار داده","Waiting for data"},
  {"نمودار با نرخ تاریخی تتر به تومان برآورد می‌شود.","Chart is estimated using historical Tether/Toman rates."},
  {"نمودار با فرض برابری تاریخی تتر و دلار برآورد شده است.","Historical Tether/USD parity is assumed."},
 {"ویجت ترکیبی","Combined widget"},{"انتخاب دست‌کم دو دارایی.","Choose at least two assets."},
 {"ساخت ویجت ترکیبی","Create combined widget"},{"منبع تاریخچه","History source"},
 {"طلای ۱۸ عیار (گرم)","18K gold (gram)"},{"دارایی‌های ویجت","Widget assets"},
 {"دو یا چند دارایی انتخاب کنید. ترتیب انتخاب، ترتیب ردیف‌ها است.","Choose two or more assets. Selection order determines row order."},
 {"فهرست پیگیری","Watchlist"},{"برای دیدن نمودار، یک مورد را انتخاب کنید","Select an asset to view its chart"},
 {"مدیریت","Manage"},{"جست‌وجوی نام یا نماد…","Search by name or symbol…"},{"جست‌وجوی نام یا نماد","Search by name or symbol"},
 {"موردی پیدا نشد.","No matching assets."},{"ساخت ویجت برای","Create widget for"},
 {"نرخ دستی · نمودار برای نرخ دستی موجود نیست","Manual rate · no historical chart available"},
 {"در حال دریافت نمودار…","Loading chart…"},{"در حال بروزرسانی","Updating"},{"نمودار به‌روز شد","Chart updated"},{"نمودار این بازه در دسترس نیست","Chart unavailable for this period"},
 {"در حال دریافت نرخ‌ها…","Loading rates…"},{"آخرین تلاش برای دریافت","Last refresh attempt"},
 {"نرخ ارزها ممکن است روزانه باشند","Currency reference rates may be daily"},
 {"اتصال به منابع برقرار نشد. اینترنت یا محدودیت سرویس را بررسی کنید.","Could not reach data sources. Check your connection or service availability."},
 {"دریافت داده با خطا روبه‌رو شد.","Could not retrieve data."},{"نمایش و منابع نرخ","Display and rate sources"},
 {"پوسته روشن","Light theme"},{"اجرای خودکار هنگام ورود به ویندوز","Start when I sign in to Windows"},
 {"فاصلهٔ به‌روزرسانی","Refresh interval (seconds)"},{"نرخ دستی تتر به تومان (اختیاری)","Manual Tether rate in Toman (optional)"},
 {"صفر یعنی دریافت خودکار از نوبیتکس.","Zero uses the automatic Nobitex rate."},{"دارایی‌های فهرست","Watchlist assets"},
 {"ذخیره","Save"},{"انصراف","Cancel"},{"نرخ دستی معتبر نیست.","Enter a valid manual rate."},
 {"حداقل یک دارایی انتخاب کنید.","Select at least one asset."},{"ذخیره اجرای خودکار ممکن نشد.","Could not save the startup setting."},
 {"دادهٔ نمونه","Sample data"},{"پیش‌نمایش · داده‌های نمونه","Preview · sample data"},{"آماده","Ready"},
 {"نرخ دستی","Manual rate"},{"برآورد از تتر","Estimated from Tether"},{"تبدیل با تتر","Converted using Tether"},
 {"نرخ مبنای تومان در دسترس نیست","Toman reference rate unavailable"},{"دادهٔ نمودار در دسترس نیست","Chart data unavailable"},
 {"نمایش برنامه","Show dashboard"},{"تنظیم شفافیت و اندازه","Adjust opacity and size"},{"بستن این ویجت","Close this widget"},
 {"خروج از چند","Exit Chand"},{"برای تنظیمات کلیک راست کنید","Right-click for settings"},
 {"تنظیم ویجت","Widget settings"},{"شفافیت","Opacity"},{"اندازه","Size"},
 {"همیشه بالای پنجره‌ها","Always on top"},{"انجام شد","Done"},
 {"پوسته","Theme"},{"زبان","Language"},{"هماهنگ با ویندوز","Follow Windows"},{"تاریک","Dark"},{"روشن","Light"},
 {"نمایش در نوار وظیفه","Show in taskbar"},{"کوچک کردن","Minimize"},{"حذف از نوار وظیفه","Remove from taskbar"},{"خروج","Exit"},
 {"تنظیم رنگ روند","Trend colors"},{"رنگ پیش‌فرض روند","Default trend colors"},{"رنگ پیش‌فرض همه ارزها","Default for all assets"},
 {"سبز","Green"},{"قرمز","Red"},{"هنگام افزایش قیمت","When price rises"},{"هنگام کاهش قیمت","When price falls"},{"بازگشت به پیش‌فرض","Reset to default"},
 {"نمایش کنار ساعت","Show in notification area"},{"حذف از کنار ساعت","Remove from notification area"},
 {"نمودار از نرخ‌های ثبت‌شده در این برنامه است.","Chart uses rates recorded by this app."},
 {"هشدار تغییر ناگهانی قیمت","Sudden price change alert"},{"هشدارهای اخیر","Recent alerts"},
 {"تاریخچه","History"},
 {"هنوز هشداری ثبت نشده است.","No alerts recorded yet."},{"آستانه تغییر قیمت (درصد)","Price change threshold (percent)"},
 {"بازه بررسی تغییر (دقیقه)","Change detection window (minutes)"},
 {"برای بررسی هشدار، فاصله به‌روزرسانی در صورت نیاز کوتاه‌تر می‌شود.","The refresh interval is shortened when needed to check for alerts."},
 {"آستانه باید بین ۰٫۱ و ۱۰۰ درصد باشد.","Enter a threshold between 0.1 and 100 percent."},
 {"پوشش منبع کمتر از بازه انتخابی است.","The source covers less than the selected period."},
 {"در حال جمع‌آوری نرخ‌های واقعی برای نمودار…","Collecting actual rates for the chart…"}
 };
 static readonly string[] keys=en.Keys.OrderByDescending(k=>k.Length).ToArray();
 public static string L(string text){
 if(!English||String.IsNullOrEmpty(text))return Digits(text);
 string exact;if(en.TryGetValue(text,out exact))return Digits(exact);
 foreach(var k in keys)if(text.Contains(k))text=text.Replace(k,en[k]);
 return Digits(text);
 }
}
}
