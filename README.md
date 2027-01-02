<p align="center">
  <img src="docs/app-icon.png" width="88" height="88" alt="ColorPicker icon" />
</p>

<h1 align="center">ColorPicker</h1>

<p align="center">
  <strong>一吸取色，恰到好处。</strong><br/>
  <em>Pick the color, effortlessly.</em>
</p>

<p align="center">
  <a href="https://github.com/BlueCat-TY/ColorPicker/releases"><img src="https://img.shields.io/github/v/release/BlueCat-TY/ColorPicker?style=flat-square&color=16A34A" alt="Release" /></a>
  <img src="https://img.shields.io/badge/Platform-Windows%2010%2F11%20x64-18181B?style=flat-square" alt="Platform" />
  <img src="https://img.shields.io/badge/.NET-10%20%7C%20WPF-512BD4?style=flat-square" alt="Tech Stack" />
  <a href="LICENSE"><img src="https://img.shields.io/badge/License-GPL--3.0-3F3F46?style=flat-square" alt="License" /></a>
</p>

---

常见的屏幕取色工具要么臃肿，要么只给一个色值就匆匆退场。做 **ColorPicker（颜色选取器）** 的初衷很简单：想要一个像系统小工具一样轻、像微信设置页一样清爽顺手的 Windows 取色器，按一下快捷键就能取色、看色阶、复制各种格式。

基于 **.NET 10 + WPF** 原生开发，无 Electron / WebView 依赖，单文件发布、常驻托盘低占用；界面背景与按钮强调色会随当前颜色柔和渐变，让每一次取色都有一点愉悦的视觉反馈。

<p align="center">
  <img src="docs/screenshots/cover.png" alt="ColorPicker Cover" width="100%" />
</p>

## 预览

| 主界面（浅色） | 主界面（深色） |
| :---: | :---: |
| <img src="docs/screenshots/main-light.png" width="215" alt="主界面浅色" /> | <img src="docs/screenshots/main-dark.png" width="215" alt="主界面深色" /> |
| **通用设置（浅色）** | **通用设置（深色）** |
| <img src="docs/screenshots/settings-light.png" width="440" alt="通用设置浅色" /> | <img src="docs/screenshots/settings-dark.png" width="440" alt="通用设置深色" /> |
| **快捷键设置** | **数据存储（历史颜色与主页格式）** |
| <img src="docs/screenshots/settings-shortcuts.png" width="440" alt="快捷键设置" /> | <img src="docs/screenshots/settings-storage.png" width="440" alt="数据存储设置" /> |
| **关于页面** | **多语言界面（English）** |
| <img src="docs/screenshots/settings-about.png" width="440" alt="关于页面" /> | <img src="docs/screenshots/settings-en.png" width="440" alt="English 设置页" /> |

## 特性

### 核心功能

- **全局吸管取色**：默认 `Ctrl + Shift + X` 全局唤起，程序在后台或缩到托盘也能直接取色；冻结多显示器画面，提供放大镜、十字准星与滚轮缩放（1×–3×，步进 0.25×），支持方向键逐像素微调。
- **20 档感知均匀色阶**：基于 OKLCH 生成更暗与更亮的连续 20 档色阶，基准档位随当前颜色明度自动定位，小三角标记初始吸取的基准色，拖动即可挑到理想深浅。
- **当前颜色直接编辑**：HEX 输入框支持回车与失焦提交、`Esc` 还原，内容未变化时不会重复写入历史。
- **主页展示颜色格式自定义**：默认展示 HEX、RGB、HSL，可在「设置 > 数据存储」中从 HEX、RGB、HSL、HSB、HWB、CMYK、OKLCH 及扩展格式标签中任选 3 种展示；一键复制并显示绿色对勾反馈（约 1.2 秒恢复）。
- **历史颜色**：最多自动去重保存 11 条并置顶最新颜色，支持点击色块快速回选与一键清空。

### 界面与原生体验

- **仿微信双栏独立设置窗口**：620×490 紧凑独立窗口（`SettingsWindow`），左侧整行选中菜单分为 **通用 / 快捷键 / 数据存储 / 关于**；仅按住标题栏可拖动，支持最小化与关闭，切换时与主窗口保持水平中心对齐、不抖动。
- **通用**：「界面与显示」中切换浅色 / 深色 / 跟随系统外观、界面语言与主题色；「功能」分组集中管理开机自启、静默启动与关闭最小化。
- **快捷键**：独立菜单管理吸管取色全局快捷键，点击按钮即可录制新组合键（按 `Esc` 或点击外部取消录制）。
- **数据存储**：顶部展示历史颜色条数与方形只读色块（不抢占当前色），下方卡片式管理主页展示颜色格式（已选计数，重置为紧凑默认按钮，保存按钮使用主题色背景且无边框，悬停时背景加深）。
- **关于**：版本信息与「检查更新」（跳转 Releases）、「查看帮助」（打开项目说明），底部提供字体许可、图标许可、源代码与意见反馈入口及版权信息。
- **多语言可扩展**：内置简体中文、繁體中文、English；界面文案保存在 exe 同目录 `Config\Language\*.json` 中可直接修改，新增带 `"LanguageName"` 字段的 JSON 文件会自动出现在语言下拉框中，缺失条目自动回退。
- **桌面集成与单实例**：支持窗口置顶、开机自启（`--startup`）、独立静默启动与关闭最小化到托盘（静默启动与关闭最小化互不影响）；重复双击 exe 只会激活已有窗口，不会重复启动进程。

## 下载与安装

