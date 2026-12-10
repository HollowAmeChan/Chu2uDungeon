#!/usr/bin/env python3
"""
Dual Face Atlas Generator for Chu2u (羽啾).
Outputs:
  - Tex_Face_Chu2u_Common_Sheet.png (256x256, 4x4 = slots 0..15)
  - Tex_Face_Chu2u_Unique_Sheet.png (256x128, 4x2 = slots 16..23)

Chu2u Unique Expressions (16..23):
  16: NaniDotTongue (招牌豆眼吐舌 :P - ref chu2u_chibi_04)
  17: BlepTease (鬼马Wink吐舌)
  18: CyberHype (中二觉醒十字星眼)
  19: GremlinGrin (小恶魔猫嘴邪笑)
  20: OverloadGlitch (电波过载 = =)
  21: GamingFocus (熬夜打游死鱼眼)
  22: ShockNani (大受震撼 ⊙ ⊙)
  23: CosmicLove (宇宙应援爱心眼)
"""

import argparse
import os
from PIL import Image, ImageDraw
import face_atlas_common as fc

CHU2U_PAL = {
    "skin_bg": (252, 224, 210),
    "lash": (46, 36, 72, 255),
    "lash_soft": (102, 88, 138, 255),
    "iris_dark": (56, 44, 132, 255),
    "iris_top": (92, 74, 198, 255),
    "iris_mid": (122, 134, 238, 255),
    "iris_bot": (126, 196, 252, 255),
    "iris_glow": (176, 224, 255, 255),
    "sclera": (252, 250, 255, 255),
    "sclera_sh": (224, 218, 238, 255),
    "blush_rgb": (248, 148, 172),
    "blush_hatch_rgb": (236, 112, 140),
    "mouth_ln": (84, 56, 74, 255),
    "mouth_in": (236, 122, 146, 255),
    "tear_gl": (196, 238, 255, 235),
    "tear_pool": (146, 226, 255, 235),
    "iris_inset_inner": 14,
    "iris_inset_outer": 2,
}

UNIQUE_NAMES = [
    "16:NaniDotTongue", "17:BlepTease", "18:CyberHype", "19:GremlinGrin",
    "20:OverloadGlitch", "21:GamingFocus", "22:ShockNani", "23:CosmicLove",
]


