#!/usr/bin/env python3
r"""
Generates all Manqu (满区 · 灰泽满标志性奶油分节蛆粉丝) crisp 16-color palettes,
8-expression FacePlate atlases (featuring manqu_07 bright upper-crescent eye highlights
& cute closed default mouth, plus manqu_01 open 'D' laugh & manqu_08 cry/smug memes),
and 2 signature 12 FPS pixel-art FX strips:
  1. Four 16x16 pure-color Palette PNGs (FilterMode.Point, zero UV bleed):
       Tex_Manqu_Standard_Palette.png   (Official silver-grey hair + warm cream grub + crimson twin cherries + pale mint accent)
       Tex_Manqu_MintCream_Palette.png  (Fresh pastel mint-cream grub + cool silver hair + bright cherry)
       Tex_Manqu_ShadowInk_Palette.png  (Abyssal slate hair + lavender-grey grub enemy variant)
       Tex_Manqu_CherryBoss_Palette.png (Rich vanilla-cream grub + ruby-red twin cherries for Giant/Boss)
  2. Four 256x128 RGBA (4x2 = 8 slots, 64x64/cell) FacePlate Atlases
     calibrated 1:1 to SharedHead/Part_FacePlate.obj (1.35:1 aspect):
       0: Idle     (manqu_07 signature: giant navy-slate oval eyes WITH bright sky-blue upper crescent highlight + peach blush + sweet CLOSED tiny smile mouth!)
       1: Blink    (Single-slot crisp closed-eye blink arcs + tiny closed smile + blush)
       2: HappyD   (manqu_01 signature: bright highlighted eyes + classic joyful wide open 'D' laughing mouth + rosy blush!)
       3: HappyXD  (hazel_chibi_expr_02: bold '> <' happy eyes + playful open tongue grin!)
       4: Shock    (hazel_chibi_expr_03: wide round 'O O' shocked eyes + wavy panic mouth!)
       5: Cry      (manqu_08 "我哭了": watery wide eyes + bright cyan streaming tears + quivering tiny pout!)
       6: Smug     (manqu_08 "我装的": half-lidded teasing eyes + cheeky pink tongue-out grin — doubles as Battle!)
       7: Sleepy   (Cozy droopy snooze eyes + tiny relaxed mouth + warm blush!)
  3. Two 384x64 RGBA (6x1, 64x64/frame, white-mask tintable) 12 FPS Pixel FX Strips:
       Tex_Manqu_WiggleSparkleFX.png (playful pixel sparkles + mini hearts for crawl/sway/cheer)
       Tex_Manqu_CryTearsFX.png      (comic flying pixel teardrops + exclamation puffs for hurt/cry)
"""

import math
import os
import struct
import zlib
import numpy as np

OUT_DIR = r"d:\Unity_ProjectGame\Chu2uDungeon\UnityProject\Assets\_Project\Art\Models\Characters\Manqu"
PREVIEW_DIR = r"C:\Users\hhh12\.gemini\antigravity\brain\cb246d3d-b133-4e27-a449-d2379fc9d17e\scratch"

