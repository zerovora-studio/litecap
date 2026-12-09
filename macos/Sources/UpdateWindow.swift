// "A new version of LiteCap is available": the versions, a link to what's new, and
// Update Now, which downloads and installs it here with a progress bar.
// Same layout as the Blinds update window (Zerovora Studio).

import AppKit
import SwiftUI

/// Republishes Updater.changed for SwiftUI views.
final class UpdaterModel: ObservableObject {
    static let shared = UpdaterModel()
    @Published private(set) var tick = 0
    private init() {
        NotificationCenter.default.addObserver(forName: Updater.changed, object: nil, queue: .main) { [weak self] _ in
            self?.tick += 1
        }
    }
}

struct UpdateView: View {
    @ObservedObject var model = UpdaterModel.shared
    var close: () -> Void = {}

    var body: some View {
        let u = Updater.shared
        var busy = false
        var progress = 0.0
        var status = ""
        var failed: String?
        switch u.state {
        case .downloading(let f):
            busy = true
            progress = f
            status = L.f("update_downloading", Int((f * 100).rounded()))
        case .installing:
            busy = true
            progress = 1
            status = L.t("update_installing")
        case .installFailed(_, let text):
            failed = text
        default:
            break
        }
        return VStack(alignment: .leading, spacing: 0) {
            HStack(alignment: .top, spacing: 20) {
                Image(nsImage: NSApp.applicationIconImage).resizable().frame(width: 56, height: 56)
                VStack(alignment: .leading, spacing: 8) {
                    Text(L.t("update_title")).font(.system(size: 15, weight: .semibold))
                    Text(L.f("update_body", u.latest?.version ?? "", AppInfo.version))
                        .font(.system(size: 13)).foregroundColor(.secondary)
                        .fixedSize(horizontal: false, vertical: true)
                    if busy {
                        ProgressView(value: progress).progressViewStyle(.linear)
                        Text(status).font(.system(size: 12)).foregroundColor(.secondary)
                    } else if let text = failed {
                        Text(text).font(.system(size: 12)).foregroundColor(.red)
                            .fixedSize(horizontal: false, vertical: true)
                    } else {
                        Button(L.t("update_notes")) { if let p = u.latest?.page { NSWorkspace.shared.open(p) } }
                            .buttonStyle(.link)
                    }
                }
            }
            Spacer(minLength: 16)
            HStack(spacing: 8) {
                Spacer()
                // The width goes on the label, so the bezel grows with it and the buttons sit side by side.
                Button { close() } label: { Text(L.t("update_later")).frame(minWidth: 72) }
                    .keyboardShortcut(.cancelAction)
                    .controlSize(.large)
                    .disabled(busy)
                Button {
                    if case .installFailed(let r, _) = u.state {
                        NSWorkspace.shared.open(r.page)
                        close()
                    } else {
                        u.install()
                    }
                } label: {
                    Text(failed != nil ? L.t("update_download_page") : L.t("update_now")).frame(minWidth: 96)
                }
                .keyboardShortcut(.defaultAction)
                .buttonStyle(.borderedProminent)
                .controlSize(.large)
                .disabled(busy)
            }
        }
        .padding(24)
        .frame(width: 460)
        .frame(minHeight: 196)
    }
}

final class UpdateWindowController: NSObject, NSWindowDelegate {
    let window: NSWindow
    var onClose: (() -> Void)?

    override init() {
        window = NSWindow(contentRect: NSRect(x: 0, y: 0, width: 460, height: 196),
                          styleMask: [.titled, .closable], backing: .buffered, defer: false)
        window.isReleasedWhenClosed = false
        window.title = L.t("update_window")
        super.init()
        window.delegate = self
        var view = UpdateView()
        view.close = { [weak self] in self?.window.close() }
        window.contentViewController = NSHostingController(rootView: view)
    }

    /// `activate`: false when found by an automatic check, so it doesn't take the keyboard
    /// away from what is being typed.
    func show(activate: Bool) {
        if !window.isVisible { window.center() }
        if activate {
            NSApp.activate(ignoringOtherApps: true)
            window.makeKeyAndOrderFront(nil)
        } else {
            window.orderFrontRegardless()
        }
    }

    func windowShouldClose(_ sender: NSWindow) -> Bool { return !Updater.shared.isBusy }

    func windowWillClose(_ notification: Notification) { onClose?() }
}
