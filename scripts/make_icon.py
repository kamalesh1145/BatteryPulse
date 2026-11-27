# BatteryPulse - Windows battery dashboard
# Copyright (c) 2026 kamalesh - https://github.com/kamalesh1145/BatteryPulse
# Licensed under the MIT License. See the LICENSE file in the project root.
# SPDX-License-Identifier: MIT

"""Draws the BatteryPulse logo (battery inside a rounded box) and writes
src/BatteryPulse/Assets/BatteryPulse.ico (16-256 px) and BatteryPulse.png (512 px).
Run:  python scripts/make_icon.py
"""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "src" / "BatteryPulse" / "Assets"
OUT.mkdir(parents=True, exist_ok=True)

S = 1024  # draw large, downscale for smooth edges
BOX_TOP = (0x1B, 0x29, 0x40)
BOX_BOTTOM = (0x0B, 0x12, 0x20)
GREEN = (0x5D, 0xE0, 0xA3)
GREEN_DARK = (0x2F, 0xB0, 0x7A)
WHITE = (0xF1, 0xF5, 0xF9)
CHARGE = (0x34, 0xC7, 0x59)
BOLT = (0x0B, 0x12, 0x20)


def draw(tile: bool = True) -> Image.Image:
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)

    if tile:
        # Box: rounded square with a vertical gradient
        grad = Image.new("RGBA", (S, S))
        gd = ImageDraw.Draw(grad)
        for y in range(S):
            t = y / (S - 1)
            c = tuple(int(BOX_TOP[i] * (1 - t) + BOX_BOTTOM[i] * t) for i in range(3))
            gd.line([(0, y), (S, y)], fill=c + (255,))
        mask = Image.new("L", (S, S), 0)
        ImageDraw.Draw(mask).rounded_rectangle([24, 24, S - 24, S - 24], radius=210, fill=255)
        img.paste(grad, (0, 0), mask)
        d.rounded_rectangle([24, 24, S - 24, S - 24], radius=210, outline=(0x2A, 0x3C, 0x5A, 255), width=14)

    # White battery outline + terminal nub
    bx0, by0, bx1, by1 = 110, 290, 820, 734
    d.rounded_rectangle([bx0, by0, bx1, by1], radius=130, outline=WHITE + (255,), width=66)
    d.rounded_rectangle([bx1 + 24, 430, bx1 + 104, 594], radius=34, fill=WHITE + (255,))

    # Green charge level on the left
    fx0, fy0, fx1, fy1 = bx0 + 70, by0 + 70, bx0 + 400, by1 - 70
    d.rounded_rectangle([fx0, fy0, fx1, fy1], radius=80, fill=CHARGE + (255,))

    # Lightning bolt at the top centre of the battery, sitting on the outline
    # (like the Windows taskbar charging icon); a dark rim separates it from the outline
    cx, cy = (bx0 + bx1) / 2, by0 + 20
    k = 1.15
    bolt = [(cx + 45 * k, cy - 175 * k), (cx - 120 * k, cy + 30 * k), (cx - 20 * k, cy + 30 * k),
            (cx - 45 * k, cy + 175 * k), (cx + 120 * k, cy - 30 * k), (cx + 20 * k, cy - 30 * k)]
    mask = Image.new("L", (S, S), 0)
    ImageDraw.Draw(mask).polygon(bolt, fill=255)
    # ~30 px rounded dark rim around the bolt
    rim = mask.filter(ImageFilter.GaussianBlur(16)).point(lambda v: 255 if v > 6 else 0)
    rim = rim.filter(ImageFilter.GaussianBlur(2))
    img.paste(Image.new("RGBA", (S, S), BOLT + (255,)), (0, 0), rim)
    img.paste(Image.new("RGBA", (S, S), CHARGE + (255,)), (0, 0), mask)
    return img


big = draw()
big.resize((512, 512), Image.LANCZOS).save(OUT / "BatteryPulse.png")
sizes = [256, 128, 64, 48, 40, 32, 24, 20, 16]
big.resize((256, 256), Image.LANCZOS).save(OUT / "BatteryPulse.ico", sizes=[(s, s) for s in sizes])
# Battery glyph without the tile, for the app header
glyph = draw(tile=False)
glyph = glyph.crop(glyph.getbbox())
glyph.resize((glyph.width // 4, glyph.height // 4), Image.LANCZOS).save(OUT / "BatteryGlyph.png")
print("wrote", OUT / "BatteryPulse.ico", "and BatteryGlyph.png")
