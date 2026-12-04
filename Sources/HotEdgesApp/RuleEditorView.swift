import AppKit
import HotEdgesCore
import SwiftUI
import UniformTypeIdentifiers

struct RuleCardView: View {
    @EnvironmentObject private var appState: AppState
    let rule: ZoneRule
    let hasDuplicateModifiers: Bool

    var body: some View {
        VStack(alignment: .leading, spacing: 12) {
            headerRow
            Divider()
            modifierRow
            actionKindRow
            actionDetailEditor
            footerRow
        }
        .padding(14)
        .background(
            RoundedRectangle(cornerRadius: 12, style: .continuous)
                .fill(Color(nsColor: .controlBackgroundColor))
        )
        .overlay(
            RoundedRectangle(cornerRadius: 12, style: .continuous)
                .strokeBorder(
                    rule.isEnabled ? Color.secondary.opacity(0.22) : Color.secondary.opacity(0.12),
                    lineWidth: 1
                )
        )
        .opacity(rule.isEnabled ? 1.0 : 0.72)
    }

    private var headerRow: some View {
        HStack(spacing: 10) {
            Toggle("", isOn: binding(\.isEnabled))
                .toggleStyle(.switch)
                .labelsHidden()
                .controlSize(.small)

            Image(systemName: rule.action.iconName)
                .foregroundStyle(Color.accentColor)

            Text(rule.displayLabel)
                .font(.system(size: 13.5, weight: .semibold))
                .lineLimit(1)

            Spacer()

            Button {
                appState.testRule(rule)
            } label: {
                Label("테스트", systemImage: "play.fill")
                    .font(.system(size: 11.5, weight: .medium))
            }
            .buttonStyle(.bordered)
            .controlSize(.small)

            Button(role: .destructive) {
                appState.deleteRule(id: rule.id)
            } label: {
                Image(systemName: "trash")
                    .font(.system(size: 12))
            }
            .buttonStyle(.borderless)
            .help("규칙 삭제")
        }
    }

    private var modifierRow: some View {
        VStack(alignment: .leading, spacing: 6) {
            HStack(spacing: 8) {
                Text("보조 키 조합")
                    .font(.caption)
                    .foregroundStyle(.secondary)
                    .frame(width: 78, alignment: .leading)

                HStack(spacing: 6) {
                    ForEach(ModifierSet.allModifiers, id: \.rawValue) { mod in
                        let isOn = rule.modifiers.contains(mod)
                        Button {
                            var updated = rule
                            if isOn {
                                updated.modifiers.remove(mod)
                            } else {
                                updated.modifiers.insert(mod)
                            }
                            appState.upsertRule(updated)
                        } label: {
                            Text(mod.shortLabel)
                                .font(.system(size: 11.5, weight: isOn ? .semibold : .regular))
                                .padding(.horizontal, 8)
                                .padding(.vertical, 4)
                                .background(
                                    RoundedRectangle(cornerRadius: 6, style: .continuous)
                                        .fill(isOn ? Color.accentColor : Color.secondary.opacity(0.12))
                                )
                                .foregroundStyle(isOn ? Color.white : Color.primary)
                        }
                        .buttonStyle(.plain)
                    }

                    if !rule.modifiers.isEmpty {
                        Button("초기화") {
                            var updated = rule
                            updated.modifiers = []
                            appState.upsertRule(updated)
                        }
                        .font(.caption)
                        .buttonStyle(.link)
                    }
                }
            }

            if hasDuplicateModifiers {
                Label("같은 영역에 동일한 키 조합 규칙이 이미 활성화되어 있습니다. 위쪽 규칙만 실행됩니다.", systemImage: "exclamationmark.triangle.fill")
                    .font(.caption)
                    .foregroundStyle(.orange)
            }
        }
    }

    private var actionKindRow: some View {
        HStack(spacing: 8) {
            Text("동작 유형")
                .font(.caption)
                .foregroundStyle(.secondary)
                .frame(width: 78, alignment: .leading)

            Picker("", selection: actionKindBinding) {
                ForEach(ZoneActionKind.allCases) { kind in
                    Label(kind.displayName, systemImage: kind.iconName).tag(kind)
                }
            }
            .labelsHidden()
            .frame(maxWidth: 260, alignment: .leading)
        }
    }

