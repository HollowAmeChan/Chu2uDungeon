#!/usr/bin/env python3
r"""
Generates all Yatuanzi (雅团子 · 27期克罗雅 Kloa 粉丝浮空恶魔球) crisp 16-color palettes,
Premultiplied-Alpha 8-expression FacePlate atlases, and 2 signature 12 FPS pixel-art FX strips:

  1. Six 16x16 pure-color Palette PNGs (FilterMode.Point, 0 UV bleed):
       Tex_Yatuanzi_Black_Palette.png    (Canonical warm charcoal-black #484245 + wine-maroon wings, ref yatuanzi_01)
       Tex_Yatuanzi_Pink_Palette.png     (Official sakura-pink #FFD0E2 + blush-white wings, ref yatuanzi_02)
       Tex_Yatuanzi_White_Palette.png    (Holy milk-pearl white + champagne-grey wings)
       Tex_Yatuanzi_Mint_Palette.png     (Pastel mint-teal + ice-teal wings)
       Tex_Yatuanzi_Lavender_Palette.png (Soft taro-lavender + deep royal-violet wings)
       Tex_Yatuanzi_Lemon_Palette.png    (Creamy lemon-yellow + warm tangerine wings; also used for 1.55x GiantBoss!)

  2. Six 256x128 RGBA (4x2 = 8 slots, 64x64/cell) Premultiplied-Alpha FacePlate Atlases
     calibrated 1:1 to Part_FacePlate.obj (1.422:1 UV aspect, zero dark halos!):
       0: SmugDefault    (1:1 official smug golden half-lidded eyes + dot brows + '~w~' open laugh + C cheek curves)
       1: EvilGrin       (Crescent sneaky gold glint eyes + angled brows + jagged teeth grin)
       2: SchemingSquint (Narrow plotting squint eyes w/ gold side-glance + crooked smirk)
       3: GloatLaugh     (Gold-cored '> <' gloating eyes + wide open triangle '▽' laugh + cheek curves)
       4: ShockedCaught  (Caught red-handed wide O_O eyes w/ shrunken gold irises + 'o' mouth)
       5: FakeInnocent   (Sparkly oversized round golden puppy-eyes + raised brows + ':3' mouth)
       6: HurtDizzy      (White-backed '@ @' spiral dizzy eyes + wavy pout mouth)
       7: AngryHiss      (Furious angled brows + pressed golden glare + hissing mouth w/ twin white fangs)

  3. Two 384x64 RGBA (6x1, 64x64/frame, white-mask tintable) 12 FPS Pixel FX Strips:
       Tex_Yatuanzi_SmugSparkFX.png (mischievous floating pixel diamonds, 4-point sparkles & cheeky mini-hearts!)
       Tex_Yatuanzi_DizzyFX.png     (orbiting cartoon dizzy stars & impact sparks for HitBounce!)
"""

import math
import os
import struct
import zlib
import numpy as np

OUT_DIR = r"d:\Unity_ProjectGame\Chu2uDungeon\UnityProject\Assets\_Project\Art\Models\Characters\Yatuanzi"
PREVIEW_DIR = r"C:\Users\hhh12\.gemini\antigravity\brain\0d5a64b8-bfba-4c41-b97a-cedf634a8848\scratch"

# Exact FacePlate horizontal stretch factor (must match build_yatuanzi_meshes.py!)
FACE_ASPECT_X = 1.4222

