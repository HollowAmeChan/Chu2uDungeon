#!/usr/bin/env python3
"""
Dual Face Atlas Generator for Kioi (柚雨 · 26期 · 幽焰提灯精灵主播).
Outputs:
  - Tex_Face_Kioi_Common_Sheet.png (256x256, 4x4 = slots 0..15)
  - Tex_Face_Kioi_Unique_Sheet.png (256x128, 4x2 = slots 16..23)

Visual rules (SOP v3.2):
  - SkinIvory (252, 226, 214) matching Swatch 0
  - Luminous matte emerald-mint-cyan gradient eyes (cool deep slate-teal upper lashes +
    deep emerald top -> teal-mint mid -> bright icy-mint lower glow; ZERO circular catchlight dots!)
  - Premultiplied-alpha downsampling via face_atlas_common.py -> ZERO dark fringe
  - Symbol eyes drawn cleanly on transparent skin with ZERO dark boxes
  - 8 Kioi Unique Expressions (16..23):
      16: LanternSmile   (提灯微笑)
      17: RainyDaydream  (雨夜发呆)
      18: GhostlyBoo     (幽灵吓人)
      19: WhisperPrayer  (静谧祈愿)
      20: ElfWink        (精灵眨眼)
      21: ShyVeil        (轻纱微羞)
      22: WispAwaken     (幽焰觉醒)
      23: MintHeart      (青绿爱心眼)
"""

import argparse
import os
from PIL import Image, ImageDraw
import face_atlas_common as fc

# Faithful emerald-mint-cyan matte gradient eye palette from Kioi official art & Stage 0A!
KIOI_PAL = {
    "skin_bg": (252, 226, 214),
    "lash": (46, 54, 62, 255),
    "lash_soft": (96, 110, 122, 255),
    "iris_dark": (24, 96, 88, 255),
    "iris_top": (36, 134, 120, 255),
    "iris_mid": (74, 186, 162, 255),
    "iris_bot": (146, 232, 206, 255),
    "iris_glow": (206, 252, 236, 255),
    "sclera": (254, 253, 252, 255),
    "sclera_sh": (228, 234, 238, 255),
    "blush_rgb": (248, 158, 174),
    "blush_hatch_rgb": (232, 114, 140),
    "mouth_ln": (88, 56, 62, 255),
    "mouth_in": (238, 128, 146, 255),
    "tear_gl": (204, 244, 255, 235),
    "tear_pool": (152, 230, 252, 235),
    "iris_inset_inner": 14,
    "iris_inset_outer": 2,
}

UNIQUE_NAMES = [
    "16:LanternSmile", "17:RainyDaydream", "18:GhostlyBoo", "19:WhisperPrayer",
    "20:ElfWink", "21:ShyVeil", "22:WispAwaken", "23:MintHeart",
]


def draw_open_d_mouth(draw, pal, cx=128, cy=196, half_w=19, height=22):
    ln = pal["mouth_ln"]
    inn = pal["mouth_in"]
    pts_out = [
        (cx - half_w - 3, cy - 2),
        (cx + half_w + 3, cy - 2),
        (cx + half_w * 0.72, cy + height * 0.85 + 3),
        (cx, cy + height + 4),
        (cx - half_w * 0.72, cy + height * 0.85 + 3),
    ]
    draw.polygon(pts_out, fill=ln)
    pts_in = [
        (cx - half_w + 2, cy + 3),
        (cx + half_w - 2, cy + 3),
        (cx + half_w * 0.56, cy + height * 0.78),
        (cx, cy + height - 2),
        (cx - half_w * 0.56, cy + height * 0.78),
    ]
    draw.polygon(pts_in, fill=inn)


def draw_heart(draw, cx, cy, s, fill_col, outline_col=None):
    pts = [
        (cx, cy + s * 0.88),
        (cx - s * 0.92, cy + s * 0.05),
        (cx - s * 0.94, cy - s * 0.45),
        (cx - s * 0.46, cy - s * 0.88),
        (cx, cy - s * 0.36),
        (cx + s * 0.46, cy - s * 0.88),
        (cx + s * 0.94, cy - s * 0.45),
        (cx + s * 0.92, cy + s * 0.05),
    ]
    if outline_col:
        # Outer rim slightly enlarged
        pts_out = [(cx + (x - cx) * 1.14, cy + (y - cy) * 1.14) for x, y in pts]
        draw.polygon(pts_out, fill=outline_col)
    draw.polygon(pts, fill=fill_col)


