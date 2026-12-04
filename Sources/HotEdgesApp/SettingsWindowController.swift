import AppKit
import SwiftUI

@MainActor
final class SettingsWindowController: NSObject, NSWindowDelegate {
    private var window: NSWindow?
    private weak var appState: AppState?

    init(appState: AppState) {
        self.appState = appState
        super.init()
    }

    func show() {
        guard let appState else { return }

        if window == nil {
            let rootView = SettingsView().environmentObject(appState)
            let hosting = NSHostingController(rootView: rootView)
            let win = NSWindow(contentViewController: hosting)
            win.title = "HotEdges 설정"
            win.styleMask = [.titled, .closable, .miniaturizable, .resizable]
            win.setContentSize(NSSize(width: 900, height: 670))
            win.minSize = NSSize(width: 840, height: 580)
            win.center()
            win.isReleasedWhenClosed = false
            win.delegate = self
            self.window = win
        }

        NSApp.setActivationPolicy(.regular)
        window?.makeKeyAndOrderFront(nil)
        NSApp.activate(ignoringOtherApps: true)
    }

    func windowWillClose(_ notification: Notification) {
        appState?.showZoneOverlayOnScreen = false
        NSApp.setActivationPolicy(.accessory)
    }
}
