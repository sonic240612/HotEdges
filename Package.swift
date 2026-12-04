// swift-tools-version: 6.0
import PackageDescription

let package = Package(
    name: "HotEdges",
    platforms: [
        .macOS(.v14)
    ],
    products: [
        .library(
            name: "HotEdgesCore",
            targets: ["HotEdgesCore"]
        ),
        .executable(
            name: "HotEdges",
            targets: ["HotEdgesApp"]
        )
    ],
    targets: [
        .target(
            name: "HotEdgesCore",
            dependencies: []
        ),
        .executableTarget(
            name: "HotEdgesApp",
            dependencies: ["HotEdgesCore"]
        ),
        .testTarget(
            name: "HotEdgesCoreTests",
            dependencies: ["HotEdgesCore"]
        )
    ]
)