# 16-Color Palette Slot Mapping (shared 1:1 with Tools/build_yatuanzi_meshes.py):
#   0  BodyMain         1  BodyShade       2  WingMembrane    3  WingMemShade
#   4  WingBone         5  HornDark        6  HornShade       7  HornGold
#   8  HaloDark         9  HaloHi         10  HaloGold       11  TailMain
#  12  TailHeart       13  TailCuff       14  ChainGold      15  RubyGem
VARIANT_PALETTES = {
    "Black": [
        ( 72,  66,  69),  # 0  BodyMain (#484245 warm charcoal, prevents dead-black outline swallow!)
        ( 54,  49,  52),  # 1  BodyShade (#363134)
        ( 96,  50,  52),  # 2  WingMembrane (#603234 deep wine-maroon, ref yatuanzi_01)
        ( 74,  38,  40),  # 3  WingMemShade
        ( 44,  30,  32),  # 4  WingBone
        ( 38,  34,  36),  # 5  HornDark
        ( 26,  22,  24),  # 6  HornShade
        (218, 190, 140),  # 7  HornGold (#DABE8C antique champagne gold)
        ( 42,  34,  37),  # 8  HaloDark
        ( 86,  74,  80),  # 9  HaloHi (crisp gothic edge highlight!)
        (232, 204, 146),  # 10 HaloGold
        ( 54,  46,  49),  # 11 TailMain
        ( 46,  36,  39),  # 12 TailHeart
        ( 28,  22,  24),  # 13 TailCuff
        (224, 192, 126),  # 14 ChainGold
        (206,  38,  46),  # 15 RubyGem (#CE262E vivid crimson ruby)
    ],
    "Pink": [
        (255, 208, 226),  # 0  BodyMain (#FFD0E2 sampled from yatuanzi_02!)
        (244, 178, 204),  # 1  BodyShade
        (255, 234, 242),  # 2  WingMembrane (#FFEAF2 soft blush-white)
        (246, 204, 220),  # 3  WingMemShade
        (218, 140, 172),  # 4  WingBone
        ( 38,  34,  36),  # 5  HornDark (same signature obsidian-gold horns!)
        ( 26,  22,  24),  # 6  HornShade
        (224, 194, 144),  # 7  HornGold
        ( 46,  34,  38),  # 8  HaloDark
        ( 92,  76,  84),  # 9  HaloHi
        (234, 206, 148),  # 10 HaloGold
        (250, 176, 204),  # 11 TailMain
        (252, 148, 186),  # 12 TailHeart (cute bright sakura heart!)
        ( 32,  26,  30),  # 13 TailCuff
        (224, 192, 126),  # 14 ChainGold
        (208,  38,  48),  # 15 RubyGem
    ],
    "White": [
        (246, 242, 248),  # 0  BodyMain (#F6F2F8 holy pearl milk-white)
        (226, 220, 234),  # 1  BodyShade
        (230, 224, 234),  # 2  WingMembrane (pale champagne-grey wings)
        (206, 198, 214),  # 3  WingMemShade
        (168, 156, 174),  # 4  WingBone
        ( 42,  38,  42),  # 5  HornDark
        ( 28,  25,  29),  # 6  HornShade
        (226, 198, 138),  # 7  HornGold
        ( 48,  42,  48),  # 8  HaloDark
        ( 96,  86,  98),  # 9  HaloHi
        (236, 208, 148),  # 10 HaloGold
        (236, 230, 242),  # 11 TailMain
        (222, 208, 228),  # 12 TailHeart
        ( 36,  32,  38),  # 13 TailCuff
        (228, 196, 128),  # 14 ChainGold
        (210,  40,  48),  # 15 RubyGem
    ],
    "Mint": [
        (166, 236, 218),  # 0  BodyMain (#A6ECDA pastel mint-cyan)
        (132, 214, 194),  # 1  BodyShade
        (208, 248, 240),  # 2  WingMembrane (fresh ice-teal)
        (168, 228, 216),  # 3  WingMemShade
        ( 92, 174, 160),  # 4  WingBone
        ( 38,  36,  40),  # 5  HornDark
        ( 26,  24,  28),  # 6  HornShade
        (224, 196, 138),  # 7  HornGold
        ( 42,  36,  42),  # 8  HaloDark
        ( 86,  78,  90),  # 9  HaloHi
        (234, 206, 146),  # 10 HaloGold
        (138, 220, 200),  # 11 TailMain
        (106, 198, 178),  # 12 TailHeart
        ( 30,  28,  34),  # 13 TailCuff
        (224, 192, 126),  # 14 ChainGold
        (208,  38,  50),  # 15 RubyGem
    ],
    "Lavender": [
        (204, 182, 238),  # 0  BodyMain (#CCB6EE soft taro lavender)
        (176, 150, 218),  # 1  BodyShade
        (134,  98, 182),  # 2  WingMembrane (rich deep royal-violet wings)
        (106,  74, 152),  # 3  WingMemShade
        ( 78,  54, 118),  # 4  WingBone
        ( 38,  34,  42),  # 5  HornDark
        ( 26,  22,  30),  # 6  HornShade
        (226, 196, 138),  # 7  HornGold
        ( 44,  36,  48),  # 8  HaloDark
        ( 90,  78, 100),  # 9  HaloHi
        (236, 206, 148),  # 10 HaloGold
        (178, 150, 220),  # 11 TailMain
        (146, 110, 198),  # 12 TailHeart
        ( 32,  26,  38),  # 13 TailCuff
        (226, 194, 128),  # 14 ChainGold
        (210,  40,  54),  # 15 RubyGem
    ],
    "Lemon": [
        (252, 232, 136),  # 0  BodyMain (#FCE888 creamy lemon-yellow; also 1.55x GiantBoss!)
        (240, 204,  96),  # 1  BodyShade
        (244, 162,  80),  # 2  WingMembrane (vivid warm tangerine-orange)
        (222, 132,  56),  # 3  WingMemShade
        (172,  92,  38),  # 4  WingBone
        ( 40,  34,  34),  # 5  HornDark
        ( 26,  22,  22),  # 6  HornShade
        (236, 202, 128),  # 7  HornGold
        ( 46,  36,  36),  # 8  HaloDark
        ( 94,  78,  76),  # 9  HaloHi
        (242, 212, 144),  # 10 HaloGold
        (244, 210, 104),  # 11 TailMain
        (240, 168,  70),  # 12 TailHeart
        ( 32,  26,  26),  # 13 TailCuff
        (232, 198, 122),  # 14 ChainGold
        (214,  36,  42),  # 15 RubyGem
    ],
}

