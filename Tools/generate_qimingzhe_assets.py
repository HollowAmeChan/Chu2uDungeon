#!/usr/bin/env python3
r"""
Generates all Qimingzhe (契命者 · 25期命依 Mei 粉丝 · 极简搞笑呆萌黑猫球)
crisp 16-color palettes, 4-slot Comedy FacePlate Atlas (4x1, 256x64 RGBA, Premultiplied Alpha),
and 6-frame 12 FPS Comedy FX strip (384x64 RGBA):

  1. Three 16x16 pure-color Palette PNGs (FilterMode.Point, 0 UV bleed):
       Tex_Qimingzhe_Standard_Palette.png (Warm charcoal-violet RGB(74,72,86) body + pink ears + white-rimmed lavender flower)
       Tex_Qimingzhe_Shades_Palette.png   (Same cozy charcoal-violet body + crisp matte voxel-black & white-glint 3D shades)
       Tex_Qimingzhe_MegaBoss_Palette.png (Rich charcoal-plum Boss body + Halloween witch hat w/ purple bow & orange pumpkin buckle!)
  2. One 256x64 RGBA (4x1 = 4 curated comedy slots, 64x64/cell) FacePlate Atlas:
       Tex_Face_Qimingzhe_Sheet.png
       Slots (少而精，个个在 53 px/m 俯视下极度搞笑清晰！):
         0: DumbStare   (经典呆滞圆滚滚大金瞳 + 双竖呆毛眉 + w 嘴 + 粉腮红粗胡须 — 1:1 51a767d0!)
         1: SmugSquint  (灵魂斜眼半眯嘲讽笑 + 歪 w 嘴 + 粉腮红粗胡须 — 1:1 ecd82fe6!)
         2: PixelShades (8-bit 酷炫黑墨镜带白像素反光点 + w 嘴 + 粉腮红粗胡须 — 1:1 7862b405!)
         3: BlankDerp   (极度呆傻斗鸡豆豆眼 + 傻张嘴 o + 歪斜粉腮红粗胡须!)
  3. One 384x64 RGBA (6x1, 64x64/frame) 12 FPS Comedy Smug/Derp Spark FX Strip:
       Tex_Qimingzhe_ComedyFX.png
"""

import math
import os
import struct
import zlib
import numpy as np

OUT_DIR = r"d:\Unity_ProjectGame\Chu2uDungeon\UnityProject\Assets\_Project\Art\Models\Characters\Qimingzhe"
PREVIEW_DIR = r"C:\Users\hhh12\.gemini\antigravity\brain\2618d66c-a90a-4d3c-a864-02716a4062e6\scratch"

FACE_ASPECT_X = 1.62

