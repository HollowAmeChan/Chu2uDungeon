#!/usr/bin/env python3
"""
High-craft Supersampled Vector-to-Pixel 8-Expression Face Atlas Generator for Komatsu Midori.
Authors each expression on a 256x256 smooth supersampled canvas (1024x512 master row sheet),
then downsamples & palette-snaps into a crisp 256x128 (64x64 per cell, 4x2) RGBA FacePlate atlas!

Expressions (4 cols x 2 rows):
  Row 0: 0:Idle, 1:Blink, 2:Happy, 3:Battle
  Row 1: 4:Surprised, 5:Hurt, 6:Sleepy, 7:Smug
"""

import argparse
import math
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

# Cohesive warm anime chibi palette matching Komatsu Midori's reference sheet
SKIN_BG   = (244, 198, 158)
LASH      = ( 58,  34,  40, 255)   # deep warm plum-brown lash & brows
LASH_SOFT = ( 96,  54,  62, 255)   # softer lash transition / lower lid
IRIS_DARK = (122,  38,  60, 255)   # deep upper pupil/shadow band
IRIS_TOP  = (156,  52,  78, 255)   # upper crimson-berry
IRIS_MID  = (198,  78, 106, 255)   # vivid ruby-rose midtone
IRIS_BOT  = (236, 126, 148, 255)   # luminous lower rose glow
IRIS_GLOW = (252, 168, 182, 255)   # soft inner lower rim light
SCLERA    = (252, 246, 240, 255)   # warm off-white sclera
SCLERA_SH = (226, 206, 202, 255)   # subtle upper sclera lid shadow
SPARKLE   = (255, 252, 250, 255)   # pure bright catchlight
BLUSH     = (240, 124, 136, 155)   # soft rosy cheek blush
BLUSH_HI  = (246, 142, 152, 195)   # blush hatch / inner warmth
MOUTH_LN  = ( 74,  42,  46, 255)   # delicate warm dark brown mouth line
MOUTH_IN  = (216,  94, 112, 255)   # warm coral-pink open mouth interior
MOUTH_TG  = (244, 142, 154, 255)   # cute light pink tongue glow
TEAR_GL   = (210, 242, 255, 230)   # tiny bright tear-bead glint for Hurt


def draw_thick_curve(draw, pts, width, color):
    """Draws a smooth rounded-cap polyline with clean circular joints."""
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
    """Draws an expressive anime tapered brush stroke (thin -> thick -> thin)."""
    if len(pts) < 2:
        return
    # Flatten to dense arc-length samples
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


def draw_blush_oval(cell_img, cx, cy, rx=22, ry=11, alpha=145, hatches=False):
    layer = Image.new("RGBA", cell_img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    d.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=(242, 122, 136, alpha))
    layer = layer.filter(ImageFilter.GaussianBlur(radius=4.5))
    cell_img.alpha_composite(layer)
    if hatches:
        hd = ImageDraw.Draw(cell_img)
        for dx in (-9, 0, 9):
            draw_thick_curve(hd, [(cx + dx + 3, cy - 4), (cx + dx - 3, cy + 4)], 3.2, (232, 96, 114, 185))


