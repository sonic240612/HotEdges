import Foundation

public enum ZoneActionKind: String, CaseIterable, Identifiable, Sendable {
    case system
    case keyShortcut
    case shellScript
    case openApp
    case appleShortcut
    case appleScript
    case openURL

    public var id: String { rawValue }

    public var displayName: String {
        switch self {
        case .system: return "macOS 기본 동작"
        case .keyShortcut: return "단축키 실행"
        case .shellScript: return "쉘 스크립트 / 명령어"
        case .openApp: return "앱 실행"
        case .appleShortcut: return "Apple 단축어 (Shortcuts)"
        case .appleScript: return "AppleScript"
        case .openURL: return "URL / 파일 / 폴더 열기"
        }
    }

    public var iconName: String {
        switch self {
        case .system: return "macwindow"
        case .keyShortcut: return "keyboard"
        case .shellScript: return "terminal"
        case .openApp: return "app.badge"
        case .appleShortcut: return "square.2.layers.3d"
        case .appleScript: return "applescript"
        case .openURL: return "link"
        }
    }
}

public enum ZoneAction: Codable, Hashable, Sendable {
    case system(SystemAction)
    case keyShortcut(KeyShortcut)
    case shellScript(script: String, runInBackground: Bool)
    case openApp(path: String, name: String)
    case appleShortcut(name: String, input: String)
    case appleScript(script: String)
    case openURL(urlString: String)

    public var kind: ZoneActionKind {
        switch self {
        case .system: return .system
        case .keyShortcut: return .keyShortcut
        case .shellScript: return .shellScript
        case .openApp: return .openApp
        case .appleShortcut: return .appleShortcut
        case .appleScript: return .appleScript
        case .openURL: return .openURL
        }
    }

    public var summary: String {
        switch self {
        case .system(let action):
            return action.displayName
        case .keyShortcut(let shortcut):
            return "단축키: \(shortcut.displayString)"
        case .shellScript(let script, _):
            let firstLine = script.firstLineSummary
            return firstLine.isEmpty ? "쉘 스크립트 (비어 있음)" : "쉘: \(firstLine)"
        case .openApp(_, let name):
            return name.isEmpty ? "앱 선택 안 됨" : "앱 열기: \(name)"
        case .appleShortcut(let name, _):
            return name.isEmpty ? "단축어 이름 없음" : "단축어: \(name)"
        case .appleScript(let script):
            let firstLine = script.firstLineSummary
            return firstLine.isEmpty ? "AppleScript (비어 있음)" : "AppleScript: \(firstLine)"
        case .openURL(let urlString):
            return urlString.isEmpty ? "URL/경로 없음" : "열기: \(urlString)"
        }
    }

    public var iconName: String {
        switch self {
        case .system(let action): return action.iconName
        default: return kind.iconName
        }
    }

    public static func defaultAction(for kind: ZoneActionKind, availableShortcuts: [String] = []) -> ZoneAction {
        switch kind {
        case .system:
            return .system(.missionControl)
        case .keyShortcut:
            return .keyShortcut(
                KeyShortcut(
                    keyCode: AppDefaults.defaultShortcutKeyCode,
                    modifiers: AppDefaults.defaultShortcutModifiers,
                    keyDisplay: AppDefaults.defaultShortcutKeyDisplay
                )
            )
        case .shellScript:
            return .shellScript(script: AppDefaults.defaultShellScript, runInBackground: true)
        case .openApp:
            return .openApp(path: AppDefaults.defaultAppPath, name: AppDefaults.defaultAppName)
        case .appleShortcut:
            return .appleShortcut(name: availableShortcuts.first ?? "", input: "")
        case .appleScript:
            return .appleScript(script: AppDefaults.defaultAppleScript)
        case .openURL:
            return .openURL(urlString: AppDefaults.defaultURLTemplate)
        }
    }
}
