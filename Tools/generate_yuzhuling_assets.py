#!/usr/bin/env python3
r"""
Generates all Yuzhuling (雨烛灵 · 26期柚雨 Kioi 粉丝 · 鬼火角幽灵小羊)
crisp 16-color wool/garland/ribbon palettes, 8-slot FacePlate atlas (Premultiplied Alpha, 0 dark halo),
and 6-frame 12 FPS Ghost-Flame Wisp FX strip:

  1. Three 16x16 pure-color Palette PNGs (FilterMode.Point, 0 UV bleed):
       Tex_Yuzhuling_Standard_Palette.png  (New Look: icy gray-white wool + white/periwinkle 4-flower garland + white ribbons)
       Tex_Yuzhuling_Classic_Palette.png   (Classic 5f08c6c3: icy gray-white wool + crisp cool slate-blue chest cross)
       Tex_Yuzhuling_FlameBoss_Palette.png (1.55x Flame Boss: ethereal pale cyan-white wool + bright ice-cyan flower accents)
  2. One 256x128 RGBA (4x2 = 8 slots, 64x64/cell) FacePlate Atlas calibrated 1:1 to Part_FacePlate.obj:
       Tex_Face_Yuzhuling_Sheet.png
       Slots:
         0: Idle         (Soft slate-blue round eyes + icy sky-blue cheek blush + cute ':3' / 'w' mouth)
         1: Happy        (Joyful curved '^ ^' eyes + icy-blue blush + happy open '▽' smile — ref 5ba5cf16!)
         2: Wink         (Playful single-eye Wink '•' + '>' + cute 'w' mouth)
         3: Surprised    (Wide alert round eyes + cute open 'o' mouth)
         4: Sleepy       (Cozy drooping '- -' closed eyes + soft blush + tiny dot mouth)
         5: FlameExcited (Glowing mint-cyan sparkling eyes + bright blush + joyful open 'D' mouth!)
         6: Dizzy        (Swirling '@ @' spiral eyes + wavy '~' mouth)
         7: Blink        (Clean horizontal '— —' gentle blink + ':3' mouth for single-slot auto-blink!)
  3. One 384x64 RGBA (6x1, 64x64/frame) 12 FPS Ghost-Flame Wisp FX Strip:
       Tex_Yuzhuling_WispFX.png
"""

import math
import os
import struct
import zlib
import numpy as np

OUT_DIR = r"d:\Unity_ProjectGame\Chu2uDungeon\UnityProject\Assets\_Project\Art\Models\Characters\Yuzhuling"
PREVIEW_DIR = r"C:\Users\hhh12\.gemini\antigravity\brain\daddf2b8-210b-432a-bac0-4cbe67e19136\scratch"

FACE_ASPECT_X = 1.46

