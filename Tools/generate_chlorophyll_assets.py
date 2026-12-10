#!/usr/bin/env python3
"""
Generates all Chlorophyll (叶绿素 · 绿色忧郁肥鸡) crisp pixel-art & palette assets:
  1. Four 16x16 pure-color Palette PNGs (FilterMode.Point, zero UV bleed):
       Tex_Chlorophyll_Standard_Palette.png
       Tex_Chlorophyll_EmoDark_Palette.png
       Tex_Chlorophyll_GoldenSprout_Palette.png
       Tex_Chlorophyll_MossBoss_Palette.png
  2. Four 256x128 RGBA (4x2 = 8 slots, 64x64/cell) Matte No-Highlight FacePlate Atlases
     calibrated 1:1 to Part_FacePlate.obj UV coordinates (with dedicated single-slot Blink!):
       0: GloomyShy  (Default official shy/gloomy: half-drooped eyes + worried brows + blush)
       1: Blink      (Single-slot crisp closed-eye blink arc + brows + subtle blush)
       2: Neutral    (Official neutral round matte bean eyes, zero highlight)
       3: EmoDeadpan (Flat half-lidded deadpan eyes, pairs with Part_EmoHair)
       4: Battle     (Bold downward-slanted angry brows + sharp focused matte eyes)
       5: Hurt       (Thick '> <' squeezed eyes + worried brows + deeper blush)
       6: Sleepy     (Droopy heavy eyelids + low relaxed brows)
       7: Happy      (Curved '^ ^' happy smile eyes + peach blush)
  3. Crisp 384x64 RGBA (6x1, 64x64/frame) 12 FPS 'Gloom Sigh & Leaf Drift' pixel FX strip:
       Tex_Chlorophyll_GloomFX.png (gloom cloud puff + 2 tiny raindrops + drifting little leaf)
"""

import math
import os
import struct
import zlib
import numpy as np

OUT_DIR = r"d:\Unity_ProjectGame\Chu2uDungeon\UnityProject\Assets\_Project\Art\Models\Characters\Chlorophyll"
PREVIEW_DIR = r"C:\Users\hhh12\.gemini\antigravity\brain\261bd070-53a3-4704-935d-e91ecac77eec\scratch"

