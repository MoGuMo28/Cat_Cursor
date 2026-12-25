# Cat_Cursor

Windows 桌面跟随小猫。双击托盘图标调整速度、外观及互动。Ctrl + Alt + C 切换系统光标，退出后恢复。

## 构建

使用 Windows x64、.NET Framework 4.8 和安装在默认位置的 Node.js 24 x64。在项目目录的 PowerShell 中运行：

    npm.cmd ci
    .\build.ps1
    .\CatCursor.exe

源码在 src 目录，托盘图标在 assets 目录。运行时需要保留 src/animate.js、src/rig.js 和 node_modules。首次运行自动生成 settings.xml。

动画控制器和小猫图形来源于 [Cat cursor](https://cat-cursor-xi.vercel.app/)，作者 [bitan_builds](https://x.com/bitan_builds)。第三方素材与代码的再发布许可尚未确认。

## 桌面互动

右键托盘图标可切换宠物。Ctrl + Alt + Y 放出或收起毛线球。短按拍球，按住拖动，移动中松开可甩球。实际拖动毛线球、移动窗口、调整滑块或收到系统拖放信号时播放抓取动画。仅长按、框选或选中文字不会触发。部分应用自行实现的拖放可能无法识别。

## 光标与大小

默认使用网页跟随模式，直接按原控制器计算位置、转身、拍爪和步态。关闭该模式后可额外设置速度和延迟。100% 对应网页的默认尺寸。

按 Ctrl + 滚轮每格调整 10 个百分点，范围 40%–400%。此快捷键在桌面全局生效，启用期间优先调整宠物大小。需要浏览器等应用自行缩放时，在托盘设置的“外观”中关闭该快捷键。