def render_chu2u_unique(idx, pal):
    cell = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    draw = ImageDraw.Draw(cell)
    lash = pal["lash"]
    lash_soft = pal["lash_soft"]
    mouth_ln = pal["mouth_ln"]
    mouth_in = pal["mouth_in"]

    if idx == 0:
        # 16: NaniDotTongue (Iconic chu2u_chibi_04 dot eyes + cute sticking-out pink tongue!)
        fc.draw_blush_oval(cell, pal, 34, 182, rx=24, ry=13, alpha=170)
        fc.draw_blush_oval(cell, pal, 222, 182, rx=24, ry=13, alpha=170)
        fc.draw_thick_curve(draw, [(42, 74), (82, 74)], 9.5, lash_soft)
        fc.draw_thick_curve(draw, [(174, 74), (214, 74)], 9.5, lash_soft)
        draw.ellipse([44, 116, 84, 160], fill=lash)
        draw.ellipse([172, 116, 212, 160], fill=lash)
        # Tongue blep under w upper lip
        draw.chord([112, 186, 144, 232], start=0, end=180, fill=(246, 132, 162, 255), outline=mouth_ln, width=4)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=188, half_w=20, depth=12, stroke=6.2)

    elif idx == 1:
        # 17: BlepTease (One winking '>' eye + one sharp smug eye + cheeky side tongue blep!)
        fc.draw_blush_oval(cell, pal, 38, 188, rx=24, ry=12, alpha=165, hatches=True)
        fc.draw_blush_oval(cell, pal, 218, 188, rx=24, ry=12, alpha=165, hatches=True)
        # Left eye winking '>'
        fc.draw_tapered_curve(draw, fc.quad_bezier((26, 102), (66, 118), (98, 134), n=16), 9.0, 17.0, 13.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((98, 134), (62, 150), (26, 166), n=16), 13.0, 17.0, 9.0, lash)
        # Right eye teasing smug
        fc.draw_chibi_eye(cell, pal, +1, top_y=64, eye_h=116, lid_drop=18, lash_tilt=6)
        fc.draw_tapered_curve(draw, fc.quad_bezier((28, 56), (62, 46), (96, 60), n=14), 10.0, 15.0, 10.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((228, 46), (192, 44), (156, 62), n=14), 10.0, 15.0, 10.0, lash)
        draw.chord([124, 194, 150, 230], start=0, end=180, fill=(246, 132, 162, 255), outline=mouth_ln, width=4)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=196, half_w=18, depth=11, stroke=6.0)

    elif idx == 2:
        # 18: CyberHype (REWORKED: Bold dark-violet-navy eye sockets + giant blazing cyan-gold 4-pt flare + fierce brows + confident smirk!)
        fc.draw_blush_oval(cell, pal, 38, 194, rx=24, ry=11, alpha=155)
        fc.draw_blush_oval(cell, pal, 218, 194, rx=24, ry=11, alpha=155)
        for side in (-1, +1):
            ex0 = 18 if side < 0 else 150
            ex1 = ex0 + 88
            ey0, ey1 = 74, 184
            cx = (ex0 + ex1) * 0.5
            cy = (ey0 + ey1) * 0.5
            # Deep dark violet-indigo rounded eye socket (NO flat square box!)
            draw.rounded_rectangle([ex0, ey0, ex1, ey1], radius=22, fill=(38, 30, 92, 255), outline=lash, width=10)
            draw.rounded_rectangle([ex0 + 8, ey0 + 46, ex1 - 8, ey1 - 8], radius=14, fill=(58, 72, 158, 255))
            # Bold curved upper lash
            inner_x = ex1 + 2 if side < 0 else ex0 - 2
            outer_x = ex0 - 6 if side < 0 else ex1 + 6
            lash_pts = fc.quad_bezier((outer_x, ey0 + 14), ((outer_x + inner_x) * 0.5, ey0 + 4), (inner_x, ey0 + 20), n=18)
            fc.draw_tapered_curve(draw, lash_pts, 13.0, 21.0, 15.0, lash)
            # Huge high-contrast electric cyan & gold 4-point flare filling the socket!
            fc.draw_stretched_star(draw, cx, cy + 4, rx_out=44, ry_out=52, rx_in=17, ry_in=20, points=4, fill_col=(88, 238, 255, 255))
            fc.draw_stretched_star(draw, cx, cy + 4, rx_out=28, ry_out=34, rx_in=11, ry_in=13, points=4, fill_col=(255, 244, 108, 255))
        # Fierce slanted thick chuuni brows
        fc.draw_tapered_curve(draw, fc.quad_bezier((18, 42), (62, 48), (108, 72), n=16), 12.0, 20.0, 14.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((238, 42), (194, 48), (148, 72), n=16), 12.0, 20.0, 14.0, lash)
        # Confident asymmetrical smirk + cute fang hint (bold & crisp dark contrast for 53 px/m!)
        smirk_ln = (52, 34, 62, 255)
        fc.draw_tapered_curve(draw, fc.quad_bezier((98, 206), (130, 224), (158, 186), n=18), 10.0, 14.0, 10.0, smirk_ln)
        draw.polygon([(136, 194), (152, 188), (146, 214)], fill=(255, 252, 255, 255), outline=smirk_ln, width=3)

    elif idx == 3:
        # 19: GremlinGrin (Sharp mischievous half-lidded eyes + wide cat-fang smirk!)
        fc.draw_blush_oval(cell, pal, 36, 188, rx=22, ry=11, alpha=150)
        fc.draw_blush_oval(cell, pal, 220, 188, rx=22, ry=11, alpha=150)
        fc.draw_chibi_eye(cell, pal, -1, top_y=64, eye_h=118, lid_drop=24, lash_tilt=12, pupil_scale=0.80)
        fc.draw_chibi_eye(cell, pal, +1, top_y=64, eye_h=118, lid_drop=24, lash_tilt=12, pupil_scale=0.80)
        fc.draw_tapered_curve(draw, fc.quad_bezier((24, 48), (64, 44), (104, 68), n=16), 11.0, 17.0, 12.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((232, 48), (192, 44), (152, 68), n=16), 11.0, 17.0, 12.0, lash)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=196, half_w=24, depth=14, stroke=6.5)
        draw.polygon([(134, 200), (146, 200), (140, 218)], fill=(255, 252, 255, 255), outline=mouth_ln, width=3)

    elif idx == 4:
        # 20: OverloadGlitch (REWORKED: High-contrast glowing cyan-mint jagged oscilloscope eyes + deadpan wavy '~' mouth!)
        fc.draw_blush_oval(cell, pal, 38, 194, rx=24, ry=11, alpha=150)
        fc.draw_blush_oval(cell, pal, 218, 194, rx=24, ry=11, alpha=150)
        for side in (-1, +1):
            ex0 = 18 if side < 0 else 150
            ex1 = ex0 + 88
            ey0, ey1 = 80, 184
            # Rounded deep dark-teal cyber eye screen (NO harsh black box!)
            draw.rounded_rectangle([ex0, ey0, ex1, ey1], radius=24, fill=(24, 46, 66, 255), outline=lash, width=11)
            # Bold high-contrast electric cyan-green jagged signal waveform spanning the full socket!
            cy = (ey0 + ey1) * 0.5
            w = ex1 - ex0
            if side < 0:
                wave_pts = [
                    (ex0 + 10, cy + 4),
                    (ex0 + w * 0.34, ey0 + 22),
                    (ex0 + w * 0.66, ey1 - 22),
                    (ex1 - 10, cy - 4),
                ]
            else:
                wave_pts = [
                    (ex0 + 10, cy - 4),
                    (ex0 + w * 0.34, ey1 - 22),
                    (ex0 + w * 0.66, ey0 + 22),
                    (ex1 - 10, cy + 4),
                ]
            fc.draw_thick_curve(draw, wave_pts, 18.0, (78, 255, 198, 255))
            fc.draw_thick_curve(draw, wave_pts, 9.0, (224, 255, 242, 255))
        # Mismatched glitch eyebrows
        fc.draw_tapered_curve(draw, fc.quad_bezier((24, 62), (62, 42), (100, 58), n=14), 10.0, 15.0, 10.0, lash)
        fc.draw_thick_curve(draw, [(158, 66), (186, 50), (206, 68), (232, 54)], 11.0, lash)
        # Deadpan wavy '~' mouth (bold amplitude & dark contrast for 53 px/m readability!)
        wave_ln = (52, 34, 62, 255)
        wavy_tilde = fc.cubic_bezier((92, 208), (116, 174), (140, 238), (164, 202), 20)
        fc.draw_tapered_curve(draw, wavy_tilde, 10.0, 13.5, 10.0, wave_ln)

    elif idx == 5:
        # 21: GamingFocus (Heavy deadpan half-closed tired gamer eyes + subtle under-eye line + flat mouth)
        fc.draw_blush_oval(cell, pal, 38, 192, rx=20, ry=10, alpha=95)
        fc.draw_blush_oval(cell, pal, 218, 192, rx=20, ry=10, alpha=95)
        fc.draw_chibi_eye(cell, pal, -1, top_y=64, eye_h=118, lid_drop=44, lash_tilt=0, pupil_scale=0.80)
        fc.draw_chibi_eye(cell, pal, +1, top_y=64, eye_h=118, lid_drop=44, lash_tilt=0, pupil_scale=0.80)
        fc.draw_thick_curve(draw, [(32, 186), (88, 186)], 4.5, lash_soft)
        fc.draw_thick_curve(draw, [(168, 186), (224, 186)], 4.5, lash_soft)
        fc.draw_tapered_curve(draw, fc.quad_bezier((28, 92), (62, 86), (96, 86), n=14), 8.5, 13.0, 8.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((160, 86), (194, 86), (228, 92), n=14), 8.5, 13.0, 8.5, lash)
        fc.draw_thick_curve(draw, [(114, 208), (142, 208)], 6.0, mouth_ln)

    elif idx == 6:
        # 22: ShockNani (Huge white shock eyes + tiny dot pupils + tiny 'o' mouth + high brows)
        fc.draw_blush_oval(cell, pal, 34, 194, rx=20, ry=10, alpha=110)
        fc.draw_blush_oval(cell, pal, 222, 194, rx=20, ry=10, alpha=110)
        for cx in (62, 194):
            draw.ellipse([cx - 40, 74, cx + 40, 174], fill=pal["sclera"], outline=lash, width=10)
            draw.ellipse([cx - 11, 113, cx + 11, 135], fill=lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((30, 42), (62, 24), (94, 38), n=14), 9.0, 15.0, 9.0, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((162, 38), (194, 24), (226, 42), n=14), 9.0, 15.0, 9.0, lash)
        draw.ellipse([121, 200, 135, 216], fill=mouth_ln)

    elif idx == 7:
        # 23: CosmicLove (REWORKED: Full-socket plump peach-rose heart eyes with DEEP top V-cleft, sharp tip & deep-magenta outline!)
        fc.draw_blush_oval(cell, pal, 36, 196, rx=28, ry=13, alpha=190, hatches=True)
        fc.draw_blush_oval(cell, pal, 220, 196, rx=28, ry=13, alpha=190, hatches=True)
        fc.draw_tapered_curve(draw, fc.quad_bezier((22, 56), (62, 36), (100, 54), n=16), 10.5, 16.0, 10.5, lash)
        fc.draw_tapered_curve(draw, fc.quad_bezier((156, 54), (194, 36), (234, 56), n=16), 10.5, 16.0, 10.5, lash)
        deep_rose_outline = (118, 20, 68, 255)
        peach_rose_fill = (255, 84, 152, 255)
        for side in (-1, +1):
            cx = 62.0 if side < 0 else 194.0
            cy = 135.0
            fc.draw_crisp_chibi_heart(
                draw, cx, cy, half_w=47.0, half_h=56.0,
                fill_col=peach_rose_fill, outline_col=deep_rose_outline,
                outline_w=13.5, cleft_frac=0.38
            )
            # Soft warm-rose inner lobe glow (no circular catchlight dot!)
            fc.draw_crisp_chibi_heart(
                draw, cx, cy + 5.0, half_w=24.0, half_h=28.0,
                fill_col=(255, 168, 206, 255), outline_col=None, outline_w=0.0, cleft_frac=0.38
            )
        draw.chord([104, 180, 152, 232], start=0, end=180, fill=mouth_in)
        fc.draw_thick_curve(draw, [(104, 206), (152, 206)], 7.5, mouth_ln)

    return cell


def main():
    base_dir = os.path.join(
        os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
        "UnityProject", "Assets", "_Project", "Art", "Models", "Characters", "Chu2u"
    )
    parser = argparse.ArgumentParser()
    parser.add_argument("--out-common", default=os.path.join(base_dir, "Tex_Face_Chu2u_Common_Sheet.png"))
    parser.add_argument("--out-unique", default=os.path.join(base_dir, "Tex_Face_Chu2u_Unique_Sheet.png"))
    parser.add_argument("--preview-common", default=None)
    parser.add_argument("--preview-unique", default=None)
    parser.add_argument("--cell-size", type=int, default=64)
    args = parser.parse_args()

    fc.build_dual_face_sheets(
        "Chu2u",
        CHU2U_PAL,
        render_chu2u_unique,
        UNIQUE_NAMES,
        args.out_common,
        args.out_unique,
        args.preview_common,
        args.preview_unique,
        args.cell_size,
    )


if __name__ == "__main__":
    main()
