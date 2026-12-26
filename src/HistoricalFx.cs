using System;
using System.Collections.Generic;
using System.Linq;

namespace ChandDesk {
// Match each USD observation to the historical local market, without extrapolation.
public static class HistoricalFx {
 static long Stamp(DateTime t){return t.ToUniversalTime().Ticks;}
 static PointValue Nearest(List<PointValue> points,DateTime time,TimeSpan tolerance){
  if(points.Count==0)return null;
  long target=Stamp(time);int lo=0,hi=points.Count;
  while(lo<hi){int mid=lo+(hi-lo)/2;if(Stamp(points[mid].Time)<target)lo=mid+1;else hi=mid;}
  PointValue best=lo<points.Count?points[lo]:null;
  if(lo>0&&(best==null||Math.Abs(Stamp(points[lo-1].Time)-target)<Math.Abs(Stamp(best.Time)-target)))best=points[lo-1];
  return best!=null&&Math.Abs(Stamp(best.Time)-target)<=tolerance.Ticks?best:null;
 }
 public static List<PointValue> Convert(List<PointValue> usd,List<PointValue> local,List<PointValue> peg,TimeSpan tolerance){
  var l=local.OrderBy(p=>Stamp(p.Time)).ToList();var g=peg.OrderBy(p=>Stamp(p.Time)).ToList();
  var result=new List<PointValue>();
  foreach(var p in usd.OrderBy(x=>Stamp(x.Time))){
   var rate=Nearest(l,p.Time,tolerance);var parity=g.Count==0?null:Nearest(g,p.Time,tolerance);
   if(rate==null||(g.Count>0&&parity==null))continue;
   double value=p.Value*rate.Value/(parity==null?1:parity.Value);
   if(value>0&&!Double.IsNaN(value)&&!Double.IsInfinity(value))result.Add(new PointValue(p.Time,value));
  }
  return result;
 }
}
}
