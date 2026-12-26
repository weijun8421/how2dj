import Foundation
import Security

public enum CloudConfig {
    public static let url = "https://uuvmgmguuinwchulhodi.supabase.co"
    // Public Supabase anon key baked into the open-source Windows client.
    public static let anonKey = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJpc3MiOiJzdXBhYmFzZSIsInJlZiI6InV1dm1nbWd1dWlud2NodWxob2RpIiwicm9sZSI6ImFub24iLCJpYXQiOjE3OTgxOTUxNDYsImV4cCI6MjExMzc3MTE0Nn0.DXsR61u3Sey1P6rMlurSK5LD_CfWPu6AnZak-FvgvUY"
}

public enum KeychainStore {
    private static let service = "com.how2dj.mac"

    public static func read(_ account: String) -> String {
        let query: [String: Any] = [
            kSecClass as String: kSecClassGenericPassword,
            kSecAttrService as String: service,
            kSecAttrAccount as String: account,
            kSecReturnData as String: true,
            kSecMatchLimit as String: kSecMatchLimitOne
        ]
        var result: CFTypeRef?
        guard SecItemCopyMatching(query as CFDictionary, &result) == errSecSuccess,
              let data = result as? Data else { return "" }
        return String(decoding: data, as: UTF8.self)
    }

    public static func save(_ value: String, account: String) {
        if value.isEmpty {
            delete(account)
            return
        }
        let data = Data(value.utf8)
        let query: [String: Any] = [
            kSecClass as String: kSecClassGenericPassword,
            kSecAttrService as String: service,
            kSecAttrAccount as String: account
        ]
        let update: [String: Any] = [kSecValueData as String: data, kSecAttrAccessible as String: kSecAttrAccessibleAfterFirstUnlock]
        if SecItemUpdate(query as CFDictionary, update as CFDictionary) == errSecItemNotFound {
            var add = query
            add[kSecValueData as String] = data
            add[kSecAttrAccessible as String] = kSecAttrAccessibleAfterFirstUnlock
            SecItemAdd(add as CFDictionary, nil)
        }
    }

    public static func delete(_ account: String) {
        let query: [String: Any] = [
            kSecClass as String: kSecClassGenericPassword,
            kSecAttrService as String: service,
            kSecAttrAccount as String: account
        ]
        SecItemDelete(query as CFDictionary)
    }
}

public struct CloudClient {
    public var accessToken: String?

    public init(accessToken: String? = nil) {
        self.accessToken = accessToken?.isEmpty == true ? nil : accessToken
    }

    private func request(_ method: String, _ path: String, body: Any? = nil, auth: Bool = true,
                         extraHeaders: [String: String] = [:]) async throws -> Data {
        guard let url = URL(string: CloudConfig.url + path) else {
            throw CoreError.cloud("无效的云端地址")
        }
        var request = URLRequest(url: url)
        request.httpMethod = method
        request.timeoutInterval = 30
        request.setValue("application/json; charset=utf-8", forHTTPHeaderField: "Content-Type")
        request.setValue("application/json", forHTTPHeaderField: "Accept")
        request.setValue("HOW2DJ/2.0-macOS", forHTTPHeaderField: "User-Agent")
        request.setValue(CloudConfig.anonKey, forHTTPHeaderField: "apikey")
        if auth, let token = accessToken, !token.isEmpty {
            request.setValue("Bearer " + token, forHTTPHeaderField: "Authorization")
        }
        for (key, value) in extraHeaders { request.setValue(value, forHTTPHeaderField: key) }
        if let body {
            if let text = body as? String { request.httpBody = Data(text.utf8) }
            else { request.httpBody = try JSONSerialization.data(withJSONObject: body, options: []) }
        }
        let (data, response) = try await URLSession.shared.data(for: request)
        guard let http = response as? HTTPURLResponse else { throw CoreError.cloud("网络请求失败") }
        guard (200..<300).contains(http.statusCode) else {
            throw CoreError.cloud(Self.extractError(data))
        }
        return data
    }

