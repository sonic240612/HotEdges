// swift-tools-version: 6.0
import PackageDescription

let package = Package(
    name: "HotEdges",
    platforms: [
        .macOS(.v14)
    ],
    products: [
        .library(
            name: "HotEdgesDomain",
            targets: ["HotEdgesDomain"]
        ),
        .library(
            name: "HotEdgesPlatform",
            targets: ["HotEdgesPlatform"]
        ),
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
            name: "HotEdgesDomain",
            dependencies: []
        ),
        .target(
            name: "HotEdgesPlatform",
            dependencies: ["HotEdgesDomain"]
        ),
        .target(
            name: "HotEdgesCore",
            dependencies: ["HotEdgesDomain", "HotEdgesPlatform"]
        ),
        .executableTarget(
            name: "HotEdgesApp",
            dependencies: ["HotEdgesDomain", "HotEdgesPlatform"]
        ),
        .testTarget(
            name: "HotEdgesCoreTests",
            dependencies: ["HotEdgesDomain", "HotEdgesPlatform", "HotEdgesCore"]
        )
    ]
)
