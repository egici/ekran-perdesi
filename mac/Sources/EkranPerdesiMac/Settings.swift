import Foundation

/// Kullanıcı ayarları. ~/Library/Application Support/EkranPerdesi/settings.json içinde saklanır.
struct AppSettings: Codable {
    static let minimumBrightness = 20

    var maskEnabled: Bool = false
    var widthFraction: Double = 0.5
    var opacity: Double = 1.0
    var brightnessPercent: Int = 100      // tüm ekranlara uygulanır
    var themeKey: String = ThemeCatalog.defaultKey
    var targetScreenIndex: Int = 0        // perdenin uygulanacağı ekran

    init() {}

    // Eksik anahtarlara dayanıklı çözümleme (eski/elle düzenlenmiş dosyalar için).
    init(from decoder: Decoder) throws {
        let c = try decoder.container(keyedBy: CodingKeys.self)
        maskEnabled       = try c.decodeIfPresent(Bool.self,   forKey: .maskEnabled) ?? false
        widthFraction     = try c.decodeIfPresent(Double.self, forKey: .widthFraction) ?? 0.5
        opacity           = try c.decodeIfPresent(Double.self, forKey: .opacity) ?? 1.0
        brightnessPercent = try c.decodeIfPresent(Int.self,    forKey: .brightnessPercent) ?? 100
        themeKey          = try c.decodeIfPresent(String.self, forKey: .themeKey) ?? ThemeCatalog.defaultKey
        targetScreenIndex = try c.decodeIfPresent(Int.self,    forKey: .targetScreenIndex) ?? 0
    }

    func normalized() -> AppSettings {
        var s = self
        s.widthFraction = min(max(widthFraction, 0.05), 0.95)
        s.opacity = min(max(opacity, 0.2), 1.0)
        s.brightnessPercent = min(max(brightnessPercent, AppSettings.minimumBrightness), 100)
        if !ThemeCatalog.all.contains(where: { $0.key == themeKey }) { s.themeKey = ThemeCatalog.defaultKey }
        if targetScreenIndex < 0 { s.targetScreenIndex = 0 }
        return s
    }

    // MARK: - Kalıcılık

    private static var directoryURL: URL {
        let base = FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask).first
            ?? URL(fileURLWithPath: NSTemporaryDirectory())
        return base.appendingPathComponent("EkranPerdesi", isDirectory: true)
    }

    private static var fileURL: URL {
        directoryURL.appendingPathComponent("settings.json")
    }

    static func load() -> AppSettings {
        do {
            let data = try Data(contentsOf: fileURL)
            return try JSONDecoder().decode(AppSettings.self, from: data).normalized()
        } catch {
            return AppSettings()
        }
    }

    func save() {
        do {
            try FileManager.default.createDirectory(at: AppSettings.directoryURL, withIntermediateDirectories: true)
            let data = try JSONEncoder().encode(normalized())
            try data.write(to: AppSettings.fileURL, options: .atomic)
        } catch {
            // Yazılamazsa uygulama çalışmaya devam eder.
        }
    }
}
