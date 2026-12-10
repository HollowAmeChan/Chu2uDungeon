#!/usr/bin/env python3
"""
Dual Face Atlas Generator for Diudiu (丢丢不丢丢 · SP Hidden Character).
Outputs:
  - Tex_Face_Diudiu_Common_Sheet.png (256x256, 4x4 = slots 0..15)
  - Tex_Face_Diudiu_Unique_Sheet.png (256x128, 4x2 = slots 16..23)

Diudiu Unique Expressions (16..23):
  16: MouseSqueak   (鼠鼠咪嘴 >w<)
  17: GlassesGlint  (推镜锐利自信笑)
  18: CodingDeadpan (熬夜肝模死鱼眼)
  19: SproutPop     (发芽灵感闪耀星眼)
  20: CheeseMunch   (鼓腮嚼嚼偷吃)
  21: ShySquish     (抱熊害羞蹭蹭)
  22: UsbZap        (USB 漏电大震撼)
  23: ChuHeart      (蓝紫爱心应援眼)
"""

import argparse
import os
from PIL import Image, ImageDraw
import face_atlas_common as fc

# Faithful warm ivory-peach skin & rich periwinkle-violet-indigo eyes from Diudiu Stage 0A!
DIUDIU_PAL = {
    "skin_bg": (250, 224, 210),
    "lash": (50, 42, 78, 255),
    "lash_soft": (96, 86, 134, 255),
    "iris_dark": (62, 52, 136, 255),
    "iris_top": (86, 78, 178, 255),
    "iris_mid": (118, 114, 222, 255),
    "iris_bot": (152, 156, 246, 255),
    "iris_glow": (188, 194, 255, 255),
    "sclera": (252, 250, 255, 255),
    "sclera_sh": (224, 220, 238, 255),
    "blush_rgb": (246, 152, 174),
    "blush_hatch_rgb": (234, 116, 144),
    "mouth_ln": (82, 54, 70, 255),
    "mouth_in": (236, 126, 148, 255),
    "tear_gl": (200, 238, 255, 235),
    "tear_pool": (150, 222, 255, 235),
    "iris_inset_inner": 14,
    "iris_inset_outer": 2,
}

UNIQUE_NAMES = [
    "16:MouseSqueak", "17:GlassesGlint", "18:CodingDeadpan", "19:SproutPop",
    "20:CheeseMunch", "21:ShySquish", "22:UsbZap", "23:ChuHeart",
]


