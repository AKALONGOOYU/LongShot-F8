<p align="center"><img src="Logo.png" width="86" alt="LongShot F8"></p>
<h1 align="center">LongShot F8</h1>
<p align="center">
<a href="https://github.com/AKALONGOOYU/LongShot-F8/actions/workflows/windows.yml"><img alt="Windows build and tests" src="https://github.com/AKALONGOOYU/LongShot-F8/actions/workflows/windows.yml/badge.svg?branch=main"></a>
<a href="https://github.com/AKALONGOOYU/LongShot-F8/releases/tag/v4.0.0-beta.1"><img alt="4.0 Beta" src="https://img.shields.io/badge/version-4.0_beta-087E71"></a>
<img alt="Windows x64" src="https://img.shields.io/badge/Windows-x64-1464B3">
<a href="LICENSE"><img alt="MIT License" src="https://img.shields.io/badge/license-MIT-33475B"></a>
</p>
<p align="center"><b>Turn a chat, document or web page into a single image. Scroll up to capture history in reading order.</b></p>
<p align="center"><a href="https://github.com/AKALONGOOYU/LongShot-F8/releases/download/v4.0.0-beta.1/LongShot-F8-v4.0.0-beta.1-win-x64-setup.msi"><b>Windows installer</b></a> · <a href="https://github.com/AKALONGOOYU/LongShot-F8/releases/download/v4.0.0-beta.1/LongShot-F8-v4.0.0-beta.1-win-x64-portable.zip"><b>Portable ZIP</b></a> · <a href="README.md">简体中文</a> · <a href="https://github.com/AKALONGOOYU/LongShot-F8/releases/tag/v4.0.0-beta.1">Release notes</a></p>

![Select a conversation, scroll, watch the preview grow, then press F8](Demo.gif)

<sub>Illustration using synthetic messages and the actual stitching engine. Timing varies by application.</sub>

## Choose a download

| | [Installer](https://github.com/AKALONGOOYU/LongShot-F8/releases/download/v4.0.0-beta.1/LongShot-F8-v4.0.0-beta.1-win-x64-setup.msi) | [Portable](https://github.com/AKALONGOOYU/LongShot-F8/releases/download/v4.0.0-beta.1/LongShot-F8-v4.0.0-beta.1-win-x64-portable.zip) |
|---|---|---|
| Start | Install for your user, then open LongShot F8 from Start | Extract the ZIP and run LongShot.exe |
| Remove | Uninstall from Windows Settings | Exit from the tray and remove the extracted files |
| Features | English and Chinese, remappable shortcut, bidirectional capture | Same executable and features |

Windows 10 22H2 or 11 x64 with .NET Framework 4.8. Both packages are unsigned. Neither adds startup entries. Exit any old instance first. [SHA-256](https://github.com/AKALONGOOYU/LongShot-F8/releases/download/v4.0.0-beta.1/SHA256SUMS.txt)

## Capture a conversation

1. **Select.** Press **F8** and drag over the visible scrolling content. Exclude sticky headers, sidebars, scrollbars and input areas.
2. **Scroll.** Keep the pointer over the content. The first matched movement sets the direction. Starting at the bottom? Scroll up. The final image will still read from top to bottom.
3. **Copy.** Wait for the preview to catch up. Press **F8** again or **Enter**, then paste with **Ctrl+V**. Escape or a window switch cancels.

**Space** pauses. Where there is room for a side preview, drag its yellow line to trim the newest end. If alignment is lost, resume and scroll back slightly. For a continuous PDF, the tray menu also offers automatic downward capture.

## New in 4.0

<img src="Settings-en.png" alt="English settings for language, capture shortcut and PNG output" width="570">

| | 3.3 Beta | 4.0 Beta |
|---|---|---|
| Manual scroll, automatic downward capture, trim | Yes | Yes |
| Interface | Chinese | English and Simplified Chinese |
| Shortcut | F8 | F1–F11 or Ctrl / Alt with letters or digits |
| Backlog | Fixed thinning interval | Prefer frames with more visual change |
| Packages | ZIP | MSI and ZIP |

Right-click the tray icon and open **设置 / Settings**. Click the key field, press the new combination and save. If the key is busy, double-click the tray icon to start and press Enter to finish.

## Limits and privacy

Keep some overlap. Full-screen jumps, repeated rows, large blank areas and animations can cause gaps or duplicates. Review important results. Manual capture leaves wheel input to the original app.

Processing stays local. The selector temporarily captures the desktop. Clipboard history, sync and saved PNGs may retain data. Both packages share `%LOCALAPPDATA%\LongShotF8\settings-v4.ini`. Removing the program leaves preferences and images intact.

Above 60,000 px high or 56 million pixels, the app saves one PNG under Pictures / LongShot F8 (长截图 in Chinese) and tries to copy the file. A busy clipboard may also trigger saving. The upper bound is 180,000 px high or 180 million pixels, subject to memory.

Run `pwsh -NoProfile -File .\Build.ps1 -Test` on Windows x64 with PowerShell 7. The executable is in `bin\LongShot.exe`. Packaging downloads and verifies WiX.

[Build and contribute](CONTRIBUTING.md) · [Changelog](CHANGELOG.md) · [Report an issue](https://github.com/AKALONGOOYU/LongShot-F8/issues/new/choose) · [MIT](LICENSE)
