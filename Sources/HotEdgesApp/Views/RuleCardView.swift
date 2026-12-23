import AppKit
import HotEdgesDomain
import SwiftUI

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
            ActionDetailEditorView(action: rule.action) { newAction in
                updateRule { $0.action = newAction }
            }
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
            Toggle("", isOn: ruleBinding(\.isEnabled))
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
            LabeledFormRow("보조 키 조합") {
                HStack(spacing: 6) {
                    ForEach(ModifierSet.allModifiers, id: \.rawValue) { mod in
                        let isOn = rule.modifiers.contains(mod)
                        Button {
                            updateRule { updated in
                                if isOn {
                                    updated.modifiers.remove(mod)
                                } else {
                                    updated.modifiers.insert(mod)
                                }
                            }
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
                            updateRule { $0.modifiers = [] }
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
        LabeledFormRow("동작 유형") {
            Picker("", selection: actionKindBinding) {
                ForEach(ZoneActionKind.allCases) { kind in
                    Label(kind.displayName, systemImage: kind.iconName).tag(kind)
                }
            }
            .labelsHidden()
            .frame(maxWidth: UIConstants.Layout.actionKindPickerMaxWidth, alignment: .leading)
        }
    }

    private var footerRow: some View {
        LabeledFormRow("표시 이름") {
            TextField(
                "선택 사항 (예: 창 왼쪽 정렬)",
                text: Binding(
                    get: { rule.customLabel ?? "" },
                    set: { newValue in
                        updateRule { $0.customLabel = newValue.isEmpty ? nil : newValue }
                    }
                )
            )
            .textFieldStyle(.roundedBorder)
            .font(.caption)
        }
    }

    private func updateRule(_ mutate: (inout ZoneRule) -> Void) {
        var updated = rule
        mutate(&updated)
        appState.upsertRule(updated)
    }

    private func ruleBinding<T>(_ keyPath: WritableKeyPath<ZoneRule, T>) -> Binding<T> {
        Binding(
            get: { rule[keyPath: keyPath] },
            set: { newValue in
                updateRule { $0[keyPath: keyPath] = newValue }
            }
        )
    }

    private var actionKindBinding: Binding<ZoneActionKind> {
        Binding(
            get: { rule.action.kind },
            set: { newKind in
                guard newKind != rule.action.kind else { return }
                let defaultAction = ZoneAction.defaultAction(
                    for: newKind,
                    availableShortcuts: appState.availableShortcuts
                )
                updateRule { $0.action = defaultAction }
            }
        )
    }
}
