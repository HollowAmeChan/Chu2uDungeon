#!/usr/bin/env python3
"""
High-craft Supersampled Vector-to-Pixel 8-Expression Face Atlas Generator for Sumire (枝堇).
Authors each expression on a 256x256 smooth supersampled canvas (1024x512 master row sheet),
then downsamples & cleans alpha into a crisp 256x128 (64x64 per cell, 4x2) RGBA FacePlate atlas!

Matches Chu2uDungeon SOP v2.0 golden visual constants:
  - Matte no-highlight blue-violet gradient eyes (sparkle_level = 0)
  - Bold upper eyelashes and thickened brows (14-18px supersampled, readable through hair at 53 px/m)
  - Minimal clean mouths at natural lower cheek height

Expressions (4 cols x 2 rows):
  Row 0: 0:Idle, 1:Blink, 2:Happy, 3:Battle
  Row 1: 4:Surprised, 5:Hurt, 6:Sleepy, 7:Smug
"""

import argparse
import math
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

# Cohesive cool-toned gothic-violet chibi palette for Sumire
SKIN_BG   = (248, 222, 212)
LASH      = ( 48,  34,  62, 255)   # deep plum-indigo lash & brows
LASH_SOFT = ( 86,  68, 108, 255)   # softer lower lash rim
IRIS_DARK = ( 54,  42, 128, 255)   # deep indigo upper shadow / pupil
IRIS_TOP  = ( 78,  62, 178, 255)   # rich royal violet-blue upper iris
IRIS_MID  = ( 86, 134, 226, 255)   # periwinkle-azure mid iris
IRIS_BOT  = (114, 184, 246, 255)   # luminous sky-blue lower iris
IRIS_GLOW = (158, 214, 252, 255)   # soft inner lower sky glow
SCLERA    = (250, 248, 254, 255)   # cool off-white sclera
SCLERA_SH = (218, 212, 232, 255)   # subtle cool lavender lid shadow
BLUSH     = (242, 146, 170, 145)   # soft cool rose blush
MOUTH_LN  = ( 76,  52,  74, 255)   # crisp dark plum mouth line
MOUTH_IN  = (224, 114, 144, 255)   # clean rose-berry open mouth interior
TEAR_GL   = (210, 242, 255, 230)   # tiny bright tear-bead glint for Hurt


def draw_thick_curve(draw, pts, width, color):
    if len(pts) < 2:
        return
    r = width * 0.5
    for i in range(len(pts) - 1):
        x0, y0 = pts[i]
        x1, y1 = pts[i + 1]
        steps = max(2, int(math.hypot(x1 - x0, y1 - y0) * 1.5))
        for s in range(steps + 1):
            t = s / float(steps)
            x = x0 + (x1 - x0) * t
            y = y0 + (y1 - y0) * t
            draw.ellipse([x - r, y - r, x + r, y + r], fill=color)


def draw_tapered_curve(draw, pts, w_start, w_mid, w_end, color):
    if len(pts) < 2:
        return
    dense = []
    for i in range(len(pts) - 1):
        x0, y0 = pts[i]
        x1, y1 = pts[i + 1]
        steps = max(4, int(math.hypot(x1 - x0, y1 - y0) * 2.0))
        for s in range(steps):
            t = s / float(steps)
            dense.append((x0 + (x1 - x0) * t, y0 + (y1 - y0) * t))
    dense.append(pts[-1])
    n = max(1, len(dense) - 1)
    for idx, (x, y) in enumerate(dense):
        u = idx / float(n)
        if u < 0.5:
            t = u * 2.0
            w = w_start + (w_mid - w_start) * math.sin(t * math.pi * 0.5)
        else:
            t = (u - 0.5) * 2.0
            w = w_end + (w_mid - w_end) * math.cos(t * math.pi * 0.5)
        r = max(1.0, w * 0.5)
        draw.ellipse([x - r, y - r, x + r, y + r], fill=color)


