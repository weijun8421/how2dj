<div align="center">

<img src="docs/images/penguin.jpg" width="110" alt="HOW 2 DJ">

# HOW 2 DJ

**Serato DJ / Rekordbox transition companion · Native Windows + macOS app**

Next track? Take a quick look.

[Website](https://weijun8421.github.io/how2dj/) · [Download v2.0](https://github.com/weijun8421/how2dj/releases/tag/v2.0) · [macOS guide](macos/README_MACOS.md) · [中文](README.md)

![Windows](https://img.shields.io/badge/Windows%2010%2F11-x64-0078D4)
![macOS](https://img.shields.io/badge/macOS%2014%2B-Apple%20Silicon-000000)
![Serato](https://img.shields.io/badge/Serato-DJ%20Lite%20%2F%20Pro-FF7644)
![Rekordbox](https://img.shields.io/badge/Rekordbox-6%20%2F%207%20(Windows)-0066CC)
![License](https://img.shields.io/badge/license-MIT-green)

</div>

![HOW 2 DJ v2.0 Windows + macOS overview](docs/promo/macos/00-overview.png)

## Download

| Platform | File | Requirements |
|---|---|---|
| Windows | [HOW2DJ-v2.0.exe](https://github.com/weijun8421/how2dj/releases/latest/download/HOW2DJ-v2.0.exe) | Windows 10/11 x64, built-in .NET Framework 4.8 |
| Windows portable | [HOW2DJ-v2.0-portable.zip](https://github.com/weijun8421/how2dj/releases/latest/download/HOW2DJ-v2.0-portable.zip) | App and documentation |
| macOS | [HOW2DJ-v2.0-macOS-arm64.dmg](https://github.com/weijun8421/how2dj/releases/latest/download/HOW2DJ-v2.0-macOS-arm64.dmg) | macOS 14+ Apple Silicon, native SwiftUI |

Windows and macOS share the same **v2.0** version, cloud account, settings and public Sets. The app is free and open source; cloud login is optional.

## Features

- **Live mix context**: current / last track, artwork, BPM, key, style, previous and next tracks.
- **Recommendations**: next track, frequent transitions, new tracks and long-unplayed tracks using BPM, Camelot harmony and personal history.
- **Search and discovery**: search by title, artist or album; same-style filtering and manual style overrides.
- **Set Studio**: arrange track order, add from the library, set play seconds per track, timeline and countdown.
- **Optional cloud account**: settings upload / download, personal mix history upload / download, cross-user recommendations and public Sets.
- **Native desktop experience**: midnight blue and cream themes, Chinese / English, always-on-top, remembered window size, macOS Keychain and About window.

## Platform support

| | Windows | macOS |
|---|---|---|
| UI | Native WinForms | Native SwiftUI |
| Libraries | Serato `master.sqlite` + Rekordbox `master.db` | Serato `master.sqlite` |
| Live state | Serato / Rekordbox | Serato |
| Library access | Read-only | Read-only; WAL and immutable fallback |
| Sets, recommendations, themes, search | Yes | Yes |
| Settings, mix history, cloud recommendations, public Sets | Yes | Yes |

The macOS version currently supports Serato only. See [`macos/README_MACOS.md`](macos/README_MACOS.md) for details.

## macOS demo

![HOW 2 DJ macOS feature demo](docs/media/how2dj-macos-demo.gif)

More macOS promo images are available in [`docs/promo/macos/`](docs/promo/macos/).

## Data and privacy

- Serato and Rekordbox libraries are opened read-only and are never modified.
- Local history, Sets, themes and settings live in a local `state.json`.
- Cloud login is optional. Raw personal play events are readable only by their owner; other users receive anonymous aggregate recommendations.
- macOS cloud tokens are stored in the system Keychain.

## Build from source

### Windows

```powershell
cd windows
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

The output is `windows\HOW2DJ.exe`.

### macOS

```bash
./macos/scripts/build-dmg.sh
open macos/dist/HOW2DJ-macOS-$(uname -m).dmg
swift test --package-path macos --disable-sandbox
```

## Repository layout

```text
windows/            Windows source, build scripts, icon and guides
macos/              native macOS SwiftUI source, tests and DMG scripts
release/            unified release files (Windows exe and macOS dmg)
supabase/           database schema, RLS policies and RPC functions
docs/               project website, screenshots, promo images and animation
README.md           Chinese README
README_EN.md        English README
```

## Links

- [Project website](https://weijun8421.github.io/how2dj/)
- [GitHub Releases](https://github.com/weijun8421/how2dj/releases)
- [Issues](https://github.com/weijun8421/how2dj/issues)
- [MIT License](LICENSE)

This is an unofficial project and is not affiliated with Serato or AlphaTheta / Pioneer DJ.
