using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace ChandDesk;

public static class Data
{
	private sealed class Reference
	{
		public List<PointValue> Local = new List<PointValue>();

		public List<PointValue> Peg = new List<PointValue>();
	}

	private sealed class ReferenceEntry
	{
		public DateTime Created = DateTime.UtcNow;

		public Task<Reference> Task;
	}

	private static readonly HttpClient http = new HttpClient
	{
		Timeout = TimeSpan.FromSeconds(18.0)
	};

	private static readonly JavaScriptSerializer json = new JavaScriptSerializer
	{
		MaxJsonLength = 33554432
	};

	public static string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ChandDesk");

	private static readonly object referenceLock = new object();

	private static readonly Dictionary<int, ReferenceEntry> references = new Dictionary<int, ReferenceEntry>();

	public static object Read(string s)
	{
		JavaScriptSerializer javaScriptSerializer = new JavaScriptSerializer();
		javaScriptSerializer.MaxJsonLength = 33554432;
		return javaScriptSerializer.DeserializeObject(s);
	}

	public static Dictionary<string, object> Dict(object x)
	{
		return (x as Dictionary<string, object>) ?? new Dictionary<string, object>();
	}

	public static object Get(object x, string key)
	{
		if (!Dict(x).TryGetValue(key, out var value))
		{
			return null;
		}
		return value;
	}

