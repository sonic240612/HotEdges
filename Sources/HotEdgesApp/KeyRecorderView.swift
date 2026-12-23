import AppKit
import Combine
import HotEdgesDomain
import SwiftUI

@MainActor
private final class KeyRecorderController: ObservableObject {
    @Published var isRecording = false
    private var monitor: Any?

    func toggle(onCaptured: @escaping (KeyShortcut) -> Void) {
        if isRecording {
            stop()
        } else {
            start(onCaptured: onCaptured)
        }
    }

    func start(onCaptured: @escaping (KeyShortcut) -> Void) {
        stop()
        isRecording = true
        monitor = NSEvent.addLocalMonitorForEvents(matching: .keyDown) { [weak self] event in
            let mods = ModifierSet(nsFlags: event.modifierFlags)
            if event.keyCode == KeyCodeTable.escape && mods.isEmpty {
                self?.stop()
                return nil
            }

            let keyName = KeyCodeMapper.displayName(
                for: event.keyCode,
                charactersIgnoringModifiers: event.charactersIgnoringModifiers
            )
            onCaptured(KeyShortcut(keyCode: event.keyCode, modifiers: mods, keyDisplay: keyName))
            self?.stop()
            return nil
        }
    }

    func stop() {
        if let monitor {
            NSEvent.removeMonitor(monitor)
            self.monitor = nil
        }
        isRecording = false
    }
}

struct KeyRecorderButton: View {
    @Binding var shortcut: KeyShortcut
    @StateObject private var recorder = KeyRecorderController()

    var body: some View {
        Button {
            recorder.toggle { captured in
                shortcut = captured
            }
        } label: {
            HStack(spacing: 6) {
                Image(systemName: recorder.isRecording ? "record.circle.fill" : "keyboard")
                    .foregroundStyle(recorder.isRecording ? .red : .secondary)
                if recorder.isRecording {
                    Text("원하는 단축키를 누르세요 (ESC 취소)")
                        .foregroundStyle(.primary)
                } else {
                    Text(shortcut.displayString)
                        .fontWeight(.medium)
                }
            }
            .padding(.horizontal, 10)
            .padding(.vertical, 6)
            .frame(minWidth: UIConstants.Layout.keyRecorderMinWidth)
            .background(
                RoundedRectangle(cornerRadius: 7, style: .continuous)
                    .fill(recorder.isRecording ? Color.red.opacity(0.12) : Color(nsColor: .controlBackgroundColor))
            )
            .overlay(
                RoundedRectangle(cornerRadius: 7, style: .continuous)
                    .strokeBorder(recorder.isRecording ? Color.red : Color.secondary.opacity(0.3), lineWidth: 1)
            )
        }
        .buttonStyle(.plain)
        .onDisappear {
            recorder.stop()
        }
    }
}
