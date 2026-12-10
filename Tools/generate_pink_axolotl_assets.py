#!/usr/bin/env python3
r"""
Generates all PinkAxolotl (小粉螈) crisp 16-color palettes, 8-expression FacePlate atlases,
and 3 signature 12 FPS pixel-art FX strips:
  1. Four 16x16 pure-color Palette PNGs (FilterMode.Point, 0 UV bleed):
       Tex_PinkAxolotl_SakuraPink_Palette.png   (Official sakura milk-pink + Sumire violet flower)
       Tex_PinkAxolotl_LavenderCave_Palette.png (Cave lavender-lilac variant)
       Tex_PinkAxolotl_InkNight_Palette.png     (Dark abyssal ink-violet enemy variant)
       Tex_PinkAxolotl_CherryBoss_Palette.png   (Rich cherry-rose 1.60x Boss variant)
  2. Four 256x128 RGBA (4x2 = 8 slots, 64x64/cell) Matte No-Highlight FacePlate Atlases
     calibrated 1:1 to Part_FacePlate.obj (1.35:1 aspect shared by both Adult and Baby!):
       0: Idle      (• w • soft wide-set plum dot eyes + sweet w mouth + sakura blush)
       1: Happy     (^ D ^ joyful curved eyes + open happy smile + bright blush)
       2: BigGrin   (sumire_chibi_02 iconic cheeky wide teeth grin + ^ ^ eyes!)
       3: Sleepy    (- w - cozy closed-eye snooze arcs, ref 05_sleep, also used for single-slot Blink)
       4: Surprised (• o • wide alert dot eyes + tiny round 'o' mouth, great for Hatch Pop!)
       5: Battle    (\ • ︵ • / tiny determined angled eyebrows + puffed pout)
       6: Hurt      (> ∩ < thick squeezed eyes + pouty mouth + deeper blush)
       7: Shy       (⌒ w ⌒ shy tilted happy-droop eyes + extra rosy cheeks, ref 03_badge)
  3. Three 384x64 RGBA (6x1, 64x64/frame, white-mask tintable) 12 FPS Pixel FX Strips:
       Tex_PinkAxolotl_HeartsPetalsFX.png (rising pixel hearts + Sumire petals for Adult wave/cheer)
       Tex_PinkAxolotl_SleepZzzFX.png     (floating Zzz + water bubbles for Baby sleepy breath)
       Tex_PinkAxolotl_HatchPopFX.png     (comic pop lines + stars + bubbles for Egg Hatching!)
"""

import math
import os
import struct
import zlib
import numpy as np

OUT_DIR = r"d:\Unity_ProjectGame\Chu2uDungeon\UnityProject\Assets\_Project\Art\Models\Characters\PinkAxolotl"
PREVIEW_DIR = r"C:\Users\hhh12\.gemini\antigravity\brain\1b934116-395e-463b-9f6e-1f114d12c2f4\scratch"

