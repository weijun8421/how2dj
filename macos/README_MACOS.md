# HOW 2 DJ for macOS

这是基于 `weijun8421/how2dj` v2.0 的原生 macOS 适配。界面使用 SwiftUI，数据层使用系统自带的 SQLite3，不需要 .NET、Mono 或任何第三方运行时。

## 系统要求

- macOS 14 或更高版本
- Xcode 27（或能够编译 Swift 5.10 工具链的 Xcode）
- Serato DJ Lite / Pro 已生成新版 `master.sqlite` 曲库

默认读取：

```text
~/Library/Application Support/Serato/Library/master.sqlite
```

也可以在「设置 → 数据源」里选择其他 `master.sqlite`。应用只读打开数据库，不执行写语句；Serato 正在运行时，通过只读 WAL 连接读取最新数据。

## 已适配的功能

- 自动识别 Serato 当前播放 / 上一次播放的歌曲、封面、BPM、调性与曲风
- 前后曲、常接歌曲、新歌、下一首、久未播放、同曲风筛选
- BPM、Camelot 调性和历史接歌综合推荐
- 本地实时观察切歌并保存接歌记忆、平均接歌时间
- 曲库搜索，点击结果可回到现场或继续查看推荐
- 暗色 / 奶油纸浅色主题，中英文界面切换，窗口置顶和位置大小记忆
- Set Studio：本地 Set、添加当前歌曲 / 曲库搜索添加、上下移动、单首切歌秒数、本场时间轴与倒计时
- 云端账号、配置上传下载、接歌历史上传与下载、跨用户推荐；下载的历史会保存到本地，并按曲目匹配合并到常接歌曲、下一首和前后曲记录
- 公共 Set 浏览、公开 / 更新 Set、删除云端副本、导入公共 Set
- 云端访问令牌与刷新令牌保存在 macOS 钥匙串；本地状态默认保存在 `~/Library/Application Support/HOW2DJ/state.json`

## 构建与运行

直接构建可分发的 DMG：

```bash
./macos/scripts/build-dmg.sh
open macos/dist/HOW2DJ-macOS-$(uname -m).dmg
```

DMG 中包含 `HOW2DJ.app`、`Applications` 快捷方式和说明文档。打开 DMG 后把 `HOW2DJ.app` 拖到 `Applications` 即可本地使用。应用使用本机临时签名，不需要 App Store、Apple Developer 账号或公证。若文件经过浏览器传输后被 Gatekeeper 标记，可在 Finder 中右键应用并选择“打开”。

macOS 应用必须采用 `.app` 包结构；DMG 是承载和分发 `.app` 的磁盘镜像，不是另一种可执行格式。

构建 DMG 到指定目录：

```bash
./macos/scripts/build-dmg.sh /path/to/output
```

开发时也可以只构建 `.app`：

```bash
./macos/scripts/build-app.sh
```

也可以用 Xcode 打开 Swift Package：

```bash
open macos/Package.swift
```

运行测试：

```bash
cd macos
swift test --disable-sandbox
```

测试包含 Camelot / BPM 算法、云曲目键归一化、曲风识别，以及是否存在活动 WAL 时的只读读取。

## 只读诊断

诊断模式只读取本机 Serato 曲库并打印统计，不写入 `master.sqlite`：

```bash
HOW2DJ_DATA_DIR="$PWD/macos/.build/diag-data" \
HOW2DJ_DB_PATH="$HOME/Library/Application Support/Serato/Library/master.sqlite" \
./macos/.build/debug/HOW2DJ --diagnose
```

调试时也可以用 `HOW2DJ_DB_PATH` 指向测试曲库，用 `HOW2DJ_DATA_DIR` 指向临时状态目录。

## 与 Windows 版的差异

- macOS 版只适配 Serato；原 Windows 版的 Rekordbox / SQLCipher / UI Automation 数据源未迁移。
- Windows 版的音频会话峰值检测依赖 WASAPI。macOS 版使用 Serato 历史表中的活动行判断正在播放；Serato 暂停时，某些版本可能仍暂时显示为活动曲目，直到数据库状态更新。
- Windows 版的 WinForms 界面、Windows 圆角置顶窗和 GDI+ 封面缩放由 SwiftUI / AppKit 图像处理对应实现替代。
- 推荐算法、曲风规则、Set 数据结构和 Supabase 云端接口与原项目保持一致。

## 数据安全

- Serato 曲库始终以只读模式打开。
- 没有 `-wal` / `-shm` 时使用 `immutable=1`，避免在 Serato 曲库目录创建旁路文件。
- 有活动 WAL 时使用普通只读连接，以便读到 Serato 尚未 checkpoint 的最新数据。
- 不修改封面文件、不写入 Serato 的音乐目录。
