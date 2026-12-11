#!/usr/bin/env python3
"""
Dual Face Atlas Generator for Izayoi (十六萤 · 白化浣熊暖黄绿茶屋/武士女仆 · 可爱甜萌版).
Outputs:
  - Tex_Face_Izayoi_Common_Sheet.png (256x256, 4x4 = slots 0..15)
  - Tex_Face_Izayoi_Unique_Sheet.png (256x128, 4x2 = slots 16..23)

Visual rules:
  - NO glasses, sweet warm honey-amber matte gradient eyes (soft arched cocoa lashes + luminous honey-gold iris + signature cute oval dot eyebrows `豆豆眉` + rosy peach blush)
  - Strictly NO circular realistic specular catchlight dots
  - Cute & warm personality across all 24 expressions (never harsh or stern!):
      16: RaccoonPerk (浣熊竖耳)
      17: TeaService  (奉茶微笑)
      18: TeaFocus    (元气认真)
      19: BellWink    (金铃眨眼)
      20: SnackMunch  (偷吃团子)
      21: ShyMaid     (害羞女仆)
      22: CozyPurr    (软乎蹭蹭)
      23: AmberHeart  (琥珀爱心)
"""

import argparse
import os
from PIL import Image, ImageDraw
import face_atlas_common as fc

# Bright, sweet warm honey-amber + soft cocoa lashes + rosy peach blush for adorable Izayoi!
IZAYOI_PAL = {
    "skin_bg": (252, 226, 206),
    "lash": (74, 42, 32, 255),
    "lash_soft": (122, 74, 52, 255),
    "iris_dark": (130, 74, 22, 255),
    "iris_top": (184, 118, 32, 255),
    "iris_mid": (230, 168, 52, 255),
    "iris_bot": (250, 212, 98, 255),
    "iris_glow": (255, 244, 178, 255),
    "sclera": (255, 253, 248, 255),
    "sclera_sh": (242, 232, 222, 255),
    "blush_rgb": (252, 150, 158),
    "blush_hatch_rgb": (236, 112, 126),
    "mouth_ln": (110, 62, 50, 255),
    "mouth_in": (244, 132, 134, 255),
    "tear_gl": (204, 240, 255, 235),
    "tear_pool": (154, 224, 255, 235),
    "iris_inset_inner": 12,
    "iris_inset_outer": 2,
}

UNIQUE_NAMES = [
    "16:RaccoonPerk", "17:TeaService", "18:TeaFocus", "19:BellWink",
    "20:SnackMunch", "21:ShyMaid", "22:CozyPurr", "23:PinkHeart",
]


def draw_dot_brows(draw, pal, y=38, tilt=0, rx=22, ry=11.0, asym_y=(0, 0), asym_tilt=(0, 0)):
    """
    Izayoi's signature cute plump oval dot eyebrows (`豆豆眉`), bolded and darkened (`pal["lash"]`)
    for unmistakable 53 px/m + 34-deg Stencil-hair readability and rich emotional expression!
      - tilt > 0: inner ends lower (earnest / battle / puffy-cheek angry pout)
      - tilt < 0: inner ends raised (worried / cry / shy)
    """
    col = pal["lash"]
    for idx_s, side in enumerate((-1, +1)):
        cx = 64 if side < 0 else 192
        cy = y + asym_y[idx_s]
        t_val = tilt + asym_tilt[idx_s]
        if abs(t_val) <= 2:
            # Plump high-contrast rounded oval `豆豆眉` (5.5 x 3.0 crisp dark pixels on 64x64!)
            draw.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=col)
        else:
            # Bold expressive angled pill-dot brow (keeps cute stubby rounded ends while screaming clear emotion!)
            dy_in = t_val * 0.65
            dy_out = -t_val * 0.45
            if side < 0:
                p_out = (cx - rx * 0.85, cy + dy_out)
                p_in = (cx + rx * 0.85, cy + dy_in)
            else:
                p_in = (cx - rx * 0.85, cy + dy_in)
                p_out = (cx + rx * 0.85, cy + dy_out)
            fc.draw_tapered_curve(draw, [p_out, p_in], ry * 1.65, ry * 2.05, ry * 1.75, col)


