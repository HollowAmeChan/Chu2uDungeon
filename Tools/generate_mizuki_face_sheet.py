#!/usr/bin/env python3
"""
Dual Face Atlas Generator for Mizuki (弥月 · 粉白科幻/机能实验室兔耳).
Outputs:
  - Tex_Face_Mizuki_Common_Sheet.png (256x256, 4x4 = slots 0..15)
  - Tex_Face_Mizuki_Unique_Sheet.png (256x128, 4x2 = slots 16..23)

Visual rules (SOP v3.1):
  - ICONIC HETEROCHROMIA (紫粉异色瞳, empirically verified on Canonical_FacePlate UV):
      * Viewer's LEFT eye  (side = -1): Soft pastel lavender-violet matte gradient (柔和淡紫色)
      * Viewer's RIGHT eye (side = +1): Soft rose-pink matte gradient (柔和玫瑰粉色)
  - Strictly NO realistic circular specular catchlight dots (matte gradient irises & flat symbol eyes)
  - Premultiplied alpha downsampling via face_atlas_common.downsample_clean (zero dark halo)
  - 8 Mizuki Sci-Fi Lab Bunny Unique Expressions (16..23):
      16: LabCurious  (实验好奇)
      17: BunnyWink   (兔耳眨眼)
      18: DataScan    (数据扫描)
      19: PotionOops  (试剂翻车)
      20: BunnySmile  (兔兔甜笑)
      21: TeaseSmirk  (机灵得意)
      22: ShyResearch (害羞研究)
      23: SakuraHeart (樱粉爱心 · 特殊符号眼统一同色)
"""

import argparse
import os
from PIL import Image, ImageDraw
import face_atlas_common as fc

# Shared base skin/lash/mouth/blush palette aligned with Mizuki Swatch 0 SkinIvory
MIZUKI_BASE = {
    "skin_bg": (252, 226, 214),
    "lash": (66, 40, 56, 255),
    "lash_soft": (128, 86, 110, 255),
    "sclera": (255, 252, 252, 255),
    "sclera_sh": (236, 224, 232, 255),
    "blush_rgb": (248, 152, 174),
    "blush_hatch_rgb": (236, 114, 146),
    "mouth_ln": (94, 54, 68, 255),
    "mouth_in": (242, 128, 150, 255),
    "tear_gl": (204, 240, 255, 235),
    "tear_pool": (154, 224, 255, 235),
    "iris_inset_inner": 14,
    "iris_inset_outer": 2,
}

# Viewer's LEFT eye (side = -1): Soft pastel lavender-violet gradient (柔和淡紫色)
MIZUKI_PAL_LEFT = {
    **MIZUKI_BASE,
    "iris_dark": (106, 70, 158, 255),
    "iris_top":  (138, 102, 198, 255),
    "iris_mid":  (170, 138, 226, 255),
    "iris_bot":  (204, 180, 244, 255),
    "iris_glow": (228, 212, 252, 255),
}

# Viewer's RIGHT eye (side = +1): Soft rose-pink gradient (柔和玫瑰粉色)
MIZUKI_PAL_RIGHT = {
    **MIZUKI_BASE,
    "iris_dark": (154, 56, 106, 255),
    "iris_top":  (198, 86, 142, 255),
    "iris_mid":  (228, 126, 174, 255),
    "iris_bot":  (246, 168, 204, 255),
    "iris_glow": (254, 206, 228, 255),
}

UNIQUE_NAMES = [
    "16:LabCurious",
    "17:BunnyWink",
    "18:DataScan",
    "19:PotionOops",
    "20:BunnySmile",
    "21:TeaseSmirk",
    "22:ShyResearch",
    "23:SakuraHeart",
]


