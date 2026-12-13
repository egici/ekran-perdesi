import AppKit

// Giriş noktası. Uygulama menü çubuğunda yaşar (Dock'ta görünmez).
let app = NSApplication.shared
let delegate = AppDelegate()
app.delegate = delegate
app.setActivationPolicy(.accessory)
app.run()
