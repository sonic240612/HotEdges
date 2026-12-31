import CoreGraphics
import Foundation

enum UIConstants {
    enum Timing {
        static let monitorFallbackInterval: TimeInterval = 0.02
        static let monitorFallbackTolerance: TimeInterval = 0.005
        static let accessibilityPollInterval: TimeInterval = 2.0
        static let accessibilityNotificationSettleMs: Int = 120
        static let accessibilityPromptCheckDelayMs: Int = 450
        static let configSaveDebounceMs: Int = 200
        static let toastDismissDelayMs: Int = 1200
        static let toastFadeDuration: TimeInterval = 0.25
    }

    enum Window {
        static let settingsDefaultSize = CGSize(width: 900, height: 670)
        static let settingsMinSize = CGSize(width: 840, height: 580)
        static let settingsViewMinWidth: CGFloat = 860
        static let settingsViewMinHeight: CGFloat = 580
    }

    enum Layout {
        static let settingsSidePanelMinWidth: CGFloat = 320
        static let settingsSidePanelIdealWidth: CGFloat = 350
        static let settingsSidePanelMaxWidth: CGFloat = 390
        static let settingsDetailPanelMinWidth: CGFloat = 480

        static let formLabelWidth: CGFloat = 78
        static let actionKindPickerMaxWidth: CGFloat = 260
        static let systemActionPickerMaxWidth: CGFloat = 300
        static let scriptEditorHeight: CGFloat = 68
        static let appIconSize: CGFloat = 20

        static let keyRecorderMinWidth: CGFloat = 180

        static let toastTopMargin: CGFloat = 18
        static let toastIconSize: CGFloat = 24

        static let previewHeight: CGFloat = 165
        static let previewMinEdgeThickness: CGFloat = 4
        static let previewMinCornerSize: CGFloat = 6

        static let overlayMinEdgeThickness: CGFloat = 6

        static let zoneMapHeight: CGFloat = 240
        static let zoneMapMinCornerSize: CGFloat = 8
        static let zoneMapMinEdgeThickness: CGFloat = 4
        static let zoneMapMinGap: CGFloat = 8.0
        static let zoneMapGapFactor: CGFloat = 38.0
        static let zoneMapVerticalGapRatio: CGFloat = 0.45
        static let zoneMapCornerBaseScale: CGFloat = 60.0
        static let zoneMapCornerMinScale: CGFloat = 0.8
        static let zoneMapCornerMaxScale: CGFloat = 1.35
        static let zoneMapCornerBaseWidth: CGFloat = 54.0
        static let zoneMapCornerBaseHeight: CGFloat = 32.0
        static let zoneMapCornerMaxHeightScale: CGFloat = 1.2
        static let zoneMapEdgeButtonWidth: CGFloat = 52
        static let zoneMapEdgeButtonHeight: CGFloat = 30
    }
}
