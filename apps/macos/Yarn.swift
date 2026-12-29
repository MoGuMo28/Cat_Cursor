import AppKit

// Window and motion coordinates are AppKit points (positive Y is up).
final class Yarn: NSView {
    var center = CGPoint.zero
    var velocity = CGPoint.zero
    var area = CGRect.zero
    var origin: CGPoint?
    var offset = CGPoint.zero
    var dragging = false
    var events = [String]()
    var last = ProcessInfo.processInfo.systemUptime
    var axes = [[0.52,-0.72,0.46],[0.44,0.75,0.49],[-0.81,-0.15,0.57],[0.07,0.45,0.89]].map { a in
        let n = sqrt(a.reduce(0) { $0+$1*$1 })
        return a.map { $0/n }
    }
    override var isFlipped: Bool { true }
    override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }

    func screen(_ p: CGPoint) -> CGRect {
        NSScreen.screens.first { $0.frame.contains(p) }?.visibleFrame ?? NSScreen.screens[0].visibleFrame
    }
    func show(_ visible: Bool) {
        guard let w = window, visible != w.isVisible else { return }
        if !visible {
            events = dragging ? ["drop"] : []
            dragging = false
            origin = nil
            w.orderOut(nil)
            return
        }
        let p = NSEvent.mouseLocation
        area = screen(p)
        center = CGPoint(x:p.x+(p.x < area.midX ? 95 : -95), y:p.y)
        velocity = .zero
        step(p,0)
        w.orderFrontRegardless()
    }
    func hitBall(_ p: CGPoint) -> Bool { hypot(p.x-center.x,p.y-center.y) <= 23 }
    override func mouseDown(with event: NSEvent) {
        begin(window!.convertPoint(toScreen:event.locationInWindow))
    }
    override func mouseDragged(with event: NSEvent) { update() }
    override func mouseUp(with event: NSEvent) {
        update()
        end()
    }
    func begin(_ p: CGPoint) {
        guard hitBall(p) else { return }
        origin = p
        offset = CGPoint(x:center.x-p.x,y:center.y-p.y)
        velocity = .zero
        last = ProcessInfo.processInfo.systemUptime
    }
    func end() {
        guard origin != nil else { return }
        events.append(dragging ? "drop" : "tap")
        origin = nil
        dragging = false
    }
    func update() {
        let now = ProcessInfo.processInfo.systemUptime
        let dt = min(0.05,now-last)
        last = now
        guard window?.isVisible == true else { return }
        let p = NSEvent.mouseLocation
        window?.ignoresMouseEvents = origin == nil && !hitBall(p)
        if origin != nil || velocity != .zero { step(p,dt) }
    }
    func step(_ p: CGPoint,_ dt: Double) {
        let old = center
        if let start = origin, !dragging, hypot(p.x-start.x,p.y-start.y)>4 {
            dragging = true
            events.append("yarn")
        }
        if dragging {
            area = screen(p)
            let target = CGPoint(x:p.x+offset.x,y:p.y+offset.y)
            if dt>0 {
                let mix = 1-exp(-20*dt)
                velocity.x += mix*(max(-1100,min(1100,(target.x-center.x)/dt))-velocity.x)
                velocity.y += mix*(max(-1100,min(1100,(target.y-center.y)/dt))-velocity.y)
            }
            center = target
        } else {
            center.x += velocity.x*dt
            center.y += velocity.y*dt
            velocity.x *= exp(-2.2*dt)
            velocity.y *= exp(-2.2*dt)
            if hypot(velocity.x,velocity.y)<0.5 { velocity = .zero }
        }
        let limits = area.insetBy(dx:22,dy:22)
        if center.x<limits.minX || center.x>limits.maxX { velocity.x *= -0.78 }
        if center.y<limits.minY || center.y>limits.maxY { velocity.y *= -0.78 }
        center.x = min(limits.maxX,max(limits.minX,center.x))
        center.y = min(limits.maxY,max(limits.minY,center.y))
        let dx = center.x.rounded()-old.x.rounded(), dy = old.y.rounded()-center.y.rounded()
        if dx != 0 || dy != 0 || dt == 0 {
            roll(dx,dy)
            window?.setFrameOrigin(CGPoint(x:center.x.rounded()-32,y:center.y.rounded()-28))
            needsDisplay = true
        }
    }
    func kick(_ hit: CGPoint,_ yaw: Double = 0,_ side: String = "left",_ scale: Double = 1.16) {
        guard origin == nil else { return }
        let dx = center.x-hit.x, dz = (hit.y-center.y)/0.6
        let d = hypot(dx,dz)
        guard d <= 22+26*scale else { return }
        let angle = yaw+(side == "both" ? 0 : side == "left" ? -0.22 : 0.22)
        let factor = d>4 ? 0.45/d : 0
        let ax = sin(angle)+dx*factor, az = cos(angle)+dz*factor
        let speed = (760+160*scale)*(side == "both" ? 1.4 : 1)/max(0.01,hypot(ax,az))
        velocity = CGPoint(x:velocity.x*0.2+ax*speed,y:velocity.y*0.2-az*speed*0.6)
    }

    // Rotate the winding normals, keeping the highlight and loose thread fixed.
    func roll(_ dx: Double,_ dy: Double) {
        let d = hypot(dx,dy)
        guard d>0 else { return }
        let u = -dy/d, v = dx/d, c = cos(d/20), s = sin(d/20)
        for i in axes.indices {
            let a = axes[i][0], b = axes[i][1], z = axes[i][2], dot = (u*a+v*b)*(1-c)
            axes[i] = [a*c+v*z*s+u*dot,b*c-u*z*s+v*dot,z*c+(u*b-v*a)*s]
        }
    }
    override func draw(_ dirtyRect: NSRect) {
        let g = NSGraphicsContext.current!.cgContext
        g.clear(bounds)
        g.translateBy(x:32,y:28)
        let thread = NSColor(srgbRed:0.62,green:0.18,blue:0.29,alpha:1)
        thread.setStroke()
        g.setLineWidth(3)
        g.move(to:CGPoint(x:-2,y:10))
        g.addCurve(to:CGPoint(x:29,y:16),control1:CGPoint(x:13,y:35),control2:CGPoint(x:21,y:1))
        g.strokePath()
        NSColor.white.setFill()
        g.fillEllipse(in:CGRect(x:-23,y:-23,width:46,height:46))
        let sphere = CGRect(x:-20,y:-20,width:40,height:40)
        NSColor(srgbRed:0.94,green:0.5,blue:0.5,alpha:1).setFill()
        g.fillEllipse(in:sphere)
        g.saveGState()
        g.addEllipse(in:sphere)
        g.clip()
        for axis in axes {
            let h = max(1e-9,hypot(axis[0],axis[1]))
            let u = axis[0]/h, v = axis[1]/h, z = axis[2]
            for j in -2...2 {
                let level = Double(j)*0.19, r = sqrt(1-level*level)
                let limit = acos(max(-1,min(1,-level*z/(h*r))))
                if limit<0.001 { continue }
                let path = CGMutablePath()
                for k in 0...28 {
                    let a = limit*(Double(k)/14-1)
                    let along = level*h-z*r*cos(a), t = r*sin(a)
                    let p = CGPoint(x:20*(u*along-v*t),y:20*(v*along+u*t))
                    if k == 0 { path.move(to:p) } else { path.addLine(to:p) }
                }
                for (width,red,green,blue) in [(4.4,0.69,0.21,0.32),(3.1,0.95,0.45,0.5),(1.1,1.0,0.71,0.65)] {
                    g.saveGState()
                    if width<2 { g.translateBy(x:-0.35,y:-0.65) }
                    g.setStrokeColor(red:red,green:green,blue:blue,alpha:1)
                    g.setLineWidth(width)
                    g.addPath(path)
                    g.strokePath()
                    g.restoreGState()
                }
            }
        }
        g.restoreGState()
        thread.setStroke()
        g.strokeEllipse(in:sphere)
    }
}
