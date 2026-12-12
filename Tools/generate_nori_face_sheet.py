#!/usr/bin/env python3
"""
Dual Face Atlas Generator for Nori (能能 · 26期 · 露肩酒红朋克外套).
Outputs:
  - Tex_Face_Nori_Common_Sheet.png (256x256, 4x4 = slots 0..15)
  - Tex_Face_Nori_Unique_Sheet.png (256x128, 4x2 = slots 16..23)

Visual rules (SOP v3.2):
  - Purple-pink matte gradient irises (deep plum-violet top -> vivid magenta mid -> rose-pink bottom glow)
  - Strictly NO circular realistic specular catchlight dots
  - Bold thickened wine-espresso lashes & brows readable at 53 px/m through red/white bangs
  - Premultiplied alpha downsampling via face_atlas_common.downsample_clean (zero dark halo)
  - 8 Nori Confident/Genki Punk-Girl Unique Expressions (16..23):
      16: CoolSmirk    (酷飒自信坏笑 + 小虎牙)
      17: PunkWink     (元气酷妹眨眼 + 绯红四芒星闪)
      18: ShadesDrop   (慵懒墨镜半睁审视)
      19: RockOnGrin   (摇滚燃爆大笑)
      20: SpicyTease   (调皮吐舌鬼脸)
      21: PunkBlush    (酷妹反差大红脸)
      22: ShockPanic   (炸毛惊呆颜艺)
      23: CrimsonHeart (绯红爱心电波眼 · 无黑底框)
"""

import argparse
import os
from PIL import Image, ImageDraw
import face_atlas_common as fc

# Faithful SkinIvory (Swatch 0) + purple-pink matte gradient eyes matching Nori Stage 0A & official art!
NORI_PAL = {
    "skin_bg": (252, 224, 210),
    "lash": (64, 34, 46, 255),
    "lash_soft": (124, 72, 86, 255),
    "iris_dark": (82, 34, 84, 255),
    "iris_top": (122, 48, 118, 255),
    "iris_mid": (176, 72, 148, 255),
    "iris_bot": (228, 112, 178, 255),
    "iris_glow": (250, 166, 210, 255),
    "sclera": (255, 251, 250, 255),
    "sclera_sh": (236, 222, 226, 255),
    "blush_rgb": (248, 144, 162),
    "blush_hatch_rgb": (232, 98, 126),
    "mouth_ln": (92, 46, 56, 255),
    "mouth_in": (238, 112, 132, 255),
    "tear_gl": (204, 240, 255, 235),
    "tear_pool": (154, 224, 255, 235),
    "iris_inset_inner": 14,
    "iris_inset_outer": 2,
}

UNIQUE_NAMES = [
    "16:CoolSmirk",
    "17:PunkWink",
    "18:ShadesDrop",
    "19:RockOnGrin",
    "20:SpicyTease",
    "21:PunkBlush",
    "22:ShockPanic",
    "23:CrimsonHeart",
]


def render_nori_common(idx):
    """Renders Common 0..15 with Nori's signature slightly cool-confident Idle gaze & bold brows."""
    if idx != 0:
        return fc.render_common_expression_cell(idx, NORI_PAL)

    cell = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    draw = ImageDraw.Draw(cell)
    pal = NORI_PAL
    lash_soft = pal["lash_soft"]
    fc.draw_blush_oval(cell, pal, 34, 190, rx=18, ry=9, alpha=105)
    fc.draw_blush_oval(cell, pal, 222, 190, rx=18, ry=9, alpha=105)
    # Match Stage 0A relaxed-cool slightly half-lidded purple-pink eyes + bold readable brows!
    fc.draw_chibi_eye(cell, pal, -1, top_y=64, eye_h=118, lid_drop=8, lash_tilt=3, pupil_scale=0.92)
    fc.draw_chibi_eye(cell, pal, +1, top_y=64, eye_h=118, lid_drop=8, lash_tilt=3, pupil_scale=0.92)
    fc.draw_tapered_curve(draw, fc.quad_bezier((28, 48), (62, 44), (96, 50), n=14), 9.0, 14.0, 9.0, lash_soft)
    fc.draw_tapered_curve(draw, fc.quad_bezier((160, 50), (194, 44), (228, 48), n=14), 9.0, 14.0, 9.0, lash_soft)
    fc.draw_u_smile(draw, pal, cx=128, cy=202, half_w=14, depth=7.5, stroke=5.6)
    return cell


