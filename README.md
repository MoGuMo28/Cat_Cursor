# Cat Cursor

一只会跟着光标跑、拍毛线球、打盹的桌面宠物。可以切换 8 种形象，预览 16 种动作，调整外观、速度和音效。移动端提供应用内触控互动。

## 下载与安装

请从 [GitHub Releases](https://github.com/MoGuMo28/Cat_Cursor/releases) 下载运行包。绿色 Code 菜单下的 Download ZIP 和 Releases 中的 Source code 只提供源码。

| 版本 | 下载 | 使用说明 |
|---|---|---|
| Windows x64 稳定版 | [下载稳定版 ZIP](https://github.com/MoGuMo28/Cat_Cursor/releases/latest/download/CatCursor-Windows-x64.zip) | 完整解压，双击 CatCursor.exe。需要 .NET Framework 4.8。 |
| Windows x64 预览版 | [下载旧预览版](https://github.com/MoGuMo28/Cat_Cursor/releases/download/v1.0.0/CatCursor-Windows-preview.zip) | 退出稳定版后运行 CatCursor-Next.exe，需要 WebView2。 |
| Android ARM64 实验版 | [下载 APK 压缩包](https://github.com/MoGuMo28/Cat_Cursor/releases/download/v1.0.0/CatCursor-Android-debug.zip) | 解压安装调试版 APK。仅悬浮功能需要悬浮窗权限。 |
| iOS 模拟器实验版 | [下载模拟器包](https://github.com/MoGuMo28/Cat_Cursor/releases/download/v1.0.0/CatCursor-iOS-simulator.zip) | 用 Apple 芯片 Mac 的 Xcode 模拟器运行，不能直接安装到 iPhone。 |
| macOS Apple Silicon | [构建指南](docs/preview.md) | 暂无正式发布包。 |

每版的 SHA256SUMS.txt 可用于核对下载文件。[Actions](https://github.com/MoGuMo28/Cat_Cursor/actions) 用于开发测试，临时构建有保留期限。

## 项目结构与开发入口

首次开发请在仓库根目录使用 Node.js 24 执行 `npm ci`。运行 `npm test` 检查共享代码和界面，macOS 可用 `BROWSER=webkit npm test`，浏览器安装方法见[构建与验证指南](docs/preview.md)。

| 目录 | 用途 |
|---|---|
| `apps/` | macOS 原生应用、Windows 新版和移动端实验项目 |
| `packages/` | 共享业务模块，骨骼和动画实现在 `packages/engine/runtime/` |
| `legacy/windows/` | Windows 稳定版 C# 源码、动画进程入口和构建脚本 |
| `assets/` | 原始图片、图标、字体及许可 |
| `resources/` | 宠物、动作、音效、主题、光标和道具配置 |
| `scripts/`、`tests/` | 构建工具、图集生成和自动化测试 |
| `build/`、`dist/` | 本地构建产物和前端输出，均不纳入版本控制 |

## 开发与设计文档

| 目标 | 文档 |
|---|---|
| 了解模块边界、平台职责和资源注册 | [架构与扩展](docs/architecture.md) |
| 调试动画、跟随、拍球、音效和配置 | [技术实现指南](docs/technical.md) |
| 制作角色、查看动作图集或替换素材 | [美术制作与接入手册](docs/art.md) |
| 本地运行和验证各平台 | [构建指南](docs/preview.md) · [Windows 稳定版发布](legacy/README.md) |
| 查看历史验证范围和已知问题 | [合并验证记录](docs/merge-readiness.md) · [待办事项](TODO.md) |

当前 macOS 源码支持四种光标样式。点击其他应用后系统箭头可能重现，按 Control + Option + C 可切回系统光标。下文的快捷键、图库容量和休眠帧率说明适用于 Windows C# 稳定版。

## Windows 稳定版使用说明

右键托盘图标，选择 Settings 调整速度、外观及互动。Ctrl + Alt + C 切换系统光标，退出后恢复。

无需安装 Node.js、运行 npm 或编译。请解压到可写目录，保留所有随附目录，不要直接在压缩包里启动。

v1.0.0 首次启动自动校验并解压随附的 Node.js 24.14.1 和 @napi-rs/canvas 0.1.80 到 .runtime，之后可离线启动。请保留所有 runtime-win-x64.zip 分卷。退出后可删除 .runtime，下次会自动重建。第三方许可在解压后的 NODE-LICENSE.txt 和 node_modules/@napi-rs/canvas/LICENSE。

### 从源码构建（仅开发时需要）

使用 Windows x64、.NET Framework 4.8 和安装在默认位置的 Node.js 24 x64。在项目目录的 PowerShell 中运行：

    npm.cmd ci
    .\build.ps1
    .\build\stable\CatCursor.exe

稳定版 C# 源码在 `legacy/windows/src/`，构建输出位于 build/stable，包含独立的 runtime 目录。发布时推送 vX.Y.Z 标签，GitHub Actions 会在干净环境中构建、验证并发布 Windows 稳定包和校验文件。详见 [发布说明](legacy/README.md)。

动画控制器和小猫图形来源于 [Cat cursor](https://cat-cursor-xi.vercel.app/)，作者 [bitan_builds](https://x.com/bitan_builds)。第三方素材与代码的再发布许可尚未确认。

### 桌面互动

右键托盘图标可切换宠物，拖动顶部移动菜单，点 × 关闭。Ctrl + Alt + Y 放出或收起毛线球。短按拍球，按住拖动，移动中松开可甩球。实际拖动毛线球、移动窗口、调整滑块或收到系统拖放信号时播放抓取动画。仅长按、框选或选中文字不会触发。部分应用自行实现的拖放可能无法识别。

### 光标与大小

首次启动默认关闭 Use web motion，可直接调整速度和延迟。光标默认为 Black Dot，可选 Cat Paw、System、Hidden，毛线球 Yarn ball 默认显示。已有配置会保留。100% 对应网页的默认尺寸。

按 Ctrl + 滚轮每格调整 10 个百分点，范围 40%–400%。此快捷键在桌面全局生效，启用期间优先调整宠物大小。需要浏览器等应用自行缩放时，在托盘设置的“Appearance”中关闭该快捷键。

### 动画与资源

右键托盘图标，选择 Settings 打开设置。上下两排图片可左右拖动，放得下时松手回弹，超宽时惯性循环浏览，点击切换宠物或动作。水平拖动预览中的宠物即可旋转。拖动设置侧栏的空白区域或标签可移动整个窗口。右侧「Library」可导入 PNG 静图、多张 PNG 序列、规则网格精灵图和 GIF。PNG 序列按文件名自然排序，精灵图先设列数和行数，按先行后列顺序读取。单份最多 240 帧。

点击「Apply」保存当前宠物的动作替换，点击「Reset」可撤销。图片按原始帧播放，转向仅用于内置骨骼动画。自定义文件保存在 library 目录，动作绑定保存在 settings.xml，迁移时请一并复制。

桌面和资源管理器中的文件项按下后移动超过 4 像素可触发拖动动画，松开结束。

预览和桌面按各自屏幕的刷新率调度。在 Appearance 中设置 FPS limit，0 表示自动。静止后的待机、坐下和睡眠会降至最高 30 FPS。在 Sound 中可分别开关 Walk、Run、Left paw、Right paw 和 Both paws。总开关保留音量和各项偏好。只有走路、奔跑落脚和拍爪命中时发声。

快速摇动触发 Dizzy，轻柔摇动触发 Purr。在设置窗口点击 Spin 或按 L 可旋转 4 秒，再次触发可停止。系统忙碌光标也会触发 Spin，音量键对应 Call，系统原有按键功能保留。

在托盘菜单或 Settings 的 Pets 行选择 Whale Girl，即可切换到蓝发鲸鱼连帽衫女孩。她使用独立的人形绘制，支持拖动旋转和 16 种动作。
