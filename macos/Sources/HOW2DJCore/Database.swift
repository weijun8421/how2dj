import Foundation
import SQLite3

public enum SQLiteReader {
    /// Opens the database read-only. When Serato has a live WAL, SQLite reads the
    /// WAL through normal read-only mode. Without WAL/SHM files, immutable mode
    /// avoids creating sidecar files in Serato's library directory.
    public static func query(path: String, sql: String) throws -> [[String?]] {
        let fm = FileManager.default
        guard fm.fileExists(atPath: path) else { throw CoreError.fileNotFound(path) }
        let hasLiveWAL = fm.fileExists(atPath: path + "-wal") && fm.fileExists(atPath: path + "-shm")
        let immutableURI = URL(fileURLWithPath: path).absoluteString + "?mode=ro&immutable=1"

        var attempts: [(target: String, uri: Bool)] = []
        if hasLiveWAL {
            attempts.append((path, false))
            attempts.append((immutableURI, true))
        } else {
            attempts.append((immutableURI, true))
            attempts.append((path, false))
        }

        var lastCode: Int32 = SQLITE_ERROR
        var lastMessage = "unknown"
        for attempt in attempts {
            var db: OpaquePointer?
            var flags = SQLITE_OPEN_READONLY
            if attempt.uri { flags |= SQLITE_OPEN_URI }
            let openResult = sqlite3_open_v2(attempt.target, &db, flags, nil)
            if openResult != SQLITE_OK {
                lastCode = openResult
                lastMessage = db.map { String(cString: sqlite3_errmsg($0)) } ?? "open failed"
                if let db { sqlite3_close(db) }
                continue
            }
            guard let db else { continue }
            sqlite3_busy_timeout(db, 1_200)
            defer { sqlite3_close(db) }

            var statement: OpaquePointer?
            let prepareResult = sqlite3_prepare_v2(db, sql, -1, &statement, nil)
            if prepareResult != SQLITE_OK {
                lastCode = prepareResult
                lastMessage = String(cString: sqlite3_errmsg(db))
                continue
            }
            guard let statement else { continue }
            defer { sqlite3_finalize(statement) }

            var rows: [[String?]] = []
            let columnCount = Int(sqlite3_column_count(statement))
            while true {
                let step = sqlite3_step(statement)
                if step == SQLITE_ROW {
                    var row = [String?](repeating: nil, count: columnCount)
                    for column in 0..<columnCount {
                        guard let pointer = sqlite3_column_text(statement, Int32(column)) else { continue }
                        let count = Int(sqlite3_column_bytes(statement, Int32(column)))
                        let data = Data(bytes: pointer, count: count)
                        row[column] = String(decoding: data, as: UTF8.self)
                    }
                    rows.append(row)
                } else if step == SQLITE_DONE {
                    return rows
                } else {
                    lastCode = step
                    lastMessage = String(cString: sqlite3_errmsg(db))
                    break
                }
            }
        }
        throw CoreError.databaseOpen(lastCode, lastMessage)
    }
}
