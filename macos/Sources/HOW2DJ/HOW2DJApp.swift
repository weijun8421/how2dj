import SwiftUI
import AppKit
import HOW2DJCore

struct HOW2DJApp: App {
    @StateObject private var model = AppModel()

    var body: some Scene {
        WindowGroup("HOW 2 DJ") {
            RootView()
                .environmentObject(model)
        }
        .defaultSize(width: 610, height: 760)
        .commands {
            CommandGroup(replacing: .newItem) {}
            CommandGroup(replacing: .appInfo) {
                Button("HOW 2 DJ") {}
            }
        }
    }
}

struct WindowAccessor: NSViewRepresentable {
    @ObservedObject var model: AppModel

    func makeCoordinator() -> Coordinator { Coordinator() }

    func makeNSView(context: Context) -> NSView {
        let view = NSView(frame: .zero)
        let coordinator = context.coordinator
        coordinator.onFrameChange = { frame in
            Task { @MainActor in
                model.updateWindowFrame(x: Double(frame.origin.x), y: Double(frame.origin.y),
                                        width: Double(frame.width), height: Double(frame.height))
            }
        }
        DispatchQueue.main.async {
            guard let window = view.window else { return }
            coordinator.attach(window: window, model: model)
        }
        return view
    }

    func updateNSView(_ nsView: NSView, context: Context) {
        let topMost = model.topMost
        DispatchQueue.main.async {
            guard let window = nsView.window else { return }
            window.level = topMost ? .floating : .normal
        }
    }

    @MainActor
    final class Coordinator: NSObject, NSWindowDelegate {
        weak var window: NSWindow?
        var onFrameChange: ((NSRect) -> Void)?
        private var restoring = false

        func attach(window: NSWindow, model: AppModel) {
            self.window = window
            window.delegate = self
            window.titleVisibility = .hidden
            window.titlebarAppearsTransparent = true
            window.titlebarSeparatorStyle = .none
            window.isMovableByWindowBackground = true
            window.minSize = NSSize(width: 500, height: 650)
            window.collectionBehavior = [.managed, .fullScreenAuxiliary]
            window.level = model.topMost ? .floating : .normal
            window.backgroundColor = NSColor(AppTheme(dark: model.darkTheme).background)

            let saved = model.savedWindowFrame
            if saved.width >= 500, saved.height >= 650 {
                let frame = NSRect(x: saved.x, y: saved.y, width: saved.width, height: saved.height)
                if NSScreen.screens.contains(where: { $0.visibleFrame.intersects(frame) }) {
                    restoring = true
                    window.setFrame(frame, display: true)
                    restoring = false
                }
            }
        }

        func windowDidResize(_ notification: Notification) {
            guard !restoring, let frame = window?.frame else { return }
            onFrameChange?(frame)
        }

        func windowDidMove(_ notification: Notification) {
            guard !restoring, let frame = window?.frame else { return }
            onFrameChange?(frame)
        }
    }
}
