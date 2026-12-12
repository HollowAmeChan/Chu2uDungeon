#!/usr/bin/env python3
r"""
Generates all Rongrongmin (绒绒民 · 26期犬绒 Mofu 粉丝 · 梦境系悬浮半透明飞行小狗)
crisp 16-color accessory palettes, dual-palette 8-slot FacePlate atlases (Premultiplied Alpha, 0 dark halo),
and 6-frame 12 FPS Dream Stardust & Pink Hearts FX strip:

  1. Three 16x16 pure-color Accessory Palette PNGs (FilterMode.Point, 0 UV bleed):
       Tex_Rongrongmin_Standard_BowPalette.png  (Pastel sakura-pink bow + collar + rosy heart nose)
       Tex_Rongrongmin_Midnight_BowPalette.png  (Vivid rose-pink bow + collar + bright cherry heart nose)
       Tex_Rongrongmin_AngelBoss_BowPalette.png (Dreamy sakura-pink bow + radiant snow-white halo + glowing rose chest heart)
  2. Two 256x128 RGBA (4x2 = 8 slots, 64x64/cell) FacePlate Atlases:
       Tex_Face_Rongrongmin_Standard_Sheet.png  (Deep berry-pink ink for creamy dream body)
       Tex_Face_Rongrongmin_Midnight_Sheet.png  (Luminous pastel sakura-pink ink for dark starry night body)
       Slots:
         0: Idle        (Rosy cheek blush + cute puppy 'w' mouth — 3D Part_EyeL & Part_EyeR are visible!)
         1: Happy       (Joyful '^ ^' curved eyes + bright blush + cheerful 'w' smile — 3D eyes hidden)
         2: Wink        (Right-side winking '>' curve + blush + playful 'w' smile — left 3D eye stays visible!)
         3: Sleepy      (Cozy drooping 'u u' closed eyes + soft blush + tiny snooze 'o' — 3D eyes hidden)
         4: Surprised   (Rosy blush + cute open 'o' mouth — 3D Part_EyeL & Part_EyeR visible & scale-popped!)
         5: StarryDream (Glowing dreamy 4-point star eyes + rosy blush + happy open smile — 3D eyes hidden)
         6: Dizzy       (Swirling '@ @' spiral eyes + rosy blush + wavy '~' mouth — 3D eyes hidden)
         7: Blink       (Clean horizontal '— —' auto-blink + blush + 'w' mouth — 3D eyes hidden)
  3. One 384x64 RGBA (6x1, 64x64/frame) 12 FPS Dream Stardust & Pink Hearts FX Strip:
       Tex_Rongrongmin_DreamSparkFX.png
"""

import math
import os
import struct
import zlib
import numpy as np

OUT_DIR = r"d:\Unity_ProjectGame\Chu2uDungeon\UnityProject\Assets\_Project\Art\Models\Characters\Rongrongmin"
PREVIEW_DIR = r"C:\Users\hhh12\.gemini\antigravity\brain\daddf2b8-210b-432a-bac0-4cbe67e19136\scratch"

FACE_ASPECT_X = 1.48

