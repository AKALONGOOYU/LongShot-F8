# Build, test and publish · 开发与发布

## 本地开发

使用 Windows 10 22H2 或 Windows 11 x64、.NET Framework 4.8 和 PowerShell 7。请在独立分支修改，并附上复现步骤及测试结果。反馈时请使用虚构消息和合成样张，避免分享私聊、客户文件或凭据。

| PowerShell 命令 | 用途 |
|---|---|
| `./Build.ps1 -Test` | 编译并检查合成对话、队列、裁边、语言与快捷键设置 |
| `./Build.ps1 -DesktopTest` | 另用临时窗口测试桌面采样，需本地交互桌面 |
| `./Showcase.ps1` | 用 System.Drawing 和 FFmpeg 生成图标、设置图及演示 GIF |
| `./Package.ps1` | 测试、制作 MSI 与 ZIP，解包比对主程序，写入 SHA256SUMS.txt |

应用构建无需联网。打包会下载固定版本的 WiX 3.14.1 工具并核对 SHA-256。工具缓存在 bin 目录。安装包只为当前用户部署，MSI 行政提取用于检查载荷，不会把应用安装到测试机器。发布前仍建议在干净 Windows 虚拟机检查安装、升级、卸载和原有截图的保留。

## 发布测试版

1. 更新 LongShot.cs 中的版本、首页下载链接、CHANGELOG.md 和 ReleaseNotes.md。MSI 的第三段版本用补丁号乘 100 后加 beta 序号，正式版序号为 99。
2. main 和拉取请求会运行 Windows build and tests。等待主分支通过，核实两份安装载荷。
3. 从 Actions 选择 Prepare beta release，点 Run workflow，使用 main。流程编译和验证当前提交，并创建带两个包、说明和 SHA256SUMS.txt 的预发行草稿。
4. 核对标签、目标提交、说明和附件，再由维护者在 Releases 发布。已有标签请勿覆盖。公开后重新下载并验证两个文件的 SHA-256。

## Code map

- LongShot.cs coordinates hotkeys, frame sampling and export. Keep manual mode independent of wheel injection.
- Preferences.cs owns per-user settings, localization helpers and shortcut validation.
- Overlay.cs draws the selector, preview and crop controls.
- Joiner.cs matches frames and assembles bitmap or streamed PNG output.
- Regression.cs, Checks.cs and Test.cs cover synthetic frames and the optional interactive check.
- Installer.wxs and Package.ps1 package the same executable for both download options.

Run `pwsh -NoProfile -File ./Build.ps1 -Test` before a pull request. Use synthetic examples only. The manual beta workflow creates a draft for a maintainer to review.
