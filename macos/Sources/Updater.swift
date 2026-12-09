// Update check and one-click update.
//
// LiteCap asks GitHub for the latest release when the Mac is online: at launch, whenever
// the network comes back, and then every few hours. Nothing is sent but the request
// itself. When a newer version is there, "Update Now" downloads LiteCap.dmg, checks it
// against the SHA-256 that GitHub publishes for it, copies the new LiteCap.app over this
// one and opens it again.

import Cocoa
import CryptoKit
import Network

/// The version and publisher shown in About and sent in the update check's User-Agent.
enum AppInfo {
    static var version: String {
        return Bundle.main.object(forInfoDictionaryKey: "CFBundleShortVersionString") as? String ?? "0"
    }
    static let publisher = "Zerovora Studio"
    static let publisherURL = URL(string: "https://github.com/zerovora-studio")!
    static let repoURL = "https://github.com/zerovora-studio/litecap"
}

struct Release {
    let version: String
    let page: URL
    let asset: URL?
    /// "sha256:<hex>", when GitHub publishes one for the asset.
    let digest: String?
}

final class Updater {
    static let shared = Updater()
    /// Posted on the main queue whenever `state` changes.
    static let changed = Notification.Name("LiteCapUpdaterChanged")
    /// Posted when an automatic check finds a version the user hasn't been told about yet.
    static let found = Notification.Name("LiteCapUpdateFound")

    enum State {
        case idle, checking, upToDate, failed
        case available(Release)
        case downloading(Double)
        case installing
        case installFailed(Release, String)
    }

    private(set) var state: State = .idle {
        didSet { NotificationCenter.default.post(name: Updater.changed, object: self) }
    }
    /// The newest release found, if it is newer than this copy.
    private(set) var latest: Release?
    /// Whether to check by itself; read from the saved settings.
    var automatic: () -> Bool = { true }

    static let api = URL(string: "https://api.github.com/repos/zerovora-studio/litecap/releases/latest")!
    private static let interval: TimeInterval = 6 * 3600
    private static let assetName = "LiteCap.dmg"

    private let monitor = NWPathMonitor()
    private var timer: Timer?
    private var online = false
    private var progressObservation: NSKeyValueObservation?

    var isBusy: Bool {
        switch state {
        case .checking, .downloading, .installing: return true
        default: return false
        }
    }

    // MARK: Checking

    /// Starts the automatic checks: when the network comes up, and every hour after that.
    func start() {
        monitor.pathUpdateHandler = { [weak self] path in
            DispatchQueue.main.async {
                guard let self = self else { return }
                let was = self.online
                self.online = path.status == .satisfied
                if self.online && !was { self.checkIfDue() }
            }
        }
        monitor.start(queue: DispatchQueue(label: "LiteCap.network"))
        timer = Timer.scheduledTimer(withTimeInterval: 3600, repeats: true) { [weak self] _ in self?.checkIfDue() }
    }

    private func checkIfDue() {
        guard automatic(), online, !isBusy else { return }
        let last = UserDefaults.standard.double(forKey: "lastUpdateCheck")
        if last > 0 && Date().timeIntervalSince1970 - last < Updater.interval { return }
        check(manual: false)
    }

    /// Asks GitHub for the latest release. A manual check always runs and shows its result.
    func check(manual: Bool) {
        guard !isBusy else { return }
        if manual { state = .checking }
        var req = URLRequest(url: Updater.api, cachePolicy: .reloadIgnoringLocalCacheData, timeoutInterval: 20)
        req.setValue("application/vnd.github+json", forHTTPHeaderField: "Accept")
        req.setValue("LiteCap/\(AppInfo.version) (macOS)", forHTTPHeaderField: "User-Agent")
        URLSession.shared.dataTask(with: req) { data, response, _ in
            let ok = (response as? HTTPURLResponse)?.statusCode == 200
            let release = ok ? data.flatMap(Updater.parse) : nil
            DispatchQueue.main.async { self.finishCheck(release, ok: ok && release != nil, manual: manual) }
        }.resume()
    }

