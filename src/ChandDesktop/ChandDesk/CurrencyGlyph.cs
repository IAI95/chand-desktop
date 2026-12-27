using System.Collections.Generic;

namespace ChandDesk;

public static class CurrencyGlyph
{
	private static readonly Dictionary<string, string> glyphs = new Dictionary<string, string>
	{
		{ "USD", "$" },
		{ "EUR", "€" },
		{ "GBP", "£" },
		{ "JPY", "¥" },
		{ "CNY", "¥" },
		{ "CAD", "C$" },
		{ "AUD", "A$" },
		{ "INR", "₹" },
		{ "TRY", "₺" },
		{ "KRW", "₩" },
		{ "RUB", "₽" },
		{ "UAH", "₴" },
		{ "PLN", "zł" },
		{ "THB", "฿" },
		{ "PHP", "₱" },
		{ "VND", "₫" },
		{ "BDT", "৳" },
		{ "ILS", "₪" },
		{ "NGN", "₦" },
		{ "NZD", "NZ$" },
		{ "HKD", "HK$" },
		{ "SGD", "S$" },
		{ "MXN", "MX$" },
		{ "BRL", "R$" },
		{ "AED", "د.إ" },
		{ "SAR", "ر.س" },
		{ "CHF", "Fr" },
		{ "SEK", "kr" },
		{ "NOK", "kr" },
		{ "DKK", "kr" },
		{ "CZK", "Kč" },
		{ "HUF", "Ft" },
		{ "RON", "lei" },
		{ "ZAR", "R" },
		{ "IDR", "Rp" },
		{ "MYR", "RM" },
		{ "PKR", "₨" },
		{ "EGP", "E£" },
		{ "QAR", "ر.ق" },
		{ "KWD", "د.ك" },
		{ "OMR", "ر.ع." },
		{ "BHD", "د.ب" },
		{ "IQD", "ع.د" },
		{ "AFN", "؋" },
		{ "AMD", "֏" },
		{ "GEL", "₾" },
		{ "AZN", "₼" },
		{ "KZT", "₸" },
		{ "TWD", "NT$" },
		{ "BTC", "₿" },
		{ "ETH", "Ξ" },
		{ "USDT", "₮" },
		{ "XAU", "Au" },
		{ "GRAM", "g" }
	};

	public static string For(string code, string fallback)
	{
		string text;
		if (!glyphs.TryGetValue(code, out var value))
		{
			text = code;
			if (text == null)
			{
				text = fallback;
				if (text == null)
				{
					return "?";
				}
			}
		}
		else
		{
			text = value;
		}
		return text;
	}
}