# 16-Color Variant Palettes (indices 0..15 mapped to U = (idx + 0.5) / 16.0)
VARIANT_PALETTES = {
    "Standard": [
        (242, 204, 188),  # 0  SkinBase (#F2CCBC warm rosy-peach clay skin matching manqu_07!)
        (218, 172, 154),  # 1  SkinShade (warm under-chin & cheek shadow)
        (148, 150, 158),  # 2  HairMain (#94969E true medium ash-grey — NOT washed-out bright white!)
        (166, 168, 176),  # 3  HairLight (soft ash-grey crown)
        (114, 116, 126),  # 4  HairShade (deep cool ash-slate underside & inner hair)
        (152, 218, 188),  # 5  MintStreak (pale mint inner ponytail highlight)
        (114, 198, 164),  # 6  MintRibbon (mint ponytail tie)
        (216,  52,  70),  # 7  CherryRed (#D83446 bright crimson twin cherries)
        (164,  30,  50),  # 8  CherryDeep
        (246, 240, 228),  # 9  CreamBody (#F6F0E4 plump creamy-white grub segment)
        (218, 206, 188),  # 10 CreamRingShade (clean inter-segment groove tint)
        (252, 248, 239),  # 11 CreamBelly (bright top/nubs highlight)
        (234, 222, 204),  # 12 CreamTailTip (warm tail taper)
        (230, 180, 164),  # 13 AccentEar
        (232, 126, 132),  # 14 AccentWarm
        ( 52,  56,  68),  # 15 AccentDark
    ],
    "MintCream": [
        (244, 208, 194),  # 0  SkinBase
        (220, 178, 162),  # 1  SkinShade
        (160, 170, 174),  # 2  HairMain (cool ash-mint silver hair)
        (180, 190, 194),  # 3  HairLight
        (124, 136, 142),  # 4  HairShade
        (128, 222, 182),  # 5  MintStreak (vivid mint highlight)
        ( 92, 198, 158),  # 6  MintRibbon
        (230,  72,  88),  # 7  CherryRed (bright coral-cherry)
        (180,  44,  62),  # 8  CherryDeep
        (234, 246, 238),  # 9  CreamBody (pastel mint-cream grub!)
        (196, 220, 206),  # 10 CreamRingShade
        (244, 252, 246),  # 11 CreamBelly
        (216, 236, 224),  # 12 CreamTailTip
        (232, 184, 170),  # 13 AccentEar
        (240, 140, 146),  # 14 AccentWarm
        ( 50,  68,  72),  # 15 AccentDark
    ],
    "ShadowInk": [
        (232, 204, 204),  # 0  SkinBase (cool rosy porcelain)
        (206, 172, 176),  # 1  SkinShade
        ( 88,  94, 114),  # 2  HairMain (deep abyssal slate-indigo hair)
        (112, 118, 140),  # 3  HairLight
        ( 62,  68,  86),  # 4  HairShade
        (124, 194, 190),  # 5  MintStreak (cool cyan-mint streak)
        ( 90, 156, 164),  # 6  MintRibbon
        (196,  54,  94),  # 7  CherryRed (berry magenta cherries)
        (144,  32,  68),  # 8  CherryDeep
        (214, 218, 232),  # 9  CreamBody (cool lavender-slate grub)
        (180, 184, 204),  # 10 CreamRingShade
        (228, 232, 244),  # 11 CreamBelly
        (196, 200, 218),  # 12 CreamTailTip
        (214, 174, 182),  # 13 AccentEar
        (206, 108, 140),  # 14 AccentWarm
        ( 36,  38,  54),  # 15 AccentDark
    ],
    "CherryBoss": [
        (244, 204, 188),  # 0  SkinBase
        (218, 170, 152),  # 1  SkinShade
        (154, 156, 166),  # 2  HairMain (true ash-grey boss hair!)
        (174, 176, 186),  # 3  HairLight
        (118, 120, 132),  # 4  HairShade
        (150, 224, 188),  # 5  MintStreak
        (244, 202, 110),  # 6  MintRibbon (golden-ribbon boss accent!)
        (226,  36,  58),  # 7  CherryRed (bold ruby cherries)
        (168,  18,  40),  # 8  CherryDeep
        (252, 244, 224),  # 9  CreamBody (rich warm vanilla custard!)
        (224, 208, 178),  # 10 CreamRingShade
        (255, 250, 236),  # 11 CreamBelly
        (238, 224, 196),  # 12 CreamTailTip
        (230, 178, 162),  # 13 AccentEar
        (236, 118, 126),  # 14 AccentWarm
        ( 52,  48,  62),  # 15 AccentDark
    ],
}

