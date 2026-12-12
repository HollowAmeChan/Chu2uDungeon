#!/usr/bin/env python3
"""
Dual Face Atlas Generator for Mei (命依 · 25期 · 圣白薄纱双马尾与圣白蝶翼大镰刀).
Outputs:
  - Tex_Face_Mei_Common_Sheet.png (256x256, 4x4 = slots 0..15)
  - Tex_Face_Mei_Unique_Sheet.png (256x128, 4x2 = slots 16..23)

Visual rules (SOP v3.2):
  - Deep indigo-violet -> bright magenta-rose star-dream matte gradient eyes (NO specular circular catchlight dots!)
  - Bold plum-espresso eyelashes & brows readable at 53 px/m through soft peach-pink bangs (Stencil 4)
  - Premultiplied alpha downsampling via face_atlas_common.downsample_clean (zero dark halo)
  - 8 Mei Unique Expressions (16..23):
      16: FangSmile       (可爱小虎牙笑)
      17: BerryWink       (草莓甜心眨眼)
      18: PoutyCheeks     (鼓嘴嘟嘟)
      19: BleehTease      (鬼脸吐舌)
      20: SosPanic        (SOS 慌张颜艺)
      21: TeaseFang       (虎牙小恶魔笑)
      22: ShyRose         (玫瑰羞涩脸)
      23: StarDreamHeart  (星梦紫粉爱心眼 · 无黑底框)
"""

import argparse
import os
from PIL import Image, ImageDraw
import face_atlas_common as fc

# Faithful SkinIvory (Swatch 0) + deep indigo-violet to bright magenta-rose star-dream gradient eyes!
MEI_PAL = {
    "skin_bg": (254, 232, 224),
    "lash": (64, 38, 56, 255),
    "lash_soft": (126, 88, 114, 255),
    "iris_dark": (42, 30, 112, 255),
    "iris_top": (74, 52, 168, 255),
    "iris_mid": (182, 58, 178, 255),
    "iris_bot": (242, 102, 194, 255),
    "iris_glow": (254, 174, 228, 255),
    "sclera": (255, 252, 252, 255),
    "sclera_sh": (238, 224, 236, 255),
    "blush_rgb": (252, 146, 174),
    "blush_hatch_rgb": (236, 104, 144),
    "mouth_ln": (94, 50, 68, 255),
    "mouth_in": (244, 122, 152, 255),
    "tear_gl": (204, 240, 255, 235),
    "tear_pool": (154, 224, 255, 235),
    "iris_inset_inner": 14,
    "iris_inset_outer": 2,
}

UNIQUE_NAMES = [
    "16:FangSmile",
    "17:BerryWink",
    "18:PoutyCheeks",
    "19:BleehTease",
    "20:SosPanic",
    "21:TeaseFang",
    "22:ShyRose",
    "23:StarDreamHeart",
]


def render_mei_common(idx):
    """Renders Common 0..15 with Mei's soft sweet brows & deep-indigo-to-rose star-dream irises."""
    if idx != 0:
        return fc.render_common_expression_cell(idx, MEI_PAL)

    cell = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    draw = ImageDraw.Draw(cell)
    pal = MEI_PAL
    lash_soft = pal["lash_soft"]
    fc.draw_blush_oval(cell, pal, 34, 190, rx=20, ry=10, alpha=115)
    fc.draw_blush_oval(cell, pal, 222, 190, rx=20, ry=10, alpha=115)
    fc.draw_chibi_eye(cell, pal, -1, top_y=64, eye_h=118, pupil_scale=0.92)
    fc.draw_chibi_eye(cell, pal, +1, top_y=64, eye_h=118, pupil_scale=0.92)
    fc.draw_tapered_curve(draw, fc.quad_bezier((30, 50), (62, 42), (94, 50), n=14), 8.5, 13.5, 8.5, lash_soft)
    fc.draw_tapered_curve(draw, fc.quad_bezier((162, 50), (194, 42), (226, 50), n=14), 8.5, 13.5, 8.5, lash_soft)
    fc.draw_u_smile(draw, pal, cx=128, cy=202, half_w=13, depth=7.5, stroke=5.4)
    return cell


