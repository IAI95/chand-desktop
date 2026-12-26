using System;
using System.Linq;
using ChandDesk;

class SmokeRates {
 static int Main(string[] args){
  try{
   System.Net.ServicePointManager.SecurityProtocol=System.Net.SecurityProtocolType.Tls12;
   var assets=Data.Catalog();var prefs=new Prefs();int updates=0;
   if(args.Contains("--all"))prefs.Watch=assets.Select(a=>a.Id).ToList();
   var task=Data.Refresh(assets,prefs,()=>{updates++;Console.WriteLine("Partial quote update "+updates);});
   if(!task.Wait(TimeSpan.FromSeconds(110)))throw new Exception("Rate refresh timed out");
   var watched=assets.Where(a=>prefs.Watch.Contains(a.Id)).ToList();
   Console.WriteLine("Watchlist quotes available: "+watched.Count(a=>a.Price.HasValue)+"/"+watched.Count);
   foreach(var a in watched.Where(a=>!a.Price.HasValue))Console.WriteLine(a.Id+": unavailable");
   return watched.Any(a=>a.Price.HasValue)?0:2;
  }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
 }
}
