#!/usr/bin/env python3
r"""
Generates all Xiaobotu (小博兔 · 弥月 Mizuki 粉丝迷你站立白兔) crisp pixel-art & palette assets:
  1. Two 16x16 pure-color Palette PNGs (FilterMode.Point, 0 UV bleed):
       Tex_Xiaobotu_Standard_Palette.png    (Shared 16-color palette for BOTH Xiaobotu DocCap & Xiaobotu_Witch!)
       Tex_Xiaobotu_StarlightBoss_Palette.png (Subtle pastel moonlight/violet-trimmed 1.60x Boss variant)
  2. One 256x128 RGBA (4x2 = 8 slots, 64x64/cell) Matte No-Highlight FacePlate Atlas
     calibrated 1:1 to Part_FacePlate.obj (1.35:1 aspect):
       0: Idle      (Iconic deadpan flat-topped half-lidded black bean eyes + pastel pink oval blush + ':3' mouth)
       1: Blink     (Single-slot crisp horizontal '— —' blink + pink blush + ':3' mouth)
       2: Happy     (Joyful '> <' eyes + rosy blush + happy open 'D' / ':3' cheer smile)
       3: Surprised (Wide round alert bean eyes + blush + tiny round 'o' mouth)
       4: Pout      (Sad/wronged slanted brows + watery dot eyes + cute teardrop + quivering pout)
       5: Battle    (Bold determined V-brows + focused bean eyes + puffed headbutt mouth)
       6: Hurt      (Thick squeezed 'x x' / '> <' impact eyes + deep blush + wavy ouch mouth)
       7: Dizzy     (Spiral '@ @' dizzy eyes + '///' cheek blush + tiny 'w' mouth — ref mizuki_alt_04!)
  3. Two 384x64 RGBA (6x1, 64x64/frame, white-mask tintable) 12 FPS Pixel FX Strips:
       Tex_Xiaobotu_StarSparkFX.png  (4-pointed stars + sparkles matching Witch hat emblem for Victory / Magic!)
       Tex_Xiaobotu_DizzyFX.png      (Orbiting dizzy stars & sweat drops for HitSquash / Faint!)
"""

import math
import os
import struct
import zlib
import numpy as np

OUT_DIR = r"d:\Unity_ProjectGame\Chu2uDungeon\UnityProject\Assets\_Project\Art\Models\Characters\Xiaobotu"
PREVIEW_DIR = r"C:\Users\hhh12\.gemini\antigravity\brain\a00621ea-7d6c-46f6-aa3b-7c0af89fe387\scratch"

