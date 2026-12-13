import AppKit

/// Perde ve karartma overlay'i için renk tonu.
struct ThemePalette {
    let key: String
    let name: String
    let overlay: NSColor
}

enum ThemeCatalog {
    static let defaultKey = "neutral"

    static let all: [ThemePalette] = [
        ThemePalette(key: "neutral",   name: "Nötr siyah",      overlay: NSColor.black),
        ThemePalette(key: "warm",      name: "Sıcak akşam",     overlay: NSColor(srgbRed: 42.0/255, green: 24.0/255, blue: 10.0/255, alpha: 1)),
        ThemePalette(key: "amber",     name: "Kehribar",        overlay: NSColor(srgbRed: 64.0/255, green: 40.0/255, blue: 0,         alpha: 1)),
        ThemePalette(key: "night-red", name: "Gece kırmızısı",  overlay: NSColor(srgbRed: 70.0/255, green: 0,        blue: 0,         alpha: 1)),
        ThemePalette(key: "cinema",    name: "Sinema mavisi",   overlay: NSColor(srgbRed: 0,        green: 18.0/255, blue: 55.0/255,  alpha: 1))
    ]

    static func get(_ key: String) -> ThemePalette {
        all.first { $0.key == key } ?? all[0]
    }
}
