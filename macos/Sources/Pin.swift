// Pinned image: a capture kept above other windows, at the spot it was taken from.
// Drag to move, scroll, pinch or drag the bottom-right corner to resize, double-click or Esc to close.
// It only shows the pixels in memory: nothing is saved, copied or sent anywhere.

import AppKit

final class PinWindow: NSWindow {
    private static var pins: [PinWindow] = []

    static let minScale: CGFloat = 0.1
    static let maxScale: CGFloat = 5

    /// Size in points at 100%, which is the size of the captured area on its screen.
    let naturalSize: CGSize
    var scale: CGFloat { return naturalSize.width > 0 ? frame.width / naturalSize.width : 1 }

    static func open(image: CGImage, frame: CGRect) {
        let w = PinWindow(image: image, frame: frame)
        pins.append(w)
        NSApp.activate(ignoringOtherApps: true)
        w.makeKeyAndOrderFront(nil)
        w.makeFirstResponder(w.contentView)   // so Esc and the zoom keys reach the view
    }

    static func closeAll() {
        for w in pins { w.close() }
    }

    static var count: Int { return pins.count }

    private init(image: CGImage, frame: CGRect) {
        naturalSize = frame.size
        super.init(contentRect: frame, styleMask: [.borderless], backing: .buffered, defer: false)
        level = .floating
        isOpaque = true
        backgroundColor = .white
        hasShadow = true
        isReleasedWhenClosed = false
        collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary]
        let view = PinView(image: image, size: frame.size)
        view.autoresizingMask = [.width, .height]
        contentView = view
    }

    override var canBecomeKey: Bool { return true }

    override func close() {
        PinWindow.pins.removeAll { $0 === self }
        super.close()
    }

    /// Resizes to `next` (1 = 100%), keeping the image's aspect ratio and the screen point `p` in place.
    func setScale(_ next: CGFloat, around p: CGPoint) {
        // The floor keeps the short side at least 24 pt without going above 100%,
        // so one shared scale sizes both sides and the image is never stretched.
        let fit = 24 / max(1, min(naturalSize.width, naturalSize.height))
        let lowest = max(PinWindow.minScale, min(1, fit))
        let s = min(PinWindow.maxScale, max(lowest, next))
        let f = frame
        let w = max(1, (naturalSize.width * s).rounded())
        let h = max(1, (naturalSize.height * s).rounded())
        let fx = f.width > 0 ? (p.x - f.minX) / f.width : 0.5
        let fy = f.height > 0 ? (p.y - f.minY) / f.height : 0.5
        setFrame(CGRect(x: (p.x - fx * w).rounded(), y: (p.y - fy * h).rounded(), width: w, height: h), display: true)
        (contentView as? PinView)?.flashScale()
    }
}

final class PinView: NSView {
    private enum Drag { case none, move, resize }

    private let image: CGImage
    private var hover = false
    private var showTag = false
    private var tagTimer: Timer?
    private var tracking: NSTrackingArea?
    private var drag = Drag.none
    private var dragStart = CGPoint.zero
    private var frameAtStart = CGRect.zero

    init(image: CGImage, size: CGSize) {
        self.image = image
        super.init(frame: CGRect(origin: .zero, size: size))
    }

    required init?(coder: NSCoder) { fatalError("not used") }

    private var pin: PinWindow? { return window as? PinWindow }

    override var acceptsFirstResponder: Bool { return true }
    override func acceptsFirstMouse(for event: NSEvent?) -> Bool { return true }

    override func updateTrackingAreas() {
        super.updateTrackingAreas()
        if let t = tracking { removeTrackingArea(t) }
        let t = NSTrackingArea(rect: .zero, options: [.mouseEnteredAndExited, .mouseMoved, .activeAlways, .inVisibleRect],
                               owner: self, userInfo: nil)
        addTrackingArea(t)
        tracking = t
    }

    // Not flipped: the top edge is maxY.
    private var closeBox: CGRect { return CGRect(x: bounds.maxX - 28, y: bounds.maxY - 28, width: 22, height: 22) }
    private var grip: CGRect { return CGRect(x: bounds.maxX - 16, y: 0, width: 16, height: 16) }
    private var controlsVisible: Bool { return hover && bounds.width >= 48 && bounds.height >= 40 }

    func flashScale() {
        showTag = true
        tagTimer?.invalidate()
        tagTimer = Timer.scheduledTimer(withTimeInterval: 0.9, repeats: false) { [weak self] _ in
            self?.showTag = false
            self?.needsDisplay = true
        }
        needsDisplay = true
    }

    // MARK: drawing

