import AppKit
import SwiftUI
import ImageIO
import UniformTypeIdentifiers

extension Color {
    init(hex: Int, alpha: Double = 1) {
        self.init(.sRGB, red: Double((hex >> 16) & 255) / 255, green: Double((hex >> 8) & 255) / 255,
                  blue: Double(hex & 255) / 255, opacity: alpha)
    }
}

struct ShotStore {
    let directory: URL
    func image(_ name: String) -> NSImage {
        NSImage(contentsOf: directory.appendingPathComponent(name + ".png")) ?? NSImage(size: NSSize(width: 1, height: 1))
    }
}

struct PromoBackground: View {
    var warm = false
    var body: some View {
        ZStack {
            LinearGradient(colors: warm ? [Color(hex: 0x0D1B32), Color(hex: 0x122B48), Color(hex: 0x091424)] : [Color(hex: 0x081426), Color(hex: 0x0D2040), Color(hex: 0x07111F)],
                           startPoint: .topLeading, endPoint: .bottomTrailing)
            Circle().fill(Color(hex: 0x3D86F5).opacity(0.24)).frame(width: 620, height: 620).blur(radius: 120).offset(x: 390, y: -470)
            Circle().fill(Color(hex: 0x4AD9D9).opacity(0.12)).frame(width: 520, height: 520).blur(radius: 120).offset(x: -430, y: 470)
            Circle().stroke(Color.white.opacity(0.045), lineWidth: 1).frame(width: 760, height: 760).offset(x: 390, y: -280)
            Circle().stroke(Color.white.opacity(0.035), lineWidth: 1).frame(width: 520, height: 520).offset(x: 390, y: -280)
        }
    }
}

struct Eyebrow: View {
    let text: String
    var body: some View {
        Text(text)
            .font(.system(size: 20, weight: .bold, design: .rounded))
            .tracking(4)
            .foregroundStyle(Color(hex: 0x7FC0FF))
    }
}

struct FeatureChip: View {
    let icon: String
    let title: String
    let detail: String? = nil
    var body: some View {
        HStack(spacing: 12) {
            Image(systemName: icon)
                .font(.system(size: 18, weight: .semibold))
                .foregroundStyle(Color(hex: 0x82C3FF))
                .frame(width: 32)
            VStack(alignment: .leading, spacing: 2) {
                Text(title).font(.system(size: 18, weight: .bold)).foregroundStyle(.white)
                if let detail { Text(detail).font(.system(size: 12)).foregroundStyle(Color(hex: 0x9EB4D0)).lineLimit(2) }
            }
            Spacer(minLength: 0)
        }
        .padding(.horizontal, 16)
        .frame(maxWidth: .infinity, minHeight: 70, alignment: .leading)
        .background(Color.white.opacity(0.055), in: RoundedRectangle(cornerRadius: 17, style: .continuous))
        .overlay(RoundedRectangle(cornerRadius: 17, style: .continuous).stroke(Color.white.opacity(0.08), lineWidth: 1))
    }
}

struct ScreenshotBox: View {
    let image: NSImage
    let width: CGFloat
    let height: CGFloat
    var radius: CGFloat = 26
    var rotation: Double = 0
    var body: some View {
        Image(nsImage: image)
            .resizable()
            .scaledToFit()
            .frame(width: width, height: height)
            .clipShape(RoundedRectangle(cornerRadius: radius, style: .continuous))
            .overlay(RoundedRectangle(cornerRadius: radius, style: .continuous).stroke(Color.white.opacity(0.16), lineWidth: 1.2))
            .shadow(color: Color.black.opacity(0.52), radius: 34, x: 0, y: 22)
            .rotationEffect(.degrees(rotation))
    }
}