def draw_hetero_eyes(cell, **kwargs):
    """Draws viewer-left lavender eye (-1) and viewer-right rose-pink eye (+1)."""
    shift_x = kwargs.pop("iris_shift_x", 0.0)
    mirror_shift_x = kwargs.pop("mirror_shift_x", False)
    fc.draw_chibi_eye(cell, MIZUKI_PAL_LEFT, -1, iris_shift_x=shift_x, **kwargs)
    fc.draw_chibi_eye(
        cell,
        MIZUKI_PAL_RIGHT,
        +1,
        iris_shift_x=(-shift_x if mirror_shift_x else shift_x),
        **kwargs,
    )


def render_mizuki_common(idx):
    """Renders Common 0..15 expressions with strict left=lavender / right=rose-pink heterochromia."""
    # Closed-eye & geometric-symbol expressions delegate cleanly to shared common renderer
    if idx in (1, 2, 5, 6, 11, 12, 13, 14, 15):
        return fc.render_common_expression_cell(idx, MIZUKI_PAL_LEFT)

    cell = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    draw = ImageDraw.Draw(cell)
    pal = MIZUKI_BASE
    lash = pal["lash"]
    mouth_ln = pal["mouth_ln"]
    mouth_in = pal["mouth_in"]

    if idx == 0:
        # 0: IDLE
        fc.draw_blush_oval(cell, pal, 34, 190, rx=20, ry=10, alpha=110)
        fc.draw_blush_oval(cell, pal, 222, 190, rx=20, ry=10, alpha=110)
        draw_hetero_eyes(cell, top_y=64, eye_h=118)
        fc.draw_u_smile(draw, pal, cx=128, cy=202, half_w=12, depth=7, stroke=5.4)

    elif idx == 3:
        # 3: BATTLE
        fc.draw_blush_oval(cell, pal, 34, 192, rx=18, ry=9, alpha=105)
        fc.draw_blush_oval(cell, pal, 222, 192, rx=18, ry=9, alpha=105)
        draw_hetero_eyes(cell, top_y=70, eye_h=112, lash_tilt=8, pupil_scale=0.95)
        fc.draw_tapered_curve(draw, fc.quad_bezier((26, 40), (64, 46), (104, 62), n=18), 11.0, 18.0, 13.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((230, 40), (192, 46), (152, 62), n=18), 11.0, 18.0, 13.0, lash)
        fc.draw_thick_curve(draw, [(117, 206), (139, 204)], 6.8, mouth_ln)

    elif idx == 4:
        # 4: SURPRISED
        fc.draw_blush_oval(cell, pal, 34, 194, rx=20, ry=10, alpha=125)
        fc.draw_blush_oval(cell, pal, 222, 194, rx=20, ry=10, alpha=125)
        draw_hetero_eyes(cell, top_y=58, eye_h=126, pupil_scale=0.68)
        fc.draw_tapered_curve(draw, fc.quad_bezier((32, 38), (62, 24), (92, 34), n=16), 10.0, 16.0, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((164, 34), (194, 24), (224, 38), n=16), 10.0, 16.0, 10.0, lash)
        draw.ellipse([117, 197, 139, 221], fill=mouth_in)

    elif idx == 7:
        # 7: SMUG
        fc.draw_blush_oval(cell, pal, 38, 190, rx=22, ry=11, alpha=145)
        fc.draw_blush_oval(cell, pal, 218, 190, rx=22, ry=11, alpha=145)
        draw_hetero_eyes(cell, top_y=64, eye_h=118, lid_drop=20, lash_tilt=5, pupil_scale=0.92)
        fc.draw_tapered_curve(draw, fc.quad_bezier((28, 56), (64, 52), (100, 62), n=16), 10.0, 15.0, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((228, 48), (192, 46), (156, 62), n=16), 10.0, 15.0, 10.0, lash)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=202, half_w=18, depth=12, stroke=6.2)

    elif idx == 8:
        # 8: SWEAT PANIC
        fc.draw_blush_oval(cell, pal, 36, 194, rx=22, ry=10, alpha=130)
        fc.draw_blush_oval(cell, pal, 220, 194, rx=22, ry=10, alpha=130)
        draw_hetero_eyes(cell, top_y=62, eye_h=120, iris_scale=0.60, pupil_scale=0.65, iris_shift_x=4, mirror_shift_x=True)
        fc.draw_tapered_curve(draw, fc.quad_bezier((24, 48), (60, 32), (96, 44), n=16), 9.0, 15.0, 9.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((160, 44), (196, 32), (232, 48), n=16), 9.0, 15.0, 9.0, lash)
        fc.draw_sweat_drop(draw, pal, cx=236, cy=68, scale=1.05)
        draw.rounded_rectangle([110, 196, 146, 218], radius=9, fill=mouth_in, outline=mouth_ln, width=4)

    elif idx == 9:
        # 9: ANGRY
        fc.draw_blush_oval(cell, pal, 34, 192, rx=20, ry=10, alpha=125)
        fc.draw_blush_oval(cell, pal, 222, 192, rx=20, ry=10, alpha=125)
        draw_hetero_eyes(cell, top_y=76, eye_h=106, lid_drop=10, lash_tilt=18, pupil_scale=0.82)
        fc.draw_tapered_curve(draw, fc.quad_bezier((20, 34), (66, 48), (108, 72), n=18), 12.0, 20.0, 14.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((236, 34), (190, 48), (148, 72), n=18), 12.0, 20.0, 14.0, lash)
        draw.chord([106, 192, 150, 238], start=180, end=360, fill=mouth_in)
        fc.draw_thick_curve(draw, [(106, 215), (150, 215)], 6.5, mouth_ln)

    elif idx == 10:
        # 10: CRY
        fc.draw_blush_oval(cell, pal, 38, 190, rx=24, ry=12, alpha=160)
        fc.draw_blush_oval(cell, pal, 218, 190, rx=24, ry=12, alpha=160)
        draw_hetero_eyes(cell, top_y=68, eye_h=114, lash_tilt=-10, cry_pool=True)
        fc.draw_tapered_curve(draw, fc.quad_bezier((24, 62), (62, 52), (98, 36), n=16), 9.0, 15.0, 11.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((232, 62), (194, 52), (158, 36), n=16), 9.0, 15.0, 11.0, lash)
        fc.draw_thick_curve(draw, [(44, 174), (36, 208)], 11.0, (124, 216, 255, 245))
        fc.draw_thick_curve(draw, [(212, 174), (220, 208)], 11.0, (124, 216, 255, 245))
        draw.ellipse([30, 196, 44, 212], fill=(224, 248, 255, 255))
        draw.ellipse([212, 196, 226, 212], fill=(224, 248, 255, 255))
        fc.draw_tapered_curve(draw, fc.quad_bezier((110, 216), (128, 196), (146, 216), n=18), 5.5, 8.0, 5.5, mouth_ln)

    return cell


