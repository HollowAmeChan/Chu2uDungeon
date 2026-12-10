#!/usr/bin/env python3
"""
Shared Supersampled Vector-to-Pixel Dual Face Atlas Generator for Chu2uDungeon.
Generates:
  1) Common 4x4 Atlas (256x256, 64x64/cell, slots 0..15):
     0:Idle, 1:Blink, 2:Happy, 3:Battle, 4:Surprised, 5:Hurt, 6:Sleepy, 7:Smug,
     8:SweatPanic, 9:Angry, 10:Cry, 11:Dizzy, 12:DefeatKO, 13:ShyBlush, 14:Starry, 15:Blank
  2) Unique 4x2 Atlas (256x128, 64x64/cell, slots 16..23) via character-specific render callback!

Strictly adheres to Chu2uDungeon SOP v2.5:
  - NO realistic specular circular catchlight dots on eyes (matte gradient irises & flat geometric symbol eyes)
  - Bold thickened eyelashes & brows readable at 53 px/m + 34 deg pitch through Stencil Hair
  - Locked canonical eye layout (ex0 = 24 / 156, eye_w = 76, top_y = 64, eye_h = 118 on 256x256 cell)
"""

import math
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

COMMON_NAMES = [
    "0:Idle", "1:Blink", "2:Happy", "3:Battle",
    "4:Surprised", "5:Hurt", "6:Sleepy", "7:Smug",
    "8:SweatPanic", "9:Angry", "10:Cry", "11:Dizzy",
    "12:DefeatKO", "13:ShyBlush", "14:Starry", "15:Blank",
]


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
        pts.append((
            u * u * p0[0] + 2 * u * t * p1[0] + t * t * p2[0],
            u * u * p0[1] + 2 * u * t * p1[1] + t * t * p2[1],
        ))
    return pts


def draw_blush_oval(cell_img, pal, cx, cy, rx=22, ry=11, alpha=140, hatches=False):
    br, bg, bb = pal["blush_rgb"]
    # Keep transparent background in blush RGB so GaussianBlur never introduces gray/black fringe!
    layer = Image.new("RGBA", cell_img.size, (br, bg, bb, 0))
    d = ImageDraw.Draw(layer)
    d.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=(br, bg, bb, alpha))
    layer = layer.filter(ImageFilter.GaussianBlur(radius=4.5))
    cell_img.alpha_composite(layer)
    if hatches:
        hd = ImageDraw.Draw(cell_img)
        hr, hg, hb = pal["blush_hatch_rgb"]
        for dx in (-9, 0, 9):
            draw_thick_curve(hd, [(cx + dx + 3, cy - 4), (cx + dx - 3, cy + 4)], 3.4, (hr, hg, hb, 195))


