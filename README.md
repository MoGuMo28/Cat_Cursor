# Cat Cursor Next · cross-platform

[Windows x64 预览版](app/CatCursor-Windows-x64.zip) · [构建和测试说明](app/README.md)

新版位于 app 目录。请先退出旧版，再解压运行 CatCursor-Next.exe。两个版本各自保存设置。Mac 和移动端仍需构建与实机验证。

---

# Cat_Cursor

Windows 桌面跟随小猫。右键托盘图标，选择 Settings 调整速度、外观及互动。Ctrl + Alt + C 切换系统光标，退出后恢复。

## 直接运行（Windows x64）

[下载 ZIP](https://github.com/MoGuMo28/Cat_Cursor/archive/refs/heads/main.zip) 并完整解压，或使用 Git 克隆仓库。双击根目录的 **CatCursor.exe** 即可，无需安装 Node.js、运行 npm 或编译。需要 .NET Framework 4.8。请放在可写目录，保留 assets 和 src，不要直接在压缩包里启动。

首次启动自动校验并解压随附的 Node.js 24.14.1 和 @napi-rs/canvas 0.1.80 到 .runtime，之后可离线启动。请保留所有 runtime-win-x64.zip 分卷。退出后可删除 .runtime，下次会自动重建。第三方许可在解压后的 NODE-LICENSE.txt 和 node_modules/@napi-rs/canvas/LICENSE。

## 从源码构建（仅开发时需要）

使用 Windows x64、.NET Framework 4.8 和安装在默认位置的 Node.js 24 x64。在项目目录的 PowerShell 中运行：

    npm.cmd ci
    .\build.ps1
    .\CatCursor.exe

源码在 src 目录，托盘图标在 assets 目录。运行时需要保留 src/animate.js、src/rig.js、src/whaleGirl.js、src/whaleHead.js 和 assets 中的运行包。首次运行自动生成 settings.xml。

动画控制器和小猫图形来源于 [Cat cursor](https://cat-cursor-xi.vercel.app/)，作者 [bitan_builds](https://x.com/bitan_builds)。第三方素材与代码的再发布许可尚未确认。

## 桌面互动

右键托盘图标可切换宠物，拖动顶部移动菜单，点 × 关闭。Ctrl + Alt + Y 放出或收起毛线球。短按拍球，按住拖动，移动中松开可甩球。实际拖动毛线球、移动窗口、调整滑块或收到系统拖放信号时播放抓取动画。仅长按、框选或选中文字不会触发。部分应用自行实现的拖放可能无法识别。

## 光标与大小

首次启动默认关闭 Use web motion，可直接调整速度和延迟。光标默认为 Black Dot，可选 Cat Paw、System、Hidden，毛线球 Yarn ball 默认显示。已有配置会保留。100% 对应网页的默认尺寸。

按 Ctrl + 滚轮每格调整 10 个百分点，范围 40%–400%。此快捷键在桌面全局生效，启用期间优先调整宠物大小。需要浏览器等应用自行缩放时，在托盘设置的“Appearance”中关闭该快捷键。

## 动画与资源

右键托盘图标，选择 Settings 打开设置。上下两排图片可左右拖动，放得下时松手回弹，超宽时惯性循环浏览，点击切换宠物或动作。水平拖动预览中的宠物即可旋转。拖动设置侧栏的空白区域或标签可移动整个窗口。右侧「Library」可导入 PNG 静图、多张 PNG 序列、规则网格精灵图和 GIF。PNG 序列按文件名自然排序，精灵图先设列数和行数，按先行后列顺序读取。单份最多 240 帧。

点击「Apply」保存当前宠物的动作替换，点击「Reset」可撤销。图片按原始帧播放，转向仅用于内置骨骼动画。自定义文件保存在 library 目录，动作绑定保存在 settings.xml，迁移时请一并复制。

桌面和资源管理器中的文件项按下后移动超过 4 像素可触发拖动动画，松开结束。

预览和桌面按各自屏幕的刷新率调度。在 Appearance 中设置 FPS limit，0 表示自动。静止后的待机、坐下和睡眠会降至最高 30 FPS。在 Sound 中可分别开关 Walk、Run、Left paw、Right paw 和 Both paws。总开关保留音量和各项偏好。只有走路、奔跑落脚和拍爪命中时发声。

快速摇动触发 Dizzy，轻柔摇动触发 Purr。在设置窗口点击 Spin 或按 L 可旋转 4 秒，再次触发可停止。系统忙碌光标也会触发 Spin，音量键对应 Call，系统原有按键功能保留。

在托盘菜单或 Settings 的 Pets 行选择 Whale Girl，即可切换到蓝发鲸鱼连帽衫女孩。她使用独立的人形绘制，支持拖动旋转和 16 种动作。
