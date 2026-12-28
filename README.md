<p align="center"><img src="Logo.png" width="86" alt="LongShot F8"></p>
<h1 align="center">LongShot F8</h1>
<p align="center">
<a href="https://github.com/AKALONGOOYU/LongShot-F8/actions/workflows/windows.yml"><img alt="Windows build and tests" src="https://github.com/AKALONGOOYU/LongShot-F8/actions/workflows/windows.yml/badge.svg?branch=main"></a>
<a href="https://github.com/AKALONGOOYU/LongShot-F8/releases/tag/v4.0.0-beta.1"><img alt="4.0 Beta" src="https://img.shields.io/badge/version-4.0_beta-087E71"></a>
<img alt="Windows x64" src="https://img.shields.io/badge/Windows-x64-1464B3">
<a href="LICENSE"><img alt="MIT License" src="https://img.shields.io/badge/license-MIT-33475B"></a>
</p>
<p align="center"><b>滚动截取聊天记录、网页和文档。上翻历史消息，长图仍按阅读顺序排列。</b></p>
<p align="center"><a href="https://github.com/AKALONGOOYU/LongShot-F8/releases/download/v4.0.0-beta.1/LongShot-F8-v4.0.0-beta.1-win-x64-setup.msi"><b>下载安装版 MSI</b></a>　·　<a href="https://github.com/AKALONGOOYU/LongShot-F8/releases/download/v4.0.0-beta.1/LongShot-F8-v4.0.0-beta.1-win-x64-portable.zip"><b>下载便携版 ZIP</b></a>　·　<a href="README.en.md">English</a>　·　<a href="https://github.com/AKALONGOOYU/LongShot-F8/releases/tag/v4.0.0-beta.1">发行说明</a></p>

![F8 框选正文，滚动时右侧预览不断加长，再按 F8 复制](Demo.gif)

<sub>演示使用合成对话和实际拼接引擎。界面为操作示意，实际速度取决于页面和电脑。</sub>

## 选哪个版本？

| | [安装版 MSI](https://github.com/AKALONGOOYU/LongShot-F8/releases/download/v4.0.0-beta.1/LongShot-F8-v4.0.0-beta.1-win-x64-setup.msi) | [便携版 ZIP](https://github.com/AKALONGOOYU/LongShot-F8/releases/download/v4.0.0-beta.1/LongShot-F8-v4.0.0-beta.1-win-x64-portable.zip) |
|---|---|---|
| 适合 | 经常在这台电脑上使用 | 想先试用或自行管理文件 |
| 启动 | 安装后从开始菜单打开 LongShot F8 | 解压后运行 LongShot.exe |
| 移除 | Windows 设置 → 应用 → 已安装的应用 | 从托盘退出后移除解压目录 |
| 功能 | 中英双语、自定义热键、双向长截图 | 同一程序，功能一致 |

支持 Windows 10 22H2 / 11 x64 和 .NET Framework 4.8。两个版本均未签名，均不自行添加开机启动。启动前请先从托盘退出旧版，同一时间只能运行一个实例。[校验文件](https://github.com/AKALONGOOYU/LongShot-F8/releases/download/v4.0.0-beta.1/SHA256SUMS.txt) · [旧版本](https://github.com/AKALONGOOYU/LongShot-F8/releases)

## 三步截长图

1. **框选**　按 `F8`，拖框覆盖整块可见正文。避开吸顶标题、侧栏、输入框和滚动条。
2. **滚动**　鼠标放回正文，向上或向下滚。第一次有效移动决定方向。屏幕边缘有足够空间时会显示缩略图。
3. **完成**　等预览跟上后再按 `F8` 或回车，按 `Ctrl + V` 粘贴。按 `Esc` 或切换窗口会取消。

| 场景 | 推荐操作 |
|---|---|
| 想截刚刚结束的一段对话 | 停在最新消息，框选后向上翻。输出按从早到晚排列。 |
| 想截整页 PDF | 使用连续滚动视图。定位到起点，再右键托盘图标，选“自动向下截取”。 |
| 滚过目标位置 | 按空格暂停，在侧边预览拖动黄线。上翻时保留下方，下滚时保留上方。 |
| 提示未接上 | 往反方向退一点，找回重叠内容。若已暂停，先点“继续”。 |
| 快捷键冲突 | 双击托盘图标开始，回车完成。右键打开“设置 / Settings”换键。 |

## 4.0 有什么变化？

<img src="Settings-zh.png" alt="中文设置窗口，包含界面语言、快捷键和 PNG 保存选项" width="570">

| 功能 | 3.3 Beta | 4.0 Beta |
|---|---|---|
| 手动上下滚动、自动向下、裁切 | 支持 | 支持 |
| 界面语言 | 中文 | 简体中文 / English |
| 快捷键 | 固定 F8 | F1–F11 或 Ctrl / Alt 搭配字母、数字 |
| 帧积压处理 | 按固定间隔减少中间帧 | 优先保留画面变化较大的帧 |
| 分发 | ZIP | MSI + ZIP，分别校验 |

## 常见问题

**为什么偶尔少了一段？** 页面跳过了一整屏时，中间的像素可能根本没显示过。请保留重叠。重复表格、大段空白、浮动控件、视频和正在生成的回答仍可能误拼，重要记录请逐段核对。

**图片存在哪里？** 默认复制。可在设置中启用同时保存 PNG。超过 60,000 像素高或 5,600 万总像素的长图会保存为单个 PNG 并尝试复制文件。剪贴板忙时也会尝试保存。目录是系统图片下的“长截图”，英文界面为 LongShot F8。单张上限为 180,000 像素高或 1.8 亿总像素，先达到者生效，实际还受可用内存限制。

**会上传屏幕吗？** 应用在本机处理画面，无账号和上传接口。框选时会临时截取桌面。系统剪贴板历史、同步服务和图片目录可能保留结果。安装版和便携版共用 `%LOCALAPPDATA%\LongShotF8\settings-v4.ini`。卸载保留个人设置和图片。

## 从源码构建

在 Windows x64 上使用 PowerShell 7。

```powershell
pwsh -NoProfile -File .\Build.ps1 -Test
```

输出位于 `bin\LongShot.exe`。构建应用无需 NuGet。制作 MSI 时另行下载并校验 WiX 工具包。

[贡献与发布指南](CONTRIBUTING.md) · [更新记录](CHANGELOG.md) · [反馈问题](https://github.com/AKALONGOOYU/LongShot-F8/issues/new/choose) · [MIT 许可](LICENSE)
