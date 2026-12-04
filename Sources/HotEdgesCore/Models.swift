import Foundation

public enum ScreenZone: String, CaseIterable, Codable, Sendable, Identifiable {
    case topLeft
    case topEdge
    case topRight
    case leftEdge
    case rightEdge
    case bottomLeft
    case bottomEdge
    case bottomRight

    public var id: String { rawValue }

    public var isCorner: Bool {
        switch self {
        case .topLeft, .topRight, .bottomLeft, .bottomRight:
            return true
        case .topEdge, .bottomEdge, .leftEdge, .rightEdge:
            return false
        }
    }

    public var isEdge: Bool { !isCorner }

    public var displayName: String {
        switch self {
        case .topLeft: return "왼쪽 상단 꼭짓점"
        case .topEdge: return "상단 모서리"
        case .topRight: return "오른쪽 상단 꼭짓점"
        case .leftEdge: return "왼쪽 모서리"
        case .rightEdge: return "오른쪽 모서리"
        case .bottomLeft: return "왼쪽 하단 꼭짓점"
        case .bottomEdge: return "하단 모서리"
        case .bottomRight: return "오른쪽 하단 꼭짓점"
        }
    }

    public var shortTitle: String {
        switch self {
        case .topLeft: return "좌상단"
        case .topEdge: return "상단"
        case .topRight: return "우상단"
        case .leftEdge: return "좌측"
        case .rightEdge: return "우측"
        case .bottomLeft: return "좌하단"
        case .bottomEdge: return "하단"
        case .bottomRight: return "우하단"
        }
    }

    public var symbolName: String {
        switch self {
        case .topLeft: return "arrow.up.left"
        case .topEdge: return "arrow.up.to.line"
        case .topRight: return "arrow.up.right"
        case .leftEdge: return "arrow.left.to.line"
        case .rightEdge: return "arrow.right.to.line"
        case .bottomLeft: return "arrow.down.left"
        case .bottomEdge: return "arrow.down.to.line"
        case .bottomRight: return "arrow.down.right"
        }
    }
}

public struct ModifierSet: OptionSet, Codable, Hashable, Sendable {
    public let rawValue: Int

    public init(rawValue: Int) {
        self.rawValue = rawValue
    }

    public static let command = ModifierSet(rawValue: 1 << 0)
    public static let control = ModifierSet(rawValue: 1 << 1)
    public static let option  = ModifierSet(rawValue: 1 << 2)
    public static let shift   = ModifierSet(rawValue: 1 << 3)

    public static let allModifiers: [ModifierSet] = [.control, .option, .shift, .command]

    public var symbols: String {
        var result = ""
        if contains(.control) { result += "⌃" }
        if contains(.option) { result += "⌥" }
        if contains(.shift) { result += "⇧" }
        if contains(.command) { result += "⌘" }
        return result
    }

    public var displayString: String {
        isEmpty ? "키 조합 없음" : symbols
    }

    public var shortLabel: String {
        switch self {
        case .control: return "⌃ Control"
        case .option: return "⌥ Option"
        case .shift: return "⇧ Shift"
        case .command: return "⌘ Command"
        default: return displayString
        }
    }
}

public enum SystemAction: String, CaseIterable, Codable, Sendable, Identifiable {
    case missionControl
    case applicationWindows
    case showDesktop
    case moveLeftSpace
    case moveRightSpace
    case launchpad
    case notificationCenter
    case lockScreen
    case displaySleep
    case screenSaver
    case quickNote
    case toggleDarkMode
    case screenshotInteractive
    case screenshotApp
    case mediaPlayPause
    case mediaNext
    case mediaPrevious
    case volumeMute
    case volumeUp
    case volumeDown

    public var id: String { rawValue }

    public var displayName: String {
        switch self {
        case .missionControl: return "Mission Control"
        case .applicationWindows: return "응용 프로그램 윈도우"
        case .showDesktop: return "데스크톱 보기"
        case .moveLeftSpace: return "왼쪽 데스크탑으로 이동"
        case .moveRightSpace: return "오른쪽 데스크탑으로 이동"
        case .launchpad: return "Apps / Launchpad"
        case .notificationCenter: return "알림 센터"
        case .lockScreen: return "화면 잠금"
        case .displaySleep: return "디스플레이 끄기"
        case .screenSaver: return "화면 보호기 시작"
        case .quickNote: return "빠른 메모"
        case .toggleDarkMode: return "다크 모드 전환"
        case .screenshotInteractive: return "스크린샷 (영역 캡처)"
        case .screenshotApp: return "스크린샷 도구 열기"
        case .mediaPlayPause: return "미디어 재생 / 일시정지"
        case .mediaNext: return "다음 트랙"
        case .mediaPrevious: return "이전 트랙"
        case .volumeMute: return "음소거 전환"
        case .volumeUp: return "음량 높이기"
        case .volumeDown: return "음량 낮추기"
        }
    }

