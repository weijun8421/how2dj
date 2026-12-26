import SwiftUI
import HOW2DJCore

private enum SetStudioMode: String, CaseIterable, Identifiable {
    case mine
    case publicSets
    var id: String { rawValue }
    @MainActor func title(_ model: AppModel) -> String {
        self == .mine ? model.text("我的 Set", "My Sets") : model.text("公共 Set", "Public Sets")
    }
}

struct SetStudioView: View {
    @EnvironmentObject private var model: AppModel
    @Environment(\.dismiss) private var dismiss
    @State private var mode: SetStudioMode = .mine
    @State private var selectedSetId: String?
    @State private var selectedItemIndex: Int?
    @State private var showAddSearch = false
    @State private var trackQuery = ""

    private var theme: AppTheme { AppTheme(dark: model.darkTheme) }
    private var selectedSet: MixSet? { selectedSetId.flatMap { model.set(with: $0) } }

    var body: some View {
        VStack(spacing: 0) {
            header
            Rectangle().fill(theme.separator).frame(height: 1)
            if mode == .mine {
                HStack(spacing: 0) {
                    sidebar
                    Rectangle().fill(theme.separator).frame(width: 1)
                    detail
                }
            } else {
                publicSetsView
            }
        }
        .frame(width: 1080, height: 740)
        .background(theme.background)
        .preferredColorScheme(model.darkTheme ? .dark : .light)
        .onAppear {
            if selectedSetId == nil { selectedSetId = model.sets.first?.localId }
        }
    }

    private var header: some View {
        HStack(spacing: 14) {
            ZStack {
                RoundedRectangle(cornerRadius: 10, style: .continuous)
                    .fill(LinearGradient(colors: [Color(hex: 0x65A9FF), Color(hex: 0x2C6ECB)], startPoint: .topLeading, endPoint: .bottomTrailing))
                Image(systemName: "music.note.list").font(.system(size: 17, weight: .semibold)).foregroundStyle(.white)
            }
            .frame(width: 38, height: 38)
            VStack(alignment: .leading, spacing: 2) {
                Text("HOW 2 DJ · SET STUDIO").font(.system(size: 10, weight: .bold)).foregroundStyle(theme.blue)
                Text(model.text("Set 编排与分享", "Set Planning & Sharing")).font(.system(size: 21, weight: .bold)).foregroundStyle(theme.text)
            }
            Spacer()
            Picker("", selection: $mode) {
                ForEach(SetStudioMode.allCases) { value in Text(value.title(model)).tag(value) }
            }
            .labelsHidden()
            .pickerStyle(.segmented)
            .frame(width: 210)
            if model.cloudBusy { ProgressView().controlSize(.small) }
            Button(model.text("关闭", "Close")) { dismiss() }
                .keyboardShortcut(.cancelAction)
        }
        .padding(.horizontal, 20)
        .frame(height: 72)
        .background(theme.surface)
    }

    private var sidebar: some View {
        VStack(spacing: 0) {
            HStack {
                Text(model.text("我的合集", "MY SETS")).font(.system(size: 10, weight: .bold)).foregroundStyle(theme.faint)
                Spacer()
                Text("\(model.sets.count)").font(.system(size: 10, weight: .semibold)).foregroundStyle(theme.faint)
            }
            .padding(.horizontal, 15)
            .padding(.top, 16)
            .padding(.bottom, 9)

            ScrollView {
                LazyVStack(spacing: 6) {
                    ForEach(model.sets) { set in
                        Button {
                            selectedSetId = set.localId
                            selectedItemIndex = nil
                            showAddSearch = false
                        } label: {
                            VStack(alignment: .leading, spacing: 4) {
                                HStack(spacing: 6) {
                                    Text(set.title.isEmpty ? model.text("未命名 Set", "Untitled Set") : set.title)
                                        .font(.system(size: 13, weight: .semibold)).lineLimit(1)
                                    Spacer(minLength: 2)
                                    if set.isPublic { Text(model.text("公开", "Public")).font(.system(size: 8, weight: .bold)).foregroundStyle(theme.blue) }
                                }
                                Text("\(set.items.count) \(model.text("首", "tracks")) · \(formatSeconds(set.totalPlaySeconds))")
                                    .font(.system(size: 10)).foregroundStyle(theme.secondary)
                                if !set.cloudId.isEmpty {
                                    Text("☁︎ \(model.text("已同步", "Synced"))").font(.system(size: 9)).foregroundStyle(theme.green)
                                }
                            }
                            .foregroundStyle(selectedSetId == set.localId ? theme.text : theme.secondary)
                            .padding(.horizontal, 11)
                            .padding(.vertical, 10)
                            .frame(maxWidth: .infinity, alignment: .leading)
                            .background(selectedSetId == set.localId ? theme.blue.opacity(0.18) : Color.clear, in: RoundedRectangle(cornerRadius: 9, style: .continuous))
                            .overlay(alignment: .leading) {
                                if selectedSetId == set.localId { Rectangle().fill(theme.blue).frame(width: 3).padding(.vertical, 7) }
                            }
                        }
                        .buttonStyle(.plain)
                    }
                }
                .padding(.horizontal, 9)
            }

            HStack(spacing: 8) {
                Button(model.text("新建", "New")) {
                    let id = model.createSet()
                    selectedSetId = id
                    selectedItemIndex = nil
                    showAddSearch = false
                }
                .buttonStyle(.borderedProminent)
                .tint(theme.blue)
                Button(model.text("删除", "Delete")) {
                    if let id = selectedSetId {
                        model.deleteSet(localId: id)
                        selectedSetId = model.sets.first?.localId
                        selectedItemIndex = nil
                    }
                }
                .disabled(selectedSetId == nil)
                .buttonStyle(.bordered)
            }
            .padding(12)
        }
        .frame(width: 230)
        .background(theme.surface.opacity(0.72))
    }

