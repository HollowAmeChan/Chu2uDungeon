#!/usr/bin/env python3
"""
Independent Q-Style Browless Tall-Bean Dual Face Atlas Generator for XiaoKioi (小柚雨 · 万圣猫耳幽灵披风 Q 版变体).
Outputs:
  - Tex_Face_XiaoKioi_Common_Sheet.png (256x256, 4x4 = slots 0..15)
  - Tex_Face_XiaoKioi_Unique_Sheet.png (256x128, 4x2 = slots 16..23)

Visual rules (SOP v3.2 · Special Independent Q-Mascot Face!):
  - Extra-TALL vertical rounded bean eyes (`ry=68..74`, `rx=24..26` -> ~2.8:1 aspect!) specifically
    engineered to overcome 34-deg top-down foreshortening so eyes look adorably TALL & glossy-cute in-game!
  - Signature BROWLESS Q-cute face design (no heavy anime eyebrows! Emotions expressed via playful
    bean-eye proportions, cute angled upper lids, big rosy blushes, and expressive 'D' / 'w' / 'o' mouths!).
  - Upper ~60% deep jet ink-black + lower ~40% vibrant glowing mint-cyan gradient (ZERO specular dots!).
  - Premultiplied-alpha downsampling via face_atlas_common.downsample_clean -> ZERO dark fringe!
"""

import argparse
import math
import os
from PIL import Image, ImageDraw
import face_atlas_common as fc

XIAOKIOI_PAL = {
    "skin_bg": (252, 226, 214),
    "ink": (30, 34, 42, 255),
    "ink_soft": (76, 86, 98, 255),
    "mint_top": (62, 206, 178, 255),
    "mint_bot": (136, 244, 220, 255),
    "mint_glow": (200, 255, 244, 255),
    "blush_rgb": (252, 148, 166),
    "blush_hatch_rgb": (236, 102, 130),
    "mouth_ln": (92, 46, 52, 255),
    "mouth_in": (240, 118, 134, 255),
    "mouth_tongue": (252, 166, 178, 255),
    "tear_gl": (204, 246, 255, 235),
    "tear_pool": (146, 228, 252, 235),
    "gold_star": (252, 220, 96, 255),
    "heart_pink": (248, 112, 152, 255),
}

UNIQUE_NAMES = [
    "16:DeadpanStare", "17:MilkJoy", "18:GhostBoo", "19:StarryBean",
    "20:SleepyBean", "21:PoutyBean", "22:WinkBean", "23:MintHeartBean",
]


def draw_bean_eye(cell, pal, cx, cy, rx=25, ry=70, lid_top_frac=0.0, lid_bot_frac=0.0, lid_slope=0.0, glowing=False):
    """
    Draws XiaoKioi's EXTRA-TALL vertical rounded bean eye (engineered for 34-deg top-down cuteness!):
      - Upper ~60% deep jet ink-black
      - Lower ~40% vibrant glowing mint-cyan crescent
      - Optional angled lid (`lid_slope` > 0 tilts inward for cute determined/pouty look WITHOUT needing anime brows!)
    """
    layer = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    x0, y0, x1, y1 = int(cx - rx), int(cy - ry), int(cx + rx), int(cy + ry)

    mask = Image.new("L", (256, 256), 0)
    md = ImageDraw.Draw(mask)
    md.rounded_rectangle([x0, y0, x1, y1], radius=int(rx * 0.96), fill=255)

    if lid_top_frac > 0.0 or abs(lid_slope) > 0.5:
        base_y = y0 + (y1 - y0) * lid_top_frac
        md.polygon([
            (x0 - 12, y0 - 14), (x1 + 12, y0 - 14),
            (x1 + 12, base_y + lid_slope), (x0 - 12, base_y - lid_slope),
        ], fill=0)
    if lid_bot_frac > 0.0:
        clip_y = int(y1 - (y1 - y0) * lid_bot_frac)
        md.rectangle([x0 - 10, clip_y, x1 + 10, y1 + 10], fill=0)

    # Upper deep ink-black + lower vibrant mint-cyan crescent band!
    d.rectangle([x0 - 4, y0 - 4, x1 + 4, y1 + 4], fill=pal["ink"])
    split_y = int(y0 + (y1 - y0) * (0.50 if glowing else 0.58))
    d.ellipse([x0 - 5, split_y - 6, x1 + 5, y1 + 20], fill=pal["mint_top"])
    d.ellipse([x0 + 2, split_y + 14, x1 - 2, y1 + 14], fill=pal["mint_bot"])
    if glowing:
        d.ellipse([x0 + 5, split_y + 26, x1 - 5, y1 + 12], fill=pal["mint_glow"])

    clipped = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    clipped.paste(layer, (0, 0), mask)

    # Crisp expressive upper lid rim when lidded (for Deadpan / Sleepy / Smug / Pouty without harsh brows!)
    if lid_top_frac > 0.08 or abs(lid_slope) > 2.0:
        cd = ImageDraw.Draw(clipped)
        base_y = y0 + (y1 - y0) * lid_top_frac
        fc.draw_thick_curve(cd, [(x0 - 5, base_y - lid_slope), (x1 + 5, base_y + lid_slope)], 13.0, pal["ink"])

    cell.alpha_composite(clipped)