def draw_chibi_eye(
    cell_img,
    pal,
    side,
    top_y=64,
    eye_h=118,
    lid_drop=0,
    lash_tilt=0,
    pupil_scale=1.0,
    iris_scale=1.0,
    iris_shift_x=0.0,
    iris_shift_y=0.0,
    cry_pool=False,
):
    """Renders locked-proportion matte no-highlight gradient chibi eye."""
    draw = ImageDraw.Draw(cell_img)
    ex0 = 24 if side < 0 else 156
    ex1 = ex0 + 76
    ey0 = top_y + lid_drop
    ey1 = top_y + eye_h

    draw.rounded_rectangle([ex0 + 2, ey0 + 10, ex1 - 2, ey1], radius=10, fill=pal["sclera"])
    draw.rectangle([ex0 + 2, ey0 + 10, ex1 - 2, min(ey1, ey0 + 26)], fill=pal["sclera_sh"])

    inset_in = pal.get("iris_inset_inner", 16)
    inset_out = pal.get("iris_inset_outer", 2)
    if side < 0:
        ix0, ix1 = ex0 + inset_in, ex1 - inset_out
    else:
        ix0, ix1 = ex0 + inset_out, ex1 - inset_in
    iy0 = ey0 + 14
    iy1 = ey1 - 2

    if iris_scale < 0.99:
        icx = (ix0 + ix1) * 0.5 + iris_shift_x
        icy = (iy0 + iy1) * 0.5 + iris_shift_y
        hw = (ix1 - ix0) * 0.5 * iris_scale
        hh = (iy1 - iy0) * 0.5 * iris_scale
        ix0, ix1 = int(icx - hw), int(icx + hw)
        iy0, iy1 = int(icy - hh), int(icy + hh)
    else:
        ix0 += int(iris_shift_x)
        ix1 += int(iris_shift_x)
        iy0 += int(iris_shift_y)
        iy1 += int(iris_shift_y)

    ih = max(12, iy1 - iy0)

    iris_mask = Image.new("L", cell_img.size, 0)
    md = ImageDraw.Draw(iris_mask)
    md.rounded_rectangle([ix0, iy0, ix1, iy1], radius=max(6, int(10 * iris_scale)), fill=255)

    iris_layer = Image.new("RGBA", cell_img.size, (0, 0, 0, 0))
    idraw = ImageDraw.Draw(iris_layer)
    b1 = iy0 + int(ih * 0.24)
    b2 = iy0 + int(ih * 0.56)
    b3 = iy0 + int(ih * 0.80)
    idraw.rectangle([ix0, iy0, ix1, b1], fill=pal["iris_dark"])
    idraw.rectangle([ix0, b1, ix1, b2], fill=pal["iris_top"])
    idraw.rectangle([ix0, b2, ix1, b3], fill=pal["iris_mid"])
    idraw.rectangle([ix0, b3, ix1, iy1], fill=pal["iris_bot"])

    pcx = (ix0 + ix1) * 0.5
    pcy = iy0 + ih * 0.44
    prx = (ix1 - ix0) * 0.24 * pupil_scale
    pry = ih * 0.20 * pupil_scale
    idraw.ellipse([pcx - prx, pcy - pry, pcx + prx, pcy + pry], fill=pal["iris_dark"])
    idraw.ellipse([ix0 + 8, iy1 - int(ih * 0.26), ix1 - 8, iy1 - 2], fill=pal["iris_glow"])

    cell_img.paste(iris_layer, (0, 0), iris_mask)

    if cry_pool:
        tear_col = pal["tear_pool"]
        draw.rounded_rectangle([ex0 + 2, ey1 - 24, ex1 - 2, ey1 + 2], radius=8, fill=tear_col)

    draw_thick_curve(draw, [(ix0 + 4, iy1 + 1), (ix1 - 4, iy1 + 1)], 3.5, pal["lash_soft"])

    inner_x = ex1 + 2 if side < 0 else ex0 - 2
    outer_x = ex0 - 6 if side < 0 else ex1 + 6
    y_in = ey0 + 10 + lash_tilt
    y_mid = ey0 + 6
    y_out = ey0 + 11 - lash_tilt * 0.5

    lash_pts = quad_bezier((outer_x, y_out), ((outer_x + inner_x) * 0.5, y_mid - 3), (inner_x, y_in), n=20)
    draw_tapered_curve(draw, lash_pts, 13.0, 22.0, 16.0, pal["lash"])

    flick_x = outer_x - 4 if side < 0 else outer_x + 4
    flick_y = y_out + 4
    draw_tapered_curve(draw, [(outer_x, y_out), (flick_x, flick_y)], 10.0, 6.5, 2.5, pal["lash"])


def draw_u_smile(draw, pal, cx=128, cy=202, half_w=12, depth=7, stroke=5.0):
    pts = quad_bezier((cx - half_w, cy), (cx, cy + depth * 1.8), (cx + half_w, cy), n=18)
    draw_tapered_curve(draw, pts, stroke * 0.7, stroke, stroke * 0.7, pal["mouth_ln"])


def draw_cat_w_mouth(draw, pal, cx=128, cy=202, half_w=18, depth=12, stroke=6.2):
    cat_l = quad_bezier((cx - half_w, cy), (cx - half_w * 0.5, cy + depth), (cx, cy + 2), n=12)
    cat_r = quad_bezier((cx, cy + 2), (cx + half_w * 0.5, cy + depth), (cx + half_w, cy), n=12)
    draw_tapered_curve(draw, cat_l, stroke * 0.85, stroke, stroke * 0.85, pal["mouth_ln"])
    draw_tapered_curve(draw, cat_r, stroke * 0.85, stroke, stroke * 0.85, pal["mouth_ln"])


def draw_sweat_drop(draw, pal, cx=234, cy=66, scale=1.0):
    s = scale
    pts = [
        (cx, cy - 22 * s),
        (cx - 13 * s, cy + 4 * s),
        (cx, cy + 18 * s),
        (cx + 13 * s, cy + 4 * s),
    ]
    draw.polygon(pts, fill=pal["lash"])
    draw.ellipse([cx - 13 * s, cy - 2 * s, cx + 13 * s, cy + 20 * s], fill=pal["lash"])
    inner_pts = [
        (cx, cy - 15 * s),
        (cx - 9 * s, cy + 4 * s),
        (cx, cy + 14 * s),
        (cx + 9 * s, cy + 4 * s),
    ]
    draw.polygon(inner_pts, fill=(138, 224, 255, 255))
    draw.ellipse([cx - 9 * s, cy + 0 * s, cx + 9 * s, cy + 16 * s], fill=(138, 224, 255, 255))
    draw.ellipse([cx - 4 * s, cy + 4 * s, cx + 2 * s, cy + 11 * s], fill=(228, 250, 255, 255))


def draw_flat_star(draw, cx, cy, r_outer, r_inner, points, fill_col, outline_col=None):
    draw_stretched_star(draw, cx, cy, r_outer, r_outer, r_inner, r_inner, points, fill_col, outline_col)