# 16-Color Accessory Palette Slots (shared with Tools/process_tripo_rongrongmin.py):
#   0: BowMain        (粉红领结主体)
#   1: BowShade       (领结褶皱深粉)
#   2: BowHighlight   (领结边缘亮粉)
#   3: BowKnot        (领结中心结)
#   4: CollarMain     (粉色项圈带)
#   5: CollarShade    (项圈暗部)
#   6: NosePink       (爱心小粉鼻)
#   7: NoseHi         (鼻尖高光粉)
#   8: HaloWhite      (天使光环亮白)
#   9: HaloGlow       (光环淡樱粉白边)
#  10: HeartMain      (Boss 胸前发光大粉爱心主体)
#  11: HeartHi        (爱心高光亮粉白)
#  12: HeartShade     (爱心柔粉阴影)
#  13..15: Reserved accents
BOW_PALETTES = {
    "Standard": [
        (246, 152, 180),  # 0  BowMain (#F698B4)
        (222, 114, 150),  # 1  BowShade (#DE7296)
        (255, 194, 214),  # 2  BowHighlight (#FFC2D6)
        (238, 132, 166),  # 3  BowKnot (#EE84A6)
        (244, 146, 174),  # 4  CollarMain
        (216, 110, 144),  # 5  CollarShade
        (244, 138, 168),  # 6  NosePink
        (255, 198, 214),  # 7  NoseHi
        (255, 252, 255),  # 8  HaloWhite
        (255, 224, 238),  # 9  HaloGlow
        (255, 146, 188),  # 10 HeartMain
        (255, 214, 232),  # 11 HeartHi
        (236, 108, 156),  # 12 HeartShade
        (255, 238, 246),  # 13 StarWhite
        (255, 178, 204),  # 14 AccentPink
        (168,  72, 108),  # 15 DeepBerry
    ],
    "Midnight": [
        (250, 144, 182),  # 0  BowMain (crisp sakura pink on charcoal-purple body!)
        (224, 104, 150),  # 1  BowShade
        (255, 196, 220),  # 2  BowHighlight
        (242, 124, 168),  # 3  BowKnot
        (248, 138, 178),  # 4  CollarMain
        (216,  98, 144),  # 5  CollarShade
        (250, 142, 180),  # 6  NosePink
        (255, 206, 226),  # 7  NoseHi
        (255, 244, 255),  # 8  HaloWhite
        (236, 198, 255),  # 9  HaloGlow
        (255, 138, 192),  # 10 HeartMain
        (255, 212, 236),  # 11 HeartHi
        (224,  92, 156),  # 12 HeartShade
        (255, 238, 252),  # 13 StarWhite
        (216, 156, 248),  # 14 AccentLavender
        (112,  54, 102),  # 15 DeepPlum
    ],
    "AngelBoss": [
        (252, 154, 188),  # 0  BowMain (bright angelic sakura pink)
        (230, 114, 156),  # 1  BowShade
        (255, 206, 226),  # 2  BowHighlight
        (246, 134, 174),  # 3  BowKnot
        (250, 148, 182),  # 4  CollarMain
        (222, 110, 150),  # 5  CollarShade
        (248, 142, 174),  # 6  NosePink
        (255, 208, 224),  # 7  NoseHi
        (255, 254, 255),  # 8  HaloWhite (radiant angel white)
        (255, 234, 246),  # 9  HaloGlow
        (255, 136, 184),  # 10 HeartMain (radiant dream rose heart)
        (255, 220, 238),  # 11 HeartHi
        (236,  96, 150),  # 12 HeartShade
        (255, 246, 252),  # 13 StarWhite
        (255, 188, 218),  # 14 AccentPink
        (178,  72, 114),  # 15 DeepRose
    ],
}

