# 桌面版开发与验证

开发环境为 Node.js 24 和 npm。所有命令从仓库根目录运行。首次执行 `npm ci`。根目录锁文件覆盖所有工作区。构建脚本使用 npm 提供的本地工具，不要求全局安装 TypeScript、Tauri CLI 或 esbuild。

| 命令 | 用途 |
| --- | --- |
| `npm run check` | TypeScript strict 检查及模块依赖检查 |
| `npm run unit` | 运行行为、帧调度、设置、资源和道具测试 |
| `npm run build` | 将前端输出到 dist，将临时图集放在 build/art |
| `npm test` | 检查、单测、构建及浏览器回归，默认使用 Edge |
| `BROWSER=chrome npm test` | 在 macOS 使用本机 Chrome |
| `npx playwright-core install webkit` 和 `BROWSER=webkit npm test` | 安装匹配的 WebKit 并验证界面和资源库 |

`npm run build` 从 `assets/` 读取原始素材，通过 `scripts/thumbnails.js` 在 `build/art/` 生成图集和图标，再将前端文件、共享骨骼脚本和图集输出到 `dist/`。宠物和动作等声明式配置位于 `resources/`。请从仓库根目录运行构建命令，避免直接在源码目录生成图片。

## macOS

使用 Apple Command Line Tools、AppKit 和 WKWebView。应用沿用原预览版的 Bundle ID。正常启动使用默认 WebKit 数据存储，命令行测试共用隔离的临时存储。应用使用本地临时签名，未公证。

```sh
npm run mac
app="build/macos/Cat Cursor Preview.app"
codesign --verify --deep --strict "$app"
"$app/Contents/MacOS/CatCursor" --smoke-test
"$app/Contents/MacOS/CatCursor" --yarn-test
"$app/Contents/MacOS/CatCursor" --cursor-test
open "$app"
```

使用菜单栏图标打开设置或退出。运行新版前请退出已经启动的旧预览，避免两只宠物重叠。构建会使用 Tauri 的图标生成命令，不需要 Rust 编译器。AppKit 是唯一维护的 Mac 窗口实现。

在 Settings → Appearance → Cursor 选择 System（默认）、Black Dot、Cat Paw 或 Hidden，重启后沿用设置。按 Control + Option + C 可从任意自定义样式恢复系统光标，再按一次切换到黑点。快捷键被占用时可从设置切回 System。退出应用会恢复系统光标。

已知限制见[待办事项](../TODO.md)。点击其他应用后系统箭头可能重现。`--cursor-test` 验证四种样式和浮层状态，跨应用、全屏和快捷键仍需人工检查。

## Windows

[稳定版入口](../legacy/README.md)继续使用 .NET Framework 4.8，在根目录执行 `./build.ps1`，由它调用 `legacy/windows/build.ps1`，输出至 `build/stable/`。新版需要 Rust stable、MSVC 构建工具和 WebView2。两版分别保存配置，使用时只启动一个客户端。

```powershell
npm.cmd ci
npm.cmd test
npm.cmd run icons
cargo test --manifest-path apps/windows/src-tauri/Cargo.toml --lib
npm.cmd run tauri -w @cat/windows -- build --no-bundle
```

新版程序位于 `apps/windows/src-tauri/target/release/cat-cursor.exe`。系统光标为默认值。测试自定义光标时检查退出恢复。新版预览包由 CI 构建，不随源码提交。

## 移动端

移动端为实验项目。Android 与 iOS 共用 Tauri 的生成工程入口，平台源文件位于 apps/mobile。详见[手动构建工作流](../.github/workflows/mobile.yml)。不将模拟移动端的浏览器检查视作设备验证。本次 iOS 专项修改仅保留在本地 codex/ios-experiment 分支。

参阅[架构与扩展](architecture.md)、[技术实现指南](technical.md)、[美术参考图更新方法](art.md#handoff)和[历史合并检查](merge-readiness.md)。
