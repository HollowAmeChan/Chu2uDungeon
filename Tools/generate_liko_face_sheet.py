#!/usr/bin/env python3
"""
Dual Face Atlas Generator for Liko (莉蔻 · 27期黑橙兔耳 · 不戴帽官方设定).
Outputs:
  - Tex_Face_Liko_Common_Sheet.png (256x256, 4x4 = slots 0..15)
  - Tex_Face_Liko_Unique_Sheet.png (256x128, 4x2 = slots 16..23)

Visual rules (SOP v3.1):
  - NO glasses, warm amber-golden-brown matte gradient eyes (deep charcoal-espresso upper lashes +
    chestnut-amber top fading smoothly to honey-gold bottom glow)
  - Strictly NO circular realistic specular catchlight dots
  - Premultiplied-alpha downsampling (handled by face_atlas_common.py) -> ZERO dark fringe
  - Symbol eyes (Starry / OrangeHeart) drawn cleanly on transparent skin with ZERO dark boxes
  - 8 Liko Unique Expressions (16..23):
      16: BunnyPerk    (兔耳灵动)
      17: CarrotMunch  (咔哧胡萝卜)
      18: AlienPewPew  (外星手枪发射)
      19: StarryHype   (暖橙星光眼)
      20: CozyWink     (元气眨眼)
      21: ShyBunny     (兔兔害羞)
      22: CheekySmirk  (俏皮鬼点子)
      23: OrangeHeart  (暖橙爱心眼)
"""

import argparse
import os
from PIL import Image, ImageDraw
import face_atlas_common as fc

# Faithful SkinIvory (Swatch 0) & warm amber-golden-brown matte gradient eyes from Liko official art & Stage 0A!
LIKO_PAL = {
    "skin_bg": (252, 224, 206),
    "lash": (58, 42, 42, 255),
    "lash_soft": (118, 84, 72, 255),
    "iris_dark": (102, 58, 22, 255),
    "iris_top": (156, 98, 30, 255),
    "iris_mid": (214, 152, 46, 255),
    "iris_bot": (246, 204, 88, 255),
    "iris_glow": (255, 238, 162, 255),
    "sclera": (255, 252, 248, 255),
    "sclera_sh": (240, 228, 218, 255),
    "blush_rgb": (252, 148, 152),
    "blush_hatch_rgb": (236, 106, 118),
    "mouth_ln": (94, 52, 46, 255),
    "mouth_in": (244, 126, 126, 255),
    "tear_gl": (204, 240, 255, 235),
    "tear_pool": (154, 224, 255, 235),
    "iris_inset_inner": 14,
    "iris_inset_outer": 2,
}

UNIQUE_NAMES = [
    "16:BunnyPerk", "17:CarrotMunch", "18:AlienPewPew", "19:StarryHype",
    "20:CozyWink", "21:ShyBunny", "22:CheekySmirk", "23:OrangeHeart",
]


