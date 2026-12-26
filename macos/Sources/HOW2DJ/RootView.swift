import SwiftUI
import HOW2DJCore

struct RootView: View {
    @EnvironmentObject private var model: AppModel
    @State private var showSettings = false
    @State private var showSetStudio = false
    @State private var showCloud = false

    private var theme: AppTheme { AppTheme(dark: model.darkTheme) }

    var body: some View {
        ZStack {
            theme.background.ignoresSafeArea()
            VStack(spacing: 0) {
                header
                Rectangle().fill(theme.separator).frame(height: 1)
                Group {
                    if model.searchActive {
                        SearchView(theme: theme)
                    } else {
                        MainPanelView(theme: theme)
                    }
                }
                .frame(maxWidth: .infinity, maxHeight: .infinity, alignment: .top)
                Rectangle().fill(theme.separator).frame(height: 1)
                footer
            }
        }
        .preferredColorScheme(model.darkTheme ? .dark : .light)
        .background(WindowAccessor(model: model).frame(width: 0, height: 0))
        .sheet(isPresented: $showSettings) { SettingsView().environmentObject(model) }
        .sheet(isPresented: $showSetStudio) { SetStudioView().environmentObject(model) }
        .sheet(isPresented: $showCloud) { CloudAccountView().environmentObject(model) }
        .onAppear { model.start() }
    }

    private var header: some View {
        HStack(spacing: 4) {
            HStack(spacing: 9) {
                if let penguin = BrandAssets.penguin {
                    Image(nsImage: penguin)
                        .resizable()
                        .interpolation(.high)
                        .scaledToFill()
                        .frame(width: 25, height: 25)
                        .clipShape(RoundedRectangle(cornerRadius: 6, style: .continuous))
                        .overlay(RoundedRectangle(cornerRadius: 6, style: .continuous).stroke(theme.separator, lineWidth: 1))
                }
                Text("HOW 2 DJ")
                    .font(.system(size: 15, weight: .bold))
                    .foregroundStyle(theme.text)
            }
            .padding(.leading, 14)
            Spacer()
            HeaderActionButton(title: model.text("查歌", "Search"), icon: "magnifyingglass", active: model.searchActive) {
                model.searchActive.toggle()
            }
            HeaderActionButton(title: "Set", icon: "music.note.list") { showSetStudio = true }
            HeaderActionButton(title: model.text("云端", "Cloud"), icon: "cloud", active: model.isCloudLoggedIn) { showCloud = true }
            HeaderActionButton(title: model.text("设置", "Settings"), icon: "gearshape") { showSettings = true }
        }
        .padding(.trailing, 10)
        .frame(height: 46)
        .background(theme.surface.opacity(0.94))
    }

    private var footer: some View {
        HStack(spacing: 8) {
            Circle()
                .fill(model.lastError.isEmpty ? theme.green : theme.warning)
                .frame(width: 6, height: 6)
            Text("HOW 2 DJ · Serato · \(model.loadedCountText)")
                .lineLimit(1)
            Spacer()
            if !model.lastError.isEmpty {
                Text(model.lastError)
                    .foregroundStyle(theme.warning)
                    .lineLimit(1)
                    .truncationMode(.middle)
                    .frame(maxWidth: 220, alignment: .trailing)
            } else {
                Label(model.text("只读 SQLite", "Read-only SQLite"), systemImage: "lock.fill")
            }
        }
        .font(.system(size: 10))
        .foregroundStyle(theme.faint)
        .padding(.horizontal, 14)
        .frame(height: 30)
        .background(theme.surface.opacity(0.72))
    }
}