	public static double Num(object x)
	{
		if (x == null || !double.TryParse(Convert.ToString(x, CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			return double.NaN;
		}
		return result;
	}

	public static object[] Arr(object x)
	{
		return (x as object[]) ?? new object[0];
	}

	public static async Task<object> Fetch(string url)
	{
		return Read(await http.GetStringAsync(url));
	}

	public static Prefs Load()
	{
		try
		{
			return json.Deserialize<Prefs>(File.ReadAllText(Path.Combine(Folder, "settings.json"))) ?? new Prefs();
		}
		catch
		{
			return new Prefs();
		}
	}

	public static void Save(Prefs p)
	{
		Directory.CreateDirectory(Folder);
		File.WriteAllText(Path.Combine(Folder, "settings.json"), json.Serialize(p));
	}

	public static List<Asset> Catalog()
	{
		List<Asset> list = new List<Asset>();
		list.Add(new Asset("USDT-IRT", "تتر", "USDT", "تومان", "local", "#26A17B", "₮"));
		list.Add(new Asset("BTC-IRT", "بیت\u200cکوین", "BTC", "تومان", "local", "#F7931A", "₿"));
		list.Add(new Asset("ETH-IRT", "اتریوم", "ETH", "تومان", "local", "#6979D5", "Ξ"));
		list.Add(new Asset("GOLD18", "طلای ۱۸ عیار (گرم)", "GRAM", "تومان", "iran", "#D7A928", "g"));
		list.Add(new Asset("EUR", "یورو", "EUR", "USD", "fx", "#5268D8", "€"));
		list.Add(new Asset("GBP", "پوند انگلیس", "GBP", "USD", "fx", "#7658B7", "£"));
		list.Add(new Asset("AED", "درهم امارات", "AED", "USD", "fx", "#268A91", "د"));
		list.Add(new Asset("TRY", "لیر ترکیه", "TRY", "USD", "fx", "#D94B52", "₺"));
		list.Add(new Asset("JPY", "ین ژاپن", "JPY", "USD", "fx", "#C84B69", "¥"));
		list.Add(new Asset("CAD", "دلار کانادا", "CAD", "USD", "fx", "#D34F4F", "C$"));
		list.Add(new Asset("CHF", "فرانک سوئیس", "CHF", "USD", "fx", "#A64D63", "Fr"));
		list.Add(new Asset("CNY", "یوان چین", "CNY", "USD", "fx", "#CF6650", "¥"));
		list.Add(new Asset("AUD", "دلار استرالیا", "AUD", "USD", "fx", "#5376B8", "A$"));
		list.Add(new Asset("INR", "روپیه هند", "INR", "USD", "fx", "#E28A35", "₹"));
		list.Add(new Asset("SAR", "ریال عربستان", "SAR", "USD", "fx", "#438B64", "ر"));
		list.Add(new Asset("XAU", "اونس طلا", "XAU", "USD", "gold", "#C69A38", "Au"));
		list.Add(new Asset("BTC", "بیت\u200cکوین", "BTC", "USD", "crypto", "#F7931A", "₿"));
		list.Add(new Asset("ETH", "اتریوم", "ETH", "USD", "crypto", "#6979D5", "Ξ"));
		list.Add(new Asset("SOL", "سولانا", "SOL", "USD", "crypto", "#815ACB", "◎"));
		list.Add(new Asset("USDT", "تتر", "USDT", "USD", "crypto", "#26A17B", "₮"));
		list.Add(new Asset("XRP", "ریپل", "XRP", "USD", "crypto", "#718096", "X"));
		list.Add(new Asset("USD-IRT", "دلار آمریکا", "USD", "تومان", "usdlocal", "#397B64", "$"));
		List<Asset> list2 = list;
		string[][] array = new string[35][]
		{
			new string[2] { "KRW", "وون کره" },
			new string[2] { "HKD", "دلار هنگ\u200cکنگ" },
			new string[2] { "NZD", "دلار نیوزیلند" },
			new string[2] { "SGD", "دلار سنگاپور" },
			new string[2] { "SEK", "کرون سوئد" },
			new string[2] { "NOK", "کرون نروژ" },
			new string[2] { "DKK", "کرون دانمارک" },
			new string[2] { "PLN", "زلوتی لهستان" },
			new string[2] { "CZK", "کرون چک" },
			new string[2] { "HUF", "فورینت مجارستان" },
			new string[2] { "RON", "لئوی رومانی" },
			new string[2] { "BRL", "رئال برزیل" },
			new string[2] { "MXN", "پزوی مکزیک" },
			new string[2] { "ZAR", "رند آفریقای جنوبی" },
			new string[2] { "THB", "بات تایلند" },
			new string[2] { "IDR", "روپیه اندونزی" },
			new string[2] { "MYR", "رینگیت مالزی" },
			new string[2] { "PHP", "پزوی فیلیپین" },
			new string[2] { "VND", "دونگ ویتنام" },
			new string[2] { "PKR", "روپیه پاکستان" },
			new string[2] { "BDT", "تاکای بنگلادش" },
			new string[2] { "EGP", "پوند مصر" },
			new string[2] { "QAR", "ریال قطر" },
			new string[2] { "KWD", "دینار کویت" },
			new string[2] { "OMR", "ریال عمان" },
			new string[2] { "BHD", "دینار بحرین" },
			new string[2] { "IQD", "دینار عراق" },
			new string[2] { "AFN", "افغانی" },
			new string[2] { "AMD", "درام ارمنستان" },
			new string[2] { "GEL", "لاری گرجستان" },
			new string[2] { "AZN", "منات آذربایجان" },
			new string[2] { "RUB", "روبل روسیه" },
			new string[2] { "UAH", "گریونای اوکراین" },
			new string[2] { "KZT", "تنگه قزاقستان" },
			new string[2] { "TWD", "دلار تایوان" }
		};
		string[][] array2 = array;
		foreach (string[] array3 in array2)
		{
			list2.Add(new Asset(array3[0], array3[1], array3[0], "تومان", "fx", "#5268D8", array3[0]));
		}
		foreach (Asset item in list2)
		{
			item.Symbol = CurrencyGlyph.For(item.Code, item.Symbol);
		}
		return list2;
	}

	private static void Set(Asset a, double price, double? change, string source, DateTime time)
	{
		if (!double.IsNaN(price) && !double.IsInfinity(price) && !(price <= 0.0))
		{
			a.Price = price;
			a.Change = change;
			a.Source = source;
			a.Updated = time;
		}
	}

	private static void CopyQuote(Asset target, Asset source)
	{
		target.Price = source.Price;
		target.Change = source.Change;
		target.Source = source.Source;
		target.Updated = source.Updated;
		target.Conversion = source.Conversion;
		target.Unit = "تومان";
		TrendStyle.UpdateFromHistory(target);
	}

	public static async Task Refresh(List<Asset> assets, Prefs prefs, Action progress = null)
	{
		List<Asset> target = assets;
		assets = Catalog();
		foreach (Asset asset4 in assets)
		{
			asset4.Unit = "تومان";
		}
		List<Asset> iran = Catalog();
		Task iranTask = IranianMarket(iran);
		Task localTask = Local(assets);
		List<Task> tasks = new List<Task>
		{
			Fx(assets),
			localTask,
			Crypto(assets),
			Gold(assets)
		};
		Dictionary<string, Asset> targetById = target.ToDictionary((Asset asset4) => asset4.Id);
		await iranTask;
		List<Asset> direct = iran.Where((Asset asset4) => asset4.Price.HasValue && asset4.Source == "NerkhAra (nerkhara.com) · IRT").ToList();
		foreach (Asset item in direct)
		{
			CopyQuote(targetById[item.Id], item);
		}
		if (direct.Count > 0)
		{
			progress?.Invoke();
		}
		await localTask;
		List<Asset> localQuotes = assets.Where((Asset asset4) => asset4.Kind == "local" && asset4.Price.HasValue).ToList();
		if (prefs.ManualToman > 0.0)
		{
			Asset a = assets.First((Asset asset4) => asset4.Id == "USDT-IRT");
			Set(a, prefs.ManualToman, null, "نرخ دستی", DateTime.Now);
			localQuotes = assets.Where((Asset asset4) => asset4.Kind == "local" && asset4.Price.HasValue).ToList();
		}
		foreach (Asset a2 in localQuotes)
		{
			if (!direct.Any((Asset d) => d.Id == a2.Id))
			{
				CopyQuote(targetById[a2.Id], a2);
			}
		}
		if (localQuotes.Count > 0)
		{
			progress?.Invoke();
		}
		await Task.WhenAll(tasks);
		Dictionary<string, Asset> freshById = assets.ToDictionary((Asset asset4) => asset4.Id);
		foreach (Asset item2 in direct)
		{
			CopyQuote(freshById[item2.Id], item2);
		}
		if (prefs.ManualToman > 0.0)
		{
			Asset a3 = assets.First((Asset x) => x.Id == "USDT-IRT");
			Set(a3, prefs.ManualToman, null, "نرخ دستی", DateTime.Now);
		}
		Asset local = assets.First((Asset x) => x.Id == "USDT-IRT");
		Asset tether = assets.First((Asset x) => x.Id == "USDT");
		Asset usd = assets.First((Asset x) => x.Id == "USD-IRT");
		if (!local.Price.HasValue && usd.Price.HasValue)
		{
			double num = (tether.Price.HasValue ? tether.Price.Value : 1.0);
			Set(local, usd.Price.Value * num, usd.Change, "برآورد از دلار · تبدیل با تتر", usd.Updated ?? DateTime.Now);
		}
		foreach (Asset item3 in iran.Where((Asset asset4) => asset4.Price.HasValue && (asset4.Unit == "USD" || asset4.Unit == "USDT") && asset4.Source.StartsWith("NerkhAra", StringComparison.Ordinal)))
		{
			Asset asset = freshById[item3.Id];
			if (!asset.Price.HasValue)
			{
				double num2 = (tether.Price.HasValue ? tether.Price.Value : 1.0);
				if (asset.Kind == "local" && local.Price.HasValue)
				{
					double num3 = ((item3.Unit == "USDT") ? local.Price.Value : (local.Price.Value / num2));
					Set(asset, item3.Price.Value * num3, null, "NerkhAra (nerkhara.com) · " + item3.Unit + " · تبدیل به تومان", item3.Updated ?? DateTime.Now);
				}
				else if (asset.Kind == "gold" || asset.Kind == "crypto")
				{
					Set(asset, item3.Price.Value * ((item3.Unit == "USDT") ? num2 : 1.0), null, "NerkhAra (nerkhara.com) · USD", item3.Updated ?? DateTime.Now);
				}
			}
		}
		if (local.Price.HasValue)
		{
			double num4 = (tether.Price.HasValue ? tether.Price.Value : 1.0);
			usd.Conversion = 1.0 / num4;
			if (usd.Source != "NerkhAra (nerkhara.com) · IRT")
			{
				Set(usd, local.Price.Value / num4, local.Change, "برآورد از تتر", local.Updated ?? DateTime.Now);
			}
		}
		if (local.Price.HasValue)
		{
			double num5 = (tether.Price.HasValue ? tether.Price.Value : 1.0);
			foreach (Asset item4 in assets.Where((Asset x) => (x.Kind == "fx" || x.Kind == "crypto" || x.Kind == "gold") && x.Source != "NerkhAra (nerkhara.com) · IRT"))
			{
				item4.Conversion = local.Price.Value / num5;
				if (item4.Price.HasValue)
				{
					item4.Price = item4.Price.Value * item4.Conversion;
					item4.Unit = "تومان";
					item4.Source += " · تبدیل با تتر";
					if (item4.Change.HasValue && local.Change.HasValue && tether.Change.HasValue && tether.Change.Value > -100.0)
					{
						item4.Change = ((1.0 + item4.Change.Value / 100.0) * (1.0 + local.Change.Value / 100.0) / (1.0 + tether.Change.Value / 100.0) - 1.0) * 100.0;
					}
					else
					{
						item4.Change = null;
					}
				}
			}
		}
		else
		{
			foreach (Asset item5 in assets.Where((Asset x) => (x.Kind == "fx" || x.Kind == "crypto" || x.Kind == "gold") && x.Source != "NerkhAra (nerkhara.com) · IRT"))
			{
				item5.Price = null;
				item5.Change = null;
				item5.Source = "نرخ مبنای تومان در دسترس نیست";
				item5.Conversion = 0.0;
			}
		}
		string[] array = new string[3] { "BTC", "ETH", "USDT" };
		foreach (string code in array)
		{
			List<Asset> source = assets;
			Func<Asset, bool> predicate = (Asset asset4) => asset4.Id == code;
			Asset asset2 = source.First(predicate);
			Asset asset3 = assets.First((Asset asset4) => asset4.Id == code + "-IRT");
			if (!asset2.Price.HasValue && asset3.Price.HasValue)
			{
				CopyQuote(asset2, asset3);
				asset2.Source += " · برآورد از بازار محلی";
			}
		}
		Dictionary<string, Asset> fresh = assets.ToDictionary((Asset asset4) => asset4.Id);
		foreach (Asset item6 in target)
		{
			Asset source2 = fresh[item6.Id];
			CopyQuote(item6, source2);
			if (!item6.Price.HasValue || (prefs.ManualToman > 0.0 && (item6.Id == "USDT-IRT" || item6.Id == "USD-IRT")))
			{
				item6.History.Clear();
			}
		}
	}

	private static async Task Fx(List<Asset> list)
	{
		HashSet<string> got = new HashSet<string>();
		try
		{
			object j = await FetchQuick("https://api.frankfurter.dev/v1/latest?base=USD");
			object rates = Get(j, "rates");
			object date = Get(j, "date");
			DateTime t = DateTime.Now;
			if (DateTime.TryParse(Convert.ToString(date), out var parsed))
			{
				t = parsed;
			}
			foreach (Asset item in list.Where((Asset x) => x.Kind == "fx"))
			{
				double num = Num(Get(rates, item.Code));
				if (num > 0.0)
				{
					Set(item, 1.0 / num, null, "Frankfurter · " + date, t);
					got.Add(item.Id);
				}
			}
		}
		catch
		{
		}
		try
		{
			List<Asset> missing = list.Where((Asset a) => a.Kind == "fx" && !got.Contains(a.Id)).ToList();
			if (missing.Count == 0)
			{
				return;
			}
			object rates2 = Get(await FetchQuick("https://open.er-api.com/v6/latest/USD"), "rates");
			foreach (Asset item2 in missing)
			{
				double num2 = Num(Get(rates2, item2.Code));
				if (num2 > 0.0)
				{
					Set(item2, 1.0 / num2, null, "ExchangeRate-API · reference", DateTime.Now);
					got.Add(item2.Code);
				}
			}
		}
		catch
		{
		}
		try
		{
			List<Asset> missing2 = list.Where((Asset x) => x.Kind == "fx" && !got.Contains(x.Code)).ToList();
			if (missing2.Count == 0)
			{
				return;
			}
			object rates3 = Get(await FetchQuick("https://cdn.jsdelivr.net/npm/@fawazahmed0/currency-api@latest/v1/currencies/usd.json"), "usd");
			foreach (Asset item3 in missing2)
			{
				double num3 = Num(Get(rates3, item3.Code.ToLowerInvariant()));
				if (num3 > 0.0)
				{
					Set(item3, 1.0 / num3, null, "Currency API · reference", DateTime.Now);
				}
			}
		}
		catch
		{
		}
	}

	private static string IranId(Asset a)
	{
		if (a.Id == "GOLD18")
		{
			return "gold-18k";
		}
		if (a.Id == "XAU")
		{
			return "xau";
		}
		if (a.Kind == "local")
		{
			return a.Code.ToLowerInvariant();
		}
		if (a.Kind == "crypto")
		{
			return a.Code.ToLowerInvariant();
		}
		if (!(a.Kind == "usdlocal"))
		{
			if (!(a.Kind == "fx"))
			{
				return null;
			}
			return a.Code.ToLowerInvariant();
		}
		return "usd";
	}

	private static DateTime ParseUtc(string value)
	{
		if (DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var result))
		{
			return result;
		}
		return DateTime.MinValue;
	}

	private static async Task IranianMarket(List<Asset> list)
	{
		int num = default(int);
		_ = num;
		_ = 0;
		try
		{
			object[] array = Arr(Get(await FetchQuick("https://nerkhara.com/api/v1/latest.json"), "items"));
			foreach (object x in array)
			{
				string id = Convert.ToString(Get(x, "id"));
				Asset asset = list.FirstOrDefault((Asset a) => IranId(a) == id);
				if (asset == null)
				{
					continue;
				}
				string text = Convert.ToString(Get(x, "unit"));
				double num2 = Num(Get(x, "price"));
				if (num2 <= 0.0 || double.IsNaN(num2) || Convert.ToString(Get(x, "stale")) == "True")
				{
					continue;
				}
				bool flag = text == "IRT" || text == "toman";
				if (flag || ((text == "USD" || text == "USDT") && (asset.Kind == "local" || asset.Kind == "gold" || asset.Kind == "crypto")))
				{
					double num3 = Num(Get(x, "change_pct"));
					DateTime dateTime = ParseUtc(Convert.ToString(Get(x, "updated_utc")));
					Set(asset, num2, double.IsNaN(num3) ? ((double?)null) : new double?(num3), "NerkhAra (nerkhara.com) · " + (flag ? "IRT" : text), (dateTime == DateTime.MinValue) ? DateTime.Now : dateTime.ToLocalTime());
					if (!flag)
					{
						asset.Unit = text;
					}
				}
			}
		}
		catch
		{
		}
	}

	public static List<PointValue> ParseIranHistory(object data, DateTime start, DateTime end)
	{
		List<PointValue> list = new List<PointValue>();
		object[] array = Arr(Get(data, "points"));
		foreach (object x in array)
		{
			object[] array2 = Arr(x);
			if (array2.Length < 2)
			{
				continue;
			}
			double num = Num(array2[1]);
			if (num > 0.0 && DateTime.TryParseExact(Convert.ToString(array2[0]), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var result))
			{
				DateTime dateTime = result.ToLocalTime();
				if (dateTime >= start.ToLocalTime().Date && dateTime <= end.ToLocalTime().AddDays(1.0))
				{
					list.Add(new PointValue(dateTime, num));
				}
			}
		}
		return list.OrderBy((PointValue p) => p.Time).ToList();
	}

	private static async Task<List<PointValue>> IranianHistory(string id, DateTime start, DateTime end)
	{
		int num = default(int);
		_ = num;
		_ = 0;
		try
		{
			return ParseIranHistory(await FetchQuick("https://nerkhara.com/api/v1/history/" + Uri.EscapeDataString(id) + ".json"), start, end);
		}
		catch
		{
			return new List<PointValue>();
		}
	}

	public static List<PointValue> ParsePriceDbHistory(object data, DateTime start, DateTime end)
	{
		object[] array = Arr(data);
		if (array.Length == 0)
		{
			array = Arr(Get(data, "result"));
		}
		if (array.Length == 1 && Get(array[0], "result") != null)
		{
			array = Arr(Get(array[0], "result"));
		}
		List<PointValue> list = new List<PointValue>();
		object[] array2 = array;
		foreach (object x in array2)
		{
			double num = Num(Get(x, "price")) / 10.0;
			DateTime dateTime = ParseUtc(Convert.ToString(Get(x, "time")));
			if (num > 0.0 && dateTime != DateTime.MinValue && dateTime.Date >= start.ToUniversalTime().Date && dateTime.Date <= end.ToUniversalTime().Date)
			{
				list.Add(new PointValue(dateTime.ToLocalTime(), num));
			}
		}
		return list.OrderBy((PointValue p) => p.Time).ToList();
	}

	private static async Task<List<PointValue>> PriceDbHistory(string id, DateTime start, DateTime end)
	{
		int num = default(int);
		_ = num;
		_ = 0;
		try
		{
			string from = start.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
			string to = end.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
			return ParsePriceDbHistory(await FetchQuick("https://api.priceto.day/v1/history/irr/" + id + "?from=" + from + "&to=" + to), start, end);
		}
		catch
		{
			return new List<PointValue>();
		}
	}

	private static async Task Local(List<Asset> list)
	{
		int num = default(int);
		_ = num;
		_ = 0;
		try
		{
			object stats = Get(await Fetch("https://apiv2.nobitex.ir/market/stats?srcCurrency=usdt,btc,eth&dstCurrency=rls"), "stats");
			foreach (Asset item in list.Where((Asset asset) => asset.Kind == "local"))
			{
				string text = item.Code.ToLowerInvariant();
				object x = Get(stats, text + "-rls") ?? Get(stats, text + "-irt");
				double num2 = Num(Get(x, "latest"));
				if (num2 <= 0.0 || double.IsNaN(num2))
				{
					num2 = Num(Get(x, "lastTradePrice"));
				}
				double num3 = Num(Get(x, "dayChange"));
				Set(item, num2 / 10.0, double.IsNaN(num3) ? ((double?)null) : new double?(num3), "Nobitex · IRT", DateTime.Now);
			}
		}
		catch
		{
		}
	}

	private static async Task Crypto(List<Asset> list)
	{
		HashSet<string> got = new HashSet<string>();
		try
		{
			Dictionary<string, string> ids = new Dictionary<string, string>
			{
				{ "BTC", "bitcoin" },
				{ "ETH", "ethereum" },
				{ "SOL", "solana" },
				{ "USDT", "tether" },
				{ "XRP", "ripple" }
			};
			object j = await Fetch("https://api.coingecko.com/api/v3/simple/price?ids=bitcoin,ethereum,solana,tether,ripple&vs_currencies=usd&include_24hr_change=true");
			foreach (Asset item in list.Where((Asset asset) => asset.Kind == "crypto"))
			{
				object x = Get(j, ids[item.Code]);
				double num = Num(Get(x, "usd"));
				double num2 = Num(Get(x, "usd_24h_change"));
				Set(item, num, double.IsNaN(num2) ? ((double?)null) : new double?(num2), "CoinGecko", DateTime.Now);
				if (num > 0.0)
				{
					got.Add(item.Id);
				}
			}
		}
		catch
		{
		}
		List<Asset> missing = list.Where((Asset a) => a.Kind == "crypto" && !got.Contains(a.Id)).ToList();
		await Task.WhenAll(((IEnumerable<Asset>)missing).Select((Func<Asset, Task>)async delegate(Asset a)
		{
			int num3 = default(int);
			_ = num3;
			_ = 0;
			try
			{
				double p = Num(Get(Get(await Fetch("https://api.coinbase.com/v2/prices/" + a.Code + "-USD/spot"), "data"), "amount"));
				Set(a, p, null, "Coinbase spot", DateTime.Now);
			}
			catch
			{
			}
		}));
	}

	private static async Task Gold(List<Asset> list)
	{
		bool got = false;
		try
		{
			double p = Num(Get(await Fetch("https://api.gold-api.com/price/XAU"), "price"));
			Set(list.First((Asset x) => x.Id == "XAU"), p, null, "Gold API · XAU", DateTime.Now);
			got = p > 0.0;
		}
		catch
		{
		}
		Asset a = list.First((Asset x) => x.Id == "XAU");
		if (got)
		{
			return;
		}
		try
		{
			object r = Arr(Get(Get(await Fetch("https://query1.finance.yahoo.com/v8/finance/chart/XAUUSD%3DX?range=1d&interval=5m"), "chart"), "result")).FirstOrDefault();
			object meta = Get(r, "meta");
			Set(a, Num(Get(meta, "regularMarketPrice")), null, "Yahoo Finance · XAU", DateTime.Now);
		}
		catch
		{
		}
	}

	private static async Task<object> FetchQuick(string url)
	{
		using CancellationTokenSource timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8.0));
		using HttpResponseMessage response = await http.GetAsync(url, timeout.Token);
		response.EnsureSuccessStatusCode();
		return Read(await response.Content.ReadAsStringAsync());
	}

	public static List<PointValue> ParseLocalCandles(object json, DateTime start, DateTime end)
	{
		List<PointValue> list = new List<PointValue>();
		object[] array = Arr(Get(json, "t"));
		object[] array2 = Arr(Get(json, "c"));
		long num = (long)(start.ToUniversalTime() - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
		long num2 = (long)(end.ToUniversalTime() - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
		for (int i = 0; i < Math.Min(array.Length, array2.Length); i++)
		{
			double num3 = Num(array2[i]) / 10.0;
			double num4 = Num(array[i]);
			if (num3 > 0.0 && !double.IsNaN(num4) && num4 >= (double)num && num4 <= (double)num2)
			{
				list.Add(new PointValue(new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(num4).ToLocalTime(), num3));
			}
		}
		return list;
	}

	private static async Task<List<PointValue>> LocalHistory(string symbol, DateTime start, DateTime end, int days)
	{
		List<PointValue> points = new List<PointValue>();
		long from = (long)(start - new DateTime(1970, 1, 1)).TotalSeconds;
		long to = (long)(end - new DateTime(1970, 1, 1)).TotalSeconds;
		string resolution = ((days <= 1) ? "60" : ((days <= 7) ? "60" : ((days <= 30) ? "240" : ((days <= 90) ? "720" : ((days <= 365) ? "D" : "3D")))));
		foreach (string candidate in new[] { "apiv2.nobitex.ir", "api.nobitex.ir" })
		{
			try
			{
				for (int page = 1; page <= 10; page++)
				{
					object j = await FetchQuick("https://" + candidate + "/market/udf/history?symbol=" + symbol + "&resolution=" + resolution + "&from=" + from + "&to=" + to + "&page=" + page);
					object[] ts = Arr(Get(j, "t"));
					object[] cs = Arr(Get(j, "c"));
					if (ts.Length != 0 && cs.Length != 0)
					{
						int before = points.Count;
						points.AddRange(ParseLocalCandles(j, start, end));
						if (ts.Length < 500 || points.Count == before)
						{
							break;
						}
						continue;
					}
					break;
				}
			}
			catch
			{
			}
			if (points.Count >= 2)
			{
				break;
			}
		}
		if (points.Count < 2)
		{
			try
			{
				object[] array2 = Arr(Get(await FetchQuick("https://apiv2.nobitex.ir/v2/trades/" + symbol), "trades"));
				foreach (object x in array2)
				{
					double num3 = Num(Get(x, "price")) / 10.0;
					double num4 = Num(Get(x, "time"));
					if (num4 > 100000000000.0)
					{
						num4 /= 1000.0;
					}
					if (num3 > 0.0 && !double.IsNaN(num4) && num4 >= (double)from && num4 <= (double)to)
					{
						points.Add(new PointValue(new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(num4).ToLocalTime(), num3));
					}
				}
			}
			catch
			{
			}
		}
		return (from p in points
			group p by p.Time into g
			select g.Last() into p
			orderby p.Time
			select p).ToList();
	}

	private static Task<Reference> HistoricalReference(int days)
	{
		lock (referenceLock)
		{
			if (references.TryGetValue(days, out var value) && DateTime.UtcNow - value.Created < TimeSpan.FromMinutes(5.0))
			{
				return value.Task;
			}
			value = new ReferenceEntry();
			value.Task = FetchReference(days);
			references[days] = value;
			return value.Task;
		}
	}

	private static async Task<Reference> FetchReference(int days)
	{
		Reference r = new Reference();
		DateTime end = DateTime.UtcNow;
		DateTime start = end.AddDays(-days);
		Task<List<PointValue>> local = LocalHistory("USDTIRT", start, end, days);
		Task<List<PointValue>> peg = HistoricalPeg(days);
		try
		{
			r.Local = await local;
		}
		catch
		{
		}
		try
		{
			r.Peg = await peg;
		}
		catch
		{
		}
		return r;
	}

	private static async Task<List<PointValue>> HistoricalPeg(int days)
	{
		List<PointValue> points = new List<PointValue>();
		if (days <= 365)
		{
			try
			{
				object[] array = Arr(Get(await FetchQuick("https://api.coingecko.com/api/v3/coins/tether/market_chart?vs_currency=usd&days=" + days), "prices"));
				foreach (object x in array)
				{
					object[] array2 = Arr(x);
					if (array2.Length >= 2)
					{
						double num = Num(array2[0]);
						double num2 = Num(array2[1]);
						if (num2 > 0.0 && !double.IsNaN(num))
						{
							points.Add(new PointValue(new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMilliseconds(num).ToLocalTime(), num2));
						}
					}
				}
			}
			catch
			{
			}
		}
		if (points.Count < 2)
		{
			try
			{
				string range = ((days <= 7) ? "5d" : ((days <= 30) ? "1mo" : ((days <= 90) ? "3mo" : ((days <= 365) ? "1y" : ((days <= 1825) ? "5y" : ((days <= 3650) ? "10y" : "max"))))));
				string interval = ((days <= 7) ? "1h" : ((days <= 365) ? "1d" : "1wk"));
				object r = Arr(Get(Get(await FetchQuick("https://query1.finance.yahoo.com/v8/finance/chart/USDT-USD?range=" + range + "&interval=" + interval), "chart"), "result")).FirstOrDefault();
				object[] ts = Arr(Get(r, "timestamp"));
				object q = Arr(Get(Get(r, "indicators"), "quote")).FirstOrDefault();
				object[] cs = Arr(Get(q, "close"));
				points.Clear();
				for (int j = 0; j < Math.Min(ts.Length, cs.Length); j++)
				{
					double num3 = Num(ts[j]);
					double num4 = Num(cs[j]);
					if (num4 > 0.0 && !double.IsNaN(num3))
					{
						points.Add(new PointValue(new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(num3).ToLocalTime(), num4));
					}
				}
			}
			catch
			{
			}
		}
		return points.OrderBy((PointValue p) => p.Time).ToList();
	}

	public static async Task<List<PointValue>> History(Asset a, string period)
	{
		List<PointValue> result = new List<PointValue>();
		int days = period switch
		{
			"10Y" => 3650,
			"5Y" => 1825,
			"1Y" => 365,
			"3M" => 90,
			"1M" => 30,
			"1W" => 7,
			"1D" => 1,
			_ => 10000,
		};
		DateTime end = DateTime.UtcNow;
		DateTime start = end.AddDays(-days);
		a.HistoryProvider = "";
		a.HistoryAssumedPeg = false;
		if (a.Kind == "fx" || a.Kind == "usdlocal" || a.Kind == "iran")
		{
			string id = IranId(a);
			switch (id)
			{
			case "usd":
			case "eur":
			case "gbp":
			{
				List<PointValue> direct = await PriceDbHistory(id, start, end);
				if (direct.Count > 0)
				{
					a.HistoryProvider = "PriceDB / TGJU (priceto.day)";
					return direct;
				}
				break;
			}
			}
			List<PointValue> iran = await IranianHistory(IranId(a), start, end);
			if (iran.Count > 0)
			{
				a.HistoryProvider = "NerkhAra";
				return iran;
			}
		}
		if (a.Id == "USDT")
		{
			return await LocalHistory("USDTIRT", start, end, days);
		}
		if (a.Kind == "crypto" && (a.Code == "SOL" || a.Code == "XRP"))
		{
			List<PointValue> local = await LocalHistory(a.Code + "IRT", start, end, days);
			if (local.Count >= 2)
			{
				a.HistoryProvider = "Nobitex · IRT";
				return local;
			}
		}
		try
		{
			if (a.Kind == "local")
			{
				string symbol = a.Code + "IRT";
				result = await LocalHistory(symbol, start, end, days);
			}
			else if (!(a.Kind == "usdlocal"))
			{
				if (a.Kind == "fx")
				{
					if (days > 1)
					{
						foreach (KeyValuePair<string, object> item in from keyValuePair in Dict(Get(await Fetch("https://api.frankfurter.dev/v1/" + start.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ".." + end.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "?base=USD&symbols=" + a.Code), "rates"))
							orderby keyValuePair.Key
							select keyValuePair)
						{
							double num = Num(Get(item.Value, a.Code));
							if (num > 0.0 && DateTime.TryParseExact(item.Key, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var result2))
							{
								result.Add(new PointValue(result2.ToLocalTime(), 1.0 / num));
							}
						}
					}
				}
				else if (a.Kind == "crypto")
				{
					if (days > 365)
					{
						return result;
					}
					Dictionary<string, string> ids = new Dictionary<string, string>
					{
						{ "BTC", "bitcoin" },
						{ "ETH", "ethereum" },
						{ "SOL", "solana" },
						{ "USDT", "tether" },
						{ "XRP", "ripple" }
					};
					object[] array = Arr(Get(await Fetch("https://api.coingecko.com/api/v3/coins/" + ids[a.Code] + "/market_chart?vs_currency=usd&days=" + days), "prices"));
					foreach (object x in array)
					{
						object[] array2 = Arr(x);
						if (array2.Length >= 2)
						{
							double num3 = Num(array2[0]);
							double num4 = Num(array2[1]);
							if (num4 > 0.0 && !double.IsNaN(num3))
							{
								result.Add(new PointValue(new DateTime(1970, 1, 1).AddMilliseconds(num3).ToLocalTime(), num4));
							}
						}
					}
					if (1 == 0)
					{
					}
				}
				else if (a.Kind == "gold")
				{
					string range = days switch
					{
						3650 => "10y",
						1825 => "5y",
						365 => "1y",
						90 => "3mo",
						30 => "1mo",
						7 => "5d",
						1 => "1d",
						_ => "max",
					};
					string interval = ((days == 1) ? "5m" : ((days <= 365) ? "1d" : "1wk"));
					object r = Arr(Get(Get(await Fetch("https://query1.finance.yahoo.com/v8/finance/chart/XAUUSD%3DX?range=" + range + "&interval=" + interval), "chart"), "result")).FirstOrDefault();
					object[] ts = Arr(Get(r, "timestamp"));
					object q = Arr(Get(Get(r, "indicators"), "quote")).FirstOrDefault();
					object[] cs = Arr(Get(q, "close"));
					for (int num5 = 0; num5 < Math.Min(ts.Length, cs.Length); num5++)
					{
						double num6 = Num(cs[num5]);
						double num7 = Num(ts[num5]);
						if (num6 > 0.0 && !double.IsNaN(num7))
						{
							result.Add(new PointValue(new DateTime(1970, 1, 1).AddSeconds(num7).ToLocalTime(), num6));
						}
					}
				}
			}
		}
		catch
		{
		}
		if (a.Kind == "fx" && result.Count < 2)
		{
			try
			{
				string range2 = ((days <= 1) ? "5d" : ((days <= 7) ? "1mo" : ((days <= 30) ? "3mo" : ((days <= 90) ? "6mo" : ((days <= 365) ? "1y" : ((days <= 1825) ? "5y" : ((days <= 3650) ? "10y" : "max")))))));
				string interval2 = ((days <= 1) ? "1h" : "1d");
				object r2 = Arr(Get(Get(await Fetch("https://query1.finance.yahoo.com/v8/finance/chart/USD" + a.Code + "%3DX?range=" + range2 + "&interval=" + interval2), "chart"), "result")).FirstOrDefault();
				object[] ts2 = Arr(Get(r2, "timestamp"));
				object q2 = Arr(Get(Get(r2, "indicators"), "quote")).FirstOrDefault();
				object[] cs2 = Arr(Get(q2, "close"));
				result.Clear();
				for (int num8 = 0; num8 < Math.Min(ts2.Length, cs2.Length); num8++)
				{
					double num9 = Num(cs2[num8]);
					double num10 = Num(ts2[num8]);
					if (num9 > 0.0 && !double.IsNaN(num10))
					{
						result.Add(new PointValue(new DateTime(1970, 1, 1).AddSeconds(num10).ToLocalTime(), 1.0 / num9));
					}
				}
				result = result.Where((PointValue p) => p.Time >= start.ToLocalTime()).ToList();
			}
			catch
			{
			}
		}
		if (a.Kind == "local" || a.Kind == "iran")
		{
			return result;
		}
		if (a.Kind == "fx" || a.Kind == "crypto" || a.Kind == "gold" || a.Kind == "usdlocal")
		{
			if (result.Count < 2 && a.Kind != "usdlocal")
			{
				return new List<PointValue>();
			}
			Reference reference = await HistoricalReference(days);
			a.HistoryAssumedPeg = reference.Peg.Count == 0;
			if (a.Kind == "fx" || a.Kind == "usdlocal")
			{
				a.HistoryProvider = "USD reference + USDT/IRT";
			}
			if (a.Kind == "usdlocal")
			{
				result = reference.Local.Select((PointValue p) => new PointValue(p.Time, 1.0)).ToList();
			}
			return HistoricalFx.Convert(tolerance: (days <= 7) ? TimeSpan.FromHours(2.0) : ((days <= 30) ? TimeSpan.FromHours(5.0) : ((days <= 365) ? TimeSpan.FromHours(27.0) : TimeSpan.FromDays(4.0))), usd: result, local: reference.Local, peg: reference.Peg);
		}
		return result;
	}
}