def draw_big_d_mouth(draw, pal, cx=128, cy=196, half_w=23, height=28):
    ln = pal["mouth_ln"]
    inn = pal["mouth_in"]
    tng = pal["mouth_tongue"]
    pts_out = [
        (cx - half_w - 4, cy - 3),
        (cx - half_w * 0.35, cy + 2),
        (cx, cy - 1),
        (cx + half_w * 0.35, cy + 2),
        (cx + half_w + 4, cy - 3),
        (cx + half_w * 0.72, cy + height * 0.88 + 4),
        (cx, cy + height + 5),
        (cx - half_w * 0.72, cy + height * 0.88 + 4),
    ]
    draw.polygon(pts_out, fill=ln)
    pts_in = [
        (cx - half_w + 3, cy + 3),
        (cx, cy + 5),
        (cx + half_w - 3, cy + 3),
        (cx + half_w * 0.56, cy + height * 0.82),
        (cx, cy + height - 2),
        (cx - half_w * 0.56, cy + height * 0.82),
    ]
    draw.polygon(pts_in, fill=inn)
    draw.ellipse([cx - half_w * 0.52, cy + height * 0.45, cx + half_w * 0.52, cy + height - 1], fill=tng)
    fc.draw_tapered_curve(draw, fc.quad_bezier((cx - half_w - 3, cy - 1), (cx - half_w * 0.4, cy + 6), (cx, cy + 1), n=12), 5.0, 7.5, 6.0, ln)
    fc.draw_tapered_curve(draw, fc.quad_bezier((cx, cy + 1), (cx + half_w * 0.4, cy + 6), (cx + half_w + 3, cy - 1), n=12), 6.0, 7.5, 5.0, ln)


def draw_heart_sym(draw, cx, cy, s, fill_col, outline_col=None):
    pts = [
        (cx, cy + s * 0.92),
        (cx - s * 0.92, cy + s * 0.05),
        (cx - s * 0.94, cy - s * 0.46),
        (cx - s * 0.46, cy - s * 0.90),
        (cx, cy - s * 0.36),
        (cx + s * 0.46, cy - s * 0.90),
        (cx + s * 0.94, cy - s * 0.46),
        (cx + s * 0.92, cy + s * 0.05),
    ]
    if outline_col:
        pts_out = [(cx + (x - cx) * 1.15, cy + (y - cy) * 1.15) for x, y in pts]
        draw.polygon(pts_out, fill=outline_col)
    draw.polygon(pts, fill=fill_col)


