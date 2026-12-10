#!/usr/bin/env python3
"""
Generates crisp 12 FPS Pixel-Art Overhead Emotion Bubble & Combat/Action VFX Sprite Atlases
for Chu2uDungeon (compatible with Chu2u/PixelSpriteStripUnlit _Cols x _Rows):
  1. Tex_EmotionBubbles_Sheet.png (384x512, 6 cols x 8 rows, 64x64/cell):
       Row 0: Zzz
       Row 1: DizzyStars
       Row 2: SweatDrop
       Row 3: Exclamation
       Row 4: Heart
       Row 5: LevelUpSparkle
       Row 6: AngerVein
       Row 7: MusicNote
  2. Tex_Vfx_Slash_Strip.png (384x64, 6 cols x 1 row, 64x64/cell)
  3. Tex_Vfx_Action_Strip.png (384x192, 6 cols x 3 rows, 64x64/cell):
       Row 0: LandingDust
       Row 1: HitSpark
       Row 2: CastAura (legacy/fallback)
  4. Tex_Vfx_GroundMagic_Strip.png (480x240, 6 cols x 3 rows, 80x80/cell, horizontal y=0.03m):
       Row 0: LevelUp Golden Magic Circle (rotating pixel runes & 8-pt star)
       Row 1: SkillCast AllyBuffBlue (expanding outward concentric pulse rings)
       Row 2: SkillCast EnemyAttackRed (expanding outward concentric crimson pulse rings)
  5. Tex_Vfx_AuraCylinder_Strip.png (864x216, 6 cols x 3 rows, 144x72/cell, 3D surrounding cylinder):
       Row 0: LevelUp Rising Golden Gradient Light Pillars
       Row 1: SkillCast AllyBuffBlue Encircling Rising Flame/Mana Ring
       Row 2: SkillCast EnemyAttackRed Encircling Rising Flame Ring
"""

import argparse
import math
import os
import numpy as np
from PIL import Image, ImageDraw
import face_atlas_common as fc

INK = (34, 24, 48, 255)


def draw_star_outlined(draw, cx, cy, r_out, r_in, points, fill_col, outline_w=10):
    poly_out = []
    poly_in = []
    for k in range(points * 2):
        ang = -math.pi * 0.5 + k * math.pi / points
        ro = (r_out + outline_w) if k % 2 == 0 else (r_in + outline_w * 0.75)
        ri = r_out if k % 2 == 0 else r_in
        poly_out.append((cx + math.cos(ang) * ro, cy + math.sin(ang) * ro))
        poly_in.append((cx + math.cos(ang) * ri, cy + math.sin(ang) * ri))
    draw.polygon(poly_out, fill=INK)
    draw.polygon(poly_in, fill=fill_col)


def draw_z_glyph(draw, x, y, size, fill_col):
    w = size
    h = size * 1.15
    pts = [(x - w * 0.5, y - h * 0.5), (x + w * 0.5, y - h * 0.5), (x - w * 0.5, y + h * 0.5), (x + w * 0.5, y + h * 0.5)]
    stroke = max(10.0, size * 0.28)
    fc.draw_thick_curve(draw, pts, stroke + 12.0, INK)
    fc.draw_thick_curve(draw, pts, stroke, fill_col)