VARIANT_FACE_COLORS = {
    "Black": {
        "ink":       ( 24,  18,  20, 255),
        "brow_fill": ( 50,  40,  42, 255),
        "cheek":     ( 28,  22,  24, 235),
        "mouth":     (198, 102,  66, 255),
        "tongue":    (238, 148, 108, 255),
    },
    "Pink": {
        "ink":       (108,  50,  74, 255),
        "brow_fill": (244, 168, 198, 255),
        "cheek":     (194, 110, 144, 228),
        "mouth":     (206, 104, 128, 255),
        "tongue":    (246, 152, 168, 255),
    },
    "White": {
        "ink":       ( 62,  52,  70, 255),
        "brow_fill": (212, 200, 222, 255),
        "cheek":     (170, 152, 182, 218),
        "mouth":     (216, 110, 126, 255),
        "tongue":    (248, 158, 168, 255),
    },
    "Mint": {
        "ink":       ( 40,  74,  72, 255),
        "brow_fill": (122, 204, 186, 255),
        "cheek":     ( 74, 150, 138, 222),
        "mouth":     (212, 106, 116, 255),
        "tongue":    (246, 152, 158, 255),
    },
    "Lavender": {
        "ink":       ( 62,  42,  90, 255),
        "brow_fill": (166, 136, 212, 255),
        "cheek":     (122,  90, 170, 226),
        "mouth":     (210, 100, 132, 255),
        "tongue":    (246, 148, 172, 255),
    },
    "Lemon": {
        "ink":       ( 76,  50,  26, 255),
        "brow_fill": (236, 196,  90, 255),
        "cheek":     (196, 134,  54, 226),
        "mouth":     (210,  96,  66, 255),
        "tongue":    (246, 148, 108, 255),
    },
}

