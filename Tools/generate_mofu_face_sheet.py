#!/usr/bin/env python3
"""
Dual Face Atlas Generator for Mofu (犬绒 · 26期 · 露肩粉毛绒开衫版).
Outputs:
  - Tex_Face_Mofu_Common_Sheet.png (256x256, 4x4 = slots 0..15)
  - Tex_Face_Mofu_Unique_Sheet.png (256x128, 4x2 = slots 16..23)

Visual rules (SOP v3.2):
  - ICONIC HETEROCHROMIA (左金右蓝异色瞳):
      * Viewer's LEFT eye  (side = -1): Warm golden-amber tea matte gradient (暖金茶色)
      * Viewer's RIGHT eye (side = +1): Cool ice sky-blue matte gradient (冰天蓝色)
  - Signature playful puppy/cat 'w' mouth on Idle & friendly expressions
  - Strictly NO circular realistic specular catchlight dots (matte gradient irises & flat symbol eyes)
  - Symbolic eyes (Dizzy / DefeatKO / Starry / Blank / SakuraHeart) use UNIFIED same color on BOTH eyes with ZERO dark rectangular boxes!
  - Premultiplied alpha downsampling via face_atlas_common.downsample_clean (zero dark halo)
  - 8 Mofu Unique Expressions (16..23):
      16: PuppyPerk   (狗狗竖耳)
      17: AngelWink   (天使眨眼)
      18: CozySleepy  (毛绒打盹)
      19: BoneMunch   (啃骨嚼嚼)
      20: PupPanick   (狗狗慌张)
      21: TeaseWoof   (小犬坏笑)
      22: ShyFluff    (毛绒害羞)
      23: SakuraHeart (粉樱爱心 · 左右统一同色)
"""

import argparse
import os
from PIL import Image, ImageDraw
import face_atlas_common as fc

# Shared base skin/lash/mouth/blush palette aligned with Mofu Swatch 0 SkinIvory (fair warm ivory-peach)
MOFU_BASE = {
    "skin_bg": (253, 228, 214),
    "lash": (66, 44, 48, 255),
    "lash_soft": (124, 88, 92, 255),
    "sclera": (255, 252, 250, 255),
    "sclera_sh": (240, 228, 226, 255),
    "blush_rgb": (250, 152, 168),
    "blush_hatch_rgb": (238, 114, 140),
    "mouth_ln": (92, 52, 58, 255),
    "mouth_in": (244, 132, 148, 255),
    "tear_gl": (204, 240, 255, 235),
    "tear_pool": (154, 224, 255, 235),
    "iris_inset_inner": 12,
    "iris_inset_outer": 2,
}

# Viewer's LEFT eye (side = -1): Warm golden-amber tea matte gradient (暖金茶色)
MOFU_PAL_LEFT = {
    **MOFU_BASE,
    "iris_dark": (118, 72, 18, 255),
    "iris_top":  (172, 110, 28, 255),
    "iris_mid":  (214, 152, 48, 255),
    "iris_bot":  (242, 198, 94, 255),
    "iris_glow": (252, 228, 146, 255),
}

# Viewer's RIGHT eye (side = +1): Ice sky-blue matte gradient (冰天蓝色)
MOFU_PAL_RIGHT = {
    **MOFU_BASE,
    "iris_dark": (36, 94, 164, 255),
    "iris_top":  (54, 128, 206, 255),
    "iris_mid":  (88, 168, 238, 255),
    "iris_bot":  (138, 206, 252, 255),
    "iris_glow": (188, 232, 255, 255),
}

UNIQUE_NAMES = [
    "16:PuppyPerk",
    "17:AngelWink",
    "18:CozySleepy",
    "19:BoneMunch",
    "20:PupPanick",
    "21:TeaseWoof",
    "22:ShyFluff",
    "23:SakuraHeart",
]


