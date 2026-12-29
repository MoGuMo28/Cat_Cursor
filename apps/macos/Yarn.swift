import AppKit

// AppKit captures exact down/up edges and paints the sphere. Physics runs in the pet scene.
final class Yarn: NSView {
    var center = CGPoint.zero
    var visible = false
    var edges: [(Bool,CGPoint)] = []
    var captured = false
    var axes = [[0.52,-0.72,0.46],[0.44,0.75,0.49],[-0.81,-0.15,0.57],[0.07,0.45,0.89]].map { a in
        let n = sqrt(a.reduce(0) { $0+$1*$1 })
        return a.map { $0/n }
    }
    override var isFlipped: Bool { true }
    override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }

    func show(_ enabled: Bool) {
        guard enabled != visible else { return }
        visible = enabled
        captured = false
        edges.removeAll()
        if !enabled { window?.orderOut(nil) }
    }
    func place(_ point: CGPoint) {
        guard visible, let w = window else { return }
        if w.isVisible { roll(point.x-center.x,center.y-point.y) }
        center = point
        w.setFrameOrigin(CGPoint(x:point.x-32,y:point.y-28))
        if !w.isVisible { w.orderFrontRegardless() }
        needsDisplay = true
    }
    func updateHitTest(_ point: CGPoint) {
        window?.ignoresMouseEvents = !captured && hypot(point.x-center.x,point.y-center.y)>23
    }
    override func mouseDown(with event: NSEvent) {
        captured = true
        edges.append((true,window!.convertPoint(toScreen:event.locationInWindow)))
    }
    override func mouseUp(with event: NSEvent) {
        captured = false
        edges.append((false,window!.convertPoint(toScreen:event.locationInWindow)))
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