GOLD_IRIS_FILL  = (253, 202,  68, 255)  # #FDCA44 iconic Kloa/Yatuanzi gold iris
GOLD_IRIS_RING  = (226, 140,  22, 255)  # #E28C16 warm amber outer ring
GOLD_IRIS_INNER = (242, 172,  32, 255)  # #F2AC20 inner amber depth
WHITE_SCLERA    = (255, 254, 252, 255)
TEETH_WHITE     = (255, 252, 248, 255)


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
        out = os.path.join(OUT_DIR, f"Tex_Yatuanzi_{name}_Palette.png")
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
    px_scale = min(rx, ry)
    mask = np.clip((1.0 - d) * (px_scale / soft) + 0.5, 0.0, 1.0)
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


def draw_filled_poly(buf, pts, col):
    h, w, _ = buf.shape
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    inside = np.zeros((h, w), dtype=bool)
    n = len(pts)
    j = n - 1
    for i in range(n):
        xi, yi = pts[i]
        xj, yj = pts[j]
        denom = (yj - yi) if abs(yj - yi) >= 1e-6 else 1e-6
        cond = ((yi > yy) != (yj > yy)) & (xx < (xj - xi) * (yy - yi) / denom + xi)
        inside ^= cond
        j = i
    blend_rgba(buf, inside.astype(np.float32), col)


def quad_bezier(p0, p1, p2, n=24):
    return [
        (
            (1.0 - i / n) ** 2 * p0[0] + 2.0 * (1.0 - i / n) * (i / n) * p1[0] + (i / n) ** 2 * p2[0],
            (1.0 - i / n) ** 2 * p0[1] + 2.0 * (1.0 - i / n) * (i / n) * p1[1] + (i / n) ** 2 * p2[1],
        )
        for i in range(n + 1)
    ]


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
    out[:, :, 3] = np.where(a < 0.18, 0.0, np.where(a > 0.72, 1.0, a))
    return np.clip(out * 255.0 + 0.5, 0, 255).astype(np.uint8)


def draw_cheek_cs(buf, pal, cx=128.0, y=194.0, dx=70.0, r=21.0):
    col = pal["cheek"]
    pts_l = [(cx - dx + r * 0.65 * math.cos(a), y + r * math.sin(a)) for a in np.linspace(-math.pi * 0.68, math.pi * 0.68, 20)]
    pts_r = [(cx + dx - r * 0.65 * math.cos(a), y + r * math.sin(a)) for a in np.linspace(-math.pi * 0.68, math.pi * 0.68, 20)]
    draw_thick_polyline(buf, pts_l, 5.2, col)
    draw_thick_polyline(buf, pts_r, 5.2, col)


def draw_dot_brows(buf, pal, lx=102.0, rx=154.0, y=64.0):
    for bx in (lx, rx):
        draw_ellipse(buf, bx, y, 11.5, 11.0, pal["ink"])
        draw_ellipse(buf, bx, y, 6.5, 6.2, pal["brow_fill"])