def draw_stretched_star(draw, cx, cy, rx_out, ry_out, rx_in, ry_in, points, fill_col, outline_col=None):
    poly = []
    for k in range(points * 2):
        ang = -math.pi * 0.5 + k * math.pi / points
        rx = rx_out if k % 2 == 0 else rx_in
        ry = ry_out if k % 2 == 0 else ry_in
        poly.append((cx + math.cos(ang) * rx, cy + math.sin(ang) * ry))
    if outline_col is not None:
        draw.polygon(poly, fill=fill_col, outline=outline_col)
    else:
        draw.polygon(poly, fill=fill_col)


def cubic_bezier(p0, p1, p2, p3, n=20):
    pts = []
    for i in range(n + 1):
        t = i / float(n)
        u = 1.0 - t
        pts.append((
            (u ** 3) * p0[0] + 3 * (u ** 2) * t * p1[0] + 3 * u * (t ** 2) * p2[0] + (t ** 3) * p3[0],
            (u ** 3) * p0[1] + 3 * (u ** 2) * t * p1[1] + 3 * u * (t ** 2) * p2[1] + (t ** 3) * p3[1],
        ))
    return pts


def draw_crisp_chibi_heart(draw, cx, cy, half_w, half_h, fill_col, outline_col=None, outline_w=13.0, cleft_frac=0.36):
    """
    Draws an unmistakable tall chibi heart engineered for 34-deg top-down compression:
    pronounced deep top V-cleft + plump upper lobes + crisp sharp bottom apex.
    """
    top_y = cy - half_h
    bot_y = cy + half_h
    cleft_y = top_y + cleft_frac * (2.0 * half_h)
    bulge_y = top_y + 0.37 * (2.0 * half_h)

    l_top = cubic_bezier((cx, cleft_y), (cx - half_w * 0.24, top_y - half_h * 0.14), (cx - half_w * 1.02, top_y - half_h * 0.04), (cx - half_w, bulge_y), 18)
    l_bot = cubic_bezier((cx - half_w, bulge_y), (cx - half_w * 0.98, cy + half_h * 0.38), (cx - half_w * 0.38, cy + half_h * 0.72), (cx, bot_y), 18)
    r_bot = cubic_bezier((cx, bot_y), (cx + half_w * 0.38, cy + half_h * 0.72), (cx + half_w * 0.98, cy + half_h * 0.38), (cx + half_w, bulge_y), 18)
    r_top = cubic_bezier((cx + half_w, bulge_y), (cx + half_w * 1.02, top_y - half_h * 0.04), (cx + half_w * 0.24, top_y - half_h * 0.14), (cx, cleft_y), 18)
    poly = l_top + l_bot[1:] + r_bot[1:] + r_top[1:-1]

    if outline_col is not None and outline_w > 0.5:
        draw.polygon(poly, fill=outline_col)
        draw_thick_curve(draw, poly + [poly[0]], outline_w, outline_col)
        # Inner fill inset slightly while preserving deep V-cleft & crisp bottom tip!
        in_w = max(8.0, half_w - outline_w * 0.56)
        in_h = max(10.0, half_h - outline_w * 0.54)
        in_top = cy - in_h
        in_bot = cy + in_h
        in_cleft = cleft_y + outline_w * 0.22
        in_bulge = in_top + 0.37 * (2.0 * in_h)
        il_t = cubic_bezier((cx, in_cleft), (cx - in_w * 0.24, in_top - in_h * 0.14), (cx - in_w * 1.02, in_top - in_h * 0.04), (cx - in_w, in_bulge), 18)
        il_b = cubic_bezier((cx - in_w, in_bulge), (cx - in_w * 0.98, cy + in_h * 0.38), (cx - in_w * 0.38, cy + in_h * 0.72), (cx, in_bot), 18)
        ir_b = cubic_bezier((cx, in_bot), (cx + in_w * 0.38, cy + in_h * 0.72), (cx + in_w * 0.98, cy + in_h * 0.38), (cx + in_w, in_bulge), 18)
        ir_t = cubic_bezier((cx + in_w, in_bulge), (cx + in_w * 1.02, in_top - in_h * 0.04), (cx + in_w * 0.24, in_top - in_h * 0.14), (cx, in_cleft), 18)
        in_poly = il_t + il_b[1:] + ir_b[1:] + ir_t[1:-1]
        draw.polygon(in_poly, fill=fill_col)
    else:
        draw.polygon(poly, fill=fill_col)


def draw_dizzy_spiral_eye(draw, cx, cy, rx, ry, lash_col, flip_phase=False, turns=1.20, stroke=12.5):
    """High-contrast full-socket 1.2-turn spiral with wide bright-white channels for 53 px/m + 34-deg pitch."""
    draw.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=(255, 253, 250, 255))
    pts = []
    steps = 56
    phase0 = math.pi if flip_phase else 0.0
    max_rx = rx - stroke * 0.58
    max_ry = ry - stroke * 0.58
    for k in range(steps + 1):
        u = k / float(steps)
        ang = phase0 + u * math.pi * 2.0 * turns
        sx = 2.0 + u * max_rx
        sy = 2.0 + u * max_ry
        pts.append((cx + math.cos(ang) * sx, cy + math.sin(ang) * sy))
    draw_thick_curve(draw, pts, stroke, lash_col)


