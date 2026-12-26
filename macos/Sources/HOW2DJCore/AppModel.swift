import Foundation
import AppKit
import Combine

@MainActor
public final class AppModel: ObservableObject {
    @Published public private(set) var library: [Track] = []
    @Published public private(set) var snapshot = Snapshot()
    @Published public private(set) var transitions: [String: Int] = [:]
    @Published public private(set) var occurrencesByTrack: [Int64: [Occurrence]] = [:]
    @Published public private(set) var dataVersion = 0

    @Published public var selectedTab: RecommendationTab = .occurrences { didSet { if oldValue != selectedTab { page = 0; cloudRecError = ""; cloudRecommendations = [] } } }
    @Published public var sameStyle = false { didSet { if oldValue != sameStyle { page = 0 } } }
    @Published public var page = 0
    @Published public var selectedTrackId: Int64? { didSet { if oldValue != selectedTrackId { page = 0 } } }
    @Published public var searchText = ""
    @Published public var searchActive = false

    @Published public var darkTheme = true
    @Published public var language: AppLanguage = .zh
    @Published public var topMost = true
    @Published public private(set) var dbPath: String
    @Published public private(set) var statePath: String
    @Published public private(set) var lastError = ""

    @Published public var sets: [MixSet] = []
    @Published public var activeSetId = ""
    @Published public var activeSetStart: Int64 = 0
    @Published public private(set) var publicSets: [MixSet] = []

    @Published public private(set) var cloudRecommendations: [CloudRecItem] = []
    @Published public private(set) var cloudRecLoading = false
    @Published public private(set) var cloudRecError = ""
    @Published public private(set) var isCloudLoggedIn = false
    @Published public private(set) var cloudEmail = ""
    @Published public private(set) var cloudDisplayName = ""
    @Published public private(set) var cloudUserId = ""
    @Published public private(set) var cloudExpiresAt: Int64 = 0
    @Published public private(set) var cloudLastSync: Int64 = 0
    @Published public private(set) var downloadedCloudHistoryCount = 0
    @Published public var cloudBusy = false
    @Published public var cloudNotice = ""

    private let fileManager = FileManager.default
    private let defaultDbPath: String
    private let defaultDataDir: String
    private var state = PersistedState()
    private var locationRoots: [Int64: String] = [:]
    private var byId: [Int64: Track] = [:]
    private var byCloudKey: [String: Track] = [:]
    private var observed: [String: Int64] = [:]
    private var previousPlaying: Set<Int64> = []
    private var previousPrimaryEntry: Int64 = 0
    private var previousPrimaryAsset: Int64 = 0
    private var dbStamp = ""
    private var localDatabaseEventIds: Set<String> = []
    private var downloadedMix: [String: [Double]] = [:]
    private var downloadedLastSec: [String: Double] = [:]
    private var downloadedOccurrences: [Int64: [Occurrence]] = [:]
    private var pollTimer: Timer?
    private var started = false

    public init() {
        let support = fileManager.urls(for: .applicationSupportDirectory, in: .userDomainMask).first?.path ?? NSHomeDirectory() + "/Library/Application Support"
        defaultDataDir = support + "/HOW2DJ"
        defaultDbPath = support + "/Serato/Library/master.sqlite"
        let resolvedDir = ProcessInfo.processInfo.environment["HOW2DJ_DATA_DIR"] ?? Self.resolveDataDir(defaultDataDir: defaultDataDir)
        let resolvedStatePath = resolvedDir + "/state.json"
        statePath = resolvedStatePath
        state = Self.loadPersistedState(from: resolvedStatePath)
        let configuredDb = ProcessInfo.processInfo.environment["HOW2DJ_DB_PATH"] ?? (state.dbPath.isEmpty ? defaultDbPath : state.dbPath)
        dbPath = configuredDb
        darkTheme = !state.light
        language = AppLanguage(rawValue: state.lang) ?? .zh
        topMost = state.topMost
        sets = state.sets
        activeSetId = state.activeSetId
        activeSetStart = state.activeSetStart
        cloudEmail = state.cloudEmail
        cloudDisplayName = state.cloudName
        cloudUserId = state.cloudUser
        cloudExpiresAt = state.cloudExpires
        cloudLastSync = state.cloudLastSync
        downloadedCloudHistoryCount = state.cloudHistory?.count ?? 0
        isCloudLoggedIn = !cloudUserId.isEmpty && !KeychainStore.read("refreshToken").isEmpty
        do { try fileManager.createDirectory(atPath: defaultDataDir, withIntermediateDirectories: true) }
        catch { _ = error }
        reloadAll()
    }

    deinit { pollTimer?.invalidate() }

    public func start() {
        guard !started else { return }
        started = true
        let timer = Timer(timeInterval: 1.0, repeats: true) { [weak self] _ in
            Task { @MainActor in self?.tick() }
        }
        RunLoop.main.add(timer, forMode: .common)
        pollTimer = timer
    }

    public func text(_ zh: String, _ en: String) -> String {
        language == .zh ? zh : en
    }

    public var selectedTrack: Track? {
        guard let selectedTrackId else { return nil }
        return byId[selectedTrackId]
    }

    public func libraryTrack(id: Int64) -> Track? { byId[id] }

    public var effectiveTrack: Track? { selectedTrack ?? snapshot.current }
    public var isShowingSelection: Bool { selectedTrack != nil }
    public var loadedCountText: String {
        text("已加载 \(library.count) 首", "\(library.count) tracks loaded")
    }

    public var stateDirectory: String { URL(fileURLWithPath: statePath).deletingLastPathComponent().path }
    public var defaultDatabasePath: String { defaultDbPath }
    public var defaultStateDirectory: String { defaultDataDir }

    public var savedWindowFrame: (x: Double, y: Double, width: Double, height: Double) {
        (state.posX, state.posY, state.winW, state.winH)
    }

    public func updateWindowFrame(x: Double, y: Double, width: Double, height: Double) {
        guard width >= 420, height >= 540 else { return }
        if abs(state.posX - x) < 1, abs(state.posY - y) < 1, abs(state.winW - width) < 1, abs(state.winH - height) < 1 { return }
        state.posX = x
        state.posY = y
        state.winW = width
        state.winH = height
        saveState()
    }

    public func returnToLive() { selectedTrackId = nil }

    public func toggleTopMost() {
        topMost.toggle()
        state.topMost = topMost
        saveState()
    }

    public func setTheme(dark: Bool) {
        darkTheme = dark
        state.light = !dark
        saveState()
    }

    public func setLanguage(_ language: AppLanguage) {
        self.language = language
        state.lang = language.rawValue
        saveState()
    }