    @ViewBuilder
    private var actionDetailEditor: some View {
        switch rule.action {
        case .system(let selected):
            HStack(spacing: 8) {
                Text("시스템 동작")
                    .font(.caption)
                    .foregroundStyle(.secondary)
                    .frame(width: 78, alignment: .leading)

                Picker("", selection: systemActionBinding(current: selected)) {
                    ForEach(SystemAction.allCases) { item in
                        Label(item.displayName, systemImage: item.iconName).tag(item)
                    }
                }
                .labelsHidden()
                .frame(maxWidth: 300, alignment: .leading)
            }

        case .keyShortcut(let shortcut):
            VStack(alignment: .leading, spacing: 6) {
                HStack(spacing: 8) {
                    Text("전송 단축키")
                        .font(.caption)
                        .foregroundStyle(.secondary)
                        .frame(width: 78, alignment: .leading)

                    KeyRecorderButton(shortcut: keyShortcutBinding(current: shortcut))
                }
                if !appState.isAccessibilityTrusted {
                    Label("단축키 전송은 '손쉬운 사용' 권한이 필요합니다.", systemImage: "hand.raised.fill")
                        .font(.caption)
                        .foregroundStyle(.orange)
                }
            }

        case .shellScript(let script, let runInBackground):
            VStack(alignment: .leading, spacing: 8) {
                HStack(alignment: .top, spacing: 8) {
                    Text("zsh 스크립트")
                        .font(.caption)
                        .foregroundStyle(.secondary)
                        .frame(width: 78, alignment: .leading)
                        .padding(.top, 4)

                    TextEditor(text: shellScriptBinding(script: script, bg: runInBackground))
                        .font(.system(size: 12, design: .monospaced))
                        .frame(height: 68)
                        .padding(4)
                        .background(
                            RoundedRectangle(cornerRadius: 6, style: .continuous)
                                .fill(Color(nsColor: .textBackgroundColor))
                        )
                        .overlay(
                            RoundedRectangle(cornerRadius: 6, style: .continuous)
                                .strokeBorder(Color.secondary.opacity(0.25), lineWidth: 1)
                        )
                }

                HStack(spacing: 8) {
                    Spacer().frame(width: 78)
                    Toggle("백그라운드 실행 (종료 대기 안 함)", isOn: shellBgBinding(script: script, bg: runInBackground))
                        .font(.caption)
                }
            }

        case .openApp(let path, let name):
            HStack(spacing: 8) {
                Text("대상 앱")
                    .font(.caption)
                    .foregroundStyle(.secondary)
                    .frame(width: 78, alignment: .leading)

                if !path.isEmpty {
                    let icon = NSWorkspace.shared.icon(forFile: path)
                    Image(nsImage: icon)
                        .resizable()
                        .frame(width: 20, height: 20)
                }

                Text(name.isEmpty ? (path.isEmpty ? "선택된 앱 없음" : path) : name)
                    .font(.system(size: 12.5))
                    .foregroundStyle(path.isEmpty ? .secondary : .primary)
                    .lineLimit(1)

                Spacer()

                Button("앱 선택...") {
                    chooseApplication()
                }
                .controlSize(.small)
            }

        case .appleShortcut(let name, let input):
            VStack(alignment: .leading, spacing: 8) {
                HStack(spacing: 8) {
                    Text("단축어 이름")
                        .font(.caption)
                        .foregroundStyle(.secondary)
                        .frame(width: 78, alignment: .leading)

                    TextField("단축어 이름 입력", text: shortcutNameBinding(name: name, input: input))
                        .textFieldStyle(.roundedBorder)

                    if !appState.availableShortcuts.isEmpty {
                        Menu("목록에서 선택") {
                            ForEach(appState.availableShortcuts, id: \.self) { item in
                                Button(item) {
                                    var updated = rule
                                    updated.action = .appleShortcut(name: item, input: input)
                                    appState.upsertRule(updated)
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

                HStack(spacing: 8) {
                    Text("입력 텍스트")
                        .font(.caption)
                        .foregroundStyle(.secondary)
                        .frame(width: 78, alignment: .leading)

                    TextField("선택 사항 (비워도 됨)", text: shortcutInputBinding(name: name, input: input))
                        .textFieldStyle(.roundedBorder)
                }
            }

        case .appleScript(let script):
            HStack(alignment: .top, spacing: 8) {
                Text("AppleScript")
                    .font(.caption)
                    .foregroundStyle(.secondary)
                    .frame(width: 78, alignment: .leading)
                    .padding(.top, 4)

                TextEditor(text: appleScriptBinding(script: script))
                    .font(.system(size: 12, design: .monospaced))
                    .frame(height: 68)
                    .padding(4)
                    .background(
                        RoundedRectangle(cornerRadius: 6, style: .continuous)
                            .fill(Color(nsColor: .textBackgroundColor))
                    )
                    .overlay(
                        RoundedRectangle(cornerRadius: 6, style: .continuous)
                            .strokeBorder(Color.secondary.opacity(0.25), lineWidth: 1)
                    )
            }

        case .openURL(let urlString):
            HStack(spacing: 8) {
                Text("URL / 경로")
                    .font(.caption)
                    .foregroundStyle(.secondary)
                    .frame(width: 78, alignment: .leading)

                TextField("https://... 또는 /Users/... 경로", text: openURLBinding(urlString: urlString))
                    .textFieldStyle(.roundedBorder)

                Button("파일/폴더...") {
                    chooseFileOrFolder()
                }
                .controlSize(.small)
            }
        }
    }

    private var footerRow: some View {
        HStack(spacing: 8) {
            Text("표시 이름")
                .font(.caption)
                .foregroundStyle(.secondary)
                .frame(width: 78, alignment: .leading)

            TextField(
                "선택 사항 (예: 창 왼쪽 정렬)",
                text: Binding(
                    get: { rule.customLabel ?? "" },
                    set: { newValue in
                        var updated = rule
                        updated.customLabel = newValue.isEmpty ? nil : newValue
                        appState.upsertRule(updated)
                    }
                )
            )
            .textFieldStyle(.roundedBorder)
            .font(.caption)
        }
    }

    // MARK: - Bindings & Pickers

    private func binding<T>(_ keyPath: WritableKeyPath<ZoneRule, T>) -> Binding<T> {
        Binding(
            get: { rule[keyPath: keyPath] },
            set: { newValue in
                var updated = rule
                updated[keyPath: keyPath] = newValue
                appState.upsertRule(updated)
            }
        )
    }

    private var actionKindBinding: Binding<ZoneActionKind> {
        Binding(
            get: { rule.action.kind },
            set: { newKind in
                guard newKind != rule.action.kind else { return }
                var updated = rule
                switch newKind {
                case .system:
                    updated.action = .system(.missionControl)
                case .keyShortcut:
                    updated.action = .keyShortcut(KeyShortcut(keyCode: 49, modifiers: [.command], keyDisplay: "Space"))
                case .shellScript:
                    updated.action = .shellScript(script: "open -a Terminal", runInBackground: true)
                case .openApp:
                    updated.action = .openApp(path: "/System/Applications/Utilities/Terminal.app", name: "Terminal")
                case .appleShortcut:
                    let first = appState.availableShortcuts.first ?? ""
                    updated.action = .appleShortcut(name: first, input: "")
                case .appleScript:
                    updated.action = .appleScript(script: "display notification \"HotEdges 실행됨\" with title \"HotEdges\"")
                case .openURL:
                    updated.action = .openURL(urlString: "https://")
                }
                appState.upsertRule(updated)
            }
        )
    }

    private func systemActionBinding(current: SystemAction) -> Binding<SystemAction> {
        Binding(
            get: { current },
            set: { newVal in
                var updated = rule
                updated.action = .system(newVal)
                appState.upsertRule(updated)
            }
        )
    }

    private func keyShortcutBinding(current: KeyShortcut) -> Binding<KeyShortcut> {
        Binding(
            get: { current },
            set: { newVal in
                var updated = rule
                updated.action = .keyShortcut(newVal)
                appState.upsertRule(updated)
            }
        )
    }

    private func shellScriptBinding(script: String, bg: Bool) -> Binding<String> {
        Binding(
            get: { script },
            set: { newVal in
                var updated = rule
                updated.action = .shellScript(script: newVal, runInBackground: bg)
                appState.upsertRule(updated)
            }
        )
    }

    private func shellBgBinding(script: String, bg: Bool) -> Binding<Bool> {
        Binding(
            get: { bg },
            set: { newVal in
                var updated = rule
                updated.action = .shellScript(script: script, runInBackground: newVal)
                appState.upsertRule(updated)
            }
        )
    }

    private func shortcutNameBinding(name: String, input: String) -> Binding<String> {
        Binding(
            get: { name },
            set: { newVal in
                var updated = rule
                updated.action = .appleShortcut(name: newVal, input: input)
                appState.upsertRule(updated)
            }
        )
    }

    private func shortcutInputBinding(name: String, input: String) -> Binding<String> {
        Binding(
            get: { input },
            set: { newVal in
                var updated = rule
                updated.action = .appleShortcut(name: name, input: newVal)
                appState.upsertRule(updated)
            }
        )
    }

    private func appleScriptBinding(script: String) -> Binding<String> {
        Binding(
            get: { script },
            set: { newVal in
                var updated = rule
                updated.action = .appleScript(script: newVal)
                appState.upsertRule(updated)
            }
        )
    }

    private func openURLBinding(urlString: String) -> Binding<String> {
        Binding(
            get: { urlString },
            set: { newVal in
                var updated = rule
                updated.action = .openURL(urlString: newVal)
                appState.upsertRule(updated)
            }
        )
    }

    private func chooseApplication() {
        let panel = NSOpenPanel()
        panel.allowedContentTypes = [.application]
        panel.allowsMultipleSelection = false
        panel.canChooseDirectories = false
        panel.directoryURL = URL(fileURLWithPath: "/Applications")
        if panel.runModal() == .OK, let url = panel.url {
            let appName = url.deletingPathExtension().lastPathComponent
            var updated = rule
            updated.action = .openApp(path: url.path, name: appName)
            appState.upsertRule(updated)
        }
    }

    private func chooseFileOrFolder() {
        let panel = NSOpenPanel()
        panel.allowsMultipleSelection = false
        panel.canChooseDirectories = true
        panel.canChooseFiles = true
        if panel.runModal() == .OK, let url = panel.url {
            var updated = rule
            updated.action = .openURL(urlString: url.path)
            appState.upsertRule(updated)
        }
    }
}
