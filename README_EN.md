<div align="center">

<img src="docs/images/penguin.jpg" width="120" alt="HOW 2 DJ">

# HOW 2 DJ

**A companion widget for Serato DJ · desktop floating window**

Next track? Take a quick look.

[中文](README.md) | [English](README_EN.md)

![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11-0078D4)
![.NET](https://img.shields.io/badge/.NET-Framework%204.8-512BD4)
![Serato](https://img.shields.io/badge/Serato%20DJ-Lite%20%2F%20Pro-FF7644)
![License](https://img.shields.io/badge/license-MIT-green)

</div>

![HOW 2 DJ promo overview](docs/promo/en/00-overview.png)

## What is it

HOW 2 DJ is a standalone floating window for Windows — **not a Serato plugin**. It reads Serato DJ's local library and history database (`master.sqlite`) and shows the current track, past transitions and next-track suggestions while you play.

No plugin to install, no library to import, and no changes to your Serato files. Works with both **Serato DJ Lite and Serato DJ Pro** on Windows 10/11 x64.

## Features

- **Now playing**: detects the current (or last) track automatically, with cover art, BPM, key and style; works with two decks.
- **Previous / next**: finds what was played before and after a given track in Serato's history, with older/later occurrence navigation.
- **Frequent transitions**: tracks that usually follow this one, with the transition count.
- **New tracks**: recently added library tracks, optionally filtered by style.
- **Next track**: ranked by BPM closeness, Camelot key compatibility and your own transition habits.
- **Long time no play**: tracks you haven't played in a while.
- **Search**: search by title, artist or album and press Enter; return to the live set or go back to search results.
- **Mix memory**: remembers when you mixed into the next track and shows the last cue-in point.
- **Same style**: one-click filter; right-click any track to set its style manually.
- **Desktop penguin**: double-click “HOW 2 DJ” at the top-left to collapse the window into a 92×92 round penguin; double-click the penguin to expand, drag to move.
- **Two themes**: dark and cream-paper light theme, remembered between sessions.
- **Chinese / English**: switch the interface language in Settings → Language; both screenshots and promo cards come in two languages.
- **Settings**: change the Serato library path, change where the history/settings file is stored, switch themes, switch language, open About.
- **Window**: borderless rounded window, resize from edges/corners, remembered position and size, optional always-on-top.

## Screenshots

| Dark theme | Cream-paper theme |
|:---:|:---:|
| <img src="docs/images/en/app-dark.png" width="330"> | <img src="docs/images/en/app-light.png" width="330"> |
| Search | Settings |
| <img src="docs/images/en/search.png" width="330"> | <img src="docs/images/en/settings.png" width="330"> |
| Next-track suggestions | About |
| <img src="docs/images/en/app-next.png" width="330"> | <img src="docs/images/en/about.png" width="330"> |

Chinese screenshots are in [`docs/images/`](docs/images/) and [`README.md`](README.md); switch the app language in **Settings → Language**.

## Quick start

1. Open Serato DJ Lite or Serato DJ Pro once so a library and history exist.
2. Download and double-click [`release/HOW2DJ.exe`](release/HOW2DJ.exe) (no installer).
3. Play a track in Serato; the widget follows automatically.

**Requirements**

- Windows 10/11 x64
- .NET Framework 4.8 (included with Windows 10/11)
- A Serato DJ library file, `master.sqlite`

On first launch the app looks for `%LOCALAPPDATA%\Serato\Library\master.sqlite` automatically. If it isn't found or you want another library, use **Settings → Serato library location → Change…**. Serato DJ Pro and Lite share the same library for the same Windows user.

## Where data is stored

| Item | Default location | Notes |
|---|---|---|
| Serato library | `%LOCALAPPDATA%\Serato\Library\master.sqlite` | Auto-detected; the app only **reads** it |
| Mix history / settings | `%LOCALAPPDATA%\SeratoBuddy\state.json` | Mix memory, style overrides, window position/size, theme, library path |
| Cover art | Not stored | Read from embedded ID3v2 `APIC` / FLAC `PICTURE` data |

You can move `state.json` to another folder via **Settings → Mix history data → Change location…**. A `location.txt` in the original folder remembers the new location; click “Restore default” to move it back.

The app has no network features and uploads nothing. Your Serato database is opened read-only.

## Build from source

Requirements: Windows 10/11 x64 and .NET Framework 4.8 (`csc.exe` is included with Windows).

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
powershell -ExecutionPolicy Bypass -File .\make-icon.ps1   # optional: regenerate app.ico from penguin.jpg
```

The build produces `HOW2DJ.exe`.

## Repository layout

```text
HOW2DJ/
├─ BuddyCore.cs       data layer: Serato DB/history, recommendations, cover art, search, state
├─ BuddyApp.cs        UI layer: floating window, previous/next, search, penguin mode, themes
├─ penguin.jpg        penguin image (embedded into the exe at build time)
├─ app.ico            application icon
├─ build.ps1          build script
├─ make-icon.ps1      icon generator
├─ release/
│  └─ HOW2DJ.exe      prebuilt executable
├─ docs/
│  ├─ images/         app screenshots (Chinese); images/en/ for English
│  ├─ promo/          promo cards (1080×1350, Chinese); promo/en/ for English
│  └─ PROMO_COPY.md   bilingual promo copy
├─ README.md
├─ README_EN.md
└─ LICENSE
```

## Notes & limitations

- This is an unofficial project and is not affiliated with Serato. Serato and Serato DJ are trademarks of Serato.
- Only the newer `master.sqlite` library format is supported (Serato DJ 4.x/5.x and current Lite). Very old Serato DJ Pro 3.x used `_Serato_\database V2` and is not supported.
- The previous/next order is derived approximately from `history_entry.end_time`; transitions observed live are more accurate.
- Style is classified by local rules: manual override > file `genre` tag > built-in artist map > default Hip-Hop/Rap. This is not audio analysis or AI.
- Windows only. The app polls the database once per second and refreshes the list only when the track or data changes.
- Audio paths are resolved from the drive records in the database. If files are moved or drive letters change, a placeholder note may be shown, but recommendations still work.
- The library path, history data location and theme can all be changed in Settings.

## Promo images & copy

| | |
|:---:|:---:|
| <img src="docs/promo/en/01-cover.png" width="300"> | <img src="docs/promo/en/02-prev-next.png" width="300"> |
| <img src="docs/promo/en/03-recommend.png" width="300"> | <img src="docs/promo/en/04-search.png" width="300"> |
| <img src="docs/promo/en/05-theme-penguin.png" width="300"> | <img src="docs/promo/en/06-how-to.png" width="300"> |

Six English 1080×1350 cards plus an overview are in [`docs/promo/en/`](docs/promo/en/); the Chinese versions are in [`docs/promo/`](docs/promo/). Ready-to-use titles, body copy and tags are in [`docs/PROMO_COPY.md`](docs/PROMO_COPY.md).

## Credits & feedback

- Maker: **阿伟**
- Feedback: **weijun8421**

## License

[MIT](LICENSE)