# 16-Color Palette Slot Indices (shared with Tools/process_tripo_xiaobotu.py):
#   0  BodyWhite      - Warm milk-white marshmallow body
#   1  BodyShade      - Subtle warm-lavender underside/sole shade
#   2  EarInnerPink   - Soft sakura-pink inner ear
#   3  EarInnerDeep   - Deeper pink inner ear root
#   4  TailWhite      - Crisp bright pom-pom tail
#   5  DocCapMain     - Matte charcoal-black mortarboard crown & board
#   6  DocCapShade    - Deeper charcoal underside & cap rim
#   7  DocCapHi       - Subtle slate-charcoal top button & bevel
#   8  TasselGold     - Vivid warm golden-yellow scholar tassel
#   9  TasselGoldDeep - Deeper gold tassel shade
#  10  WitchHatMain   - Deep charcoal-violet witch hat cone & upper brim
#  11  WitchHatShade  - Deeper plum-charcoal brim underside
#  12  WitchHatBand   - Soft muted lavender-charcoal hatband / fold accent
#  13  WitchStarWhite - Crisp pure-white 4-pointed star emblem
#  14  AccentPink     - Mizuki pastel pink accent
#  15  AccentViolet   - Mizuki starlight violet accent
VARIANT_PALETTES = {
    "Standard": [
        (252, 249, 253),  # 0  BodyWhite (#FCF9FD)
        (234, 228, 240),  # 1  BodyShade (#EAE4F0)
        (248, 198, 214),  # 2  EarInnerPink (#F8C6D6)
        (236, 166, 190),  # 3  EarInnerDeep (#ECA6BE)
        (255, 253, 255),  # 4  TailWhite
        ( 44,  44,  54),  # 5  DocCapMain (#2C2C36)
        ( 28,  28,  36),  # 6  DocCapShade (#1C1C24)
        ( 66,  66,  80),  # 7  DocCapHi (#424250)
        (250, 200,  58),  # 8  TasselGold (#FAC83A)
        (216, 154,  28),  # 9  TasselGoldDeep (#D89A1C)
        ( 76,  66, 100),  # 10 WitchHatMain (#4C4264)
        ( 52,  45,  70),  # 11 WitchHatShade (#342D46)
        (102,  88, 134),  # 12 WitchHatBand (#665886)
        (255, 253, 255),  # 13 WitchStarWhite (#FFFDFF)
        (246, 168, 194),  # 14 AccentPink
        (168, 134, 226),  # 15 AccentViolet
    ],
    "StarlightBoss": [
        (248, 242, 254),  # 0  BodyWhite (subtle moonlight pearl tint)
        (224, 212, 242),  # 1  BodyShade
        (246, 174, 206),  # 2  EarInnerPink
        (228, 136, 178),  # 3  EarInnerDeep
        (254, 250, 255),  # 4  TailWhite
        ( 38,  34,  54),  # 5  DocCapMain
        ( 24,  20,  38),  # 6  DocCapShade
        ( 64,  56,  86),  # 7  DocCapHi
        (255, 208,  68),  # 8  TasselGold
        (224, 162,  32),  # 9  TasselGoldDeep
        ( 66,  52,  98),  # 10 WitchHatMain (deeper royal arcane violet)
        ( 44,  34,  68),  # 11 WitchHatShade
        (124,  96, 168),  # 12 WitchHatBand
        (255, 248, 214),  # 13 WitchStarWhite (warm starlight gold-white!)
        (246, 152, 192),  # 14 AccentPink
        (178, 134, 242),  # 15 AccentViolet
    ],
}

FACE_COLORS = {
    "ink":      ( 34,  30,  42, 255),  # #221E2A crisp deep charcoal-ink (zero highlight!)
    "lid":      ( 26,  22,  34, 255),  # slightly deeper flat upper eyelid bar
    "mouth":    ( 44,  38,  52, 255),  # crisp dark ':3' mouth
    "tongue":   (246, 146, 176, 255),  # cute berry-pink open mouth fill
    "blush":    (249, 174, 196, 232),  # pastel sakura oval cheek blush
    "blush_dp": (244, 134, 168, 246),  # deeper rosy blush for Happy/Hurt/Dizzy
    "tear":     (146, 202, 252, 240),  # crisp sky-blue teardrop for Pout
}