def draw_smug_eye(buf, pal, ex, ey, side="L", half_lid=True, iris_scale=1.0, iris_dx=0.0):
    """Bold 53 px/m-calibrated smug golden eye matching yatuanzi_01 & 02!"""
    rx, ry = 38.0, 35.0
    ink = pal["ink"]
    slope = -0.15 if side == "L" else 0.15

    h, w, _ = buf.shape
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    d_outer = np.sqrt(((xx - ex) / (rx + 6.5)) ** 2 + ((yy - ey) / (ry + 7.5)) ** 2)
    d_inner = np.sqrt(((xx - ex) / rx) ** 2 + ((yy - ey) / ry) ** 2)

    if half_lid:
        top_cut = (ey - 4.0) + slope * (xx - ex)
        mask_sclera = np.clip((1.0 - d_inner) * 8.0 + 0.5, 0.0, 1.0) * np.clip((yy - top_cut) / 1.5 + 0.5, 0.0, 1.0)
        mask_outline = np.clip((1.0 - d_outer) * 8.0 + 0.5, 0.0, 1.0) * np.clip((yy - (top_cut - 7.0)) / 1.5 + 0.5, 0.0, 1.0)
    else:
        mask_sclera = np.clip((1.0 - d_inner) * 8.0 + 0.5, 0.0, 1.0)
        mask_outline = np.clip((1.0 - d_outer) * 8.0 + 0.5, 0.0, 1.0)

    blend_rgba(buf, mask_outline, ink)
    blend_rgba(buf, mask_sclera, WHITE_SCLERA)

    ix = ex + iris_dx + (5.0 if side == "L" else -5.0)
    iy = ey + (4.5 if half_lid else 0.0)
    irx = 19.5 * iris_scale
    iry = 25.0 * iris_scale
    d_iris_rim  = np.sqrt(((xx - ix) / (irx + 3.0)) ** 2 + ((yy - iy) / (iry + 3.0)) ** 2)
    d_iris_fill = np.sqrt(((xx - ix) / irx) ** 2 + ((yy - iy) / iry) ** 2)
    d_iris_core = np.sqrt(((xx - ix) / (irx * 0.55)) ** 2 + ((yy - iy) / (iry * 0.55)) ** 2)

    blend_rgba(buf, np.clip((1.0 - d_iris_rim)  * 8.0 + 0.5, 0.0, 1.0) * mask_sclera, GOLD_IRIS_RING)
    blend_rgba(buf, np.clip((1.0 - d_iris_fill) * 8.0 + 0.5, 0.0, 1.0) * mask_sclera, GOLD_IRIS_FILL)
    blend_rgba(buf, np.clip((1.0 - d_iris_core) * 6.0 + 0.5, 0.0, 1.0) * mask_sclera, GOLD_IRIS_INNER)
    draw_ellipse(buf, ix - irx * 0.50, iy + iry * 0.34, 5.2 * iris_scale, 5.4 * iris_scale, WHITE_SCLERA)


def draw_smug_mouth(buf, pal, cx=128.0, my=142.0):
    ink = pal["ink"]
    draw_filled_poly(buf, [(cx - 23, my + 2), (cx + 23, my + 2), (cx, my + 42)], ink)
    draw_filled_poly(buf, [(cx - 18, my + 5), (cx + 18, my + 5), (cx, my + 36)], pal["mouth"])
    draw_ellipse(buf, cx, my + 26, 11.0, 8.5, pal["tongue"])
    lip_l = quad_bezier((cx - 32, my - 4), (cx - 16, my + 13), (cx, my - 3))
    lip_r = quad_bezier((cx, my - 3), (cx + 16, my + 13), (cx + 32, my - 4))
    draw_thick_polyline(buf, lip_l, 5.2, ink)
    draw_thick_polyline(buf, lip_r, 5.2, ink)


