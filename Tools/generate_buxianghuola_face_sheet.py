#!/usr/bin/env python3
"""
Dual Face Atlas Generator for Buxianghuola (不响嚯啦 · SP Hidden Character).
Outputs:
  - Tex_Face_Buxianghuola_Common_Sheet.png (256x256, 4x4 = slots 0..15)
  - Tex_Face_Buxianghuola_Unique_Sheet.png (256x128, 4x2 = slots 16..23)

Visual rules:
  - NO glasses, vivid ruby-red matte gradient eyes (dark charcoal-plum upper lashes + ruby iris + soft pink bottom glow)
  - Strictly NO circular realistic specular catchlight dots
  - 8 SP Unique Expressions (16..23) tailored to bunny-ear shrine-maiden maid persona:
      16: BunnyPerk    (兔耳灵动)
      17: BellChime    (铃铛清响)
      18: TeaMaidSmile (茶点微笑)
      19: MikoBlush    (红脸害羞)
      20: ShrineChant  (巫女祈福)
      21: MochiMunch   (嚼嚼团子)
      22: QuietShh     (不响嘘嘘)
      23: RubyHeart    (红宝爱心)
"""

import argparse
import os
from PIL import Image, ImageDraw
import face_atlas_common as fc

# Faithful SkinIvory (Swatch 0) & vivid matte ruby-red gradient eyes from Buxianghuola Stage 0A!
BUXIANGHUOLA_PAL = {
    "skin_bg": (252, 224, 206),
    "lash": (64, 34, 42, 255),
    "lash_soft": (122, 66, 78, 255),
    "iris_dark": (108, 16, 40, 255),
    "iris_top": (156, 20, 56, 255),
    "iris_mid": (204, 34, 78, 255),
    "iris_bot": (238, 86, 122, 255),
    "iris_glow": (255, 162, 186, 255),
    "sclera": (255, 250, 250, 255),
    "sclera_sh": (234, 218, 222, 255),
    "blush_rgb": (248, 148, 164),
    "blush_hatch_rgb": (236, 108, 134),
    "mouth_ln": (88, 48, 56, 255),
    "mouth_in": (238, 118, 138, 255),
    "tear_gl": (204, 240, 255, 235),
    "tear_pool": (154, 224, 255, 235),
    "iris_inset_inner": 14,
    "iris_inset_outer": 2,
}

UNIQUE_NAMES = [
    "16:BunnyPerk", "17:BellChime", "18:TeaMaidSmile", "19:MikoBlush",
    "20:ShrineChant", "21:MochiMunch", "22:QuietShh", "23:RubyHeart",
]


