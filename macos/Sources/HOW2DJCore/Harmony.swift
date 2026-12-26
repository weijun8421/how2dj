import Foundation
import CryptoKit
import AppKit

public enum Harmony {
    private static let map: [String: String] = {
        let keys = ["C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B"]
        let major = ["8B", "3B", "10B", "5B", "12B", "7B", "2B", "9B", "4B", "11B", "6B", "1B"]
        let minor = ["5A", "12A", "7A", "2A", "9A", "4A", "11A", "6A", "1A", "8A", "3A", "10A"]
        var result: [String: String] = [:]
        for index in keys.indices {
            result["M:" + keys[index]] = major[index]
            result["m:" + keys[index]] = minor[index]
        }
        return result
    }()

    public static func toCamelot(_ raw: String) -> String {
        var key = raw.trimmingCharacters(in: .whitespacesAndNewlines)
        guard !key.isEmpty else { return "" }
        if key.range(of: #"^[0-9]{1,2}[ABab]$"#, options: .regularExpression) != nil {
            return key.uppercased()
        }
        var minor = false
        if key.lowercased().hasSuffix("m") {
            minor = true
            key.removeLast()
        }
        guard !key.isEmpty else { return "" }
        guard let first = key.first else { return "" }
        key = String(first).uppercased() + key.dropFirst().lowercased()
        let replacements = ["Db": "C#", "Eb": "D#", "Gb": "F#", "Ab": "G#", "Bb": "A#", "Cb": "B", "Fb": "E", "E#": "F", "B#": "C", "♯": "#", "♭": "b"]
        for (from, to) in replacements { key = key.replacingOccurrences(of: from, with: to) }
        guard let c = key.first else { return "" }
        key = String(c).uppercased() + key.dropFirst().lowercased()
        return map[(minor ? "m:" : "M:") + key] ?? ""
    }

    public static func parseCamelot(_ raw: String) -> (Int, Character)? {
        let value = raw.trimmingCharacters(in: .whitespacesAndNewlines).uppercased()
        guard let letter = value.last, letter == "A" || letter == "B" else { return nil }
        guard let number = Int(value.dropLast()), (1...12).contains(number) else { return nil }
        return (number, letter)
    }

    public static func keyScore(_ a: String, _ b: String) -> Double {
        guard let left = parseCamelot(a), let right = parseCamelot(b) else { return 0 }
        if left.0 == right.0 && left.1 == right.1 { return 1.0 }
        if left.0 == right.0 { return 0.9 }
        var distance = abs(left.0 - right.0)
        if distance > 6 { distance = 12 - distance }
        if left.1 == right.1 {
            if distance == 1 { return 0.8 }
            if distance == 2 { return 0.6 }
            if distance == 3 { return 0.4 }
        }
        return 0.15
    }

    public static func bpmScore(_ a: Double, _ b: Double) -> Double {
        guard a > 0, b > 0 else { return 0 }
        let r1 = abs(b - a) / a
        let r2 = abs(b - 2 * a) / (2 * a)
        let r3 = abs(b - a / 2) / (a / 2)
        let r = min(r1, min(r2, r3))
        var score: Double
        if r <= 0.012 { score = 1.0 }
        else if r <= 0.025 { score = 0.92 }
        else if r <= 0.045 { score = 0.78 }
        else if r <= 0.07 { score = 0.58 }
        else if r <= 0.10 { score = 0.38 }
        else { score = max(0.05, 1 - r * 3) }
        if bpmRelation(a, b) != 0 { score *= 0.55 }
        return score
    }

    public static func bpmRelation(_ a: Double, _ b: Double) -> Int {
        guard a > 0, b > 0 else { return 0 }
        let r1 = abs(b - a) / a
        let r2 = abs(b - 2 * a) / (2 * a)
        let r3 = abs(b - a / 2) / (a / 2)
        if r1 <= r2 && r1 <= r3 { return 0 }
        return r3 < r2 ? -1 : 1
    }
}

public enum TrackStyles {
    public static let hipHop = "Hip-Hop/Rap"
    public static let pop = "Pop"
    public static let electronic = "电子/舞曲"
    public static let band = "摇滚/乐队"
    public static let indie = "独立/民谣"
    public static let other = "其他"
    public static let all = [hipHop, pop, electronic, band, indie, other]

