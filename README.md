# Chand Desktop

**A customizable Windows 11 currency dashboard for prices in Toman.**

![Windows](https://img.shields.io/badge/Windows-11-0078D4?logo=windows11&logoColor=white)
![Version](https://img.shields.io/badge/version-1.0-35C978)
![License](https://img.shields.io/badge/license-MIT-blue)

Chand Desktop brings currency quotes, historical charts and movable desktop widgets together in a native WPF application. The interface supports English and Persian, including Solar Hijri dates.

> Screenshots use sample data. Market quotes depend on external providers and internet access.

![Dashboard with currency charts and watchlist](docs/screenshots/01-dashboard.jpg)

## Features

- **Toman pricing** — Track US dollars, euros, other currencies, cryptocurrencies and gold. Global quotes are converted using a Toman reference rate.
- **Watchlist** — Search, select and reorder square asset cards. A translucent preview shows the drop location while dragging.
- **Historical charts** — Switch time ranges, inspect points with the pointer and view the corresponding price and date. Charts have a static neon style.
- **Desktop widgets** — Create individual or combined square widgets. Drag to move, resize from the edges, adjust opacity and snap neighboring widgets into alignment.
- **Notification area** — Show a currency symbol beside the Windows clock, with colors based on the configured trend direction. Windows controls whether icons appear in the overflow area.
- **Price alerts** — Receive Windows notifications for sudden changes. The default is 2% over 5 minutes, with configurable thresholds and a recent-alerts view.
- **Appearance** — Follow the Windows theme or select light or dark mode. Switch between Persian and English, with localized digits and dates.
- **Startup** — Optionally start when you sign in to Windows. Quotes refresh on launch and at the configured interval.

## Screenshots

| Settings and alerts | Trend colors |
| --- | --- |
| ![Settings and alert thresholds](docs/screenshots/02-settings.jpg) | ![Trend color settings](docs/screenshots/03-trend-colors.jpg) |

| Combined widget editor | Asset ordering |
| --- | --- |
| ![Combined widget editor](docs/screenshots/04-combined-editor.jpg) | ![Reorder assets](docs/screenshots/06-reorder-assets.jpg) |

| Single widget | Combined widget |
| --- | --- |
| ![Single floating widget](docs/screenshots/07-floating-widget.png) | ![Combined floating widget](docs/screenshots/08-combined-widget.png) |

<details>
<summary>Watchlist selection</summary>

![Watchlist settings](docs/screenshots/05-watchlist-settings.jpg)
</details>

## Build and install

Requirements are Windows 11, PowerShell and the 64-bit .NET Framework C# compiler included with .NET Framework 4.x.

From the repository directory:

```powershell
.\Build.ps1
```

The build produces `artifacts\ChandDesktop.exe` and `artifacts\ChandDesktop-Setup.exe`. Run the setup program to install for the current Windows user. The installer can create a desktop shortcut and enable startup at sign-in. Close a running copy of Chand Desktop before installing over it.

The installer is not code-signed. You can build from source if you prefer to inspect the code before running it.

## Tests

```powershell
.\Test.ps1
.\Test.ps1 -Network
```

The first command runs local smoke tests for alerts, widget sizing, dashboard interactions and history loading. The optional network test queries the configured rate providers and reports available quotes.

## Data and limitations

Rates and history come from external services including NerkhAra, Nobitex, Frankfurter, CoinGecko and fallback reference-rate providers. Availability, update frequency and coverage vary. Some values are estimates converted from another quote; the source is shown in the market view. A price alert needs at least two observations within its time window. A change of source resets the comparison baseline. Windows notification settings can suppress alerts.

This project is an independent desktop application inspired by currency widgets. It is not affiliated with chand.app or the data providers. It is for information only.

## Project layout

```text
src/                WPF application, widgets, data providers and installer
tests/              Smoke tests and optional live-rate check
docs/screenshots/   Sample screenshots
Build.ps1           Build the application and installer
Test.ps1            Run smoke tests
```

## فارسی

چند دسکتاپ یک برنامهٔ بومی ویندوز ۱۱ برای نمایش نرخ ارز، رمزارز و طلا به تومان است. ویجت‌های تکی و ترکیبی، نمودار تاریخچه، مرتب‌سازی کارت‌ها، آیکون کنار ساعت و هشدار تغییر ناگهانی قیمت دارد. زبان فارسی و انگلیسی، تاریخ شمسی و میلادی و پوستهٔ روشن و تاریک قابل انتخاب هستند.

برای ساخت، در پوشهٔ پروژه `.\Build.ps1` را اجرا کنید. نصب‌کننده در پوشهٔ `artifacts` ساخته می‌شود. هشدار پیش‌فرض تغییر ۲ درصدی در ۵ دقیقه است و از تنظیمات تغییر می‌کند. نرخ‌ها به دسترسی و تازگی منابع بیرونی وابسته‌اند.

## License

Released under the [MIT License](LICENSE).