def build_expression_cell(idx, pal):
    buf = np.zeros((256, 256, 4), dtype=np.float32)
    ink = pal["ink"]
    cx = 128.0
    ex_l, ex_r = 62.0, 194.0
    ey = 114.0
    my = 142.0

    if idx == 0:
        # 0: SmugDefault — 1:1 canonical yatuanzi_01 / yatuanzi_02 smug golden-eyed evil laugh!
        draw_cheek_cs(buf, pal, cx, 192.0, 72.0, 21.0)
        draw_dot_brows(buf, pal, 100.0, 156.0, 62.0)
        draw_smug_eye(buf, pal, ex_l, ey, "L", half_lid=True)
        draw_smug_eye(buf, pal, ex_r, ey, "R", half_lid=True)
        draw_smug_mouth(buf, pal, cx, my)

    elif idx == 1:
        # 1: EvilGrin — sneaky golden crescent eyes + jagged toothy grin!
        draw_cheek_cs(buf, pal, cx, 194.0, 72.0, 20.0)
        draw_thick_polyline(buf, [(74, 62), (112, 80)], 7.0, ink)
        draw_thick_polyline(buf, [(182, 62), (144, 80)], 7.0, ink)
        for ex in (ex_l, ex_r):
            arc = quad_bezier((ex - 32, ey + 12), (ex, ey - 30), (ex + 32, ey + 12))
            draw_thick_polyline(buf, arc, 11.0, ink)
            draw_thick_polyline(buf, arc, 6.2, GOLD_IRIS_FILL)
        draw_filled_poly(buf, [(cx - 46, my + 4), (cx + 46, my + 4), (cx + 26, my + 38), (cx - 26, my + 38)], ink)
        draw_filled_poly(buf, [(cx - 37, my + 9), (cx + 37, my + 9), (cx + 21, my + 31), (cx - 21, my + 31)], TEETH_WHITE)
        pts_u = [(cx - 46, my + 2), (cx - 23, my + 22), (cx, my + 7), (cx + 23, my + 22), (cx + 46, my + 2)]
        draw_thick_polyline(buf, pts_u, 5.2, ink)
        for tx in (cx - 15, cx, cx + 15):
            draw_thick_polyline(buf, [(tx, my + 9), (tx, my + 31)], 3.4, ink)

    elif idx == 2:
        # 2: SchemingSquint — plotting horizontal squint + side-glancing gold pupil + crooked smirk!
        draw_cheek_cs(buf, pal, cx, 192.0, 72.0, 20.0)
        draw_dot_brows(buf, pal, 98.0, 158.0, 66.0)
        for ex in (ex_l, ex_r):
            draw_thick_polyline(buf, [(ex - 35, ey + 2), (ex + 35, ey + 2)], 14.5, ink)
            draw_thick_polyline(buf, [(ex - 28, ey + 4), (ex + 28, ey + 4)], 8.2, WHITE_SCLERA)
            draw_ellipse(buf, ex + 9, ey + 4, 11.5, 9.0, GOLD_IRIS_FILL)
            draw_thick_polyline(buf, [(ex - 37, ey - 6), (ex + 37, ey - 6)], 6.5, ink)
        smirk = quad_bezier((cx - 28, my + 16), (cx + 6, my + 32), (cx + 38, my - 4))
        draw_thick_polyline(buf, smirk, 6.8, ink)

    elif idx == 3:
        # 3: GloatLaugh — bold gold-cored '> <' eyes (high contrast on Black AND Pastel!) + big '▽' laugh!
        draw_cheek_cs(buf, pal, cx, 194.0, 72.0, 20.0)
        l_pts = [(ex_l - 24, ey - 22), (ex_l + 22, ey + 2), (ex_l - 24, ey + 26)]
        r_pts = [(ex_r + 24, ey - 22), (ex_r - 22, ey + 2), (ex_r + 24, ey + 26)]
        draw_thick_polyline(buf, l_pts, 12.0, ink)
        draw_thick_polyline(buf, r_pts, 12.0, ink)
        draw_thick_polyline(buf, l_pts, 6.2, GOLD_IRIS_FILL)
        draw_thick_polyline(buf, r_pts, 6.2, GOLD_IRIS_FILL)
        draw_filled_poly(buf, [(cx - 34, my), (cx + 34, my), (cx, my + 50)], ink)
        draw_filled_poly(buf, [(cx - 25, my + 6), (cx + 25, my + 6), (cx, my + 42)], pal["mouth"])
        draw_ellipse(buf, cx, my + 31, 13.0, 9.0, pal["tongue"])

    elif idx == 4:
        # 4: ShockedCaught — caught red-handed wide O_O eyes + shrunken gold pupils + 'o' mouth!
        draw_dot_brows(buf, pal, 98.0, 158.0, 48.0)
        draw_smug_eye(buf, pal, ex_l, ey - 2, "L", half_lid=False, iris_scale=0.60, iris_dx=-5.0)
        draw_smug_eye(buf, pal, ex_r, ey - 2, "R", half_lid=False, iris_scale=0.60, iris_dx=5.0)
        draw_ellipse(buf, cx, my + 18, 17.5, 23.0, ink)
        draw_ellipse(buf, cx, my + 18, 11.5, 16.0, pal["mouth"])

    elif idx == 5:
        # 5: FakeInnocent — sparkling puppy-eyes innocence + raised brows + ':3' mouth!
        draw_cheek_cs(buf, pal, cx, 194.0, 72.0, 19.0)
        draw_thick_polyline(buf, [(74, 72), (108, 58)], 6.0, ink)
        draw_thick_polyline(buf, [(182, 72), (148, 58)], 6.0, ink)
        draw_smug_eye(buf, pal, ex_l, ey, "L", half_lid=False, iris_scale=1.18)
        draw_smug_eye(buf, pal, ex_r, ey, "R", half_lid=False, iris_scale=1.18)
        draw_ellipse(buf, ex_l - 8, ey - 11, 6.5, 6.5, WHITE_SCLERA)
        draw_ellipse(buf, ex_r - 8, ey - 11, 6.5, 6.5, WHITE_SCLERA)
        lip_l = quad_bezier((cx - 22, my + 6), (cx - 11, my + 20), (cx, my + 6))
        lip_r = quad_bezier((cx, my + 6), (cx + 11, my + 20), (cx + 22, my + 6))
        draw_thick_polyline(buf, lip_l, 5.4, ink)
        draw_thick_polyline(buf, lip_r, 5.4, ink)

    elif idx == 6:
        # 6: HurtDizzy — crisp white-backed '@ @' spiral dizzy eyes + wavy quiver mouth!
        for ex in (ex_l, ex_r):
            draw_ellipse(buf, ex, ey + 2, 36.0, 36.0, ink)
            draw_ellipse(buf, ex, ey + 2, 30.0, 30.0, WHITE_SCLERA)
            pts = []
            for k in range(52):
                t = k / 51.0
                a = -0.3 * math.pi + t * 2.0 * math.pi * 1.65
                r = 3.8 + 22.5 * t
                pts.append((ex + (r / FACE_ASPECT_X) * math.cos(a), ey + 2 + r * math.sin(a)))
            draw_thick_polyline(buf, pts, 4.4, ink)
        wavy = [(cx - 30, my + 20), (cx - 15, my + 5), (cx, my + 20), (cx + 15, my + 5), (cx + 30, my + 20)]
        draw_thick_polyline(buf, wavy, 6.0, ink)

    elif idx == 7:
        # 7: AngryHiss — furious angled brows + fierce half-lidded golden glare + fang hiss!
        draw_thick_polyline(buf, [(60, 56), (114, 86)], 8.2, ink)
        draw_thick_polyline(buf, [(196, 56), (142, 86)], 8.2, ink)
        draw_smug_eye(buf, pal, ex_l, ey + 5, "L", half_lid=True, iris_scale=0.92)
        draw_smug_eye(buf, pal, ex_r, ey + 5, "R", half_lid=True, iris_scale=0.92)
        draw_filled_poly(buf, [(cx - 35, my + 28), (cx - 16, my), (cx + 16, my), (cx + 35, my + 28)], ink)
        draw_filled_poly(buf, [(cx - 27, my + 23), (cx - 11, my + 6), (cx + 11, my + 6), (cx + 27, my + 23)], pal["mouth"])
        draw_filled_poly(buf, [(cx - 20, my + 5), (cx - 11, my + 5), (cx - 15, my + 20)], TEETH_WHITE)
        draw_filled_poly(buf, [(cx + 11, my + 5), (cx + 20, my + 5), (cx + 15, my + 20)], TEETH_WHITE)

    return downsample_box_4x_premul(buf)