def render_mizuki_unique(idx, _pal=None):
    cell = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    draw = ImageDraw.Draw(cell)
    pal = MIZUKI_BASE
    lash = pal["lash"]
    lash_soft = pal["lash_soft"]
    mouth_ln = pal["mouth_ln"]
    mouth_in = pal["mouth_in"]

    if idx == 0:
        # 16: LabCurious (bright lifted wide heterochromia eyes + eager raised brows + cute bunny 'w' smile!)
        fc.draw_blush_oval(cell, pal, 36, 190, rx=22, ry=11, alpha=145)
        fc.draw_blush_oval(cell, pal, 220, 190, rx=22, ry=11, alpha=145)
        draw_hetero_eyes(cell, top_y=58, eye_h=124, pupil_scale=0.92, iris_shift_y=-4)
        fc.draw_tapered_curve(draw, fc.quad_bezier((28, 42), (62, 26), (96, 38), n=14), 10.0, 15.5, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((160, 38), (194, 26), (228, 42), n=14), 10.0, 15.5, 10.0, lash)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=198, half_w=20, depth=13, stroke=6.4)

    elif idx == 1:
        # 17: BunnyWink (viewer-left lavender eye open, viewer-right playful '>' wink + pink 4-pt sci-fi sparkle!)
        fc.draw_blush_oval(cell, pal, 36, 190, rx=26, ry=13, alpha=170, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 190, rx=26, ry=13, alpha=170, hatches=True)
        fc.draw_chibi_eye(cell, MIZUKI_PAL_LEFT, -1, top_y=62, eye_h=120, pupil_scale=0.95)
        fc.draw_tapered_curve(draw, fc.quad_bezier((230, 102), (190, 122), (156, 138), n=16), 10.5, 18.0, 13.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((156, 138), (192, 154), (230, 168), n=16), 13.0, 18.0, 10.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((28, 46), (62, 34), (96, 46), n=14), 10.0, 15.0, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((160, 56), (194, 42), (228, 56), n=14), 10.0, 15.0, 10.0, lash)
        # Flat geometric sakura-pink 4-point lab sparkle by right temple (no specular dot)
        fc.draw_stretched_star(draw, 232, 82, rx_out=16, ry_out=20, rx_in=6, ry_in=8, points=4, fill_col=lash)
        fc.draw_stretched_star(draw, 232, 82, rx_out=11, ry_out=14, rx_in=4, ry_in=5, points=4, fill_col=(252, 168, 206, 255))
        draw.chord([106, 178, 150, 228], start=0, end=180, fill=mouth_in)
        fc.draw_thick_curve(draw, [(106, 203), (150, 203)], 7.0, mouth_ln)

    elif idx == 2:
        # 18: DataScan (focused analytical sci-fi half-lidded scan eyes with flat cyan-white reticle diamond + calm smirk)
        fc.draw_blush_oval(cell, pal, 34, 192, rx=18, ry=9, alpha=105)
        fc.draw_blush_oval(cell, pal, 222, 192, rx=18, ry=9, alpha=105)
        draw_hetero_eyes(cell, top_y=64, eye_h=118, lid_drop=24, lash_tilt=4, pupil_scale=0.78)
        # Crisp unified icy-cyan sci-fi scanner reticle centered inside each iris (special symbol uses unified color)
        for cx in (68, 188):
            fc.draw_stretched_star(draw, cx, 136, rx_out=15, ry_out=19, rx_in=8, ry_in=10, points=4, fill_col=(214, 248, 255, 240))
        fc.draw_tapered_curve(draw, fc.quad_bezier((26, 58), (62, 54), (98, 58), n=14), 10.0, 15.0, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((158, 58), (194, 54), (230, 58), n=14), 10.0, 15.0, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((112, 204), (130, 212), (146, 198), n=14), 6.0, 8.5, 6.0, mouth_ln)

    elif idx == 3:
        # 19: PotionOops (lab experiment oops! Wide panicked shrunk pupils + dual sweat drop + open triangle gasp!)
        fc.draw_blush_oval(cell, pal, 36, 194, rx=24, ry=11, alpha=145)
        fc.draw_blush_oval(cell, pal, 220, 194, rx=24, ry=11, alpha=145)
        draw_hetero_eyes(cell, top_y=58, eye_h=124, iris_scale=0.52, pupil_scale=0.58)
        fc.draw_tapered_curve(draw, fc.quad_bezier((22, 52), (60, 34), (96, 28), n=14), 9.5, 15.0, 9.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((160, 28), (196, 34), (234, 52), n=14), 9.5, 15.0, 9.5, lash)
        fc.draw_sweat_drop(draw, pal, cx=234, cy=70, scale=1.10)
        tri = [(128, 184), (106, 224), (150, 224)]
        draw.polygon(tri, fill=mouth_in)
        fc.draw_thick_curve(draw, tri + [tri[0]], 7.0, mouth_ln)

    elif idx == 4:
        # 20: BunnySmile (gentle radiant closed-arc smile + rosy cheek blush + bunny 'w' mouth)
        fc.draw_blush_oval(cell, pal, 38, 184, rx=28, ry=14, alpha=180, hatches=True)
        fc.draw_blush_oval(cell, pal, 218, 184, rx=28, ry=14, alpha=180, hatches=True)
        for side in (-1, +1):
            ex0 = 22 if side < 0 else 156
            ex1 = ex0 + 78
            mid_x = (ex0 + ex1) * 0.5
            fc.draw_tapered_curve(draw, fc.quad_bezier((ex0 + 4, 68), (mid_x, 52), (ex1 - 4, 66), n=16), 9.0, 14.5, 9.0, lash_soft)
            arc = fc.quad_bezier((ex0 - 4, 146), (mid_x, 102), (ex1 + 4, 146), n=24)
            fc.draw_tapered_curve(draw, arc, 12.5, 22.0, 12.5, lash)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=198, half_w=19, depth=12, stroke=6.2)

    elif idx == 5:
        # 21: TeaseSmirk (clever smug side-glancing heterochromia eyes + asymmetric brows + playful grin)
        fc.draw_blush_oval(cell, pal, 38, 190, rx=22, ry=11, alpha=150)
        fc.draw_blush_oval(cell, pal, 218, 190, rx=22, ry=11, alpha=150)
        draw_hetero_eyes(cell, top_y=64, eye_h=118, lid_drop=26, lash_tilt=6, pupil_scale=0.88, iris_shift_x=7)
        fc.draw_tapered_curve(draw, fc.quad_bezier((24, 52), (62, 42), (98, 56), n=14), 10.0, 15.5, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((158, 62), (194, 48), (232, 40), n=14), 10.0, 15.5, 10.0, lash)
        draw.chord([108, 182, 148, 222], start=0, end=180, fill=mouth_in)
        fc.draw_thick_curve(draw, [(108, 202), (148, 202)], 6.5, mouth_ln)

    elif idx == 6:
        # 22: ShyResearch (flustered deep pink blush + inward shy heterochromia eyes + tiny nervous wavy mouth)
        fc.draw_blush_oval(cell, pal, 36, 184, rx=34, ry=17, alpha=215, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 184, rx=34, ry=17, alpha=215, hatches=True)
        draw_hetero_eyes(cell, top_y=66, eye_h=116, lid_drop=10, lash_tilt=-8, pupil_scale=0.92, iris_shift_x=5, mirror_shift_x=True)
        fc.draw_tapered_curve(draw, fc.quad_bezier((24, 62), (62, 48), (98, 38), n=14), 9.5, 14.5, 9.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((158, 38), (194, 48), (232, 62), n=14), 9.5, 14.5, 9.5, lash)
        wavy = fc.cubic_bezier((108, 208), (120, 198), (136, 218), (148, 206), 16)
        fc.draw_tapered_curve(draw, wavy, 7.0, 9.5, 7.0, mouth_ln)

    elif idx == 7:
        # 23: SakuraHeart (unified matching sakura-pink heart eyes on BOTH eyes — special symbolic eyes are always same-color!)
        fc.draw_blush_oval(cell, pal, 36, 194, rx=28, ry=14, alpha=190, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 194, rx=28, ry=14, alpha=190, hatches=True)
        fc.draw_tapered_curve(draw, fc.quad_bezier((22, 56), (62, 36), (100, 52), n=14), 10.5, 16.5, 10.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((156, 52), (194, 36), (234, 56), n=14), 10.5, 16.5, 10.5, lash)
        # Unified bright sakura-rose pink hearts on BOTH eyes (never heterochromia on symbolic eyes!)
        heart_pink = (244, 110, 168, 255)
        fc.draw_crisp_chibi_heart(draw, 62.0, 134.0, half_w=46.0, half_h=52.0, fill_col=heart_pink, outline_col=lash, outline_w=13.0)
        fc.draw_crisp_chibi_heart(draw, 194.0, 134.0, half_w=46.0, half_h=52.0, fill_col=heart_pink, outline_col=lash, outline_w=13.0)
        draw.chord([104, 180, 152, 232], start=0, end=180, fill=mouth_in)
        fc.draw_thick_curve(draw, [(104, 206), (152, 206)], 7.5, mouth_ln)

    return cell