def quad_bezier(p0, p1, p2, n=24):
    pts = []
    for i in range(n + 1):
        t = i / float(n)
        u = 1.0 - t
        x = u * u * p0[0] + 2 * u * t * p1[0] + t * t * p2[0]
        y = u * u * p0[1] + 2 * u * t * p1[1] + t * t * p2[1]
        pts.append((x, y))
    return pts


def draw_blush_oval(cell_img, cx, cy, rx=22, ry=11, alpha=140, hatches=False):
    layer = Image.new("RGBA", cell_img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    d.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=(242, 146, 170, alpha))
    layer = layer.filter(ImageFilter.GaussianBlur(radius=4.5))
    cell_img.alpha_composite(layer)
    if hatches:
        hd = ImageDraw.Draw(cell_img)
        for dx in (-9, 0, 9):
            draw_thick_curve(hd, [(cx + dx + 3, cy - 4), (cx + dx - 3, cy + 4)], 3.2, (232, 110, 140, 180))


def draw_sumire_eye(
    cell_img,
    side,
    top_y=64,
    eye_h=118,
    lid_drop=0,
    lash_tilt=0,
    pupil_scale=1.0,
):
    """
    Renders Sumire's matte no-highlight blue-violet gradient chibi eye (sparkle_level = 0).
    """
    draw = ImageDraw.Draw(cell_img)
    ex0 = 24 if side < 0 else 156
    ex1 = ex0 + 76
    ey0 = top_y + lid_drop
    ey1 = top_y + eye_h

    draw.rounded_rectangle([ex0 + 2, ey0 + 10, ex1 - 2, ey1], radius=10, fill=SCLERA)
    draw.rectangle([ex0 + 2, ey0 + 10, ex1 - 2, min(ey1, ey0 + 26)], fill=SCLERA_SH)

    if side < 0:
        ix0, ix1 = ex0 + 16, ex1 - 2
    else:
        ix0, ix1 = ex0 + 2, ex1 - 16
    iy0 = ey0 + 14
    iy1 = ey1 - 2
    ih = max(12, iy1 - iy0)

    iris_mask = Image.new("L", cell_img.size, 0)
    md = ImageDraw.Draw(iris_mask)
    md.rounded_rectangle([ix0, iy0, ix1, iy1], radius=10, fill=255)

    iris_layer = Image.new("RGBA", cell_img.size, (0, 0, 0, 0))
    idraw = ImageDraw.Draw(iris_layer)
    b1 = iy0 + int(ih * 0.24)
    b2 = iy0 + int(ih * 0.56)
    b3 = iy0 + int(ih * 0.80)
    idraw.rectangle([ix0, iy0, ix1, b1], fill=IRIS_DARK)
    idraw.rectangle([ix0, b1, ix1, b2], fill=IRIS_TOP)
    idraw.rectangle([ix0, b2, ix1, b3], fill=IRIS_MID)
    idraw.rectangle([ix0, b3, ix1, iy1], fill=IRIS_BOT)

    pcx = (ix0 + ix1) * 0.5
    pcy = iy0 + ih * 0.44
    prx = (ix1 - ix0) * 0.24 * pupil_scale
    pry = ih * 0.20 * pupil_scale
    idraw.ellipse([pcx - prx, pcy - pry, pcx + prx, pcy + pry], fill=IRIS_DARK)

    # Luminous sky-blue lower crescent glow (matte, zero white specular highlight dots)
    idraw.ellipse([ix0 + 10, iy1 - int(ih * 0.26), ix1 - 10, iy1 - 2], fill=IRIS_GLOW)

    cell_img.paste(iris_layer, (0, 0), iris_mask)

    draw_thick_curve(draw, [(ix0 + 4, iy1 + 1), (ix1 - 4, iy1 + 1)], 3.5, LASH_SOFT)

    inner_x = ex1 + 2 if side < 0 else ex0 - 2
    outer_x = ex0 - 6 if side < 0 else ex1 + 6
    y_in = ey0 + 10 + lash_tilt
    y_mid = ey0 + 6
    y_out = ey0 + 11 - lash_tilt * 0.5

    lash_pts = quad_bezier((outer_x, y_out), ((outer_x + inner_x) * 0.5, y_mid - 3), (inner_x, y_in), n=20)
    draw_tapered_curve(draw, lash_pts, 13.0, 22.0, 16.0, LASH)

    flick_x = outer_x - 4 if side < 0 else outer_x + 4
    flick_y = y_out + 4
    draw_tapered_curve(draw, [(outer_x, y_out), (flick_x, flick_y)], 10.0, 6.5, 2.5, LASH)