def draw_flat_heart(draw, cx, cy, size, fill_col):
    # Clean parametric chibi heart with pronounced top cleft & crisp lower tip (readable at 53 px/m!)
    pts = []
    sx = size * 0.54 / 16.0
    sy = size * 0.52 / 16.0
    y_shift = -size * 0.06
    steps = 64
    for i in range(steps):
        t = (i / float(steps)) * math.pi * 2.0
        hx = 16.0 * (math.sin(t) ** 3)
        hy = -(13.0 * math.cos(t) - 5.0 * math.cos(2.0 * t) - 2.0 * math.cos(3.0 * t) - math.cos(4.0 * t))
        pts.append((cx + hx * sx, cy + y_shift + hy * sy))
    draw.polygon(pts, fill=fill_col)


def render_common_expression_cell(idx, pal):
    cell = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    draw = ImageDraw.Draw(cell)
    lash = pal["lash"]
    lash_soft = pal["lash_soft"]
    mouth_ln = pal["mouth_ln"]
    mouth_in = pal["mouth_in"]
    tear_gl = pal["tear_gl"]

    if idx == 0:
        # 0: IDLE
        draw_blush_oval(cell, pal, 34, 190, rx=18, ry=9, alpha=95)
        draw_blush_oval(cell, pal, 222, 190, rx=18, ry=9, alpha=95)
        draw_chibi_eye(cell, pal, -1, top_y=64, eye_h=118)
        draw_chibi_eye(cell, pal, +1, top_y=64, eye_h=118)
        draw_u_smile(draw, pal, cx=128, cy=202, half_w=12, depth=7, stroke=5.2)

    elif idx == 1:
        # 1: BLINK
        draw_blush_oval(cell, pal, 34, 190, rx=18, ry=9, alpha=100)
        draw_blush_oval(cell, pal, 222, 190, rx=18, ry=9, alpha=100)
        for side in (-1, +1):
            ex0 = 18 if side < 0 else 158
            ex1 = ex0 + 80
            outer_x = ex0 - 4 if side < 0 else ex1 + 4
            inner_x = ex1 - 2 if side < 0 else ex0 + 2
            mid_x = (outer_x + inner_x) * 0.5
            pts = quad_bezier((outer_x, 140), (mid_x, 158), (inner_x, 144), n=24)
            draw_tapered_curve(draw, pts, 7.5, 16.0, 8.5, lash)
            pts_lo = quad_bezier((outer_x + (12 if side < 0 else -12), 156), (mid_x, 166), (inner_x - (10 if side < 0 else -10), 156), n=16)
            draw_tapered_curve(draw, pts_lo, 2.5, 4.5, 2.5, lash_soft)
        draw_u_smile(draw, pal, cx=128, cy=202, half_w=13, depth=7, stroke=5.2)

    elif idx == 2:
        # 2: HAPPY (^ ^)
        draw_blush_oval(cell, pal, 38, 188, rx=26, ry=13, alpha=170, hatches=True)
        draw_blush_oval(cell, pal, 218, 188, rx=26, ry=13, alpha=170, hatches=True)
        for side in (-1, +1):
            ex0 = 24 if side < 0 else 156
            ex1 = ex0 + 76
            mid_x = (ex0 + ex1) * 0.5
            brow_pts = quad_bezier((ex0 + 2, 70), (mid_x, 42), (ex1 - 2, 70), n=18)
            draw_tapered_curve(draw, brow_pts, 11.0, 18.0, 11.0, lash)
            pts = quad_bezier((ex0 - 6, 158), (mid_x, 88), (ex1 + 6, 158), n=28)
            draw_tapered_curve(draw, pts, 14.0, 26.0, 14.0, lash)
        draw.chord([108, 174, 148, 224], start=0, end=180, fill=mouth_in)
        draw_thick_curve(draw, [(108, 199), (148, 199)], 7.0, mouth_ln)

    elif idx == 3:
        # 3: BATTLE
        draw_blush_oval(cell, pal, 34, 192, rx=18, ry=9, alpha=105)
        draw_blush_oval(cell, pal, 222, 192, rx=18, ry=9, alpha=105)
        draw_chibi_eye(cell, pal, -1, top_y=70, eye_h=112, lash_tilt=8, pupil_scale=0.95)
        draw_chibi_eye(cell, pal, +1, top_y=70, eye_h=112, lash_tilt=8, pupil_scale=0.95)
        draw_tapered_curve(draw, quad_bezier((26, 40), (64, 46), (104, 62), n=18), 11.0, 18.0, 13.0, lash)
        draw_tapered_curve(draw, quad_bezier((230, 40), (192, 46), (152, 62), n=18), 11.0, 18.0, 13.0, lash)
        draw_thick_curve(draw, [(117, 206), (139, 204)], 6.8, mouth_ln)

    elif idx == 4:
        # 4: SURPRISED
        draw_blush_oval(cell, pal, 34, 194, rx=20, ry=10, alpha=120)
        draw_blush_oval(cell, pal, 222, 194, rx=20, ry=10, alpha=120)
        draw_chibi_eye(cell, pal, -1, top_y=58, eye_h=126, pupil_scale=0.68)
        draw_chibi_eye(cell, pal, +1, top_y=58, eye_h=126, pupil_scale=0.68)
        draw_tapered_curve(draw, quad_bezier((32, 38), (62, 24), (92, 34), n=16), 10.0, 16.0, 10.0, lash)
        draw_tapered_curve(draw, quad_bezier((164, 34), (194, 24), (224, 38), n=16), 10.0, 16.0, 10.0, lash)
        draw.ellipse([117, 197, 139, 221], fill=mouth_in)

    elif idx == 5:
        # 5: HURT (> <)
        draw_blush_oval(cell, pal, 40, 188, rx=26, ry=13, alpha=170, hatches=True)
        draw_blush_oval(cell, pal, 216, 188, rx=26, ry=13, alpha=170, hatches=True)
        draw_tapered_curve(draw, quad_bezier((26, 84), (60, 74), (96, 56), n=16), 9.0, 15.0, 10.0, lash)
        draw_tapered_curve(draw, quad_bezier((230, 84), (196, 74), (160, 56), n=16), 9.0, 15.0, 10.0, lash)
        draw_tapered_curve(draw, quad_bezier((26, 104), (66, 120), (98, 136), n=18), 8.0, 16.0, 13.0, lash)
        draw_tapered_curve(draw, quad_bezier((98, 136), (62, 152), (26, 168), n=18), 13.0, 16.0, 8.0, lash)
        draw_tapered_curve(draw, quad_bezier((230, 104), (190, 120), (158, 136), n=18), 8.0, 16.0, 13.0, lash)
        draw_tapered_curve(draw, quad_bezier((158, 136), (194, 152), (230, 168), n=18), 13.0, 16.0, 8.0, lash)
        draw.ellipse([14, 156, 32, 172], fill=tear_gl)
        draw.ellipse([224, 156, 242, 172], fill=tear_gl)
        pout = quad_bezier((114, 214), (128, 198), (142, 214), n=16)
        draw_tapered_curve(draw, pout, 5.0, 7.0, 5.0, mouth_ln)

    elif idx == 6:
        # 6: SLEEPY (Closed peaceful sleeping arcs + relaxed brows + tiny breathing mouth)
        draw_blush_oval(cell, pal, 38, 186, rx=24, ry=12, alpha=140)
        draw_blush_oval(cell, pal, 218, 186, rx=24, ry=12, alpha=140)
        for side in (-1, +1):
            ex0 = 20 if side < 0 else 156
            ex1 = ex0 + 80
            mid_x = (ex0 + ex1) * 0.5
            # Soft drooping sleepy brows
            brow_pts = quad_bezier((ex0 + 2, 84), (mid_x, 70), (ex1 - 2, 78), n=16)
            draw_tapered_curve(draw, brow_pts, 10.0, 16.0, 10.0, lash_soft)
            # Deep curved closed sleeping U-lashes (bold for 34-deg readability!)
            sleep_pts = quad_bezier((ex0 - 2, 124), (mid_x, 174), (ex1 + 2, 126), n=24)
            draw_tapered_curve(draw, sleep_pts, 12.0, 24.0, 12.0, lash)
        # Tiny peaceful breathing dot/oval mouth
        draw.ellipse([117, 195, 139, 221], fill=mouth_in)
        draw_thick_curve(draw, [(118, 198), (138, 198)], 5.5, mouth_ln)

    elif idx == 7:
        # 7: SMUG
        draw_blush_oval(cell, pal, 38, 190, rx=22, ry=11, alpha=145)
        draw_blush_oval(cell, pal, 218, 190, rx=22, ry=11, alpha=145)
        draw_chibi_eye(cell, pal, -1, top_y=64, eye_h=118, lid_drop=20, lash_tilt=5, pupil_scale=0.92)
        draw_chibi_eye(cell, pal, +1, top_y=64, eye_h=118, lid_drop=20, lash_tilt=5, pupil_scale=0.92)
        draw_tapered_curve(draw, quad_bezier((28, 56), (64, 52), (100, 62), n=16), 10.0, 15.0, 10.0, lash)
        draw_tapered_curve(draw, quad_bezier((228, 48), (192, 46), (156, 62), n=16), 10.0, 15.0, 10.0, lash)
        draw_cat_w_mouth(draw, pal, cx=128, cy=202, half_w=18, depth=12, stroke=6.2)

    elif idx == 8:
        # 8: SWEAT PANIC (Shrunk frantic pupils + wavy brows + comic cyan sweat drop + anxious wavy mouth)
        draw_blush_oval(cell, pal, 36, 194, rx=22, ry=10, alpha=130)
        draw_blush_oval(cell, pal, 220, 194, rx=22, ry=10, alpha=130)
        draw_chibi_eye(cell, pal, -1, top_y=62, eye_h=120, iris_scale=0.60, pupil_scale=0.65, iris_shift_x=4)
        draw_chibi_eye(cell, pal, +1, top_y=62, eye_h=120, iris_scale=0.60, pupil_scale=0.65, iris_shift_x=-4)
        draw_tapered_curve(draw, quad_bezier((24, 48), (60, 32), (96, 44), n=16), 9.0, 15.0, 9.0, lash)
        draw_tapered_curve(draw, quad_bezier((160, 44), (196, 32), (232, 48), n=16), 9.0, 15.0, 9.0, lash)
        # Bold comic sweat drop on temple!
        draw_sweat_drop(draw, pal, cx=236, cy=68, scale=1.05)
        # Wavy anxious open mouth
        draw.rounded_rectangle([110, 196, 146, 218], radius=9, fill=mouth_in, outline=mouth_ln, width=4)

    elif idx == 9:
        # 9: ANGRY (Fierce narrowed glare + steep V-brows + bold shouting/snarl mouth)
        draw_blush_oval(cell, pal, 34, 192, rx=20, ry=10, alpha=125)
        draw_blush_oval(cell, pal, 222, 192, rx=20, ry=10, alpha=125)
        draw_chibi_eye(cell, pal, -1, top_y=76, eye_h=106, lid_drop=10, lash_tilt=18, pupil_scale=0.82)
        draw_chibi_eye(cell, pal, +1, top_y=76, eye_h=106, lid_drop=10, lash_tilt=18, pupil_scale=0.82)
        # Steep bold V-brows
        draw_tapered_curve(draw, quad_bezier((20, 34), (66, 48), (108, 72), n=18), 12.0, 20.0, 14.0, lash)
        draw_tapered_curve(draw, quad_bezier((236, 34), (190, 48), (148, 72), n=18), 12.0, 20.0, 14.0, lash)
        # Bold angry inverted-D shouting mouth
        draw.chord([106, 192, 150, 238], start=180, end=360, fill=mouth_in)
        draw_thick_curve(draw, [(106, 215), (150, 215)], 6.5, mouth_ln)

    elif idx == 10:
        # 10: CRY (Glistening lower tear pools + cyan tear streams + sad upward brows + trembling pout)
        draw_blush_oval(cell, pal, 38, 190, rx=24, ry=12, alpha=160)
        draw_blush_oval(cell, pal, 218, 190, rx=24, ry=12, alpha=160)
        draw_chibi_eye(cell, pal, -1, top_y=68, eye_h=114, lash_tilt=-10, cry_pool=True)
        draw_chibi_eye(cell, pal, +1, top_y=68, eye_h=114, lash_tilt=-10, cry_pool=True)
        # Sad upturned inner brows
        draw_tapered_curve(draw, quad_bezier((24, 62), (62, 52), (98, 36), n=16), 9.0, 15.0, 11.0, lash)
        draw_tapered_curve(draw, quad_bezier((232, 62), (194, 52), (158, 36), n=16), 9.0, 15.0, 11.0, lash)
        # Crisp cyan tear streams down cheeks
        draw_thick_curve(draw, [(44, 174), (36, 208)], 11.0, (124, 216, 255, 245))
        draw_thick_curve(draw, [(212, 174), (220, 208)], 11.0, (124, 216, 255, 245))
        draw.ellipse([30, 196, 44, 212], fill=(224, 248, 255, 255))
        draw.ellipse([212, 196, 226, 212], fill=(224, 248, 255, 255))
        # Trembling sad pout
        draw_tapered_curve(draw, quad_bezier((110, 216), (128, 196), (146, 216), n=18), 5.5, 8.0, 5.5, mouth_ln)

    elif idx == 11:
        # 11: DIZZY (@ @ huge high-contrast 1.2-turn spiral with wide white channels, shifted lower to clear bangs!)
        draw_blush_oval(cell, pal, 38, 198, rx=24, ry=11, alpha=155, hatches=True)
        draw_blush_oval(cell, pal, 218, 198, rx=24, ry=11, alpha=155, hatches=True)
        draw_tapered_curve(draw, quad_bezier((24, 60), (62, 44), (98, 56), n=16), 9.5, 15.0, 9.5, lash_soft)
        draw_tapered_curve(draw, quad_bezier((158, 56), (194, 44), (232, 60), n=16), 9.5, 15.0, 9.5, lash_soft)
        draw_dizzy_spiral_eye(draw, 62.0, 138.0, rx=48.0, ry=54.0, lash_col=lash, flip_phase=False, turns=1.20, stroke=12.5)
        draw_dizzy_spiral_eye(draw, 194.0, 138.0, rx=48.0, ry=54.0, lash_col=lash, flip_phase=True, turns=1.20, stroke=12.5)
        # Bold dizzy wavy mouth
        wavy = [(100, 210), (114, 198), (128, 212), (142, 198), (156, 210)]
        draw_tapered_curve(draw, wavy, 7.0, 9.5, 7.0, mouth_ln)

    elif idx == 12:
        # 12: DEFEAT KO (Bold flat geometric X X eyes + tilted KO brows + flat wavy mouth)
        draw_blush_oval(cell, pal, 38, 192, rx=20, ry=10, alpha=95)
        draw_blush_oval(cell, pal, 218, 192, rx=20, ry=10, alpha=95)
        draw_tapered_curve(draw, quad_bezier((26, 62), (62, 54), (96, 42), n=14), 8.0, 13.0, 8.0, lash_soft)
        draw_tapered_curve(draw, quad_bezier((230, 62), (194, 54), (160, 42), n=14), 8.0, 13.0, 8.0, lash_soft)
        for side in (-1, +1):
            ex0 = 26 if side < 0 else 158
            ex1 = ex0 + 72
            y0, y1 = 84, 164
            draw_thick_curve(draw, [(ex0, y0), (ex1, y1)], 17.5, lash)
            draw_thick_curve(draw, [(ex1, y0), (ex0, y1)], 17.5, lash)
        draw_thick_curve(draw, [(112, 208), (144, 204)], 6.5, mouth_ln)

    elif idx == 13:
        # 13: SHY BLUSH (Gentle shy curved eyes + extra bold rosy blush with hatches + tiny shy w mouth)
        draw_blush_oval(cell, pal, 42, 182, rx=34, ry=17, alpha=210, hatches=True)
        draw_blush_oval(cell, pal, 214, 182, rx=34, ry=17, alpha=210, hatches=True)
        for side in (-1, +1):
            ex0 = 24 if side < 0 else 156
            ex1 = ex0 + 76
            mid_x = (ex0 + ex1) * 0.5
            # Shy raised inner brows
            bpts = quad_bezier((ex0 + 2, 74), (mid_x, 62), (ex1 - 2, 54), n=16) if side < 0 else quad_bezier((ex0 + 2, 54), (mid_x, 62), (ex1 - 2, 74), n=16)
            draw_tapered_curve(draw, bpts, 9.0, 14.0, 9.0, lash)
            # Soft wide shy half-moon eyes (slightly gentler/lower than Happy)
            arc = quad_bezier((ex0, 142), (mid_x, 108), (ex1, 142), n=24)
            draw_tapered_curve(draw, arc, 12.0, 21.0, 12.0, lash)
        draw_cat_w_mouth(draw, pal, cx=128, cy=200, half_w=13, depth=9, stroke=5.2)

    elif idx == 14:
        # 14: STARRY (Enlarged full-eye bold dark-outlined vivid golden 5-point pixel star — NO dark rectangular box!)
        draw_blush_oval(cell, pal, 36, 194, rx=24, ry=12, alpha=170, hatches=True)
        draw_blush_oval(cell, pal, 220, 194, rx=24, ry=12, alpha=170, hatches=True)
        draw_tapered_curve(draw, quad_bezier((22, 56), (62, 36), (100, 54), n=16), 11.0, 17.0, 11.0, lash)
        draw_tapered_curve(draw, quad_bezier((156, 54), (194, 36), (234, 56), n=16), 11.0, 17.0, 11.0, lash)
        for side in (-1, +1):
            cx = 62.0 if side < 0 else 194.0
            cy = 136.0
            # Oversized vertically-boosted star (clears 34-deg compression) with thick dark contour + saturated bright gold!
            draw_stretched_star(draw, cx, cy, rx_out=54, ry_out=63, rx_in=28, ry_in=33, points=5, fill_col=lash)
            draw_stretched_star(draw, cx, cy, rx_out=38, ry_out=45, rx_in=17, ry_in=20, points=5, fill_col=(255, 214, 38, 255))
        draw.chord([104, 178, 152, 232], start=0, end=180, fill=mouth_in)
        draw_thick_curve(draw, [(104, 205), (152, 205)], 7.5, mouth_ln)

    elif idx == 15:
        # 15: BLANK (Iconic pixel dot/bead eyes + tiny flat brows + deadpan flat line mouth)
        draw_blush_oval(cell, pal, 36, 188, rx=20, ry=10, alpha=110)
        draw_blush_oval(cell, pal, 220, 188, rx=20, ry=10, alpha=110)
        draw_thick_curve(draw, [(42, 72), (82, 72)], 9.5, lash_soft)
        draw_thick_curve(draw, [(174, 72), (214, 72)], 9.5, lash_soft)
        draw.ellipse([44, 114, 82, 156], fill=lash)
        draw.ellipse([174, 114, 212, 156], fill=lash)
        draw_thick_curve(draw, [(112, 204), (144, 204)], 6.5, mouth_ln)

    return cell


