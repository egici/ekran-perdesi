import AppKit

/// Tıklamaları geçiren, kenarlıksız, çok yüksek seviyeli yarı saydam overlay penceresi.
/// Perde ve karartma katmanları bunun üzerine kurulur.
final class OverlayWindow: NSWindow {
    init() {
        super.init(
            contentRect: NSRect(x: 0, y: 0, width: 200, height: 200),
            styleMask: .borderless,
            backing: .buffered,
            defer: false)

        isOpaque = false
        backgroundColor = .clear
        hasShadow = false
        ignoresMouseEvents = true          // tıklamalar alttaki uygulamalara geçer
        level = .screenSaver               // neredeyse her şeyin üstünde
        collectionBehavior = [.canJoinAllSpaces, .stationary, .fullScreenAuxiliary, .ignoresCycle]
    }

    override var canBecomeKey: Bool { false }
    override var canBecomeMain: Bool { false }

    func apply(frame: NSRect, color: NSColor, alpha: CGFloat) {
        setFrame(frame, display: true)
        backgroundColor = color
        alphaValue = alpha
        if !isVisible {
            orderFrontRegardless()
        }
    }

    func hideOverlay() {
        if isVisible {
            orderOut(nil)
        }
    }
}
