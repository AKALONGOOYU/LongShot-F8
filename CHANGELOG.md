# LongShot F8

## v4.0.0-beta.1

## LongShot F8 4.0 Beta · Windows x64

**安装版** 选择 `setup.msi`，安装后从开始菜单启动。**便携版** 选择 `portable.zip`，解压运行 LongShot.exe。两者使用同一程序。先在托盘退出旧版。

- 右键托盘图标打开“设置 / Settings”，可切换简体中文与英文、修改快捷键、设置 PNG 保存。
- 默认 F8 框选正文，滚动后再按 F8 复制。空格暂停，Esc 放弃。
- 改进快速滚动时的帧保留策略和局部动画识别。重复内容、动态页面、超过一屏的跳动仍可能导致误拼，请核对接缝。

**English** · Install the per-user MSI or extract the portable ZIP. Exit any earlier instance. Open Settings from the tray to change language, shortcut or PNG output. Press F8, select, scroll, then press F8 again to copy. Keep some overlap and inspect seams.

Windows 10 22H2 / 11 x64 · .NET Framework 4.8 · MIT · 未签名 / unsigned · See SHA256SUMS.txt.

## v3.3.0-beta.1

首次公开测试版，适用于 Windows x64。版本号沿用本地开发历史。

- 手动滚动时独立采样，队列积压时保留前后画面并减少中间冗余帧。
- 上翻聊天记录时，黄线从顶部裁切，保留起点。普通位图和流式 PNG 使用相同的裁切规则。
- 热键冲突时仍可双击托盘图标启动。发现末段没有接上时可继续找回画面，或只完成已接好的部分。
- 增加双向滚动、重复画面、固定栏、队列积压、裁切和 PNG 解码测试。

已知限制包括大幅跳滚、动态内容和同一画面中多个滚动区域。中文界面，未签名。

First public Windows x64 beta. Preserves overlap under load, fixes upward trimming, adds tray fallback for busy hotkeys and tests both bitmap and streamed PNG output. Rapid jumps and changing content may still break stitching.