def render_kioi_unique(idx, pal):
    cell = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    draw = ImageDraw.Draw(cell)
    lash = pal["lash"]
    lash_soft = pal["lash_soft"]
    mouth_ln = pal["mouth_ln"]
    mouth_in = pal["mouth_in"]

    if idx == 0:
        # 16: LanternSmile (提灯微笑: gentle serene curved closed smile arcs + soft blush + warm pure smile!)
        fc.draw_blush_oval(cell, pal, 38, 186, rx=28, ry=14, alpha=165, hatches=True)
        fc.draw_blush_oval(cell, pal, 218, 186, rx=28, ry=14, alpha=165, hatches=True)
        for side in (-1, +1):
            ex0 = 22 if side < 0 else 156
            ex1 = ex0 + 78
            mid_x = (ex0 + ex1) * 0.5
            fc.draw_tapered_curve(draw, fc.quad_bezier((ex0 + 4, 66), (mid_x, 50), (ex1 - 4, 64), n=16), 8.5, 14.0, 8.5, lash_soft)
            arc = fc.quad_bezier((ex0 - 4, 144), (mid_x, 100), (ex1 + 4, 144), n=24)
            fc.draw_tapered_curve(draw, arc, 12.0, 21.0, 12.0, lash)
        fc.draw_u_smile(draw, pal, cx=128, cy=198, half_w=17, depth=10, stroke=6.2)

    elif idx == 1:
        # 17: RainyDaydream (雨夜发呆: iconic serene half-lidded emerald-mint gaze straight from Stage 0A!)
        fc.draw_blush_oval(cell, pal, 38, 190, rx=24, ry=12, alpha=145)
        fc.draw_blush_oval(cell, pal, 218, 190, rx=24, ry=12, alpha=145)
        fc.draw_chibi_eye(cell, pal, -1, top_y=64, eye_h=118, lid_drop=34, pupil_scale=0.88)
        fc.draw_chibi_eye(cell, pal, +1, top_y=64, eye_h=118, lid_drop=34, pupil_scale=0.88)
        fc.draw_tapered_curve(draw, fc.quad_bezier((26, 62), (62, 56), (98, 62), n=14), 8.5, 13.5, 8.5, lash_soft)
        fc.draw_tapered_curve(draw, fc.quad_bezier((158, 62), (194, 56), (230, 62), n=14), 8.5, 13.5, 8.5, lash_soft)
        fc.draw_u_smile(draw, pal, cx=128, cy=198, half_w=15, depth=9, stroke=6.0)

    elif idx == 2:
        # 18: GhostlyBoo (幽灵吓人: playful wide luminous emerald eyes + spooky cute cat 'w' grin!)
        fc.draw_blush_oval(cell, pal, 36, 190, rx=26, ry=13, alpha=170, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 190, rx=26, ry=13, alpha=170, hatches=True)
        fc.draw_chibi_eye(cell, pal, -1, top_y=58, eye_h=124, pupil_scale=0.92, iris_shift_y=-4)
        fc.draw_chibi_eye(cell, pal, +1, top_y=58, eye_h=124, pupil_scale=0.92, iris_shift_y=-4)
        fc.draw_tapered_curve(draw, fc.quad_bezier((26, 46), (62, 34), (98, 50), n=14), 9.5, 15.0, 9.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((230, 46), (194, 34), (158, 50), n=14), 9.5, 15.0, 9.5, lash)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=198, half_w=22, depth=14, stroke=6.5)

    elif idx == 3:
        # 19: WhisperPrayer (静谧祈愿: peaceful softly lowered lashes + ethereal calm blush + tiny sweet smile)
        fc.draw_blush_oval(cell, pal, 38, 188, rx=25, ry=12, alpha=135)
        fc.draw_blush_oval(cell, pal, 218, 188, rx=25, ry=12, alpha=135)
        for side in (-1, +1):
            ex0 = 24 if side < 0 else 156
            ex1 = ex0 + 76
            mid_x = (ex0 + ex1) * 0.5
            fc.draw_tapered_curve(draw, fc.quad_bezier((ex0 + 4, 68), (mid_x, 56), (ex1 - 4, 70), n=14), 8.0, 12.5, 8.0, lash_soft)
            # Gentle downward crescent lashes
            arc = fc.quad_bezier((ex0, 126), (mid_x, 156), (ex1, 126), n=22)
            fc.draw_tapered_curve(draw, arc, 11.0, 19.5, 11.0, lash)
        fc.draw_u_smile(draw, pal, cx=128, cy=200, half_w=13, depth=8, stroke=5.8)

    elif idx == 4:
        # 20: ElfWink (精灵眨眼: cheerful wink + bright mint 4-pt star sparkle + happy open smile!)
        fc.draw_blush_oval(cell, pal, 36, 190, rx=26, ry=13, alpha=175, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 190, rx=26, ry=13, alpha=175, hatches=True)
        fc.draw_chibi_eye(cell, pal, -1, top_y=60, eye_h=122, pupil_scale=0.94)
        fc.draw_tapered_curve(draw, fc.quad_bezier((230, 104), (190, 122), (156, 138), n=16), 10.5, 18.0, 13.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((156, 138), (192, 154), (230, 168), n=16), 13.0, 18.0, 10.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((28, 46), (62, 34), (96, 46), n=14), 9.5, 14.5, 9.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((160, 56), (194, 42), (228, 56), n=14), 9.5, 14.5, 9.5, lash)
        fc.draw_stretched_star(draw, 232, 82, rx_out=17, ry_out=21, rx_in=6, ry_in=8, points=4, fill_col=pal["iris_mid"])
        draw_open_d_mouth(draw, pal, cx=128, cy=196, half_w=19, height=22)

    elif idx == 5:
        # 21: ShyVeil (轻纱微羞: intense rosy blush + upturned watery emerald eyes + tiny shy wavy mouth!)
        fc.draw_blush_oval(cell, pal, 38, 184, rx=34, ry=16, alpha=210, hatches=True)
        fc.draw_blush_oval(cell, pal, 218, 184, rx=34, ry=16, alpha=210, hatches=True)
        fc.draw_chibi_eye(cell, pal, -1, top_y=64, eye_h=118, pupil_scale=0.95, iris_shift_x=4, iris_shift_y=4)
        fc.draw_chibi_eye(cell, pal, +1, top_y=64, eye_h=118, pupil_scale=0.95, iris_shift_x=-4, iris_shift_y=4)
        fc.draw_tapered_curve(draw, fc.quad_bezier((26, 62), (62, 50), (98, 40), n=14), 8.5, 13.5, 8.5, lash_soft)
        fc.draw_tapered_curve(draw, fc.quad_bezier((230, 62), (194, 50), (158, 40), n=14), 8.5, 13.5, 8.5, lash_soft)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=200, half_w=16, depth=10, stroke=5.8)

    elif idx == 6:
        # 22: WispAwaken (幽焰觉醒: radiant glowing mint-cyan wide eyes + focused fierce brows + confident smile!)
        fc.draw_blush_oval(cell, pal, 36, 192, rx=22, ry=10, alpha=125)
        fc.draw_blush_oval(cell, pal, 220, 192, rx=22, ry=10, alpha=125)
        awaken_pal = dict(pal)
        awaken_pal["iris_top"] = (54, 178, 162, 255)
        awaken_pal["iris_mid"] = (114, 232, 212, 255)
        awaken_pal["iris_bot"] = (188, 252, 240, 255)
        awaken_pal["iris_glow"] = (232, 255, 250, 255)
        fc.draw_chibi_eye(cell, awaken_pal, -1, top_y=60, eye_h=122, lash_tilt=-6, pupil_scale=0.72)
        fc.draw_chibi_eye(cell, awaken_pal, +1, top_y=60, eye_h=122, lash_tilt=-6, pupil_scale=0.72)
        fc.draw_tapered_curve(draw, fc.quad_bezier((24, 48), (62, 54), (100, 72), n=14), 10.5, 16.5, 11.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((232, 48), (194, 54), (156, 72), n=14), 10.5, 16.5, 11.5, lash)
        # Confident little asymmetric smirk
        fc.draw_tapered_curve(draw, fc.quad_bezier((110, 202), (130, 208), (148, 192), n=16), 5.5, 8.0, 5.5, mouth_ln)

    elif idx == 7:
        # 23: PinkHeart (经典粉红爱心眼: instant-read vibrant strawberry-pink hearts at 53 px/m, ZERO dark box!)
        fc.draw_blush_oval(cell, pal, 36, 186, rx=30, ry=15, alpha=195, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 186, rx=30, ry=15, alpha=195, hatches=True)
        pink_out = (252, 78, 142, 255)
        pink_in = (255, 176, 210, 255)
        for cx_h in (62, 194):
            draw_heart(draw, cx_h, 126, 42, fill_col=pink_out, outline_col=lash)
            draw_heart(draw, cx_h, 128, 22, fill_col=pink_in)
        fc.draw_tapered_curve(draw, fc.quad_bezier((28, 48), (62, 34), (96, 48), n=14), 9.5, 14.5, 9.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((160, 48), (194, 34), (228, 48), n=14), 9.5, 14.5, 9.5, lash)
        draw_open_d_mouth(draw, pal, cx=128, cy=196, half_w=20, height=24)

    return cell


def main():
    root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    char_dir = os.path.join(root, "UnityProject", "Assets", "_Project", "Art", "Models", "Characters", "Kioi")
    parser = argparse.ArgumentParser()
    parser.add_argument("--out-common", default=os.path.join(char_dir, "Tex_Face_Kioi_Common_Sheet.png"))
    parser.add_argument("--out-unique", default=os.path.join(char_dir, "Tex_Face_Kioi_Unique_Sheet.png"))
    parser.add_argument("--preview-dir", default=os.path.join(root, "Temp", "FacePreviews"))
    args = parser.parse_args()

    fc.build_dual_face_sheets(
        char_name="Kioi",
        pal=KIOI_PAL,
        render_unique_fn=render_kioi_unique,
        unique_names=UNIQUE_NAMES,
        out_common_path=args.out_common,
        out_unique_path=args.out_unique,
        preview_common_path=os.path.join(args.preview_dir, "Kioi_Common_Preview.png"),
        preview_unique_path=os.path.join(args.preview_dir, "Kioi_Unique_Preview.png"),
    )


if __name__ == "__main__":
    main()