def draw_bubble_frame(row, col):
    cell = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    draw = ImageDraw.Draw(cell)
    u = col / 5.0

    if row == 0:
        # Row 0: Zzz (rising diagonal Z's safely inside cell margins)
        specs = [
            (78, 186, 36, (186, 170, 255, 255)),
            (130, 140, 44, (164, 206, 255, 255)),
            (182, 92, 52, (218, 240, 255, 255)),
        ]
        for idx, (bx, by, sz, color) in enumerate(specs):
            phase = (col - idx) % 6
            if phase <= 4:
                lift = phase * 7.5
                draw_z_glyph(draw, bx + phase * 2.5, by - lift, sz, color)

    elif row == 1:
        # Row 1: DizzyStars (3 bold golden stars orbiting around a horizontal halo)
        for s in range(3):
            ang = (col / 6.0) * math.pi * 2.0 + s * (math.pi * 2.0 / 3.0)
            sx = 128 + math.cos(ang) * 68
            sy = 132 + math.sin(ang) * 24
            r_o = 34 + math.sin(ang) * 6
            draw_star_outlined(draw, sx, sy, r_o, r_o * 0.44, 5, (255, 232, 92, 255), outline_w=9)

    elif row == 2:
        # Row 2: SweatDrop (comic sweat drop popping and sliding down)
        cy = 78 + col * 19
        sc = 1.65 if col < 4 else (1.5 - (col - 3) * 0.2)
        cx = 128
        pts_out = [(cx, cy - 42 * sc), (cx - 26 * sc, cy + 10 * sc), (cx, cy + 38 * sc), (cx + 26 * sc, cy + 10 * sc)]
        draw.polygon(pts_out, fill=INK)
        draw.ellipse([cx - 26 * sc, cy - 4 * sc, cx + 26 * sc, cy + 40 * sc], fill=INK)
        pts_in = [(cx, cy - 30 * sc), (cx - 19 * sc, cy + 10 * sc), (cx, cy + 31 * sc), (cx + 19 * sc, cy + 10 * sc)]
        draw.polygon(pts_in, fill=(122, 224, 255, 255))
        draw.ellipse([cx - 19 * sc, cy + 0 * sc, cx + 19 * sc, cy + 33 * sc], fill=(122, 224, 255, 255))
        draw.ellipse([cx - 8 * sc, cy + 8 * sc, cx + 4 * sc, cy + 20 * sc], fill=(234, 252, 255, 255))

    elif row == 3:
        # Row 3: Exclamation (! bouncing punchy comic mark with shock rays)
        bounce = -18 if col == 0 else (-26 if col == 1 else (-12 if col == 2 else 0))
        sc = 1.15 if col <= 1 else 1.0
        cy = 134 + bounce
        # Bar
        fc.draw_tapered_curve(draw, [(128, cy - 76 * sc), (128, cy + 10 * sc)], 36 * sc, 32 * sc, 24 * sc, INK)
        fc.draw_tapered_curve(draw, [(128, cy - 72 * sc), (128, cy + 8 * sc)], 22 * sc, 18 * sc, 12 * sc, (255, 92, 108, 255))
        # Dot
        draw.ellipse([128 - 20 * sc, cy + 28 * sc, 128 + 20 * sc, cy + 68 * sc], fill=INK)
        draw.ellipse([128 - 13 * sc, cy + 35 * sc, 128 + 13 * sc, cy + 61 * sc], fill=(255, 220, 96, 255))
        if col <= 2:
            for ang_deg in (-35, 35, 145, 215):
                a = math.radians(ang_deg)
                r0, r1 = 68, 92 + col * 6
                fc.draw_thick_curve(draw, [(128 + math.cos(a) * r0, cy - 20 + math.sin(a) * r0), (128 + math.cos(a) * r1, cy - 20 + math.sin(a) * r1)], 10, (255, 228, 108, 255))

    elif row == 4:
        # Row 4: Heart (pulsing & floating pink heart)
        lift = col * 10
        pulse = 1.0 + 0.14 * math.sin(col * math.pi / 2.5)
        cy = 148 - lift
        sz = 86 * pulse
        # Outline heart
        r_out = (sz + 18) * 0.28
        draw.ellipse([128 - r_out * 1.85, cy - r_out * 1.15, 128 + r_out * 0.15, cy + r_out * 0.85], fill=INK)
        draw.ellipse([128 - r_out * 0.15, cy - r_out * 1.15, 128 + r_out * 1.85, cy + r_out * 0.85], fill=INK)
        draw.polygon([(128 - r_out * 1.75, cy + r_out * 0.05), (128 + r_out * 1.75, cy + r_out * 0.05), (128, cy + (sz + 18) * 0.62)], fill=INK)
        fc.draw_flat_heart(draw, 128, cy, sz, (255, 118, 168, 255))
        fc.draw_flat_heart(draw, 118, cy - 6, sz * 0.35, (255, 206, 228, 255))

    elif row == 5:
        # Row 5: LevelUpSparkle (ascending golden starburst + upward sparkle gems)
        lift = col * 12
        draw_star_outlined(draw, 128, 146 - lift, 48, 18, 4, (255, 232, 92, 255), outline_w=9)
        draw_star_outlined(draw, 68, 174 - (col * 14) % 70, 24, 9, 4, (164, 242, 255, 255), outline_w=7)
        draw_star_outlined(draw, 188, 158 - ((col + 2) * 14) % 70, 26, 10, 4, (255, 246, 172, 255), outline_w=7)

    elif row == 6:
        # Row 6: AngerVein (pulsing comic # cross-vein)
        sc = 1.0 + 0.16 * (1 if col % 2 == 0 else -0.5)
        cx, cy = 128, 128
        for sx in (-1, 1):
            for sy in (-1, 1):
                p0 = (cx + sx * 14 * sc, cy + sy * 62 * sc)
                p1 = (cx + sx * 14 * sc, cy + sy * 16 * sc)
                p2 = (cx + sx * 62 * sc, cy + sy * 14 * sc)
                fc.draw_thick_curve(draw, [p0, p1, p2], 26 * sc, INK)
                fc.draw_thick_curve(draw, [p0, p1, p2], 14 * sc, (255, 86, 104, 255))

    elif row == 7:
        # Row 7: MusicNote (bouncing twin eighth-notes ♪ ♫)
        bob = -14 if col % 2 == 0 else 8
        tilt = (col - 2.5) * 3.0
        cx, cy = 128, 134 + bob
        # Stems + top beam
        pts = [(cx - 30, cy + 28), (cx - 24, cy - 52 + tilt), (cx + 42, cy - 62 - tilt), (cx + 36, cy + 18)]
        fc.draw_thick_curve(draw, [pts[0], pts[1]], 22, INK)
        fc.draw_thick_curve(draw, [pts[1], pts[2]], 26, INK)
        fc.draw_thick_curve(draw, [pts[2], pts[3]], 22, INK)
        draw.ellipse([cx - 64, cy + 4, cx - 10, cy + 52], fill=INK)
        draw.ellipse([cx + 4, cy - 6, cx + 58, cy + 42], fill=INK)

        note_col = (126, 236, 166, 255) if col % 2 == 0 else (255, 224, 102, 255)
        fc.draw_thick_curve(draw, [pts[0], pts[1]], 11, note_col)
        fc.draw_thick_curve(draw, [pts[1], pts[2]], 14, note_col)
        fc.draw_thick_curve(draw, [pts[2], pts[3]], 11, note_col)
        draw.ellipse([cx - 56, cy + 11, cx - 18, cy + 45], fill=note_col)
        draw.ellipse([cx + 12, cy + 1, cx + 50, cy + 35], fill=note_col)

    return cell