def render_diudiu_unique(idx, pal):
    cell = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    draw = ImageDraw.Draw(cell)
    lash = pal["lash"]
    lash_soft = pal["lash_soft"]
    mouth_ln = pal["mouth_ln"]
    mouth_in = pal["mouth_in"]

    if idx == 0:
        # 16: MouseSqueak (happy > < mouse eyes + soft cheek blush + cheerful wide 'w' smile!)
        fc.draw_blush_oval(cell, pal, 34, 186, rx=28, ry=13, alpha=185, hatches=True)
        fc.draw_blush_oval(cell, pal, 222, 186, rx=28, ry=13, alpha=185, hatches=True)
        fc.draw_tapered_curve(draw, fc.quad_bezier((26, 98), (66, 116), (98, 134), n=16), 10.0, 17.5, 13.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((98, 134), (62, 150), (26, 166), n=16), 13.5, 17.5, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((230, 98), (190, 116), (158, 134), n=16), 10.0, 17.5, 13.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((158, 134), (194, 150), (230, 166), n=16), 13.5, 17.5, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((28, 56), (62, 42), (96, 56), n=14), 10.0, 15.0, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((160, 56), (194, 42), (228, 56), n=14), 10.0, 15.0, 10.0, lash)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=196, half_w=24, depth=14, stroke=7.0)

    elif idx == 1:
        # 17: GlassesGlint (sharp confident half-lidded indigo eyes + cool diagonal smirk!)
        fc.draw_blush_oval(cell, pal, 38, 192, rx=20, ry=10, alpha=125)
        fc.draw_blush_oval(cell, pal, 218, 192, rx=20, ry=10, alpha=125)
        fc.draw_chibi_eye(cell, pal, -1, top_y=64, eye_h=118, lid_drop=24, lash_tilt=10, pupil_scale=0.84)
        fc.draw_chibi_eye(cell, pal, +1, top_y=64, eye_h=118, lid_drop=24, lash_tilt=10, pupil_scale=0.84)
        # Subtle pale cyan-white cool sheen diagonal across upper lens area (matte geometric bar, no dot!)
        draw.polygon([(26, 86), (48, 86), (34, 164), (18, 164)], fill=(238, 246, 255, 165))
        draw.polygon([(164, 86), (186, 86), (172, 164), (156, 164)], fill=(238, 246, 255, 165))
        fc.draw_tapered_curve(draw, fc.quad_bezier((24, 52), (62, 46), (100, 64), n=14), 11.0, 17.0, 11.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((232, 52), (194, 46), (156, 64), n=14), 11.0, 17.0, 11.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((102, 206), (130, 220), (156, 192), n=16), 9.0, 13.0, 9.0, mouth_ln)

    elif idx == 2:
        # 18: CodingDeadpan (late-night 3D modeling tired half-lidded eyes + subtle under-eye lines + wavy '~' mouth)
        fc.draw_blush_oval(cell, pal, 38, 192, rx=20, ry=10, alpha=90)
        fc.draw_blush_oval(cell, pal, 218, 192, rx=20, ry=10, alpha=90)
        fc.draw_chibi_eye(cell, pal, -1, top_y=66, eye_h=116, lid_drop=46, lash_tilt=0, pupil_scale=0.78)
        fc.draw_chibi_eye(cell, pal, +1, top_y=66, eye_h=116, lid_drop=46, lash_tilt=0, pupil_scale=0.78)
        fc.draw_thick_curve(draw, [(34, 186), (86, 186)], 5.0, lash_soft)
        fc.draw_thick_curve(draw, [(170, 186), (222, 186)], 5.0, lash_soft)
        fc.draw_tapered_curve(draw, fc.quad_bezier((28, 92), (62, 86), (96, 86), n=14), 8.5, 13.0, 8.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((160, 86), (194, 86), (228, 92), n=14), 8.5, 13.0, 8.5, lash)
        wavy = fc.cubic_bezier((98, 208), (118, 188), (138, 228), (158, 204), 18)
        fc.draw_tapered_curve(draw, wavy, 8.0, 11.0, 8.0, mouth_ln)

    elif idx == 3:
        # 19: SproutPop (inspired sparkling mint-gold 4-pt star eyes on clean skin + delighted 'o' mouth!)
        fc.draw_blush_oval(cell, pal, 34, 192, rx=26, ry=12, alpha=175)
        fc.draw_blush_oval(cell, pal, 222, 192, rx=26, ry=12, alpha=175)
        fc.draw_tapered_curve(draw, fc.quad_bezier((24, 52), (62, 34), (98, 52), n=14), 10.5, 16.0, 10.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((158, 52), (194, 34), (232, 52), n=14), 10.5, 16.0, 10.5, lash)
        for cx in (62, 194):
            fc.draw_stretched_star(draw, cx, 132, rx_out=48, ry_out=56, rx_in=20, ry_in=22, points=4, fill_col=lash)
            fc.draw_stretched_star(draw, cx, 132, rx_out=38, ry_out=45, rx_in=15, ry_in=17, points=4, fill_col=(118, 240, 196, 255))
            fc.draw_stretched_star(draw, cx, 132, rx_out=22, ry_out=26, rx_in=9, ry_in=10, points=4, fill_col=(255, 248, 162, 255))
        draw.ellipse([112, 190, 144, 224], fill=mouth_in, outline=mouth_ln, width=6)

    elif idx == 4:
        # 20: CheeseMunch (blissful curved closed eyes + extra rosy puffy cheeks + happy '3' munching mouth!)
        fc.draw_blush_oval(cell, pal, 34, 184, rx=32, ry=16, alpha=200, hatches=True)
        fc.draw_blush_oval(cell, pal, 222, 184, rx=32, ry=16, alpha=200, hatches=True)
        for side in (-1, +1):
            ex0 = 24 if side < 0 else 156
            ex1 = ex0 + 76
            arc = fc.quad_bezier((ex0, 144), ((ex0 + ex1) * 0.5, 96), (ex1, 144), n=18)
            fc.draw_tapered_curve(draw, arc, 11.0, 19.0, 11.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((30, 56), (62, 44), (94, 56), n=14), 9.0, 14.0, 9.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((162, 56), (194, 44), (226, 56), n=14), 9.0, 14.0, 9.0, lash)
        # Cute '3' munching mouth
        fc.draw_tapered_curve(draw, fc.quad_bezier((112, 190), (138, 194), (118, 206), n=12), 7.5, 10.5, 7.5, mouth_ln)
        fc.draw_tapered_curve(draw, fc.quad_bezier((118, 206), (140, 214), (112, 224), n=12), 7.5, 10.5, 7.5, mouth_ln)

    elif idx == 5:
        # 21: ShySquish (cozy flustered blushing eyes looking slightly inward + tiny nervous 'u')
        fc.draw_blush_oval(cell, pal, 34, 188, rx=32, ry=15, alpha=210, hatches=True)
        fc.draw_blush_oval(cell, pal, 222, 188, rx=32, ry=15, alpha=210, hatches=True)
        fc.draw_chibi_eye(cell, pal, -1, top_y=66, eye_h=116, lid_drop=12, lash_tilt=-8, pupil_scale=0.92)
        fc.draw_chibi_eye(cell, pal, +1, top_y=66, eye_h=116, lid_drop=12, lash_tilt=-8, pupil_scale=0.92)
        fc.draw_tapered_curve(draw, fc.quad_bezier((26, 62), (62, 46), (98, 42), n=14), 9.5, 14.5, 9.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((158, 42), (194, 46), (230, 62), n=14), 9.5, 14.5, 9.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((114, 204), (128, 218), (142, 204), n=14), 7.5, 10.5, 7.5, mouth_ln)

    elif idx == 6:
        # 22: UsbZap (shocked white-ringed wide eyes + electric zigzag mouth!)
        fc.draw_blush_oval(cell, pal, 34, 194, rx=20, ry=10, alpha=110)
        fc.draw_blush_oval(cell, pal, 222, 194, rx=20, ry=10, alpha=110)
        for cx in (62, 194):
            draw.ellipse([cx - 42, 74, cx + 42, 174], fill=pal["sclera"], outline=lash, width=11)
            draw.ellipse([cx - 12, 112, cx + 12, 136], fill=lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((28, 44), (62, 24), (96, 40), n=14), 10.0, 15.5, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((160, 40), (194, 24), (228, 44), n=14), 10.0, 15.5, 10.0, lash)
        fc.draw_thick_curve(draw, [(96, 208), (112, 194), (128, 216), (144, 194), (160, 208)], 9.0, mouth_ln)

    elif idx == 7:
        # 23: ChuHeart (plump lavender-rose heart eyes with deep V-cleft + bright cheer smile!)
        fc.draw_blush_oval(cell, pal, 36, 196, rx=28, ry=13, alpha=190, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 196, rx=28, ry=13, alpha=190, hatches=True)
        fc.draw_tapered_curve(draw, fc.quad_bezier((22, 56), (62, 36), (100, 54), n=16), 10.5, 16.0, 10.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((156, 54), (194, 36), (234, 56), n=16), 10.5, 16.0, 10.5, lash)
        deep_outline = (92, 28, 98, 255)
        heart_fill = (248, 104, 168, 255)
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
                fill_col=(255, 186, 218, 255), outline_col=None, outline_w=0.0, cleft_frac=0.38,
            )
        draw.chord([104, 180, 152, 232], start=0, end=180, fill=mouth_in)
        fc.draw_thick_curve(draw, [(104, 206), (152, 206)], 7.5, mouth_ln)

    return cell


def main():
    base_dir = os.path.join(
        os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
        "UnityProject", "Assets", "_Project", "Art", "Models", "Characters", "Diudiu"
    )
    parser = argparse.ArgumentParser()
    parser.add_argument("--out-common", default=os.path.join(base_dir, "Tex_Face_Diudiu_Common_Sheet.png"))
    parser.add_argument("--out-unique", default=os.path.join(base_dir, "Tex_Face_Diudiu_Unique_Sheet.png"))
    parser.add_argument("--preview-common", default=None)
    parser.add_argument("--preview-unique", default=None)
    parser.add_argument("--cell-size", type=int, default=64)
    args = parser.parse_args()

    fc.build_dual_face_sheets(
        "Diudiu",
        DIUDIU_PAL,
        render_diudiu_unique,
        UNIQUE_NAMES,
        args.out_common,
        args.out_unique,
        args.preview_common,
        args.preview_unique,
        args.cell_size,
    )


if __name__ == "__main__":
    main()
