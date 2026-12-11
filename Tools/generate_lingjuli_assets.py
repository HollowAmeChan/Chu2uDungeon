#!/usr/bin/env python3
r"""
Generates all Lingjuli (澪拒离 · SP 久远澪 KuonRei 粉丝形象：棕耳蓝项圈小白猫 + 纯白毛茸茸小白狗变种)
crisp 16-color palettes, dual-species 8-expression FacePlate atlases (Premultiplied Alpha, 0 dark halo),
and 3 signature 12 FPS "数字生命.exe" pixel FX strips:

  1. Two 16x16 pure-color Palette PNGs (FilterMode.Point, 0 UV bleed):
       Tex_Lingjuli_Standard_Palette.png    (Shared official palette for BOTH Lingjuli Cat & Lingjuli_Dog!)
       Tex_Lingjuli_DigitalBoss_Palette.png (Subtle mint-white #F1F8E6 KuonRei support-tint 1.60x Boss variant)
  2. Two 256x128 RGBA (4x2 = 8 slots, 64x64/cell) Matte No-Highlight FacePlate Atlases:
       Tex_Face_Lingjuli_Cat_Sheet.png      (Cat: matte dark bean eyes + warm nose + coral open smile + round blush + 3 cheek whiskers)
       Tex_Face_Lingjuli_Dog_Sheet.png      (Dog: deadpan oval bean eyes + dog nose + iconic 'λ' puppy mouth + '///' diagonal blush)
       Slots (identical semantic order across both species!):
         0: Idle      (Cat: •▽• cheerful open mouth + whiskers / Dog: •λ• deadpan puppy nose & mouth)
         1: Wink      (Iconic lingjuli_01_cat_canonical.png single-eye Wink!)
         2: Happy     (^ ▽ ^ joyful curved eyes + happy open smile)
         3: Sleepy    (— ω — cozy closed-eye snooze, also used for single-slot Blink)
         4: Surprised (• o • wide alert bean eyes + cute round 'o' mouth)
         5: Cry       (Droopy sad brows + watery eyes + cyan teardrops + quivering pout)
         6: Angry     (Bold V-brows + puffed angry frown + rosy cheeks)
         7: Dizzy     (@ @ spiral dizzy eyes + /// blush + wavy dazed mouth)
  3. Three 384x64 RGBA (6x1, 64x64/frame) 12 FPS Pixel FX Strips (Chu2u/PixelSpriteStripUnlit):
       Tex_Lingjuli_DigitalHeartFX.png (Cyan-blue pixel heart + floating '0'/'1' binary digits + sparkles!)
       Tex_Lingjuli_SleepZzzFX.png     (Soft mint-cyan Zzz + '0'/'1' sleepy digital bubbles)
       Tex_Lingjuli_DizzyGlitchFX.png  (Orbiting cyan/white pixel stars + binary glitch sparks)
"""

import math
import os
import struct
import zlib
import numpy as np

OUT_DIR = r"d:\Unity_ProjectGame\Chu2uDungeon\UnityProject\Assets\_Project\Art\Models\Characters\Lingjuli"
PREVIEW_DIR = r"C:\Users\hhh12\.gemini\antigravity\brain\dadf26f5-b7f7-4d2d-a0a2-fe0abd18eed1\scratch"

FACE_ASPECT_X = 1.45

