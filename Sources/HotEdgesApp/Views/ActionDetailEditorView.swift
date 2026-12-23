import AppKit
import HotEdgesDomain
import SwiftUI

struct ActionDetailEditorView: View {
    @EnvironmentObject private var appState: AppState
    let action: ZoneAction
    let onUpdate: (ZoneAction) -> Void
    private let filePicker: FilePicking

    init(
        action: ZoneAction,
        filePicker: FilePicking = MacFilePicker(),
        onUpdate: @escaping (ZoneAction) -> Void
    ) {
        self.action = action
        self.filePicker = filePicker
        self.onUpdate = onUpdate
    }

    var body: some View {
        switch action {
        case .system(let selected):
            LabeledFormRow("시스템 동작") {
                Picker("", selection: actionBinding(current: selected) { .system($0) }) {
                    ForEach(SystemAction.allCases) { item in
                        Label(item.displayName, systemImage: item.iconName).tag(item)
                    }
                }
                .labelsHidden()
                .frame(maxWidth: UIConstants.Layout.systemActionPickerMaxWidth, alignment: .leading)
            }

        case .keyShortcut(let shortcut):
            VStack(alignment: .leading, spacing: 6) {
                LabeledFormRow("전송 단축키") {
                    KeyRecorderButton(shortcut: actionBinding(current: shortcut) { .keyShortcut($0) })
                }
                if !appState.isAccessibilityTrusted {
                    Label("단축키 전송은 '손쉬운 사용' 권한이 필요합니다.", systemImage: "hand.raised.fill")
                        .font(.caption)
                        .foregroundStyle(.orange)
                }
            }

        case .shellScript(let script, let runInBackground):
            VStack(alignment: .leading, spacing: 8) {
                ScriptEditorField(
                    label: "zsh 스크립트",
                    text: actionBinding(current: script) { .shellScript(script: $0, runInBackground: runInBackground) }
                )

                HStack(spacing: 8) {
                    Spacer().frame(width: UIConstants.Layout.formLabelWidth)
                    Toggle(
                        "백그라운드 실행 (종료 대기 안 함)",
                        isOn: actionBinding(current: runInBackground) { .shellScript(script: script, runInBackground: $0) }
                    )
                    .font(.caption)
                }
            }

        case .openApp(let path, let name):
            LabeledFormRow("대상 앱") {
                if !path.isEmpty {
                    let icon = NSWorkspace.shared.icon(forFile: path)
                    Image(nsImage: icon)
                        .resizable()
                        .frame(width: UIConstants.Layout.appIconSize, height: UIConstants.Layout.appIconSize)
                }

                Text(name.isEmpty ? (path.isEmpty ? "선택된 앱 없음" : path) : name)
                    .font(.system(size: 12.5))
                    .foregroundStyle(path.isEmpty ? .secondary : .primary)
                    .lineLimit(1)

                Spacer()

                Button("앱 선택...") {
                    if let selected = filePicker.chooseApplication() {
                        onUpdate(.openApp(path: selected.path, name: selected.name))
                    }
                }
                .controlSize(.small)
            }

        case .appleShortcut(let name, let input):
            VStack(alignment: .leading, spacing: 8) {
                LabeledFormRow("단축어 이름") {
                    TextField(
                        "단축어 이름 입력",
                        text: actionBinding(current: name) { .appleShortcut(name: $0, input: input) }
                    )
                    .textFieldStyle(.roundedBorder)

                    if !appState.availableShortcuts.isEmpty {
                        Menu("목록에서 선택") {
                            ForEach(appState.availableShortcuts, id: \.self) { item in
                                Button(item) {
                                    onUpdate(.appleShortcut(name: item, input: input))
                                }
                            }
                        }
                        .fixedSize()
                    }

                    Button {
                        Task { await appState.reloadShortcutsList() }
                    } label: {
                        Image(systemName: "arrow.clockwise")
                    }
                    .buttonStyle(.borderless)
                    .help("단축어 목록 새로고침")
                }

                LabeledFormRow("입력 텍스트") {
                    TextField(
                        "선택 사항 (비워도 됨)",
                        text: actionBinding(current: input) { .appleShortcut(name: name, input: $0) }
                    )
                    .textFieldStyle(.roundedBorder)
                }
            }

        case .appleScript(let script):
            ScriptEditorField(
                label: "AppleScript",
                text: actionBinding(current: script) { .appleScript(script: $0) }
            )

        case .openURL(let urlString):
            LabeledFormRow("URL / 경로") {
                TextField(
                    "https://... 또는 /Users/... 경로",
                    text: actionBinding(current: urlString) { .openURL(urlString: $0) }
                )
                .textFieldStyle(.roundedBorder)

                Button("파일/폴더...") {
                    if let path = filePicker.chooseFileOrFolder() {
                        onUpdate(.openURL(urlString: path))
                    }
                }
                .controlSize(.small)
            }
        }
    }

    private func actionBinding<Value>(
        current: Value,
        transform: @escaping (Value) -> ZoneAction
    ) -> Binding<Value> {
        Binding(
            get: { current },
            set: { onUpdate(transform($0)) }
        )
    }
}