def render_buxianghuola_unique(idx, pal):
    cell = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    draw = ImageDraw.Draw(cell)
    lash = pal["lash"]
    lash_soft = pal["lash_soft"]
    mouth_ln = pal["mouth_ln"]
    mouth_in = pal["mouth_in"]

    if idx == 0:
        # 16: BunnyPerk (perky bright wide ruby eyes glancing slightly up + raised brows + eager bunny 'w' mouth!)
        fc.draw_blush_oval(cell, pal, 36, 190, rx=22, ry=11, alpha=145)
        fc.draw_blush_oval(cell, pal, 220, 190, rx=22, ry=11, alpha=145)
        fc.draw_chibi_eye(cell, pal, -1, top_y=58, eye_h=124, pupil_scale=0.92, iris_shift_y=-4)
        fc.draw_chibi_eye(cell, pal, +1, top_y=58, eye_h=124, pupil_scale=0.92, iris_shift_y=-4)
        fc.draw_tapered_curve(draw, fc.quad_bezier((28, 42), (62, 26), (96, 38), n=14), 10.0, 15.5, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((160, 38), (194, 26), (228, 42), n=14), 10.0, 15.5, 10.0, lash)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=198, half_w=20, depth=13, stroke=6.4)

    elif idx == 1:
        # 17: BellChime (cheerful golden-bell wink: left eye vivid ruby, right eye playful curved '>' wink + gold 4-pt chime sparkle!)
        fc.draw_blush_oval(cell, pal, 36, 190, rx=26, ry=13, alpha=170, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 190, rx=26, ry=13, alpha=170, hatches=True)
        fc.draw_chibi_eye(cell, pal, -1, top_y=62, eye_h=120, pupil_scale=0.95)
        # Right eye crisp joyful wink
        fc.draw_tapered_curve(draw, fc.quad_bezier((230, 102), (190, 122), (156, 138), n=16), 10.5, 18.0, 13.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((156, 138), (192, 154), (230, 168), n=16), 13.0, 18.0, 10.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((28, 46), (62, 34), (96, 46), n=14), 10.0, 15.0, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((160, 56), (194, 42), (228, 56), n=14), 10.0, 15.0, 10.0, lash)
        # Tiny matte golden chime diamond by right temple (flat geometric, no specular dot!)
        fc.draw_stretched_star(draw, 232, 82, rx_out=16, ry_out=20, rx_in=6, ry_in=8, points=4, fill_col=lash)
        fc.draw_stretched_star(draw, 232, 82, rx_out=11, ry_out=14, rx_in=4, ry_in=5, points=4, fill_col=(246, 206, 98, 255))
        draw.chord([106, 178, 150, 228], start=0, end=180, fill=mouth_in)
        fc.draw_thick_curve(draw, [(106, 203), (150, 203)], 7.0, mouth_ln)

    elif idx == 2:
        # 18: TeaMaidSmile (serene welcoming shrine-maid curved smile arcs + warm blush + gentle 'u' smile!)
        fc.draw_blush_oval(cell, pal, 38, 184, rx=28, ry=14, alpha=175, hatches=True)
        fc.draw_blush_oval(cell, pal, 218, 184, rx=28, ry=14, alpha=175, hatches=True)
        for side in (-1, +1):
            ex0 = 22 if side < 0 else 156
            ex1 = ex0 + 78
            mid_x = (ex0 + ex1) * 0.5
            fc.draw_tapered_curve(draw, fc.quad_bezier((ex0 + 4, 68), (mid_x, 52), (ex1 - 4, 66), n=16), 9.0, 14.5, 9.0, lash_soft)
            arc = fc.quad_bezier((ex0 - 4, 146), (mid_x, 102), (ex1 + 4, 146), n=24)
            fc.draw_tapered_curve(draw, arc, 12.5, 22.0, 12.5, lash)
        fc.draw_u_smile(draw, pal, cx=128, cy=198, half_w=17, depth=10, stroke=6.2)

    elif idx == 3:
        # 19: MikoBlush (flustered deep rosy bunny blush + shy inward-looking ruby eyes + tiny nervous wavy mouth!)
        fc.draw_blush_oval(cell, pal, 36, 184, rx=34, ry=17, alpha=215, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 184, rx=34, ry=17, alpha=215, hatches=True)
        fc.draw_chibi_eye(cell, pal, -1, top_y=66, eye_h=116, lid_drop=10, lash_tilt=-8, pupil_scale=0.92, iris_shift_x=4)
        fc.draw_chibi_eye(cell, pal, +1, top_y=66, eye_h=116, lid_drop=10, lash_tilt=-8, pupil_scale=0.92, iris_shift_x=-4)
        fc.draw_tapered_curve(draw, fc.quad_bezier((24, 62), (62, 48), (98, 38), n=14), 9.5, 14.5, 9.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((158, 38), (194, 48), (232, 62), n=14), 9.5, 14.5, 9.5, lash)
        wavy = fc.cubic_bezier((108, 208), (120, 198), (136, 218), (148, 206), 16)
        fc.draw_tapered_curve(draw, wavy, 7.0, 9.5, 7.0, mouth_ln)

    elif idx == 4:
        # 20: ShrineChant (calm mystical shrine-maiden prayer: serene lowered lids + warm golden-ruby glow + peaceful line smile!)
        fc.draw_blush_oval(cell, pal, 36, 190, rx=20, ry=10, alpha=115)
        fc.draw_blush_oval(cell, pal, 220, 190, rx=20, ry=10, alpha=115)
        chant_pal = dict(pal)
        chant_pal["iris_bot"] = (242, 154, 96, 255)
        chant_pal["iris_glow"] = (255, 224, 144, 255)
        fc.draw_chibi_eye(cell, chant_pal, -1, top_y=66, eye_h=116, lid_drop=28, lash_tilt=4, pupil_scale=0.84)
        fc.draw_chibi_eye(cell, chant_pal, +1, top_y=66, eye_h=116, lid_drop=28, lash_tilt=4, pupil_scale=0.84)
        fc.draw_tapered_curve(draw, fc.quad_bezier((26, 62), (62, 54), (98, 60), n=14), 9.5, 15.0, 9.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((158, 60), (194, 54), (230, 62), n=14), 9.5, 15.0, 9.5, lash)
        fc.draw_u_smile(draw, pal, cx=128, cy=204, half_w=13, depth=6, stroke=5.5)

    elif idx == 5:
        # 21: MochiMunch (happy bunny snacking on mochi: blissful high arcs + puffed rosy cheeks + cute '3' munching mouth!)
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

    elif idx == 6:
        # 22: QuietShh (playful "不响！" cheeky half-lidded ruby smirk + asymmetrical teasing brows + mischievous grin!)
        fc.draw_blush_oval(cell, pal, 36, 192, rx=22, ry=11, alpha=145)
        fc.draw_blush_oval(cell, pal, 220, 192, rx=22, ry=11, alpha=145)
        fc.draw_chibi_eye(cell, pal, -1, top_y=64, eye_h=118, lid_drop=24, lash_tilt=8, pupil_scale=0.86, iris_shift_x=5)
        fc.draw_chibi_eye(cell, pal, +1, top_y=64, eye_h=118, lid_drop=24, lash_tilt=8, pupil_scale=0.86, iris_shift_x=5)
        fc.draw_tapered_curve(draw, fc.quad_bezier((26, 58), (62, 50), (98, 64), n=14), 10.5, 16.0, 10.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((230, 42), (194, 34), (158, 56), n=14), 10.5, 16.0, 10.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((104, 208), (130, 220), (156, 192), n=16), 9.0, 13.0, 9.0, mouth_ln)

    elif idx == 7:
        # 23: RubyHeart (vivid matte ruby-rose heart eyes on clean transparent skin + radiant cheer smile!)
        fc.draw_blush_oval(cell, pal, 36, 196, rx=28, ry=13, alpha=195, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 196, rx=28, ry=13, alpha=195, hatches=True)
        fc.draw_tapered_curve(draw, fc.quad_bezier((22, 56), (62, 36), (100, 54), n=16), 10.5, 16.0, 10.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((156, 54), (194, 36), (234, 56), n=16), 10.5, 16.0, 10.5, lash)
        deep_outline = (92, 18, 38, 255)
        heart_fill = (228, 36, 82, 255)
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
                fill_col=(255, 152, 180, 255), outline_col=None, outline_w=0.0, cleft_frac=0.38,
            )
        draw.chord([104, 180, 152, 232], start=0, end=180, fill=mouth_in)
        fc.draw_thick_curve(draw, [(104, 206), (152, 206)], 7.5, mouth_ln)

    return cell


def main():
    base_dir = os.path.join(
        os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
        "UnityProject", "Assets", "_Project", "Art", "Models", "Characters", "Buxianghuola"
    )
    parser = argparse.ArgumentParser()
    parser.add_argument("--out-common", default=os.path.join(base_dir, "Tex_Face_Buxianghuola_Common_Sheet.png"))
    parser.add_argument("--out-unique", default=os.path.join(base_dir, "Tex_Face_Buxianghuola_Unique_Sheet.png"))
    parser.add_argument("--preview-common", default=None)
    parser.add_argument("--preview-unique", default=None)
    parser.add_argument("--cell-size", type=int, default=64)
    args = parser.parse_args()

    fc.build_dual_face_sheets(
        "Buxianghuola",
        BUXIANGHUOLA_PAL,
        render_buxianghuola_unique,
        UNIQUE_NAMES,
        args.out_common,
        args.out_unique,
        args.preview_common,
        args.preview_unique,
        args.cell_size,
    )


if __name__ == "__main__":
    main()
