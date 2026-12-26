import Foundation
import Darwin
import SwiftUI
import AppKit
import HOW2DJCore

if let previewIndex = CommandLine.arguments.firstIndex(of: "--render-preview") {
    let outputPath = CommandLine.arguments.indices.contains(previewIndex + 1) ? CommandLine.arguments[previewIndex + 1] : "how2dj-preview.png"
    let mode = CommandLine.arguments.indices.contains(previewIndex + 2) ? CommandLine.arguments[previewIndex + 2] : "main"
    Task { @MainActor in
        let model = AppModel()
        model.tick()
        var width: CGFloat = 610
        var height: CGFloat = 760
        let content: AnyView
        switch mode {
        case "light":
            model.setTheme(dark: false)
            content = AnyView(RootView().environmentObject(model))
        case "next":
            model.selectedTab = .next
            content = AnyView(RootView().environmentObject(model))
        case "frequent":
            model.selectedTab = .frequent
            content = AnyView(RootView().environmentObject(model))
        case "search":
            model.searchText = "Nova"
            model.searchActive = true
            content = AnyView(RootView().environmentObject(model))
        case "set":
            width = 1080; height = 740
            let id = model.createSet()
            if var value = model.set(with: id) {
                value.title = "Midnight Drive Live"
                value.style = "Hip-Hop/Rap"
                value.author = "Nova"
                value.description = "晚间演出歌单 · 128 BPM"
                model.updateSet(value)
            }
            if let track = model.effectiveTrack {
                model.addTrack(track, toSet: id)
                if let next = model.recommendations(tab: .next, page: 0).first { model.addTrack(next.track, toSet: id) }
            }
            model.startSet(id)
            content = AnyView(SetStudioView().environmentObject(model))
        case "settings":
            width = 650; height = 700
            content = AnyView(SettingsView().environmentObject(model))
        case "cloud":
            width = 590; height = 650
            content = AnyView(CloudAccountView().environmentObject(model))
        case "cloud-signedin":
            width = 590; height = 650
            #if DEBUG
            model.configurePreviewCloudSession(email: "cloud@how2dj.demo", historyCount: 128)
            #endif
            content = AnyView(CloudAccountView().environmentObject(model))
        case "about":
            width = 360; height = 410
            content = AnyView(AboutView().environmentObject(model))
        default:
            content = AnyView(RootView().environmentObject(model))
        }
        let host = NSHostingView(rootView: content.frame(width: width, height: height))
        host.frame = NSRect(x: 0, y: 0, width: width, height: height)
        host.appearance = NSAppearance(named: model.darkTheme ? .darkAqua : .aqua)
        host.layoutSubtreeIfNeeded()
        guard let bitmap = host.bitmapImageRepForCachingDisplay(in: host.bounds) else {
            fputs("Unable to render preview\n", stderr)
            exit(3)
        }
        host.cacheDisplay(in: host.bounds, to: bitmap)
        guard let png = bitmap.representation(using: .png, properties: [:]) else {
            fputs("Unable to encode preview\n", stderr)
            exit(3)
        }
        do {
            try png.write(to: URL(fileURLWithPath: outputPath))
            print("preview=\(outputPath)")
            exit(0)
        } catch {
            fputs("Unable to write preview: \(error.localizedDescription)\n", stderr)
            exit(4)
        }
    }
    RunLoop.main.run()
} else if CommandLine.arguments.contains("--diagnose") {
    Task { @MainActor in
        let startedAt = Date()
        let model = AppModel()
        model.tick()
        let attributes = try? FileManager.default.attributesOfItem(atPath: model.dbPath)
        let modified = attributes?[.modificationDate] as? Date
        print("HOW2DJ macOS diagnostics")
        print("database=\(model.dbPath)")
        print("database_exists=\(FileManager.default.fileExists(atPath: model.dbPath))")
        print("wal_exists=\(FileManager.default.fileExists(atPath: model.dbPath + "-wal"))")
        print("library_count=\(model.library.count)")
        print("library_bpm_analyzed=\(model.library.filter { $0.bpm > 0 }.count)")
        print("library_files_found=\(model.library.filter { !$0.filePath.isEmpty && FileManager.default.fileExists(atPath: $0.filePath) }.count)")
        let embeddedCovers = model.library.filter { CoverArt.hasEmbeddedCover(path: $0.filePath) }.count
        print("library_covers_embedded=\(embeddedCovers)")
        let formats = Dictionary(grouping: model.library, by: { URL(fileURLWithPath: $0.filePath).pathExtension.lowercased() })
            .mapValues(\.count).sorted { $0.key < $1.key }.map { "\($0.key):\($0.value)" }.joined(separator: ",")
        print("library_formats=\(formats)")
        print("history_transition_count=\(model.transitions.count)")
        print("occurrence_track_count=\(model.occurrencesByTrack.count)")
        print("snapshot_has_data=\(model.snapshot.hasData)")
        print("snapshot_playing=\(model.snapshot.playing)")
        print("snapshot_current=\(model.snapshot.current?.name ?? "none")")
        print("last_error=\(model.lastError)")
        print("state_path=\(model.statePath)")
        print("elapsed_ms=\(Int(Date().timeIntervalSince(startedAt) * 1000))")
        print("database_mtime=\(modified.map { ISO8601DateFormatter().string(from: $0) } ?? "none")")
        exit(model.lastError.isEmpty ? 0 : 2)
    }
    RunLoop.main.run()
} else if CommandLine.arguments.contains("--cloud-probe") {
    Task {
        do {
            let sets = try await CloudClient().listPublicSets(limit: 10)
            print("cloud_public_sets=\(sets.count)")
            print("cloud_public_items=\(sets.reduce(0) { $0 + $1.items.count })")
            print("cloud_public_first_title_nonempty=\(sets.first?.title.isEmpty == false)")
            exit(0)
        } catch {
            fputs("cloud_probe_error=\(error.localizedDescription)\n", stderr)
            exit(5)
        }
    }
    RunLoop.main.run()
} else {
    HOW2DJApp.main()
}