# 16-Color Palette Slot Indices (shared with Tools/process_tripo_lingjuli.py):
#   0  BodyWhite      - Warm milk-white (#F7F5F2, prevents pure #FFFFFF blow-out!)
#   1  BodyShade      - Soft warm cream-beige underside / paw shadow (#E8E0D9)
#   2  BodyHighlight  - Fluffy bright tail / crown accent (#FCFAF8)
#   3  CatEarOuter    - Warm light-brown / milk-coffee cat ear outer (#A6897A)
#   4  CatEarInner    - Soft warm cream-beige cat ear inner (#E0CEC3)
#   5  CatEarDeep     - Deeper milk-coffee ear fold / shadow (#886C5E)
#   6  ForeheadMark   - Warm brown 3 forehead fur stripes (#9E8070)
#   7  CollarSky      - Vivid sky-blue ring collar (#63B2DD)
#   8  CollarSkyDeep  - Sky-blue collar underside / bevel (#4492C0)
#   9  BadgeCatBlue   - Deep royal-blue infinity '∞' medallion for Cat (#20449E)
#  10  BadgeCatHi     - Bright royal-blue '∞' highlight (#4068C6)
#  11  BadgeDogBrown  - Warm milk-coffee brown '∞' tag for Dog (#947260)
#  12  BadgeDogDeep   - Deeper warm-brown tag bevel (#725444)
#  13  DogEarShade    - Soft warm-cream underside of floppy white dog ears (#ECE5DE)
#  14  PawPadPink     - Pastel pink paw pads (#F4BEC4)
#  15  DigitalCyan    - KuonRei digital-life cyan accent (#68E0E8)
VARIANT_PALETTES = {
    "Standard": [
        (247, 245, 242),  # 0  BodyWhite (#F7F5F2)
        (232, 224, 217),  # 1  BodyShade (#E8E0D9)
        (252, 250, 248),  # 2  BodyHighlight (#FCFAF8)
        (166, 137, 122),  # 3  CatEarOuter (#A6897A)
        (224, 206, 195),  # 4  CatEarInner (#E0CEC3)
        (136, 108,  94),  # 5  CatEarDeep (#886C5E)
        (158, 128, 112),  # 6  ForeheadMark (#9E8070)
        ( 99, 178, 221),  # 7  CollarSky (#63B2DD)
        ( 68, 146, 192),  # 8  CollarSkyDeep (#4492C0)
        ( 32,  68, 158),  # 9  BadgeCatBlue (#20449E)
        ( 64, 104, 198),  # 10 BadgeCatHi (#4068C6)
        (148, 114,  96),  # 11 BadgeDogBrown (#947260)
        (114,  84,  68),  # 12 BadgeDogDeep (#725444)
        (236, 229, 222),  # 13 DogEarShade (#ECE5DE)
        (244, 190, 196),  # 14 PawPadPink (#F4BEC4)
        (104, 224, 232),  # 15 DigitalCyan (#68E0E8)
    ],
    "DigitalBoss": [
        (241, 248, 236),  # 0  BodyWhite (KuonRei official support mint-cream #F1F8EC!)
        (216, 232, 224),  # 1  BodyShade
        (248, 253, 248),  # 2  BodyHighlight
        (154, 122, 108),  # 3  CatEarOuter
        (222, 204, 194),  # 4  CatEarInner
        (124,  94,  82),  # 5  CatEarDeep
        (144, 112,  98),  # 6  ForeheadMark
        ( 66, 198, 228),  # 7  CollarSky (vivid digital cyan-blue)
        ( 40, 158, 196),  # 8  CollarSkyDeep
        ( 26,  58, 168),  # 9  BadgeCatBlue
        ( 76, 126, 232),  # 10 BadgeCatHi
        (136, 102,  86),  # 11 BadgeDogBrown
        (102,  74,  60),  # 12 BadgeDogDeep
        (224, 236, 226),  # 13 DogEarShade
        (244, 176, 194),  # 14 PawPadPink
        ( 84, 236, 242),  # 15 DigitalCyan
    ],
}

