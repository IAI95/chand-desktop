using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Windows;
using System.Windows.Interop;
using Forms=System.Windows.Forms;

namespace ChandDesk {
public static class WindowCaption {
 [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hwnd,int index);
 [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr hwnd,int index,int value);
 [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int cx,int cy,uint flags);
 public static void HideIcon(Window window){
  var h=new WindowInteropHelper(window).Handle;if(h==IntPtr.Zero)return;
  const int exStyle=-20,dialogModalFrame=1;
  SetWindowLong(h,exStyle,GetWindowLong(h,exStyle)|dialogModalFrame);
  SetWindowPos(h,IntPtr.Zero,0,0,0,0,0x27);
 }
}
public sealed class AppTrayIcon : IDisposable {
 readonly Forms.NotifyIcon icon;readonly FadingTrayMenu menu;readonly Icon image;
 public AppTrayIcon(MainWindow app){
  using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("ChandIcon"))
   using(var original=new Icon(stream))image=(Icon)original.Clone();
  menu=new FadingTrayMenu();
  var open=menu.Items.Add("",null,(s,e)=>app.OpenDashboard());
  var alerts=menu.Items.Add("",null,(s,e)=>app.ShowRecentAlerts());
  var exit=menu.Items.Add("",null,(s,e)=>app.ExitApp());
  menu.Opening+=(s,e)=>{open.Text=Appearance.L("نمایش برنامه");alerts.Text=Appearance.L("هشدارهای اخیر");exit.Text=Appearance.L("خروج");};
  icon=new Forms.NotifyIcon{Icon=image,Text="Chand Desktop",ContextMenuStrip=menu};
  icon.MouseClick+=(s,e)=>{if(e.Button==Forms.MouseButtons.Left)app.OpenDashboard();};
  icon.BalloonTipClicked+=(s,e)=>app.ShowRecentAlerts();
  icon.Visible=true;
 }
 public void Notify(System.Collections.Generic.List<PriceAlert> alerts){
  if(alerts.Count==0)return;
  string text=String.Join("  |  ",alerts.Take(4).Select(a=>a.Summary()));
  if(alerts.Count>4)text+="  ·  "+Appearance.Digits("+"+(alerts.Count-4));
  if(text.Length>240)text=text.Substring(0,240);
  icon.ShowBalloonTip(5000,Appearance.L("هشدار تغییر ناگهانی قیمت"),text,Forms.ToolTipIcon.Warning);
 }
 public void Dispose(){icon.Visible=false;icon.Dispose();menu.Dispose();image.Dispose();}
}
public sealed class FadingTrayMenu : Forms.ContextMenuStrip {
 readonly Forms.Timer timer=new Forms.Timer{Interval=15};
 readonly System.Diagnostics.Stopwatch elapsed=new System.Diagnostics.Stopwatch();
 bool fadingOut,allowClose;
 public FadingTrayMenu(){
  timer.Tick+=(s,e)=>{
   double f=Math.Min(1,elapsed.ElapsedMilliseconds/150.0);
   Opacity=fadingOut?1-f:f;
   if(f>=1){timer.Stop();if(fadingOut){allowClose=true;Close(Forms.ToolStripDropDownCloseReason.CloseCalled);}}
  };
 }
 protected override void OnOpening(System.ComponentModel.CancelEventArgs e){
  timer.Stop();fadingOut=false;allowClose=false;Opacity=Forms.SystemInformation.IsMenuAnimationEnabled?0:1;base.OnOpening(e);
 }
 protected override void OnOpened(EventArgs e){
  base.OnOpened(e);if(Forms.SystemInformation.IsMenuAnimationEnabled){elapsed.Restart();timer.Start();}
 }
 protected override void OnClosing(Forms.ToolStripDropDownClosingEventArgs e){
  base.OnClosing(e);
  if(!allowClose&&Visible&&Forms.SystemInformation.IsMenuAnimationEnabled&&e.CloseReason!=Forms.ToolStripDropDownCloseReason.CloseCalled){
   e.Cancel=true;if(!fadingOut){fadingOut=true;elapsed.Restart();timer.Start();}
  }
 }
 protected override void OnClosed(Forms.ToolStripDropDownClosedEventArgs e){timer.Stop();base.OnClosed(e);}
 protected override void Dispose(bool disposing){allowClose=true;if(disposing)timer.Dispose();base.Dispose(disposing);}
}
public static class CurrencyGlyph {
 static readonly System.Collections.Generic.Dictionary<string,string> glyphs=new System.Collections.Generic.Dictionary<string,string>{
 {"USD","$"},{"EUR","€"},{"GBP","£"},{"JPY","¥"},{"CNY","¥"},{"CAD","C$"},{"AUD","A$"},
 {"INR","₹"},{"TRY","₺"},{"KRW","₩"},{"RUB","₽"},{"UAH","₴"},{"PLN","zł"},
 {"THB","฿"},{"PHP","₱"},{"VND","₫"},{"BDT","৳"},{"ILS","₪"},{"NGN","₦"},
 {"NZD","NZ$"},{"HKD","HK$"},{"SGD","S$"},{"MXN","MX$"},{"BRL","R$"},
 {"AED","د.إ"},{"SAR","ر.س"},{"CHF","Fr"},{"SEK","kr"},{"NOK","kr"},{"DKK","kr"},
 {"CZK","Kč"},{"HUF","Ft"},{"RON","lei"},{"ZAR","R"},{"IDR","Rp"},{"MYR","RM"},
 {"PKR","₨"},{"EGP","E£"},{"QAR","ر.ق"},{"KWD","د.ك"},{"OMR","ر.ع."},{"BHD","د.ب"},
 {"IQD","ع.د"},{"AFN","؋"},{"AMD","֏"},{"GEL","₾"},{"AZN","₼"},{"KZT","₸"},{"TWD","NT$"},
 {"BTC","₿"},{"ETH","Ξ"},{"USDT","₮"},{"XAU","Au"},{"GRAM","g"}
 };
 public static string For(string code,string fallback){
  string glyph;return glyphs.TryGetValue(code,out glyph)?glyph:(code??fallback??"?");
 }
}
// One Windows notification-area icon per selected asset.
public sealed class TaskbarQuote : IDisposable {
 readonly MainWindow app;public readonly string Id;
 Forms.NotifyIcon icon;Forms.ContextMenuStrip menu;
 Icon image;string imageKey;bool closed;
 public event EventHandler Closed;
 [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr handle);
 public TaskbarQuote(MainWindow app,string id){
 this.app=app;Id=id;
 menu=new FadingTrayMenu();
 menu.Items.Add("",null,(s,e)=>app.OpenDashboard()).Name="dashboard";
 menu.Items.Add("",null,(s,e)=>app.OpenWidget(id)).Name="widget";
 menu.Items.Add("",null,(s,e)=>app.ConfigureTrend(id)).Name="trend";
 menu.Items.Add(new Forms.ToolStripSeparator());
 menu.Items.Add("",null,(s,e)=>Close()).Name="remove";
 menu.Items.Add("",null,(s,e)=>app.ExitApp()).Name="exit";
 menu.Opening+=(s,e)=>LocalizeMenu();
 icon=new Forms.NotifyIcon{ContextMenuStrip=menu};
 icon.DoubleClick+=(s,e)=>app.OpenDashboard();
 RefreshDisplay();
 }
 void LocalizeMenu(){
 menu.Items["dashboard"].Text=Appearance.L("نمایش برنامه");
 menu.Items["widget"].Text=Appearance.L("ساخت ویجت");
 menu.Items["trend"].Text=Appearance.L("تنظیم رنگ روند");
 menu.Items["remove"].Text=Appearance.L("حذف از کنار ساعت");
 menu.Items["exit"].Text=Appearance.L("خروج");
 }
 public static string Short(double n){
 if(n>=1e12)return (n/1e12).ToString("0.#",CultureInfo.InvariantCulture)+"T";
 if(n>=1e9)return (n/1e9).ToString("0.#",CultureInfo.InvariantCulture)+"B";
 if(n>=1e6)return (n/1e6).ToString("0.#",CultureInfo.InvariantCulture)+"M";
 if(n>=1000)return (n/1000).ToString("0.#",CultureInfo.InvariantCulture)+"K";
 return n.ToString("0.##",CultureInfo.InvariantCulture);
 }
 public static Icon MakeIcon(string symbol,string color){
 using(var bmp=new Bitmap(64,64,System.Drawing.Imaging.PixelFormat.Format32bppArgb)){
 using(var g=Graphics.FromImage(bmp)){
 g.SmoothingMode=SmoothingMode.AntiAlias;
 using(var path=new GraphicsPath())
 using(var family=new FontFamily("Segoe UI Symbol"))
 using(var format=StringFormat.GenericTypographic){
 path.AddString(String.IsNullOrEmpty(symbol)?"?":symbol,family,(int)System.Drawing.FontStyle.Bold,48,new PointF(0,0),format);
 var b=path.GetBounds();if(b.Width>0&&b.Height>0){
 float scale=Math.Min(53/b.Width,53/b.Height);
 using(var m=new Matrix()){m.Translate(32,32);m.Scale(scale,scale);m.Translate(-b.X-b.Width/2,-b.Y-b.Height/2);path.Transform(m);}
 using(var outline=new Pen(Color.FromArgb(180,20,25,30),2.5f)){outline.LineJoin=LineJoin.Round;g.DrawPath(outline,path);}
 using(var fg=new SolidBrush(ColorTranslator.FromHtml(color)))g.FillPath(fg,path);
 }
 }
 }
 IntPtr handle=bmp.GetHicon();try{using(var temp=Icon.FromHandle(handle))return (Icon)temp.Clone();}finally{DestroyIcon(handle);}
 }
 }
 public void Show(){if(!closed)icon.Visible=true;}
 public void RefreshDisplay(){
 if(closed)return;var a=app.FindAsset(Id);if(a==null)return;
 string value=a.Price.HasValue?Plot.Format(a.Price.Value):"—";
 string tip=a.Code+" · "+value+" "+Appearance.L("تومان")+" | Chand";
 if(tip.Length>63)tip=tip.Substring(0,63);icon.Text=tip;
 string symbol=CurrencyGlyph.For(a.Code,a.Symbol);string color=app.TrendColor(a,false);
 string key=symbol+"|"+color;
 if(key!=imageKey){
 var next=MakeIcon(symbol,color);var old=image;
 icon.Icon=next;image=next;imageKey=key;if(old!=null)old.Dispose();
 }
 }
 public void Close(){Dispose();}
 public void Dispose(){
 if(closed)return;closed=true;icon.Visible=false;icon.Dispose();menu.Dispose();
 if(image!=null)image.Dispose();var handler=Closed;if(handler!=null)handler(this,EventArgs.Empty);
 }
}
}
