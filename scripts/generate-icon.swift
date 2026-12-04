#!/usr/bin/env swift
import AppKit
import CoreGraphics
import Foundation

let rootDir = URL(fileURLWithPath: FileManager.default.currentDirectoryPath)
let resourcesDir = rootDir.appendingPathComponent("Resources", isDirectory: true)
let iconsetDir = resourcesDir.appendingPathComponent("AppIcon.iconset", isDirectory: true)
let icnsURL = resourcesDir.appendingPathComponent("AppIcon.icns")

try FileManager.default.createDirectory(at: resourcesDir, withIntermediateDirectories: true)
try? FileManager.default.removeItem(at: iconsetDir)
try FileManager.default.createDirectory(at: iconsetDir, withIntermediateDirectories: true)

func drawIcon(size: Int) -> NSImage {
    let s = CGFloat(size)
    let image = NSImage(size: NSSize(width: s, height: s))
    image.lockFocus()

    guard let ctx = NSGraphicsContext.current?.cgContext else {
        image.unlockFocus()
        return image
    }

    ctx.interpolationQuality = .high
    ctx.setAllowsAntialiasing(true)
    ctx.setShouldAntialias(true)

    let scale = s / 1024.0
    ctx.scaleBy(x: scale, y: scale)

    // 1. macOS squircle body (824x824 centered in 1024x1024)
    let tileRect = CGRect(x: 100, y: 100, width: 824, height: 824)
    let tilePath = CGPath(roundedRect: tileRect, cornerWidth: 185, cornerHeight: 185, transform: nil)

    ctx.saveGState()
    ctx.setShadow(offset: CGSize(width: 0, height: -18), blur: 36, color: CGColor(red: 0, green: 0, blue: 0, alpha: 0.36))
    ctx.addPath(tilePath)
    ctx.setFillColor(CGColor(red: 0.09, green: 0.12, blue: 0.24, alpha: 1))
    ctx.fillPath()
    ctx.restoreGState()

    // Gradient fill inside tile
    ctx.saveGState()
    ctx.addPath(tilePath)
    ctx.clip()

    let colorSpace = CGColorSpaceCreateDeviceRGB()
    let bgColors = [
        CGColor(red: 0.08, green: 0.11, blue: 0.23, alpha: 1.0),
        CGColor(red: 0.13, green: 0.19, blue: 0.38, alpha: 1.0),
        CGColor(red: 0.17, green: 0.28, blue: 0.52, alpha: 1.0)
    ] as CFArray
    if let grad = CGGradient(colorsSpace: colorSpace, colors: bgColors, locations: [0.0, 0.55, 1.0]) {
        ctx.drawLinearGradient(
            grad,
            start: CGPoint(x: 512, y: 100),
            end: CGPoint(x: 512, y: 924),
            options: []
        )
    }

    // Subtle radial glow near top center
    let glowColors = [
        CGColor(red: 0.20, green: 0.85, blue: 0.72, alpha: 0.28),
        CGColor(red: 0.20, green: 0.85, blue: 0.72, alpha: 0.0)
    ] as CFArray
    if let glow = CGGradient(colorsSpace: colorSpace, colors: glowColors, locations: [0.0, 1.0]) {
        ctx.drawRadialGradient(
            glow,
            startCenter: CGPoint(x: 512, y: 690),
            startRadius: 10,
            endCenter: CGPoint(x: 512, y: 690),
            endRadius: 340,
            options: []
        )
    }
    ctx.restoreGState()

    // Subtle top rim stroke
    ctx.saveGState()
    ctx.addPath(tilePath)
    ctx.setStrokeColor(CGColor(red: 1, green: 1, blue: 1, alpha: 0.18))
    ctx.setLineWidth(4)
    ctx.strokePath()
    ctx.restoreGState()

    // 2. Inner screen frame
    let screenRect = CGRect(x: 222, y: 272, width: 580, height: 460)
    let screenPath = CGPath(roundedRect: screenRect, cornerWidth: 48, cornerHeight: 48, transform: nil)

    ctx.saveGState()
    ctx.setShadow(offset: CGSize(width: 0, height: -10), blur: 24, color: CGColor(red: 0, green: 0, blue: 0, alpha: 0.35))
    ctx.addPath(screenPath)
    ctx.setFillColor(CGColor(red: 0.06, green: 0.09, blue: 0.18, alpha: 0.88))
    ctx.fillPath()
    ctx.restoreGState()

    ctx.saveGState()
    ctx.addPath(screenPath)
    ctx.setStrokeColor(CGColor(red: 1, green: 1, blue: 1, alpha: 0.14))
    ctx.setLineWidth(4)
    ctx.strokePath()
    ctx.restoreGState()

    // 3. Four corner L-brackets (Sky Blue)
    let cornerColor = CGColor(red: 0.42, green: 0.72, blue: 1.0, alpha: 1.0)
    let arm: CGFloat = 68
    let cornerInset: CGFloat = 24
    let rMinX = screenRect.minX + cornerInset
    let rMaxX = screenRect.maxX - cornerInset
    let rMinY = screenRect.minY + cornerInset
    let rMaxY = screenRect.maxY - cornerInset

    func strokeBracket(_ p1: CGPoint, _ corner: CGPoint, _ p2: CGPoint) {
        ctx.saveGState()
        ctx.setShadow(offset: .zero, blur: 16, color: CGColor(red: 0.42, green: 0.72, blue: 1.0, alpha: 0.65))
        ctx.setStrokeColor(cornerColor)
        ctx.setLineWidth(20)
        ctx.setLineCap(.round)
        ctx.setLineJoin(.round)
        ctx.move(to: p1)
        ctx.addLine(to: corner)
        ctx.addLine(to: p2)
        ctx.strokePath()
        ctx.restoreGState()
    }

    // Top-Left
    strokeBracket(CGPoint(x: rMinX, y: rMaxY - arm), CGPoint(x: rMinX, y: rMaxY), CGPoint(x: rMinX + arm, y: rMaxY))
    // Top-Right
    strokeBracket(CGPoint(x: rMaxX - arm, y: rMaxY), CGPoint(x: rMaxX, y: rMaxY), CGPoint(x: rMaxX, y: rMaxY - arm))
    // Bottom-Left
    strokeBracket(CGPoint(x: rMinX, y: rMinY + arm), CGPoint(x: rMinX, y: rMinY), CGPoint(x: rMinX + arm, y: rMinY))
    // Bottom-Right
    strokeBracket(CGPoint(x: rMaxX - arm, y: rMinY), CGPoint(x: rMaxX, y: rMinY), CGPoint(x: rMaxX, y: rMinY + arm))

    // 4. Four active edge bars (Vibrant Teal/Mint, leaving clear gap from corners)
    let edgeColor = CGColor(red: 0.22, green: 0.92, blue: 0.75, alpha: 1.0)
    let topEdgeColor = CGColor(red: 0.45, green: 0.98, blue: 0.84, alpha: 1.0)

    func drawEdgeBar(rect: CGRect, color: CGColor, glowAlpha: CGFloat) {
        let p = CGPath(roundedRect: rect, cornerWidth: min(rect.width, rect.height) / 2, cornerHeight: min(rect.width, rect.height) / 2, transform: nil)
        ctx.saveGState()
        ctx.setShadow(offset: .zero, blur: 18, color: CGColor(red: 0.22, green: 0.92, blue: 0.75, alpha: glowAlpha))
        ctx.addPath(p)
        ctx.setFillColor(color)
        ctx.fillPath()
        ctx.restoreGState()
    }

    let hLen: CGFloat = 210
    let vLen: CGFloat = 148
    let barThick: CGFloat = 20

    // Top Edge (highlighted active)
    drawEdgeBar(
        rect: CGRect(x: screenRect.midX - hLen / 2, y: rMaxY - barThick / 2, width: hLen, height: barThick),
        color: topEdgeColor,
        glowAlpha: 0.85
    )
    // Bottom Edge
    drawEdgeBar(
        rect: CGRect(x: screenRect.midX - hLen / 2, y: rMinY - barThick / 2, width: hLen, height: barThick),
        color: edgeColor,
        glowAlpha: 0.55
    )
    // Left Edge
    drawEdgeBar(
        rect: CGRect(x: rMinX - barThick / 2, y: screenRect.midY - vLen / 2, width: barThick, height: vLen),
        color: edgeColor,
        glowAlpha: 0.55
    )
    // Right Edge
    drawEdgeBar(
        rect: CGRect(x: rMaxX - barThick / 2, y: screenRect.midY - vLen / 2, width: barThick, height: vLen),
        color: edgeColor,
        glowAlpha: 0.55
    )

    // 5. Crisp macOS arrow cursor pointing up at the top edge
    let tip = CGPoint(x: 520, y: 694)
    let cursorPath = CGMutablePath()
    cursorPath.move(to: tip)
    cursorPath.addLine(to: CGPoint(x: tip.x, y: tip.y - 238))
    cursorPath.addLine(to: CGPoint(x: tip.x + 56, y: tip.y - 184))
    cursorPath.addLine(to: CGPoint(x: tip.x + 96, y: tip.y - 270))
    cursorPath.addLine(to: CGPoint(x: tip.x + 132, y: tip.y - 252))
    cursorPath.addLine(to: CGPoint(x: tip.x + 92, y: tip.y - 166))
    cursorPath.addLine(to: CGPoint(x: tip.x + 168, y: tip.y - 164))
    cursorPath.closeSubpath()

    ctx.saveGState()
    ctx.setShadow(offset: CGSize(width: 0, height: -12), blur: 24, color: CGColor(red: 0, green: 0, blue: 0, alpha: 0.45))
    ctx.addPath(cursorPath)
    ctx.setFillColor(CGColor(red: 1, green: 1, blue: 1, alpha: 1))
    ctx.fillPath()
    ctx.restoreGState()

    ctx.saveGState()
    ctx.addPath(cursorPath)
    ctx.setStrokeColor(CGColor(red: 0.08, green: 0.11, blue: 0.22, alpha: 0.9))
    ctx.setLineWidth(10)
    ctx.setLineJoin(.round)
    ctx.strokePath()
    ctx.restoreGState()

    image.unlockFocus()
    return image
}