struct CoverPromo: View {
    let shots: ShotStore
    var body: some View {
        ZStack {
            PromoBackground()
            VStack(alignment: .leading, spacing: 0) {
                HStack {
                    Eyebrow(text: "HOW 2 DJ · MACOS NATIVE")
                    Spacer()
                    Text("v2.0").font(.system(size: 19, weight: .heavy, design: .rounded)).foregroundStyle(Color(hex: 0x07172F))
                        .padding(.horizontal, 18).padding(.vertical, 7).background(Color(hex: 0x75B8FF), in: Capsule())
                }
                Text("接歌有提示，").font(.system(size: 76, weight: .heavy)).foregroundStyle(.white).padding(.top, 20)
                Text("整场有安排。").font(.system(size: 76, weight: .heavy)).foregroundStyle(LinearGradient(colors: [.white, Color(hex: 0x78BDFF), Color(hex: 0x73E0E5)], startPoint: .leading, endPoint: .trailing))
                Text("原生 SwiftUI 的 Serato 接歌助手 · 实时识别、下一首推荐、Set 时间轴与可选云同步").font(.system(size: 22, weight: .medium)).foregroundStyle(Color(hex: 0xB6C9E1)).padding(.top, 12)

                ZStack {
                    ScreenshotBox(image: shots.image("main"), width: 510, height: 635, rotation: -1.2)
                    floating("正在播放", "Midnight Drive · 128 BPM · Am · 8A", icon: "waveform").offset(x: -320, y: -190)
                    floating("上一首 → 当前 → 下一首", "City Lights → Midnight Drive → Slow Motion", icon: "arrow.left.arrow.right").offset(x: 285, y: 90)
                    floating("10 首曲库 · 10 张封面", "只读 SQLite · 1 秒刷新", icon: "lock.shield.fill").offset(x: -310, y: 215)
                }
                .frame(maxWidth: .infinity, minHeight: 655, maxHeight: 655)

                LazyVGrid(columns: Array(repeating: GridItem(.flexible(), spacing: 12), count: 3), spacing: 12) {
                    FeatureChip(icon: "waveform", title: "实时跟随 Serato")
                    FeatureChip(icon: "arrow.left.arrow.right", title: "上一首 / 下一首")
                    FeatureChip(icon: "wand.and.stars", title: "BPM + Camelot 推荐")
                    FeatureChip(icon: "music.note", title: "内嵌封面与搜索")
                    FeatureChip(icon: "timeline.selection", title: "Set 编排与倒计时")
                    FeatureChip(icon: "cloud.fill", title: "云端同步与公共 Set")
                }
                HStack {
                    Text("免费开源 · 登录可选 · Windows + macOS 同一 v2.0").font(.system(size: 17, weight: .semibold)).foregroundStyle(Color(hex: 0x9DB8D8))
                    Spacer()
                    Text("github.com/weijun8421/how2dj").font(.system(size: 16, weight: .medium, design: .monospaced)).foregroundStyle(Color(hex: 0x75B8FF))
                }.padding(.top, 18)
            }
            .padding(.horizontal, 64)
            .padding(.vertical, 54)
        }
    }

    private func floating(_ title: String, _ detail: String, icon: String) -> some View {
        HStack(spacing: 12) {
            Image(systemName: icon).font(.system(size: 20, weight: .semibold)).foregroundStyle(Color(hex: 0x7FC3FF))
            VStack(alignment: .leading, spacing: 2) {
                Text(title).font(.system(size: 15, weight: .bold)).foregroundStyle(.white)
                Text(detail).font(.system(size: 11)).foregroundStyle(Color(hex: 0x9BB3D2)).lineLimit(1)
            }
        }
        .padding(.horizontal, 15).frame(height: 58)
        .background(Color(hex: 0x0E1F38).opacity(0.96), in: RoundedRectangle(cornerRadius: 16, style: .continuous))
        .overlay(RoundedRectangle(cornerRadius: 16, style: .continuous).stroke(Color(hex: 0x8EC3FF).opacity(0.24), lineWidth: 1))
        .shadow(color: Color.black.opacity(0.38), radius: 20, x: 0, y: 12)
    }
}

struct LiveMixPromo: View {
    let shots: ShotStore
    var body: some View {
        ZStack {
            PromoBackground()
            VStack(alignment: .leading, spacing: 0) {
                Eyebrow(text: "PART 01 · LIVE MIX")
                Text("打歌的时候，").font(.system(size: 72, weight: .heavy)).foregroundStyle(.white).padding(.top, 16)
                Text("它替你记住上下文。").font(.system(size: 72, weight: .heavy)).foregroundStyle(LinearGradient(colors: [Color(hex: 0x93CCFF), Color(hex: 0x65DDE8)], startPoint: .leading, endPoint: .trailing))
                Text("自动读取 Serato 曲库与历史，把现在、之前、之后放进同一个悬浮窗口。").font(.system(size: 21)).foregroundStyle(Color(hex: 0xB7C9E1)).padding(.top, 12)

                HStack(alignment: .top, spacing: 34) {
                    VStack(spacing: 13) {
                        label("上一首 / 下一首", "真实历史顺序 · 可前后翻看")
                        ScreenshotBox(image: shots.image("main"), width: 440, height: 548, rotation: -1.2)
                    }
                    VStack(spacing: 13) {
                        label("下一首推荐", "BPM · Camelot · 接歌习惯")
                        ScreenshotBox(image: shots.image("next"), width: 440, height: 548, rotation: 1.2)
                    }
                }
                .padding(.top, 34)

                HStack(spacing: 12) {
                    smallFeature("waveform", "实时读取", "正在播放 / 上一次")
                    smallFeature("music.note", "封面 · BPM · 调性", "曲风可手动修正")
                    smallFeature("magnifyingglass", "查歌", "回车选中并可回现场")
                    smallFeature("sparkles", "发现", "常接 · 新歌 · 久未播放")
                }.padding(.top, 28)
            }
            .padding(.horizontal, 64)
            .padding(.vertical, 54)
        }
    }