    public func tick() {
        let stamp = computeDatabaseStamp()
        if stamp != dbStamp {
            dbStamp = stamp
            reloadAll()
        }
        pollNowPlaying()
    }

    public func reloadAll() {
        dbStamp = computeDatabaseStamp()
        reloadLibrary()
        reloadHistory()
    }

    private static func resolveDataDir(defaultDataDir: String) -> String {
        let pointer = defaultDataDir + "/location.txt"
        if let custom = try? String(contentsOfFile: pointer, encoding: .utf8).trimmingCharacters(in: .whitespacesAndNewlines),
           !custom.isEmpty, FileManager.default.isWritableFile(atPath: custom) {
            return custom
        }
        try? FileManager.default.createDirectory(atPath: defaultDataDir, withIntermediateDirectories: true)
        return defaultDataDir
    }

    private static func loadPersistedState(from path: String) -> PersistedState {
        guard let data = FileManager.default.contents(atPath: path),
              let decoded = try? JSONDecoder().decode(PersistedState.self, from: data) else { return PersistedState() }
        return decoded
    }

    public func saveState() {
        state.sets = sets
        state.activeSetId = activeSetId
        state.activeSetStart = activeSetStart
        state.topMost = topMost
        state.light = !darkTheme
        state.lang = language.rawValue
        state.dbPath = dbPath
        state.cloudUser = cloudUserId
        state.cloudEmail = cloudEmail
        state.cloudName = cloudDisplayName
        state.cloudExpires = cloudExpiresAt
        state.cloudLastSync = cloudLastSync
        do {
            try fileManager.createDirectory(atPath: stateDirectory, withIntermediateDirectories: true)
            let encoder = JSONEncoder()
            encoder.outputFormatting = [.prettyPrinted, .sortedKeys]
            let data = try encoder.encode(state)
            try data.write(to: URL(fileURLWithPath: statePath), options: .atomic)
        } catch { lastError = text("保存设置失败：", "Failed to save settings: ") + error.localizedDescription }
    }

    public func setDatabasePath(_ path: String) {
        dbPath = path.isEmpty ? defaultDbPath : path
        state.dbPath = dbPath
        previousPlaying = []
        previousPrimaryEntry = 0
        previousPrimaryAsset = 0
        reloadAll()
        saveState()
    }

    public func resetDatabasePath() { setDatabasePath(defaultDbPath) }

    public func setDataDirectory(_ directory: String) {
        let target = directory.isEmpty ? defaultDataDir : directory
        do {
            try fileManager.createDirectory(atPath: target, withIntermediateDirectories: true)
            saveState()
            let newState = target + "/state.json"
            if statePath != newState, fileManager.fileExists(atPath: statePath) {
                if fileManager.fileExists(atPath: newState) { try fileManager.removeItem(atPath: newState) }
                try fileManager.copyItem(atPath: statePath, toPath: newState)
            }
            let pointer = defaultDataDir + "/location.txt"
            try fileManager.createDirectory(atPath: defaultDataDir, withIntermediateDirectories: true)
            if URL(fileURLWithPath: target).standardizedFileURL == URL(fileURLWithPath: defaultDataDir).standardizedFileURL {
                if fileManager.fileExists(atPath: pointer) { try fileManager.removeItem(atPath: pointer) }
            } else {
                try target.write(toFile: pointer, atomically: true, encoding: .utf8)
            }
            statePath = newState
            saveState()
        } catch { lastError = text("切换数据目录失败：", "Failed to move data directory: ") + error.localizedDescription }
    }

    public func resetDataDirectory() { setDataDirectory(defaultDataDir) }

    private func computeDatabaseStamp() -> String {
        func stamp(_ path: String) -> String {
            guard let attributes = try? fileManager.attributesOfItem(atPath: path) else { return "-" }
            let size = (attributes[.size] as? NSNumber)?.int64Value ?? 0
            let date = (attributes[.modificationDate] as? Date)?.timeIntervalSince1970 ?? 0
            return "\(size):\(date)"
        }
        return stamp(dbPath) + "|" + stamp(dbPath + "-wal")
    }

    private func reloadLibrary() {
        lastError = ""
        do {
            loadLocationRoots()
            let rows = try SQLiteReader.query(path: dbPath, sql: """
                select cast(id as text), coalesce(name,''), coalesce(artist,''), coalesce(album,''), coalesce(key,''),
                cast(coalesce(bpm,0) as text), cast(coalesce(length_ms,0) as text), cast(coalesce(dj_play_count,0) as text),
                cast(coalesce(time_added,0) as text), coalesce(portable_id,''), coalesce(genre,''), cast(coalesce(location_id,0) as text)
                from asset where type='audio' and coalesce(is_missing,0)=0
                """)
            var result: [Track] = []
            var ids: [Int64: Track] = [:]
            var keys: [String: Track] = [:]
            for row in rows {
                var track = Track(id: int64(row[safe: 0]))
                track.name = string(row, 1)
                track.artist = string(row, 2)
                track.album = string(row, 3)
                track.key = string(row, 4)
                track.bpm = double(row[safe: 5])
                track.lengthMs = int64(row[safe: 6])
                track.playCount = Int(int64(row[safe: 7]))
                track.timeAdded = int64(row[safe: 8])
                track.portableId = string(row, 9)
                track.genre = string(row, 10)
                let locationId = int64(row[safe: 11])
                track.camelot = Harmony.toCamelot(track.key)
                track.filePath = resolveFilePath(portableId: track.portableId, locationId: locationId)
                track.style = TrackStyles.classify(track, overrides: state.styles)
                if track.name.isEmpty && track.portableId.isEmpty { continue }
                if track.name.isEmpty { track.name = URL(fileURLWithPath: track.portableId).deletingPathExtension().lastPathComponent }
                track.cloudKey = CloudKey.make(title: track.name, artist: track.artist)
                result.append(track)
                ids[track.id] = track
                if !track.cloudKey.isEmpty { keys[track.cloudKey] = track }
            }
            library = result
            byId = ids
            byCloudKey = keys
            dataVersion += 1
        } catch {
            library = []
            byId = [:]
            byCloudKey = [:]
            lastError = error.localizedDescription
        }
    }

    private func loadLocationRoots() {
        var roots: [Int64: String] = [:]
        if let rows = try? SQLiteReader.query(path: dbPath, sql: "select cast(location_id as text), coalesce(database_uri,'') from connection") {
            for row in rows {
                let id = int64(row[safe: 0])
                let uri = string(row, 1)
                if uri.count >= 3, uri[uri.index(uri.startIndex, offsetBy: 1)] == ":" {
                    roots[id] = String(uri.prefix(2)) + "\\"
                }
            }
        }
        locationRoots = roots
    }

