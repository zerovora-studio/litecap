<p align="center">
  <img src="docs/images/logo.png" width="96" height="96" alt="LiteCap logo">
</p>

<h1 align="center">LiteCap</h1>

<p align="center"><sub>by <a href="https://github.com/zerovora-studio">Zerovora Studio</a></sub></p>

<p align="center">
  Screenshots that are always JPG and always under 100&nbsp;KB (or lossless PNG), copied to the clipboard as a file.<br>
  Annotation, offline text recognition and offline translation included. For Windows and macOS.
</p>

<p align="center">
  <a href="https://github.com/zerovora-studio/litecap/releases/latest"><img alt="Latest release" src="https://img.shields.io/github/v/release/zerovora-studio/litecap?color=2563eb"></a>
  <img alt="Platforms" src="https://img.shields.io/badge/platform-Windows%2010%2F11%20%7C%20macOS%2013%2B-0f766e">
  <a href="LICENSE"><img alt="License: MIT" src="https://img.shields.io/badge/license-MIT-1e3a8a"></a>
</p>

<p align="center">
  <a href="https://github.com/zerovora-studio/litecap/releases/latest/download/LiteCap.exe">Download for Windows</a> ·
  <a href="https://github.com/zerovora-studio/litecap/releases/latest/download/LiteCap.dmg">Download for macOS</a> ·
  <a href="CHANGELOG.md">Changelog</a> ·
  <a href="README.zh-CN.md">中文说明</a>
</p>

<p align="center">
  <img src="docs/images/hero-en.png" width="800" alt="LiteCap capturing an area with the annotation toolbar, and the notice: Copied, 86.4 KB">
</p>

## Features

- **Always under the limit**: every capture is a JPG below 100 KB (adjustable) at the best quality that fits, or a lossless PNG.
- **Copied as a file**: paste straight into email, chat or upload forms.
- **Region or full screen**: drag an area, click a window, or capture the whole screen; a 3-second delay is available.
- **Annotate**: rectangle, ellipse, arrow, pen, highlighter, text, mosaic; 8 colours, 3 sizes, undo.
- **Pin to screen**: keep a capture floating on top of other windows while you work; drag it, resize it, double-click to close.
- **Offline OCR and translation**: recognize text and translate it between Chinese and English, on your computer.
- English and Chinese interface.

## Install

**Windows 10 / 11**: download [LiteCap.exe](https://github.com/zerovora-studio/litecap/releases/latest/download/LiteCap.exe) and run it; the icon appears in the tray.
If SmartScreen appears, click **More info → Run anyway** (the app isn't code-signed yet). Nothing else to install.
Put it in a fixed folder before turning on "Start with Windows".

**macOS 13+** (Apple silicon and Intel): open [LiteCap.dmg](https://github.com/zerovora-studio/litecap/releases/latest/download/LiteCap.dmg) and drag LiteCap to
Applications. On first launch, allow it in **System Settings → Privacy & Security → Open Anyway**, then turn LiteCap on
under **Screen Recording** and reopen it.

LiteCap updates itself: when a new version is out it offers "Update Now" (or use Settings → About → Check for updates). You can also download it from [Releases](https://github.com/zerovora-studio/litecap/releases) and replace the old one; your settings are kept.

## Usage

| Action | Windows | macOS |
|---|---|---|
| Region capture (drag, or click a window) | `Ctrl+1` | `⌘1` |
| Full screen | `Ctrl+2` | `⌘2` |
| Recognize text | `Ctrl+3` | `⌘3` |
| Region in 3 seconds | tray menu | menu bar |
| Switch size limit (50 / 100 / 200 / 500 KB or PNG) | tray menu → Size limit | menu bar → Size limit |

**Editor:** `R` rectangle · `E` ellipse · `A` arrow · `P` pen · `H` highlighter · `T` text · `M` mosaic · `1/2/3` size · `Ctrl/⌘+Z` undo · `O` recognize text · `F` pin to screen.
`Enter` finishes, `Esc` cancels. A pinned image moves by dragging and resizes with the mouse wheel or its bottom-right corner; double-click or `Esc` closes it. Screenshots are saved to `Pictures/LiteCap`; hotkeys, size limit and folder are in **Settings**.

## FAQ

**Captures are black on macOS?** After an update, switch Screen Recording off and on again for LiteCap, then reopen it.

**Windows says no recognition language is installed?** Settings → Time & language → Language & region → English or
Chinese (Simplified) → ⋯ → Language options → install **Optical character recognition**.

**How does translation work?** In the text window, click **Translate**. Windows downloads a one-time translation pack
(about 170 MB) after asking; if a proxy blocks it, download `LiteCap-Translate-1.zip` from
[translate-pack-1](https://github.com/zerovora-studio/litecap/releases/tag/translate-pack-1) and choose it when asked.
macOS 15+ uses Apple's built-in Translation; on macOS 13–14 the button is hidden.
Good enough to understand a text, not to publish it.

## Privacy

Screenshots, recognized text, translations and settings stay on your computer. LiteCap goes online only to check
GitHub for a new version every few hours (turn it off in Settings → About) and, on Windows, for the optional one-time
translation pack download. Nothing about you is sent. Logs are written only on errors
(`%APPDATA%\LiteCap\logs` or `~/Library/Logs/LiteCap`).

## Development and feedback

Build with `windows/build.bat` or `cd macos && ./build.sh`; details are in [CONTRIBUTING.md](CONTRIBUTING.md).
[Report a bug](https://github.com/zerovora-studio/litecap/issues/new?template=bug_report.yml) ·
[Suggest a feature](https://github.com/zerovora-studio/litecap/issues/new?template=feature_request.yml) ·
[Discussions](https://github.com/zerovora-studio/litecap/discussions). English or Chinese both welcome.

Windows translation uses [OPUS-MT](https://github.com/Helsinki-NLP/Opus-MT) models (CC BY 4.0), the
[Xenova](https://huggingface.co/Xenova) ONNX conversion and [ONNX Runtime](https://github.com/microsoft/onnxruntime) (MIT),
downloaded separately.

## License

[MIT License](LICENSE).

© 2026 [Zerovora Studio](https://github.com/zerovora-studio)