    override func draw(_ dirtyRect: NSRect) {
        guard let ctx = NSGraphicsContext.current?.cgContext else { return }
        let scale = pin?.scale ?? 1
        ctx.interpolationQuality = abs(scale - 1) < 0.001 ? .none : .high
        ctx.draw(image, in: bounds)

        // A thin accent frame tells the pinned image apart from the screen behind it.
        NSColor.systemBlue.withAlphaComponent(hover ? 0.9 : 0.6).setStroke()
        let border = NSBezierPath(rect: bounds.insetBy(dx: 0.5, dy: 0.5))
        border.lineWidth = 1
        border.stroke()

        if controlsVisible {
            let c = closeBox
            NSColor(white: 0.1, alpha: 0.75).setFill()
            NSBezierPath(ovalIn: c).fill()
            let x = NSBezierPath()
            let i: CGFloat = 7.5
            x.move(to: CGPoint(x: c.minX + i, y: c.minY + i))
            x.line(to: CGPoint(x: c.maxX - i, y: c.maxY - i))
            x.move(to: CGPoint(x: c.minX + i, y: c.maxY - i))
            x.line(to: CGPoint(x: c.maxX - i, y: c.minY + i))
            x.lineWidth = 1.6
            x.lineCapStyle = .round
            NSColor.white.setStroke()
            x.stroke()

            let g = grip
            let lines = NSBezierPath()
            lines.move(to: CGPoint(x: g.maxX - 4, y: g.minY + 11))
            lines.line(to: CGPoint(x: g.minX + 5, y: g.minY + 2))
            lines.move(to: CGPoint(x: g.maxX - 4, y: g.minY + 6))
            lines.line(to: CGPoint(x: g.minX + 10, y: g.minY + 2))
            lines.lineWidth = 1.5
            NSColor.systemBlue.withAlphaComponent(0.85).setStroke()
            lines.stroke()
        }

        if showTag {
            let text = "\(Int((scale * 100).rounded()))%"
            let attrs: [NSAttributedString.Key: Any] = [.font: NSFont.systemFont(ofSize: 12, weight: .semibold),
                                                        .foregroundColor: NSColor.white]
            let ts = (text as NSString).size(withAttributes: attrs)
            let r = CGRect(x: 6, y: bounds.maxY - 6 - ts.height - 4, width: ts.width + 12, height: ts.height + 4)
            NSColor(white: 0.1, alpha: 0.85).setFill()
            NSBezierPath(roundedRect: r, xRadius: 6, yRadius: 6).fill()
            (text as NSString).draw(at: CGPoint(x: r.minX + 6, y: r.minY + 2), withAttributes: attrs)
        }
    }

    // MARK: mouse

    override func mouseEntered(with event: NSEvent) { hover = true; needsDisplay = true }
    override func mouseExited(with event: NSEvent) { hover = false; needsDisplay = true }

    override func mouseMoved(with event: NSEvent) {
        let p = convert(event.locationInWindow, from: nil)
        if controlsVisible && closeBox.contains(p) { NSCursor.pointingHand.set() }
        else if controlsVisible && grip.contains(p) { NSCursor.crosshair.set() }
        else { NSCursor.openHand.set() }
    }

    override func mouseDown(with event: NSEvent) {
        let p = convert(event.locationInWindow, from: nil)
        if controlsVisible && closeBox.contains(p) { window?.close(); return }
        if event.clickCount == 2 { window?.close(); return }
        guard let w = window else { return }
        dragStart = NSEvent.mouseLocation
        frameAtStart = w.frame
        drag = controlsVisible && grip.contains(p) ? .resize : .move
        if drag == .move { NSCursor.closedHand.set() }
    }

    override func mouseDragged(with event: NSEvent) {
        guard let w = pin else { return }
        let now = NSEvent.mouseLocation
        let dx = now.x - dragStart.x, dy = now.y - dragStart.y
        switch drag {
        case .move:
            w.setFrameOrigin(CGPoint(x: frameAtStart.minX + dx, y: frameAtStart.minY + dy))
        case .resize:
            // The top-left corner stays put; the bottom-right corner follows the cursor.
            let sx = (frameAtStart.width + dx) / w.naturalSize.width
            let sy = (frameAtStart.height - dy) / w.naturalSize.height
            w.setScale(max(sx, sy), around: CGPoint(x: frameAtStart.minX, y: frameAtStart.maxY))
        case .none:
            break
        }
    }

    override func mouseUp(with event: NSEvent) {
        if drag == .move { NSCursor.openHand.set() }
        drag = .none
    }

    override func scrollWheel(with event: NSEvent) {
        guard let w = pin else { return }
        let d = event.scrollingDeltaY
        if d == 0 { return }
        let factor: CGFloat = event.hasPreciseScrollingDeltas ? exp(d * 0.01) : (d > 0 ? 1.1 : 1 / 1.1)
        w.setScale(w.scale * factor, around: NSEvent.mouseLocation)
    }

    override func magnify(with event: NSEvent) {
        guard let w = pin else { return }
        w.setScale(w.scale * (1 + event.magnification), around: NSEvent.mouseLocation)
    }

    override func rightMouseDown(with event: NSEvent) {
        let m = NSMenu()
        let actual = NSMenuItem(title: L.t("pin_actual"), action: #selector(actualSize), keyEquivalent: "")
        actual.target = self
        m.addItem(actual)
        m.addItem(.separator())
        let close = NSMenuItem(title: L.t("pin_close"), action: #selector(closePin), keyEquivalent: "")
        close.target = self
        m.addItem(close)
        if PinWindow.count > 1 {
            let all = NSMenuItem(title: L.t("pin_close_all"), action: #selector(closeAllPins), keyEquivalent: "")
            all.target = self
            m.addItem(all)
        }
        NSMenu.popUpContextMenu(m, with: event, for: self)
    }

    @objc private func actualSize() {
        guard let w = pin else { return }
        w.setScale(1, around: CGPoint(x: w.frame.midX, y: w.frame.midY))
    }

    @objc private func closePin() { window?.close() }
    @objc private func closeAllPins() { PinWindow.closeAll() }

    // MARK: keyboard

    override func keyDown(with event: NSEvent) {
        guard let w = pin else { return }
        let center = CGPoint(x: w.frame.midX, y: w.frame.midY)
        let ch = event.charactersIgnoringModifiers ?? ""
        if event.keyCode == 53 { w.close() }                         // Esc
        else if ch == "0" { w.setScale(1, around: center) }
        else if ch == "=" || ch == "+" { w.setScale(w.scale * 1.1, around: center) }
        else if ch == "-" { w.setScale(w.scale / 1.1, around: center) }
        else { super.keyDown(with: event) }
    }
}