def render_mei_unique(idx, pal):
    cell = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    draw = ImageDraw.Draw(cell)
    lash = pal["lash"]
    lash_soft = pal["lash_soft"]
    mouth_ln = pal["mouth_ln"]
    mouth_in = pal["mouth_in"]

    if idx == 0:
        # 16: FangSmile (标志性可爱小虎牙笑！对照 126fbeb0...jpg)
        fc.draw_blush_oval(cell, pal, 36, 190, rx=26, ry=13, alpha=165, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 190, rx=26, ry=13, alpha=165, hatches=True)
        fc.draw_chibi_eye(cell, pal, -1, top_y=60, eye_h=122, pupil_scale=0.92)
        fc.draw_chibi_eye(cell, pal, +1, top_y=60, eye_h=122, pupil_scale=0.92)
        fc.draw_tapered_curve(draw, fc.quad_bezier((28, 46), (62, 34), (96, 46), n=14), 10.0, 15.0, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((160, 46), (194, 34), (228, 46), n=14), 10.0, 15.0, 10.0, lash)
        draw.chord([102, 178, 154, 232], start=0, end=180, fill=mouth_in)
        fc.draw_thick_curve(draw, [(102, 205), (154, 205)], 7.0, mouth_ln)
        # Prominent adorable white fang at right corner of smile!
        draw.polygon([(137, 206), (149, 206), (143, 223)], fill=(255, 252, 252, 255))

    elif idx == 1:
        # 17: BerryWink (草莓甜心眨眼！对照 92d6111f...png：左星梦眼 + 右温柔弯月眨眼 + 粉紫4角星闪 + 甜笑虎牙)
        fc.draw_blush_oval(cell, pal, 36, 190, rx=26, ry=13, alpha=170, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 190, rx=26, ry=13, alpha=170, hatches=True)
        fc.draw_chibi_eye(cell, pal, -1, top_y=62, eye_h=120, pupil_scale=0.94)
        # Soft curved happy wink arc on viewer-right
        fc.draw_tapered_curve(draw, fc.quad_bezier((154, 146), (194, 104), (234, 146), n=20), 12.0, 21.0, 12.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((28, 46), (62, 34), (96, 46), n=14), 10.0, 15.0, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((160, 56), (194, 40), (228, 56), n=14), 10.0, 15.0, 10.0, lash)
        fc.draw_stretched_star(draw, 232, 82, rx_out=16, ry_out=20, rx_in=6, ry_in=8, points=4, fill_col=lash)
        fc.draw_stretched_star(draw, 232, 82, rx_out=11, ry_out=14, rx_in=4, ry_in=5, points=4, fill_col=(244, 154, 224, 255))
        # Sweet open cat smile with outlined cute fang
        draw.chord([108, 184, 148, 224], start=0, end=180, fill=mouth_in)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=199, half_w=19, depth=9.5, stroke=6.0)
        draw.polygon([(134, 203), (145, 201), (140, 218)], fill=(255, 252, 252, 255))

    elif idx == 2:
        # 18: PoutyCheeks (鼓嘴嘟嘟！委屈小斜眉 + 水润微内斜眼 + 双颊鼓起小括号 + 嘟嘴小弧)
        fc.draw_blush_oval(cell, pal, 36, 184, rx=30, ry=15, alpha=190, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 184, rx=30, ry=15, alpha=190, hatches=True)
        fc.draw_chibi_eye(cell, pal, -1, top_y=66, eye_h=116, lid_drop=12, lash_tilt=-6, pupil_scale=0.94, iris_shift_x=4)
        fc.draw_chibi_eye(cell, pal, +1, top_y=66, eye_h=116, lid_drop=12, lash_tilt=-6, pupil_scale=0.94, iris_shift_x=-4)
        fc.draw_tapered_curve(draw, fc.quad_bezier((24, 58), (62, 48), (98, 38), n=14), 10.0, 15.0, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((158, 38), (194, 48), (232, 58), n=14), 10.0, 15.0, 10.0, lash)
        # Cute puffed pout curve + crisp symmetric puffed-cheek parentheses!
        pout = fc.quad_bezier((112, 212), (128, 194), (144, 212), n=18)
        fc.draw_tapered_curve(draw, pout, 6.5, 9.5, 6.5, mouth_ln)
        fc.draw_tapered_curve(draw, fc.quad_bezier((98, 198), (92, 208), (98, 218), n=10), 4.0, 6.0, 4.0, lash_soft)
        fc.draw_tapered_curve(draw, fc.quad_bezier((158, 198), (164, 208), (158, 218), n=10), 4.0, 6.0, 4.0, lash_soft)

    elif idx == 3:
        # 19: BleehTease (鬼脸吐舌！一只眼俏皮 '>' + 一只眼坏笑睁开 + 吐小粉舌)
        fc.draw_blush_oval(cell, pal, 36, 190, rx=24, ry=12, alpha=160, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 190, rx=24, ry=12, alpha=160, hatches=True)
        fc.draw_tapered_curve(draw, fc.quad_bezier((26, 102), (66, 120), (98, 136), n=16), 11.0, 18.0, 13.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((98, 136), (62, 152), (26, 166), n=16), 13.0, 18.0, 11.0, lash)
        fc.draw_chibi_eye(cell, pal, +1, top_y=64, eye_h=118, lid_drop=14, lash_tilt=6, pupil_scale=0.90, iris_shift_x=-4)
        fc.draw_tapered_curve(draw, fc.quad_bezier((26, 56), (62, 42), (98, 56), n=14), 10.0, 15.5, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((158, 48), (194, 34), (230, 50), n=14), 10.0, 15.5, 10.0, lash)
        # Cute teasing tongue sticking out!
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=194, half_w=20, depth=10, stroke=6.2)
        draw.chord([113, 192, 143, 234], start=0, end=180, fill=(252, 132, 166, 255))
        fc.draw_thick_curve(draw, [(128, 206), (128, 224)], 4.0, mouth_ln)

    elif idx == 4:
        # 20: SosPanic (SOS 慌张颜艺！缩小颤抖瞳孔 + 苍白波浪眉 + 汗滴 + 大喊张嘴)
        fc.draw_blush_oval(cell, pal, 36, 194, rx=24, ry=11, alpha=135)
        fc.draw_blush_oval(cell, pal, 220, 194, rx=24, ry=11, alpha=135)
        fc.draw_chibi_eye(cell, pal, -1, top_y=58, eye_h=124, iris_scale=0.50, pupil_scale=0.55)
        fc.draw_chibi_eye(cell, pal, +1, top_y=58, eye_h=124, iris_scale=0.50, pupil_scale=0.55)
        fc.draw_tapered_curve(draw, fc.quad_bezier((22, 54), (60, 34), (96, 28), n=14), 9.5, 15.0, 9.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((160, 28), (196, 34), (234, 54), n=14), 9.5, 15.0, 9.5, lash)
        fc.draw_sweat_drop(draw, pal, cx=234, cy=70, scale=1.12)
        tri = [(128, 182), (104, 226), (152, 226)]
        draw.polygon(tri, fill=mouth_in)
        fc.draw_thick_curve(draw, tri + [tri[0]], 7.0, mouth_ln)

    elif idx == 5:
        # 21: TeaseFang (虎牙小恶魔坏笑：半闭星梦挑逗眼 + 不对称挑眉 + 猫嘴虎牙)
        fc.draw_blush_oval(cell, pal, 38, 190, rx=24, ry=12, alpha=155)
        fc.draw_blush_oval(cell, pal, 218, 190, rx=24, ry=12, alpha=155)
        fc.draw_chibi_eye(cell, pal, -1, top_y=64, eye_h=118, lid_drop=24, lash_tilt=6, pupil_scale=0.88, iris_shift_x=6)
        fc.draw_chibi_eye(cell, pal, +1, top_y=64, eye_h=118, lid_drop=24, lash_tilt=6, pupil_scale=0.88, iris_shift_x=6)
        fc.draw_tapered_curve(draw, fc.quad_bezier((24, 52), (62, 42), (98, 56), n=14), 10.0, 15.5, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((158, 62), (194, 48), (232, 40), n=14), 10.0, 15.5, 10.0, lash)
        draw.chord([106, 184, 150, 226], start=0, end=180, fill=mouth_in)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=198, half_w=19, depth=10.5, stroke=6.2)
        draw.polygon([(136, 203), (147, 201), (142, 218)], fill=(255, 252, 252, 255))

    elif idx == 6:
        # 22: ShyRose (玫瑰羞涩脸：绯红斜线大腮红 + 内斜水汪汪眼 + 八字害羞眉 + 软波浪嘴)
        fc.draw_blush_oval(cell, pal, 36, 184, rx=34, ry=17, alpha=215, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 184, rx=34, ry=17, alpha=215, hatches=True)
        fc.draw_chibi_eye(cell, pal, -1, top_y=66, eye_h=116, lid_drop=10, lash_tilt=-8, pupil_scale=0.92, iris_shift_x=5)
        fc.draw_chibi_eye(cell, pal, +1, top_y=66, eye_h=116, lid_drop=10, lash_tilt=-8, pupil_scale=0.92, iris_shift_x=-5)
        fc.draw_tapered_curve(draw, fc.quad_bezier((24, 62), (62, 48), (98, 38), n=14), 9.5, 14.5, 9.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((158, 38), (194, 48), (232, 62), n=14), 9.5, 14.5, 9.5, lash)
        wavy = fc.cubic_bezier((108, 208), (120, 198), (136, 218), (148, 206), 16)
        fc.draw_tapered_curve(draw, wavy, 7.0, 9.5, 7.0, mouth_ln)

    elif idx == 7:
        # 23: StarDreamHeart (星梦紫粉爱心眼！左右统一亮玫紫粉爱心眼，无黑底框 + 甜美小虎牙微笑)
        fc.draw_blush_oval(cell, pal, 36, 194, rx=28, ry=14, alpha=195, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 194, rx=28, ry=14, alpha=195, hatches=True)
        fc.draw_tapered_curve(draw, fc.quad_bezier((22, 56), (62, 36), (100, 52), n=14), 10.5, 16.5, 10.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((156, 52), (194, 36), (234, 56), n=14), 10.5, 16.5, 10.5, lash)
        heart_magenta = (224, 78, 194, 255)
        heart_inner = (254, 186, 236, 255)
        for side in (-1, +1):
            cx = 62.0 if side < 0 else 194.0
            cy = 134.0
            fc.draw_crisp_chibi_heart(
                draw, cx, cy, half_w=46.0, half_h=54.0,
                fill_col=heart_magenta, outline_col=lash, outline_w=13.0, cleft_frac=0.38,
            )
            fc.draw_crisp_chibi_heart(
                draw, cx, cy + 5.0, half_w=22.0, half_h=26.0,
                fill_col=heart_inner, outline_col=None, outline_w=0.0, cleft_frac=0.38,
            )
        draw.chord([104, 180, 152, 232], start=0, end=180, fill=mouth_in)
        fc.draw_thick_curve(draw, [(104, 206), (152, 206)], 7.5, mouth_ln)
        draw.polygon([(137, 207), (146, 207), (141, 219)], fill=(255, 252, 252, 255))

    return cell


