# Cat Cursor 技术实现指南

面向维护桌面端的开发者。先按[构建指南](preview.md)跑通当前分支，再用下表定位功能。模块约束见[架构与扩展](architecture.md)，角色与动作对照见[美术手册](art.md)。

## 1. 从哪里开始

| 要改什么 | 先读 | 继续追踪 |
|---|---|---|
| 窗口跟随、点击和拖球 | [桌面场景](../packages/ui/desktop.ts) | [指针](../packages/interaction/follow.ts)、[球与控制器](../packages/interaction/yarn.ts) |
| 睡眠、动作切换、帧率 | [场景入口](../packages/ui/main.ts) | [行为仲裁](../packages/core/behavior.ts)、[时钟](../packages/renderer/clock.ts)、[帧协议](../packages/engine/runtime/frame.js) |
| 头像、预览和导入 | [图库](../packages/ui/gallery.ts) | [预览](../packages/ui/preview.ts)、[素材读写](../packages/resources/artwork.ts) |
| 窗口层级、系统指针 | [平台适配器](../packages/platform/index.ts) | [AppKit 宿主](../apps/macos/main.swift)、[Tauri 宿主](../apps/windows/src-tauri/src/desktop.rs) |
| 旧版 Windows 便携包 | [稳定版构建脚本](../legacy/windows/build.ps1) | [C# 渲染进程管理](../legacy/windows/src/LiveRenderer.cs)、[Node 入口](../legacy/windows/animate.js) |

```mermaid
flowchart TD
  Mac["macOS · AppKit 和 WebKit"] --> Bridge["platform"]
  Win["Windows 新版 · Tauri 和 WebView2"] --> Bridge
  Bridge <--> UI["ui · 桌面和预览场景"]
  UI --> Input["interaction · 输入和物理"]
  UI --> Render["renderer · 时钟与图片覆盖"]
  UI --> Engine["engine · 帧适配"]
  Engine --> Core["core · 动作仲裁"]
  Engine --> Rig["engine/runtime · 共享绘制"]
  Stable["Windows 稳定版 · C#"] --> Node["Node 子进程"]
  Node --> Rig
  UI --> Audio["audio · 音效"]
  UI --> Settings["settings · 偏好"]
  Settings --> Catalog["resources · 资源目录"]
```

**目录重排后的边界**。仓库根目录的 `src/` 已移除。`packages/engine/runtime/` 以自己的 `package.json` 声明 CommonJS，外层 TypeScript 工作区使用 ES 模块。[构建脚本](../scripts/build.cjs)把 `rig.js` 单独复制到前端输出，HTML 先加载它再加载 `main.js`。浏览器打包把原生 Canvas 依赖映射到 Web 实现。旧版和新版共享绘制代码，各自负责窗口和交互。

## 2. 启动与一帧的往返

Mac 创建 pet、yarn、desktop 三个窗口，菜单栏由 AppKit 管理。Windows 新版另建 menu 窗口，设置窗口的原生标签为 main。`connect()` 从 URL 确定场景，从宿主取得调用方式。每个页面读取设置，创建自己的动画控制器和画布。隐藏设置窗口后，宠物继续运行。

```mermaid
sequenceDiagram
  participant H as 原生宿主
  participant P as 宠物场景
  participant T as 道具与指针
  participant E as 动画引擎
  P->>H: input 上次计算的窗口位置与球心
  H-->>P: InputFrame 指针、按键、缩放、工作区、边沿
  P->>T: 处理球的输入，再处理普通按键和跟随
  T-->>P: 目标坐标与触发事件
  opt 已到绘制时间或有事件
    P->>E: live 场景时间与输入
    E-->>P: 窗口原点、动作、落脚与落爪
    P->>P: 覆盖自定义画面，播放提示音
    P->>T: 有落爪坐标时尝试击球
    P->>P: 缓存变化的位置供下次采样
  end
```

- 新版桌面用 `requestAnimationFrame` 驱动。一次采样完成后才预约下一帧。桥接耗时会直接影响刷新，排查卡顿先分别量采样、绘制和素材覆盖耗时。
- `FrameClock.ready` 在输入和物理更新之后执行。上限为 0 时按 WebView 回调绘制，睡眠和待机没有额外限帧。手动限帧保留截止时间余量，事件可强制刷新。自动模式无法保证固定帧率。
- 设置预览用独立时钟和从选择动作起算的时间。菜单预览限 10 FPS，float 场景限 30 FPS。隐藏的 desktop 或 menu 每约 350 ms 复查，帧异常记录 `Frame failed` 后延迟 250 ms 重试。
- Mac 退出时释放自定义光标和快捷键。Windows 新版关闭设置窗口会隐藏它，通过退出命令结束应用。旧版的进程管理独立。

## 3. 动作、骨骼与绘制

[引擎入口](../packages/engine/index.ts)接收结构化的 Scene，再把参数转换为兼容旧渲染器的空格分隔帧。业务代码用动作 ID。`left` 是输入触发器，`pawLeft` 是动作 ID，`Left` 是显示名和音效键，三者用途不同。

```mermaid
stateDiagram-v2
  [*] --> Free
  Free --> Strike: left / right / both
  Strike --> Free: 动作结束
  Free --> Held: grab / yarn
  Strike --> Held: grab / yarn
  Held --> Held: 忽略拍爪和重复抓取
  Held --> Free: drop
```

上图只表示输入优先级。抓取会清掉同批已接受的拍爪，释放后允许后续输入。`Behavior.observe` 按动作变化和周期产生 start、interrupt、loop、complete 通知。具体姿势衔接、睡醒与移动由 `CatController` 处理。非循环动作在预览中仍会重复展示。

**从一条动作到画面**：

1. 预览按 `(elapsedMs / 1000 / durationSeconds) % 1` 求相位，调用 `clip.pose(phase, yaw)`，再把朝向加到根节点。实时模式调用控制器的 `update`，保留上一帧状态。
2. 动物姿势包含根、骨盆、胸、头、双耳、四肢、尾、表情和特效。`CatRig.project` 保留横坐标，将高度和纵深投影到屏幕纵轴，并输出深度。当前投影近似 `screenY = 0.375z − 0.927y`，因此抬爪和向前伸爪的屏幕位移不同。
3. `frame.js` 清空画布，按画布边长、256 基准和缩放换算局部坐标。动物走 `CatRig.draw`，依次处理阴影、后景特效、轮廓、毛色和纹理、细节与前景特效。`whaleGirl` 走[独立人形绘制](../packages/engine/runtime/whaleGirl.js)，从同一姿势读步幅、抬脚、伸爪和朝向。
4. [图片覆盖](../packages/renderer/artwork.ts)在骨骼绘制后按宠物及动作 ID 查找素材。有可绘制图片才清屏、等比缩放并居中。更换图片不会改变命中点、骨骼、行为或声音时机。

```ts
// 在加载 rig.js 的页面中，canvas 为独立的预览画布。
import { renderer, duration } from '../engine'

const preview = renderer(canvas)
preview.preview(duration('run') * 0.25, 'black', 'run', -0.5)
```

同一页面的旧骨骼库仍共享 `CatRig.coat` 等状态。对比两版输出时用独立进程、相同时间和随机种子。新增同时绘制多个宠物的场景时要检查跨实例污染。

## 4. 跟随、击球和声音

**坐标**。桥接输入以左上为原点，位置按物理像素传递，允许负值。Mac 将 AppKit 纵轴翻转并按屏幕倍率换算。球的物理运算使用逻辑点。桌面场景给旧引擎的坐标加 50000，返回的窗口位置和落爪点必须减回同一偏移。指针处在 2× 屏幕的物理坐标 (600, 400) 时，球控制器接收 (300, 200)。

**指针**。每次跟随的比例为 `min(1, dt / max(1, delay), speed × dt / (1000 × distance))`，dt 使用毫秒，桌面最多取 80 ms。拖球、启用 Use web motion 或距离小于 1 时直接使用目标。按钮位 1、2、4 表示左键、右键、系统拖动。Mac 目前提供前两位和球的按下释放队列，Windows 新版另检测拖动，球边沿列表当前为空。

**毛线球**。参数见[道具配置](../resources/toys/yarn.json)。距球心不超过 23 点时按下会清零速度并记住偏移。移动超过 4 点才开始抓取。只按住时球保持静止，未拖动就松开按轻拍处理，当前没有按住时长阈值。

- 启用拍爪时，松开触发左爪。收到实际 hit 后，将纵向距离除以 0.6，再判断距离是否超过 `22 + 26 × scale`。抓取期间不受击。关闭拍爪时轻拍直接调用 kick。
- 每步最多积分 0.05 秒。拖动速度按轴限在 ±1100 点/秒并平滑，松开保留惯性。自由运动速度乘 `exp(−2.2 × dt)`，边缘反弹乘 −0.78，速度低于 0.5 时归零。隐藏道具会取消抓取。
- Mac 的球由 [Yarn.swift](../apps/macos/Yarn.swift) 绘制，依据位移旋转线圈。Windows 新版的[球画布](../packages/ui/yarn.ts)根据窗口位移旋转。调整造型时分别检查可见半径和点击区域。

**声音**。步行检查左右前爪，奔跑按前后两组取脚高。高度超过 2 后低于 0.8 才记一次落脚。桌面根据 step 与 strike 查[声音映射](../resources/sounds/classic.json)，拍爪音代表落爪，不保证击中球。预览按动作周期触发。Web Audio 使用振荡器和增益包络合成约 100 ms 的短音，先检查总开关、分项和音量，再按宠物音效包取频率，缺省使用 classic。

## 5. 配置、素材和宿主协议

```mermaid
flowchart LR
  Defaults["内置默认"] --> Pack["资源默认"] --> Global["全局"] --> Pet["单宠物"] --> Temp["临时"] --> Values["有效值"]
  UI["设置面板"] --> Store["localStorage"] --> Sync["其他窗口的 storage 事件"]
  Media["图库文件"] --> Decode["校验与解码"] --> DB["IndexedDB clips"]
  DB --> Cache["图片缓存"] --> Draw["画面覆盖"]
```

从左到右同名设置逐层覆盖。[Settings](../packages/settings/index.ts) 的普通 set 默认写全局，pet 层只允许宠物作用域字段，temporary 不写盘。reset 清理指定层。首次迁移保留 `catcursor.v1` 并备份，读 `catcursor.v2` 失败时尝试 `.backup`。写入前保留有效旧值，损坏内容另存 `.invalid`，遇到更高版本拒绝覆盖。写入失败时当前进程仍可使用内存设置。

[图库](../packages/ui/library.ts)使用 `宠物ID/动作ID`，例如 `black/pawLeft`。素材存入 `cat.assets` 的 clips 表，更新时同一事务删除旧数字键。完成后更新 `cat.asset.time` 通知其他窗口重载。排查时先备份用户数据，避免通过清空数据库测试恢复。

| 命令 | 调用与限制 |
|---|---|
| `input` | pet 窗口提交可选位置、边长和球心。返回坐标、按钮、dpi、工作区、球可见性及边沿。 |
| `action` | 处理设置窗口显示、隐藏、尺寸、拖动、球开关及退出。Mac 只接受 desktop 发出的操作。 |
| `cursor` | 设置窗口提交 style。Mac 经 catHost，Windows 新版经 Tauri。页面根据 customCursor 能力启用。 |
| `overlay` | Android 实验悬浮入口，按能力显示。桌面没有这个操作。 |

Mac 宠物层高于毛线球，宠物穿透点击。黑点和猫爪使用另一层不接收点击的透明窗口。Control + Option + C 在系统光标和黑点间切换，从其他自定义样式返回系统光标。**点击其他应用后系统箭头可能重现**，见[待办](../TODO.md)。非公开的后台隐藏方案已撤回。`--cursor-test` 只验证样式和浮层状态。

## 6. 扩展时的最小改动路线

| 需求 | 实施与回归 |
|---|---|
| 新增宠物 | 从[黑猫清单](../resources/pets/black/manifest.json)复制新 ID，在 [pets.ts](../packages/resources/pets.ts) 注册。实现实际外观或绘制分支，更新图集容量、头像、图库和数量断言。按[美术手册](art.md)检查每个动作。 |
| 新增动作 | 在 [classic.json](../resources/animations/classic.json) 追加唯一 ID、显示名和未占用列。同步骨骼动作表、时长、循环、触发与恢复、缩略图参数。需要新输入才扩展 Trigger 和帧解析。检查旧索引、旧存档、预览和实时动作。 |
| 新增道具 | 先实现 Toy 的摆放、命中、步进、受击和释放。当前 ToyController 直接创建 Yarn，第二种道具需抽出实例选择，并扩展仅容纳一个球的桥接字段和宿主视图。测试抓取中隐藏、跨屏及穿透。 |
| 新增设置 | 在 schema 声明默认值、控件、合法范围和分类。按需补充 scope、platforms、requires，在使用处读取 values。验证越界拒绝、重启恢复、跨窗口同步及 reset。 |
| 新增主题或音色 | 在 resources 中声明数据并注册到 themes 或 soundPacks。当前 UI 固定解析 classic，切换主题需另接选择逻辑。动作音色可在 tones 中按 Walk 等提示键覆盖。 |
| 新增原生能力 | 先定义 Commands 的请求和响应、服务方法与能力标志，再接 Swift 消息分派或 Rust 命令注册。限制调用窗口并校验参数，为不支持的宿主提供禁用状态。 |

## 7. 调试与发布边界

1. 先运行 `npm run check`、`npm run unit`。界面回归按[构建指南](preview.md)执行，检查 `build/desktop.png` 与资源导入、重载和恢复。程序绘制修改还要对照 8 × 16 个动作样本。
2. 动作空白先看 `rig.js` 加载顺序及控制台，再检查 ID、图集行列和素材覆盖。只有桌面掉帧时，分别记录输入往返、帧时间差、强制刷新次数，比较自动模式和手动上限。
3. Mac 分别运行 smoke、cursor、yarn 测试。多屏、全屏、失焦时的真实箭头和音效听感需要实机检查。测试窗口使用临时数据，不能证明重启后用户数据已恢复。
4. Windows 稳定版仍从根目录运行 `./build.ps1`。发布包内保留 `src/animate.js` 和四个同目录渲染脚本。Node 从标准输入逐行读取帧请求，标准输出返回 28 字节小端帧头和 BGRA 像素。256 × 256 时共 262172 字节。日志写标准错误，避免破坏二进制流。Mac 上的帧对比不能替代 Windows 的编译、解压和启动验证。

[回到项目首页](../README.md) · [平台验证记录](merge-readiness.md)