    private func finishCheck(_ release: Release?, ok: Bool, manual: Bool) {
        guard ok, let r = release else {
            if manual { state = .failed }
            return
        }
        UserDefaults.standard.set(Date().timeIntervalSince1970, forKey: "lastUpdateCheck")
        if Updater.isNewer(r.version, than: AppInfo.version) {
            latest = r
            state = .available(r)
            let d = UserDefaults.standard
            if !manual && d.string(forKey: "announcedVersion") != r.version {
                d.set(r.version, forKey: "announcedVersion")
                NotificationCenter.default.post(name: Updater.found, object: self)
            }
        } else {
            latest = nil
            state = manual ? .upToDate : .idle
        }
    }

    static func parse(_ data: Data) -> Release? {
        guard let json = try? JSONSerialization.jsonObject(with: data) as? [String: Any],
              let tag = json["tag_name"] as? String,
              let pageText = json["html_url"] as? String, let page = URL(string: pageText) else { return nil }
        if json["draft"] as? Bool == true || json["prerelease"] as? Bool == true { return nil }
        var asset: URL?
        var digest: String?
        for a in json["assets"] as? [[String: Any]] ?? [] where a["name"] as? String == assetName {
            asset = (a["browser_download_url"] as? String).flatMap(URL.init(string:))
            digest = a["digest"] as? String
        }
        let version = tag.hasPrefix("v") || tag.hasPrefix("V") ? String(tag.dropFirst()) : tag
        return Release(version: version, page: page, asset: asset, digest: digest)
    }

    /// Compares dotted version numbers: 1.10.0 is newer than 1.9.2.
    static func isNewer(_ a: String, than b: String) -> Bool {
        let pa = parts(a), pb = parts(b)
        for i in 0..<max(pa.count, pb.count) {
            let x = i < pa.count ? pa[i] : 0, y = i < pb.count ? pb[i] : 0
            if x != y { return x > y }
        }
        return false
    }

    private static func parts(_ v: String) -> [Int] {
        return v.split(separator: ".").map { Int($0.prefix(while: { $0.isNumber })) ?? 0 }
    }

    /// Shows `r` as available without asking GitHub; for screenshots.
    func preview(_ r: Release?) {
        latest = r
        state = r.map { State.available($0) } ?? State.idle
    }

    // MARK: Installing

    /// Downloads and installs the latest release, then reopens LiteCap.
    func install() {
        guard let r = latest, !isBusy else { return }
        guard let url = r.asset else {
            NSWorkspace.shared.open(r.page)
            return
        }
        state = .downloading(0)
        var req = URLRequest(url: url, cachePolicy: .reloadIgnoringLocalCacheData, timeoutInterval: 60)
        req.setValue("LiteCap/\(AppInfo.version) (macOS)", forHTTPHeaderField: "User-Agent")
        let work = FileManager.default.temporaryDirectory.appendingPathComponent("LiteCap-update-\(UUID().uuidString)")
        let task = URLSession.shared.downloadTask(with: req) { file, response, _ in
            // The downloaded file is removed when this returns, so move it first.
            var dmg: URL?
            if let file = file, (response as? HTTPURLResponse)?.statusCode == 200 {
                try? FileManager.default.createDirectory(at: work, withIntermediateDirectories: true)
                let dest = work.appendingPathComponent(Updater.assetName)
                if (try? FileManager.default.moveItem(at: file, to: dest)) != nil { dmg = dest }
            }
            DispatchQueue.main.async {
                self.progressObservation = nil
                guard let dmg = dmg else { self.fail(r, L.t("update_err_download")); return }
                self.state = .installing
                DispatchQueue.global(qos: .userInitiated).async { self.installDownloaded(dmg, release: r, work: work) }
            }
        }
        progressObservation = task.progress.observe(\.fractionCompleted) { [weak self] p, _ in
            let f = p.fractionCompleted
            DispatchQueue.main.async {
                guard let self = self, case .downloading = self.state else { return }
                self.state = .downloading(f)
            }
        }
        task.resume()
    }