    private func label(_ title: String, _ detail: String) -> some View {
        HStack {
            VStack(alignment: .leading, spacing: 2) {
                Text(title).font(.system(size: 20, weight: .bold)).foregroundStyle(.white)
                Text(detail).font(.system(size: 12)).foregroundStyle(Color(hex: 0x9FB7D4))
            }
            Spacer()
        }
    }

    private func smallFeature(_ icon: String, _ title: String, _ detail: String) -> some View {
        VStack(alignment: .leading, spacing: 8) {
            Image(systemName: icon).font(.system(size: 22, weight: .semibold)).foregroundStyle(Color(hex: 0x7FC1FF))
            Text(title).font(.system(size: 17, weight: .bold)).foregroundStyle(.white).lineLimit(1).minimumScaleFactor(0.75)
            Text(detail).font(.system(size: 11)).foregroundStyle(Color(hex: 0x9AB1CF)).lineLimit(2)
        }
        .padding(16)
        .frame(maxWidth: .infinity, minHeight: 128, alignment: .leading)
        .background(Color.white.opacity(0.055), in: RoundedRectangle(cornerRadius: 18, style: .continuous))
        .overlay(RoundedRectangle(cornerRadius: 18, style: .continuous).stroke(Color.white.opacity(0.08), lineWidth: 1))
    }
}

struct SetPromo: View {
    let shots: ShotStore
    var body: some View {
        ZStack {
            PromoBackground(warm: true)
            VStack(alignment: .leading, spacing: 0) {
                Eyebrow(text: "PART 02 · SET STUDIO")
                Text("把今晚想放的歌，").font(.system(size: 68, weight: .heavy)).foregroundStyle(.white).padding(.top, 16)
                Text("排成一条清清楚楚的路线。").font(.system(size: 68, weight: .heavy)).foregroundStyle(LinearGradient(colors: [Color(hex: 0x90C9FF), Color(hex: 0x72E0E6)], startPoint: .leading, endPoint: .trailing))
                Text("自由编排顺序和播放时长，到点提醒你切歌，也能发布到公共 Set 让其他 DJ 预览和导入。").font(.system(size: 20)).foregroundStyle(Color(hex: 0xB8CBE3)).padding(.top, 12)
                ScreenshotBox(image: shots.image("set"), width: 952, height: 652, radius: 28, rotation: -0.4)
                    .frame(maxWidth: .infinity)
                    .padding(.top, 28)
                HStack(spacing: 12) {
                    numbered("01", "自由编排", "添加当前歌曲或搜索曲库")
                    numbered("02", "切歌秒数", "每首播放时长即时计算")
                    numbered("03", "时间轴", "当前曲 / 下一首 / 倒计时")
                    numbered("04", "云分享", "公开发布 · 预览 · 导入")
                }.padding(.top, 24)
            }
            .padding(.horizontal, 64)
            .padding(.vertical, 54)
        }
    }

    private func numbered(_ number: String, _ title: String, _ detail: String) -> some View {
        VStack(alignment: .leading, spacing: 6) {
            Text(number).font(.system(size: 14, weight: .heavy, design: .rounded)).foregroundStyle(Color(hex: 0x77BAFF))
            Text(title).font(.system(size: 20, weight: .bold)).foregroundStyle(.white)
            Text(detail).font(.system(size: 11.5)).foregroundStyle(Color(hex: 0x9EB5D1)).lineLimit(2)
        }
        .padding(16)
        .frame(maxWidth: .infinity, minHeight: 116, alignment: .leading)
        .background(Color.white.opacity(0.055), in: RoundedRectangle(cornerRadius: 18, style: .continuous))
        .overlay(RoundedRectangle(cornerRadius: 18, style: .continuous).stroke(Color.white.opacity(0.08), lineWidth: 1))
    }
}

