using System;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using ChandDesk;

class SmokeInteractions {
 static void Click(Window window){
  window.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,0,MouseButton.Left){RoutedEvent=UIElement.PreviewMouseLeftButtonDownEvent});
  window.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,0,MouseButton.Left){RoutedEvent=UIElement.PreviewMouseLeftButtonUpEvent});
 }
 static System.Collections.Generic.IEnumerable<DependencyObject> Descendants(DependencyObject root){
  for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++){
   var child=VisualTreeHelper.GetChild(root,i);yield return child;
   foreach(var sub in Descendants(child))yield return sub;
  }
 }
 [STAThread] static int Main(string[] args){
  try{
   Data.Folder=args[0];
   Appearance.English=false;
   if(Appearance.Digits("123")!="۱۲۳")throw new Exception("Persian digits");
   Appearance.English=true;
   if(Appearance.Digits("۱۲۳")!="123")throw new Exception("English digits");
   var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
   WindowFade.ConfigureResources(app);
   var main=new MainWindow(true,false){ShowInTaskbar=false,Left=-12000,Top=-12000};
   var menu=new FadingMenu();menu.Add(()=>"Test",()=>{});
   var popup=typeof(FadingMenu).GetMethod("BuildPopup",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(menu,new object[]{main});
   if(popup==null)throw new Exception("Fade menu construction failed");
   main.Closed+=(s,e)=>Console.WriteLine("Main closed");
   Exception failure=null;bool saved=false;int ticks=0,phase=0;SquareWidget widget=null;
   var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};
   timer.Tick+=(s,e)=>{
    try{
     if(++ticks>150)throw new Exception("Dialog timed out, phase="+phase+", saved="+saved+", windows="+String.Join(",",app.Windows.Cast<Window>().Select(w=>w.Title)));
     if(saved){
      if(phase==0&&app.Windows.Cast<Window>().Count()==1){
       if(Data.Load().Watch[0]!="USDT-IRT")throw new Exception("Order was not saved");
       widget=new SquareWidget(main,new WidgetPrefs{Id="USD-IRT"}){Left=-12000,Top=-12000,ShowInTaskbar=false};
       widget.Show();main.Hide();Click(widget);phase=1;return;
      }
      if(phase==1){
       if(!main.IsVisible)throw new Exception("Single widget click failed");
       widget.Close();widget=new SquareWidget(main,new WidgetPrefs{Id="USD-IRT",AssetIds=new System.Collections.Generic.List<string>{"USD-IRT","EUR"}}){Left=-12000,Top=-12000,ShowInTaskbar=false};
       widget.Show();main.Hide();Click(widget);phase=2;return;
      }
      if(phase==2){
       if(!main.IsVisible)throw new Exception("Combined widget click failed");
       widget.Close();timer.Stop();app.Shutdown();return;
      }
      return;
     }
     var dialog=app.Windows.Cast<Window>().FirstOrDefault(w=>w!=main);
     if(dialog==null){
      return;
     }
     if(saved)return;
     var controls=Descendants(dialog).ToList();
     var list=controls.OfType<ListBox>().FirstOrDefault();if(list==null||list.Items.Count<2)return;
     var buttons=controls.OfType<Button>().ToList();
     var down=buttons.First(b=>Convert.ToString(b.Content).Contains("پایین"));
     var save=buttons.First(b=>Convert.ToString(b.Content).Contains("ذخیره"));
     list.SelectedIndex=0;down.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
     saved=true;save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }catch(Exception ex){failure=ex;timer.Stop();app.Shutdown();}
   };
   EventHandler start=null;
   start=(s,e)=>{main.ContentRendered-=start;main.Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(()=>{
    typeof(MainWindow).GetMethod("ReorderWatch",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(main,null);
   }));};
   main.ContentRendered+=start;
   timer.Start();app.Run(main);
   if(failure!=null)throw failure;
   if(!saved)throw new Exception("Order dialog did not save");
   if(phase!=2)throw new Exception("Widget click tests did not complete");
   Console.WriteLine("Verified localized digits, saved order and single-click opening for both widgets.");return 0;
  }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
 }
}
