import CoreGraphics
import Foundation
import Testing
@testable import HotEdgesCore

@Suite("ScreenGeometry Tests")
struct ScreenGeometryTests {
    let primary = ScreenDescriptor(id: "primary", frame: CGRect(x: 0, y: 0, width: 1440, height: 900))

    @Test("Detects all 4 corners and 4 edges without overlap")
    func singleMonitorEightZones() {
        let screens = [primary]
        let corner = 20.0
        let edge = 4.0

        #expect(ScreenGeometry.hitTest(point: CGPoint(x: 0, y: 900), screens: screens, cornerSize: corner, edgeThickness: edge, ignoreSharedMonitorEdges: true)?.zone == .topLeft)
        #expect(ScreenGeometry.hitTest(point: CGPoint(x: 1440, y: 900), screens: screens, cornerSize: corner, edgeThickness: edge, ignoreSharedMonitorEdges: true)?.zone == .topRight)
        #expect(ScreenGeometry.hitTest(point: CGPoint(x: 0, y: 0), screens: screens, cornerSize: corner, edgeThickness: edge, ignoreSharedMonitorEdges: true)?.zone == .bottomLeft)
        #expect(ScreenGeometry.hitTest(point: CGPoint(x: 1440, y: 0), screens: screens, cornerSize: corner, edgeThickness: edge, ignoreSharedMonitorEdges: true)?.zone == .bottomRight)

        #expect(ScreenGeometry.hitTest(point: CGPoint(x: 15, y: 899), screens: screens, cornerSize: corner, edgeThickness: edge, ignoreSharedMonitorEdges: true)?.zone == .topLeft)
        #expect(ScreenGeometry.hitTest(point: CGPoint(x: 1439, y: 15), screens: screens, cornerSize: corner, edgeThickness: edge, ignoreSharedMonitorEdges: true)?.zone == .bottomRight)

        #expect(ScreenGeometry.hitTest(point: CGPoint(x: 720, y: 899), screens: screens, cornerSize: corner, edgeThickness: edge, edgeLengthRatio: 0.45, ignoreSharedMonitorEdges: true)?.zone == .topEdge)
        #expect(ScreenGeometry.hitTest(point: CGPoint(x: 720, y: 2), screens: screens, cornerSize: corner, edgeThickness: edge, edgeLengthRatio: 0.45, ignoreSharedMonitorEdges: true)?.zone == .bottomEdge)
        #expect(ScreenGeometry.hitTest(point: CGPoint(x: 2, y: 450), screens: screens, cornerSize: corner, edgeThickness: edge, edgeLengthRatio: 0.45, ignoreSharedMonitorEdges: true)?.zone == .leftEdge)
        #expect(ScreenGeometry.hitTest(point: CGPoint(x: 1438, y: 450), screens: screens, cornerSize: corner, edgeThickness: edge, edgeLengthRatio: 0.45, ignoreSharedMonitorEdges: true)?.zone == .rightEdge)

        // Deadzone buffer near corners does NOT trigger edges when edgeLengthRatio is 0.45
        #expect(ScreenGeometry.hitTest(point: CGPoint(x: 120, y: 899), screens: screens, cornerSize: corner, edgeThickness: edge, edgeLengthRatio: 0.45, ignoreSharedMonitorEdges: true) == nil)
        #expect(ScreenGeometry.hitTest(point: CGPoint(x: 1350, y: 1), screens: screens, cornerSize: corner, edgeThickness: edge, edgeLengthRatio: 0.45, ignoreSharedMonitorEdges: true) == nil)
        #expect(ScreenGeometry.hitTest(point: CGPoint(x: 2, y: 80), screens: screens, cornerSize: corner, edgeThickness: edge, edgeLengthRatio: 0.45, ignoreSharedMonitorEdges: true) == nil)

        #expect(ScreenGeometry.hitTest(point: CGPoint(x: 720, y: 450), screens: screens, cornerSize: corner, edgeThickness: edge, ignoreSharedMonitorEdges: true) == nil)
    }

