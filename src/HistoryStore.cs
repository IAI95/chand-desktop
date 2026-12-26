using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;

namespace ChandDesk {
// Stores only prices actually observed by this installation, in Toman.
public static class HistoryStore {
 static readonly Dictionary<string,List<PointValue>> cache=new Dictionary<string,List<PointValue>>();
 static string FileFor(string id){
 return Path.Combine(Data.Folder,"history",new string(id.Where(c=>Char.IsLetterOrDigit(c)||c=='-').ToArray())+".csv");
 }
 static List<PointValue> Load(string id){
 List<PointValue> list;if(cache.TryGetValue(id,out list))return list;
 list=new List<PointValue>();string file=FileFor(id);
 try{
 if(File.Exists(file))foreach(var line in File.ReadLines(file)){
 var parts=line.Split(',');long ticks;double price;
 if(parts.Length==2&&Int64.TryParse(parts[0],out ticks)&&ticks>=DateTime.MinValue.Ticks&&ticks<=DateTime.MaxValue.Ticks&&
 Double.TryParse(parts[1],NumberStyles.Float,CultureInfo.InvariantCulture,out price)&&price>0&&!Double.IsInfinity(price))
 list.Add(new PointValue(new DateTime(ticks,DateTimeKind.Utc).ToLocalTime(),price));
 }
 }catch{}
 var cutoff=DateTime.Now.AddDays(-365);list=list.Where(p=>p.Time>=cutoff).OrderBy(p=>p.Time).ToList();
 cache[id]=list;return list;
 }
 public static void Record(IEnumerable<Asset> assets){
 var now=DateTime.UtcNow;
 foreach(var a in assets.GroupBy(x=>x.Id).Select(g=>g.First())){
 if(!a.Price.HasValue||a.Price.Value<=0)continue;
 var list=Load(a.Id);if(list.Count>0&&(now-list[list.Count-1].Time.ToUniversalTime()).TotalSeconds<25)continue;
 var point=new PointValue(now.ToLocalTime(),a.Price.Value);list.Add(point);
 try{
 string file=FileFor(a.Id);Directory.CreateDirectory(Path.GetDirectoryName(file));
 string line=now.Ticks.ToString(CultureInfo.InvariantCulture)+","+a.Price.Value.ToString("R",CultureInfo.InvariantCulture);
 File.AppendAllText(file,line+Environment.NewLine);
 if(new FileInfo(file).Length>2*1024*1024){
 var cutoff=DateTime.Now.AddDays(-365);var fine=DateTime.Now.AddDays(-2);
 list=list.Where(p=>p.Time>=cutoff).GroupBy(p=>p.Time>=fine?p.Time.Ticks/TimeSpan.TicksPerMinute:
 p.Time.Ticks/TimeSpan.TicksPerHour).Select(g=>g.Last()).OrderBy(p=>p.Time).ToList();
 cache[a.Id]=list;
 File.WriteAllLines(file,list.Select(p=>p.Time.ToUniversalTime().Ticks.ToString(CultureInfo.InvariantCulture)+","+
 p.Value.ToString("R",CultureInfo.InvariantCulture)).ToArray());
 }
 }catch{}
 }
 }
 public static List<PointValue> Read(string id,string period){
 int days=period=="1D"?1:period=="1W"?7:period=="1M"?30:period=="3M"?90:period=="1Y"?365:10000;
 var start=DateTime.Now.AddDays(-days);
 return Load(id).Where(p=>p.Time>=start).Select(p=>new PointValue(p.Time,p.Value)).ToList();
 }
}
}