def draw_square_chibi_eye(
    cell_img,
    side,           # -1 = left eye (viewer-left), +1 = right eye (viewer-right)
    top_y=64,
    eye_h=118,
    lid_drop=0,     # extra upper eyelid drop (e.g. sleepy / smug)
    lash_tilt=0,    # +tilt = fierce inner dip, -tilt = gentle outer droop
    sparkle_level=1,# 0=calm ref, 1=soft glow, 2=bright sparkle, 3=starry surprised
    pupil_scale=1.0,
):
    """
    Renders Komatsu's iconic square-rounded chibi eye with rich multi-band berry-rose gradient,
    clean sclera + lid shadow, expressive tapered lash bar, and gleaming anime highlights!
    """
    draw = ImageDraw.Draw(cell_img)
    # Eye bounds on 256x256 cell with clean 14px outer margin (zero atlas cell-edge bleed!):
    # Left eye: x in [24 .. 100] (w=76), Right eye: x in [156 .. 232] (w=76)
    ex0 = 24 if side < 0 else 156
    ex1 = ex0 + 76
    ey0 = top_y + lid_drop
    ey1 = top_y + eye_h

    # 1. Clean rounded-square sclera base
    draw.rounded_rectangle([ex0 + 2, ey0 + 10, ex1 - 2, ey1], radius=10, fill=SCLERA)
    # Subtle soft upper lid shadow on sclera
    draw.rectangle([ex0 + 2, ey0 + 10, ex1 - 2, min(ey1, ey0 + 26)], fill=SCLERA_SH)

    # 2. Iconic wide boxy crimson-rose iris (slightly inner-aligned so outer white sclera reads cleanly!)
    if side < 0:
        ix0, ix1 = ex0 + 16, ex1 - 2
    else:
        ix0, ix1 = ex0 + 2, ex1 - 16
    iy0 = ey0 + 14
    iy1 = ey1 - 2
    ih = max(12, iy1 - iy0)

    # Paint clean 4-band vertical crimson-rose gradient inside rounded iris clip!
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

    # Subtle darker central pupil oval for life & depth
    pcx = (ix0 + ix1) * 0.5
    pcy = iy0 + ih * 0.44
    prx = (ix1 - ix0) * 0.24 * pupil_scale
    pry = ih * 0.20 * pupil_scale
    idraw.ellipse([pcx - prx, pcy - pry, pcx + prx, pcy + pry], fill=IRIS_DARK)

    # Luminous lower crescent glow inside bottom of iris
    idraw.ellipse([ix0 + 10, iy1 - int(ih * 0.26), ix1 - 10, iy1 - 2], fill=IRIS_GLOW)

    # Specular catchlights!
    if sparkle_level >= 1:
        # Subtle cute upper-outer dot
        hx = (ix0 + 14) if side < 0 else (ix0 + 14)
        hy = iy0 + int(ih * 0.18)
        r_big = 7 if sparkle_level == 1 else (10 if sparkle_level == 2 else 13)
        idraw.ellipse([hx - r_big, hy - r_big, hx + r_big, hy + r_big], fill=SPARKLE)
    if sparkle_level >= 2:
        # Secondary lower-inner twinkle dot
        hx2 = ix1 - 14
        hy2 = iy1 - int(ih * 0.22)
        r_sm = 5 if sparkle_level == 2 else 7
        idraw.ellipse([hx2 - r_sm, hy2 - r_sm, hx2 + r_sm, hy2 + r_sm], fill=SPARKLE)
    if sparkle_level >= 3:
        # Extra tiny sparkle star on surprised eyes
        hx3 = ix1 - 16
        hy3 = iy0 + int(ih * 0.22)
        idraw.ellipse([hx3 - 4, hy3 - 4, hx3 + 4, hy3 + 4], fill=SPARKLE)

    cell_img.paste(iris_layer, (0, 0), iris_mask)

    # 3. Soft thin dark rim along lower edge of eye (grounds eye softly against cheek)
    draw_thick_curve(draw, [(ix0 + 4, iy1 + 1), (ix1 - 4, iy1 + 1)], 3.5, LASH_SOFT)

    # 4. Expressive dark plum upper eyelash bar with gentle outer curve & cute flick!
    # Outer corner is ex0 (for left eye) or ex1 (for right eye)
    inner_x = ex1 + 2 if side < 0 else ex0 - 2
    outer_x = ex0 - 6 if side < 0 else ex1 + 6
    y_in = ey0 + 10 + lash_tilt
    y_mid = ey0 + 6
    y_out = ey0 + 11 - lash_tilt * 0.5

    # Main thick lash bar
    lash_pts = quad_bezier((outer_x, y_out), ((outer_x + inner_x) * 0.5, y_mid - 3), (inner_x, y_in), n=20)
    draw_tapered_curve(draw, lash_pts, 13.0, 22.0, 16.0, LASH)

    # Subtle cute outer lash flick (stays safely inside cell margin)
    flick_x = outer_x - 4 if side < 0 else outer_x + 4
    flick_y = y_out + 4
    draw_tapered_curve(draw, [(outer_x, y_out), (flick_x, flick_y)], 10.0, 6.5, 2.5, LASH)


def draw_delicate_u_smile(draw, cx=128, cy=204, half_w=13, depth=8, stroke=5.0):
    pts = quad_bezier((cx - half_w, cy), (cx, cy + depth * 1.8), (cx + half_w, cy), n=18)
    draw_tapered_curve(draw, pts, stroke * 0.7, stroke, stroke * 0.7, MOUTH_LN)