    @Test("Multi-monitor ignores shared boundary when enabled and supports mismatched heights")
    func multiMonitorSharedBoundary() {
        let left = ScreenDescriptor(id: "left", frame: CGRect(x: 0, y: 0, width: 1920, height: 1080))
        let right = ScreenDescriptor(id: "right", frame: CGRect(x: 1920, y: 0, width: 1440, height: 700))
        let screens = [left, right]

        let suppressedAtBridge = ScreenGeometry.hitTest(
            point: CGPoint(x: 1921, y: 350),
            screens: screens,
            cornerSize: 20,
            edgeThickness: 4,
            ignoreSharedMonitorEdges: true
        )
        #expect(suppressedAtBridge == nil)

        let allowedWhenDisabled = ScreenGeometry.hitTest(
            point: CGPoint(x: 1921, y: 350),
            screens: screens,
            cornerSize: 20,
            edgeThickness: 4,
            ignoreSharedMonitorEdges: false
        )
        #expect(allowedWhenDisabled == ZoneHit(screenID: "right", zone: .leftEdge))

        // y=760 is within left screen's centered rightEdge [297, 783] and above right screen (height 700)
        let upperRightEdge = ScreenGeometry.hitTest(
            point: CGPoint(x: 1919, y: 760),
            screens: screens,
            cornerSize: 20,
            edgeThickness: 4,
            ignoreSharedMonitorEdges: true
        )
        #expect(upperRightEdge == ZoneHit(screenID: "left", zone: .rightEdge))

        let rightOuter = ScreenGeometry.hitTest(
            point: CGPoint(x: 3359, y: 350),
            screens: screens,
            cornerSize: 20,
            edgeThickness: 4,
            ignoreSharedMonitorEdges: true
        )
        #expect(rightOuter == ZoneHit(screenID: "right", zone: .rightEdge))
    }
}

@Suite("ZoneTriggerEngine Tests")
@MainActor
struct ZoneTriggerEngineTests {
    let screens = [ScreenDescriptor(id: "main", frame: CGRect(x: 0, y: 0, width: 1440, height: 900))]

    @Test("Triggers once per visit and resets upon leaving zone")
    func singleTriggerPerVisit() {
        var triggered: [UUID] = []
        let engine = ZoneTriggerEngine { rule, _ in
            triggered.append(rule.id)
        }

        let rule = ZoneRule(zone: .topEdge, modifiers: [.command], action: .system(.missionControl))
        let settings = AppSettings(dwellTimeMs: 0, rules: [rule])

        engine.handlePointerUpdate(point: CGPoint(x: 700, y: 899), modifiers: [.command], screens: screens, settings: settings)
        #expect(triggered == [rule.id])

        engine.handlePointerUpdate(point: CGPoint(x: 710, y: 898), modifiers: [.command], screens: screens, settings: settings)
        #expect(triggered.count == 1)

        engine.handlePointerUpdate(point: CGPoint(x: 710, y: 500), modifiers: [.command], screens: screens, settings: settings)
        #expect(triggered.count == 1)

        engine.handlePointerUpdate(point: CGPoint(x: 710, y: 899), modifiers: [.command], screens: screens, settings: settings)
        #expect(triggered.count == 2)
    }

    @Test("Respects requireEntryWithModifiers setting")
    func requireEntryWithModifiersBehavior() {
        var triggeredCount = 0
        let engine = ZoneTriggerEngine { _, _ in
            triggeredCount += 1
        }

        let rule = ZoneRule(zone: .leftEdge, modifiers: [.option], action: .system(.showDesktop))
        var settings = AppSettings(dwellTimeMs: 0, requireEntryWithModifiers: true, rules: [rule])

        engine.handlePointerUpdate(point: CGPoint(x: 1, y: 400), modifiers: [], screens: screens, settings: settings)
        engine.handlePointerUpdate(point: CGPoint(x: 1, y: 400), modifiers: [.option], screens: screens, settings: settings)
        #expect(triggeredCount == 0)

        engine.reset()
        settings.requireEntryWithModifiers = false
        engine.handlePointerUpdate(point: CGPoint(x: 1, y: 400), modifiers: [], screens: screens, settings: settings)
        engine.handlePointerUpdate(point: CGPoint(x: 1, y: 400), modifiers: [.option], screens: screens, settings: settings)
        #expect(triggeredCount == 1)
    }

