import SwiftUI
import HOW2DJCore

struct MainPanelView: View {
    @EnvironmentObject private var model: AppModel
    let theme: AppTheme

    var body: some View {
        VStack(spacing: 0) {
            CurrentTrackCard(theme: theme)
            Rectangle().fill(theme.separator).frame(height: 1)
            tabBar
            Rectangle().fill(theme.separator).frame(height: 1)
            content
        }
        .background(theme.background)
        .frame(maxWidth: .infinity, maxHeight: .infinity, alignment: .top)
    }

    private var tabBar: some View {
        HStack(spacing: 2) {
            HStack(spacing: 0) {
                ForEach(RecommendationTab.allCases) { tab in
                    Button {
                        model.selectedTab = tab
                    } label: {
                        Text(tab.title(model.language))
                            .font(.system(size: 12, weight: model.selectedTab == tab ? .semibold : .medium))
                            .foregroundStyle(model.selectedTab == tab ? theme.accent : theme.secondary)
                            .padding(.horizontal, 7)
                            .frame(height: 36)
                            .overlay(alignment: .bottom) {
                                if model.selectedTab == tab {
                                    Rectangle().fill(theme.accent).frame(height: 2).padding(.horizontal, 5)
                                }
                            }
                    }
                    .buttonStyle(.plain)
                }
            }
            Spacer(minLength: 2)
            Button(model.text("同曲风", "Same style")) {
                model.sameStyle.toggle()
            }
            .font(.system(size: 11, weight: .medium))
            .foregroundStyle(model.sameStyle ? theme.accent : theme.secondary)
            .buttonStyle(.plain)
            .padding(.horizontal, 6)
            .help(model.text("只显示与当前歌曲相同曲风的歌曲", "Only show tracks with the current style"))

            Button(model.text("换一组", "Shuffle")) {
                model.rotateRecommendations()
            }
            .font(.system(size: 11, weight: .medium))
            .foregroundStyle(theme.secondary)
            .buttonStyle(.plain)
            .padding(.horizontal, 7)
            .disabled(model.selectedTab == .occurrences || model.selectedTab == .cloud || model.recommendationTotal(for: model.selectedTab) <= 8)
            .opacity(model.selectedTab == .occurrences || model.selectedTab == .cloud || model.recommendationTotal(for: model.selectedTab) <= 8 ? 0.35 : 1)
        }
        .padding(.horizontal, 8)
        .background(theme.surface.opacity(0.45))
    }

    @ViewBuilder private var content: some View {
        if let track = model.effectiveTrack {
            switch model.selectedTab {
            case .occurrences:
                OccurrenceView(track: track, theme: theme)
            case .cloud:
                CloudRecommendationsView(track: track, theme: theme)
            default:
                RecommendationListView(theme: theme)
            }
        } else {
            EmptyStateView(
                icon: model.lastError.isEmpty ? "headphones" : "exclamationmark.triangle",
                title: model.lastError.isEmpty ? model.text("等待 Serato 播放", "Waiting for Serato") : model.text("曲库读取失败", "Library unavailable"),
                detail: model.lastError.isEmpty
                    ? model.text("启动 Serato DJ Lite / Pro 并播放一首歌，小窗会自动显示当前歌曲和下一首建议。\n曲库文件：\(model.dbPath)", "Start Serato DJ Lite / Pro and play a track. The library path is:\n\(model.dbPath)")
                    : model.lastError,
                theme: theme
            )
        }
    }
}

struct CurrentTrackCard: View {
    @EnvironmentObject private var model: AppModel
    let theme: AppTheme

    var body: some View {
        Group {
            if let track = model.effectiveTrack {
                loaded(track)
            } else {
                HStack(spacing: 14) {
                    CoverView(image: nil, size: 88, theme: theme)
                    VStack(alignment: .leading, spacing: 6) {
                        Text(model.text("等待播放", "Waiting"))
                            .font(.system(size: 11, weight: .medium))
                            .foregroundStyle(theme.secondary)
                        Text("HOW 2 DJ")
                            .font(.system(size: 22, weight: .bold))
                            .foregroundStyle(theme.text)
                        Text(model.text("Serato 开始播放后会自动跟随", "Follows Serato automatically once playback begins"))
                            .font(.system(size: 12))
                            .foregroundStyle(theme.secondary)
                    }
                    Spacer()
                }
                .padding(.horizontal, 16)
                .padding(.vertical, 14)
            }
        }
        .background(theme.surface.opacity(0.58))
    }

