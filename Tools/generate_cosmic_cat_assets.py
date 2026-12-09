#!/usr/bin/env python3
"""
Generates Cosmic Cat's 3 tiny crisp pixel-art & MatCap assets:
  1. Tex_MatCap_SolidJelly.png (128x128 RGB): 3-channel solid-jelly MatCap
       R = glossy curved upper-left bean + upper-right gloss dot + gentle lower caustic
       G = fake subsurface gummy glow (rich saturated top-center -> milky luminous rim/belly)
       B = clean narrow glassy rim
  2. Tex_Face_CosmicCat_Mouths.png (256x128 RGBA, 4x2 = 8 expressions, 64x64/cell):
       White-mask strokes so ONE atlas tints cleanly to every Cosmic Cat color variant!
       0: ^ (Official Inverted-V)  1: - (Flat/Charge)   2: w (Cat Smile)    3: o (Radio Signal)
       4: D (Happy Open)           5: n (Hurt Pout)     6: . (Sleepy Dot)   7: :3 (Smug Double-w)
  3. Tex_CosmicCat_SignalWave.png (384x64 RGBA, 6x1 = 6 crisp 12-FPS pixel frames, 64x64/frame):
       White-mask neon pixel radio-wave arcs + ear-tip sparks for the 12 FPS 发电波 animation!
"""

import math
import os
import numpy as np
from PIL import Image, ImageDraw

OUT_DIR = r"d:\Unity_ProjectGame\Chu2uDungeon\UnityProject\Assets\_Project\Art\Models\Characters\CosmicCat"
ART_DIR = r"C:\Users\hhh12\.gemini\antigravity\brain\b4967ebc-ccec-427a-81dc-cbcf1d3a6ad4"
os.makedirs(OUT_DIR, exist_ok=True)


def build_matcap():
    size = 256
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32)
    nx = (xx + 0.5) / size * 2.0 - 1.0
    ny = 1.0 - (yy + 0.5) / size * 2.0
    r2 = nx * nx + ny * ny
    nz = np.sqrt(np.clip(1.0 - r2, 0.0, 1.0))

    # Curved upper-left jelly bean specular
    dx1, dy1 = nx - (-0.33), ny - 0.36
    ang1 = math.radians(38.0)
    u1 = dx1 * math.cos(ang1) - dy1 * math.sin(ang1)
    v1 = dx1 * math.sin(ang1) + dy1 * math.cos(ang1)
    spec1 = np.clip((1.0 - np.sqrt((u1 / 0.25) ** 2 + (v1 / 0.14) ** 2)) * 5.0, 0.0, 1.0)

    # Crisp upper-right droplet specular
    dx2, dy2 = nx - 0.28, ny - 0.52
    spec2 = np.clip((1.0 - np.sqrt((dx2 / 0.10) ** 2 + (dy2 / 0.075) ** 2)) * 6.0, 0.0, 1.0)

    # Subtle lower caustic glow
    dx3, dy3 = nx - (-0.18), ny - (-0.52)
    caustic = np.clip((1.0 - np.sqrt((dx3 / 0.45) ** 2 + (dy3 / 0.22) ** 2)) * 2.2, 0.0, 1.0) * 0.32
    spec = np.clip(np.maximum(spec1 * 0.92, spec2 * 0.85) + caustic, 0.0, 1.0)

    fresnel = np.power(np.clip(1.0 - nz, 0.0, 1.0), 1.8)
    bottom_glow = np.clip((-ny * 0.5 + 0.5), 0.0, 1.0) ** 1.4
    subsurface = np.clip(0.30 + 0.40 * fresnel + 0.35 * bottom_glow, 0.0, 1.0)
    rim = np.clip((fresnel - 0.40) / 0.45, 0.0, 1.0) ** 1.6

    rgb = np.clip(np.stack([spec, subsurface, rim], axis=-1) * 255.0, 0, 255).astype(np.uint8)
    out = os.path.join(OUT_DIR, "Tex_MatCap_SolidJelly.png")
    Image.fromarray(rgb).resize((128, 128), Image.LANCZOS).save(out, "PNG", optimize=True)
    print("MATCAP_OK:", out, os.path.getsize(out))


