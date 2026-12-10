#!/usr/bin/env python3
"""
Dual Face Atlas Generator for Komatsu Midori (小松绿).
Outputs:
  - Tex_Face_KomatsuMidori_Common_Sheet.png (256x256, 4x4 = slots 0..15)
  - Tex_Face_KomatsuMidori_Unique_Sheet.png (256x128, 4x2 = slots 16..23)

Komatsu Midori Unique Expressions (16..23):
  16: GentleSmile (温柔花意笑)
  17: Daydream (天然呆放空)
  18: BotanistSparkle (发现珍稀植物金星眼)
  19: Pout (鼓脸小气鼓鼓)
  20: SneezePollen (花粉喷嚏 >д<)
  21: HealPrayer (治愈祈愿)
  22: FlusteredSwirl (慌乱晕乎 ◎ ◎)
  23: Munching (幸福嚼嚼鼓腮)
"""

import argparse
import os
from PIL import Image, ImageDraw
import face_atlas_common as fc

KOMATSU_PAL = {
    "skin_bg": (244, 198, 158),
    "lash": (58, 34, 40, 255),
    "lash_soft": (96, 54, 62, 255),
    "iris_dark": (122, 38, 60, 255),
    "iris_top": (156, 52, 78, 255),
    "iris_mid": (198, 78, 106, 255),
    "iris_bot": (236, 126, 148, 255),
    "iris_glow": (252, 168, 182, 255),
    "sclera": (252, 246, 240, 255),
    "sclera_sh": (226, 206, 202, 255),
    "blush_rgb": (242, 122, 136),
    "blush_hatch_rgb": (232, 96, 114),
    "mouth_ln": (74, 42, 46, 255),
    "mouth_in": (216, 94, 112, 255),
    "tear_gl": (210, 242, 255, 235),
    "tear_pool": (146, 224, 255, 235),
    "iris_inset_inner": 16,
    "iris_inset_outer": 2,
}

UNIQUE_NAMES = [
    "16:GentleSmile", "17:Daydream", "18:BotanistSparkle", "19:Pout",
    "20:SneezePollen", "21:HealPrayer", "22:FlusteredSwirl", "23:Munching",
]


