import AppKit
import WebKit

final class SettingsWindow: NSWindow {
    override var canBecomeKey: Bool { true }
    override var canBecomeMain: Bool { true }
}

final class Host: NSObject, NSApplicationDelegate, WKScriptMessageHandlerWithReply, WKNavigationDelegate, WKUIDelegate {
    let cursor = DesktopCursor()
    let yarn = Yarn(frame:NSRect(x:0,y:0,width:64,height:56))
    let webData: WKWebsiteDataStore = CommandLine.arguments.contains(where: { $0.hasSuffix("-test") })
        ? .nonPersistent() : .default()
    var inputCount = 0
    var testTarget: CGPoint?
    var windows = [String:NSWindow]()
    let status = NSStatusBar.system.statusItem(withLength: NSStatusItem.squareLength)
    let root = Bundle.main.resourceURL!
    var top: CGFloat { NSScreen.screens.first?.frame.maxY ?? 0 }

    func applicationDidFinishLaunching(_ notification: Notification) {
        create("pet", 256, 256)
        create("yarn", 64, 56)
        create("desktop", 560, 640)
        windows["pet"]?.orderFrontRegardless()
        status.button?.image = NSApp.applicationIconImage
        status.button?.imageScaling = .scaleProportionallyDown
        let menu = NSMenu()
        menu.addItem(withTitle: "Settings…", action: #selector(showSettings), keyEquivalent: ",").target = self
        menu.addItem(withTitle: "Quit Cat Cursor", action: #selector(NSApplication.terminate(_:)), keyEquivalent: "q")
        status.menu = menu
        cursor.onToggle = { [weak self] in
            guard let self else { return }
            let next: DesktopCursor.Style = self.cursor.style == .system ? .dot : .system
            guard self.cursor.apply(next) else { return }
            let web = self.windows["desktop"]?.contentView as? WKWebView
            web?.evaluateJavaScript("window.dispatchEvent(new CustomEvent('cursorchange',{detail:'\(next.rawValue)'}))")
        }
        if !CommandLine.arguments.contains(where: { $0.hasSuffix("-test") }) { cursor.registerShortcut() }
        showSettings()
        if CommandLine.arguments.contains("--cursor-test") {
            DispatchQueue.main.asyncAfter(deadline: .now()+2) {
                self.testCursor([.dot, .paw, .hidden, .system])
            }
            DispatchQueue.main.asyncAfter(deadline: .now()+12) { self.cursor.stop(); exit(2) }
        }
        if CommandLine.arguments.contains("--yarn-test") {
            let p = CGPoint(x:NSScreen.screens[0].visibleFrame.midX,y:NSScreen.screens[0].visibleFrame.midY)
            testTarget = CGPoint(x:p.x-95,y:p.y)
            DispatchQueue.main.asyncAfter(deadline:.now()+2) {
                self.yarn.show(true)
                self.showSettings()
                self.testTarget = p
                DispatchQueue.main.asyncAfter(deadline:.now()+1) {
                    guard self.checkOverlayOrder() else { exit(1) }
                    print("Initial ball",self.yarn.center,"target",p)
                    guard hypot(self.yarn.center.x-p.x,self.yarn.center.y-p.y)<2 else { exit(1) }
                    self.yarn.edges = [(true,p),(false,p)]
                    DispatchQueue.main.asyncAfter(deadline:.now()+1) {
                        let travel = hypot(self.yarn.center.x-p.x,self.yarn.center.y-p.y)
                        print("Tap travel in points",travel,"scale",self.yarn.window!.backingScaleFactor)
                        exit(travel>20 && self.checkOverlayOrder() ? 0 : 1)
                    }
                }
            }
        }
        if CommandLine.arguments.contains("--smoke-test") {
            DispatchQueue.main.asyncAfter(deadline: .now()+4) { self.smokeTest() }
            DispatchQueue.main.asyncAfter(deadline: .now()+12) { exit(2) }
        }
    }

    private func testCursor(_ styles: [DesktopCursor.Style]) {
        guard let next = styles.first else { cursor.stop(); exit(0) }
        let web = windows["desktop"]!.contentView as! WKWebView
        web.evaluateJavaScript("""
        (() => {
            const select = document.querySelector('#options select')
            select.value = '\(next.rawValue)'
            if (!select.selectedOptions[0]?.disabled) select.dispatchEvent(new Event('change'))
        })()
        """) { _, error in
            DispatchQueue.main.asyncAfter(deadline: .now()+0.2) {
                let visible = next == .dot || next == .paw
                print("Cursor", self.cursor.style.rawValue, "overlay", self.cursor.overlayVisible)
                guard error == nil, self.cursor.style == next,
                      self.cursor.overlayVisible == visible else { self.cursor.stop(); exit(1) }
                self.testCursor(Array(styles.dropFirst()))
            }
        }
    }

    private func checkOverlayOrder() -> Bool {
        let pet = windows["pet"]!, ball = windows["yarn"]!, settings = windows["desktop"]!
        let order = (NSWindow.windowNumbers(options: []) ?? []).map { $0.intValue }
        guard let front = order.firstIndex(of: pet.windowNumber),
              let middle = order.firstIndex(of: ball.windowNumber),
              let back = order.firstIndex(of: settings.windowNumber) else { return false }
        print("Window positions (pet, yarn, settings)", front, middle, back)
        return front < middle && middle < back && pet.ignoresMouseEvents
    }

    func smokeTest() {
        let pet = windows["pet"]!
        let web = pet.contentView as! WKWebView
        let check = """
        (() => {
          const c=document.querySelector('#stage')
          return document.body.className==='pet' &&
            c.getContext('2d').getImageData(0,0,c.width,c.height).data.some(v=>v)
        })()
        """
        web.evaluateJavaScript(check) { value, error in
            print("Pet painted", value as Any, "error", error as Any,
                  "input frames", self.inputCount, "click-through", pet.ignoresMouseEvents,
                  "frame", pet.frame, "mouse", NSEvent.mouseLocation)
            guard value as? Bool == true, self.inputCount > 2, pet.ignoresMouseEvents,
                  pet.isVisible, !pet.isOpaque else { exit(1) }
            let settings = self.windows["desktop"]!
            (settings.contentView as! WKWebView).evaluateJavaScript("""
            document.querySelector('#prefs').click()
            document.querySelectorAll('#pets button').length===8 &&
              document.querySelectorAll('#actions button').length===16
            """) { ok, _ in
                DispatchQueue.main.asyncAfter(deadline: .now()+0.5) {
                    print("Settings", ok as Any, "width", settings.frame.width)
                    exit(ok as? Bool == true && settings.frame.width == 1000 ? 0 : 1)
                }
            }
        }
    }

    func applicationWillTerminate(_ notification: Notification) {
        cursor.stop()
    }

    @objc func showSettings() {
        NSApp.activate(ignoringOtherApps: true)
        windows["desktop"]?.makeKeyAndOrderFront(nil)
    }

    func applicationShouldHandleReopen(_ sender: NSApplication, hasVisibleWindows flag: Bool) -> Bool {
        showSettings()
        return true
    }

    func create(_ mode: String, _ width: CGFloat, _ height: CGFloat) {
        let rect = NSRect(x: 0, y: 0, width: width, height: height)
        let w: NSWindow
        if mode == "desktop" {
            w = SettingsWindow(contentRect: rect, styleMask: [.borderless,.miniaturizable], backing: .buffered, defer: false)
            w.isOpaque = false
            w.backgroundColor = .clear
        } else {
            w = NSPanel(contentRect: rect, styleMask: [.borderless,.nonactivatingPanel], backing: .buffered, defer: false)
            // Match Cat.MaintainOrder even when the ball is shown or clicked last.
            // Stay above floating palettes but below system menus.
            w.level = NSWindow.Level(rawValue: NSWindow.Level.floating.rawValue + (mode == "pet" ? 2 : 1))
            w.hidesOnDeactivate = false
            w.collectionBehavior = [.canJoinAllSpaces,.fullScreenAuxiliary,.ignoresCycle]
            w.isOpaque = false
            w.backgroundColor = .clear
            w.hasShadow = false
            w.ignoresMouseEvents = mode == "pet"
        }
        w.isReleasedWhenClosed = false
        w.title = "Cat Cursor · " + mode
        w.center()
        windows[mode] = w
        if mode == "yarn" {
            w.contentView = yarn
            return
        }
        let config = WKWebViewConfiguration()
        config.websiteDataStore = webData
        let bridge = config.userContentController
        bridge.addScriptMessageHandler(self, contentWorld: .page, name: "native")
        bridge.addUserScript(WKUserScript(source: """
        window.catHost={customCursor:true,invoke:(cmd,args)=>window.webkit.messageHandlers.native.postMessage({cmd,args:args||{}})}
        """, injectionTime: .atDocumentStart, forMainFrameOnly: true))
        let web = WKWebView(frame: rect, configuration: config)
        web.setValue(false, forKey: "drawsBackground")
        web.navigationDelegate = self
        web.uiDelegate = self
        if mode == "desktop" {
            web.wantsLayer = true
            web.layer?.cornerRadius = 9
            web.layer?.masksToBounds = true
        }
        w.contentView = web
        let url = root.appendingPathComponent("index.html").appending(queryItems: [URLQueryItem(name:mode,value:nil)])
        web.loadFileURL(url, allowingReadAccessTo: root)
    }

    func webView(_ webView: WKWebView, decidePolicyFor action: WKNavigationAction,
                 decisionHandler: @escaping (WKNavigationActionPolicy) -> Void) {
        let url = action.request.url
        decisionHandler(url?.isFileURL == true && url?.path == root.appendingPathComponent("index.html").path ? .allow : .cancel)
    }

    func webView(_ webView: WKWebView, runOpenPanelWith parameters: WKOpenPanelParameters,
                 initiatedByFrame frame: WKFrameInfo, completionHandler: @escaping ([URL]?) -> Void) {
        let panel = NSOpenPanel()
        panel.allowsMultipleSelection = parameters.allowsMultipleSelection
        panel.begin { result in completionHandler(result == .OK ? panel.urls : nil) }
    }

    func userContentController(_ controller: WKUserContentController, didReceive message: WKScriptMessage,
                               replyHandler: @escaping (Any?, String?) -> Void) {
        guard message.frameInfo.isMainFrame, let w = message.webView?.window,
              let body = message.body as? [String:Any], let args = body["args"] as? [String:Any] else {
            return replyHandler(nil,"Invalid request")
        }
        // The renderer uses physical pixels measured from the top left.
        let scale = (args["dpi"] as? Double).flatMap { (0.5...8).contains($0) ? $0 : nil } ?? w.backingScaleFactor
        switch body["cmd"] as? String {
        case "input" where w === windows["pet"]:
            if let x = args["x"] as? Double, let y = args["y"] as? Double,
               let size = args["size"] as? Double, (64...2048).contains(size) {
                let frame = NSRect(x:x/scale,y:top-(y+size)/scale,width:size/scale,height:size/scale)
                if w.frame != frame { w.setFrame(frame, display:false) }
            }
            inputCount += 1
            let mouse = testTarget ?? NSEvent.mouseLocation
            let monitor = NSScreen.screens.first { $0.frame.contains(mouse) } ?? NSScreen.screens[0]
            let area = monitor.visibleFrame
            let dpi = monitor.backingScaleFactor
            if let ball = args["ball"] as? [String:Double], let bx = ball["x"], let by = ball["y"] {
                let ballScale = ball["dpi"] ?? dpi
                yarn.place(CGPoint(x:bx/ballScale,y:top-by/ballScale))
            }
            yarn.updateHitTest(mouse)
            let edges: [[String:Any]] = yarn.edges.map { down, point in
                ["down":down,"x":point.x*dpi,"y":(top-point.y)*dpi]
            }
            yarn.edges.removeAll(keepingCapacity:true)
            let result: [String:Any] = [
                "x":mouse.x*dpi,"y":(top-mouse.y)*dpi,"dpi":dpi,
                "buttons":NSEvent.pressedMouseButtons & 3,
                "area":["x":area.minX*dpi,"y":(top-area.maxY)*dpi,"width":area.width*dpi,"height":area.height*dpi],
                "ballVisible":yarn.visible,"edges":edges
            ]
            return replyHandler(result,nil)
        case "cursor" where w === windows["desktop"]:
            guard let raw = args["style"] as? String, let style = DesktopCursor.Style(rawValue: raw),
                  cursor.apply(style) else { return replyHandler(nil, "Could not apply cursor") }
        case "action" where w === windows["desktop"]:
            switch args["name"] as? String {
            case "ball-on": yarn.show(true)
            case "ball-off": yarn.show(false)
            case "show": showSettings()
            case "quit": NSApp.terminate(nil)
            case "hide": w.orderOut(nil)
            case "min": w.miniaturize(nil)
            case "drag": if let event = NSApp.currentEvent, event.type == .leftMouseDown { w.performDrag(with:event) }
            case "wide","narrow":
                var frame = w.frame
                frame.size.width = args["name"] as? String == "wide" ? 1000 : 560
                if let visible = w.screen?.visibleFrame {
                    frame.origin.x = max(visible.minX,min(frame.minX,visible.maxX-frame.width))
                }
                w.setFrame(frame,display:true)
            default: break
            }
        default: return replyHandler(nil,"Unsupported command")
        }
        replyHandler(NSNull(),nil)
    }
}

let app = NSApplication.shared
let host = Host()
app.delegate = host
app.setActivationPolicy(.regular)
app.run()
