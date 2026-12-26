using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System.Globalization;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Markup;
using Microsoft.Win32;
using System.Reflection;
using System.Threading;

namespace ChandDesk {
public class PointValue { public DateTime Time; public double Value; public PointValue(DateTime t,double v){Time=t;Value=v;} }
public class Asset {
 public string Id,Name,Code,Unit,Kind,Color,Symbol;
 public double? Price,Change; public double Conversion=1; public DateTime? Updated; public string Source="",HistoryNote="",HistoryPeriod="1M",HistoryProvider="";
 public bool HistoryObserved,HistoryAssumedPeg;
 public List<PointValue> History=new List<PointValue>();
 public Asset(string id,string name,string code,string unit,string kind,string color,string symbol){Id=id;Name=name;Code=code;Unit=unit;Kind=kind;Color=color;Symbol=symbol;}
}
public class WidgetPrefs {
 public string Id {get;set;} public double Left {get;set;} public double Top {get;set;}
 public double Opacity {get;set;} public double Size {get;set;} public bool Topmost {get;set;}
 public List<string> AssetIds {get;set;}
 public WidgetPrefs(){Left=-1;Top=-1;Opacity=.92;Size=220;Topmost=true;AssetIds=new List<string>();}
}
public static class Startup {
 const string Key=@"Software\Microsoft\Windows\CurrentVersion\Run";
 public static bool Enabled(){try{using(var k=Registry.CurrentUser.OpenSubKey(Key)){return k!=null&&k.GetValue("ChandDesktop")!=null;}}catch{return false;}}
 public static void Set(bool enabled){using(var k=Registry.CurrentUser.CreateSubKey(Key)){
 if(enabled)k.SetValue("ChandDesktop","\""+Assembly.GetEntryAssembly().Location+"\" --startup");
 else k.DeleteValue("ChandDesktop",false);
 }}
}
public class Prefs {
 public List<string> Watch {get;set;} public bool List {get;set;} public bool Light {get;set;}
 public int Refresh {get;set;} public double ManualToman {get;set;} public List<WidgetPrefs> Widgets {get;set;} public bool UsdMigrated {get;set;} public bool GoldMigrated {get;set;}
 public string ThemeMode {get;set;} public string Language {get;set;}
 public TrendPalette TrendDefault {get;set;} public Dictionary<string,TrendPalette> Trends {get;set;}
 public List<string> Taskbar {get;set;}
 public bool AlertsEnabled {get;set;} public double AlertPercent {get;set;} public int AlertMinutes {get;set;}
 public Prefs(){Watch=new List<string>{"USD-IRT","USDT-IRT","BTC-IRT","ETH-IRT","EUR","GBP","GOLD18","XAU","BTC","AED","TRY"};Refresh=60;Widgets=new List<WidgetPrefs>();Taskbar=new List<string>();ThemeMode="system";Language="fa";TrendDefault=new TrendPalette();Trends=new Dictionary<string,TrendPalette>();AlertsEnabled=true;AlertPercent=2;AlertMinutes=5;}
}
public static class Data {
 static readonly HttpClient http=new HttpClient(){Timeout=TimeSpan.FromSeconds(18)};
 static readonly JavaScriptSerializer json=new JavaScriptSerializer(){MaxJsonLength=32*1024*1024};
 public static string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ChandDesk");
 public static object Read(string s){return new JavaScriptSerializer(){MaxJsonLength=32*1024*1024}.DeserializeObject(s);}
 public static Dictionary<string,object> Dict(object x){return x as Dictionary<string,object> ?? new Dictionary<string,object>();}
 public static object Get(object x,string key){object v;return Dict(x).TryGetValue(key,out v)?v:null;}
 public static double Num(object x){double d;return x!=null && double.TryParse(Convert.ToString(x,CultureInfo.InvariantCulture),NumberStyles.Float,CultureInfo.InvariantCulture,out d)?d:Double.NaN;}
 public static object[] Arr(object x){return x as object[] ?? new object[0];}
 public static async Task<object> Fetch(string url){return Read(await http.GetStringAsync(url));}
 public static Prefs Load(){try{return json.Deserialize<Prefs>(File.ReadAllText(Path.Combine(Folder,"settings.json"))) ?? new Prefs();}catch{return new Prefs();}}
 public static void Save(Prefs p){Directory.CreateDirectory(Folder);File.WriteAllText(Path.Combine(Folder,"settings.json"),json.Serialize(p));}
 public static List<Asset> Catalog(){var catalog=new List<Asset>{
 new Asset("USDT-IRT","تتر","USDT","تومان","local","#26A17B","₮"),
 new Asset("BTC-IRT","بیت‌کوین","BTC","تومان","local","#F7931A","₿"),
 new Asset("ETH-IRT","اتریوم","ETH","تومان","local","#6979D5","Ξ"),
 new Asset("GOLD18","طلای ۱۸ عیار (گرم)","GRAM","تومان","iran","#D7A928","g"),
 new Asset("EUR","یورو","EUR","USD","fx","#5268D8","€"),
 new Asset("GBP","پوند انگلیس","GBP","USD","fx","#7658B7","£"),
 new Asset("AED","درهم امارات","AED","USD","fx","#268A91","د"),
 new Asset("TRY","لیر ترکیه","TRY","USD","fx","#D94B52","₺"),
 new Asset("JPY","ین ژاپن","JPY","USD","fx","#C84B69","¥"),
 new Asset("CAD","دلار کانادا","CAD","USD","fx","#D34F4F","C$"),
 new Asset("CHF","فرانک سوئیس","CHF","USD","fx","#A64D63","Fr"),
 new Asset("CNY","یوان چین","CNY","USD","fx","#CF6650","¥"),
 new Asset("AUD","دلار استرالیا","AUD","USD","fx","#5376B8","A$"),
 new Asset("INR","روپیه هند","INR","USD","fx","#E28A35","₹"),
 new Asset("SAR","ریال عربستان","SAR","USD","fx","#438B64","ر"),
 new Asset("XAU","اونس طلا","XAU","USD","gold","#C69A38","Au"),
 new Asset("BTC","بیت‌کوین","BTC","USD","crypto","#F7931A","₿"),
 new Asset("ETH","اتریوم","ETH","USD","crypto","#6979D5","Ξ"),
 new Asset("SOL","سولانا","SOL","USD","crypto","#815ACB","◎"),
 new Asset("USDT","تتر","USDT","USD","crypto","#26A17B","₮"),
 new Asset("XRP","ریپل","XRP","USD","crypto","#718096","X"),
 new Asset("USD-IRT","دلار آمریکا","USD","تومان","usdlocal","#397B64","$")
 };
 var extra=new string[][]{
 new[]{"KRW","وون کره"},new[]{"HKD","دلار هنگ‌کنگ"},new[]{"NZD","دلار نیوزیلند"},
 new[]{"SGD","دلار سنگاپور"},new[]{"SEK","کرون سوئد"},new[]{"NOK","کرون نروژ"},
 new[]{"DKK","کرون دانمارک"},new[]{"PLN","زلوتی لهستان"},new[]{"CZK","کرون چک"},
 new[]{"HUF","فورینت مجارستان"},new[]{"RON","لئوی رومانی"},new[]{"BRL","رئال برزیل"},
 new[]{"MXN","پزوی مکزیک"},new[]{"ZAR","رند آفریقای جنوبی"},new[]{"THB","بات تایلند"},
 new[]{"IDR","روپیه اندونزی"},new[]{"MYR","رینگیت مالزی"},new[]{"PHP","پزوی فیلیپین"},
 new[]{"VND","دونگ ویتنام"},new[]{"PKR","روپیه پاکستان"},new[]{"BDT","تاکای بنگلادش"},
 new[]{"EGP","پوند مصر"},new[]{"QAR","ریال قطر"},new[]{"KWD","دینار کویت"},
 new[]{"OMR","ریال عمان"},new[]{"BHD","دینار بحرین"},new[]{"IQD","دینار عراق"},
 new[]{"AFN","افغانی"},new[]{"AMD","درام ارمنستان"},new[]{"GEL","لاری گرجستان"},
 new[]{"AZN","منات آذربایجان"},new[]{"RUB","روبل روسیه"},new[]{"UAH","گریونای اوکراین"},
 new[]{"KZT","تنگه قزاقستان"},new[]{"TWD","دلار تایوان"}
 };
 foreach(var e in extra)catalog.Add(new Asset(e[0],e[1],e[0],"تومان","fx","#5268D8",e[0]));
 foreach(var a in catalog)a.Symbol=CurrencyGlyph.For(a.Code,a.Symbol);
 return catalog;
 }
 static void Set(Asset a,double price,double? change,string source,DateTime time){
 if(Double.IsNaN(price)||Double.IsInfinity(price)||price<=0)return;
 a.Price=price;a.Change=change;a.Source=source;a.Updated=time;
 }
 static void CopyQuote(Asset target,Asset source){
 target.Price=source.Price;target.Change=source.Change;target.Source=source.Source;
 target.Updated=source.Updated;target.Conversion=source.Conversion;target.Unit="تومان";
 TrendStyle.UpdateFromHistory(target);
 }
 public static async Task Refresh(List<Asset> assets,Prefs prefs,Action progress=null){
 // Fetch and convert a separate snapshot before publishing any prices to the UI.
 var target=assets;
 assets=Catalog();foreach(var a in assets)a.Unit="تومان";
 var iran=Catalog();var iranTask=IranianMarket(iran);
 var localTask=Local(assets);
 var tasks=new List<Task>{Fx(assets),localTask,Crypto(assets),Gold(assets)};
 var targetById=target.ToDictionary(a=>a.Id);
 // Publish direct quotes as soon as their source responds.
 await iranTask;
 var direct=iran.Where(a=>a.Price.HasValue&&a.Source=="NerkhAra (nerkhara.com) · IRT").ToList();
 foreach(var a in direct)CopyQuote(targetById[a.Id],a);
 if(direct.Count>0&&progress!=null)progress();
 await localTask;
 var localQuotes=assets.Where(a=>a.Kind=="local"&&a.Price.HasValue).ToList();
 if(prefs.ManualToman>0){var manual=assets.First(a=>a.Id=="USDT-IRT");Set(manual,prefs.ManualToman,null,"نرخ دستی",DateTime.Now);localQuotes=assets.Where(a=>a.Kind=="local"&&a.Price.HasValue).ToList();}
 foreach(var a in localQuotes)if(!direct.Any(d=>d.Id==a.Id))CopyQuote(targetById[a.Id],a);
 if(localQuotes.Count>0&&progress!=null)progress();
 await Task.WhenAll(tasks);
 var freshById=assets.ToDictionary(a=>a.Id);
 foreach(var a in direct)CopyQuote(freshById[a.Id],a);
 if(prefs.ManualToman>0){var a=assets.First(x=>x.Id=="USDT-IRT");Set(a,prefs.ManualToman,null,"نرخ دستی",DateTime.Now);}
 var local=assets.First(x=>x.Id=="USDT-IRT");var tether=assets.First(x=>x.Id=="USDT");
 var usd=assets.First(x=>x.Id=="USD-IRT");
 // A direct USD/Toman quote can supply the conversion reference if local USDT is unavailable.
 if(!local.Price.HasValue&&usd.Price.HasValue){
  double peg=tether.Price.HasValue?tether.Price.Value:1;
  Set(local,usd.Price.Value*peg,usd.Change,"برآورد از دلار · تبدیل با تتر",usd.Updated??DateTime.Now);
 }
 foreach(var raw in iran.Where(a=>a.Price.HasValue&&(a.Unit=="USD"||a.Unit=="USDT")&&a.Source.StartsWith("NerkhAra",StringComparison.Ordinal))){
  var a=freshById[raw.Id];if(a.Price.HasValue)continue;
  double peg=tether.Price.HasValue?tether.Price.Value:1;
  if(a.Kind=="local"&&local.Price.HasValue){
   double rate=raw.Unit=="USDT"?local.Price.Value:local.Price.Value/peg;
   Set(a,raw.Price.Value*rate,null,"NerkhAra (nerkhara.com) · "+raw.Unit+" · تبدیل به تومان",raw.Updated??DateTime.Now);
  }else if(a.Kind=="gold"||a.Kind=="crypto"){
   Set(a,raw.Price.Value*(raw.Unit=="USDT"?peg:1),null,"NerkhAra (nerkhara.com) · USD",raw.Updated??DateTime.Now);
  }
 }
 if(local.Price.HasValue){double peg=tether.Price.HasValue?tether.Price.Value:1;
 usd.Conversion=1/peg;
 if(usd.Source!="NerkhAra (nerkhara.com) · IRT")Set(usd,local.Price.Value/peg,local.Change,"برآورد از تتر",local.Updated??DateTime.Now);}
 // Every global price is converted using the same local USDT reference.
 if(local.Price.HasValue){double peg=tether.Price.HasValue?tether.Price.Value:1;
 foreach(var a in assets.Where(x=>(x.Kind=="fx"||x.Kind=="crypto"||x.Kind=="gold")&&x.Source!="NerkhAra (nerkhara.com) · IRT")){
 a.Conversion=local.Price.Value/peg;
 if(a.Price.HasValue){a.Price=a.Price.Value*a.Conversion;a.Unit="تومان";a.Source+=" · تبدیل با تتر";
 if(a.Change.HasValue&&local.Change.HasValue&&tether.Change.HasValue&&tether.Change.Value> -100)
 a.Change=((1+a.Change.Value/100)*(1+local.Change.Value/100)/(1+tether.Change.Value/100)-1)*100;
 else a.Change=null;}
 }}
 else{foreach(var a in assets.Where(x=>(x.Kind=="fx"||x.Kind=="crypto"||x.Kind=="gold")&&x.Source!="NerkhAra (nerkhara.com) · IRT")){a.Price=null;a.Change=null;a.Source="نرخ مبنای تومان در دسترس نیست";a.Conversion=0;}}
 foreach(string code in new[]{"BTC","ETH","USDT"}){
  var global=assets.First(a=>a.Id==code);var quoted=assets.First(a=>a.Id==code+"-IRT");
  if(!global.Price.HasValue&&quoted.Price.HasValue){CopyQuote(global,quoted);global.Source+=" · برآورد از بازار محلی";}
 }
 var fresh=assets.ToDictionary(a=>a.Id);
 foreach(var a in target){
 var next=fresh[a.Id];CopyQuote(a,next);
 if(!a.Price.HasValue||(prefs.ManualToman>0&&(a.Id=="USDT-IRT"||a.Id=="USD-IRT"))){a.History.Clear();continue;}
 // Historical Toman values are fixed at their observation time.
 }
 }
 static async Task Fx(List<Asset> list){var got=new HashSet<string>();try{
 var j=await FetchQuick("https://api.frankfurter.dev/v1/latest?base=USD");
 var rates=Get(j,"rates"); var date=Get(j,"date");
 DateTime t=DateTime.Now;DateTime parsed;if(DateTime.TryParse(Convert.ToString(date),out parsed))t=parsed;
 foreach(var a in list.Where(x=>x.Kind=="fx")){double v=Num(Get(rates,a.Code));if(v>0){Set(a,1/v,null,"Frankfurter · "+date,t);got.Add(a.Id);}}
 }catch{}
 try{
 var missing=list.Where(a=>a.Kind=="fx"&&!got.Contains(a.Id)).ToList();if(missing.Count==0)return;
 var j=await FetchQuick("https://open.er-api.com/v6/latest/USD");var rates=Get(j,"rates");
 foreach(var a in missing){double v=Num(Get(rates,a.Code));if(v>0){Set(a,1/v,null,"ExchangeRate-API · reference",DateTime.Now);got.Add(a.Code);}}
 }catch{}
 try{
 var missing=list.Where(x=>x.Kind=="fx"&&!got.Contains(x.Code)).ToList();if(missing.Count==0)return;
 var j=await FetchQuick("https://cdn.jsdelivr.net/npm/@fawazahmed0/currency-api@latest/v1/currencies/usd.json");var rates=Get(j,"usd");
 foreach(var a in missing){double v=Num(Get(rates,a.Code.ToLowerInvariant()));if(v>0)Set(a,1/v,null,"Currency API · reference",DateTime.Now);}
 }catch{}}
 static string IranId(Asset a){
  if(a.Id=="GOLD18")return "gold-18k";
  if(a.Id=="XAU")return "xau";
  if(a.Kind=="local")return a.Code.ToLowerInvariant();
  if(a.Kind=="crypto")return a.Code.ToLowerInvariant();
  return a.Kind=="usdlocal"?"usd":a.Kind=="fx"?a.Code.ToLowerInvariant():null;
 }
 static DateTime ParseUtc(string value){
  DateTime dt;if(DateTime.TryParse(value,CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal|DateTimeStyles.AdjustToUniversal,out dt))return dt;
  return DateTime.MinValue;
 }
 static async Task IranianMarket(List<Asset> list){
  try{
   var j=await FetchQuick("https://nerkhara.com/api/v1/latest.json");
   foreach(var row in Arr(Get(j,"items"))){
    string id=Convert.ToString(Get(row,"id"));var a=list.FirstOrDefault(x=>IranId(x)==id);if(a==null)continue;
    string unit=Convert.ToString(Get(row,"unit"));double value=Num(Get(row,"price"));
    if(value<=0||Double.IsNaN(value)||Convert.ToString(Get(row,"stale"))=="True")continue;
    bool toman=unit=="IRT"||unit=="toman";
    if(!toman&&!((unit=="USD"||unit=="USDT")&&(a.Kind=="local"||a.Kind=="gold"||a.Kind=="crypto")))continue;
    double change=Num(Get(row,"change_pct"));DateTime t=ParseUtc(Convert.ToString(Get(row,"updated_utc")));
    Set(a,value,Double.IsNaN(change)?(double?)null:change,"NerkhAra (nerkhara.com) · "+(toman?"IRT":unit),t==DateTime.MinValue?DateTime.Now:t.ToLocalTime());
    if(!toman)a.Unit=unit;
   }
  }catch{}
 }
 public static List<PointValue> ParseIranHistory(object data,DateTime start,DateTime end){
  var result=new List<PointValue>();
  foreach(var row in Arr(Get(data,"points"))){
   var pair=Arr(row);if(pair.Length<2)continue;
   DateTime d;double value=Num(pair[1]);
   if(value>0&&DateTime.TryParseExact(Convert.ToString(pair[0]),"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal|DateTimeStyles.AdjustToUniversal,out d)){
    var time=d.ToLocalTime();if(time>=start.ToLocalTime().Date&&time<=end.ToLocalTime().AddDays(1))result.Add(new PointValue(time,value));
   }
  }
  return result.OrderBy(p=>p.Time).ToList();
 }
 static async Task<List<PointValue>> IranianHistory(string id,DateTime start,DateTime end){
  try{
   var data=await FetchQuick("https://nerkhara.com/api/v1/history/"+Uri.EscapeDataString(id)+".json");
   return ParseIranHistory(data,start,end);
  }catch{return new List<PointValue>();}
 }
 public static List<PointValue> ParsePriceDbHistory(object data,DateTime start,DateTime end){
  var rows=Arr(data);if(rows.Length==0)rows=Arr(Get(data,"result"));
  if(rows.Length==1&&Get(rows[0],"result")!=null)rows=Arr(Get(rows[0],"result"));
  var points=new List<PointValue>();
  foreach(var row in rows){
   double value=Num(Get(row,"price"))/10;DateTime time=ParseUtc(Convert.ToString(Get(row,"time")));
   if(value>0&&time!=DateTime.MinValue&&time.Date>=start.ToUniversalTime().Date&&time.Date<=end.ToUniversalTime().Date)
    points.Add(new PointValue(time.ToLocalTime(),value));
  }
  return points.OrderBy(p=>p.Time).ToList();
 }
 static async Task<List<PointValue>> PriceDbHistory(string id,DateTime start,DateTime end){
  try{
   string from=start.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture),to=end.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);
   var j=await FetchQuick("https://api.priceto.day/v1/history/irr/"+id+"?from="+from+"&to="+to);
   return ParsePriceDbHistory(j,start,end);
  }catch{return new List<PointValue>();}
 }
 static async Task Local(List<Asset> list){try{
 var j=await Fetch("https://apiv2.nobitex.ir/market/stats?srcCurrency=usdt,btc,eth&dstCurrency=rls");
 var stats=Get(j,"stats");
 foreach(var a in list.Where(x=>x.Kind=="local")){
 string c=a.Code.ToLowerInvariant();var s=Get(stats,c+"-rls")??Get(stats,c+"-irt");
 double v=Num(Get(s,"latest")); if(v<=0||Double.IsNaN(v))v=Num(Get(s,"lastTradePrice"));
 double change=Num(Get(s,"dayChange"));Set(a,v/10,Double.IsNaN(change)?(double?)null:change,"Nobitex · IRT",DateTime.Now);
 }
 }catch{}}
 static async Task Crypto(List<Asset> list){var got=new HashSet<string>();try{
 var ids=new Dictionary<string,string>{{"BTC","bitcoin"},{"ETH","ethereum"},{"SOL","solana"},{"USDT","tether"},{"XRP","ripple"}};
 var j=await Fetch("https://api.coingecko.com/api/v3/simple/price?ids=bitcoin,ethereum,solana,tether,ripple&vs_currencies=usd&include_24hr_change=true");
 foreach(var a in list.Where(x=>x.Kind=="crypto")){var q=Get(j,ids[a.Code]);double p=Num(Get(q,"usd")),c=Num(Get(q,"usd_24h_change"));Set(a,p,Double.IsNaN(c)?(double?)null:c,"CoinGecko",DateTime.Now);if(p>0)got.Add(a.Id);}
 }catch{}
 var missing=list.Where(a=>a.Kind=="crypto"&&!got.Contains(a.Id)).ToList();
 await Task.WhenAll(missing.Select(async a=>{try{
 var j=await Fetch("https://api.coinbase.com/v2/prices/"+a.Code+"-USD/spot");
 double p=Num(Get(Get(j,"data"),"amount"));Set(a,p,null,"Coinbase spot",DateTime.Now);
 }catch{}}));
 }
 static async Task Gold(List<Asset> list){bool got=false;try{
 var j=await Fetch("https://api.gold-api.com/price/XAU");double p=Num(Get(j,"price"));
 Set(list.First(x=>x.Id=="XAU"),p,null,"Gold API · XAU",DateTime.Now);got=p>0;
 }catch{}
 var a=list.First(x=>x.Id=="XAU");if(got)return;
 try{
 var j=await Fetch("https://query1.finance.yahoo.com/v8/finance/chart/XAUUSD%3DX?range=1d&interval=5m");
 var r=Arr(Get(Get(j,"chart"),"result")).FirstOrDefault();var meta=Get(r,"meta");
 Set(a,Num(Get(meta,"regularMarketPrice")),null,"Yahoo Finance · XAU",DateTime.Now);
 }catch{}}
 static async Task<object> FetchQuick(string url){
 using(var timeout=new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(8))){
 using(var response=await http.GetAsync(url,timeout.Token)){response.EnsureSuccessStatusCode();return Read(await response.Content.ReadAsStringAsync());}
 }}
 public static List<PointValue> ParseLocalCandles(object json,DateTime start,DateTime end){
 var result=new List<PointValue>();var ts=Arr(Get(json,"t"));var cs=Arr(Get(json,"c"));
 long from=(long)(start.ToUniversalTime()-new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc)).TotalSeconds;
 long to=(long)(end.ToUniversalTime()-new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc)).TotalSeconds;
 for(int i=0;i<Math.Min(ts.Length,cs.Length);i++){double v=Num(cs[i])/10,t=Num(ts[i]);
 if(v>0&&!Double.IsNaN(t)&&t>=from&&t<=to)result.Add(new PointValue(new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc).AddSeconds(t).ToLocalTime(),v));}
 return result;
 }
 static async Task<List<PointValue>> LocalHistory(string symbol,DateTime start,DateTime end,int days){
 var points=new List<PointValue>();long from=(long)(start-new DateTime(1970,1,1)).TotalSeconds,to=(long)(end-new DateTime(1970,1,1)).TotalSeconds;
 string resolution=days<=1?"60":days<=7?"60":days<=30?"240":days<=90?"720":days<=365?"D":"3D";
 foreach(var candidate in new[]{"apiv2.nobitex.ir","api.nobitex.ir"}){
 try{
 for(int page=1;page<=10;page++){
 var j=await FetchQuick("https://"+candidate+"/market/udf/history?symbol="+symbol+"&resolution="+resolution+"&from="+from+"&to="+to+"&page="+page);
 var ts=Arr(Get(j,"t"));var cs=Arr(Get(j,"c"));if(ts.Length==0||cs.Length==0)break;
 int before=points.Count;
 points.AddRange(ParseLocalCandles(j,start,end));
 if(ts.Length<500||points.Count==before)break;
 }
 }catch{}
 if(points.Count>=2)break;
 }
 // Some markets have trades but no candle history for the requested interval.
 if(points.Count<2){
 try{
 var j=await FetchQuick("https://apiv2.nobitex.ir/v2/trades/"+symbol);
 foreach(var trade in Arr(Get(j,"trades"))){double v=Num(Get(trade,"price"))/10,t=Num(Get(trade,"time"));
 if(t>100000000000)t/=1000;
 if(v>0&&!Double.IsNaN(t)&&t>=from&&t<=to)points.Add(new PointValue(new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc).AddSeconds(t).ToLocalTime(),v));}
 }catch{}
 }
 return points.GroupBy(p=>p.Time).Select(g=>g.Last()).OrderBy(p=>p.Time).ToList();
 }
 sealed class Reference {
  public List<PointValue> Local=new List<PointValue>(),Peg=new List<PointValue>();
 }
 sealed class ReferenceEntry {
  public DateTime Created=DateTime.UtcNow;public Task<Reference> Task;
 }
 static readonly object referenceLock=new object();
 static readonly Dictionary<int,ReferenceEntry> references=new Dictionary<int,ReferenceEntry>();
 static Task<Reference> HistoricalReference(int days){
  lock(referenceLock){
   ReferenceEntry entry;
   if(references.TryGetValue(days,out entry)&&DateTime.UtcNow-entry.Created<TimeSpan.FromMinutes(5))return entry.Task;
   entry=new ReferenceEntry();entry.Task=FetchReference(days);references[days]=entry;return entry.Task;
  }
 }
 static async Task<Reference> FetchReference(int days){
  var r=new Reference();var end=DateTime.UtcNow;var start=end.AddDays(-days);
  var local=LocalHistory("USDTIRT",start,end,days);var peg=HistoricalPeg(days);
  try{r.Local=await local;}catch{}
  try{r.Peg=await peg;}catch{}
  return r;
 }
 static async Task<List<PointValue>> HistoricalPeg(int days){
  var points=new List<PointValue>();
  if(days<=365)try{
   var j=await FetchQuick("https://api.coingecko.com/api/v3/coins/tether/market_chart?vs_currency=usd&days="+days);
   foreach(var row in Arr(Get(j,"prices"))){var p=Arr(row);if(p.Length<2)continue;
    double t=Num(p[0]),v=Num(p[1]);if(v>0&&!Double.IsNaN(t))points.Add(new PointValue(new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc).AddMilliseconds(t).ToLocalTime(),v));}
  }catch{}
  if(points.Count<2)try{
   string range=days<=7?"5d":days<=30?"1mo":days<=90?"3mo":days<=365?"1y":days<=1825?"5y":days<=3650?"10y":"max";
   string interval=days<=7?"1h":days<=365?"1d":"1wk";
   var j=await FetchQuick("https://query1.finance.yahoo.com/v8/finance/chart/USDT-USD?range="+range+"&interval="+interval);
   var r=Arr(Get(Get(j,"chart"),"result")).FirstOrDefault();var ts=Arr(Get(r,"timestamp"));
   var q=Arr(Get(Get(r,"indicators"),"quote")).FirstOrDefault();var cs=Arr(Get(q,"close"));points.Clear();
   for(int i=0;i<Math.Min(ts.Length,cs.Length);i++){double t=Num(ts[i]),v=Num(cs[i]);
    if(v>0&&!Double.IsNaN(t))points.Add(new PointValue(new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc).AddSeconds(t).ToLocalTime(),v));}
  }catch{}
  return points.OrderBy(p=>p.Time).ToList();
 }
 public static async Task<List<PointValue>> History(Asset a,string period){
 var result=new List<PointValue>();int days=period=="1D"?1:period=="1W"?7:period=="1M"?30:period=="3M"?90:period=="1Y"?365:period=="5Y"?1825:period=="10Y"?3650:10000;
 DateTime end=DateTime.UtcNow, start=end.AddDays(-days);
 a.HistoryProvider="";a.HistoryAssumedPeg=false;
 if(a.Kind=="fx"||a.Kind=="usdlocal"||a.Kind=="iran"){
  string id=IranId(a);
  if(id=="usd"||id=="eur"||id=="gbp"){
   var direct=await PriceDbHistory(id,start,end);
   if(direct.Count>0){a.HistoryProvider="PriceDB / TGJU (priceto.day)";return direct;}
  }
  var iran=await IranianHistory(IranId(a),start,end);
  if(iran.Count>0){a.HistoryProvider="NerkhAra";return iran;}
 }
 if(a.Id=="USDT")return await LocalHistory("USDTIRT",start,end,days);
 if(a.Kind=="crypto"&&(a.Code=="SOL"||a.Code=="XRP")){
  var local=await LocalHistory(a.Code+"IRT",start,end,days);
  if(local.Count>=2){a.HistoryProvider="Nobitex · IRT";return local;}
 }
 try{
 if(a.Kind=="local"){
 string symbol=a.Code+"IRT";
 result=await LocalHistory(symbol,start,end,days);
 }else if(a.Kind=="usdlocal"){
 // The local USDT series is obtained together with the historical USD parity below.
 }else if(a.Kind=="fx"){
 if(days>1){
 var j=await Fetch("https://api.frankfurter.dev/v1/"+start.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture)+".."+end.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture)+"?base=USD&symbols="+a.Code);
 foreach(var kv in Dict(Get(j,"rates")).OrderBy(x=>x.Key)){DateTime dt;double v=Num(Get(kv.Value,a.Code));if(v>0&&DateTime.TryParseExact(kv.Key,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal|DateTimeStyles.AdjustToUniversal,out dt))result.Add(new PointValue(dt.ToLocalTime(),1/v));}
 }
 }else if(a.Kind=="crypto"){
 if(days>365)return result;
 var ids=new Dictionary<string,string>{{"BTC","bitcoin"},{"ETH","ethereum"},{"SOL","solana"},{"USDT","tether"},{"XRP","ripple"}};
 var j=await Fetch("https://api.coingecko.com/api/v3/coins/"+ids[a.Code]+"/market_chart?vs_currency=usd&days="+days);
 foreach(var row in Arr(Get(j,"prices"))){var p=Arr(row);if(p.Length>=2){double t=Num(p[0]),v=Num(p[1]);if(v>0&&!Double.IsNaN(t))result.Add(new PointValue(new DateTime(1970,1,1).AddMilliseconds(t).ToLocalTime(),v));}}
 }else if(a.Kind=="gold"){
 string range=days==1?"1d":days==7?"5d":days==30?"1mo":days==90?"3mo":days==365?"1y":days==1825?"5y":days==3650?"10y":"max";
 string interval=days==1?"5m":days<=365?"1d":"1wk";
 var j=await Fetch("https://query1.finance.yahoo.com/v8/finance/chart/XAUUSD%3DX?range="+range+"&interval="+interval);
 var r=Arr(Get(Get(j,"chart"),"result")).FirstOrDefault();var ts=Arr(Get(r,"timestamp"));
 var q=Arr(Get(Get(r,"indicators"),"quote")).FirstOrDefault();var cs=Arr(Get(q,"close"));
 for(int i=0;i<Math.Min(ts.Length,cs.Length);i++){double v=Num(cs[i]),t=Num(ts[i]);if(v>0&&!Double.IsNaN(t))result.Add(new PointValue(new DateTime(1970,1,1).AddSeconds(t).ToLocalTime(),v));}
 }
 }catch{}
 if(a.Kind=="fx"&&result.Count<2){
 try{
 string range=days<=1?"5d":days<=7?"1mo":days<=30?"3mo":days<=90?"6mo":days<=365?"1y":days<=1825?"5y":days<=3650?"10y":"max";
 string interval=days<=1?"1h":"1d";
 var j=await Fetch("https://query1.finance.yahoo.com/v8/finance/chart/USD"+a.Code+"%3DX?range="+range+"&interval="+interval);
 var r=Arr(Get(Get(j,"chart"),"result")).FirstOrDefault();var ts=Arr(Get(r,"timestamp"));
 var q=Arr(Get(Get(r,"indicators"),"quote")).FirstOrDefault();var cs=Arr(Get(q,"close"));result.Clear();
 for(int i=0;i<Math.Min(ts.Length,cs.Length);i++){double v=Num(cs[i]),t=Num(ts[i]);if(v>0&&!Double.IsNaN(t))result.Add(new PointValue(new DateTime(1970,1,1).AddSeconds(t).ToLocalTime(),1/v));}
 result=result.Where(p=>p.Time>=start.ToLocalTime()).ToList();
 }catch{}
 }
 if(a.Kind=="local"||a.Kind=="iran")return result;
 if(a.Kind=="fx"||a.Kind=="crypto"||a.Kind=="gold"||a.Kind=="usdlocal"){
 if(result.Count<2&&a.Kind!="usdlocal")return new List<PointValue>();
 var reference=await HistoricalReference(days);
 a.HistoryAssumedPeg=reference.Peg.Count==0;
 if(a.Kind=="fx"||a.Kind=="usdlocal")a.HistoryProvider="USD reference + USDT/IRT";
 if(a.Kind=="usdlocal")result=reference.Local.Select(p=>new PointValue(p.Time,1)).ToList();
 var skew=days<=7?TimeSpan.FromHours(2):days<=30?TimeSpan.FromHours(5):days<=365?TimeSpan.FromHours(27):TimeSpan.FromDays(4);
 return HistoricalFx.Convert(result,reference.Local,reference.Peg,skew);
 }
 return result;
 }
}