# 16-Color Variant Palettes (indices 0..15 mapped to U = (idx + 0.5) / 16.0)
VARIANT_PALETTES = {
    "Standard": [
        (226, 236, 200),  # 0  BodyMain (#E2ECC8 official milk green)
        (210, 224, 180),  # 1  BodySoftShade (wing inner subtle shade)
        (250, 242, 220),  # 2  BellyCream (#FAF2DC official cloud belly)
        (238, 226, 198),  # 3  BellyWarmTrim (lower belly subtle warm curve)
        (147, 182, 114),  # 4  LeafBright (#93B672 main top crown & center tail leaf)
        (126, 164,  94),  # 5  LeafMid (mid crown & side tail leaves)
        (164, 198, 128),  # 6  LeafBud (crown sprout bud)
        (104, 142,  76),  # 7  LeafDeep (lower crown leaf)
        (222, 192, 162),  # 8  BeakUpper (#DEC0A2 diamond beak top)
        (194, 160, 130),  # 9  BeakLower (diamond beak bottom)
        (223, 188, 158),  # 10 FootMain (#DFBC9E 3-toed feet)
        (200, 162, 132),  # 11 FootSole (feet underside)
        ( 46,  52,  62),  # 12 EmoHairMain
        ( 64,  74,  88),  # 13 EmoHairHi
        (244, 180, 170),  # 14 AccentWarm
        (136, 164, 150),  # 15 AccentCool
    ],
    "EmoDark": [
        ( 94, 148, 142),  # 0  BodyMain (moody dark teal, ref chlorophyll_fan_02)
        ( 78, 130, 124),  # 1  BodySoftShade
        (184, 214, 206),  # 2  BellyCream (misty pale teal cloud belly)
        (160, 194, 186),  # 3  BellyWarmTrim
        ( 72, 120, 106),  # 4  LeafBright (deep pine teal)
        ( 58, 100,  88),  # 5  LeafMid
        ( 88, 138, 122),  # 6  LeafBud
        ( 46,  82,  72),  # 7  LeafDeep
        (162, 176, 170),  # 8  BeakUpper (cool stone beak)
        (130, 146, 140),  # 9  BeakLower
        (146, 170, 158),  # 10 FootMain (muted sage feet)
        (120, 144, 132),  # 11 FootSole
        ( 42,  49,  58),  # 12 EmoHairMain (dark charcoal slate emo bangs!)
        ( 68,  98, 118),  # 13 EmoHairHi (cool blue-teal rim accent from fan_02!)
        (110, 140, 154),  # 14 AccentWarm
        ( 72, 100, 114),  # 15 AccentCool
    ],
    "GoldenSprout": [
        (242, 224, 148),  # 0  BodyMain (sunlit golden chick yellow-green)
        (228, 206, 124),  # 1  BodySoftShade
        (255, 248, 226),  # 2  BellyCream (vanilla cream belly)
        (246, 232, 190),  # 3  BellyWarmTrim
        (200, 160,  68),  # 4  LeafBright (autumn olive-gold leaves)
        (176, 136,  52),  # 5  LeafMid
        (218, 180,  88),  # 6  LeafBud
        (148, 112,  40),  # 7  LeafDeep
        (226, 164, 114),  # 8  BeakUpper (warm apricot beak)
        (194, 130,  82),  # 9  BeakLower
        (223, 158, 108),  # 10 FootMain
        (194, 130,  82),  # 11 FootSole
        ( 56,  50,  46),  # 12 EmoHairMain
        ( 82,  72,  64),  # 13 EmoHairHi
        (244, 168, 130),  # 14 AccentWarm
        (166, 178, 116),  # 15 AccentCool
    ],
    "MossBoss": [
        (107, 160,  96),  # 0  BodyMain (deep moss forest green for 1.60x Boss)
        ( 90, 140,  80),  # 1  BodySoftShade
        (218, 234, 206),  # 2  BellyCream (pale lichen cream belly)
        (194, 218, 182),  # 3  BellyWarmTrim
        ( 68, 118,  68),  # 4  LeafBright (emerald moss leaves)
        ( 52,  96,  54),  # 5  LeafMid
        ( 88, 142,  84),  # 6  LeafBud
        ( 38,  76,  42),  # 7  LeafDeep
        (224, 164, 112),  # 8  BeakUpper (bold amber beak)
        (188, 126,  78),  # 9  BeakLower
        (206, 142,  92),  # 10 FootMain
        (174, 114,  70),  # 11 FootSole
        ( 36,  46,  40),  # 12 EmoHairMain
        ( 52,  70,  60),  # 13 EmoHairHi
        (226, 124, 104),  # 14 AccentWarm
        ( 78, 110,  88),  # 15 AccentCool
    ],
}

