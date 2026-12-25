# Cat_Cursor

Windows 桌面跟随小猫。双击托盘图标调整速度、外观及互动。Ctrl + Alt + C 切换系统光标，退出后恢复。

## 构建

使用 Windows x64、.NET Framework 4.8 和安装在默认位置的 Node.js 24 x64。在项目目录的 PowerShell 中运行：

    npm.cmd ci
    .\build.ps1
    .\CatCursor.exe

运行时需要保留 animate.js、rig.js 和 node_modules。首次运行自动生成 settings.xml。

动画控制器和小猫图形来源于 [Cat cursor](https://cat-cursor-xi.vercel.app/)，作者 [bitan_builds](https://x.com/bitan_builds)。第三方素材与代码的再发布许可尚未确认。