struct CloudPromo: View {
    let shots: ShotStore
    var body: some View {
        ZStack {
            PromoBackground()
            VStack(alignment: .leading, spacing: 0) {
                Eyebrow(text: "PART 03 · CLOUD & COMMUNITY")
                Text("登录可选，").font(.system(size: 72, weight: .heavy)).foregroundStyle(.white).padding(.top, 16)
                Text("把接歌经验带到每台机器。").font(.system(size: 68, weight: .heavy)).foregroundStyle(LinearGradient(colors: [Color(hex: 0x90C7FF), Color(hex: 0x67DCE4)], startPoint: .leading, endPoint: .trailing))
                Text("配置与自己的接歌历史可上传、下载恢复；也可以查看其他 DJ 的真实接歌趋势，并分享公开 Set。").font(.system(size: 20)).foregroundStyle(Color(hex: 0xB8CBE3)).padding(.top, 12)
                HStack(alignment: .center, spacing: 36) {
                    ScreenshotBox(image: shots.image("cloud-signedin"), width: 488, height: 538, rotation: -1.4)
                    VStack(spacing: 12) {
                        cloudRow("arrow.up.arrow.down", "配置上传 / 下载", "主题、语言、置顶、曲风修改与窗口尺寸")
                        cloudRow("clock.arrow.2.circlepath", "接歌历史上传 / 下载", "下载自己的记录并合并到下一首与前后曲")
                        cloudRow("person.2.wave.2.fill", "跨用户接歌推荐", "下一首常接什么 · 多少位 DJ · 平均接入时间")
                        cloudRow("list.star", "公开 Set", "发布、浏览、预览并导入本地继续编辑")
                        cloudRow("lock.shield.fill", "隐私边界", "自己的原始事件仅本人可读，其他人只看聚合结果")
                    }
                    .frame(maxWidth: .infinity)
                }
                .padding(.top, 36)
                Text("不登录也能使用全部本地功能；登录只用于可选的同步、推荐和 Set 分享。").font(.system(size: 18, weight: .semibold)).foregroundStyle(Color(hex: 0x8DC5FF)).padding(.top, 24)
            }
            .padding(.horizontal, 64)
            .padding(.vertical, 54)
        }
    }

    private func cloudRow(_ icon: String, _ title: String, _ detail: String) -> some View {
        HStack(spacing: 14) {
            Image(systemName: icon).font(.system(size: 22, weight: .semibold)).foregroundStyle(Color(hex: 0x7FC2FF)).frame(width: 38)
            VStack(alignment: .leading, spacing: 3) {
                Text(title).font(.system(size: 20, weight: .bold)).foregroundStyle(.white)
                Text(detail).font(.system(size: 12.5)).foregroundStyle(Color(hex: 0xA0B6D2)).lineLimit(2)
            }
            Spacer(minLength: 0)
        }
        .padding(.horizontal, 18)
        .frame(maxWidth: .infinity, minHeight: 92, alignment: .leading)
        .background(Color.white.opacity(0.052), in: RoundedRectangle(cornerRadius: 19, style: .continuous))
        .overlay(RoundedRectangle(cornerRadius: 19, style: .continuous).stroke(Color.white.opacity(0.08), lineWidth: 1))
    }
}

struct ThemesPromo: View {
    let shots: ShotStore
    var body: some View {
        ZStack {
            PromoBackground(warm: true)
            VStack(alignment: .leading, spacing: 0) {
                Eyebrow(text: "PART 04 · LOOK, SEARCH & MAC DETAILS")
                Text("白天奶油纸，入夜午夜蓝。").font(.system(size: 66, weight: .heavy)).foregroundStyle(.white).padding(.top, 16)
                Text("两套完整主题、中文 / English、原生标题栏与左侧企鹅品牌；窗口可置顶、可缩放并记住位置大小。").font(.system(size: 20)).foregroundStyle(Color(hex: 0xB8CBE3)).padding(.top, 12)
                HStack(alignment: .center, spacing: 36) {
                    themedShot(shots.image("light"), "奶油纸 · 暖橙")
                    themedShot(shots.image("main"), "午夜蓝 · 天蓝")
                }
                .padding(.top, 32)
                HStack(spacing: 18) {
                    miniShot(shots.image("search"), "曲库搜索")
                    miniShot(shots.image("frequent"), "常接歌曲")
                    miniShot(shots.image("settings"), "设置与账号入口")
                    miniShot(shots.image("about"), "Windows 同款关于页")
                }.padding(.top, 28)
                HStack(spacing: 12) {
                    FeatureChip(icon: "character.book.closed.fill", title: "中文 / English")
                    FeatureChip(icon: "pin.fill", title: "窗口置顶")
                    FeatureChip(icon: "lock.fill", title: "Serato 曲库只读")
                }.padding(.top, 24)
            }
            .padding(.horizontal, 64)
            .padding(.vertical, 54)
        }
    }

    private func themedShot(_ image: NSImage, _ title: String) -> some View {
        VStack(spacing: 10) {
            ScreenshotBox(image: image, width: 430, height: 536, rotation: 0)
            Text(title).font(.system(size: 18, weight: .bold)).foregroundStyle(Color(hex: 0xC9DDF5))
        }.frame(maxWidth: .infinity)
    }