def draw_izayoi_cute_eye(
    cell_img,
    pal,
    side,
    top_y=64,
    eye_h=120,
    lid_drop=0,
    lash_tilt=0,
    pupil_scale=0.88,
    iris_scale=1.0,
    iris_shift_x=0.0,
    iris_shift_y=0.0,
    cry_pool=False,
):
    """
    Renders Izayoi's sweet, round-arched, puppy-gentle matte honey-amber eye:
    - Gently domed soft cocoa upper lash with cute drooping outer corner (never a harsh flat bar!)
    - Large luminous matte honey-gold iris with soft glowing lower crescent (strictly NO specular dots!)
    """
    draw = ImageDraw.Draw(cell_img)
    ex0 = 24 if side < 0 else 156
    ex1 = ex0 + 76
    ey0 = top_y + lid_drop
    ey1 = top_y + eye_h

    # Round soft sclera
    draw.rounded_rectangle([ex0 + 2, ey0 + 10, ex1 - 2, ey1], radius=16, fill=pal["sclera"])
    draw.rounded_rectangle([ex0 + 2, ey0 + 10, ex1 - 2, min(ey1, ey0 + 24)], radius=12, fill=pal["sclera_sh"])

    inset_in = pal.get("iris_inset_inner", 12)
    inset_out = pal.get("iris_inset_outer", 2)
    if side < 0:
        ix0, ix1 = ex0 + inset_in, ex1 - inset_out
    else:
        ix0, ix1 = ex0 + inset_out, ex1 - inset_in
    iy0 = ey0 + 13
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

    ih = max(14, iy1 - iy0)

    iris_mask = Image.new("L", cell_img.size, 0)
    md = ImageDraw.Draw(iris_mask)
    md.rounded_rectangle([ix0, iy0, ix1, iy1], radius=max(8, int(15 * iris_scale)), fill=255)

    iris_layer = Image.new("RGBA", cell_img.size, (0, 0, 0, 0))
    idraw = ImageDraw.Draw(iris_layer)
    b1 = iy0 + int(ih * 0.20)
    b2 = iy0 + int(ih * 0.50)
    b3 = iy0 + int(ih * 0.76)
    idraw.rectangle([ix0, iy0, ix1, b1], fill=pal["iris_dark"])
    idraw.rectangle([ix0, b1, ix1, b2], fill=pal["iris_top"])
    idraw.rectangle([ix0, b2, ix1, b3], fill=pal["iris_mid"])
    idraw.rectangle([ix0, b3, ix1, iy1], fill=pal["iris_bot"])

    # Soft warm centered pupil (slightly softer & sweeter than harsh black)
    pcx = (ix0 + ix1) * 0.5
    pcy = iy0 + ih * 0.43
    prx = (ix1 - ix0) * 0.22 * pupil_scale
    pry = ih * 0.19 * pupil_scale
    idraw.ellipse([pcx - prx, pcy - pry, pcx + prx, pcy + pry], fill=pal["iris_dark"])
    # Luminous matte pale-gold lower crescent glow (NO specular circular catchlight dots!)
    idraw.ellipse([ix0 + 6, iy1 - int(ih * 0.30), ix1 - 6, iy1 - 1], fill=pal["iris_glow"])

    cell_img.paste(iris_layer, (0, 0), iris_mask)

    if cry_pool:
        draw.rounded_rectangle([ex0 + 2, ey1 - 24, ex1 - 2, ey1 + 2], radius=10, fill=pal["tear_pool"])

    # Soft lower lash curve
    fc.draw_thick_curve(draw, [(ix0 + 6, iy1 + 1), (ix1 - 6, iy1 + 1)], 3.2, pal["lash_soft"])

    # Sweet gently-arched upper lash with cute drooping outer corner (big difference vs stern flat bar!)
    inner_x = ex1 + 1 if side < 0 else ex0 - 1
    outer_x = ex0 - 4 if side < 0 else ex1 + 4
    y_in = ey0 + 14 + lash_tilt * 0.85
    y_mid = ey0 + 2
    y_out = ey0 + 19 - lash_tilt * 0.35

    lash_pts = fc.quad_bezier((outer_x, y_out), ((outer_x + inner_x) * 0.5, y_mid - 2), (inner_x, y_in), n=22)
    fc.draw_tapered_curve(draw, lash_pts, 10.5, 17.5, 11.5, pal["lash"])

    # Tiny cute soft downward outer lash flick
    flick_x = outer_x - 3 if side < 0 else outer_x + 3
    flick_y = y_out + 6
    fc.draw_tapered_curve(draw, [(outer_x, y_out), (flick_x, flick_y)], 7.5, 5.0, 2.0, pal["lash"])