    private func loaded(_ track: Track) -> some View {
        HStack(alignment: .top, spacing: 14) {
            CoverView(image: model.coverImage(for: track), size: 88, theme: theme)
            VStack(alignment: .leading, spacing: 5) {
                HStack(spacing: 6) {
                    Circle()
                        .fill(model.isShowingSelection ? theme.warning : (model.snapshot.playing ? theme.green : theme.faint))
                        .frame(width: 6, height: 6)
                    Text(statusText).font(.system(size: 10, weight: .medium)).foregroundStyle(theme.secondary)
                    if model.isShowingSelection {
                        Button(model.text("回到现场", "Back to live")) { model.returnToLive() }
                            .font(.system(size: 10, weight: .medium))
                            .foregroundStyle(theme.accent)
                            .buttonStyle(.plain)
                    }
                }
                Text(track.name.isEmpty ? model.text("未知曲目", "Unknown track") : track.name)
                    .font(.system(size: 22, weight: .bold))
                    .foregroundStyle(theme.text)
                    .lineLimit(1)
                Text(track.artist.isEmpty ? model.text("未知艺人", "Unknown artist") : track.artist)
                    .font(.system(size: 13))
                    .foregroundStyle(theme.secondary)
                    .lineLimit(1)
                HStack(spacing: 6) {
                    Menu {
                        ForEach(TrackStyles.all, id: \.self) { style in
                            Button(style) { model.setStyle(style, for: track) }
                        }
                        Divider()
                        Button(model.text("恢复自动判断", "Reset automatic")) { model.setStyle(nil, for: track) }
                    } label: {
                        HStack(spacing: 4) {
                            Text(model.text("曲风", "Style") + ": " + styleTitle(track.style))
                            Image(systemName: "chevron.down").font(.system(size: 8, weight: .bold))
                        }
                        .font(.system(size: 11, weight: .medium))
                        .foregroundStyle(theme.accent)
                    }
                    .menuStyle(.borderlessButton)
                    .fixedSize()
                    .help(model.text("点击或右键修改曲风", "Click to change style"))
                }
            }
            Spacer(minLength: 8)
            VStack(alignment: .trailing, spacing: 2) {
                HStack(alignment: .firstTextBaseline, spacing: 4) {
                    Text(track.bpmText)
                        .font(.system(size: 30, weight: .bold, design: .rounded))
                        .foregroundStyle(theme.text)
                    Text("BPM").font(.system(size: 11, weight: .semibold)).foregroundStyle(theme.secondary)
                }
                Text(track.keyText)
                    .font(.system(size: 13, weight: .medium))
                    .foregroundStyle(theme.text)
                    .lineLimit(1)
                    .padding(.top, 2)
                if track.playCount > 0 {
                    Text(model.text("播放 \(track.playCount) 次", "Played \(track.playCount) times"))
                        .font(.system(size: 10))
                        .foregroundStyle(theme.faint)
                }
            }
            .frame(minWidth: 122, alignment: .trailing)
        }
        .padding(.horizontal, 16)
        .padding(.vertical, 14)
    }

    private var statusText: String {
        if model.isShowingSelection { return model.text("已选中 · 可查看接歌建议", "Selected · recommendations below") }
        if model.snapshot.playing { return model.text("正在播放", "Now playing") }
        return model.text("上一次播放", "Last played")
    }

    private func styleTitle(_ style: String) -> String {
        guard model.language == .en else { return style }
        switch style {
        case TrackStyles.electronic: return "Electronic/Dance"
        case TrackStyles.band: return "Rock/Band"
        case TrackStyles.indie: return "Indie/Folk"
        case TrackStyles.other: return "Other"
        default: return style
        }
    }
}

struct RecommendationListView: View {
    @EnvironmentObject private var model: AppModel
    let theme: AppTheme

    var body: some View {
        let recs = model.recommendations(tab: model.selectedTab, page: model.page, pageSize: 8)
        ScrollView {
            LazyVStack(spacing: 8) {
                if recs.isEmpty {
                    EmptyStateView(icon: emptyIcon, title: emptyTitle, detail: emptyDetail, theme: theme)
                        .frame(minHeight: 310)
                } else {
                    ForEach(recs) { rec in
                        SongRow(track: rec.track, subtitle: rec.sub, right: rec.right, theme: theme) {
                            model.selectedTrackId = rec.track.id
                        }
                    }
                }
            }
            .padding(.horizontal, 12)
            .padding(.vertical, 12)
        }
        .background(theme.background)
        .frame(maxWidth: .infinity, maxHeight: .infinity, alignment: .top)
    }

