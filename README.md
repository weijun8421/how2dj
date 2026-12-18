<div align="center">

<img src="docs/images/penguin.jpg" width="120" alt="HOW 2 DJ">

# HOW 2 DJ

**Serato DJ 接歌助手 · 桌面悬浮小窗**

下一首接什么？先看一眼。

[中文](README.md) | [English](README_EN.md)

![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11-0078D4)
![.NET](https://img.shields.io/badge/.NET-Framework%204.8-512BD4)
![Serato](https://img.shields.io/badge/Serato%20DJ-Lite%20%2F%20Pro-FF7644)
![License](https://img.shields.io/badge/license-MIT-green)

</div>

![HOW 2 DJ 宣传总览](docs/promo/00-overview.png)

## 这是什么

HOW 2 DJ 是一个独立的 Windows 桌面悬浮小窗，**不是 Serato 插件**。它直接读取本机 Serato DJ 的曲库与历史数据库（`master.sqlite`），在你打歌时自动显示当前歌曲、接歌历史和下一首建议。

不用装插件、不用导入曲库、不修改 Serato 的文件。**Serato DJ Lite 和 Serato DJ Pro 通用**，Windows 10/11 x64。

## 功能

- **当前歌曲**：自动识别正在播放（或上一次播放）的歌曲，显示封面、BPM、调性、曲风；支持双 Deck。
- **前后曲**：从历史里找出这首歌上一次的“上一首 / 下一首”分别是谁，可以切换更早 / 更晚一次。
- **常接歌曲**：这首歌以前常接在哪些歌后面，显示接过次数。
- **新歌**：曲库里新加入的歌，可配合“同曲风”过滤。
- **下一首**：按 BPM 接近度、Camelot 同调兼容和历史接歌习惯综合排序。
- **久未播放**：很久没有放过的歌。
- **查歌**：输入歌名 / 歌手 / 专辑，回车选中；选中后可以回到现场或返回查歌结果。
- **接歌记忆**：自动记录每次接歌的时间点，下次在底部显示“上次接点”。
- **同曲风**：一键过滤；右键任意歌曲可手动修改曲风。
- **桌面企鹅**：双击左上角 “HOW 2 DJ” 收起成 92×92 的圆形企鹅；双击企鹅展开，按住可拖动。
- **双主题**：暗色 / 奶油纸（浅色），一键切换并记住。
- **中文 / English**：界面支持中英文切换（设置 → Language），同时提供两套截图和宣传图。
- **设置**：更改 Serato 曲库位置、更改接歌历史数据保存位置、切换主题、切换语言、打开关于。
- **窗口**：无边框圆角、可拖边/拖角缩放、记住位置与大小、可置顶。

## 界面

| 暗色主题 | 奶油纸主题 |
|:---:|:---:|
| <img src="docs/images/app-dark.png" width="330"> | <img src="docs/images/app-light.png" width="330"> |
| 查歌 | 设置 |
| <img src="docs/images/search.png" width="330"> | <img src="docs/images/settings.png" width="330"> |
| 下一首推荐 | 关于 |
| <img src="docs/images/app-next.png" width="330"> | <img src="docs/images/about.png" width="330"> |

英文界面截图见 [`README_EN.md`](README_EN.md)，或在 **Settings → Language** 里切换。

## 快速开始

1. 启动 Serato DJ Lite 或 Serato DJ Pro，让曲库 / 历史至少生成过一次。
2. 下载并双击 [`release/HOW2DJ.exe`](release/HOW2DJ.exe)（免安装）。
3. 在 Serato 里播放歌曲，小窗会自动跟上。

**系统要求**

- Windows 10/11 x64
- .NET Framework 4.8（Win10/11 系统自带）
- 本机有 Serato DJ 的曲库文件 `master.sqlite`

首次运行会自动检测 `%LOCALAPPDATA%\Serato\Library\master.sqlite`。如果没找到或想换一个库，在 **设置 → Serato 曲库位置 → 更改…** 里选择；Pro 和 Lite 装在同一台电脑、同一个 Windows 用户下时用的是同一个曲库。

## 数据保存在哪里

| 内容 | 默认位置 | 说明 |
|---|---|---|
| Serato 曲库 | `%LOCALAPPDATA%\Serato\Library\master.sqlite` | 自动检测；程序**只读**，不改动 |
| 接歌历史 / 设置 | `%LOCALAPPDATA%\SeratoBuddy\state.json` | 接歌记忆、曲风修改、窗口位置大小、主题、曲库路径 |
| 曲目封面 | 不单独保存 | 从 MP3 的 ID3v2 `APIC` / FLAC `PICTURE` 内嵌数据读取 |

`state.json` 可以在 **设置 → 接歌历史数据 → 更改位置…** 里改到别的文件夹；原默认目录会留一个 `location.txt` 记住新位置，点“恢复默认”即可迁回。

程序不联网、不上传数据；对 Serato 数据库只读。

## 从源码编译

需要 Windows 10/11 x64 和 .NET Framework 4.8（`csc.exe` 系统自带）。

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
powershell -ExecutionPolicy Bypass -File .\make-icon.ps1   # 可选：从 penguin.jpg 重新生成 app.ico
```

也可以在资源管理器里直接运行 `build.ps1`。编译产物是 `HOW2DJ.exe`。

## 目录结构

```text
HOW2DJ/
├─ BuddyCore.cs       数据层：读 Serato 曲库/历史、推荐算法、封面、搜索、状态
├─ BuddyApp.cs        界面层：悬浮窗、前后曲、查歌、企鹅模式、主题等
├─ penguin.jpg        企鹅图（编译时嵌入 exe）
├─ app.ico            程序图标
├─ build.ps1          编译脚本
├─ make-icon.ps1      图标生成脚本
├─ release/
│  └─ HOW2DJ.exe      编译好的程序（可直接下载运行）
├─ docs/
│  ├─ images/         界面截图（中文）；images/en/ 为英文截图
│  ├─ promo/          宣传图（1080×1350，中文）；promo/en/ 为英文版
│  └─ PROMO_COPY.md   中英双语宣传文案
├─ README.md
├─ README_EN.md
└─ LICENSE
```

## 说明与限制

- 本项目是非官方工具，与 Serato 无关联；Serato、Serato DJ 是 Serato 的商标。
- 只支持新版 `master.sqlite` 曲库（Serato DJ 4.x/5.x 及新版 Lite）。很旧的 Serato DJ Pro 3.x 使用 `_Serato_\database V2`，不支持。
- “前后曲”的顺序根据历史记录里的 `end_time` 近似推导；实时观察到的接歌点更准确。
- 曲风是本地规则判断：手动修改 > 文件 `genre` 标签 > 内置艺人对照表 > 默认 Hip-Hop/Rap；不是音频识别，也没有接入 AI。
- 仅支持 Windows；程序每 1 秒读取一次数据库，列表只在歌曲或数据变化时刷新。
- 音频文件路径由数据库里的驱动器记录解析；如果移动了歌曲文件或盘符变了，封面可能显示占位音符，但不影响推荐。
- 曲库文件路径、历史数据位置、主题等都可以在“设置”里调整。

## 宣传图与文案

| | |
|:---:|:---:|
| <img src="docs/promo/01-cover.png" width="300"> | <img src="docs/promo/02-front-back.png" width="300"> |
| <img src="docs/promo/03-recommend.png" width="300"> | <img src="docs/promo/04-search.png" width="300"> |
| <img src="docs/promo/05-theme-penguin.png" width="300"> | <img src="docs/promo/06-how-to.png" width="300"> |

6 张 1080×1350 的图和总览在 [`docs/promo/`](docs/promo/)；英文版在 [`docs/promo/en/`](docs/promo/en/)（[英文总览](docs/promo/en/00-overview.png)）；可直接复制使用的标题、正文和标签见 [`docs/PROMO_COPY.md`](docs/PROMO_COPY.md)。

## 制作与反馈

- 制作人：**阿伟**
- 问题反馈：**weijun8421**

## License

[MIT](LICENSE)