def draw_delicate_u_smile(draw, cx=128, cy=202, half_w=12, depth=7, stroke=5.0):
    pts = quad_bezier((cx - half_w, cy), (cx, cy + depth * 1.8), (cx + half_w, cy), n=18)
    draw_tapered_curve(draw, pts, stroke * 0.7, stroke, stroke * 0.7, MOUTH_LN)


def render_expression_cell(idx):
    cell = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    draw = ImageDraw.Draw(cell)

    if idx == 0:
        # 0: IDLE - Calm matte blue-violet eyes + natural lower u smile
        draw_blush_oval(cell, 34, 190, rx=18, ry=9, alpha=85)
        draw_blush_oval(cell, 222, 190, rx=18, ry=9, alpha=85)
        draw_sumire_eye(cell, -1, top_y=64, eye_h=118)
        draw_sumire_eye(cell, +1, top_y=64, eye_h=118)
        draw_delicate_u_smile(draw, cx=128, cy=202, half_w=12, depth=7, stroke=5.0)

    elif idx == 1:
        # 1: BLINK - Smooth thickened closed eyelash arcs + minimal u smile
        draw_blush_oval(cell, 34, 190, rx=18, ry=9, alpha=90)
        draw_blush_oval(cell, 222, 190, rx=18, ry=9, alpha=90)
        for side in (-1, +1):
            ex0 = 18 if side < 0 else 158
            ex1 = ex0 + 80
            outer_x = ex0 - 4 if side < 0 else ex1 + 4
            inner_x = ex1 - 2 if side < 0 else ex0 + 2
            mid_x = (outer_x + inner_x) * 0.5
            pts = quad_bezier((outer_x, 140), (mid_x, 158), (inner_x, 144), n=24)
            draw_tapered_curve(draw, pts, 7.0, 15.0, 8.0, LASH)
            pts_lo = quad_bezier((outer_x + (12 if side < 0 else -12), 156), (mid_x, 166), (inner_x - (10 if side < 0 else -10), 156), n=16)
            draw_tapered_curve(draw, pts_lo, 2.0, 4.0, 2.0, LASH_SOFT)
        draw_delicate_u_smile(draw, cx=128, cy=202, half_w=13, depth=7, stroke=5.0)

    elif idx == 2:
        # 2: HAPPY - Bold '^ ^' joyful arcs + blush + clean flat 'D' smile
        draw_blush_oval(cell, 38, 188, rx=26, ry=13, alpha=160, hatches=True)
        draw_blush_oval(cell, 218, 188, rx=26, ry=13, alpha=160, hatches=True)
        for side in (-1, +1):
            ex0 = 24 if side < 0 else 156
            ex1 = ex0 + 76
            mid_x = (ex0 + ex1) * 0.5
            pts = quad_bezier((ex0 - 4, 152), (mid_x, 102), (ex1 + 4, 152), n=28)
            draw_tapered_curve(draw, pts, 8.0, 18.0, 8.0, LASH)
        draw.chord([110, 178, 146, 222], start=0, end=180, fill=MOUTH_IN)
        draw_thick_curve(draw, [(110, 200), (146, 200)], 5.5, MOUTH_LN)

    elif idx == 3:
        # 3: BATTLE - Sharp matte eyes + bold angled brows (14-18px) + firm short line mouth
        draw_blush_oval(cell, 34, 192, rx=18, ry=9, alpha=95)
        draw_blush_oval(cell, 222, 192, rx=18, ry=9, alpha=95)
        draw_sumire_eye(cell, -1, top_y=70, eye_h=112, lash_tilt=8, pupil_scale=0.95)
        draw_sumire_eye(cell, +1, top_y=70, eye_h=112, lash_tilt=8, pupil_scale=0.95)
        draw_tapered_curve(draw, quad_bezier((26, 40), (64, 46), (104, 62), n=18), 11.0, 18.0, 13.0, LASH)
        draw_tapered_curve(draw, quad_bezier((230, 40), (192, 46), (152, 62), n=18), 11.0, 18.0, 13.0, LASH)
        draw_thick_curve(draw, [(117, 206), (139, 204)], 6.5, MOUTH_LN)

    elif idx == 4:
        # 4: SURPRISED - Slightly taller matte eyes + bold raised brows + clean small 'o' mouth
        draw_blush_oval(cell, 34, 194, rx=20, ry=10, alpha=110)
        draw_blush_oval(cell, 222, 194, rx=20, ry=10, alpha=110)
        draw_sumire_eye(cell, -1, top_y=58, eye_h=126, pupil_scale=0.68)
        draw_sumire_eye(cell, +1, top_y=58, eye_h=126, pupil_scale=0.68)
        draw_tapered_curve(draw, quad_bezier((32, 38), (62, 24), (92, 34), n=16), 10.0, 16.0, 10.0, LASH)
        draw_tapered_curve(draw, quad_bezier((164, 34), (194, 24), (224, 38), n=16), 10.0, 16.0, 10.0, LASH)
        draw.ellipse([117, 197, 139, 221], fill=MOUTH_IN)

    elif idx == 5:
        # 5: HURT - Bold '> <' chevrons + bold worried brows + tear glint + clean inverted-arc '∩' mouth
        draw_blush_oval(cell, 40, 188, rx=26, ry=13, alpha=165, hatches=True)
        draw_blush_oval(cell, 216, 188, rx=26, ry=13, alpha=165, hatches=True)
        draw_tapered_curve(draw, quad_bezier((26, 84), (60, 74), (96, 56), n=16), 9.0, 15.0, 10.0, LASH)
        draw_tapered_curve(draw, quad_bezier((230, 84), (196, 74), (160, 56), n=16), 9.0, 15.0, 10.0, LASH)
        draw_tapered_curve(draw, quad_bezier((26, 104), (66, 120), (98, 136), n=18), 8.0, 16.0, 13.0, LASH)
        draw_tapered_curve(draw, quad_bezier((98, 136), (62, 152), (26, 168), n=18), 13.0, 16.0, 8.0, LASH)
        draw_tapered_curve(draw, quad_bezier((230, 104), (190, 120), (158, 136), n=18), 8.0, 16.0, 13.0, LASH)
        draw_tapered_curve(draw, quad_bezier((158, 136), (194, 152), (230, 168), n=18), 13.0, 16.0, 8.0, LASH)
        draw.ellipse([14, 156, 32, 172], fill=TEAR_GL)
        draw.ellipse([224, 156, 242, 172], fill=TEAR_GL)
        pout = quad_bezier((114, 214), (128, 198), (142, 214), n=16)
        draw_tapered_curve(draw, pout, 5.0, 7.0, 5.0, MOUTH_LN)

    elif idx == 6:
        # 6: SLEEPY - Half-droopy matte eyes + bold drowsy brows + minimal dot mouth
        draw_blush_oval(cell, 38, 192, rx=24, ry=12, alpha=130)
        draw_blush_oval(cell, 218, 192, rx=24, ry=12, alpha=130)
        draw_sumire_eye(cell, -1, top_y=64, eye_h=118, lid_drop=38, lash_tilt=-5, pupil_scale=0.85)
        draw_sumire_eye(cell, +1, top_y=64, eye_h=118, lid_drop=38, lash_tilt=-5, pupil_scale=0.85)
        draw_tapered_curve(draw, quad_bezier((28, 86), (62, 76), (96, 70), n=16), 9.0, 14.0, 9.0, LASH)
        draw_tapered_curve(draw, quad_bezier((228, 86), (194, 76), (160, 70), n=16), 9.0, 14.0, 9.0, LASH)
        draw.ellipse([121, 202, 135, 216], fill=MOUTH_LN)

    elif idx == 7:
        # 7: SMUG - Half-lidded playful matte eyes + bold cheeky brows + crisp compact ':3' cat mouth
        draw_blush_oval(cell, 38, 190, rx=22, ry=11, alpha=135)
        draw_blush_oval(cell, 218, 190, rx=22, ry=11, alpha=135)
        draw_sumire_eye(cell, -1, top_y=64, eye_h=118, lid_drop=20, lash_tilt=5, pupil_scale=0.92)
        draw_sumire_eye(cell, +1, top_y=64, eye_h=118, lid_drop=20, lash_tilt=5, pupil_scale=0.92)
        draw_tapered_curve(draw, quad_bezier((28, 56), (64, 52), (100, 62), n=16), 10.0, 15.0, 10.0, LASH)
        draw_tapered_curve(draw, quad_bezier((228, 48), (192, 46), (156, 62), n=16), 10.0, 15.0, 10.0, LASH)
        cat_l = quad_bezier((110, 202), (119, 216), (128, 204), n=12)
        cat_r = quad_bezier((128, 204), (137, 216), (146, 202), n=12)
        draw_tapered_curve(draw, cat_l, 5.5, 7.0, 5.5, MOUTH_LN)
        draw_tapered_curve(draw, cat_r, 5.5, 7.0, 5.5, MOUTH_LN)

    return cell