def draw_slash_frame(col):
    cell = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    draw = ImageDraw.Draw(cell)
    # 6-frame forward-sweeping crescent slash aligned with non-billboarded Quad:
    # Quad top (+Y -> -90 deg in PIL) is directly in FRONT (+Z) of caster;
    # Quad right (0 deg in PIL) is caster's Right (+X, where ArmR initiates the forehand slash);
    # Quad left (-180 deg in PIL) is caster's Left (-X, where ArmR finishes follow-through).
    sweep_ranges = [
        (-10.0, -108.0),   # col 0: initiation on right-front
        (-20.0, -152.0),   # col 1: sweeping across dead-front
        (-40.0, -172.0),   # col 2: peak bright arc across front-left
        (-74.0, -178.0),   # col 3: follow-through cutting left
        (-112.0, -182.0),  # col 4: dissipating left tail
        (-138.0, -185.0),  # col 5: fading final tip
    ]
    start_deg, end_deg = sweep_ranges[min(col, len(sweep_ranges) - 1)]
    alpha_main = 250 if col < 4 else (220 if col == 4 else 175)
    pts_outer = []
    pts_inner = []
    cx, cy = 128.0, 148.0
    r_out = 114.0
    r_in = 54.0 + col * 8.0
    for k in range(31):
        u = k / 30.0
        ang = math.radians(start_deg + (end_deg - start_deg) * u)
        pts_outer.append((cx + math.cos(ang) * r_out, cy + math.sin(ang) * r_out))
    for k in range(30, -1, -1):
        u = k / 30.0
        ang = math.radians(start_deg + (end_deg - start_deg) * u)
        taper = math.sin(u * math.pi) ** 0.85
        rr = r_out - (r_out - r_in) * taper
        pts_inner.append((cx + math.cos(ang) * rr, cy + math.sin(ang) * rr))
    poly = pts_outer + pts_inner
    draw.polygon(poly, fill=(92, 214, 255, alpha_main), outline=(38, 62, 118, alpha_main))
    core_pts = pts_outer[7:28]
    if len(core_pts) >= 2:
        fc.draw_tapered_curve(draw, core_pts, 8, 26, 10, (255, 254, 238, alpha_main))
    if 1 <= col <= 4:
        tip = pts_outer[-3]
        draw_star_outlined(draw, tip[0], tip[1], 24 - col * 2, 9, 4, (255, 244, 138, alpha_main), outline_w=6)
    return cell


