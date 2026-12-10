#!/usr/bin/env python3
"""
Dual Face Atlas Generator for Hazel (灰泽满 · Disciplinary Committee Officer).
Outputs:
  - Tex_Face_Hazel_Common_Sheet.png (256x256, 4x4 = slots 0..15)
  - Tex_Face_Hazel_Unique_Sheet.png (256x128, 4x2 = slots 16..23)

Visual rules (SOP v3.1):
  - Cool slate-grey matte gradient chibi eyes matching Hazel's canonical eye palette
  - Strictly NO circular realistic specular catchlight dots
  - 8 Hazel Unique Expressions (16..23) drawn from official/chibi expression references:
      16: DeadpanGlare      (招牌死鱼眼无语)
      17: CalmLecture       (眯眼风纪说教)
      18: XDCheer           (XD开心吐舌)
      19: WhiteRingShock    (白圈震惊)
      20: DisciplinaryCross (风纪驳回)
      21: DisciplinaryCheck (风纪通过)
      22: MegaphoneShout    (大喇叭喊话)
      23: MintJellyBliss    (果冻陶醉)
"""

import argparse
import os
from PIL import Image, ImageDraw
import face_atlas_common as fc

# Faithful SkinIvory (Swatch 0) & matte cool slate-grey gradient eyes from Hazel Stage 0A!
HAZEL_PAL = {
    "skin_bg": (252, 226, 212),
    "lash": (54, 52, 62, 255),
    "lash_soft": (112, 114, 126, 255),
    "iris_dark": (62, 68, 82, 255),
    "iris_top": (86, 94, 110, 255),
    "iris_mid": (124, 134, 150, 255),
    "iris_bot": (164, 174, 188, 255),
    "iris_glow": (200, 208, 218, 255),
    "sclera": (254, 252, 250, 255),
    "sclera_sh": (226, 228, 236, 255),
    "blush_rgb": (246, 154, 166),
    "blush_hatch_rgb": (234, 112, 132),
    "mouth_ln": (82, 56, 62, 255),
    "mouth_in": (236, 122, 138, 255),
    "tear_gl": (198, 240, 255, 235),
    "tear_pool": (148, 224, 255, 235),
    "iris_inset_inner": 14,
    "iris_inset_outer": 2,
}

UNIQUE_NAMES = [
    "16:DeadpanGlare",
    "17:CalmLecture",
    "18:XDCheer",
    "19:WhiteRingShock",
    "20:DisciplinaryCross",
    "21:DisciplinaryCheck",
    "22:MegaphoneShout",
    "23:MintJellyBliss",
]


