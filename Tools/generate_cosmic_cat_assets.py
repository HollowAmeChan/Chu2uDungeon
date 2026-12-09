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
    """
    Authors a crisp, black-grounded 256x256 Bubble-Jelly MatCap inspired by BREAK_URP's Metal_Matcap (3):
      - Pure black interior so additive blending preserves 100% rich pastel jelly base hue
      - Large soft-luminous upper-left bubble window + crisp pure-white tilted upper-right pill highlight
      - Playful multi-point secondary jelly sparkle droplets & lower-right soft caustic bounce
      - Bright luminous outer silhouette rim ring for genuine Japanese gummy/bubble-jelly shine!
    """
    size = 512
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32)
    nx = (xx + 0.5) / size * 2.0 - 1.0
    ny = 1.0 - (yy + 0.5) / size * 2.0
    r2 = nx * nx + ny * ny
    r = np.sqrt(np.clip(r2, 0.0, 2.0))
    nz = np.sqrt(np.clip(1.0 - r2, 0.0, 1.0))

    def rot_ellipse(cx, cy, rx, ry, deg, sharpness=4.5):
        dx, dy = nx - cx, ny - cy
        a = math.radians(deg)
        u = dx * math.cos(a) - dy * math.sin(a)
        v = dx * math.sin(a) + dy * math.cos(a)
        d = np.sqrt((u / rx) ** 2 + (v / ry) ** 2)
        return np.clip((1.0 - d) * sharpness, 0.0, 1.0)

    # 1. Big round glossy bubble window on upper-left (signature BREAK_URP jelly reflection!)
    win_main = rot_ellipse(-0.36, 0.16, 0.27, 0.25, 22.0, sharpness=3.8) * 0.84
    # Soft glossy sheen inside main window
    win_core = rot_ellipse(-0.40, 0.22, 0.16, 0.13, 28.0, sharpness=2.4) * 0.26

    # 2. Crisp pure-white tilted oval pill on upper-right!
    pill_tr = rot_ellipse(0.34, 0.60, 0.14, 0.085, -34.0, sharpness=7.0) * 1.00

    # 3. Playful secondary bubble-jelly sparkle droplets clustered around window & lower bounce!
    dots = np.zeros_like(nx)
    for cx, cy, rx, ry, deg, amp, sh in [
        (-0.14,  0.42, 0.095, 0.075, -18.0, 0.62, 3.8),  # medium dot top-right of big window
        (-0.56,  0.44, 0.085, 0.070,  32.0, 0.44, 3.2),  # soft dot upper-left
        (-0.14, -0.10, 0.085, 0.062,  35.0, 0.68, 4.2),  # crisp dot lower-right of window
        (-0.04,  0.04, 0.042, 0.042,   0.0, 0.56, 4.5),  # tiny sparkle dot
        ( 0.05,  0.54, 0.075, 0.065, -10.0, 0.36, 3.0),  # faint upper dot
        ( 0.22, -0.34, 0.055, 0.050,  15.0, 0.52, 4.5),  # tiny lower-right glint
        ( 0.44, -0.52, 0.180, 0.085,  40.0, 0.36, 2.6),  # soft lower-right caustic jelly bounce
        (-0.78, -0.18, 0.045, 0.150,  16.0, 0.42, 3.6),  # left edge liquid arc
        ( 0.22, -0.68, 0.040, 0.036,   0.0, 0.48, 4.5),  # bottom twinkle dot
    ]:
        dots = np.maximum(dots, rot_ellipse(cx, cy, rx, ry, deg, sharpness=sh) * amp)

    # 4. Bright glassy perimeter ring (gives juicy jelly border shine!)
    rim_ring = np.clip((r - 0.80) / 0.17, 0.0, 1.0) ** 2.1 * 0.78
    # Extra top-left bright rim crescent
    top_rim = rim_ring * np.clip(0.65 + 0.55 * (-nx * 0.5 + ny * 0.85), 0.35, 1.25)

    # Combine cleanly on black ground: R=crisp highlights, G=full additive bubble luminance, B=rim ring
    bubble_lum = np.clip(np.maximum(np.maximum(win_main + win_core, pill_tr), dots) + top_rim * 0.68, 0.0, 1.0)
    # Give slightly cool-white iridescent bubble tint!
    col_r = np.clip(bubble_lum * 0.98 + pill_tr * 0.08, 0.0, 1.0)
    col_g = np.clip(bubble_lum * 1.00, 0.0, 1.0)
    col_b = np.clip(bubble_lum * 1.02 + rim_ring * 0.12, 0.0, 1.0)

    rgb = np.clip(np.stack([col_r, col_g, col_b], axis=-1) * 255.0, 0, 255).astype(np.uint8)
    out = os.path.join(OUT_DIR, "Tex_MatCap_SolidJelly.png")
    Image.fromarray(rgb).resize((256, 256), Image.LANCZOS).save(out, "PNG", optimize=True)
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