def draw_round_poly(draw, pts, width, col):
    r = width * 0.5
    for i in range(len(pts) - 1):
        x0, y0 = pts[i]
        x1, y1 = pts[i + 1]
        steps = max(2, int(math.hypot(x1 - x0, y1 - y0) * 2))
        for s in range(steps + 1):
            t = s / float(steps)
            x = x0 + (x1 - x0) * t
            y = y0 + (y1 - y0) * t
            draw.ellipse([x - r, y - r, x + r, y + r], fill=col)


def quad_bezier(p0, p1, p2, n=20):
    pts = []
    for i in range(n + 1):
        t = i / float(n)
        u = 1.0 - t
        pts.append((u * u * p0[0] + 2 * u * t * p1[0] + t * t * p2[0],
                    u * u * p0[1] + 2 * u * t * p1[1] + t * t * p2[1]))
    return pts


def build_mouth_atlas():
    # Supersample 256x256/cell -> downsample cleanly to 64x64/cell (256x128 total, 4x2)!
    # Pure WHITE strokes + crisp alpha so material _BaseColor tints cleanly per Cosmic Cat hue!
    W = (255, 255, 255, 255)
    W_SOFT = (210, 235, 215, 255)
    master = Image.new("RGBA", (256 * 4, 256 * 2), (0, 0, 0, 0))

    for idx in range(8):
        cell = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
        dr = ImageDraw.Draw(cell)
        cx, cy = 128, 134

        if idx == 0:
            # 0: ^ Inverted-V (Official classic Cosmic Cat deadpan mouth — bold & readable at 53 px/m!)
            draw_round_poly(dr, [(62, cy + 32), (cx, cy - 34), (194, cy + 32)], 34, W)
        elif idx == 1:
            # 1: — Flat dash mouth (Blank / signal charging!)
            draw_round_poly(dr, [(52, cy), (204, cy)], 36, W)
        elif idx == 2:
            # 2: w Cat mouth (Playful happy cat smile — bold crisp twin arcs!)
            left_arc = quad_bezier((42, cy - 18), (85, cy + 52), (cx, cy - 2), 20)
            right_arc = quad_bezier((cx, cy - 2), (171, cy + 52), (214, cy - 18), 20)
            draw_round_poly(dr, left_arc, 34, W)
            draw_round_poly(dr, right_arc, 34, W)
        elif idx == 3:
            # 3: o Radio-Wave Broadcast open mouth!
            dr.ellipse([cx - 48, cy - 48, cx + 48, cy + 48], fill=W)
            dr.ellipse([cx - 20, cy - 20, cx + 20, cy + 20], fill=(145, 145, 145, 255))
        elif idx == 4:
            # 4: D Cheerful happy open smile!
            dr.chord([cx - 64, cy - 56, cx + 64, cy + 56], 0, 180, fill=W)
            draw_round_poly(dr, [(cx - 64, cy), (cx + 64, cy)], 26, W)
        elif idx == 5:
            # 5: ∩ Hurt / flustered pout!
            pout = quad_bezier((58, cy + 30), (cx, cy - 48), (198, cy + 30), 20)
            draw_round_poly(dr, pout, 34, W)
        elif idx == 6:
            # 6: • Sleepy tiny dot!
            dr.ellipse([cx - 32, cy - 32, cx + 32, cy + 32], fill=W)
        elif idx == 7:
            # 7: Smug deep w + cheek tilt!
            left_arc = quad_bezier((40, cy - 26), (84, cy + 54), (cx, cy - 12), 20)
            right_arc = quad_bezier((cx, cy - 12), (172, cy + 54), (216, cy - 26), 20)
            draw_round_poly(dr, left_arc, 34, W)
            draw_round_poly(dr, right_arc, 34, W)

        master.paste(cell, ((idx % 4) * 256, (idx // 4) * 256))

    atlas = master.resize((256, 128), Image.LANCZOS)
    arr = np.array(atlas, dtype=np.uint8)
    a = arr[:, :, 3]
    arr[:, :, 3] = np.where(a < 48, 0, np.where(a > 190, 255, a))
    out = os.path.join(OUT_DIR, "Tex_Face_CosmicCat_Mouths.png")
    Image.fromarray(arr).save(out, "PNG", optimize=True)
    print("MOUTH_ATLAS_OK:", out, os.path.getsize(out))


def build_signal_wave_strip():
    # Crisp 6-frame pixel-art radio-wave sprite sheet (384x64, 64x64/frame, Point filtered!)
    # Pure white + crisp alpha so material _BaseColor tints to each cat's signature neon glow!
    W = (255, 255, 255, 255)
    DIM = (220, 255, 235, 210)
    FAINT = (200, 255, 240, 150)

    sheet = Image.new("RGBA", (64 * 6, 64), (0, 0, 0, 0))
    px = sheet.load()

    def put(f, x, y, col):
        if 0 <= x < 64 and 0 <= y < 64:
            px[f * 64 + x, y] = col

    def draw_pixel_arc(f, cx, cy, rad, col, thick=2, dash=False):
        # Clean upper Wi-Fi / psychic radio-wave arc (-52 deg to +52 deg from straight up!)
        for deg_i in range(-54, 55, 2):
            if dash and ((deg_i + 60) // 12) % 2 == 1:
                continue
            ang = math.radians(deg_i - 90.0)
            for dr in range(thick):
                r = rad + dr * 0.9
                x = int(round(cx + r * math.cos(ang)))
                y = int(round(cy + r * math.sin(ang)))
                put(f, x, y, col)

    def draw_spark(f, cx, cy, size, col):
        put(f, cx, cy, col)
        for s in range(1, size + 1):
            put(f, cx - s, cy, col)
            put(f, cx + s, cy, col)
            put(f, cx, cy - s, col)
            put(f, cx, cy + s, col)

    cx, base_y = 32, 54
    # Frame 0: Bold ear-tip twin charge sparks + bright core pulse!
    draw_spark(0, 12, 50, 3, W)
    draw_spark(0, 52, 50, 3, W)
    draw_pixel_arc(0, cx, base_y, 9, W, thick=3)

    # Frame 1: Inner pulse launches boldly!
    draw_spark(1, 11, 48, 4, W)
    draw_spark(1, 53, 48, 4, W)
    draw_pixel_arc(1, cx, base_y, 15, W, thick=3)

    # Frame 2: Inner expands + 2nd ring spawns!
    draw_spark(2, 11, 47, 3, DIM)
    draw_spark(2, 53, 47, 3, DIM)
    draw_pixel_arc(2, cx, base_y, 11, W, thick=3)
    draw_pixel_arc(2, cx, base_y, 23, W, thick=3)

    # Frame 3: Peak triple-wave broadcast!
    draw_spark(3, 12, 50, 4, W)
    draw_spark(3, 52, 50, 4, W)
    draw_pixel_arc(3, cx, base_y, 15, W, thick=3)
    draw_pixel_arc(3, cx, base_y, 27, W, thick=3)
    draw_pixel_arc(3, cx, base_y, 39, DIM, thick=2)

    # Frame 4: Expanding outward with crisp retro dashed outer wave!
    draw_pixel_arc(4, cx, base_y, 22, W, thick=3)
    draw_pixel_arc(4, cx, base_y, 34, DIM, thick=3)
    draw_pixel_arc(4, cx, base_y, 45, DIM, thick=2, dash=True)

    # Frame 5: Outer wave dissipates into pixel sparkles before clean loop!
    draw_pixel_arc(5, cx, base_y, 31, DIM, thick=2, dash=True)
    draw_pixel_arc(5, cx, base_y, 43, FAINT, thick=2, dash=True)
    draw_spark(5, 16, 16, 2, W)
    draw_spark(5, 48, 16, 2, W)
    draw_spark(5, 32, 9, 3, DIM)

    out = os.path.join(OUT_DIR, "Tex_CosmicCat_SignalWave.png")
    sheet.save(out, "PNG", optimize=True)
    print("SIGNAL_WAVE_OK:", out, os.path.getsize(out))


if __name__ == "__main__":
    build_matcap()
    build_mouth_atlas()
    build_signal_wave_strip()