def draw_hetero_eyes(cell, **kwargs):
    """Draws viewer-left warm golden-tea eye (-1) and viewer-right ice sky-blue eye (+1)."""
    shift_x = kwargs.pop("iris_shift_x", 0.0)
    mirror_shift_x = kwargs.pop("mirror_shift_x", False)
    fc.draw_chibi_eye(cell, MOFU_PAL_LEFT, -1, iris_shift_x=shift_x, **kwargs)
    fc.draw_chibi_eye(
        cell,
        MOFU_PAL_RIGHT,
        +1,
        iris_shift_x=(-shift_x if mirror_shift_x else shift_x),
        **kwargs,
    )


def render_mofu_common(idx):
    """Renders Common 0..15 expressions with strict left=golden-tea / right=ice-blue heterochromia."""
    # Closed-eye & geometric-symbol expressions delegate cleanly to shared common renderer
    if idx in (2, 5, 6, 11, 12, 13, 14, 15):
        return fc.render_common_expression_cell(idx, MOFU_PAL_LEFT)

    cell = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    draw = ImageDraw.Draw(cell)
    pal = MOFU_BASE
    lash = pal["lash"]
    lash_soft = pal["lash_soft"]
    mouth_ln = pal["mouth_ln"]
    mouth_in = pal["mouth_in"]

    if idx == 0:
        # 0: IDLE (Stage 0A relaxed-cute heterochromatic eyes + gentle brows + signature puppy 'w' mouth!)
        fc.draw_blush_oval(cell, pal, 34, 190, rx=22, ry=11, alpha=130)
        fc.draw_blush_oval(cell, pal, 222, 190, rx=22, ry=11, alpha=130)
        draw_hetero_eyes(cell, top_y=64, eye_h=118, lid_drop=10, pupil_scale=0.92)
        fc.draw_tapered_curve(draw, fc.quad_bezier((30, 50), (62, 42), (94, 50), n=14), 8.5, 13.5, 8.5, lash_soft)
        fc.draw_tapered_curve(draw, fc.quad_bezier((162, 50), (194, 42), (226, 50), n=14), 8.5, 13.5, 8.5, lash_soft)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=200, half_w=16, depth=10.5, stroke=5.8)

    elif idx == 1:
        # 1: BLINK (soft blink + playful 'w' mouth)
        fc.draw_blush_oval(cell, pal, 34, 190, rx=20, ry=10, alpha=125)
        fc.draw_blush_oval(cell, pal, 222, 190, rx=20, ry=10, alpha=125)
        for side in (-1, +1):
            ex0 = 18 if side < 0 else 158
            ex1 = ex0 + 80
            outer_x = ex0 - 4 if side < 0 else ex1 + 4
            inner_x = ex1 - 2 if side < 0 else ex0 + 2
            mid_x = (outer_x + inner_x) * 0.5
            pts = fc.quad_bezier((outer_x, 140), (mid_x, 158), (inner_x, 144), n=24)
            fc.draw_tapered_curve(draw, pts, 7.5, 16.0, 8.5, lash)
            pts_lo = fc.quad_bezier((outer_x + (12 if side < 0 else -12), 156), (mid_x, 166), (inner_x - (10 if side < 0 else -10), 156), n=16)
            fc.draw_tapered_curve(draw, pts_lo, 2.5, 4.5, 2.5, lash_soft)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=200, half_w=15, depth=9.5, stroke=5.6)

    elif idx == 3:
        # 3: BATTLE
        fc.draw_blush_oval(cell, pal, 34, 192, rx=18, ry=9, alpha=110)
        fc.draw_blush_oval(cell, pal, 222, 192, rx=18, ry=9, alpha=110)
        draw_hetero_eyes(cell, top_y=70, eye_h=112, lash_tilt=8, pupil_scale=0.95)
        fc.draw_tapered_curve(draw, fc.quad_bezier((26, 40), (64, 46), (104, 62), n=18), 11.0, 18.0, 13.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((230, 40), (192, 46), (152, 62), n=18), 11.0, 18.0, 13.0, lash)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=202, half_w=14, depth=8.5, stroke=5.8)

    elif idx == 4:
        # 4: SURPRISED
        fc.draw_blush_oval(cell, pal, 34, 194, rx=20, ry=10, alpha=125)
        fc.draw_blush_oval(cell, pal, 222, 194, rx=20, ry=10, alpha=125)
        draw_hetero_eyes(cell, top_y=58, eye_h=126, pupil_scale=0.68)
        fc.draw_tapered_curve(draw, fc.quad_bezier((32, 38), (62, 24), (92, 34), n=16), 10.0, 16.0, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((164, 34), (194, 24), (224, 38), n=16), 10.0, 16.0, 10.0, lash)
        draw.ellipse([117, 197, 139, 221], fill=mouth_in, outline=mouth_ln, width=4)

    elif idx == 7:
        # 7: SMUG
        fc.draw_blush_oval(cell, pal, 38, 190, rx=22, ry=11, alpha=145)
        fc.draw_blush_oval(cell, pal, 218, 190, rx=22, ry=11, alpha=145)
        draw_hetero_eyes(cell, top_y=64, eye_h=118, lid_drop=20, lash_tilt=5, pupil_scale=0.92)
        fc.draw_tapered_curve(draw, fc.quad_bezier((28, 56), (64, 52), (100, 62), n=16), 10.0, 15.0, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((228, 48), (192, 46), (156, 62), n=16), 10.0, 15.0, 10.0, lash)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=202, half_w=19, depth=12.5, stroke=6.2)

    elif idx == 8:
        # 8: SWEAT PANIC
        fc.draw_blush_oval(cell, pal, 36, 194, rx=22, ry=10, alpha=135)
        fc.draw_blush_oval(cell, pal, 220, 194, rx=22, ry=10, alpha=135)
        draw_hetero_eyes(cell, top_y=62, eye_h=120, iris_scale=0.60, pupil_scale=0.65, iris_shift_x=4, mirror_shift_x=True)
        fc.draw_tapered_curve(draw, fc.quad_bezier((24, 48), (60, 32), (96, 44), n=16), 9.0, 15.0, 9.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((160, 44), (196, 32), (232, 48), n=16), 9.0, 15.0, 9.0, lash)
        fc.draw_sweat_drop(draw, pal, cx=236, cy=68, scale=1.05)
        draw.rounded_rectangle([110, 196, 146, 218], radius=9, fill=mouth_in, outline=mouth_ln, width=4)

    elif idx == 9:
        # 9: ANGRY
        fc.draw_blush_oval(cell, pal, 34, 192, rx=22, ry=11, alpha=145)
        fc.draw_blush_oval(cell, pal, 222, 192, rx=22, ry=11, alpha=145)
        draw_hetero_eyes(cell, top_y=74, eye_h=108, lid_drop=8, lash_tilt=16, pupil_scale=0.84)
        fc.draw_tapered_curve(draw, fc.quad_bezier((20, 34), (66, 48), (108, 72), n=18), 12.0, 20.0, 14.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((236, 34), (190, 48), (148, 72), n=18), 12.0, 20.0, 14.0, lash)
        draw.chord([106, 192, 150, 238], start=180, end=360, fill=mouth_in)
        fc.draw_thick_curve(draw, [(106, 215), (150, 215)], 6.5, mouth_ln)

    elif idx == 10:
        # 10: CRY
        fc.draw_blush_oval(cell, pal, 38, 190, rx=24, ry=12, alpha=165)
        fc.draw_blush_oval(cell, pal, 218, 190, rx=24, ry=12, alpha=165)
        draw_hetero_eyes(cell, top_y=68, eye_h=114, lash_tilt=-10, cry_pool=True)
        fc.draw_tapered_curve(draw, fc.quad_bezier((24, 62), (62, 52), (98, 36), n=16), 9.0, 15.0, 11.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((232, 62), (194, 52), (158, 36), n=16), 9.0, 15.0, 11.0, lash)
        fc.draw_thick_curve(draw, [(44, 174), (36, 208)], 11.0, (124, 216, 255, 245))
        fc.draw_thick_curve(draw, [(212, 174), (220, 208)], 11.0, (124, 216, 255, 245))
        draw.ellipse([30, 196, 44, 212], fill=(224, 248, 255, 255))
        draw.ellipse([212, 196, 226, 212], fill=(224, 248, 255, 255))
        fc.draw_tapered_curve(draw, fc.quad_bezier((110, 216), (128, 196), (146, 216), n=18), 5.5, 8.0, 5.5, mouth_ln)

    return cell