def render_komatsu_unique(idx, pal):
    cell = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    draw = ImageDraw.Draw(cell)
    lash = pal["lash"]
    lash_soft = pal["lash_soft"]
    mouth_ln = pal["mouth_ln"]
    mouth_in = pal["mouth_in"]

    if idx == 0:
        # 16: GentleSmile (soft warm closed curved arcs + happy petal mouth + soft cheek warmth)
        fc.draw_blush_oval(cell, pal, 38, 186, rx=26, ry=13, alpha=170, hatches=True)
        fc.draw_blush_oval(cell, pal, 218, 186, rx=26, ry=13, alpha=170, hatches=True)
        for side in (-1, +1):
            ex0 = 22 if side < 0 else 158
            ex1 = ex0 + 76
            mid = (ex0 + ex1) * 0.5
            fc.draw_tapered_curve(draw, fc.quad_bezier((ex0 + 2, 74), (mid, 58), (ex1 - 2, 74), n=16), 9.0, 14.0, 9.0, lash_soft)
            fc.draw_tapered_curve(draw, fc.quad_bezier((ex0 - 2, 146), (mid, 104), (ex1 + 2, 146), n=24), 11.0, 20.0, 11.0, lash)
        # Soft open petal smile
        draw.ellipse([112, 190, 144, 218], fill=mouth_in, outline=mouth_ln, width=4)

    elif idx == 1:
        # 17: Daydream (match viridis_chibi_02_28th_set: relaxed dreamy upward-drifting matte eyes + tiny 'o' + nose blush!)
        fc.draw_blush_oval(cell, pal, 36, 186, rx=24, ry=12, alpha=160, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 186, rx=24, ry=12, alpha=160, hatches=True)
        fc.draw_blush_oval(cell, pal, 128, 174, rx=14, ry=8, alpha=110)
        fc.draw_chibi_eye(cell, pal, -1, top_y=64, eye_h=116, lid_drop=14, iris_shift_y=-6, pupil_scale=0.85)
        fc.draw_chibi_eye(cell, pal, +1, top_y=64, eye_h=116, lid_drop=14, iris_shift_y=-6, pupil_scale=0.85)
        fc.draw_tapered_curve(draw, fc.quad_bezier((30, 56), (62, 46), (94, 56), n=14), 8.0, 13.0, 8.0, lash_soft)
        fc.draw_tapered_curve(draw, fc.quad_bezier((162, 56), (194, 46), (226, 56), n=14), 8.0, 13.0, 8.0, lash_soft)
        draw.ellipse([120, 200, 136, 216], fill=mouth_in)

    elif idx == 2:
        # 18: BotanistSparkle (vivid matte rose eyes + bold dark-rimmed golden sparkle stars + thrilled w smile)
        fc.draw_blush_oval(cell, pal, 38, 190, rx=24, ry=12, alpha=165, hatches=True)
        fc.draw_blush_oval(cell, pal, 218, 190, rx=24, ry=12, alpha=165, hatches=True)
        fc.draw_chibi_eye(cell, pal, -1, top_y=64, eye_h=120, pupil_scale=1.0)
        fc.draw_chibi_eye(cell, pal, +1, top_y=64, eye_h=120, pupil_scale=1.0)
        fc.draw_stretched_star(draw, 68, 132, rx_out=36, ry_out=42, rx_in=15, ry_in=18, points=4, fill_col=lash)
        fc.draw_stretched_star(draw, 68, 132, rx_out=26, ry_out=31, rx_in=9, ry_in=11, points=4, fill_col=(255, 228, 72, 255))
        fc.draw_stretched_star(draw, 188, 132, rx_out=36, ry_out=42, rx_in=15, ry_in=18, points=4, fill_col=lash)
        fc.draw_stretched_star(draw, 188, 132, rx_out=26, ry_out=31, rx_in=9, ry_in=11, points=4, fill_col=(255, 228, 72, 255))
        fc.draw_tapered_curve(draw, fc.quad_bezier((24, 44), (62, 26), (100, 44), n=16), 11.0, 17.0, 11.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((156, 44), (194, 26), (232, 44), n=16), 11.0, 17.0, 11.0, lash)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=200, half_w=17, depth=13, stroke=6.5)

    elif idx == 3:
        # 19: Pout (side-looking grumpy eyes + furrowed brows + rosy puffed cheeks + upturned pout '^')
        fc.draw_blush_oval(cell, pal, 42, 184, rx=30, ry=16, alpha=190)
        fc.draw_blush_oval(cell, pal, 214, 184, rx=30, ry=16, alpha=190)
        fc.draw_chibi_eye(cell, pal, -1, top_y=68, eye_h=112, lash_tilt=6, iris_shift_x=-6)
        fc.draw_chibi_eye(cell, pal, +1, top_y=68, eye_h=112, lash_tilt=6, iris_shift_x=-6)
        fc.draw_tapered_curve(draw, fc.quad_bezier((26, 48), (64, 52), (100, 66), n=16), 10.0, 16.0, 12.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((230, 48), (192, 52), (156, 66), n=16), 10.0, 16.0, 12.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((114, 212), (128, 196), (142, 212), n=16), 5.5, 8.0, 5.5, mouth_ln)

    elif idx == 4:
        # 20: SneezePollen (> д < tightly scrunched sneeze + pink blush + sneeze triangle mouth)
        fc.draw_blush_oval(cell, pal, 40, 188, rx=28, ry=14, alpha=185, hatches=True)
        fc.draw_blush_oval(cell, pal, 216, 188, rx=28, ry=14, alpha=185, hatches=True)
        fc.draw_tapered_curve(draw, fc.quad_bezier((28, 72), (62, 60), (96, 46), n=14), 9.0, 14.0, 9.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((228, 72), (194, 60), (160, 46), n=14), 9.0, 14.0, 9.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((26, 98), (68, 118), (100, 134), n=16), 9.0, 17.0, 13.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((100, 134), (64, 152), (26, 168), n=16), 13.0, 17.0, 9.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((230, 98), (188, 118), (156, 134), n=16), 9.0, 17.0, 13.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((156, 134), (192, 152), (230, 168), n=16), 13.0, 17.0, 9.0, lash)
        draw.polygon([(128, 188), (108, 220), (148, 220)], fill=mouth_in, outline=mouth_ln, width=4)

    elif idx == 5:
        # 21: HealPrayer (serene peaceful closed lashes + hopeful raised brows + small singing/chanting 'o')
        fc.draw_blush_oval(cell, pal, 36, 190, rx=24, ry=12, alpha=145)
        fc.draw_blush_oval(cell, pal, 220, 190, rx=24, ry=12, alpha=145)
        for side in (-1, +1):
            ex0 = 20 if side < 0 else 156
            ex1 = ex0 + 80
            mid = (ex0 + ex1) * 0.5
            bpts = fc.quad_bezier((ex0 + 2, 74), (mid, 58), (ex1 - 2, 48), n=14) if side < 0 else fc.quad_bezier((ex0 + 2, 48), (mid, 58), (ex1 - 2, 74), n=14)
            fc.draw_tapered_curve(draw, bpts, 10.0, 16.0, 10.0, lash)
            fc.draw_tapered_curve(draw, fc.quad_bezier((ex0 - 2, 128), (mid, 170), (ex1 + 2, 128), n=22), 12.0, 22.0, 12.0, lash)
        draw.ellipse([115, 194, 141, 222], fill=mouth_in, outline=mouth_ln, width=4)

    elif idx == 6:
        # 22: FlusteredSwirl (ENLARGED bright pure-white shock ring + crisp thick bold ◎ core, crystal clear at 53 px/m + 34-deg!)
        fc.draw_blush_oval(cell, pal, 40, 196, rx=34, ry=14, alpha=210, hatches=True)
        fc.draw_blush_oval(cell, pal, 216, 196, rx=34, ry=14, alpha=210, hatches=True)
        fc.draw_tapered_curve(draw, fc.quad_bezier((24, 62), (62, 46), (98, 38), n=14), 10.5, 16.5, 10.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((232, 62), (194, 46), (158, 38), n=14), 10.5, 16.5, 10.5, lash)
        # Clean 11px dark outline + wide bright white ring + crisp bold dark-crimson center pupil (zero grey mush!)
        for side in (-1, +1):
            cx = 62.0 if side < 0 else 194.0
            cy = 136.0
            draw.ellipse([cx - 46, cy - 52, cx + 46, cy + 52], fill=(255, 253, 250, 255), outline=lash, width=11)
            draw.ellipse([cx - 17, cy - 20, cx + 17, cy + 20], fill=(214, 58, 92, 255), outline=lash, width=7)
        fc.draw_tapered_curve(draw, [(100, 208), (114, 197), (128, 210), (142, 197), (156, 208)], 7.0, 9.5, 7.0, mouth_ln)

    elif idx == 7:
        # 23: Munching (happy closed ^ ^ + extra chubby cheek ovals + happy chewing w smile)
        fc.draw_blush_oval(cell, pal, 38, 182, rx=30, ry=18, alpha=190, hatches=True)
        fc.draw_blush_oval(cell, pal, 218, 182, rx=30, ry=18, alpha=190, hatches=True)
        for side in (-1, +1):
            ex0 = 24 if side < 0 else 156
            ex1 = ex0 + 76
            mid = (ex0 + ex1) * 0.5
            fc.draw_tapered_curve(draw, fc.quad_bezier((ex0 + 2, 70), (mid, 46), (ex1 - 2, 70), n=16), 10.0, 16.0, 10.0, lash)
            fc.draw_tapered_curve(draw, fc.quad_bezier((ex0 - 4, 152), (mid, 96), (ex1 + 4, 152), n=24), 13.0, 23.0, 13.0, lash)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=196, half_w=17, depth=13, stroke=6.2)

    return cell


def main():
    base_dir = os.path.join(
        os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
        "UnityProject", "Assets", "_Project", "Art", "Models", "Characters", "KomatsuMidori"
    )
    parser = argparse.ArgumentParser()
    parser.add_argument("--out-common", default=os.path.join(base_dir, "Tex_Face_KomatsuMidori_Common_Sheet.png"))
    parser.add_argument("--out-unique", default=os.path.join(base_dir, "Tex_Face_KomatsuMidori_Unique_Sheet.png"))
    parser.add_argument("--preview-common", default=None)
    parser.add_argument("--preview-unique", default=None)
    parser.add_argument("--cell-size", type=int, default=64)
    args = parser.parse_args()

    fc.build_dual_face_sheets(
        "KomatsuMidori",
        KOMATSU_PAL,
        render_komatsu_unique,
        UNIQUE_NAMES,
        args.out_common,
        args.out_unique,
        args.preview_common,
        args.preview_unique,
        args.cell_size,
    )


if __name__ == "__main__":
    main()