VARIANT_FACE_COLORS = {
    "Standard": {
        "ink":      ( 40,  36,  48, 255),  # warm dark charcoal-plum lash/line
        "iris_dk":  ( 42,  52,  76, 255),  # rich deep slate-navy iris body (manqu_07!)
        "iris_md":  ( 60,  78, 106, 255),  # soft mid slate-blue lower iris depth
        "eye_hi":   (126, 158, 186, 255),  # restrained muted sky-slate upper crescent (NEVER glaring white!)
        "eye_hi2":  (154, 186, 212, 255),  # soft pastel sky-blue peak
        "white":    (238, 244, 250, 255),  # soft pearl white for Shock/Cry
        "mouth":    (102,  60,  64, 255),  # warm brown-rose mouth line
        "tongue":   (232, 124, 122, 255),  # warm coral-salmon open mouth / tongue
        "blush":    (236, 146, 136, 240),  # rich warm coral-peach cheek blush over rosy skin!
        "blush_dp": (232, 118, 114, 250),  # deeper excited/crying blush
        "tear":     (128, 204, 246, 245),  # bright cyan streaming tears (manqu_08!)
        "tear_hi":  (204, 238, 252, 255),  # soft tear highlight
        "brow":     ( 48,  32,  34, 255),  # warm dark espresso-brown droopy outer-corner eyelid arc (exact manqu_07!)
    },
    "MintCream": {
        "ink":      ( 38,  44,  52, 255),
        "iris_dk":  ( 40,  66,  80, 255),
        "iris_md":  ( 60, 102, 118, 255),
        "eye_hi":   (120, 172, 182, 255),
        "eye_hi2":  (150, 200, 208, 255),
        "white":    (238, 246, 248, 255),
        "mouth":    ( 98,  62,  66, 255),
        "tongue":   (234, 128, 130, 255),
        "blush":    (238, 150, 142, 240),
        "blush_dp": (234, 120, 120, 250),
        "tear":     (124, 208, 244, 245),
        "tear_hi":  (204, 240, 252, 255),
        "brow":     ( 46,  38,  42, 255),
    },
    "ShadowInk": {
        "ink":      ( 28,  28,  42, 255),
        "iris_dk":  ( 50,  46,  84, 255),
        "iris_md":  ( 78,  72, 120, 255),
        "eye_hi":   (134, 142, 194, 255),
        "eye_hi2":  (162, 170, 218, 255),
        "white":    (234, 236, 248, 255),
        "mouth":    ( 92,  58,  74, 255),
        "tongue":   (220, 114, 142, 255),
        "blush":    (212, 132, 158, 228),
        "blush_dp": (214, 104, 142, 248),
        "tear":     (138, 196, 248, 245),
        "tear_hi":  (208, 236, 252, 255),
        "brow":     ( 34,  28,  44, 255),
    },
    "CherryBoss": {
        "ink":      ( 40,  34,  46, 255),
        "iris_dk":  ( 42,  52,  78, 255),
        "iris_md":  ( 64,  84, 114, 255),
        "eye_hi":   (128, 160, 188, 255),
        "eye_hi2":  (156, 188, 214, 255),
        "white":    (242, 244, 250, 255),
        "mouth":    (106,  56,  64, 255),
        "tongue":   (236, 116, 120, 255),
        "blush":    (238, 142, 134, 245),
        "blush_dp": (234, 114, 112, 252),
        "tear":     (128, 204, 246, 245),
        "tear_hi":  (206, 238, 252, 255),
        "brow":     ( 48,  30,  34, 255),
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
        out = os.path.join(OUT_DIR, f"Tex_Manqu_{name}_Palette.png")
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
    """Exact 4x4 box-filter downsampler (256x256 -> 64x64) with crisp pixel alpha cleanup."""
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


def draw_droopy_manqu_brow(buf, ex, ey, pal, style="droopy", side=0):
    """
    Draws the authentic manqu_07 / manqu_01 DROOPY OUTER-CORNER arc (耷拉眼角 ╭ ╮!):
      - Starts high & gentle near the top-inner edge of the eye (NEVER arching down on the inside!)
      - Sweeps outward over the upper-outer socket with a soft skin gap above the iris
      - Droops gracefully DOWN along the outer corner of the eye (side=-1 left, side=+1 right)!
    """
    brow = pal["brow"]
    if style == "droopy":
        # Exact manqu_07 ╭ / ╮ droopy outer-corner eye-socket frame (diagonal flare, crisp at 53 px/m!)
        p0 = (ex - side * 12.0, ey - 70.0)
        p1 = (ex + side * 26.0, ey - 68.0)
        p2 = (ex + side * 48.0, ey - 20.0)
        arc = quad_bezier(p0, p1, p2, n=24)
        draw_thick_polyline(buf, arc, 11.0, brow)
    elif style == "happy":
        # Slightly lifted cheerful droopy arc (manqu_01 'D' laugh!)
        p0 = (ex - side * 12.0, ey - 74.0)
        p1 = (ex + side * 27.0, ey - 72.0)
        p2 = (ex + side * 48.0, ey - 24.0)
        arc = quad_bezier(p0, p1, p2, n=24)
        draw_thick_polyline(buf, arc, 11.0, brow)
    elif style == "blink":
        # Gentle relaxed droopy upper brow matching Idle seamlessly
        p0 = (ex - side * 12.0, ey - 62.0)
        p1 = (ex + side * 24.0, ey - 60.0)
        p2 = (ex + side * 45.0, ey - 20.0)
        arc = quad_bezier(p0, p1, p2, n=20)
        draw_thick_polyline(buf, arc, 10.2, brow)
    elif style == "shock":
        # High surprised rounded outer-droopy arc
        p0 = (ex - side * 10.0, ey - 78.0)
        p1 = (ex + side * 26.0, ey - 76.0)
        p2 = (ex + side * 47.0, ey - 28.0)
        arc = quad_bezier(p0, p1, p2, n=22)
        draw_thick_polyline(buf, arc, 10.8, brow)
    elif style == "worried":
        # Droopy worried brow (inner raised, outer sloping lower — manqu_08 Cry!)
        p0 = (ex - side * 16.0, ey - 76.0)
        p1 = (ex + side * 25.0, ey - 62.0)
        p2 = (ex + side * 46.0, ey - 24.0)
        arc = quad_bezier(p0, p1, p2, n=20)
        draw_thick_polyline(buf, arc, 11.0, brow)
    elif style == "smug":
        # Cool teasing slightly angled brow above half-lidded eye
        p0 = (ex - side * 16.0, ey - 50.0)
        p1 = (ex + side * 18.0, ey - 58.0)
        p2 = (ex + side * 40.0, ey - 48.0)
        arc = quad_bezier(p0, p1, p2, n=18)
        draw_thick_polyline(buf, arc, 10.5, brow)
    elif style == "sleepy":
        # Soft cozy lowered droopy arc
        p0 = (ex - side * 12.0, ey - 54.0)
        p1 = (ex + side * 24.0, ey - 52.0)
        p2 = (ex + side * 44.0, ey - 16.0)
        arc = quad_bezier(p0, p1, p2, n=18)
        draw_thick_polyline(buf, arc, 10.0, brow)


def draw_manqu_big_eye(buf, ex, ey, pal, scale=1.0, side=0):
    """
    Draws the iconic manqu_07 wide-set soulful dark slate-navy oval eye calibrated
    specifically for 53 px/m (~4x5 screen pixels/eye):
      - Clean pure oval eye with ZERO heavy brow glued onto it (droopy ╭ ╮ outer lid wraps cleanly outside!)
      - Dominant (~76%) deep rich slate-navy oval body + restrained muted pastel sky-blue upper sheen.
    """
    ink = pal["ink"]
    iris_dk = pal["iris_dk"]
    iris_md = pal["iris_md"]
    eye_hi = pal["eye_hi"]
    eye_hi2 = pal["eye_hi2"]

    rx = 27.0 * scale
    ry = 44.0 * scale
    draw_ellipse(buf, ex, ey, rx + 2.2, ry + 2.4, ink, soft=1.2)
    draw_ellipse(buf, ex, ey, rx, ry, iris_dk, soft=1.2)
    draw_ellipse(buf, ex, ey + 11.0 * scale, rx * 0.72, ry * 0.50, iris_md, soft=2.0)

    # Restrained muted pastel sky-blue upper sheen (~22% area, NEVER glaring white!)
    h, w, _ = buf.shape
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    in_iris = (((xx - ex) / (rx * 0.84)) ** 2 + ((yy - ey) / (ry * 0.84)) ** 2) <= 1.0
    hi_d = np.sqrt(((xx - ex) / (rx * 0.56)) ** 2 + ((yy - (ey - 18.0 * scale)) / (ry * 0.27)) ** 2)
    hi_mask = np.clip((1.0 - hi_d) * 10.0 + 0.5, 0.0, 1.0) * in_iris.astype(np.float32)
    blend_rgba(buf, hi_mask, eye_hi)
    hi2_d = np.sqrt(((xx - ex) / (rx * 0.32)) ** 2 + ((yy - (ey - 20.0 * scale)) / (ry * 0.15)) ** 2)
    hi2_mask = np.clip((1.0 - hi2_d) * 8.0 + 0.5, 0.0, 1.0) * in_iris.astype(np.float32)
    blend_rgba(buf, hi2_mask, eye_hi2)


def build_expression_cell(idx, pal):
    """Renders 1 supersampled 256x256 expression cell (UV aspect 1.35:1 compensated!)."""
    buf = np.zeros((256, 256, 4), dtype=np.float32)
    ink      = pal["ink"]
    iris_dk  = pal["iris_dk"]
    iris_md  = pal["iris_md"]
    eye_hi   = pal["eye_hi"]
    white    = pal["white"]
    mouth    = pal["mouth"]
    tongue   = pal["tongue"]
    blush    = pal["blush"]
    blush_dp = pal["blush_dp"]
    tear     = pal["tear"]
    tear_hi  = pal["tear_hi"]

    # Exact manqu_07 1 : 1.37 : 1 wide-set eye ratio + generous outer margin for ╭ ╮ droopy eye-corner arcs!
    cx = 128.0
    ex_l, ex_r = 64.0, 192.0
    ey = 144.0
    my = 198.0
    bx_l, bx_r = 40.0, 216.0
    by = 204.0

    if idx == 0:
        # 0: Idle (manqu_07 signature! Droopy ╭ ╮ outer-corner arcs + wide-set clean oval eyes + tiny CLOSED smile!)
        draw_ellipse(buf, bx_l, by, 24.0, 15.0, blush, soft=2.5)
        draw_ellipse(buf, bx_r, by, 24.0, 15.0, blush, soft=2.5)
        draw_manqu_big_eye(buf, ex_l, ey, pal, scale=1.0, side=-1)
        draw_manqu_big_eye(buf, ex_r, ey, pal, scale=1.0, side=+1)
        draw_droopy_manqu_brow(buf, ex_l, ey, pal, style="droopy", side=-1)
        draw_droopy_manqu_brow(buf, ex_r, ey, pal, style="droopy", side=+1)
        smile = quad_bezier((cx - 15.0, my - 2.0), (cx, my + 11.0), (cx + 15.0, my - 2.0), n=18)
        draw_thick_polyline(buf, smile, 5.6, mouth)

    elif idx == 1:
        # 1: Blink (Single-slot crisp closed-eye blink arcs + matching droopy arcs + tiny closed smile)
        draw_ellipse(buf, bx_l, by, 24.0, 15.0, blush, soft=2.5)
        draw_ellipse(buf, bx_r, by, 24.0, 15.0, blush, soft=2.5)
        for ex in (ex_l, ex_r):
            arc = quad_bezier((ex - 23.0, ey + 6.0), (ex, ey + 24.0), (ex + 23.0, ey + 6.0))
            draw_thick_polyline(buf, arc, 8.8, ink)
        draw_droopy_manqu_brow(buf, ex_l, ey, pal, style="blink", side=-1)
        draw_droopy_manqu_brow(buf, ex_r, ey, pal, style="blink", side=+1)
        smile = quad_bezier((cx - 15.0, my - 2.0), (cx, my + 11.0), (cx + 15.0, my - 2.0), n=18)
        draw_thick_polyline(buf, smile, 5.6, mouth)

    elif idx == 2:
        # 2: HappyD (manqu_01 classic joyful wide open 'D' laughing mouth + droopy outer-corner arcs!)
        draw_ellipse(buf, bx_l, by + 2, 26.0, 16.0, blush_dp, soft=2.5)
        draw_ellipse(buf, bx_r, by + 2, 26.0, 16.0, blush_dp, soft=2.5)
        draw_manqu_big_eye(buf, ex_l, ey - 2.0, pal, scale=1.0, side=-1)
        draw_manqu_big_eye(buf, ex_r, ey - 2.0, pal, scale=1.0, side=+1)
        draw_droopy_manqu_brow(buf, ex_l, ey, pal, style="happy", side=-1)
        draw_droopy_manqu_brow(buf, ex_r, ey, pal, style="happy", side=+1)
        h, w, _ = buf.shape
        yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
        mw, mh = 32.0, 38.0
        m_top = my - 16.0
        in_outer = (yy >= m_top - 5.0) & (((xx - cx) / (mw + 5.5)) ** 2 + ((yy - m_top) / (mh + 6.5)) ** 2 <= 1.0)
        in_inner = (yy >= m_top + 3.0) & (((xx - cx) / (mw - 2.0)) ** 2 + ((yy - m_top) / (mh - 3.0)) ** 2 <= 1.0)
        blend_rgba(buf, in_outer.astype(np.float32), mouth)
        blend_rgba(buf, in_inner.astype(np.float32), tongue)
        draw_thick_polyline(buf, [(cx - mw - 2.0, m_top), (cx + mw + 2.0, m_top)], 5.5, mouth)

    elif idx == 3:
        # 3: HappyXD (hazel_chibi_expr_02 iconic '> <' squeezed happy eyes + cheerful droopy arcs + tongue grin!)
        draw_ellipse(buf, bx_l, by + 2, 26.0, 16.0, blush_dp, soft=2.5)
        draw_ellipse(buf, bx_r, by + 2, 26.0, 16.0, blush_dp, soft=2.5)
        draw_thick_polyline(buf, [(ex_l - 22, ey - 20), (ex_l + 20, ey + 2), (ex_l - 22, ey + 24)], 10.2, ink)
        draw_thick_polyline(buf, [(ex_r + 22, ey - 20), (ex_r - 20, ey + 2), (ex_r + 22, ey + 24)], 10.2, ink)
        draw_droopy_manqu_brow(buf, ex_l, ey, pal, style="happy", side=-1)
        draw_droopy_manqu_brow(buf, ex_r, ey, pal, style="happy", side=+1)
        draw_ellipse(buf, cx, my + 10.0, 17.0, 21.0, mouth)
        draw_ellipse(buf, cx, my + 11.0, 12.0, 15.5, tongue)
        l_w = quad_bezier((cx - 24, my - 6), (cx - 12, my + 10), (cx, my - 2))
        r_w = quad_bezier((cx, my - 2), (cx + 12, my + 10), (cx + 24, my - 6))
        draw_thick_polyline(buf, l_w, 6.0, mouth)
        draw_thick_polyline(buf, r_w, 6.0, mouth)

    elif idx == 4:
        # 4: Shock (hazel_chibi_expr_03 wide round shocked white 'O O' eyes + high outer-droopy arcs!)
        draw_ellipse(buf, bx_l, by + 4, 22.0, 14.0, blush, soft=2.5)
        draw_ellipse(buf, bx_r, by + 4, 22.0, 14.0, blush, soft=2.5)
        for ex in (ex_l, ex_r):
            draw_ellipse(buf, ex, ey + 2.0, 26.0, 36.0, ink)
            draw_ellipse(buf, ex, ey + 2.0, 18.0, 25.0, white)
        draw_droopy_manqu_brow(buf, ex_l, ey, pal, style="shock", side=-1)
        draw_droopy_manqu_brow(buf, ex_r, ey, pal, style="shock", side=+1)
        h, w, _ = buf.shape
        yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
        in_m = (yy >= my - 12.0) & (((xx - cx) / 24.0) ** 2 + ((yy - (my + 8.0)) / 26.0) ** 2 <= 1.0)
        blend_rgba(buf, in_m.astype(np.float32), mouth)
        in_mi = (yy >= my - 4.0) & (((xx - cx) / 16.0) ** 2 + ((yy - (my + 10.0)) / 18.0) ** 2 <= 1.0)
        blend_rgba(buf, in_mi.astype(np.float32), tongue)

    elif idx == 5:
        # 5: Cry (manqu_08 "我哭了" watery wide-set eyes + streaming cyan tears + worried droopy brows!)
        h, w, _ = buf.shape
        yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
        for ex in (ex_l, ex_r):
            stream = (np.abs(xx - ex) <= 21.0) & (yy >= ey + 14.0) & (yy <= 246.0)
            blend_rgba(buf, stream.astype(np.float32), tear)
            hi_line = (np.abs(xx - (ex - 6.0)) <= 5.0) & (yy >= ey + 24.0) & (yy <= 236.0)
            blend_rgba(buf, hi_line.astype(np.float32), tear_hi)
        draw_ellipse(buf, bx_l, by + 4, 24.0, 14.0, blush_dp, soft=2.5)
        draw_ellipse(buf, bx_r, by + 4, 24.0, 14.0, blush_dp, soft=2.5)
        for ex in (ex_l, ex_r):
            draw_ellipse(buf, ex, ey + 4.0, 27.0, 32.0, ink)
            draw_ellipse(buf, ex, ey + 2.0, 19.0, 21.0, white)
            draw_ellipse(buf, ex, ey + 14.0, 10.0, 8.5, eye_hi)
        draw_droopy_manqu_brow(buf, ex_l, ey, pal, style="worried", side=-1)
        draw_droopy_manqu_brow(buf, ex_r, ey, pal, style="worried", side=+1)
        pout = quad_bezier((cx - 15.0, my + 8.0), (cx, my - 9.0), (cx + 15.0, my + 8.0))
        draw_thick_polyline(buf, pout, 6.4, mouth)

    elif idx == 6:
        # 6: Smug (manqu_08 "我装的" half-lidded teasing eyes + teasing brows + cheeky tongue!)
        draw_ellipse(buf, bx_l, by + 2, 22.0, 14.0, blush, soft=2.5)
        draw_ellipse(buf, bx_r, by + 2, 22.0, 14.0, blush, soft=2.5)
        for ex in (ex_l, ex_r):
            draw_ellipse(buf, ex, ey + 6.0, 26.0, 38.0, ink, clip_ymin=ey - 6.0)
            draw_ellipse(buf, ex, ey + 6.0, 21.0, 30.0, iris_dk, clip_ymin=ey - 2.0)
            draw_ellipse(buf, ex, ey + 12.0, 15.0, 18.0, iris_md, clip_ymin=ey + 2.0)
            draw_ellipse(buf, ex - 5.0, ey + 1.0, 6.5, 7.5, eye_hi, clip_ymin=ey - 1.0)
            draw_thick_polyline(buf, [(ex - 26.0, ey - 6.0), (ex + 26.0, ey - 6.0)], 6.5, ink)
        draw_droopy_manqu_brow(buf, ex_l, ey, pal, style="smug", side=-1)
        draw_droopy_manqu_brow(buf, ex_r, ey, pal, style="smug", side=+1)
        draw_ellipse(buf, cx, my + 10.0, 15.0, 20.0, mouth)
        draw_ellipse(buf, cx, my + 11.0, 10.5, 15.0, tongue)
        l_w = quad_bezier((cx - 24, my - 6), (cx - 11, my + 10), (cx, my - 2))
        r_w = quad_bezier((cx, my - 2), (cx + 11, my + 10), (cx + 24, my - 6))
        draw_thick_polyline(buf, l_w, 6.0, mouth)
        draw_thick_polyline(buf, r_w, 6.0, mouth)

    elif idx == 7:
        # 7: Sleepy (Cozy droopy sleepy arcs + soft droopy upper brows + tiny mouth)
        draw_ellipse(buf, bx_l, by + 2, 24.0, 14.0, blush, soft=2.5)
        draw_ellipse(buf, bx_r, by + 2, 24.0, 14.0, blush, soft=2.5)
        for ex in (ex_l, ex_r):
            arc = quad_bezier((ex - 22.0, ey + 2.0), (ex, ey + 18.0), (ex + 22.0, ey + 2.0))
            draw_thick_polyline(buf, arc, 8.2, ink)
        draw_droopy_manqu_brow(buf, ex_l, ey, pal, style="sleepy", side=-1)
        draw_droopy_manqu_brow(buf, ex_r, ey, pal, style="sleepy", side=+1)
        draw_ellipse(buf, cx, my + 3.0, 10.0, 12.0, mouth)
        draw_ellipse(buf, cx, my + 4.0, 5.5, 7.0, tongue)

    return downsample_box_4x(buf)


def build_face_atlases():
    for name, fpal in VARIANT_FACE_COLORS.items():
        atlas = np.zeros((128, 256, 4), dtype=np.uint8)
        for idx in range(8):
            cell = build_expression_cell(idx, fpal)
            c = idx % 4
            r = idx // 4
            atlas[r * 64:(r + 1) * 64, c * 64:(c + 1) * 64, :] = cell
        out = os.path.join(OUT_DIR, f"Tex_Face_Manqu_{name}_Sheet.png")
        write_png(out, atlas)
        print(f"FACE_ATLAS_OK: {os.path.basename(out)} ({os.path.getsize(out)} B)")

        if name == "Standard":
            bg = np.array(VARIANT_PALETTES[name][0], dtype=np.float32)
            a = atlas[:, :, 3:4].astype(np.float32) / 255.0
            comp = np.clip(atlas[:, :, :3] * a + bg * (1.0 - a), 0, 255).astype(np.uint8)
            prev = np.repeat(np.repeat(comp, 4, axis=0), 4, axis=1)
            for gx in (256, 512, 768):
                prev[:, gx - 1:gx + 1, :] = [165, 148, 152]
            prev[255:257, :, :] = [165, 148, 152]
            os.makedirs(PREVIEW_DIR, exist_ok=True)
            write_png(os.path.join(PREVIEW_DIR, "Preview_Manqu_8Expressions.png"), prev)


def build_fx_strips():
    """Builds 2 crisp 384x64 (6x1, 64x64/frame) 12 FPS pixel-art FX strips."""
    W = (255, 255, 255, 255)
    SOFT = (232, 246, 255, 235)
    FAINT = (210, 235, 255, 170)

    def put(sheet, f, x, y, col):
        if 0 <= x < 64 and 0 <= y < 64:
            sheet[y, f * 64 + x] = col

    def fill_block(sheet, f, x, y, sz, col):
        for dy in range(sz):
            for dx in range(sz):
                put(sheet, f, x + dx, y + dy, col)

    def draw_spark(sheet, f, cx, cy, r, col):
        fill_block(sheet, f, cx - 1, cy - 1, 3, col)
        for s in range(2, r + 1):
            fill_block(sheet, f, cx - s * 2, cy - 1, 2, col)
            fill_block(sheet, f, cx + s * 2 - 1, cy - 1, 2, col)
            fill_block(sheet, f, cx - 1, cy - s * 2, 2, col)
            fill_block(sheet, f, cx - 1, cy + s * 2 - 1, 2, col)

    def draw_heart(sheet, f, cx, cy, scale, col):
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

    def draw_drop(sheet, f, cx, cy, sz, col):
        # Chunky comic flying teardrop
        fill_block(sheet, f, cx - sz // 2, cy - sz, sz, col)
        fill_block(sheet, f, cx - sz, cy - sz // 2, sz * 2, col)
        fill_block(sheet, f, cx - sz, cy, sz * 2, col)
        fill_block(sheet, f, cx - sz // 2, cy + sz // 2, sz, col)

    # 1. Tex_Manqu_WiggleSparkleFX.png (Cheerful sparkles + mini hearts for happy wiggle!)
    s1 = np.zeros((64, 384, 4), dtype=np.uint8)
    draw_spark(s1, 0, 22, 42, 2, W)
    draw_spark(s1, 0, 44, 46, 2, SOFT)
    draw_spark(s1, 1, 18, 32, 3, W)
    draw_heart(s1, 1, 44, 34, 1, W)
    draw_spark(s1, 2, 16, 22, 3, W)
    draw_heart(s1, 2, 36, 24, 2, W)
    draw_spark(s1, 2, 50, 38, 2, SOFT)
    draw_spark(s1, 3, 20, 16, 2, SOFT)
    draw_heart(s1, 3, 38, 16, 2, W)
    draw_spark(s1, 3, 50, 24, 3, W)
    draw_heart(s1, 4, 40, 12, 1, SOFT)
    draw_spark(s1, 4, 18, 14, 2, FAINT)
    draw_spark(s1, 4, 48, 16, 2, SOFT)
    draw_spark(s1, 5, 34, 12, 2, FAINT)
    draw_spark(s1, 5, 48, 12, 1, FAINT)
    out1 = os.path.join(OUT_DIR, "Tex_Manqu_WiggleSparkleFX.png")
    write_png(out1, s1)

    # 2. Tex_Manqu_CryTearsFX.png (Comic flying pixel teardrops bursting outward on Cry/Hurt!)
    s2 = np.zeros((64, 384, 4), dtype=np.uint8)
    draw_drop(s2, 0, 20, 40, 3, W)
    draw_drop(s2, 0, 44, 40, 3, W)
    draw_drop(s2, 1, 14, 32, 4, W)
    draw_drop(s2, 1, 50, 32, 4, W)
    draw_drop(s2, 2, 10, 26, 4, W)
    draw_drop(s2, 2, 54, 26, 4, W)
    draw_drop(s2, 2, 24, 38, 3, SOFT)
    draw_drop(s2, 2, 40, 38, 3, SOFT)
    draw_drop(s2, 3,  8, 34, 3, SOFT)
    draw_drop(s2, 3, 56, 34, 3, SOFT)
    draw_drop(s2, 3, 18, 24, 4, W)
    draw_drop(s2, 3, 46, 24, 4, W)
    draw_drop(s2, 4, 12, 30, 3, SOFT)
    draw_drop(s2, 4, 52, 30, 3, SOFT)
    draw_drop(s2, 5, 10, 38, 2, FAINT)
    draw_drop(s2, 5, 54, 38, 2, FAINT)
    out2 = os.path.join(OUT_DIR, "Tex_Manqu_CryTearsFX.png")
    write_png(out2, s2)
    print(f"FX_STRIPS_OK: WiggleSparkle ({os.path.getsize(out1)} B), CryTears ({os.path.getsize(out2)} B)")


if __name__ == "__main__":
    build_palettes()
    build_face_atlases()
    build_fx_strips()