    private func resolveFilePath(portableId: String, locationId: Int64) -> String {
        let normalized = portableId.replacingOccurrences(of: "\\", with: "/")
        guard !normalized.isEmpty else { return "" }
        var candidates: [String] = []
        if normalized.hasPrefix("/") { candidates.append(normalized) }
        else {
            candidates.append("/" + normalized)
            candidates.append(normalized)
        }
        if let root = locationRoots[locationId] {
            let unixRoot = root.replacingOccurrences(of: "\\", with: "/")
            candidates.append(unixRoot.hasSuffix("/") ? unixRoot + normalized : unixRoot + "/" + normalized)
        }
        return candidates.first(where: fileManager.fileExists) ?? candidates.first ?? ""
    }

    private func reloadHistory() {
        var counts: [String: Int] = [:]
        var localEventIds = Set<String>()
        if let rows = try? SQLiteReader.query(path: dbPath, sql: """
            select cast(id as text), cast(session_id as text), cast(coalesce(asset_id,0) as text), cast(coalesce(end_time,0) as text)
            from history_entry where played=1 and end_time>0 order by session_id asc, end_time asc, id asc
            """) {
            var lastBySession: [Int64: (asset: Int64, entry: Int64)] = [:]
            for row in rows {
                let entry = int64(row[safe: 0])
                let session = int64(row[safe: 1])
                let asset = int64(row[safe: 2])
                guard asset > 0 else { continue }
                if let previous = lastBySession[session], previous.asset > 0, previous.asset != asset {
                    counts["\(previous.asset)>\(asset)", default: 0] += 1
                    localEventIds.insert("serato:\(session):\(previous.entry):\(entry)")
                }
                lastBySession[session] = (asset, entry)
            }
        }
        // Match the exact client_event_id ordering used by the uploader,
        // including a currently playing row whose end_time is still unset.
        if let uploadRows = try? SQLiteReader.query(path: dbPath, sql: """
            select cast(id as text), cast(session_id as text), cast(coalesce(asset_id,0) as text)
            from history_entry where played=1 and coalesce(asset_id,0)>0
            order by session_id asc, case when coalesce(start_time,0)>0 then start_time else end_time end asc, id asc
            """) {
            var lastBySession: [Int64: (asset: Int64, entry: Int64)] = [:]
            for row in uploadRows {
                let entry = int64(row[safe: 0])
                let session = int64(row[safe: 1])
                let asset = int64(row[safe: 2])
                if let previous = lastBySession[session], previous.asset != asset {
                    localEventIds.insert("serato:\(session):\(previous.entry):\(entry)")
                }
                lastBySession[session] = (asset, entry)
            }
        }
        localDatabaseEventIds = localEventIds
        for (key, values) in state.mix where values.count > counts[key, default: 0] { counts[key] = values.count }

        downloadedMix = [:]
        downloadedLastSec = [:]
        var seenCloudEvents = Set<String>()
        for event in state.cloudHistory ?? [] {
            guard !event.clientEventId.isEmpty, seenCloudEvents.insert(event.clientEventId).inserted else { continue }
            guard !localEventIds.contains(event.clientEventId) else { continue }
            guard !event.nextTrackKey.isEmpty,
                  let from = byCloudKey[event.trackKey],
                  let to = byCloudKey[event.nextTrackKey],
                  from.id != to.id else { continue }
            let key = "\(from.id)>\(to.id)"
            counts[key, default: 0] += 1
            if event.transitionSeconds > 0 {
                downloadedMix[key, default: []].append(event.transitionSeconds)
                downloadedLastSec[String(from.id)] = event.transitionSeconds
            }
        }
        transitions = counts
        reloadOccurrences()
        dataVersion += 1
    }

    private func reloadOccurrences() {
        var grouped: [Int64: [Occurrence]] = [:]
        var existingSignatures = Set<String>()
        let rows = (try? SQLiteReader.query(path: dbPath, sql: """
            select cast(session_id as text), cast(coalesce(asset_id,0) as text), cast(coalesce(end_time,0) as text), cast(coalesce(start_time,0) as text)
            from history_entry where played=1 and coalesce(asset_id,0)>0
            order by session_id asc, case when coalesce(end_time,0)>0 then 0 else 1 end asc,
            case when coalesce(end_time,0)>0 then end_time else start_time end asc, id asc
            """)) ?? []
        var currentSession = Int64.min
        var sequence: [(asset: Int64, end: Int64, start: Int64)] = []
        func flush() {
            guard !sequence.isEmpty else { return }
            for index in sequence.indices {
                let previous = index > 0 ? sequence[index - 1].asset : 0
                let next = index + 1 < sequence.count ? sequence[index + 1].asset : 0
                if previous == 0 && next == 0 { continue }
                let occurrence = Occurrence(sessionId: currentSession, trackId: sequence[index].asset,
                                            prevId: previous, nextId: next,
                                            timeUnix: sequence[index].end > 0 ? sequence[index].end : sequence[index].start)
                existingSignatures.insert("\(occurrence.trackId)|\(occurrence.prevId)|\(occurrence.nextId)")
                grouped[occurrence.trackId, default: []].append(occurrence)
            }
        }
        for row in rows {
            let session = int64(row[safe: 0])
            if session != currentSession {
                flush()
                currentSession = session
                sequence = []
            }
            let asset = int64(row[safe: 1])
            if asset > 0 { sequence.append((asset, int64(row[safe: 2]), int64(row[safe: 3]))) }
        }
        flush()

        // Merge transitions downloaded from the user's private cloud history.
        // Events already present in the local Serato history are ignored using
        // the same client_event_id generated during upload.
        downloadedOccurrences = [:]
        let remoteEvents = (state.cloudHistory ?? []).filter {
            !$0.clientEventId.isEmpty && !$0.nextTrackKey.isEmpty && !localDatabaseEventIds.contains($0.clientEventId)
        }
        let groupedRemote = Dictionary(grouping: remoteEvents, by: { $0.sessionId.isEmpty ? $0.source : $0.sessionId })
        var syntheticSession: Int64 = 0
        for events in groupedRemote.values {
            syntheticSession -= 1
            let sorted = events.sorted { lhs, rhs in
                if lhs.playedAtUnix == rhs.playedAtUnix { return lhs.clientEventId < rhs.clientEventId }
                return lhs.playedAtUnix < rhs.playedAtUnix
            }
            var sequenceIds: [Int64] = []
            var sequenceTimes: [Int64] = []
            func flushRemote() {
                guard sequenceIds.count >= 2 else { sequenceIds = []; sequenceTimes = []; return }
                for index in sequenceIds.indices {
                    let previous = index > 0 ? sequenceIds[index - 1] : 0
                    let next = index + 1 < sequenceIds.count ? sequenceIds[index + 1] : 0
                    if previous == 0 && next == 0 { continue }
                    let trackId = sequenceIds[index]
                    let signature = "\(trackId)|\(previous)|\(next)"
                    if existingSignatures.contains(signature) { continue }
                    let occurrence = Occurrence(sessionId: syntheticSession, trackId: trackId,
                                                prevId: previous, nextId: next,
                                                timeUnix: sequenceTimes.indices.contains(index) ? sequenceTimes[index] : 0)
                    downloadedOccurrences[trackId, default: []].append(occurrence)
                }
                sequenceIds = []
                sequenceTimes = []
            }
            for event in sorted {
                guard let from = byCloudKey[event.trackKey],
                      let to = byCloudKey[event.nextTrackKey],
                      from.id != to.id else {
                    flushRemote()
                    continue
                }
                let timestamp = event.playedAtUnix
                if sequenceIds.isEmpty {
                    sequenceIds = [from.id, to.id]
                    sequenceTimes = [timestamp, timestamp]
                } else if sequenceIds.last == from.id {
                    if !sequenceTimes.isEmpty { sequenceTimes[sequenceTimes.count - 1] = timestamp }
                    sequenceIds.append(to.id)
                    sequenceTimes.append(timestamp)
                } else {
                    flushRemote()
                    sequenceIds = [from.id, to.id]
                    sequenceTimes = [timestamp, timestamp]
                }
            }
            flushRemote()
        }
        for (trackId, values) in downloadedOccurrences {
            grouped[trackId, default: []].append(contentsOf: values)
        }
        for key in grouped.keys { grouped[key]?.sort { $0.timeUnix < $1.timeUnix } }
        occurrencesByTrack = grouped
    }