# 16-Color Palette Slot Indices (shared 1:1 with Tools/process_tripo_qimingzhe.py):
#   0: BodyMain       (温炭紫灰主体 RGB(74,72,86) — 严禁纯黑防煤渣!)
#   1: BodyShade      (底面柔和深炭紫影)
#   2: BodyLight      (尾尖/高光微亮炭灰)
#   3: EarPink        (猫耳内柔和珊瑚粉)
#   4: EarPinkDeep    (猫耳内根部稍深粉)
#   5: FlowerWhite    (胸前四叶花纹醒目纯白描边)
#   6: FlowerLavender (胸前四叶花纹淡紫花瓣)
#   7: FlowerCenter   (四叶花芯浅粉小十字)
#   8: ShadesBlack    (3D 像素墨镜纯哑光深黑)
#   9: ShadesWhite    (3D 像素墨镜反光纯白像素块)
#  10: HatDark        (Boss 万圣小巫帽深炭灰黑)
#  11: HatShade       (巫帽帽檐底深紫影)
#  12: BowPurple      (万圣巫帽亮紫蝴蝶结主色)
#  13: BowPurpleHi    (紫蝴蝶结高光亮紫)
#  14: PumpkinOrange  (蝴蝶结中央万圣橙黄小南瓜扣)
#  15: PumpkinStem    (小南瓜翠绿瓜蒂)
PALETTES = {
    "Standard": [
        ( 74,  72,  86),  # 0  BodyMain       (#4A4856 warm charcoal-violet, anti-coal!)
        ( 56,  54,  68),  # 1  BodyShade      (#383644)
        ( 94,  90, 108),  # 2  BodyLight      (#5E5A6C)
        (234, 134, 146),  # 3  EarPink        (#EA8692 cute rosy-coral inner ear!)
        (202, 102, 118),  # 4  EarPinkDeep    (#CA6676)
        (250, 249, 255),  # 5  FlowerWhite    (#FAF9FF crisp white flower rim!)
        (206, 194, 248),  # 6  FlowerLavender (#CEC2F8 iconic pale lavender 4-petal flower!)
        (246, 198, 224),  # 7  FlowerCenter   (#F6C6E0 soft pastel pink center cross!)
        ( 32,  31,  38),  # 8  ShadesBlack    (#201F26)
        (254, 254, 255),  # 9  ShadesWhite    (#FEFEFF)
        ( 58,  54,  68),  # 10 HatDark        (#3A3644)
        ( 42,  38,  52),  # 11 HatShade       (#2A2634)
        (178,  98, 212),  # 12 BowPurple      (#B262D4)
        (216, 148, 246),  # 13 BowPurpleHi    (#D894F6)
        (248, 152,  42),  # 14 PumpkinOrange  (#F8982A)
        ( 86, 174,  72),  # 15 PumpkinStem    (#56AE48)
    ],
    "Shades": [
        ( 76,  74,  88),  # 0  BodyMain       (cozy charcoal-violet)
        ( 58,  56,  70),  # 1  BodyShade
        ( 96,  92, 110),  # 2  BodyLight
        (236, 136, 148),  # 3  EarPink
        (204, 104, 120),  # 4  EarPinkDeep
        (252, 250, 255),  # 5  FlowerWhite
        (208, 196, 250),  # 6  FlowerLavender
        (248, 200, 226),  # 7  FlowerCenter
        ( 26,  25,  32),  # 8  ShadesBlack    (bold crisp voxel deal-with-it shades!)
        (255, 255, 255),  # 9  ShadesWhite    (crisp white pixel reflection blocks!)
        ( 58,  54,  68),  # 10 HatDark
        ( 42,  38,  52),  # 11 HatShade
        (178,  98, 212),  # 12 BowPurple
        (216, 148, 246),  # 13 BowPurpleHi
        (248, 152,  42),  # 14 PumpkinOrange
        ( 86, 174,  72),  # 15 PumpkinStem
    ],
    "MegaBoss": [
        ( 72,  68,  86),  # 0  BodyMain       (slightly richer Halloween twilight charcoal-violet!)
        ( 54,  50,  68),  # 1  BodyShade
        ( 94,  88, 112),  # 2  BodyLight
        (238, 134, 150),  # 3  EarPink
        (204,  98, 120),  # 4  EarPinkDeep
        (252, 250, 255),  # 5  FlowerWhite
        (212, 194, 252),  # 6  FlowerLavender
        (250, 198, 228),  # 7  FlowerCenter
        ( 28,  26,  34),  # 8  ShadesBlack
        (255, 255, 255),  # 9  ShadesWhite
        ( 60,  54,  74),  # 10 HatDark        (Halloween witch hat charcoal-indigo!)
        ( 44,  38,  58),  # 11 HatShade
        (194, 102, 226),  # 12 BowPurple      (vivid Halloween witch hat purple bow — ref 384e699f!)
        (232, 158, 252),  # 13 BowPurpleHi
        (252, 158,  38),  # 14 PumpkinOrange  (vivid carved Halloween pumpkin buckle!)
        ( 88, 184,  74),  # 15 PumpkinStem
    ],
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
        path = os.path.join(OUT_DIR, f"Tex_Qimingzhe_{name}_Palette.png")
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


def draw_ellipse(buf, cx, cy, rx, ry, col, soft=1.6, clip_ymin=None, clip_ymax=None):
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


def draw_rect(buf, x0, y0, x1, y1, col):
    h, w, _ = buf.shape
    ix0, iy0 = max(0, int(round(x0))), max(0, int(round(y0)))
    ix1, iy1 = min(w, int(round(x1))), min(h, int(round(y1)))
    if ix1 > ix0 and iy1 > iy0:
        mask = np.zeros((h, w), dtype=np.float32)
        mask[iy0:iy1, ix0:ix1] = 1.0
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


def draw_cheeks_and_whiskers(buf, bl_l, bl_r, bl_y, blush_col, ink_col, droopy=False):
    # Plump rosy-pink cheeks (high readability on charcoal-violet fur!)
    draw_ellipse(buf, bl_l, bl_y, 32, 24, blush_col, soft=3.0)
    draw_ellipse(buf, bl_r, bl_y, 32, 24, blush_col, soft=3.0)
    # Bold iconic 2 cat whiskers slashing across each rosy cheek (ref 51a767d0 / 7862b405!)
    dy_top = 4 if droopy else -4
    dy_bot = 14 if droopy else 8
    draw_thick_polyline(buf, [(bl_l - 28, bl_y - 6 + dy_top), (bl_l + 18, bl_y - 4)], 5.6, ink_col)
    draw_thick_polyline(buf, [(bl_l - 28, bl_y + 10 + dy_bot), (bl_l + 16, bl_y + 8)], 5.6, ink_col)
    draw_thick_polyline(buf, [(bl_r - 18, bl_y - 4), (bl_r + 28, bl_y - 6 + dy_top)], 5.6, ink_col)
    draw_thick_polyline(buf, [(bl_r - 16, bl_y + 8), (bl_r + 28, bl_y + 10 + dy_bot)], 5.6, ink_col)


def draw_w_mouth(buf, cx, my, span, dip, radius, col, lopsided=0.0):
    left = quad_bezier((cx - span, my - 5 - lopsided), (cx - span * 0.48, my + dip), (cx, my - 2))
    right = quad_bezier((cx, my - 2), (cx + span * 0.52, my + dip + lopsided * 0.4), (cx + span, my - 5 + lopsided))
    draw_thick_polyline(buf, left, radius, col)
    draw_thick_polyline(buf, right, radius, col)


def render_face_cell(expr_idx):
    """
    Calibrated 1:1 to Qimingzhe Part_FacePlate.obj (aspect ~1.62:1 above the chest 4-petal flower):
      - Eyes centered at x = 76 / 180, y = 114
      - Twin iconic brow lines above eyes: y = 32..68
      - Plump pink cheeks + bold whiskers: x = 36 / 220, y = 186
      - Goofy cat 'w' / 'o' mouth: x = 128, y = 182
    """
    c = np.zeros((256, 256, 4), dtype=np.float32)
    ex_l, ex_r = 76.0, 180.0
    ey = 114.0
    bl_l, bl_r = 38.0, 218.0
    bl_y = 186.0
    cx, my = 128.0, 184.0

    INK        = ( 22,  20,  28, 255)  # crisp near-black ink for lines & lashes
    SHADES_BLK = ( 18,  18,  24, 255)  # 8-bit black pixel sunglasses
    SHADES_HI  = (255, 255, 255, 255)  # crisp white pixel reflection
    SCLERA     = (252, 250, 255, 255)  # bright white sclera for SmugSquint & BlankDerp!
    GOLD_DEEP  = (176, 102,  28, 255)  # rich amber-caramel upper iris
    GOLD_MAIN  = (238, 168,  52, 255)  # glowing warm honey-gold mid iris
    GOLD_HI    = (255, 224, 114, 255)  # luminous lower-gold bounce
    BLUSH      = (244, 134, 154, 236)  # juicy strawberry-pink cheek blush
    BLUSH_HI   = (250, 126, 152, 246)
    TONGUE     = (244, 126, 154, 255)

    if expr_idx == 0:
        # 0: DumbStare — 1:1 51a767d0! Giant round goofy golden eyes + twin vertical brow strokes + w mouth + pink cheeks/whiskers!
        draw_cheeks_and_whiskers(c, bl_l, bl_r, bl_y, BLUSH, INK)
        # Iconic twin vertical forehead lashes/brows above each eye!
        draw_thick_polyline(c, [(ex_l - 18, 24), (ex_l - 14, 62)], 5.2, INK)
        draw_thick_polyline(c, [(ex_l +  2, 22), (ex_l +  6, 60)], 5.2, INK)
        draw_thick_polyline(c, [(ex_r -  6, 22), (ex_r -  2, 60)], 5.2, INK)
        draw_thick_polyline(c, [(ex_r + 14, 24), (ex_r + 18, 62)], 5.2, INK)

        for ex in (ex_l, ex_r):
            # Thick dark round eye outline
            draw_ellipse(c, ex, ey, 30, 44, INK, soft=1.4)
            # Rich amber-gold iris
            draw_ellipse(c, ex, ey + 4, 23, 35, GOLD_DEEP, soft=1.4)
            draw_ellipse(c, ex, ey + 11, 20, 25, GOLD_MAIN, soft=1.4)
            draw_ellipse(c, ex, ey + 20, 14, 14, GOLD_HI, soft=1.4)
            # Huge iconic upper white highlight dome + tiny lower sparkle (matches 51a767d0 1:1!)
            draw_ellipse(c, ex - 2, ey - 17, 16, 15, SCLERA, soft=1.2)
            draw_ellipse(c, ex + 8, ey + 14,  6,  8, SCLERA, soft=1.2)

        draw_w_mouth(c, cx, my, 27, 22, 7.6, INK)

    elif expr_idx == 1:
        # 1: SmugSquint — 1:1 ecd82fe6! Iconic wide white-sclera side-eye mocking smirk ("呵~")!
        draw_cheeks_and_whiskers(c, bl_l, bl_r, bl_y + 2, BLUSH_HI, INK)
        for ex in (ex_l, ex_r):
            ey_smug = ey + 6.0
            # Tall enough white sclera almond so side-eye reads unmistakably at 53 px/m!
            draw_ellipse(c, ex, ey_smug + 6, 44, 34, INK, soft=1.3, clip_ymin=ey_smug - 14, clip_ymax=ey_smug + 22)
            draw_ellipse(c, ex, ey_smug + 7, 37, 25, SCLERA, soft=1.2, clip_ymin=ey_smug - 8, clip_ymax=ey_smug + 16)
            # Crisp side-eye amber-gold iris + dark pupil shoved to viewer-right corner!
            draw_ellipse(c, ex + 15, ey_smug + 4, 17, 21, INK, soft=1.2, clip_ymin=ey_smug - 8, clip_ymax=ey_smug + 16)
            draw_ellipse(c, ex + 20, ey_smug + 6, 12, 16, GOLD_MAIN, soft=1.2, clip_ymin=ey_smug - 6, clip_ymax=ey_smug + 15)
            draw_ellipse(c, ex + 23, ey_smug + 9,  7,  9, GOLD_HI, soft=1.1, clip_ymin=ey_smug - 4, clip_ymax=ey_smug + 15)
            draw_ellipse(c, ex + 11, ey_smug + 4,  8, 12, INK, soft=1.1, clip_ymin=ey_smug - 7, clip_ymax=ey_smug + 15)
            draw_ellipse(c, ex + 22, ey_smug + 1,  4,  5, SCLERA, soft=1.0)
            # Crisp sleek upper & lower dark eyelids (leave white sclera wide open!)
            lid_top = quad_bezier((ex - 43, ey_smug + 10), (ex, ey_smug - 24), (ex + 43, ey_smug + 12))
            lid_bot = quad_bezier((ex - 40, ey_smug + 15), (ex, ey_smug + 19), (ex + 40, ey_smug + 15))
            draw_thick_polyline(c, lid_top, 5.2, INK)
            draw_thick_polyline(c, lid_bot, 4.2, INK)

        # Cheeky lopsided smug 'w' smirk (left peak raised higher!)
        draw_w_mouth(c, cx, my - 4, 30, 22, 8.2, INK, lopsided=8.0)

    elif expr_idx == 2:
        # 2: PixelShades — 1:1 7862b405! Iconic 8-bit "Deal With It" pixel sunglasses w/ crisp white pixel glints!
        draw_cheeks_and_whiskers(c, bl_l, bl_r, bl_y + 4, BLUSH, INK)
        # Subtle twin vertical brows peeking above the sunglasses!
        draw_thick_polyline(c, [(ex_l - 12, 24), (ex_l - 8, 56)], 5.0, INK)
        draw_thick_polyline(c, [(ex_l +  6, 22), (ex_l + 10, 54)], 5.0, INK)
        draw_thick_polyline(c, [(ex_r - 10, 22), (ex_r -  6, 54)], 5.0, INK)
        draw_thick_polyline(c, [(ex_r +  8, 24), (ex_r + 12, 56)], 5.0, INK)

        # Chunky 8-bit stepped pixel sunglasses (snapped to crisp 8px super-grid -> 2px in 64x64 cell!)
        # Top full bar + bridge
        draw_rect(c,  20,  68, 236,  88, SHADES_BLK)
        # Left stepped lens
        draw_rect(c,  32,  84, 112, 132, SHADES_BLK)
        draw_rect(c,  40, 128, 104, 144, SHADES_BLK)
        draw_rect(c,  48, 140,  96, 152, SHADES_BLK)
        # Right stepped lens
        draw_rect(c, 144,  84, 224, 132, SHADES_BLK)
        draw_rect(c, 152, 128, 216, 144, SHADES_BLK)
        draw_rect(c, 160, 140, 208, 152, SHADES_BLK)
        # Crisp 8-bit white diagonal pixel glint blocks on BOTH lenses (exact ref 7862b405!)
        for lx in (44, 156):
            draw_rect(c, lx +  0,  96, lx + 12, 110, SHADES_HI)
            draw_rect(c, lx + 12, 110, lx + 24, 124, SHADES_HI)
            draw_rect(c, lx + 24, 124, lx + 36, 138, SHADES_HI)
            draw_rect(c, lx + 18,  96, lx + 28, 108, SHADES_HI)

        draw_w_mouth(c, cx, my + 2, 26, 20, 7.6, INK)

    elif expr_idx == 3:
        # 3: BlankDerp — Peak comedy cross-eyed googly derp dots + dumbfounded slack 'o' mouth!
        draw_cheeks_and_whiskers(c, bl_l, bl_r, bl_y + 4, BLUSH, INK, droopy=True)
        # Huge blank white googly eyes (slightly lopsided sizes for extra derp!)
        draw_ellipse(c, ex_l, ey - 2, 30, 42, INK, soft=1.4)
        draw_ellipse(c, ex_l, ey - 2, 24, 34, SCLERA, soft=1.3)
        draw_ellipse(c, ex_r, ey + 4, 28, 39, INK, soft=1.4)
        draw_ellipse(c, ex_r, ey + 4, 22, 31, SCLERA, soft=1.3)
        # Tiny cross-eyed derp dot pupils drifting sharply INWARD & off-level!
        draw_ellipse(c, ex_l + 11, ey - 10, 9, 13, INK, soft=1.2)
        draw_ellipse(c, ex_l + 11, ey -  9, 4,  6, GOLD_MAIN, soft=1.0)
        draw_ellipse(c, ex_r - 10, ey + 11, 9, 13, INK, soft=1.2)
        draw_ellipse(c, ex_r - 10, ey + 12, 4,  6, GOLD_MAIN, soft=1.0)
        # Tiny confused crooked eyebrows floating high
        draw_thick_polyline(c, [(ex_l - 16, 48), (ex_l + 12, 38)], 5.6, INK)
        draw_thick_polyline(c, [(ex_r - 12, 44), (ex_r + 16, 54)], 5.6, INK)
        # Goofy slack-jawed open 'o' mouth with pink tongue!
        draw_ellipse(c, cx, my + 2, 18, 28, INK, soft=1.4)
        draw_ellipse(c, cx, my + 8, 11, 16, TONGUE, soft=1.2)

    return downsample_box_4x(c)


def build_face_sheet():
    # 4x1 horizontal atlas (256x64 RGBA, 64x64 per comedy expression!)
    atlas = np.zeros((64, 256, 4), dtype=np.uint8)
    for idx in range(4):
        cell = render_face_cell(idx)
        atlas[:, idx * 64:(idx + 1) * 64] = cell
    out_path = os.path.join(OUT_DIR, "Tex_Face_Qimingzhe_Sheet.png")
    write_png(out_path, atlas)
    print(f"FACE_ATLAS_OK: {os.path.basename(out_path)} ({os.path.getsize(out_path)} B)")

    # Composite over charcoal-violet fur RGB(74, 72, 86) at 4x zoom for instant visual QA!
    bg = np.array([74, 72, 86], dtype=np.float32)
    a = atlas[:, :, 3:4].astype(np.float32) / 255.0
    comp = atlas[:, :, :3].astype(np.float32) * a + bg[None, None, :] * (1.0 - a)
    comp_u8 = np.clip(np.round(comp), 0, 255).astype(np.uint8)
    up = np.repeat(np.repeat(comp_u8, 4, axis=0), 4, axis=1)
    for gx in (256, 512, 768):
        up[:, gx:gx + 2] = (196, 180, 240)
    write_png(os.path.join(PREVIEW_DIR, "Preview_Qimingzhe_4Expr_FaceAtlas.png"), up)


def build_comedy_fx():
    """
    Crisp 6-frame 12 FPS pixel-art Comedy Smug Sparkles & Goofy Sweat/Star FX Strip (384x64 RGBA).
    """
    sheet = np.zeros((64, 64 * 6, 4), dtype=np.uint8)
    W  = (255, 252, 255, 255)
    LV = (212, 184, 255, 255)
    GD = (255, 218,  98, 255)
    PK = (255, 148, 178, 245)

    def box(f, x0, y0, w, h, col):
        bx0 = max(0, int(x0)); by0 = max(0, int(y0))
        bx1 = min(64, int(x0 + w)); by1 = min(64, int(y0 + h))
        if bx1 > bx0 and by1 > by0:
            sheet[by0:by1, f * 64 + bx0:f * 64 + bx1] = col

    def draw_star(f, cx, cy, arm, col):
        box(f, cx - arm, cy - 1, arm * 2, 2, col)
        box(f, cx - 1, cy - arm, 2, arm * 2, col)
        box(f, cx - 1, cy - 1, 2, 2, W)

    def draw_note_or_bang(f, cx, cy, col):
        # Cheeky pixel comic '!' / smug glint pop
        box(f, cx - 2, cy - 8, 4, 9, col)
        box(f, cx - 1, cy - 7, 2, 7, W)
        box(f, cx - 2, cy + 3, 4, 4, col)

    # Frame 0: Cheeky smug sparkles popping up!
    draw_star(0, 18, 42, 4, GD)
    draw_star(0, 46, 40, 3, LV)
    draw_note_or_bang(0, 32, 42, PK)

    # Frame 1: Rising smug glitter + golden stars
    draw_star(1, 14, 30, 5, GD)
    draw_star(1, 50, 32, 5, LV)
    draw_note_or_bang(1, 32, 30, GD)

    # Frame 2: Peak comedy glitter burst!
    draw_star(2, 14, 20, 6, W)
    draw_star(2, 50, 22, 6, GD)
    draw_star(2, 32, 16, 7, LV)
    box(2, 22, 34, 3, 3, PK)
    box(2, 40, 34, 3, 3, GD)

    # Frame 3: Floating comic sparkles
    draw_star(3, 18, 16, 5, LV)
    draw_star(3, 46, 18, 5, W)
    draw_star(3, 32, 12, 4, GD)
    box(3, 12, 28, 3, 3, GD)
    box(3, 50, 28, 3, 3, PK)

    # Frame 4: Gentle drift & shrink
    draw_star(4, 16, 14, 4, GD)
    draw_star(4, 48, 16, 4, LV)
    box(4, 30, 12, 3, 3, W)

    # Frame 5: Delicate fading motes
    box(5, 16, 12, 2, 2, LV)
    box(5, 46, 14, 2, 2, GD)
    box(5, 31, 10, 2, 2, W)

    out_path = os.path.join(OUT_DIR, "Tex_Qimingzhe_ComedyFX.png")
    write_png(out_path, sheet)
    print(f"FX_OK: {os.path.basename(out_path)} ({os.path.getsize(out_path)} B)")


if __name__ == "__main__":
    os.makedirs(OUT_DIR, exist_ok=True)
    os.makedirs(PREVIEW_DIR, exist_ok=True)
    build_palettes()
    build_face_sheet()
    build_comedy_fx()
