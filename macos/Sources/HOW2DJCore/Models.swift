import Foundation

public enum AppLanguage: String, Codable, CaseIterable, Identifiable {
    case zh
    case en

    public var id: String { rawValue }
    public var title: String { self == .zh ? "中文" : "English" }
}

public enum RecommendationTab: String, CaseIterable, Identifiable {
    case occurrences
    case frequent
    case newTracks
    case next
    case longUnplayed
    case cloud

    public var id: String { rawValue }

    public func title(_ language: AppLanguage) -> String {
        switch (self, language) {
        case (.occurrences, .zh): return "前后曲"
        case (.occurrences, .en): return "Around"
        case (.frequent, .zh): return "常接歌曲"
        case (.frequent, .en): return "Frequent"
        case (.newTracks, .zh): return "新歌"
        case (.newTracks, .en): return "New"
        case (.next, .zh): return "下一首"
        case (.next, .en): return "Next"
        case (.longUnplayed, .zh): return "久未播放"
        case (.longUnplayed, .en): return "Unplayed"
        case (.cloud, .zh): return "云端"
        case (.cloud, .en): return "Cloud"
        }
    }
}

public struct Track: Identifiable, Codable, Hashable {
    public var id: Int64
    public var name: String = ""
    public var artist: String = ""
    public var album: String = ""
    public var key: String = ""
    public var camelot: String = ""
    public var bpm: Double = 0
    public var lengthMs: Int64 = 0
    public var playCount: Int = 0
    public var timeAdded: Int64 = 0
    public var portableId: String = ""
    public var genre: String = ""
    public var filePath: String = ""
    public var style: String = ""
    public var isrc: String = ""
    public var cloudKey: String = ""

    public init(id: Int64 = 0) {
        self.id = id
    }

    public var lengthSeconds: Double { Double(lengthMs) / 1000.0 }
    public var bpmText: String {
        if bpm <= 0 { return "--" }
        return bpm.rounded() == bpm ? String(format: "%.0f", bpm) : String(format: "%.1f", bpm)
    }
    public var keyText: String {
        let keyPart = key.trimmingCharacters(in: .whitespacesAndNewlines)
        if keyPart.isEmpty { return camelot.isEmpty ? "--" : camelot }
        if camelot.isEmpty { return keyPart }
        return keyPart + " · " + camelot
    }
}

public struct Rec: Identifiable {
    public var id: String { "\(track.id)-\(historyCount)-\(right)" }
    public var track: Track
    public var sub: String = ""
    public var right: String = ""
    public var score: Double = 0
    public var keyScore: Double = 0
    public var bpmScore: Double = 0
    public var historyCount: Int = 0

    public init(track: Track) {
        self.track = track
    }
}

public struct Occurrence: Identifiable, Hashable {
    public var id: String { "\(sessionId)-\(trackId)-\(timeUnix)-\(prevId)-\(nextId)" }
    public var sessionId: Int64
    public var trackId: Int64
    public var prevId: Int64
    public var nextId: Int64
    public var timeUnix: Int64
}

public struct Snapshot {
    public var hasData: Bool = false
    public var playing: Bool = false
    public var current: Track?
    public var currentEntry: Int64 = 0
    public var currentAsset: Int64 = 0
    public var playingDecks: Int = 0
    public var sessionPlayed: Set<Int64> = []
    public var error: String = ""

    public init() {}
}

public struct SetItem: Codable, Hashable, Identifiable {
    public var id: String { trackKey.isEmpty ? "\(localTrackId)-\(title)-\(artist)" : trackKey }
    public var trackKey: String = ""
    public var localTrackId: Int64 = 0
    public var title: String = ""
    public var artist: String = ""
    public var album: String = ""
    public var bpm: Double = 0
    public var key: String = ""
    public var lengthSeconds: Double = 0
    public var playSeconds: Double = 180

    public init() {}
}