def render_liko_unique(idx, pal):
    cell = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    draw = ImageDraw.Draw(cell)
    lash = pal["lash"]
    lash_soft = pal["lash_soft"]
    mouth_ln = pal["mouth_ln"]
    mouth_in = pal["mouth_in"]

    if idx == 0:
        # 16: BunnyPerk (perky wide amber eyes looking slightly upward + eager brows + cute bunny 'w' mouth!)
        fc.draw_blush_oval(cell, pal, 36, 190, rx=24, ry=12, alpha=155)
        fc.draw_blush_oval(cell, pal, 220, 190, rx=24, ry=12, alpha=155)
        fc.draw_chibi_eye(cell, pal, -1, top_y=58, eye_h=124, pupil_scale=0.90, iris_shift_y=-4)
        fc.draw_chibi_eye(cell, pal, +1, top_y=58, eye_h=124, pupil_scale=0.90, iris_shift_y=-4)
        fc.draw_tapered_curve(draw, fc.quad_bezier((26, 42), (62, 26), (96, 38), n=14), 10.0, 15.5, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((160, 38), (194, 26), (230, 42), n=14), 10.0, 15.5, 10.0, lash)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=198, half_w=20, depth=13, stroke=6.4)

    elif idx == 1:
        # 17: CarrotMunch (blissful munching happy arcs + rosy puffed cheeks + cute '3' snacking mouth!)
        fc.draw_blush_oval(cell, pal, 34, 182, rx=34, ry=17, alpha=205, hatches=True)
        fc.draw_blush_oval(cell, pal, 222, 182, rx=34, ry=17, alpha=205, hatches=True)
        for side in (-1, +1):
            ex0 = 24 if side < 0 else 156
            ex1 = ex0 + 76
            arc = fc.quad_bezier((ex0, 142), ((ex0 + ex1) * 0.5, 92), (ex1, 142), n=18)
            fc.draw_tapered_curve(draw, arc, 11.5, 20.0, 11.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((30, 56), (62, 42), (94, 56), n=14), 9.5, 14.5, 9.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((162, 56), (194, 42), (226, 56), n=14), 9.5, 14.5, 9.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((112, 190), (140, 194), (118, 206), n=12), 7.5, 10.5, 7.5, mouth_ln)
        fc.draw_tapered_curve(draw, fc.quad_bezier((118, 206), (142, 214), (112, 224), n=12), 7.5, 10.5, 7.5, mouth_ln)

    elif idx == 2:
        # 18: AlienPewPew (confident aiming wink with bright amber-orange star glint + bold grin!)
        fc.draw_blush_oval(cell, pal, 36, 190, rx=24, ry=12, alpha=165)
        fc.draw_blush_oval(cell, pal, 220, 190, rx=24, ry=12, alpha=165)
        fc.draw_chibi_eye(cell, pal, -1, top_y=62, eye_h=120, lash_tilt=6, pupil_scale=0.88)
        # Crisp playful '>' aiming wink on right eye
        fc.draw_tapered_curve(draw, fc.quad_bezier((230, 100), (190, 122), (156, 138), n=16), 10.5, 18.0, 13.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((156, 138), (192, 154), (230, 168), n=16), 13.0, 18.0, 10.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((26, 48), (62, 40), (98, 56), n=14), 10.0, 15.5, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((158, 52), (194, 38), (230, 48), n=14), 10.0, 15.5, 10.0, lash)
        # Matte pumpkin-orange 4-pt cosmic sparkle by temple (flat geometric, no specular dot!)
        fc.draw_stretched_star(draw, 232, 80, rx_out=16, ry_out=20, rx_in=6, ry_in=8, points=4, fill_col=lash)
        fc.draw_stretched_star(draw, 232, 80, rx_out=11, ry_out=14, rx_in=4, ry_in=5, points=4, fill_col=(248, 136, 42, 255))
        draw.chord([104, 178, 152, 228], start=0, end=180, fill=mouth_in)
        fc.draw_thick_curve(draw, [(104, 203), (152, 203)], 7.0, mouth_ln)

    elif idx == 3:
        # 19: StarryHype (big vivid orange-gold 4-point star eyes directly on transparent skin, ZERO dark box!)
        fc.draw_blush_oval(cell, pal, 36, 196, rx=28, ry=13, alpha=190, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 196, rx=28, ry=13, alpha=190, hatches=True)
        fc.draw_tapered_curve(draw, fc.quad_bezier((24, 52), (62, 34), (100, 50), n=14), 10.0, 15.5, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((156, 50), (194, 34), (232, 52), n=14), 10.0, 15.5, 10.0, lash)
        for side in (-1, +1):
            cx = 62 if side < 0 else 194
            cy = 132
            fc.draw_stretched_star(draw, cx, cy, rx_out=48, ry_out=58, rx_in=19, ry_in=23, points=4, fill_col=lash)
            fc.draw_stretched_star(draw, cx, cy, rx_out=38, ry_out=47, rx_in=14, ry_in=18, points=4, fill_col=(248, 136, 40, 255))
            fc.draw_stretched_star(draw, cx, cy, rx_out=22, ry_out=28, rx_in=8, ry_in=10, points=4, fill_col=(255, 226, 112, 255))
        draw.chord([102, 178, 154, 234], start=0, end=180, fill=mouth_in)
        fc.draw_thick_curve(draw, [(102, 206), (154, 206)], 7.5, mouth_ln)

    elif idx == 4:
        # 20: CozyWink (warm bright smile wink: left amber eye open, right eye soft happy curved arc + gentle 'u' smile)
        fc.draw_blush_oval(cell, pal, 36, 188, rx=26, ry=13, alpha=170, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 188, rx=26, ry=13, alpha=170, hatches=True)
        fc.draw_chibi_eye(cell, pal, -1, top_y=62, eye_h=120, pupil_scale=0.92)
        fc.draw_tapered_curve(draw, fc.quad_bezier((154, 146), (194, 100), (234, 146), n=20), 12.0, 21.0, 12.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((28, 46), (62, 34), (96, 46), n=14), 9.5, 14.5, 9.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((160, 62), (194, 48), (228, 62), n=14), 9.0, 14.0, 9.0, lash_soft)
        fc.draw_u_smile(draw, pal, cx=128, cy=198, half_w=18, depth=11, stroke=6.2)

    elif idx == 5:
        # 21: ShyBunny (flustered deep rosy cheeks + shy inward-looking amber eyes + tiny nervous wavy mouth)
        fc.draw_blush_oval(cell, pal, 36, 184, rx=34, ry=17, alpha=215, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 184, rx=34, ry=17, alpha=215, hatches=True)
        fc.draw_chibi_eye(cell, pal, -1, top_y=66, eye_h=116, lid_drop=10, lash_tilt=-8, pupil_scale=0.90, iris_shift_x=4)
        fc.draw_chibi_eye(cell, pal, +1, top_y=66, eye_h=116, lid_drop=10, lash_tilt=-8, pupil_scale=0.90, iris_shift_x=-4)
        fc.draw_tapered_curve(draw, fc.quad_bezier((24, 62), (62, 48), (98, 38), n=14), 9.5, 14.5, 9.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((158, 38), (194, 48), (232, 62), n=14), 9.5, 14.5, 9.5, lash)
        wavy = fc.cubic_bezier((108, 208), (120, 198), (136, 218), (148, 206), 16)
        fc.draw_tapered_curve(draw, wavy, 7.0, 9.5, 7.0, mouth_ln)

    elif idx == 6:
        # 22: CheekySmirk (mischievous half-lidded amber glance + asymmetric teasing brows + playful smirk!)
        fc.draw_blush_oval(cell, pal, 36, 192, rx=22, ry=11, alpha=145)
        fc.draw_blush_oval(cell, pal, 220, 192, rx=22, ry=11, alpha=145)
        fc.draw_chibi_eye(cell, pal, -1, top_y=64, eye_h=118, lid_drop=24, lash_tilt=8, pupil_scale=0.86, iris_shift_x=5)
        fc.draw_chibi_eye(cell, pal, +1, top_y=64, eye_h=118, lid_drop=24, lash_tilt=8, pupil_scale=0.86, iris_shift_x=5)
        fc.draw_tapered_curve(draw, fc.quad_bezier((26, 58), (62, 50), (98, 64), n=14), 10.5, 16.0, 10.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((230, 42), (194, 34), (158, 56), n=14), 10.5, 16.0, 10.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((104, 208), (130, 220), (156, 192), n=16), 9.0, 13.0, 9.0, mouth_ln)

    elif idx == 7:
        # 23: OrangeHeart (vivid matte pumpkin-orange & honey-gold heart eyes on transparent skin + radiant smile!)
        fc.draw_blush_oval(cell, pal, 36, 196, rx=28, ry=13, alpha=195, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 196, rx=28, ry=13, alpha=195, hatches=True)
        fc.draw_tapered_curve(draw, fc.quad_bezier((22, 56), (62, 36), (100, 54), n=16), 10.5, 16.0, 10.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((156, 54), (194, 36), (234, 56), n=16), 10.5, 16.0, 10.5, lash)
        deep_outline = (92, 42, 22, 255)
        heart_fill = (244, 118, 38, 255)
        for side in (-1, +1):
            cx = 62.0 if side < 0 else 194.0
            cy = 135.0
            fc.draw_crisp_chibi_heart(
                draw, cx, cy, half_w=46.0, half_h=55.0,
                fill_col=heart_fill, outline_col=deep_outline,
                outline_w=13.0, cleft_frac=0.38,
            )
            fc.draw_crisp_chibi_heart(
                draw, cx, cy + 5.0, half_w=23.0, half_h=27.0,
                fill_col=(255, 212, 108, 255), outline_col=None, outline_w=0.0, cleft_frac=0.38,
            )
        draw.chord([104, 180, 152, 232], start=0, end=180, fill=mouth_in)
        fc.draw_thick_curve(draw, [(104, 206), (152, 206)], 7.5, mouth_ln)

    return cell


def main():
    base_dir = os.path.join(
        os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
        "UnityProject", "Assets", "_Project", "Art", "Models", "Characters", "Liko"
    )
    os.makedirs(base_dir, exist_ok=True)
    parser = argparse.ArgumentParser()
    parser.add_argument("--out-common", default=os.path.join(base_dir, "Tex_Face_Liko_Common_Sheet.png"))
    parser.add_argument("--out-unique", default=os.path.join(base_dir, "Tex_Face_Liko_Unique_Sheet.png"))
    parser.add_argument("--preview-common", default=None)
    parser.add_argument("--preview-unique", default=None)
    parser.add_argument("--cell-size", type=int, default=64)
    args = parser.parse_args()

    fc.build_dual_face_sheets(
        "Liko",
        LIKO_PAL,
        render_liko_unique,
        UNIQUE_NAMES,
        args.out_common,
        args.out_unique,
        args.preview_common,
        args.preview_unique,
        args.cell_size,
    )


if __name__ == "__main__":
    main()
