// swift-tools-version:5.9
import PackageDescription

let package = Package(
    name: "EkranPerdesiMac",
    platforms: [
        .macOS(.v13)
    ],
    targets: [
        .executableTarget(
            name: "EkranPerdesiMac",
            path: "Sources/EkranPerdesiMac"
        )
    ]
)
