<div align="center">

<img src="docs/images/penguin.jpg" width="120" alt="HOW 2 DJ">

# HOW 2 DJ

**Serato DJ / Rekordbox 接歌助手 · 桌面悬浮小窗**

下一首接什么？先看一眼。

[项目主页](https://weijun8421.github.io/how2dj/) | [中文](README.md) | [English](README_EN.md)

![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11-0078D4)
![macOS](https://img.shields.io/badge/macOS%2014%2B-native-000000)
![.NET](https://img.shields.io/badge/.NET-Framework%204.8-512BD4)
![Serato](https://img.shields.io/badge/Serato%20DJ-Lite%20%2F%20Pro-FF7644)
![Rekordbox](https://img.shields.io/badge/Rekordbox-6%20%2F%207-0066CC)
![License](https://img.shields.io/badge/license-MIT-green)

</div>

> **macOS 原生版**：仓库现已包含 `macos/` SwiftUI 适配，只读读取 Serato `master.sqlite`，并支持接歌推荐、Set Studio、公共 Set 与云同步。详见 [`macos/README_MACOS.md`](macos/README_MACOS.md)。macOS 版目前仅支持 Serato。

![HOW 2 DJ 宣传总览](docs/promo/00-overview.png)

## v2.0 更新

![HOW 2 DJ v2.0：接歌推荐、Set 编排与云端分享](docs/promo/08-v2.0-overview.png)

- **云端账号（可选）**：支持注册、邮箱验证、登录和退出；登录后可以上传或下载外观与曲库偏好，也可以同步自己的接歌历史。
- **跨用户接歌推荐**：基于大家上传的切歌记录，查看「这首歌之后其他 DJ 常接什么」、有多少位 DJ 这样接、平均在几分几秒切入。本地曲库没有的歌会标记为「歌曲缺失」。
- **Set 编排**：新建并命名自己的 Set，按当前歌曲、曲库搜索或今日曲目添加歌曲，调整顺序，为每首设置计划播放秒数。
- **本场时间轴**：点击「开始本场」后显示每首的计划切歌时刻，底部实时提示当前曲目、下一首、倒计时和本场进度。
- **Set 分享**：把 Set 发布到云端并设为公开；在「公共 Set」中预览别人的曲目编排、作者、风格、总时长和切歌点，再一键导入本地。
- **新界面**：重做 Set 管理、设置、歌曲搜索和云端账号窗口。暗色主题采用午夜蓝 + 天蓝强调色，奶油纸主题保留暖橙；提供矢量设置图标、独立悬停/按下状态。
- **登录与注册分离**：登录只显示邮箱和密码；注册时才显示确认密码与「返回登录」。
- **Serato 实测增强**：没有 `-wal/-shm` 时以只读 `immutable` 方式读取曲库；通过 Windows 音频会话判断暂停/恢复，暂停后回退到「上一次播放」，恢复后自动切回「正在播放」。
- **更快的接歌记忆**：新发生的接歌立即进入「常接歌曲」和下一首评分，无需等待 Serato 完整写完历史行。

![v2.0 Set 编排](docs/promo/09-v2.0-set.png)

![v2.0 云端与公共 Set](docs/promo/10-v2.0-cloud.png)

<details>
<summary>v1.1：Serato / Rekordbox 双数据源</summary>

![HOW 2 DJ v1.1：Serato / Rekordbox 双数据源](docs/promo/07-v1.1-rekordbox.png)

</details>

## 这是什么

HOW 2 DJ 是一个独立的 Windows 桌面悬浮小窗，**不是插件**，不需要额外安装曲库。它支持 **Serato DJ Lite / Pro** 和 **Rekordbox 6 / 7**，在你打歌时自动显示当前歌曲、接歌历史和下一首建议。

Serato 数据来自本机 `master.sqlite`；Rekordbox 数据来自 `master.db`（SQLCipher 加密，程序通过 Rekordbox 自带的 `sqlite3.dll` 只读访问），当前播放状态从 Rekordbox 的界面无障碍树实时读取。**两个软件都只读，不修改原数据**。Windows 10/11 x64。

## 功能

- **当前歌曲**：自动识别正在播放（或上一次播放）的歌曲，显示封面、BPM、调性、曲风；支持双 Deck。Serato 和 Rekordbox 都支持。
- **前后曲**：从历史里找出这首歌上一次的“上一首 / 下一首”分别是谁，可以切换更早 / 更晚一次。
- **常接歌曲**：这首歌以前常接在哪些歌后面，显示接过次数。
- **新歌**：曲库里新加入的歌，可配合“同曲风”过滤。
- **下一首**：按 BPM 接近度（同速曲优先于半速/倍速兼容曲）、Camelot 同调兼容和历史接歌习惯综合排序。
- **久未播放**：很久没有放过的歌。
- **查歌**：输入歌名 / 歌手 / 专辑，回车选中；选中后可以回到现场或返回查歌结果。
- **接歌记忆**：自动记录每次接歌的时间点，下次在底部显示“上次接点”。
- **同曲风**：一键过滤；右键任意歌曲可手动修改曲风。
- **桌面企鹅**：双击左上角 “HOW 2 DJ” 收起成 92×92 的圆形企鹅；双击企鹅展开，按住可拖动。
- **双主题**：暗色 / 奶油纸（浅色），一键切换并记住。
- **中文 / English**：界面支持中英文切换（设置 → 语言 / Language），同时提供两套截图和宣传图。
- **数据源**：自动检测正在运行的软件（也可在设置里手动选 Serato / Rekordbox）；曲库位置可手动更改。
- **设置**：切换数据源、更改曲库位置、更改接歌历史数据保存位置、切换主题、切换语言、打开关于。
- **窗口**：无边框圆角、可拖边/拖角缩放、记住位置与大小、可置顶。
- **云端推荐**：主界面「云端」标签页聚合其他用户在这首歌之后的实际接歌选择；推荐会参考本地接歌记忆与 BPM / 调性。
- **Set 管理**：支持新建、删除、改名、设置风格与备注、添加当前歌曲或搜索添加、上下移动、移除、编辑单首播放秒数、开始/停止本场。
- **公开 Set**：浏览、预览、导入公共 Set；也可以把自己的 Set 公开到云端或更新已发布的版本。
- **可选云同步**：不登录也能使用全部本地接歌与 Set 功能；登录仅用于配置、历史和分享。

## 界面

| 暗色主题 | 奶油纸主题 |
|:---:|:---:|
| <img src="docs/images/app-dark.png" width="330"> | <img src="docs/images/app-light.png" width="330"> |
| 查歌 | 设置 |
| <img src="docs/images/search.png" width="330"> | <img src="docs/images/settings.png" width="330"> |
| 下一首推荐 | 关于 |
| <img src="docs/images/app-next.png" width="330"> | <img src="docs/images/about.png" width="330"> |

英文界面截图见 [`README_EN.md`](README_EN.md)，或在 **设置 → 语言** 里切换。

## 快速开始

1. 启动 Serato DJ Lite / Pro 或 Rekordbox 6 / 7，并让曲库至少生成过一次。
2. 下载并双击 [`release/HOW2DJ.exe`](release/HOW2DJ.exe)（免安装），或前往 [GitHub Releases](https://github.com/weijun8421/how2dj/releases/latest) 下载 `HOW2DJ-v2.0.exe`。
3. 在对应软件里播放歌曲，小窗会自动跟上。程序会在后台自动选择正在运行的软件；如果两个都开着，请到 **设置 → 数据源** 手动选择。

**系统要求**

- Windows 10/11 x64
- .NET Framework 4.8（Win10/11 系统自带）
- 本机有 Serato DJ 的曲库文件 `master.sqlite`，**或** Rekordbox 6/7 的曲库文件 `master.db`

首次运行会自动检测 `%LOCALAPPDATA%\Serato\Library\master.sqlite`。如果没找到或想换一个库，在 **设置 → 曲库位置 → 更改…** 里选择；Pro 和 Lite 装在同一台电脑、同一个 Windows 用户下时用的是同一个曲库。

Rekordbox 的曲库默认在 `%APPDATA%\Pioneer\rekordbox\master.db`（会在 `options.json` 里读取实际路径）。程序的 Rekordbox 实时播放信息来自 Rekordbox 窗口，因此 Rekordbox 需要保持运行；曲库列表只包含已经导入 Rekordbox collection 的曲目，仅仅在文件夹浏览里看到的文件不会出现在曲库中。

Rekordbox 的播放历史规则和 Serato 不同：曲目加载后约 60 秒才会写入 `djmdHistory` / `djmdSongHistory`，所以“前后曲”和“常接歌曲”可能延迟出现；从 FOLDER 播放的未分析曲目不会写入历史。当前正在播放的歌曲由界面实时读取，不受这个 60 秒限制。

另外，Rekordbox 在 **EXPORT 模式**下本身不会写 HISTORY。为此 HOW 2 DJ 会把实时观察到的切歌顺序作为本地补充记录：即使 Rekordbox 没写 HISTORY，“前后曲 / 常接歌曲 / 上次接点”也会先更新；等官方 HISTORY 写入后再以官方数据为准并去重。

内部实现上 Serato 和 Rekordbox 的历史是分开维护的：Serato 只解析自己的 `history_entry`；Rekordbox 解析 `djmdHistory` 并叠加自己的本地观察序列。切换数据源时两套历史互不覆盖，避免不同曲库的 ID 和记录混在一起。

## 数据保存在哪里

| 内容 | 默认位置 | 说明 |
|---|---|---|
| Serato 曲库 | `%LOCALAPPDATA%\Serato\Library\master.sqlite` | 自动检测；程序**只读**，不改动 |
| Rekordbox 曲库 | `%APPDATA%\Pioneer\rekordbox\master.db`（实际路径读取 `options.json`） | SQLCipher 加密；程序通过 Rekordbox 自带 `sqlite3.dll` 只读 |
| Rekordbox 设置/映射 | `%APPDATA%\Pioneer\rekordbox6\` | 仅用于定位；程序不修改 |
| 接歌历史 / 设置 | `%LOCALAPPDATA%\SeratoBuddy\state.json` | 接歌记忆、曲风修改、窗口位置大小、主题、曲库路径 |
| 曲目封面 | 不单独保存 | 从 MP3 的 ID3v2 `APIC` / FLAC `PICTURE` 内嵌数据读取 |

`state.json` 可以在 **设置 → 接歌历史数据 → 更改位置…** 里改到别的文件夹；原默认目录会留一个 `location.txt` 记住新位置，点“恢复默认”即可迁回。

程序不联网、不上传数据；对 Serato / Rekordbox 数据库只读。Rekordbox 的实时读取依赖其界面无障碍信息，属于非官方适配；如果未来 Rekordbox 改动界面结构，可能需要同步更新。

## 从源码编译

需要 Windows 10/11 x64 和 .NET Framework 4.8（`csc.exe` 系统自带）。

```powershell
cd windows
powershell -ExecutionPolicy Bypass -File .\build.ps1
powershell -ExecutionPolicy Bypass -File .\make-icon.ps1   # 可选：从 penguin.jpg 重新生成 app.ico
```

也可以在资源管理器里直接运行 `windows\build.ps1`。编译产物是 `windows\HOW2DJ.exe`。

## 目录结构

```text
HOW2DJ/
├─ windows/           Windows 源码（Serato + Rekordbox）
│  ├─ BuddyCore.cs    数据层：曲库、历史、推荐、封面、状态
│  ├─ BuddyRekordbox.cs Rekordbox：SQLCipher 与实时 Deck
│  ├─ BuddyApp.cs     主界面与设置
│  ├─ BuddyAudio.cs   Windows 音频会话播放检测
│  ├─ BuddyCloud*.cs  云端账号、配置、历史与 Set
│  ├─ build.ps1       Windows 编译脚本
│  └─ penguin.jpg / app.ico
├─ macos/             原生 macOS SwiftUI 适配（仅 Serato）
│  ├─ Package.swift   Swift Package / Xcode 入口
│  ├─ Sources/        应用与核心数据层
│  ├─ Tests/          核心逻辑测试
│  ├─ scripts/        App / DMG 打包脚本
│  └─ README_MACOS.md macOS 构建与使用说明
├─ release/           统一发布文件（Windows exe 与 macOS dmg）
├─ supabase/          云端表结构与 RLS / RPC
├─ docs/
│  ├─ images/         界面截图（中文）；images/en/ 为英文截图
│  ├─ promo/          宣传图（1080×1350，中文）；promo/en/ 为英文版
│  └─ PROMO_COPY.md   中英双语宣传文案
├─ LICENSE
├─ README.md
└─ README_EN.md
```

## 说明与限制

- 本项目是非官方工具，与 Serato、AlphaTheta / Pioneer DJ 均无关联；Serato、Serato DJ、rekordbox 是其各自权利人的商标。
- 只支持新版 `master.sqlite` 曲库（Serato DJ 4.x/5.x 及新版 Lite）。很旧的 Serato DJ Pro 3.x 使用 `_Serato_\database V2`，不支持。
- Rekordbox 支持 6 / 7（当前验证版本 7.3.0）。`master.db` 使用 SQLCipher 加密，程序依赖本机安装的 Rekordbox 自带的 `sqlite3.dll`；只装了 HOW 2 DJ 而没有装 Rekordbox 时无法读取 Rekordbox 曲库。
- “前后曲”的顺序根据历史记录里的 `end_time` 近似推导；实时观察到的接歌点更准确。
- Rekordbox 的“前后曲 / 常接歌曲”来自 HISTORY 顺序，没有精确接歌点时间；实时播放歌曲由界面读取，如果 Rekordbox 窗口被某些方式隐藏，可能无法解析。
- 曲风是本地规则判断：手动修改 > 文件 `genre` 标签 > 内置艺人对照表 > 默认 Hip-Hop/Rap；不是音频识别，也没有接入 AI。
- Windows 版支持 Serato / Rekordbox；macOS 原生版目前仅支持 Serato。程序每 1 秒读取一次数据库，列表只在歌曲或数据变化时刷新。
- 音频文件路径由数据库里的驱动器记录解析；如果移动了歌曲文件或盘符变了，封面可能显示占位音符，但不影响推荐。
- 曲库文件路径、历史数据位置、主题等都可以在“设置”里调整。

## 宣传图与文案

| | |
|:---:|:---:|
| <img src="docs/promo/01-cover.png" width="300"> | <img src="docs/promo/02-front-back.png" width="300"> |
| <img src="docs/promo/03-recommend.png" width="300"> | <img src="docs/promo/04-search.png" width="300"> |
| <img src="docs/promo/05-theme-penguin.png" width="300"> | <img src="docs/promo/06-how-to.png" width="300"> |
| <img src="docs/promo/07-v1.1-rekordbox.png" width="300"> | v1.1：Rekordbox / 双数据源 |

7 张 1080×1350 的图（含 v1.1 Rekordbox 更新图）和总览在 [`docs/promo/`](docs/promo/)；英文版在 [`docs/promo/en/`](docs/promo/en/)（[英文总览](docs/promo/en/00-overview.png)）；可直接复制使用的标题、正文和标签见 [`docs/PROMO_COPY.md`](docs/PROMO_COPY.md)。

## 制作与反馈

- Producer: **阿伟**
- 问题反馈：**weijun8421**

## License

[MIT](LICENSE)
