#!/usr/bin/env python3
r"""
Generates all Lvdong (绿冻 · 灰泽满粉丝果冻兔子) crisp pixel-art & palette assets (zero PIL dependency):
  1. Three 16x16 pure-color Cake/Dessert Palette PNGs (FilterMode.Point, 0 UV bleed) for opaque Part_CrownCake.obj:
       Tex_Lvdong_EmeraldMint_CakePalette.png     (Default: warm butter tartlet + snow-white cream + crimson cherry)
       Tex_Lvdong_YuzuSoda_CakePalette.png        (Yuzu-lemon soda jelly variant)
       Tex_Lvdong_BerryGelatoBoss_CakePalette.png (1.60x Strawberry/Berry Boss variant)
  2. Three 256x128 RGBA (4x2 = 8 slots, 64x64/cell) Matte No-Highlight FacePlate Atlases
     calibrated 1:1 to Part_FacePlate.obj:
       0: Idle      (Deep forest-emerald vertical-oval dot eyes + pastel pink blush + cute 'w' mouth)
       1: Blink     (Horizontal '— —' blink eyes + blush + 'w' mouth — ref lvdong_03_pixel_sprite.gif)
       2: Happy     (Joyful curved '^ ^' eyes + rosy blush + cheerful 'w' smile — ref lvdong_01)
       3: Surprised (Wide round dot eyes + round 'o' mouth + blush)
       4: Battle    (Determined angled brows + focused dot eyes + puffed battle '^' mouth)
       5: Hurt      (Bold '> <' squeezed eyes + deeper pink blush + wavy pout — pairs with lvdong_05 squash!)
       6: Sleepy    (Cozy curved '- -' snooze lids + soft blush + tiny dot mouth — ref lvdong_11 ZZ)
       7: Excited   (Sparkling happy '^ ^' eyes + joyful open 'D' mouth + bright blush)
  3. One 384x64 RGBA (6x1, 64x64/frame, white-mask tintable) 12 FPS Pixel FX Strip:
       Tex_Lvdong_JellySparkFX.png (bouncy jelly droplets + cute sparkles for JellyJiggle / VictoryCheer!)
"""

import math
import os
import struct
import zlib
import numpy as np

OUT_DIR = r"d:\Unity_ProjectGame\Chu2uDungeon\UnityProject\Assets\_Project\Art\Models\Characters\Lvdong"
PREVIEW_DIR = r"C:\Users\hhh12\.gemini\antigravity\brain\714f1fbc-f0f7-4a32-a491-a47d18bc800a\scratch"

