#!/usr/bin/env python3
"""
Dual Face Atlas Generator for Sumire (枝堇).
Outputs:
  - Tex_Face_Sumire_Common_Sheet.png (256x256, 4x4 = slots 0..15)
  - Tex_Face_Sumire_Unique_Sheet.png (256x128, 4x2 = slots 16..23)

Sumire Unique Expressions (16..23):
  16: BigTeethGrin (招牌裂嘴大牙笑 - ref sumire_chibi_02_hug_axolotl)
  17: GothicScorn (哥特冷眼斜睨)
  18: AxolotlMelt (抱小粉螈融化脸)
  19: WinkElegance (优雅单眼眨 Wink)
  20: PoisonSmile (腹黑优雅微笑)
  21: FlowerBliss (陶醉轻哼)
  22: DarkAwaken (暗夜觉醒锐眼)
  23: TearyPout (破防泪眼委屈)
"""

import argparse
import os
from PIL import Image, ImageDraw
import face_atlas_common as fc

SUMIRE_PAL = {
    "skin_bg": (248, 222, 212),
    "lash": (48, 34, 62, 255),
    "lash_soft": (86, 68, 108, 255),
    "iris_dark": (54, 42, 128, 255),
    "iris_top": (78, 62, 178, 255),
    "iris_mid": (86, 134, 226, 255),
    "iris_bot": (114, 184, 246, 255),
    "iris_glow": (158, 214, 252, 255),
    "sclera": (250, 248, 254, 255),
    "sclera_sh": (218, 212, 232, 255),
    "blush_rgb": (242, 146, 170),
    "blush_hatch_rgb": (232, 110, 140),
    "mouth_ln": (76, 52, 74, 255),
    "mouth_in": (224, 114, 144, 255),
    "tear_gl": (210, 242, 255, 235),
    "tear_pool": (148, 224, 255, 235),
    "iris_inset_inner": 16,
    "iris_inset_outer": 2,
}

UNIQUE_NAMES = [
    "16:BigTeethGrin", "17:GothicScorn", "18:AxolotlMelt", "19:WinkElegance",
    "20:PoisonSmile", "21:FlowerBliss", "22:DarkAwaken", "23:TearyPout",
]


