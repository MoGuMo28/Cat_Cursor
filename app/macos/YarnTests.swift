// swiftc macos/Yarn.swift macos/YarnTests.swift -o /tmp/cat-yarn-tests
import AppKit

@main struct YarnTests {
    static func main() {
        let ball = Yarn(frame:.zero)
        let p = CGPoint(x:NSScreen.screens[0].visibleFrame.midX,y:NSScreen.screens[0].visibleFrame.midY)
        ball.area = ball.screen(p)
        ball.center = p
        let start = CGPoint(x:p.x+12,y:p.y)
        ball.begin(start)
        ball.step(start,0.05)
        ball.step(CGPoint(x:start.x+4,y:p.y),0.02)
        precondition(!ball.dragging && ball.events.isEmpty)
        ball.end()
        precondition(ball.events == ["tap"])
        ball.events.removeAll()
        ball.begin(start)
        let target = CGPoint(x:start.x+50,y:p.y+30)
        ball.step(target,0.03)
        precondition(ball.dragging && ball.center.x == p.x+50 && ball.center.y == p.y+30)
        ball.end()
        precondition(ball.events == ["yarn","drop"])
        let v = ball.velocity.x
        ball.step(target,0.02)
        precondition(ball.center.x>p.x+50 && ball.velocity.x<v)
        ball.center.x = ball.area.maxX-23
        ball.step(target,0.02)
        precondition(ball.velocity.x<0 && ball.center.x == ball.area.maxX-22)
        ball.center = p
        ball.velocity = .zero
        ball.kick(.zero)
        precondition(ball.velocity == .zero)
        ball.kick(p)
        precondition(ball.velocity.x<0 && ball.velocity.y<0)
        ball.begin(p)
        ball.step(target,0.03)
        for _ in 0..<20 { ball.step(target,0.05) }
        ball.end()
        precondition(hypot(ball.velocity.x,ball.velocity.y)<0.01)
        print("Tap, threshold, offset, throw, decay, bounce, paw range and stop passed")
    }
}