def render_izayoi_common(idx, pal):
    """Cute, warm, gentle Common 16 expressions tailored specifically for Izayoi!"""
    cell = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    draw = ImageDraw.Draw(cell)
    lash = pal["lash"]
    lash_soft = pal["lash_soft"]
    mouth_ln = pal["mouth_ln"]
    mouth_in = pal["mouth_in"]

    if idx == 0:
        # 0: IDLE — Super sweet warm smile + round honey-amber eyes + bold cute dot brows + rosy peach blush!
        fc.draw_blush_oval(cell, pal, 34, 190, rx=24, ry=12, alpha=160)
        fc.draw_blush_oval(cell, pal, 222, 190, rx=24, ry=12, alpha=160)
        draw_izayoi_cute_eye(cell, pal, -1, top_y=64, eye_h=120)
        draw_izayoi_cute_eye(cell, pal, +1, top_y=64, eye_h=120)
        draw_dot_brows(draw, pal, y=38, tilt=0, rx=21, ry=10.8)
        fc.draw_u_smile(draw, pal, cx=128, cy=198, half_w=16, depth=10, stroke=5.8)

    elif idx == 1:
        # 1: BLINK — Soft gentle blink + warm rosy blush + bold cute dot brows + sweet smile!
        fc.draw_blush_oval(cell, pal, 34, 190, rx=24, ry=12, alpha=160)
        fc.draw_blush_oval(cell, pal, 222, 190, rx=24, ry=12, alpha=160)
        draw_dot_brows(draw, pal, y=44, tilt=0, rx=21, ry=10.5)
        for side in (-1, +1):
            ex0 = 20 if side < 0 else 156
            ex1 = ex0 + 80
            mid_x = (ex0 + ex1) * 0.5
            pts = fc.quad_bezier((ex0 - 2, 138), (mid_x, 158), (ex1 + 2, 142), n=24)
            fc.draw_tapered_curve(draw, pts, 7.5, 15.0, 8.0, lash)
        fc.draw_u_smile(draw, pal, cx=128, cy=198, half_w=16, depth=10, stroke=5.8)

    elif idx == 3:
        # 3: BATTLE — Cute earnest courage (bright amber eyes + bold inward-tilted dot brows + confident little 'w' grin!)
        fc.draw_blush_oval(cell, pal, 34, 192, rx=22, ry=11, alpha=150)
        fc.draw_blush_oval(cell, pal, 222, 192, rx=22, ry=11, alpha=150)
        draw_izayoi_cute_eye(cell, pal, -1, top_y=66, eye_h=116, lash_tilt=5, pupil_scale=0.86)
        draw_izayoi_cute_eye(cell, pal, +1, top_y=66, eye_h=116, lash_tilt=5, pupil_scale=0.86)
        draw_dot_brows(draw, pal, y=42, tilt=15, rx=25, ry=11.5)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=199, half_w=14, depth=8.5, stroke=5.8)

    elif idx == 4:
        # 4: SURPRISED — Big adorable wide round eyes + HIGH lifted bold dot brows + cute round 'o' mouth!
        fc.draw_blush_oval(cell, pal, 34, 194, rx=24, ry=12, alpha=155)
        fc.draw_blush_oval(cell, pal, 222, 194, rx=24, ry=12, alpha=155)
        draw_izayoi_cute_eye(cell, pal, -1, top_y=58, eye_h=126, pupil_scale=0.66)
        draw_izayoi_cute_eye(cell, pal, +1, top_y=58, eye_h=126, pupil_scale=0.66)
        draw_dot_brows(draw, pal, y=26, tilt=0, rx=21, ry=11.5)
        draw.ellipse([117, 196, 139, 220], fill=mouth_in, outline=mouth_ln, width=4)

    elif idx == 7:
        # 7: SMUG — Playful mischievous raccoon teasing look + asymmetric smug brows + 'w' smile!
        fc.draw_blush_oval(cell, pal, 36, 190, rx=26, ry=13, alpha=170, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 190, rx=26, ry=13, alpha=170, hatches=True)
        draw_izayoi_cute_eye(cell, pal, -1, top_y=64, eye_h=118, lid_drop=18, lash_tilt=4, pupil_scale=0.86)
        draw_izayoi_cute_eye(cell, pal, +1, top_y=64, eye_h=118, lid_drop=18, lash_tilt=4, pupil_scale=0.86)
        draw_dot_brows(draw, pal, y=44, tilt=6, rx=23, ry=11.0, asym_y=(4, -8), asym_tilt=(4, -4))
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=199, half_w=19, depth=12.5, stroke=6.0)

    elif idx == 8:
        # 8: SWEAT PANIC — Cute flustered wide amber eyes + clearly worried upturned brows + sweat drop + wavy 'o' mouth!
        fc.draw_blush_oval(cell, pal, 34, 194, rx=24, ry=11, alpha=155)
        fc.draw_blush_oval(cell, pal, 222, 194, rx=24, ry=11, alpha=155)
        draw_izayoi_cute_eye(cell, pal, -1, top_y=64, eye_h=118, iris_scale=0.66, pupil_scale=0.68, iris_shift_x=4)
        draw_izayoi_cute_eye(cell, pal, +1, top_y=64, eye_h=118, iris_scale=0.66, pupil_scale=0.68, iris_shift_x=-4)
        draw_dot_brows(draw, pal, y=38, tilt=-15, rx=24, ry=11.0)
        fc.draw_sweat_drop(draw, pal, cx=236, cy=68, scale=1.05)
        draw.rounded_rectangle([112, 196, 144, 218], radius=9, fill=mouth_in, outline=mouth_ln, width=4)

    elif idx == 9:
        # 9: ANGRY — Unmistakable cute puffy-cheek pout (`气鼓鼓`!) with steep bold inward-V thick dot brows!
        fc.draw_blush_oval(cell, pal, 34, 188, rx=30, ry=15, alpha=195, hatches=True)
        fc.draw_blush_oval(cell, pal, 222, 188, rx=30, ry=15, alpha=195, hatches=True)
        draw_izayoi_cute_eye(cell, pal, -1, top_y=70, eye_h=112, lid_drop=5, lash_tilt=9, pupil_scale=0.84)
        draw_izayoi_cute_eye(cell, pal, +1, top_y=70, eye_h=112, lid_drop=5, lash_tilt=9, pupil_scale=0.84)
        draw_dot_brows(draw, pal, y=46, tilt=21, rx=27, ry=12.0)
        pout = fc.quad_bezier((112, 212), (128, 196), (144, 212), n=16)
        fc.draw_tapered_curve(draw, pout, 6.0, 8.5, 6.0, mouth_ln)

    elif idx == 10:
        # 10: CRY — Cute teary puppy eyes + bold sad upturned brows + tear streams + sad pout
        fc.draw_blush_oval(cell, pal, 36, 190, rx=26, ry=13, alpha=175)
        fc.draw_blush_oval(cell, pal, 220, 190, rx=26, ry=13, alpha=175)
        draw_izayoi_cute_eye(cell, pal, -1, top_y=68, eye_h=114, lash_tilt=-9, cry_pool=True)
        draw_izayoi_cute_eye(cell, pal, +1, top_y=68, eye_h=114, lash_tilt=-9, cry_pool=True)
        draw_dot_brows(draw, pal, y=40, tilt=-18, rx=25, ry=11.5)
        fc.draw_thick_curve(draw, [(44, 174), (36, 208)], 11.0, (124, 216, 255, 245))
        fc.draw_thick_curve(draw, [(212, 174), (220, 208)], 11.0, (124, 216, 255, 245))
        draw.ellipse([30, 196, 44, 212], fill=(224, 248, 255, 255))
        draw.ellipse([212, 196, 226, 212], fill=(224, 248, 255, 255))
        fc.draw_tapered_curve(draw, fc.quad_bezier((110, 216), (128, 196), (146, 216), n=18), 5.5, 8.0, 5.5, mouth_ln)

    else:
        # 2:Happy, 5:Hurt, 6:Sleepy, 11:Dizzy, 12:DefeatKO, 13:ShyBlush, 14:Starry, 15:Blank
        return fc.render_common_expression_cell(idx, pal)

    return cell


