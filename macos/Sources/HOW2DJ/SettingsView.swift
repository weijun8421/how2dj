import SwiftUI
import AppKit
import UniformTypeIdentifiers
import HOW2DJCore

struct SettingsView: View {
    @EnvironmentObject private var model: AppModel
    @Environment(\.dismiss) private var dismiss
    @State private var showAbout = false
    @State private var showCloudAccount = false

    private var theme: AppTheme { AppTheme(dark: model.darkTheme) }

    var body: some View {
        VStack(spacing: 0) {
            HStack {
                Text(model.text("HOW 2 DJ 设置", "HOW 2 DJ Settings"))
                    .font(.system(size: 22, weight: .bold))
                    .foregroundStyle(theme.text)
                Spacer()
                Button(model.text("完成", "Done")) { dismiss() }
                    .keyboardShortcut(.defaultAction)
            }
            .padding(.horizontal, 24)
            .padding(.vertical, 18)
            Rectangle().fill(theme.separator).frame(height: 1)

            ScrollView {
                VStack(alignment: .leading, spacing: 22) {
                    section(model.text("数据源", "Source")) {
                        HStack {
                            Label("Serato DJ Lite / Pro", systemImage: "hifispeaker.2.fill")
                                .foregroundStyle(theme.text)
                            Spacer()
                            Text(model.text("macOS 原生适配", "Native macOS"))
                                .font(.system(size: 11, weight: .medium))
                                .foregroundStyle(theme.green)
                        }
                        Text(model.text("macOS 版仅支持 Serato 新版 master.sqlite（Serato DJ 4.x/5.x 及新版 Lite）。数据库以只读方式打开，不会修改 Serato 数据。", "The macOS build supports Serato's newer master.sqlite library (Serato DJ 4.x/5.x and newer Lite). The database is opened read-only."))
                            .font(.system(size: 12))
                            .foregroundStyle(theme.secondary)
                            .fixedSize(horizontal: false, vertical: true)
                        pathField(model.dbPath)
                        HStack {
                            Button(model.text("更改曲库…", "Change Library…")) { chooseDatabase() }
                            Button(model.text("恢复默认", "Reset to Default")) { model.resetDatabasePath() }
                            Spacer()
                            Button(model.text("在 Finder 中显示", "Reveal in Finder")) {
                                NSWorkspace.shared.activateFileViewerSelecting([URL(fileURLWithPath: model.dbPath)])
                            }
                        }
                    }

                    section(model.text("界面", "Appearance")) {
                        HStack {
                            Text(model.text("主题", "Theme")).foregroundStyle(theme.text)
                            Spacer()
                            Picker("", selection: Binding(get: { model.darkTheme }, set: { model.setTheme(dark: $0) })) {
                                Text(model.text("暗色", "Dark")).tag(true)
                                Text(model.text("亮色（奶油纸）", "Cream Light")).tag(false)
                            }
                            .labelsHidden()
                            .pickerStyle(.segmented)
                            .frame(width: 230)
                        }
                        HStack {
                            Text(model.text("语言", "Language")).foregroundStyle(theme.text)
                            Spacer()
                            Picker("", selection: Binding(get: { model.language }, set: { model.setLanguage($0) })) {
                                ForEach(AppLanguage.allCases) { language in Text(language.title).tag(language) }
                            }
                            .labelsHidden()
                            .frame(width: 140)
                        }
                        Toggle(model.text("窗口始终置顶", "Keep window on top"), isOn: Binding(get: { model.topMost }, set: { newValue in if newValue != model.topMost { model.toggleTopMost() } }))
                            .toggleStyle(.switch)
                            .foregroundStyle(theme.text)
                    }

                    section(model.text("本地状态", "Local State")) {
                        Text(model.text("接歌记忆、曲风修改、Set 和设置保存在以下 state.json。云端令牌保存在 macOS 钥匙串。", "Transitions, style overrides, Sets and settings live in state.json. Cloud tokens are stored in the macOS Keychain."))
                            .font(.system(size: 12))
                            .foregroundStyle(theme.secondary)
                            .fixedSize(horizontal: false, vertical: true)
                        pathField(model.statePath)
                        HStack {
                            Button(model.text("更改位置…", "Change Location…")) { chooseDataDirectory() }
                            Button(model.text("恢复默认", "Reset to Default")) { model.resetDataDirectory() }
                            Spacer()
                            Button(model.text("打开所在文件夹", "Open Folder")) {
                                NSWorkspace.shared.activateFileViewerSelecting([URL(fileURLWithPath: model.statePath)])
                            }
                        }
                    }

                    section(model.text("云端账号", "Cloud Account")) {
                        Button {
                            showCloudAccount = true
                        } label: {
                            HStack(spacing: 10) {
                                Image(systemName: model.isCloudLoggedIn ? "checkmark.icloud.fill" : "icloud")
                                    .font(.system(size: 16))
                                    .foregroundStyle(model.isCloudLoggedIn ? theme.green : theme.secondary)
                                VStack(alignment: .leading, spacing: 2) {
                                    Text(model.isCloudLoggedIn ? model.cloudEmail : model.text("未登录", "Not signed in"))
                                        .font(.system(size: 13, weight: .semibold))
                                        .foregroundStyle(theme.text)
                                    Text(model.text("点击管理账号、配置同步与接歌历史", "Open account, settings sync and mix history"))
                                        .font(.system(size: 10))
                                        .foregroundStyle(theme.secondary)
                                }
                                Spacer()
                                Image(systemName: "chevron.right")
                                    .font(.system(size: 11, weight: .semibold))
                                    .foregroundStyle(theme.faint)
                            }
                            .padding(.horizontal, 10)
                            .frame(maxWidth: .infinity, minHeight: 46, maxHeight: 46, alignment: .leading)
                            .background(theme.surface, in: RoundedRectangle(cornerRadius: 8, style: .continuous))
                            .overlay(RoundedRectangle(cornerRadius: 8, style: .continuous).stroke(theme.separator.opacity(0.7), lineWidth: 1))
                            .contentShape(Rectangle())
                        }
                        .buttonStyle(.plain)
                    }

                    section(model.text("关于", "About")) {
                        Button {
                            showAbout = true
                        } label: {
                            HStack(spacing: 7) {
                                Image(systemName: "info.circle")
                                Text(model.text("关于 HOW 2 DJ", "About HOW 2 DJ"))
                            }
                            .frame(width: 174, height: 32, alignment: .center)
                        }
                        .buttonStyle(.bordered)
                    }
                }
                .padding(24)
            }
        }
        .frame(width: 650, height: 700)
        .background(theme.background)
        .preferredColorScheme(model.darkTheme ? .dark : .light)
        .sheet(isPresented: $showAbout) { AboutView().environmentObject(model) }
        .sheet(isPresented: $showCloudAccount) { CloudAccountView().environmentObject(model) }
    }