    private func pollNowPlaying() {
        var result = Snapshot()
        result.hasData = !library.isEmpty
        result.error = library.isEmpty ? lastError : ""
        do {
            let sessions = try SQLiteReader.query(path: dbPath, sql: "select cast(id as text) from history_session order by start_time desc limit 1")
            guard let first = sessions.first else {
                previousPlaying = []
                previousPrimaryEntry = 0
                previousPrimaryAsset = 0
                snapshot = result
                return
            }
            let sessionId = int64(first[safe: 0])
            let rows = try SQLiteReader.query(path: dbPath, sql: """
                select cast(id as text), cast(coalesce(asset_id,0) as text), coalesce(name,''), coalesce(artist,''),
                cast(coalesce(bpm,0) as text), coalesce(key,''), cast(coalesce(end_time,0) as text),
                cast(coalesce(played,0) as text), cast(coalesce(start_time,0) as text)
                from history_entry where session_id=\(sessionId) order by id asc
                """)
            var entryRows: [Int64: [String?]] = [:]
            var entryAssets: [Int64: Int64] = [:]
            var playing: [Int64] = []
            for row in rows {
                let entry = int64(row[safe: 0])
                let asset = int64(row[safe: 1])
                let end = int64(row[safe: 6])
                let played = int64(row[safe: 7])
                entryRows[entry] = row
                entryAssets[entry] = asset
                if played == 1 && asset > 0 { result.sessionPlayed.insert(asset) }
                if played == 1 && end <= 0 { playing.append(entry) }
            }
            let now = unixNow()
            for entry in playing {
                let key = String(entry)
                if observed[key] == nil { observed[key] = now }
            }
            var transitionAdded = false
            if previousPrimaryEntry != 0 {
                for entry in playing where !previousPlaying.contains(entry) && entry != previousPrimaryEntry {
                    let target = entryAssets[entry] ?? 0
                    if let observedAt = observed[String(previousPrimaryEntry)], now > observedAt, target > 0 {
                        let seconds = Double(now - observedAt)
                        if seconds > 0, seconds < 6 * 3600 {
                            addMix(from: previousPrimaryAsset, to: target, seconds: seconds)
                        }
                        transitionAdded = true
                    }
                }
            }
            if transitionAdded { reloadHistory() }

            var bestEntry: Int64 = 0
            var bestAsset: Int64 = 0
            var bestObserved = Int64.min
            var bestStart = Int64.min
            for entry in playing {
                let seen = observed[String(entry)] ?? Int64.min
                let start = int64(entryRows[entry]?[safe: 8])
                if seen > bestObserved || (seen == bestObserved && start > bestStart) {
                    bestObserved = seen
                    bestStart = start
                    bestEntry = entry
                    bestAsset = entryAssets[entry] ?? 0
                }
            }
            if bestEntry == 0 {
                var bestEnd = Int64.min
                for row in rows where int64(row[safe: 7]) == 1 {
                    let end = int64(row[safe: 6])
                    if end > bestEnd {
                        bestEnd = end
                        bestEntry = int64(row[safe: 0])
                        bestAsset = int64(row[safe: 1])
                    }
                }
                result.playing = false
            } else {
                result.playing = true
            }
            result.playingDecks = playing.count
            if bestEntry != 0, let row = entryRows[bestEntry] {
                if let known = byId[bestAsset] { result.current = known }
                else {
                    var track = Track(id: bestAsset)
                    track.name = string(row, 2)
                    track.artist = string(row, 3)
                    track.bpm = double(row[safe: 4])
                    track.key = string(row, 5)
                    track.camelot = Harmony.toCamelot(track.key)
                    track.cloudKey = CloudKey.make(title: track.name, artist: track.artist)
                    result.current = track
                }
                result.currentEntry = bestEntry
                result.currentAsset = bestAsset
            }
            let playingEntries = Set(playing)
            let staleKeys = observed.compactMap { key, seen -> String? in
                guard let entry = Int64(key), !playingEntries.contains(entry), now - seen > 6 * 3600 else { return nil }
                return key
            }
            for key in staleKeys { observed.removeValue(forKey: key) }
            previousPlaying = Set(playing)
            previousPrimaryEntry = bestEntry
            previousPrimaryAsset = bestAsset
            if result.current == nil && !previousPlaying.isEmpty { result.error = lastError }
        } catch {
            result.error = error.localizedDescription
        }
        snapshot = result
    }

    private func addMix(from: Int64, to: Int64, seconds: Double) {
        guard from > 0, to > 0, from != to else { return }
        let key = "\(from)>\(to)"
        var values = state.mix[key] ?? []
        values.append((seconds * 10).rounded() / 10)
        if values.count > 20 { values.removeFirst(values.count - 20) }
        state.mix[key] = values
        state.lastTarget[String(from)] = to
        state.lastSec[String(from)] = (seconds * 10).rounded() / 10
        saveState()
        dataVersion += 1
    }

    public func occurrences(for track: Track?) -> [Occurrence] {
        guard let track else { return [] }
        return occurrencesByTrack[track.id] ?? []
    }