def render_nori_unique(idx, pal):
    cell = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    draw = ImageDraw.Draw(cell)
    lash = pal["lash"]
    mouth_ln = pal["mouth_ln"]
    mouth_in = pal["mouth_in"]

    if idx == 0:
        # 16: CoolSmirk (酷飒自信斜视坏笑 + 小虎牙)
        fc.draw_blush_oval(cell, pal, 36, 192, rx=20, ry=10, alpha=130)
        fc.draw_blush_oval(cell, pal, 220, 192, rx=20, ry=10, alpha=130)
        fc.draw_chibi_eye(cell, pal, -1, top_y=64, eye_h=118, lid_drop=22, lash_tilt=7, pupil_scale=0.90, iris_shift_x=5)
        fc.draw_chibi_eye(cell, pal, +1, top_y=64, eye_h=118, lid_drop=22, lash_tilt=7, pupil_scale=0.90, iris_shift_x=5)
        fc.draw_tapered_curve(draw, fc.quad_bezier((24, 52), (62, 48), (98, 60), n=14), 10.5, 16.0, 10.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((158, 62), (194, 42), (232, 48), n=14), 10.5, 16.0, 10.5, lash)
        # Confident cool smirk with subtle dark-lined fang corner so it reads cleanly over fair skin!
        fc.draw_tapered_curve(draw, fc.quad_bezier((100, 204), (128, 220), (156, 194), n=18), 8.5, 11.5, 8.5, mouth_ln)
        draw.polygon([(136, 200), (150, 195), (144, 217)], fill=mouth_ln)
        draw.polygon([(139, 202), (147, 199), (143, 212)], fill=(255, 252, 248, 255))

    elif idx == 1:
        # 17: PunkWink (元气酷妹眨眼 + 绯红四芒星闪 + 露牙大笑)
        fc.draw_blush_oval(cell, pal, 36, 190, rx=26, ry=13, alpha=165, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 190, rx=26, ry=13, alpha=165, hatches=True)
        fc.draw_chibi_eye(cell, pal, -1, top_y=62, eye_h=120, pupil_scale=0.94)
        fc.draw_tapered_curve(draw, fc.quad_bezier((230, 102), (190, 122), (156, 138), n=16), 11.0, 18.5, 13.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((156, 138), (192, 154), (230, 168), n=16), 13.0, 18.5, 11.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((28, 44), (62, 32), (96, 46), n=14), 10.5, 15.5, 10.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((160, 56), (194, 40), (228, 56), n=14), 10.5, 15.5, 10.5, lash)
        fc.draw_stretched_star(draw, 232, 80, rx_out=16, ry_out=20, rx_in=6, ry_in=8, points=4, fill_col=lash)
        fc.draw_stretched_star(draw, 232, 80, rx_out=11, ry_out=14, rx_in=4, ry_in=5, points=4, fill_col=(236, 78, 104, 255))
        draw.chord([104, 178, 152, 230], start=0, end=180, fill=mouth_in)
        fc.draw_thick_curve(draw, [(104, 204), (152, 204)], 7.0, mouth_ln)
        draw.polygon([(136, 205), (144, 205), (140, 217)], fill=(255, 252, 248, 255))

    elif idx == 2:
        # 18: ShadesDrop (墨镜推下慵懒酷视 + 挑眉猫笑)
        fc.draw_blush_oval(cell, pal, 36, 192, rx=20, ry=10, alpha=125)
        fc.draw_blush_oval(cell, pal, 220, 192, rx=20, ry=10, alpha=125)
        fc.draw_chibi_eye(cell, pal, -1, top_y=64, eye_h=118, lid_drop=32, lash_tilt=5, pupil_scale=0.86)
        fc.draw_chibi_eye(cell, pal, +1, top_y=64, eye_h=118, lid_drop=32, lash_tilt=5, pupil_scale=0.86)
        fc.draw_tapered_curve(draw, fc.quad_bezier((24, 58), (62, 54), (98, 64), n=14), 10.5, 16.0, 10.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((158, 64), (194, 50), (232, 56), n=14), 10.5, 16.0, 10.5, lash)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=202, half_w=18, depth=11, stroke=6.2)

    elif idx == 3:
        # 19: RockOnGrin (舞台摇滚燃爆大笑 > < + 开心张嘴虎牙)
        fc.draw_blush_oval(cell, pal, 38, 186, rx=28, ry=14, alpha=185, hatches=True)
        fc.draw_blush_oval(cell, pal, 218, 186, rx=28, ry=14, alpha=185, hatches=True)
        fc.draw_tapered_curve(draw, fc.quad_bezier((24, 54), (62, 36), (98, 56), n=14), 10.5, 16.5, 10.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((158, 56), (194, 36), (232, 54), n=14), 10.5, 16.5, 10.5, lash)
        # Bold cheerful > < arcs
        fc.draw_tapered_curve(draw, fc.quad_bezier((26, 100), (66, 118), (98, 134), n=16), 10.5, 17.5, 13.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((98, 134), (62, 150), (26, 166), n=16), 13.0, 17.5, 10.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((230, 100), (190, 118), (158, 134), n=16), 10.5, 17.5, 13.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((158, 134), (194, 150), (230, 166), n=16), 13.0, 17.5, 10.5, lash)
        draw.chord([100, 176, 156, 232], start=0, end=180, fill=mouth_in)
        fc.draw_thick_curve(draw, [(100, 204), (156, 204)], 7.2, mouth_ln)
        draw.polygon([(138, 205), (147, 205), (143, 218)], fill=(255, 252, 248, 255))

    elif idx == 4:
        # 20: SpicyTease (调皮吐舌小恶魔鬼脸)
        fc.draw_blush_oval(cell, pal, 36, 190, rx=24, ry=12, alpha=160, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 190, rx=24, ry=12, alpha=160, hatches=True)
        fc.draw_chibi_eye(cell, pal, -1, top_y=64, eye_h=118, lid_drop=14, lash_tilt=6, pupil_scale=0.90)
        fc.draw_tapered_curve(draw, fc.quad_bezier((230, 104), (190, 122), (156, 138), n=16), 11.0, 18.0, 13.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((156, 138), (192, 154), (230, 168), n=16), 13.0, 18.0, 11.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((26, 48), (62, 36), (98, 52), n=14), 10.0, 15.5, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((158, 58), (194, 42), (230, 56), n=14), 10.0, 15.5, 10.0, lash)
        # Cheeky smiling mouth + cute pink tongue sticking out!
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=196, half_w=20, depth=10, stroke=6.2)
        draw.chord([114, 194, 142, 232], start=0, end=180, fill=(250, 134, 158, 255))
        fc.draw_thick_curve(draw, [(128, 206), (128, 222)], 4.0, mouth_ln)

    elif idx == 5:
        # 21: PunkBlush (酷妹反差大红脸！绯红斜线腮红 + 内聚慌张眼神 + 羞涩波浪嘴)
        fc.draw_blush_oval(cell, pal, 36, 184, rx=34, ry=17, alpha=215, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 184, rx=34, ry=17, alpha=215, hatches=True)
        fc.draw_chibi_eye(cell, pal, -1, top_y=66, eye_h=116, lid_drop=12, lash_tilt=-8, pupil_scale=0.90, iris_shift_x=5)
        fc.draw_chibi_eye(cell, pal, +1, top_y=66, eye_h=116, lid_drop=12, lash_tilt=-8, pupil_scale=0.90, iris_shift_x=-5)
        fc.draw_tapered_curve(draw, fc.quad_bezier((24, 62), (62, 48), (98, 38), n=14), 10.0, 15.0, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((158, 38), (194, 48), (232, 62), n=14), 10.0, 15.0, 10.0, lash)
        wavy = fc.cubic_bezier((106, 208), (120, 196), (136, 218), (150, 206), 16)
        fc.draw_tapered_curve(draw, wavy, 7.0, 10.0, 7.0, mouth_ln)

    elif idx == 6:
        # 22: ShockPanic (炸毛惊呆：超小瞳孔惊吓眼 + 挑高眉 + 汗滴 + 锯齿大惊嘴)
        fc.draw_blush_oval(cell, pal, 36, 194, rx=22, ry=10, alpha=130)
        fc.draw_blush_oval(cell, pal, 220, 194, rx=22, ry=10, alpha=130)
        fc.draw_chibi_eye(cell, pal, -1, top_y=58, eye_h=124, iris_scale=0.52, pupil_scale=0.58)
        fc.draw_chibi_eye(cell, pal, +1, top_y=58, eye_h=124, iris_scale=0.52, pupil_scale=0.58)
        fc.draw_tapered_curve(draw, fc.quad_bezier((22, 50), (60, 30), (96, 26), n=14), 10.0, 15.5, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((160, 26), (196, 30), (234, 50), n=14), 10.0, 15.5, 10.0, lash)
        fc.draw_sweat_drop(draw, pal, cx=234, cy=70, scale=1.10)
        draw.rounded_rectangle([106, 190, 150, 224], radius=12, fill=mouth_in, outline=mouth_ln, width=6)

    elif idx == 7:
        # 23: CrimsonHeart (绯红爱心电波眼，无黑底框，元气爆表！)
        fc.draw_blush_oval(cell, pal, 36, 196, rx=28, ry=14, alpha=195, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 196, rx=28, ry=14, alpha=195, hatches=True)
        fc.draw_tapered_curve(draw, fc.quad_bezier((22, 56), (62, 36), (100, 54), n=16), 10.5, 16.0, 10.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((156, 54), (194, 36), (234, 56), n=16), 10.5, 16.0, 10.5, lash)
        heart_fill = (224, 56, 98, 255)
        heart_inner = (255, 168, 196, 255)
        for side in (-1, +1):
            cx = 62.0 if side < 0 else 194.0
            cy = 135.0
            fc.draw_crisp_chibi_heart(
                draw, cx, cy, half_w=46.0, half_h=55.0,
                fill_col=heart_fill, outline_col=lash,
                outline_w=13.0, cleft_frac=0.38,
            )
            fc.draw_crisp_chibi_heart(
                draw, cx, cy + 5.0, half_w=22.0, half_h=26.0,
                fill_col=heart_inner, outline_col=None, outline_w=0.0, cleft_frac=0.38,
            )
        draw.chord([104, 180, 152, 232], start=0, end=180, fill=mouth_in)
        fc.draw_thick_curve(draw, [(104, 206), (152, 206)], 7.5, mouth_ln)

    return cell