    @ViewBuilder private var detail: some View {
        if let set = selectedSet {
            VStack(spacing: 0) {
                setEditor(set)
                Rectangle().fill(theme.separator).frame(height: 1)
                timelinePanel(set)
            }
        } else {
            EmptyStateView(icon: "music.note.list", title: model.text("还没有本地 Set", "No local Sets yet"), detail: model.text("点击左下角「新建」开始编排第一场 Set。", "Click New in the sidebar to plan your first Set."), theme: theme)
        }
    }

    private func setEditor(_ set: MixSet) -> some View {
        ScrollView {
            VStack(alignment: .leading, spacing: 14) {
                HStack(alignment: .top, spacing: 12) {
                    field(model.text("名称", "Title"), text: stringBinding(set, \.title))
                    field(model.text("风格", "Style"), text: stringBinding(set, \.style), width: 170)
                    field(model.text("作者", "Author"), text: stringBinding(set, \.author), width: 170)
                }
                VStack(alignment: .leading, spacing: 5) {
                    Text(model.text("备注", "Description")).font(.system(size: 10, weight: .medium)).foregroundStyle(theme.secondary)
                    TextField(model.text("这一场的想法或曲目路线…", "Notes for this Set…"), text: stringBinding(set, \.description), axis: .vertical)
                        .textFieldStyle(.roundedBorder)
                        .lineLimit(2...3)
                }

                HStack(spacing: 8) {
                    Button {
                        if let track = model.effectiveTrack { model.addTrack(track, toSet: set.localId) }
                    } label: {
                        Label(model.text("添加当前歌曲", "Add Current Track"), systemImage: "plus.circle.fill")
                    }
                    .buttonStyle(.borderedProminent)
                    .tint(theme.blue)
                    .disabled(model.effectiveTrack == nil)

                    Button {
                        withAnimation(.easeInOut(duration: 0.15)) { showAddSearch.toggle() }
                    } label: {
                        Label(model.text("搜索添加", "Search & Add"), systemImage: "magnifyingglass")
                    }
                    .buttonStyle(.bordered)

                    Divider().frame(height: 20)
                    Button(model.text("上移", "Up")) { moveSelected(by: -1, in: set) }
                        .disabled(selectedItemIndex == nil || selectedItemIndex == 0)
                    Button(model.text("下移", "Down")) { moveSelected(by: 1, in: set) }
                        .disabled(selectedItemIndex == nil || (selectedItemIndex ?? 0) >= set.items.count - 1)
                    Button(model.text("移除", "Remove")) {
                        if let index = selectedItemIndex { removeItem(index, from: set) }
                    }
                    .disabled(selectedItemIndex == nil)

                    Spacer()
                    Toggle(model.text("公开到云端", "Publish publicly"), isOn: boolBinding(set, \.isPublic))
                        .toggleStyle(.checkbox)
                }

                if showAddSearch {
                    addSearchPanel(set)
                }

                itemTable(set)

                HStack(spacing: 10) {
                    Button {
                        Task { await model.publishSet(set.localId) }
                    } label: {
                        Label(set.cloudId.isEmpty ? model.text("发布 / 保存到云端", "Publish / Save to Cloud") : model.text("更新云端 Set", "Update Cloud Set"), systemImage: "icloud.and.arrow.up")
                    }
                    .buttonStyle(.borderedProminent)
                    .tint(theme.blue)
                    .disabled(model.cloudBusy || !model.isCloudLoggedIn)
                    if !model.isCloudLoggedIn {
                        Text(model.text("发布前请先在顶部「云端」登录。", "Sign in from Cloud in the main window to publish."))
                            .font(.system(size: 11)).foregroundStyle(theme.faint)
                    }
                    Spacer()
                    if !set.cloudId.isEmpty {
                        Button(model.text("删除云端副本", "Delete Cloud Copy"), role: .destructive) {
                            Task { await model.deleteCloudSet(localId: set.localId) }
                        }
                        .disabled(model.cloudBusy)
                    }
                }
                if !model.cloudNotice.isEmpty {
                    Text(model.cloudNotice).font(.system(size: 11)).foregroundStyle(theme.blue)
                }
            }
            .padding(18)
        }
    }