FACE_COLORS = {
    "ink":      ( 58,  44,  38, 255),  # #3A2C26 warm dark espresso bean eyes (zero specular!)
    "nose":     ( 92,  72,  62, 255),  # #5C483E warm soft brown nose dot
    "whisker":  (124,  98,  84, 255),  # #7C6254 crisp warm-brown cat cheek whiskers
    "mouth":    ( 82,  58,  50, 255),  # clean warm-brown mouth line
    "tongue":   (216,  92,  78, 255),  # #D85C4E cheerful coral-red open cat mouth (ref lingjuli_01!)
    "tongue_hi":(238, 128, 114, 255),  # bright coral inner tongue highlight
    "blush":    (248, 190, 188, 224),  # soft pastel peach-pink circular cheek blush
    "blush_dp": (244, 152, 158, 242),  # deeper rosy blush for Happy/Angry/Dizzy
    "blush_ln": (236, 156, 160, 235),  # crisp diagonal blush strokes for Dog (ref lingjuli_02!)
    "tear":     (118, 214, 236, 242),  # KuonRei cyan-blue digital teardrops!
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
        out = os.path.join(OUT_DIR, f"Tex_Lingjuli_{name}_Palette.png")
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
    """Premultiplied-Alpha 4x4 box supersample downsampler (256x256 -> 64x64) with zero dark edge halo."""
    h, w, c = arr_f.shape
    pre = np.empty_like(arr_f)
    pre[:, :, :3] = arr_f[:, :, :3] * arr_f[:, :, 3:4]
    pre[:, :, 3] = arr_f[:, :, 3]
    small = pre.reshape(h // 4, 4, w // 4, 4, c).mean(axis=(1, 3))
    out = np.zeros_like(small)
    a = small[:, :, 3]
    valid = a > 0.01
    out[valid, :3] = np.clip(small[valid, :3] / a[valid, None], 0.0, 1.0)
    out[:, :, 3] = np.where(a < 0.22, 0.0, np.where(a > 0.72, 1.0, a))
    return np.clip(out * 255.0 + 0.5, 0, 255).astype(np.uint8)


def draw_cat_whiskers(buf, y_center, col, angry=False):
    """Crisp short warm-brown cheek whiskers on outer cheek edges (reads cleanly at 53 px/m!)."""
    tilt = 10.0 if angry else 4.0
    # Left whiskers
    draw_thick_polyline(buf, [(12, y_center - 16 - tilt), (38, y_center - 10)], 6.0, col)
    draw_thick_polyline(buf, [(10, y_center + 8 + tilt),  (38, y_center + 4)],  6.0, col)
    # Right whiskers
    draw_thick_polyline(buf, [(244, y_center - 16 - tilt), (218, y_center - 10)], 6.0, col)
    draw_thick_polyline(buf, [(246, y_center + 8 + tilt),  (218, y_center + 4)],  6.0, col)


def draw_dog_blush(buf, bx_l, bx_r, by, col_soft, col_ln, deep=False):
    """Iconic lingjuli_02_whitedog_variant_crop.png soft pink base + diagonal '///' blush strokes!"""
    draw_ellipse(buf, bx_l, by, 22.0, 14.0, col_soft, soft=2.4)
    draw_ellipse(buf, bx_r, by, 22.0, 14.0, col_soft, soft=2.4)
    rad = 5.4 if deep else 4.6
    for off in (-11.0, 0.0, 11.0):
        draw_thick_polyline(buf, [(bx_l + off - 4, by + 11), (bx_l + off + 5, by - 9)], rad, col_ln)
        draw_thick_polyline(buf, [(bx_r + off - 4, by + 11), (bx_r + off + 5, by - 9)], rad, col_ln)


def draw_cat_open_mouth(buf, cx, my, mouth_col, tongue_col, tongue_hi):
    """Joyful open coral-red kitten mouth matching lingjuli_01_cat_canonical.png!"""
    h, w, _ = buf.shape
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    in_m = (yy >= my - 4) & (((xx - cx) / 24.0) ** 2 + ((yy - (my - 4)) / 34.0) ** 2 <= 1.0)
    blend_rgba(buf, in_m.astype(np.float32), mouth_col)
    in_t = (yy >= my + 2) & (((xx - cx) / 18.0) ** 2 + ((yy - (my + 2)) / 24.0) ** 2 <= 1.0)
    blend_rgba(buf, in_t.astype(np.float32), tongue_col)
    in_h = (yy >= my + 12) & (((xx - cx) / 11.0) ** 2 + ((yy - (my + 12)) / 12.0) ** 2 <= 1.0)
    blend_rgba(buf, in_h.astype(np.float32), tongue_hi)
    # Cute cat upper 'w' lip curve above open smile
    left = quad_bezier((cx - 26, my - 8), (cx - 13, my + 4), (cx, my - 6))
    right = quad_bezier((cx, my - 6), (cx + 13, my + 4), (cx + 26, my - 8))
    draw_thick_polyline(buf, left, 7.2, mouth_col)
    draw_thick_polyline(buf, right, 7.2, mouth_col)


def draw_w_mouth(buf, cx, cy, col, span=28.0, dip=16.0, radius=8.5):
    left = quad_bezier((cx - span, cy - 3), (cx - span * 0.5, cy + dip), (cx, cy - 2))
    right = quad_bezier((cx, cy - 2), (cx + span * 0.5, cy + dip), (cx + span, cy - 3))
    draw_thick_polyline(buf, left, radius, col)
    draw_thick_polyline(buf, right, radius, col)


def draw_dog_lambda_mouth(buf, cx, nose_y, col_nose, col_mouth, open_happy=False, tongue_col=None):
    """Iconic lingjuli_02_whitedog_variant_crop.png cute dog nose + inverted-V 'λ' puppy mouth!"""
    # Bold round-triangular dark dog nose
    draw_ellipse(buf, cx, nose_y, 13.5, 11.5, col_nose)
    if open_happy and tongue_col is not None:
        # Happy open coral puppy smile tucked cleanly under a slightly wider 'λ' upper lip!
        h, w, _ = buf.shape
        yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
        in_m = (yy >= nose_y + 16) & (((xx - cx) / 22.0) ** 2 + ((yy - (nose_y + 16)) / 32.0) ** 2 <= 1.0)
        blend_rgba(buf, in_m.astype(np.float32), col_mouth)
        in_t = (yy >= nose_y + 21) & (((xx - cx) / 16.0) ** 2 + ((yy - (nose_y + 21)) / 22.0) ** 2 <= 1.0)
        blend_rgba(buf, in_t.astype(np.float32), tongue_col)
        draw_thick_polyline(buf, [(cx, nose_y + 6), (cx, nose_y + 15)], 8.0, col_mouth)
        draw_thick_polyline(buf, [(cx, nose_y + 15), (cx - 24, nose_y + 30)], 8.0, col_mouth)
        draw_thick_polyline(buf, [(cx, nose_y + 15), (cx + 24, nose_y + 30)], 8.0, col_mouth)
    else:
        # Iconic vertical stem + inverted-V 'λ' legs
        draw_thick_polyline(buf, [(cx, nose_y + 6), (cx, nose_y + 18)], 8.2, col_mouth)
        draw_thick_polyline(buf, [(cx, nose_y + 17), (cx - 21, nose_y + 38)], 8.4, col_mouth)
        draw_thick_polyline(buf, [(cx, nose_y + 17), (cx + 21, nose_y + 38)], 8.4, col_mouth)


def draw_spiral_eye(buf, cx, cy, col, radius_max=28.0, aspect_x=FACE_ASPECT_X):
    pts = []
    steps = 48
    for k in range(steps + 1):
        t = k / float(steps)
        ang = -0.4 * math.pi + t * 2.0 * math.pi * 1.55
        r = 5.0 + (radius_max - 5.0) * t
        pts.append((cx + (r / aspect_x) * math.cos(ang), cy + r * math.sin(ang)))
    draw_thick_polyline(buf, pts, 4.8, col, aspect_x=aspect_x)


def build_expression_cell(idx, is_dog=False):
    buf = np.zeros((256, 256, 4), dtype=np.float32)
    ink = FACE_COLORS["ink"]
    nose = FACE_COLORS["nose"]
    whisker = FACE_COLORS["whisker"]
    mouth = FACE_COLORS["mouth"]
    tongue = FACE_COLORS["tongue"]
    tongue_hi = FACE_COLORS["tongue_hi"]
    blush = FACE_COLORS["blush"]
    blush_dp = FACE_COLORS["blush_dp"]
    blush_ln = FACE_COLORS["blush_ln"]
    tear = FACE_COLORS["tear"]

    cx = 128.0
    ex_l, ex_r = 72.0, 184.0
    ey = 116.0 if not is_dog else 112.0
    nose_y = 140.0 if not is_dog else 138.0
    my = 160.0 if not is_dog else 164.0
    bx_l, bx_r = 50.0, 206.0
    by = 152.0 if not is_dog else 150.0

    # Round bean eyes compensated for FACE_ASPECT_X = 1.45 (extra bold for 53 px/m 34-deg clarity!)
    dot_ry = 27.5 if not is_dog else 25.0
    dot_rx = dot_ry / FACE_ASPECT_X * (1.06 if not is_dog else 1.24)  # Dog has slightly wide oval bean eyes!

    def add_cheeks(deep=False, angry=False):
        if is_dog:
            draw_dog_blush(buf, bx_l, bx_r, by, blush_dp if deep else blush, blush_ln, deep=deep)
        else:
            draw_ellipse(buf, bx_l, by, 24.0, 16.0, blush_dp if deep else blush, soft=2.4)
            draw_ellipse(buf, bx_r, by, 24.0, 16.0, blush_dp if deep else blush, soft=2.4)
            draw_cat_whiskers(buf, by - 4, whisker, angry=angry)

    if idx == 0:
        # 0: Idle (Cat: cheerful bean eyes + nose + happy coral open smile / Dog: deadpan oval eyes + nose + 'λ' mouth)
        add_cheeks(deep=False)
        draw_ellipse(buf, ex_l, ey, dot_rx, dot_ry, ink)
        draw_ellipse(buf, ex_r, ey, dot_rx, dot_ry, ink)
        if is_dog:
            draw_dog_lambda_mouth(buf, cx, nose_y, nose, mouth)
        else:
            draw_ellipse(buf, cx, nose_y, 8.5, 6.5, nose)
            draw_cat_open_mouth(buf, cx, my, mouth, tongue, tongue_hi)

    elif idx == 1:
        # 1: Wink (Iconic lingjuli_01_cat_canonical.png single-eye Wink!)
        add_cheeks(deep=True)
        # Viewer-left eye closed in happy curved wink arc, viewer-right eye bright open bean!
        wink_arc = quad_bezier((ex_l - 18, ey + 4), (ex_l, ey - 18), (ex_l + 18, ey + 4))
        draw_thick_polyline(buf, wink_arc, 9.8, ink)
        draw_ellipse(buf, ex_r, ey, dot_rx * 1.04, dot_ry * 1.04, ink)
        if is_dog:
            draw_dog_lambda_mouth(buf, cx, nose_y, nose, mouth, open_happy=True, tongue_col=tongue)
        else:
            draw_ellipse(buf, cx, nose_y, 8.5, 6.5, nose)
            draw_cat_open_mouth(buf, cx, my, mouth, tongue, tongue_hi)

    elif idx == 2:
        # 2: Happy (^ ▽ ^ joyful curved eyes + open happy smile)
        add_cheeks(deep=True)
        for ex in (ex_l, ex_r):
            arc = quad_bezier((ex - 19, ey + 9), (ex, ey - 24), (ex + 19, ey + 9))
            draw_thick_polyline(buf, arc, 10.2, ink)
        if is_dog:
            draw_dog_lambda_mouth(buf, cx, nose_y, nose, mouth, open_happy=True, tongue_col=tongue)
        else:
            draw_ellipse(buf, cx, nose_y, 8.5, 6.5, nose)
            draw_cat_open_mouth(buf, cx, my, mouth, tongue, tongue_hi)

    elif idx == 3:
        # 3: Sleepy (— ω — cozy snooze closed arcs; also single-slot Blink!)
        add_cheeks(deep=False)
        for ex in (ex_l, ex_r):
            arc = quad_bezier((ex - 18, ey + 2), (ex, ey + 15), (ex + 18, ey + 2))
            draw_thick_polyline(buf, arc, 9.5, ink)
        if is_dog:
            draw_dog_lambda_mouth(buf, cx, nose_y, nose, mouth)
        else:
            draw_ellipse(buf, cx, nose_y, 8.0, 6.0, nose)
            draw_w_mouth(buf, cx, my + 2, mouth, span=26.0, dip=14.0, radius=8.2)

    elif idx == 4:
        # 4: Surprised (• o • wide alert bean eyes + cute round 'o' mouth)
        add_cheeks(deep=False)
        draw_ellipse(buf, ex_l, ey - 3, dot_rx * 1.14, dot_ry * 1.16, ink)
        draw_ellipse(buf, ex_r, ey - 3, dot_rx * 1.14, dot_ry * 1.16, ink)
        draw_ellipse(buf, cx, nose_y - 2, 11.0 if is_dog else 8.0, 9.0 if is_dog else 6.0, nose)
        draw_ellipse(buf, cx, my + 8, 17.5, 23.0, mouth)
        draw_ellipse(buf, cx, my + 10, 10.5, 14.0, tongue)

    elif idx == 5:
        # 5: Cry (Wronged droopy brows + watery eyes + KuonRei cyan teardrops + quivering pout)
        add_cheeks(deep=False)
        draw_ellipse(buf, ex_l, ey + 6, dot_rx * 0.96, dot_ry * 0.94, ink)
        draw_ellipse(buf, ex_r, ey + 6, dot_rx * 0.96, dot_ry * 0.94, ink)
        draw_thick_polyline(buf, [(ex_l - 18, ey - 16), (ex_l + 15, ey - 32)], 9.5, ink)
        draw_thick_polyline(buf, [(ex_r - 15, ey - 32), (ex_r + 18, ey - 16)], 9.5, ink)
        draw_ellipse(buf, ex_l - 17, ey + 26, 9.5, 13.5, tear)
        draw_ellipse(buf, ex_r + 17, ey + 26, 9.5, 13.5, tear)
        draw_ellipse(buf, cx, nose_y, 10.5 if is_dog else 8.0, 8.5 if is_dog else 6.0, nose)
        pout = quad_bezier((cx - 26, my + 18), (cx, my - 8), (cx + 26, my + 18))
        draw_thick_polyline(buf, pout, 9.2, mouth)

    elif idx == 6:
        # 6: Angry (Puffed fluffy anger: bold inward V-brows + puffed frown + deeper blush!)
        add_cheeks(deep=True, angry=True)
        draw_ellipse(buf, ex_l, ey + 6, dot_rx * 0.98, dot_ry * 0.94, ink)
        draw_ellipse(buf, ex_r, ey + 6, dot_rx * 0.98, dot_ry * 0.94, ink)
        draw_thick_polyline(buf, [(ex_l - 20, ey - 28), (ex_l + 18, ey - 10)], 10.5, ink)
        draw_thick_polyline(buf, [(ex_r + 20, ey - 28), (ex_r - 18, ey - 10)], 10.5, ink)
        draw_ellipse(buf, cx, nose_y, 10.5 if is_dog else 8.0, 8.5 if is_dog else 6.0, nose)
        frown = quad_bezier((cx - 26, my + 15), (cx, my - 10), (cx + 26, my + 15))
        draw_thick_polyline(buf, frown, 9.6, mouth)

    elif idx == 7:
        # 7: Dizzy (@ @ spiral dizzy eyes + rosy blush + wavy mouth)
        add_cheeks(deep=True)
        draw_spiral_eye(buf, ex_l, ey + 2, ink, radius_max=28.0)
        draw_spiral_eye(buf, ex_r, ey + 2, ink, radius_max=28.0)
        draw_ellipse(buf, cx, nose_y, 10.0 if is_dog else 7.5, 8.0 if is_dog else 5.8, nose)
        wavy = [(cx - 26, my + 12), (cx - 13, my - 2), (cx, my + 12), (cx + 13, my - 2), (cx + 26, my + 12)]
        draw_thick_polyline(buf, wavy, 8.8, mouth)

    return downsample_box_4x(buf)


def build_face_atlases():
    for tag, is_dog in [("Cat", False), ("Dog", True)]:
        atlas = np.zeros((128, 256, 4), dtype=np.uint8)
        for idx in range(8):
            cell = build_expression_cell(idx, is_dog=is_dog)
            c = idx % 4
            r = idx // 4
            atlas[r * 64:(r + 1) * 64, c * 64:(c + 1) * 64, :] = cell
        out = os.path.join(OUT_DIR, f"Tex_Face_Lingjuli_{tag}_Sheet.png")
        write_png(out, atlas)
        print(f"FACE_ATLAS_OK: {os.path.basename(out)} ({os.path.getsize(out)} B)")

        # 4x visual preview over warm milk-white fur
        bg = np.array([247, 245, 242], dtype=np.float32)
        a = atlas[:, :, 3:4].astype(np.float32) / 255.0
        comp = np.clip(atlas[:, :, :3] * a + bg * (1.0 - a), 0, 255).astype(np.uint8)
        prev = np.repeat(np.repeat(comp, 4, axis=0), 4, axis=1)
        for gx in (256, 512, 768):
            prev[:, gx - 1:gx + 1, :] = [166, 137, 122]
        prev[255:257, :, :] = [166, 137, 122]
        os.makedirs(PREVIEW_DIR, exist_ok=True)
        write_png(os.path.join(PREVIEW_DIR, f"Preview_Lingjuli_{tag}_8Expressions.png"), prev)


def build_fx_strips():
    """Builds 3 signature 384x64 (6x1, 64x64/frame) 12 FPS '数字生命.exe' pixel FX strips!"""
    CYAN_DEEP = ( 56, 198, 214, 255)  # Vivid cyan pixel heart border (ref lingjuli_01!)
    CYAN_FILL = (178, 244, 250, 255)  # Bright pastel cyan heart fill
    CYAN_SOFT = (118, 224, 236, 232)  # Binary '0'/'1' glowing cyan digits
    CYAN_FADE = (146, 232, 242, 168)  # Trailing fade pixels
    WHITE_HI  = (248, 254, 255, 255)  # Crisp sparkle core

    def put(sheet, f, x, y, col):
        if 0 <= x < 64 and 0 <= y < 64:
            sheet[y, f * 64 + x] = col

    def fill_block(sheet, f, x, y, sz, col):
        for dy in range(sz):
            for dx in range(sz):
                put(sheet, f, x + dx, y + dy, col)

    def draw_bitmap(sheet, f, ox, oy, rows, scale, cmap):
        for ry, row in enumerate(rows):
            for rx, ch in enumerate(row):
                if ch in cmap:
                    fill_block(sheet, f, ox + rx * scale, oy + ry * scale, scale, cmap[ch])

    HEART_BMP = [
        ".OO.OO.",
        "OFFOFFO",
        "OFWFFFO",
        "OFFFFFO",
        ".OFOFO.",
        "..OFO..",
        "...O...",
    ]
    DIGIT_0 = [
        ".CC.",
        "C..C",
        "C..C",
        "C..C",
        ".CC.",
    ]
    DIGIT_1 = [
        ".C.",
        "CC.",
        ".C.",
        ".C.",
        "CCC",
    ]
    LETTER_Z = [
        "CCCC",
        "..C.",
        ".C..",
        "CCCC",
    ]
    STAR4 = [
        "..W..",
        ".WCW.",
        "WCCWC",
        ".WCW.",
        "..W..",
    ]

    cmap_heart = {"O": CYAN_DEEP, "F": CYAN_FILL, "W": WHITE_HI}
    cmap_heart_fade = {"O": CYAN_SOFT, "F": CYAN_FADE, "W": CYAN_FILL}
    cmap_dig = {"C": CYAN_DEEP}
    cmap_dig_soft = {"C": CYAN_SOFT}
    cmap_dig_fade = {"C": CYAN_FADE}
    cmap_star = {"W": WHITE_HI, "C": CYAN_SOFT}

    # 1. Tex_Lingjuli_DigitalHeartFX.png: Rising cyan pixel heart + floating '0'/'1' binary digits!
    s1 = np.zeros((64, 384, 4), dtype=np.uint8)
    # Frame 0: Heart spawns low + tiny '0'
    draw_bitmap(s1, 0, 22, 38, HEART_BMP, 3, cmap_heart)
    draw_bitmap(s1, 0,  8, 44, DIGIT_0, 2, cmap_dig_soft)
    # Frame 1: Heart rises + '1' appears right + '0' floats up left
    draw_bitmap(s1, 1, 18, 28, HEART_BMP, 4, cmap_heart)
    draw_bitmap(s1, 1,  6, 32, DIGIT_0, 2, cmap_dig)
    draw_bitmap(s1, 1, 50, 38, DIGIT_1, 2, cmap_dig_soft)
    # Frame 2: Peak big cyan pixel heart + both '0' & '1' + star sparkle
    draw_bitmap(s1, 2, 18, 20, HEART_BMP, 4, cmap_heart)
    draw_bitmap(s1, 2,  4, 20, DIGIT_0, 2, cmap_dig)
    draw_bitmap(s1, 2, 50, 24, DIGIT_1, 2, cmap_dig)
    draw_bitmap(s1, 2, 44,  8, STAR4, 2, cmap_star)
    # Frame 3: Floating slightly higher, second '0' spawns below
    draw_bitmap(s1, 3, 18, 14, HEART_BMP, 4, cmap_heart)
    draw_bitmap(s1, 3,  6, 12, DIGIT_1, 2, cmap_dig_soft)
    draw_bitmap(s1, 3, 48, 16, DIGIT_0, 2, cmap_dig)
    draw_bitmap(s1, 3, 12, 42, STAR4, 2, cmap_star)
    # Frame 4: Gently shrinking & rising
    draw_bitmap(s1, 4, 22, 10, HEART_BMP, 3, cmap_heart)
    draw_bitmap(s1, 4, 48, 10, DIGIT_0, 2, cmap_dig_soft)
    draw_bitmap(s1, 4,  8, 26, DIGIT_1, 2, cmap_dig_fade)
    # Frame 5: Fading digital pixel mist
    draw_bitmap(s1, 5, 22,  6, HEART_BMP, 3, cmap_heart_fade)
    draw_bitmap(s1, 5, 48,  6, DIGIT_1, 2, cmap_dig_fade)
    fill_block(s1, 5, 16, 14, 3, CYAN_FADE)
    out1 = os.path.join(OUT_DIR, "Tex_Lingjuli_DigitalHeartFX.png")
    write_png(out1, s1)

    # 2. Tex_Lingjuli_SleepZzzFX.png: Cozy floating Zzz + binary '0'/'1' dream bubbles!
    s2 = np.zeros((64, 384, 4), dtype=np.uint8)
    draw_bitmap(s2, 0, 24, 42, LETTER_Z, 2, cmap_dig_soft)
    draw_bitmap(s2, 1, 20, 32, LETTER_Z, 3, cmap_dig)
    draw_bitmap(s2, 1, 42, 42, DIGIT_0,  2, cmap_dig_soft)
    draw_bitmap(s2, 2, 16, 22, LETTER_Z, 3, cmap_dig)
    draw_bitmap(s2, 2, 38, 30, LETTER_Z, 2, cmap_dig_soft)
    draw_bitmap(s2, 2, 48, 18, DIGIT_0,  2, cmap_dig_soft)
    draw_bitmap(s2, 3, 14, 14, LETTER_Z, 3, cmap_dig)
    draw_bitmap(s2, 3, 36, 20, LETTER_Z, 3, cmap_dig_soft)
    draw_bitmap(s2, 3, 18, 42, DIGIT_1,  2, cmap_dig_soft)
    draw_bitmap(s2, 4, 16,  8, LETTER_Z, 2, cmap_dig_soft)
    draw_bitmap(s2, 4, 38, 12, LETTER_Z, 3, cmap_dig_fade)
    draw_bitmap(s2, 4, 22, 32, DIGIT_0,  2, cmap_dig_fade)
    draw_bitmap(s2, 5, 38,  8, LETTER_Z, 2, cmap_dig_fade)
    draw_bitmap(s2, 5, 22, 20, DIGIT_1,  2, cmap_dig_fade)
    out2 = os.path.join(OUT_DIR, "Tex_Lingjuli_SleepZzzFX.png")
    write_png(out2, s2)

    # 3. Tex_Lingjuli_DizzyGlitchFX.png: Orbiting cyan pixel stars + '0'/'1' glitch sparks!
    s3 = np.zeros((64, 384, 4), dtype=np.uint8)
    for f in range(6):
        ang0 = (f / 6.0) * 2.0 * math.pi
        for k in range(3):
            a = ang0 + k * (2.0 * math.pi / 3.0)
            sx = int(round(32 + 20 * math.cos(a))) - 5
            sy = int(round(30 + 9 * math.sin(a))) - 5
            if k == 0:
                draw_bitmap(s3, f, sx, sy, STAR4, 2, cmap_star)
            elif k == 1:
                draw_bitmap(s3, f, sx, sy, DIGIT_0, 2, cmap_dig)
            else:
                draw_bitmap(s3, f, sx, sy, DIGIT_1, 2, cmap_dig_soft)
    out3 = os.path.join(OUT_DIR, "Tex_Lingjuli_DizzyGlitchFX.png")
    write_png(out3, s3)

    print(f"FX_STRIPS_OK: DigitalHeart ({os.path.getsize(out1)} B), SleepZzz ({os.path.getsize(out2)} B), DizzyGlitch ({os.path.getsize(out3)} B)")


if __name__ == "__main__":
    os.makedirs(OUT_DIR, exist_ok=True)
    build_palettes()
    build_face_atlases()
    build_fx_strips()