def render_expression_cell(idx):
    cell = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    draw = ImageDraw.Draw(cell)

    if idx == 0:
        # 0: IDLE - Signature calm half-lidded big boxy crimson eyes + delicate natural lower u smile + gentle blush
        draw_blush_oval(cell, 34, 190, rx=18, ry=9, alpha=90)
        draw_blush_oval(cell, 222, 190, rx=18, ry=9, alpha=90)
        draw_square_chibi_eye(cell, -1, top_y=64, eye_h=118, sparkle_level=1)
        draw_square_chibi_eye(cell, +1, top_y=64, eye_h=118, sparkle_level=1)
        draw_delicate_u_smile(draw, cx=128, cy=202, half_w=13, depth=7, stroke=5.0)

    elif idx == 1:
        # 1: BLINK - Graceful curved resting eyelashes (smooth downward gentle arc + delicate outer flick!)
        draw_blush_oval(cell, 34, 190, rx=18, ry=9, alpha=95)
        draw_blush_oval(cell, 222, 190, rx=18, ry=9, alpha=95)
        for side in (-1, +1):
            ex0 = 18 if side < 0 else 158
            ex1 = ex0 + 80
            outer_x = ex0 - 4 if side < 0 else ex1 + 4
            inner_x = ex1 - 2 if side < 0 else ex0 + 2
            mid_x = (outer_x + inner_x) * 0.5
            pts = quad_bezier((outer_x, 140), (mid_x, 158), (inner_x, 144), n=24)
            draw_tapered_curve(draw, pts, 7.0, 15.0, 8.0, LASH)
            # Soft subtle lower crease hint
            pts_lo = quad_bezier((outer_x + (12 if side < 0 else -12), 156), (mid_x, 166), (inner_x - (10 if side < 0 else -10), 156), n=16)
            draw_tapered_curve(draw, pts_lo, 2.0, 4.0, 2.0, LASH_SOFT)
        draw_delicate_u_smile(draw, cx=128, cy=202, half_w=13, depth=7, stroke=5.0)

    elif idx == 2:
        # 2: HAPPY - Smooth joyful curved '^ ^' eyes + rosy cheek blush + bright open happy 'D' smile!
        draw_blush_oval(cell, 38, 188, rx=26, ry=13, alpha=165, hatches=True)
        draw_blush_oval(cell, 218, 188, rx=26, ry=13, alpha=165, hatches=True)
        for side in (-1, +1):
            ex0 = 20 if side < 0 else 156
            ex1 = ex0 + 80
            mid_x = (ex0 + ex1) * 0.5
            pts = quad_bezier((ex0 - 4, 152), (mid_x, 102), (ex1 + 4, 152), n=28)
            draw_tapered_curve(draw, pts, 7.0, 17.0, 7.0, LASH)
        # Cute bright open 'D' laugh smile positioned naturally at y=194..222
        m_mask = Image.new("L", cell.size, 0)
        md = ImageDraw.Draw(m_mask)
        md.chord([108, 174, 148, 222], start=0, end=180, fill=255)
        m_layer = Image.new("RGBA", cell.size, (0, 0, 0, 0))
        ml = ImageDraw.Draw(m_layer)
        ml.rectangle([106, 194, 150, 224], fill=MOUTH_IN)
        ml.ellipse([114, 206, 142, 228], fill=MOUTH_TG)
        cell.paste(m_layer, (0, 0), m_mask)
        # Clean top & bottom mouth outline
        draw_tapered_curve(draw, quad_bezier((107, 198), (128, 195), (149, 198), n=16), 3.5, 5.5, 3.5, MOUTH_LN)
        draw_tapered_curve(draw, quad_bezier((108, 199), (128, 232), (148, 199), n=20), 3.5, 5.0, 3.5, MOUTH_LN)

    elif idx == 3:
        # 3: BATTLE / DETERMINED - Sharp gleaming crimson eyes + cute focused angled brows + confident grin!
        draw_blush_oval(cell, 34, 192, rx=18, ry=9, alpha=105)
        draw_blush_oval(cell, 222, 192, rx=18, ry=9, alpha=105)
        draw_square_chibi_eye(cell, -1, top_y=68, eye_h=114, lash_tilt=8, sparkle_level=2, pupil_scale=0.95)
        draw_square_chibi_eye(cell, +1, top_y=68, eye_h=114, lash_tilt=8, sparkle_level=2, pupil_scale=0.95)
        # Clean slender focused brows just above the lashes
        draw_tapered_curve(draw, quad_bezier((22, 46), (62, 50), (100, 62), n=16), 5.0, 9.5, 6.0, LASH)
        draw_tapered_curve(draw, quad_bezier((234, 46), (194, 50), (156, 62), n=16), 5.0, 9.5, 6.0, LASH)
        # Confident slight smirk
        draw_tapered_curve(draw, quad_bezier((114, 206), (129, 209), (144, 200), n=16), 4.0, 6.0, 4.0, MOUTH_LN)

    elif idx == 4:
        # 4: SURPRISED - Extra-wide tall sparkling crimson eyes + tiny raised brows + cute clean round 'o' mouth!
        draw_blush_oval(cell, 34, 194, rx=20, ry=10, alpha=120)
        draw_blush_oval(cell, 222, 194, rx=20, ry=10, alpha=120)
        draw_square_chibi_eye(cell, -1, top_y=56, eye_h=128, sparkle_level=3, pupil_scale=0.72)
        draw_square_chibi_eye(cell, +1, top_y=56, eye_h=128, sparkle_level=3, pupil_scale=0.72)
        # Cute small high surprised brows
        draw_tapered_curve(draw, quad_bezier((34, 38), (58, 28), (82, 36), n=14), 4.0, 7.0, 4.0, LASH)
        draw_tapered_curve(draw, quad_bezier((174, 36), (198, 28), (222, 38), n=14), 4.0, 7.0, 4.0, LASH)
        # Cute clean round 'o' mouth at natural lower position
        draw.ellipse([116, 194, 140, 222], fill=MOUTH_IN, outline=MOUTH_LN, width=5)
        draw.ellipse([122, 208, 134, 219], fill=MOUTH_TG)

    elif idx == 5:
        # 5: HURT / FLUSTERED - Expressive smooth '> <' curves + bright tear-bead glint + flustered blush + wavy '~' mouth!
        draw_blush_oval(cell, 40, 188, rx=26, ry=13, alpha=170, hatches=True)
        draw_blush_oval(cell, 216, 188, rx=26, ry=13, alpha=170, hatches=True)
        # Left '>' smooth curved chevron
        draw_tapered_curve(draw, quad_bezier((22, 102), (66, 120), (98, 136), n=18), 7.0, 15.0, 12.0, LASH)
        draw_tapered_curve(draw, quad_bezier((98, 136), (62, 152), (22, 170), n=18), 12.0, 15.0, 7.0, LASH)
        # Right '<' smooth curved chevron
        draw_tapered_curve(draw, quad_bezier((234, 102), (190, 120), (158, 136), n=18), 7.0, 15.0, 12.0, LASH)
        draw_tapered_curve(draw, quad_bezier((158, 136), (194, 152), (234, 170), n=18), 12.0, 15.0, 7.0, LASH)
        # Tiny adorable tear-bead sparkle at outer corners
        draw.ellipse([12, 156, 30, 172], fill=TEAR_GL)
        draw.ellipse([226, 156, 244, 172], fill=TEAR_GL)
        # Wavy distressed mouth
        wavy = quad_bezier((106, 208), (117, 198), (128, 208), n=12) + quad_bezier((128, 208), (139, 218), (150, 206), n=12)[1:]
        draw_tapered_curve(draw, wavy, 4.0, 6.0, 4.0, MOUTH_LN)

    elif idx == 6:
        # 6: SLEEPY / DROWSY - Cute dreamy half-closed rosy eyes (soft warm droop, NOT a black slab!) + tiny sleepy 'o' dot!
        draw_blush_oval(cell, 38, 192, rx=24, ry=12, alpha=140)
        draw_blush_oval(cell, 218, 192, rx=24, ry=12, alpha=140)
        draw_square_chibi_eye(cell, -1, top_y=64, eye_h=118, lid_drop=38, lash_tilt=-5, sparkle_level=1, pupil_scale=0.85)
        draw_square_chibi_eye(cell, +1, top_y=64, eye_h=118, lid_drop=38, lash_tilt=-5, sparkle_level=1, pupil_scale=0.85)
        # Tiny calm sleepy open dot mouth
        draw.ellipse([121, 202, 135, 216], fill=MOUTH_IN, outline=MOUTH_LN, width=4)

    elif idx == 7:
        # 7: SMUG / PLAYFUL - Confident sly half-lidded sparkling eyes + rosy blush + adorable smooth cat ':3' (ω) smile!
        draw_blush_oval(cell, 38, 190, rx=22, ry=11, alpha=145)
        draw_blush_oval(cell, 218, 190, rx=22, ry=11, alpha=145)
        draw_square_chibi_eye(cell, -1, top_y=64, eye_h=118, lid_drop=20, lash_tilt=5, sparkle_level=2, pupil_scale=0.92)
        draw_square_chibi_eye(cell, +1, top_y=64, eye_h=118, lid_drop=20, lash_tilt=5, sparkle_level=2, pupil_scale=0.92)
        # Smooth cute anime cat 'ω' (:3) smile!
        cat_l = quad_bezier((105, 200), (116, 218), (128, 202), n=14)
        cat_r = quad_bezier((128, 202), (140, 218), (151, 200), n=14)
        draw_tapered_curve(draw, cat_l, 4.0, 5.5, 4.5, MOUTH_LN)
        draw_tapered_curve(draw, cat_r, 4.5, 5.5, 4.0, MOUTH_LN)

    return cell


