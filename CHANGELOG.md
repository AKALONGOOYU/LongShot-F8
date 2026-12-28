# LongShot F8

## v3.3.0-beta.1

首次公开测试版，适用于 Windows x64。版本号沿用本地开发历史。

- 手动滚动时独立采样，队列积压时保留前后画面并减少中间冗余帧。
- 上翻聊天记录时，黄线从顶部裁切，保留起点。普通位图和流式 PNG 使用相同的裁切规则。
- 热键冲突时仍可双击托盘图标启动。发现末段没有接上时可继续找回画面，或只完成已接好的部分。
- 增加双向滚动、重复画面、固定栏、队列积压、裁切和 PNG 解码测试。

已知限制包括大幅跳滚、动态内容和同一画面中多个滚动区域。中文界面，未签名。

First public Windows x64 beta. Preserves overlap under load, fixes upward trimming, adds tray fallback for busy hotkeys and tests both bitmap and streamed PNG output. Rapid jumps and changing content may still break stitching.