def build_face_atlases():
    for name, fpal in VARIANT_FACE_COLORS.items():
        atlas = np.zeros((128, 256, 4), dtype=np.uint8)
        for idx in range(8):
            cell = build_expression_cell(idx, fpal)
            c = idx % 4
            r = idx // 4
            atlas[r * 64:(r + 1) * 64, c * 64:(c + 1) * 64, :] = cell
        out = os.path.join(OUT_DIR, f"Tex_Face_Yatuanzi_{name}_Sheet.png")
        write_png(out, atlas)
        print(f"FACE_ATLAS_OK: {os.path.basename(out)} ({os.path.getsize(out)} B)")

        if name in ("Black", "Pink"):
            bg = np.array(VARIANT_PALETTES[name][0], dtype=np.float32)
            a = atlas[:, :, 3:4].astype(np.float32) / 255.0
            comp = np.clip(atlas[:, :, :3] * a + bg * (1.0 - a), 0, 255).astype(np.uint8)
            prev = np.repeat(np.repeat(comp, 4, axis=0), 4, axis=1)
            for gx in (256, 512, 768):
                prev[:, gx - 1:gx + 1, :] = [235, 190, 88]
            prev[255:257, :, :] = [235, 190, 88]
            os.makedirs(PREVIEW_DIR, exist_ok=True)
            write_png(os.path.join(PREVIEW_DIR, f"Preview_Yatuanzi_{name}_64pxAtlas.png"), prev)


