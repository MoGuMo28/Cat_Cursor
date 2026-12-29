import WidgetKit
import SwiftUI
import UIKit

struct PetEntry: TimelineEntry {
    let date: Date
    var number: Int { Int(date.timeIntervalSince1970 / 3600) % 7 }
}

struct Provider: TimelineProvider {
    func placeholder(in context: Context) -> PetEntry { PetEntry(date: Date()) }
    func getSnapshot(in context: Context, completion: @escaping (PetEntry) -> Void) {
        completion(placeholder(in: context))
    }
    func getTimeline(in context: Context, completion: @escaping (Timeline<PetEntry>) -> Void) {
        let now = Date()
        let entries = (0..<8).map { PetEntry(date: now.addingTimeInterval(Double($0)*3600)) }
        completion(Timeline(entries: entries, policy: .atEnd))
    }
}

struct PetView: View {
    let entry: PetEntry
    var body: some View {
        VStack(spacing: 2) {
            if let sheet = UIImage(named: "pets")?.cgImage,
               let crop = sheet.cropping(to: CGRect(x: CGFloat(128 * entry.number), y: 0, width: 128, height: 128)) {
                Image(uiImage: UIImage(cgImage: crop)).resizable().scaledToFit()
            }
            Text("Cat Cursor").font(.system(.caption, design: .rounded, weight: .semibold))
        }
        .containerBackground(for: .widget) { Color(red: 1, green: 0.96, blue: 0.84) }
    }
}

@main
struct PetWidget: Widget {
    var body: some WidgetConfiguration {
        StaticConfiguration(kind: "CatCursorPet", provider: Provider()) { PetView(entry: $0) }
            .configurationDisplayName("Cat Cursor")
            .description("Meet a different friend each hour. Tap to play.")
            .supportedFamilies([.systemSmall])
    }
}