def render_hazel_unique(idx, pal):
    cell = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    draw = ImageDraw.Draw(cell)
    lash = pal["lash"]
    lash_soft = pal["lash_soft"]
    mouth_ln = pal["mouth_ln"]
    mouth_in = pal["mouth_in"]

    if idx == 0:
        # 16: DeadpanGlare (iconic hazel_chibi_expr_04_deadpan: muted sage-slate flat rectangular half-eyes + '^' mouth)
        fc.draw_blush_oval(cell, pal, 34, 192, rx=24, ry=12, alpha=155, hatches=True)
        fc.draw_blush_oval(cell, pal, 222, 192, rx=24, ry=12, alpha=155, hatches=True)
        dead_pal = dict(pal)
        dead_pal["iris_dark"] = (92, 102, 94, 255)
        dead_pal["iris_top"] = (118, 132, 118, 255)
        dead_pal["iris_mid"] = (146, 160, 144, 255)
        dead_pal["iris_bot"] = (168, 180, 164, 255)
        dead_pal["iris_glow"] = (182, 192, 178, 255)
        fc.draw_chibi_eye(cell, dead_pal, -1, top_y=64, eye_h=118, lid_drop=32, pupil_scale=0.0)
        fc.draw_chibi_eye(cell, dead_pal, +1, top_y=64, eye_h=118, lid_drop=32, pupil_scale=0.0)
        fc.draw_tapered_curve(draw, fc.quad_bezier((26, 60), (62, 56), (98, 60), n=14), 10.0, 15.0, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((158, 60), (194, 56), (230, 60), n=14), 10.0, 15.0, 10.0, lash)
        # Small deadpan inverted '^' mouth
        fc.draw_tapered_curve(draw, [(114, 214), (128, 198), (142, 214)], 7.5, 10.0, 7.5, mouth_ln)

    elif idx == 1:
        # 17: CalmLecture (hazel_chibi_expr_01_calm: thick horizontal '--' shut eyes + earnest arched brows + pink triangle mouth)
        fc.draw_blush_oval(cell, pal, 34, 188, rx=26, ry=13, alpha=165, hatches=True)
        fc.draw_blush_oval(cell, pal, 222, 188, rx=26, ry=13, alpha=165, hatches=True)
        for side in (-1, +1):
            ex0 = 20 if side < 0 else 156
            ex1 = ex0 + 80
            fc.draw_tapered_curve(draw, [(ex0, 134), ((ex0 + ex1) * 0.5, 132), (ex1, 134)], 14.0, 22.0, 14.0, lash)
            fc.draw_tapered_curve(draw, [(ex0 + 12, 114), (ex1 - 12, 114)], 5.0, 7.5, 5.0, lash_soft)
        fc.draw_tapered_curve(draw, fc.quad_bezier((26, 62), (62, 48), (98, 42), n=14), 9.5, 14.5, 9.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((158, 42), (194, 48), (230, 62), n=14), 9.5, 14.5, 9.5, lash)
        tri = [(128, 178), (108, 222), (148, 222)]
        draw.polygon(tri, fill=mouth_in)
        fc.draw_thick_curve(draw, tri + [tri[0]], 7.5, mouth_ln)

    elif idx == 2:
        # 18: XDCheer (hazel_chibi_expr_02_xd_happy: bold '> <' happy eyes + playful cat-w tongue smile)
        fc.draw_blush_oval(cell, pal, 34, 188, rx=28, ry=14, alpha=185, hatches=True)
        fc.draw_blush_oval(cell, pal, 222, 188, rx=28, ry=14, alpha=185, hatches=True)
        # Left '>'
        fc.draw_tapered_curve(draw, [(22, 98), (98, 134)], 13.0, 20.0, 15.0, lash)
        fc.draw_tapered_curve(draw, [(98, 134), (22, 170)], 15.0, 20.0, 13.0, lash)
        # Right '<'
        fc.draw_tapered_curve(draw, [(234, 98), (158, 134)], 13.0, 20.0, 15.0, lash)
        fc.draw_tapered_curve(draw, [(158, 134), (234, 170)], 15.0, 20.0, 13.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((28, 52), (62, 38), (96, 52), n=14), 10.0, 15.0, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((160, 52), (194, 38), (228, 52), n=14), 10.0, 15.0, 10.0, lash)
        # Open happy tongue under w mouth
        draw.chord([108, 186, 148, 236], start=0, end=180, fill=mouth_in)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=196, half_w=22, depth=12, stroke=7.0)

    elif idx == 3:
        # 19: WhiteRingShock (hazel_chibi_expr_03_shock: big bold white-ring 'O O' shock eyes + jagged open shock mouth)
        fc.draw_blush_oval(cell, pal, 32, 192, rx=24, ry=12, alpha=155, hatches=True)
        fc.draw_blush_oval(cell, pal, 224, 192, rx=24, ry=12, alpha=155, hatches=True)
        for side in (-1, +1):
            cx = 62 if side < 0 else 194
            cy = 132
            rx, ry = 42, 46
            draw.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=lash)
            draw.ellipse([cx - rx + 13, cy - ry + 13, cx + rx - 13, cy + ry - 13], fill=(254, 253, 250, 255))
        fc.draw_tapered_curve(draw, fc.quad_bezier((28, 54), (62, 36), (96, 48), n=14), 10.0, 15.0, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((160, 48), (194, 36), (228, 54), n=14), 10.0, 15.0, 10.0, lash)
        poly = [(104, 226), (110, 186), (120, 200), (128, 184), (136, 200), (146, 186), (152, 226)]
        draw.polygon(poly, fill=mouth_in)
        fc.draw_thick_curve(draw, poly + [poly[0]], 7.2, mouth_ln)

    elif idx == 4:
        # 20: DisciplinaryCross (stern disapproving slate eyes + bold crimson 'X' mark on right cheek/temple + scolding mouth)
        fc.draw_blush_oval(cell, pal, 36, 192, rx=20, ry=10, alpha=125)
        fc.draw_chibi_eye(cell, pal, -1, top_y=64, eye_h=118, lid_drop=24, lash_tilt=12, pupil_scale=0.88)
        fc.draw_chibi_eye(cell, pal, +1, top_y=64, eye_h=118, lid_drop=24, lash_tilt=12, pupil_scale=0.88)
        fc.draw_tapered_curve(draw, fc.quad_bezier((22, 46), (62, 52), (100, 68), n=14), 11.0, 17.0, 11.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((156, 68), (194, 52), (234, 46), n=14), 11.0, 17.0, 11.0, lash)
        # Crisp crimson disciplinary 'X' stamp accent near right cheek (readable at 53 px/m!)
        red_col = (224, 62, 74, 255)
        fc.draw_thick_curve(draw, [(204, 180), (242, 218)], 12.0, lash)
        fc.draw_thick_curve(draw, [(242, 180), (204, 218)], 12.0, lash)
        fc.draw_thick_curve(draw, [(206, 182), (240, 216)], 7.0, red_col)
        fc.draw_thick_curve(draw, [(240, 182), (206, 216)], 7.0, red_col)
        draw.rounded_rectangle([108, 192, 148, 224], radius=10, fill=mouth_in)
        fc.draw_thick_curve(draw, [(108, 192), (148, 192), (148, 224), (108, 224), (108, 192)], 6.5, mouth_ln)

    elif idx == 5:
        # 21: DisciplinaryCheck (hazel_chibi_icon_02_check: bright left eye + cheerful right wink + mint-gold check sparkle!)
        fc.draw_blush_oval(cell, pal, 36, 190, rx=26, ry=13, alpha=170, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 190, rx=26, ry=13, alpha=170, hatches=True)
        fc.draw_chibi_eye(cell, pal, -1, top_y=60, eye_h=122, pupil_scale=0.95)
        # Cheerful curved right wink
        wink_arc = fc.quad_bezier((156, 144), (194, 102), (232, 144), n=20)
        fc.draw_tapered_curve(draw, wink_arc, 12.5, 22.0, 12.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((26, 44), (62, 32), (98, 44), n=14), 10.0, 15.5, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((158, 52), (194, 38), (230, 52), n=14), 10.0, 15.5, 10.0, lash)
        # Mint-green disciplinary checkmark accent near right cheek
        mint_col = (94, 216, 166, 255)
        chk = [(198, 198), (214, 216), (244, 178)]
        fc.draw_thick_curve(draw, chk, 13.0, lash)
        fc.draw_thick_curve(draw, chk, 7.5, mint_col)
        draw.chord([104, 178, 152, 232], start=0, end=180, fill=mouth_in)
        fc.draw_thick_curve(draw, [(104, 205), (152, 205)], 7.2, mouth_ln)

    elif idx == 6:
        # 22: MegaphoneShout (fired-up disciplinary megaphone call: intense brows + focused eyes + big shouting 'D' mouth!)
        fc.draw_blush_oval(cell, pal, 34, 192, rx=22, ry=11, alpha=145)
        fc.draw_blush_oval(cell, pal, 222, 192, rx=22, ry=11, alpha=145)
        fc.draw_chibi_eye(cell, pal, -1, top_y=62, eye_h=120, lid_drop=6, lash_tilt=10, pupil_scale=0.84)
        fc.draw_chibi_eye(cell, pal, +1, top_y=62, eye_h=120, lid_drop=6, lash_tilt=10, pupil_scale=0.84)
        fc.draw_tapered_curve(draw, fc.quad_bezier((20, 42), (62, 50), (102, 66), n=14), 11.5, 17.5, 11.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((154, 66), (194, 50), (236, 42), n=14), 11.5, 17.5, 11.5, lash)
        draw.ellipse([100, 176, 156, 236], fill=mouth_in)
        fc.draw_thick_curve(draw, fc.quad_bezier((100, 206), (128, 176), (156, 206), n=18), 7.5, mouth_ln)
        fc.draw_thick_curve(draw, fc.quad_bezier((100, 206), (128, 236), (156, 206), n=18), 7.5, mouth_ln)

    elif idx == 7:
        # 23: MintJellyBliss (serene blissful curved smile arcs + glowing mint-jade 4-pt star eyes accent + happy cat 'w' smile!)
        fc.draw_blush_oval(cell, pal, 34, 186, rx=30, ry=15, alpha=190, hatches=True)
        fc.draw_blush_oval(cell, pal, 222, 186, rx=30, ry=15, alpha=190, hatches=True)
        for side in (-1, +1):
            ex0 = 22 if side < 0 else 156
            ex1 = ex0 + 78
            mid_x = (ex0 + ex1) * 0.5
            fc.draw_tapered_curve(draw, fc.quad_bezier((ex0 + 4, 64), (mid_x, 48), (ex1 - 4, 64), n=14), 9.5, 14.5, 9.5, lash_soft)
            arc = fc.quad_bezier((ex0 - 4, 146), (mid_x, 96), (ex1 + 4, 146), n=22)
            fc.draw_tapered_curve(draw, arc, 12.5, 22.0, 12.5, lash)
        # Cute flat mint-green star sparkles at outer temples (no specular circular dots!)
        fc.draw_stretched_star(draw, 24, 92, rx_out=15, ry_out=19, rx_in=5, ry_in=7, points=4, fill_col=lash)
        fc.draw_stretched_star(draw, 24, 92, rx_out=10, ry_out=13, rx_in=3, ry_in=5, points=4, fill_col=(104, 222, 174, 255))
        fc.draw_stretched_star(draw, 232, 92, rx_out=15, ry_out=19, rx_in=5, ry_in=7, points=4, fill_col=lash)
        fc.draw_stretched_star(draw, 232, 92, rx_out=10, ry_out=13, rx_in=3, ry_in=5, points=4, fill_col=(104, 222, 174, 255))
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=198, half_w=20, depth=13, stroke=6.6)

    return cell


def main():
    base_dir = os.path.join(
        os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
        "UnityProject", "Assets", "_Project", "Art", "Models", "Characters", "Hazel"
    )
    parser = argparse.ArgumentParser()
    parser.add_argument("--out-common", default=os.path.join(base_dir, "Tex_Face_Hazel_Common_Sheet.png"))
    parser.add_argument("--out-unique", default=os.path.join(base_dir, "Tex_Face_Hazel_Unique_Sheet.png"))
    parser.add_argument("--preview-common", default=None)
    parser.add_argument("--preview-unique", default=None)
    parser.add_argument("--cell-size", type=int, default=64)
    args = parser.parse_args()

    fc.build_dual_face_sheets(
        "Hazel",
        HAZEL_PAL,
        render_hazel_unique,
        UNIQUE_NAMES,
        args.out_common,
        args.out_unique,
        args.preview_common,
        args.preview_unique,
        args.cell_size,
    )


if __name__ == "__main__":
    main()