def build_nori_dual_face_sheets(out_common_path, out_unique_path, preview_common_path=None, preview_unique_path=None, cell_size=64):
    master_common = Image.new("RGBA", (256 * 4, 256 * 4), (0, 0, 0, 0))
    for idx in range(16):
        cx = idx % 4
        cy = idx // 4
        master_common.paste(render_nori_common(idx), (cx * 256, cy * 256))
    atlas_common = fc.downsample_clean(master_common, cell_size * 4, cell_size * 4)
    os.makedirs(os.path.dirname(os.path.abspath(out_common_path)), exist_ok=True)
    atlas_common.save(out_common_path, "PNG", optimize=True)
    if preview_common_path:
        fc.save_preview_grid(
            atlas_common, preview_common_path, NORI_PAL["skin_bg"], fc.COMMON_NAMES, 4, 4,
            f"Nori Common 16-Expression Atlas ({cell_size*4}x{cell_size*4}, Purple-Pink Matte)"
        )

    master_unique = Image.new("RGBA", (256 * 4, 256 * 2), (0, 0, 0, 0))
    for idx in range(8):
        cx = idx % 4
        cy = idx // 4
        master_unique.paste(render_nori_unique(idx, NORI_PAL), (cx * 256, cy * 256))
    atlas_unique = fc.downsample_clean(master_unique, cell_size * 4, cell_size * 2)
    os.makedirs(os.path.dirname(os.path.abspath(out_unique_path)), exist_ok=True)
    atlas_unique.save(out_unique_path, "PNG", optimize=True)
    if preview_unique_path:
        fc.save_preview_grid(
            atlas_unique, preview_unique_path, NORI_PAL["skin_bg"], UNIQUE_NAMES, 4, 2,
            f"Nori Unique 8-Expression Atlas ({cell_size*4}x{cell_size*2}, Punk Cool-Girl)"
        )

    print(
        f"DUAL_FACE_OK [Nori] -> Common: {out_common_path} ({os.path.getsize(out_common_path)} B) "
        f"| Unique: {out_unique_path} ({os.path.getsize(out_unique_path)} B)"
    )


def main():
    base_dir = os.path.join(
        os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
        "UnityProject", "Assets", "_Project", "Art", "Models", "Characters", "Nori"
    )
    os.makedirs(base_dir, exist_ok=True)
    parser = argparse.ArgumentParser()
    parser.add_argument("--out-common", default=os.path.join(base_dir, "Tex_Face_Nori_Common_Sheet.png"))
    parser.add_argument("--out-unique", default=os.path.join(base_dir, "Tex_Face_Nori_Unique_Sheet.png"))
    parser.add_argument("--preview-common", default=None)
    parser.add_argument("--preview-unique", default=None)
    parser.add_argument("--cell-size", type=int, default=64)
    args = parser.parse_args()

    build_nori_dual_face_sheets(
        args.out_common,
        args.out_unique,
        args.preview_common,
        args.preview_unique,
        args.cell_size,
    )


if __name__ == "__main__":
    main()
