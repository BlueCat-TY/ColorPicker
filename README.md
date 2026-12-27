# 颜色选取器 · ColorPicker

Windows 10 / 11 x64 桌面屏幕取色工具，采用 WPF 编写，默认单文件发布，解压即可运行。

<p align="center">
  <img src="docs/app-icon.png" width="128" alt="颜色选取器图标" />
</p>

<p align="center">
  <a href="#界面预览">界面预览</a> ·
  <a href="#功能特性">功能特性</a> ·
  <a href="#下载与安装">下载与安装</a> ·
  <a href="#从源码构建">从源码构建</a>
</p>

## 界面预览

<table align="center" width="100%">
  <tr>
    <th width="50%"><div align="center">主界面 · 浅色</div></th>
    <th width="50%"><div align="center">主界面 · 深色</div></th>
  </tr>
  <tr>
    <td width="50%" align="center"><img src="docs/screenshots/main-light.png" width="190" alt="主界面 · 浅色"></td>
    <td width="50%" align="center"><img src="docs/screenshots/main-dark.png" width="190" alt="主界面 · 深色"></td>
  </tr>
</table>

<table align="center" width="100%">
  <tr>
    <th width="50%"><div align="center">设置页 · 浅色</div></th>
    <th width="50%"><div align="center">设置页 · 深色</div></th>
  </tr>
  <tr>
    <td width="50%" align="center"><img src="docs/screenshots/settings-light.png" width="190" alt="设置页 · 浅色"></td>
    <td width="50%" align="center"><img src="docs/screenshots/settings-dark.png" width="190" alt="设置页 · 深色"></td>
  </tr>
</table>

<table align="center" width="100%">
  <tr>
    <th width="50%"><div align="center">设置页 · 繁體中文</div></th>
    <th width="50%"><div align="center">设置页 · English</div></th>
  </tr>
  <tr>
    <td width="50%" align="center"><img src="docs/screenshots/settings-zh-TW.png" width="190" alt="设置页 · 繁體中文"></td>
    <td width="50%" align="center"><img src="docs/screenshots/settings-en.png" width="190" alt="设置页 · English"></td>
  </tr>
</table>

<table align="center" width="100%">
  <tr>
    <th width="50%"><div align="center">主页展示颜色格式 · 设置</div></th>
    <th width="50%"><div align="center">主页展示颜色格式 · 主界面</div></th>
  </tr>
  <tr>
    <td width="50%" align="center"><img src="docs/screenshots/settings-home-formats.png" width="190" alt="自定义主页展示颜色格式 · 设置"></td>
    <td width="50%" align="center"><img src="docs/screenshots/main-home-formats.png" width="190" alt="自定义主页展示颜色格式 · 主界面"></td>
  </tr>
</table>

<table align="center" width="100%">
  <tr>
    <th width="50%"><div align="center">取色预览 · 1×</div></th>
    <th width="50%"><div align="center">取色预览 · 2.5×</div></th>
  </tr>
  <tr>
    <td width="50%" align="center"><img src="docs/screenshots/capture-1x.png" width="190" alt="取色预览 · 1×"></td>
    <td width="50%" align="center"><img src="docs/screenshots/capture-2.5x.png" width="190" alt="取色预览 · 2.5×"></td>
  </tr>
</table>

<table align="center" width="100%">
  <tr>
    <th width="50%"><div align="center">窗口置顶</div></th>
    <th width="50%"><div align="center">基准色：小三角代表吸取的初始颜色</div></th>
  </tr>
  <tr>
    <td width="50%" align="center"><img src="docs/screenshots/window-pinned.png" width="190" alt="窗口置顶"></td>
    <td width="50%" align="center"><img src="docs/screenshots/shade-base-marker.png" width="190" alt="小三角基准色"></td>
  </tr>
</table>

## 功能特性