public struct MixSet: Codable, Identifiable, Hashable {
    public var localId: String = UUID().uuidString
    public var cloudId: String = ""
    public var title: String = ""
    public var description: String = ""
    public var style: String = ""
    public var author: String = ""
    public var isPublic: Bool = false
    public var updatedAt: Int64 = 0
    public var publishedAt: String = ""
    public var items: [SetItem] = []

    public var id: String { localId }

    public init() {}

    public var totalPlaySeconds: Double {
        items.reduce(0) { $0 + max(0, $1.playSeconds) }
    }

    public var totalLengthSeconds: Double {
        items.reduce(0) { $0 + max(0, $1.lengthSeconds) }
    }
}

public struct CloudAuthResult {
    public var ok = false
    public var needsConfirmation = false
    public var error = ""
    public var accessToken = ""
    public var refreshToken = ""
    public var expiresAtUnix: Int64 = 0
    public var userId = ""
    public var email = ""
}

public struct CloudRecItem: Identifiable, Hashable {
    public var id: String { nextTrackKey }
    public var nextTrackKey = ""
    public var title = ""
    public var artist = ""
    public var bpm: Double = 0
    public var key = ""
    public var count: Int64 = 0
    public var djCount: Int64 = 0
    public var share: Double = 0
    public var avgSeconds: Double = -1
}

public struct CloudSettingsResult {
    public var ok = false
    public var found = false
    public var error = ""
    public var config: [String: Any]?
    public var updatedAtUnix: Int64 = 0
}

public struct CloudHistoryEvent: Codable, Hashable, Identifiable {
    public var clientEventId: String = ""
    public var trackKey: String = ""
    public var nextTrackKey: String = ""
    public var transitionSeconds: Double = 0
    public var playedAt: String = ""
    public var sessionId: String = ""
    public var source: String = ""

    public var id: String { clientEventId }
    public var playedAtUnix: Int64 { parseISO(playedAt) }

    public init() {}

    public init(clientEventId: String, trackKey: String, nextTrackKey: String,
                transitionSeconds: Double, playedAt: String, sessionId: String, source: String) {
        self.clientEventId = clientEventId
        self.trackKey = trackKey
        self.nextTrackKey = nextTrackKey
        self.transitionSeconds = transitionSeconds
        self.playedAt = playedAt
        self.sessionId = sessionId
        self.source = source
    }
}

public struct PersistedState: Codable {
    public var mix: [String: [Double]] = [:]
    public var lastTarget: [String: Int64] = [:]
    public var lastSec: [String: Double] = [:]
    public var topMost = true
    public var light = false
    public var lang = "zh"
    public var dbPath = ""
    public var posX: Double = -1
    public var posY: Double = -1
    public var winW: Double = 0
    public var winH: Double = 0
    public var styles: [String: String] = [:]
    public var sets: [MixSet] = []
    public var activeSetId = ""
    public var activeSetStart: Int64 = 0
    public var cloudUser = ""
    public var cloudEmail = ""
    public var cloudName = ""
    public var cloudExpires: Int64 = 0
    public var cloudConfigAt: Int64 = 0
    public var cloudLastSync: Int64 = 0
    public var cloudHistory: [CloudHistoryEvent]?

    public init() {}
}

public enum CoreError: LocalizedError {
    case fileNotFound(String)
    case databaseOpen(Int32, String)
    case databaseQuery(String)
    case cloud(String)
    case invalidResponse(String)

    public var errorDescription: String? {
        switch self {
        case .fileNotFound(let path): return "文件不存在：\(path)"
        case .databaseOpen(let code, let message): return "数据库打开失败 (\(code))：\(message)"
        case .databaseQuery(let message): return "数据库查询失败：\(message)"
        case .cloud(let message): return message
        case .invalidResponse(let message): return "响应解析失败：\(message)"
        }
    }
}

public func unixNow() -> Int64 { Int64(Date().timeIntervalSince1970) }

public func formatSeconds(_ seconds: Double) -> String {
    guard seconds.isFinite, seconds >= 0 else { return "--:--" }
    let total = Int(seconds.rounded(.down))
    return String(format: "%d:%02d", total / 60, total % 60)
}
