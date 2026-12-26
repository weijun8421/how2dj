<div align="center">

<img src="docs/images/penguin.jpg" width="120" alt="HOW 2 DJ">

# HOW 2 DJ

**A companion widget for Serato DJ / Rekordbox · desktop floating window**

Next track? Take a quick look.

[Homepage](https://weijun8421.github.io/how2dj/) | [中文](README.md) | [English](README_EN.md)

![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11-0078D4)
![macOS](https://img.shields.io/badge/macOS%2014%2B-native-000000)
![.NET](https://img.shields.io/badge/.NET-Framework%204.8-512BD4)
![Serato](https://img.shields.io/badge/Serato%20DJ-Lite%20%2F%20Pro-FF7644)
![Rekordbox](https://img.shields.io/badge/Rekordbox-6%20%2F%207-0066CC)
![License](https://img.shields.io/badge/license-MIT-green)

</div>

![HOW 2 DJ promo overview](docs/promo/en/00-overview.png)

## What's new in v2.0

![HOW 2 DJ v2.0: suggestions, Set studio and cloud sharing](docs/promo/08-v2.0-overview.png)

- **Optional cloud account**: sign up, verify your email, sign in and out; back up appearance and library preferences and upload your own transition history.
- **Crowd-based next-track suggestions**: see what other DJs actually mix into after a track, how many DJs do it and their average cue-in time. Tracks missing from your local library are clearly marked.
- **Set studio**: create and name sets, add the current track or search your library, reorder tracks and set the planned play time for each one.
- **Live set timeline**: once a set starts, see every planned cut time plus the current track, next track, countdown and overall progress.
- **Publish and import sets**: publish your sets publicly, preview other DJs' sets with style, duration and planned cuts, then import a copy locally.
- **Redesigned interface**: midnight-blue dark theme with an azure accent, warm cream-paper light theme, vector settings icon, separate hover/pressed states and a purpose-built Set workspace.
- **Separate sign-in and registration flows**: sign-in only asks for email and password; password confirmation appears only while creating an account.
- **More reliable Serato tracking**: read-only `immutable` fallback when WAL sidecars are absent, plus Windows audio-session detection so pause falls back to Last played and resume returns to Now playing.
- **Immediate local mix memory**: a new transition appears in Frequent and next-track scoring without waiting for Serato to finalise the history row.

![v2.0 Set studio](docs/promo/09-v2.0-set.png)

![v2.0 cloud and public sets](docs/promo/10-v2.0-cloud.png)

<details>
<summary>v1.1: Serato / Rekordbox dual source</summary>

![HOW 2 DJ v1.1: Serato / Rekordbox dual source](docs/promo/07-v1.1-rekordbox.png)

</details>

## What is it

HOW 2 DJ is a standalone floating window for Windows — **not a plugin**, and no extra library needs to be installed. It supports **Serato DJ Lite / Pro** and **Rekordbox 6 / 7**, showing the current track, past transitions and next-track suggestions while you play.

Serato data is read from `master.sqlite`; Rekordbox data is read from `master.db` (SQLCipher-encrypted, opened read-only through Rekordbox's own `sqlite3.dll`). Live "now playing" for Rekordbox comes from the Rekordbox window's accessibility tree. Both databases are opened read-only. Windows 10/11 x64.

## Features

- **Now playing**: detects the current (or last) track automatically, with cover art, BPM, key and style; works with two decks, for both Serato and Rekordbox.
- **Previous / next**: finds what was played before and after a given track in Serato / Rekordbox history, with older/later occurrence navigation.
- **Frequent transitions**: tracks that usually follow this one, with the transition count.
- **New tracks**: recently added library tracks, optionally filtered by style.
- **Next track**: ranked by BPM closeness (same-range tempos before half/double-time matches), Camelot key compatibility and your own transition habits.
- **Long time no play**: tracks you haven't played in a while.
- **Search**: search by title, artist or album and press Enter; return to the live set or go back to search results.
- **Mix memory**: remembers when you mixed into the next track and shows the last cue-in point.
- **Same style**: one-click filter; right-click any track to set its style manually.
- **Desktop penguin**: double-click “HOW 2 DJ” at the top-left to collapse the window into a 92×92 round penguin; double-click the penguin to expand, drag to move.
- **Two themes**: dark and cream-paper light theme, remembered between sessions.
- **Chinese / English**: switch the interface language in Settings → Language; both screenshots and promo cards come in two languages.
- **Source**: auto-detects the running app, or pick Serato / Rekordbox manually in Settings; the library path can also be changed.
- **Settings**: switch the data source, change the library path, change where the history/settings file is stored, switch themes, switch language, open About.
- **Window**: borderless rounded window, resize from edges/corners, remembered position and size, optional always-on-top.
- **Cloud suggestions**: the Cloud tab aggregates real next-track choices from other users, including DJ count and average cue-in time.
- **Set management**: create, rename or delete sets; add the current track or search the library; reorder or remove tracks; edit planned play time; start and stop a set.
- **Public sets**: browse, preview and import shared sets, or publish and update your own.
- **Optional sync**: every local feature works without an account. Signing in is only needed for cloud backup, recommendations and sharing.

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

1. Open Serato DJ Lite / Pro or Rekordbox 6 / 7 once so a library exists.
2. Download and double-click [`release/HOW2DJ.exe`](release/HOW2DJ.exe) (no installer), or grab `HOW2DJ-v2.0.exe` from [GitHub Releases](https://github.com/weijun8421/how2dj/releases/latest).
3. Play a track in the app; the widget follows automatically. The app picks the running app in the background; if both are open, choose **Settings → Source** manually.

**Requirements**

- Windows 10/11 x64
- .NET Framework 4.8 (included with Windows 10/11)
- A Serato DJ library file (`master.sqlite`) **or** a Rekordbox 6/7 library (`master.db`)

On first launch the app looks for `%LOCALAPPDATA%\Serato\Library\master.sqlite` automatically. If it isn't found or you want another library, use **Settings → Library location → Change…**. Serato DJ Pro and Lite share the same library for the same Windows user.

Rekordbox's library lives at `%APPDATA%\Pioneer\rekordbox\master.db` (the actual path is read from `options.json`). Live playback data comes from the Rekordbox window, so Rekordbox needs to be running. The library list only includes tracks imported into the Rekordbox collection; files merely browsed in a folder are not part of it.

Rekordbox writes a played track to `djmdHistory` / `djmdSongHistory` only after it has been loaded for about 60 seconds, and tracks played from a FOLDER are not written. That means **Previous / next** and **Frequent transitions** may appear with a delay and have no exact cue-in time. The live now-playing track is read from the UI and is not subject to this delay.

Rekordbox also does not write HISTORY at all in **EXPORT mode**. HOW 2 DJ therefore keeps locally observed track transitions as a fallback: Previous / next, Frequent transitions and the last cue point update immediately from what the app sees; once the official HISTORY arrives, the app uses it and de-duplicates the local entries.

Internally Serato and Rekordbox history are maintained separately: Serato reads only its own `history_entry`; Rekordbox reads `djmdHistory` plus its own locally observed sequence. Switching sources does not overwrite the other source's history, so library IDs and records are never mixed.

## Where data is stored

| Item | Default location | Notes |
|---|---|---|
| Serato library | `%LOCALAPPDATA%\Serato\Library\master.sqlite` | Auto-detected; the app only **reads** it |
| Rekordbox library | `%APPDATA%\Pioneer\rekordbox\master.db` (actual path from `options.json`) | SQLCipher-encrypted; opened read-only through Rekordbox's own `sqlite3.dll` |
| Rekordbox settings/mappings | `%APPDATA%\Pioneer\rekordbox6\` | Only used for locating data; never modified |
| Mix history / settings | `%LOCALAPPDATA%\SeratoBuddy\state.json` | Mix memory, style overrides, window position/size, theme, library path |
| Cover art | Not stored | Read from embedded ID3v2 `APIC` / FLAC `PICTURE` data |

You can move `state.json` to another folder via **Settings → Mix history data → Change location…**. A `location.txt` in the original folder remembers the new location; click “Restore default” to move it back.

The app has no network features and uploads nothing. Both Serato and Rekordbox databases are opened read-only. Rekordbox live detection relies on its accessibility tree — this is an unofficial integration and may need updating if Rekordbox changes its UI structure.

## Build from source

Requirements: Windows 10/11 x64 and .NET Framework 4.8 (`csc.exe` is included with Windows).

```powershell
cd windows
powershell -ExecutionPolicy Bypass -File .\build.ps1
powershell -ExecutionPolicy Bypass -File .\make-icon.ps1   # optional: regenerate app.ico from penguin.jpg
```

The build produces `windows\HOW2DJ.exe`.

## Repository layout

```text
HOW2DJ/
├─ windows/           Windows source (Serato + Rekordbox)
├─ macos/             native macOS SwiftUI adaptation (Serato only)
│  ├─ Package.swift   Swift Package / Xcode entry point
│  ├─ Sources/        app and core data layer
│  ├─ Tests/          core tests
│  ├─ scripts/        app / DMG packaging scripts
│  └─ README_MACOS.md macOS build and usage guide
├─ release/           unified release files (Windows exe and macOS dmg)
├─ supabase/          cloud schema, RLS and RPC functions
├─ docs/
│  ├─ images/         app screenshots (Chinese); images/en/ for English
│  ├─ promo/          promo cards (1080×1350, Chinese); promo/en/ for English
│  └─ PROMO_COPY.md   bilingual promo copy
├─ LICENSE
├─ README.md
└─ README_EN.md
```

## Notes & limitations

- This is an unofficial project and is not affiliated with Serato or AlphaTheta / Pioneer DJ. Serato, Serato DJ and rekordbox are trademarks of their respective owners.
- Only the newer `master.sqlite` library format is supported (Serato DJ 4.x/5.x and current Lite). Very old Serato DJ Pro 3.x used `_Serato_\database V2` and is not supported.
- Rekordbox 6 / 7 is supported (validated with 7.3.0). `master.db` is encrypted with SQLCipher, so the app relies on the `sqlite3.dll` installed with Rekordbox; without Rekordbox installed, its library cannot be read.
- The previous/next order is derived approximately from `history_entry.end_time`; transitions observed live are more accurate.
- For Rekordbox, Previous/next and Frequent transitions are derived from the HISTORY order, without exact cue-in times; live now-playing requires the Rekordbox window to be accessible.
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

Six English 1080×1350 cards plus an overview are in [`docs/promo/en/`](docs/promo/en/). The Chinese versions, including the v1.1 Rekordbox update card ([`07-v1.1-rekordbox.png`](docs/promo/07-v1.1-rekordbox.png)), are in [`docs/promo/`](docs/promo/). Ready-to-use titles, body copy and tags are in [`docs/PROMO_COPY.md`](docs/PROMO_COPY.md).

## Credits & feedback

- Producer: **阿伟**
- Feedback: **weijun8421**

## License

[MIT](LICENSE)