- **屏幕吸管取色**：多显示器冻结画面、放大镜、十字准星、滚轮缩放、方向键逐像素微调，支持确认与取消。
- **20 档感知均匀色阶**：使用 OKLCH 生成更暗和更亮的连续变化，基准档位会根据当前颜色明度自动定位，极端浅色或深色不会再出现一半重复色块。
- **当前颜色编辑**：HEX 输入框支持回车、失焦提交，`Esc` 还原；内容未改变时不会新增历史记录。
- **可自定义颜色格式卡片**：主页默认展示 HEX、RGB、HSL，可在设置页最多勾选 3 种常见格式，也支持新增、删除自定义格式标签；一键复制，复制成功后显示绿色对勾反馈，约 1.2 秒恢复。
- **历史颜色**：最多保存 11 条，自动去重置顶，支持点击回选和清空。
- **主题切换**：浅色、深色、跟随系统三种模式，界面背景和强调色会随当前颜色动态调整。
- **多语言**：内置简体中文、繁體中文、English 三种语言，可在设置页下拉框切换；语言文本位于 exe 同目录 `Config\Language` 下的 JSON 文件中，可直接编辑。新增任意 `*.json`（包含 `"LanguageName"` 字段作为下拉显示名）后重新打开设置页或展开下拉框即可自动出现在语言选项中，缺失条目优先回退到对应内置文本，未知语言回退到内置简体中文。
- **全局快捷键**：默认 `Ctrl + Shift + X`，程序不在前台或缩到托盘时也能直接启动取色；设置页支持录制和更换组合键。
- **桌面集成**：窗口置顶、开机自启、关闭时最小化到托盘；从托盘恢复窗口或取色成功后都会自动回到主页面。开机自启与关闭时最小化到托盘同时开启时，随系统登录会静默启动到托盘，不弹出主窗口。
- **单实例运行**：重复双击 exe 不会启动第二个进程，而是直接激活已运行的窗口（最小化或缩到托盘时也会恢复显示）。
- **轻量发布**：发布目录和压缩包内只有单个 `ColorPicker.exe`，`Config` 配置在首次运行时自动生成。

## 下载与安装

