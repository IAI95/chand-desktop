using System;
using System.Linq;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Interop;
using System.Runtime.InteropServices;

namespace ChandDesk {
[Flags]
public enum WidgetEdge { None=0,Left=1,Right=2,Top=4,Bottom=8 }
public static class WidgetResize {
 public const double Min=90,Max=500;
 public static WidgetEdge Hit(Point p,double width,double height){
  if(p.X<0||p.Y<0||p.X>width||p.Y>height)return WidgetEdge.None;
  const double margin=8,corner=15;
  if((p.X<=corner||p.X>=width-corner)&&(p.Y<=corner||p.Y>=height-corner))
   return (p.X<=corner?WidgetEdge.Left:WidgetEdge.Right)|(p.Y<=corner?WidgetEdge.Top:WidgetEdge.Bottom);
  var edge=WidgetEdge.None;
  if(p.X<=margin)edge|=WidgetEdge.Left;else if(p.X>=width-margin)edge|=WidgetEdge.Right;
  if(p.Y<=margin)edge|=WidgetEdge.Top;else if(p.Y>=height-margin)edge|=WidgetEdge.Bottom;
  return edge;
 }
 public static double Size(double original,WidgetEdge edge,Vector delta){
  double dx=(edge&WidgetEdge.Left)!=0?-delta.X:(edge&WidgetEdge.Right)!=0?delta.X:0;
  double dy=(edge&WidgetEdge.Top)!=0?-delta.Y:(edge&WidgetEdge.Bottom)!=0?delta.Y:0;
  double change=Math.Abs(dx)>=Math.Abs(dy)?dx:dy;
  return Math.Max(Min,Math.Min(Max,original+change));
 }
 public static Cursor CursorFor(WidgetEdge edge){
  if(edge==WidgetEdge.Left||edge==WidgetEdge.Right)return Cursors.SizeWE;
  if(edge==WidgetEdge.Top||edge==WidgetEdge.Bottom)return Cursors.SizeNS;
  if(edge==(WidgetEdge.Left|WidgetEdge.Top)||edge==(WidgetEdge.Right|WidgetEdge.Bottom))return Cursors.SizeNWSE;
  if(edge==(WidgetEdge.Right|WidgetEdge.Top)||edge==(WidgetEdge.Left|WidgetEdge.Bottom))return Cursors.SizeNESW;
  return Cursors.Arrow;
 }
}
public class SquareWidget : Window {
 readonly MainWindow app; readonly WidgetPrefs prefs;
 TextBlock date,name,price,change,source; Plot plot; Border card;Grid grid;Viewbox view;HwndSource hwndSource;
 DispatcherTimer clock;StackPanel multiRows;bool pressed;Point pressPoint;
 bool resizing;WidgetEdge resizeEdge;Point resizeScreen;double resizeLeft,resizeTop,resizeSize;
 static readonly string[] Months={"فروردین","اردیبهشت","خرداد","تیر","مرداد","شهریور","مهر","آبان","آذر","دی","بهمن","اسفند"};
 static readonly string[] Days={"یکشنبه","دوشنبه","سه‌شنبه","چهارشنبه","پنجشنبه","جمعه","شنبه"};
 static readonly string[] EnMonths={"Farvardin","Ordibehesht","Khordad","Tir","Mordad","Shahrivar","Mehr","Aban","Azar","Dey","Bahman","Esfand"};
 static readonly string[] EnDays={"Sunday","Monday","Tuesday","Wednesday","Thursday","Friday","Saturday"};
 static string Fa(string s){for(int i=0;i<10;i++)s=s.Replace((char)('0'+i),(char)('۰'+i));return s;}
 static string Today(){
 var t=DateTime.Now;var p=new PersianCalendar();
 if(Appearance.English)return Appearance.TodayLong(t);
 return Days[(int)t.DayOfWeek]+"  "+Fa(p.GetDayOfMonth(t).ToString())+" "+Months[p.GetMonth(t)-1]+" "+Fa(p.GetYear(t).ToString());
 }
 TextBlock Text(string s,double size,string color,bool bold=false){
 return new TextBlock{Text=Appearance.L(s),FontSize=size,Foreground=Theme.B(color),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,TextAlignment=TextAlignment.Center};
 }
 public SquareWidget(MainWindow app,WidgetPrefs prefs){
 this.app=app;this.prefs=prefs;
 Title=Appearance.L("چند")+" · "+(app.FindAsset(prefs.Id)==null?prefs.Id:Appearance.L(app.FindAsset(prefs.Id).Name));
 WindowStyle=WindowStyle.None;AllowsTransparency=true;Background=Brushes.Transparent;
 ResizeMode=ResizeMode.NoResize;ShowInTaskbar=false;Topmost=prefs.Topmost;
 Width=Height=Math.Max(WidgetResize.Min,Math.Min(WidgetResize.Max,prefs.Size>0?prefs.Size:220));
 Opacity=Math.Max(.3,Math.Min(1,prefs.Opacity>0?prefs.Opacity:.92));
 var area=SystemParameters.WorkArea;
 Left=prefs.Left>=SystemParameters.VirtualScreenLeft&&prefs.Left+Width<=SystemParameters.VirtualScreenLeft+SystemParameters.VirtualScreenWidth?prefs.Left:Math.Max(area.Left,area.Right-Width-20);
 Top=prefs.Top>=SystemParameters.VirtualScreenTop&&prefs.Top+Height<=SystemParameters.VirtualScreenTop+SystemParameters.VirtualScreenHeight?prefs.Top:area.Top+20;
 date=Text(Today(),12,Theme.Muted);date.Margin=new Thickness(0,0,0,9);
 name=Text("",19,Theme.Text,true);price=Text("",28,Theme.Text,true);
 view=new Viewbox{Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,Child=price,MaxHeight=36};
 change=Text("",12,Theme.Accent);plot=new Plot{Mini=true,Color=Theme.Accent,Margin=new Thickness(3,2,3,2)};
 source=Text("تومان",11,Theme.Muted);
 if(app.WidgetAssets(prefs).Count>1){
  multiRows=new StackPanel();
  var multiContent=new Grid{Margin=new Thickness(12,10,12,8)};
  multiContent.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});multiContent.RowDefinitions.Add(new RowDefinition());
  multiContent.Children.Add(date);
  var rowsScroll=new ScrollViewer{Content=multiRows,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
  Grid.SetRow(rowsScroll,1);multiContent.Children.Add(rowsScroll);grid=null;
  card=new Border{Background=Theme.B(Theme.Panel),BorderBrush=Theme.B(Theme.Border),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(22),Child=multiContent};
 }else{
  grid=new Grid{Margin=new Thickness(12,12,12,10)};
  for(int i=0;i<5;i++)grid.RowDefinitions.Add(new RowDefinition{Height=i==3?new GridLength(1,GridUnitType.Star):GridLength.Auto});
  grid.Children.Add(date);Grid.SetRow(name,1);grid.Children.Add(name);
  Grid.SetRow(view,2);grid.Children.Add(view);
  var mid=new Grid();mid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});mid.RowDefinitions.Add(new RowDefinition());
  mid.Children.Add(change);Grid.SetRow(plot,1);mid.Children.Add(plot);
  Grid.SetRow(mid,3);grid.Children.Add(mid);
  Grid.SetRow(source,4);grid.Children.Add(source);
  card=new Border{Background=Theme.B(Theme.Panel),BorderBrush=Theme.B(Theme.Border),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(22),Child=grid};
 }
 Content=card;
 var menu=new FadingMenu();
 menu.Add(()=>Appearance.L("نمایش برنامه"),()=>app.OpenDashboard());
 if(prefs.AssetIds!=null&&prefs.AssetIds.Count>1)menu.Add(()=>Appearance.L("انتخاب و ترتیب دارایی‌ها"),()=>app.EditCombinedWidget(prefs));
 menu.Add(()=>Appearance.L("تنظیم شفافیت و اندازه"),Configure);
 menu.Add(()=>Appearance.L("نمایش کنار ساعت"),()=>app.ToggleTaskbar(prefs.Id),()=>app.HasTaskbar(prefs.Id));
 menu.Add(()=>Appearance.L("بستن این ویجت"),()=>Close());
 menu.Add(()=>Appearance.L("خروج از چند"),()=>app.ExitApp());
 menu.Attach(this);ToolTip=Appearance.L("برای تنظیمات کلیک راست کنید");
 PreviewMouseLeftButtonDown+=(s,e)=>{
  var p=e.GetPosition(this);var edge=WidgetResize.Hit(p,ActualWidth,ActualHeight);
  if(edge!=WidgetEdge.None){
   resizeEdge=edge;resizeScreen=PointToScreen(p);resizeLeft=Left;resizeTop=Top;resizeSize=Width;
   resizing=Mouse.Capture(this);pressed=false;
   if(resizing){Cursor=WidgetResize.CursorFor(edge);e.Handled=true;return;}
  }
  if(!IsScrollControl(e.OriginalSource)){pressed=true;pressPoint=p;}
 };
 PreviewMouseMove+=(s,e)=>{
  if(resizing){
   var screen=PointToScreen(e.GetPosition(this));var delta=screen-resizeScreen;
   var target=PresentationSource.FromVisual(this);
   if(target!=null&&target.CompositionTarget!=null)delta=target.CompositionTarget.TransformFromDevice.Transform(delta);
   double size=WidgetResize.Size(resizeSize,resizeEdge,delta);
   Width=Height=size;
   if((resizeEdge&WidgetEdge.Left)!=0)Left=resizeLeft+resizeSize-size;
   if((resizeEdge&WidgetEdge.Top)!=0)Top=resizeTop+resizeSize-size;
   prefs.Size=size;ApplySizeStyle();RefreshDisplay();e.Handled=true;return;
  }
  if(e.LeftButton==MouseButtonState.Released)
   Cursor=WidgetResize.CursorFor(WidgetResize.Hit(e.GetPosition(this),ActualWidth,ActualHeight));
  if(!pressed||e.LeftButton!=MouseButtonState.Pressed)return;
  var p=e.GetPosition(this);
  if(Math.Abs(p.X-pressPoint.X)<SystemParameters.MinimumHorizontalDragDistance&&Math.Abs(p.Y-pressPoint.Y)<SystemParameters.MinimumVerticalDragDistance)return;
  pressed=false;try{DragMove();app.FinishWidgetDrag(this);}catch(InvalidOperationException){}
 };
 PreviewMouseLeftButtonUp+=(s,e)=>{
  if(resizing){FinishResize();e.Handled=true;return;}
  if(pressed){pressed=false;Dispatcher.BeginInvoke(new Action(()=>app.OpenDashboard()));}
 };
 LostMouseCapture+=(s,e)=>{if(resizing&&Mouse.Captured!=this)FinishResize();};
 MouseLeave+=(s,e)=>{if(!resizing)Cursor=Cursors.Arrow;if(Mouse.LeftButton!=MouseButtonState.Pressed)pressed=false;};
 ApplySizeStyle();
 clock=new DispatcherTimer{Interval=TimeSpan.FromSeconds(30)};clock.Tick+=(s,e)=>{date.Text=Today();RefreshDisplay();};clock.Start();
 Closed+=(s,e)=>{clock.Stop();if(hwndSource!=null&&!hwndSource.IsDisposed)hwndSource.RemoveHook(MovingHook);};RefreshDisplay();
 }
 void FinishResize(){
  if(!resizing)return;
  resizing=false;pressed=false;Cursor=Cursors.Arrow;
  if(Mouse.Captured==this)Mouse.Capture(null);
  prefs.Size=Width;RememberPosition();app.Persist();
 }
 static bool IsScrollControl(object source){
  var d=source as DependencyObject;
  while(d!=null){
   if(d is ScrollBar||d is Thumb)return true;
   d=d is Visual?VisualTreeHelper.GetParent(d):LogicalTreeHelper.GetParent(d);
  }
  return false;
 }
 protected override void OnSourceInitialized(EventArgs e){
 base.OnSourceInitialized(e);hwndSource=HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
 if(hwndSource!=null)hwndSource.AddHook(MovingHook);
 }
 IntPtr MovingHook(IntPtr hwnd,int msg,IntPtr wParam,IntPtr lParam,ref bool handled){
 if(msg==0x0216&&lParam!=IntPtr.Zero){
 var r=(WidgetMagnet.Rect)Marshal.PtrToStructure(lParam,typeof(WidgetMagnet.Rect));
 WidgetMagnet.Snap(this,ref r,app.WidgetWindows);Marshal.StructureToPtr(r,lParam,false);
 }
 return IntPtr.Zero;
 }
 public void RememberPosition(){prefs.Left=Left;prefs.Top=Top;}
 void ApplySizeStyle(){
 if(multiRows!=null){card.CornerRadius=new CornerRadius(Width<=150?13:22);return;}
 bool compact=Width<=150;grid.Margin=compact?new Thickness(6):new Thickness(12,12,12,10);
 date.FontSize=compact?10:12;date.Margin=new Thickness(0,0,0,compact?3:9);
 name.FontSize=compact?13:19;name.TextTrimming=TextTrimming.CharacterEllipsis;
 price.FontSize=compact?18:28;view.MaxHeight=compact?23:36;
 change.FontSize=compact?10:12;source.FontSize=compact?9:11;
 plot.Visibility=compact?Visibility.Collapsed:Visibility.Visible;
 card.CornerRadius=new CornerRadius(compact?13:22);
 }
 public void RefreshDisplay(){
 var a=app.FindAsset(prefs.Id);if(a==null)return;
 card.Background=Theme.B(Theme.Panel);card.BorderBrush=Theme.B(Theme.Border);
 date.Foreground=Theme.B(Theme.Muted);name.Foreground=price.Foreground=Theme.B(Theme.Text);source.Foreground=Theme.B(Theme.Muted);
 Title=Appearance.L("چند")+" · "+Appearance.L(a.Name);
 ToolTip=Appearance.L("برای تنظیمات کلیک راست کنید");
 date.Text=Width<=150?CompactDate():Today();
 var shown=app.WidgetAssets(prefs);
 if(shown.Count>1){RefreshComposite(shown);return;}
 name.Text=Width<=150?a.Code:Appearance.L(a.Name)+"  ·  "+a.Code;
 price.Text=a.Price.HasValue?Plot.Format(a.Price.Value):"—";
 change.Text=a.Change.HasValue?Appearance.Number((a.Change.Value>=0?"+":"")+a.Change.Value.ToString("N2",CultureInfo.InvariantCulture)+"%"):"";
 change.Foreground=Theme.B(app.TrendColor(a,false));
 plot.Points=a.History;plot.Color=app.TrendColor(a,true);plot.InvalidateVisual();
 source.Text=Appearance.L("تومان"); 
 }
 void RefreshComposite(System.Collections.Generic.List<Asset> list){
 multiRows.Children.Clear();
 double rowHeight=Math.Max(24,(Height-64-3*Math.Max(0,list.Count-1))/Math.Max(1,list.Count));
 double iconSize=Math.Max(16,Math.Min(38,rowHeight*.62));
 double codeSize=Math.Max(9,Math.Min(17,rowHeight*.28));
 double valueSize=Math.Max(10,Math.Min(22,rowHeight*.37));
 foreach(var a in list){
  var row=new Grid{Height=rowHeight,Margin=new Thickness(0,1,0,1)};
  row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(iconSize+7)});
  row.ColumnDefinitions.Add(new ColumnDefinition());
  row.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
  FrameworkElement badge;
  if(FlagBadge.Supports(a.Code))badge=new FlagBadge{Code=a.Code,Width=iconSize,Height=iconSize,VerticalAlignment=VerticalAlignment.Center};
  else badge=new Border{Width=iconSize,Height=iconSize,CornerRadius=new CornerRadius(iconSize/2),Background=Theme.B(a.Color),VerticalAlignment=VerticalAlignment.Center,
   Child=new TextBlock{Text=a.Symbol,FontFamily=new FontFamily("Segoe UI Symbol"),FontWeight=FontWeights.Bold,FontSize=Math.Max(9,iconSize*.46),Foreground=Brushes.White,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}};
  row.Children.Add(badge);
  var identity=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
  identity.Children.Add(new TextBlock{Text=Appearance.Digits(a.Code),FontSize=codeSize,FontWeight=FontWeights.SemiBold,Foreground=Theme.B(Theme.Text),TextTrimming=TextTrimming.CharacterEllipsis});
  if(Width>145)identity.Children.Add(new TextBlock{Text=Appearance.L(a.Name),FontSize=Math.Max(8,codeSize*.68),Foreground=Theme.B(Theme.Muted),TextTrimming=TextTrimming.CharacterEllipsis});
  Grid.SetColumn(identity,1);row.Children.Add(identity);
  var quote=new StackPanel{VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Right};
  double tone=AbsoluteChange(a);
  var direction=a.Change.HasValue?(a.Change.Value>0?"↑":a.Change.Value<0?"↓":"→"):"·";
  var move=a.Price.HasValue&&a.Change.HasValue?CompactValue(tone):"—";
  var trend=new TextBlock{Text=direction+" "+move,FontSize=Math.Max(9,codeSize*.76),FontWeight=FontWeights.SemiBold,Foreground=Theme.B(app.TrendColor(a,false)),HorizontalAlignment=HorizontalAlignment.Right};
  quote.Children.Add(trend);
  quote.Children.Add(new TextBlock{Text=a.Price.HasValue?CompactValue(a.Price.Value):"—",FontSize=valueSize,FontWeight=FontWeights.Bold,Foreground=Theme.B(Theme.Text),HorizontalAlignment=HorizontalAlignment.Right});
  row.ToolTip=a.Code+"  ·  "+(a.Price.HasValue?Plot.Format(a.Price.Value):"—")+" "+Appearance.L("تومان");
  Grid.SetColumn(quote,2);row.Children.Add(quote);multiRows.Children.Add(row);
  if(a!=list[list.Count-1])multiRows.Children.Add(new Border{Height=1,Background=Theme.B(Theme.Border),Margin=new Thickness(0,1,0,1)});
 }
 }
 static double AbsoluteChange(Asset a){
  if(!a.Price.HasValue||!a.Change.HasValue||a.Change.Value<=-100)return 0;
  return Math.Abs(a.Price.Value-a.Price.Value/(1+a.Change.Value/100));
 }
 static string CompactValue(double v){
  if(v>=1e9)return Appearance.Number((v/1e9).ToString("0.##",CultureInfo.InvariantCulture)+"B");
  if(v>=1e6)return Appearance.Number((v/1e6).ToString("0.##",CultureInfo.InvariantCulture)+"M");
  return Plot.Format(v);
 }
 static string CompactDate(){
 var t=DateTime.Now;if(Appearance.English)return t.ToString("yyyy/MM/dd",CultureInfo.InvariantCulture);var p=new PersianCalendar();
 string s=String.Format("{0:0000}/{1:00}/{2:00}",p.GetYear(t),p.GetMonth(t),p.GetDayOfMonth(t));
 return Fa(s);
 }
 void Configure(){
 var win=new Window{Title=Appearance.L("تنظیم ویجت"),Owner=this,Width=340,Height=285,WindowStartupLocation=WindowStartupLocation.CenterOwner,ResizeMode=ResizeMode.NoResize,Background=Theme.B(Theme.Panel)};
 var p=new StackPanel{Margin=new Thickness(18)};
 p.Children.Add(Text("شفافیت",16,Theme.Text,true));
 var opacity=new Slider{Minimum=30,Maximum=100,Value=Opacity*100,TickFrequency=1,Margin=new Thickness(0,4,0,10)};
 var label=Text(((int)opacity.Value)+"%",12,Theme.Muted);
 p.Children.Add(opacity);p.Children.Add(label);
 opacity.ValueChanged+=(s,e)=>{Opacity=e.NewValue/100;prefs.Opacity=Opacity;label.Text=Appearance.Digits(((int)e.NewValue)+"%");};
 p.Children.Add(Text("اندازه",16,Theme.Text,true));
 var size=new Slider{Minimum=WidgetResize.Min,Maximum=WidgetResize.Max,Value=Width,TickFrequency=5,IsSnapToTickEnabled=true,Margin=new Thickness(0,4,0,8)};p.Children.Add(size);
 var sizeLabel=Text(((int)Width)+" px",11,Theme.Muted);p.Children.Add(sizeLabel);
 size.ValueChanged+=(s,e)=>{Width=Height=e.NewValue;prefs.Size=e.NewValue;ApplySizeStyle();RefreshDisplay();sizeLabel.Text=Appearance.Digits(((int)e.NewValue)+" px");};
 var top=new CheckBox{Content=Appearance.L("همیشه بالای پنجره‌ها"),IsChecked=Topmost,Foreground=Theme.B(Theme.Text),Margin=new Thickness(0,6,0,8)};
 top.Checked+=(s,e)=>{Topmost=true;prefs.Topmost=true;};top.Unchecked+=(s,e)=>{Topmost=false;prefs.Topmost=false;};p.Children.Add(top);
 var done=new Button{Content=Appearance.L("انجام شد"),Padding=new Thickness(6)};done.Click+=(s,e)=>win.Close();p.Children.Add(done);
 win.Content=p;win.Height=315;win.Closed+=(s,e)=>app.FinishWidgetDrag(this);WindowFade.ShowDialog(win);
 }
}
public class FlagBadge : FrameworkElement {
 public string Code {get;set;}
 public static bool Supports(string code){return new[]{"USD","EUR","GBP","JPY","CNY","AED","TRY","INR"}.Contains(code);}
 static Brush C(string hex){return Theme.B(hex);}
 static void RectFill(DrawingContext dc,string c,double x,double y,double w,double h){dc.DrawRectangle(C(c),null,new Rect(x,y,w,h));}
 static void Dot(DrawingContext dc,string c,double x,double y,double r){dc.DrawEllipse(C(c),null,new Point(x,y),r,r);}
 static void Star(DrawingContext dc,string c,double x,double y,double r){
  var g=new StreamGeometry();using(var p=g.Open()){
   for(int i=0;i<10;i++){double angle=-Math.PI/2+i*Math.PI/5,rad=i%2==0?r:r*.42;
    var pt=new Point(x+rad*Math.Cos(angle),y+rad*Math.Sin(angle));if(i==0)p.BeginFigure(pt,true,true);else p.LineTo(pt,true,false);}
  }g.Freeze();dc.DrawGeometry(C(c),null,g);
 }
 protected override void OnRender(DrawingContext dc){
  dc.PushTransform(new ScaleTransform(ActualWidth/32,ActualHeight/32));
  dc.PushClip(new EllipseGeometry(new Point(16,16),16,16));
  const string white="#FFFFFF",red="#D52B3E",blue="#163F8A",gold="#FFD34D";
  switch(Code){
   case "USD":
    RectFill(dc,white,0,0,32,32);for(int i=0;i<13;i+=2)RectFill(dc,red,0,i*32.0/13,32,32.0/13);
    RectFill(dc,blue,0,0,17,17);for(int y=0;y<5;y++)for(int x=0;x<5;x++)Dot(dc,white,2+x*3,2+y*3,.65);break;
   case "EUR":
    RectFill(dc,"#17459C",0,0,32,32);for(int i=0;i<12;i++){double a=i*Math.PI/6-Math.PI/2;Star(dc,gold,16+9*Math.Cos(a),16+9*Math.Sin(a),1.35);}break;
   case "GBP":
    RectFill(dc,blue,0,0,32,32);
    dc.DrawLine(new Pen(C(white),7),new Point(0,0),new Point(32,32));dc.DrawLine(new Pen(C(white),7),new Point(32,0),new Point(0,32));
    dc.DrawLine(new Pen(C(red),2.5),new Point(0,0),new Point(32,32));dc.DrawLine(new Pen(C(red),2.5),new Point(32,0),new Point(0,32));
    RectFill(dc,white,12,0,8,32);RectFill(dc,white,0,12,32,8);RectFill(dc,red,14,0,4,32);RectFill(dc,red,0,14,32,4);break;
   case "JPY":RectFill(dc,white,0,0,32,32);Dot(dc,"#BC002D",16,16,7);break;
   case "CNY":RectFill(dc,"#DE2910",0,0,32,32);Star(dc,gold,11,11,5);for(int i=0;i<4;i++)Star(dc,gold,18+2*Math.Sin(i*.9),6+i*3,1.3);break;
   case "AED":RectFill(dc,"#007A3D",0,0,32,11);RectFill(dc,white,0,11,32,10);RectFill(dc,"#111111",0,21,32,11);RectFill(dc,red,0,0,9,32);break;
   case "TRY":RectFill(dc,"#E30A17",0,0,32,32);Dot(dc,white,14,16,8);Dot(dc,"#E30A17",17,14.5,6.5);Star(dc,white,23,16,3);break;
   case "INR":RectFill(dc,"#FF9933",0,0,32,11);RectFill(dc,white,0,11,32,10);RectFill(dc,"#138808",0,21,32,11);Dot(dc,"#000080",16,16,3);Dot(dc,white,16,16,1.8);break;
  }
  dc.Pop();dc.Pop();
 }
}
}
