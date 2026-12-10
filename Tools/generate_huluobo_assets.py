#!/usr/bin/env python3
r"""
Generates all Huluobo (胡萝卜 · 27期莉蔻 Liko 粉丝蹲坐黑橙小兔) crisp 16-color palettes,
8-expression official FacePlate atlas, and 2 signature 12 FPS pixel-art FX strips:
  1. Two 16x16 pure-color Palette PNGs (FilterMode.Point, 0 UV bleed):
       Tex_Huluobo_Standard_Palette.png    (Official warm charcoal-brown fur + carrot-orange ears/pads/bow/headphones!)
       Tex_Huluobo_CarrotBoss_Palette.png  (1.60x Boss variant: rich espresso-charcoal + blazing carrot-orange + gold accents)
  2. One 256x128 RGBA (4x2 = 8 slots, 64x64/cell) Premultiplied-Alpha FacePlate Atlas
     calibrated 1:1 to Part_FacePlate.obj (1.48:1 wide mochi cheek aspect):
       0: Idle      (huluobo_01 — amber-orange vertical oval eyes + dot brows + smoky cheek + '=' whiskers + tiny 'w' mouth)
       1: Cheer     (huluobo_02 — bright sparkling cheer amber eyes + joyful open orange heart-bean mouth, pairs w/ Glowsticks!)
       2: HappyXD   (huluobo_03 — bold '> <' squeezed laughing eyes + happy open orange mouth)
       3: CozySmile (huluobo_04 — cozy curved '⌒ ⌒' closed happy eyes + warm smile; also reused for single-slot Blink!)
       4: Cry       (huluobo_05 — watery multi-highlight amber eyes + wavy sky-blue waterfall tears T_T + '^' frown)
       5: Angry     (huluobo_06 — glaring/pressed amber eyes + angled brows + '^' grimace + twin vivid crimson '💢' anger veins!)
       6: Gaming    (huluobo_07 — focused alert round amber eyes + concentrated little open mouth)
       7: Omega     (huluobo_10 — iconic doodle '| ω |' vertical stick eyes + wide omega bunny mouth!)
  3. Two 384x64 RGBA (6x1, 64x64/frame, white-mask tintable) 12 FPS Pixel FX Strips:
       Tex_Huluobo_CheerSparksFX.png (rising pixel stars, cheer rays & bunny-hearts for CheerGlowsticks / HappyHop!)
       Tex_Huluobo_MusicNotesFX.png  (bouncy floating pixel ♪ & ♫ notes for Huluobo_Headphones, ref huluobo_08!)
"""

import math
import os
import struct
import zlib
import numpy as np

OUT_DIR = r"d:\Unity_ProjectGame\Chu2uDungeon\UnityProject\Assets\_Project\Art\Models\Characters\Huluobo"
PREVIEW_DIR = r"C:\Users\hhh12\.gemini\antigravity\brain\a80ba750-33aa-4205-8801-69683842a661\scratch"

# FacePlate horizontal stretch factor (must match Part_FacePlate aspect in process_tripo_huluobo.py!)
FACE_ASPECT_X = 1.48

