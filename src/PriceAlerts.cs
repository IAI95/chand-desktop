using System;
using System.Collections.Generic;
using System.Linq;

namespace ChandDesk {
public sealed class PriceAlert {
 public string Id,Name;public double Previous,Current,Percent;public DateTime TimeUtc;
 public string Summary(){
  return Appearance.L(Name)+"  "+Appearance.Number((Percent>=0?"+":"")+Percent.ToString("0.##",System.Globalization.CultureInfo.InvariantCulture)+"%");
 }
}
// Compare quotes observed by this process over a rolling time window.
public sealed class PriceAlertMonitor {
 sealed class State {
  public string Source;public DateTime LastAlert=DateTime.MinValue;
  public List<PointValue> Samples=new List<PointValue>();
 }
 readonly Dictionary<string,State> states=new Dictionary<string,State>();
 public void Reset(){states.Clear();}
 public List<PriceAlert> Observe(IEnumerable<Asset> assets,DateTime nowUtc,Prefs prefs){
  var alerts=new List<PriceAlert>();
  if(!prefs.AlertsEnabled){Reset();return alerts;}
  double threshold=prefs.AlertPercent;
  if(Double.IsNaN(threshold)||Double.IsInfinity(threshold)||threshold<=0)return alerts;
  int minutes=Math.Max(1,Math.Min(60,prefs.AlertMinutes));
  var window=TimeSpan.FromMinutes(minutes);var cutoff=nowUtc-window;
  var list=assets.GroupBy(a=>a.Id).Select(g=>g.First()).ToList();
  var ids=new HashSet<string>(list.Select(a=>a.Id));
  foreach(var id in states.Keys.Where(id=>!ids.Contains(id)).ToList())states.Remove(id);
  foreach(var a in list){
   if(!a.Price.HasValue||a.Price.Value<=0||Double.IsNaN(a.Price.Value)||Double.IsInfinity(a.Price.Value)){
    states.Remove(a.Id);continue;
   }
   State state;
   if(!states.TryGetValue(a.Id,out state)||state.Source!=a.Source){
    state=new State{Source=a.Source};states[a.Id]=state;
   }
   state.Samples.RemoveAll(p=>p.Time<cutoff||p.Time>nowUtc);
   if(state.Samples.Count>0){
    double previous=state.Samples[0].Value;
    double change=(a.Price.Value/previous-1)*100;
    if(Math.Abs(change)>=threshold&&(nowUtc-state.LastAlert)>=window){
     alerts.Add(new PriceAlert{Id=a.Id,Name=a.Name,Previous=previous,Current=a.Price.Value,Percent=change,TimeUtc=nowUtc});
     state.LastAlert=nowUtc;state.Samples.Clear();
    }
   }
   state.Samples.Add(new PointValue(nowUtc,a.Price.Value));
  }
  return alerts;
 }
}
}