    public func search(_ query: String, max: Int = 60) -> [Track] {
        let needle = query.trimmingCharacters(in: .whitespacesAndNewlines).lowercased()
        guard !needle.isEmpty else { return [] }
        var result: [Track] = []
        for track in library {
            if track.name.lowercased().contains(needle) || track.artist.lowercased().contains(needle) || track.album.lowercased().contains(needle) {
                result.append(track)
                if result.count >= max { break }
            }
        }
        return result
    }

    public func findByCloudKey(_ key: String) -> Track? { byCloudKey[key] }

    public func coverImage(for track: Track?) -> NSImage? {
        guard let track else { return nil }
        return CoverArt.loadSquare(path: track.filePath, size: 144)
    }

    public func setStyle(_ style: String?, for track: Track) {
        let key = String(track.id)
        if let style, !style.isEmpty { state.styles[key] = style } else { state.styles.removeValue(forKey: key) }
        var updated = track
        updated.style = TrackStyles.classify(updated, overrides: state.styles)
        if let index = library.firstIndex(where: { $0.id == track.id }) { library[index] = updated }
        byId[track.id] = updated
        saveState()
        dataVersion += 1
    }

    public func mixSecondsAverage(_ key: String) -> Double? {
        var values = state.mix[key] ?? []
        if let downloaded = downloadedMix[key] { values.append(contentsOf: downloaded) }
        guard !values.isEmpty else { return nil }
        return values.reduce(0, +) / Double(values.count)
    }

    public func suggestedPlaySeconds(for track: Track?) -> Double {
        guard let track else { return 180 }
        if let last = state.lastSec[String(track.id)] ?? downloadedLastSec[String(track.id)], last >= 20, last < 3600 { return last.rounded() }
        let length = track.lengthSeconds
        guard length > 0 else { return 180 }
        return min(180, max(45, length * 0.5)).rounded()
    }

    public func recommendations(tab: RecommendationTab, page: Int, pageSize: Int = 8) -> [Rec] {
        guard let current = effectiveTrack else { return [] }
        var all: [Rec] = []
        switch tab {
        case .frequent:
            let prefix = "\(current.id)>"
            for (key, count) in transitions where key.hasPrefix(prefix) {
                let parts = key.split(separator: ">")
                guard parts.count == 2, let targetId = Int64(parts[1]), targetId != current.id, let track = byId[targetId] else { continue }
                var rec = makeRec(track, current: current, sessionPlayed: snapshot.sessionPlayed)
                rec.historyCount = count
                rec.score = Double(count) * 10 + rec.bpmScore + rec.keyScore
                rec.sub = text("接过 \(count) 次", "Mixed in \(count)×")
                if let average = mixSecondsAverage(key) { rec.sub += text(" · 平均 \(formatSeconds(average)) 接入", " · avg \(formatSeconds(average))") }
                all.append(rec)
            }
            all.sort { $0.score > $1.score }
        case .newTracks:
            for track in library.sorted(by: { $0.timeAdded > $1.timeAdded }) {
                if track.id == current.id || (sameStyle && track.style != current.style) { continue }
                var rec = makeRec(track, current: current, sessionPlayed: snapshot.sessionPlayed)
                rec.score = Double(track.timeAdded)
                rec.sub = text("新加入", "New")
                if !sameStyle { rec.sub = styleName(track.style) + " · " + rec.sub }
                all.append(rec)
                if all.count >= 60 { break }
            }
        case .longUnplayed:
            for track in library.sorted(by: { lhs, rhs in lhs.playCount == rhs.playCount ? lhs.timeAdded > rhs.timeAdded : lhs.playCount < rhs.playCount }) {
                if track.id == current.id || (sameStyle && track.style != current.style) { continue }
                var rec = makeRec(track, current: current, sessionPlayed: snapshot.sessionPlayed)
                rec.score = -Double(track.playCount)
                rec.sub = text("播放 \(track.playCount) 次", "Played \(track.playCount) times")
                if !sameStyle { rec.sub = styleName(track.style) + " · " + rec.sub }
                all.append(rec)
                if all.count >= 60 { break }
            }
        case .next:
            for track in library {
                if track.id == current.id || (sameStyle && track.style != current.style) || track.bpm <= 0 { continue }
                var rec = makeRec(track, current: current, sessionPlayed: snapshot.sessionPlayed)
                let history = rec.historyCount > 0 ? min(1.0, 0.35 + 0.15 * Double(rec.historyCount - 1)) : 0
                rec.score = 0.45 * rec.keyScore + 0.40 * rec.bpmScore + 0.15 * history
                if snapshot.sessionPlayed.contains(track.id) { rec.score *= 0.55 }
                if !sameStyle { rec.sub = styleName(track.style) + " · " + rec.sub }
                all.append(rec)
            }
            all.sort { $0.score > $1.score }
        case .occurrences, .cloud:
            break
        }
        let start = page * max(1, pageSize)
        guard start < all.count else { return [] }
        return Array(all[start..<min(start + pageSize, all.count)])
    }

    public func recommendationTotal(for tab: RecommendationTab) -> Int {
        guard let current = effectiveTrack else { return 0 }
        switch tab {
        case .frequent: return transitions.keys.filter { $0.hasPrefix("\(current.id)>") }.count
        case .newTracks, .longUnplayed:
            return min(60, library.filter { $0.id != current.id && (!sameStyle || $0.style == current.style) }.count)
        case .next: return library.filter { $0.id != current.id && (!sameStyle || $0.style == current.style) && $0.bpm > 0 }.count
        default: return 0
        }
    }

    public func rotateRecommendations() {
        let total = recommendationTotal(for: selectedTab)
        let pages = max(1, (total + 7) / 8)
        page = pages > 1 ? (page + 1) % pages : 0
        dataVersion += 1
    }

    private func makeRec(_ track: Track, current: Track, sessionPlayed: Set<Int64>) -> Rec {
        var rec = Rec(track: track)
        rec.right = "\(track.bpmText) BPM · \(track.camelot.isEmpty ? (track.key.isEmpty ? "--" : track.key) : track.camelot)"
        rec.keyScore = Harmony.keyScore(current.camelot, track.camelot)
        rec.bpmScore = Harmony.bpmScore(current.bpm, track.bpm)
        rec.historyCount = transitions["\(current.id)>\(track.id)", default: 0]
        let difference = track.bpm - current.bpm
        let bpmText = String(format: "%+.1f", difference)
        let keyText: String
        if rec.keyScore >= 0.99 { keyText = text("同调", "Same key") }
        else if rec.keyScore >= 0.75 { keyText = text("调性相邻", "Near key") }
        else if rec.keyScore >= 0.5 { keyText = text("调性相近", "Close key") }
        else if rec.keyScore <= 0 || track.camelot.isEmpty { keyText = text("调性未知", "Unknown key") }
        else { keyText = text("调性偏差", "Off key") }
        rec.sub = "BPM \(bpmText) · \(keyText)"
        let relation = Harmony.bpmRelation(current.bpm, track.bpm)
        if relation < 0 { rec.sub = text("半速兼容 · BPM ÷2 · ", "Half-time · BPM ÷2 · ") + keyText }
        else if relation > 0 { rec.sub = text("倍速兼容 · BPM ×2 · ", "Double-time · BPM ×2 · ") + keyText }
        if rec.historyCount > 0 { rec.sub += text(" · 接过 \(rec.historyCount) 次", " · \(rec.historyCount)× before") }
        return rec
    }

