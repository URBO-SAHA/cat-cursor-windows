import AppKit
import simd

// A cat living on a desktop. desk <layers folder> <from> <to> [scale] writes raw 1080x1920 frames.
// Everything is placed in desktop points, y down, on a 1900 x 1117 desktop.
let dir = CommandLine.arguments[1], from = Double(CommandLine.arguments[2])!, to = Double(CommandLine.arguments[3])!
let W = 1080, H = 1920, DW: CGFloat = 1900, DH: CGFloat = 1117, fps = 60.0, END = 25.0
let srgb = CGColorSpace(name: CGColorSpace.sRGB)!
let c = CGContext(data: nil, width: W, height: H, bitsPerComponent: 8, bytesPerRow: W * 4, space: srgb, bitmapInfo: CGImageAlphaInfo.premultipliedFirst.rawValue | CGBitmapInfo.byteOrder32Little.rawValue)!
c.interpolationQuality = .high
var layers: [String: CGImage] = [:]
for n in ["bg", "frame", "page", "sheet", "player", "note", "mail", "file", "trash"] {
    let s = NSImage(contentsOfFile: "\(dir)/\(n).png")!.cgImage(forProposedRect: nil, context: nil, hints: nil)!
    let x = CGContext(data: nil, width: s.width, height: s.height, bitsPerComponent: 8, bytesPerRow: 0, space: srgb, bitmapInfo: c.bitmapInfo.rawValue)!   // unpack once
    x.draw(s, in: CGRect(x: 0, y: 0, width: s.width, height: s.height)); layers[n] = x.makeImage()!
}
func ease(_ x: Double) -> CGFloat { let t = min(max(x, 0), 1); return CGFloat(t * t * (3 - 2 * t)) }
func span(_ t: Double, _ a: Double, _ b: Double, _ i: Double = 0.25, _ o: Double = 0.25) -> CGFloat { ease((t - a) / i) * (1 - ease((t - b + o) / o)) }
func R(_ x: CGFloat, _ y: CGFloat, _ w: CGFloat, _ h: CGFloat) -> CGRect { CGRect(x: x, y: DH - y - h, width: w, height: h) }
func rounded(_ r: CGRect, _ q: CGFloat) -> CGPath { CGPath(roundedRect: r, cornerWidth: min(q, r.width / 2, r.height / 2), cornerHeight: min(q, r.width / 2, r.height / 2), transform: nil) }
func fill(_ r: CGRect, _ q: CGFloat, _ k: NSColor) { c.addPath(rounded(r, q)); c.setFillColor(k.cgColor); c.fillPath() }
func put(_ n: String, _ x: CGFloat, _ y: CGFloat, w: CGFloat? = nil) { let i = layers[n]!, a = CGFloat(i.width) / 2.5, b = CGFloat(i.height) / 2.5, k = (w ?? a) / a; c.draw(i, in: R(x, y, a * k, b * k)) }
func window(_ n: String, _ x: CGFloat, _ y: CGFloat, _ w: CGFloat, _ h: CGFloat, _ q: CGFloat = 12, deep: CGFloat = 1) {
    c.saveGState(); c.setShadow(offset: CGSize(width: 0, height: -18 * zoom * deep), blur: 44 * zoom * deep, color: NSColor(white: 0, alpha: 0.42).cgColor); fill(R(x + 1, y + 1, w - 2, h - 2), q, .white); c.restoreGState(); put(n, x, y)
}
func text(_ s: String, _ x: CGFloat, _ y: CGFloat, _ size: CGFloat, _ w: NSFont.Weight, _ col: NSColor, align: CGFloat = 0.5) {
    let old = NSGraphicsContext.current; NSGraphicsContext.current = NSGraphicsContext(cgContext: c, flipped: false)
    let a = NSAttributedString(string: s, attributes: [.font: NSFont.systemFont(ofSize: size, weight: w), .foregroundColor: col]), z = a.size()
    a.draw(at: CGPoint(x: x - z.width * align, y: y - z.height / 2)); NSGraphicsContext.current = old
}