def render_izayoi_unique(idx, pal):
    cell = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    draw = ImageDraw.Draw(cell)
    lash = pal["lash"]
    lash_soft = pal["lash_soft"]
    mouth_ln = pal["mouth_ln"]
    mouth_in = pal["mouth_in"]

    if idx == 0:
        # 16: RaccoonPerk (curious adorable amber eyes glancing slightly up + HIGH perky bold dot brows + cute raccoon 'w' mouth!)
        fc.draw_blush_oval(cell, pal, 34, 190, rx=26, ry=13, alpha=175)
        fc.draw_blush_oval(cell, pal, 222, 190, rx=26, ry=13, alpha=175)
        draw_izayoi_cute_eye(cell, pal, -1, top_y=60, eye_h=124, pupil_scale=0.86, iris_shift_y=-4)
        draw_izayoi_cute_eye(cell, pal, +1, top_y=60, eye_h=124, pupil_scale=0.86, iris_shift_y=-4)
        draw_dot_brows(draw, pal, y=28, tilt=0, rx=22, ry=11.5)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=196, half_w=20, depth=13, stroke=6.2)

    elif idx == 1:
        # 17: TeaService (warm welcoming tea-house curved smile arcs + bold gentle happy brows + rosy blush + sweet 'u' smile!)
        fc.draw_blush_oval(cell, pal, 38, 184, rx=30, ry=15, alpha=185, hatches=True)
        fc.draw_blush_oval(cell, pal, 218, 184, rx=30, ry=15, alpha=185, hatches=True)
        draw_dot_brows(draw, pal, y=50, tilt=-4, rx=22, ry=11.0)
        for side in (-1, +1):
            ex0 = 22 if side < 0 else 156
            ex1 = ex0 + 78
            mid_x = (ex0 + ex1) * 0.5
            arc = fc.quad_bezier((ex0 - 4, 146), (mid_x, 98), (ex1 + 4, 146), n=24)
            fc.draw_tapered_curve(draw, arc, 12.0, 20.5, 12.0, lash)
        fc.draw_u_smile(draw, pal, cx=128, cy=196, half_w=18, depth=11, stroke=6.2)

    elif idx == 2:
        # 18: TeaFocus (`元气认真` — cute bright glowing honey-amber eyes + bold eager angled brows + sparkle + cheerful smile!)
        fc.draw_blush_oval(cell, pal, 34, 190, rx=26, ry=13, alpha=175)
        fc.draw_blush_oval(cell, pal, 222, 190, rx=26, ry=13, alpha=175)
        focus_pal = dict(pal)
        focus_pal["iris_mid"] = (242, 184, 52, 255)
        focus_pal["iris_bot"] = (255, 226, 108, 255)
        focus_pal["iris_glow"] = (255, 248, 196, 255)
        draw_izayoi_cute_eye(cell, focus_pal, -1, top_y=62, eye_h=122, lash_tilt=4, pupil_scale=0.80)
        draw_izayoi_cute_eye(cell, focus_pal, +1, top_y=62, eye_h=122, lash_tilt=4, pupil_scale=0.80)
        draw_dot_brows(draw, pal, y=38, tilt=12, rx=24, ry=11.5)
        fc.draw_stretched_star(draw, 232, 78, rx_out=15, ry_out=18, rx_in=5, ry_in=7, points=4, fill_col=lash)
        fc.draw_stretched_star(draw, 232, 78, rx_out=10, ry_out=13, rx_in=3, ry_in=4, points=4, fill_col=(255, 220, 96, 255))
        draw.chord([108, 178, 148, 224], start=0, end=180, fill=mouth_in)
        fc.draw_thick_curve(draw, [(108, 201), (148, 201)], 6.5, mouth_ln)

    elif idx == 3:
        # 19: BellWink (adorable golden-bell wink + cheerful asymmetric bold brows + golden sparkle!)
        fc.draw_blush_oval(cell, pal, 36, 190, rx=28, ry=14, alpha=185, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 190, rx=28, ry=14, alpha=185, hatches=True)
        draw_izayoi_cute_eye(cell, pal, -1, top_y=64, eye_h=120, pupil_scale=0.88)
        fc.draw_tapered_curve(draw, fc.quad_bezier((230, 102), (190, 122), (156, 138), n=16), 10.0, 17.5, 12.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((156, 138), (192, 154), (230, 168), n=16), 12.5, 17.5, 10.0, lash)
        draw_dot_brows(draw, pal, y=38, tilt=0, rx=22, ry=11.0, asym_y=(2, -6))
        fc.draw_stretched_star(draw, 232, 82, rx_out=16, ry_out=20, rx_in=6, ry_in=8, points=4, fill_col=lash)
        fc.draw_stretched_star(draw, 232, 82, rx_out=11, ry_out=14, rx_in=4, ry_in=5, points=4, fill_col=(252, 214, 102, 255))
        draw.chord([106, 178, 150, 228], start=0, end=180, fill=mouth_in)
        fc.draw_thick_curve(draw, [(106, 203), (150, 203)], 6.8, mouth_ln)

    elif idx == 4:
        # 20: SnackMunch (happy raccoon snacking on dango/tea cakes: blissful arcs + bold happy brows + puffed rosy cheeks + '3' mouth!)
        fc.draw_blush_oval(cell, pal, 34, 182, rx=34, ry=17, alpha=210, hatches=True)
        fc.draw_blush_oval(cell, pal, 222, 182, rx=34, ry=17, alpha=210, hatches=True)
        draw_dot_brows(draw, pal, y=42, tilt=-4, rx=22, ry=11.0)
        for side in (-1, +1):
            ex0 = 24 if side < 0 else 156
            ex1 = ex0 + 76
            arc = fc.quad_bezier((ex0, 142), ((ex0 + ex1) * 0.5, 92), (ex1, 142), n=18)
            fc.draw_tapered_curve(draw, arc, 11.5, 19.5, 11.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((112, 190), (140, 194), (118, 206), n=12), 7.2, 10.2, 7.2, mouth_ln)
        fc.draw_tapered_curve(draw, fc.quad_bezier((118, 206), (142, 214), (112, 224), n=12), 7.2, 10.2, 7.2, mouth_ln)

    elif idx == 5:
        # 21: ShyMaid (bashful deep rosy blush + bold shy upturned brows + shy puppy eyes + cute wavy mouth!)
        fc.draw_blush_oval(cell, pal, 36, 184, rx=34, ry=17, alpha=220, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 184, rx=34, ry=17, alpha=220, hatches=True)
        draw_izayoi_cute_eye(cell, pal, -1, top_y=66, eye_h=116, lid_drop=6, lash_tilt=-8, pupil_scale=0.88, iris_shift_x=4)
        draw_izayoi_cute_eye(cell, pal, +1, top_y=66, eye_h=116, lid_drop=6, lash_tilt=-8, pupil_scale=0.88, iris_shift_x=-4)
        draw_dot_brows(draw, pal, y=40, tilt=-16, rx=24, ry=11.5)
        wavy = fc.cubic_bezier((108, 206), (120, 196), (136, 216), (148, 204), 16)
        fc.draw_tapered_curve(draw, wavy, 6.8, 9.2, 6.8, mouth_ln)

    elif idx == 6:
        # 22: CozyPurr (`软乎蹭蹭` — ultra-sweet affectionate curved puppy eyes + bold soft drooping brows + rosy blush + 'w' purr!)
        fc.draw_blush_oval(cell, pal, 36, 182, rx=36, ry=18, alpha=220, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 182, rx=36, ry=18, alpha=220, hatches=True)
        draw_dot_brows(draw, pal, y=50, tilt=-10, rx=23, ry=11.0)
        for side in (-1, +1):
            ex0 = 22 if side < 0 else 156
            ex1 = ex0 + 78
            mid_x = (ex0 + ex1) * 0.5
            arc = fc.quad_bezier((ex0 - 2, 134), (mid_x, 104), (ex1 + 2, 146), n=22) if side < 0 else fc.quad_bezier((ex0 - 2, 146), (mid_x, 104), (ex1 + 2, 134), n=22)
            fc.draw_tapered_curve(draw, arc, 11.5, 19.5, 11.5, lash)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=196, half_w=20, depth=13, stroke=6.2)

    elif idx == 7:
        # 23: PinkHeart (classic adorable vivid sakura-pink heart eyes + bold high happy dot brows + radiant cheer smile!)
        fc.draw_blush_oval(cell, pal, 36, 194, rx=30, ry=14, alpha=205, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 194, rx=30, ry=14, alpha=205, hatches=True)
        draw_dot_brows(draw, pal, y=38, tilt=0, rx=22, ry=11.2)
        deep_outline = (132, 36, 74, 255)
        heart_fill = (255, 92, 152, 255)
        for side in (-1, +1):
            cx = 62.0 if side < 0 else 194.0
            cy = 135.0
            fc.draw_crisp_chibi_heart(
                draw, cx, cy, half_w=46.0, half_h=55.0,
                fill_col=heart_fill, outline_col=deep_outline,
                outline_w=12.5, cleft_frac=0.38,
            )
            fc.draw_crisp_chibi_heart(
                draw, cx, cy + 5.0, half_w=23.0, half_h=27.0,
                fill_col=(255, 198, 224, 255), outline_col=None, outline_w=0.0, cleft_frac=0.38,
            )
        draw.chord([104, 180, 152, 232], start=0, end=180, fill=mouth_in)
        fc.draw_thick_curve(draw, [(104, 206), (152, 206)], 7.2, mouth_ln)

    return cell


