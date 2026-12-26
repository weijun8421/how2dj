import XCTest
import SQLite3
@testable import HOW2DJCore

final class HOW2DJCoreTests: XCTestCase {
    func testCamelotAndScoring() {
        XCTAssertEqual(Harmony.toCamelot("Am"), "8A")
        XCTAssertEqual(Harmony.toCamelot("C"), "8B")
        XCTAssertEqual(Harmony.toCamelot("F#m"), "11A")
        XCTAssertEqual(Harmony.toCamelot("9A"), "9A")
        XCTAssertEqual(Harmony.keyScore("8A", "8A"), 1.0)
        XCTAssertEqual(Harmony.keyScore("8A", "8B"), 0.9)
        XCTAssertGreaterThan(Harmony.bpmScore(128, 129), Harmony.bpmScore(128, 140))
        XCTAssertLessThan(Harmony.bpmScore(128, 64), Harmony.bpmScore(128, 129))
        XCTAssertEqual(Harmony.bpmRelation(128, 64), -1)
        XCTAssertEqual(Harmony.bpmRelation(128, 256), 1)
    }

    func testCloudKeyIsStableAndNormalized() {
        let a = CloudKey.make(title: "Song Name!", artist: "Artist / Feature")
        let b = CloudKey.make(title: "songname", artist: "artistfeature")
        XCTAssertEqual(a, b)
        XCTAssertTrue(a.hasPrefix("ht:"))
        XCTAssertEqual(a.count, 43)
    }