    private var emptyIcon: String {
        switch model.selectedTab {
        case .frequent: return "arrow.triangle.2.circlepath"
        case .newTracks: return "sparkles"
        case .longUnplayed: return "clock.arrow.circlepath"
        default: return "wand.and.stars"
        }
    }

    private var emptyTitle: String {
        switch model.selectedTab {
        case .frequent: return model.text("还没有常接记录", "No frequent transitions yet")
        case .newTracks: return model.text("没有可显示的新歌", "No new tracks")
        case .longUnplayed: return model.text("没有符合条件的歌曲", "No matching tracks")
        default: return model.text("没有可推荐的下一首", "No next-track suggestions")
        }
    }

    private var emptyDetail: String {
        switch model.selectedTab {
        case .frequent: return model.text("多切几次歌后，这里会显示这首歌之后最常接的歌曲。", "Mix a few transitions and the tracks played after this one will appear here.")
        case .newTracks: return model.text("关闭「同曲风」可以看到所有新加入的歌曲。", "Turn off Same style to see every recently added track.")
        case .longUnplayed: return model.text("试试关闭「同曲风」筛选。", "Try turning off the Same style filter.")
        default: return model.text("曲库中需要有已分析 BPM 的其他歌曲。", "Other tracks in the library need analyzed BPM values.")
        }
    }
}

struct OccurrenceView: View {
    @EnvironmentObject private var model: AppModel
    let track: Track
    let theme: AppTheme
    @State private var offsetFromLatest = 0

    private var occurrences: [Occurrence] { model.occurrences(for: track) }

    var body: some View {
        let values = occurrences
        ScrollView {
            if values.isEmpty {
                EmptyStateView(
                    icon: "arrow.left.arrow.right",
                    title: model.text("还没有这首歌的接歌记录", "No transitions for this track yet"),
                    detail: model.text("Serato 写入历史后，这里会显示上一次这首歌的上一首与下一首。\n在播放中切换歌曲后，本地接歌记忆也会立即更新常接与下一首推荐。", "Once Serato writes history, the previous and next tracks around this track appear here. New live transitions also update recommendations immediately."),
                    theme: theme
                )
                .frame(minHeight: 330)
            } else {
                let safeOffset = min(offsetFromLatest, max(0, values.count - 1))
                let occurrence = values[values.count - 1 - safeOffset]
                VStack(spacing: 10) {
                    HStack {
                        Text(dateText(occurrence.timeUnix))
                            .font(.system(size: 13, weight: .bold))
                            .foregroundStyle(theme.text)
                        Spacer()
                        Button(model.text("更早一次", "Earlier")) { offsetFromLatest = min(offsetFromLatest + 1, values.count - 1) }
                            .disabled(safeOffset >= values.count - 1)
                        Button(model.text("更晚一次", "Later")) { offsetFromLatest = max(offsetFromLatest - 1, 0) }
                            .disabled(safeOffset <= 0)
                    }
                    .font(.system(size: 10, weight: .medium))
                    .buttonStyle(OccurrenceNavButtonStyle(theme: theme))
                    .padding(.bottom, 2)

                    OccurrenceTrackCard(label: model.text("上一首", "Previous"), trackID: occurrence.prevId, theme: theme)
                    OccurrenceTrackCard(label: model.text("下一首", "Next"), trackID: occurrence.nextId, theme: theme)
                }
                .padding(.horizontal, 14)
                .padding(.vertical, 13)
            }
        }
        .background(theme.background)
        .frame(maxWidth: .infinity, maxHeight: .infinity, alignment: .top)
        .onChange(of: track.id) { _, _ in offsetFromLatest = 0 }
        .onChange(of: values.count) { _, _ in offsetFromLatest = min(offsetFromLatest, max(0, values.count - 1)) }
    }

    private func dateText(_ unix: Int64) -> String {
        let formatter = DateFormatter()
        formatter.locale = Locale(identifier: "en_US_POSIX")
        formatter.dateFormat = "yyyy.MM.dd HH:mm"
        return unix > 0 ? formatter.string(from: Date(timeIntervalSince1970: Double(unix))) : "--"
    }
}

