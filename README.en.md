[简体中文](README.md) · [繁體中文](README.zh-Hant.md) · [English](README.en.md)

[Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3846377586) · [GitHub](https://github.com/IEmaster/CigaretteTelephone) · [Latest download](https://github.com/IEmaster/CigaretteTelephone/releases/latest)

![cover](docs/cover-landscape.png)

# Tobacco, One Call 1.4.1

**Updated for game version 1.0.1.5**

The mod no longer waits for Unity to load the language at startup. Auto updates the text once the game's language is ready. Manual language choices work independently. Existing saves keep your unlocks, items and pending orders.

Unlock suppliers at Wilde, place a phone order, then receive it through the native counter trade the next day.

Getting started
Subscribe, enable and restart when prompted. Open the Tobacco, One Call tab at Wilde. Buy the Tobacco License, then unlock each supplier separately. The license and each route have a base cost of 1,000 credits; native difficulty and Wilde favor deductions apply.

- Tobacco License: a 2×2 tobacco neon sign is delivered to your own counter.
- Tobacco Bureau · 0316: 640 credits per carton, containing 10 native Hemingway packs—80% of the base pack price ×10.
- Counterfeit Dealer · 1124: starts at 320 credits per carton of 10 packs. Every 10 cartons actually purchased reduces future prices by 10, to a minimum of 200.

Each route grants its own native-layout business card and quick-dial contact. If your counter is full, the reward is retained and retried on loading or opening the shop.

Ordering and delivery

- Phone either supplier and choose 1 or 5 cartons. No custom-quantity form. Payment is not taken when ordering; the confirmed unit price is locked.
- The courier takes priority over ordinary customers the next day. Orders placed after closing still arrive the next morning.
- Select the cartons on the customer's side of the counter and use the native purchase button. Native controls deduct money and transfer ownership.
- Orders that do not fit are restocked in batches. Only completed purchases count. Unreceived cartons remain pending; dismissing the courier schedules the remainder for another day.
- Unpaid cartons cannot be opened. Double-click a purchased carton to unseal it and remove individual packs. It cannot be refilled or resealed.
- Carton windows use native positioning: first opened near the click, then restored to the item's remembered position. Positions, seal state and remaining contents survive saving/loading.

Counterfeit packs and the neon sign
Counterfeit packs use the native Hemingway item and saved authenticity/inspection mechanics. Their security pattern differs from genuine packs. The discounted price depends on cartons actually paid for, not simply ordered or placed on the counter.

Place the sign in a display case. It uses the ordinary native sign's 75% candidate chance to attract tobacco shoppers, subject to daily visitor limits. Duplicate tobacco signs do not stack; signs in storage or on the sales counter do not attract shoppers.

Languages and saves
Simplified Chinese, Traditional Chinese and English. Language defaults to the game; choose a language explicitly in this mod's settings in the game Modding menu. Changes apply immediately and update existing mod items. Other languages fall back to English. The Workshop cover is Chinese/English bilingual.

Stable mod/item IDs and per-save orders are preserved. Existing 9999 contacts belonging to this mod migrate to 0316. Unrelated contacts are not overwritten. No AI, network permission or companion mod is required.

## Installation from GitHub

Download the release ZIP and extract its contents into `Probably Stolen/Mods/CigaretteTelephone/` so that `manifest.xml` and the DLL are directly inside that folder. Enable the mod in game and restart when prompted. Use either Workshop or manual installation to avoid duplicate copies.

## Build and test

Requires Windows, PowerShell, Visual Studio Build Tools with the C# compiler, and your own game installation. Game, Unity and Harmony assemblies are referenced from the game and are not redistributed.

```powershell
.\build.ps1 -GamePath "D:\SteamLibrary\steamapps\common\Probably Stolen" -Tests
```

You may pass `-CompilerPath` explicitly. The script builds `package/`, runs the native permission scanner and optional boundary simulations, then creates `dist/CigaretteTelephone-1.4.1.zip`. The tests do not automate the game UI.

## Layout and translations

- `src/`: mod sources, including generated localization.
- `package/`: installable mod, textures, manifest and native localization CSV files.
- `tests/`: boundary simulations and native IL/serialization contracts.
- `localization/strings.json`: translation source for Simplified Chinese, Traditional Chinese and English.

After editing translations, run `python tools/generate-localization.py`, then rebuild. Keep mod and item IDs unchanged for save compatibility.

## Cover and gallery

The main cover is 16:9 landscape. The original square artwork remains in the Workshop gallery.

[Original square artwork](https://raw.githubusercontent.com/IEmaster/CigaretteTelephone/main/docs/cover.png)
