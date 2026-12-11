#!/usr/bin/env python3
"""
Dual Face Atlas Generator for KuonRei (久远澪 · SP Hidden Character).
Outputs:
  - Tex_Face_KuonRei_Common_Sheet.png (256x256, 4x4 = slots 0..15)
  - Tex_Face_KuonRei_Unique_Sheet.png (256x128, 4x2 = slots 16..23)

Visual rules (SOP v3.1):
  - Warm dusty rose-pink / soft pink-brown matte gradient eyes (NO glossy specular catchlight dots!)
  - Shared family SkinIvory (Swatch 0) with XiaoRei
  - 8 SP Unique Expressions (16..23) tailored to KuonRei (数字生命.exe 萌袖少女):
      16: ExeBoot        (数字开机)
      17: InfinityWink   (∞ 调皮眨眼)
      18: SoftSerene     (温柔软笑)
      19: DigitalGlitch  (系统宕机)
      20: CozySleeves    (萌袖撒娇)
      21: DatabaseFocus  (数据库专注)
      22: PuppyCuddle    (治愈贴贴)
      23: RoseHeart      (暖粉爱心)
"""

import argparse
import os
from PIL import Image, ImageDraw
import face_atlas_common as fc

# Shared KuonRei / XiaoRei family palette: SkinIvory Swatch 0 + warm dusty rose-pink / pink-brown matte gradient eyes!
KUONREI_PAL = {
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
    "16:ExeBoot", "17:InfinityWink", "18:SoftSerene", "19:DigitalGlitch",
    "20:CozySleeves", "21:DatabaseFocus", "22:PuppyCuddle", "23:RoseHeart",
]


