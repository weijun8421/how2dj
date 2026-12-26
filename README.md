<div align="center">

<img src="docs/images/penguin.jpg" width="110" alt="HOW 2 DJ">

# HOW 2 DJ

**Serato DJ / Rekordbox 接歌助手 · Windows + macOS 原生版**

下一首接什么？先看一眼。

[项目主页](https://weijun8421.github.io/how2dj/) · [下载 v2.0](https://github.com/weijun8421/how2dj/releases/tag/v2.0) · [macOS 说明](macos/README_MACOS.md) · [English](README_EN.md)

![Windows](https://img.shields.io/badge/Windows%2010%2F11-x64-0078D4)
![macOS](https://img.shields.io/badge/macOS%2014%2B-Apple%20Silicon-000000)
![Serato](https://img.shields.io/badge/Serato-DJ%20Lite%20%2F%20Pro-FF7644)
![Rekordbox](https://img.shields.io/badge/Rekordbox-6%20%2F%207%20(Windows)-0066CC)
![License](https://img.shields.io/badge/license-MIT-green)

</div>

![HOW 2 DJ v2.0 Windows + macOS 总览](docs/promo/macos/00-overview.png)

## 下载

| 平台 | 文件 | 运行要求 |
|---|---|---|
| Windows | [HOW2DJ-v2.0.exe](https://github.com/weijun8421/how2dj/releases/latest/download/HOW2DJ-v2.0.exe) | Windows 10/11 x64，.NET Framework 4.8（系统自带） |
| Windows 便携包 | [HOW2DJ-v2.0-portable.zip](https://github.com/weijun8421/how2dj/releases/latest/download/HOW2DJ-v2.0-portable.zip) | 主程序与说明文档 |
| macOS | [HOW2DJ-v2.0-macOS-arm64.dmg](https://github.com/weijun8421/how2dj/releases/latest/download/HOW2DJ-v2.0-macOS-arm64.dmg) | macOS 14+ Apple Silicon，原生 SwiftUI |

Windows 与 macOS 共用 **v2.0** 版本号、云端账号、配置与公共 Set。应用免费开源，登录完全可选。

## 功能

- **实时接歌上下文**：自动识别当前 / 上一次播放，显示封面、BPM、调性、曲风，以及上一首 / 下一首。
- **智能推荐**：结合 BPM、Camelot 调性与自己的接歌习惯，提供下一首、常接歌曲、新歌和久未播放。
- **曲库搜索与发现**：按歌名、艺人、专辑搜索；支持同曲风过滤和手动修改曲风。
- **Set Studio**：编排曲序、搜索添加歌曲、逐首设置切歌秒数，运行本场时间轴和倒计时。
- **云端账号（可选）**：配置上传 / 下载、个人接歌历史上传 / 下载、跨用户接歌推荐、公共 Set 发布与导入。
- **原生桌面体验**：暗色午夜蓝与奶油纸双主题、中文 / English、窗口置顶、尺寸记忆、macOS 钥匙串和同款关于页。

## 平台支持

| | Windows | macOS |
|---|---|---|
| 界面 | 原生 WinForms | 原生 SwiftUI |
| 曲库 | Serato `master.sqlite` + Rekordbox `master.db` | Serato `master.sqlite` |
| 实时状态 | Serato / Rekordbox | Serato |
| 曲库访问 | 只读 | 只读；兼容 WAL，无日志时用 immutable |
| Set、推荐、主题、搜索 | 支持 | 支持 |
| 配置、接歌历史、跨用户推荐、公共 Set | 支持 | 支持 |

macOS 版当前仅适配 Serato，不包含 Rekordbox。完整说明见 [`macos/README_MACOS.md`](macos/README_MACOS.md)。

## macOS 功能演示

![HOW 2 DJ macOS 功能演示](docs/media/how2dj-macos-demo.gif)

更多 Mac 版宣传图在 [`docs/promo/macos/`](docs/promo/macos/)，宣传文案在 [`docs/PROMO_COPY.md`](docs/PROMO_COPY.md)。

## 数据与隐私

- Serato 与 Rekordbox 曲库均以只读方式打开，不修改原始数据库。
- 接歌记忆、Set、主题和设置保存在本机 `state.json`。
- 云端账号为可选功能；个人原始接歌事件只允许本人读取，其他用户看到的是匿名聚合推荐。
- macOS 云端令牌保存在系统钥匙串中。

## 从源码构建

### Windows

需要 Windows 10/11 x64 和系统自带的 .NET Framework 4.8 `csc.exe`。

```powershell
cd windows
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

编译产物是 `windows\HOW2DJ.exe`。

### macOS

需要 macOS 14+、Xcode 27（或支持 Swift 5.10 的 Xcode）以及本机 Serato 曲库。

```bash
./macos/scripts/build-dmg.sh
open macos/dist/HOW2DJ-macOS-$(uname -m).dmg
```

运行测试：

```bash
swift test --package-path macos --disable-sandbox
```

## 仓库结构

```text
windows/            Windows 源码、构建脚本、图标与使用说明
macos/              native macOS SwiftUI 源码、测试与 DMG 打包脚本
release/            统一发布文件（Windows exe 与 macOS dmg）
supabase/           云端表结构、RLS 权限和 RPC
docs/               项目主页、截图、Mac 宣传图与动画
README.md           中文说明
README_EN.md        English README
```

## 链接

- [项目网站](https://weijun8421.github.io/how2dj/)
- [GitHub Releases](https://github.com/weijun8421/how2dj/releases)
- [问题与建议](https://github.com/weijun8421/how2dj/issues)
- [MIT License](LICENSE)

本项目是非官方工具，与 Serato、AlphaTheta / Pioneer DJ 均无关联；相关名称是其各自权利人的商标。
