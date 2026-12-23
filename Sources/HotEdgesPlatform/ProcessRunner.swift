import Foundation
import HotEdgesDomain

public struct MacProcessRunner: ProcessRunning {
    public init() {}

    public func run(executable: String, arguments: [String], waitForExit: Bool) async -> ActionExecutionResult {
        await withCheckedContinuation { continuation in
            DispatchQueue.global(qos: .userInitiated).async {
                let process = Process()
                process.executableURL = URL(fileURLWithPath: executable)
                process.arguments = arguments

                let errorPipe = Pipe()
                process.standardError = errorPipe
                process.standardOutput = Pipe()

                do {
                    try process.run()
                } catch {
                    continuation.resume(returning: .fail(error.localizedDescription))
                    return
                }

                if !waitForExit {
                    continuation.resume(returning: .ok())
                    return
                }

                process.waitUntilExit()
                if process.terminationStatus == 0 {
                    continuation.resume(returning: .ok())
                } else {
                    let errData = errorPipe.fileHandleForReading.readDataToEndOfFile()
                    let errStr = String(data: errData, encoding: .utf8)?.trimmedNonEmpty
                    let msg = errStr ?? "명령 실행 실패 (종료 코드 \(process.terminationStatus))"
                    continuation.resume(returning: .fail(msg))
                }
            }
        }
    }

    public func runCapturingOutput(executable: String, arguments: [String]) async -> [String] {
        await withCheckedContinuation { continuation in
            DispatchQueue.global(qos: .utility).async {
                let process = Process()
                process.executableURL = URL(fileURLWithPath: executable)
                process.arguments = arguments
                let out = Pipe()
                process.standardOutput = out
                process.standardError = Pipe()
                do {
                    try process.run()
                    process.waitUntilExit()
                    let data = out.fileHandleForReading.readDataToEndOfFile()
                    let lines = (String(data: data, encoding: .utf8) ?? "")
                        .split(whereSeparator: \.isNewline)
                        .compactMap { String($0).trimmedNonEmpty }
                    continuation.resume(returning: lines)
                } catch {
                    continuation.resume(returning: [])
                }
            }
        }
    }
}
