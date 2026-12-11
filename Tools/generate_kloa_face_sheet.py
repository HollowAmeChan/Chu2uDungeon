#!/usr/bin/env python3
"""
Dual Face Atlas Generator for Kloa (克罗雅 · 27期 · 圣洁恶魔修女).
Outputs:
  - Tex_Face_Kloa_Common_Sheet.png (256x256, 4x4 = slots 0..15)
  - Tex_Face_Kloa_Unique_Sheet.png (256x128, 4x2 = slots 16..23)

Visual rules (SOP v3.1):
  - NO glasses, luminous warm golden-amber matte gradient eyes (dark plum-espresso upper lashes +
    deep amber-gold top fading smoothly to radiant lemon-honey bottom glow)
  - Strictly NO circular realistic specular catchlight dots
  - Premultiplied-alpha downsampling (handled by face_atlas_common.py) -> ZERO dark fringe
  - Symbol eyes (Starry / GoldenHeart) drawn cleanly on transparent skin with ZERO dark boxes
  - 8 Kloa Unique Expressions (16..23):
      16: SacredSmile     (圣洁微笑)
      17: SchemingSquint  (腹黑眯眼)
      18: LazyScorn       (慵懒微蔑)
      19: HolyPrayer      (圣洁祈祷)
      20: ImpishWink      (小恶魔眨眼)
      21: TeaseBlush      (娇羞微醺)
      22: DemonAwaken     (恶魔觉醒)
      23: GoldenHeart     (金色爱心眼)
"""

import argparse
import os
from PIL import Image, ImageDraw
import face_atlas_common as fc

# Faithful SkinIvory (Swatch 0) & warm golden-amber matte gradient eyes from Kloa official art & Stage 0A!
KLOA_PAL = {
    "skin_bg": (252, 224, 212),
    "lash": (56, 36, 46, 255),
    "lash_soft": (118, 76, 86, 255),
    "iris_dark": (108, 68, 18, 255),
    "iris_top": (158, 108, 26, 255),
    "iris_mid": (220, 168, 42, 255),
    "iris_bot": (250, 220, 96, 255),
    "iris_glow": (255, 244, 174, 255),
    "sclera": (255, 252, 248, 255),
    "sclera_sh": (238, 226, 222, 255),
    "blush_rgb": (252, 148, 166),
    "blush_hatch_rgb": (236, 104, 134),
    "mouth_ln": (92, 48, 56, 255),
    "mouth_in": (240, 118, 134, 255),
    "tear_gl": (204, 240, 255, 235),
    "tear_pool": (154, 224, 255, 235),
    "iris_inset_inner": 14,
    "iris_inset_outer": 2,
}

UNIQUE_NAMES = [
    "16:SacredSmile", "17:SchemingSquint", "18:LazyScorn", "19:HolyPrayer",
    "20:ImpishWink", "21:TeaseBlush", "22:DemonAwaken", "23:GoldenHeart",
]


