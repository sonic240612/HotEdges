import Foundation
import HotEdgesDomain

/// Centralized macOS platform identifiers, framework paths, system commands, and timing constants.
public enum PlatformConstants {
    public enum Frameworks {
        public static let applicationServices = "/System/Library/Frameworks/ApplicationServices.framework/ApplicationServices"
        public static let coreGraphics = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics"
        public static let login = "/System/Library/PrivateFrameworks/login.framework/Versions/A/login"
    }

    public enum Symbols {
        public static let coreDockSendNotification = "CoreDockSendNotification"
        public static let sacLockScreenImmediate = "SACLockScreenImmediate"
        public static let cgsIsSymbolicHotKeyEnabled = "CGSIsSymbolicHotKeyEnabled"
        public static let cgsGetSymbolicHotKeyValue = "CGSGetSymbolicHotKeyValue"
    }

    public enum DockNotifications {
        public static let missionControl = "com.apple.expose.awake"
        public static let applicationWindows = "com.apple.expose.front.awake"
        public static let showDesktop = "com.apple.showdesktop.awake"
        public static let launchpadToggle = "com.apple.launchpad.toggle"
    }

    public enum Executables {
        public static let zsh = "/bin/zsh"
        public static let osascript = "/usr/bin/osascript"
        public static let pmset = "/usr/bin/pmset"
        public static let screencapture = "/usr/sbin/screencapture"
        public static let shortcuts = "/usr/bin/shortcuts"
    }

    public enum AppPaths {
        public static let applicationsDirectory = "/Applications"
        public static let missionControl = "/System/Applications/Mission Control.app"
        public static let apps = "/System/Applications/Apps.app"
        public static let launchpad = "/System/Applications/Launchpad.app"
        public static let screenSaverEngine = "/System/Library/CoreServices/ScreenSaverEngine.app"
        public static let notes = "/System/Applications/Notes.app"
        public static let screenshot = "/System/Applications/Utilities/Screenshot.app"
        public static let terminal = "/System/Applications/Utilities/Terminal.app"
    }

    public enum URLs {
        public static let quickNote = "applenotes:quicknote"
        public static let accessibilitySettings = "x-apple.systempreferences:com.apple.preference.security?Privacy_Accessibility"
    }

    public enum BundleIdentifiers {
        public static let controlCenter = "com.apple.controlcenter"
    }

    public enum Accessibility {
        public static let trustedCheckOptionPromptKey = "AXTrustedCheckOptionPrompt"
        public static let distributedNotificationName = "com.apple.accessibility.api"
        public static let clockKeyword = "clock"
        public static let notificationKeyword = "notification"
    }

    public enum SymbolicHotKeys {
        public static let suiteName = "com.apple.symbolichotkeys"
        public static let dictionaryKey = "AppleSymbolicHotKeys"
        public static let moveLeftSpaceID: Int32 = 79
        public static let moveRightSpaceID: Int32 = 81
        /// Control (0x40000) + SecondaryFn (0x800000) required by macOS arrow-key Space switching.
        public static let defaultArrowSpaceFlags: UInt64 = 0x840000
    }

    public enum KeyCodes {
        public static let q: UInt16 = KeyCodeTable.q
        public static let space: UInt16 = KeyCodeTable.space
        public static let escape: UInt16 = KeyCodeTable.escape
        public static let leftArrow: UInt16 = KeyCodeTable.leftArrow
        public static let rightArrow: UInt16 = KeyCodeTable.rightArrow
        public static let arrowAndNavigation: Set<UInt16> = KeyCodeTable.arrowAndNavigation
    }

    public enum MediaKeys {
        public static let soundUp: Int32 = 0       // NX_KEYTYPE_SOUND_UP
        public static let soundDown: Int32 = 1     // NX_KEYTYPE_SOUND_DOWN
        public static let mute: Int32 = 7          // NX_KEYTYPE_MUTE
        public static let playPause: Int32 = 16    // NX_KEYTYPE_PLAY
        public static let next: Int32 = 17         // NX_KEYTYPE_NEXT
        public static let previous: Int32 = 18     // NX_KEYTYPE_PREVIOUS

        public static let keyDownFlagsRaw: UInt = 0xa00
        public static let keyUpFlagsRaw: UInt = 0xb00
        public static let keyDownDataByte: Int32 = 0xa
        public static let keyUpDataByte: Int32 = 0xb
        public static let keyCodeShift: Int32 = 16
        public static let keyStateShift: Int32 = 8
        public static let systemDefinedSubtype: Int16 = 8
        public static let systemDefinedData2: Int = -1
    }

    public enum Timing {
        public static let rawKeyComboHoldMs: Int = 18
    }

    public enum Scripts {
        public static let toggleDarkMode = """
        tell application "System Events"
            tell appearance preferences
                set dark mode to not dark mode
            end tell
        end tell
        """
    }

    public enum ScreenKeys {
        public static let screenNumber = "NSScreenNumber"
    }

    public enum TempFiles {
        public static let shortcutInputPrefix = "hotedges-shortcut-input-"
        public static let shortcutInputExtension = "txt"
    }

    public enum BundleExtensions {
        public static let app = "app"
    }
}
