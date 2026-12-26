import SwiftUI
import AppKit
import HOW2DJCore

enum BrandAssets {
    static let penguin: NSImage? = {
        if let bundled = Bundle.main.url(forResource: "penguin", withExtension: "jpg"),
           let image = NSImage(contentsOf: bundled) {
            return image
        }
        let sourceFile = URL(fileURLWithPath: #filePath)
        let repoRoot = sourceFile
            .deletingLastPathComponent()
            .deletingLastPathComponent()
            .deletingLastPathComponent()
            .deletingLastPathComponent()
        let fallback = repoRoot.appendingPathComponent("windows/penguin.jpg")
        return NSImage(contentsOf: fallback)
    }()
}

struct AppTheme {
    let dark: Bool

    var background: Color { Color(hex: dark ? 0x090B10 : 0xF7F1E4) }
    var surface: Color { Color(hex: dark ? 0x13161D : 0xFFFBF3) }
    var card: Color { Color(hex: dark ? 0x1A1D26 : 0xFFFFFF) }
    var cardHover: Color { Color(hex: dark ? 0x222633 : 0xF8EFE0) }
    var separator: Color { Color(hex: dark ? 0x282C38 : 0xE6DBC8) }
    var text: Color { Color(hex: dark ? 0xF4F4F5 : 0x1F2328) }
    var secondary: Color { Color(hex: dark ? 0x9DA1AD : 0x6D675E) }
    var faint: Color { Color(hex: dark ? 0x6D7180 : 0x9A9287) }
    var accent: Color { Color(hex: 0xF07A2B) }
    var accentSoft: Color { accent.opacity(dark ? 0.18 : 0.12) }
    var blue: Color { Color(hex: 0x65A9FF) }
    var green: Color { Color(hex: 0x58D68D) }
    var warning: Color { Color(hex: 0xF5B041) }
}

extension Color {
    init(hex: Int, alpha: Double = 1) {
        self.init(.sRGB,
                  red: Double((hex >> 16) & 0xFF) / 255,
                  green: Double((hex >> 8) & 0xFF) / 255,
                  blue: Double(hex & 0xFF) / 255,
                  opacity: alpha)
    }
}

struct HeaderActionButton: View {
    @EnvironmentObject private var model: AppModel
    let title: String
    let icon: String
    var active = false
    let action: () -> Void

    var body: some View {
        let theme = AppTheme(dark: model.darkTheme)
        Button(action: action) {
            HStack(spacing: 5) {
                Image(systemName: icon).font(.system(size: 11, weight: .medium))
                Text(title).font(.system(size: 12, weight: .medium))
            }
            .foregroundStyle(active ? theme.accent : theme.secondary)
            .padding(.horizontal, 9)
            .padding(.vertical, 6)
            .background((active ? theme.accentSoft : Color.clear), in: RoundedRectangle(cornerRadius: 7, style: .continuous))
        }
        .buttonStyle(.plain)
        .help(title)
    }
}

struct CoverView: View {
    let image: NSImage?
    let size: CGFloat
    let theme: AppTheme

    var body: some View {
        Group {
            if let image {
                Image(nsImage: image)
                    .resizable()
                    .interpolation(.high)
                    .scaledToFill()
            } else {
                ZStack {
                    LinearGradient(colors: [theme.blue.opacity(0.8), theme.accent.opacity(0.9)], startPoint: .topLeading, endPoint: .bottomTrailing)
                    Image(systemName: "music.note")
                        .font(.system(size: size * 0.34, weight: .semibold))
                        .foregroundStyle(.white.opacity(0.9))
                }
            }
        }
        .frame(width: size, height: size)
        .clipShape(RoundedRectangle(cornerRadius: size * 0.14, style: .continuous))
        .overlay(RoundedRectangle(cornerRadius: size * 0.14, style: .continuous).stroke(theme.separator.opacity(0.8), lineWidth: 1))
    }
}

struct SongRow: View {
    @EnvironmentObject private var model: AppModel
    let track: Track
    let subtitle: String
    let right: String
    var secondarySubtitle: String? = nil
    let theme: AppTheme
    let onSelect: () -> Void

    @State private var hovered = false

    var body: some View {
        Button(action: onSelect) {
            HStack(spacing: 12) {
                CoverView(image: model.coverImage(for: track), size: 48, theme: theme)
                VStack(alignment: .leading, spacing: 4) {
                    Text(track.name.isEmpty ? model.text("未知曲目", "Unknown track") : track.name)
                        .font(.system(size: 15, weight: .semibold))
                        .foregroundStyle(theme.text)
                        .lineLimit(1)
                    Text(track.artist.isEmpty ? model.text("未知艺人", "Unknown artist") : track.artist)
                        .font(.system(size: 12))
                        .foregroundStyle(theme.secondary)
                        .lineLimit(1)
                    if !subtitle.isEmpty || !right.isEmpty {
                        HStack(spacing: 6) {
                            if let secondarySubtitle, !secondarySubtitle.isEmpty {
                                Text(secondarySubtitle).foregroundStyle(theme.blue)
                                Text("·").foregroundStyle(theme.faint)
                            }
                            Text(subtitle).foregroundStyle(theme.secondary)
                        }
                        .font(.system(size: 11))
                        .lineLimit(1)
                    }
                }
                Spacer(minLength: 8)
                Text(right)
                    .font(.system(size: 13, weight: .semibold, design: .rounded))
                    .foregroundStyle(theme.text)
                    .lineLimit(1)
                    .frame(minWidth: 118, alignment: .trailing)
            }
            .padding(.horizontal, 12)
            .padding(.vertical, 10)
            .background(hovered ? theme.cardHover : theme.card, in: RoundedRectangle(cornerRadius: 12, style: .continuous))
            .overlay(RoundedRectangle(cornerRadius: 12, style: .continuous).stroke(theme.separator.opacity(hovered ? 0.9 : 0.55), lineWidth: 1))
            .contentShape(Rectangle())
        }
        .buttonStyle(.plain)
        .onHover { hovered = $0 }
        .contextMenu {
            Menu(model.text("曲风", "Style")) {
                ForEach(TrackStyles.all, id: \.self) { style in
                    Button(style) { model.setStyle(style, for: track) }
                }
                Divider()
                Button(model.text("恢复自动判断", "Reset automatic")) { model.setStyle(nil, for: track) }
            }
            Button(model.text("在 Finder 中显示", "Reveal in Finder")) { model.openInFinder(track) }
        }
    }
}

struct EmptyStateView: View {
    let icon: String
    let title: String
    let detail: String
    let theme: AppTheme

    var body: some View {
        VStack(spacing: 12) {
            Image(systemName: icon)
                .font(.system(size: 34, weight: .light))
                .foregroundStyle(theme.faint)
            Text(title).font(.system(size: 15, weight: .semibold)).foregroundStyle(theme.text)
            Text(detail)
                .font(.system(size: 12))
                .foregroundStyle(theme.secondary)
                .multilineTextAlignment(.center)
                .lineSpacing(3)
                .frame(maxWidth: 390)
        }
        .frame(maxWidth: .infinity, maxHeight: .infinity)
        .padding(30)
    }
}