    private func miniShot(_ image: NSImage, _ title: String) -> some View {
        VStack(spacing: 8) {
            Image(nsImage: image).resizable().scaledToFit().frame(height: 154)
                .clipShape(RoundedRectangle(cornerRadius: 12, style: .continuous))
                .overlay(RoundedRectangle(cornerRadius: 12, style: .continuous).stroke(Color.white.opacity(0.13), lineWidth: 1))
                .shadow(color: Color.black.opacity(0.35), radius: 14, x: 0, y: 8)
            Text(title).font(.system(size: 12, weight: .semibold)).foregroundStyle(Color(hex: 0xA9BED9))
        }.frame(maxWidth: .infinity)
    }
}

struct DownloadPromo: View {
    let shots: ShotStore

    var body: some View {
        ZStack {
            PromoBackground()
            VStack(spacing: 0) {
                Image(nsImage: shots.image("penguin"))
                    .resizable().scaledToFill().frame(width: 120, height: 120).clipShape(Circle())
                    .overlay(Circle().stroke(Color(hex: 0x8CC6FF).opacity(0.5), lineWidth: 2))
                    .shadow(color: Color(hex: 0x4B96FF).opacity(0.5), radius: 36)
                Text("HOW 2 DJ 2.0").font(.system(size: 72, weight: .heavy)).foregroundStyle(.white).padding(.top, 24)
                Text("同一版本，Windows 与 macOS 都能用。").font(.system(size: 28, weight: .semibold)).foregroundStyle(LinearGradient(colors: [Color(hex: 0x8FC9FF), Color(hex: 0x70DFE4)], startPoint: .leading, endPoint: .trailing)).padding(.top, 12)
                HStack(spacing: 22) {
                    platformCard("Windows 10 / 11", "Serato + Rekordbox", "HOW2DJ-v2.0.exe", "⊞", Color(hex: 0x6EAEFF))
                    platformCard("macOS 14+", "Serato · Apple Silicon", "HOW2DJ-v2.0-macOS-arm64.dmg", "⌘", Color(hex: 0x7CE3C1))
                }.padding(.top, 44)
                VStack(spacing: 14) {
                    checklist("实时识别 · 前后曲与常接 · BPM / Camelot 下一首推荐")
                    checklist("封面与曲库搜索 · 双主题 · 中英文 · 企鹅品牌")
                    checklist("Set Studio 与倒计时 · 公共 Set 发布 / 导入")
                    checklist("云端配置同步 · 个人接歌历史上传 / 下载 · 跨用户推荐")
                }.padding(.top, 40)
                Spacer()
                Text("免费开源 · 登录完全可选 · github.com/weijun8421/how2dj").font(.system(size: 18, weight: .semibold)).foregroundStyle(Color(hex: 0x99B4D3))
            }
            .padding(.horizontal, 68)
            .padding(.vertical, 62)
        }
    }

    private func platformCard(_ system: String, _ source: String, _ file: String, _ icon: String, _ tint: Color) -> some View {
        VStack(alignment: .leading, spacing: 11) {
            Text(icon).font(.system(size: 34, weight: .bold)).foregroundStyle(tint)
            Text(system).font(.system(size: 30, weight: .heavy)).foregroundStyle(.white)
            Text(source).font(.system(size: 18, weight: .semibold)).foregroundStyle(tint)
            Text(file).font(.system(size: 13, weight: .medium, design: .monospaced)).foregroundStyle(Color(hex: 0x9DB5D3))
        }
        .padding(26)
        .frame(maxWidth: .infinity, minHeight: 190, alignment: .leading)
        .background(Color.white.opacity(0.055), in: RoundedRectangle(cornerRadius: 24, style: .continuous))
        .overlay(RoundedRectangle(cornerRadius: 24, style: .continuous).stroke(tint.opacity(0.24), lineWidth: 1))
    }

    private func checklist(_ text: String) -> some View {
        HStack(spacing: 12) {
            Image(systemName: "checkmark.circle.fill").foregroundStyle(Color(hex: 0x6AD9B4))
            Text(text).font(.system(size: 19, weight: .medium)).foregroundStyle(Color(hex: 0xD4E2F3))
            Spacer()
        }
        .padding(.horizontal, 20).frame(height: 50)
        .background(Color.white.opacity(0.04), in: RoundedRectangle(cornerRadius: 14, style: .continuous))
    }
}

