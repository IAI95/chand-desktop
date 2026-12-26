using System;
using System.Collections.Generic;
using ChandDesk;

class SmokeAlerts {
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
 static int Main(){
  try{
   var prefs=new Prefs{AlertPercent=2,AlertMinutes=5,AlertsEnabled=true};
   var monitor=new PriceAlertMonitor();
   var a=new Asset("USD","دلار","USD","تومان","fx","#FFFFFF","$"){Price=100,Source="A"};
   var b=new Asset("EUR","یورو","EUR","تومان","fx","#FFFFFF","€"){Price=200,Source="A"};
   var assets=new List<Asset>{a,b};var t=DateTime.UtcNow;
   Check(monitor.Observe(assets,t,prefs).Count==0,"first quote");
   a.Price=103;b.Price=195;
   var alerts=monitor.Observe(assets,t.AddMinutes(1),prefs);
   Check(alerts.Count==2&&alerts[0].Percent>2&&alerts[1].Percent< -2,"up and down alerts");
   Check(monitor.Observe(assets,t.AddMinutes(2),prefs).Count==0,"no repeat");
   a.Price=110;a.Source="B";
   Check(monitor.Observe(assets,t.AddMinutes(3),prefs).Count==0,"source change resets baseline");
   a.Price=120;
   Check(monitor.Observe(assets,t.AddMinutes(10),prefs).Count==0,"expired baseline");
   prefs.AlertsEnabled=false;a.Price=150;
   Check(monitor.Observe(assets,t.AddMinutes(11),prefs).Count==0,"disabled");
   prefs.AlertsEnabled=true;
   Check(monitor.Observe(assets,t.AddMinutes(12),prefs).Count==0,"reenable baseline");
   a.Price=null;monitor.Observe(assets,t.AddMinutes(13),prefs);a.Price=200;
   Check(monitor.Observe(assets,t.AddMinutes(14),prefs).Count==0,"missing quote resets baseline");
   Console.WriteLine("Verified price alerts, directions, cooldown, source changes, expiry and disabled mode.");return 0;
  }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
 }
}
