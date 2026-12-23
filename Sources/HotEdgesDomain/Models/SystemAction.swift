import Foundation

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