// The pointer's day: time, x, y
let path: [(Double, CGFloat, CGFloat)] = [(0, 130, 1010), (0.5, 130, 1010), (1.7, 400, 660), (5.0, 400, 660), (6.0, 1118, 384), (7.7, 1118, 384), (8.7, 1512, 124), (9.5, 1512, 124), (10.5, 1255, 800), (10.9, 1255, 800), (12.1, 1235, 1062), (12.7, 1235, 1062), (13.7, 1640, 660), (17.2, 1640, 660), (17.7, 1600, 692), (30, 1600, 692)]
let clicks = [6.2, 6.6, 7.0, 9.0, 10.8], volumes = [14.0, 14.8], grab = 10.8, drop = 12.15
func pointer(_ t: Double) -> CGPoint {
    var p = CGPoint(x: path[0].1, y: path[0].2)
    for i in 1..<path.count where t >= path[i - 1].0 { let a = path[i - 1], b = path[i], k = ease((t - a.0) / (b.0 - a.0)), bow = sin(.pi * k) * 26 * (i % 2 == 0 ? 1 : -1); p = CGPoint(x: a.1 + (b.1 - a.1) * k, y: a.2 + (b.2 - a.2) * k + (hypot(b.1 - a.1, b.2 - a.2) > 40 ? bow : 0)) }
    if t > 15.9, t < 17.1 { p.x += 34 * CGFloat(sin((t - 15.9) * 2 * .pi * 3)) }
    return p
}
// The camera: time, zoom, how far it looks above and to the right of the pointer
let shotsZ: [(Double, CGFloat, CGFloat, CGFloat)] = [(0, 1.74, 40, 0), (1.6, 2.1, 60, -20), (5.0, 2.1, 60, 0), (5.8, 2.0, 30, 70), (6.3, 2.4, 60, 90), (7.6, 2.4, 60, 90), (8.5, 2.15, 0, 140), (9.6, 2.15, 0, 140), (10.4, 1.9, 60, 30), (12.6, 2.3, 40, 30), (13.6, 2.05, 100, 0), (15.6, 2.05, 100, 0), (16.6, 2.7, 60, 0), (17.8, 2.7, 60, 0), (21.5, 3.1, 30, 0), (30, 3.2, 30, 0)]
let captions: [(Double, Double, String)] = [(0.3, 2.3, "There's a cat living on my desktop"), (2.6, 4.9, "It reads with me"), (6.0, 7.7, "It does the budget"), (8.3, 9.8, "It declines meetings"), (10.7, 12.6, "It takes out the trash"), (13.6, 15.7, "It has opinions about volume"), (16.0, 18.0, "And when the day is done…")]

let cat = Style.builtins.first { $0.id == "marmalade" }!
let f = Follower(); f.size = 1.12; f.jump(to: CGPoint(x: 60, y: DH - 1030))
var zoom: CGFloat = 1.74, cam = CGPoint(x: 330, y: 560), camV = CGPoint.zero, last = -1.0, scrolled: CGFloat = 0, speed: CGFloat = 0, napped = false, filePos = CGPoint(x: 1313, y: 770), noteV = CGPoint.zero, notePos = CGPoint(x: 1535, y: 44), noteTilt: CGFloat = 0

func drawCat() {
    let a = f.anim, k = f.size, b = f.pos
    let r = buildRig(a.pose, style: cat, heading: a.heading + a.spin, eyes: a.eyes, spinner: -1, time: a.time)
    c.saveGState(); c.translateBy(x: b.x - CGFloat(originU.x) * k, y: b.y - CGFloat(originU.y) * k); c.scaleBy(x: k, y: k)
    if let i = Renderer.shared.image(r, crop: CGRect(x: 0, y: 0, width: 240, height: 220), scale: k * zoom) { c.draw(i, in: CGRect(x: 0, y: 0, width: CGFloat(i.width) / (k * zoom), height: CGFloat(i.height) / (k * zoom))) }
    Effects.draw(c, a, r, cat); c.restoreGState()
}

