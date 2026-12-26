using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using ChandDesk;

class TestWindow : MainWindow {
 public Dictionary<string,TaskCompletionSource<List<PointValue>>> Requests=new Dictionary<string,TaskCompletionSource<List<PointValue>>>();
 public TestWindow():base(true){}
 protected override Task<List<PointValue>> FetchHistoryPoints(Asset request,string period){
  var source=new TaskCompletionSource<List<PointValue>>();Requests[period]=source;return source.Task;
 }
}
class SmokeHistory {
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
 static FieldInfo Field(string name){return typeof(MainWindow).GetField(name,BindingFlags.NonPublic|BindingFlags.Instance);}
 static void Set(MainWindow win,string name,object value){Field(name).SetValue(win,value);}
 static object Get(MainWindow win,string name){return Field(name).GetValue(win);}
 static void Load(MainWindow win,string period){
  Set(win,"period",period);
  typeof(MainWindow).GetMethod("LoadSelected",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(win,null);
 }
 static IEnumerable<DependencyObject> Descendants(DependencyObject root){
  for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++){
   var child=VisualTreeHelper.GetChild(root,i);yield return child;
   foreach(var sub in Descendants(child))yield return sub;
  }
 }
 static List<PointValue> Points(double value){
  return new List<PointValue>{new PointValue(DateTime.Now.AddDays(-1),value),new PointValue(DateTime.Now,value+1)};
 }
 [STAThread] static int Main(string[] args){
  try{
   Data.Folder=args[0];
   var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
   var win=new TestWindow{ShowInTaskbar=false,Left=-12000,Top=-12000};
   Exception failure=null;int phase=0,ticks=0;
   var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};
   timer.Tick+=(s,e)=>{
    try{
     if(++ticks>60)throw new Exception("Test timed out at "+phase);
     var a=(Asset)Get(win,"selected");
     if(phase==0){
      Check(win.Requests.ContainsKey("3M"),"first request started");
      Check(Descendants(win).OfType<ChartLoadingIndicator>().Any(),"loading indicator visible");
      Load(win,"1Y");phase++;return;
     }
     if(phase==1){
      Check(win.Requests.ContainsKey("1Y"),"second request started");
      win.Requests["1Y"].SetResult(Points(200));phase++;return;
     }
     if(phase==2){
      Check(a.HistoryPeriod=="1Y"&&a.History[0].Value==200,"new response applied");
      Check(Get(win,"loadingAsset")==null,"loading ended");
      win.Requests["3M"].SetResult(Points(100));phase++;return;
     }
     if(phase==3){
      Check(a.HistoryPeriod=="1Y"&&a.History[0].Value==200,"late response ignored");
      Load(win,"1W");phase++;return;
     }
     if(phase==4){
      Check(win.Requests.ContainsKey("1W"),"failure request started");
      win.Requests["1W"].SetException(new Exception("offline"));phase++;return;
     }
     Check(Get(win,"loadingAsset")==null,"loading ended after failure");
     timer.Stop();app.Shutdown();
    }catch(Exception ex){failure=ex;timer.Stop();app.Shutdown();}
   };
   EventHandler start=null;start=(s,e)=>{
    win.ContentRendered-=start;
    var actions=Descendants(win).OfType<WrapPanel>().First();
    var labels=actions.Children.OfType<Button>().Select(b=>Convert.ToString(b.Content)).ToArray();
    Check(labels.Length==5&&labels[0]=="خروج"&&labels[1].Contains("تنظیمات")&&labels[2].Contains("ویجت ترکیبی")&&labels[3].Contains("ساخت ویجت")&&labels[4].Contains("به‌روزرسانی"),"header order");
    Set(win,"preview",false);Load(win,"3M");timer.Start();
   };
   win.ContentRendered+=start;app.Run(win);
   if(failure!=null)throw failure;
   Check(phase==5,"test did not finish");
   Console.WriteLine("Verified header order, loading indicator, rapid period changes and offline completion.");return 0;
  }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
 }
}