# 16-Color Wool/Garland/Ribbon Palette Slots (shared with Tools/process_tripo_yuzhuling.py):
#   0: WoolMain      (浅冰灰白羊毛兜帽披风主体)
#   1: WoolShade     (羊毛兜帽内檐/耳内冷灰蓝柔影)
#   2: WoolHi        (羊毛顶蓬松高光)
#   3: FaceCream     (内层柔白小脸底面)
#   4: FaceEdge      (脸框边缘浅蓝灰)
#   5: FlowerPetal   (四叶花环纯白花瓣)
#   6: FlowerCenter  (四叶花芯浅蓝)
#   7: CrossBlue     (胸前蓝灰小十字)
#   8: LeafBlue      (花环浅蓝紫小叶)
#   9: RibbonWhite   (下摆双白飘带主体)
#  10: RibbonShade   (飘带折面冷紫蓝柔影)
#  11: EarInner      (小羊耳内侧柔和蓝灰)
#  12..15: Spectral accents
VARIANT_PALETTES = {
    "Standard": [
        (234, 240, 248),  # 0  WoolMain     (#EAF0F8 icy gray-white wool, zero white blow-out!)
        (200, 212, 232),  # 1  WoolShade    (#C8D4E8 cool periwinkle-gray hood shadow)
        (246, 249, 254),  # 2  WoolHi       (#F6F9FE crisp top puff highlight)
        (249, 248, 246),  # 3  FaceCream    (#F9F8F6 warm snow-cream inner face)
        (214, 224, 240),  # 4  FaceEdge     (#D6E0F0 soft face rim)
        (250, 252, 255),  # 5  FlowerPetal  (#FAFCFF crisp snow-white 4-petal flowers)
        (164, 202, 236),  # 6  FlowerCenter (#A4CAEC icy sky-blue flower center)
        (134, 154, 196),  # 7  CrossBlue    (#869AC4 cool periwinkle-blue chest cross)
        (174, 190, 224),  # 8  LeafBlue     (#AEBEE0 lavender-blue garland leaves)
        (244, 247, 253),  # 9  RibbonWhite  (#F4F7FD clean white hem ribbons)
        (206, 214, 236),  # 10 RibbonShade  (#CED6EC cool lavender-blue ribbon fold)
        (188, 200, 224),  # 11 EarInner     (#BCC8E0 soft lamb ear inner shadow)
        (166, 236, 234),  # 12 MintFlame    (#A6ECEA)
        (176, 184, 232),  # 13 LavenderBase (#B0B8E8)
        (106, 120, 152),  # 14 DeepSlate    (#6A7898)
        (255, 255, 255),  # 15 PureWhite
    ],
    "Classic": [
        (236, 242, 249),  # 0  WoolMain     (classic icy gray-white cloak)
        (196, 208, 228),  # 1  WoolShade
        (247, 250, 254),  # 2  WoolHi
        (250, 249, 247),  # 3  FaceCream
        (212, 222, 238),  # 4  FaceEdge
        (246, 250, 254),  # 5  FlowerPetal
        (154, 186, 226),  # 6  FlowerCenter
        (124, 144, 186),  # 7  CrossBlue    (slightly bolder iconic blue-gray cross!)
        (168, 184, 218),  # 8  LeafBlue
        (242, 246, 252),  # 9  RibbonWhite
        (204, 214, 234),  # 10 RibbonShade
        (184, 198, 222),  # 11 EarInner
        (166, 236, 234),  # 12 MintFlame
        (176, 184, 232),  # 13 LavenderBase
        ( 98, 112, 144),  # 14 DeepSlate
        (255, 255, 255),  # 15 PureWhite
    ],
    "FlameBoss": [
        (238, 246, 252),  # 0  WoolMain     (ethereal pale ice-cyan white wool!)
        (192, 214, 238),  # 1  WoolShade
        (248, 252, 255),  # 2  WoolHi
        (250, 250, 249),  # 3  FaceCream
        (204, 228, 246),  # 4  FaceEdge
        (250, 254, 255),  # 5  FlowerPetal
        (114, 224, 238),  # 6  FlowerCenter (glowing cyan-mint boss flower centers!)
        (106, 186, 228),  # 7  CrossBlue    (luminous spectral cyan-blue cross!)
        (152, 206, 236),  # 8  LeafBlue
        (244, 250, 255),  # 9  RibbonWhite
        (194, 220, 242),  # 10 RibbonShade
        (182, 204, 232),  # 11 EarInner
        (146, 252, 244),  # 12 MintFlame
        (168, 178, 244),  # 13 LavenderBase
        ( 90, 114, 152),  # 14 DeepSlate
        (255, 255, 255),  # 15 PureWhite
    ],
}

