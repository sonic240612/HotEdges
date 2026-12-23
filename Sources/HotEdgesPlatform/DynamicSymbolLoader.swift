import Darwin
import Foundation

enum DynamicSymbolLoader {
    static func loadFunction<T>(frameworkPath: String, symbolName: String, as type: T.Type) -> T? {
        guard let handle = dlopen(frameworkPath, RTLD_LAZY),
              let sym = dlsym(handle, symbolName) else {
            return nil
        }
        return unsafeBitCast(sym, to: type)
    }
}