def render_mofu_unique(idx, _pal=None):
    cell = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    draw = ImageDraw.Draw(cell)
    pal = MOFU_BASE
    lash = pal["lash"]
    lash_soft = pal["lash_soft"]
    mouth_ln = pal["mouth_ln"]
    mouth_in = pal["mouth_in"]

    if idx == 0:
        # 16: PuppyPerk (bright lifted wide heterochromia eyes + raised eager brows + big puppy 'w' grin!)
        fc.draw_blush_oval(cell, pal, 36, 190, rx=24, ry=12, alpha=155)
        fc.draw_blush_oval(cell, pal, 220, 190, rx=24, ry=12, alpha=155)
        draw_hetero_eyes(cell, top_y=58, eye_h=124, pupil_scale=0.92, iris_shift_y=-4)
        fc.draw_tapered_curve(draw, fc.quad_bezier((28, 42), (62, 26), (96, 38), n=14), 10.0, 15.5, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((160, 38), (194, 26), (228, 42), n=14), 10.0, 15.5, 10.0, lash)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=196, half_w=20, depth=13, stroke=6.4)

    elif idx == 1:
        # 17: AngelWink (viewer-left golden eye open, viewer-right playful '>' wink + pink 4-pt sparkle + cheerful smile!)
        fc.draw_blush_oval(cell, pal, 36, 190, rx=26, ry=13, alpha=170, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 190, rx=26, ry=13, alpha=170, hatches=True)
        fc.draw_chibi_eye(cell, MOFU_PAL_LEFT, -1, top_y=62, eye_h=120, pupil_scale=0.94)
        fc.draw_tapered_curve(draw, fc.quad_bezier((230, 102), (190, 122), (156, 138), n=16), 10.5, 18.0, 13.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((156, 138), (192, 154), (230, 168), n=16), 13.0, 18.0, 10.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((28, 46), (62, 34), (96, 46), n=14), 10.0, 15.0, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((160, 56), (194, 42), (228, 56), n=14), 10.0, 15.0, 10.0, lash)
        fc.draw_stretched_star(draw, 232, 82, rx_out=16, ry_out=20, rx_in=6, ry_in=8, points=4, fill_col=lash)
        fc.draw_stretched_star(draw, 232, 82, rx_out=11, ry_out=14, rx_in=4, ry_in=5, points=4, fill_col=(252, 178, 206, 255))
        draw.chord([106, 178, 150, 228], start=0, end=180, fill=mouth_in)
        fc.draw_thick_curve(draw, [(106, 203), (150, 203)], 7.0, mouth_ln)

    elif idx == 2:
        # 18: CozySleepy (extra-relaxed half-lidded comfy heterochromia eyes + soft droopy brows + comfy 'w' smile!)
        fc.draw_blush_oval(cell, pal, 36, 190, rx=24, ry=12, alpha=150)
        fc.draw_blush_oval(cell, pal, 220, 190, rx=24, ry=12, alpha=150)
        draw_hetero_eyes(cell, top_y=64, eye_h=118, lid_drop=28, lash_tilt=-2, pupil_scale=0.88)
        fc.draw_tapered_curve(draw, fc.quad_bezier((26, 66), (62, 56), (98, 52), n=14), 9.0, 14.0, 9.0, lash_soft)
        fc.draw_tapered_curve(draw, fc.quad_bezier((158, 52), (194, 56), (230, 66), n=14), 9.0, 14.0, 9.0, lash_soft)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=202, half_w=17, depth=11, stroke=6.0)

    elif idx == 3:
        # 19: BoneMunch (delighted curved smile arcs + puffy rosy cheeks with hatches + happy munching grin!)
        fc.draw_blush_oval(cell, pal, 38, 184, rx=28, ry=14, alpha=185, hatches=True)
        fc.draw_blush_oval(cell, pal, 218, 184, rx=28, ry=14, alpha=185, hatches=True)
        for side in (-1, +1):
            ex0 = 22 if side < 0 else 156
            ex1 = ex0 + 78
            mid_x = (ex0 + ex1) * 0.5
            fc.draw_tapered_curve(draw, fc.quad_bezier((ex0 + 4, 68), (mid_x, 50), (ex1 - 4, 66), n=16), 9.5, 15.0, 9.5, lash)
            arc = fc.quad_bezier((ex0 - 4, 148), (mid_x, 96), (ex1 + 4, 148), n=24)
            fc.draw_tapered_curve(draw, arc, 13.0, 22.5, 13.0, lash)
        # Cute plump munching open smile
        draw.chord([104, 178, 152, 228], start=0, end=180, fill=mouth_in)
        fc.draw_thick_curve(draw, [(104, 203), (152, 203)], 7.0, mouth_ln)

    elif idx == 4:
        # 20: PupPanick (comic wide startled heterochromia eyes + shrunk pupils + steep brows + sweat drop + open gasp!)
        fc.draw_blush_oval(cell, pal, 36, 194, rx=26, ry=12, alpha=165, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 194, rx=26, ry=12, alpha=165, hatches=True)
        draw_hetero_eyes(cell, top_y=58, eye_h=124, iris_scale=0.52, pupil_scale=0.58)
        fc.draw_tapered_curve(draw, fc.quad_bezier((22, 52), (60, 34), (96, 28), n=14), 9.5, 15.0, 9.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((160, 28), (196, 34), (234, 52), n=14), 9.5, 15.0, 9.5, lash)
        fc.draw_sweat_drop(draw, pal, cx=234, cy=70, scale=1.10)
        tri = [(128, 184), (106, 224), (150, 224)]
        draw.polygon(tri, fill=mouth_in)
        fc.draw_thick_curve(draw, tri + [tri[0]], 7.0, mouth_ln)

    elif idx == 5:
        # 21: TeaseWoof (playful side-glancing heterochromia eyes + asymmetric teasing brows + mischievous puppy grin + tiny white fang!)
        fc.draw_blush_oval(cell, pal, 38, 190, rx=24, ry=12, alpha=155)
        fc.draw_blush_oval(cell, pal, 218, 190, rx=24, ry=12, alpha=155)
        draw_hetero_eyes(cell, top_y=64, eye_h=118, lid_drop=24, lash_tilt=6, pupil_scale=0.88, iris_shift_x=7)
        fc.draw_tapered_curve(draw, fc.quad_bezier((24, 52), (62, 42), (98, 56), n=14), 10.0, 15.5, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((158, 62), (194, 48), (232, 40), n=14), 10.0, 15.5, 10.0, lash)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=198, half_w=19, depth=12, stroke=6.2)
        draw.polygon([(138, 205), (146, 203), (143, 217)], fill=(255, 252, 250, 255))

    elif idx == 6:
        # 22: ShyFluff (flustered deep pink blush + inward shy heterochromia eyes + upturned shy brows + wavy mouth!)
        fc.draw_blush_oval(cell, pal, 36, 184, rx=34, ry=17, alpha=215, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 184, rx=34, ry=17, alpha=215, hatches=True)
        draw_hetero_eyes(cell, top_y=66, eye_h=116, lid_drop=10, lash_tilt=-8, pupil_scale=0.92, iris_shift_x=5, mirror_shift_x=True)
        fc.draw_tapered_curve(draw, fc.quad_bezier((24, 62), (62, 48), (98, 38), n=14), 9.5, 14.5, 9.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((158, 38), (194, 48), (232, 62), n=14), 9.5, 14.5, 9.5, lash)
        wavy = fc.cubic_bezier((108, 208), (120, 198), (136, 218), (148, 206), 16)
        fc.draw_tapered_curve(draw, wavy, 7.0, 9.5, 7.0, mouth_ln)

    elif idx == 7:
        # 23: SakuraHeart (UNIFIED matching bright sakura-pink heart eyes on BOTH eyes — special symbolic eyes must be same-color & ZERO dark box!)
        fc.draw_blush_oval(cell, pal, 36, 194, rx=28, ry=14, alpha=190, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 194, rx=28, ry=14, alpha=190, hatches=True)
        fc.draw_tapered_curve(draw, fc.quad_bezier((22, 56), (62, 36), (100, 52), n=14), 10.5, 16.5, 10.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((156, 52), (194, 36), (234, 56), n=14), 10.5, 16.5, 10.5, lash)
        heart_pink = (244, 110, 168, 255)
        fc.draw_crisp_chibi_heart(draw, 62.0, 134.0, half_w=46.0, half_h=52.0, fill_col=heart_pink, outline_col=lash, outline_w=13.0)
        fc.draw_crisp_chibi_heart(draw, 194.0, 134.0, half_w=46.0, half_h=52.0, fill_col=heart_pink, outline_col=lash, outline_w=13.0)
        draw.chord([104, 180, 152, 232], start=0, end=180, fill=mouth_in)
        fc.draw_thick_curve(draw, [(104, 206), (152, 206)], 7.5, mouth_ln)

    return cell