    private func styleName(_ style: String) -> String {
        guard language == .en else { return style }
        switch style {
        case TrackStyles.electronic: return "Electronic/Dance"
        case TrackStyles.band: return "Rock/Band"
        case TrackStyles.indie: return "Indie/Folk"
        case TrackStyles.other: return "Other"
        default: return style
        }
    }

    // MARK: - Sets

    public func set(with id: String) -> MixSet? { sets.first(where: { $0.localId == id }) }

    @discardableResult
    public func createSet() -> String {
        var value = MixSet()
        value.localId = UUID().uuidString
        value.title = text("未命名 Set", "Untitled Set")
        value.updatedAt = unixNow()
        sets.append(value)
        saveState()
        return value.localId
    }

    public func updateSet(_ value: MixSet, save: Bool = true) {
        guard let index = sets.firstIndex(where: { $0.localId == value.localId }) else { return }
        var updated = value
        updated.updatedAt = unixNow()
        sets[index] = updated
        if save { saveState() }
    }

    public func deleteSet(localId: String) {
        sets.removeAll { $0.localId == localId }
        if activeSetId == localId { stopSet() }
        saveState()
    }

    public func addTrack(_ track: Track, toSet id: String) {
        guard let index = sets.firstIndex(where: { $0.localId == id }) else { return }
        var item = SetItem()
        item.trackKey = track.cloudKey
        item.localTrackId = track.id
        item.title = track.name
        item.artist = track.artist
        item.album = track.album
        item.bpm = track.bpm
        item.key = track.key
        item.lengthSeconds = track.lengthSeconds
        item.playSeconds = suggestedPlaySeconds(for: track)
        sets[index].items.append(item)
        sets[index].updatedAt = unixNow()
        saveState()
    }

    public func removeItem(at itemIndex: Int, fromSet id: String) {
        guard let index = sets.firstIndex(where: { $0.localId == id }), sets[index].items.indices.contains(itemIndex) else { return }
        sets[index].items.remove(at: itemIndex)
        sets[index].updatedAt = unixNow()
        saveState()
    }

    public func moveItem(at itemIndex: Int, offset: Int, inSet id: String) {
        guard let index = sets.firstIndex(where: { $0.localId == id }) else { return }
        let destination = itemIndex + offset
        guard sets[index].items.indices.contains(itemIndex), sets[index].items.indices.contains(destination) else { return }
        sets[index].items.swapAt(itemIndex, destination)
        sets[index].updatedAt = unixNow()
        saveState()
    }

    public func startSet(_ id: String) {
        guard sets.contains(where: { $0.localId == id }) else { return }
        activeSetId = id
        activeSetStart = unixNow()
        saveState()
    }

    public func stopSet() {
        activeSetId = ""
        activeSetStart = 0
        saveState()
    }

    public struct SetTimeline {
        public var elapsed: Double = 0
        public var total: Double = 0
        public var currentIndex: Int?
        public var nextIndex: Int?
        public var remaining: Double = 0
        public var finished = false
    }

    public func timeline(for id: String) -> SetTimeline {
        guard let set = set(with: id), activeSetId == id, activeSetStart > 0 else { return SetTimeline() }
        var result = SetTimeline()
        result.total = set.totalPlaySeconds
        result.elapsed = max(0, Double(unixNow() - activeSetStart))
        if result.elapsed >= result.total {
            result.finished = result.total > 0
            result.remaining = 0
            return result
        }
        var cursor = 0.0
        for (index, item) in set.items.enumerated() {
            let end = cursor + max(0, item.playSeconds)
            if result.elapsed >= cursor && result.elapsed < end {
                result.currentIndex = index
                result.nextIndex = index + 1 < set.items.count ? index + 1 : nil
                result.remaining = end - result.elapsed
                break
            }
            cursor = end
        }
        return result
    }

    // MARK: - Cloud

    private func storeCloudSession(_ result: CloudAuthResult) {
        guard result.ok, !result.accessToken.isEmpty else { return }
        KeychainStore.save(result.accessToken, account: "accessToken")
        KeychainStore.save(result.refreshToken, account: "refreshToken")
        cloudExpiresAt = result.expiresAtUnix
        if !result.userId.isEmpty { cloudUserId = result.userId }
        if !result.email.isEmpty { cloudEmail = result.email }
        if cloudDisplayName.isEmpty, let at = cloudEmail.firstIndex(of: "@") { cloudDisplayName = String(cloudEmail[..<at]) }
        isCloudLoggedIn = true
        saveState()
    }

    public func cloudSignIn(email: String, password: String) async {
        cloudBusy = true
        cloudNotice = ""
        defer { cloudBusy = false }
        let result = await CloudClient.signIn(email: email, password: password)
        if result.ok { storeCloudSession(result); cloudNotice = text("登录成功", "Signed in") }
        else { cloudNotice = result.error.isEmpty ? text("登录失败", "Sign in failed") : result.error }
    }

    #if DEBUG
    public func configurePreviewCloudSession(email: String, historyCount: Int = 12) {
        cloudEmail = email
        cloudDisplayName = email.split(separator: "@").first.map(String.init) ?? email
        cloudUserId = "preview-user"
        cloudExpiresAt = unixNow() + 3600
        isCloudLoggedIn = true
        downloadedCloudHistoryCount = historyCount
    }
    #endif

    public func cloudSignUp(email: String, password: String) async {
        cloudBusy = true
        cloudNotice = ""
        defer { cloudBusy = false }
        let result = await CloudClient.signUp(email: email, password: password)
        if result.needsConfirmation { cloudNotice = text("注册成功，请到邮箱完成验证后再登录。", "Account created. Check your email, then sign in.") }
        else if result.ok { storeCloudSession(result); cloudNotice = text("注册成功并已登录", "Account created and signed in") }
        else { cloudNotice = result.error.isEmpty ? text("注册失败", "Sign up failed") : result.error }
    }

