<p align="center">
  <img src="docs/images/logo.png" width="96" height="96" alt="LiteCap 图标">
</p>

<h1 align="center">轻截 LiteCap</h1>

<p align="center"><sub>出品：<a href="https://github.com/zerovora-studio">Zerovora Studio</a></sub></p>

<p align="center">
  截图默认存成 JPG、永远小于 100&nbsp;KB（也可选无损 PNG），并以文件形式复制到剪贴板。<br>
  自带标注、离线文字识别和离线翻译。支持 Windows 和 macOS。
</p>

<p align="center">
  <a href="https://github.com/zerovora-studio/litecap/releases/latest"><img alt="最新版本" src="https://img.shields.io/github/v/release/zerovora-studio/litecap?color=2563eb"></a>
  <img alt="平台" src="https://img.shields.io/badge/platform-Windows%2010%2F11%20%7C%20macOS%2013%2B-0f766e">
  <a href="LICENSE"><img alt="许可证：MIT" src="https://img.shields.io/badge/license-MIT-1e3a8a"></a>
</p>

<p align="center">
  <a href="https://github.com/zerovora-studio/litecap/releases/latest/download/LiteCap.exe">下载 Windows 版</a> ·
  <a href="https://github.com/zerovora-studio/litecap/releases/latest/download/LiteCap.dmg">下载 macOS 版</a> ·
  <a href="CHANGELOG.md">更新日志</a> ·
  <a href="README.md">English</a>
</p>

<p align="center">
  <img src="docs/images/hero-zh.png" width="800" alt="轻截正在截取区域，带标注工具栏，以及提示：已复制 · 86.4 KB">
</p>

## 功能

- **永远小于上限**：每张截图都是小于 100 KB（可调）的 JPG，并取放得下的最高画质；也可选无损 PNG。
- **以文件复制**：直接粘贴到邮件、聊天、上传框。
- **圈选或全屏**：拖动圈选、单击选窗口，或整屏截图；支持延时 3 秒。
- **标注**：矩形、椭圆、箭头、画笔、荧光笔、文字、马赛克；8 种颜色、3 种粗细、可撤销。
- **钉在屏幕上**：把截图钉在所有窗口最上层，边看边做；可拖动、缩放，双击关闭。
- **离线识别和翻译**：识别截图里的文字并中英互译，全程在本机完成。
- 中英文界面（默认英文，在 Settings → General → Language 切换）。

## 安装

**Windows 10 / 11**：下载 [LiteCap.exe](https://github.com/zerovora-studio/litecap/releases/latest/download/LiteCap.exe) 直接运行，图标出现在托盘。
如果出现 SmartScreen 提示，点 **更多信息 → 仍要运行**（暂未代码签名）。无需安装其他组件。
开启「开机启动」前，先把 exe 放到固定文件夹。

**macOS 13+**（M 系列和 Intel）：打开 [LiteCap.dmg](https://github.com/zerovora-studio/litecap/releases/latest/download/LiteCap.dmg)，把 LiteCap 拖进“应用程序”。
第一次打开时在 **系统设置 → 隐私与安全性 → 仍要打开** 里允许，再在 **屏幕录制** 里打开 LiteCap，然后重新打开它。

更新：LiteCap 会自动提示新版本，点“立即更新”即可（也可以在 设置 → 关于 → 检查更新）。也可以到 [Releases](https://github.com/zerovora-studio/litecap/releases) 下载新版替换旧的，设置会保留。

## 使用

| 操作 | Windows | macOS |
|---|---|---|
| 圈选截图（拖动，或单击选窗口） | `Ctrl+1` | `⌘1` |
| 全屏截图 | `Ctrl+2` | `⌘2` |
| 识别文字 | `Ctrl+3` | `⌘3` |
| 延时 3 秒圈选 | 托盘菜单 | 菜单栏 |
| 切换大小上限（50 / 100 / 200 / 500 KB 或 PNG） | 托盘菜单 → 大小上限 | 菜单栏 → 大小上限 |

**编辑：** `R` 矩形 · `E` 椭圆 · `A` 箭头 · `P` 画笔 · `H` 荧光笔 · `T` 文字 · `M` 马赛克 · `1/2/3` 粗细 · `Ctrl/⌘+Z` 撤销 · `O` 识别文字 · `F` 钉在屏幕上。
`Enter` 完成，`Esc` 取消。钉住的图拖动可移动，用滚轮或右下角缩放，双击或 `Esc` 关闭。截图保存在 `图片/LiteCap`；快捷键、大小上限和保存位置在 **设置** 里改。

## 常见问题

**macOS 截图全黑？** 更新版本后，把屏幕录制里 LiteCap 的开关关掉再打开，然后重新打开 LiteCap。

**Windows 提示“没有可用的识别语言”？** 设置 → 时间和语言 → 语言和区域 → 中文（简体）或 English → ⋯ → 语言选项 → 安装「光学字符识别」。

**翻译怎么用？** 在识别文字窗口点 **翻译**。Windows 会先询问，再下载一次翻译包（约 170 MB）；公司网络拦截时，可用浏览器从
[translate-pack-1](https://github.com/zerovora-studio/litecap/releases/tag/translate-pack-1) 下载 `LiteCap-Translate-1.zip`，在提示时选择它。
macOS 15+ 用系统自带的「翻译」；macOS 13–14 不显示翻译按钮。看懂意思没问题，不适合直接对外发布。

## 隐私

截图、识别出的文字、翻译和设置都只留在本机。联网只有两处：每隔几小时向 GitHub 查询有没有新版本（可在 设置 → 关于 里关掉），以及 Windows 上经你同意后下载一次翻译包。不会发送任何关于你的信息。只在出错时写日志
（`%APPDATA%\LiteCap\logs` 或 `~/Library/Logs/LiteCap`）。

## 开发与反馈

用 `windows/build.bat` 或 `cd macos && ./build.sh` 构建，详见 [CONTRIBUTING.md](CONTRIBUTING.md)。
[提交 Bug](https://github.com/zerovora-studio/litecap/issues/new?template=bug_report.yml) ·
[提建议](https://github.com/zerovora-studio/litecap/issues/new?template=feature_request.yml) ·
[Discussions](https://github.com/zerovora-studio/litecap/discussions)，中英文都可以。

Windows 离线翻译使用 [OPUS-MT](https://github.com/Helsinki-NLP/Opus-MT) 模型（CC BY 4.0）、[Xenova](https://huggingface.co/Xenova) 的 ONNX 转换版和
[ONNX Runtime](https://github.com/microsoft/onnxruntime)（MIT），需单独下载。

## 许可证

[MIT 许可证](LICENSE)。

© 2026 [Zerovora Studio](https://github.com/zerovora-studio)