    private func field(_ label: String, text: Binding<String>, width: CGFloat? = nil) -> some View {
        VStack(alignment: .leading, spacing: 5) {
            Text(label).font(.system(size: 10, weight: .medium)).foregroundStyle(theme.secondary)
            TextField("", text: text)
                .textFieldStyle(.roundedBorder)
                .frame(width: width)
                .frame(maxWidth: width == nil ? .infinity : nil, alignment: .leading)
        }
    }

    private func addSearchPanel(_ set: MixSet) -> some View {
        let results = model.search(trackQuery, max: 8)
        return VStack(alignment: .leading, spacing: 8) {
            HStack {
                Image(systemName: "magnifyingglass").foregroundStyle(theme.secondary)
                TextField(model.text("输入歌名、歌手或专辑后从结果中点选添加", "Search title, artist or album"), text: $trackQuery)
                    .textFieldStyle(.plain)
                if !trackQuery.isEmpty {
                    Button { trackQuery = "" } label: { Image(systemName: "xmark.circle.fill") }.buttonStyle(.plain).foregroundStyle(theme.faint)
                }
            }
            .padding(.horizontal, 10)
            .frame(height: 34)
            .background(theme.surface, in: RoundedRectangle(cornerRadius: 8, style: .continuous))
            .overlay(RoundedRectangle(cornerRadius: 8, style: .continuous).stroke(theme.separator, lineWidth: 1))

            if !trackQuery.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty {
                if results.isEmpty {
                    Text(model.text("没有找到匹配歌曲", "No matching tracks")).font(.system(size: 12)).foregroundStyle(theme.secondary).padding(6)
                } else {
                    LazyVStack(spacing: 4) {
                        ForEach(results) { track in
                            Button {
                                model.addTrack(track, toSet: set.localId)
                                selectedItemIndex = max(0, (model.set(with: set.localId)?.items.count ?? 1) - 1)
                                trackQuery = ""
                                showAddSearch = false
                            } label: {
                                HStack {
                                    CoverView(image: model.coverImage(for: track), size: 30, theme: theme)
                                    VStack(alignment: .leading, spacing: 1) {
                                        Text(track.name).font(.system(size: 12, weight: .medium)).foregroundStyle(theme.text).lineLimit(1)
                                        Text(track.artist).font(.system(size: 10)).foregroundStyle(theme.secondary).lineLimit(1)
                                    }
                                    Spacer()
                                    Text("\(track.bpmText) BPM").font(.system(size: 11, weight: .semibold)).foregroundStyle(theme.secondary)
                                    Image(systemName: "plus.circle.fill").foregroundStyle(theme.blue)
                                }
                                .padding(.horizontal, 8).padding(.vertical, 5)
                                .background(theme.card, in: RoundedRectangle(cornerRadius: 7, style: .continuous))
                            }
                            .buttonStyle(.plain)
                        }
                    }
                }
            }
        }
        .padding(10)
        .background(theme.card.opacity(0.65), in: RoundedRectangle(cornerRadius: 10, style: .continuous))
        .overlay(RoundedRectangle(cornerRadius: 10, style: .continuous).stroke(theme.separator, lineWidth: 1))
    }