    public var iconName: String {
        switch self {
        case .missionControl: return "macwindow.on.rectangle"
        case .applicationWindows: return "rectangle.stack"
        case .showDesktop: return "menubar.dock.rectangle"
        case .moveLeftSpace: return "arrow.left.square"
        case .moveRightSpace: return "arrow.right.square"
        case .launchpad: return "square.grid.3x3"
        case .notificationCenter: return "bell.badge"
        case .lockScreen: return "lock.fill"
        case .displaySleep: return "moon.zzz.fill"
        case .screenSaver: return "sparkles.tv"
        case .quickNote: return "note.text"
        case .toggleDarkMode: return "circle.lefthalf.filled"
        case .screenshotInteractive: return "camera.viewfinder"
        case .screenshotApp: return "camera"
        case .mediaPlayPause: return "playpause.fill"
        case .mediaNext: return "forward.fill"
        case .mediaPrevious: return "backward.fill"
        case .volumeMute: return "speaker.slash.fill"
        case .volumeUp: return "speaker.wave.3.fill"
        case .volumeDown: return "speaker.wave.1.fill"
        }
    }
}

public struct KeyShortcut: Codable, Hashable, Sendable {
    public var keyCode: UInt16
    public var modifiers: ModifierSet
    public var keyDisplay: String

    public init(keyCode: UInt16, modifiers: ModifierSet, keyDisplay: String) {
        self.keyCode = keyCode
        self.modifiers = modifiers
        self.keyDisplay = keyDisplay
    }

    public var displayString: String {
        "\(modifiers.symbols)\(keyDisplay)"
    }
}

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
            let firstLine = script.split(separator: "\n", maxSplits: 1).first.map(String.init) ?? ""
            return firstLine.isEmpty ? "쉘 스크립트 (비어 있음)" : "쉘: \(firstLine)"
        case .openApp(_, let name):
            return name.isEmpty ? "앱 선택 안 됨" : "앱 열기: \(name)"
        case .appleShortcut(let name, _):
            return name.isEmpty ? "단축어 이름 없음" : "단축어: \(name)"
        case .appleScript(let script):
            let firstLine = script.split(separator: "\n", maxSplits: 1).first.map(String.init) ?? ""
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
}

public struct ZoneRule: Identifiable, Codable, Hashable, Sendable {
    public var id: UUID
    public var zone: ScreenZone
    public var modifiers: ModifierSet
    public var action: ZoneAction
    public var isEnabled: Bool
    public var customLabel: String?

    public init(
        id: UUID = UUID(),
        zone: ScreenZone,
        modifiers: ModifierSet = [],
        action: ZoneAction,
        isEnabled: Bool = true,
        customLabel: String? = nil
    ) {
        self.id = id
        self.zone = zone
        self.modifiers = modifiers
        self.action = action
        self.isEnabled = isEnabled
        self.customLabel = customLabel
    }

    public var displayLabel: String {
        if let customLabel, !customLabel.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty {
            return customLabel
        }
        return action.summary
    }
}

public struct AppSettings: Codable, Equatable, Sendable {
    public var isEnabled: Bool
    public var cornerSize: Double
    public var edgeThickness: Double
    public var edgeLengthRatio: Double
    public var dwellTimeMs: Int
    public var requireEntryWithModifiers: Bool
    public var ignoreSharedMonitorEdges: Bool
    public var showToastFeedback: Bool
    public var launchAtLogin: Bool
    public var rules: [ZoneRule]

    public init(
        isEnabled: Bool = true,
        cornerSize: Double = 60,
        edgeThickness: Double = 3,
        edgeLengthRatio: Double = 0.45,
        dwellTimeMs: Int = 0,
        requireEntryWithModifiers: Bool = true,
        ignoreSharedMonitorEdges: Bool = true,
        showToastFeedback: Bool = false,
        launchAtLogin: Bool = false,
        rules: [ZoneRule] = []
    ) {
        self.isEnabled = isEnabled
        self.cornerSize = cornerSize
        self.edgeThickness = edgeThickness
        self.edgeLengthRatio = edgeLengthRatio
        self.dwellTimeMs = dwellTimeMs
        self.requireEntryWithModifiers = requireEntryWithModifiers
        self.ignoreSharedMonitorEdges = ignoreSharedMonitorEdges
        self.showToastFeedback = showToastFeedback
        self.launchAtLogin = launchAtLogin
        self.rules = rules
    }

    public init(from decoder: Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        self.isEnabled = try container.decodeIfPresent(Bool.self, forKey: .isEnabled) ?? true
        self.cornerSize = try container.decodeIfPresent(Double.self, forKey: .cornerSize) ?? 60
        self.edgeThickness = try container.decodeIfPresent(Double.self, forKey: .edgeThickness) ?? 3
        self.edgeLengthRatio = try container.decodeIfPresent(Double.self, forKey: .edgeLengthRatio) ?? 0.45
        self.dwellTimeMs = try container.decodeIfPresent(Int.self, forKey: .dwellTimeMs) ?? 0
        self.requireEntryWithModifiers = try container.decodeIfPresent(Bool.self, forKey: .requireEntryWithModifiers) ?? true
        self.ignoreSharedMonitorEdges = try container.decodeIfPresent(Bool.self, forKey: .ignoreSharedMonitorEdges) ?? true
        self.showToastFeedback = try container.decodeIfPresent(Bool.self, forKey: .showToastFeedback) ?? false
        self.launchAtLogin = try container.decodeIfPresent(Bool.self, forKey: .launchAtLogin) ?? false
        self.rules = try container.decodeIfPresent([ZoneRule].self, forKey: .rules) ?? []
    }
}