struct OverviewPromo: View {
    let shots: ShotStore
    var body: some View {
        ZStack {
            PromoBackground()
            VStack(alignment: .leading, spacing: 0) {
                HStack {
                    Eyebrow(text: "HOW 2 DJ 2.0 · WINDOWS + MACOS")
                    Spacer()
                    Text("v2.0").font(.system(size: 19, weight: .heavy, design: .rounded)).foregroundStyle(Color(hex: 0x07172F))
                        .padding(.horizontal, 18).padding(.vertical, 7).background(Color(hex: 0x75B8FF), in: Capsule())
                }
                Text("接歌有提示，").font(.system(size: 76, weight: .heavy)).foregroundStyle(.white).padding(.top, 20)
                Text("整场有安排。").font(.system(size: 76, weight: .heavy)).foregroundStyle(LinearGradient(colors: [.white, Color(hex: 0x78BDFF), Color(hex: 0x73E0E5)], startPoint: .leading, endPoint: .trailing))
                Text("实时识别 Serato、上一首下一首、智能下一首推荐、封面搜索、Set 倒计时与可选云同步。").font(.system(size: 21, weight: .medium)).foregroundStyle(Color(hex: 0xB6C9E1)).padding(.top, 12)

                ZStack {
                    ScreenshotBox(image: shots.image("main"), width: 470, height: 586, radius: 27, rotation: -5)
                        .offset(x: -120, y: 10)
                    ScreenshotBox(image: shots.image("next"), width: 470, height: 586, radius: 27, rotation: 4.2)
                        .offset(x: 120, y: 38)
                    floatingTag("正在播放 · Midnight Drive · 128 BPM", icon: "waveform").offset(x: 285, y: -265)
                    floatingTag("下一首 · 同调 8A · BPM +1.0", icon: "wand.and.stars").offset(x: -285, y: 270)
                }
                .frame(maxWidth: .infinity, minHeight: 635, maxHeight: 635)

                LazyVGrid(columns: Array(repeating: GridItem(.flexible(), spacing: 12), count: 3), spacing: 12) {
                    FeatureChip(icon: "waveform", title: "实时跟随 Serato")
                    FeatureChip(icon: "arrow.left.arrow.right", title: "上一首 / 下一首")
                    FeatureChip(icon: "wand.and.stars", title: "BPM + Camelot 推荐")
                    FeatureChip(icon: "music.note", title: "内嵌封面与搜索")
                    FeatureChip(icon: "timeline.selection", title: "Set 编排与倒计时")
                    FeatureChip(icon: "cloud.fill", title: "云端与双主题")
                }
                HStack {
                    Text("免费开源 · 登录可选 · Windows + macOS 同一 v2.0").font(.system(size: 17, weight: .semibold)).foregroundStyle(Color(hex: 0x9DB8D8))
                    Spacer()
                    Text("github.com/weijun8421/how2dj").font(.system(size: 16, weight: .medium, design: .monospaced)).foregroundStyle(Color(hex: 0x75B8FF))
                }.padding(.top, 18)
            }
            .padding(.horizontal, 64).padding(.vertical, 54)
        }
    }

    private func floatingTag(_ text: String, icon: String) -> some View {
        Label(text, systemImage: icon).font(.system(size: 17, weight: .bold)).foregroundStyle(.white)
            .padding(.horizontal, 18).padding(.vertical, 12)
            .background(Color(hex: 0x102642).opacity(0.96), in: RoundedRectangle(cornerRadius: 15))
            .overlay(RoundedRectangle(cornerRadius: 15).stroke(Color(hex: 0x86C3FF).opacity(0.25), lineWidth: 1))
            .shadow(color: Color.black.opacity(0.35), radius: 18, x: 0, y: 10)
    }
}

struct DemoFrame: View {
    let shots: ShotStore
    let scene: Int
    let progress: Double