FACE_COLORS = {
    "ink":       (102, 116, 148, 255),  # #667494 iconic soft cool slate-blue eyes & mouth (NOT black!)
    "mouth":     (108, 122, 154, 255),
    "blush":     (194, 222, 244, 230),  # #C2DEF4 iconic icy sky-blue lower-cheek blush!
    "blush_hi":  (172, 214, 246, 245),  # brighter icy-blue cheek glow for Happy/FlameExcited
    "tongue":    (176, 198, 236, 255),  # soft lavender-blue open mouth interior (matches 5ba5cf16!)
    "flame_eye": ( 84, 226, 224, 255),  # glowing mint-cyan flame eyes for FlameExcited!
    "flame_core":(226, 255, 252, 255),  # bright cyan-white star center
    "brow":      (148, 166, 200, 240),  # delicate pale blue-gray dot brows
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
        for idx, rgb in enumerate(colors):
            img[:, idx, :] = rgb
        path = os.path.join(OUT_DIR, f"Tex_Yuzhuling_{name}_Palette.png")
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
    d_outer = np.power(dx + 1e-4, 0.62) + np.power(dy + 1e-4, 0.62)
    m_outer = np.clip((1.0 - d_outer) * 14.0 + 0.5, 0.0, 1.0)
    blend_rgba(buf, m_outer, col_rim)
    d_inner = np.power(dx / 0.58 + 1e-4, 0.65) + np.power(dy / 0.58 + 1e-4, 0.65)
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


def render_face_cell(expr_idx):
    """
    Calibrated 1:1 to Yuzhuling Part_FacePlate.obj inside the pointed lamb-hood window:
      - Wide cute slate-blue round eyes: x = 68 / 188, y = 132
      - Soft icy-blue cheek blushes framing lower-outer cheeks: x = 34 / 222, y = 176
      - Cute small ':3' / 'w' mouth centered at x = 128, y = 152
    """
    c = np.zeros((256, 256, 4), dtype=np.float32)
    ex_l, ex_r = 68.0, 188.0
    ey = 128.0
    bl_l, bl_r = 34.0, 222.0
    bl_y = 174.0
    cx, my = 128.0, 152.0

    INK = FACE_COLORS["ink"]
    MOUTH = FACE_COLORS["mouth"]
    BLUSH = FACE_COLORS["blush"]
    BLUSH_HI = FACE_COLORS["blush_hi"]
    TONGUE = FACE_COLORS["tongue"]
    FLAME = FACE_COLORS["flame_eye"]
    FLAME_CORE = FACE_COLORS["flame_core"]

    if expr_idx == 0:
        # 0: Idle — Official iconic slate-blue round eyes + icy sky-blue blush + ':3' mouth!
        draw_ellipse(c, bl_l, bl_y, 32, 26, BLUSH, soft=3.6)
        draw_ellipse(c, bl_r, bl_y, 32, 26, BLUSH, soft=3.6)
        draw_ellipse(c, ex_l, ey, 16, 23, INK, soft=1.4)
        draw_ellipse(c, ex_r, ey, 16, 23, INK, soft=1.4)
        draw_w_mouth(c, cx, my, 24, 15, 7.2, MOUTH)

    elif expr_idx == 1:
        # 1: Happy — Cheerful curved '^ ^' eyes + icy blush + open happy '▽' smile!
        draw_ellipse(c, bl_l, bl_y, 34, 26, BLUSH_HI, soft=3.4)
        draw_ellipse(c, bl_r, bl_y, 34, 26, BLUSH_HI, soft=3.4)
        arc_l = quad_bezier((ex_l - 20, ey + 10), (ex_l, ey - 22), (ex_l + 20, ey + 10))
        arc_r = quad_bezier((ex_r - 20, ey + 10), (ex_r, ey - 22), (ex_r + 20, ey + 10))
        draw_thick_polyline(c, arc_l, 9.5, INK)
        draw_thick_polyline(c, arc_r, 9.5, INK)
        h, w, _ = c.shape
        yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
        in_m = (yy >= my - 4) & (((xx - cx) / 20.0) ** 2 + ((yy - (my - 4)) / 28.0) ** 2 <= 1.0)
        blend_rgba(c, in_m.astype(np.float32), MOUTH)
        in_t = (yy >= my + 2) & (((xx - cx) / 13.0) ** 2 + ((yy - (my + 2)) / 18.0) ** 2 <= 1.0)
        blend_rgba(c, in_t.astype(np.float32), TONGUE)
        draw_w_mouth(c, cx, my - 4, 22, 11, 6.4, MOUTH)

    elif expr_idx == 2:
        # 2: Wink — Cute left dot eye + right winking '<' curve + icy blush + ':3' mouth!
        draw_ellipse(c, bl_l, bl_y, 32, 26, BLUSH_HI, soft=3.4)
        draw_ellipse(c, bl_r, bl_y, 32, 26, BLUSH_HI, soft=3.4)
        draw_ellipse(c, ex_l, ey, 16, 23, INK, soft=1.4)
        wink_r = [(ex_r + 18, ey - 14), (ex_r - 13, ey + 2), (ex_r + 18, ey + 16)]
        draw_thick_polyline(c, wink_r, 9.5, INK)
        draw_w_mouth(c, cx, my, 24, 15, 7.2, MOUTH)

    elif expr_idx == 3:
        # 3: Surprised — Wide round eyes + cute open 'o' mouth!
        draw_ellipse(c, bl_l, bl_y, 30, 24, BLUSH, soft=3.6)
        draw_ellipse(c, bl_r, bl_y, 30, 24, BLUSH, soft=3.6)
        draw_ellipse(c, ex_l, ey - 2, 18, 26, INK, soft=1.4)
        draw_ellipse(c, ex_r, ey - 2, 18, 26, INK, soft=1.4)
        draw_ellipse(c, cx, my + 6, 16, 21, MOUTH, soft=1.4)
        draw_ellipse(c, cx, my + 9, 9, 12, TONGUE, soft=1.2)

    elif expr_idx == 4:
        # 4: Sleepy — Cozy drooping '- -' closed eyes + soft blush + tiny dot mouth!
        draw_ellipse(c, bl_l, bl_y, 30, 24, BLUSH, soft=3.6)
        draw_ellipse(c, bl_r, bl_y, 30, 24, BLUSH, soft=3.6)
        sl_l = quad_bezier((ex_l - 19, ey - 2), (ex_l, ey + 16), (ex_l + 19, ey - 2))
        sl_r = quad_bezier((ex_r - 19, ey - 2), (ex_r, ey + 16), (ex_r + 19, ey - 2))
        draw_thick_polyline(c, sl_l, 9.0, INK)
        draw_thick_polyline(c, sl_r, 9.0, INK)
        draw_ellipse(c, cx, my + 4, 8, 9, MOUTH, soft=1.3)

    elif expr_idx == 5:
        # 5: FlameExcited — Glowing mint-cyan spectral star eyes + joyful open 'D' mouth!
        draw_ellipse(c, bl_l, bl_y, 34, 26, BLUSH_HI, soft=3.4)
        draw_ellipse(c, bl_r, bl_y, 34, 26, BLUSH_HI, soft=3.4)
        draw_ellipse(c, ex_l, ey, 17, 24, INK, soft=1.4)
        draw_ellipse(c, ex_r, ey, 17, 24, INK, soft=1.4)
        draw_star4(c, ex_l, ey, 16, 22, FLAME, FLAME_CORE)
        draw_star4(c, ex_r, ey, 16, 22, FLAME, FLAME_CORE)
        h, w, _ = c.shape
        yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
        in_m = (yy >= my - 6) & (((xx - cx) / 22.0) ** 2 + ((yy - (my - 6)) / 30.0) ** 2 <= 1.0)
        blend_rgba(c, in_m.astype(np.float32), MOUTH)
        in_t = (yy >= my + 2) & (((xx - cx) / 14.0) ** 2 + ((yy - (my + 2)) / 18.0) ** 2 <= 1.0)
        blend_rgba(c, in_t.astype(np.float32), TONGUE)
        draw_thick_polyline(c, [(cx - 22, my - 6), (cx + 22, my - 6)], 6.2, MOUTH)

    elif expr_idx == 6:
        # 6: Dizzy — Swirling '@ @' spiral eyes + wavy '~' mouth!
        draw_ellipse(c, bl_l, bl_y, 32, 24, BLUSH, soft=3.6)
        draw_ellipse(c, bl_r, bl_y, 32, 24, BLUSH, soft=3.6)
        draw_spiral_eye(c, ex_l, ey + 2, 25.0, INK)
        draw_spiral_eye(c, ex_r, ey + 2, 25.0, INK)
        wavy = [
            (cx - 24, my + 4), (cx - 12, my - 6), (cx, my + 6),
            (cx + 12, my - 6), (cx + 24, my + 4)
        ]
        draw_thick_polyline(c, wavy, 7.2, MOUTH)

    elif expr_idx == 7:
        # 7: Blink — Clean horizontal '— —' gentle blink + ':3' mouth!
        draw_ellipse(c, bl_l, bl_y, 30, 24, BLUSH, soft=3.6)
        draw_ellipse(c, bl_r, bl_y, 30, 24, BLUSH, soft=3.6)
        draw_thick_polyline(c, [(ex_l - 18, ey + 2), (ex_l + 18, ey + 2)], 8.8, INK)
        draw_thick_polyline(c, [(ex_r - 18, ey + 2), (ex_r + 18, ey + 2)], 8.8, INK)
        draw_w_mouth(c, cx, my, 24, 15, 7.2, MOUTH)

    return downsample_box_4x(c)


def build_face_sheet():
    atlas = np.zeros((128, 256, 4), dtype=np.uint8)
    for idx in range(8):
        cell = render_face_cell(idx)
        col = idx % 4
        row = idx // 4
        atlas[row * 64:(row + 1) * 64, col * 64:(col + 1) * 64] = cell
    out_path = os.path.join(OUT_DIR, "Tex_Face_Yuzhuling_Sheet.png")
    write_png(out_path, atlas)
    print(f"FACE_ATLAS_OK: {os.path.basename(out_path)} ({os.path.getsize(out_path)} B)")

    bg = np.array([249, 248, 246], dtype=np.float32)
    a = atlas[:, :, 3:4].astype(np.float32) / 255.0
    comp = atlas[:, :, :3].astype(np.float32) * a + bg[None, None, :] * (1.0 - a)
    comp_u8 = np.clip(np.round(comp), 0, 255).astype(np.uint8)
    up = np.repeat(np.repeat(comp_u8, 4, axis=0), 4, axis=1)
    for gx in (256, 512, 768):
        up[:, gx:gx + 2] = (140, 160, 195)
    up[256:258, :] = (140, 160, 195)
    write_png(os.path.join(PREVIEW_DIR, "Preview_Yuzhuling_FaceAtlas.png"), up)


def build_wisp_fx():
    """
    Crisp 6-frame 12 FPS pixel-art Ghost-Flame Wisp & Spark FX strip (384x64 RGBA, 64x64/frame).
    """
    sheet = np.zeros((64, 64 * 6, 4), dtype=np.uint8)
    W  = (244, 255, 255, 255)
    CY = (142, 248, 240, 255)
    LV = (176, 186, 244, 240)
    MD = (132, 224, 242, 200)

    def box(f, x0, y0, w, h, col):
        bx0 = max(0, int(x0)); by0 = max(0, int(y0))
        bx1 = min(64, int(x0 + w)); by1 = min(64, int(y0 + h))
        if bx1 > bx0 and by1 > by0:
            sheet[by0:by1, f * 64 + bx0:f * 64 + bx1] = col

    def draw_wisp(f, cx, cy, sway=0):
        # Crisp teardrop pixel ghost-flame wisp
        box(f, cx - 3, cy, 6, 5, LV)
        box(f, cx - 4, cy + 1, 8, 3, CY)
        box(f, cx - 2, cy - 3, 4, 4, CY)
        box(f, cx - 1 + sway, cy - 6, 2, 4, CY)
        box(f, cx - 1, cy + 1, 2, 3, W)

    def draw_spark(f, cx, cy, arm, col):
        box(f, cx - 1, cy - 1, 2, 2, W)
        box(f, cx - arm, cy - 1, arm * 2, 2, col)
        box(f, cx - 1, cy - arm, 2, arm * 2, col)

    # Frame 0: Twin mini ghost-flames flickering up
    draw_wisp(0, 18, 42, -1)
    draw_wisp(0, 46, 42, 1)
    draw_spark(0, 32, 46, 3, CY)

    # Frame 1: Rising wisps + cyan sparkle
    draw_wisp(1, 14, 32, 1)
    draw_wisp(1, 50, 32, -1)
    draw_spark(1, 32, 34, 4, W)

    # Frame 2: Peak spectral flame swirl!
    draw_wisp(2, 16, 22, -1)
    draw_wisp(2, 48, 22, 1)
    draw_wisp(2, 32, 18, 0)
    box(2, 10, 36, 3, 3, MD)
    box(2, 51, 36, 3, 3, MD)

    # Frame 3: Floating wisps swaying + bright sparks
    draw_wisp(3, 20, 18, 1)
    draw_wisp(3, 44, 18, -1)
    draw_spark(3, 32, 12, 5, CY)
    draw_spark(3, 10, 26, 3, LV)
    draw_spark(3, 54, 26, 3, LV)

    # Frame 4: Drifting spectral embers
    draw_spark(4, 18, 14, 4, CY)
    draw_spark(4, 46, 14, 4, CY)
    box(4, 30, 12, 4, 4, LV)
    box(4, 22, 28, 2, 2, MD)
    box(4, 40, 28, 2, 2, MD)

    # Frame 5: Delicate fading wisp motes
    box(5, 16, 12, 3, 3, MD)
    box(5, 45, 12, 3, 3, MD)
    box(5, 31, 10, 2, 2, W)

    out_path = os.path.join(OUT_DIR, "Tex_Yuzhuling_WispFX.png")
    write_png(out_path, sheet)
    print(f"FX_OK: {os.path.basename(out_path)} ({os.path.getsize(out_path)} B)")


if __name__ == "__main__":
    os.makedirs(OUT_DIR, exist_ok=True)
    os.makedirs(PREVIEW_DIR, exist_ok=True)
    build_palettes()
    build_face_sheet()
    build_wisp_fx()