# 16-Color Cake Topper Palette Slot Indices (shared with Tools/process_tripo_lvdong.py):
#   0: CakeBaseMain   (淡黄小蛋糕底托)
#   1: CakeBaseShade  (底托棱影)
#   2: CreamMain      (纯白奶油裱花)
#   3: CreamShade     (奶油柔影)
#   4: CherryMain     (鲜红圆樱桃)
#   5: CherryShade    (樱桃底部暗红)
#   6: CherrySpec     (樱桃高光块)
#   7: StemCocoa      (深棕樱桃梗)
#   8..15: Extra accents
CAKE_PALETTES = {
    "EmeraldMint": [
        (248, 227, 156),  # 0  CakeBaseMain  (#F8E39C warm butter sponge)
        (232, 202, 118),  # 1  CakeBaseShade (#E8CA76)
        (253, 252, 246),  # 2  CreamMain     (#FDFCF6 crisp cream white)
        (233, 239, 242),  # 3  CreamShade    (#E9EFF2 cool milk shadow)
        (236,  48,  70),  # 4  CherryMain    (#EC3046 vivid cherry red)
        (198,  30,  54),  # 5  CherryShade   (#C61E36)
        (255, 168, 182),  # 6  CherrySpec    (#FFA8B6)
        ( 86,  42,  36),  # 7  StemCocoa     (#562A24)
        (106, 224, 142),  # 8  MintAccent
        (255, 246, 212),  # 9  VanillaHi
        (246, 158, 174),  # 10 BlushPink
        (220,  64,  88),  # 11 BerryJam
        ( 64,  34,  30),  # 12 StemDark
        (242, 214, 134),  # 13 CrustWarm
        (255, 255, 255),  # 14 PureWhite
        ( 42, 108,  68),  # 15 DeepLeaf
    ],
    "YuzuSoda": [
        (252, 236, 176),  # 0  CakeBaseMain  (bright lemon-vanilla sponge)
        (236, 210, 136),  # 1  CakeBaseShade
        (255, 254, 248),  # 2  CreamMain     (snow-white cream)
        (236, 242, 236),  # 3  CreamShade
        (242,  58,  68),  # 4  CherryMain    (bright maraschino cherry)
        (206,  36,  48),  # 5  CherryShade
        (255, 182, 186),  # 6  CherrySpec
        ( 92,  48,  34),  # 7  StemCocoa
        (216, 244, 114),  # 8  YuzuAccent
        (255, 250, 224),  # 9  VanillaHi
        (248, 164, 150),  # 10 BlushPeach
        (234, 128,  52),  # 11 CitrusJam
        ( 68,  36,  26),  # 12 StemDark
        (244, 222, 150),  # 13 CrustWarm
        (255, 255, 255),  # 14 PureWhite
        ( 76, 124,  44),  # 15 DeepLeaf
    ],
    "BerryGelatoBoss": [
        (242, 206, 148),  # 0  CakeBaseMain  (rich golden biscuit tartlet)
        (218, 174, 114),  # 1  CakeBaseShade
        (255, 250, 252),  # 2  CreamMain     (milk-white cream)
        (240, 226, 236),  # 3  CreamShade
        (224,  28,  66),  # 4  CherryMain    (deep royal crimson cherry)
        (178,  16,  52),  # 5  CherryShade
        (255, 166, 192),  # 6  CherrySpec
        ( 78,  32,  38),  # 7  StemCocoa
        (252, 126, 162),  # 8  BerryAccent
        (255, 244, 228),  # 9  VanillaHi
        (252, 142, 178),  # 10 BlushRose
        (196,  36,  86),  # 11 BerryJam
        ( 56,  22,  28),  # 12 StemDark
        (228, 188, 128),  # 13 CrustWarm
        (255, 255, 255),  # 14 PureWhite
        (114,  34,  62),  # 15 DeepLeaf
    ],
}