    var body: some View {
        let eased = 1 - pow(1 - min(max(progress, 0), 1), 2)
        ZStack {
            PromoBackground()
            switch scene {
            case 0:
                HStack(spacing: 40) {
                    titleBlock("HOW 2 DJ", "macOS 原生接歌助手", "实时跟随 Serato · 上一首下一首 · 下一首推荐")
                    ScreenshotBox(image: shots.image("main"), width: 300, height: 374, rotation: -1.2)
                        .scaleEffect(0.94 + eased * 0.06).offset(y: (1 - eased) * 24)
                }
            case 1:
                VStack(alignment: .leading, spacing: 8) {
                    sceneHeading("实时跟随 Serato", "正在播放 / 上一次播放 · 歌曲、封面、BPM、调性、曲风自动更新")
                    HStack(spacing: 26) {
                        ScreenshotBox(image: shots.image("main"), width: 235, height: 292, rotation: -1.2)
                        ScreenshotBox(image: shots.image("next"), width: 235, height: 292, rotation: 1.2)
                    }
                    .frame(width: 680, alignment: .center)
                }
                .frame(width: 680, height: 385, alignment: .leading)
                .offset(y: (1 - eased) * 22).opacity(0.35 + eased * 0.65)
            case 2:
                HStack(spacing: 40) {
                    ScreenshotBox(image: shots.image("next"), width: 300, height: 374, rotation: -1.0)
                        .scaleEffect(0.94 + eased * 0.06).offset(y: (1 - eased) * 24)
                    titleBlock("下一首，有依据", "BPM + Camelot + 接歌习惯", "同调、相邻调、半速 / 倍速兼容都有明确提示")
                }
            case 3:
                VStack(alignment: .leading, spacing: 8) {
                    sceneHeading("Set Studio", "自由编排 · 切歌秒数 · 本场时间轴倒计时")
                    ScreenshotBox(image: shots.image("set"), width: 500, height: 343, radius: 18, rotation: -0.3)
                        .frame(width: 680, alignment: .center)
                        .offset(y: (1 - eased) * 24).opacity(0.3 + eased * 0.7)
                }
                .frame(width: 680, height: 385, alignment: .leading)
            case 4:
                VStack(alignment: .leading, spacing: 8) {
                    sceneHeading("云端与双主题", "配置 / 历史上传下载 · 公共 Set · 奶油纸 / 午夜蓝 · 中文 / English")
                    HStack(spacing: 24) {
                        ScreenshotBox(image: shots.image("cloud-signedin"), width: 250, height: 276, rotation: -1.0)
                        ScreenshotBox(image: shots.image("light"), width: 205, height: 256, rotation: 1.0)
                    }
                    .frame(width: 680, alignment: .center)
                }
                .frame(width: 680, height: 385, alignment: .leading)
                .offset(y: (1 - eased) * 22).opacity(0.35 + eased * 0.65)
            default:
                HStack(spacing: 38) {
                    titleBlock("Windows + macOS 2.0", "免费开源 · 登录可选", "同一个账号，同一个云端，接歌记忆随你走")
                    ScreenshotBox(image: shots.image("main"), width: 260, height: 324, rotation: 1.0)
                        .scaleEffect(0.94 + eased * 0.06).offset(y: (1 - eased) * 20)
                }
            }
        }
        .frame(width: 720, height: 405)
        .clipped()
    }

    private func titleBlock(_ title: String, _ subtitle: String, _ detail: String) -> some View {
        VStack(alignment: .leading, spacing: 12) {
            Text(title).font(.system(size: 45, weight: .heavy)).foregroundStyle(.white).lineLimit(2).minimumScaleFactor(0.75)
            Text(subtitle).font(.system(size: 21, weight: .bold)).foregroundStyle(LinearGradient(colors: [Color(hex: 0x8BC8FF), Color(hex: 0x70DEE3)], startPoint: .leading, endPoint: .trailing))
            Text(detail).font(.system(size: 15, weight: .medium)).foregroundStyle(Color(hex: 0xA4BCD9)).lineSpacing(4)
        }
        .frame(width: 300, alignment: .leading)
    }

    private func titleSmall(_ title: String, _ detail: String) -> some View {
        HStack(alignment: .firstTextBaseline, spacing: 18) {
            Text(title).font(.system(size: 40, weight: .heavy)).foregroundStyle(.white)
            Text(detail).font(.system(size: 18, weight: .semibold)).foregroundStyle(Color(hex: 0x8CC8FF))
        }
    }

    private func sceneHeading(_ title: String, _ detail: String) -> some View {
        VStack(alignment: .leading, spacing: 2) {
            Text(title).font(.system(size: 32, weight: .heavy)).foregroundStyle(.white).lineLimit(1).minimumScaleFactor(0.8)
            Text(detail).font(.system(size: 13.5, weight: .semibold)).foregroundStyle(LinearGradient(colors: [Color(hex: 0x8BC8FF), Color(hex: 0x70DEE3)], startPoint: .leading, endPoint: .trailing)).lineLimit(2).minimumScaleFactor(0.82)
        }
        .frame(width: 680, alignment: .leading)
    }
}

@MainActor
func snapshot<V: View>(_ view: V, width: Int, height: Int) -> CGImage {
    let host = NSHostingView(rootView: view.frame(width: CGFloat(width), height: CGFloat(height)))
    host.frame = NSRect(x: 0, y: 0, width: width, height: height)
    host.appearance = NSAppearance(named: .darkAqua)
    host.layoutSubtreeIfNeeded()
    let rep = host.bitmapImageRepForCachingDisplay(in: host.bounds)!
    host.cacheDisplay(in: host.bounds, to: rep)
    return rep.cgImage!
}