def build_fx_strips():
    """Builds 2 crisp 384x64 (6x1, 64x64/frame) white-mask tintable 12 FPS pixel FX strips."""
    W = (255, 255, 255, 255)
    SOFT = (255, 238, 224, 235)
    FAINT = (255, 224, 210, 165)

    def put(sheet, f, x, y, col):
        if 0 <= x < 64 and 0 <= y < 64:
            sheet[y, f * 64 + x] = col

    def fill_block(sheet, f, x, y, sz, col):
        for dy in range(sz):
            for dx in range(sz):
                put(sheet, f, x + dx, y + dy, col)

    def draw_diamond(sheet, f, cx, cy, r, col):
        for dy in range(-r, r + 1):
            w = r - abs(dy)
            for dx in range(-w, w + 1):
                put(sheet, f, cx + dx, cy + dy, col)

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

    # 1. Tex_Yatuanzi_SmugSparkFX.png (Gothic diamonds, mischievous 4-point sparkles & devil-hearts!)
    s1 = np.zeros((64, 384, 4), dtype=np.uint8)
    draw_diamond(s1, 0, 20, 44, 5, W)
    draw_star4(s1, 0, 46, 46, 2, SOFT)
    draw_diamond(s1, 1, 18, 34, 6, W)
    draw_heart(s1, 1, 44, 36, 2, W)
    draw_star4(s1, 2, 16, 24, 4, W)
    draw_diamond(s1, 2, 34, 38, 5, SOFT)
    draw_heart(s1, 2, 48, 26, 2, W)
    draw_star4(s1, 3, 20, 16, 4, W)
    draw_diamond(s1, 3, 34, 24, 6, W)
    draw_heart(s1, 3, 46, 16, 2, SOFT)
    draw_diamond(s1, 4, 22, 12, 4, SOFT)
    draw_star4(s1, 4, 44, 14, 3, SOFT)
    draw_diamond(s1, 4, 34, 16, 4, W)
    draw_diamond(s1, 5, 22, 10, 3, FAINT)
    draw_diamond(s1, 5, 44, 10, 3, FAINT)
    draw_star4(s1, 5, 34, 14, 2, FAINT)
    out1 = os.path.join(OUT_DIR, "Tex_Yatuanzi_SmugSparkFX.png")
    write_png(out1, s1)

    # 2. Tex_Yatuanzi_DizzyFX.png (Orbiting cartoon dizzy stars for HitBounce!)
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
    out2 = os.path.join(OUT_DIR, "Tex_Yatuanzi_DizzyFX.png")
    write_png(out2, s2)
    print(f"FX_STRIPS_OK: SmugSpark ({os.path.getsize(out1)} B), Dizzy ({os.path.getsize(out2)} B)")


if __name__ == "__main__":
    os.makedirs(OUT_DIR, exist_ok=True)
    build_palettes()
    build_face_atlases()
    build_fx_strips()