def render_sumire_unique(idx, pal):
    cell = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    draw = ImageDraw.Draw(cell)
    lash = pal["lash"]
    lash_soft = pal["lash_soft"]
    mouth_ln = pal["mouth_ln"]
    mouth_in = pal["mouth_in"]

    if idx == 0:
        # 16: BigTeethGrin (sumire_chibi_02 iconic cheerful big teeth grin + tall ^ ^ eyes!)
        fc.draw_blush_oval(cell, pal, 38, 184, rx=28, ry=14, alpha=180, hatches=True)
        fc.draw_blush_oval(cell, pal, 218, 184, rx=28, ry=14, alpha=180, hatches=True)
        for side in (-1, +1):
            ex0 = 24 if side < 0 else 156
            ex1 = ex0 + 76
            mid = (ex0 + ex1) * 0.5
            fc.draw_tapered_curve(draw, fc.quad_bezier((ex0 + 2, 66), (mid, 38), (ex1 - 2, 66), n=16), 11.0, 17.0, 11.0, lash)
            fc.draw_tapered_curve(draw, fc.quad_bezier((ex0 - 4, 146), (mid, 82), (ex1 + 4, 146), n=26), 14.0, 25.0, 14.0, lash)
        # Wide cheerful white teeth D grin!
        draw.chord([86, 158, 170, 234], start=0, end=180, fill=(255, 252, 254, 255), outline=mouth_ln, width=6)
        for tx in (106, 128, 150):
            draw.line([(tx, 196), (tx, 230)], fill=mouth_ln, width=4)
        fc.draw_thick_curve(draw, [(86, 196), (170, 196)], 6.5, mouth_ln)

    elif idx == 1:
        # 17: GothicScorn (cold half-lidded side glance + cool sharp brow + flat disdain line)
        fc.draw_blush_oval(cell, pal, 36, 192, rx=16, ry=8, alpha=70)
        fc.draw_blush_oval(cell, pal, 220, 192, rx=16, ry=8, alpha=70)
        fc.draw_chibi_eye(cell, pal, -1, top_y=64, eye_h=118, lid_drop=36, lash_tilt=6, iris_shift_x=6, pupil_scale=0.80)
        fc.draw_chibi_eye(cell, pal, +1, top_y=64, eye_h=118, lid_drop=36, lash_tilt=6, iris_shift_x=6, pupil_scale=0.80)
        fc.draw_tapered_curve(draw, fc.quad_bezier((26, 68), (62, 64), (100, 74), n=16), 10.0, 15.0, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((230, 62), (192, 64), (156, 74), n=16), 10.0, 15.0, 10.0, lash)
        fc.draw_thick_curve(draw, [(115, 208), (141, 206)], 6.0, mouth_ln)

    elif idx == 2:
        # 18: AxolotlMelt (pill/dot eyes + massive rosy blush + soft melting w smile!)
        fc.draw_blush_oval(cell, pal, 42, 182, rx=34, ry=18, alpha=210, hatches=True)
        fc.draw_blush_oval(cell, pal, 214, 182, rx=34, ry=18, alpha=210, hatches=True)
        fc.draw_thick_curve(draw, [(42, 74), (82, 74)], 8.5, lash_soft)
        fc.draw_thick_curve(draw, [(174, 74), (214, 74)], 8.5, lash_soft)
        draw.rounded_rectangle([42, 106, 86, 160], radius=20, fill=lash)
        draw.rounded_rectangle([170, 106, 214, 160], radius=20, fill=lash)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=196, half_w=22, depth=14, stroke=6.2)

    elif idx == 3:
        # 19: WinkElegance (graceful curved closed wink on left + glowing blue-violet eye on right + gentle smile)
        fc.draw_blush_oval(cell, pal, 36, 188, rx=22, ry=11, alpha=145)
        fc.draw_blush_oval(cell, pal, 220, 188, rx=22, ry=11, alpha=145)
        # Left eye: graceful smiling wink arc
        fc.draw_tapered_curve(draw, fc.quad_bezier((22, 140), (62, 98), (100, 140), n=22), 11.0, 20.0, 11.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((26, 68), (62, 54), (96, 66), n=14), 9.0, 14.0, 9.0, lash)
        # Right eye: calm bright iris
        fc.draw_chibi_eye(cell, pal, +1, top_y=64, eye_h=118)
        fc.draw_tapered_curve(draw, fc.quad_bezier((160, 56), (194, 46), (228, 58), n=14), 9.0, 14.0, 9.0, lash)
        fc.draw_u_smile(draw, pal, cx=128, cy=200, half_w=15, depth=9, stroke=5.5)

    elif idx == 4:
        # 20: PoisonSmile (mischievous closed curved eyes + sharp inner-tilted brows + playful smirk)
        fc.draw_blush_oval(cell, pal, 38, 188, rx=22, ry=11, alpha=130)
        fc.draw_blush_oval(cell, pal, 218, 188, rx=22, ry=11, alpha=130)
        for side in (-1, +1):
            ex0 = 22 if side < 0 else 158
            ex1 = ex0 + 76
            mid = (ex0 + ex1) * 0.5
            fc.draw_tapered_curve(draw, fc.quad_bezier((ex0 - 2, 142), (mid, 108), (ex1 + 2, 142), n=22), 11.0, 20.0, 11.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((24, 56), (62, 54), (100, 72), n=16), 10.0, 15.0, 11.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((232, 56), (194, 54), (156, 72), n=16), 10.0, 15.0, 11.0, lash)
        # Asymmetric sly smirk
        fc.draw_tapered_curve(draw, fc.quad_bezier((112, 204), (132, 214), (146, 196), n=16), 5.0, 6.8, 5.0, mouth_ln)

    elif idx == 5:
        # 21: FlowerBliss (dreamy serene half-closed flower bliss + soft rosy glow + sweet humming 'o')
        fc.draw_blush_oval(cell, pal, 38, 186, rx=26, ry=13, alpha=175, hatches=True)
        fc.draw_blush_oval(cell, pal, 218, 186, rx=26, ry=13, alpha=175, hatches=True)
        fc.draw_chibi_eye(cell, pal, -1, top_y=64, eye_h=118, lid_drop=32, lash_tilt=-6, pupil_scale=0.85)
        fc.draw_chibi_eye(cell, pal, +1, top_y=64, eye_h=118, lid_drop=32, lash_tilt=-6, pupil_scale=0.85)
        fc.draw_tapered_curve(draw, fc.quad_bezier((28, 76), (62, 64), (96, 68), n=14), 8.5, 13.0, 8.5, lash_soft)
        fc.draw_tapered_curve(draw, fc.quad_bezier((228, 76), (194, 64), (160, 68), n=14), 8.5, 13.0, 8.5, lash_soft)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=200, half_w=14, depth=9, stroke=5.5)

    elif idx == 6:
        # 22: DarkAwaken (intense narrow glowing azure-diamond pupil eyes + steep fierce brows + spellchant 'o')
        fc.draw_blush_oval(cell, pal, 34, 192, rx=18, ry=9, alpha=90)
        fc.draw_blush_oval(cell, pal, 222, 192, rx=18, ry=9, alpha=90)
        fc.draw_chibi_eye(cell, pal, -1, top_y=72, eye_h=108, lid_drop=12, lash_tilt=14, pupil_scale=0.60)
        fc.draw_chibi_eye(cell, pal, +1, top_y=72, eye_h=108, lid_drop=12, lash_tilt=14, pupil_scale=0.60)
        fc.draw_flat_star(draw, 68, 126, r_outer=20, r_inner=8, points=4, fill_col=(184, 240, 255, 255))
        fc.draw_flat_star(draw, 188, 126, r_outer=20, r_inner=8, points=4, fill_col=(184, 240, 255, 255))
        fc.draw_tapered_curve(draw, fc.quad_bezier((22, 36), (64, 48), (104, 70), n=16), 11.0, 18.0, 13.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((234, 36), (192, 48), (152, 70), n=16), 11.0, 18.0, 13.0, lash)
        draw.ellipse([116, 196, 140, 222], fill=mouth_in, outline=mouth_ln, width=3)

    elif idx == 7:
        # 23: TearyPout (flustered teary eyes + heavy blush hatches + tiny pouty upside-down 'n')
        fc.draw_blush_oval(cell, pal, 42, 184, rx=32, ry=16, alpha=205, hatches=True)
        fc.draw_blush_oval(cell, pal, 214, 184, rx=32, ry=16, alpha=205, hatches=True)
        fc.draw_chibi_eye(cell, pal, -1, top_y=68, eye_h=114, lash_tilt=-8, cry_pool=True)
        fc.draw_chibi_eye(cell, pal, +1, top_y=68, eye_h=114, lash_tilt=-8, cry_pool=True)
        fc.draw_tapered_curve(draw, fc.quad_bezier((24, 68), (62, 56), (98, 42), n=14), 9.0, 14.0, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((232, 68), (194, 56), (158, 42), n=14), 9.0, 14.0, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((114, 214), (128, 196), (142, 214), n=16), 5.5, 8.0, 5.5, mouth_ln)

    return cell


def main():
    base_dir = os.path.join(
        os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
        "UnityProject", "Assets", "_Project", "Art", "Models", "Characters", "Sumire"
    )
    parser = argparse.ArgumentParser()
    parser.add_argument("--out-common", default=os.path.join(base_dir, "Tex_Face_Sumire_Common_Sheet.png"))
    parser.add_argument("--out-unique", default=os.path.join(base_dir, "Tex_Face_Sumire_Unique_Sheet.png"))
    parser.add_argument("--preview-common", default=None)
    parser.add_argument("--preview-unique", default=None)
    parser.add_argument("--cell-size", type=int, default=64)
    args = parser.parse_args()

    fc.build_dual_face_sheets(
        "Sumire",
        SUMIRE_PAL,
        render_sumire_unique,
        UNIQUE_NAMES,
        args.out_common,
        args.out_unique,
        args.preview_common,
        args.preview_unique,
        args.cell_size,
    )


if __name__ == "__main__":
    main()
