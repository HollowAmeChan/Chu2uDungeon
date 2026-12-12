#!/usr/bin/env python3
r"""
Generates all Nengliangqiu (能亮球 · 26期能能 Nori 粉丝 · 会飞的发光电灯泡)
crisp 16-color accessory palettes, dual-palette 8-slot FacePlate atlases (4x2, 256x128 RGBA),
and 6-frame 12 FPS radiant lightbulb "叮！" FlashSpark FX strip (384x64 RGBA):

  1. Three 16x16 pure-color Accessory Palette PNGs (FilterMode.Point, 0 UV bleed):
       Tex_Nengliangqiu_Standard_Palette.png     (Royal slate-blue curved wire + warm vintage brass Boss screw base)
       Tex_Nengliangqiu_HyperCyan_Palette.png    (Deep electric-cobalt wire + cool chrome-cyan screw base)
       Tex_Nengliangqiu_MegaBulbBoss_Palette.png (Deep royal-indigo wire + radiant antique-gold Boss spiral screw base!)
  2. Two 256x128 RGBA (4x2 = 8 slots, 64x64/cell) FacePlate Atlases calibrated 1:1 to Part_FacePlate.obj:
       Tex_Face_Nengliangqiu_Standard_Sheet.png  (Iconic navy-blue eyes & smile + coral-pink blush w/ Z-mark!)
       Tex_Face_Nengliangqiu_HyperCyan_Sheet.png (Deep electric-indigo eyes & smile + soft sakura-pink blush!)
       Slots:
         0: Idle         (Iconic navy vertical-oval eyes + coral round cheeks w/ subtle Z/N marks + cute blue smile)
         1: Happy        (Joyful '^ ^' blue curved eyes + rosy coral blush + big happy smile)
         2: FlashExcited (Radiant 4-point golden-white star eyes + bright blush + excited open 'D' mouth!)
         3: Wink         (Left vertical eye + right playful '>' wink + coral blush + cute smile)
         4: Sleepy       (Cozy drooping 'u u' closed eyes + soft pale blush + tiny sleepy 'o' mouth)
         5: Dizzy        (Short-circuit '@ @' spiral eyes + wavy '~' mouth)
         6: Surprised    (Wide alert round eyes + cute open 'o' mouth)
         7: Blink        (Clean horizontal '— —' gentle auto-blink + cute smile)
  3. One 384x64 RGBA (6x1, 64x64/frame, white-mask tintable) 12 FPS "叮！" Starburst Flash FX Strip:
       Tex_Nengliangqiu_FlashSparkFX.png
"""

import math
import os
import struct
import zlib
import numpy as np

OUT_DIR = r"d:\Unity_ProjectGame\Chu2uDungeon\UnityProject\Assets\_Project\Art\Models\Characters\Nengliangqiu"
PREVIEW_DIR = r"C:\Users\hhh12\.gemini\antigravity\brain\2618d66c-a90a-4d3c-a864-02716a4062e6\scratch"

FACE_ASPECT_X = 1.38

