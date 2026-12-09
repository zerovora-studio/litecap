// Renders the About and editor-keys tabs and the update window to PNG files, in English
// and Chinese. Used by CI for review screenshots: LiteCap --render-previews <dir>

import AppKit
import SwiftUI

enum Previews {
    static func render(to dir: String) {
        _ = NSApplication.shared
        NSApp.setActivationPolicy(.accessory)
        try? FileManager.default.createDirectory(atPath: dir, withIntermediateDirectories: true)
        for lang in [Lang.en, Lang.zh] {
            L.lang = lang
            let code = lang.rawValue
            save(AboutTab(), size: NSSize(width: 600, height: 460), to: "\(dir)/settings-\(code)-about.png")
            save(KeysTab(), size: NSSize(width: 600, height: 460), to: "\(dir)/settings-\(code)-keys.png")
            Updater.shared.preview(Release(version: "1.2.0", page: URL(string: AppInfo.repoURL + "/releases")!,
                                           asset: nil, digest: nil))
            save(UpdateView(), size: NSSize(width: 460, height: 196), to: "\(dir)/update-\(code).png")
            Updater.shared.preview(nil)
        }
    }

    private static func save<V: View>(_ view: V, size: NSSize, to path: String) {
        let host = NSHostingView(rootView: view.frame(width: size.width, height: size.height)
            .background(Color(NSColor.windowBackgroundColor)))
        host.frame = NSRect(origin: .zero, size: size)
        let window = NSWindow(contentRect: NSRect(x: -10000, y: -10000, width: size.width, height: size.height),
                              styleMask: [.borderless], backing: .buffered, defer: false)
        window.contentView = host
        window.orderFrontRegardless()
        host.layoutSubtreeIfNeeded()
        RunLoop.current.run(until: Date().addingTimeInterval(0.3))
        guard let rep = host.bitmapImageRepForCachingDisplay(in: host.bounds) else { return }
        host.cacheDisplay(in: host.bounds, to: rep)
        try? rep.representation(using: .png, properties: [:])?.write(to: URL(fileURLWithPath: path))
        window.orderOut(nil)
    }
}