def build_face_atlas(out_atlas_path, out_preview_path=None, cell_size=64):
    """
    Renders 1024x512 master sheet, then downsamples cleanly into a crisp 4x2 RGBA pixel atlas
    (default 256x128 = 64x64 per expression for silky anime curves even at 53 px/m + HD closeups!).
    """
    master = Image.new("RGBA", (256 * 4, 256 * 2), (0, 0, 0, 0))
    for idx in range(8):
        cx = idx % 4
        cy = idx // 4
        cell = render_expression_cell(idx)
        master.paste(cell, (cx * 256, cy * 256))

    # Downsample cleanly with LANCZOS for crisp anti-aliased shape, then crisp alpha cleanup for PixelFacePlate cutoff!
    atlas = master.resize((cell_size * 4, cell_size * 2), Image.LANCZOS)
    arr = np.array(atlas, dtype=np.uint8)
    # Remove faint stray alpha halos (< 32) while keeping soft blush (alpha ~ 80..180) and crisp opaque strokes!
    a = arr[:, :, 3]
    arr[:, :, 3] = np.where(a < 32, 0, np.where(a > 215, 255, a))
    atlas_clean = Image.fromarray(arr)
    os.makedirs(os.path.dirname(os.path.abspath(out_atlas_path)), exist_ok=True)
    atlas_clean.save(out_atlas_path, "PNG", optimize=True)

    if out_preview_path:
        names = ["0:Idle", "1:Blink", "2:Happy", "3:Battle", "4:Surprised", "5:Hurt", "6:Sleepy", "7:Smug"]
        # Create side-by-side comparison preview on Komatsu's peach skin tone!
        w_p, h_p = 1024, 560
        prev = Image.new("RGBA", (w_p, h_p), (28, 32, 36, 255))
        skin_bg = Image.new("RGBA", (1024, 512), SKIN_BG + (255,))
        # Show the actual quantized pixel atlas scaled up 4x NEAREST so we inspect the EXACT runtime pixels!
        pix_up = atlas_clean.resize((1024, 512), Image.NEAREST)
        skin_bg.alpha_composite(pix_up)
        prev.paste(skin_bg, (0, 48))
        dr = ImageDraw.Draw(prev)
        dr.text((14, 14), f"Komatsu Midori 8-Expression Pixel Atlas ({cell_size*4}x{cell_size*2}, {cell_size}x{cell_size}/cell) - Supersampled Vector-to-Pixel", fill=(235, 245, 215, 255))
        for idx, nm in enumerate(names):
            cx = (idx % 4) * 256
            cy = 48 + (idx // 4) * 256
            dr.rectangle([cx, cy, cx + 255, cy + 255], outline=(190, 145, 115, 180), width=1)
            dr.rectangle([cx + 4, cy + 4, cx + 96, cy + 22], fill=(42, 34, 38, 210))
            dr.text((cx + 10, cy + 7), nm, fill=(250, 242, 232, 255))
        prev.convert("RGB").save(out_preview_path, "PNG")

    print(f"FACE_ATLAS_OK -> {out_atlas_path} ({os.path.getsize(out_atlas_path)} bytes, {cell_size*4}x{cell_size*2})")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", required=True)
    parser.add_argument("--preview", default=None)
    parser.add_argument("--cell-size", type=int, default=64)
    args = parser.parse_args()
    build_face_atlas(args.out, args.preview, args.cell_size)