func writePNG(_ image: CGImage, to url: URL) throws {
    guard let destination = CGImageDestinationCreateWithURL(url as CFURL, UTType.png.identifier as CFString, 1, nil) else {
        throw NSError(domain: "PromoTool", code: 1)
    }
    CGImageDestinationAddImage(destination, image, nil)
    guard CGImageDestinationFinalize(destination) else { throw NSError(domain: "PromoTool", code: 2) }
}

func writeGIF(_ images: [CGImage], to url: URL, delay: Double) throws {
    guard let destination = CGImageDestinationCreateWithURL(url as CFURL, UTType.gif.identifier as CFString, images.count, nil) else {
        throw NSError(domain: "PromoTool", code: 3)
    }
    let fileProperties: CFDictionary = [kCGImagePropertyGIFDictionary: [kCGImagePropertyGIFLoopCount: 0]] as CFDictionary
    CGImageDestinationSetProperties(destination, fileProperties)
    let frameProperties: CFDictionary = [kCGImagePropertyGIFDictionary: [
        kCGImagePropertyGIFDelayTime: delay,
        kCGImagePropertyGIFUnclampedDelayTime: delay
    ]] as CFDictionary
    for image in images { CGImageDestinationAddImage(destination, image, frameProperties) }
    guard CGImageDestinationFinalize(destination) else { throw NSError(domain: "PromoTool", code: 4) }
}

func writeJPEG(_ image: CGImage, to url: URL, quality: Double = 0.82) throws {
    guard let destination = CGImageDestinationCreateWithURL(url as CFURL, UTType.jpeg.identifier as CFString, 1, nil) else {
        throw NSError(domain: "PromoTool", code: 5)
    }
    let properties: CFDictionary = [kCGImageDestinationLossyCompressionQuality: quality] as CFDictionary
    CGImageDestinationAddImage(destination, image, properties)
    guard CGImageDestinationFinalize(destination) else { throw NSError(domain: "PromoTool", code: 6) }
}

@main
struct PromoTool {
    @MainActor static func main() throws {
        let args = CommandLine.arguments
        guard args.count >= 4 else {
            fputs("usage: PromoTool <shots-dir> <output-dir> <gif-path>\n", stderr)
            exit(1)
        }
        let shots = ShotStore(directory: URL(fileURLWithPath: args[1], isDirectory: true))
        let output = URL(fileURLWithPath: args[2], isDirectory: true)
        let mode = args.count > 4 ? args[4] : "all"
        try FileManager.default.createDirectory(at: output, withIntermediateDirectories: true)

        let pages: [(String, AnyView, Int, Int)] = [
            ("01-cover.png", AnyView(CoverPromo(shots: shots)), 1080, 1350),
            ("02-live-mix.png", AnyView(LiveMixPromo(shots: shots)), 1080, 1350),
            ("03-set-studio.png", AnyView(SetPromo(shots: shots)), 1080, 1350),
            ("04-cloud.png", AnyView(CloudPromo(shots: shots)), 1080, 1350),
            ("05-themes-details.png", AnyView(ThemesPromo(shots: shots)), 1080, 1350),
            ("06-download.png", AnyView(DownloadPromo(shots: shots)), 1080, 1350),
            ("00-overview.png", AnyView(OverviewPromo(shots: shots)), 1080, 1350)
        ]
        if mode == "overview-only" {
            let image = snapshot(OverviewPromo(shots: shots), width: 1080, height: 1350)
            try writePNG(image, to: output.appendingPathComponent("00-overview.png"))
            print("overview")
            return
        }
        if mode == "scenes-only" {
            for scene in 0..<6 {
                let image = snapshot(DemoFrame(shots: shots, scene: scene, progress: 1), width: 720, height: 405)
                try writeJPEG(image, to: output.appendingPathComponent(String(format: "%02d.jpg", scene + 1)), quality: 0.8)
                print("scene \(scene + 1)")
            }
            return
        }

        if mode != "gif-only" {
            for page in pages {
                let image = snapshot(page.1, width: page.2, height: page.3)
                try writePNG(image, to: output.appendingPathComponent(page.0))
                print("promo \(page.0)")
            }
        }

        let gifURL = URL(fileURLWithPath: args[3])
        try FileManager.default.createDirectory(at: gifURL.deletingLastPathComponent(), withIntermediateDirectories: true)
        var gifFrames: [CGImage] = []
        for scene in 0..<6 {
            for step in [0, 3, 7, 11, 14] {
                let progress = Double(step) / 14.0
                gifFrames.append(snapshot(DemoFrame(shots: shots, scene: scene, progress: progress), width: 360, height: 203))
            }
        }
        try writeGIF(gifFrames, to: gifURL, delay: 0.22)
        print("gif \(gifURL.path)")
    }
}
