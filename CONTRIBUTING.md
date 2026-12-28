# 参与开发

1. 从 main 创建短分支，每次提交集中解决一个问题。保留手动模式不拦截滚轮的行为。
2. 使用 PowerShell 7 运行 `pwsh -NoProfile -File .\Build.ps1 -Test`。这组测试只用合成画面，适合持续集成。
3. 若修改界面或快捷键，在交互桌面运行 `pwsh -NoProfile -File .\Build.ps1 -DesktopTest`，再用无敏感内容的长页面手测启动、取消、两个方向和裁切。
4. 提交 PR 时描述复现步骤、预期和实测。请勿附上真实对话、公司文件、本机路径、日志、凭据或签名材料。

## 维护者发布流程

先确认版本号、CHANGELOG、测试结果与最新提交，使用 `v` 开头的版本标签。标签构建通过后，下载 Windows 运行包，确认 ZIP 内含程序、说明和 MIT 许可，核对 SHA256SUMS.txt，再在 GitHub Releases 标记为预发行版。禁止把整个本地安装目录加入仓库。

## Code map

- LongShot.cs — tray, hotkeys, capture queue, export.
- Joiner.cs — frame alignment, composition, streaming PNG.
- Overlay.cs — selection, live preview and trimming.
- Checks.cs, Regression.cs and Test.cs — synthetic cases and optional desktop check.
