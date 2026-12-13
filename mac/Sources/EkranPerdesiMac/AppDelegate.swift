import AppKit

final class AppDelegate: NSObject, NSApplicationDelegate {
    private var statusItem: NSStatusItem!
    private let controller = CurtainController()
    private var settings = AppSettings.load()

    func applicationDidFinishLaunching(_ notification: Notification) {
        statusItem = NSStatusBar.system.statusItem(withLength: NSStatusItem.variableLength)
        if let button = statusItem.button {
            button.image = NSImage(systemSymbolName: "moon.fill", accessibilityDescription: "Ekran Perdesi")
            button.image?.isTemplate = true
            button.toolTip = "Ekran Perdesi"
        }

        rebuildMenu()
        controller.apply(settings)

        NotificationCenter.default.addObserver(
            self,
            selector: #selector(screensChanged),
            name: NSApplication.didChangeScreenParametersNotification,
            object: nil)
    }

    func applicationWillTerminate(_ notification: Notification) {
        controller.hideAll()
    }

    @objc private func screensChanged() {
        rebuildMenu()
        controller.apply(settings)
    }

    private func refresh() {
        settings.save()
        controller.apply(settings)
        rebuildMenu()
    }

    // MARK: - Menü

    private func rebuildMenu() {
        let menu = NSMenu()

        let header = NSMenuItem(title: "Ekran Perdesi", action: nil, keyEquivalent: "")
        header.isEnabled = false
        menu.addItem(header)
        menu.addItem(.separator())

        let toggle = NSMenuItem(
            title: settings.maskEnabled ? "Karartma perdesini kapat" : "Karartma perdesini aç",
            action: #selector(toggleMask),
            keyEquivalent: "")
        toggle.target = self
        menu.addItem(toggle)

        // Karartılacak ekran
        let screenItem = NSMenuItem(title: "Karartılacak ekran", action: nil, keyEquivalent: "")
        let screenMenu = NSMenu()
        for (index, screen) in NSScreen.screens.enumerated() {
            let f = screen.frame
            let item = NSMenuItem(
                title: "Ekran \(index + 1)  •  \(Int(f.width))×\(Int(f.height))",
                action: #selector(selectScreen(_:)),
                keyEquivalent: "")
            item.target = self
            item.tag = index
            item.state = (index == settings.targetScreenIndex) ? .on : .off
            screenMenu.addItem(item)
        }
        screenItem.submenu = screenMenu
        menu.addItem(screenItem)

        // Perde genişliği
        let widthItem = NSMenuItem(title: "Perde genişliği", action: nil, keyEquivalent: "")
        let widthMenu = NSMenu()
        let widthPresets: [(String, Double)] = [("Üçte bir (1/3)", 1.0/3.0), ("Yarım (1/2)", 0.5), ("Üçte iki (2/3)", 2.0/3.0)]
        for (label, frac) in widthPresets {
            let item = NSMenuItem(title: label, action: #selector(setWidth(_:)), keyEquivalent: "")
            item.target = self
            item.representedObject = frac
            item.state = abs(settings.widthFraction - frac) < 0.001 ? .on : .off
            widthMenu.addItem(item)
        }
        widthItem.submenu = widthMenu
        menu.addItem(widthItem)

        // Perde opaklığı
        let opacityItem = NSMenuItem(title: "Perde opaklığı", action: nil, keyEquivalent: "")
        let opacityMenu = NSMenu()
        for pct in [100, 85, 70] {
            let item = NSMenuItem(title: "%\(pct)", action: #selector(setOpacity(_:)), keyEquivalent: "")
            item.target = self
            item.tag = pct
            item.state = Int((settings.opacity * 100).rounded()) == pct ? .on : .off
            opacityMenu.addItem(item)
        }
        opacityItem.submenu = opacityMenu
        menu.addItem(opacityItem)

        // Parlaklık
        let brightItem = NSMenuItem(title: "Parlaklık (tüm ekranlar)", action: nil, keyEquivalent: "")
        let brightMenu = NSMenu()
        for pct in [100, 90, 80, 70, 60, 50, 40, 30, 20] {
            let item = NSMenuItem(title: "%\(pct)", action: #selector(setBrightness(_:)), keyEquivalent: "")
            item.target = self
            item.tag = pct
            item.state = settings.brightnessPercent == pct ? .on : .off
            brightMenu.addItem(item)
        }
        brightItem.submenu = brightMenu
        menu.addItem(brightItem)

        // Renk teması
        let themeItem = NSMenuItem(title: "Renk teması", action: nil, keyEquivalent: "")
        let themeMenu = NSMenu()
        for theme in ThemeCatalog.all {
            let item = NSMenuItem(title: theme.name, action: #selector(setTheme(_:)), keyEquivalent: "")
            item.target = self
            item.representedObject = theme.key
            item.state = settings.themeKey == theme.key ? .on : .off
            themeMenu.addItem(item)
        }
        themeItem.submenu = themeMenu
        menu.addItem(themeItem)

        menu.addItem(.separator())

        let login = NSMenuItem(title: "Girişte başlat", action: #selector(toggleLogin), keyEquivalent: "")
        login.target = self
        login.state = LoginItem.isEnabled ? .on : .off
        menu.addItem(login)

        menu.addItem(.separator())

        let quit = NSMenuItem(title: "Çıkış", action: #selector(quit), keyEquivalent: "q")
        quit.target = self
        menu.addItem(quit)

        statusItem.menu = menu
    }

    // MARK: - Eylemler

    @objc private func toggleMask() {
        settings.maskEnabled.toggle()
        refresh()
    }

    @objc private func selectScreen(_ sender: NSMenuItem) {
        settings.targetScreenIndex = sender.tag
        refresh()
    }

    @objc private func setWidth(_ sender: NSMenuItem) {
        if let frac = sender.representedObject as? Double {
            settings.widthFraction = frac
            refresh()
        }
    }

    @objc private func setOpacity(_ sender: NSMenuItem) {
        settings.opacity = Double(sender.tag) / 100.0
        refresh()
    }

    @objc private func setBrightness(_ sender: NSMenuItem) {
        settings.brightnessPercent = sender.tag
        refresh()
    }

    @objc private func setTheme(_ sender: NSMenuItem) {
        if let key = sender.representedObject as? String {
            settings.themeKey = key
            refresh()
        }
    }

    @objc private func toggleLogin() {
        LoginItem.setEnabled(!LoginItem.isEnabled)
        rebuildMenu()
    }

    @objc private func quit() {
        controller.hideAll()
        NSApplication.shared.terminate(nil)
    }
}