    @ViewBuilder private func section<Content: View>(_ title: String, @ViewBuilder content: () -> Content) -> some View {
        VStack(alignment: .leading, spacing: 11) {
            Text(title)
                .font(.system(size: 13, weight: .bold))
                .foregroundStyle(theme.text)
            VStack(alignment: .leading, spacing: 10, content: content)
                .padding(14)
                .frame(maxWidth: .infinity, alignment: .leading)
                .background(theme.card, in: RoundedRectangle(cornerRadius: 12, style: .continuous))
                .overlay(RoundedRectangle(cornerRadius: 12, style: .continuous).stroke(theme.separator.opacity(0.7), lineWidth: 1))
        }
    }

    private func pathField(_ path: String) -> some View {
        Text(path)
            .font(.system(size: 11, design: .monospaced))
            .foregroundStyle(theme.secondary)
            .textSelection(.enabled)
            .lineLimit(1)
            .truncationMode(.middle)
            .padding(.horizontal, 9)
            .frame(maxWidth: .infinity, minHeight: 30, alignment: .leading)
            .background(theme.surface, in: RoundedRectangle(cornerRadius: 7, style: .continuous))
            .overlay(RoundedRectangle(cornerRadius: 7, style: .continuous).stroke(theme.separator, lineWidth: 1))
    }

    private func chooseDatabase() {
        let panel = NSOpenPanel()
        panel.title = model.text("选择 Serato master.sqlite", "Choose Serato master.sqlite")
        panel.canChooseFiles = true
        panel.canChooseDirectories = false
        panel.allowsMultipleSelection = false
        if let type = UTType(filenameExtension: "sqlite") { panel.allowedContentTypes = [type, .database] }
        panel.directoryURL = URL(fileURLWithPath: model.dbPath).deletingLastPathComponent()
        if panel.runModal() == .OK, let url = panel.url { model.setDatabasePath(url.path) }
    }

    private func chooseDataDirectory() {
        let panel = NSOpenPanel()
        panel.title = model.text("选择接歌数据保存文件夹", "Choose data folder")
        panel.canChooseFiles = false
        panel.canChooseDirectories = true
        panel.canCreateDirectories = true
        panel.allowsMultipleSelection = false
        panel.directoryURL = URL(fileURLWithPath: model.stateDirectory)
        if panel.runModal() == .OK, let url = panel.url { model.setDataDirectory(url.path) }
    }
}

private extension Font {
    static func weight(_ weight: Font.Weight) -> Font { .system(size: 14, weight: weight) }
}