def write_png(out_path, arr):
    h, w, c = arr.shape
    color_type = 6 if c == 4 else 2
    raw_rows = b"".join(b"\x00" + arr[y].tobytes() for y in range(h))
    compressed = zlib.compress(raw_rows, 9)

    def chunk(ctype, data):
        return struct.pack(">I", len(data)) + ctype + data + struct.pack(">I", zlib.crc32(ctype + data) & 0xFFFFFFFF)

    ihdr = struct.pack(">IIBBBBB", w, h, 8, color_type, 0, 0, 0)
    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    with open(out_path, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n")
        f.write(chunk(b"IHDR", ihdr))
        f.write(chunk(b"IDAT", compressed))
        f.write(chunk(b"IEND", b""))


def build_palettes():
    for name, colors in VARIANT_PALETTES.items():
        img = np.zeros((16, 16, 3), dtype=np.uint8)
        for col_idx, rgb in enumerate(colors):
            img[:, col_idx, :] = rgb
        out = os.path.join(OUT_DIR, f"Tex_Xiaobotu_{name}_Palette.png")
        write_png(out, img)
        print(f"PALETTE_OK: {os.path.basename(out)} ({os.path.getsize(out)} B)")


def blend_rgba(dst, mask, col):
    a_src = (col[3] / 255.0) * np.clip(mask, 0.0, 1.0)
    a_dst = dst[:, :, 3]
    a_out = a_src + a_dst * (1.0 - a_src)
    safe = np.maximum(a_out, 1e-6)
    for ch in range(3):
        c_src = col[ch] / 255.0
        dst[:, :, ch] = (c_src * a_src + dst[:, :, ch] * a_dst * (1.0 - a_src)) / safe
    dst[:, :, 3] = a_out


def draw_ellipse(buf, cx, cy, rx, ry, col, clip_ymin=None, clip_ymax=None, soft=1.4):
    h, w, _ = buf.shape
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    d = np.sqrt(((xx - cx) / max(1e-3, rx)) ** 2 + ((yy - cy) / max(1e-3, ry)) ** 2)
    px_scale = min(rx, ry)
    mask = np.clip((1.0 - d) * (px_scale / soft) + 0.5, 0.0, 1.0)
    if clip_ymin is not None:
        mask *= np.clip((yy - clip_ymin) / 1.5 + 0.5, 0.0, 1.0)
    if clip_ymax is not None:
        mask *= np.clip((clip_ymax - yy) / 1.5 + 0.5, 0.0, 1.0)
    blend_rgba(buf, mask, col)


def draw_thick_polyline(buf, pts, radius, col, aspect_x=1.35):
    h, w, _ = buf.shape
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    min_d = np.full((h, w), 1e9, dtype=np.float32)
    for i in range(len(pts) - 1):
        x0, y0 = pts[i]
        x1, y1 = pts[i + 1]
        dx = (x1 - x0) * aspect_x
        dy = (y1 - y0)
        seg2 = dx * dx + dy * dy
        if seg2 < 1e-6:
            d = np.hypot((xx - x0) * aspect_x, yy - y0)
        else:
            t = np.clip(((xx - x0) * aspect_x * dx + (yy - y0) * dy) / seg2, 0.0, 1.0)
            px = x0 + t * (x1 - x0)
            py = y0 + t * (y1 - y0)
            d = np.hypot((xx - px) * aspect_x, yy - py)
        min_d = np.minimum(min_d, d)
    mask = np.clip((radius - min_d) / 1.5 + 0.5, 0.0, 1.0)
    blend_rgba(buf, mask, col)


def quad_bezier(p0, p1, p2, n=24):
    pts = []
    for i in range(n + 1):
        t = i / float(n)
        u = 1.0 - t
        pts.append((
            u * u * p0[0] + 2.0 * u * t * p1[0] + t * t * p2[0],
            u * u * p0[1] + 2.0 * u * t * p1[1] + t * t * p2[1],
        ))
    return pts


def downsample_box_4x(arr_f):
    h, w, c = arr_f.shape
    pre = np.empty_like(arr_f)
    pre[:, :, :3] = arr_f[:, :, :3] * arr_f[:, :, 3:4]
    pre[:, :, 3] = arr_f[:, :, 3]
    small = pre.reshape(h // 4, 4, w // 4, 4, c).mean(axis=(1, 3))
    out = np.zeros_like(small)
    a = small[:, :, 3]
    valid = a > 0.01
    out[valid, :3] = np.clip(small[valid, :3] / a[valid, None], 0.0, 1.0)
    out[:, :, 3] = np.where(a < 0.22, 0.0, np.where(a > 0.72, 1.0, a))
    return np.clip(out * 255.0 + 0.5, 0, 255).astype(np.uint8)


def draw_cat_mouth(buf, cx, cy, col, span=32.0, dip=18.0, radius=8.5):
    left = quad_bezier((cx - span, cy - 3), (cx - span * 0.5, cy + dip), (cx, cy - 2))
    right = quad_bezier((cx, cy - 2), (cx + span * 0.5, cy + dip), (cx + span, cy - 3))
    draw_thick_polyline(buf, left, radius, col)
    draw_thick_polyline(buf, right, radius, col)


def draw_spiral_eye(buf, cx, cy, col, radius_max=29.0, aspect_x=1.35):
    """Draws a bold legible '@' spiral eye with crisp open white gap between rings at 53 px/m."""
    pts = []
    steps = 48
    for k in range(steps + 1):
        t = k / float(steps)
        ang = -0.4 * math.pi + t * 2.0 * math.pi * 1.55
        r = 5.5 + (radius_max - 5.5) * t
        pts.append((cx + (r / aspect_x) * math.cos(ang), cy + r * math.sin(ang)))
    draw_thick_polyline(buf, pts, 4.6, col, aspect_x=aspect_x)


def build_expression_cell(idx):
    """Renders one 256x256 supersampled expression cell (UV aspect 1.35:1 compensated)."""
    buf = np.zeros((256, 256, 4), dtype=np.float32)
    ink = FACE_COLORS["ink"]
    lid = FACE_COLORS["lid"]
    mouth = FACE_COLORS["mouth"]
    tongue = FACE_COLORS["tongue"]
    blush = FACE_COLORS["blush"]
    blush_dp = FACE_COLORS["blush_dp"]
    tear = FACE_COLORS["tear"]

    cx = 128.0
    ex_l, ex_r = 66.0, 190.0
    ey = 112.0
    my = 152.0
    bx_l, bx_r = 34.0, 222.0
    by = 160.0

    # Extra-bold 53 px/m anti-swallow proportions for mini 0.58m standing bunny!
    eye_rx = 18.5
    eye_ry = 31.0

    if idx == 0:
        # 0: Idle — Iconic deadpan flat-topped half-lidded black bean eyes + pink blush + ':3' mouth!
        draw_ellipse(buf, bx_l, by, 27.0, 16.5, blush, soft=2.0)
        draw_ellipse(buf, bx_r, by, 27.0, 16.5, blush, soft=2.0)
        draw_ellipse(buf, ex_l, ey + 5, eye_rx, eye_ry, ink, clip_ymin=ey - 16)
        draw_ellipse(buf, ex_r, ey + 5, eye_rx, eye_ry, ink, clip_ymin=ey - 16)
        draw_thick_polyline(buf, [(ex_l - 22, ey - 16), (ex_l + 22, ey - 16)], 9.5, lid)
        draw_thick_polyline(buf, [(ex_r - 22, ey - 16), (ex_r + 22, ey - 16)], 9.5, lid)
        draw_cat_mouth(buf, cx, my, mouth, span=34.0, dip=19.0, radius=10.0)

    elif idx == 1:
        # 1: Blink — Single-slot crisp horizontal closed-eye blink!
        draw_ellipse(buf, bx_l, by, 26.0, 16.0, blush, soft=2.0)
        draw_ellipse(buf, bx_r, by, 26.0, 16.0, blush, soft=2.0)
        draw_thick_polyline(buf, [(ex_l - 22, ey + 5), (ex_l + 22, ey + 5)], 10.0, ink)
        draw_thick_polyline(buf, [(ex_r - 22, ey + 5), (ex_r + 22, ey + 5)], 10.0, ink)
        draw_cat_mouth(buf, cx, my, mouth, span=34.0, dip=19.0, radius=10.0)

    elif idx == 2:
        # 2: Happy — Joyful '> <' eyes + rosy blush + cheerful open 'D' smile!
        draw_ellipse(buf, bx_l, by, 28.0, 17.5, blush_dp, soft=2.0)
        draw_ellipse(buf, bx_r, by, 28.0, 17.5, blush_dp, soft=2.0)
        draw_thick_polyline(buf, [(ex_l - 20, ey - 20), (ex_l + 18, ey + 2), (ex_l - 20, ey + 24)], 11.0, ink)
        draw_thick_polyline(buf, [(ex_r + 20, ey - 20), (ex_r - 18, ey + 2), (ex_r + 20, ey + 24)], 11.0, ink)
        h, w, _ = buf.shape
        yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
        in_d = (yy >= my - 6) & (((xx - cx) / 30.0) ** 2 + ((yy - (my - 6)) / 34.0) ** 2 <= 1.0)
        blend_rgba(buf, in_d.astype(np.float32), mouth)
        in_t = (yy >= my + 5) & (((xx - cx) / 21.0) ** 2 + ((yy - (my + 3)) / 21.0) ** 2 <= 1.0)
        blend_rgba(buf, in_t.astype(np.float32), tongue)
        draw_thick_polyline(buf, [(cx - 30, my - 6), (cx + 30, my - 6)], 8.0, mouth)

    elif idx == 3:
        # 3: Surprised — Wide round open bean eyes (no flat lid!) + round 'o' mouth!
        draw_ellipse(buf, bx_l, by + 2, 25.0, 15.5, blush, soft=2.0)
        draw_ellipse(buf, bx_r, by + 2, 25.0, 15.5, blush, soft=2.0)
        draw_ellipse(buf, ex_l, ey - 2, eye_rx * 1.15, eye_ry * 1.08, ink)
        draw_ellipse(buf, ex_r, ey - 2, eye_rx * 1.15, eye_ry * 1.08, ink)
        draw_ellipse(buf, cx, my + 8, 19.0, 25.0, mouth)
        draw_ellipse(buf, cx, my + 10, 11.0, 15.0, tongue)

    elif idx == 4:
        # 4: Pout — Wronged/sad drooping brows + round bean eyes + sky teardrop + wavy pout!
        draw_ellipse(buf, bx_l, by + 4, 26.0, 16.0, blush, soft=2.0)
        draw_ellipse(buf, bx_r, by + 4, 26.0, 16.0, blush, soft=2.0)
        draw_ellipse(buf, ex_l, ey + 6, eye_rx * 0.96, eye_ry * 0.92, ink)
        draw_ellipse(buf, ex_r, ey + 6, eye_rx * 0.96, eye_ry * 0.92, ink)
        draw_thick_polyline(buf, [(ex_l - 22, ey - 18), (ex_l + 18, ey - 35)], 10.2, lid)
        draw_thick_polyline(buf, [(ex_r - 18, ey - 35), (ex_r + 22, ey - 18)], 10.2, lid)
        draw_ellipse(buf, ex_l - 20, ey + 28, 10.0, 14.0, tear)
        draw_ellipse(buf, ex_r + 20, ey + 28, 10.0, 14.0, tear)
        pout = quad_bezier((cx - 30, my + 20), (cx, my - 12), (cx + 30, my + 20))
        draw_thick_polyline(buf, pout, 9.8, mouth)

    elif idx == 5:
        # 5: Battle — Bold angled V-brows + focused half-lidded eyes + puffed headbutt frown!
        draw_ellipse(buf, bx_l, by + 2, 25.0, 15.0, blush, soft=2.0)
        draw_ellipse(buf, bx_r, by + 2, 25.0, 15.0, blush, soft=2.0)
        draw_ellipse(buf, ex_l, ey + 7, eye_rx, eye_ry * 0.95, ink, clip_ymin=ey - 12)
        draw_ellipse(buf, ex_r, ey + 7, eye_rx, eye_ry * 0.95, ink, clip_ymin=ey - 12)
        draw_thick_polyline(buf, [(ex_l - 24, ey - 30), (ex_l + 22, ey - 10)], 11.0, lid)
        draw_thick_polyline(buf, [(ex_r + 24, ey - 30), (ex_r - 22, ey - 10)], 11.0, lid)
        frown = quad_bezier((cx - 30, my + 16), (cx, my - 10), (cx + 30, my + 16))
        draw_thick_polyline(buf, frown, 10.0, mouth)

    elif idx == 6:
        # 6: Hurt — Bold impact 'x x' eyes + deep rosy blush + wavy ouch mouth!
        draw_ellipse(buf, bx_l, by + 4, 28.0, 17.0, blush_dp, soft=2.0)
        draw_ellipse(buf, bx_r, by + 4, 28.0, 17.0, blush_dp, soft=2.0)
        for ex in (ex_l, ex_r):
            draw_thick_polyline(buf, [(ex - 19, ey - 20), (ex + 19, ey + 20)], 10.8, ink)
            draw_thick_polyline(buf, [(ex + 19, ey - 20), (ex - 19, ey + 20)], 10.8, ink)
        wavy = [(cx - 32, my + 14), (cx - 16, my - 4), (cx, my + 14), (cx + 16, my - 4), (cx + 32, my + 14)]
        draw_thick_polyline(buf, wavy, 9.8, mouth)

    elif idx == 7:
        # 7: Dizzy — Spiral '@ @' eyes + '///' striped blush + tiny dazed mouth (ref mizuki_alt_04!)
        draw_ellipse(buf, bx_l, by + 4, 27.0, 15.5, blush, soft=2.0)
        draw_ellipse(buf, bx_r, by + 4, 27.0, 15.5, blush, soft=2.0)
        for off in (-12.0, 0.0, 12.0):
            draw_thick_polyline(buf, [(bx_l + off - 4, by + 14), (bx_l + off + 4, by - 6)], 3.4, blush_dp)
            draw_thick_polyline(buf, [(bx_r + off - 4, by + 14), (bx_r + off + 4, by - 6)], 3.4, blush_dp)
        draw_spiral_eye(buf, ex_l, ey + 2, ink, radius_max=32.0)
        draw_spiral_eye(buf, ex_r, ey + 2, ink, radius_max=32.0)
        draw_cat_mouth(buf, cx, my + 5, mouth, span=26.0, dip=14.0, radius=9.0)

    return downsample_box_4x(buf)


def build_face_atlas():
    atlas = np.zeros((128, 256, 4), dtype=np.uint8)
    for idx in range(8):
        cell = build_expression_cell(idx)
        c = idx % 4
        r = idx // 4
        atlas[r * 64:(r + 1) * 64, c * 64:(c + 1) * 64, :] = cell
    out = os.path.join(OUT_DIR, "Tex_Face_Xiaobotu_Sheet.png")
    write_png(out, atlas)
    print(f"FACE_ATLAS_OK: {os.path.basename(out)} ({os.path.getsize(out)} B)")

    # Save 4x preview composite over warm milk-white body for visual inspection!
    bg = np.array([252, 249, 253], dtype=np.float32)
    a = atlas[:, :, 3:4].astype(np.float32) / 255.0
    comp = np.clip(atlas[:, :, :3] * a + bg * (1.0 - a), 0, 255).astype(np.uint8)
    prev = np.repeat(np.repeat(comp, 4, axis=0), 4, axis=1)
    for gx in (256, 512, 768):
        prev[:, gx - 1:gx + 1, :] = [165, 156, 180]
    prev[255:257, :, :] = [165, 156, 180]
    os.makedirs(PREVIEW_DIR, exist_ok=True)
    write_png(os.path.join(PREVIEW_DIR, "Preview_Xiaobotu_8Expressions.png"), prev)


def build_fx_strips():
    """Builds two crisp 384x64 (6x1, 64x64/frame) white-mask tintable 12 FPS pixel FX strips."""
    W = (255, 255, 255, 255)
    SOFT = (244, 232, 255, 235)
    FAINT = (232, 218, 255, 165)

    def put(sheet, f, x, y, col):
        if 0 <= x < 64 and 0 <= y < 64:
            sheet[y, f * 64 + x] = col

    def fill_block(sheet, f, x, y, sz, col):
        for dy in range(sz):
            for dx in range(sz):
                put(sheet, f, x + dx, y + dy, col)

    def draw_star4(sheet, f, cx, cy, arm, col):
        """Chunky 4-pointed star matching Xiaobotu_Witch's iconic white emblem!"""
        fill_block(sheet, f, cx - 2, cy - 2, 5, col)
        for s in range(1, arm + 1):
            w = max(1, 3 - s // 2)
            off = w // 2
            fill_block(sheet, f, cx - off, cy - 2 - s * 2, w, col)
            fill_block(sheet, f, cx - off, cy + 2 + s * 2 - w + 1, w, col)
            fill_block(sheet, f, cx - 2 - s * 2, cy - off, w, col)
            fill_block(sheet, f, cx + 2 + s * 2 - w + 1, cy - off, w, col)

    def draw_dot(sheet, f, cx, cy, sz, col):
        fill_block(sheet, f, cx - sz // 2, cy - sz // 2, sz, col)

    # 1. Tex_Xiaobotu_StarSparkFX.png (Victory / Magic 4-pointed stars rising & twinkling)
    s1 = np.zeros((64, 384, 4), dtype=np.uint8)
    draw_star4(s1, 0, 22, 44, 2, W)
    draw_dot(s1, 0, 46, 46, 4, SOFT)
    draw_star4(s1, 1, 20, 34, 4, W)
    draw_star4(s1, 1, 46, 40, 2, SOFT)
    draw_star4(s1, 2, 18, 24, 5, W)
    draw_star4(s1, 2, 46, 28, 3, W)
    draw_dot(s1, 2, 34, 44, 4, SOFT)
    draw_star4(s1, 3, 20, 16, 4, W)
    draw_star4(s1, 3, 48, 20, 4, W)
    draw_star4(s1, 3, 34, 34, 2, SOFT)
    draw_star4(s1, 4, 22, 12, 2, SOFT)
    draw_star4(s1, 4, 46, 14, 3, SOFT)
    draw_dot(s1, 4, 34, 24, 4, W)
    draw_dot(s1, 5, 22, 10, 4, FAINT)
    draw_dot(s1, 5, 46, 12, 4, FAINT)
    draw_star4(s1, 5, 34, 16, 2, FAINT)
    out1 = os.path.join(OUT_DIR, "Tex_Xiaobotu_StarSparkFX.png")
    write_png(out1, s1)

    # 2. Tex_Xiaobotu_DizzyFX.png (Orbiting cartoon dizzy stars for HitSquash / Dizzy)
    s2 = np.zeros((64, 384, 4), dtype=np.uint8)
    for f in range(6):
        ang0 = (f / 6.0) * 2.0 * math.pi
        for k in range(3):
            a = ang0 + k * (2.0 * math.pi / 3.0)
            sx = int(round(32 + 20 * math.cos(a)))
            sy = int(round(32 + 9 * math.sin(a)))
            arm = 3 if math.sin(a) >= 0 else 2
            col = W if math.sin(a) >= 0 else SOFT
            draw_star4(s2, f, sx, sy, arm, col)
    out2 = os.path.join(OUT_DIR, "Tex_Xiaobotu_DizzyFX.png")
    write_png(out2, s2)
    print(f"FX_STRIPS_OK: StarSpark ({os.path.getsize(out1)} B), Dizzy ({os.path.getsize(out2)} B)")


if __name__ == "__main__":
    os.makedirs(OUT_DIR, exist_ok=True)
    build_palettes()
    build_face_atlas()
    build_fx_strips()