    private static let artistMap: [String: String] = {
        var map: [String: String] = [:]
        func add(_ style: String, _ names: [String]) { names.forEach { map[$0.lowercased()] = style } }
        add(pop, ["Kiri T", "By2", "陈奕迅", "eason and the duo band", "徐佳莹", "小霞", "卫兰", "G.E.M.邓紫棋", "陶喆", "郭采洁", "曾沛慈", "张月", "薛凯琪", "蔡健雅", "王菲", "王心凌", "张惠妹", "周慧敏", "余佳运", "moon tang", "黄小琥", "黄丽玲", "项睿娴", "韦雄", "韦礼安", "钟嘉欣", "郭静", "许嵩", "袁娅维TIA RAY", "莫文蔚", "范玮琪", "汪苏泷", "王贰浪", "林忆莲", "杨坤", "杨千嬅", "杨丞琳", "李遐怡", "JENNIE", "李玖哲", "李佳薇", "方大同", "戴佩妮", "孙燕姿", "华晨宇", "MC 张天赋", "AGA", "Gordon Flanders", "Gareth.T", "张靓颖", "张碧晨", "Frank Ocean", "The Weeknd", "Justin Bieber", "Jason Derulo", "JVKE", "24kGoldn", "Becky G", "Burna Boy", "George Michael", "Patti Austin", "LISA", "aespa", "XG", "FIFTY FIFTY", "YELLOW黄宣", "9m88"])
        add(electronic, ["2hollis", "Tiffany Day", "slayr", "Jane Remover", "Xanemusic", "Marc Benjamin", "RayRay", "Castion", "Sweet Harmony", "Aaron Smith", "Krono", "Cyber Foxx", "FKA twigs", "Krimsonn"])
        add(band, ["Imagine Dragons", "Blitz Kids", "Fine乐团", "RADWIMPS", "Tame Impala"])
        add(indie, ["宋冬野", "陈粒", "陈绮贞", "卢广仲"])
        add(other, ["Serato", "VALORANT", "Stella Mwangi", "Quadrant Shield Music", "V.A.", "坂本龍一", "澤野弘之", "Arijit Singh", "Olamide", "Gordinho Bolado", "BabyWay", "Altajmusic", "Yoanko Futura"])
        add(hipHop, ["Don Toliver", "Kanye West", "Ye", "Playboi Carti", "Kendrick Lamar", "Drake", "Gunna", "Lil Baby", "Young Thug", "A$AP Rocky", "Skepta", "Central Cee", "Dave", "JID", "21 Savage", "Lil Uzi Vert", "NLE Choppa", "Kodak Black", "CJ", "Juice WRLD", "Eminem", "XXXTENTACION", "PnB Rock", "Trippie Redd", "Nicki Minaj", "Ice Spice", "MC HotDog 热狗", "GAI周延", "KnowKnow", "Melo", "PSY.P", "GALI", "ICE杨长青", "KEY.L刘聪", "功夫胖KUNGFU-PEN", "法老", "艾热 AIR", "艾福杰尼", "邓典果DDG", "谢帝", "王以太", "李佳隆", "李大奔BENZO", "杨和苏KeyNG", "马思唯", "艾志恒Asen", "蛋堡", "国蛋", "顽童MJ116", "YoungQueenz", "Dough-Boy", "TizzyT", "Slick Rick", "Nujabes", "McKinley Dixon"])
        return map
    }()

    public static func classify(_ track: Track, overrides: [String: String]) -> String {
        if let override = overrides[String(track.id)], !override.isEmpty { return override }
        let genre = track.genre.trimmingCharacters(in: .whitespacesAndNewlines).lowercased()
        if !genre.isEmpty {
            if genre.contains("hip") || genre.contains("rap") || genre.contains("trap") { return hipHop }
            if genre.contains("pop") { return pop }
            if ["house", "electronic", "dance", "edm", "techno", "dnb"].contains(where: genre.contains) { return electronic }
            if genre.contains("rock") { return band }
            if ["folk", "indie", "country"].contains(where: genre.contains) { return indie }
            return other
        }
        if track.artist.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty { return other }
        let separators = CharacterSet(charactersIn: "/&,;、，")
        let parts = track.artist.components(separatedBy: separators).map { $0.trimmingCharacters(in: .whitespaces) }.filter { !$0.isEmpty }
        for part in parts {
            if let style = artistMap[part.lowercased()] { return style }
        }
        return hipHop
    }
}

public enum CloudKey {
    public static func normalize(_ value: String) -> String {
        value.unicodeScalars.filter { CharacterSet.alphanumerics.contains($0) }
            .map(String.init).joined().lowercased()
    }

    public static func make(title: String, artist: String) -> String {
        let raw = normalize(title) + "\u{1}" + normalize(artist)
        guard normalize(title) != "" || normalize(artist) != "" else { return "" }
        let digest = Insecure.SHA1.hash(data: Data(raw.utf8))
        let hex = digest.map { String(format: "%02x", $0) }.joined()
        return "ht:" + hex
    }
}

public enum CoverArt {
    private static let cache = NSCache<NSString, NSImage>()

    public static func embeddedImageData(path: String) -> Data? {
        guard !path.isEmpty, FileManager.default.fileExists(atPath: path) else { return nil }
        if path.lowercased().hasSuffix(".mp3") { return readMp3Cover(path) }
        return readFlacCover(path)
    }

    public static func hasEmbeddedCover(path: String) -> Bool {
        embeddedImageData(path: path) != nil
    }

    public static func loadSquare(path: String, size: Int = 128) -> NSImage? {
        let cacheKey = "\(path)#\(size)" as NSString
        if let cached = cache.object(forKey: cacheKey) { return cached }
        guard let data = embeddedImageData(path: path), let image = NSImage(data: data) else { return nil }
        let square = NSImage(size: NSSize(width: size, height: size))
        square.lockFocus()
        let scale = max(CGFloat(size) / image.size.width, CGFloat(size) / image.size.height)
        let width = image.size.width * scale
        let height = image.size.height * scale
        image.draw(in: NSRect(x: (CGFloat(size) - width) / 2, y: (CGFloat(size) - height) / 2, width: width, height: height),
                   from: .zero, operation: .copy, fraction: 1)
        square.unlockFocus()
        cache.setObject(square, forKey: cacheKey)
        return square
    }