在 GitHub 仓库的 [**Releases**](https://github.com/BlueCat-TY/ColorPicker/releases/latest) 页面选择需要的版本，或直接点击下方链接下载：

| 文件 | 大小参考 | 运行要求 | 对应源码 |
| --- | --- | --- | --- |
| [`ColorPicker-1.0.1-win-x64.zip`](https://github.com/BlueCat-TY/ColorPicker/releases/download/v1.0.1/ColorPicker-1.0.1-win-x64.zip) | 约 0.31 MB | 需要已安装 .NET 10 Desktop Runtime x64 | [v1.0.1 源码](https://github.com/BlueCat-TY/ColorPicker/tree/v1.0.1) |
| [`ColorPicker-1.0.1-win-x64-self-contained.zip`](https://github.com/BlueCat-TY/ColorPicker/releases/download/v1.0.1/ColorPicker-1.0.1-win-x64-self-contained.zip) | 约 66.83 MB | 自带 .NET 10 运行时，无需额外安装，解压即用 | [v1.0.1 源码](https://github.com/BlueCat-TY/ColorPicker/tree/v1.0.1) |

使用步骤：

1. 下载并解压压缩包。
2. 双击运行 `ColorPicker.exe`。
3. 首次启动会在 exe 同目录生成 `Config\settings.json` 以及 `Config\Language\zh-CN.json`、`zh-TW.json`、`en.json` 三个语言文件，之后启动直接读取。
4. 如果开启了“关闭时最小化到托盘”，关闭窗口后可从托盘图标恢复或退出。

> 程序会把配置写在 exe 同目录的 `Config` 文件夹中，请将程序放在有写入权限的目录中，避免只读目录导致设置无法保存。

## 快捷键与取色操作

取色模式：

| 操作 | 作用 |
| --- | --- |
| 鼠标左键 | 确认当前取色 |
| 鼠标右键按下后松开 | 取消取色 |
| `Esc` | 取消取色 |
| `Enter` 或 `Space` | 确认当前取色 |
| 方向键 | 以 1 像素微调采样点 |
| `Shift` + 方向键 | 以 10 像素粗调采样点 |
| 鼠标滚轮 | 在 1× 到 3× 之间缩放放大镜（默认 1×），步进 0.25× |

键盘微调后再次大幅移动鼠标（水平或垂直超过 12 像素），会自动退出键盘锁定并重新跟随鼠标。

主页与系统：

- 默认全局吸管快捷键：`Ctrl + Shift + X`
- 设置页“吸管取色快捷键”可录制新的组合键，内容为 `Esc` 或点击按钮外可取消录制
- 设置页“开机自启”使用当前用户启动项（命令行带 `--startup` 参数）；与“关闭时最小化到托盘”同时开启时，登录后静默驻留托盘，手动双击 exe 仍正常显示窗口
- 设置页“关闭时最小化到托盘”可控制关闭窗口时隐藏到系统托盘

## 数据与隐私

- 所有配置和颜色历史仅保存在本机，不会上传到网络。
- 发布包不包含历史记录和预置 `settings.json`，首次运行才生成默认配置。
- `Config\settings.json` 保存主题、语言、历史颜色和关闭时最小化到托盘开关，不保存当前颜色与色阶选中档位。
- `Config\Language` 下的 `zh-CN.json`、`zh-TW.json`、`en.json` 为界面文本配置，可自行修改译文；缺少的条目会自动回退到内置文本。新增其他语言文件（如 `ja.json`，内含 `"LanguageName": "日本語"`）会自动加载到语言下拉选项中。
- 吸管快捷键和开机自启状态保存在当前用户注册表：`HKEY_CURRENT_USER\Software\ColorPicker` 与启动项 `Run\ColorPicker`。

## 从源码构建

环境要求：

- Windows 10 / 11 x64
- .NET 10 SDK（SDK 版本约束见 `global.json`）

常用命令：

```powershell
dotnet restore ColorPicker.sln
dotnet build ColorPicker.sln -c Release
dotnet test ColorPicker.sln -c Release --no-build
dotnet run --project src\ColorPicker.App\ColorPicker.App.csproj
```

发布两个版本：

```powershell
.\scripts\publish.ps1                              # 同时生成框架依赖版与自包含版
.\scripts\publish.ps1 -Variant FrameworkDependent  # 只生成依赖系统运行时版
.\scripts\publish.ps1 -Variant SelfContained       # 只生成自包含版
```

发布脚本默认会清理本机旧版快捷键与自启状态，并按全新状态生成压缩包；需要保留本机状态时加 `-KeepLocalState`。

当前自动化测试基线：**103 通过、1 跳过、0 失败**（跳过项为既有 `LayoutTests` DPI 布局检查）。

## 工程结构

```text
src/ColorPicker.App/
  Views/       主窗口、设置页、取色覆盖层
  Controls/    色阶、历史颜色条、图标按钮等可复用控件
  Services/    颜色解析、主题、设置、全局快捷键、屏幕抓取等
  Models/      颜色状态与设置模型
  Themes/      浅色 / 深色主题与控件样式
  Assets/      JetBrains Mono 字体、Lucide 图标、应用图标与许可文本
tests/ColorPicker.App.Tests/   xUnit 自动化测试
scripts/publish.ps1           Windows x64 发布入口
scripts/New-AppIcon.ps1       应用图标生成脚本
docs/screenshots/             README 展示截图（主界面、设置页、取色预览、置顶与基准标记）
outputs/                      使用说明、交接文档、阶段验收记录
```

技术栈：**.NET 10 + WPF + WinForms NotifyIcon + GDI 屏幕抓取**，无第三方 UI 框架；界面数值字体使用内嵌的 JetBrains Mono，图标来自 Lucide，均可在程序“设置 > 友情链接”中查看许可文本。

## 项目文档

- [使用说明](outputs/颜色选取器-使用说明.md)
- [二次开发交接文档](outputs/颜色选取器-交接文档.md)
- [第 5 阶段验收记录](outputs/颜色选取器-第5阶段验收记录.md)

## 第三方资源

- **JetBrains Mono**：界面数值字体，许可全文已内嵌在程序中
- **Lucide**：界面图标，许可全文已内嵌在程序中

应用图标由 `scripts/New-AppIcon.ps1` 生成：正圆扁平化调色盘，使用红、橙、蓝、绿、紫 5 个颜料点，无画笔、无渐变和阴影。

## 许可证

本项目采用 [GNU General Public License v3.0（GPL-3.0）](LICENSE) 开源。
