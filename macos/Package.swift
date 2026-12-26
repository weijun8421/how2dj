// swift-tools-version: 5.10
import PackageDescription

let package = Package(
    name: "HOW2DJMac",
    defaultLocalization: "zh-Hans",
    platforms: [
        .macOS(.v14)
    ],
    products: [
        .executable(name: "HOW2DJ", targets: ["HOW2DJ"]),
        .executable(name: "PromoTool", targets: ["PromoTool"])
    ],
    targets: [
        .target(
            name: "HOW2DJCore",
            path: "Sources/HOW2DJCore",
            linkerSettings: [
                .linkedLibrary("sqlite3"),
                .linkedFramework("AppKit"),
                .linkedFramework("Security")
            ]
        ),
        .executableTarget(
            name: "HOW2DJ",
            dependencies: ["HOW2DJCore"],
            path: "Sources/HOW2DJ"
        ),
        .executableTarget(
            name: "PromoTool",
            path: "Tools/PromoTool"
        ),
        .testTarget(
            name: "HOW2DJCoreTests",
            dependencies: ["HOW2DJCore"],
            path: "Tests/HOW2DJCoreTests",
            linkerSettings: [
                .linkedLibrary("sqlite3")
            ]
        )
    ]
)