    private static func extractError(_ data: Data) -> String {
        guard !data.isEmpty else { return "网络请求失败" }
        if let object = try? JSONSerialization.jsonObject(with: data) as? [String: Any] {
            for key in ["error_description", "msg", "message", "error", "hint"] {
                if let value = object[key] as? String, !value.isEmpty,
                   !["invalid_grant", "Bad Request", "Unauthorized"].contains(value) {
                    return value
                }
            }
        }
        let text = String(decoding: data, as: UTF8.self)
        return text.count > 300 ? String(text.prefix(300)) : text
    }

    public static func signIn(email: String, password: String) async -> CloudAuthResult {
        await authenticate(path: "/auth/v1/token?grant_type=password", body: ["email": email, "password": password], signup: false)
    }

    public static func signUp(email: String, password: String) async -> CloudAuthResult {
        await authenticate(path: "/auth/v1/signup", body: ["email": email, "password": password], signup: true)
    }

    public static func refresh(_ refreshToken: String) async -> CloudAuthResult {
        await authenticate(path: "/auth/v1/token?grant_type=refresh_token", body: ["refresh_token": refreshToken], signup: false)
    }

    private static func authenticate(path: String, body: [String: Any], signup: Bool) async -> CloudAuthResult {
        do {
            let data = try await CloudClient().request("POST", path, body: body, auth: false)
            return parseAuthResponse(data, signup: signup, fallbackEmail: body["email"] as? String ?? "")
        } catch {
            var result = CloudAuthResult()
            result.error = error.localizedDescription
            return result
        }
    }

    static func parseAuthResponse(_ data: Data, signup: Bool, fallbackEmail: String = "") -> CloudAuthResult {
        var result = CloudAuthResult()
        let json = try? JSONSerialization.jsonObject(with: data)
        let object: [String: Any]?
        if let dictionary = json as? [String: Any] {
            object = dictionary
        } else if let array = json as? [[String: Any]] {
            object = array.first
        } else {
            object = nil
        }
        guard let object else {
            result.error = "空响应"
            return result
        }

        if let error = object["error_description"] as? String ?? object["msg"] as? String ?? object["message"] as? String,
           !error.isEmpty {
            result.error = error
            return result
        }

        let access = object["access_token"] as? String ?? ""
        let refresh = object["refresh_token"] as? String ?? ""
        let nestedUser = object["user"] as? [String: Any]
        let directUser: [String: Any]? = nestedUser == nil &&
            (object["id"] != nil || object["email"] != nil || object["confirmation_sent_at"] != nil || object["identities"] != nil)
            ? object : nil
        let user = nestedUser ?? directUser

        // Supabase returns a user (often at the top level, without a token)
        // when email confirmation is required. A 2xx signup without a token is
        // therefore a successful pending-confirmation response, not an error.
        if signup && access.isEmpty {
            result.ok = true
            result.needsConfirmation = true
            result.userId = user?["id"] as? String ?? object["id"] as? String ?? ""
            result.email = user?["email"] as? String ?? object["email"] as? String ?? fallbackEmail
            return result
        }

        guard !access.isEmpty else {
            result.error = "未返回访问令牌"
            return result
        }
        result.ok = true
        result.accessToken = access
        result.refreshToken = refresh
        let explicitExpiry = int64(object["expires_at"])
        if explicitExpiry > 0 { result.expiresAtUnix = explicitExpiry }
        else { result.expiresAtUnix = unixNow() + max(60, int64(object["expires_in"]) - 30) }
        result.userId = user?["id"] as? String ?? object["id"] as? String ?? ""
        result.email = user?["email"] as? String ?? object["email"] as? String ?? fallbackEmail
        return result
    }

    public func signOut() async throws {
        _ = try await request("POST", "/auth/v1/logout", body: [:])
    }

    public func getSettings(userId: String) async throws -> CloudSettingsResult {
        let encoded = userId.addingPercentEncoding(withAllowedCharacters: .urlQueryAllowed) ?? userId
        let data = try await request("GET", "/rest/v1/user_settings?select=config,updated_at&user_id=eq.\(encoded)")
        let rows = try JSONSerialization.jsonObject(with: data) as? [[String: Any]] ?? []
        guard let first = rows.first else { return CloudSettingsResult(ok: true, found: false, error: "", config: nil, updatedAtUnix: 0) }
        return CloudSettingsResult(ok: true, found: true, error: "", config: first["config"] as? [String: Any], updatedAtUnix: parseISO(first["updated_at"] as? String))
    }