    private func itemTable(_ set: MixSet) -> some View {
        VStack(spacing: 0) {
            HStack(spacing: 10) {
                Text("#").frame(width: 26, alignment: .leading)
                Text(model.text("歌曲", "Track")).frame(maxWidth: .infinity, alignment: .leading)
                Text("BPM").frame(width: 58, alignment: .trailing)
                Text(model.text("切歌秒数", "Play sec")).frame(width: 78, alignment: .trailing)
                Text(model.text("计划切歌", "Cut at")).frame(width: 78, alignment: .trailing)
            }
            .font(.system(size: 10, weight: .semibold))
            .foregroundStyle(theme.secondary)
            .padding(.horizontal, 12)
            .frame(height: 32)
            Rectangle().fill(theme.separator).frame(height: 1)

            if set.items.isEmpty {
                VStack(spacing: 7) {
                    Image(systemName: "music.note").font(.system(size: 24, weight: .light)).foregroundStyle(theme.faint)
                    Text(model.text("还没有曲目，添加当前歌曲或搜索曲库开始编排。", "No tracks yet. Add the current track or search your library."))
                        .font(.system(size: 12)).foregroundStyle(theme.secondary)
                }
                .frame(maxWidth: .infinity, minHeight: 125)
            } else {
                ScrollView {
                    LazyVStack(spacing: 0) {
                        ForEach(Array(set.items.enumerated()), id: \.offset) { index, item in
                            let cumulative = set.items.prefix(index + 1).reduce(0.0) { $0 + max(0, $1.playSeconds) }
                            HStack(spacing: 10) {
                                Text("\(index + 1)").foregroundStyle(theme.secondary).frame(width: 26, alignment: .leading)
                                VStack(alignment: .leading, spacing: 2) {
                                    Text(item.title.isEmpty ? model.text("未知曲目", "Unknown track") : item.title)
                                        .font(.system(size: 12, weight: .semibold)).foregroundStyle(theme.text).lineLimit(1)
                                    Text(item.artist).font(.system(size: 10)).foregroundStyle(theme.secondary).lineLimit(1)
                                }
                                .frame(maxWidth: .infinity, alignment: .leading)
                                Text(item.bpm > 0 ? String(format: "%.0f", item.bpm) : "--")
                                    .font(.system(size: 11, weight: .semibold, design: .rounded)).foregroundStyle(theme.text).frame(width: 58, alignment: .trailing)
                                TextField("", value: playSecondsBinding(set, index), format: .number.precision(.fractionLength(0)))
                                    .textFieldStyle(.roundedBorder)
                                    .frame(width: 66)
                                Text("+" + formatSeconds(cumulative))
                                    .font(.system(size: 11, design: .monospaced)).foregroundStyle(theme.secondary).frame(width: 78, alignment: .trailing)
                            }
                            .padding(.horizontal, 12)
                            .frame(height: 43)
                            .background(selectedItemIndex == index ? theme.blue.opacity(0.15) : Color.clear)
                            .contentShape(Rectangle())
                            .simultaneousGesture(TapGesture().onEnded { selectedItemIndex = index })
                            Rectangle().fill(theme.separator.opacity(0.65)).frame(height: 1)
                        }
                    }
                }
                .frame(minHeight: 90, maxHeight: 230)
            }
        }
        .background(theme.card, in: RoundedRectangle(cornerRadius: 11, style: .continuous))
        .overlay(RoundedRectangle(cornerRadius: 11, style: .continuous).stroke(theme.separator, lineWidth: 1))
        .clipShape(RoundedRectangle(cornerRadius: 11, style: .continuous))
    }