def draw_chevron_eyes(draw, pal, left_x=62, right_x=194, cy=124, w=32, h=30, stroke=15.0):
    ink = pal["ink"]
    fc.draw_thick_curve(draw, [(left_x - w, cy - h), (left_x + w * 0.65, cy)], stroke, ink)
    fc.draw_thick_curve(draw, [(left_x + w * 0.65, cy), (left_x - w, cy + h)], stroke, ink)
    fc.draw_thick_curve(draw, [(right_x + w, cy - h), (right_x - w * 0.65, cy)], stroke, ink)
    fc.draw_thick_curve(draw, [(right_x - w * 0.65, cy), (right_x + w, cy + h)], stroke, ink)


def render_xiaokioi_common(idx, pal):
    """All 16 Common Expressions (0..15): Extra-Tall Vertical Bean Eyes + Signature Browless Cute Style!"""
    cell = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    draw = ImageDraw.Draw(cell)
    ink = pal["ink"]
    mln = pal["mouth_ln"]
    minn = pal["mouth_in"]

    lx, rx_c, ey = 62, 194, 122

    if idx == 0:
        # 0: Idle (Iconic extra-tall vertical ink+mint bean eyes + big pink cheeks + joyful open D mouth, ZERO brows!)
        fc.draw_blush_oval(cell, pal, 40, 196, rx=30, ry=15, alpha=185)
        fc.draw_blush_oval(cell, pal, 216, 196, rx=30, ry=15, alpha=185)
        draw_bean_eye(cell, pal, lx, ey, rx=25, ry=72)
        draw_bean_eye(cell, pal, rx_c, ey, rx=25, ry=72)
        draw_big_d_mouth(draw, pal, cx=128, cy=194, half_w=22, height=28)

    elif idx == 1:
        # 1: Blink (soft happy curved closed arcs + cute tiny 'w' smile, browless!)
        fc.draw_blush_oval(cell, pal, 40, 196, rx=28, ry=14, alpha=170)
        fc.draw_blush_oval(cell, pal, 216, 196, rx=28, ry=14, alpha=170)
        for cx in (lx, rx_c):
            fc.draw_tapered_curve(draw, fc.quad_bezier((cx - 32, ey + 14), (cx, ey + 34), (cx + 32, ey + 14), n=18), 11.5, 18.0, 11.5, ink)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=202, half_w=18, depth=12, stroke=6.6)

    elif idx == 2:
        # 2: Happy (big bouncy '^^' arches + rosy blush hatches + wide joyful D mouth, browless!)
        fc.draw_blush_oval(cell, pal, 38, 194, rx=34, ry=17, alpha=210, hatches=True)
        fc.draw_blush_oval(cell, pal, 218, 194, rx=34, ry=17, alpha=210, hatches=True)
        for cx in (lx, rx_c):
            fc.draw_tapered_curve(draw, fc.quad_bezier((cx - 34, ey + 24), (cx, ey - 30), (cx + 34, ey + 24), n=20), 12.5, 21.0, 12.5, ink)
        draw_big_d_mouth(draw, pal, cx=128, cy=190, half_w=26, height=32)

    elif idx == 3:
        # 3: Battle (browless! Cute determined inward-sloped tall glowing bean eyes + rockstar 'w' grin!)
        fc.draw_blush_oval(cell, pal, 40, 196, rx=26, ry=13, alpha=155)
        fc.draw_blush_oval(cell, pal, 216, 196, rx=26, ry=13, alpha=155)
        draw_bean_eye(cell, pal, lx, ey + 2, rx=26, ry=70, lid_top_frac=0.16, lid_slope=+12.0, glowing=True)
        draw_bean_eye(cell, pal, rx_c, ey + 2, rx=26, ry=70, lid_top_frac=0.16, lid_slope=-12.0, glowing=True)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=200, half_w=23, depth=14, stroke=7.0)

    elif idx == 4:
        # 4: Surprised (MASSIVE extra-tall glowing bean eyes + cute shocked 'O' mouth, browless!)
        fc.draw_blush_oval(cell, pal, 40, 196, rx=28, ry=14, alpha=170)
        fc.draw_blush_oval(cell, pal, 216, 196, rx=28, ry=14, alpha=170)
        draw_bean_eye(cell, pal, lx, ey - 4, rx=28, ry=76, glowing=True)
        draw_bean_eye(cell, pal, rx_c, ey - 4, rx=28, ry=76, glowing=True)
        draw.ellipse([110, 188, 146, 226], fill=mln)
        draw.ellipse([116, 194, 140, 220], fill=minn)

    elif idx == 5:
        # 5: Hurt (bold '><' wincing + cute pouty frown, browless!)
        fc.draw_blush_oval(cell, pal, 38, 196, rx=30, ry=15, alpha=180)
        fc.draw_blush_oval(cell, pal, 218, 196, rx=30, ry=15, alpha=180)
        draw_chevron_eyes(draw, pal, lx, rx_c, ey + 4, w=32, h=28, stroke=15.0)
        fc.draw_tapered_curve(draw, fc.quad_bezier((104, 212), (128, 192), (152, 212), n=16), 7.5, 10.5, 7.5, mln)

    elif idx == 6:
        # 6: Sleepy (cozy droopy half-closed tall bean eyes + tiny 'o' yawn, browless!)
        fc.draw_blush_oval(cell, pal, 40, 196, rx=28, ry=14, alpha=160)
        fc.draw_blush_oval(cell, pal, 216, 196, rx=28, ry=14, alpha=160)
        draw_bean_eye(cell, pal, lx, ey + 8, rx=26, ry=64, lid_top_frac=0.42)
        draw_bean_eye(cell, pal, rx_c, ey + 8, rx=26, ry=64, lid_top_frac=0.42)
        draw.ellipse([116, 198, 140, 220], fill=mln)
        draw.ellipse([121, 203, 135, 215], fill=minn)

    elif idx == 7:
        # 7: Smug (cheeky half-lidded tall glowing bean eyes + signature cute cat 'w' smile, browless!)
        fc.draw_blush_oval(cell, pal, 40, 198, rx=28, ry=14, alpha=165)
        fc.draw_blush_oval(cell, pal, 216, 198, rx=28, ry=14, alpha=165)
        draw_bean_eye(cell, pal, lx, ey + 6, rx=27, ry=66, lid_top_frac=0.34, glowing=True)
        draw_bean_eye(cell, pal, rx_c, ey + 6, rx=27, ry=66, lid_top_frac=0.34, glowing=True)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=200, half_w=24, depth=15, stroke=7.0)

    elif idx == 8:
        # 8: SweatPanic (tall bean eyes + big glossy cyan sweatdrop + wavy panic mouth, browless!)
        fc.draw_blush_oval(cell, pal, 40, 198, rx=24, ry=12, alpha=150)
        fc.draw_blush_oval(cell, pal, 216, 198, rx=24, ry=12, alpha=150)
        draw_bean_eye(cell, pal, lx, ey, rx=23, ry=66)
        draw_bean_eye(cell, pal, rx_c, ey, rx=23, ry=66)
        draw.polygon([(232, 46), (246, 78), (232, 92), (218, 78)], fill=pal["tear_pool"])
        draw.ellipse([218, 70, 246, 98], fill=pal["tear_pool"])
        draw.ellipse([224, 75, 234, 86], fill=pal["tear_gl"])
        fc.draw_tapered_curve(draw, fc.quad_bezier((104, 206), (116, 194), (128, 206), n=10), 6.5, 9.0, 7.5, mln)
        fc.draw_tapered_curve(draw, fc.quad_bezier((128, 206), (140, 218), (152, 206), n=10), 7.5, 9.0, 6.5, mln)

    elif idx == 9:
        # 9: Angry (browless奶凶! Cute steep inward-sloped tall bean eyes + puffy pink blush + '^' pout!)
        fc.draw_blush_oval(cell, pal, 38, 194, rx=32, ry=16, alpha=195)
        fc.draw_blush_oval(cell, pal, 218, 194, rx=32, ry=16, alpha=195)
        draw_bean_eye(cell, pal, lx, ey + 4, rx=26, ry=66, lid_top_frac=0.22, lid_slope=+16.0)
        draw_bean_eye(cell, pal, rx_c, ey + 4, rx=26, ry=66, lid_top_frac=0.22, lid_slope=-16.0)
        fc.draw_tapered_curve(draw, fc.quad_bezier((108, 212), (128, 194), (148, 212), n=14), 7.5, 10.5, 7.5, mln)

    elif idx == 10:
        # 10: Cry (browless cute tearful outward-drooped tall bean eyes + sparkling cyan tear pools + wobbly 'o'!)
        fc.draw_blush_oval(cell, pal, 38, 196, rx=30, ry=15, alpha=190)
        fc.draw_blush_oval(cell, pal, 218, 196, rx=30, ry=15, alpha=190)
        draw_bean_eye(cell, pal, lx, ey + 2, rx=26, ry=68, lid_top_frac=0.14, lid_slope=-10.0, glowing=True)
        draw_bean_eye(cell, pal, rx_c, ey + 2, rx=26, ry=68, lid_top_frac=0.14, lid_slope=+10.0, glowing=True)
        for cx in (lx, rx_c):
            draw.ellipse([cx - 28, ey + 44, cx + 28, ey + 74], fill=pal["tear_pool"])
            draw.ellipse([cx - 18, ey + 50, cx + 18, ey + 66], fill=pal["tear_gl"])
        draw.ellipse([108, 196, 148, 224], fill=mln)
        draw.ellipse([114, 202, 142, 218], fill=minn)

    elif idx == 11:
        # 11: Dizzy (bold tall '@' spiral eyes on transparent skin + wavy mouth, browless!)
        fc.draw_blush_oval(cell, pal, 40, 196, rx=26, ry=13, alpha=155)
        fc.draw_blush_oval(cell, pal, 216, 196, rx=26, ry=13, alpha=155)
        for cx in (lx, rx_c):
            pts = []
            for k in range(44):
                t = k / 43.0
                ang = t * math.pi * 4.4
                pts.append((cx + math.cos(ang) * (5.0 + 30.0 * t), ey + math.sin(ang) * (7.0 + 42.0 * t)))
            fc.draw_thick_curve(draw, pts, 9.5, ink)
        fc.draw_tapered_curve(draw, fc.quad_bezier((104, 206), (116, 194), (128, 206), n=10), 6.5, 9.0, 7.5, mln)
        fc.draw_tapered_curve(draw, fc.quad_bezier((128, 206), (140, 218), (152, 206), n=10), 7.5, 9.0, 6.5, mln)

    elif idx == 12:
        # 12: DefeatKO (bold tall 'X X' eyes on transparent skin, browless!)
        for cx in (lx, rx_c):
            fc.draw_thick_curve(draw, [(cx - 26, ey - 36), (cx + 26, ey + 36)], 14.5, ink)
            fc.draw_thick_curve(draw, [(cx + 26, ey - 36), (cx - 26, ey + 36)], 14.5, ink)
        fc.draw_tapered_curve(draw, fc.quad_bezier((108, 210), (128, 196), (148, 210), n=14), 7.5, 10.0, 7.5, mln)

    elif idx == 13:
        # 13: ShyBlush (extra big rosy blushes with hatches + bashful tall bean eyes + sweet 'w' mouth, browless!)
        fc.draw_blush_oval(cell, pal, 38, 192, rx=38, ry=18, alpha=225, hatches=True)
        fc.draw_blush_oval(cell, pal, 218, 192, rx=38, ry=18, alpha=225, hatches=True)
        draw_bean_eye(cell, pal, lx + 4, ey + 2, rx=25, ry=68)
        draw_bean_eye(cell, pal, rx_c - 4, ey + 2, rx=25, ry=68)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=202, half_w=18, depth=12, stroke=6.4)

    elif idx == 14:
        # 14: Starry (tall sparkling mint+gold 4-pt star eyes on transparent skin + joyful D mouth, browless!)
        fc.draw_blush_oval(cell, pal, 38, 194, rx=32, ry=16, alpha=195, hatches=True)
        fc.draw_blush_oval(cell, pal, 218, 194, rx=32, ry=16, alpha=195, hatches=True)
        for cx in (lx, rx_c):
            fc.draw_stretched_star(draw, cx, ey, rx_out=36, ry_out=56, rx_in=13, ry_in=20, points=4, fill_col=ink)
            fc.draw_stretched_star(draw, cx, ey, rx_out=28, ry_out=45, rx_in=9, ry_in=15, points=4, fill_col=pal["gold_star"])
            fc.draw_stretched_star(draw, cx, ey, rx_out=15, ry_out=24, rx_in=5, ry_in=8, points=4, fill_col=pal["mint_glow"])
        draw_big_d_mouth(draw, pal, cx=128, cy=192, half_w=24, height=30)

    elif idx == 15:
        # 15: Blank (classic deadpan tall dot-dot eyes + flat tiny line, browless!)
        fc.draw_blush_oval(cell, pal, 40, 196, rx=24, ry=12, alpha=135)
        fc.draw_blush_oval(cell, pal, 216, 196, rx=24, ry=12, alpha=135)
        for cx in (lx, rx_c):
            draw.ellipse([cx - 15, ey - 24, cx + 15, ey + 24], fill=ink)
        fc.draw_thick_curve(draw, [(114, 206), (142, 206)], 7.5, mln)

    return cell


