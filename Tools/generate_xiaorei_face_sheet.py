#!/usr/bin/env python3
"""
Dual Face Atlas Generator for XiaoRei (小澪 · Independent SP Hidden Character).
Outputs:
  - Tex_Face_XiaoRei_Common_Sheet.png (256x256, 4x4 = slots 0..15)
  - Tex_Face_XiaoRei_Unique_Sheet.png (256x128, 4x2 = slots 16..23)

Visual rules (SOP v3.1):
  - Shares KuonRei family SkinIvory (Swatch 0) & warm dusty rose-pink / pink-brown matte gradient eyes
  - Strictly NO circular realistic specular catchlight dots
  - 8 SP Unique Expressions (16..23) tailored to XiaoRei (幼态贝雷帽小书包小澪):
      16: MelonSparkle  (蜜瓜开心)
      17: BurgerMunch   (汉堡嚼嚼)
      18: BeretWink     (贝雷帽眨眼)
      19: SleepyDoze    (迷糊困困)
      20: ShySatchel    (书包害羞)
      21: CuriousTilt   (好奇瞪眼)
      22: CheekyPout    (奶凶鼓腮)
      23: MintHeart     (薄荷粉心)
"""

import argparse
import os
from PIL import Image, ImageDraw
import face_atlas_common as fc

# Identical family SkinIvory & warm rose-pink / pink-brown matte gradient iris palette as KuonRei!
XIAOREI_PAL = {
    "skin_bg": (252, 226, 214),
    "lash": (74, 48, 48, 255),
    "lash_soft": (128, 88, 86, 255),
    "iris_dark": (118, 66, 74, 255),
    "iris_top": (150, 88, 96, 255),
    "iris_mid": (196, 122, 130, 255),
    "iris_bot": (236, 162, 170, 255),
    "iris_glow": (250, 204, 210, 255),
    "sclera": (255, 251, 250, 255),
    "sclera_sh": (234, 222, 224, 255),
    "blush_rgb": (246, 158, 168),
    "blush_hatch_rgb": (230, 120, 136),
    "mouth_ln": (98, 60, 62, 255),
    "mouth_in": (240, 136, 148, 255),
    "tear_gl": (208, 242, 255, 235),
    "tear_pool": (162, 228, 255, 235),
    "iris_inset_inner": 14,
    "iris_inset_outer": 2,
}

UNIQUE_NAMES = [
    "16:MelonSparkle", "17:BurgerMunch", "18:BeretWink", "19:SleepyDoze",
    "20:ShySatchel", "21:CuriousTilt", "22:CheekyPout", "23:MintHeart",
]