for n in 0..<Int(min(to, END) * fps) {
    let t = Double(n) / fps, p = pointer(t)
    var m = MouseSample(); m.p = CGPoint(x: p.x, y: DH - p.y)
    m.leftClicks = clicks.contains { last < $0 && t >= $0 } ? 1 : 0
    m.left = clicks.contains { t >= $0 && t < $0 + 0.1 } || (t >= grab && t < drop)
    let rolling = t > 2.5 && t < 4.7
    speed += ((rolling ? 7.6 : 0) - speed) * 0.09; scrolled += speed; if speed > 0.9 { m.scroll = rolling ? 6 : 0 }
    if volumes.contains(where: { last < $0 && t >= $0 }) { m.volume = t < 14.5 ? 0.45 : 1 }
    if t >= 18.0, !napped { napped = true; for _ in 0..<Int(38.4 * 60) { var q = MouseSample(); q.p = m.p; f.step(1 / 60, q) } }
    last = t; f.step(1 / fps, m)
    if t >= grab, t < drop { filePos.x += (p.x + 58 - filePos.x) * 0.35; filePos.y += (p.y - 30 - filePos.y) * 0.35 }
    if t >= 9.08 { if noteV == .zero { noteV = CGPoint(x: 260, y: -330) }; noteV.y += 2300 / 60; notePos.x += noteV.x / 60; notePos.y += noteV.y / 60; noteTilt -= 0.05 }

    // camera on a soft spring, with the slight drift of a hand
    var z = shotsZ[0].1, up = shotsZ[0].2, side: CGFloat = 0
    for i in 1..<shotsZ.count where t >= shotsZ[i - 1].0 { let a = shotsZ[i - 1], b = shotsZ[i], k = ease((t - a.0) / (b.0 - a.0)); z = a.1 + (b.1 - a.1) * k; up = a.2 + (b.2 - a.2) * k; side = a.3 + (b.3 - a.3) * k }
    zoom = z
    let hw = CGFloat(W) / 2 / z, hh = CGFloat(H) / 2 / z, w: CGFloat = 6.5, h = CGFloat(1 / fps)
    let aim = CGPoint(x: p.x + side + 6 * CGFloat(sin(t * 0.9)), y: p.y - up + 5 * CGFloat(sin(t * 0.7 + 1)))
    camV.x += (w * w * (aim.x - cam.x) - 2 * w * camV.x) * h; camV.y += (w * w * (aim.y - cam.y) - 2 * w * camV.y) * h
    cam.x += camV.x * h; cam.y += camV.y * h
    cam.x = min(max(cam.x, hw), DW - hw); cam.y = min(max(cam.y, hh), DH - hh)
    guard t >= from else { continue }

    c.saveGState()
    c.scaleBy(x: z, y: z); c.translateBy(x: hw - cam.x, y: hh - (DH - cam.y))
    c.interpolationQuality = .medium
    put("bg", 0, 0)
    text(t < 17 ? "Sun 9:\(String(format: "%02d", 2 + Int(t * 2.4)))" : "Sun 22:\(String(format: "%02d", 10 + Int((t - 17) * 3)))", 1880, DH - 14, 13.5, .medium, NSColor(white: 0.1, alpha: 1), align: 1)

    // recipe page
    window("frame", 70, 90, 620, 830)
    c.saveGState(); c.addPath(CGPath(rect: R(70, 154, 620, 766), transform: nil)); c.addPath(rounded(R(70, 142, 620, 778), 12)); c.clip()
    c.restoreGState(); c.saveGState(); c.addPath(rounded(R(70, 130, 620, 790), 12)); c.clip(); c.clip(to: R(70, 142, 620, 778)); put("page", 70, 142 - scrolled); c.restoreGState()
    let bar = CGFloat(0.35) + 0.4 * min(1, speed / 6); fill(R(680, 152 + scrolled / 2300 * 766, 6, 240), 3, NSColor(white: 0.2, alpha: bar))
    window("mail", 740, 590, 470, 386)

    // budget: every tap adds a zero
    window("sheet", 780, 110, 660, 388)
    let taps = clicks.prefix(3).filter { t >= $0 + 0.07 }.count
    fill(R(1140, 331, 149, 41), 0, NSColor(hex: taps > 0 ? "FFF1C9" : "FFFFFF")); c.setStrokeColor(NSColor(hex: "2F9E78").cgColor); c.setLineWidth(2.5); c.stroke(R(1140, 331, 149, 41))
    let since = t - (clicks.prefix(3).last { t >= $0 + 0.07 } ?? -9) - 0.07
    text(["$12", "$120", "$1,200", "$12,000"][taps], 1275, DH - 351.5, 15 * (1 + 0.45 * CGFloat(exp(-since * 9))), .bold, NSColor(hex: "1D1D1F"), align: 1)
    if taps > 0 { text(["", "Hmm", "Essential", "Approved"][taps], 1304, DH - 351.5, 15, .semibold, NSColor(hex: "2F9E78"), align: 0) }

    // music player
    let playing = ease((t - 13.7) / 0.3) * (1 - ease((t - 18.2) / 2.5)), loud: CGFloat = t < 14.05 ? 0.4 : t < 14.85 ? 0.65 : 1
    c.saveGState(); c.setShadow(offset: CGSize(width: 0, height: -18 * z), blur: 44 * z, color: NSColor(white: 0, alpha: 0.42).cgColor); fill(R(1481, 201, 378, 518), 12, NSColor(hex: "1F2430")); c.restoreGState(); put("player", 1480, 200)
    fill(R(1496, 600, 348, 5), 2.5, NSColor(hex: "3A4152")); fill(R(1496, 600, 60 + 7 * CGFloat(max(0, min(t, 19) - 13.7)), 5), 2.5, NSColor(hex: "F2A65A"))
    for i in 0..<24 { let q = abs(sin(t * (5 + Double(i % 5)) + Double(i) * 1.7)), v = 4 + 52 * CGFloat(q) * playing * loud; fill(R(1498 + CGFloat(i) * 14.6, 690 - v, 8, v), 4, NSColor(hex: i % 3 == 0 ? "F2A65A" : "C4574F")) }

    // trash and file
    let gulp = CGFloat(exp(-max(0, t - drop) * 7)) * (t >= drop ? 1 : 0) * CGFloat(cos((t - drop) * 24)), near = t > grab && t < drop ? ease(1 - Double(hypot(filePos.x - 1292, filePos.y - 1058)) / 140) : 0
    c.saveGState(); let tc = CGPoint(x: 1294, y: DH - 1090); c.translateBy(x: tc.x, y: tc.y); c.scaleBy(x: 1 + 0.14 * near + 0.2 * gulp, y: 1 + 0.14 * near - 0.2 * gulp); c.translateBy(x: -tc.x, y: -tc.y); put("trash", 1262, 1022); c.restoreGState()
    let gone = ease((t - drop) / 0.22)
    if gone < 1 {
        let k = 1 - gone * 0.85, on = t >= grab, fx = filePos.x + (1292 - filePos.x) * gone, fy = filePos.y + (1050 - filePos.y) * gone
        c.saveGState(); c.setAlpha(1 - gone * 0.6); c.translateBy(x: fx, y: DH - fy); c.scaleBy(x: k, y: k); c.translateBy(x: -fx, y: -(DH - fy))
        if on { fill(R(fx - 52, fy - 58, 104, 112), 12, NSColor(white: 0, alpha: 0.18)) }
        put("file", fx - 60, fy - 68)
        let label = R(fx - 78, fy + 62, 156, 24); if on { fill(label, 7, NSColor(hex: "0A64DC")) }
        text("final_FINAL_v7.pdf", fx, label.midY, 14.5, .semibold, .white); c.restoreGState()
    }

    // notification
    if t > 7.5, notePos.y < 1300 {
        let slide = 380 * (1 - ease((t - 7.6) / 0.35)), x = notePos.x + slide, y = notePos.y, mid = CGPoint(x: x + 175, y: DH - y - 39)
        c.saveGState(); c.translateBy(x: mid.x, y: mid.y); c.rotate(by: noteTilt); c.translateBy(x: -mid.x, y: -mid.y); window("note", x, y, 350, 78, 18, deep: 0.6); c.restoreGState()
    }
    if t > 13.8, t < 15.8 {            // volume slider
        c.saveGState(); c.setAlpha(span(t, 13.8, 15.8)); let v: CGFloat = 0.3 + 0.25 * ease((t - 13.98) / 0.2) + 0.42 * ease((t - 14.78) / 0.2)
        fill(R(1800, 300, 30, 200), 15, NSColor(white: 1, alpha: 0.35)); c.addPath(rounded(R(1800, 300, 30, 200), 15)); c.clip(); c.setFillColor(NSColor.white.cgColor); c.fill(R(1800, 300 + 200 * (1 - v), 30, 200 * v)); c.restoreGState()
    }

    // evening comes, screens stay a little warm, the cat stays readable
    let night = ease((t - 17.6) / 2.6)
    if night > 0 {
        c.setBlendMode(.multiply); c.setFillColor(NSColor(srgbRed: 1 - 0.72 * night, green: 1 - 0.66 * night, blue: 1 - 0.42 * night, alpha: 1).cgColor); c.fill(CGRect(x: 0, y: 0, width: DW, height: DH)); c.setBlendMode(.normal)
        let glow = CGGradient(colorsSpace: srgb, colors: [NSColor(srgbRed: 1, green: 0.72, blue: 0.38, alpha: 0.5 * night).cgColor, NSColor(srgbRed: 1, green: 0.6, blue: 0.3, alpha: 0).cgColor] as CFArray, locations: [0, 1])!
        let g = CGPoint(x: f.pos.x + 10, y: f.pos.y + 25); c.setBlendMode(.screen); c.drawRadialGradient(glow, startCenter: g, startRadius: 0, endCenter: g, endRadius: 230, options: []); c.setBlendMode(.normal)
    }
    drawCat()
    if t < 17.6 { let d = m.p; c.setFillColor(NSColor.white.cgColor); c.fillEllipse(in: CGRect(x: d.x - 4, y: d.y - 4, width: 8, height: 8)); c.setFillColor(NSColor(white: 0.2, alpha: 1).cgColor); c.fillEllipse(in: CGRect(x: d.x - 2.8, y: d.y - 2.8, width: 5.6, height: 5.6)) }
    c.restoreGState()

    for (a, b, s) in captions where t >= a && t < b {
        let k = span(t, a, b, 0.22, 0.2), font = NSFont.systemFont(ofSize: 50, weight: .bold), w = (s as NSString).size(withAttributes: [.font: font]).width + 68
        c.saveGState(); c.setAlpha(k); let r = CGRect(x: 540 - w / 2, y: (a < 1 || a == 10.7 ? 1500 : 430) - 14 * (1 - k), width: w, height: 98); fill(r, 30, NSColor(white: 0.07, alpha: 0.82)); text(s, 540, r.midY, 50, .bold, .white); c.restoreGState()
    }
    let out = ease((t - 20.8) / 0.6)
    if out > 0 { c.saveGState(); c.setAlpha(out); c.setShadow(offset: .zero, blur: 30, color: NSColor(white: 0, alpha: 0.7).cgColor); text("Cat Cursor", 540, 1520 - 20 * (1 - out), 118, .heavy, .white); text("Free for Mac", 540, 1420 - 20 * (1 - out), 50, .semibold, NSColor(white: 1, alpha: 0.9)); c.restoreGState() }
    if t < 0.3 || t > END - 0.5 { c.setFillColor(NSColor(white: 0, alpha: max(1 - ease(t / 0.3), ease((t - END + 0.5) / 0.45))).cgColor); c.fill(CGRect(x: 0, y: 0, width: W, height: H)) }
    fwrite(c.data!, 1, W * H * 4, stdout)
}