def render_xiaokioi_unique(idx, pal):
    """8 Signature Browless XiaoKioi Unique Expressions (16..23) tailored to her GIF, BW sticker & guitar art!"""
    cell = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    draw = ImageDraw.Draw(cell)
    ink = pal["ink"]
    mln = pal["mouth_ln"]
    lx, rx_c, ey = 62, 194, 122

    if idx == 0:
        # 16: DeadpanStare (呆滞盯: official GIF! Flat lidded bright-mint eyes + tiny flat line, browless!)
        fc.draw_blush_oval(cell, pal, 40, 198, rx=26, ry=12, alpha=145)
        fc.draw_blush_oval(cell, pal, 216, 198, rx=26, ry=12, alpha=145)
        draw_bean_eye(cell, pal, lx, ey + 6, rx=28, ry=64, lid_top_frac=0.46, glowing=True)
        draw_bean_eye(cell, pal, rx_c, ey + 6, rx=28, ry=64, lid_top_frac=0.46, glowing=True)
        fc.draw_thick_curve(draw, [(112, 206), (144, 206)], 7.5, mln)

    elif idx == 1:
        # 17: MilkJoy (喝奶开心: official BW sticker! Bold '><' + huge joyful D mouth + big pink blush, browless!)
        fc.draw_blush_oval(cell, pal, 38, 194, rx=36, ry=18, alpha=215, hatches=True)
        fc.draw_blush_oval(cell, pal, 218, 194, rx=36, ry=18, alpha=215, hatches=True)
        draw_chevron_eyes(draw, pal, lx, rx_c, ey + 4, w=34, h=30, stroke=15.5)
        draw_big_d_mouth(draw, pal, cx=128, cy=188, half_w=28, height=34)

    elif idx == 2:
        # 18: GhostBoo (幽灵吓人 / 吉他猫嘴: official bass-guitar reference face! Extra-tall bean eyes + adorable 'w'!)
        fc.draw_blush_oval(cell, pal, 38, 194, rx=32, ry=16, alpha=195)
        fc.draw_blush_oval(cell, pal, 218, 194, rx=32, ry=16, alpha=195)
        draw_bean_eye(cell, pal, lx, ey, rx=26, ry=74, glowing=True)
        draw_bean_eye(cell, pal, rx_c, ey, rx=26, ry=74, glowing=True)
        fc.draw_cat_w_mouth(draw, pal, cx=128, cy=200, half_w=24, depth=15, stroke=7.2)

    elif idx == 3:
        # 19: StarryBean (豆豆星星眼: tall glowing emerald-mint 4-pt stars + ecstatic D mouth, browless!)
        fc.draw_blush_oval(cell, pal, 38, 194, rx=34, ry=17, alpha=200, hatches=True)
        fc.draw_blush_oval(cell, pal, 218, 194, rx=34, ry=17, alpha=200, hatches=True)
        for cx in (lx, rx_c):
            fc.draw_stretched_star(draw, cx, ey, rx_out=36, ry_out=56, rx_in=13, ry_in=20, points=4, fill_col=ink)
            fc.draw_stretched_star(draw, cx, ey, rx_out=27, ry_out=44, rx_in=9, ry_in=14, points=4, fill_col=pal["mint_top"])
            fc.draw_stretched_star(draw, cx, ey, rx_out=15, ry_out=24, rx_in=5, ry_in=8, points=4, fill_col=pal["mint_glow"])
        draw_big_d_mouth(draw, pal, cx=128, cy=192, half_w=25, height=30)

    elif idx == 4:
        # 20: SleepyBean (迷糊豆豆: super cozy droopy bean eyes + tiny 'o' sleepy mouth, browless!)
        fc.draw_blush_oval(cell, pal, 40, 196, rx=30, ry=15, alpha=170)
        fc.draw_blush_oval(cell, pal, 216, 196, rx=30, ry=15, alpha=170)
        draw_bean_eye(cell, pal, lx, ey + 10, rx=26, ry=62, lid_top_frac=0.52)
        draw_bean_eye(cell, pal, rx_c, ey + 10, rx=26, ry=62, lid_top_frac=0.52)
        draw.ellipse([116, 198, 140, 222], fill=mln)
        draw.ellipse([121, 203, 135, 217], fill=pal["mouth_in"])

    elif idx == 5:
        # 21: PoutyBean (鼓腮奶凶: browless steep-lid cute bean eyes + extra puffy pink cheeks + grumpy cute '3' pout!)
        fc.draw_blush_oval(cell, pal, 36, 192, rx=38, ry=19, alpha=215)
        fc.draw_blush_oval(cell, pal, 220, 192, rx=38, ry=19, alpha=215)
        draw_bean_eye(cell, pal, lx, ey + 4, rx=26, ry=66, lid_top_frac=0.22, lid_slope=+16.0)
        draw_bean_eye(cell, pal, rx_c, ey + 4, rx=26, ry=66, lid_top_frac=0.22, lid_slope=-16.0)
        fc.draw_tapered_curve(draw, fc.quad_bezier((112, 194), (140, 198), (118, 210), n=12), 7.5, 10.5, 7.5, mln)
        fc.draw_tapered_curve(draw, fc.quad_bezier((118, 210), (142, 218), (112, 228), n=12), 7.5, 10.5, 7.5, mln)

    elif idx == 6:
        # 22: WinkBean (萌萌眨眼: extra-tall left bean eye + cute '<' wink + happy D mouth, browless!)
        fc.draw_blush_oval(cell, pal, 38, 194, rx=32, ry=16, alpha=190, hatches=True)
        fc.draw_blush_oval(cell, pal, 218, 194, rx=32, ry=16, alpha=190, hatches=True)
        draw_bean_eye(cell, pal, lx, ey, rx=26, ry=72)
        fc.draw_thick_curve(draw, [(rx_c + 32, ey - 26), (rx_c - 22, ey + 2)], 15.0, ink)
        fc.draw_thick_curve(draw, [(rx_c - 22, ey + 2), (rx_c + 32, ey + 30)], 15.0, ink)
        draw_big_d_mouth(draw, pal, cx=128, cy=192, half_w=22, height=28)

    elif idx == 7:
        # 23: PinkHeartBean (经典粉红爱心眼: instant-read vibrant strawberry-pink hearts + big D mouth, browless!)
        fc.draw_blush_oval(cell, pal, 38, 194, rx=34, ry=17, alpha=205, hatches=True)
        fc.draw_blush_oval(cell, pal, 218, 194, rx=34, ry=17, alpha=205, hatches=True)
        pink_out = (252, 78, 142, 255)
        pink_in = (255, 176, 210, 255)
        for cx in (lx, rx_c):
            draw_heart_sym(draw, cx, ey, 44, fill_col=pink_out, outline_col=ink)
            draw_heart_sym(draw, cx, ey + 2, 23, fill_col=pink_in)
        draw_big_d_mouth(draw, pal, cx=128, cy=192, half_w=25, height=30)

    return cell


