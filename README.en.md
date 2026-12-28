# LongShot F8

[中文](README.md) · [Downloads](https://github.com/AKALONGOOYU/LongShot-F8/releases) · [MIT](LICENSE)

Capture a chat, web page or document across multiple screens on Windows. Start at the newest message and scroll upward to keep the conversation in chronological order. The interface is in Simplified Chinese.

## Try it

1. Download the **win-x64 ZIP** under Releases. Extract it to a writable folder and run **LongShot.exe**. Look for its tray icon. This unsigned beta targets Windows 10 22H2 and Windows 11 x64 with .NET Framework 4.8.
2. Press **F8**, drag around the visible scrolling content, leave headers and input boxes outside, then move the pointer over the content. The first matched movement sets the direction. Manual mode leaves wheel input to the original app.
3. Scroll up or down, keeping some overlap. Watch the growing preview where space permits. **Space** pauses. Drag the yellow line to trim the latest end.
4. **F8** or **Enter** finishes. **Ctrl+V** pastes. **Esc** or switching windows cancels. If F8 is busy, double-click the tray icon and use Enter. Right-click for automatic downward capture or PNG saving.

## Limits and privacy

If alignment is lost, reverse slightly until capture resumes. Large jumps, motion, blank areas and repeated rows can produce gaps or duplicates. Review the result. The app works locally and takes a temporary desktop snapshot for selection. It does not upload captures. Your clipboard history, sync provider or Pictures folder may retain them.

Above 60,000 px in height or 56 million pixels, the app saves one PNG to the **长截图** subfolder under Pictures and tries to copy the file. The overall limit is 180,000 px in height or 180 million pixels. Clipboard failure may also trigger PNG saving.

## Build from source

Run `pwsh -NoProfile -File .\Build.ps1 -Test` on Windows x64. The output is `bin\LongShot.exe`. No NuGet dependencies. See [CONTRIBUTING](CONTRIBUTING.md) for tests and [CHANGELOG](CHANGELOG.md) for release notes.