    private func fail(_ r: Release, _ message: String) {
        state = .installFailed(r, message)
    }

    /// Runs off the main queue: verify, mount, copy, replace, relaunch.
    private func installDownloaded(_ dmg: URL, release r: Release, work: URL) {
        let fm = FileManager.default
        func failed(_ key: String) {
            DispatchQueue.main.async { self.fail(r, L.t(key)) }
        }

        // 1. The file must be the one GitHub lists for this release.
        if let digest = r.digest, digest.lowercased().hasPrefix("sha256:") {
            guard let data = try? Data(contentsOf: dmg) else { failed("update_err_download"); return }
            let hex = SHA256.hash(data: data).map { String(format: "%02x", $0) }.joined()
            guard hex == digest.dropFirst(7).lowercased() else { failed("update_err_verify"); return }
        }

        // 2. Mount it out of sight and copy LiteCap.app out.
        let mount = work.appendingPathComponent("mnt")
        guard Updater.run("/usr/bin/hdiutil", ["attach", dmg.path, "-nobrowse", "-readonly", "-noautoopen",
                                               "-mountpoint", mount.path]) else { failed("update_err_verify"); return }
        let staged = work.appendingPathComponent("LiteCap.app")
        let copied = Updater.run("/usr/bin/ditto", [mount.appendingPathComponent("LiteCap.app").path, staged.path])
        _ = Updater.run("/usr/bin/hdiutil", ["detach", mount.path, "-quiet", "-force"])
        guard copied, let bundle = Bundle(url: staged),
              bundle.bundleIdentifier == Bundle.main.bundleIdentifier,
              bundle.object(forInfoDictionaryKey: "CFBundleShortVersionString") as? String == r.version else {
            failed("update_err_verify"); return
        }

        // 3. Replace this copy. One opened straight from the disk image or Downloads runs
        //    from a temporary place, so it goes to /Applications instead.
        var target = Bundle.main.bundleURL
        if target.path.contains("/AppTranslocation/") || target.path.hasPrefix("/Volumes/") {
            target = URL(fileURLWithPath: "/Applications/LiteCap.app")
        }
        do {
            if fm.fileExists(atPath: target.path) {
                _ = try fm.replaceItemAt(target, withItemAt: staged)
            } else {
                try fm.moveItem(at: staged, to: target)
            }
        } catch {
            // No permission: open the disk image so it can be dragged in by hand.
            DispatchQueue.main.async {
                self.fail(r, L.t("update_err_replace"))
                NSWorkspace.shared.open(dmg)
            }
            return
        }
        _ = Updater.run("/usr/bin/xattr", ["-dr", "com.apple.quarantine", target.path])

        // 4. Open the new copy once this one has quit, then tidy up.
        DispatchQueue.main.async {
            let pid = ProcessInfo.processInfo.processIdentifier
            let p = Process()
            p.executableURL = URL(fileURLWithPath: "/bin/sh")
            p.arguments = ["-c", "while kill -0 \(pid) 2>/dev/null; do sleep 0.2; done; /usr/bin/open \"$0\"; rm -rf \"$1\"",
                           target.path, work.path]
            do {
                try p.run()
            } catch {
                self.fail(r, L.t("update_err_replace"))
                return
            }
            NSApp.terminate(nil)
        }
    }

    @discardableResult
    private static func run(_ tool: String, _ args: [String]) -> Bool {
        let p = Process()
        p.executableURL = URL(fileURLWithPath: tool)
        p.arguments = args
        p.standardOutput = FileHandle.nullDevice
        p.standardError = FileHandle.nullDevice
        do { try p.run() } catch { return false }
        p.waitUntilExit()
        return p.terminationStatus == 0
    }
}
