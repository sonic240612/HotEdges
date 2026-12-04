import CoreGraphics
import Foundation

@MainActor
public final class ZoneTriggerEngine {
    public private(set) var currentHit: ZoneHit?
    private var entryModifiers: ModifierSet?
    private var lastTriggeredHit: ZoneHit?
    private var lastTriggeredRuleID: UUID?
    private var pendingTask: Task<Void, Never>?
    private var pendingTarget: (hit: ZoneHit, ruleID: UUID)?

    private let onTrigger: @MainActor (ZoneRule, ZoneHit) -> Void

    public init(onTrigger: @escaping @MainActor (ZoneRule, ZoneHit) -> Void) {
        self.onTrigger = onTrigger
    }

    public func reset() {
        pendingTask?.cancel()
        pendingTask = nil
        pendingTarget = nil
        currentHit = nil
        entryModifiers = nil
        lastTriggeredHit = nil
        lastTriggeredRuleID = nil
    }

    public func handlePointerUpdate(
        point: CGPoint,
        modifiers: ModifierSet,
        screens: [ScreenDescriptor],
        settings: AppSettings
    ) {
        guard settings.isEnabled else {
            reset()
            return
        }

        guard let hit = ScreenGeometry.hitTest(
            point: point,
            screens: screens,
            cornerSize: settings.cornerSize,
            edgeThickness: settings.edgeThickness,
            edgeLengthRatio: settings.edgeLengthRatio,
            ignoreSharedMonitorEdges: settings.ignoreSharedMonitorEdges
        ) else {
            reset()
            return
        }

        let didEnterNewZone = (currentHit != hit)
        if didEnterNewZone {
            pendingTask?.cancel()
            pendingTask = nil
            pendingTarget = nil
            currentHit = hit
            entryModifiers = modifiers
            lastTriggeredHit = nil
            lastTriggeredRuleID = nil
        }

        if settings.requireEntryWithModifiers, let entryModifiers, modifiers != entryModifiers {
            // Modifiers changed after entering the zone; cancel pending dwell if any.
            pendingTask?.cancel()
            pendingTask = nil
            pendingTarget = nil
            return
        }

        guard let rule = ScreenGeometry.matchingRule(
            for: hit.zone,
            modifiers: modifiers,
            in: settings.rules
        ) else {
            pendingTask?.cancel()
            pendingTask = nil
            pendingTarget = nil
            return
        }

        // Prevent re-triggering the same rule until the cursor leaves this zone.
        if lastTriggeredHit == hit && lastTriggeredRuleID == rule.id {
            return
        }

        // If we already scheduled a dwell timer for this exact (hit, rule), let it finish.
        if let pendingTarget, pendingTarget.hit == hit && pendingTarget.ruleID == rule.id {
            return
        }

        pendingTask?.cancel()
        pendingTask = nil
        pendingTarget = nil

        let dwellMs = max(0, settings.dwellTimeMs)
        if dwellMs == 0 {
            fire(rule: rule, hit: hit)
            return
        }

        pendingTarget = (hit: hit, ruleID: rule.id)
        pendingTask = Task { [weak self] in
            do {
                try await Task.sleep(for: .milliseconds(dwellMs))
            } catch {
                return
            }
            guard let self, !Task.isCancelled else { return }
            guard self.currentHit == hit else { return }
            self.fire(rule: rule, hit: hit)
        }
    }

    private func fire(rule: ZoneRule, hit: ZoneHit) {
        pendingTask = nil
        pendingTarget = nil
        lastTriggeredHit = hit
        lastTriggeredRuleID = rule.id
        onTrigger(rule, hit)
    }
}
