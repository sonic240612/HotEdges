import Foundation
import HotEdgesDomain

@MainActor
protocol PointerMonitoring: AnyObject {
    var onRuleTriggered: ((ZoneRule, ZoneHit) -> Void)? { get set }
    var onActiveHitChanged: ((ZoneHit?) -> Void)? { get set }

    func start(settings: AppSettings)
    func updateSettings(_ settings: AppSettings)
    func stop()
}

@MainActor
protocol ToastPresenting: AnyObject {
    func show(title: String, subtitle: String, iconName: String, isError: Bool)
}

@MainActor
protocol ZoneOverlayPresenting: AnyObject {
    func update(visible: Bool, settings: AppSettings)
    func hideAll()
}

@MainActor
protocol FileRevealing {
    func reveal(_ url: URL)
}

@MainActor
protocol FilePicking {
    func chooseApplication() -> (path: String, name: String)?
    func chooseFileOrFolder() -> String?
}