# 16-Color Accessory Palette Slots (shared with Tools/process_tripo_nengliangqiu.py):
#   0: WireMain        (天线蓝丝主体)
#   1: WireShade       (天线蓝丝暗面)
#   2: WireHi          (天线蓝丝高光)
#   3: ScrewMetalMain  (Boss 复古金属螺旋灯泡螺口主色)
#   4: ScrewMetalHi    (螺口螺纹高光棱)
#   5: ScrewMetalShade (螺口螺纹凹槽深影)
#   6: ScrewRimDark    (螺口底部绝缘黑环)
#   7: ScrewContact    (螺口最底金属触点)
#   8..15: Reserved accents
PALETTES = {
    "Standard": [
        ( 64,  88, 152),  # 0  WireMain       (#405898 iconic cozy cobalt-blue antenna wire!)
        ( 46,  66, 120),  # 1  WireShade
        ( 96, 124, 188),  # 2  WireHi
        (206, 174, 108),  # 3  ScrewMetalMain (warm vintage brass)
        (242, 218, 156),  # 4  ScrewMetalHi
        (146, 118,  66),  # 5  ScrewMetalShade
        ( 66,  64,  78),  # 6  ScrewRimDark
        (178, 182, 194),  # 7  ScrewContact
        (255, 224, 102),  # 8  BulbGold
        (255, 248, 218),  # 9  BulbCream
        (238, 124, 110),  # 10 BlushCoral
        ( 52,  76, 140),  # 11 InkBlue
        (255, 240, 158),  # 12 SparkGold
        (255, 255, 255),  # 13 PureWhite
        (110, 156, 228),  # 14 SkyBlue
        ( 42,  52,  82),  # 15 DeepNavy
    ],
    "HyperCyan": [
        ( 52,  96, 178),  # 0  WireMain       (vivid electric-cobalt wire!)
        ( 36,  72, 142),  # 1  WireShade
        ( 98, 168, 236),  # 2  WireHi
        (174, 198, 218),  # 3  ScrewMetalMain (sleek silver-cyan aluminum)
        (222, 242, 255),  # 4  ScrewMetalHi
        (118, 142, 168),  # 5  ScrewMetalShade
        ( 56,  68,  88),  # 6  ScrewRimDark
        (158, 232, 248),  # 7  ScrewContact
        (112, 240, 255),  # 8  BulbCyan
        (236, 252, 255),  # 9  BulbIceWhite
        (246, 146, 172),  # 10 BlushSakura
        ( 36,  68, 142),  # 11 InkCobalt
        (182, 250, 255),  # 12 SparkCyan
        (255, 255, 255),  # 13 PureWhite
        ( 86, 196, 248),  # 14 ArcBlue
        ( 32,  48,  86),  # 15 DeepIndigo
    ],
    "MegaBulbBoss": [
        ( 54,  76, 142),  # 0  WireMain       (rich royal-blue boss wire)
        ( 38,  56, 110),  # 1  WireShade
        ( 94, 122, 194),  # 2  WireHi
        (216, 176,  92),  # 3  ScrewMetalMain (luxe antique brass spiral screw base!)
        (252, 228, 156),  # 4  ScrewMetalHi   (crisp specular thread crest)
        (146, 108,  50),  # 5  ScrewMetalShade (bold spiral thread groove)
        ( 64,  58,  72),  # 6  ScrewRimDark   (charcoal insulator base ring)
        (196, 198, 212),  # 7  ScrewContact   (solder contact tip)
        (255, 214,  78),  # 8  BulbGold
        (255, 246, 206),  # 9  BulbCream
        (242, 122, 106),  # 10 BlushCoral
        ( 46,  68, 134),  # 11 InkBlue
        (255, 236, 136),  # 12 SparkGold
        (255, 255, 255),  # 13 PureWhite
        (126, 168, 238),  # 14 SkyBlue
        ( 38,  46,  76),  # 15 DeepNavy
    ],
}