def main():
    base_dir = os.path.join(
        os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
        "UnityProject", "Assets", "_Project", "Art", "Models", "Characters", "Izayoi"
    )
    parser = argparse.ArgumentParser()
    parser.add_argument("--out-common", default=os.path.join(base_dir, "Tex_Face_Izayoi_Common_Sheet.png"))
    parser.add_argument("--out-unique", default=os.path.join(base_dir, "Tex_Face_Izayoi_Unique_Sheet.png"))
    parser.add_argument("--preview-common", default=None)
    parser.add_argument("--preview-unique", default=None)
    parser.add_argument("--cell-size", type=int, default=64)
    args = parser.parse_args()

    cell_size = args.cell_size

    # 1. Build Izayoi's custom cute Common 4x4 Atlas (256x256)
    master_common = Image.new("RGBA", (256 * 4, 256 * 4), (0, 0, 0, 0))
    for idx in range(16):
        cx, cy = idx % 4, idx // 4
        master_common.paste(render_izayoi_common(idx, IZAYOI_PAL), (cx * 256, cy * 256))
    atlas_common = fc.downsample_clean(master_common, cell_size * 4, cell_size * 4)
    os.makedirs(os.path.dirname(os.path.abspath(args.out_common)), exist_ok=True)
    atlas_common.save(args.out_common, "PNG", optimize=True)
    if args.preview_common:
        fc.save_preview_grid(
            atlas_common, args.preview_common, IZAYOI_PAL["skin_bg"], fc.COMMON_NAMES, 4, 4,
            f"Izayoi Cute Common 16-Expression Atlas ({cell_size*4}x{cell_size*4}, 4x4)"
        )

    # 2. Build Izayoi's custom cute Unique 4x2 Atlas (256x128)
    master_unique = Image.new("RGBA", (256 * 4, 256 * 2), (0, 0, 0, 0))
    for idx in range(8):
        cx, cy = idx % 4, idx // 4
        master_unique.paste(render_izayoi_unique(idx, IZAYOI_PAL), (cx * 256, cy * 256))
    atlas_unique = fc.downsample_clean(master_unique, cell_size * 4, cell_size * 2)
    os.makedirs(os.path.dirname(os.path.abspath(args.out_unique)), exist_ok=True)
    atlas_unique.save(args.out_unique, "PNG", optimize=True)
    if args.preview_unique:
        fc.save_preview_grid(
            atlas_unique, args.preview_unique, IZAYOI_PAL["skin_bg"], UNIQUE_NAMES, 4, 2,
            f"Izayoi Cute Unique 8-Expression Atlas ({cell_size*4}x{cell_size*2}, 4x2)"
        )

    print(
        f"DUAL_FACE_OK [Izayoi Cute] -> Common: {args.out_common} ({os.path.getsize(args.out_common)} B) | "
        f"Unique: {args.out_unique} ({os.path.getsize(args.out_unique)} B)"
    )


if __name__ == "__main__":
    main()