    public func cloudSignOut() async {
        cloudBusy = true
        defer { cloudBusy = false }
        let token = KeychainStore.read("accessToken")
        if !token.isEmpty { try? await CloudClient(accessToken: token).signOut() }
        KeychainStore.delete("accessToken")
        KeychainStore.delete("refreshToken")
        isCloudLoggedIn = false
        cloudUserId = ""
        cloudEmail = ""
        cloudDisplayName = ""
        cloudExpiresAt = 0
        cloudNotice = text("已退出云端账号", "Signed out")
        saveState()
    }

    private func ensureCloudToken() async throws -> String {
        guard isCloudLoggedIn else { throw CoreError.cloud(text("请先登录云端账号", "Please sign in first")) }
        let access = KeychainStore.read("accessToken")
        if !access.isEmpty, cloudExpiresAt > unixNow() + 60 { return access }
        let refresh = KeychainStore.read("refreshToken")
        guard !refresh.isEmpty else { throw CoreError.cloud(text("登录状态已失效，请重新登录", "Session expired — please sign in again")) }
        let result = await CloudClient.refresh(refresh)
        guard result.ok else { throw CoreError.cloud(result.error.isEmpty ? text("登录状态已失效", "Session expired") : result.error) }
        storeCloudSession(result)
        return result.accessToken
    }

    private func buildCloudConfig() -> [String: Any] {
        [
            "version": 1,
            "light": !darkTheme,
            "lang": language.rawValue,
            "topMost": topMost,
            "sourceMode": "serato",
            "winW": Int(state.winW),
            "winH": Int(state.winH),
            "styles": state.styles
        ]
    }

    public func cloudUploadConfig() async {
        cloudBusy = true; cloudNotice = ""; defer { cloudBusy = false }
        do {
            let token = try await ensureCloudToken()
            try await CloudClient(accessToken: token).putSettings(userId: cloudUserId, config: buildCloudConfig())
            state.cloudConfigAt = unixNow()
            saveState()
            cloudNotice = text("配置已上传", "Settings uploaded")
        } catch { cloudNotice = error.localizedDescription }
    }

    public func cloudDownloadConfig() async {
        cloudBusy = true; cloudNotice = ""; defer { cloudBusy = false }
        do {
            let token = try await ensureCloudToken()
            let result = try await CloudClient(accessToken: token).getSettings(userId: cloudUserId)
            guard result.found, let config = result.config else { throw CoreError.cloud(text("云端还没有保存过配置", "No settings saved in the cloud yet")) }
            if let light = config["light"] as? Bool { setTheme(dark: !light) }
            if let lang = config["lang"] as? String, let value = AppLanguage(rawValue: lang) { setLanguage(value) }
            if let top = config["topMost"] as? Bool { topMost = top }
            if let styles = config["styles"] as? [String: String] {
                state.styles = styles
                reloadLibrary()
            }
            state.cloudConfigAt = result.updatedAtUnix
            saveState()
            cloudNotice = text("配置已下载并应用", "Settings downloaded and applied")
        } catch { cloudNotice = error.localizedDescription }
    }

    public func refreshCloudRecommendations() async {
        guard isCloudLoggedIn else {
            cloudRecommendations = []
            cloudRecError = text("请先登录云端账号", "Please sign in to your cloud account first")
            return
        }
        guard let track = effectiveTrack, !track.cloudKey.isEmpty else {
            cloudRecommendations = []
            cloudRecError = text("请先播放或选择一首歌", "Play or select a track first")
            return
        }
        cloudRecLoading = true
        cloudRecError = ""
        defer { cloudRecLoading = false }
        do {
            let token = try await ensureCloudToken()
            let values = try await CloudClient(accessToken: token).recommendations(trackKey: track.cloudKey, limit: 8)
            if effectiveTrack?.cloudKey == track.cloudKey { cloudRecommendations = values }
        } catch {
            cloudRecommendations = []
            cloudRecError = error.localizedDescription
        }
    }

    public func cloudUploadHistory() async {
        cloudBusy = true; cloudNotice = ""; defer { cloudBusy = false }
        do {
            let token = try await ensureCloudToken()
            let built = buildSeratoCloudHistory()
            guard !built.events.isEmpty else {
                cloudLastSync = unixNow(); saveState()
                cloudNotice = text("没有可上传的接歌历史", "No play history to upload")
                return
            }
            let client = CloudClient(accessToken: token)
            var inserted = 0
            for start in stride(from: 0, to: built.events.count, by: 150) {
                let batch = Array(built.events[start..<min(start + 150, built.events.count)])
                var keys = Set<String>()
                for event in batch {
                    if let from = event["track_key"] as? String { keys.insert(from) }
                    if let to = event["next_track_key"] as? String { keys.insert(to) }
                }
                let batchTracks = keys.compactMap { built.tracks[$0] }
                inserted += try await client.ingestEvents(events: batch, tracks: batchTracks)
            }
            cloudLastSync = unixNow()
            saveState()
            cloudNotice = text("历史同步完成，新增 \(inserted) 条", "History synced: \(inserted) new transitions")
        } catch { cloudNotice = error.localizedDescription }
    }

    public var downloadedCloudHistoryMatchedCount: Int {
        (state.cloudHistory ?? []).filter {
            !$0.nextTrackKey.isEmpty && byCloudKey[$0.trackKey] != nil && byCloudKey[$0.nextTrackKey] != nil
        }.count
    }

    public func cloudDownloadHistory() async {
        cloudBusy = true; cloudNotice = ""; defer { cloudBusy = false }
        do {
            let token = try await ensureCloudToken()
            let events = try await CloudClient(accessToken: token).getPlayHistory(userId: cloudUserId)
            applyDownloadedCloudHistory(events)
            cloudLastSync = unixNow()
            saveState()
            if events.isEmpty {
                cloudNotice = text("云端还没有保存的接歌历史", "No mix history has been saved in the cloud yet")
            } else {
                let matched = downloadedCloudHistoryMatchedCount
                cloudNotice = text("已下载 \(events.count) 条接歌历史，其中 \(matched) 条匹配当前曲库并已合并到推荐", "Downloaded \(events.count) transitions; \(matched) match this library and were merged into recommendations")
            }
        } catch { cloudNotice = error.localizedDescription }
    }

    func applyDownloadedCloudHistory(_ events: [CloudHistoryEvent]) {
        var unique: [String: CloudHistoryEvent] = [:]
        for event in events where !event.clientEventId.isEmpty { unique[event.clientEventId] = event }
        let sorted = unique.values.sorted { lhs, rhs in
            if lhs.playedAtUnix == rhs.playedAtUnix { return lhs.clientEventId < rhs.clientEventId }
            return lhs.playedAtUnix < rhs.playedAtUnix
        }
        state.cloudHistory = sorted
        downloadedCloudHistoryCount = sorted.count
        reloadHistory()
        saveState()
    }

