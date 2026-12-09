// Entry point. Only one copy of LiteCap runs at a time.

import AppKit

if let i = CommandLine.arguments.firstIndex(of: "--render-previews"), i + 1 < CommandLine.arguments.count {
    Previews.render(to: CommandLine.arguments[i + 1])
    exit(0)
}

let bundleID = Bundle.main.bundleIdentifier ?? "com.zerovora.litecap"
let others = NSRunningApplication.runningApplications(withBundleIdentifier: bundleID)
    .filter { $0.processIdentifier != ProcessInfo.processInfo.processIdentifier }
if !others.isEmpty {
    exit(0)
}

let app = NSApplication.shared
let delegate = AppDelegate()
app.delegate = delegate
app.run()