    @Test("Dwell timer cancels if cursor leaves early and fires if cursor stays")
    func dwellTimerBehavior() async throws {
        var triggeredCount = 0
        let engine = ZoneTriggerEngine { _, _ in
            triggeredCount += 1
        }

        let rule = ZoneRule(zone: .bottomEdge, modifiers: [.command], action: .system(.launchpad))
        let settings = AppSettings(dwellTimeMs: 80, rules: [rule])

        engine.handlePointerUpdate(point: CGPoint(x: 700, y: 1), modifiers: [.command], screens: screens, settings: settings)
        try await Task.sleep(for: .milliseconds(30))
        engine.handlePointerUpdate(point: CGPoint(x: 700, y: 200), modifiers: [.command], screens: screens, settings: settings)
        try await Task.sleep(for: .milliseconds(100))
        #expect(triggeredCount == 0)

        engine.handlePointerUpdate(point: CGPoint(x: 700, y: 1), modifiers: [.command], screens: screens, settings: settings)
        try await Task.sleep(for: .milliseconds(130))
        #expect(triggeredCount == 1)
    }

    @Test("Multiple modifier rules on the same edge select exact match")
    func multipleRulesPerZone() {
        var fired: [SystemAction] = []
        let engine = ZoneTriggerEngine { rule, _ in
            if case .system(let sys) = rule.action {
                fired.append(sys)
            }
        }

        let r1 = ZoneRule(zone: .rightEdge, modifiers: [.command], action: .system(.notificationCenter))
        let r2 = ZoneRule(zone: .rightEdge, modifiers: [.command, .shift], action: .system(.toggleDarkMode))
        let settings = AppSettings(dwellTimeMs: 0, rules: [r1, r2])

        engine.handlePointerUpdate(point: CGPoint(x: 1439, y: 400), modifiers: [.command, .shift], screens: screens, settings: settings)
        #expect(fired == [.toggleDarkMode])
    }
}

@Suite("ConfigStore Persistence Tests")
struct ConfigStoreTests {
    @Test("Round-trips all action types cleanly through JSON")
    func configRoundTrip() throws {
        let tmpDir = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString, isDirectory: true)
        defer { try? FileManager.default.removeItem(at: tmpDir) }
        let store = ConfigStore(configURL: tmpDir.appendingPathComponent("config.json"))

        let rules: [ZoneRule] = [
            ZoneRule(zone: .topLeft, modifiers: [.command], action: .system(.missionControl)),
            ZoneRule(zone: .topEdge, modifiers: [.control, .option], action: .keyShortcut(KeyShortcut(keyCode: 123, modifiers: [.control, .option], keyDisplay: "←"))),
            ZoneRule(zone: .rightEdge, modifiers: [.shift], action: .shellScript(script: "echo hello", runInBackground: true)),
            ZoneRule(zone: .bottomEdge, modifiers: [.command], action: .openApp(path: "/System/Applications/Notes.app", name: "Notes")),
            ZoneRule(zone: .bottomLeft, modifiers: [], action: .appleShortcut(name: "My Shortcut", input: "hello")),
            ZoneRule(zone: .leftEdge, modifiers: [.option], action: .appleScript(script: "beep")),
            ZoneRule(zone: .bottomRight, modifiers: [.command, .shift], action: .openURL(urlString: "https://apple.com")),
            ZoneRule(zone: .leftEdge, modifiers: [.command], action: .system(.moveLeftSpace)),
            ZoneRule(zone: .rightEdge, modifiers: [.command], action: .system(.moveRightSpace))
        ]

        let original = AppSettings(
            isEnabled: true,
            cornerSize: 24,
            edgeThickness: 3,
            edgeLengthRatio: 0.45,
            dwellTimeMs: 120,
            requireEntryWithModifiers: false,
            ignoreSharedMonitorEdges: true,
            showToastFeedback: false,
            launchAtLogin: false,
            rules: rules
        )