VARIANT_FACE_COLORS = {
    "EmeraldMint": {
        "ink":      ( 20,  90,  52, 255),  # #145A34 deep forest-emerald (NOT pure black!)
        "brow":     ( 26, 108,  62, 255),  # slightly brighter jade brow
        "blush":    (248, 156, 172, 235),  # #F89CAC soft pastel pink-coral blush
        "blush_dp": (244, 124, 148, 248),  # hurt/excited deeper rosy blush
        "tongue":   (238, 104, 128, 255),  # cute berry-pink open mouth interior
        "spark":    (248, 255, 232, 255),  # excited eye tiny pixel accent (only on slot 7)
    },
    "YuzuSoda": {
        "ink":      ( 54,  96,  28, 255),  # #36601C deep olive-lime (NOT pure black!)
        "brow":     ( 68, 114,  34, 255),
        "blush":    (250, 164, 146, 235),  # warm peach blush
        "blush_dp": (244, 130, 114, 248),
        "tongue":   (242, 112, 118, 255),
        "spark":    (255, 254, 230, 255),
    },
    "BerryGelatoBoss": {
        "ink":      (108,  24,  52, 255),  # #6C1834 deep berry-burgundy (NOT pure black!)
        "brow":     (128,  32,  64, 255),
        "blush":    (255, 164, 192, 235),  # bright strawberry-milk blush
        "blush_dp": (248, 122, 164, 248),
        "tongue":   (236,  86, 128, 255),
        "spark":    (255, 246, 250, 255),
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


def build_cake_palettes():
    for variant, colors in CAKE_PALETTES.items():
        img = np.zeros((16, 16, 3), dtype=np.uint8)
        for idx, rgb in enumerate(colors):
            img[:, idx, :] = rgb
        path = os.path.join(OUT_DIR, f"Tex_Lvdong_{variant}_CakePalette.png")
        write_png(path, img)
        print(f"CAKE_PALETTE_OK: {path} ({os.path.getsize(path)} B)")


def alpha_blend(canvas, mask, rgba):
    sa = (rgba[3] / 255.0) * np.clip(mask, 0.0, 1.0)
    da = canvas[:, :, 3]
    out_a = sa + da * (1.0 - sa)
    safe_a = np.maximum(out_a, 1e-6)
    for c in range(3):
        sc = rgba[c] / 255.0
        canvas[:, :, c] = (sc * sa + canvas[:, :, c] * da * (1.0 - sa)) / safe_a
    canvas[:, :, 3] = out_a


def fill_ellipse(canvas, cx, cy, rx, ry, rgba, clip_ymin=None, clip_ymax=None, rot_deg=0.0):
    h, w, _ = canvas.shape
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    dx = xx - cx
    dy = yy - cy
    if abs(rot_deg) > 1e-3:
        a = math.radians(rot_deg)
        ca, sa = math.cos(a), math.sin(a)
        u = dx * ca + dy * sa
        v = -dx * sa + dy * ca
    else:
        u, v = dx, dy
    d = np.sqrt((u / max(1e-3, rx)) ** 2 + (v / max(1e-3, ry)) ** 2)
    m = np.clip((1.0 - d) * min(rx, ry) * 0.75 + 0.5, 0.0, 1.0)
    if clip_ymin is not None:
        m *= np.clip(yy - clip_ymin + 0.5, 0.0, 1.0)
    if clip_ymax is not None:
        m *= np.clip(clip_ymax - yy + 0.5, 0.0, 1.0)
    alpha_blend(canvas, m, rgba)


def fill_capsule(canvas, p0, p1, radius, rgba):
    h, w, _ = canvas.shape
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    ax, ay = p0
    bx, by = p1
    abx, aby = bx - ax, by - ay
    ab2 = abx * abx + aby * aby + 1e-6
    t = np.clip(((xx - ax) * abx + (yy - ay) * aby) / ab2, 0.0, 1.0)
    px = ax + t * abx
    py = ay + t * aby
    dist = np.hypot(xx - px, yy - py)
    m = np.clip(radius - dist + 0.5, 0.0, 1.0)
    alpha_blend(canvas, m, rgba)


def fill_polyline(canvas, pts, radius, rgba):
    for i in range(len(pts) - 1):
        fill_capsule(canvas, pts[i], pts[i + 1], radius, rgba)


def quad_bezier(p0, p1, p2, n=20):
    out = []
    for i in range(n + 1):
        t = i / float(n)
        u = 1.0 - t
        out.append((
            u * u * p0[0] + 2.0 * u * t * p1[0] + t * t * p2[0],
            u * u * p0[1] + 2.0 * u * t * p1[1] + t * t * p2[1],
        ))
    return out


def downsample_4x(hi):
    h, w, _ = hi.shape
    sh, sw = h // 4, w // 4
    prem = hi.copy()
    prem[:, :, :3] *= prem[:, :, 3:4]
    lo = prem.reshape(sh, 4, sw, 4, 4).mean(axis=(1, 3))
    a = lo[:, :, 3]
    rgb = np.where(a[:, :, None] > 1e-4, lo[:, :, :3] / np.maximum(a[:, :, None], 1e-4), 0.0)
    a_u8 = np.clip(np.round(a * 255.0), 0, 255).astype(np.uint8)
    a_u8 = np.where(a_u8 < 48, 0, np.where(a_u8 > 205, 255, a_u8))
    rgb_u8 = np.clip(np.round(rgb * 255.0), 0, 255).astype(np.uint8)
    return np.dstack([rgb_u8, a_u8])


def draw_w_mouth(c, cx, my, width, depth, rad, col):
    left = quad_bezier((cx - width, my - depth * 0.25), (cx - width * 0.52, my + depth), (cx, my - depth * 0.10))
    right = quad_bezier((cx, my - depth * 0.10), (cx + width * 0.52, my + depth), (cx + width, my - depth * 0.25))
    fill_polyline(c, left, rad, col)
    fill_polyline(c, right, rad, col)


def render_face_cell(expr_idx, fc):
    """
    Renders a single 256x256 supersampled expression cell calibrated 1:1 to Lvdong Part_FacePlate.obj:
      - Aspect ratio ~1.45:1 (wide cute bunny cheeks!)
      - Eyes at x = 76 / 180, y = 114
      - Cheek blushes at x = 42 / 214, y = 166
      - Mouth centered at x = 128, y = 158
    """
    c = np.zeros((256, 256, 4), dtype=np.float32)
    ex_l, ex_r = 76.0, 180.0
    ey = 112.0
    bl_l, bl_r = 42.0, 214.0
    bl_y = 166.0
    cx, my = 128.0, 160.0

    INK = fc["ink"]
    BROW = fc["brow"]
    BLUSH = fc["blush"]
    BLUSH_DP = fc["blush_dp"]
    TONGUE = fc["tongue"]
    SPARK = fc["spark"]

    if expr_idx == 0:
        # 0: Idle — Official iconic Lvdong vertical-oval deep emerald dot eyes + pastel pink blush + cute 'w' mouth!
        fill_ellipse(c, bl_l, bl_y, 26, 17, BLUSH)
        fill_ellipse(c, bl_r, bl_y, 26, 17, BLUSH)
        fill_ellipse(c, ex_l, ey, 14, 24, INK)
        fill_ellipse(c, ex_r, ey, 14, 24, INK)
        draw_w_mouth(c, cx, my, 28, 18, 6.2, INK)

    elif expr_idx == 1:
        # 1: Blink — Clean horizontal '— —' closed-eye blink (ref lvdong_03_pixel_sprite.gif!)
        fill_ellipse(c, bl_l, bl_y, 24, 15, BLUSH)
        fill_ellipse(c, bl_r, bl_y, 24, 15, BLUSH)
        fill_capsule(c, (ex_l - 18, ey + 2), (ex_l + 18, ey + 2), 6.5, INK)
        fill_capsule(c, (ex_r - 18, ey + 2), (ex_r + 18, ey + 2), 6.5, INK)
        draw_w_mouth(c, cx, my, 28, 17, 6.0, INK)

    elif expr_idx == 2:
        # 2: Happy — Joyful '^ ^' curved smiling eyes + bright blush + happy 'w' smile!
        fill_ellipse(c, bl_l, bl_y, 29, 18, BLUSH_DP)
        fill_ellipse(c, bl_r, bl_y, 29, 18, BLUSH_DP)
        arc_l = quad_bezier((ex_l - 21, ey + 10), (ex_l, ey - 24), (ex_l + 21, ey + 10))
        arc_r = quad_bezier((ex_r - 21, ey + 10), (ex_r, ey - 24), (ex_r + 21, ey + 10))
        fill_polyline(c, arc_l, 7.5, INK)
        fill_polyline(c, arc_r, 7.5, INK)
        draw_w_mouth(c, cx, my - 2, 32, 22, 6.5, INK)

    elif expr_idx == 3:
        # 3: Surprised — Wide alert round dot eyes + cute open 'o' mouth!
        fill_ellipse(c, bl_l, bl_y, 24, 15, BLUSH)
        fill_ellipse(c, bl_r, bl_y, 24, 15, BLUSH)
        fill_ellipse(c, ex_l, ey - 2, 16, 22, INK)
        fill_ellipse(c, ex_r, ey - 2, 16, 22, INK)
        fill_ellipse(c, cx, my + 2, 18, 20, INK)
        fill_ellipse(c, cx, my + 5, 11, 12, TONGUE)

    elif expr_idx == 4:
        # 4: Battle — Bold determined inward-angled eyebrows + focused dot eyes + puffed '^' battle mouth!
        fill_ellipse(c, bl_l, bl_y, 24, 14, BLUSH)
        fill_ellipse(c, bl_r, bl_y, 24, 14, BLUSH)
        fill_ellipse(c, ex_l, ey + 4, 15, 20, INK)
        fill_ellipse(c, ex_r, ey + 4, 15, 20, INK)
        fill_capsule(c, (ex_l - 20, ey - 26), (ex_l + 18, ey - 10), 7.5, BROW)
        fill_capsule(c, (ex_r - 18, ey - 10), (ex_r + 20, ey - 26), 7.5, BROW)
        fill_polyline(c, [(cx - 22, my + 12), (cx, my - 10), (cx + 22, my + 12)], 6.5, INK)

    elif expr_idx == 5:
        # 5: Hurt — Bold '> <' squeezed eyes + deeper pink blush + wavy pout (pairs with lvdong_05 squash!)
        fill_ellipse(c, bl_l, bl_y, 30, 19, BLUSH_DP)
        fill_ellipse(c, bl_r, bl_y, 30, 19, BLUSH_DP)
        fill_polyline(c, [(ex_l - 18, ey - 16), (ex_l + 14, ey + 2), (ex_l - 18, ey + 20)], 7.5, INK)
        fill_polyline(c, [(ex_r + 18, ey - 16), (ex_r - 14, ey + 2), (ex_r + 18, ey + 20)], 7.5, INK)
        pout = quad_bezier((cx - 26, my + 10), (cx, my - 18), (cx + 26, my + 10))
        fill_polyline(c, pout, 6.5, INK)

    elif expr_idx == 6:
        # 6: Sleepy — Cozy relaxed drooping closed eyes + soft blush + tiny dot mouth (ref lvdong_11 ZZ!)
        fill_ellipse(c, bl_l, bl_y, 25, 16, BLUSH)
        fill_ellipse(c, bl_r, bl_y, 25, 16, BLUSH)
        sl_l = quad_bezier((ex_l - 20, ey - 2), (ex_l, ey + 16), (ex_l + 20, ey - 2))
        sl_r = quad_bezier((ex_r - 20, ey - 2), (ex_r, ey + 16), (ex_r + 20, ey - 2))
        fill_polyline(c, sl_l, 7.0, INK)
        fill_polyline(c, sl_r, 7.0, INK)
        fill_ellipse(c, cx, my + 4, 9, 9, INK)

    elif expr_idx == 7:
        # 7: Excited — Bright joyful eyes with cute pixel glint + big happy open 'D' smile!
        fill_ellipse(c, bl_l, bl_y, 30, 19, BLUSH_DP)
        fill_ellipse(c, bl_r, bl_y, 30, 19, BLUSH_DP)
        fill_ellipse(c, ex_l, ey - 2, 16, 25, INK)
        fill_ellipse(c, ex_r, ey - 2, 16, 25, INK)
        fill_ellipse(c, ex_l - 4, ey - 10, 5.5, 6.5, SPARK)
        fill_ellipse(c, ex_r - 4, ey - 10, 5.5, 6.5, SPARK)
        # Happy open D mouth
        fill_ellipse(c, cx, my - 4, 28, 28, INK, clip_ymin=my - 6)
        fill_ellipse(c, cx, my + 4, 19, 17, TONGUE, clip_ymin=my)
        fill_capsule(c, (cx - 28, my - 6), (cx + 28, my - 6), 5.5, INK)

    return downsample_4x(c)


def build_face_sheets():
    for variant, fc in VARIANT_FACE_COLORS.items():
        atlas = np.zeros((128, 256, 4), dtype=np.uint8)
        for idx in range(8):
            cell = render_face_cell(idx, fc)
            col = idx % 4
            row = idx // 4
            atlas[row * 64:(row + 1) * 64, col * 64:(col + 1) * 64] = cell
        out_path = os.path.join(OUT_DIR, f"Tex_Face_Lvdong_{variant}_Sheet.png")
        write_png(out_path, atlas)
        print(f"FACE_ATLAS_OK: {out_path} ({os.path.getsize(out_path)} B)")

        if variant == "EmeraldMint":
            bg = np.array([90, 218, 134], dtype=np.float32)
            a = atlas[:, :, 3:4].astype(np.float32) / 255.0
            comp = atlas[:, :, :3].astype(np.float32) * a + bg[None, None, :] * (1.0 - a)
            comp_u8 = np.clip(np.round(comp), 0, 255).astype(np.uint8)
            up = np.repeat(np.repeat(comp_u8, 4, axis=0), 4, axis=1)
            for gx in (256, 512, 768):
                up[:, gx:gx + 2] = (40, 96, 62)
            up[256:258, :] = (40, 96, 62)
            write_png(os.path.join(PREVIEW_DIR, "Preview_Lvdong_FaceAtlas_4x.png"), up)


def build_jelly_spark_fx():
    """
    Crisp 6-frame 12 FPS pixel-art FX strip (384x64 RGBA, 64x64/frame, white-mask tintable):
      - Bouncy jelly droplets + twin 4-point sparkles + joyful bounce arc popping above the cherry!
    """
    sheet = np.zeros((64, 64 * 6, 4), dtype=np.uint8)
    W  = (255, 255, 255, 255)
    HI = (232, 255, 238, 240)
    MD = (196, 255, 214, 195)

    def box(f, x0, y0, w, h, col):
        bx0 = max(0, int(x0))
        by0 = max(0, int(y0))
        bx1 = min(64, int(x0 + w))
        by1 = min(64, int(y0 + h))
        if bx1 > bx0 and by1 > by0:
            sheet[by0:by1, f * 64 + bx0:f * 64 + bx1] = col

    def draw_star(f, cx, cy, arm, col):
        box(f, cx - 1, cy - 1, 2, 2, W)
        box(f, cx - arm, cy - 1, arm * 2, 2, col)
        box(f, cx - 1, cy - arm, 2, arm * 2, col)

    def draw_drop(f, cx, cy, col):
        box(f, cx - 2, cy - 2, 4, 4, col)
        box(f, cx - 1, cy - 4, 2, 2, W)

    # Frame 0: Small bounce pops near left/right above cherry
    draw_drop(0, 20, 48, HI)
    draw_drop(0, 44, 48, HI)
    draw_star(0, 32, 42, 3, W)

    # Frame 1: Rising droplets + expanding center sparkle
    draw_drop(1, 14, 38, W)
    draw_drop(1, 50, 38, W)
    draw_star(1, 32, 30, 5, W)
    box(1, 24, 46, 4, 2, HI)
    box(1, 36, 46, 4, 2, HI)

    # Frame 2: Peak cheerful jelly pop (twin stars + wide droplets!)
    draw_star(2, 16, 26, 5, W)
    draw_star(2, 48, 26, 5, W)
    draw_drop(2, 32, 18, W)
    draw_drop(2, 10, 40, HI)
    draw_drop(2, 54, 40, HI)

    # Frame 3: Floating shimmer burst
    draw_star(3, 14, 20, 6, W)
    draw_star(3, 50, 20, 6, W)
    draw_star(3, 32, 14, 4, HI)
    box(3, 22, 32, 3, 3, HI)
    box(3, 39, 32, 3, 3, HI)

    # Frame 4: Gentle drift outward & shrink
    draw_star(4, 12, 16, 4, HI)
    draw_star(4, 52, 16, 4, HI)
    draw_drop(4, 32, 12, HI)
    box(4, 20, 28, 2, 2, MD)
    box(4, 42, 28, 2, 2, MD)

    # Frame 5: Delicate fading sparkle dots
    box(5, 11, 14, 3, 3, MD)
    box(5, 50, 14, 3, 3, MD)
    box(5, 31, 10, 2, 2, MD)

    out_path = os.path.join(OUT_DIR, "Tex_Lvdong_JellySparkFX.png")
    write_png(out_path, sheet)
    print(f"JELLY_FX_OK: {out_path} ({os.path.getsize(out_path)} B)")


if __name__ == "__main__":
    os.makedirs(OUT_DIR, exist_ok=True)
    os.makedirs(PREVIEW_DIR, exist_ok=True)
    build_cake_palettes()
    build_face_sheets()
    build_jelly_spark_fx()