def build_face_atlas(out_atlas_path, out_preview_path=None, cell_size=64):
    master = Image.new("RGBA", (256 * 4, 256 * 2), (0, 0, 0, 0))
    for idx in range(8):
        cx = idx % 4
        cy = idx // 4
        cell = render_expression_cell(idx)
        master.paste(cell, (cx * 256, cy * 256))

    atlas = master.resize((cell_size * 4, cell_size * 2), Image.LANCZOS)
    arr = np.array(atlas, dtype=np.uint8)
    a = arr[:, :, 3]
    arr[:, :, 3] = np.where(a < 32, 0, np.where(a > 215, 255, a))
    atlas_clean = Image.fromarray(arr)
    os.makedirs(os.path.dirname(os.path.abspath(out_atlas_path)), exist_ok=True)
    atlas_clean.save(out_atlas_path, "PNG", optimize=True)

    if out_preview_path:
        names = ["0:Idle", "1:Blink", "2:Happy", "3:Battle", "4:Surprised", "5:Hurt", "6:Sleepy", "7:Smug"]
        w_p, h_p = 1024, 560
        prev = Image.new("RGBA", (w_p, h_p), (28, 25, 36, 255))
        skin_bg = Image.new("RGBA", (1024, 512), SKIN_BG + (255,))
        pix_up = atlas_clean.resize((1024, 512), Image.NEAREST)
        skin_bg.alpha_composite(pix_up)
        prev.paste(skin_bg, (0, 48))
        dr = ImageDraw.Draw(prev)
        dr.text((14, 14), f"Sumire 8-Expression Pixel Atlas ({cell_size*4}x{cell_size*2}, {cell_size}x{cell_size}/cell) - Matte Blue-Violet Eyes", fill=(228, 220, 250, 255))
        for idx, nm in enumerate(names):
            cx = (idx % 4) * 256
            cy = 48 + (idx // 4) * 256
            dr.rectangle([cx, cy, cx + 255, cy + 255], outline=(160, 140, 195, 180), width=1)
            dr.rectangle([cx + 4, cy + 4, cx + 96, cy + 22], fill=(42, 34, 54, 210))
            dr.text((cx + 10, cy + 7), nm, fill=(246, 240, 252, 255))
        prev.convert("RGB").save(out_preview_path, "PNG")

    print(f"FACE_ATLAS_OK -> {out_atlas_path} ({os.path.getsize(out_atlas_path)} bytes, {cell_size*4}x{cell_size*2})")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", required=True)
    parser.add_argument("--preview", default=None)
    parser.add_argument("--cell-size", type=int, default=64)
    args = parser.parse_args()
    build_face_atlas(args.out, args.preview, args.cell_size)
