import math
from PIL import Image, ImageDraw, ImageFilter, ImageFont

SIZE = 1024
img = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
draw = ImageDraw.Draw(img)

# Rounded squircle background with rich dark-slate to deep-teal gradient
pad = 48
radius = 220

mask = Image.new("L", (SIZE, SIZE), 0)
mdraw = ImageDraw.Draw(mask)
mdraw.rounded_rectangle([pad, pad, SIZE - pad, SIZE - pad], radius=radius, fill=255)

grad = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
gpx = grad.load()
for y in range(SIZE):
    t = y / (SIZE - 1)
    r = int(15 + (9 - 15) * t)
    g = int(23 + (34 - 23) * t)
    b = int(42 + (54 - 42) * t)
    for x in range(SIZE):
        # subtle diagonal sheen
        d = (x / SIZE) * 0.35 + t * 0.65
        rr = min(255, int(14 + 12 * (1 - d)))
        gg = min(255, int(28 + 26 * (1 - d)))
        bb = min(255, int(48 + 38 * (1 - d)))
        gpx[x, y] = (rr, gg, bb, 255)

img.paste(grad, (0, 0), mask)

# Subtle outer rim border
border_layer = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
bdraw = ImageDraw.Draw(border_layer)
bdraw.rounded_rectangle(
    [pad + 6, pad + 6, SIZE - pad - 6, SIZE - pad - 6],
    radius=radius - 6,
    outline=(56, 239, 175, 110),
    width=12,
)
img = Image.alpha_composite(img, border_layer)

# Soft emerald-cyan glow behind the C arc
glow = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
gdraw = ImageDraw.Draw(glow)
cx, cy = SIZE // 2, SIZE // 2 + 10
gdraw.ellipse([cx - 270, cy - 270, cx + 270, cy + 270], fill=(16, 210, 165, 90))
glow = glow.filter(ImageFilter.GaussianBlur(90))
img = Image.alpha_composite(img, glow)

# Draw stylized open ring ("C" / disk drive sweep arc)
arc_layer = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
adraw = ImageDraw.Draw(arc_layer)

R_outer = 290
thickness = 92
R_mid = R_outer - thickness // 2

# Smooth gradient arc from 42 deg to 318 deg (open on right like a crisp "C")
start_deg = 42
end_deg = 318
steps = 360
for i in range(steps + 1):
    frac = i / steps
    ang = math.radians(start_deg + (end_deg - start_deg) * frac)
    x = cx + R_mid * math.cos(ang)
    y = cy + R_mid * math.sin(ang)
    # Color gradient: bright cyan -> vibrant emerald
    r = int(34 + (16 - 34) * frac)
    g = int(211 + (235 - 211) * frac)
    b = int(238 + (155 - 238) * frac)
    rad = thickness // 2
    adraw.ellipse([x - rad, y - rad, x + rad, y + rad], fill=(r, g, b, 255))

img = Image.alpha_composite(img, arc_layer)

# Clean inner drive hub dot + subtle sweep lines inside
inner = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
idraw = ImageDraw.Draw(inner)
# Four-point sparkle in the open mouth of the "C" (symbolizing instant clean)
def draw_sparkle(d, sx, sy, size, color):
    pts = [
        (sx, sy - size),
        (sx + size * 0.24, sy - size * 0.24),
        (sx + size, sy),
        (sx + size * 0.24, sy + size * 0.24),
        (sx, sy + size),
        (sx - size * 0.24, sy + size * 0.24),
        (sx - size, sy),
        (sx - size * 0.24, sy - size * 0.24),
    ]
    d.polygon(pts, fill=color)

draw_sparkle(idraw, cx + 220, cy - 18, 108, (240, 255, 250, 255))
draw_sparkle(idraw, cx + 110, cy + 125, 48, (110, 245, 210, 240))
draw_sparkle(idraw, cx + 125, cy - 155, 38, (165, 243, 252, 230))

# Small disk center ring
idraw.ellipse([cx - 56, cy - 56, cx + 56, cy + 56], fill=(20, 42, 62, 255), outline=(56, 239, 175, 210), width=14)
idraw.ellipse([cx - 18, cy - 18, cx + 18, cy + 18], fill=(220, 255, 245, 255))

img = Image.alpha_composite(img, inner)

# Save PNG preview and multi-resolution ICO
out_png = r"C:\Users\Elhakim\.gemini\antigravity\scratch\CleanC\CleanC_logo.png"
out_ico = r"C:\Users\Elhakim\.gemini\antigravity\scratch\CleanC\CleanC.ico"

img.resize((512, 512), Image.LANCZOS).save(out_png)
img.save(
    out_ico,
    format="ICO",
    sizes=[(16, 16), (24, 24), (32, 32), (48, 48), (64, 64), (128, 128), (256, 256)],
)
print("Generated icon and preview successfully.")