# 16-Color Palette Slot Indices (shared with Tools/process_tripo_huluobo.py):
#   0  BodyMain         - Warm medium-dark charcoal-brown fur (#524A44, readable at 53 px/m, NOT pure black!)
#   1  BodyShade        - Warm deeper charcoal underbelly / ear rim / sole base (#403934)
#   2  BodyLight        - Soft warm charcoal-taupe highlight (pom-pom tail / cheek bevel) (#645B54)
#   3  EarOrange        - Vivid warm carrot-orange inner ear (#FC9844)
#   4  EarOrangeDeep    - Deeper carrot-orange inner ear root shadow (#E47424)
#   5  PawOrange        - Bright vivid carrot-orange paw pads & toe beans (#FD9E4A)
#   6  BowBlack         - Deep rich charcoal-black bowtie ribbon (#2E2927)
#   7  BowOrange        - Crisp carrot-orange bowtie stripe & badge outline (#FC9640)
#   8  BadgeWhite       - Warm cream-white bunny-head brooch fill (#FEF9F2)
#   9  HeadphoneBand    - Matte charcoal headphone headband & outer cups (#34302E)
#  10  HeadphoneCupHi   - Subtle slate-charcoal cup bezel (#544D49)
#  11  HeadphonePad     - Vivid fluffy carrot-orange headphone cushion & inner band (#FE943A)
#  12  HeadphonePadDeep - Deeper orange earpad recess (#E06E20)
#  13  GlowstickCore    - Bright luminous warm gold-orange glowstick tip (#FFE488)
#  14  GlowstickBody    - Vivid concert carrot-orange glowstick blade (#FF942E)
#  15  GlowstickGrip    - Matte dark glowstick grip handle (#383436)
VARIANT_PALETTES = {
    "Standard": [
        ( 82,  74,  68),  # 0  BodyMain (#524A44)
        ( 64,  57,  52),  # 1  BodyShade (#403934)
        (100,  91,  84),  # 2  BodyLight (#645B54)
        (252, 152,  68),  # 3  EarOrange (#FC9844)
        (228, 116,  36),  # 4  EarOrangeDeep (#E47424)
        (253, 158,  74),  # 5  PawOrange (#FD9E4A)
        ( 46,  41,  39),  # 6  BowBlack (#2E2927)
        (252, 150,  64),  # 7  BowOrange (#FC9640)
        (254, 249, 242),  # 8  BadgeWhite (#FEF9F2)
        ( 52,  48,  46),  # 9  HeadphoneBand (#34302E)
        ( 84,  77,  73),  # 10 HeadphoneCupHi (#544D49)
        (254, 148,  58),  # 11 HeadphonePad (#FE943A)
        (224, 110,  32),  # 12 HeadphonePadDeep (#E06E20)
        (255, 228, 136),  # 13 GlowstickCore (#FFE488)
        (255, 148,  46),  # 14 GlowstickBody (#FF942E)
        ( 56,  52,  54),  # 15 GlowstickGrip (#383436)
    ],
    "CarrotBoss": [
        ( 74,  64,  60),  # 0  BodyMain (rich warm espresso-charcoal boss fur)
        ( 56,  48,  45),  # 1  BodyShade
        ( 94,  82,  77),  # 2  BodyLight
        (255, 138,  46),  # 3  EarOrange (blazing vivid tangerine-carrot)
        (226,  98,  22),  # 4  EarOrangeDeep
        (255, 144,  50),  # 5  PawOrange
        ( 38,  32,  32),  # 6  BowBlack
        (255, 168,  48),  # 7  BowOrange (bright golden-orange boss trim)
        (255, 244, 208),  # 8  BadgeWhite (warm golden-cream boss brooch)
        ( 44,  38,  40),  # 9  HeadphoneBand
        ( 82,  70,  66),  # 10 HeadphoneCupHi
        (255, 132,  38),  # 11 HeadphonePad
        (218,  90,  20),  # 12 HeadphonePadDeep
        (255, 238, 148),  # 13 GlowstickCore
        (255, 128,  34),  # 14 GlowstickBody
        ( 48,  44,  48),  # 15 GlowstickGrip
    ],
}

