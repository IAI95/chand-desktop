using System;
using System.Collections.Generic;
using System.Linq;

namespace ChandDesk {
public class TrendPalette {
 public string Up {get;set;} public string Down {get;set;}
 public TrendPalette(){Up="green";Down="red";}
}
public static class TrendStyle {
 public static void UpdateFromHistory(Asset a){
  if(a.Change.HasValue||!a.Price.HasValue||a.History==null||a.History.Count<2)return;
  var now=DateTime.UtcNow;var target=now.AddHours(-24);
  var p=a.History.Where(x=>x.Value>0&&x.Time.ToUniversalTime()<=now.AddHours(-18)&&x.Time.ToUniversalTime()>=now.AddHours(-72))
    .OrderBy(x=>Math.Abs((x.Time.ToUniversalTime()-target).Ticks)).FirstOrDefault();
  if(p!=null)a.Change=(a.Price.Value/p.Value-1)*100;
 }
 public static string Color(Asset a,Prefs p,bool chart){
 var palette=p.TrendDefault??new TrendPalette();TrendPalette specific;
 if(p.Trends!=null&&p.Trends.TryGetValue(a.Id,out specific)&&specific!=null)palette=specific;
 double? direction=a.Change;
 if(chart&&a.History!=null&&a.History.Count>=2){
 var h=a.History.OrderBy(x=>x.Time).ToList();direction=h[h.Count-1].Value-h[0].Value;
 }
 if(!direction.HasValue||direction.Value==0)return Theme.Light?"#687785":"#9AABBA";
 string tone=direction.HasValue&&direction.Value<0?palette.Down:palette.Up;
 return tone=="red"?(Theme.Light?"#C33E52":"#F07884"):(Theme.Light?"#168448":"#35C978");
 }
}
}