def main():
    root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    char_dir = os.path.join(root, "UnityProject", "Assets", "_Project", "Art", "Models", "Characters", "XiaoKioi")
    parser = argparse.ArgumentParser()
    parser.add_argument("--out-common", default=os.path.join(char_dir, "Tex_Face_XiaoKioi_Common_Sheet.png"))
    parser.add_argument("--out-unique", default=os.path.join(char_dir, "Tex_Face_XiaoKioi_Unique_Sheet.png"))
    parser.add_argument("--preview-dir", default=os.path.join(root, "Temp", "FacePreviews"))
    args = parser.parse_args()

    cell_size = 64
    master_common = Image.new("RGBA", (256 * 4, 256 * 4), (0, 0, 0, 0))
    for idx in range(16):
        master_common.paste(render_xiaokioi_common(idx, XIAOKIOI_PAL), ((idx % 4) * 256, (idx // 4) * 256))
    atlas_common = fc.downsample_clean(master_common, cell_size * 4, cell_size * 4)
    os.makedirs(os.path.dirname(os.path.abspath(args.out_common)), exist_ok=True)
    atlas_common.save(args.out_common, "PNG", optimize=True)
    fc.save_preview_grid(
        atlas_common, os.path.join(args.preview_dir, "XiaoKioi_Common_Preview.png"),
        XIAOKIOI_PAL["skin_bg"], fc.COMMON_NAMES, 4, 4,
        "XiaoKioi Tall-Bean Browless Common 16-Expression Atlas (256x256, 4x4)"
    )

    master_unique = Image.new("RGBA", (256 * 4, 256 * 2), (0, 0, 0, 0))
    for idx in range(8):
        master_unique.paste(render_xiaokioi_unique(idx, XIAOKIOI_PAL), ((idx % 4) * 256, (idx // 4) * 256))
    atlas_unique = fc.downsample_clean(master_unique, cell_size * 4, cell_size * 2)
    os.makedirs(os.path.dirname(os.path.abspath(args.out_unique)), exist_ok=True)
    atlas_unique.save(args.out_unique, "PNG", optimize=True)
    fc.save_preview_grid(
        atlas_unique, os.path.join(args.preview_dir, "XiaoKioi_Unique_Preview.png"),
        XIAOKIOI_PAL["skin_bg"], UNIQUE_NAMES, 4, 2,
        "XiaoKioi Tall-Bean Browless Unique 8-Expression Atlas (256x128, 4x2)"
    )

    print(f"DUAL_FACE_OK [XiaoKioi] -> Common: {args.out_common} ({os.path.getsize(args.out_common)} B) | Unique: {args.out_unique} ({os.path.getsize(args.out_unique)} B)")


if __name__ == "__main__":
    main()