def render_kloa_unique(idx, pal):
    cell = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    draw = ImageDraw.Draw(cell)
    lash = pal["lash"]
    lash_soft = pal["lash_soft"]
    mouth_ln = pal["mouth_ln"]
    mouth_in = pal["mouth_in"]

    if idx == 0:
        # 16: SacredSmile (圣洁微笑: serene gentle curved closed smile arcs + soft blush + warm pure nun smile!)
        fc.draw_blush_oval(cell, pal, 38, 184, rx=28, ry=14, alpha=165, hatches=True)
        fc.draw_blush_oval(cell, pal, 218, 184, rx=28, ry=14, alpha=165, hatches=True)
        for side in (-1, +1):
            ex0 = 22 if side < 0 else 156
            ex1 = ex0 + 78
            mid_x = (ex0 + ex1) * 0.5
            fc.draw_tapered_curve(draw, fc.quad_bezier((ex0 + 4, 68), (mid_x, 52), (ex1 - 4, 66), n=16), 9.0, 14.5, 9.0, lash_soft)
            arc = fc.quad_bezier((ex0 - 4, 146), (mid_x, 102), (ex1 + 4, 146), n=24)
            fc.draw_tapered_curve(draw, arc, 12.5, 21.5, 12.5, lash)
        fc.draw_u_smile(draw, pal, cx=128, cy=198, half_w=17, depth=10, stroke=6.2)

    elif idx == 1:
        # 17: SchemingSquint (腹黑眯眼: sly arched demon squint + cheeky asymmetric brows + wickedly cute cat grin!)
        fc.draw_blush_oval(cell, pal, 36, 190, rx=24, ry=12, alpha=150)
        fc.draw_blush_oval(cell, pal, 220, 190, rx=24, ry=12, alpha=150)
        for side in (-1, +1):
            ex0 = 22 if side < 0 else 156
            ex1 = ex0 + 78
            mid_x = (ex0 + ex1) * 0.5
            # Sharp low cunning squint arcs (flat bottom-ish sly curve)
            arc = fc.quad_bezier((ex0 - 4, 138), (mid_x, 114), (ex1 + 4, 138), n=20)
            fc.draw_tapered_curve(draw, arc, 13.0, 22.0, 13.0, lash)
            # Subtle golden iris glint peeking right under the sly squint
            draw.rectangle([ex0 + 18, 134, ex1 - 18, 146], fill=pal["iris_bot"])
        fc.draw_tapered_curve(draw, fc.quad_bezier((26, 62), (62, 54), (98, 70), n=14), 10.5, 16.0, 10.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((230, 50), (194, 42), (158, 64), n=14), 10.5, 16.0, 10.5, lash)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=200, half_w=21, depth=13, stroke=6.5)

    elif idx == 2:
        # 18: LazyScorn (慵懒微蔑: signature sofa illustration half-lidded golden sidelong gaze + cool brows + teasing smirk!)
        fc.draw_blush_oval(cell, pal, 36, 192, rx=22, ry=11, alpha=140)
        fc.draw_blush_oval(cell, pal, 220, 192, rx=22, ry=11, alpha=140)
        fc.draw_chibi_eye(cell, pal, -1, top_y=64, eye_h=118, lid_drop=32, lash_tilt=6, pupil_scale=0.84, iris_shift_x=6)
        fc.draw_chibi_eye(cell, pal, +1, top_y=64, eye_h=118, lid_drop=32, lash_tilt=6, pupil_scale=0.84, iris_shift_x=6)
        fc.draw_tapered_curve(draw, fc.quad_bezier((24, 62), (62, 58), (98, 66), n=14), 10.0, 15.5, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((158, 66), (194, 52), (232, 58), n=14), 10.0, 15.5, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((106, 208), (132, 218), (156, 194), n=16), 8.5, 12.5, 8.5, mouth_ln)

    elif idx == 3:
        # 19: HolyPrayer (圣洁祈祷: calm lowered golden-luminous eyes + gentle downward brows + serene tiny smile!)
        fc.draw_blush_oval(cell, pal, 36, 190, rx=20, ry=10, alpha=125)
        fc.draw_blush_oval(cell, pal, 220, 190, rx=20, ry=10, alpha=125)
        prayer_pal = dict(pal)
        prayer_pal["iris_mid"] = (240, 196, 78, 255)
        prayer_pal["iris_bot"] = (255, 236, 146, 255)
        fc.draw_chibi_eye(cell, prayer_pal, -1, top_y=66, eye_h=116, lid_drop=24, lash_tilt=-4, pupil_scale=0.86)
        fc.draw_chibi_eye(cell, prayer_pal, +1, top_y=66, eye_h=116, lid_drop=24, lash_tilt=-4, pupil_scale=0.86)
        fc.draw_tapered_curve(draw, fc.quad_bezier((24, 60), (62, 48), (98, 42), n=14), 9.0, 14.0, 9.0, lash_soft)
        fc.draw_tapered_curve(draw, fc.quad_bezier((158, 42), (194, 48), (232, 60), n=14), 9.0, 14.0, 9.0, lash_soft)
        fc.draw_u_smile(draw, pal, cx=128, cy=204, half_w=13, depth=6, stroke=5.5)

    elif idx == 4:
        # 20: ImpishWink (小恶魔眨眼: bright golden left eye + playful '>' right wink + gold 4-pt glint + happy grin!)
        fc.draw_blush_oval(cell, pal, 36, 190, rx=26, ry=13, alpha=170, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 190, rx=26, ry=13, alpha=170, hatches=True)
        fc.draw_chibi_eye(cell, pal, -1, top_y=62, eye_h=120, pupil_scale=0.92)
        fc.draw_tapered_curve(draw, fc.quad_bezier((230, 102), (190, 122), (156, 138), n=16), 10.5, 18.0, 13.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((156, 138), (192, 154), (230, 168), n=16), 13.0, 18.0, 10.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((28, 46), (62, 34), (96, 46), n=14), 10.0, 15.0, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((160, 56), (194, 42), (228, 56), n=14), 10.0, 15.0, 10.0, lash)
        fc.draw_stretched_star(draw, 232, 80, rx_out=16, ry_out=20, rx_in=6, ry_in=8, points=4, fill_col=lash)
        fc.draw_stretched_star(draw, 232, 80, rx_out=11, ry_out=14, rx_in=4, ry_in=5, points=4, fill_col=(250, 212, 92, 255))
        draw.chord([106, 178, 150, 228], start=0, end=180, fill=mouth_in)
        fc.draw_thick_curve(draw, [(106, 203), (150, 203)], 7.0, mouth_ln)

    elif idx == 5:
        # 21: TeaseBlush (娇羞微醺: deep rosy blush + shy upturned golden eyes + flustered wavy mouth!)
        fc.draw_blush_oval(cell, pal, 36, 184, rx=34, ry=17, alpha=215, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 184, rx=34, ry=17, alpha=215, hatches=True)
        fc.draw_chibi_eye(cell, pal, -1, top_y=66, eye_h=116, lid_drop=10, lash_tilt=-8, pupil_scale=0.90, iris_shift_x=4)
        fc.draw_chibi_eye(cell, pal, +1, top_y=66, eye_h=116, lid_drop=10, lash_tilt=-8, pupil_scale=0.90, iris_shift_x=-4)
        fc.draw_tapered_curve(draw, fc.quad_bezier((24, 62), (62, 48), (98, 38), n=14), 9.5, 14.5, 9.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((158, 38), (194, 48), (232, 62), n=14), 9.5, 14.5, 9.5, lash)
        wavy = fc.cubic_bezier((108, 208), (120, 198), (136, 218), (148, 206), 16)
        fc.draw_tapered_curve(draw, wavy, 7.0, 9.5, 7.0, mouth_ln)

    elif idx == 6:
        # 22: DemonAwaken (恶魔觉醒: intense glowing crimson-gold demon eyes + fierce angled brows + confident fang smirk!)
        fc.draw_blush_oval(cell, pal, 36, 192, rx=20, ry=10, alpha=120)
        fc.draw_blush_oval(cell, pal, 220, 192, rx=20, ry=10, alpha=120)
        demon_pal = dict(pal)
        demon_pal["iris_dark"] = (128, 22, 42, 255)
        demon_pal["iris_top"] = (186, 36, 56, 255)
        demon_pal["iris_mid"] = (232, 114, 44, 255)
        demon_pal["iris_bot"] = (255, 212, 82, 255)
        fc.draw_chibi_eye(cell, demon_pal, -1, top_y=60, eye_h=122, lid_drop=14, lash_tilt=12, pupil_scale=0.80)
        fc.draw_chibi_eye(cell, demon_pal, +1, top_y=60, eye_h=122, lid_drop=14, lash_tilt=12, pupil_scale=0.80)
        fc.draw_tapered_curve(draw, fc.quad_bezier((22, 38), (62, 50), (100, 72), n=14), 11.0, 17.0, 11.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((234, 38), (194, 50), (156, 72), n=14), 11.0, 17.0, 11.0, lash)
        # Confident demon smirk + tiny white fang!
        fc.draw_tapered_curve(draw, fc.quad_bezier((98, 204), (128, 224), (158, 194), n=18), 9.0, 13.0, 9.0, mouth_ln)
        draw.polygon([(140, 203), (149, 199), (146, 215)], fill=(255, 252, 248, 255))

    elif idx == 7:
        # 23: GoldenHeart (金色爱心眼: matte ruby-gold heart eyes on clean transparent skin, ZERO dark box + delighted smile!)
        fc.draw_blush_oval(cell, pal, 36, 196, rx=28, ry=13, alpha=195, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 196, rx=28, ry=13, alpha=195, hatches=True)
        fc.draw_tapered_curve(draw, fc.quad_bezier((22, 56), (62, 36), (100, 54), n=16), 10.5, 16.0, 10.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((156, 54), (194, 36), (234, 56), n=16), 10.5, 16.0, 10.5, lash)
        deep_outline = (92, 46, 22, 255)
        heart_fill = (242, 176, 46, 255)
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
                fill_col=(255, 236, 146, 255), outline_col=None, outline_w=0.0, cleft_frac=0.38,
            )
        draw.chord([104, 180, 152, 232], start=0, end=180, fill=mouth_in)
        fc.draw_thick_curve(draw, [(104, 206), (152, 206)], 7.5, mouth_ln)

    return cell


def main():
    base_dir = os.path.join(
        os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
        "UnityProject", "Assets", "_Project", "Art", "Models", "Characters", "Kloa"
    )
    os.makedirs(base_dir, exist_ok=True)
    parser = argparse.ArgumentParser()
    parser.add_argument("--out-common", default=os.path.join(base_dir, "Tex_Face_Kloa_Common_Sheet.png"))
    parser.add_argument("--out-unique", default=os.path.join(base_dir, "Tex_Face_Kloa_Unique_Sheet.png"))
    parser.add_argument("--preview-common", default=None)
    parser.add_argument("--preview-unique", default=None)
    parser.add_argument("--cell-size", type=int, default=64)
    args = parser.parse_args()

    fc.build_dual_face_sheets(
        "Kloa",
        KLOA_PAL,
        render_kloa_unique,
        UNIQUE_NAMES,
        args.out_common,
        args.out_unique,
        args.preview_common,
        args.preview_unique,
        args.cell_size,
    )


if __name__ == "__main__":
    main()