    public func putSettings(userId: String, config: [String: Any]) async throws {
        _ = try await request("POST", "/rest/v1/user_settings?on_conflict=user_id",
                              body: ["user_id": userId, "config": config],
                              extraHeaders: ["Prefer": "resolution=merge-duplicates,return=representation"])
    }

    public func ingestEvents(events: [[String: Any]], tracks: [[String: Any]]) async throws -> Int {
        let data = try await request("POST", "/rest/v1/rpc/ingest_play_events", body: ["p_events": events, "p_tracks": tracks])
        if let number = try? JSONSerialization.jsonObject(with: data) as? NSNumber { return number.intValue }
        if let string = String(data: data, encoding: .utf8), let value = Int(string.trimmingCharacters(in: .whitespacesAndNewlines)) { return value }
        return 0
    }

    public func getPlayHistory(userId: String) async throws -> [CloudHistoryEvent] {
        let encoded = encodeQuery(userId)
        let select = "client_event_id,track_key,next_track_key,transition_seconds,played_at,session_id,source"
        var result: [CloudHistoryEvent] = []
        var seen = Set<String>()
        var offset = 0
        let pageSize = 1_000
        while offset < 100_000 {
            let path = "/rest/v1/play_events?select=\(select)&user_id=eq.\(encoded)&order=played_at.asc,id.asc&limit=\(pageSize)&offset=\(offset)"
            let data = try await request("GET", path)
            let rows = try JSONSerialization.jsonObject(with: data) as? [[String: Any]] ?? []
            if rows.isEmpty { break }
            for row in rows {
                let eventId = row["client_event_id"] as? String ?? ""
                let trackKey = row["track_key"] as? String ?? ""
                guard !eventId.isEmpty, !trackKey.isEmpty, seen.insert(eventId).inserted else { continue }
                result.append(CloudHistoryEvent(
                    clientEventId: eventId,
                    trackKey: trackKey,
                    nextTrackKey: row["next_track_key"] as? String ?? "",
                    transitionSeconds: max(0, double(row["transition_seconds"])),
                    playedAt: row["played_at"] as? String ?? "",
                    sessionId: row["session_id"] as? String ?? "",
                    source: row["source"] as? String ?? ""
                ))
            }
            offset += rows.count
        }
        return result
    }

    public func recommendations(trackKey: String, limit: Int = 8) async throws -> [CloudRecItem] {
        let data = try await request("POST", "/rest/v1/rpc/next_track_recommendations",
                                     body: ["p_track": trackKey, "p_limit": limit], auth: accessToken != nil)
        let rows = try JSONSerialization.jsonObject(with: data) as? [[String: Any]] ?? []
        return rows.compactMap { row in
            let key = row["next_track_key"] as? String ?? ""
            guard !key.isEmpty else { return nil }
            var item = CloudRecItem()
            item.nextTrackKey = key
            item.title = row["title"] as? String ?? ""
            item.artist = row["artist"] as? String ?? ""
            item.bpm = double(row["bpm"])
            item.key = row["key"] as? String ?? ""
            item.count = int64(row["n"])
            item.djCount = int64(row["dj_count"])
            item.share = double(row["share"])
            item.avgSeconds = row["avg_seconds"] == nil ? -1 : double(row["avg_seconds"])
            return item
        }
    }

    public func publishSet(_ set: MixSet, userId: String) async throws -> String {
        let body = serializeSet(set, userId: userId, includeUser: set.cloudId.isEmpty)
        let path = set.cloudId.isEmpty ? "/rest/v1/sets" : "/rest/v1/sets?id=eq." + encodeQuery(set.cloudId)
        let data = try await request(set.cloudId.isEmpty ? "POST" : "PATCH", path, body: body,
                                     extraHeaders: ["Prefer": "return=representation"])
        let rows = try JSONSerialization.jsonObject(with: data) as? [[String: Any]] ?? []
        return rows.first?["id"] as? String ?? set.cloudId
    }

    public func deleteSet(cloudId: String) async throws {
        _ = try await request("DELETE", "/rest/v1/sets?id=eq." + encodeQuery(cloudId))
    }

