import AppKit

/// Perde (curtain) ve her ekran için karartma (brightness) overlay'lerini yönetir.
final class CurtainController {
    private let curtainWindow = OverlayWindow()
    private var dimWindows: [OverlayWindow] = []

    func apply(_ settings: AppSettings) {
        let theme = ThemeCatalog.get(settings.themeKey)
        let screens = NSScreen.screens

        // Karartma overlay'leri: her ekrana bir tane, parlaklığa göre saydamlık.
        let dimAlpha = CGFloat(max(0, 100 - settings.brightnessPercent)) / 100.0 * 0.85

        while dimWindows.count < screens.count { dimWindows.append(OverlayWindow()) }
        while dimWindows.count > screens.count { dimWindows.removeLast().hideOverlay() }

        for (index, screen) in screens.enumerated() {
            if dimAlpha <= 0.001 {
                dimWindows[index].hideOverlay()
            } else {
                dimWindows[index].apply(frame: screen.frame, color: theme.overlay, alpha: dimAlpha)
            }
        }

        // Perde: seçili ekranın sol bölümünü kaplar.
        if settings.maskEnabled, let target = screen(at: settings.targetScreenIndex) {
            let f = target.frame
            let width = max(1, f.width * CGFloat(settings.widthFraction))
            let rect = NSRect(x: f.minX, y: f.minY, width: width, height: f.height)
            curtainWindow.apply(frame: rect, color: theme.overlay, alpha: CGFloat(settings.opacity))
        } else {
            curtainWindow.hideOverlay()
        }
    }

    func hideAll() {
        curtainWindow.hideOverlay()
        dimWindows.forEach { $0.hideOverlay() }
    }

    private func screen(at index: Int) -> NSScreen? {
        let screens = NSScreen.screens
        if screens.isEmpty { return nil }
        if index >= 0 && index < screens.count { return screens[index] }
        return screens.first
    }
}