struct OccurrenceNavButtonStyle: ButtonStyle {
    let theme: AppTheme
    func makeBody(configuration: Configuration) -> some View {
        configuration.label
            .foregroundStyle(configuration.isPressed ? theme.text : theme.secondary)
            .padding(.horizontal, 10)
            .padding(.vertical, 5)
            .background(theme.card, in: Capsule())
            .opacity(configuration.isPressed ? 0.75 : 1)
    }
}

struct OccurrenceTrackCard: View {
    @EnvironmentObject private var model: AppModel
    let label: String
    let trackID: Int64
    let theme: AppTheme

    var body: some View {
        if trackID > 0, let track = model.libraryTrack(id: trackID) {
            SongRow(track: track, subtitle: track.artist, right: "\(track.bpmText) BPM · \(track.camelot.isEmpty ? track.key : track.camelot)", secondarySubtitle: label, theme: theme) {
                model.selectedTrackId = track.id
            }
        } else {
            HStack(spacing: 12) {
                Text(label)
                    .font(.system(size: 12, weight: .medium))
                    .foregroundStyle(theme.secondary)
                    .frame(width: 58, alignment: .leading)
                Text(model.text("没有记录", "Not recorded"))
                    .font(.system(size: 13))
                    .foregroundStyle(theme.faint)
                Spacer()
            }
            .padding(14)
            .background(theme.card, in: RoundedRectangle(cornerRadius: 12, style: .continuous))
            .overlay(RoundedRectangle(cornerRadius: 12, style: .continuous).stroke(theme.separator.opacity(0.55), lineWidth: 1))
        }
    }
}

struct CloudRecommendationsView: View {
    @EnvironmentObject private var model: AppModel
    let track: Track
    let theme: AppTheme

    var body: some View {
        ScrollView {
            VStack(spacing: 8) {
                HStack {
                    Text(model.text("其他 DJ 在这首歌之后常接", "What other DJs play after this track"))
                        .font(.system(size: 11, weight: .medium))
                        .foregroundStyle(theme.secondary)
                    Spacer()
                    Button {
                        Task { await model.refreshCloudRecommendations() }
                    } label: {
                        Label(model.text("刷新", "Refresh"), systemImage: "arrow.clockwise")
                    }
                    .buttonStyle(.plain)
                    .font(.system(size: 11, weight: .medium))
                    .foregroundStyle(theme.blue)
                    .disabled(model.cloudRecLoading)
                }
                .padding(.horizontal, 4)

                if model.cloudRecLoading {
                    ProgressView(model.text("正在读取云端推荐…", "Loading cloud suggestions…"))
                        .controlSize(.small)
                        .padding(.top, 60)
                } else if !model.cloudRecError.isEmpty {
                    EmptyStateView(icon: "icloud.slash", title: model.text("云端推荐暂不可用", "Cloud suggestions unavailable"), detail: model.cloudRecError, theme: theme)
                        .frame(minHeight: 280)
                } else if model.cloudRecommendations.isEmpty {
                    EmptyStateView(icon: "cloud", title: model.text("云端暂无这首歌的接歌数据", "No cloud transitions for this track yet"), detail: model.text("登录并把接歌历史上传到云端后，其他 DJ 也能看到你的接歌习惯。", "Sign in and upload your history to contribute transitions for other DJs."), theme: theme)
                        .frame(minHeight: 280)
                } else {
                    ForEach(model.cloudRecommendations) { item in
                        cloudRow(item)
                    }
                }
            }
            .padding(.horizontal, 12)
            .padding(.vertical, 12)
        }
        .background(theme.background)
        .frame(maxWidth: .infinity, maxHeight: .infinity, alignment: .top)
        .task(id: "\(track.cloudKey)-\(model.isCloudLoggedIn)") {
            await model.refreshCloudRecommendations()
        }
    }

