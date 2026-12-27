using System;
using System.Collections.Generic;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Threading;
using ChandDesk;

class SmokeDashboard {
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
 static object Field(object obj,string name){return obj.GetType().GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(obj);}
 static void Call(object obj,string name,params object[] args){obj.GetType().GetMethod(name,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(obj,args);}
 [STAThread] static int Main(string[] args){
  try{
   Data.Folder=args[0];
   Check(WidgetResize.Hit(new Point(2,80),200,200)==WidgetEdge.Left,"left hit");
   Check(WidgetResize.Hit(new Point(100,196),200,200)==WidgetEdge.Bottom,"bottom hit");
   Check(WidgetResize.Hit(new Point(10,10),200,200)==(WidgetEdge.Left|WidgetEdge.Top),"corner hit");
   Check(WidgetResize.Hit(new Point(80,80),200,200)==WidgetEdge.None,"center hit");
   Check(WidgetResize.Size(200,WidgetEdge.Left,new Vector(-30,0))==230,"left resize");
   Check(WidgetResize.Size(200,WidgetEdge.Bottom,new Vector(0,40))==240,"bottom resize");
   Check(WidgetResize.Size(200,WidgetEdge.Right|WidgetEdge.Top,new Vector(5,-35))==235,"corner resize");
   Check(WidgetResize.Size(200,WidgetEdge.Right,new Vector(-500,0))==90,"minimum size");
   Check(WidgetResize.Size(200,WidgetEdge.Right,new Vector(900,0))==500,"maximum size");
   var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
   var panel=new WrapPanel();
   var first=new Border{Width=100,Height=100,Tag="USD",Opacity=.38};
   var second=new Border{Width=100,Height=100,Tag="EUR"};
   var third=new Border{Width=100,Height=100,Tag="BTC"};
   panel.Children.Add(first);panel.Children.Add(second);panel.Children.Add(third);
   panel.Measure(new Size(300,100));panel.Arrange(new Rect(0,0,300,100));panel.UpdateLayout();
   typeof(MainWindow).GetMethod("PreviewCardPosition",BindingFlags.NonPublic|BindingFlags.Static)
    .Invoke(null,new object[]{panel,first,new Point(250,50)});
   Check(panel.Children[2]==first&&panel.Children[0]==second&&first.Opacity<1,"card drop preview");
   var main=new MainWindow(true){ShowInTaskbar=false,Left=-12000,Top=-12000};
   var assets=(List<Asset>)Field(main,"assets");var old=(Asset)Field(main,"selected");
   var next=assets.Find(a=>a!=old);Exception failure=null;
   var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(400)};
   timer.Tick+=(s,e)=>{
    timer.Stop();
    try{
     Check((Asset)Field(main,"selected")==next,"asset switch");
     var hero=(Border)Field(main,"heroPanel");
     Check(hero.Opacity>.95,"fade completed");
     Call(main,"MoveWatchTo","EUR","USD-IRT");
    }catch(Exception ex){failure=ex;}
    app.Shutdown();
   };
   EventHandler ready=null;
   ready=(s,e)=>{main.ContentRendered-=ready;Call(main,"SelectAsset",next);timer.Start();};
   main.ContentRendered+=ready;
   app.Run(main);if(failure!=null)throw failure;
   Console.WriteLine("Verified resize edges, card drop preview and asset fade switching.");return 0;
  }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
 }
}