def downsample_clean(master_img, target_w, target_h):
    # Premultiply alpha before LANCZOS downsampling to prevent dark RGB fringe from transparent (0,0,0,0) pixels!
    src = np.array(master_img, dtype=np.float32)
    a_f = src[:, :, 3:4] / 255.0
    premul = np.empty_like(src)
    premul[:, :, :3] = src[:, :, :3] * a_f
    premul[:, :, 3:4] = src[:, :, 3:4]
    premul_img = Image.fromarray(np.clip(np.round(premul), 0, 255).astype(np.uint8))

    resized = premul_img.resize((target_w, target_h), Image.LANCZOS)
    arr = np.array(resized, dtype=np.float32)
    a = arr[:, :, 3]
    out = np.zeros((target_h, target_w, 4), dtype=np.uint8)
    valid = a >= 32.0
    safe_a = np.where(valid, np.maximum(a, 1.0), 1.0)
    rgb = arr[:, :, :3] * (255.0 / safe_a[:, :, None])
    out[:, :, :3] = np.where(valid[:, :, None], np.clip(np.round(rgb), 0, 255), 0).astype(np.uint8)
    out[:, :, 3] = np.where(a < 32.0, 0, np.where(a > 215.0, 255, np.round(a))).astype(np.uint8)
    return Image.fromarray(out)