def render_kuonrei_unique(idx, pal):
    cell = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    draw = ImageDraw.Draw(cell)
    lash = pal["lash"]
    lash_soft = pal["lash_soft"]
    mouth_ln = pal["mouth_ln"]
    mouth_in = pal["mouth_in"]

    if idx == 0:
        # 16: ExeBoot (gentle wide-eyed digital startup curiosity + small 'o' mouth)
        fc.draw_blush_oval(cell, pal, 36, 192, rx=22, ry=11, alpha=140)
        fc.draw_blush_oval(cell, pal, 220, 192, rx=22, ry=11, alpha=140)
        fc.draw_chibi_eye(cell, pal, -1, top_y=58, eye_h=124, pupil_scale=0.90)
        fc.draw_chibi_eye(cell, pal, +1, top_y=58, eye_h=124, pupil_scale=0.90)
        fc.draw_tapered_curve(draw, fc.quad_bezier((28, 42), (62, 28), (96, 40), n=14), 9.5, 14.5, 9.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((160, 40), (194, 28), (228, 42), n=14), 9.5, 14.5, 9.5, lash)
        draw.ellipse([116, 192, 140, 218], fill=mouth_in, outline=mouth_ln, width=6)

    elif idx == 1:
        # 17: InfinityWink (matches kuonrei_02 wink: left warm pink-brown eye + right crisp wink + pale mint 4-pt sparkle)
        fc.draw_blush_oval(cell, pal, 36, 190, rx=26, ry=13, alpha=170, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 190, rx=26, ry=13, alpha=170, hatches=True)
        fc.draw_chibi_eye(cell, pal, -1, top_y=62, eye_h=120, pupil_scale=0.95)
        fc.draw_tapered_curve(draw, fc.quad_bezier((230, 102), (190, 122), (156, 138), n=16), 10.5, 18.0, 13.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((156, 138), (192, 154), (230, 168), n=16), 13.0, 18.0, 10.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((28, 46), (62, 34), (96, 46), n=14), 9.5, 14.5, 9.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((160, 56), (194, 42), (228, 56), n=14), 9.5, 14.5, 9.5, lash)
        fc.draw_stretched_star(draw, 232, 82, rx_out=15, ry_out=19, rx_in=5, ry_in=7, points=4, fill_col=lash)
        fc.draw_stretched_star(draw, 232, 82, rx_out=10, ry_out=13, rx_in=3, ry_in=4, points=4, fill_col=(222, 240, 206, 255))
        draw.chord([108, 178, 148, 226], start=0, end=180, fill=mouth_in)
        fc.draw_thick_curve(draw, [(108, 202), (148, 202)], 6.5, mouth_ln)

    elif idx == 2:
        # 18: SoftSerene (warm gentle curved smiling eyes + soft blush + calm 'u' smile)
        fc.draw_blush_oval(cell, pal, 38, 184, rx=28, ry=14, alpha=175, hatches=True)
        fc.draw_blush_oval(cell, pal, 218, 184, rx=28, ry=14, alpha=175, hatches=True)
        for side in (-1, +1):
            ex0 = 22 if side < 0 else 156
            ex1 = ex0 + 78
            mid_x = (ex0 + ex1) * 0.5
            fc.draw_tapered_curve(draw, fc.quad_bezier((ex0 + 4, 66), (mid_x, 52), (ex1 - 4, 66), n=16), 9.0, 14.0, 9.0, lash_soft)
            arc = fc.quad_bezier((ex0 - 4, 146), (mid_x, 104), (ex1 + 4, 146), n=24)
            fc.draw_tapered_curve(draw, arc, 12.0, 21.0, 12.0, lash)
        fc.draw_u_smile(draw, pal, cx=128, cy=198, half_w=17, depth=10, stroke=6.2)

    elif idx == 3:
        # 19: DigitalGlitch (shocked phone-in-water panic: crisp empty white geometric eyes + pale sweat + trembling wavy mouth!)
        fc.draw_blush_oval(cell, pal, 38, 192, rx=22, ry=11, alpha=95)
        fc.draw_blush_oval(cell, pal, 218, 192, rx=22, ry=11, alpha=95)
        for side in (-1, +1):
            ex0 = 28 if side < 0 else 160
            ex1 = ex0 + 68
            draw.rounded_rectangle([ex0, 82, ex1, 166], radius=14, fill=(255, 253, 252, 255), outline=lash, width=10)
            cx = (ex0 + ex1) * 0.5
            draw.ellipse([cx - 8, 116, cx + 8, 132], fill=lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((26, 62), (62, 50), (96, 40), n=14), 9.5, 14.5, 9.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((160, 40), (194, 50), (230, 62), n=14), 9.5, 14.5, 9.5, lash)
        wavy = fc.cubic_bezier((104, 210), (118, 196), (138, 220), (152, 206), 16)
        fc.draw_tapered_curve(draw, wavy, 7.0, 10.0, 7.0, mouth_ln)

    elif idx == 4:
        # 20: CozySleeves (sleepy affectionate half-lidded rose eyes + soft blush hatches + cute 'w' mouth!)
        fc.draw_blush_oval(cell, pal, 36, 188, rx=28, ry=14, alpha=185, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 188, rx=28, ry=14, alpha=185, hatches=True)
        fc.draw_chibi_eye(cell, pal, -1, top_y=64, eye_h=118, lid_drop=24, lash_tilt=-4, pupil_scale=0.90)
        fc.draw_chibi_eye(cell, pal, +1, top_y=64, eye_h=118, lid_drop=24, lash_tilt=-4, pupil_scale=0.90)
        fc.draw_tapered_curve(draw, fc.quad_bezier((26, 60), (62, 50), (96, 56), n=14), 9.5, 14.5, 9.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((160, 56), (194, 50), (230, 60), n=14), 9.5, 14.5, 9.5, lash)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=200, half_w=19, depth=12, stroke=6.2)

    elif idx == 5:
        # 21: DatabaseFocus (focused digital-life mode: soft mint-lit lower iris glow + determined brows + neat short mouth)
        fc.draw_blush_oval(cell, pal, 36, 192, rx=18, ry=9, alpha=105)
        fc.draw_blush_oval(cell, pal, 220, 192, rx=18, ry=9, alpha=105)
        focus_pal = dict(pal)
        focus_pal["iris_bot"] = (182, 214, 168, 255)
        focus_pal["iris_glow"] = (224, 244, 212, 255)
        fc.draw_chibi_eye(cell, focus_pal, -1, top_y=64, eye_h=118, lid_drop=16, lash_tilt=8, pupil_scale=0.84)
        fc.draw_chibi_eye(cell, focus_pal, +1, top_y=64, eye_h=118, lid_drop=16, lash_tilt=8, pupil_scale=0.84)
        fc.draw_tapered_curve(draw, fc.quad_bezier((26, 46), (62, 50), (98, 62), n=14), 10.5, 15.5, 10.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((158, 62), (194, 50), (230, 46), n=14), 10.5, 15.5, 10.5, lash)
        fc.draw_thick_curve(draw, [(114, 206), (142, 206)], 6.5, mouth_ln)

    elif idx == 6:
        # 22: PuppyCuddle (blissful cheerful high-arc closed eyes + rosy cheeks + wide happy open smile!)
        fc.draw_blush_oval(cell, pal, 34, 182, rx=34, ry=17, alpha=210, hatches=True)
        fc.draw_blush_oval(cell, pal, 222, 182, rx=34, ry=17, alpha=210, hatches=True)
        for side in (-1, +1):
            ex0 = 24 if side < 0 else 156
            ex1 = ex0 + 76
            arc = fc.quad_bezier((ex0, 144), ((ex0 + ex1) * 0.5, 92), (ex1, 144), n=18)
            fc.draw_tapered_curve(draw, arc, 11.5, 20.0, 11.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((30, 56), (62, 42), (94, 56), n=14), 9.5, 14.5, 9.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((162, 56), (194, 42), (226, 56), n=14), 9.5, 14.5, 9.5, lash)
        draw.chord([104, 178, 152, 232], start=0, end=180, fill=mouth_in)
        fc.draw_thick_curve(draw, [(104, 205), (152, 205)], 7.0, mouth_ln)

    elif idx == 7:
        # 23: RoseHeart (warm rose-pink flat heart eyes on transparent skin + radiant smile!)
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
                fill_col=(255, 196, 206, 255), outline_col=None, outline_w=0.0, cleft_frac=0.38,
            )
        draw.chord([104, 180, 152, 232], start=0, end=180, fill=mouth_in)
        fc.draw_thick_curve(draw, [(104, 206), (152, 206)], 7.5, mouth_ln)

    return cell


def main():
    base_dir = os.path.join(
        os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
        "UnityProject", "Assets", "_Project", "Art", "Models", "Characters", "KuonRei"
    )
    parser = argparse.ArgumentParser()
    parser.add_argument("--out-common", default=os.path.join(base_dir, "Tex_Face_KuonRei_Common_Sheet.png"))
    parser.add_argument("--out-unique", default=os.path.join(base_dir, "Tex_Face_KuonRei_Unique_Sheet.png"))
    parser.add_argument("--preview-common", default=None)
    parser.add_argument("--preview-unique", default=None)
    parser.add_argument("--cell-size", type=int, default=64)
    args = parser.parse_args()

    fc.build_dual_face_sheets(
        "KuonRei",
        KUONREI_PAL,
        render_kuonrei_unique,
        UNIQUE_NAMES,
        args.out_common,
        args.out_unique,
        args.preview_common,
        args.preview_unique,
        args.cell_size,
    )


if __name__ == "__main__":
    main()