FACE_THEMES = {
    "Standard": {
        "ink":       ( 44,  64, 130, 255),  # #2C4082 iconic cozy indigo-navy eyes & smile!
        "mouth":     ( 52,  76, 148, 255),
        "blush":     (238, 122, 108, 242),  # #EE7A6C iconic coral-salmon round cheek blush!
        "blush_z":   (255, 196, 176, 235),  # soft peach-pink 'Z' zigzag mark inside blush (matches nori_02!)
        "blush_dp":  (242, 102,  92, 250),
        "tongue":    (244, 132, 122, 255),
        "star_rim":  ( 48,  74, 146, 255),
        "star_core": (255, 252, 222, 255),
    },
    "HyperCyan": {
        "ink":       ( 34,  66, 148, 255),  # #224294 crisp electric cobalt eyes & smile!
        "mouth":     ( 44,  84, 168, 255),
        "blush":     (248, 142, 170, 238),  # crisp sakura-pink blush contrasting icy cyan core!
        "blush_z":   (255, 218, 232, 235),
        "blush_dp":  (246, 114, 152, 248),
        "tongue":    (244, 126, 162, 255),
        "star_rim":  ( 36, 108, 196, 255),
        "star_core": (236, 255, 255, 255),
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
    for name, colors in PALETTES.items():
        img = np.zeros((16, 16, 3), dtype=np.uint8)
        for idx, rgb in enumerate(colors):
            img[:, idx, :] = rgb
        path = os.path.join(OUT_DIR, f"Tex_Nengliangqiu_{name}_Palette.png")
        write_png(path, img)
        print(f"PALETTE_OK: {os.path.basename(path)} ({os.path.getsize(path)} B)")


def blend_rgba(dst, mask, col):
    a_src = (col[3] / 255.0) * np.clip(mask, 0.0, 1.0)
    a_dst = dst[:, :, 3]
    a_out = a_src + a_dst * (1.0 - a_src)
    safe = np.maximum(a_out, 1e-6)
    for ch in range(3):
        c_src = col[ch] / 255.0
        dst[:, :, ch] = (c_src * a_src + dst[:, :, ch] * a_dst * (1.0 - a_src)) / safe
    dst[:, :, 3] = a_out


def draw_ellipse(buf, cx, cy, rx, ry, col, soft=1.6):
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


def quad_bezier(p0, p1, p2, n=22):
    out = []
    for i in range(n + 1):
        t = i / float(n)
        u = 1.0 - t
        out.append((
            u * u * p0[0] + 2.0 * u * t * p1[0] + t * t * p2[0],
            u * u * p0[1] + 2.0 * u * t * p1[1] + t * t * p2[1],
        ))
    return out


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
    out[:, :, 3] = np.where(a < 0.20, 0.0, np.where(a > 0.72, 1.0, a))
    return np.clip(out * 255.0 + 0.5, 0, 255).astype(np.uint8)


def draw_blush_with_z(buf, bl_l, bl_r, bl_y, blush_col, z_col, rx=28, ry=27):
    """Iconic Nengliangqiu round coral cheeks with subtle lightning 'Z' / 'N' zigzag mark!"""
    draw_ellipse(buf, bl_l, bl_y, rx, ry, blush_col, soft=2.2)
    draw_ellipse(buf, bl_r, bl_y, rx, ry, blush_col, soft=2.2)
    # Crisp little Z zigzag centered inside each round blush disc
    zw, zh = 11.0, 10.0
    draw_thick_polyline(buf, [(bl_l - zw, bl_y - zh), (bl_l + zw, bl_y - zh), (bl_l - zw, bl_y + zh), (bl_l + zw, bl_y + zh)], 3.8, z_col)
    draw_thick_polyline(buf, [(bl_r - zw, bl_y - zh), (bl_r + zw, bl_y - zh), (bl_r - zw, bl_y + zh), (bl_r + zw, bl_y + zh)], 3.8, z_col)


def draw_smile_u(buf, cx, my, span, dip, radius, col):
    arc = quad_bezier((cx - span, my - 4), (cx, my + dip), (cx + span, my - 4))
    draw_thick_polyline(buf, arc, radius, col)


def draw_star4(buf, cx, cy, rx, ry, col_rim, col_core):
    h, w, _ = buf.shape
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    dx = np.abs(xx - cx) / max(1e-3, rx)
    dy = np.abs(yy - cy) / max(1e-3, ry)
    d_outer = np.power(dx + 1e-4, 0.62) + np.power(dy + 1e-4, 0.62)
    m_outer = np.clip((1.0 - d_outer) * 14.0 + 0.5, 0.0, 1.0)
    blend_rgba(buf, m_outer, col_rim)
    d_inner = np.power(dx / 0.58 + 1e-4, 0.65) + np.power(dy / 0.58 + 1e-4, 0.65)
    m_inner = np.clip((1.0 - d_inner) * 14.0 + 0.5, 0.0, 1.0)
    blend_rgba(buf, m_inner, col_core)


def draw_spiral_eye(buf, cx, cy, r_max, col):
    pts = []
    n = 44
    for i in range(n + 1):
        t = i / float(n)
        ang = t * 3.15 * math.pi - 0.5 * math.pi
        r = 4.5 + t * (r_max - 4.5)
        pts.append((cx + math.cos(ang) * r / FACE_ASPECT_X * 1.15, cy + math.sin(ang) * r))
    draw_thick_polyline(buf, pts, 4.6, col)


def render_face_cell(expr_idx, fc):
    """
    Calibrated 1:1 to Nengliangqiu_Stage0A_ClayLowPoly.jpg & nori_02_nengliangqiu_center.png:
      - Wide cozy navy-blue vertical pill eyes: x = 76 / 180, y = 116
      - Round coral blush discs framing lower-outer eyes: x = 44 / 212, y = 158
      - Cute little curved blue smile mouth centered at x = 128, y = 154
    """
    c = np.zeros((256, 256, 4), dtype=np.float32)
    ex_l, ex_r = 78.0, 178.0
    ey = 114.0
    bl_l, bl_r = 46.0, 210.0
    bl_y = 158.0
    cx, my = 128.0, 154.0

    INK = fc["ink"]
    MOUTH = fc["mouth"]
    BLUSH = fc["blush"]
    BLUSH_Z = fc["blush_z"]
    BLUSH_DP = fc["blush_dp"]
    TONGUE = fc["tongue"]
    STAR_RIM = fc["star_rim"]
    STAR_CORE = fc["star_core"]

    if expr_idx == 0:
        # 0: Idle — Official iconic Nengliangqiu vertical navy pill eyes + coral Z-blush + cute blue smile!
        draw_blush_with_z(c, bl_l, bl_r, bl_y, BLUSH, BLUSH_Z)
        draw_ellipse(c, ex_l, ey, 14, 24, INK, soft=1.4)
        draw_ellipse(c, ex_r, ey, 14, 24, INK, soft=1.4)
        draw_smile_u(c, cx, my, 20, 20, 8.2, MOUTH)

    elif expr_idx == 1:
        # 1: Happy — Joyful '^ ^' curved smiling eyes + bright blush + joyful smile!
        draw_blush_with_z(c, bl_l, bl_r, bl_y, BLUSH_DP, BLUSH_Z, rx=30, ry=28)
        arc_l = quad_bezier((ex_l - 20, ey + 12), (ex_l, ey - 24), (ex_l + 20, ey + 12))
        arc_r = quad_bezier((ex_r - 20, ey + 12), (ex_r, ey - 24), (ex_r + 20, ey + 12))
        draw_thick_polyline(c, arc_l, 10.2, INK)
        draw_thick_polyline(c, arc_r, 10.2, INK)
        draw_smile_u(c, cx, my - 2, 24, 24, 8.6, MOUTH)

    elif expr_idx == 2:
        # 2: FlashExcited — Radiant 4-point glowing star eyes + excited open 'D' mouth ("叮！猛地一亮！")
        draw_blush_with_z(c, bl_l, bl_r, bl_y, BLUSH_DP, BLUSH_Z, rx=30, ry=28)
        draw_star4(c, ex_l, ey, 23, 30, STAR_RIM, STAR_CORE)
        draw_star4(c, ex_r, ey, 23, 30, STAR_RIM, STAR_CORE)
        h, w, _ = c.shape
        yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
        in_m = (yy >= my - 6) & (((xx - cx) / 24.0) ** 2 + ((yy - (my - 6)) / 30.0) ** 2 <= 1.0)
        blend_rgba(c, in_m.astype(np.float32), MOUTH)
        in_t = (yy >= my + 2) & (((xx - cx) / 16.0) ** 2 + ((yy - (my + 2)) / 18.0) ** 2 <= 1.0)
        blend_rgba(c, in_t.astype(np.float32), TONGUE)
        draw_thick_polyline(c, [(cx - 24, my - 6), (cx + 24, my - 6)], 7.2, MOUTH)

    elif expr_idx == 3:
        # 3: Wink — Left vertical pill eye + right playful '<' wink + coral blush + cute smile!
        draw_blush_with_z(c, bl_l, bl_r, bl_y, BLUSH_DP, BLUSH_Z)
        draw_ellipse(c, ex_l, ey, 14, 24, INK, soft=1.4)
        wink_r = [(ex_r + 18, ey - 14), (ex_r - 12, ey + 2), (ex_r + 18, ey + 18)]
        draw_thick_polyline(c, wink_r, 10.0, INK)
        draw_smile_u(c, cx, my, 22, 22, 8.2, MOUTH)

    elif expr_idx == 4:
        # 4: Sleepy — Cozy drooping 'u u' closed eyes + soft blush + tiny snooze 'o' mouth!
        draw_ellipse(c, bl_l, bl_y, 26, 22, (BLUSH[0], BLUSH[1], BLUSH[2], 195), soft=3.0)
        draw_ellipse(c, bl_r, bl_y, 26, 22, (BLUSH[0], BLUSH[1], BLUSH[2], 195), soft=3.0)
        sl_l = quad_bezier((ex_l - 18, ey - 2), (ex_l, ey + 18), (ex_l + 18, ey - 2))
        sl_r = quad_bezier((ex_r - 18, ey - 2), (ex_r, ey + 18), (ex_r + 18, ey - 2))
        draw_thick_polyline(c, sl_l, 9.6, INK)
        draw_thick_polyline(c, sl_r, 9.6, INK)
        draw_ellipse(c, cx, my + 6, 12, 14, MOUTH, soft=1.4)
        draw_ellipse(c, cx, my + 8, 6, 7, TONGUE, soft=1.2)

    elif expr_idx == 5:
        # 5: Dizzy — Short-circuit '@ @' spiral eyes + wavy '~' mouth!
        draw_ellipse(c, bl_l, bl_y, 27, 24, BLUSH, soft=2.6)
        draw_ellipse(c, bl_r, bl_y, 27, 24, BLUSH, soft=2.6)
        draw_spiral_eye(c, ex_l, ey + 2, 22.0, INK)
        draw_spiral_eye(c, ex_r, ey + 2, 22.0, INK)
        wavy = [
            (cx - 24, my + 4), (cx - 12, my - 7), (cx, my + 6),
            (cx + 12, my - 7), (cx + 24, my + 4)
        ]
        draw_thick_polyline(c, wavy, 7.8, MOUTH)

    elif expr_idx == 6:
        # 6: Surprised — Wide alert round eyes + cute open 'o' mouth!
        draw_blush_with_z(c, bl_l, bl_r, bl_y, BLUSH, BLUSH_Z)
        draw_ellipse(c, ex_l, ey - 2, 17, 27, INK, soft=1.4)
        draw_ellipse(c, ex_r, ey - 2, 17, 27, INK, soft=1.4)
        draw_ellipse(c, cx, my + 6, 17, 22, MOUTH, soft=1.4)
        draw_ellipse(c, cx, my + 9, 10, 12, TONGUE, soft=1.2)

    elif expr_idx == 7:
        # 7: Blink — Clean horizontal '— —' gentle auto-blink + cute smile!
        draw_blush_with_z(c, bl_l, bl_r, bl_y, BLUSH, BLUSH_Z)
        draw_thick_polyline(c, [(ex_l - 18, ey + 4), (ex_l + 18, ey + 4)], 9.5, INK)
        draw_thick_polyline(c, [(ex_r - 18, ey + 4), (ex_r + 18, ey + 4)], 9.5, INK)
        draw_smile_u(c, cx, my, 20, 20, 8.2, MOUTH)

    return downsample_box_4x(c)


def build_face_sheets():
    for theme_name, fc in FACE_THEMES.items():
        atlas = np.zeros((128, 256, 4), dtype=np.uint8)
        for idx in range(8):
            cell = render_face_cell(idx, fc)
            col = idx % 4
            row = idx // 4
            atlas[row * 64:(row + 1) * 64, col * 64:(col + 1) * 64] = cell
        out_path = os.path.join(OUT_DIR, f"Tex_Face_Nengliangqiu_{theme_name}_Sheet.png")
        write_png(out_path, atlas)
        print(f"FACE_ATLAS_OK: {os.path.basename(out_path)} ({os.path.getsize(out_path)} B)")

        bg = np.array([252, 222, 126] if theme_name == "Standard" else [176, 244, 252], dtype=np.float32)
        a = atlas[:, :, 3:4].astype(np.float32) / 255.0
        comp = atlas[:, :, :3].astype(np.float32) * a + bg[None, None, :] * (1.0 - a)
        comp_u8 = np.clip(np.round(comp), 0, 255).astype(np.uint8)
        up = np.repeat(np.repeat(comp_u8, 4, axis=0), 4, axis=1)
        for gx in (256, 512, 768):
            up[:, gx:gx + 2] = (70, 96, 150)
        up[256:258, :] = (70, 96, 150)
        write_png(os.path.join(PREVIEW_DIR, f"Preview_Nengliangqiu_{theme_name}_FaceAtlas.png"), up)


def build_flash_spark_fx():
    """
    Crisp 6-frame 12 FPS pixel-art Lightbulb "叮！" Starburst & Electric Spark FX Strip (384x64 RGBA, white-mask tintable).
    """
    sheet = np.zeros((64, 64 * 6, 4), dtype=np.uint8)
    W  = (255, 255, 255, 255)
    HI = (255, 252, 220, 245)
    MD = (255, 236, 158, 210)

    def box(f, x0, y0, w, h, col):
        bx0 = max(0, int(x0)); by0 = max(0, int(y0))
        bx1 = min(64, int(x0 + w)); by1 = min(64, int(y0 + h))
        if bx1 > bx0 and by1 > by0:
            sheet[by0:by1, f * 64 + bx0:f * 64 + bx1] = col

    def draw_star(f, cx, cy, arm, col, thick=2):
        h = thick // 2
        box(f, cx - arm, cy - h, arm * 2, thick, col)
        box(f, cx - h, cy - arm, thick, arm * 2, col)
        box(f, cx - 2, cy - 2, 4, 4, W)

    def draw_ray(f, cx, cy, dx, dy, steps, col):
        for s in range(steps):
            box(f, cx + dx * s - 1, cy + dy * s - 1, 2, 2, col)

    # Frame 0: "叮！" Instant bright center flash star igniting!
    draw_star(0, 32, 34, 10, W, thick=4)
    draw_star(0, 32, 34, 14, HI, thick=2)

    # Frame 1: Radiant 8-way lightbulb starburst burst!
    draw_star(1, 32, 32, 16, W, thick=4)
    draw_ray(1, 20, 20, -2, -2, 5, HI)
    draw_ray(1, 44, 20,  2, -2, 5, HI)
    draw_ray(1, 20, 44, -2,  2, 4, HI)
    draw_ray(1, 44, 44,  2,  2, 4, HI)
    draw_star(1, 14, 16, 4, W)
    draw_star(1, 50, 16, 4, W)

    # Frame 2: Expanding starburst rays + twin floating sparks!
    draw_ray(2, 32, 14,  0, -2, 5, W)
    draw_ray(2, 14, 32, -2,  0, 5, W)
    draw_ray(2, 50, 32,  2,  0, 5, W)
    draw_ray(2, 18, 18, -2, -2, 5, HI)
    draw_ray(2, 46, 18,  2, -2, 5, HI)
    draw_star(2, 12, 24, 5, W)
    draw_star(2, 52, 24, 5, W)
    draw_star(2, 32, 18, 6, HI)

    # Frame 3: Floating sparkling light motes & twin 4-pt stars
    draw_star(3, 14, 18, 6, W)
    draw_star(3, 50, 18, 6, W)
    draw_star(3, 32, 12, 5, HI)
    box(3, 22, 30, 3, 3, HI)
    box(3, 39, 30, 3, 3, HI)

    # Frame 4: Gentle outward shimmer drift
    draw_star(4, 12, 14, 4, HI)
    draw_star(4, 52, 14, 4, HI)
    draw_star(4, 32, 10, 3, W)
    box(4, 20, 24, 2, 2, MD)
    box(4, 42, 24, 2, 2, MD)

    # Frame 5: Delicate fading sparkle dots
    box(5, 11, 12, 3, 3, MD)
    box(5, 50, 12, 3, 3, MD)
    box(5, 31,  9, 2, 2, HI)

    out_path = os.path.join(OUT_DIR, "Tex_Nengliangqiu_FlashSparkFX.png")
    write_png(out_path, sheet)
    print(f"FX_OK: {os.path.basename(out_path)} ({os.path.getsize(out_path)} B)")


if __name__ == "__main__":
    os.makedirs(OUT_DIR, exist_ok=True)
    os.makedirs(PREVIEW_DIR, exist_ok=True)
    build_palettes()
    build_face_sheets()
    build_flash_spark_fx()