def draw_ground_magic_frame(row, col):
    """
    256x256 supersampled cell -> 80x80 ground-plane horizontal VFX:
      Row 0: LevelUp golden pixel magic circle (rotates & expands cleanly)
      Row 1: SkillCast AllyBuffBlue expanding concentric pulse rings (outward fade)
      Row 2: SkillCast EnemyAttackRed expanding concentric crimson pulse rings (outward fade)
    """
    cell = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    draw = ImageDraw.Draw(cell)
    cx, cy = 128.0, 128.0
    u = col / 5.0

    if row == 0:
        # LevelUp: Golden pixel magic circle (outer segmented rune ring + rotating 8-point star + inner ring)
        fade_in = min(1.0, (col + 1) / 1.5)
        fade_out = 1.0 if col < 4 else (0.85 if col == 4 else 0.62)
        alpha = int(245 * fade_in * fade_out)
        rot = col * math.radians(15.0)
        sc = 0.82 + 0.18 * math.sin(min(1.0, col / 3.0) * math.pi * 0.5)
        r_outer = 112.0 * sc
        r_mid = 88.0 * sc
        r_inner = 56.0 * sc

        gold_dark = (140, 82, 16, alpha)
        gold_main = (255, 214, 54, alpha)
        gold_hi = (255, 250, 198, alpha)

        # Outer segmented magic rune ring (bold & high-contrast so it pops on bright checkerboard floors!)
        draw.ellipse([cx - r_outer - 5, cy - r_outer - 5, cx + r_outer + 5, cy + r_outer + 5], outline=gold_dark, width=18)
        draw.ellipse([cx - r_outer, cy - r_outer, cx + r_outer, cy + r_outer], outline=gold_main, width=11)
        draw.ellipse([cx - r_mid, cy - r_mid, cx + r_mid, cy + r_mid], outline=gold_hi, width=7)

        # 8 rune ticks around perimeter
        for k in range(8):
            a = rot + k * (math.pi * 0.25)
            p0 = (cx + math.cos(a) * (r_mid + 2), cy + math.sin(a) * (r_mid + 2))
            p1 = (cx + math.cos(a) * (r_outer - 1), cy + math.sin(a) * (r_outer - 1))
            fc.draw_thick_curve(draw, [p0, p1], 11.0, gold_hi)

        # Dual overlapping rotated squares forming crisp 8-point magic star
        for sq_off in (0.0, math.pi * 0.25):
            pts = []
            for k in range(4):
                a = rot + sq_off + k * (math.pi * 0.5)
                pts.append((cx + math.cos(a) * r_mid, cy + math.sin(a) * r_mid))
            pts.append(pts[0])
            fc.draw_thick_curve(draw, pts, 13.0, gold_dark)
            fc.draw_thick_curve(draw, pts, 8.0, gold_main)

        draw.ellipse([cx - r_inner, cy - r_inner, cx + r_inner, cy + r_inner], outline=gold_dark, width=12)
        draw.ellipse([cx - r_inner, cy - r_inner, cx + r_inner, cy + r_inner], outline=gold_hi, width=7)

    else:
        # Row 1 (Ally Blue) & Row 2 (Enemy Red): Concentric rings expanding outward from center and fading out!
        is_red = (row == 2)
        if is_red:
            c_dark = (148, 22, 42)
            c_mid = (255, 74, 86)
            c_hi = (255, 232, 168)
        else:
            c_dark = (24, 68, 168)
            c_mid = (66, 194, 255)
            c_hi = (224, 252, 255)

        # Continuous outward-expanding concentric rings from col 0 -> col 5 (wave 1: 0..5, wave 2: 2..5)
        waves = [
            (col / 5.0, 1.0),
            ((col - 1.5) / 4.0, 0.85) if col >= 2 else (None, 0.0),
        ]
        for p, strength in waves:
            if p is None or p < 0.0 or p > 1.0:
                continue
            rad = 24.0 + p * 92.0
            a = int(245 * strength * (1.0 - 0.72 * (p ** 1.35)) * (0.45 + 0.55 * min(1.0, p * 4.0)))
            if a < 28:
                continue
            w_dark = max(12, int(22 - p * 7))
            w_mid = max(7, int(15 - p * 4))
            draw.ellipse([cx - rad - 2, cy - rad - 2, cx + rad + 2, cy + rad + 2], outline=c_dark + (a,), width=w_dark)
            draw.ellipse([cx - rad, cy - rad, cx + rad, cy + rad], outline=c_mid + (a,), width=w_mid)
            if p < 0.80:
                draw.ellipse([cx - rad + 2, cy - rad + 2, cx + rad - 2, cy + rad - 2], outline=c_hi + (int(a * 0.95),), width=max(4, w_mid // 2))

        # Inner pulsing anchor ring
        inner_r = 28.0 + 8.0 * math.sin(u * math.pi)
        a_in = int(220 * (1.0 - 0.30 * u))
        draw.ellipse([cx - inner_r, cy - inner_r, cx + inner_r, cy + inner_r], outline=c_hi + (a_in,), width=6)

    return cell


def draw_aura_cylinder_frame(row, col):
    """
    512x256 supersampled cell -> 144x72 cylindrical wrap VFX (v=0 is floor, v=1 is top):
      Row 0: LevelUp rising golden vertical gradient light pillars (6 distinct beams rising & fading upward)
      Row 1: SkillCast AllyBuffBlue encircling rising pixel flames/mana wisps
      Row 2: SkillCast EnemyAttackRed encircling rising pixel flames
    """
    W, H = 512, 256
    cell = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    draw = ImageDraw.Draw(cell)
    u = col / 5.0

    if row == 0:
        # 6 slender golden vertical light pillars rising from floor (y=256) toward sky (y=0) with clean gradient fade!
        # PIL y=256 is bottom (floor), y=0 is top!
        beam_specs = [
            (42,  26, 0.00),
            (128, 34, 0.12),
            (214, 24, 0.05),
            (298, 32, 0.16),
            (384, 28, 0.08),
            (468, 30, 0.14),
        ]
        for bx, bw, delay in beam_specs:
            p = max(0.0, min(1.0, (u - delay * 0.5) / (1.0 - delay * 0.35)))
            y_bot = H - int(p * 86.0)
            y_top = max(8, H - int(96.0 + p * 158.0))
            span = max(12, y_bot - y_top)
            n_slices = 18
            for s in range(n_slices):
                t0 = s / float(n_slices)
                t1 = (s + 1) / float(n_slices)
                sy0 = y_bot - t1 * span
                sy1 = y_bot - t0 * span
                # Bell-shaped vertical gradient: brightest near lower-mid of rising beam, smooth fade at top & bottom!
                grad = math.sin(t0 * math.pi) ** 0.75
                life_fade = 1.0 if col < 4 else (0.86 if col == 4 else 0.68)
                a = int(225 * grad * life_fade)
                if a < 18:
                    continue
                taper_w = bw * (0.65 + 0.35 * math.sin(t0 * math.pi))
                # Outer warm gold glow + bright white-gold center streak
                draw.rectangle([bx - taper_w * 0.5, sy0, bx + taper_w * 0.5, sy1 + 1], fill=(255, 206, 52, a))
                draw.rectangle([bx - taper_w * 0.22, sy0, bx + taper_w * 0.22, sy1 + 1], fill=(255, 250, 204, min(255, int(a * 1.15))))
            # Ascending sparkle motes flanking each beam
            spark_y = max(16, y_top + 18 - col * 8)
            spark_a = int(235 * (1.0 - 0.45 * u))
            fc.draw_flat_star(draw, bx + (18 if col % 2 == 0 else -18), spark_y, 11, 4, 4, (255, 248, 178, spark_a))

    else:
        # Encircling ring of 8 rising pixel flames/mana wisps around caster's lower body (y=115..252 in PIL -> bottom 55%!)
        is_red = (row == 2)
        if is_red:
            c_edge = (144, 24, 38)
            c_body = (255, 76, 58)
            c_core = (255, 236, 138)
        else:
            c_edge = (24, 62, 162)
            c_body = (58, 188, 255)
            c_core = (220, 252, 255)

        n_flames = 8
        for f_idx in range(n_flames):
            bx = int((f_idx + 0.5) * (W / float(n_flames)))
            phase = (u + f_idx * 0.37) % 1.0
            flame_h = 84.0 + 52.0 * math.sin(phase * math.pi)
            sway = math.sin(phase * math.pi * 2.0 + f_idx) * 10.0
            lift = col * 10.0 + (f_idx % 2) * 8.0
            y_base = H - 8 - lift * 0.45
            y_tip = max(56.0, y_base - flame_h)
            life_a = int(245 * (1.0 if col < 4 else (0.78 if col == 4 else 0.50)))
            hw = 22.0 + 5.0 * math.sin(phase * math.pi)

            # Crisp stylized pixel flame tongue (outer dark edge -> vivid flame body -> hot inner core)
            pts_out = [
                (bx - hw * 0.85, y_base),
                (bx - hw * 1.05, y_base - flame_h * 0.35),
                (bx + sway - hw * 0.42, y_base - flame_h * 0.72),
                (bx + sway * 1.25, y_tip),
                (bx + sway + hw * 0.45, y_base - flame_h * 0.68),
                (bx + hw * 1.05, y_base - flame_h * 0.32),
                (bx + hw * 0.85, y_base),
            ]
            draw.polygon(pts_out, fill=c_edge + (life_a,))

            pts_mid = [
                (bx - hw * 0.58, y_base - 4),
                (bx - hw * 0.72, y_base - flame_h * 0.35),
                (bx + sway * 0.85 - hw * 0.25, y_base - flame_h * 0.68),
                (bx + sway * 1.15, y_tip + 14),
                (bx + sway * 0.85 + hw * 0.28, y_base - flame_h * 0.64),
                (bx + hw * 0.72, y_base - flame_h * 0.32),
                (bx + hw * 0.58, y_base - 4),
            ]
            draw.polygon(pts_mid, fill=c_body + (life_a,))

            pts_in = [
                (bx - hw * 0.30, y_base - 8),
                (bx - hw * 0.36, y_base - flame_h * 0.32),
                (bx + sway * 0.75, y_tip + 34),
                (bx + hw * 0.36, y_base - flame_h * 0.30),
                (bx + hw * 0.30, y_base - 8),
            ]
            draw.polygon(pts_in, fill=c_core + (min(255, int(life_a * 1.05)),))

            # Rising ember / mana spark above flame tip
            ember_y = max(36.0, y_tip - 14.0 - (col * 12.0) % 44.0)
            ember_a = int(life_a * 0.85)
            draw.ellipse([bx + sway - 5, ember_y - 5, bx + sway + 5, ember_y + 5], fill=c_core + (ember_a,))

    return cell


def build_rect_strip_sheet(cols, rows, cell_w_hi, cell_h_hi, cell_fn, out_path, out_cell_w, out_cell_h, preview_path=None, title=""):
    master = Image.new("RGBA", (cols * cell_w_hi, rows * cell_h_hi), (0, 0, 0, 0))
    for r in range(rows):
        for c in range(cols):
            master.paste(cell_fn(r, c), (c * cell_w_hi, r * cell_h_hi))
    atlas = fc.downsample_clean(master, cols * out_cell_w, rows * out_cell_h)
    os.makedirs(os.path.dirname(os.path.abspath(out_path)), exist_ok=True)
    atlas.save(out_path, "PNG", optimize=True)
    if preview_path:
        up = atlas.resize((cols * out_cell_w * 2, rows * out_cell_h * 2), Image.NEAREST)
        bg = Image.new("RGBA", (up.width, up.height + 36), (44, 48, 56, 255))
        bg.alpha_composite(up, (0, 36))
        dr = ImageDraw.Draw(bg)
        dr.text((10, 10), title, fill=(240, 245, 230, 255))
        bg.convert("RGB").save(preview_path, "PNG")
    print(f"VFX_ATLAS_OK -> {out_path} ({os.path.getsize(out_path)} B, {cols*out_cell_w}x{rows*out_cell_h})")


def draw_action_vfx_frame(row, col):
    cell = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    draw = ImageDraw.Draw(cell)

    if row == 0:
        # Row 0: LandingDust (crisp cream-white dust puffs expanding outward and shrinking cleanly)
        spread = 22 + col * 16
        r = max(10, 36 - col * 5)
        alpha = 245 if col < 4 else (210 if col == 4 else 160)
        for side in (-1, 1):
            bx = 128 + side * spread
            by = 190 - col * 7
            draw.ellipse([bx - r - 6, by - r - 6, bx + r + 6, by + r + 6], fill=(56, 52, 70, alpha))
            draw.ellipse([bx - r, by - r, bx + r, by + r], fill=(252, 250, 240, alpha))
            draw.ellipse([bx - side * 20 - r * 0.65 - 5, by + 6 - r * 0.65 - 5, bx - side * 20 + r * 0.65 + 5, by + 6 + r * 0.65 + 5], fill=(56, 52, 70, alpha))
            draw.ellipse([bx - side * 20 - r * 0.65, by + 6 - r * 0.65, bx - side * 20 + r * 0.65, by + 6 + r * 0.65], fill=(238, 240, 230, alpha))

    elif row == 1:
        # Row 1: HitSpark (vivid amber-white comic impact burst!)
        r_out = 58 + col * 12
        r_in = 18 + col * 2
        alpha = 255 if col < 4 else (215 if col == 4 else 160)
        draw_star_outlined(draw, 128, 128, r_out, r_in, 8, (255, 194, 84, alpha), outline_w=8)
        fc.draw_flat_star(draw, 128, 128, r_out * 0.65, r_in * 0.65, 4, (255, 252, 226, alpha))

    elif row == 2:
        # Row 2: CastAura / LevelUp burst (glowing cyan-gold diamond/ring rays)
        alpha = 250 if col < 4 else (210 if col == 4 else 155)
        rad = 42 + col * 12
        draw.ellipse([128 - rad - 8, 128 - rad - 8, 128 + rad + 8, 128 + rad + 8], outline=INK, width=16)
        draw.ellipse([128 - rad, 128 - rad, 128 + rad, 128 + rad], outline=(136, 236, 255, alpha), width=10)
        draw_star_outlined(draw, 128, 128, 56 - col * 4, 20, 4, (255, 242, 134, alpha), outline_w=7)

    return cell


def build_strip_sheet(cols, rows, cell_fn, out_path, preview_path=None, cell_size=64, title=""):
    master = Image.new("RGBA", (cols * 256, rows * 256), (0, 0, 0, 0))
    for r in range(rows):
        for c in range(cols):
            master.paste(cell_fn(r, c), (c * 256, r * 256))
    atlas = fc.downsample_clean(master, cols * cell_size, rows * cell_size)
    os.makedirs(os.path.dirname(os.path.abspath(out_path)), exist_ok=True)
    atlas.save(out_path, "PNG", optimize=True)
    if preview_path:
        up = atlas.resize((cols * 128, rows * 128), Image.NEAREST)
        bg = Image.new("RGBA", (cols * 128, rows * 128 + 36), (48, 52, 58, 255))
        bg.alpha_composite(up, (0, 36))
        dr = ImageDraw.Draw(bg)
        dr.text((10, 10), title, fill=(240, 245, 230, 255))
        for r in range(rows):
            for c in range(cols):
                dr.rectangle([c * 128, 36 + r * 128, (c + 1) * 128 - 1, 36 + (r + 1) * 128 - 1], outline=(90, 96, 110, 180))
        bg.convert("RGB").save(preview_path, "PNG")
    print(f"VFX_ATLAS_OK -> {out_path} ({os.path.getsize(out_path)} B, {cols*cell_size}x{rows*cell_size})")


def main():
    vfx_dir = os.path.join(
        os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
        "UnityProject", "Assets", "_Project", "Art", "Textures", "VFX"
    )
    parser = argparse.ArgumentParser()
    parser.add_argument("--out-dir", default=vfx_dir)
    parser.add_argument("--preview-dir", default=None)
    args = parser.parse_args()

    def prev(name):
        return os.path.join(args.preview_dir, name) if args.preview_dir else None

    build_strip_sheet(
        6, 8, draw_bubble_frame,
        os.path.join(args.out_dir, "Tex_EmotionBubbles_Sheet.png"),
        prev("Preview_EmotionBubbles.png"),
        64, "Emotion Bubbles (6x8 = Zzz/Dizzy/Sweat/!/Heart/LvUp/Anger/Music)"
    )
    build_strip_sheet(
        6, 1, lambda r, c: draw_slash_frame(c),
        os.path.join(args.out_dir, "Tex_Vfx_Slash_Strip.png"),
        prev("Preview_VfxSlash.png"),
        64, "Slash VFX Strip (6x1)"
    )
    build_strip_sheet(
        6, 3, draw_action_vfx_frame,
        os.path.join(args.out_dir, "Tex_Vfx_Action_Strip.png"),
        prev("Preview_VfxAction.png"),
        64, "Action VFX (Row0:Dust, Row1:Hit, Row2:CastAura)"
    )
    build_rect_strip_sheet(
        6, 3, 256, 256, draw_ground_magic_frame,
        os.path.join(args.out_dir, "Tex_Vfx_GroundMagic_Strip.png"),
        80, 80, prev("Preview_VfxGroundMagic.png"),
        "Ground Magic Strip (Row0:LevelUp Gold, Row1:AllyBlue Ring, Row2:EnemyRed Ring)"
    )
    build_rect_strip_sheet(
        6, 3, 512, 256, draw_aura_cylinder_frame,
        os.path.join(args.out_dir, "Tex_Vfx_AuraCylinder_Strip.png"),
        144, 72, prev("Preview_VfxAuraCylinder.png"),
        "Aura Cylinder Strip (Row0:LevelUp Pillars, Row1:AllyBlue Flames, Row2:EnemyRed Flames)"
    )


if __name__ == "__main__":
    main()