        try store.save(original)
        let loaded = store.load()
        #expect(loaded == original)
    }

    @Test("Decodes legacy config JSON without edgeLengthRatio")
    func decodesLegacyConfig() throws {
        let json = """
        {
          "isEnabled": true,
          "cornerSize": 20,
          "edgeThickness": 4,
          "dwellTimeMs": 80,
          "requireEntryWithModifiers": true,
          "ignoreSharedMonitorEdges": true,
          "showToastFeedback": true,
          "launchAtLogin": false,
          "rules": []
        }
        """
        let data = try #require(json.data(using: .utf8))
        let decoded = try JSONDecoder().decode(AppSettings.self, from: data)
        #expect(decoded.edgeLengthRatio == 0.45)
        #expect(decoded.cornerSize == 20)
    }

    @Test("Default settings use 60pt corner size, 0ms dwell, and zoneRects match geometry")
    func defaultSettingsAndZoneRects() {
        let defaults = AppSettings()
        #expect(defaults.cornerSize == 60)
        #expect(defaults.edgeThickness == 3)
        #expect(defaults.edgeLengthRatio == 0.45)
        #expect(defaults.dwellTimeMs == 0)
        #expect(defaults.showToastFeedback == false)

        let frame = CGRect(x: 0, y: 0, width: 1440, height: 900)
        let rects = ScreenGeometry.zoneRects(
            for: frame,
            cornerSize: defaults.cornerSize,
            edgeThickness: defaults.edgeThickness,
            edgeLengthRatio: defaults.edgeLengthRatio
        )

        #expect(rects.count == 8)
        #expect(rects[.topLeft] == CGRect(x: 0, y: 840, width: 60, height: 60))
        #expect(rects[.bottomRight] == CGRect(x: 1380, y: 0, width: 60, height: 60))
        #expect(rects[.topEdge]?.width == 648)
        #expect(rects[.topEdge]?.height == 3)
        #expect(rects[.leftEdge]?.height == 405)
        #expect(rects[.leftEdge]?.width == 3)
    }

    @Test("Rapid consecutive triggers across zones execute immediately with zero cooldown")
    @MainActor
    func rapidConsecutiveTriggers() {
        var fired: [SystemAction] = []
        let engine = ZoneTriggerEngine { rule, _ in
            if case .system(let sys) = rule.action {
                fired.append(sys)
            }
        }
        let screens = [ScreenDescriptor(id: "main", frame: CGRect(x: 0, y: 0, width: 1440, height: 900))]
        let settings = AppSettings(
            dwellTimeMs: 0,
            rules: [
                ZoneRule(zone: .leftEdge, modifiers: [.command], action: .system(.volumeDown)),
                ZoneRule(zone: .rightEdge, modifiers: [.command], action: .system(.volumeUp))
            ]
        )

        engine.handlePointerUpdate(point: CGPoint(x: 1, y: 450), modifiers: [.command], screens: screens, settings: settings)
        engine.handlePointerUpdate(point: CGPoint(x: 1439, y: 450), modifiers: [.command], screens: screens, settings: settings)
        engine.handlePointerUpdate(point: CGPoint(x: 700, y: 450), modifiers: [.command], screens: screens, settings: settings)
        engine.handlePointerUpdate(point: CGPoint(x: 1439, y: 450), modifiers: [.command], screens: screens, settings: settings)

        #expect(fired == [.volumeDown, .volumeUp, .volumeUp])
    }

    @Test("Corrupted config file is backed up and reported via loadWithReport")
    func corruptedConfigBackupAndReport() throws {
        let tmpDir = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString, isDirectory: true)
        defer { try? FileManager.default.removeItem(at: tmpDir) }
        try FileManager.default.createDirectory(at: tmpDir, withIntermediateDirectories: true)

        let configURL = tmpDir.appendingPathComponent("config.json")
        let brokenContent = "{ invalid json !!"
        try brokenContent.write(to: configURL, atomically: true, encoding: .utf8)

        let store = ConfigStore(configURL: configURL)
        let result = store.loadWithReport()

        #expect(result.settings == AppSettings())
        #expect(result.errorMessage != nil)
        let backupURL = try #require(result.backupURL)
        #expect(FileManager.default.fileExists(atPath: backupURL.path))
        let backedUpText = try String(contentsOf: backupURL, encoding: .utf8)
        #expect(backedUpText == brokenContent)
    }
}