def render_xiaorei_unique(idx, pal):
    cell = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    draw = ImageDraw.Draw(cell)
    lash = pal["lash"]
    mouth_ln = pal["mouth_ln"]
    mouth_in = pal["mouth_in"]

    if idx == 0:
        # 16: MelonSparkle (bright youthful wide rose-pink eyes + rosy cheeks + signature cute 'w' smile!)
        fc.draw_blush_oval(cell, pal, 36, 190, rx=26, ry=13, alpha=170, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 190, rx=26, ry=13, alpha=170, hatches=True)
        fc.draw_chibi_eye(cell, pal, -1, top_y=58, eye_h=124, pupil_scale=0.92, iris_shift_y=-4)
        fc.draw_chibi_eye(cell, pal, +1, top_y=58, eye_h=124, pupil_scale=0.92, iris_shift_y=-4)
        fc.draw_tapered_curve(draw, fc.quad_bezier((28, 42), (62, 28), (96, 38), n=14), 10.0, 15.0, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((160, 38), (194, 28), (228, 42), n=14), 10.0, 15.0, 10.0, lash)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=198, half_w=20, depth=13, stroke=6.4)

    elif idx == 1:
        # 17: BurgerMunch (blissful snacking arcs + big rosy cheeks + happy '3' munching mouth!)
        fc.draw_blush_oval(cell, pal, 34, 182, rx=34, ry=17, alpha=210, hatches=True)
        fc.draw_blush_oval(cell, pal, 222, 182, rx=34, ry=17, alpha=210, hatches=True)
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
        # 18: BeretWink (cheerful wink + butter-yellow 4-pt star accent + joyful smile!)
        fc.draw_blush_oval(cell, pal, 36, 190, rx=26, ry=13, alpha=175, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 190, rx=26, ry=13, alpha=175, hatches=True)
        fc.draw_chibi_eye(cell, pal, -1, top_y=62, eye_h=120, pupil_scale=0.95)
        fc.draw_tapered_curve(draw, fc.quad_bezier((230, 102), (190, 122), (156, 138), n=16), 10.5, 18.0, 13.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((156, 138), (192, 154), (230, 168), n=16), 13.0, 18.0, 10.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((28, 46), (62, 34), (96, 46), n=14), 10.0, 15.0, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((160, 56), (194, 42), (228, 56), n=14), 10.0, 15.0, 10.0, lash)
        fc.draw_stretched_star(draw, 232, 82, rx_out=16, ry_out=20, rx_in=6, ry_in=8, points=4, fill_col=lash)
        fc.draw_stretched_star(draw, 232, 82, rx_out=11, ry_out=14, rx_in=4, ry_in=5, points=4, fill_col=(250, 224, 122, 255))
        draw.chord([106, 178, 150, 228], start=0, end=180, fill=mouth_in)
        fc.draw_thick_curve(draw, [(106, 203), (150, 203)], 7.0, mouth_ln)

    elif idx == 3:
        # 19: SleepyDoze (matches xiaorei_02_chibi_burger cozy half-lidded eyes + cute soft 'w' smile!)
        fc.draw_blush_oval(cell, pal, 36, 188, rx=28, ry=14, alpha=180)
        fc.draw_blush_oval(cell, pal, 220, 188, rx=28, ry=14, alpha=180)
        fc.draw_chibi_eye(cell, pal, -1, top_y=66, eye_h=116, lid_drop=32, lash_tilt=0, pupil_scale=0.88)
        fc.draw_chibi_eye(cell, pal, +1, top_y=66, eye_h=116, lid_drop=32, lash_tilt=0, pupil_scale=0.88)
        fc.draw_tapered_curve(draw, fc.quad_bezier((28, 66), (62, 58), (96, 66), n=14), 9.5, 14.5, 9.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((160, 66), (194, 58), (228, 66), n=14), 9.5, 14.5, 9.5, lash)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=200, half_w=18, depth=11, stroke=6.2)

    elif idx == 4:
        # 20: ShySatchel (shy inward-looking eyes + deep rosy blush hatches + tiny nervous wavy mouth)
        fc.draw_blush_oval(cell, pal, 36, 184, rx=34, ry=17, alpha=215, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 184, rx=34, ry=17, alpha=215, hatches=True)
        fc.draw_chibi_eye(cell, pal, -1, top_y=66, eye_h=116, lid_drop=10, lash_tilt=-8, pupil_scale=0.92, iris_shift_x=4)
        fc.draw_chibi_eye(cell, pal, +1, top_y=66, eye_h=116, lid_drop=10, lash_tilt=-8, pupil_scale=0.92, iris_shift_x=-4)
        fc.draw_tapered_curve(draw, fc.quad_bezier((24, 62), (62, 48), (98, 38), n=14), 9.5, 14.5, 9.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((158, 38), (194, 48), (232, 62), n=14), 9.5, 14.5, 9.5, lash)
        wavy = fc.cubic_bezier((108, 208), (120, 198), (136, 218), (148, 206), 16)
        fc.draw_tapered_curve(draw, wavy, 7.0, 9.5, 7.0, mouth_ln)

    elif idx == 5:
        # 21: CuriousTilt (big wide curious eyes + asymmetric inquisitive brows + round 'o' mouth)
        fc.draw_blush_oval(cell, pal, 36, 192, rx=22, ry=11, alpha=145)
        fc.draw_blush_oval(cell, pal, 220, 192, rx=22, ry=11, alpha=145)
        fc.draw_chibi_eye(cell, pal, -1, top_y=58, eye_h=124, pupil_scale=0.94, iris_shift_x=3)
        fc.draw_chibi_eye(cell, pal, +1, top_y=58, eye_h=124, pupil_scale=0.94, iris_shift_x=3)
        fc.draw_tapered_curve(draw, fc.quad_bezier((28, 36), (62, 24), (96, 38), n=14), 10.0, 15.0, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((160, 48), (194, 42), (228, 52), n=14), 10.0, 15.0, 10.0, lash)
        draw.ellipse([116, 190, 140, 218], fill=mouth_in, outline=mouth_ln, width=6)

    elif idx == 6:
        # 22: CheekyPout (adorable puffed-cheek little pout + angled mini brows + upside-down '^' pout mouth)
        fc.draw_blush_oval(cell, pal, 34, 186, rx=32, ry=16, alpha=195)
        fc.draw_blush_oval(cell, pal, 222, 186, rx=32, ry=16, alpha=195)
        fc.draw_chibi_eye(cell, pal, -1, top_y=64, eye_h=118, lid_drop=14, lash_tilt=8, pupil_scale=0.90)
        fc.draw_chibi_eye(cell, pal, +1, top_y=64, eye_h=118, lid_drop=14, lash_tilt=8, pupil_scale=0.90)
        fc.draw_tapered_curve(draw, fc.quad_bezier((26, 46), (62, 52), (98, 66), n=14), 10.5, 16.0, 10.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((158, 66), (194, 52), (230, 46), n=14), 10.5, 16.0, 10.5, lash)
        pout = fc.quad_bezier((108, 212), (128, 194), (148, 212), n=16)
        fc.draw_tapered_curve(draw, pout, 7.5, 10.5, 7.5, mouth_ln)

    elif idx == 7:
        # 23: MintHeart (soft rose-pink heart eyes with pastel mint-aqua inner glow on transparent skin + bright smile!)
        fc.draw_blush_oval(cell, pal, 36, 196, rx=28, ry=13, alpha=195, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 196, rx=28, ry=13, alpha=195, hatches=True)
        fc.draw_tapered_curve(draw, fc.quad_bezier((22, 56), (62, 36), (100, 54), n=16), 10.5, 15.5, 10.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((156, 54), (194, 36), (234, 56), n=16), 10.5, 15.5, 10.5, lash)
        deep_outline = (104, 54, 62, 255)
        heart_fill = (232, 124, 142, 255)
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
                fill_col=(188, 236, 232, 255), outline_col=None, outline_w=0.0, cleft_frac=0.38,
            )
        draw.chord([104, 180, 152, 232], start=0, end=180, fill=mouth_in)
        fc.draw_thick_curve(draw, [(104, 206), (152, 206)], 7.5, mouth_ln)

    return cell


def main():
    base_dir = os.path.join(
        os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
        "UnityProject", "Assets", "_Project", "Art", "Models", "Characters", "XiaoRei"
    )
    parser = argparse.ArgumentParser()
    parser.add_argument("--out-common", default=os.path.join(base_dir, "Tex_Face_XiaoRei_Common_Sheet.png"))
    parser.add_argument("--out-unique", default=os.path.join(base_dir, "Tex_Face_XiaoRei_Unique_Sheet.png"))
    parser.add_argument("--preview-common", default=None)
    parser.add_argument("--preview-unique", default=None)
    parser.add_argument("--cell-size", type=int, default=64)
    args = parser.parse_args()

    fc.build_dual_face_sheets(
        "XiaoRei",
        XIAOREI_PAL,
        render_xiaorei_unique,
        UNIQUE_NAMES,
        args.out_common,
        args.out_unique,
        args.preview_common,
        args.preview_unique,
        args.cell_size,
    )


if __name__ == "__main__":
    main()
