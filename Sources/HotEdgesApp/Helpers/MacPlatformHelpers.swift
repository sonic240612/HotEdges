import AppKit
import CoreGraphics
import Foundation
import HotEdgesDomain
import HotEdgesPlatform
import ServiceManagement
import UniformTypeIdentifiers

extension NSScreen {
    var screenNumberID: String? {
        let key = NSDeviceDescriptionKey(PlatformConstants.ScreenKeys.screenNumber)
        return (deviceDescription[key] as? NSNumber)?.stringValue
    }

    func screenDescriptor(fallbackIndex: Int) -> ScreenDescriptor {
        ScreenDescriptor(
            id: screenNumberID ?? "screen-\(fallbackIndex)",
            frame: frame,
            visibleFrame: visibleFrame
        )
    }
}

struct MacScreenProvider: ScreenProviding {
    @MainActor
    func screens() -> [ScreenDescriptor] {
        NSScreen.screens.enumerated().map { idx, screen in
            screen.screenDescriptor(fallbackIndex: idx)
        }
    }

    @MainActor
    func primaryScreenSize() -> CGSize {
        NSScreen.main?.frame.size
            ?? NSScreen.screens.first?.frame.size
            ?? GeometryConstants.fallbackScreenSize
    }
}

struct MacInputStateReader: InputStateReading {
    @MainActor
    func mouseLocation() -> CGPoint {
        NSEvent.mouseLocation
    }

    @MainActor
    func currentModifiers() -> ModifierSet {
        ModifierSet(cgFlags: CGEventSource.flagsState(.combinedSessionState))
    }

    @MainActor
    func isAnyMouseButtonPressed() -> Bool {
        NSEvent.pressedMouseButtons != 0
    }
}

struct MacLaunchAtLoginService: LaunchAtLoginServicing {
    func setEnabled(_ enabled: Bool) throws {
        guard Bundle.main.bundleURL.pathExtension == PlatformConstants.BundleExtensions.app else { return }
        if enabled {
            try SMAppService.mainApp.register()
        } else {
            try SMAppService.mainApp.unregister()
        }
    }
}

struct MacFileRevealer: FileRevealing {
    @MainActor
    func reveal(_ url: URL) {
        NSWorkspace.shared.activateFileViewerSelecting([url])
    }
}

struct MacFilePicker: FilePicking {
    @MainActor
    func chooseApplication() -> (path: String, name: String)? {
        guard let url = runOpenPanel(
            canChooseFiles: true,
            canChooseDirectories: false,
            allowedContentTypes: [.application],
            directoryURL: URL(fileURLWithPath: PlatformConstants.AppPaths.applicationsDirectory)
        ) else {
            return nil
        }
        return (path: url.path, name: url.deletingPathExtension().lastPathComponent)
    }

    @MainActor
    func chooseFileOrFolder() -> String? {
        runOpenPanel(
            canChooseFiles: true,
            canChooseDirectories: true,
            allowedContentTypes: nil,
            directoryURL: nil
        )?.path
    }

    @MainActor
    private func runOpenPanel(
        canChooseFiles: Bool,
        canChooseDirectories: Bool,
        allowedContentTypes: [UTType]?,
        directoryURL: URL?
    ) -> URL? {
        let panel = NSOpenPanel()
        panel.allowsMultipleSelection = false
        panel.canChooseFiles = canChooseFiles
        panel.canChooseDirectories = canChooseDirectories
        if let allowedContentTypes {
            panel.allowedContentTypes = allowedContentTypes
        }
        if let directoryURL {
            panel.directoryURL = directoryURL
        }
        return panel.runModal() == .OK ? panel.url : nil
    }
}