FACE_THEMES = {
    "Standard": {
        "ink":      (156,  66,  98, 255),  # #9C4262 warm berry-pink ink (matches official Mofu puppy!)
        "mouth":    (168,  82, 112, 255),  # soft rose-berry mouth line
        "blush":    (255, 174, 198, 220),  # dreamy sakura blush
        "blush_dp": (255, 142, 178, 240),  # richer rosy blush for Happy/Starry/Dizzy
        "tongue":   (255, 132, 168, 255),  # pastel pink open mouth
        "star":     (255, 224, 128, 255),  # crisp warm dream-gold star center
        "star_rim": (204,  76, 122, 255),  # rich berry-rose star border for 53 px/m contrast
    },
    "Midnight": {
        "ink":      (255, 188, 218, 255),  # #FFBCDA luminous sakura-pink lines on dark starry night face!
        "mouth":    (255, 172, 206, 255),
        "blush":    (238, 124, 184, 215),  # glowing berry-pink cheek blush
        "blush_dp": (255, 132, 196, 240),
        "tongue":   (255, 128, 182, 255),
        "star":     (255, 248, 208, 255),
        "star_rim": (255, 164, 214, 255),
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
    for name, colors in BOW_PALETTES.items():
        img = np.zeros((16, 16, 3), dtype=np.uint8)
        for idx, rgb in enumerate(colors):
            img[:, idx, :] = rgb
        path = os.path.join(OUT_DIR, f"Tex_Rongrongmin_{name}_BowPalette.png")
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


def draw_w_mouth(buf, cx, my, span, dip, radius, col):
    left = quad_bezier((cx - span, my - 3), (cx - span * 0.5, my + dip), (cx, my - 2))
    right = quad_bezier((cx, my - 2), (cx + span * 0.5, my + dip), (cx + span, my - 3))
    draw_thick_polyline(buf, left, radius, col)
    draw_thick_polyline(buf, right, radius, col)


def draw_star4(buf, cx, cy, rx, ry, col_rim, col_core):
    h, w, _ = buf.shape
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    dx = np.abs(xx - cx) / max(1e-3, rx)
    dy = np.abs(yy - cy) / max(1e-3, ry)
    # 4-point astroid star SDF
    d_outer = np.power(dx + 1e-4, 0.62) + np.power(dy + 1e-4, 0.62)
    m_outer = np.clip((1.0 - d_outer) * 14.0 + 0.5, 0.0, 1.0)
    blend_rgba(buf, m_outer, col_rim)
    d_inner = np.power(dx / 0.62 + 1e-4, 0.65) + np.power(dy / 0.62 + 1e-4, 0.65)
    m_inner = np.clip((1.0 - d_inner) * 14.0 + 0.5, 0.0, 1.0)
    blend_rgba(buf, m_inner, col_core)


def draw_spiral_eye(buf, cx, cy, r_max, col):
    # Crisp open 1.55-turn dizzy spiral (wide gap so 64x64 cell never fills solid!)
    pts = []
    n = 44
    for i in range(n + 1):
        t = i / float(n)
        ang = t * 3.15 * math.pi - 0.5 * math.pi
        r = 4.5 + t * (r_max - 4.5)
        pts.append((cx + math.cos(ang) * r / FACE_ASPECT_X * 1.18, cy + math.sin(ang) * r))
    draw_thick_polyline(buf, pts, 4.4, col)


def render_face_cell(expr_idx, fc):
    """
    Calibrated 1:1 to Rongrongmin Part_FacePlate.obj:
      - Eye centers: x = 66 / 190, y = 104
      - Cheek blush: x = 36 / 220, y = 160 (plus cute twin blush hatch marks matching official ref!)
      - Heart nose sits at 3D center (x=128, y=132) proud of FacePlate; mouth sits neatly below at y=168!
    """
    c = np.zeros((256, 256, 4), dtype=np.float32)
    ex_l, ex_r = 66.0, 190.0
    ey = 102.0
    bl_l, bl_r = 36.0, 220.0
    bl_y = 158.0
    cx, my = 128.0, 174.0

    INK = fc["ink"]
    MOUTH = fc["mouth"]
    BLUSH = fc["blush"]
    BLUSH_DP = fc["blush_dp"]
    TONGUE = fc["tongue"]
    STAR = fc["star"]
    STAR_RIM = fc["star_rim"]

    if expr_idx == 0:
        # 0: Idle — Soft rosy cheek blush + cute 'w' smile below 3D heart nose (3D Part_EyeL/R stay active!)
        draw_ellipse(c, bl_l, bl_y, 26, 17, BLUSH, soft=3.2)
        draw_ellipse(c, bl_r, bl_y, 26, 17, BLUSH, soft=3.2)
        # Cute little vertical blush tick accents (matches 3b79e5da...png!)
        draw_thick_polyline(c, [(bl_l - 7, bl_y - 5), (bl_l - 7, bl_y + 7)], 4.5, BLUSH_DP)
        draw_thick_polyline(c, [(bl_l + 6, bl_y - 5), (bl_l + 6, bl_y + 7)], 4.5, BLUSH_DP)
        draw_thick_polyline(c, [(bl_r - 6, bl_y - 5), (bl_r - 6, bl_y + 7)], 4.5, BLUSH_DP)
        draw_thick_polyline(c, [(bl_r + 7, bl_y - 5), (bl_r + 7, bl_y + 7)], 4.5, BLUSH_DP)
        draw_w_mouth(c, cx, my, 24, 15, 7.2, MOUTH)

    elif expr_idx == 1:
        # 1: Happy — Joyful '^ ^' curved smiling eyes + bright blush + happy 'w' smile!
        draw_ellipse(c, bl_l, bl_y, 29, 19, BLUSH_DP, soft=3.0)
        draw_ellipse(c, bl_r, bl_y, 29, 19, BLUSH_DP, soft=3.0)
        arc_l = quad_bezier((ex_l - 20, ey + 14), (ex_l, ey - 24), (ex_l + 20, ey + 14))
        arc_r = quad_bezier((ex_r - 20, ey + 14), (ex_r, ey - 24), (ex_r + 20, ey + 14))
        draw_thick_polyline(c, arc_l, 9.8, INK)
        draw_thick_polyline(c, arc_r, 9.8, INK)
        draw_w_mouth(c, cx, my - 2, 28, 19, 7.8, MOUTH)

    elif expr_idx == 2:
        # 2: Wink — Viewer-right eye (ex_r) draws crisp winking '<' arc; viewer-left 3D Part_EyeL stays visible!
        draw_ellipse(c, bl_l, bl_y, 28, 18, BLUSH_DP, soft=3.0)
        draw_ellipse(c, bl_r, bl_y, 28, 18, BLUSH_DP, soft=3.0)
        wink_r = [(ex_r + 18, ey - 16), (ex_r - 14, ey + 2), (ex_r + 18, ey + 18)]
        draw_thick_polyline(c, wink_r, 9.8, INK)
        draw_w_mouth(c, cx, my - 2, 26, 18, 7.6, MOUTH)

    elif expr_idx == 3:
        # 3: Sleepy — Cozy drooping 'u u' closed eyes + soft blush + tiny sleepy 'o' mouth!
        draw_ellipse(c, bl_l, bl_y, 25, 16, BLUSH, soft=3.2)
        draw_ellipse(c, bl_r, bl_y, 25, 16, BLUSH, soft=3.2)
        sl_l = quad_bezier((ex_l - 19, ey - 2), (ex_l, ey + 18), (ex_l + 19, ey - 2))
        sl_r = quad_bezier((ex_r - 19, ey - 2), (ex_r, ey + 18), (ex_r + 19, ey - 2))
        draw_thick_polyline(c, sl_l, 9.2, INK)
        draw_thick_polyline(c, sl_r, 9.2, INK)
        draw_ellipse(c, cx, my + 6, 11, 12, MOUTH, soft=1.4)
        draw_ellipse(c, cx, my + 7, 6, 7, TONGUE, soft=1.2)

    elif expr_idx == 4:
        # 4: Surprised — Blush + cute open 'o' surprised mouth (3D Part_EyeL/R stay active & scale-pop!)
        draw_ellipse(c, bl_l, bl_y, 26, 17, BLUSH, soft=3.0)
        draw_ellipse(c, bl_r, bl_y, 26, 17, BLUSH, soft=3.0)
        draw_ellipse(c, cx, my + 6, 17, 21, MOUTH, soft=1.4)
        draw_ellipse(c, cx, my + 9, 10, 12, TONGUE, soft=1.2)

    elif expr_idx == 5:
        # 5: StarryDream — Dreamy 4-point star eyes + glowing rosy blush + happy open smile!
        draw_ellipse(c, bl_l, bl_y, 30, 19, BLUSH_DP, soft=3.0)
        draw_ellipse(c, bl_r, bl_y, 30, 19, BLUSH_DP, soft=3.0)
        draw_star4(c, ex_l, ey, 22, 30, STAR_RIM, STAR)
        draw_star4(c, ex_r, ey, 22, 30, STAR_RIM, STAR)
        # Cute open D smile
        h, w, _ = c.shape
        yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
        in_m = (yy >= my - 4) & (((xx - cx) / 22.0) ** 2 + ((yy - (my - 4)) / 28.0) ** 2 <= 1.0)
        blend_rgba(c, in_m.astype(np.float32), MOUTH)
        in_t = (yy >= my + 2) & (((xx - cx) / 15.0) ** 2 + ((yy - (my + 2)) / 18.0) ** 2 <= 1.0)
        blend_rgba(c, in_t.astype(np.float32), TONGUE)
        draw_w_mouth(c, cx, my - 4, 24, 12, 6.8, MOUTH)

    elif expr_idx == 6:
        # 6: Dizzy — Swirling '@ @' spiral eyes + rosy blush + wavy '~' mouth!
        draw_ellipse(c, bl_l, bl_y, 29, 18, BLUSH_DP, soft=3.0)
        draw_ellipse(c, bl_r, bl_y, 29, 18, BLUSH_DP, soft=3.0)
        draw_spiral_eye(c, ex_l, ey + 2, 26.0, INK)
        draw_spiral_eye(c, ex_r, ey + 2, 26.0, INK)
        wavy = [
            (cx - 26, my + 4), (cx - 13, my - 6), (cx, my + 6),
            (cx + 13, my - 6), (cx + 26, my + 4)
        ]
        draw_thick_polyline(c, wavy, 7.2, MOUTH)

    elif expr_idx == 7:
        # 7: Blink — Gentle horizontal '— —' auto-blink + blush + 'w' mouth!
        draw_ellipse(c, bl_l, bl_y, 25, 16, BLUSH, soft=3.2)
        draw_ellipse(c, bl_r, bl_y, 25, 16, BLUSH, soft=3.2)
        draw_thick_polyline(c, [(ex_l - 18, ey + 4), (ex_l + 18, ey + 4)], 9.0, INK)
        draw_thick_polyline(c, [(ex_r - 18, ey + 4), (ex_r + 18, ey + 4)], 9.0, INK)
        draw_w_mouth(c, cx, my, 24, 15, 7.2, MOUTH)

    return downsample_box_4x(c)


def build_face_sheets():
    for theme_name, fc in FACE_THEMES.items():
        atlas = np.zeros((128, 256, 4), dtype=np.uint8)
        for idx in range(8):
            cell = render_face_cell(idx, fc)
            col = idx % 4
            row = idx // 4
            atlas[row * 64:(row + 1) * 64, col * 64:(col + 1) * 64] = cell
        out_path = os.path.join(OUT_DIR, f"Tex_Face_Rongrongmin_{theme_name}_Sheet.png")
        write_png(out_path, atlas)
        print(f"FACE_ATLAS_OK: {os.path.basename(out_path)} ({os.path.getsize(out_path)} B)")

        bg = np.array([250, 238, 242] if theme_name == "Standard" else [64, 54, 80], dtype=np.float32)
        a = atlas[:, :, 3:4].astype(np.float32) / 255.0
        comp = atlas[:, :, :3].astype(np.float32) * a + bg[None, None, :] * (1.0 - a)
        comp_u8 = np.clip(np.round(comp), 0, 255).astype(np.uint8)
        up = np.repeat(np.repeat(comp_u8, 4, axis=0), 4, axis=1)
        for gx in (256, 512, 768):
            up[:, gx:gx + 2] = (140, 100, 120)
        up[256:258, :] = (140, 100, 120)
        write_png(os.path.join(PREVIEW_DIR, f"Preview_Rongrongmin_{theme_name}_FaceAtlas.png"), up)


def build_dream_spark_fx():
    """
    Crisp 6-frame 12 FPS pixel-art Dream Stardust & Little Pink Hearts FX strip (384x64 RGBA, 64x64/frame).
    """
    sheet = np.zeros((64, 64 * 6, 4), dtype=np.uint8)
    W  = (255, 252, 255, 255)
    PK = (255, 158, 198, 255)
    PL = (255, 206, 228, 240)
    ST = (255, 244, 196, 250)

    def box(f, x0, y0, w, h, col):
        bx0 = max(0, int(x0)); by0 = max(0, int(y0))
        bx1 = min(64, int(x0 + w)); by1 = min(64, int(y0 + h))
        if bx1 > bx0 and by1 > by0:
            sheet[by0:by1, f * 64 + bx0:f * 64 + bx1] = col

    def draw_star(f, cx, cy, arm, col):
        box(f, cx - 1, cy - 1, 2, 2, W)
        box(f, cx - arm, cy - 1, arm * 2, 2, col)
        box(f, cx - 1, cy - arm, 2, arm * 2, col)

    def draw_heart(f, cx, cy, col, hi):
        # Crisp 8x7 pixel heart
        box(f, cx - 4, cy - 3, 3, 2, col)
        box(f, cx + 1, cy - 3, 3, 2, col)
        box(f, cx - 4, cy - 1, 8, 2, col)
        box(f, cx - 3, cy + 1, 6, 2, col)
        box(f, cx - 2, cy + 3, 4, 1, col)
        box(f, cx - 1, cy + 4, 2, 1, col)
        box(f, cx - 3, cy - 2, 2, 1, hi)

    # Frame 0: Small dream star & tiny pink heart emerging
    draw_star(0, 20, 48, 3, ST)
    draw_star(0, 44, 46, 3, W)
    draw_heart(0, 32, 42, PK, PL)

    # Frame 1: Rising pink heart + twin twinkling stars
    draw_heart(1, 24, 34, PK, W)
    draw_star(1, 44, 34, 5, ST)
    draw_star(1, 14, 42, 3, PL)

    # Frame 2: Peak cheerful dream hearts + bright starlight!
    draw_heart(2, 20, 24, PK, W)
    draw_heart(2, 44, 28, PL, W)
    draw_star(2, 33, 16, 6, ST)
    box(2, 12, 36, 3, 3, W)
    box(2, 52, 38, 3, 3, PL)

    # Frame 3: Floating stardust halo drift
    draw_heart(3, 18, 18, PL, W)
    draw_heart(3, 46, 22, PK, W)
    draw_star(3, 32, 14, 5, W)
    draw_star(3, 12, 30, 3, ST)
    draw_star(3, 52, 32, 3, ST)

    # Frame 4: Gentle upward shimmer & sparkle fade
    draw_star(4, 18, 14, 4, PL)
    draw_star(4, 46, 18, 4, ST)
    draw_star(4, 32, 12, 3, W)
    box(4, 26, 26, 2, 2, PL)
    box(4, 38, 28, 2, 2, PL)

    # Frame 5: Delicate dreamy stardust dots
    box(5, 16, 12, 3, 3, PL)
    box(5, 46, 14, 3, 3, ST)
    box(5, 31, 10, 2, 2, W)

    out_path = os.path.join(OUT_DIR, "Tex_Rongrongmin_DreamSparkFX.png")
    write_png(out_path, sheet)
    print(f"FX_OK: {os.path.basename(out_path)} ({os.path.getsize(out_path)} B)")


if __name__ == "__main__":
    os.makedirs(OUT_DIR, exist_ok=True)
    os.makedirs(PREVIEW_DIR, exist_ok=True)
    build_palettes()
    build_face_sheets()
    build_dream_spark_fx()