# 16-Color Variant Palettes (indices 0..15 mapped to U = (idx + 0.5) / 16.0)
VARIANT_PALETTES = {
    "SakuraPink": [
        (253, 234, 239),  # 0  BodyMilk (#FDEAEF official soft sakura milk-pink)
        (249, 216, 228),  # 1  BodySoftShade
        (244, 155, 184),  # 2  GillRose (#F49BB8)
        (234, 127, 164),  # 3  GillDeep (#EA7FA4)
        (243, 147, 179),  # 4  TailFin
        (240, 137, 172),  # 5  DorsalFin
        (141, 107, 209),  # 6  FlowerViolet (#8D6BD1 matching Sumire!)
        (109,  74, 181),  # 7  FlowerDeep
        (248, 244, 255),  # 8  FlowerCore (crisp white star center)
        ( 83,  82, 102),  # 9  LeafSlate (#535266)
        ( 63,  61,  80),  # 10 LeafDark
        (232, 126, 162),  # 11 BellyX (Adult 'x' belly button)
        (252, 242, 214),  # 12 EggCream (ref 03_hatch_egg)
        (199, 176, 226),  # 13 EggSpot (lavender polka dots!)
        (223, 198, 160),  # 14 EggInner (warm cavity shadow)
        (255, 249, 232),  # 15 EggRim (bright crack rim)
    ],
    "LavenderCave": [
        (239, 228, 250),  # 0  BodyMilk (dreamy pale lilac-pink)
        (226, 207, 245),  # 1  BodySoftShade
        (186, 148, 236),  # 2  GillRose (luminous lavender gills)
        (158, 116, 218),  # 3  GillDeep
        (180, 140, 232),  # 4  TailFin
        (168, 126, 226),  # 5  DorsalFin
        (216, 128, 232),  # 6  FlowerViolet (vivid orchid-pink blossom)
        (178,  92, 200),  # 7  FlowerDeep
        (255, 246, 254),  # 8  FlowerCore
        ( 80,  78, 107),  # 9  LeafSlate
        ( 60,  58,  84),  # 10 LeafDark
        (168, 122, 216),  # 11 BellyX
        (237, 228, 250),  # 12 EggCream
        (158, 126, 216),  # 13 EggSpot
        (200, 182, 222),  # 14 EggInner
        (247, 242, 255),  # 15 EggRim
    ],
    "InkNight": [
        ( 98, 100, 140),  # 0  BodyMilk (abyssal slate-violet enemy)
        ( 79,  81, 120),  # 1  BodySoftShade
        (194, 107, 154),  # 2  GillRose (vivid dusk-rose gills)
        (158,  76, 124),  # 3  GillDeep
        (184,  96, 144),  # 4  TailFin
        (172,  86, 136),  # 5  DorsalFin
        (156, 108, 232),  # 6  FlowerViolet (luminous night-violet flower)
        (116,  70, 194),  # 7  FlowerDeep
        (236, 230, 255),  # 8  FlowerCore
        ( 54,  56,  82),  # 9  LeafSlate
        ( 40,  42,  64),  # 10 LeafDark
        (216, 132, 178),  # 11 BellyX
        ( 74,  76, 104),  # 12 EggCream
        (136, 104, 196),  # 13 EggSpot
        ( 52,  54,  78),  # 14 EggInner
        (106, 108, 142),  # 15 EggRim
    ],
    "CherryBoss": [
        (252, 224, 235),  # 0  BodyMilk (rich strawberry-cream boss)
        (247, 198, 218),  # 1  BodySoftShade
        (236, 108, 154),  # 2  GillRose (bold cherry-rose gills)
        (214,  78, 128),  # 3  GillDeep
        (232,  98, 146),  # 4  TailFin
        (222,  86, 136),  # 5  DorsalFin
        (122,  72, 200),  # 6  FlowerViolet (deep royal violet crown flower)
        ( 90,  46, 168),  # 7  FlowerDeep
        (255, 246, 214),  # 8  FlowerCore (warm golden-white boss star!)
        ( 72,  68,  94),  # 9  LeafSlate
        ( 52,  49,  70),  # 10 LeafDark
        (216,  74, 124),  # 11 BellyX
        (252, 236, 212),  # 12 EggCream
        (228, 156, 194),  # 13 EggSpot
        (220, 184, 154),  # 14 EggInner
        (255, 245, 230),  # 15 EggRim
    ],
}