    private func cloudRow(_ item: CloudRecItem) -> some View {
        let local = model.findByCloudKey(item.nextTrackKey)
        let stats = model.text("\(item.djCount) 位 DJ · 占 \(Int((item.share * 100).rounded()))%", "\(item.djCount) DJs · \(Int((item.share * 100).rounded()))%")
            + (item.avgSeconds >= 0 ? model.text(" · 平均 \(formatSeconds(item.avgSeconds)) 接入", " · avg \(formatSeconds(item.avgSeconds))") : "")
        return Group {
            if let local {
                SongRow(track: local, subtitle: stats, right: "\(local.bpmText) BPM · \(local.camelot.isEmpty ? local.key : local.camelot)", theme: theme) {
                    model.selectedTrackId = local.id
                }
            } else {
                HStack(spacing: 12) {
                    CoverView(image: nil, size: 48, theme: theme)
                    VStack(alignment: .leading, spacing: 4) {
                        Text(item.title.isEmpty ? model.text("未知曲目", "Unknown track") : item.title)
                            .font(.system(size: 15, weight: .semibold)).foregroundStyle(theme.text).lineLimit(1)
                        Text(item.artist.isEmpty ? model.text("未知艺人", "Unknown artist") : item.artist)
                            .font(.system(size: 12)).foregroundStyle(theme.secondary).lineLimit(1)
                        Text(model.text("歌曲缺失", "Missing from library") + " · " + stats)
                            .font(.system(size: 11)).foregroundStyle(theme.warning).lineLimit(1)
                    }
                    Spacer()
                    Text("\(item.bpm > 0 ? String(format: "%.0f", item.bpm) : "--") BPM · \(item.key)")
                        .font(.system(size: 13, weight: .semibold, design: .rounded))
                        .foregroundStyle(theme.secondary)
                }
                .padding(.horizontal, 12)
                .padding(.vertical, 10)
                .background(theme.card.opacity(0.72), in: RoundedRectangle(cornerRadius: 12, style: .continuous))
                .overlay(RoundedRectangle(cornerRadius: 12, style: .continuous).stroke(theme.separator.opacity(0.55), lineWidth: 1))
            }
        }
    }
}

struct SearchView: View {
    @EnvironmentObject private var model: AppModel
    let theme: AppTheme
    @FocusState private var searchFocused: Bool

    var body: some View {
        let results = model.search(model.searchText, max: 60)
        VStack(spacing: 0) {
            HStack(spacing: 8) {
                Image(systemName: "magnifyingglass").foregroundStyle(theme.secondary)
                TextField(model.text("输入歌名、歌手或专辑，回车选中第一首", "Search title, artist or album; press Return to select"), text: $model.searchText)
                    .textFieldStyle(.plain)
                    .font(.system(size: 13))
                    .focused($searchFocused)
                    .onSubmit {
                        if let first = results.first {
                            model.selectedTrackId = first.id
                            model.searchActive = false
                        }
                    }
                if !model.searchText.isEmpty {
                    Button { model.searchText = "" } label: { Image(systemName: "xmark.circle.fill") }
                        .buttonStyle(.plain).foregroundStyle(theme.faint)
                }
                Button(model.text("关闭", "Close")) { model.searchActive = false }
                    .buttonStyle(.plain)
                    .font(.system(size: 11, weight: .medium))
                    .foregroundStyle(theme.secondary)
            }
            .padding(.horizontal, 14)
            .frame(height: 42)
            .background(theme.card)
            Rectangle().fill(theme.separator).frame(height: 1)
            ScrollView {
                LazyVStack(spacing: 8) {
                    if model.searchText.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty {
                        EmptyStateView(icon: "magnifyingglass", title: model.text("查歌", "Search"), detail: model.text("输入关键词后会立即在本地曲库中查找。", "Type to search your local library instantly."), theme: theme)
                            .frame(minHeight: 340)
                    } else if results.isEmpty {
                        EmptyStateView(icon: "music.note", title: model.text("没有找到歌曲", "No tracks found"), detail: model.searchText, theme: theme)
                            .frame(minHeight: 340)
                    } else {
                        ForEach(results) { track in
                            SongRow(track: track, subtitle: track.album, right: "\(track.bpmText) BPM · \(track.camelot.isEmpty ? track.key : track.camelot)", theme: theme) {
                                model.selectedTrackId = track.id
                            }
                        }
                    }
                }
                .padding(.horizontal, 12)
                .padding(.vertical, 12)
            }
        }
        .background(theme.background)
        .frame(maxWidth: .infinity, maxHeight: .infinity, alignment: .top)
        .onAppear { DispatchQueue.main.async { searchFocused = true } }
        .onExitCommand { model.searchActive = false }
    }
}