FACE_COLORS = {
    "ink":          ( 26,  21,  20, 255),  # #1A1514 crisp deep warm ink outline
    "brow":         ( 40,  34,  32, 240),  # subtle dark charcoal dot eyebrows
    "cheek":        ( 48,  41,  39, 175),  # authentic smoky dark-charcoal cheek puff (ref 01..07!)
    "cheek_warm":   ( 66,  48,  42, 195),  # slightly warmer cheek puff for Happy/Cozy
    "nose":         ( 42,  35,  33, 210),  # soft dark snout shadow
    "eye_orange":   (252, 152,  60, 255),  # #FC983C rich vivid amber-orange iris
    "eye_light":    (255, 194, 108, 255),  # #FFC26C warm bright lower-iris glow
    "eye_white":    (255, 251, 244, 255),  # crisp warm white specular / eye lower rim
    "mouth_orange": (252, 162,  82, 255),  # #FCA252 cute open orange-peach mouth fill (ref 02/03/04/07!)
    "tear_fill":    (194, 232, 255, 250),  # #C2E8FF bright sky-blue waterfall tear (ref 05!)
    "tear_rim":     (128, 194, 242, 255),  # #80C2F2 crisp blue tear edge
    "vein_red":     (218,  42,  42, 255),  # #DA2A2A vivid crimson anger vein (ref 06!)
    "vein_dark":    (122,  20,  22, 255),  # #7A1416 dark crimson vein outline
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
        out = os.path.join(OUT_DIR, f"Tex_Huluobo_{name}_Palette.png")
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


def draw_ellipse(buf, cx, cy, rx, ry, col, soft=1.4, clip_ymin=None, clip_ymax=None):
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


def draw_soft_cheek(buf, cx, cy, rx, ry, col):
    """Smooth radial falloff smoky cheek puff (zero harsh ring on charcoal fur)."""
    h, w, _ = buf.shape
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    d2 = ((xx - cx) / max(1e-3, rx)) ** 2 + ((yy - cy) / max(1e-3, ry)) ** 2
    mask = np.clip(1.0 - d2, 0.0, 1.0) ** 1.35
    blend_rgba(buf, mask, col)


def draw_thick_polyline(buf, pts, radius, col, aspect_x=FACE_ASPECT_X):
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


def downsample_box_4x_premul(arr_f):
    """Exact 4x4 Premultiplied-Alpha box-filter downsample (256x256 -> 64x64) with zero dark edge halos!"""
    h, w, c = arr_f.shape
    pre = np.empty_like(arr_f)
    pre[:, :, :3] = arr_f[:, :, :3] * arr_f[:, :, 3:4]
    pre[:, :, 3] = arr_f[:, :, 3]
    small = pre.reshape(h // 4, 4, w // 4, 4, c).mean(axis=(1, 3))
    out = np.zeros_like(small)
    a = small[:, :, 3]
    valid = a > 0.015
    out[valid, :3] = np.clip(small[valid, :3] / a[valid, None], 0.0, 1.0)
    # Clean crisp alpha threshold for Point-filtered pixel clarity at 53 px/m
    out[:, :, 3] = np.where(a < 0.18, 0.0, np.where(a > 0.72, 1.0, a))
    return np.clip(out * 255.0 + 0.5, 0, 255).astype(np.uint8)


def draw_cheeks_and_whiskers(buf, bx_l, bx_r, by, cheek_col, ink_col):
    # Smoky dark cheek puffs
    draw_soft_cheek(buf, bx_l, by, 26.0, 26.0, cheek_col)
    draw_soft_cheek(buf, bx_r, by, 26.0, 26.0, cheek_col)
    # Iconic tiny '=' whisker ticks on left & right outer cheeks (ref 01..07)
    draw_thick_polyline(buf, [(bx_l - 22, by - 8), (bx_l - 10, by - 5)], 3.8, ink_col)
    draw_thick_polyline(buf, [(bx_l - 21, by + 5), (bx_l - 10, by + 4)], 3.8, ink_col)
    draw_thick_polyline(buf, [(bx_r + 22, by - 8), (bx_r + 10, by - 5)], 3.8, ink_col)
    draw_thick_polyline(buf, [(bx_r + 21, by + 5), (bx_r + 10, by + 4)], 3.8, ink_col)


def draw_amber_eye(buf, cx, cy, rx, ry, mode="idle", side="L"):
    """Draws Huluobo's iconic crisp vertical-oval amber-orange eye (ref huluobo_01, 02, 05, 06, 07)."""
    ink = FACE_COLORS["ink"]
    orange = FACE_COLORS["eye_orange"]
    light = FACE_COLORS["eye_light"]
    white = FACE_COLORS["eye_white"]

    clip_top = (cy - ry * 0.62) if mode == "angry" else None

    # Crisp dark ink outer contour
    draw_ellipse(buf, cx, cy, rx + 5.0, ry + 6.5, ink, clip_ymin=clip_top)
    # Tiny outer upper lash tick (ref 01/02/06/07)
    lash_dx = -1.0 if side == "L" else 1.0
    lash_y = (cy - ry * 0.56) if mode == "angry" else (cy - ry * 0.78)
    draw_thick_polyline(buf, [(cx + lash_dx * (rx * 0.65), lash_y), (cx + lash_dx * (rx + 7.0), lash_y - 6.0)], 4.8, ink)

    # Warm white inner rim glow at bottom-outer edge (signature touch from huluobo_01/02/06/07!)
    draw_ellipse(buf, cx, cy + 1.5, rx + 0.8, ry + 1.0, white, clip_ymin=clip_top)
    # Vivid amber-orange iris fill
    draw_ellipse(buf, cx - lash_dx * 1.0, cy - 0.5, rx - 1.8, ry - 2.5, orange, clip_ymin=clip_top)
    # Lower warm bright amber sheen
    draw_ellipse(buf, cx, cy + ry * 0.25, rx * 0.65, ry * 0.42, light, clip_ymin=clip_top)

    if mode == "cry":
        # Watery multi-bubble bright white tear highlights (ref huluobo_05!)
        draw_ellipse(buf, cx - 3.5, cy - ry * 0.34, rx * 0.46, ry * 0.34, white)
        draw_ellipse(buf, cx + 3.0, cy + ry * 0.22, rx * 0.40, ry * 0.30, white)
        draw_ellipse(buf, cx - 5.0, cy + ry * 0.36, rx * 0.22, ry * 0.18, white)
    elif mode == "cheer":
        # Extra-sparkly cheer highlights (ref huluobo_02!)
        draw_ellipse(buf, cx - 3.5, cy - ry * 0.34, rx * 0.40, ry * 0.32, white)
        draw_ellipse(buf, cx + 3.5, cy + ry * 0.32, rx * 0.24, ry * 0.20, white)
    else:
        # Clean crisp upper-left 2D anime highlight dot (ref 01/06/07)
        hy = cy - ry * 0.28 if mode != "angry" else cy - ry * 0.12
        draw_ellipse(buf, cx - 3.0, hy, rx * 0.34, ry * 0.26, white, clip_ymin=clip_top)

    if mode == "angry":
        # Slight pressed upper lid bar for grumpy glare (ref huluobo_06!)
        draw_thick_polyline(buf, [(cx - rx - 6.0, clip_top + 2.0), (cx + rx + 6.0, clip_top + 2.0)], 6.5, ink)


def draw_open_bean_mouth(buf, cx, cy, rx=16.5, ry=19.5):
    """Cute open orange bean/heart mouth seen in huluobo_02, 03, 04, 07!"""
    ink = FACE_COLORS["ink"]
    fill = FACE_COLORS["mouth_orange"]
    draw_ellipse(buf, cx, cy, rx + 5.2, ry + 6.0, ink)
    draw_ellipse(buf, cx, cy, rx, ry, fill)
    # Tiny cute top indent notch (giving the heart/bean mouth silhouette from 02/03/04!)
    draw_ellipse(buf, cx + 2.0, cy - ry * 0.72, 5.2, 6.2, ink)


def draw_w_mouth(buf, cx, cy, col, span=20.0, dip=12.0, radius=6.8):
    left = quad_bezier((cx - span, cy - 2), (cx - span * 0.5, cy + dip), (cx, cy - 2))
    right = quad_bezier((cx, cy - 2), (cx + span * 0.5, cy + dip), (cx + span, cy - 2))
    draw_thick_polyline(buf, left, radius, col)
    draw_thick_polyline(buf, right, radius, col)


def draw_anger_vein(buf, cx, cy, scale=1.0):
    """Draws a crisp red anime '💢' cross-vein symbol (ref huluobo_06!) with dark crimson outline."""
    red = FACE_COLORS["vein_red"]
    dark = FACE_COLORS["vein_dark"]
    s = scale
    # 4 curved L-brackets facing outward from (cx, cy)
    arms = [
        # Top-Left corner
        [(cx - 16 * s, cy - 5 * s), (cx - 6 * s, cy - 6 * s), (cx - 5 * s, cy - 18 * s)],
        # Top-Right corner
        [(cx + 16 * s, cy - 5 * s), (cx + 6 * s, cy - 6 * s), (cx + 5 * s, cy - 18 * s)],
        # Bottom-Left corner
        [(cx - 16 * s, cy + 5 * s), (cx - 6 * s, cy + 6 * s), (cx - 5 * s, cy + 18 * s)],
        # Bottom-Right corner
        [(cx + 16 * s, cy + 5 * s), (cx + 6 * s, cy + 6 * s), (cx + 5 * s, cy + 18 * s)],
    ]
    for pts in arms:
        draw_thick_polyline(buf, pts, 7.6 * s, dark)
    for pts in arms:
        draw_thick_polyline(buf, pts, 4.6 * s, red)


def build_expression_cell(idx):
    """Renders one 256x256 supersampled expression cell (UV aspect 1.48:1 compensated!)."""
    buf = np.zeros((256, 256, 4), dtype=np.float32)
    ink = FACE_COLORS["ink"]
    brow = FACE_COLORS["brow"]
    cheek = FACE_COLORS["cheek"]
    cheek_warm = FACE_COLORS["cheek_warm"]
    nose = FACE_COLORS["nose"]
    tear_fill = FACE_COLORS["tear_fill"]
    tear_rim = FACE_COLORS["tear_rim"]

    cx = 128.0
    ex_l, ex_r = 66.0, 190.0
    ey = 114.0
    my = 158.0
    bx_l, bx_r = 36.0, 220.0
    by = 144.0
    ny = 132.0

    # Eye radii compensated for 1.48x horizontal UV stretch (+12% bolder for 53 px/m 34-deg overhead clarity!)
    eye_ry = 33.5
    eye_rx = 18.2  # visual aspect ~ 18.2*1.48 : 33.5 = 0.80 (crisp vertical amber oval!)

    if idx == 0:
        # 0: Idle (huluobo_01 — canonical amber eyes + dot brows + smoky cheek + '=' whiskers + tiny 'w' mouth!)
        draw_cheeks_and_whiskers(buf, bx_l, bx_r, by, cheek, ink)
        draw_soft_cheek(buf, cx, ny, 14.0, 12.0, nose)
        draw_ellipse(buf, ex_l + 6, ey - 46, 7.5, 5.5, brow)
        draw_ellipse(buf, ex_r - 6, ey - 46, 7.5, 5.5, brow)
        draw_amber_eye(buf, ex_l, ey, eye_rx, eye_ry, mode="idle", side="L")
        draw_amber_eye(buf, ex_r, ey, eye_rx, eye_ry, mode="idle", side="R")
        draw_w_mouth(buf, cx, my - 4, ink, span=20.0, dip=12.0, radius=6.4)

    elif idx == 1:
        # 1: Cheer (huluobo_02 — sparkling amber cheer eyes + joyful open orange bean mouth!)
        draw_cheeks_and_whiskers(buf, bx_l, bx_r, by, cheek_warm, ink)
        draw_soft_cheek(buf, cx, ny, 13.0, 11.0, nose)
        draw_ellipse(buf, ex_l + 6, ey - 50, 7.5, 5.5, brow)
        draw_ellipse(buf, ex_r - 6, ey - 50, 7.5, 5.5, brow)
        draw_amber_eye(buf, ex_l, ey - 2, eye_rx * 1.06, eye_ry * 1.06, mode="cheer", side="L")
        draw_amber_eye(buf, ex_r, ey - 2, eye_rx * 1.06, eye_ry * 1.06, mode="cheer", side="R")
        draw_open_bean_mouth(buf, cx, my + 2, rx=16.5, ry=19.5)

    elif idx == 2:
        # 2: HappyXD (huluobo_03 — bold '> <' laughing eyes + joyful open orange mouth!)
        draw_cheeks_and_whiskers(buf, bx_l, bx_r, by, cheek_warm, ink)
        draw_soft_cheek(buf, cx, ny, 13.0, 11.0, nose)
        draw_ellipse(buf, ex_l + 6, ey - 48, 7.5, 5.5, brow)
        draw_ellipse(buf, ex_r - 6, ey - 48, 7.5, 5.5, brow)
        draw_thick_polyline(buf, [(ex_l - 18, ey - 16), (ex_l + 16, ey + 2), (ex_l - 18, ey + 18)], 10.5, ink)
        draw_thick_polyline(buf, [(ex_r + 18, ey - 16), (ex_r - 16, ey + 2), (ex_r + 18, ey + 18)], 10.5, ink)
        draw_open_bean_mouth(buf, cx, my + 2, rx=17.0, ry=20.0)

    elif idx == 3:
        # 3: CozySmile (huluobo_04 — cozy curved '⌒ ⌒' closed happy eyes + warm smile; also single-slot Blink!)
        draw_cheeks_and_whiskers(buf, bx_l, bx_r, by, cheek_warm, ink)
        draw_soft_cheek(buf, cx, ny, 13.0, 11.0, nose)
        draw_ellipse(buf, ex_l + 6, ey - 46, 7.5, 5.5, brow)
        draw_ellipse(buf, ex_r - 6, ey - 46, 7.5, 5.5, brow)
        arc_l = quad_bezier((ex_l - 20, ey + 8), (ex_l, ey - 14), (ex_l + 18, ey + 8))
        arc_r = quad_bezier((ex_r - 18, ey + 8), (ex_r, ey - 14), (ex_r + 20, ey + 8))
        draw_thick_polyline(buf, arc_l, 10.2, ink)
        draw_thick_polyline(buf, arc_r, 10.2, ink)
        # Cute little outer upturned lash ticks (ref huluobo_04!)
        draw_thick_polyline(buf, [(ex_l - 16, ey + 2), (ex_l - 25, ey - 7)], 5.5, ink)
        draw_thick_polyline(buf, [(ex_r + 16, ey + 2), (ex_r + 25, ey - 7)], 5.5, ink)
        draw_open_bean_mouth(buf, cx, my + 2, rx=15.0, ry=17.5)

    elif idx == 4:
        # 4: Cry (huluobo_05 — watery amber eyes + thick wavy sky-blue waterfall tears T_T + '^' frown!)
        draw_cheeks_and_whiskers(buf, bx_l, bx_r, by, cheek, ink)
        draw_soft_cheek(buf, cx, ny, 13.0, 11.0, nose)
        # Worried outward-drooped dot brows
        draw_thick_polyline(buf, [(ex_l - 2, ey - 42), (ex_l + 12, ey - 50)], 6.5, brow)
        draw_thick_polyline(buf, [(ex_r + 2, ey - 42), (ex_r - 12, ey - 50)], 6.5, brow)
        # Thick wavy sky-blue waterfall tear streams pouring from lower eyes down cheeks!
        tear_l = [(ex_l - 2, ey + 24), (ex_l - 12, ey + 52), (ex_l - 6, ey + 74), (ex_l - 22, ey + 102)]
        tear_r = [(ex_r + 2, ey + 24), (ex_r + 12, ey + 52), (ex_r + 6, ey + 74), (ex_r + 22, ey + 102)]
        draw_thick_polyline(buf, tear_l, 17.5, tear_rim)
        draw_thick_polyline(buf, tear_r, 17.5, tear_rim)
        draw_thick_polyline(buf, tear_l, 13.0, tear_fill)
        draw_thick_polyline(buf, tear_r, 13.0, tear_fill)
        # Draw watery eyes cleanly over top of tear streams
        draw_amber_eye(buf, ex_l, ey, eye_rx * 1.05, eye_ry * 1.06, mode="cry", side="L")
        draw_amber_eye(buf, ex_r, ey, eye_rx * 1.05, eye_ry * 1.06, mode="cry", side="R")
        # Quivering inverted '^' frown mouth
        frown = quad_bezier((cx - 18, my + 12), (cx, my - 10), (cx + 18, my + 12))
        draw_thick_polyline(buf, frown, 7.2, ink)

    elif idx == 5:
        # 5: Angry (huluobo_06 — glaring pressed amber eyes + furrowed brows + '^' grimace + twin crimson '💢'!)
        draw_cheeks_and_whiskers(buf, bx_l, bx_r, by, cheek, ink)
        draw_soft_cheek(buf, cx, ny, 13.0, 11.0, nose)
        # Furrowed inward-angled dark brows
        draw_thick_polyline(buf, [(ex_l - 6, ey - 46), (ex_l + 14, ey - 36)], 7.2, ink)
        draw_thick_polyline(buf, [(ex_r + 6, ey - 46), (ex_r - 14, ey - 36)], 7.2, ink)
        # Glaring/slightly pressed amber eyes faithful to huluobo_06!
        draw_amber_eye(buf, ex_l, ey + 2, eye_rx * 1.02, eye_ry * 0.96, mode="angry", side="L")
        draw_amber_eye(buf, ex_r, ey + 2, eye_rx * 1.02, eye_ry * 0.96, mode="angry", side="R")
        # Angry inverted '^' pout mouth
        frown = quad_bezier((cx - 18, my + 10), (cx, my - 12), (cx + 18, my + 10))
        draw_thick_polyline(buf, frown, 7.6, ink)
        # Twin vivid crimson anger veins '💢' on viewer-right forehead (ref huluobo_06!)
        draw_anger_vein(buf, 198.0, 46.0, scale=1.18)
        draw_anger_vein(buf, 224.0, 82.0, scale=0.82)

    elif idx == 6:
        # 6: Gaming (huluobo_07 — focused round alert amber eyes + serious cute open mouth!)
        draw_cheeks_and_whiskers(buf, bx_l, bx_r, by, cheek, ink)
        draw_soft_cheek(buf, cx, ny, 13.0, 11.0, nose)
        draw_ellipse(buf, ex_l + 6, ey - 46, 8.2, 5.8, brow)
        draw_ellipse(buf, ex_r - 6, ey - 46, 8.2, 5.8, brow)
        draw_amber_eye(buf, ex_l, ey, eye_rx * 1.08, eye_ry * 1.08, mode="idle", side="L")
        draw_amber_eye(buf, ex_r, ey, eye_rx * 1.08, eye_ry * 1.08, mode="idle", side="R")
        draw_open_bean_mouth(buf, cx, my + 4, rx=14.0, ry=17.0)

    elif idx == 7:
        # 7: Omega (huluobo_10 — iconic derpy '| ω |' vertical line eyes + big cute omega mouth!)
        draw_thick_polyline(buf, [(ex_l - 10, ey - 32), (ex_l - 6, ey + 34)], 10.5, ink)
        draw_thick_polyline(buf, [(ex_r + 10, ey - 32), (ex_r + 6, ey + 34)], 10.5, ink)
        # Bold wide 'ω' cat-bunny mouth centered between vertical stick eyes
        left_w = quad_bezier((cx - 32, ey - 2), (cx - 18, ey + 36), (cx, ey + 8))
        right_w = quad_bezier((cx, ey + 8), (cx + 18, ey + 36), (cx + 32, ey - 2))
        draw_thick_polyline(buf, left_w, 10.0, ink)
        draw_thick_polyline(buf, right_w, 10.0, ink)

    return downsample_box_4x_premul(buf)


def build_face_atlas():
    atlas = np.zeros((128, 256, 4), dtype=np.uint8)
    for idx in range(8):
        cell = build_expression_cell(idx)
        c = idx % 4
        r = idx // 4
        atlas[r * 64:(r + 1) * 64, c * 64:(c + 1) * 64, :] = cell
    out = os.path.join(OUT_DIR, "Tex_Face_Huluobo_Sheet.png")
    write_png(out, atlas)
    print(f"FACE_ATLAS_OK: {os.path.basename(out)} ({os.path.getsize(out)} B)")

    # Save 4x nearest-neighbor composite preview over warm charcoal fur (#524A44) for visual audit!
    bg = np.array([82, 74, 68], dtype=np.float32)
    a = atlas[:, :, 3:4].astype(np.float32) / 255.0
    comp = np.clip(atlas[:, :, :3] * a + bg * (1.0 - a), 0, 255).astype(np.uint8)
    prev = np.repeat(np.repeat(comp, 4, axis=0), 4, axis=1)
    for gx in (256, 512, 768):
        prev[:, gx - 1:gx + 1, :] = [240, 148, 66]
    prev[255:257, :, :] = [240, 148, 66]
    os.makedirs(PREVIEW_DIR, exist_ok=True)
    write_png(os.path.join(PREVIEW_DIR, "Preview_Huluobo_8Expressions.png"), prev)


def build_fx_strips():
    """Builds 2 crisp 384x64 (6x1, 64x64/frame) white-mask tintable 12 FPS pixel FX strips."""
    W = (255, 255, 255, 255)
    SOFT = (255, 240, 224, 235)
    FAINT = (255, 230, 210, 165)

    def put(sheet, f, x, y, col):
        if 0 <= x < 64 and 0 <= y < 64:
            sheet[y, f * 64 + x] = col

    def fill_block(sheet, f, x, y, sz, col):
        for dy in range(sz):
            for dx in range(sz):
                put(sheet, f, x + dx, y + dy, col)

    def fill_rect(sheet, f, x0, y0, w, h, col):
        for dy in range(h):
            for dx in range(w):
                put(sheet, f, x0 + dx, y0 + dy, col)

    def draw_star4(sheet, f, cx, cy, arm, col):
        fill_block(sheet, f, cx - 2, cy - 2, 5, col)
        for s in range(1, arm + 1):
            w = max(1, 3 - s // 2)
            off = w // 2
            fill_block(sheet, f, cx - off, cy - 2 - s * 2, w, col)
            fill_block(sheet, f, cx - off, cy + 2 + s * 2 - w + 1, w, col)
            fill_block(sheet, f, cx - 2 - s * 2, cy - off, w, col)
            fill_block(sheet, f, cx + 2 + s * 2 - w + 1, cy - off, w, col)

    def draw_heart(sheet, f, cx, cy, blk, col):
        grid = [
            "01100110",
            "11111111",
            "11111111",
            "01111110",
            "00111100",
            "00011000",
        ]
        ox = cx - (len(grid[0]) * blk) // 2
        oy = cy - (len(grid) * blk) // 2
        for r, row in enumerate(grid):
            for c, ch in enumerate(row):
                if ch == "1":
                    fill_block(sheet, f, ox + c * blk, oy + r * blk, blk, col)

    def draw_eighth_note(sheet, f, cx, cy, col):
        # Bold chunky pixel ♪ readable at 53 px/m
        fill_rect(sheet, f, cx - 5, cy + 1, 7, 6, col)  # note head
        fill_rect(sheet, f, cx, cy - 11, 3, 14, col)    # stem
        fill_rect(sheet, f, cx + 2, cy - 11, 5, 3, col) # flag top
        fill_rect(sheet, f, cx + 4, cy - 8, 3, 4, col)  # flag tail

    def draw_beamed_notes(sheet, f, cx, cy, col):
        # Bold chunky pixel ♫ readable at 53 px/m
        fill_rect(sheet, f, cx - 10, cy + 2, 6, 5, col)  # left head
        fill_rect(sheet, f, cx + 3, cy, 6, 5, col)       # right head
        fill_rect(sheet, f, cx - 6, cy - 10, 3, 13, col) # left stem
        fill_rect(sheet, f, cx + 7, cy - 12, 3, 13, col) # right stem
        fill_rect(sheet, f, cx - 6, cy - 12, 16, 4, col) # thick top beam

    # 1. Tex_Huluobo_CheerSparksFX.png (CheerGlowsticks / HappyHop stars + hearts!)
    s1 = np.zeros((64, 384, 4), dtype=np.uint8)
    draw_star4(s1, 0, 18, 46, 2, W)
    draw_star4(s1, 0, 46, 44, 2, SOFT)
    draw_star4(s1, 1, 16, 36, 4, W)
    draw_heart(s1, 1, 44, 38, 2, W)
    draw_star4(s1, 2, 14, 26, 5, W)
    draw_heart(s1, 2, 46, 28, 2, W)
    draw_star4(s1, 2, 32, 42, 3, SOFT)
    draw_star4(s1, 3, 18, 18, 4, W)
    draw_heart(s1, 3, 46, 18, 2, SOFT)
    draw_star4(s1, 3, 32, 28, 4, W)
    draw_star4(s1, 4, 20, 12, 3, SOFT)
    draw_star4(s1, 4, 44, 14, 3, SOFT)
    draw_heart(s1, 4, 32, 20, 2, W)
    draw_star4(s1, 5, 22, 10, 2, FAINT)
    draw_star4(s1, 5, 44, 10, 2, FAINT)
    draw_star4(s1, 5, 32, 14, 2, FAINT)
    out1 = os.path.join(OUT_DIR, "Tex_Huluobo_CheerSparksFX.png")
    write_png(out1, s1)

    # 2. Tex_Huluobo_MusicNotesFX.png (Bouncy ♪ ♫ for Huluobo_Headphones, ref huluobo_08!)
    s2 = np.zeros((64, 384, 4), dtype=np.uint8)
    draw_eighth_note(s2, 0, 20, 44, W)
    draw_eighth_note(s2, 1, 18, 34, W)
    draw_beamed_notes(s2, 1, 44, 44, SOFT)
    draw_eighth_note(s2, 2, 16, 24, W)
    draw_beamed_notes(s2, 2, 42, 34, W)
    draw_eighth_note(s2, 3, 20, 16, SOFT)
    draw_beamed_notes(s2, 3, 40, 24, W)
    draw_eighth_note(s2, 3, 52, 44, SOFT)
    draw_beamed_notes(s2, 4, 42, 16, SOFT)
    draw_eighth_note(s2, 4, 24, 28, W)
    draw_eighth_note(s2, 5, 28, 16, FAINT)
    draw_eighth_note(s2, 5, 46, 14, FAINT)
    out2 = os.path.join(OUT_DIR, "Tex_Huluobo_MusicNotesFX.png")
    write_png(out2, s2)

    print(f"FX_STRIPS_OK: CheerSparks ({os.path.getsize(out1)} B), MusicNotes ({os.path.getsize(out2)} B)")


if __name__ == "__main__":
    os.makedirs(OUT_DIR, exist_ok=True)
    build_palettes()
    build_face_atlas()
    build_fx_strips()