VARIANT_FACE_COLORS = {
    "SakuraPink": {
        "ink":      ( 62,  48,  60, 255),  # #3E303C warm dark plum-brown (zero highlight!)
        "mouth":    (128,  76,  98, 255),  # soft warm plum-rose mouth line
        "tongue":   (242, 136, 166, 255),  # sweet berry-pink inner mouth
        "blush":    (248, 174, 198, 225),  # clear sakura pink blush
        "blush_dp": (244, 142, 176, 245),  # shy/hurt deeper rosy blush
        "teeth":    (255, 252, 254, 255),  # bright clean teeth for BigGrin!
        "tear":     (176, 206, 248, 235),  # cute teardrop accent on Hurt
    },
    "LavenderCave": {
        "ink":      ( 58,  46,  78, 255),
        "mouth":    (112,  76, 134, 255),
        "tongue":   (222, 136, 214, 255),
        "blush":    (216, 168, 238, 225),
        "blush_dp": (198, 136, 228, 245),
        "teeth":    (254, 250, 255, 255),
        "tear":     (168, 212, 252, 235),
    },
    "InkNight": {
        "ink":      ( 28,  24,  44, 255),
        "mouth":    (214, 134, 178, 255),
        "tongue":   (232, 114, 168, 255),
        "blush":    (194, 106, 158, 210),
        "blush_dp": (218,  96, 154, 240),
        "teeth":    (246, 238, 255, 255),
        "tear":     (154, 196, 248, 235),
    },
    "CherryBoss": {
        "ink":      ( 56,  38,  52, 255),
        "mouth":    (138,  64,  92, 255),
        "tongue":   (238, 108, 146, 255),
        "blush":    (246, 148, 180, 235),
        "blush_dp": (236, 106, 148, 250),
        "teeth":    (255, 250, 252, 255),
        "tear":     (176, 206, 248, 235),
    },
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
        out = os.path.join(OUT_DIR, f"Tex_PinkAxolotl_{name}_Palette.png")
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


def draw_ellipse(buf, cx, cy, rx, ry, col, soft=1.4):
    h, w, _ = buf.shape
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    d = np.sqrt(((xx - cx) / max(1e-3, rx)) ** 2 + ((yy - cy) / max(1e-3, ry)) ** 2)
    # Anti-aliased edge in pixel scale
    px_scale = min(rx, ry)
    mask = np.clip((1.0 - d) * (px_scale / soft) + 0.5, 0.0, 1.0)
    blend_rgba(buf, mask, col)


def draw_thick_polyline(buf, pts, radius, col, aspect_x=1.35):
    """Draws a smooth round-capped stroke compensated for UV aspect ratio (1.35:1) so strokes have even visual thickness!"""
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
    mask = np.clip((radius - min_d) / 1.6 + 0.5, 0.0, 1.0)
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
    """Exact 4x4 box-filter supersample downsampler (256x256 -> 64x64) with crisp pixel alpha cleanup."""
    h, w, c = arr_f.shape
    # Premultiply RGB by alpha before averaging to eliminate dark halo edges!
    pre = np.empty_like(arr_f)
    pre[:, :, :3] = arr_f[:, :, :3] * arr_f[:, :, 3:4]
    pre[:, :, 3] = arr_f[:, :, 3]
    small = pre.reshape(h // 4, 4, w // 4, 4, c).mean(axis=(1, 3))
    out = np.zeros_like(small)
    a = small[:, :, 3]
    valid = a > 0.01
    out[valid, :3] = np.clip(small[valid, :3] / a[valid, None], 0.0, 1.0)
    # Clean crisp alpha threshold for Point-filtered pixel clarity at 53 px/m
    out[:, :, 3] = np.where(a < 0.20, 0.0, np.where(a > 0.72, 1.0, a))
    return np.clip(out * 255.0 + 0.5, 0, 255).astype(np.uint8)


def draw_w_mouth(buf, cx, cy, col, span=36.0, dip=18.0, radius=7.5):
    left = quad_bezier((cx - span, cy - 4), (cx - span * 0.5, cy + dip), (cx, cy - 1))
    right = quad_bezier((cx, cy - 1), (cx + span * 0.5, cy + dip), (cx + span, cy - 4))
    draw_thick_polyline(buf, left, radius, col)
    draw_thick_polyline(buf, right, radius, col)


def build_expression_cell(idx, pal):
    """Renders 1 supersampled 256x256 expression cell (UV aspect 1.35:1 compensated!)."""
    buf = np.zeros((256, 256, 4), dtype=np.float32)
    ink      = pal["ink"]
    mouth    = pal["mouth"]
    tongue   = pal["tongue"]
    blush    = pal["blush"]
    blush_dp = pal["blush_dp"]
    teeth    = pal["teeth"]
    tear     = pal["tear"]

    # Wide-set super-cute axolotl coordinates in 256x256 UV space (y=0 top, y=255 bottom)
    cx = 128.0
    ex_l, ex_r = 56.0, 200.0
    ey = 128.0
    my = 148.0
    bx_l, bx_r = 40.0, 216.0
    by = 166.0

    # Because UV stretches 1.35x horizontally on Part_FacePlate, round eye radius: rx = ry / 1.35
    dot_ry = 25.0
    dot_rx = dot_ry / 1.35

    if idx == 0:
        # 0: Idle (• w • soft smile + sakura cheek blush)
        draw_ellipse(buf, bx_l, by, 23.0, 14.5, blush, soft=2.5)
        draw_ellipse(buf, bx_r, by, 23.0, 14.5, blush, soft=2.5)
        draw_ellipse(buf, ex_l, ey, dot_rx, dot_ry, ink)
        draw_ellipse(buf, ex_r, ey, dot_rx, dot_ry, ink)
        draw_w_mouth(buf, cx, my, mouth, span=36.0, dip=18.0, radius=8.8)

    elif idx == 1:
        # 1: Happy (^ D ^ cheerful curved eyes + happy open D smile + bright rosy blush)
        draw_ellipse(buf, bx_l, by + 2, 24.0, 15.0, blush_dp, soft=2.5)
        draw_ellipse(buf, bx_r, by + 2, 24.0, 15.0, blush_dp, soft=2.5)
        for ex in (ex_l, ex_r):
            arc = quad_bezier((ex - 20, ey + 8), (ex, ey - 28), (ex + 20, ey + 8))
            draw_thick_polyline(buf, arc, 9.5, ink)
        # Cute open D smile (berry tongue inside + clean dark rim)
        h, w, _ = buf.shape
        yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
        in_d = (yy >= my - 6) & (((xx - cx) / 28.0) ** 2 + ((yy - (my - 6)) / 32.0) ** 2 <= 1.0)
        blend_rgba(buf, in_d.astype(np.float32), mouth)
        in_t = (yy >= my + 4) & (((xx - cx) / 20.0) ** 2 + ((yy - (my + 2)) / 20.0) ** 2 <= 1.0)
        blend_rgba(buf, in_t.astype(np.float32), tongue)
        draw_thick_polyline(buf, [(cx - 28, my - 6), (cx + 28, my - 6)], 6.5, mouth)

    elif idx == 2:
        # 2: BigGrin (iconic sumire_chibi_02_hug_axolotl.png wide cheeky teeth grin!)
        draw_ellipse(buf, bx_l, by + 6, 20.0, 12.0, blush, soft=2.5)
        draw_ellipse(buf, bx_r, by + 6, 20.0, 12.0, blush, soft=2.5)
        # Bold tall happy arches ^ ^
        for ex in (ex_l + 6, ex_r - 6):
            arc = quad_bezier((ex - 22, ey + 2), (ex, ey - 42), (ex + 22, ey + 2))
            draw_thick_polyline(buf, arc, 10.5, ink)
        # Wide curved grinning teeth mouth!
        h, w, _ = buf.shape
        yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
        gw = 66.0
        top_y = (my - 14.0) + 12.0 * ((xx - cx) / gw) ** 2
        bot_y = (my + 44.0) - 46.0 * ((xx - cx) / gw) ** 2
        inside_outer = (np.abs(xx - cx) <= gw) & (yy >= top_y - 7.5) & (yy <= bot_y + 7.5)
        inside_teeth = (np.abs(xx - cx) <= gw - 7.0) & (yy >= top_y + 3.0) & (yy <= bot_y - 3.0)
        blend_rgba(buf, inside_outer.astype(np.float32), ink)
        blend_rgba(buf, inside_teeth.astype(np.float32), teeth)
        # Vertical teeth divider lines!
        for tx in (cx - 32, cx - 11, cx + 11, cx + 32):
            ty0 = (my - 14.0) + 12.0 * ((tx - cx) / gw) ** 2
            ty1 = (my + 44.0) - 46.0 * ((tx - cx) / gw) ** 2
            if ty1 > ty0 + 6:
                draw_thick_polyline(buf, [(tx, ty0), (tx, ty1)], 5.0, ink)

    elif idx == 3:
        # 3: Sleepy (- w - cozy closed-eye snooze arcs, ref pink_axolotl_05_sleep.png, also single-slot Blink!)
        draw_ellipse(buf, bx_l, by + 2, 22.0, 13.0, blush, soft=2.5)
        draw_ellipse(buf, bx_r, by + 2, 22.0, 13.0, blush, soft=2.5)
        for ex in (ex_l, ex_r):
            arc = quad_bezier((ex - 20, ey + 2), (ex, ey + 18), (ex + 20, ey + 2))
            draw_thick_polyline(buf, arc, 9.5, ink)
        draw_w_mouth(buf, cx, my + 2, mouth, span=30.0, dip=15.0, radius=7.0)

    elif idx == 4:
        # 4: Surprised (• o • alert slightly taller dot eyes + cute little round 'o' mouth!)
        draw_ellipse(buf, bx_l, by + 2, 21.0, 13.0, blush, soft=2.5)
        draw_ellipse(buf, bx_r, by + 2, 21.0, 13.0, blush, soft=2.5)
        draw_ellipse(buf, ex_l, ey - 4, dot_rx * 1.12, dot_ry * 1.16, ink)
        draw_ellipse(buf, ex_r, ey - 4, dot_rx * 1.12, dot_ry * 1.16, ink)
        # Cute round 'o' mouth with berry inner fill
        draw_ellipse(buf, cx, my + 8, 17.0, 21.0, mouth)
        draw_ellipse(buf, cx, my + 10, 10.0, 12.5, tongue)

    elif idx == 5:
        # 5: Battle (\ • ︵ • / bold determined eyebrows + dot eyes + cute puffed frown!)
        draw_ellipse(buf, bx_l, by + 2, 20.0, 12.0, blush, soft=2.5)
        draw_ellipse(buf, bx_r, by + 2, 20.0, 12.0, blush, soft=2.5)
        draw_ellipse(buf, ex_l, ey + 6, dot_rx * 0.98, dot_ry * 0.95, ink)
        draw_ellipse(buf, ex_r, ey + 6, dot_rx * 0.98, dot_ry * 0.95, ink)
        # Bold inward-slanted determined brows
        draw_thick_polyline(buf, [(ex_l - 22, ey - 32), (ex_l + 22, ey - 14)], 9.5, ink)
        draw_thick_polyline(buf, [(ex_r + 22, ey - 32), (ex_r - 22, ey - 14)], 9.5, ink)
        # Determined little puffed frown ︵
        frown = quad_bezier((cx - 28, my + 16), (cx, my - 10), (cx + 28, my + 16))
        draw_thick_polyline(buf, frown, 8.0, mouth)

    elif idx == 6:
        # 6: Hurt (> ∩ < thick squeezed eyes + wavy pout + deeper blush + cute teardrop!)
        draw_ellipse(buf, bx_l, by + 4, 24.0, 15.0, blush_dp, soft=2.5)
        draw_ellipse(buf, bx_r, by + 4, 24.0, 15.0, blush_dp, soft=2.5)
        # Left '>' eye & right '<' eye
        draw_thick_polyline(buf, [(ex_l - 18, ey - 20), (ex_l + 18, ey), (ex_l - 18, ey + 20)], 9.5, ink)
        draw_thick_polyline(buf, [(ex_r + 18, ey - 20), (ex_r - 18, ey), (ex_r + 18, ey + 20)], 9.5, ink)
        # Cute pouty inverted arc ∩
        pout = quad_bezier((cx - 30, my + 20), (cx, my - 14), (cx + 30, my + 20))
        draw_thick_polyline(buf, pout, 8.0, mouth)
        # Tiny cute teardrops at outer eye corners
        draw_ellipse(buf, ex_l - 24, ey + 18, 7.5, 10.0, tear)
        draw_ellipse(buf, ex_r + 24, ey + 18, 7.5, 10.0, tear)

    elif idx == 7:
        # 7: Shy (ref sumire_chibi_03_badge_axolotl.jpg — cute droopy curved shy eyes + big rosy cheeks!)
        draw_ellipse(buf, bx_l + 2, by + 2, 26.0, 16.0, blush_dp, soft=2.5)
        draw_ellipse(buf, bx_r - 2, by + 2, 26.0, 16.0, blush_dp, soft=2.5)
        # Shy outward-drooped thick oval-curved eyes
        l_shy = quad_bezier((ex_l - 22, ey + 10), (ex_l - 2, ey - 14), (ex_l + 18, ey - 4))
        r_shy = quad_bezier((ex_r + 22, ey + 10), (ex_r + 2, ey - 14), (ex_r - 18, ey - 4))
        draw_thick_polyline(buf, l_shy, 12.0, ink)
        draw_thick_polyline(buf, r_shy, 12.0, ink)
        draw_w_mouth(buf, cx, my, mouth, span=30.0, dip=15.0, radius=7.0)

    return downsample_box_4x(buf)


def build_face_atlases():
    for name, fpal in VARIANT_FACE_COLORS.items():
        atlas = np.zeros((128, 256, 4), dtype=np.uint8)
        for idx in range(8):
            cell = build_expression_cell(idx, fpal)
            c = idx % 4
            r = idx // 4
            atlas[r * 64:(r + 1) * 64, c * 64:(c + 1) * 64, :] = cell
        out = os.path.join(OUT_DIR, f"Tex_Face_PinkAxolotl_{name}_Sheet.png")
        write_png(out, atlas)
        print(f"FACE_ATLAS_OK: {os.path.basename(out)} ({os.path.getsize(out)} B)")

        if name == "SakuraPink":
            # Save a 4x nearest-neighbor preview over sakura body pink so we can visually inspect every slot!
            bg = np.array([253, 234, 239], dtype=np.float32)
            a = atlas[:, :, 3:4].astype(np.float32) / 255.0
            comp = np.clip(atlas[:, :, :3] * a + bg * (1.0 - a), 0, 255).astype(np.uint8)
            prev = np.repeat(np.repeat(comp, 4, axis=0), 4, axis=1)
            # Draw faint grid dividers
            for gx in (256, 512, 768):
                prev[:, gx - 1:gx + 1, :] = [180, 140, 165]
            prev[255:257, :, :] = [180, 140, 165]
            os.makedirs(PREVIEW_DIR, exist_ok=True)
            write_png(os.path.join(PREVIEW_DIR, "Preview_PinkAxolotl_8Expressions.png"), prev)


def build_fx_strips():
    """Builds 3 crisp 384x64 (6x1, 64x64/frame) white-mask/tinted 12 FPS pixel-art FX strips."""
    W = (255, 255, 255, 255)
    SOFT = (240, 225, 255, 235)
    FAINT = (230, 215, 255, 165)

    def put(sheet, f, x, y, col):
        if 0 <= x < 64 and 0 <= y < 64:
            sheet[y, f * 64 + x] = col

    def fill_block(sheet, f, x, y, sz, col):
        for dy in range(sz):
            for dx in range(sz):
                put(sheet, f, x + dx, y + dy, col)

    def draw_heart(sheet, f, cx, cy, scale, col):
        # Bold chunky pixel heart readable at 53 px/m (2x2 or 3x3 pixel blocks)!
        grid = [
            "01100110",
            "11111111",
            "11111111",
            "11111111",
            "01111110",
            "00111100",
            "00011000",
        ]
        blk = 2 if scale == 1 else 3
        ox = cx - (len(grid[0]) * blk) // 2
        oy = cy - (len(grid) * blk) // 2
        for r, row in enumerate(grid):
            for c, ch in enumerate(row):
                if ch == "1":
                    fill_block(sheet, f, ox + c * blk, oy + r * blk, blk, col)

    def draw_petal(sheet, f, cx, cy, col):
        # Chunky 5-petal Sumire blossom!
        for dx, dy in [(0,-4),(0,4),(-4,0),(4,0),(-3,-3),(3,-3),(-3,3),(3,3)]:
            fill_block(sheet, f, cx + dx - 1, cy + dy - 1, 3, col)
        fill_block(sheet, f, cx - 1, cy - 1, 3, W)

    def draw_spark(sheet, f, cx, cy, r, col):
        fill_block(sheet, f, cx - 1, cy - 1, 3, col)
        for s in range(2, r + 1):
            fill_block(sheet, f, cx - s * 2, cy - 1, 2, col)
            fill_block(sheet, f, cx + s * 2 - 1, cy - 1, 2, col)
            fill_block(sheet, f, cx - 1, cy - s * 2, 2, col)
            fill_block(sheet, f, cx - 1, cy + s * 2 - 1, 2, col)

    def draw_bubble(sheet, f, cx, cy, r, col):
        for dy in range(-r, r + 1):
            for dx in range(-r, r + 1):
                d = math.hypot(dx, dy)
                if r - 2.2 <= d <= r + 0.5:
                    put(sheet, f, cx + dx, cy + dy, col)
        fill_block(sheet, f, cx - r // 2, cy - r // 2, 2, W)

    def draw_Z(sheet, f, ox, oy, size, col):
        # Bold chunky pixel 'Z' (thick 3px horizontal & diagonal bars, razor-sharp at 53 px/m!)
        thick = 3 if size >= 11 else 2
        for dx in range(size):
            for t in range(thick):
                put(sheet, f, ox + dx, oy + t, col)
                put(sheet, f, ox + dx, oy + size - 1 - t, col)
        for k in range(size):
            x = ox + (size - 1 - k)
            y = oy + k
            for t in range(thick):
                put(sheet, f, max(ox, x - t), y, col)

    # 1. Tex_PinkAxolotl_HeartsPetalsFX.png (Adult Cheer / Wave!)
    s1 = np.zeros((64, 384, 4), dtype=np.uint8)
    draw_heart(s1, 0, 22, 46, 1, W)
    draw_petal(s1, 0, 46, 46, SOFT)
    draw_heart(s1, 1, 20, 36, 2, W)
    draw_petal(s1, 1, 46, 38, W)
    draw_heart(s1, 2, 18, 24, 2, W)
    draw_heart(s1, 2, 48, 28, 1, W)
    draw_petal(s1, 2, 34, 42, SOFT)
    draw_heart(s1, 3, 20, 16, 2, W)
    draw_heart(s1, 3, 48, 20, 1, SOFT)
    draw_petal(s1, 3, 34, 32, W)
    draw_heart(s1, 4, 24, 12, 1, SOFT)
    draw_petal(s1, 4, 44, 16, SOFT)
    draw_spark(s1, 4, 14, 26, 3, W)
    draw_spark(s1, 5, 22, 12, 3, FAINT)
    draw_spark(s1, 5, 44, 12, 2, FAINT)
    out1 = os.path.join(OUT_DIR, "Tex_PinkAxolotl_HeartsPetalsFX.png")
    write_png(out1, s1)

    # 2. Tex_PinkAxolotl_SleepZzzFX.png (Baby Sleepy Zzz + Bubbles, ref pink_axolotl_05_sleep.png!)
    s2 = np.zeros((64, 384, 4), dtype=np.uint8)
    draw_Z(s2, 0, 18, 42, 10, W)
    draw_bubble(s2, 0, 46, 48, 5, SOFT)
    draw_Z(s2, 1, 22, 34, 11, W)
    draw_bubble(s2, 1, 48, 38, 6, SOFT)
    draw_Z(s2, 2, 12, 40, 10, SOFT)
    draw_Z(s2, 2, 30, 20, 14, W)
    draw_bubble(s2, 2, 50, 44, 5, W)
    draw_Z(s2, 3, 16, 32, 10, W)
    draw_Z(s2, 3, 36, 12, 15, W)
    draw_bubble(s2, 3, 52, 32, 5, SOFT)
    draw_Z(s2, 4, 20, 22, 10, SOFT)
    draw_Z(s2, 4, 40,  8, 13, SOFT)
    draw_Z(s2, 5, 42,  8, 11, FAINT)
    draw_bubble(s2, 5, 24, 16, 4, FAINT)
    out2 = os.path.join(OUT_DIR, "Tex_PinkAxolotl_SleepZzzFX.png")
    write_png(out2, s2)

    # 3. Tex_PinkAxolotl_HatchPopFX.png (Bold comic pop rays + stars + heart for Egg Hatching!)
    s3 = np.zeros((64, 384, 4), dtype=np.uint8)
    def draw_ray(sheet, f, x0, y0, x1, y1, col):
        steps = max(2, int(math.hypot(x1 - x0, y1 - y0) * 2))
        for k in range(steps + 1):
            t = k / float(steps)
            x = int(round(x0 + (x1 - x0) * t))
            y = int(round(y0 + (y1 - y0) * t))
            fill_block(sheet, f, x - 1, y - 1, 4, col)

    draw_ray(s3, 0, 20, 50,  8, 34, W)
    draw_ray(s3, 0, 32, 48, 32, 24, W)
    draw_ray(s3, 0, 44, 50, 56, 34, W)
    draw_ray(s3, 1, 16, 42,  4, 24, W)
    draw_ray(s3, 1, 32, 38, 32, 14, W)
    draw_ray(s3, 1, 48, 42, 60, 24, W)
    draw_spark(s3, 1, 20, 20, 3, W)
    draw_spark(s3, 1, 44, 20, 3, W)
    draw_spark(s3, 2, 12, 22, 4, W)
    draw_spark(s3, 2, 52, 22, 4, W)
    draw_heart(s3, 2, 32, 20, 2, W)
    draw_bubble(s3, 2, 18, 42, 5, SOFT)
    draw_bubble(s3, 2, 46, 42, 5, SOFT)
    draw_spark(s3, 3, 10, 14, 3, SOFT)
    draw_spark(s3, 3, 54, 14, 3, SOFT)
    draw_heart(s3, 3, 32, 14, 2, W)
    draw_bubble(s3, 3, 18, 32, 5, W)
    draw_bubble(s3, 3, 46, 32, 5, W)
    draw_heart(s3, 4, 32, 12, 1, SOFT)
    draw_spark(s3, 4, 14, 16, 3, SOFT)
    draw_spark(s3, 4, 50, 16, 3, SOFT)
    draw_spark(s3, 5, 32, 10, 2, FAINT)
    draw_spark(s3, 5, 18, 12, 2, FAINT)
    draw_spark(s3, 5, 46, 12, 2, FAINT)
    out3 = os.path.join(OUT_DIR, "Tex_PinkAxolotl_HatchPopFX.png")
    write_png(out3, s3)

    # Save dark-background preview strip of all 3 FX strips stacked!
    prev = np.full((64 * 3 * 2, 384 * 2, 3), 46, dtype=np.uint8)
    for idx, (strip, tint) in enumerate([
        (s1, np.array([255, 168, 214], dtype=np.float32)),
        (s2, np.array([204, 172, 255], dtype=np.float32)),
        (s3, np.array([255, 222, 168], dtype=np.float32)),
    ]):
        a = strip[:, :, 3:4].astype(np.float32) / 255.0
        rgb = np.clip((strip[:, :, :3] / 255.0) * tint * a + 46.0 * (1.0 - a), 0, 255).astype(np.uint8)
        up = np.repeat(np.repeat(rgb, 2, axis=0), 2, axis=1)
        prev[idx * 128:(idx + 1) * 128, :, :] = up
    write_png(os.path.join(PREVIEW_DIR, "Preview_PinkAxolotl_3FXStrips.png"), prev)
    print(f"FX_STRIPS_OK: HeartsPetals ({os.path.getsize(out1)} B), SleepZzz ({os.path.getsize(out2)} B), HatchPop ({os.path.getsize(out3)} B)")


if __name__ == "__main__":
    build_palettes()
    build_face_atlases()
    build_fx_strips()
