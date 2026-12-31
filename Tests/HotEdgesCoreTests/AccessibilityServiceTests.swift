import Foundation
import Testing
import HotEdgesDomain
import HotEdgesPlatform

@Suite("MacAccessibilityService Trust Verification Tests")
@MainActor
struct MacAccessibilityServiceTests {
    @Test("Returns true only when all three trust signals pass")
    func requiresAllSignals() {
        let allTrue = MacAccessibilityService(
            checkAXTrusted: { true },
            checkPostEventAccess: { true },
            probeSystemWideAX: { true }
        )
        #expect(allTrue.isTrusted() == true)

        let staleAXButPostEventDenied = MacAccessibilityService(
            checkAXTrusted: { true },
            checkPostEventAccess: { false },
            probeSystemWideAX: { true }
        )
        #expect(staleAXButPostEventDenied.isTrusted() == false)

        let staleAXButProbeDisabled = MacAccessibilityService(
            checkAXTrusted: { true },
            checkPostEventAccess: { true },
            probeSystemWideAX: { false }
        )
        #expect(staleAXButProbeDisabled.isTrusted() == false)

        let axUntrusted = MacAccessibilityService(
            checkAXTrusted: { false },
            checkPostEventAccess: { true },
            probeSystemWideAX: { true }
        )
        #expect(axUntrusted.isTrusted() == false)
    }

    @Test("requestPermission triggers PostEvent prompt only when PostEvent access is missing")
    func requestPermissionPromptsConditionally() {
        var axPromptCount = 0
        var postPromptCount = 0

        let missingPostEvent = MacAccessibilityService(
            checkAXTrusted: { true },
            checkPostEventAccess: { false },
            probeSystemWideAX: { true },
            triggerAXPrompt: { axPromptCount += 1 },
            triggerPostEventPrompt: { postPromptCount += 1 }
        )
        missingPostEvent.requestPermission()
        #expect(axPromptCount == 1)
        #expect(postPromptCount == 1)

        let alreadyHasPostEvent = MacAccessibilityService(
            checkAXTrusted: { false },
            checkPostEventAccess: { true },
            probeSystemWideAX: { false },
            triggerAXPrompt: { axPromptCount += 1 },
            triggerPostEventPrompt: { postPromptCount += 1 }
        )
        alreadyHasPostEvent.requestPermission()
        #expect(axPromptCount == 2)
        #expect(postPromptCount == 1)
    }

    @Test("ActionExecutionResult.accessibilityRequired flags requiresAccessibility")
    func accessibilityRequiredResultFlag() {
        let result = ActionExecutionResult.accessibilityRequired("권한 필요")
        #expect(result.success == false)
        #expect(result.requiresAccessibility == true)
        #expect(result.message == "권한 필요")

        let normalFail = ActionExecutionResult.fail("일반 오류")
        #expect(normalFail.success == false)
        #expect(normalFail.requiresAccessibility == false)
    }
}