def build_mei_dual_face_sheets(out_common_path, out_unique_path, preview_common_path=None, preview_unique_path=None, cell_size=64):
    master_common = Image.new("RGBA", (256 * 4, 256 * 4), (0, 0, 0, 0))
    for idx in range(16):
        cx = idx % 4
        cy = idx // 4
        master_common.paste(render_mei_common(idx), (cx * 256, cy * 256))
    atlas_common = fc.downsample_clean(master_common, cell_size * 4, cell_size * 4)
    os.makedirs(os.path.dirname(os.path.abspath(out_common_path)), exist_ok=True)
    atlas_common.save(out_common_path, "PNG", optimize=True)
    if preview_common_path:
        fc.save_preview_grid(
            atlas_common, preview_common_path, MEI_PAL["skin_bg"], fc.COMMON_NAMES, 4, 4,
            f"Mei Common 16-Expression Atlas ({cell_size*4}x{cell_size*4}, Indigo->Magenta StarDream)"
        )

    master_unique = Image.new("RGBA", (256 * 4, 256 * 2), (0, 0, 0, 0))
    for idx in range(8):
        cx = idx % 4
        cy = idx // 4
        master_unique.paste(render_mei_unique(idx, MEI_PAL), (cx * 256, cy * 256))
    atlas_unique = fc.downsample_clean(master_unique, cell_size * 4, cell_size * 2)
    os.makedirs(os.path.dirname(os.path.abspath(out_unique_path)), exist_ok=True)
    atlas_unique.save(out_unique_path, "PNG", optimize=True)
    if preview_unique_path:
        fc.save_preview_grid(
            atlas_unique, preview_unique_path, MEI_PAL["skin_bg"], UNIQUE_NAMES, 4, 2,
            f"Mei Unique 8-Expression Atlas ({cell_size*4}x{cell_size*2}, Fang/Pout/Tease/SOS)"
        )

    print(
        f"DUAL_FACE_OK [Mei] -> Common: {out_common_path} ({os.path.getsize(out_common_path)} B) "
        f"| Unique: {out_unique_path} ({os.path.getsize(out_unique_path)} B)"
    )


def main():
    base_dir = os.path.join(
        os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
        "UnityProject", "Assets", "_Project", "Art", "Models", "Characters", "Mei"
    )
    os.makedirs(base_dir, exist_ok=True)
    parser = argparse.ArgumentParser()
    parser.add_argument("--out-common", default=os.path.join(base_dir, "Tex_Face_Mei_Common_Sheet.png"))
    parser.add_argument("--out-unique", default=os.path.join(base_dir, "Tex_Face_Mei_Unique_Sheet.png"))
    parser.add_argument("--preview-common", default=None)
    parser.add_argument("--preview-unique", default=None)
    parser.add_argument("--cell-size", type=int, default=64)
    args = parser.parse_args()

    build_mei_dual_face_sheets(
        args.out_common,
        args.out_unique,
        args.preview_common,
        args.preview_unique,
        args.cell_size,
    )


if __name__ == "__main__":
    main()