public static class Theme {
 public static bool Light;
 public static string Bg {get{return Light?"#F3F5F8":"#10151E";}}
 public static string Panel {get{return Light?"#FFFFFF":"#19212D";}}
 public static string Raised {get{return Light?"#E9EDF3":"#222D3B";}}
 public static string Border {get{return Light?"#DCE2EA":"#303C4C";}}
 public static string Text {get{return Light?"#182330":"#EAF0F7";}}
 public static string Muted {get{return Light?"#596A7C":"#98A9BC";}}
 public static string Accent {get{return Light?"#167C6C":"#50D6B0";}}
 public static Brush B(string hex){return (Brush)new BrushConverter().ConvertFromString(hex);}
}
public class Plot : FrameworkElement {
 public List<PointValue> Points=new List<PointValue>(); public string Color="#50D6B0"; public bool Mini,Neon;
 public event Action<PointValue> HoverPointChanged;
 Point mouse; bool hovering; PointValue lastPoint;
 List<PointValue> drawn=new List<PointValue>();
 List<PointValue> cachedInput; int cachedCount=-1;
 static int Nearest(List<PointValue> points,double f){
  if(points.Count<2)return 0;
  long first=points[0].Time.Ticks,elapsed=points[points.Count-1].Time.Ticks-first;
  if(elapsed<=0)return Math.Min(points.Count-1,Math.Max(0,(int)Math.Round(f*(points.Count-1))));
  double tick=first+elapsed*f;int lo=0,hi=points.Count-1;
  while(hi-lo>1){int mid=(lo+hi)/2;if(points[mid].Time.Ticks<tick)lo=mid;else hi=mid;}
  return Math.Abs(points[lo].Time.Ticks-tick)<=Math.Abs(points[hi].Time.Ticks-tick)?lo:hi;
 }
 public Plot(){
  MouseMove+=(s,e)=>{
   mouse=e.GetPosition(this);hovering=true;
   PointValue point=null;
   double right=Mini?4:76,span=ActualWidth-4-right;
   if(span>0&&mouse.X>=4&&mouse.X<=4+span&&drawn.Count>1){
    double f=(mouse.X-4)/span;
    point=drawn[Nearest(drawn,f)];
   }
   if(point!=lastPoint){lastPoint=point;if(HoverPointChanged!=null)HoverPointChanged(point);}
   InvalidateVisual();
  };
  MouseLeave+=(s,e)=>{hovering=false;if(lastPoint!=null){lastPoint=null;if(HoverPointChanged!=null)HoverPointChanged(null);}InvalidateVisual();};
 }
 protected override void OnRender(DrawingContext dc){
 double w=ActualWidth,h=ActualHeight;if(w<5||h<5)return;
 var brush=Theme.B(Color);var pen=new Pen(brush,Mini?1.5:2.2);pen.Freeze();
 double left=4,right=Mini?4:76,top=Mini?4:12,bottom=Mini?4:25;
 double pw=Math.Max(1,w-left-right),ph=Math.Max(1,h-top-bottom);
 var grid=new Pen(Theme.B(Theme.Border),0.7);
 if(!Mini){for(int i=0;i<5;i++){double y=top+ph*i/4;dc.DrawLine(grid,new Point(left,y),new Point(left+pw,y));}}
 if(cachedInput!=Points||cachedCount!=Points.Count){
  drawn=Points.Where(x=>x.Value>0&&!Double.IsNaN(x.Value)).OrderBy(x=>x.Time).ToList();
  cachedInput=Points;cachedCount=Points.Count;
 }
 var p=drawn;
 if(p.Count<2){
 if(p.Count==1)dc.DrawEllipse(brush,null,new Point(left+pw/2,top+ph/2),3,3);
 if(!Mini)Label(dc,"دادهٔ نمودار در دسترس نیست",w/2-80,h/2-10,Theme.Muted,13);
 return;
 }
 double min=p.Min(x=>x.Value),max=p.Max(x=>x.Value),span=max-min;if(span<0.00000001)span=Math.Max(1,max*.001);
 long first=p[0].Time.Ticks,elapsed=p[p.Count-1].Time.Ticks-first;
 Func<int,double> fraction=i=>elapsed>0?(double)(p[i].Time.Ticks-first)/elapsed:(double)i/(p.Count-1);
 Func<int,Point> pos=i=>new Point(left+pw*fraction(i),top+ph-(p[i].Value-min)/span*ph);
 var geo=new StreamGeometry();using(var g=geo.Open()){g.BeginFigure(pos(0),false,false);for(int i=1;i<p.Count;i++)g.LineTo(pos(i),true,false);}geo.Freeze();
 if(!Mini){
 var fill=new StreamGeometry();using(var g=fill.Open()){g.BeginFigure(new Point(left,top+ph),true,true);g.LineTo(pos(0),true,false);for(int i=1;i<p.Count;i++)g.LineTo(pos(i),true,false);g.LineTo(new Point(left+pw,top+ph),true,false);}fill.Freeze();
 var grad=new LinearGradientBrush(ColorFrom(Color,75),ColorFrom(Color,0),90);dc.DrawGeometry(grad,null,fill);
 for(int i=0;i<5;i++){double val=max-span*i/4;Label(dc,Format(val),left+pw+7,top+ph*i/4-7,Theme.Muted,10);}
 bool timeOnly=elapsed<TimeSpan.TicksPerDay*2;
 Label(dc,AxisLabel(p[0].Time,timeOnly),left,top+ph+6,Theme.Muted,10);
 Label(dc,AxisLabel(p[p.Count/2].Time,timeOnly),left+pw/2-15,top+ph+6,Theme.Muted,10);
 Label(dc,AxisLabel(p[p.Count-1].Time,timeOnly),left+pw-30,top+ph+6,Theme.Muted,10);
 }
 if(Neon){
  foreach(var layer in new[]{new {A=(byte)22,W=Mini?8.0:15.0},new {A=(byte)42,W=Mini?5.5:9.0},new {A=(byte)85,W=Mini?3.2:5.0}}){
   var glowPen=new Pen(new SolidColorBrush(ColorFrom(Color,layer.A)),layer.W);
   glowPen.LineJoin=PenLineJoin.Round;dc.DrawGeometry(null,glowPen,geo);
  }
 }
 dc.DrawGeometry(null,pen,geo);
 if(!Mini&&hovering&&mouse.X>=left&&mouse.X<=left+pw){
 double f=(mouse.X-left)/pw;int i=Nearest(p,f);var pt=pos(i);
 dc.DrawLine(new Pen(Theme.B(Theme.Muted),1),new Point(pt.X,top),new Point(pt.X,top+ph));
 dc.DrawEllipse(brush,null,pt,4,4);
 string label=Format(p[i].Value)+"  ·  "+DateLabel(p[i].Time,true);
 double x=Math.Max(2,Math.Min(w-224,pt.X-108));dc.DrawRoundedRectangle(Theme.B(Theme.Raised),null,new Rect(x,1,220,23),5,5);Label(dc,label,x+5,5,Theme.Text,10);
 }
 }
 static Color ColorFrom(string c,byte a){var col=(Color)ColorConverter.ConvertFromString(c);col.A=a;return col;}
 static string FaDigits(string s){for(int i=0;i<10;i++)s=s.Replace((char)('0'+i),(char)('۰'+i));return s;}
 static string AxisLabel(DateTime time,bool timeOnly){
  if(timeOnly){string s=time.ToString("HH:mm",CultureInfo.InvariantCulture);return Appearance.English?s:FaDigits(s);}
  return DateLabel(time,false);
 }
 public static string DateLabel(DateTime time,bool withTime){
  if(Appearance.English)return time.ToString(withTime?"yyyy-MM-dd HH:mm":"MM/dd",CultureInfo.InvariantCulture);
  var pc=new PersianCalendar();
  string date=withTime?String.Format(CultureInfo.InvariantCulture,"{0:0000}/{1:00}/{2:00}",pc.GetYear(time),pc.GetMonth(time),pc.GetDayOfMonth(time)):
   String.Format(CultureInfo.InvariantCulture,"{0:00}/{1:00}",pc.GetMonth(time),pc.GetDayOfMonth(time));
  return FaDigits(withTime?date+" "+time.ToString("HH:mm",CultureInfo.InvariantCulture):date);
 }
 public static string Format(double v){return Appearance.Number(v.ToString(v>=1000?"N0":v>=10?"N2":"N4",CultureInfo.InvariantCulture));}
 static void Label(DrawingContext dc,string s,double x,double y,string color,double size){
 var f=new FormattedText(Appearance.L(s),CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI"),size,Theme.B(color),1.0);dc.DrawText(f,new Point(x,y));
 }
}
public class MainWindow : Window {
 List<Asset> assets=Data.Catalog(); Prefs prefs=Data.Load(); Asset selected;
 string period="1M", query=""; bool busy,historyBusy,preview; int generation;
 Dictionary<string,DateTime> historyAttempts=new Dictionary<string,DateTime>();
 DockPanel root; StackPanel body; TextBlock status,todayBanner; DispatcherTimer timer,appearanceTimer;
 Dictionary<string,SquareWidget> widgets=new Dictionary<string,SquareWidget>(); bool exiting;
 Dictionary<string,TaskbarQuote> taskbars=new Dictionary<string,TaskbarQuote>();
 public IEnumerable<SquareWidget> WidgetWindows {get{return widgets.Values;}}
 static string WidgetKey(WidgetPrefs w){
  var ids=(w.AssetIds??new List<string>()).Where(x=>!String.IsNullOrWhiteSpace(x)).Distinct().ToList();
  return ids.Count>1?"multi:"+String.Join("|",ids):"single:"+w.Id;
 }
 public List<Asset> WidgetAssets(WidgetPrefs w){
  var ids=(w.AssetIds!=null&&w.AssetIds.Count>1?w.AssetIds:new List<string>{w.Id});
  return ids.Distinct().Select(FindAsset).Where(a=>a!=null).ToList();
 }
 Style buttonStyle; TextBox search; StackPanel content;
 AppTrayIcon appTray;
 readonly PriceAlertMonitor alertMonitor=new PriceAlertMonitor();
 readonly List<PriceAlert> recentAlerts=new List<PriceAlert>();
 Border heroPanel; DispatcherTimer selectionTimer; Asset pendingSelection; bool fadeHero;
 bool cardDragActive,renderPending;
 Asset loadingAsset;string loadingPeriod;
 static readonly string[] periods={"1D","1W","1M","3M","1Y","5Y","10Y","Max"};
 public MainWindow(bool demo,bool englishDemo=false){
 if(demo)prefs=new Prefs();
 preview=demo; if(prefs.Widgets==null)prefs.Widgets=new List<WidgetPrefs>();
 if(prefs.Taskbar==null)prefs.Taskbar=new List<string>();
 if(prefs.Trends==null)prefs.Trends=new Dictionary<string,TrendPalette>();
 if(demo&&englishDemo){prefs.Language="en";prefs.ThemeMode="dark";}
 if(prefs.Watch==null||prefs.Watch.Count==0)prefs.Watch=new Prefs().Watch;
 if(!prefs.UsdMigrated){if(!prefs.Watch.Contains("USD-IRT"))prefs.Watch.Insert(0,"USD-IRT");prefs.UsdMigrated=true;if(!demo)try{Data.Save(prefs);}catch{}}
 if(!prefs.GoldMigrated){if(!prefs.Watch.Contains("GOLD18"))prefs.Watch.Add("GOLD18");prefs.GoldMigrated=true;if(!demo)try{Data.Save(prefs);}catch{}}
 foreach(var a in assets)a.Unit="تومان";
 Appearance.Apply(prefs);selected=assets.FirstOrDefault(a=>a.Id==prefs.Watch[0])??assets[0];
 Title="";Width=1120;Height=850;MinWidth=740;MinHeight=540;WindowStartupLocation=WindowStartupLocation.CenterScreen;
 SourceInitialized+=(s,e)=>WindowCaption.HideIcon(this);
 Background=Theme.B(Theme.Bg);FontFamily=new FontFamily("Segoe UI");BuildStyle();Render();
 timer=new DispatcherTimer();timer.Tick+=(s,e)=>RefreshData();SetTimer();
 appearanceTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(5)};
 appearanceTimer.Tick+=(s,e)=>{if(Appearance.Apply(prefs)){BuildStyle();Render();}if(todayBanner!=null)todayBanner.Text=Appearance.TodayLong(DateTime.Now);};appearanceTimer.Start();
 Loaded+=async(s,e)=>{if(preview){Demo();Render();}else {if(appTray==null)appTray=new AppTrayIcon(this);await RefreshData();}};
 Closing+=(s,e)=>{if(!exiting&&(appTray!=null||widgets.Count>0||taskbars.Count>0)){e.Cancel=true;Hide();}};
 Closed+=(s,e)=>{timer.Stop();appearanceTimer.Stop();if(selectionTimer!=null)selectionTimer.Stop();};
 }
 void BuildStyle(){
 string x=@"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>
 <Setter Property='Foreground' Value='"+Theme.Text+@"'/><Setter Property='Background' Value='"+Theme.Raised+@"'/><Setter Property='BorderBrush' Value='"+Theme.Border+@"'/><Setter Property='BorderThickness' Value='1'/><Setter Property='Padding' Value='12,7'/><Setter Property='Cursor' Value='Hand'/>
 <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'><Border x:Name='b' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='9' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Opacity' Value='0.78'/></Trigger><Trigger Property='IsPressed' Value='True'><Setter TargetName='b' Property='Opacity' Value='0.6'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>";
 buttonStyle=(Style)XamlReader.Parse(x);
 }
 TextBlock T(string s,double size,string color,bool bold=false){return new TextBlock{Text=Appearance.L(s),FontSize=size,Foreground=Theme.B(color),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center,FlowDirection=Appearance.English?FlowDirection.LeftToRight:FlowDirection.RightToLeft};}
 Button Btn(string s,Action action,bool active=false){var b=new Button{Content=Appearance.L(s),Style=buttonStyle,Margin=new Thickness(3),FontSize=13};if(active){b.Background=Theme.B(Theme.Accent);b.Foreground=Theme.B(Theme.Bg);}b.Click+=(o,e)=>action();return b;}
 Border Box(UIElement child,string color=null,double pad=16){return new Border{Background=Theme.B(color??Theme.Panel),BorderBrush=Theme.B(Theme.Border),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(16),Padding=new Thickness(pad),Child=child};}
 UIElement Logo(){
 try{using(var stream=Assembly.GetEntryAssembly().GetManifestResourceStream("ChandIcon")){
 var decoder=BitmapDecoder.Create(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
 return new Image{Width=42,Height=42,Source=decoder.Frames.OrderByDescending(f=>f.PixelWidth).First()};
 }}catch{return new TextBlock{Text="◈",FontSize=25,Foreground=Theme.B(Theme.Accent)};}
 }
 StackPanel Row(){return new StackPanel{Orientation=Orientation.Horizontal};}
 StackPanel Col(){return new StackPanel();}
 void Save(){try{Data.Save(prefs);}catch{}}
 void SetTimer(){
  int seconds=Math.Max(30,prefs.Refresh);
  if(prefs.AlertsEnabled)seconds=Math.Min(seconds,Math.Max(30,Math.Max(1,Math.Min(60,prefs.AlertMinutes))*30));
  timer.Interval=TimeSpan.FromSeconds(seconds);timer.Start();
 }
 void Render(){
 if(cardDragActive){renderPending=true;return;}
 UpdateWidgets();Background=Theme.B(Theme.Bg);root=new DockPanel{LastChildFill=true};Content=root;
 todayBanner=T(Appearance.TodayLong(DateTime.Now),24,Theme.Text,true);
 todayBanner.VerticalAlignment=VerticalAlignment.Center;todayBanner.HorizontalAlignment=HorizontalAlignment.Right;
 todayBanner.TextAlignment=TextAlignment.Right;
 var header=new Grid{Margin=new Thickness(26,12,26,14)};
 header.ColumnDefinitions.Add(new ColumnDefinition());header.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
 var actions=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Center};
 actions.FlowDirection=FlowDirection.LeftToRight;
 actions.Children.Add(Btn("خروج",ExitApp));actions.Children.Add(Btn("⚙  تنظیمات",Settings));
 actions.Children.Add(Btn("▤  ساخت ویجت ترکیبی",CreateCombinedWidget));actions.Children.Add(Btn("▣  ساخت ویجت",()=>OpenWidget(selected.Id)));actions.Children.Add(Btn("↻  به‌روزرسانی",()=>RefreshData()));
 header.Children.Add(actions);Grid.SetColumn(todayBanner,1);header.Children.Add(todayBanner);
 DockPanel.SetDock(header,Dock.Top);root.Children.Add(header);
 var foot=new DockPanel{Margin=new Thickness(28,5,28,12)};status=T(preview?"پیش‌نمایش · داده‌های نمونه":"آماده",11,Theme.Muted);foot.Children.Add(status);DockPanel.SetDock(foot,Dock.Bottom);root.Children.Add(foot);
 var scroll=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};root.Children.Add(scroll);
 body=Col();body.Margin=new Thickness(26,4,26,12);scroll.Content=body;
 Hero();Watch();
 }
 void Hero(){
 var stack=Col();var top=new Grid();top.ColumnDefinitions.Add(new ColumnDefinition());top.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
 var label=Col();label.Children.Add(T("نمای بازار  /  "+selected.Code,12,Theme.Muted));label.Children.Add(T(selected.Name+"  ·  "+selected.Unit,19,Theme.Text,true));top.Children.Add(label);
 var change=T(selected.Change.HasValue?Appearance.Number((selected.Change.Value>=0?"+":"")+selected.Change.Value.ToString("N2",CultureInfo.InvariantCulture)+"%"):"—",14,TrendColor(selected,false),true);
 change.Margin=new Thickness(8);Grid.SetColumn(change,1);top.Children.Add(change);stack.Children.Add(top);
 var price=T(selected.Price.HasValue?Plot.Format(selected.Price.Value):"—",35,Theme.Text,true);price.Margin=new Thickness(0,8,0,4);stack.Children.Add(price);
 var source=T((String.IsNullOrEmpty(selected.Source)?"در انتظار داده":selected.Source)+(selected.Updated.HasValue?"  ·  "+Plot.DateLabel(selected.Updated.Value,true):""),11,Theme.Muted);stack.Children.Add(source);
 var periodsRow=Row();periodsRow.Margin=new Thickness(0,10,0,4);
 foreach(string p in periods){string q=p;var b=Btn(p,()=>{if(period!=q){period=q;LoadSelected();}},p==period);b.Padding=new Thickness(8,4,8,4);periodsRow.Children.Add(b);}stack.Children.Add(periodsRow);
 if(selected.Kind=="crypto"||selected.Kind=="gold")
 stack.Children.Add(T("نمودار با نرخ تاریخی تتر به تومان برآورد می‌شود.",11,Theme.Muted));
 bool loading=loadingAsset==selected&&loadingPeriod==period;
 if(loading)stack.Children.Add(new ChartLoadingIndicator{Height=165,Margin=new Thickness(0,4,0,0)});
 else {
  string currentPrice=price.Text,currentSource=source.Text;
  var chart=new Plot{Neon=true,Points=selected.History,Color=TrendColor(selected,true),Height=165,Margin=new Thickness(0,4,0,0)};
  chart.HoverPointChanged+=point=>{
   ChartEffects.Transition(price,point==null?currentPrice:Plot.Format(point.Value));
   source.Text=point==null?currentSource:Appearance.L("تاریخچه")+"  ·  "+Plot.DateLabel(point.Time,true);
  };
  stack.Children.Add(chart);
  if(!String.IsNullOrEmpty(selected.HistoryNote))stack.Children.Add(T(selected.HistoryNote,11,Theme.Muted));
 }
 var hero=Box(stack,null,18);hero.Margin=new Thickness(0,0,0,18);body.Children.Add(hero);heroPanel=hero;
 if(fadeHero){
  fadeHero=false;
  if(SystemParameters.ClientAreaAnimation)hero.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(150)));
 }
 }
 void Watch(){
 var line=new Grid();line.ColumnDefinitions.Add(new ColumnDefinition());line.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
 var title=Col();title.Children.Add(T("فهرست پیگیری",21,Theme.Text,true));title.Children.Add(T("برای دیدن نمودار، یک مورد را انتخاب کنید",12,Theme.Muted));line.Children.Add(title);
 var controls=Row();controls.Children.Add(Btn("▦",()=>{prefs.List=false;Save();Render();},!prefs.List));controls.Children.Add(Btn("▣",()=>{prefs.List=true;Save();Render();},prefs.List));controls.Children.Add(Btn("مرتب‌سازی ارزها",ReorderWatch));controls.Children.Add(Btn("+  مدیریت",Settings));Grid.SetColumn(controls,1);line.Children.Add(controls);body.Children.Add(line);
 search=new TextBox{Text=query,FontSize=14,Foreground=Theme.B(Theme.Text),Background=Theme.B(Theme.Panel),BorderBrush=Theme.B(Theme.Border),Padding=new Thickness(10,6,10,6),Margin=new Thickness(0,12,0,10),ToolTip=Appearance.L("جست‌وجوی نام یا نماد")};
 Appearance.LocalizeInput(search);
 var searchBox=new Grid();searchBox.Children.Add(search);var hint=T("جست‌وجوی نام یا نماد…",13,Theme.Muted);hint.Margin=new Thickness(12,0,0,0);hint.IsHitTestVisible=false;hint.Visibility=String.IsNullOrEmpty(query)?Visibility.Visible:Visibility.Collapsed;searchBox.Children.Add(hint);body.Children.Add(searchBox);var host=Col();body.Children.Add(host);FillCards(host);
 search.TextChanged+=(s,e)=>{query=search.Text;hint.Visibility=String.IsNullOrEmpty(query)?Visibility.Visible:Visibility.Collapsed;FillCards(host);};
 }
 void FillCards(StackPanel host){
 host.Children.Clear();var shown=prefs.Watch.Select(id=>assets.FirstOrDefault(a=>a.Id==id)).Where(a=>a!=null&&(String.IsNullOrWhiteSpace(query)||Appearance.NormalizeDigits(a.Name+" "+Appearance.L(a.Name)+" "+a.Code).IndexOf(Appearance.NormalizeDigits(query),StringComparison.OrdinalIgnoreCase)>=0)).ToList();
 var panel=new WrapPanel{AllowDrop=true,Background=Brushes.Transparent};host.Children.Add(panel);
 foreach(var a in shown){var card=Card(a);card.Tag=a.Id;card.Margin=new Thickness(5);card.Width=card.Height=prefs.List?235:185;panel.Children.Add(card);}
 WireCardDrag(panel);
 panel.SizeChanged+=(s,e)=>{
  if(e.NewSize.Width<=0)return;
  int cols=Math.Max(1,(int)Math.Floor(e.NewSize.Width/(prefs.List?245:190)));
  double size=Math.Max(1,(e.NewSize.Width-cols*10)/cols);
  foreach(FrameworkElement card in panel.Children){card.Width=size;card.Height=size;}
 };
 if(shown.Count==0)host.Children.Add(T("موردی پیدا نشد.",14,Theme.Muted));
 }
 static void PreviewCardPosition(WrapPanel panel,Border dragging,Point point){
  var cards=panel.Children.Cast<Border>().ToList();
  if(cards.Count<2)return;
  int from=cards.IndexOf(dragging),to=from;double best=Double.MaxValue;
  for(int i=0;i<cards.Count;i++){
   var card=cards[i];var center=card.TranslatePoint(new Point(card.ActualWidth/2,card.ActualHeight/2),panel);
   var d=center-point;double distance=d.X*d.X+d.Y*d.Y;
   if(distance<best){best=distance;to=i;}
  }
  if(from>=0&&to!=from){
   panel.Children.Remove(dragging);panel.Children.Insert(to,dragging);panel.UpdateLayout();
  }
 }
 void WireCardDrag(WrapPanel panel){
  Border dragging=null;bool accepted=false,dragged=false;
  panel.DragOver+=(s,e)=>{
   if(dragging==null||!e.Data.GetDataPresent("ChandAssetId")){e.Effects=DragDropEffects.None;e.Handled=true;return;}
   PreviewCardPosition(panel,dragging,e.GetPosition(panel));
   e.Effects=DragDropEffects.Move;e.Handled=true;
  };
  panel.Drop+=(s,e)=>{
   if(dragging!=null&&e.Data.GetDataPresent("ChandAssetId")){accepted=true;e.Effects=DragDropEffects.Move;}
   else e.Effects=DragDropEffects.None;
   e.Handled=true;
  };
  foreach(Border card in panel.Children){
   Point start=new Point();bool down=false;
   card.PreviewMouseLeftButtonDown+=(s,e)=>{start=e.GetPosition(card);down=true;dragged=false;};
   card.PreviewMouseMove+=(s,e)=>{
    if(!down||dragging!=null||e.LeftButton!=MouseButtonState.Pressed)return;
    var d=e.GetPosition(card)-start;
    if(Math.Abs(d.X)<SystemParameters.MinimumHorizontalDragDistance&&Math.Abs(d.Y)<SystemParameters.MinimumVerticalDragDistance)return;
    down=false;dragged=true;dragging=card;accepted=false;cardDragActive=true;
    var original=panel.Children.Cast<UIElement>().ToList();
    card.Opacity=.38;
    try{DragDrop.DoDragDrop(card,new DataObject("ChandAssetId",card.Tag),DragDropEffects.Move);}
    finally{
     card.Opacity=1;dragging=null;cardDragActive=false;
     if(accepted){
      var visible=new HashSet<string>(original.Cast<Border>().Select(c=>(string)c.Tag));
      var order=new Queue<string>(panel.Children.Cast<Border>().Select(c=>(string)c.Tag));
      for(int i=0;i<prefs.Watch.Count;i++)if(visible.Contains(prefs.Watch[i]))prefs.Watch[i]=order.Dequeue();
      Save();renderPending=false;Render();
     }else{
      panel.Children.Clear();foreach(var item in original)panel.Children.Add(item);
      if(renderPending){renderPending=false;Render();}
     }
    }
   };
   card.MouseLeftButtonUp+=(s,e)=>{down=false;if(!dragged)SelectAsset(FindAsset((string)card.Tag));};
  }
 }
 Border Card(Asset a){
 var c=new Grid();c.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});c.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});c.RowDefinitions.Add(new RowDefinition());var head=Row();var icon=new Border{Width=32,Height=32,CornerRadius=new CornerRadius(10),Background=Theme.B(a.Color),Child=new TextBlock{Text=a.Symbol,FontSize=15,FontWeight=FontWeights.Bold,Foreground=Brushes.White,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}};
 head.Children.Add(icon);var n=Col();n.Margin=new Thickness(9,0,0,0);n.Children.Add(T(a.Name,15,Theme.Text,true));n.Children.Add(T(a.Code+" / "+a.Unit,10,Theme.Muted));head.Children.Add(n);c.Children.Add(head);
 var nums=Col();nums.Margin=new Thickness(0,8,0,0);string current=a.Price.HasValue?Plot.Format(a.Price.Value):"—";
 var number=T(current,22,Theme.Text,true);nums.Children.Add(new Viewbox{Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,HorizontalAlignment=HorizontalAlignment.Left,MaxHeight=29,Child=number});
 nums.Children.Add(T(a.Change.HasValue?Appearance.Number((a.Change.Value>=0?"+":"")+a.Change.Value.ToString("N2",CultureInfo.InvariantCulture)+"%"):"—",11,TrendColor(a,false)));Grid.SetRow(nums,1);c.Children.Add(nums);
 var mini=new Plot{Mini=true,Neon=true,Points=a.History,Color=TrendColor(a,true),Margin=new Thickness(0,4,0,0)};
 mini.HoverPointChanged+=point=>ChartEffects.Transition(number,point==null?current:Plot.Format(point.Value));
 Grid.SetRow(mini,2);c.Children.Add(mini);
 var b=Box(c,null,12);if(a==selected)b.BorderBrush=Theme.B(Theme.Accent);b.Cursor=Cursors.Hand;
 var menu=new FadingMenu();
 menu.Add(()=>Appearance.L("ساخت ویجت برای "+a.Name),()=>OpenWidget(a.Id));
 menu.Add(()=>Appearance.L("نمایش کنار ساعت"),()=>ToggleTaskbar(a.Id),()=>HasTaskbar(a.Id));
 menu.Add(()=>Appearance.L("تنظیم رنگ روند"),()=>ConfigureTrend(a.Id));
 menu.Add(()=>Appearance.L("جابه‌جایی به بالا"),()=>MoveWatch(a.Id,-1));
 menu.Add(()=>Appearance.L("جابه‌جایی به پایین"),()=>MoveWatch(a.Id,1));
 menu.Attach(b);return b;
 }
 void MoveWatch(string id,int delta){
  int from=prefs.Watch.IndexOf(id),to=from+delta;
  if(from<0||to<0||to>=prefs.Watch.Count)return;
  prefs.Watch.RemoveAt(from);prefs.Watch.Insert(to,id);Save();Render();
 }
 void MoveWatchTo(string id,string target){
  int from=prefs.Watch.IndexOf(id),to=prefs.Watch.IndexOf(target);
  if(from<0||to<0||from==to)return;
  prefs.Watch.RemoveAt(from);prefs.Watch.Insert(to,id);Save();Render();
 }
 void SelectAsset(Asset asset){
  if(asset==null)return;
  if(selectionTimer!=null)selectionTimer.Stop();
  pendingSelection=asset;
  if(asset==selected){
   if(heroPanel!=null)heroPanel.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(1,TimeSpan.FromMilliseconds(100)));
   return;
  }
  Action switchAsset=()=>{
   if(pendingSelection==null)return;
   selected=pendingSelection;pendingSelection=null;fadeHero=true;LoadSelected();
  };
  if(!SystemParameters.ClientAreaAnimation||heroPanel==null){switchAsset();return;}
  heroPanel.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(0,TimeSpan.FromMilliseconds(95)));
  if(selectionTimer==null){
   selectionTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};
   selectionTimer.Tick+=(s,e)=>{selectionTimer.Stop();var next=pendingSelection;pendingSelection=null;
    if(next!=null&&next!=selected){selected=next;fadeHero=true;LoadSelected();}
   };
  }
  selectionTimer.Start();
 }

 async void LoadSelected(){
 int token=++generation;var a=selected;string p=period;
 if(!preview){loadingAsset=a;loadingPeriod=p;}
 Render();
 if(preview){return;}
 status.Text=Appearance.L("در حال دریافت نمودار…");
 try{
  await System.Windows.Threading.Dispatcher.Yield(DispatcherPriority.Background);
  if(token!=generation||selected!=a||period!=p)return;
  var history=await GetHistory(a,p);
  if(token!=generation||selected!=a||period!=p)return;
  history.Apply(a);TrendStyle.UpdateFromHistory(a);
  status.Text=Appearance.L(history.Points.Count>1?"نمودار به‌روز شد":"نمودار این بازه در دسترس نیست");
 }catch(Exception){
  if(token!=generation||selected!=a||period!=p)return;
  a.History=new List<PointValue>();a.HistoryNote=Appearance.L("دریافت داده با خطا روبه‌رو شد.");
  status.Text=a.HistoryNote;
 }finally{
  if(token==generation&&selected==a&&period==p){loadingAsset=null;loadingPeriod=null;Render();}
 }
 }
 sealed class HistoryResult {
  public List<PointValue> Points;public bool Observed,AssumedPeg;public string Period,Provider,Note;
  public void Apply(Asset a){
   a.History=Points;a.HistoryObserved=Observed;a.HistoryAssumedPeg=AssumedPeg;
   a.HistoryPeriod=Period;a.HistoryProvider=Provider;a.HistoryNote=Note;
  }
 }
 protected virtual Task<List<PointValue>> FetchHistoryPoints(Asset request,string period){return Data.History(request,period);}
 async Task<HistoryResult> GetHistory(Asset a,string p){
 // Each request owns its metadata so a late response cannot overwrite a newer period.
 var request=new Asset(a.Id,a.Name,a.Code,a.Unit,a.Kind,a.Color,a.Symbol);
 bool manual=prefs.ManualToman>0&&(a.Id=="USDT-IRT"||a.Id=="USD-IRT");
 List<PointValue> h;
 try{h=manual?new List<PointValue>():await FetchHistoryPoints(request,p);}
 catch{h=new List<PointValue>();}
 bool observed=h.Count<2;
 if(observed){h=HistoryStore.Read(a.Id,p);request.HistoryProvider="";}
 int days=p=="1D"?1:p=="1W"?7:p=="1M"?30:p=="3M"?90:p=="1Y"?365:p=="5Y"?1825:p=="10Y"?3650:10000;
 string note=observed?(h.Count>=2?"نمودار از نرخ‌های ثبت‌شده در این برنامه است.":"در حال جمع‌آوری نرخ‌های واقعی برای نمودار…"):
 (h.Count>=2&&(h.Max(x=>x.Time)-h.Min(x=>x.Time)).TotalDays<days*.65?"پوشش منبع کمتر از بازه انتخابی است.":"");
 if(!observed&&request.HistoryAssumedPeg)note+=(String.IsNullOrEmpty(note)?"":" · ")+"نمودار با فرض برابری تاریخی تتر و دلار برآورد شده است.";
 if(!String.IsNullOrEmpty(request.HistoryProvider))note+=(String.IsNullOrEmpty(note)?"":" · ")+"منبع تاریخچه · "+request.HistoryProvider;
 return new HistoryResult{Points=h,Observed=observed,AssumedPeg=request.HistoryAssumedPeg,Period=p,Provider=request.HistoryProvider,Note=note};
 }
 async Task RefreshData(){
 if(busy||preview)return;busy=true;status.Text=Appearance.L("در حال دریافت نرخ‌ها…");
 try{
 var start=DateTime.Now;await Data.Refresh(assets,prefs,()=>Render());
 var tracked=prefs.Watch.Concat(prefs.Widgets.SelectMany(w=>WidgetAssets(w).Select(a=>a.Id))).Concat(prefs.Taskbar).Distinct()
 .Select(id=>FindAsset(id)).Where(a=>a!=null).ToList();
 HistoryStore.Record(tracked);
 var watch=prefs.Watch.Select(FindAsset).Where(a=>a!=null).ToList();
 var alerts=alertMonitor.Observe(watch,DateTime.UtcNow,prefs);
 if(alerts.Count>0){
  alerts=alerts.OrderByDescending(a=>Math.Abs(a.Percent)).ToList();
  recentAlerts.InsertRange(0,alerts);if(recentAlerts.Count>100)recentAlerts.RemoveRange(100,recentAlerts.Count-100);
  if(appTray!=null)appTray.Notify(alerts);
 }
 foreach(var a in tracked.Where(a=>a.HistoryObserved))a.History=HistoryStore.Read(a.Id,a.HistoryPeriod);
 int updated=assets.Count(a=>a.Updated.HasValue&&a.Updated.Value>=start.AddDays(-4)&&!String.IsNullOrEmpty(a.Source));
 Render();status.Text=Appearance.L(updated>0?"آخرین تلاش برای دریافت · "+DateTime.Now.ToString("HH:mm:ss")+"  |  نرخ ارزها ممکن است روزانه باشند":"اتصال به منابع برقرار نشد. اینترنت یا محدودیت سرویس را بررسی کنید.");
 LoadSelected();
 WarmHistories();
 }catch(Exception){status.Text=Appearance.L("دریافت داده با خطا روبه‌رو شد.");}finally{busy=false;}
 }
 async void WarmHistories(){
 if(historyBusy)return;historyBusy=true;
 try{
 var gate=new System.Threading.SemaphoreSlim(3);
 var list=prefs.Watch.Concat(prefs.Widgets.SelectMany(w=>WidgetAssets(w).Select(a=>a.Id))).Concat(prefs.Taskbar).Distinct().Select(id=>assets.FirstOrDefault(a=>a.Id==id)).Where(a=>a!=null&&a!=selected&&(a.History.Count==0||a.HistoryObserved)&&
 (!historyAttempts.ContainsKey(a.Id)||DateTime.Now-historyAttempts[a.Id]>TimeSpan.FromMinutes(5))).ToList();
 var tasks=list.Select(async a=>{await gate.WaitAsync();try{
 if(a==selected)return;historyAttempts[a.Id]=DateTime.Now;
 var h=await GetHistory(a,"1M");if(a!=selected){h.Apply(a);TrendStyle.UpdateFromHistory(a);}
 }finally{gate.Release();}}).ToArray();
 await Task.WhenAll(tasks);Render();
 }catch{}finally{historyBusy=false;}
 }
 public Asset FindAsset(string id){return assets.FirstOrDefault(a=>a.Id==id);}
 public string TrendColor(Asset a,bool chart){return TrendStyle.Color(a,prefs,chart);}
 public void ConfigureTrend(string id){
 var a=FindAsset(id);var p=prefs.TrendDefault??new TrendPalette();TrendPalette specific;
 bool has=id!=null&&prefs.Trends!=null&&prefs.Trends.TryGetValue(id,out specific);
 if(has)p=prefs.Trends[id];
 var win=new Window{Title=Appearance.L("تنظیم رنگ روند"),Width=360,Height=285,WindowStartupLocation=WindowStartupLocation.CenterScreen,Background=Theme.B(Theme.Panel),Foreground=Theme.B(Theme.Text),ResizeMode=ResizeMode.NoResize};
 var panel=new StackPanel{Margin=new Thickness(20)};win.Content=panel;
 panel.Children.Add(T(a==null?"رنگ پیش‌فرض همه ارزها":a.Name+" · "+a.Code,17,Theme.Text,true));
 Func<string,ComboBox> picker=label=>{
 panel.Children.Add(T(label,13,Theme.Muted));var box=new ComboBox{ItemsSource=new[]{Appearance.L("سبز"),Appearance.L("قرمز")},Margin=new Thickness(0,4,0,8)};
 Appearance.StyleCombo(box);panel.Children.Add(box);return box;};
 var up=picker("هنگام افزایش قیمت");up.SelectedIndex=p.Up=="red"?1:0;
 var down=picker("هنگام کاهش قیمت");down.SelectedIndex=p.Down=="green"?0:1;
 var buttons=Row();
 buttons.Children.Add(Btn("ذخیره",()=>{
 var next=new TrendPalette{Up=up.SelectedIndex==1?"red":"green",Down=down.SelectedIndex==0?"green":"red"};
 if(id==null)prefs.TrendDefault=next;else prefs.Trends[id]=next;
 Save();win.Close();Render();
 },true));
 if(id!=null)buttons.Children.Add(Btn("بازگشت به پیش‌فرض",()=>{prefs.Trends.Remove(id);Save();win.Close();Render();}));
 panel.Children.Add(buttons);WindowFade.ShowDialog(win);
 }
 public void Persist(){Save();}
 public void ShowRecentAlerts(){
  OpenDashboard();
  var win=new Window{Title=Appearance.L("هشدارهای اخیر"),Owner=this,Width=480,Height=380,
   WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Theme.B(Theme.Bg),Foreground=Theme.B(Theme.Text)};
  var panel=Col();panel.Margin=new Thickness(20);win.Content=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
  panel.Children.Add(T("هشدارهای اخیر",22,Theme.Text,true));
  if(recentAlerts.Count==0)panel.Children.Add(T("هنوز هشداری ثبت نشده است.",14,Theme.Muted));
  foreach(var alert in recentAlerts){
   var row=Col();row.Children.Add(T(alert.Summary(),16,Theme.Text,true));
   row.Children.Add(T(Plot.Format(alert.Previous)+"  →  "+Plot.Format(alert.Current)+"  ·  "+Plot.DateLabel(alert.TimeUtc.ToLocalTime(),true),12,Theme.Muted));
   var box=Box(row,null,10);box.Margin=new Thickness(0,6,0,0);panel.Children.Add(box);
  }
  WindowFade.ShowDialog(win);
 }
 public void OpenDashboard(){Show();WindowState=WindowState.Normal;Activate();}
 public void ExitApp(){exiting=true;Save();if(appTray!=null){appTray.Dispose();appTray=null;}foreach(var q in taskbars.Values.ToList())q.Dispose();Application.Current.Shutdown();}
 public bool HasTaskbar(string id){return taskbars.ContainsKey(id);}
 public void ToggleTaskbar(string id){
 if(taskbars.ContainsKey(id)){taskbars[id].Close();return;}OpenTaskbar(id);
 }
 void OpenTaskbar(string id){
 if(FindAsset(id)==null||taskbars.ContainsKey(id))return;
 if(!prefs.Taskbar.Contains(id))prefs.Taskbar.Add(id);
 var q=new TaskbarQuote(this,id);taskbars[id]=q;
 q.Closed+=(s,e)=>{taskbars.Remove(id);if(!exiting){prefs.Taskbar.Remove(id);Save();if(widgets.Count==0&&taskbars.Count==0&&!IsVisible)OpenDashboard();}};
 q.Show();Save();
 }
 public void FinishWidgetDrag(SquareWidget w){
 WidgetMagnet.Finish(w,widgets.Values);w.RememberPosition();Save();
 }
 public void OpenWidget(string id){
 if(FindAsset(id)==null)return;
 var candidate=new WidgetPrefs{Id=id};
 var wp=prefs.Widgets.FirstOrDefault(entry=>WidgetKey(entry)==WidgetKey(candidate));
 if(wp==null)wp=candidate;
 OpenWidget(wp);
 }
 void OpenWidget(WidgetPrefs wp){
 string key=WidgetKey(wp);if(widgets.ContainsKey(key)){widgets[key].Activate();return;}
 bool isNew=!prefs.Widgets.Contains(wp);if(isNew)prefs.Widgets.Add(wp);
 var w=new SquareWidget(this,wp);widgets[key]=w;
 w.Closed+=(s,e)=>{widgets.Remove(WidgetKey(wp));if(!exiting){prefs.Widgets.Remove(wp);Save();if(widgets.Count==0&&taskbars.Count==0&&!IsVisible)OpenDashboard();}};
 w.Show();if(isNew)WidgetMagnet.Finish(w,widgets.Values,true);Save();
 }
 void CreateCombinedWidget(){
  ChooseAssets("ساخت ویجت ترکیبی",new List<string>{selected.Id},2,null,
   ids=>OpenWidget(new WidgetPrefs{Id=ids[0],AssetIds=ids,Size=300}));
 }
 public void EditCombinedWidget(WidgetPrefs wp){
  ChooseAssets("انتخاب و ترتیب دارایی‌ها",WidgetAssets(wp).Select(a=>a.Id).ToList(),2,ids=>{
   string key=WidgetKey(new WidgetPrefs{Id=ids[0],AssetIds=ids});
   return prefs.Widgets.Any(w=>w!=wp&&WidgetKey(w)==key)?"این ترکیب قبلاً ساخته شده است.":null;
  },ids=>{
   string old=WidgetKey(wp);SquareWidget widget;
   widgets.TryGetValue(old,out widget);wp.Id=ids[0];wp.AssetIds=ids;
   if(widget!=null){widgets.Remove(old);widgets[WidgetKey(wp)]=widget;widget.RefreshDisplay();}
   Save();WarmHistories();
  });
 }
 void ReorderWatch(){
  ChooseAssets("مرتب‌سازی ارزها",prefs.Watch,1,null,ids=>{
   prefs.Watch=ids;
   if(!ids.Contains(selected.Id)){selected=FindAsset(ids[0]);generation++;}
   Save();Render();LoadSelected();WarmHistories();
  });
 }
 void ChooseAssets(string title,List<string> initial,int minimum,Func<List<string>,string> validate,Action<List<string>> apply){
  var win=new Window{Title=Appearance.L(title),Width=680,Height=560,MinWidth=560,MinHeight=400,
   WindowStartupLocation=WindowStartupLocation.CenterScreen,Background=Theme.B(Theme.Bg),Foreground=Theme.B(Theme.Text)};
  if(IsVisible)win.Owner=this;
  if(preview&&Left<-1000){win.WindowStartupLocation=WindowStartupLocation.Manual;win.Left=-12000;win.Top=-12000;}
  var frame=new DockPanel{Margin=new Thickness(18)};win.Content=frame;
  var heading=T(title,21,Theme.Text,true);heading.Margin=new Thickness(0,0,0,12);
  DockPanel.SetDock(heading,Dock.Top);frame.Children.Add(heading);
  var footer=Col();footer.Margin=new Thickness(0,10,0,0);DockPanel.SetDock(footer,Dock.Bottom);frame.Children.Add(footer);
  var error=T("",12,"#F07884");footer.Children.Add(error);
  var columns=new Grid();columns.ColumnDefinitions.Add(new ColumnDefinition());columns.ColumnDefinitions.Add(new ColumnDefinition());
  frame.Children.Add(columns);
 var available=new Grid();available.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});available.RowDefinitions.Add(new RowDefinition());
 available.Children.Add(T("دارایی‌های فهرست",15,Theme.Text,true));
  var checks=new Dictionary<string,CheckBox>();
  var ids=initial.Where(id=>FindAsset(id)!=null).Distinct().ToList();
  var choices=Col();var scroll=new ScrollViewer{Content=choices,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
 Grid.SetRow(scroll,1);available.Children.Add(scroll);columns.Children.Add(available);
  var ordered=Col();ordered.Margin=new Thickness(14,0,0,0);Grid.SetColumn(ordered,1);columns.Children.Add(ordered);
  ordered.Children.Add(T("دارایی‌های انتخاب‌شده",15,Theme.Text,true));
  var list=new ListBox{Background=Theme.B(Theme.Panel),Foreground=Theme.B(Theme.Text),BorderBrush=Theme.B(Theme.Border),
   MinHeight=120,Height=230,Margin=new Thickness(0,7,0,7)};
  ordered.Children.Add(list);
  Action<int> refresh=position=>{
   list.Items.Clear();
   foreach(string id in ids){var a=FindAsset(id);
    list.Items.Add(new ListBoxItem{Content=Appearance.L(a.Name)+"  ·  "+Appearance.Digits(a.Code),
     Tag=id,Foreground=Theme.B(Theme.Text),FlowDirection=Appearance.English?FlowDirection.LeftToRight:FlowDirection.RightToLeft});
   }
   if(ids.Count>0)list.SelectedIndex=Math.Max(0,Math.Min(position,ids.Count-1));
  };
  foreach(var a in assets){
   string id=a.Id;
   var cb=new CheckBox{Content=T(a.Name+"  ·  "+a.Code,13,Theme.Text),IsChecked=ids.Contains(id),
    Foreground=Theme.B(Theme.Text),FlowDirection=FlowDirection.LeftToRight,Margin=new Thickness(3,5,3,5)};
   cb.Checked+=(s,e)=>{if(!ids.Contains(id))ids.Add(id);refresh(ids.IndexOf(id));};
   cb.Unchecked+=(s,e)=>{ids.Remove(id);refresh(Math.Max(0,list.SelectedIndex));};
   checks[id]=cb;choices.Children.Add(cb);
  }
  var moves=Row();ordered.Children.Add(moves);
  Action<int> move=delta=>{
   int i=list.SelectedIndex,j=i+delta;if(i<0||j<0||j>=ids.Count)return;
   string id=ids[i];ids.RemoveAt(i);ids.Insert(j,id);refresh(j);
  };
  moves.Children.Add(Btn("↑ بالا",()=>move(-1)));moves.Children.Add(Btn("↓ پایین",()=>move(1)));
  refresh(0);
  var buttons=Row();footer.Children.Add(buttons);
  buttons.Children.Add(Btn("ذخیره",()=>{
   if(ids.Count<minimum){error.Text=Appearance.L(minimum==1?"انتخاب دست‌کم یک دارایی.":"انتخاب دست‌کم دو دارایی.");return;}
   var problem=validate==null?null:validate(ids);if(!String.IsNullOrEmpty(problem)){error.Text=Appearance.L(problem);return;}
   apply(ids.ToList());win.Close();
  },true));
  buttons.Children.Add(Btn("انصراف",()=>win.Close()));
  WindowFade.ShowDialog(win);
 }
 public void RestoreWidgets(bool startup){
 foreach(var w in prefs.Widgets.GroupBy(WidgetKey).Select(g=>g.First()).ToList())OpenWidget(w);
 foreach(var id in prefs.Taskbar.Distinct().ToList())OpenTaskbar(id);
 if(startup&&widgets.Count==0&&taskbars.Count==0)OpenWidget(selected.Id);
 if(startup)Hide();
 }
 void UpdateWidgets(){foreach(var w in widgets.Values.ToList())w.RefreshDisplay();foreach(var q in taskbars.Values.ToList())q.RefreshDisplay();}
 void Settings(){
 var win=new Window{Title=Appearance.L("تنظیمات چند"),Width=460,Height=650,MinHeight=420,Owner=this,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Theme.B(Theme.Bg),Foreground=Theme.B(Theme.Text)};
 var panel=Col();panel.Margin=new Thickness(22);var sc=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};win.Content=sc;
 panel.Children.Add(T("تنظیمات",25,Theme.Text,true));panel.Children.Add(T("نمایش و منابع نرخ",13,Theme.Muted));
 panel.Children.Add(T("پوسته",14,Theme.Text,true));
 panel.Children.Add(Btn("رنگ پیش‌فرض روند",()=>ConfigureTrend(null)));
 var themeChoice=new ComboBox{ItemsSource=new[]{Appearance.L("هماهنگ با ویندوز"),Appearance.L("تاریک"),Appearance.L("روشن")},SelectedIndex=prefs.ThemeMode=="dark"?1:prefs.ThemeMode=="light"?2:0,Margin=new Thickness(0,6,0,10)};panel.Children.Add(themeChoice);
 Appearance.StyleCombo(themeChoice);
 panel.Children.Add(T("زبان",14,Theme.Text,true));
 var languageChoice=new ComboBox{ItemsSource=new[]{"فارسی","English"},SelectedIndex=Appearance.English?1:0,Margin=new Thickness(0,6,0,10)};panel.Children.Add(languageChoice);
 Appearance.StyleCombo(languageChoice);
 var startup=new CheckBox{Content=Appearance.L("اجرای خودکار هنگام ورود به ویندوز"),IsChecked=preview?false:Startup.Enabled(),Foreground=Theme.B(Theme.Text),Margin=new Thickness(0,6,0,10)};panel.Children.Add(startup);
 panel.Children.Add(T("فاصلهٔ به‌روزرسانی",14,Theme.Text,true));
 int[] refreshValues={30,60,120,300,600};
 var refresh=new ComboBox{Margin=new Thickness(0,6,0,12),ItemsSource=refreshValues.Select(n=>Appearance.Digits(n.ToString(CultureInfo.InvariantCulture))).ToArray(),
  SelectedIndex=Math.Max(0,Array.IndexOf(refreshValues,prefs.Refresh))};panel.Children.Add(refresh);
 Appearance.StyleCombo(refresh);
 var alertsEnabled=new CheckBox{Content=Appearance.L("هشدار تغییر ناگهانی قیمت"),IsChecked=prefs.AlertsEnabled,
  Foreground=Theme.B(Theme.Text),Margin=new Thickness(0,6,0,8)};
 panel.Children.Add(alertsEnabled);
 panel.Children.Add(T("آستانه تغییر قیمت (درصد)",14,Theme.Text,true));
 var alertPercent=new TextBox{Text=Appearance.Number(prefs.AlertPercent.ToString("0.##",CultureInfo.InvariantCulture)),
  Margin=new Thickness(0,6,0,8),Padding=new Thickness(6),Background=Theme.B(Theme.Raised),Foreground=Theme.B(Theme.Text),BorderBrush=Theme.B(Theme.Border)};
 Appearance.LocalizeInput(alertPercent);panel.Children.Add(alertPercent);
 panel.Children.Add(T("بازه بررسی تغییر (دقیقه)",14,Theme.Text,true));
 int[] alertWindows={1,5,10,15,30,60};
 var alertWindow=new ComboBox{ItemsSource=alertWindows.Select(n=>Appearance.Digits(n.ToString(CultureInfo.InvariantCulture))).ToArray(),
  SelectedIndex=Math.Max(0,Array.IndexOf(alertWindows,prefs.AlertMinutes)),Margin=new Thickness(0,6,0,8)};
 Appearance.StyleCombo(alertWindow);panel.Children.Add(alertWindow);
 panel.Children.Add(T("برای بررسی هشدار، فاصله به‌روزرسانی در صورت نیاز کوتاه‌تر می‌شود.",11,Theme.Muted));
 panel.Children.Add(T("نرخ دستی تتر به تومان (اختیاری)",14,Theme.Text,true));
 panel.Children.Add(T("صفر یعنی دریافت خودکار از نوبیتکس.",11,Theme.Muted));
 var manual=new TextBox{Text=Appearance.Digits(prefs.ManualToman.ToString("0.########",CultureInfo.InvariantCulture)),Margin=new Thickness(0,6,0,12),Padding=new Thickness(6)};panel.Children.Add(manual);
 Appearance.LocalizeInput(manual);
 manual.Background=Theme.B(Theme.Raised);manual.Foreground=Theme.B(Theme.Text);manual.BorderBrush=Theme.B(Theme.Border);
 panel.Children.Add(T("دارایی‌های فهرست",17,Theme.Text,true));
 var filter=new TextBox{Margin=new Thickness(0,7,0,7),Padding=new Thickness(6),ToolTip=Appearance.L("جست‌وجوی نام یا نماد")};panel.Children.Add(filter);
 Appearance.LocalizeInput(filter);
 filter.Background=Theme.B(Theme.Raised);filter.Foreground=Theme.B(Theme.Text);filter.BorderBrush=Theme.B(Theme.Border);
 var checks=new Dictionary<string,CheckBox>();
 foreach(var a in assets){var cb=new CheckBox{Content=T(a.Name+"   ·   "+a.Code,13,Theme.Text),IsChecked=prefs.Watch.Contains(a.Id),FlowDirection=FlowDirection.LeftToRight,Foreground=Theme.B(Theme.Text),Margin=new Thickness(2,5,2,5)};checks[a.Id]=cb;panel.Children.Add(cb);}
 filter.TextChanged+=(s,e)=>{foreach(var a in assets)checks[a.Id].Visibility=Appearance.NormalizeDigits(a.Name+" "+Appearance.L(a.Name)+" "+a.Code).IndexOf(Appearance.NormalizeDigits(filter.Text),StringComparison.OrdinalIgnoreCase)>=0?Visibility.Visible:Visibility.Collapsed;};
 var error=T("",12,"#F07884");panel.Children.Add(error);
 var buttons=Row();buttons.Margin=new Thickness(0,12,0,0);
 buttons.Children.Add(Btn("ذخیره",()=>{
 double n;string v=manual.Text.Trim().Replace("٬","").Replace(",","").Replace("٫",".");for(int i=0;i<10;i++)v=v.Replace((char)('۰'+i),(char)('0'+i)).Replace((char)('٠'+i),(char)('0'+i));
 if(!Double.TryParse(v,NumberStyles.Float,CultureInfo.InvariantCulture,out n)||Double.IsNaN(n)||Double.IsInfinity(n)||n<0){error.Text=Appearance.L("نرخ دستی معتبر نیست.");return;}
 double threshold;string thresholdText=Appearance.NormalizeDigits(alertPercent.Text.Trim()).Replace("٫",".");
 if(!Double.TryParse(thresholdText,NumberStyles.Float,CultureInfo.InvariantCulture,out threshold)||Double.IsNaN(threshold)||Double.IsInfinity(threshold)||threshold<0.1||threshold>100){
  error.Text=Appearance.L("آستانه باید بین ۰٫۱ و ۱۰۰ درصد باشد.");return;
 }
 int windowMinutes=alertWindows[Math.Max(0,alertWindow.SelectedIndex)];
 var ids=assets.Where(a=>checks[a.Id].IsChecked==true).Select(a=>a.Id).ToList();if(ids.Count==0){error.Text=Appearance.L("حداقل یک دارایی انتخاب کنید.");return;}
 prefs.Watch=prefs.Watch.Where(ids.Contains).Concat(ids.Where(id=>!prefs.Watch.Contains(id))).ToList();
 prefs.Refresh=refresh.SelectedIndex>=0?refreshValues[refresh.SelectedIndex]:60;prefs.ManualToman=n;
 if(prefs.AlertsEnabled!=(alertsEnabled.IsChecked==true)||prefs.AlertPercent!=threshold||prefs.AlertMinutes!=windowMinutes)alertMonitor.Reset();
 prefs.AlertsEnabled=alertsEnabled.IsChecked==true;prefs.AlertPercent=threshold;prefs.AlertMinutes=windowMinutes;
 try{Startup.Set(startup.IsChecked==true);}catch(Exception){error.Text=Appearance.L("ذخیره اجرای خودکار ممکن نشد.");return;}
 prefs.ThemeMode=themeChoice.SelectedIndex==1?"dark":themeChoice.SelectedIndex==2?"light":"system";
 prefs.Language=languageChoice.SelectedIndex==1?"en":"fa";Appearance.Apply(prefs);prefs.Light=Theme.Light;
 BuildStyle();Save();SetTimer();
 if(!prefs.Watch.Contains(selected.Id)){selected=assets.First(a=>a.Id==prefs.Watch[0]);generation++;}
 win.Close();Render();if(!preview)RefreshData();
 },true));
 buttons.Children.Add(Btn("انصراف",()=>win.Close()));panel.Children.Add(buttons);WindowFade.ShowDialog(win);
 }
 void Demo(){
 var values=new Dictionary<string,double>{{"USD-IRT",286750},{"USDT-IRT",289000},{"BTC-IRT",14420001006},
  {"ETH-IRT",459000000},{"GOLD18",24670000},{"EUR",306816},{"GBP",366735},{"XAU",1059404266},
  {"BTC",14420001006},{"ETH",459000000},{"USDT",289000},{"AED",78000},{"TRY",6700}};
 for(int j=0;j<assets.Count;j++){
 var a=assets[j];double v;if(!values.TryGetValue(a.Id,out v))v=286750.0/(1+j*.12);
 a.Price=v;a.Change=(j%4==2?-1:1)*(0.4+j*.21);a.Source="دادهٔ نمونه";a.Updated=DateTime.Now;
 a.History=Enumerable.Range(0,80).Select(i=>new PointValue(DateTime.Now.AddDays(-30+30.0*i/79),v*(.93+.07*i/79+.012*Math.Sin(i*.31+j)+.006*Math.Sin(i*1.7)))).ToList();
 }
 }
}
public static class Program {
 [STAThread] public static void Main(string[] args){
 ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
 if(args.Length>1&&(args[0]=="--widget-snapshot"||args[0]=="--combined-snapshot")){
 var previewApp=new Application();var dashboard=new MainWindow(true,args.Contains("--english"));
 var a=dashboard.FindAsset("USD-IRT");a.Price=93000;a.Change=1.25;
 a.History=Enumerable.Range(0,60).Select(i=>new PointValue(DateTime.Now.AddHours(i-60),90000+i*50+500*Math.Sin(i*.3))).ToList();
 var wp=new WidgetPrefs{Id="USD-IRT",Opacity=1,Size=args.Contains("--small")?110:220};
 if(args[0]=="--combined-snapshot"){
  a.Price=287300;a.Change=-.76;
  var euro=dashboard.FindAsset("EUR");euro.Price=307700;euro.Change=-.76;
  var gold=dashboard.FindAsset("GOLD18");gold.Price=24670000;gold.Change=-1.1;
  wp.AssetIds=new List<string>{"USD-IRT","EUR","GOLD18"};wp.Size=300;
 }
 var widget=new SquareWidget(dashboard,wp);widget.ShowInTaskbar=false;widget.Left=-12000;widget.Top=-12000;
 widget.ContentRendered+=(s,e)=>widget.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>{
 try{var bmp=new RenderTargetBitmap((int)widget.ActualWidth,(int)widget.ActualHeight,96,96,PixelFormats.Pbgra32);bmp.Render(widget);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));using(var f=File.Create(args[1]))enc.Save(f);}
 finally{previewApp.Shutdown();}
 }));
 previewApp.Run(widget);return;
 }
 bool test=args.Contains("--demo")||args.Contains("--snapshot");
 bool owner;var mutex=new Mutex(true,@"Local\ChandDesktopV2",out owner);
 if(!owner&&!test){if(!args.Contains("--startup"))try{using(var signal=EventWaitHandle.OpenExisting(@"Local\ChandDesktopV2Open"))signal.Set();}catch{}mutex.Dispose();return;}
 var activation=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\ChandDesktopV2Open");
 var app=new Application();WindowFade.ConfigureResources(app);bool snapshot=args.Length>1&&args[0]=="--snapshot";bool demo=snapshot||(args.Length>0&&args[0]=="--demo");
 var win=new MainWindow(demo,args.Contains("--english"));
 var registration=ThreadPool.RegisterWaitForSingleObject(activation,(state,timeout)=>{if(!timeout)app.Dispatcher.BeginInvoke(new Action(()=>win.OpenDashboard()));},null,Timeout.Infinite,false);
 bool startup=args.Contains("--startup");
 if(!snapshot&&!demo){EventHandler restore=null;restore=(s,e)=>{win.ContentRendered-=restore;win.RestoreWidgets(startup);};win.ContentRendered+=restore;}
 if(snapshot){
 app.ShutdownMode=ShutdownMode.OnExplicitShutdown;win.ShowInTaskbar=false;win.Left=-12000;win.Top=-12000;
 win.ContentRendered+=(s,e)=>{win.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>{
 try{var bmp=new RenderTargetBitmap((int)win.ActualWidth,(int)win.ActualHeight,96,96,PixelFormats.Pbgra32);bmp.Render(win);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));using(var f=File.Create(args[1]))enc.Save(f);}finally{win.Close();app.Shutdown();}
 }));};
 }
 app.Run(win);registration.Unregister(null);activation.Dispose();if(owner)mutex.ReleaseMutex();mutex.Dispose();
 }
}
}