    private func timelinePanel(_ set: MixSet) -> some View {
        TimelineView(.periodic(from: .now, by: 1)) { _ in
            let timeline = model.timeline(for: set.localId)
            let active = model.activeSetId == set.localId
            VStack(alignment: .leading, spacing: 9) {
                HStack {
                    VStack(alignment: .leading, spacing: 2) {
                        Text("TIMELINE · " + (active ? (timeline.finished ? model.text("本场已完成", "Set complete") : model.text("本场进行中", "Set running")) : model.text("时间轴", "Timeline")))
                            .font(.system(size: 10, weight: .bold)).foregroundStyle(theme.blue)
                        if active {
                            if timeline.finished {
                                Text(model.text("所有曲目计划时间已走完", "All planned tracks are complete")).font(.system(size: 11)).foregroundStyle(theme.secondary)
                            } else if let index = timeline.currentIndex, set.items.indices.contains(index) {
                                let item = set.items[index]
                                let next = timeline.nextIndex.flatMap { set.items.indices.contains($0) ? set.items[$0] : nil }
                                Text(model.text("当前：\(item.title) · 距离切歌 \(formatSeconds(timeline.remaining))", "Current: \(item.title) · cut in \(formatSeconds(timeline.remaining))"))
                                    .font(.system(size: 11, weight: .semibold)).foregroundStyle(theme.text).lineLimit(1)
                                Text(next.map { model.text("下一首：\($0.title)", "Next: \($0.title)") } ?? model.text("这是本场最后一首", "Last track of the Set"))
                                    .font(.system(size: 10)).foregroundStyle(theme.secondary).lineLimit(1)
                            }
                        } else {
                            Text(model.text("共 \(set.items.count) 首 · 计划时长 \(formatSeconds(set.totalPlaySeconds))", "\(set.items.count) tracks · planned \(formatSeconds(set.totalPlaySeconds))"))
                                .font(.system(size: 11)).foregroundStyle(theme.secondary)
                        }
                    }
                    Spacer()
                    if active {
                        Button(model.text("停止本场", "Stop Set")) { model.stopSet() }
                            .buttonStyle(.bordered)
                    } else {
                        Button(model.text("开始本场", "Start Set")) { model.startSet(set.localId) }
                            .buttonStyle(.borderedProminent)
                            .tint(theme.blue)
                            .disabled(set.items.isEmpty)
                    }
                }
                ProgressView(value: active ? min(timeline.elapsed, max(timeline.total, 1)) : 0, total: max(set.totalPlaySeconds, 1))
                    .tint(theme.blue)
            }
            .padding(.horizontal, 18)
            .padding(.vertical, 13)
            .background(theme.surface.opacity(0.8))
        }
    }

    private var publicSetsView: some View {
        VStack(spacing: 0) {
            HStack {
                VStack(alignment: .leading, spacing: 3) {
                    Text(model.text("公共 Set", "Public Sets")).font(.system(size: 16, weight: .bold)).foregroundStyle(theme.text)
                    Text(model.text("浏览其他 DJ 的编排，预览后可一键导入本地。", "Browse Sets from other DJs and import one to your local Sets."))
                        .font(.system(size: 11)).foregroundStyle(theme.secondary)
                }
                Spacer()
                if !model.cloudNotice.isEmpty { Text(model.cloudNotice).font(.system(size: 11)).foregroundStyle(theme.blue) }
                Button {
                    Task { await model.refreshPublicSets() }
                } label: { Label(model.text("刷新", "Refresh"), systemImage: "arrow.clockwise") }
                    .disabled(model.cloudBusy)
            }
            .padding(.horizontal, 20)
            .padding(.vertical, 14)
            Rectangle().fill(theme.separator).frame(height: 1)

            ScrollView {
                LazyVStack(spacing: 12) {
                    ForEach(model.publicSets) { set in
                        publicSetCard(set)
                    }
                    if model.publicSets.isEmpty && !model.cloudBusy {
                        EmptyStateView(icon: "cloud", title: model.text("暂时没有公开 Set", "No public Sets yet"), detail: model.text("可以把「我的 Set」公开发布到云端，分享给其他 DJ。", "Publish one of your Sets to share it with other DJs."), theme: theme)
                            .frame(minHeight: 360)
                    }
                }
                .padding(20)
            }
        }
        .task { await model.refreshPublicSets() }
    }