前往 [Releases](https://github.com/BlueCat-TY/ColorPicker/releases/latest) 下载对应压缩包（x64 单文件，解压即用）：

| 文件 | 大小参考 | 运行要求 | 对应源码 |
| --- | :---: | --- | --- |
| [`ColorPicker-1.0.3-win-x64.zip`](https://github.com/BlueCat-TY/ColorPicker/releases/download/v1.0.3/ColorPicker-1.0.3-win-x64.zip) | 约 0.32 MB | 需已安装 .NET 10 Desktop Runtime x64 | [v1.0.3](https://github.com/BlueCat-TY/ColorPicker/tree/v1.0.3) |
| [`ColorPicker-1.0.3-win-x64-self-contained.zip`](https://github.com/BlueCat-TY/ColorPicker/releases/download/v1.0.3/ColorPicker-1.0.3-win-x64-self-contained.zip) | 约 66.84 MB | 自带 .NET 10 运行时，无需额外安装 | [v1.0.3](https://github.com/BlueCat-TY/ColorPicker/tree/v1.0.3) |

使用步骤：

1. 下载并解压压缩包，双击运行 `ColorPicker.exe`（请放在有写入权限的目录中）。
2. 首次启动会在 exe 同目录生成 `Config\settings.json` 与 `Config\Language\zh-CN.json`、`zh-TW.json`、`en.json`。
3. 开启「关闭最小化」后，关闭主窗口会隐藏到系统托盘，可通过托盘图标恢复或右键退出。

## 快捷键与操作

全局快捷键、开机自启与静默启动均可在设置中自定义。下表以默认键位为例：

| 快捷键 / 操作 | 功能 |
| :--- | :--- |
| `Ctrl + Shift + X`（可在「设置 > 快捷键」修改） | 全局唤起屏幕吸管取色（支持托盘驻留时触发） |
| `鼠标左键` / `Enter` / `Space` | 确认当前取色并返回主界面 |
| `鼠标右键` / `Esc` | 取消取色 |
| `↑ ↓ ← →` / `Shift + 方向键` | 采样点 1px 微调 / 10px 粗调（大幅移动鼠标自动恢复跟随） |
| `鼠标滚轮` | 在 1×–3× 间缩放放大镜（步进 0.25×，默认 1×） |
| 点击历史颜色色块 | 将历史颜色设为当前颜色 |
| 点击格式行右侧复制按钮 | 复制对应格式色值到剪贴板 |

## 数据与隐私

- 所有配置与颜色历史仅保存在本机，不上传任何网络服务（「检查更新」「查看帮助」等按钮仅在你主动点击时用浏览器打开 GitHub 页面）。
- `Config\settings.json` 保存外观主题、语言、历史颜色、主页展示格式与自定义标签，以及「静默启动 / 关闭最小化」开关；不保存当前颜色、色阶选中档位与开机自启状态。
- 吸管快捷键保存在注册表 `HKEY_CURRENT_USER\Software\ColorPicker`，开机自启注册在 `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run`。

## 开发与构建

环境要求：

- Windows 10 / 11 x64
- .NET 10 SDK（版本约束见 `global.json`）

常用命令：

```powershell
dotnet restore ColorPicker.sln
dotnet build ColorPicker.sln -c Release
dotnet test ColorPicker.sln -c Release --no-build
dotnet run --project src\ColorPicker.App\ColorPicker.App.csproj
```

发布单文件压缩包：

```powershell
.\scripts\publish.ps1                              # 同时生成框架依赖版与自包含版
.\scripts\publish.ps1 -Variant FrameworkDependent  # 只生成依赖系统运行时版
.\scripts\publish.ps1 -Variant SelfContained       # 只生成自包含版
```

构建产物位于 `artifacts/packages/`。发布脚本默认会备份并清理本机旧版快捷键与自启状态，按全新状态打包；需要保留本机状态时加 `-KeepLocalState`。

当前自动化测试基线：**112 通过、1 跳过、0 失败**（跳过项为既有 `LayoutTests` DPI 布局检查）。

### 工程结构

```text
src/ColorPicker.App/
  Views/       主窗口（MainWindow）、独立设置窗口（SettingsWindow / SettingsView）、取色覆盖层
  Controls/    色阶（ShadeRail）、历史颜色条（HistoryStrip）、图标按钮等可复用控件
  Services/    颜色格式化、主题与动态配色、多语言、设置与快捷键、屏幕抓取、托盘等
  Models/      颜色状态、颜色格式目录与设置模型
  Themes/      浅色 / 深色主题与控件样式
  Assets/      JetBrains Mono 字体、Lucide 图标、应用图标与许可文本
tests/ColorPicker.App.Tests/   xUnit 自动化测试
scripts/publish.ps1           Windows x64 发布入口
docs/screenshots/             README 展示截图
```

## 项目文档

- [使用说明](outputs/颜色选取器-使用说明.md)
- [二次开发交接文档](outputs/颜色选取器-交接文档.md)
- [第 5 阶段验收记录](outputs/颜色选取器-第5阶段验收记录.md)

## 致谢

- 界面数值字体：[JetBrains Mono](https://www.jetbrains.com/lp/mono/)（OFL-1.1，许可全文已内嵌于程序「设置 > 关于 > 字体许可」）
- 界面图标：[Lucide](https://lucide.dev/)（ISC License，许可全文已内嵌于程序「设置 > 关于 > 图标许可」）
- 应用图标：由 `scripts/New-AppIcon.ps1` 生成，正圆扁平调色盘配 5 色颜料点

## License

本项目基于 [GNU General Public License v3.0（GPL-3.0）](LICENSE) 开源。