    public func listPublicSets(limit: Int = 50) async throws -> [MixSet] {
        let select = "id,title,description,style,author_name,is_public,items,updated_at,published_at"
        let path = "/rest/v1/sets?select=\(select)&is_public=eq.true&order=updated_at.desc&limit=\(max(1, min(limit, 100)))"
        let data = try await request("GET", path, auth: false)
        let rows = try JSONSerialization.jsonObject(with: data) as? [[String: Any]] ?? []
        return rows.map(parseSet)
    }

    public func listMySets(userId: String) async throws -> [MixSet] {
        let select = "id,title,description,style,author_name,is_public,items,updated_at,published_at"
        let path = "/rest/v1/sets?select=\(select)&user_id=eq.\(encodeQuery(userId))&order=updated_at.desc"
        let data = try await request("GET", path)
        let rows = try JSONSerialization.jsonObject(with: data) as? [[String: Any]] ?? []
        return rows.map(parseSet)
    }

    private func serializeSet(_ set: MixSet, userId: String, includeUser: Bool) -> [String: Any] {
        let iso = ISO8601DateFormatter()
        iso.formatOptions = [.withInternetDateTime, .withFractionalSeconds]
        var body: [String: Any] = [
            "title": set.title,
            "description": set.description,
            "style": set.style,
            "author_name": set.author,
            "is_public": set.isPublic,
            "items": set.items.map { item in
                ["track_key": item.trackKey, "title": item.title, "artist": item.artist, "album": item.album,
                 "bpm": item.bpm, "key": item.key, "length_seconds": item.lengthSeconds, "play_seconds": item.playSeconds] as [String: Any]
            }
        ]
        if set.isPublic { body["published_at"] = iso.string(from: Date()) }
        else { body["published_at"] = NSNull() }
        if includeUser { body["user_id"] = userId }
        return body
    }

    private func parseSet(_ row: [String: Any]) -> MixSet {
        var set = MixSet()
        set.cloudId = row["id"] as? String ?? ""
        set.localId = set.cloudId.isEmpty ? UUID().uuidString : "cloud-" + set.cloudId
        set.title = row["title"] as? String ?? ""
        set.description = row["description"] as? String ?? ""
        set.style = row["style"] as? String ?? ""
        set.author = row["author_name"] as? String ?? ""
        set.isPublic = bool(row["is_public"])
        set.publishedAt = row["published_at"] as? String ?? ""
        set.updatedAt = parseISO(row["updated_at"] as? String)
        let items = row["items"] as? [[String: Any]] ?? []
        set.items = items.map { item in
            var value = SetItem()
            value.trackKey = item["track_key"] as? String ?? ""
            value.title = item["title"] as? String ?? ""
            value.artist = item["artist"] as? String ?? ""
            value.album = item["album"] as? String ?? ""
            value.bpm = double(item["bpm"])
            value.key = item["key"] as? String ?? ""
            value.lengthSeconds = double(item["length_seconds"])
            value.playSeconds = item["play_seconds"] == nil ? 180 : double(item["play_seconds"])
            return value
        }
        return set
    }

    private func encodeQuery(_ value: String) -> String {
        value.addingPercentEncoding(withAllowedCharacters: .urlQueryAllowed) ?? value
    }
}

private func int64(_ value: Any?) -> Int64 {
    if let number = value as? NSNumber { return number.int64Value }
    if let string = value as? String { return Int64(string) ?? 0 }
    return 0
}

private func double(_ value: Any?) -> Double {
    if let number = value as? NSNumber { return number.doubleValue }
    if let string = value as? String { return Double(string) ?? 0 }
    return 0
}

private func bool(_ value: Any?) -> Bool {
    if let value = value as? Bool { return value }
    if let number = value as? NSNumber { return number.boolValue }
    if let string = value as? String { return string.lowercased() == "true" }
    return false
}

func parseISO(_ value: String?) -> Int64 {
    guard let value, !value.isEmpty else { return 0 }
    let formatter = ISO8601DateFormatter()
    formatter.formatOptions = [.withInternetDateTime, .withFractionalSeconds]
    if let date = formatter.date(from: value) { return Int64(date.timeIntervalSince1970) }
    formatter.formatOptions = [.withInternetDateTime]
    if let date = formatter.date(from: value) { return Int64(date.timeIntervalSince1970) }
    return 0
}