def build_mofu_dual_face_sheets(out_common_path, out_unique_path, preview_common_path=None, preview_unique_path=None, cell_size=64):
    # 1. Common 4x4 (256x256) with heterochromia override
    master_common = Image.new("RGBA", (256 * 4, 256 * 4), (0, 0, 0, 0))
    for idx in range(16):
        cx = idx % 4
        cy = idx // 4
        master_common.paste(render_mofu_common(idx), (cx * 256, cy * 256))
    atlas_common = fc.downsample_clean(master_common, cell_size * 4, cell_size * 4)
    os.makedirs(os.path.dirname(os.path.abspath(out_common_path)), exist_ok=True)
    atlas_common.save(out_common_path, "PNG", optimize=True)
    if preview_common_path:
        fc.save_preview_grid(
            atlas_common, preview_common_path, MOFU_BASE["skin_bg"], fc.COMMON_NAMES, 4, 4,
            f"Mofu Common 16-Expression Atlas ({cell_size*4}x{cell_size*4}, L=GoldenTea / R=IceBlue)"
        )

    # 2. Unique 4x2 (256x128)
    master_unique = Image.new("RGBA", (256 * 4, 256 * 2), (0, 0, 0, 0))
    for idx in range(8):
        cx = idx % 4
        cy = idx // 4
        master_unique.paste(render_mofu_unique(idx), (cx * 256, cy * 256))
    atlas_unique = fc.downsample_clean(master_unique, cell_size * 4, cell_size * 2)
    os.makedirs(os.path.dirname(os.path.abspath(out_unique_path)), exist_ok=True)
    atlas_unique.save(out_unique_path, "PNG", optimize=True)
    if preview_unique_path:
        fc.save_preview_grid(
            atlas_unique, preview_unique_path, MOFU_BASE["skin_bg"], UNIQUE_NAMES, 4, 2,
            f"Mofu Unique 8-Expression Atlas ({cell_size*4}x{cell_size*2}, L=GoldenTea / R=IceBlue)"
        )

    print(
        f"DUAL_FACE_OK [Mofu] -> Common: {out_common_path} ({os.path.getsize(out_common_path)} B) "
        f"| Unique: {out_unique_path} ({os.path.getsize(out_unique_path)} B)"
    )


def main():
    base_dir = os.path.join(
        os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
        "UnityProject", "Assets", "_Project", "Art", "Models", "Characters", "Mofu"
    )
    os.makedirs(base_dir, exist_ok=True)
    parser = argparse.ArgumentParser()
    parser.add_argument("--out-common", default=os.path.join(base_dir, "Tex_Face_Mofu_Common_Sheet.png"))
    parser.add_argument("--out-unique", default=os.path.join(base_dir, "Tex_Face_Mofu_Unique_Sheet.png"))
    parser.add_argument("--preview-common", default=None)
    parser.add_argument("--preview-unique", default=None)
    parser.add_argument("--cell-size", type=int, default=64)
    args = parser.parse_args()

    build_mofu_dual_face_sheets(
        args.out_common,
        args.out_unique,
        args.preview_common,
        args.preview_unique,
        args.cell_size,
    )


if __name__ == "__main__":
    main()