def save_preview_grid(atlas_img, out_preview_path, skin_bg, names, cols, rows, title):
    cw, ch = 256, 256
    w_p = cols * cw
    h_p = rows * ch + 48
    prev = Image.new("RGBA", (w_p, h_p), (28, 30, 38, 255))
    skin_layer = Image.new("RGBA", (cols * cw, rows * ch), skin_bg + (255,))
    pix_up = atlas_img.resize((cols * cw, rows * ch), Image.NEAREST)
    skin_layer.alpha_composite(pix_up)
    prev.paste(skin_layer, (0, 48))
    dr = ImageDraw.Draw(prev)
    dr.text((14, 14), title, fill=(238, 244, 224, 255))
    for idx, nm in enumerate(names):
        cx = (idx % cols) * cw
        cy = 48 + (idx // cols) * ch
        dr.rectangle([cx, cy, cx + cw - 1, cy + ch - 1], outline=(160, 145, 175, 180), width=1)
        dr.rectangle([cx + 4, cy + 4, cx + 132, cy + 22], fill=(38, 32, 46, 215))
        dr.text((cx + 10, cy + 7), nm, fill=(250, 244, 240, 255))
    os.makedirs(os.path.dirname(os.path.abspath(out_preview_path)), exist_ok=True)
    prev.convert("RGB").save(out_preview_path, "PNG")


def build_dual_face_sheets(
    char_name,
    pal,
    render_unique_fn,
    unique_names,
    out_common_path,
    out_unique_path,
    preview_common_path=None,
    preview_unique_path=None,
    cell_size=64,
):
    # 1. Build 4x4 Common Atlas (256x256)
    master_common = Image.new("RGBA", (256 * 4, 256 * 4), (0, 0, 0, 0))
    for idx in range(16):
        cx = idx % 4
        cy = idx // 4
        master_common.paste(render_common_expression_cell(idx, pal), (cx * 256, cy * 256))
    atlas_common = downsample_clean(master_common, cell_size * 4, cell_size * 4)
    os.makedirs(os.path.dirname(os.path.abspath(out_common_path)), exist_ok=True)
    atlas_common.save(out_common_path, "PNG", optimize=True)
    if preview_common_path:
        save_preview_grid(
            atlas_common, preview_common_path, pal["skin_bg"], COMMON_NAMES, 4, 4,
            f"{char_name} Common 16-Expression Atlas ({cell_size*4}x{cell_size*4}, 4x4)"
        )

    # 2. Build 4x2 Unique Atlas (256x128)
    master_unique = Image.new("RGBA", (256 * 4, 256 * 2), (0, 0, 0, 0))
    for idx in range(8):
        cx = idx % 4
        cy = idx // 4
        master_unique.paste(render_unique_fn(idx, pal), (cx * 256, cy * 256))
    atlas_unique = downsample_clean(master_unique, cell_size * 4, cell_size * 2)
    os.makedirs(os.path.dirname(os.path.abspath(out_unique_path)), exist_ok=True)
    atlas_unique.save(out_unique_path, "PNG", optimize=True)
    if preview_unique_path:
        save_preview_grid(
            atlas_unique, preview_unique_path, pal["skin_bg"], unique_names, 4, 2,
            f"{char_name} Unique 8-Expression Atlas ({cell_size*4}x{cell_size*2}, 4x2)"
        )

    print(f"DUAL_FACE_OK [{char_name}] -> Common: {out_common_path} ({os.path.getsize(out_common_path)} B) | Unique: {out_unique_path} ({os.path.getsize(out_unique_path)} B)")