def build_mizuki_dual_face_sheets(out_common_path, out_unique_path, preview_common_path=None, preview_unique_path=None, cell_size=64):
    # 1. Common 4x4 (256x256) with heterochromia override
    master_common = Image.new("RGBA", (256 * 4, 256 * 4), (0, 0, 0, 0))
    for idx in range(16):
        cx = idx % 4
        cy = idx // 4
        master_common.paste(render_mizuki_common(idx), (cx * 256, cy * 256))
    atlas_common = fc.downsample_clean(master_common, cell_size * 4, cell_size * 4)
    os.makedirs(os.path.dirname(os.path.abspath(out_common_path)), exist_ok=True)
    atlas_common.save(out_common_path, "PNG", optimize=True)
    if preview_common_path:
        fc.save_preview_grid(
            atlas_common, preview_common_path, MIZUKI_BASE["skin_bg"], fc.COMMON_NAMES, 4, 4,
            f"Mizuki Common 16-Expression Atlas ({cell_size*4}x{cell_size*4}, L=Lavender / R=RosePink)"
        )

    # 2. Unique 4x2 (256x128)
    master_unique = Image.new("RGBA", (256 * 4, 256 * 2), (0, 0, 0, 0))
    for idx in range(8):
        cx = idx % 4
        cy = idx // 4
        master_unique.paste(render_mizuki_unique(idx), (cx * 256, cy * 256))
    atlas_unique = fc.downsample_clean(master_unique, cell_size * 4, cell_size * 2)
    os.makedirs(os.path.dirname(os.path.abspath(out_unique_path)), exist_ok=True)
    atlas_unique.save(out_unique_path, "PNG", optimize=True)
    if preview_unique_path:
        fc.save_preview_grid(
            atlas_unique, preview_unique_path, MIZUKI_BASE["skin_bg"], UNIQUE_NAMES, 4, 2,
            f"Mizuki Unique 8-Expression Atlas ({cell_size*4}x{cell_size*2}, L=Lavender / R=RosePink)"
        )

    print(
        f"DUAL_FACE_OK [Mizuki] -> Common: {out_common_path} ({os.path.getsize(out_common_path)} B) | "
        f"Unique: {out_unique_path} ({os.path.getsize(out_unique_path)} B)"
    )


def main():
    parser = argparse.ArgumentParser(description="Generate Mizuki heterochromia 24-expression dual face atlas.")
    parser.add_argument(
        "--out-dir",
        default=r"d:\Unity_ProjectGame\Chu2uDungeon\UnityProject\Assets\_Project\Art\Models\Characters\Mizuki",
    )
    parser.add_argument(
        "--preview-dir",
        default=r"d:\Unity_ProjectGame\Chu2uDungeon\Docs\References\20期弥月Mizuki\FacePreviews",
    )
    args = parser.parse_args()

    build_mizuki_dual_face_sheets(
        out_common_path=os.path.join(args.out_dir, "Tex_Face_Mizuki_Common_Sheet.png"),
        out_unique_path=os.path.join(args.out_dir, "Tex_Face_Mizuki_Unique_Sheet.png"),
        preview_common_path=os.path.join(args.preview_dir, "Preview_Mizuki_Face_Common16.png"),
        preview_unique_path=os.path.join(args.preview_dir, "Preview_Mizuki_Face_Unique8.png"),
    )


if __name__ == "__main__":
    main()