    func testSupabaseSignupAuthResponseShapes() throws {
        let directUser = Data(#"{"id":"user-1","email":"dj@example.com","confirmation_sent_at":"2026-12-26T12:00:00Z"}"#.utf8)
        let pending = CloudClient.parseAuthResponse(directUser, signup: true)
        XCTAssertTrue(pending.ok)
        XCTAssertTrue(pending.needsConfirmation)
        XCTAssertEqual(pending.userId, "user-1")
        XCTAssertEqual(pending.email, "dj@example.com")
        XCTAssertTrue(pending.error.isEmpty)

        let nestedUser = Data(#"{"user":{"id":"user-2","email":"nested@example.com"}}"#.utf8)
        let nestedPending = CloudClient.parseAuthResponse(nestedUser, signup: true, fallbackEmail: "fallback@example.com")
        XCTAssertTrue(nestedPending.ok)
        XCTAssertTrue(nestedPending.needsConfirmation)
        XCTAssertEqual(nestedPending.email, "nested@example.com")

        let emptyPending = CloudClient.parseAuthResponse(Data("{}".utf8), signup: true, fallbackEmail: "fallback@example.com")
        XCTAssertTrue(emptyPending.ok)
        XCTAssertTrue(emptyPending.needsConfirmation)
        XCTAssertEqual(emptyPending.email, "fallback@example.com")

        let signedIn = Data(#"{"access_token":"access","refresh_token":"refresh","expires_in":3600,"user":{"id":"user-3","email":"ready@example.com"}}"#.utf8)
        let session = CloudClient.parseAuthResponse(signedIn, signup: false)
        XCTAssertTrue(session.ok)
        XCTAssertFalse(session.needsConfirmation)
        XCTAssertEqual(session.accessToken, "access")
        XCTAssertEqual(session.refreshToken, "refresh")
        XCTAssertEqual(session.userId, "user-3")
    }

    func testStyleClassification() {
        var track = Track(id: 1)
        track.genre = "House"
        XCTAssertEqual(TrackStyles.classify(track, overrides: [:]), TrackStyles.electronic)
        track.genre = ""
        track.artist = "Frank Ocean"
        XCTAssertEqual(TrackStyles.classify(track, overrides: [:]), TrackStyles.pop)
        XCTAssertEqual(TrackStyles.classify(track, overrides: ["1": TrackStyles.other]), TrackStyles.other)
    }

    func testReadOnlyReaderSeesLiveWAL() throws {
        let directory = FileManager.default.temporaryDirectory.appendingPathComponent("how2dj-tests-" + UUID().uuidString)
        try FileManager.default.createDirectory(at: directory, withIntermediateDirectories: true)
        defer { try? FileManager.default.removeItem(at: directory) }
        let path = directory.appendingPathComponent("master.sqlite").path

        var db: OpaquePointer?
        XCTAssertEqual(sqlite3_open(path, &db), SQLITE_OK)
        defer { if let db { sqlite3_close(db) } }
        let setup = """
            PRAGMA journal_mode=WAL;
            PRAGMA wal_autocheckpoint=0;
            CREATE TABLE asset(id INTEGER PRIMARY KEY, name TEXT);
            INSERT INTO asset(name) VALUES ('visible-through-wal');
            """
        XCTAssertEqual(sqlite3_exec(db, setup, nil, nil, nil), SQLITE_OK)
        XCTAssertTrue(FileManager.default.fileExists(atPath: path + "-wal"))
        let rows = try SQLiteReader.query(path: path, sql: "select name from asset")
        XCTAssertEqual(rows.first?.first ?? nil, "visible-through-wal")
    }

    func testSeratoSnapshotOccurrencesAndRecommendations() async throws {
        let directory = FileManager.default.temporaryDirectory.appendingPathComponent("how2dj-appmodel-" + UUID().uuidString)
        let stateDirectory = directory.appendingPathComponent("state")
        try FileManager.default.createDirectory(at: stateDirectory, withIntermediateDirectories: true)
        defer { try? FileManager.default.removeItem(at: directory) }
        let path = directory.appendingPathComponent("master.sqlite").path

        var db: OpaquePointer?
        XCTAssertEqual(sqlite3_open(path, &db), SQLITE_OK)
        let fixture = """
            CREATE TABLE connection(location_id INTEGER PRIMARY KEY, database_uri TEXT NOT NULL);
            CREATE TABLE asset(id INTEGER PRIMARY KEY, name TEXT, artist TEXT, album TEXT, key TEXT, bpm REAL, length_ms INTEGER, dj_play_count INTEGER, time_added INTEGER, portable_id TEXT, genre TEXT, location_id INTEGER, type TEXT, is_missing INTEGER);
            CREATE TABLE history_session(id INTEGER PRIMARY KEY, start_time INTEGER);
            CREATE TABLE history_entry(id INTEGER PRIMARY KEY, session_id INTEGER, asset_id INTEGER, name TEXT, artist TEXT, bpm REAL, key TEXT, end_time INTEGER, played INTEGER, start_time INTEGER);
            INSERT INTO asset VALUES(1,'Midnight Drive','Nova','Night Sessions','Am',128,240000,12,1766700000,'','Hip-Hop',1,'audio',0);
            INSERT INTO asset VALUES(2,'City Lights','Alden','Night Sessions','Em',127,225000,8,1766600000,'','Pop',1,'audio',0);
            INSERT INTO asset VALUES(3,'Neon Rain','Mira','Afterhours','Am',129,210000,3,1766750000,'','Hip-Hop',1,'audio',0);
            INSERT INTO asset VALUES(4,'Slow Motion','Kiro','Afterhours','Em',126,198000,5,1766500000,'','Pop',1,'audio',0);
            INSERT INTO asset VALUES(5,'Last Call','Juno','Night Sessions','8A',128,205000,1,1766450000,'','Electronic',1,'audio',0);
            INSERT INTO asset VALUES(6,'Open Road','Sora','Afterhours','G',64,188000,0,1766400000,'','Pop',1,'audio',0);
            INSERT INTO history_session VALUES(1,1766600000);
            INSERT INTO history_entry VALUES(1,1,2,'City Lights','Alden',127,'Em',1766600120,1,1766600000);
            INSERT INTO history_entry VALUES(2,1,1,'Midnight Drive','Nova',128,'Am',1766600240,1,1766600120);
            INSERT INTO history_entry VALUES(3,1,4,'Slow Motion','Kiro',126,'Em',1766600360,1,1766600240);
            INSERT INTO history_session VALUES(2,1766700000);
            INSERT INTO history_entry VALUES(4,2,1,'Midnight Drive','Nova',128,'Am',0,1,1766700000);
            """
        XCTAssertEqual(sqlite3_exec(db, fixture, nil, nil, nil), SQLITE_OK)
        if let db { sqlite3_close(db) }

        setenv("HOW2DJ_DB_PATH", path, 1)
        setenv("HOW2DJ_DATA_DIR", stateDirectory.path, 1)
        defer {
            unsetenv("HOW2DJ_DB_PATH")
            unsetenv("HOW2DJ_DATA_DIR")
        }

        await MainActor.run {
            let model = AppModel()
            model.tick()
            XCTAssertEqual(model.library.count, 6)
            XCTAssertTrue(model.snapshot.playing)
            XCTAssertEqual(model.snapshot.current?.name, "Midnight Drive")
            XCTAssertEqual(model.transitions["2>1"], 1)
            XCTAssertEqual(model.transitions["1>4"], 1)
            let occurrences = model.occurrences(for: model.snapshot.current)
            XCTAssertEqual(occurrences.count, 1)
            XCTAssertEqual(occurrences.first?.prevId, 2)
            XCTAssertEqual(occurrences.first?.nextId, 4)
            XCTAssertEqual(model.search("Nova", max: 10).map(\.id), [1])

            let next = model.recommendations(tab: .next, page: 0, pageSize: 10)
            XCTAssertEqual(Set(next.prefix(2).map(\.track.id)), Set([3, 5]))
            XCTAssertEqual(next.first?.score ?? 0, 0.85, accuracy: 0.0001)
            XCTAssertTrue(next.contains(where: { $0.track.id == 4 && $0.historyCount == 1 }))
            XCTAssertFalse(next.contains(where: { $0.track.id == 1 }))

            model.selectedTrackId = 3
            XCTAssertEqual(model.effectiveTrack?.name, "Neon Rain")
            model.returnToLive()
            XCTAssertEqual(model.effectiveTrack?.name, "Midnight Drive")

            let setId = model.createSet()
            if var value = model.set(with: setId) {
                value.title = "Live Test Set"
                value.style = "Hip-Hop/Rap"
                model.updateSet(value)
            }
            if let current = model.snapshot.current { model.addTrack(current, toSet: setId) }
            if let next = next.first?.track { model.addTrack(next, toSet: setId) }
            XCTAssertEqual(model.set(with: setId)?.items.count, 2)
            let firstTitle = model.set(with: setId)?.items.first?.title
            model.moveItem(at: 0, offset: 1, inSet: setId)
            XCTAssertEqual(model.set(with: setId)?.items.last?.title, firstTitle)
            model.startSet(setId)
            let timeline = model.timeline(for: setId)
            XCTAssertEqual(timeline.currentIndex, 0)
            XCTAssertGreaterThan(timeline.remaining, 0)
            XCTAssertEqual(timeline.total, model.set(with: setId)?.totalPlaySeconds)
            model.stopSet()
            model.removeItem(at: 0, fromSet: setId)
            XCTAssertEqual(model.set(with: setId)?.items.count, 1)

            guard let track2 = model.libraryTrack(id: 2), let track3 = model.libraryTrack(id: 3),
                  let track4 = model.libraryTrack(id: 4), let track5 = model.libraryTrack(id: 5),
                  let track1 = model.libraryTrack(id: 1) else {
                XCTFail("Missing fixture tracks")
                return
            }
            let remoteA = CloudHistoryEvent(clientEventId: "remote-s1-a", trackKey: track4.cloudKey,
                                             nextTrackKey: track3.cloudKey, transitionSeconds: 90,
                                             playedAt: "2026-12-26T12:00:00Z", sessionId: "remote-1", source: "serato")
            let remoteB = CloudHistoryEvent(clientEventId: "remote-s1-b", trackKey: track3.cloudKey,
                                             nextTrackKey: track5.cloudKey, transitionSeconds: 75,
                                             playedAt: "2026-12-26T12:01:00Z", sessionId: "remote-1", source: "serato")
            let localDuplicate = CloudHistoryEvent(clientEventId: "serato:1:1:2", trackKey: track2.cloudKey,
                                                    nextTrackKey: track1.cloudKey, transitionSeconds: 60,
                                                    playedAt: "2026-12-26T11:00:00Z", sessionId: "serato-1", source: "serato")
            model.applyDownloadedCloudHistory([remoteA, remoteB, localDuplicate])
            XCTAssertEqual(model.downloadedCloudHistoryCount, 3)
            XCTAssertEqual(model.transitions["4>3"], 1)
            XCTAssertEqual(model.transitions["3>5"], 1)
            XCTAssertEqual(model.transitions["2>1"], 1, "Local Serato event must not be double-counted")
            XCTAssertEqual(model.mixSecondsAverage("4>3") ?? 0, 90, accuracy: 0.001)
            XCTAssertEqual(model.suggestedPlaySeconds(for: track4), 90)
            XCTAssertTrue(model.occurrences(for: track4).contains(where: { $0.nextId == 3 }))
            XCTAssertTrue(model.occurrences(for: track3).contains(where: { $0.prevId == 4 && $0.nextId == 5 }))

            model.setLanguage(.en)
            model.setTheme(dark: false)
            XCTAssertEqual(model.text("中文", "English"), "English")
            let restored = AppModel()
            XCTAssertEqual(restored.language, .en)
            XCTAssertFalse(restored.darkTheme)
            XCTAssertEqual(restored.set(with: setId)?.title, "Live Test Set")
        }
    }
}