let specs: [(name: String, pixels: Int)] = [
    ("icon_16x16.png", 16),
    ("icon_16x16@2x.png", 32),
    ("icon_32x32.png", 32),
    ("icon_32x32@2x.png", 64),
    ("icon_128x128.png", 128),
    ("icon_128x128@2x.png", 256),
    ("icon_256x256.png", 256),
    ("icon_256x256@2x.png", 512),
    ("icon_512x512.png", 512),
    ("icon_512x512@2x.png", 1024)
]

for spec in specs {
    let img = drawIcon(size: spec.pixels)
    let rep = NSBitmapImageRep(
        bitmapDataPlanes: nil,
        pixelsWide: spec.pixels,
        pixelsHigh: spec.pixels,
        bitsPerSample: 8,
        samplesPerPixel: 4,
        hasAlpha: true,
        isPlanar: false,
        colorSpaceName: .deviceRGB,
        bytesPerRow: 0,
        bitsPerPixel: 0
    )!
    rep.size = NSSize(width: spec.pixels, height: spec.pixels)
    NSGraphicsContext.saveGraphicsState()
    NSGraphicsContext.current = NSGraphicsContext(bitmapImageRep: rep)
    img.draw(in: NSRect(x: 0, y: 0, width: spec.pixels, height: spec.pixels))
    NSGraphicsContext.restoreGraphicsState()

    guard let pngData = rep.representation(using: .png, properties: [:]) else {
        fatalError("Failed to encode PNG for \(spec.name)")
    }
    try pngData.write(to: iconsetDir.appendingPathComponent(spec.name))
}

// Keep a 512px preview PNG temporarily or run iconutil
let process = Process()
process.executableURL = URL(fileURLWithPath: "/usr/bin/iconutil")
process.arguments = ["-c", "icns", iconsetDir.path, "-o", icnsURL.path]
try process.run()
process.waitUntilExit()
guard process.terminationStatus == 0 else {
    fatalError("iconutil failed with status \(process.terminationStatus)")
}

// Clean temporary iconset directory
try? FileManager.default.removeItem(at: iconsetDir)
print("Generated \(icnsURL.path)")
