import AppKit
import Carbon.HIToolbox

final class DesktopCursor {
    enum Style: String {
        case system = "System", dot = "Black Dot", paw = "Cat Paw", hidden = "Hidden"
    }

    private(set) var style = Style.system
    var overlayVisible: Bool { panel.isVisible && panel.ignoresMouseEvents }
    private var timer: Timer?
    private var hotKey: EventHotKeyRef?
    private var handler: EventHandlerRef?
    var onToggle: (() -> Void)?

    private let panel: NSPanel = {
        let p = NSPanel(contentRect: NSRect(x: 0, y: 0, width: 32, height: 32),
                        styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
        p.level = .screenSaver
        p.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .ignoresCycle, .stationary]
        p.ignoresMouseEvents = true
        p.hidesOnDeactivate = false
        p.isOpaque = false
        p.backgroundColor = .clear
        p.hasShadow = false
        p.contentView = NSImageView(frame: p.contentView!.bounds)
        return p
    }()

    // Match win.rs in logical points, with a top-left origin and hotspot (15,15).
    private func image(_ style: Style) -> NSImage {
        let circles: [(CGFloat, CGFloat, CGFloat)] = style == .dot
            ? [(15,15,5)] : [(15,19,6), (6,13,3), (12,7,3), (20,7,3), (25,13,3)]
        return NSImage(size: panel.frame.size, flipped: true) { _ in
            NSColor.black.setFill()
            for (x,y,r) in circles {
                NSBezierPath(ovalIn: NSRect(x:x-r, y:y-r, width:2*r, height:2*r)).fill()
            }
            return true
        }
    }

    private func follow() {
        let mouse = NSEvent.mouseLocation
        let origin = NSPoint(x: mouse.x - 15, y: mouse.y - 17)
        if panel.frame.origin != origin { panel.setFrameOrigin(origin) }
    }

    // CoreGraphics counts hide/show calls. Own exactly one hide across custom styles.
    @discardableResult func apply(_ next: Style) -> Bool {
        guard next != style else { return true }
        if next == .system {
            guard CGDisplayShowCursor(CGMainDisplayID()) == .success else { return false }
        } else if style == .system {
            guard CGDisplayHideCursor(CGMainDisplayID()) == .success else { return false }
        }
        style = next
        timer?.invalidate()
        timer = nil
        if next == .system || next == .hidden {
            panel.orderOut(nil)
        } else {
            (panel.contentView as? NSImageView)?.image = image(next)
            follow()
            panel.orderFrontRegardless()
            let tracker = Timer(timeInterval: 1.0/120, repeats: true) { [weak self] _ in self?.follow() }
            RunLoop.main.add(tracker, forMode: .common)
            timer = tracker
        }
        return true
    }

    func registerShortcut() {
        var event = EventTypeSpec(eventClass: OSType(kEventClassKeyboard), eventKind: UInt32(kEventHotKeyPressed))
        let id = EventHotKeyID(signature: 0x43415443, id: 1)
        guard RegisterEventHotKey(UInt32(kVK_ANSI_C), UInt32(controlKey | optionKey), id,
                                  GetApplicationEventTarget(), 0, &hotKey) == noErr else { return }
        InstallEventHandler(GetApplicationEventTarget(), { _, event, context in
            var key = EventHotKeyID()
            guard let context, GetEventParameter(event, EventParamName(kEventParamDirectObject),
                EventParamType(typeEventHotKeyID), nil, MemoryLayout<EventHotKeyID>.size, nil, &key) == noErr,
                key.signature == 0x43415443, key.id == 1 else { return OSStatus(eventNotHandledErr) }
            Unmanaged<DesktopCursor>.fromOpaque(context).takeUnretainedValue().onToggle?()
            return noErr
        }, 1, &event, Unmanaged.passUnretained(self).toOpaque(), &handler)
    }

    func stop() {
        apply(.system)
        if let hotKey { UnregisterEventHotKey(hotKey) }
        if let handler { RemoveEventHandler(handler) }
    }
}