# Face color presets harmonized with each variant's body & leaf hues (all matte, ZERO specular!)
VARIANT_FACE_COLORS = {
    "Standard": {
        "eye":      (106,  84,  62, 255),  # warm matte dark brown (official ref)
        "eye_lid":  ( 86,  66,  48, 255),  # crisp upper eyelid bar
        "brow":     (122, 156,  92, 255),  # chunky leaf-green worried brow
        "blush":    (244, 172, 160, 235),  # soft coral-peach blush
        "blush_dp": (238, 138, 128, 245),  # deeper hurt/shy blush
        "sleep_lid":(192, 208, 164, 255),  # half-closed body-tone lid
    },
    "EmoDark": {
        "eye":      ( 42,  48,  54, 255),  # deep emo charcoal-slate eye
        "eye_lid":  ( 30,  36,  42, 255),
        "brow":     ( 54,  92,  84, 255),  # dark pine-teal brow
        "blush":    (128, 164, 170, 195),  # subtle cool gloomy blush
        "blush_dp": (144, 136, 164, 225),
        "sleep_lid":( 74, 122, 116, 255),
    },
    "GoldenSprout": {
        "eye":      (108,  76,  46, 255),  # warm chestnut brown eye
        "eye_lid":  ( 86,  58,  34, 255),
        "brow":     (172, 134,  48, 255),  # warm golden-olive brow
        "blush":    (246, 162, 132, 235),  # warm peach blush
        "blush_dp": (240, 128, 102, 245),
        "sleep_lid":(224, 202, 124, 255),
    },
    "MossBoss": {
        "eye":      ( 58,  44,  34, 255),  # bold dark espresso eye
        "eye_lid":  ( 42,  32,  24, 255),
        "brow":     ( 52,  94,  52, 255),  # bold deep moss brow
        "blush":    (226, 148, 132, 215),
        "blush_dp": (222, 114, 102, 240),
        "sleep_lid":( 88, 136,  78, 255),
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
    for variant, colors in VARIANT_PALETTES.items():
        img = np.zeros((16, 16, 3), dtype=np.uint8)
        for idx, rgb in enumerate(colors):
            img[:, idx, :] = rgb
        path = os.path.join(OUT_DIR, f"Tex_Chlorophyll_{variant}_Palette.png")
        write_png(path, img)
        print(f"PALETTE_OK: {path} ({os.path.getsize(path)} B)")


# --- Pure numpy supersampled anti-aliased rasterizer (zero PIL dependency!) ---
def alpha_blend(canvas, mask, rgba):
    """Blends solid rgba (r,g,b,a 0..255) over float32 RGBA canvas [H,W,4] where mask in [0..1]."""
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


def quad_bezier(p0, p1, p2, n=18):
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
    """Box-filters 256x256 float32 premultiplied RGBA cleanly down to 64x64 uint8 RGBA with crisp pixel-art alpha."""
    h, w, _ = hi.shape
    sh, sw = h // 4, w // 4
    # Premultiply RGB by A before averaging so transparent pixels never bleed dark fringes!
    prem = hi.copy()
    prem[:, :, :3] *= prem[:, :, 3:4]
    lo = prem.reshape(sh, 4, sw, 4, 4).mean(axis=(1, 3))
    a = lo[:, :, 3]
    rgb = np.where(a[:, :, None] > 1e-4, lo[:, :, :3] / np.maximum(a[:, :, None], 1e-4), 0.0)
    # Crisp pixel-art alpha cleanup (matching SOP v2.4: clean edges without blurry halo!)
    a_u8 = np.clip(np.round(a * 255.0), 0, 255).astype(np.uint8)
    a_u8 = np.where(a_u8 < 48, 0, np.where(a_u8 > 205, 255, a_u8))
    rgb_u8 = np.clip(np.round(rgb * 255.0), 0, 255).astype(np.uint8)
    return np.dstack([rgb_u8, a_u8])


def render_face_cell(expr_idx, fc):
    """
    Renders a single 256x256 supersampled expression cell calibrated 1:1 to Part_FacePlate.obj:
      - Eye centers: x = 64 (viewer-left) & x = 192 (viewer-right), y = 148
      - Brow centers: x = 64 & 192, y = 60
      - Blush centers: x = 34 & 222, y = 204
      - Lower-center (x in [88..168], y > 165) stays 100% transparent so the 3D diamond beak protrudes cleanly!
    """
    c = np.zeros((256, 256, 4), dtype=np.float32)
    ex_l, ex_r = 66.0, 190.0
    ey = 148.0
    by = 62.0
    bl_l, bl_r = 34.0, 222.0
    bl_y = 202.0

    EYE = fc["eye"]
    LID = fc["eye_lid"]
    BROW = fc["brow"]
    BLUSH = fc["blush"]
    BLUSH_DP = fc["blush_dp"]
    SLEEP_LID = fc["sleep_lid"]

    if expr_idx == 0:
        # 0: GloomyShy (OFFICIAL SIGNATURE DEFAULT: half-drooped matte eyes + worried leaf brows + coral blush!)
        fill_ellipse(c, bl_l, bl_y, 26, 15, BLUSH)
        fill_ellipse(c, bl_r, bl_y, 26, 15, BLUSH)
        # Half-drooped oval eyes (flat horizontal upper lid cutting top 28%, ZERO white highlight!)
        fill_ellipse(c, ex_l, ey + 2, 18, 26, EYE, clip_ymin=ey - 14)
        fill_ellipse(c, ex_r, ey + 2, 18, 26, EYE, clip_ymin=ey - 14)
        # Crisp thickened flat upper eyelid bar (reads clearly at 53 px/m!)
        fill_capsule(c, (ex_l - 20, ey - 14), (ex_l + 20, ey - 12), 5.0, LID)
        fill_capsule(c, (ex_r - 20, ey - 12), (ex_r + 20, ey - 14), 5.0, LID)
        # Thick worried slanted leaf-brows (sloping down outward like official_02_front_shy.jpg!)
        fill_capsule(c, (ex_l - 18, by + 12), (ex_l + 14, by - 6), 11.0, BROW)
        fill_capsule(c, (ex_r - 14, by - 6),  (ex_r + 18, by + 12), 11.0, BROW)

    elif expr_idx == 1:
        # 1: Blink (SINGLE-SLOT CRISP CLOSED-EYE BLINK — mirrors ChibiExpression.Blink!)
        fill_ellipse(c, bl_l, bl_y, 24, 13, BLUSH)
        fill_ellipse(c, bl_r, bl_y, 24, 13, BLUSH)
        # Gentle downward-relaxed closed eye curves (thickened for 53 px/m readability)
        arc_l = quad_bezier((ex_l - 22, ey - 2), (ex_l, ey + 14), (ex_l + 22, ey - 2), 16)
        arc_r = quad_bezier((ex_r - 22, ey - 2), (ex_r, ey + 14), (ex_r + 22, ey - 2), 16)
        fill_polyline(c, arc_l, 7.5, EYE)
        fill_polyline(c, arc_r, 7.5, EYE)
        # Relaxed gentle worried brows staying coherent with GloomyShy!
        fill_capsule(c, (ex_l - 18, by + 16), (ex_l + 14, by - 2), 10.0, BROW)
        fill_capsule(c, (ex_r - 14, by - 2),  (ex_r + 18, by + 16), 10.0, BROW)

    elif expr_idx == 2:
        # 2: Neutral (Official 01 neutral cute round matte bean eyes, zero highlight)
        fill_ellipse(c, ex_l, ey, 19, 27, EYE)
        fill_ellipse(c, ex_r, ey, 19, 27, EYE)

    elif expr_idx == 3:
        # 3: EmoDeadpan (Flat thick half-lidded deadpan emo eyes — iconic with Part_EmoHair!)
        fill_ellipse(c, ex_l, ey + 5, 19, 24, EYE, clip_ymin=ey - 6)
        fill_ellipse(c, ex_r, ey + 5, 19, 24, EYE, clip_ymin=ey - 6)
        # Heavy straight flat upper eyelid bar
        fill_capsule(c, (ex_l - 24, ey - 6), (ex_l + 22, ey - 6), 6.5, LID)
        fill_capsule(c, (ex_r - 22, ey - 6), (ex_r + 24, ey - 6), 6.5, LID)

    elif expr_idx == 4:
        # 4: Battle (Bold downward-angled V angry brows + sharp focused matte eyes!)
        fill_ellipse(c, ex_l, ey + 2, 18, 23, EYE, clip_ymin=ey - 12)
        fill_ellipse(c, ex_r, ey + 2, 18, 23, EYE, clip_ymin=ey - 12)
        fill_capsule(c, (ex_l - 22, ey - 16), (ex_l + 20, ey - 8), 5.5, LID)
        fill_capsule(c, (ex_r - 20, ey - 8),  (ex_r + 22, ey - 16), 5.5, LID)
        # Thick bold slanted angry brows (14px+ supersampled -> super crisp at 53 px/m!)
        fill_capsule(c, (ex_l - 24, by - 8), (ex_l + 22, by + 22), 11.5, BROW)
        fill_capsule(c, (ex_r - 22, by + 22), (ex_r + 24, by - 8), 11.5, BROW)

    elif expr_idx == 5:
        # 5: Hurt (Bold '> <' squeezed eyes + worried brows + deeper blush!)
        fill_ellipse(c, bl_l, bl_y, 28, 16, BLUSH_DP)
        fill_ellipse(c, bl_r, bl_y, 28, 16, BLUSH_DP)
        fill_polyline(c, [(ex_l - 20, ey - 20), (ex_l + 16, ey + 2), (ex_l - 20, ey + 22)], 8.5, EYE)
        fill_polyline(c, [(ex_r + 20, ey - 20), (ex_r - 16, ey + 2), (ex_r + 20, ey + 22)], 8.5, EYE)
        fill_capsule(c, (ex_l - 20, by + 16), (ex_l + 14, by - 6), 10.5, BROW)
        fill_capsule(c, (ex_r - 14, by - 6),  (ex_r + 20, by + 16), 10.5, BROW)

    elif expr_idx == 6:
        # 6: Sleepy (Heavy droopy half-closed lids + thin dark sleepy slit + low relaxed brows)
        fill_ellipse(c, ex_l, ey + 2, 22, 16, SLEEP_LID, clip_ymax=ey + 2)
        fill_ellipse(c, ex_r, ey + 2, 22, 16, SLEEP_LID, clip_ymax=ey + 2)
        fill_capsule(c, (ex_l - 22, ey + 4), (ex_l + 22, ey + 6), 7.0, EYE)
        fill_capsule(c, (ex_r - 22, ey + 6), (ex_r + 22, ey + 4), 7.0, EYE)
        fill_capsule(c, (ex_l - 18, by + 20), (ex_l + 16, by + 14), 9.5, BROW)
        fill_capsule(c, (ex_r - 16, by + 14), (ex_r + 18, by + 20), 9.5, BROW)

    elif expr_idx == 7:
        # 7: Happy (Cheerful '^ ^' curved happy smile eyes + coral blush!)
        fill_ellipse(c, bl_l, bl_y, 26, 15, BLUSH)
        fill_ellipse(c, bl_r, bl_y, 26, 15, BLUSH)
        arc_l = quad_bezier((ex_l - 22, ey + 10), (ex_l, ey - 26), (ex_l + 22, ey + 10), 18)
        arc_r = quad_bezier((ex_r - 22, ey + 10), (ex_r, ey - 26), (ex_r + 22, ey + 10), 18)
        fill_polyline(c, arc_l, 8.5, EYE)
        fill_polyline(c, arc_r, 8.5, EYE)

    return downsample_4x(c)


def build_face_sheets():
    for variant, fc in VARIANT_FACE_COLORS.items():
        atlas = np.zeros((128, 256, 4), dtype=np.uint8)
        for idx in range(8):
            cell = render_face_cell(idx, fc)
            col = idx % 4
            row = idx // 4
            atlas[row * 64:(row + 1) * 64, col * 64:(col + 1) * 64] = cell
        out_path = os.path.join(OUT_DIR, f"Tex_Face_Chlorophyll_{variant}_Sheet.png")
        write_png(out_path, atlas)
        print(f"FACE_ATLAS_OK: {out_path} ({os.path.getsize(out_path)} B)")

        if variant == "Standard":
            # Save a 4x preview composite over body color so we can visually inspect every slot cleanly!
            bg = np.array(VARIANT_PALETTES[variant][0], dtype=np.float32)
            a = atlas[:, :, 3:4].astype(np.float32) / 255.0
            comp = atlas[:, :, :3].astype(np.float32) * a + bg[None, None, :] * (1.0 - a)
            comp_u8 = np.clip(np.round(comp), 0, 255).astype(np.uint8)
            # Upscale 4x nearest-neighbor for crisp pixel inspection
            up = np.repeat(np.repeat(comp_u8, 4, axis=0), 4, axis=1)
            # Subtle 1px cell grid lines
            for gx in (256, 512, 768):
                up[:, gx:gx+2] = (90, 96, 84)
            up[256:258, :] = (90, 96, 84)
            write_png(os.path.join(PREVIEW_DIR, "Preview_Chlorophyll_FaceAtlas_4x.png"), up)


def build_gloom_fx_strip():
    """
    Builds a crisp 6-frame pixel-art 'Gloom Sigh & Leaf Drift' sprite strip (384x64 RGBA, 64x64/frame, Point filtered):
      - Frame 0..5: Little slate-blue gloom puff cloud forms above crown -> drops 2 tiny gloom raindrops ->
                    1 tiny fresh leaf drifts lazily down-right and fades!
      - Drawn directly on a crisp 2x2 pixel-art grid so every pixel reads razor-clean at 53 px/m!
    """
    sheet = np.zeros((64, 64 * 6, 4), dtype=np.uint8)

    CL_HI = (182, 200, 214, 255)
    CL_MD = (134, 154, 174, 255)
    CL_DK = ( 86, 102, 122, 255)
    DROP  = (176, 214, 236, 255)
    LF_HI = (176, 212, 134, 255)
    LF_MD = (134, 176,  98, 255)
    LF_DK = ( 96, 136,  68, 255)

    def box(f, x0, y0, w, h, col):
        # 2x2 pixel blocks for bold readability at 53 px/m!
        bx0 = max(0, int(x0))
        by0 = max(0, int(y0))
        bx1 = min(64, int(x0 + w))
        by1 = min(64, int(y0 + h))
        if bx1 > bx0 and by1 > by0:
            sheet[by0:by1, f * 64 + bx0:f * 64 + bx1] = col

    def draw_cloud(f, cx, cy, scale_step):
        if scale_step == 1:
            box(f, cx - 8, cy - 4, 16, 8, CL_MD)
            box(f, cx - 6, cy - 6, 12, 4, CL_HI)
            box(f, cx - 6, cy + 2, 12, 2, CL_DK)
        elif scale_step == 2:
            box(f, cx - 14, cy - 4, 28, 10, CL_MD)
            box(f, cx - 10, cy - 10, 18, 8, CL_HI)
            box(f, cx + 2,  cy - 8, 10, 6, CL_HI)
            box(f, cx - 12, cy + 4, 24, 3, CL_DK)
        elif scale_step == 3:
            box(f, cx - 18, cy - 4, 36, 12, CL_MD)
            box(f, cx - 12, cy - 12, 20, 10, CL_HI)
            box(f, cx + 4,  cy - 9, 12, 7, CL_HI)
            box(f, cx - 16, cy + 6, 32, 3, CL_DK)
        elif scale_step == 0:
            box(f, cx - 6, cy - 2, 12, 5, CL_DK)

    def draw_leaf(f, lx, ly, tilt=0):
        # Crisp tiny drifting green pixel leaf (8x6 px)
        if tilt == 0:
            box(f, lx,     ly + 2, 8, 4, LF_MD)
            box(f, lx + 2, ly,     6, 3, LF_HI)
            box(f, lx - 2, ly + 4, 3, 2, LF_DK)
        else:
            box(f, lx,     ly,     8, 4, LF_MD)
            box(f, lx,     ly + 2, 6, 3, LF_HI)
            box(f, lx + 6, ly + 3, 3, 2, LF_DK)

    # Frame 0: tiny gloom cloud forms + leaf detaches near upper-right
    draw_cloud(0, 26, 30, 1)
    draw_leaf(0, 42, 34, 0)

    # Frame 1: medium gloom cloud + leaf drifts out-down
    draw_cloud(1, 26, 26, 2)
    draw_leaf(1, 46, 38, 1)

    # Frame 2: full puff gloom cloud + 2 raindrops start + leaf drifts lower
    draw_cloud(2, 26, 22, 3)
    box(2, 18, 34, 3, 6, DROP)
    box(2, 30, 36, 3, 6, DROP)
    draw_leaf(2, 48, 44, 0)

    # Frame 3: full gloom cloud bobs 2px + raindrops fall lower + leaf zigzags left
    draw_cloud(3, 26, 20, 3)
    box(3, 18, 42, 3, 7, DROP)
    box(3, 30, 44, 3, 7, DROP)
    draw_leaf(3, 44, 50, 1)

    # Frame 4: cloud shrinks + last raindrop fades + leaf nears bottom
    draw_cloud(4, 26, 18, 2)
    box(4, 24, 48, 3, 5, DROP)
    draw_leaf(4, 48, 54, 0)

    # Frame 5: tiny residual cloud wisp + leaf fades at bottom right
    draw_cloud(5, 26, 16, 0)
    box(5, 50, 58, 5, 3, LF_DK)

    out_path = os.path.join(OUT_DIR, "Tex_Chlorophyll_GloomFX.png")
    write_png(out_path, sheet)
    print(f"GLOOM_FX_OK: {out_path} ({os.path.getsize(out_path)} B)")

    # Save 4x preview on #3A353A background for visual verification!
    bg = np.array([58, 53, 58], dtype=np.float32)
    a = sheet[:, :, 3:4].astype(np.float32) / 255.0
    comp = sheet[:, :, :3].astype(np.float32) * a + bg[None, None, :] * (1.0 - a)
    comp_u8 = np.clip(np.round(comp), 0, 255).astype(np.uint8)
    up = np.repeat(np.repeat(comp_u8, 4, axis=0), 4, axis=1)
    for f in range(1, 6):
        up[:, f * 256:f * 256 + 2] = (100, 96, 108)
    write_png(os.path.join(PREVIEW_DIR, "Preview_Chlorophyll_GloomFX_4x.png"), up)


if __name__ == "__main__":
    os.makedirs(OUT_DIR, exist_ok=True)
    os.makedirs(PREVIEW_DIR, exist_ok=True)
    build_palettes()
    build_face_sheets()
    build_gloom_fx_strip()