    private static func synchsafe(_ data: Data, _ offset: Int) -> Int {
        ((Int(data[offset]) & 0x7F) << 21) | ((Int(data[offset + 1]) & 0x7F) << 14) | ((Int(data[offset + 2]) & 0x7F) << 7) | (Int(data[offset + 3]) & 0x7F)
    }

    private static func readMp3Cover(_ path: String) -> Data? {
        guard let handle = try? FileHandle(forReadingFrom: URL(fileURLWithPath: path)) else { return nil }
        defer { try? handle.close() }
        guard let header = try? handle.read(upToCount: 10), header.count == 10, header[0] == 0x49, header[1] == 0x44, header[2] == 0x33 else { return nil }
        let version = header[3]
        let flags = header[5]
        let tagSize = synchsafe(header, 6)
        guard tagSize > 0, tagSize <= 32 * 1024 * 1024, let tagData = try? handle.read(upToCount: tagSize) else { return nil }
        let tag = [UInt8](tagData)
        var position = 0
        if (flags & 0x40) != 0 {
            if version >= 4 { position = synchsafe(tagData, 0) }
            else if tag.count >= 4 { position = 4 + ((Int(tag[0]) << 24) | (Int(tag[1]) << 16) | (Int(tag[2]) << 8) | Int(tag[3])) }
        }
        while position + 10 <= tag.count {
            let c0 = tag[position]
            guard (c0 >= 65 && c0 <= 90) || (c0 >= 48 && c0 <= 57) else { break }
            let id = String(bytes: tag[position..<(position + 4)], encoding: .ascii) ?? ""
            let size = version >= 4 ? synchsafe(Data(tag), position + 4) : ((Int(tag[position + 4]) << 24) | (Int(tag[position + 5]) << 16) | (Int(tag[position + 6]) << 8) | Int(tag[position + 7]))
            position += 10
            guard size > 0, position + size <= tag.count else { break }
            if id == "APIC" { return parseApic(tag, position, size) }
            position += size
        }
        return nil
    }

    private static func parseApic(_ tag: [UInt8], _ offset: Int, _ size: Int) -> Data? {
        let end = min(tag.count, offset + size)
        guard offset < end else { return nil }
        let encoding = tag[offset]
        var position = offset + 1
        while position < end && tag[position] != 0 { position += 1 }
        position += 2
        if encoding == 1 || encoding == 2 {
            while position + 1 < end && !(tag[position] == 0 && tag[position + 1] == 0) { position += 2 }
            position += 2
        } else {
            while position < end && tag[position] != 0 { position += 1 }
            position += 1
        }
        var index = position
        while index < end {
            if index + 2 < end && tag[index] == 0xFF && tag[index + 1] == 0xD8 && tag[index + 2] == 0xFF {
                return Data(tag[index..<end])
            }
            if index + 3 < end && tag[index] == 0x89 && tag[index + 1] == 0x50 && tag[index + 2] == 0x4E && tag[index + 3] == 0x47 {
                return Data(tag[index..<end])
            }
            index += 1
        }
        return nil
    }

    private static func readFlacCover(_ path: String) -> Data? {
        guard let handle = try? FileHandle(forReadingFrom: URL(fileURLWithPath: path)) else { return nil }
        defer { try? handle.close() }
        guard let magic = try? handle.read(upToCount: 4), magic == Data("fLaC".utf8) else { return nil }
        var isLast = false
        while !isLast {
            guard let header = try? handle.read(upToCount: 4), header.count == 4 else { return nil }
            isLast = (header[0] & 0x80) != 0
            let type = header[0] & 0x7F
            let length = (Int(header[1]) << 16) | (Int(header[2]) << 8) | Int(header[3])
            if type == 6, let data = try? handle.read(upToCount: length) {
                let bytes = [UInt8](data)
                guard bytes.count >= 32 else { return nil }
                var p = 4
                let mimeLen = readBE32(bytes, p); p += 4 + mimeLen
                guard p + 4 <= bytes.count else { return nil }
                let descLen = readBE32(bytes, p); p += 4 + descLen + 16
                guard p + 4 <= bytes.count else { return nil }
                let imgLen = readBE32(bytes, p); p += 4
                guard imgLen > 0, p + imgLen <= bytes.count else { return nil }
                return Data(bytes[p..<(p + imgLen)])
            }
            _ = try? handle.seek(toOffset: handle.offsetInFile + UInt64(length))
        }
        return nil
    }

    private static func readBE32(_ bytes: [UInt8], _ p: Int) -> Int {
        (Int(bytes[p]) << 24) | (Int(bytes[p + 1]) << 16) | (Int(bytes[p + 2]) << 8) | Int(bytes[p + 3])
    }
}
