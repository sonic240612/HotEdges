import AppKit
import SwiftUI

private struct ToastView: View {
    let title: String
    let subtitle: String
    let iconName: String
    let isError: Bool

    var body: some View {
        HStack(spacing: 10) {
            Image(systemName: iconName)
                .font(.system(size: 16, weight: .semibold))
                .foregroundStyle(isError ? Color.red : Color.accentColor)
                .frame(width: 24, height: 24)

            VStack(alignment: .leading, spacing: 1) {
                Text(title)
                    .font(.system(size: 13, weight: .semibold))
                    .foregroundStyle(.primary)
                Text(subtitle)
                    .font(.system(size: 11))
                    .foregroundStyle(.secondary)
                    .lineLimit(1)
            }
        }
        .padding(.horizontal, 14)
        .padding(.vertical, 10)
        .background(.ultraThickMaterial, in: RoundedRectangle(cornerRadius: 12, style: .continuous))
        .overlay(
            RoundedRectangle(cornerRadius: 12, style: .continuous)
                .strokeBorder(Color.white.opacity(0.18), lineWidth: 1)
        )
        .shadow(color: .black.opacity(0.22), radius: 12, y: 4)
        .padding(8)
    }
}

@MainActor
final class ToastPanelController {
    private var panel: NSPanel?
    private var dismissTask: Task<Void, Never>?

    func show(title: String, subtitle: String, iconName: String, isError: Bool = false) {
        dismissTask?.cancel()

        let hosting = NSHostingView(
            rootView: ToastView(title: title, subtitle: subtitle, iconName: iconName, isError: isError)
        )
        let fittingSize = hosting.fittingSize

        let panel = ensurePanel(size: fittingSize)
        panel.contentView = hosting

        if let screen = activeScreenForToast() {
            let frame = screen.visibleFrame
            let x = frame.midX - fittingSize.width / 2
            let y = frame.maxY - fittingSize.height - 18
            panel.setFrame(NSRect(x: x, y: y, width: fittingSize.width, height: fittingSize.height), display: true)
        }

        NSAnimationContext.runAnimationGroup { context in
            context.duration = 0
            panel.animator().alphaValue = 1.0
        }
        panel.alphaValue = 1.0
        panel.orderFrontRegardless()

        dismissTask = Task { [weak self] in
            do {
                try await Task.sleep(for: .milliseconds(1200))
            } catch {
                return
            }
            guard let self, !Task.isCancelled else { return }
            NSAnimationContext.runAnimationGroup { context in
                context.duration = 0.25
                self.panel?.animator().alphaValue = 0.0
            } completionHandler: { [weak self] in
                Task { @MainActor [weak self] in
                    if self?.panel?.alphaValue == 0.0 {
                        self?.panel?.orderOut(nil)
                    }
                }
            }
        }
    }

    private func ensurePanel(size: NSSize) -> NSPanel {
        if let panel {
            return panel
        }
        let newPanel = NSPanel(
            contentRect: NSRect(origin: .zero, size: size),
            styleMask: [.borderless, .nonactivatingPanel],
            backing: .buffered,
            defer: false
        )
        newPanel.isOpaque = false
        newPanel.backgroundColor = .clear
        newPanel.hasShadow = false
        newPanel.ignoresMouseEvents = true
        newPanel.level = .statusBar
        newPanel.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .transient]
        self.panel = newPanel
        return newPanel
    }

    private func activeScreenForToast() -> NSScreen? {
        let mouse = NSEvent.mouseLocation
        return NSScreen.screens.first(where: { $0.frame.contains(mouse) }) ?? NSScreen.main ?? NSScreen.screens.first
    }
}