    private func publicSetCard(_ set: MixSet) -> some View {
        VStack(alignment: .leading, spacing: 10) {
            HStack(alignment: .top) {
                VStack(alignment: .leading, spacing: 3) {
                    Text(set.title.isEmpty ? model.text("未命名 Set", "Untitled Set") : set.title)
                        .font(.system(size: 16, weight: .bold)).foregroundStyle(theme.text)
                    Text("\(set.author.isEmpty ? model.text("匿名 DJ", "Anonymous DJ") : set.author) · \(set.style.isEmpty ? model.text("未分类", "Uncategorized") : set.style)")
                        .font(.system(size: 11)).foregroundStyle(theme.secondary)
                    if !set.description.isEmpty {
                        Text(set.description).font(.system(size: 11)).foregroundStyle(theme.secondary).lineLimit(2)
                    }
                }
                Spacer()
                VStack(alignment: .trailing, spacing: 3) {
                    Text("\(set.items.count) \(model.text("首", "tracks")) · \(formatSeconds(set.totalPlaySeconds))")
                        .font(.system(size: 12, weight: .semibold)).foregroundStyle(theme.text)
                    if set.updatedAt > 0 {
                        Text(shortDate(set.updatedAt)).font(.system(size: 10)).foregroundStyle(theme.faint)
                    }
                }
            }
            if !set.items.isEmpty {
                VStack(spacing: 4) {
                    ForEach(Array(set.items.prefix(4).enumerated()), id: \.offset) { index, item in
                        HStack(spacing: 8) {
                            Text("\(index + 1)").font(.system(size: 10, design: .monospaced)).foregroundStyle(theme.faint).frame(width: 18, alignment: .trailing)
                            Text(item.title).font(.system(size: 11, weight: .medium)).foregroundStyle(theme.text).lineLimit(1)
                            Text(item.artist).font(.system(size: 10)).foregroundStyle(theme.secondary).lineLimit(1)
                            Spacer()
                            Text(formatSeconds(item.playSeconds)).font(.system(size: 10, design: .monospaced)).foregroundStyle(theme.secondary)
                        }
                    }
                    if set.items.count > 4 {
                        Text(model.text("还有 \(set.items.count - 4) 首…", "and \(set.items.count - 4) more…")).font(.system(size: 10)).foregroundStyle(theme.faint).frame(maxWidth: .infinity, alignment: .leading)
                    }
                }
                .padding(9)
                .background(theme.surface, in: RoundedRectangle(cornerRadius: 8, style: .continuous))
            }
            HStack {
                Text(model.text("公开 Set · 可导入本地", "Public Set · importable")).font(.system(size: 10)).foregroundStyle(theme.green)
                Spacer()
                Button {
                    model.importPublicSet(set)
                } label: { Label(model.text("导入本地", "Import"), systemImage: "square.and.arrow.down") }
                    .buttonStyle(.borderedProminent)
                    .tint(theme.blue)
            }
        }
        .padding(15)
        .background(theme.card, in: RoundedRectangle(cornerRadius: 12, style: .continuous))
        .overlay(RoundedRectangle(cornerRadius: 12, style: .continuous).stroke(theme.separator, lineWidth: 1))
    }

    private func stringBinding(_ set: MixSet, _ keyPath: WritableKeyPath<MixSet, String>) -> Binding<String> {
        Binding(get: { model.set(with: set.localId)?[keyPath: keyPath] ?? "" }, set: { newValue in
            guard var value = model.set(with: set.localId) else { return }
            value[keyPath: keyPath] = newValue
            model.updateSet(value)
        })
    }

    private func boolBinding(_ set: MixSet, _ keyPath: WritableKeyPath<MixSet, Bool>) -> Binding<Bool> {
        Binding(get: { model.set(with: set.localId)?[keyPath: keyPath] ?? false }, set: { newValue in
            guard var value = model.set(with: set.localId) else { return }
            value[keyPath: keyPath] = newValue
            model.updateSet(value)
        })
    }

    private func playSecondsBinding(_ set: MixSet, _ index: Int) -> Binding<Double> {
        Binding(get: {
            guard let current = model.set(with: set.localId), current.items.indices.contains(index) else { return 180 }
            return current.items[index].playSeconds
        }, set: { newValue in
            guard var current = model.set(with: set.localId), current.items.indices.contains(index) else { return }
            current.items[index].playSeconds = max(1, newValue)
            model.updateSet(current)
        })
    }

    private func moveSelected(by offset: Int, in set: MixSet) {
        guard let index = selectedItemIndex else { return }
        model.moveItem(at: index, offset: offset, inSet: set.localId)
        selectedItemIndex = index + offset
    }

    private func removeItem(_ index: Int, from set: MixSet) {
        model.removeItem(at: index, fromSet: set.localId)
        if let current = model.set(with: set.localId), !current.items.isEmpty {
            selectedItemIndex = min(index, current.items.count - 1)
        } else { selectedItemIndex = nil }
    }

    private func shortDate(_ unix: Int64) -> String {
        let formatter = DateFormatter()
        formatter.dateFormat = "yyyy-MM-dd HH:mm"
        return formatter.string(from: Date(timeIntervalSince1970: Double(unix)))
    }
}