    private func buildSeratoCloudHistory() -> (events: [[String: Any]], tracks: [String: [String: Any]]) {
        guard let rows = try? SQLiteReader.query(path: dbPath, sql: """
            select cast(id as text), cast(coalesce(session_id,0) as text), cast(coalesce(asset_id,0) as text),
            cast(coalesce(start_time,0) as text), cast(coalesce(end_time,0) as text), coalesce(name,''),
            coalesce(artist,''), coalesce(album,''), cast(coalesce(bpm,0) as text), coalesce(key,'')
            from history_entry where played=1 and coalesce(asset_id,0)>0
            order by session_id asc, case when coalesce(start_time,0)>0 then start_time else end_time end asc, id asc
            """) else { return ([], [:]) }
        var events: [[String: Any]] = []
        var tracks: [String: [String: Any]] = [:]
        var currentSession: Int64 = .min
        var previous: [String?]?
        let iso = ISO8601DateFormatter()
        iso.formatOptions = [.withInternetDateTime, .withFractionalSeconds]
        for row in rows {
            let session = int64(row[safe: 1])
            if session != currentSession { currentSession = session; previous = nil }
            if let prev = previous {
                let previousStart = int64(prev[safe: 3])
                let currentStart = int64(row[safe: 3])
                var seconds = Double(currentStart - previousStart)
                if seconds <= 0 {
                    let previousEnd = int64(prev[safe: 4])
                    if previousEnd > previousStart { seconds = Double(previousEnd - previousStart) }
                }
                let fromKey = CloudKey.make(title: string(prev, 5), artist: string(prev, 6))
                let toKey = CloudKey.make(title: string(row, 5), artist: string(row, 6))
                if seconds > 0, !fromKey.isEmpty, !toKey.isEmpty, int64(prev[safe: 2]) != int64(row[safe: 2]) {
                    putCloudTrack(&tracks, key: fromKey, title: string(prev, 5), artist: string(prev, 6), album: string(prev, 7), bpm: double(prev[safe: 8]), keyName: string(prev, 9), lengthMs: 0)
                    putCloudTrack(&tracks, key: toKey, title: string(row, 5), artist: string(row, 6), album: string(row, 7), bpm: double(row[safe: 8]), keyName: string(row, 9), lengthMs: 0)
                    let id = "serato:\(session):\(string(prev, 0)):\(string(row, 0))"
                    events.append([
                        "client_event_id": id, "track_key": fromKey, "next_track_key": toKey,
                        "transition_seconds": (seconds * 100).rounded() / 100,
                        "played_at": iso.string(from: Date(timeIntervalSince1970: Double(currentStart))),
                        "session_id": "serato-\(session)", "source": "serato"
                    ])
                }
            }
            previous = row
        }
        return (events, tracks)
    }

    private func putCloudTrack(_ tracks: inout [String: [String: Any]], key: String, title: String, artist: String, album: String, bpm: Double, keyName: String, lengthMs: Int64) {
        var value = tracks[key] ?? ["track_key": key, "title": "", "artist": "", "album": "", "bpm": 0.0, "key": "", "isrc": "", "duration_ms": 0.0, "source": "serato"]
        if !title.isEmpty { value["title"] = title }
        if !artist.isEmpty { value["artist"] = artist }
        if !album.isEmpty { value["album"] = album }
        if bpm > 0 { value["bpm"] = bpm }
        if !keyName.isEmpty { value["key"] = keyName }
        if lengthMs > 0 { value["duration_ms"] = Double(lengthMs) }
        tracks[key] = value
    }

    public func publishSet(_ id: String) async {
        guard var value = set(with: id) else { return }
        cloudBusy = true; cloudNotice = ""; defer { cloudBusy = false }
        do {
            let token = try await ensureCloudToken()
            if value.author.isEmpty { value.author = cloudDisplayName.isEmpty ? cloudEmail : cloudDisplayName }
            let cloudId = try await CloudClient(accessToken: token).publishSet(value, userId: cloudUserId)
            value.cloudId = cloudId.isEmpty ? value.cloudId : cloudId
            value.publishedAt = ISO8601DateFormatter().string(from: Date())
            value.updatedAt = unixNow()
            updateSet(value)
            cloudNotice = value.isPublic ? text("Set 已发布到云端", "Set published") : text("Set 已保存到云端（未公开）", "Set saved privately")
        } catch { cloudNotice = error.localizedDescription }
    }

    public func deleteCloudSet(localId: String) async {
        guard var value = set(with: localId), !value.cloudId.isEmpty else { return }
        cloudBusy = true; cloudNotice = ""; defer { cloudBusy = false }
        do {
            let token = try await ensureCloudToken()
            try await CloudClient(accessToken: token).deleteSet(cloudId: value.cloudId)
            value.cloudId = ""
            updateSet(value)
            cloudNotice = text("已删除云端 Set", "Cloud Set deleted")
        } catch { cloudNotice = error.localizedDescription }
    }

    public func refreshPublicSets() async {
        cloudBusy = true; cloudNotice = ""; defer { cloudBusy = false }
        do {
            publicSets = try await CloudClient().listPublicSets(limit: 50)
            if publicSets.isEmpty { cloudNotice = text("暂时没有公开 Set", "No public Sets yet") }
        } catch { cloudNotice = error.localizedDescription }
    }

    public func importPublicSet(_ cloudSet: MixSet) {
        var value = cloudSet
        value.localId = UUID().uuidString
        value.updatedAt = unixNow()
        for index in value.items.indices {
            value.items[index].localTrackId = findByCloudKey(value.items[index].trackKey)?.id ?? 0
        }
        sets.append(value)
        saveState()
        cloudNotice = text("已导入本地 Set", "Imported to local Sets")
    }

    public func openInFinder(_ track: Track) {
        if !track.filePath.isEmpty, fileManager.fileExists(atPath: track.filePath) {
            NSWorkspace.shared.activateFileViewerSelecting([URL(fileURLWithPath: track.filePath)])
        }
    }
}

private func string(_ row: [String?], _ index: Int) -> String { row.indices.contains(index) ? (row[index] ?? "") : "" }
private func double(_ value: String?) -> Double { Double((value ?? "").trimmingCharacters(in: .whitespacesAndNewlines)) ?? 0 }
private func int64(_ value: String?) -> Int64 { Int64((value ?? "").trimmingCharacters(in: .whitespacesAndNewlines)) ?? 0 }

private extension Array where Element == String? {
    subscript(safe index: Int) -> String {
        indices.contains(index) ? (self[index] ?? "") : ""
    }
}
