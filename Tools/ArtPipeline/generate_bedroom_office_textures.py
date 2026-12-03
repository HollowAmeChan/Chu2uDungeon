"""Build the original F0 bedroom and F1 office textures and their review board."""

from __future__ import annotations

import argparse
import random
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont

from cluster_stipple_pixelizer import build_rich_hue_ramp, cluster_stipple_pixelize, hex_rgb


SIZE = 128
ROOT = Path(__file__).resolve().parents[2]
OUTPUT = ROOT / "UnityProject/Assets/_Project/Art/Textures/Biomes/F0_F1"
PREVIEW = (
    Path.home() / ".gemini/antigravity/brain/b4967ebc-ccec-427a-81dc-cbcf1d3a6ad4"
    / "cluster_stipple_v2_preview.png"
)
Y, X = np.indices((SIZE, SIZE))


def ramp(stops):
    return build_rich_hue_ramp(stops.split())


def palette(*ramps, accents=""):
    return list(dict.fromkeys([color for band in ramps for color in band]
                              + [hex_rgb(value) for value in accents.split()]))


PLUM = ramp("513844 694650 82545b 9a665e af7962")
HONEY = ramp("805441 9f6747 bd8555 d5a36d eac487")
CREAM_WOOD = ramp("ac7951 c49360 d5a773 e9c28b fadba6")
PAPER = ramp("aa998f c3b1a2 d6c6b4 e7dac6 f7ecd7")
STONE = ramp("969ba2 a9acaf bcbdb9 ceccc3 ddd9cc")
COOL_STONE = ramp("7d8996 98a2a9 afb8b9 c3ccc9 d7dcd3")
AGGREGATE = ramp("9b9187 b3a797 c5b9a6 d8ccba e9dfca")
CARPET_BLUE = ramp("4b5b70 54677a 5e7082 6a7c8c 788892")
CARPET_SLATE = ramp("4c5767 566474 61717d 707e88 7e8a8e")
OFFICE_PANEL = ramp("a6b1bf b9c4ce c9d2d9 d8dfe0 e9eae5")
OFFICE_TRIM = ramp("344357 445467 556477 6a7985 84929b")
LIME = ramp("728553 929d5d b1b86e cbd18a e1e2a5")
LINEN = ramp("b49e91 cdb9a3 e0ceb1 eee0c4 f9efda")
SKY = ramp("6f9ab3 87b1c8 a6cddd c7e2e6 ebf2e5")
GOLD = ramp("cf995f dca767 e6b772 f1c885 f9dda0")
SUN = ramp("dcaa6c e8bb78 f2cb89 f7da9c ffeaba")
CORK = ramp("805649 9d7058 b68767 ca9e79 dab187")
INK = ramp("43495c 565b70 66738a 8390a2 a1a9af")
NOTICE = ramp("b79f87 ccb9a2 dfccb1 ece0c8 faf0da")


def noise(cells_x, cells_y, seed):
    """Sample a periodic, smoothly interpolated random field at native pixel size."""
    rng = random.Random(seed)
    cells = np.array([rng.random() for _ in range(cells_x * cells_y)]).reshape(cells_y, cells_x)
    gx, gy = X * cells_x / SIZE, Y * cells_y / SIZE
    ix, iy = gx.astype(int), gy.astype(int)
    fx, fy = gx - ix, gy - iy
    fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
    next_x, next_y = (ix + 1) % cells_x, (iy + 1) % cells_y
    a = cells[iy, ix] * (1 - fx) + cells[iy, next_x] * fx
    b = cells[next_y, ix] * (1 - fx) + cells[next_y, next_x] * fx
    return a * (1 - fy) + b * fy


def tones(colors, field):
    positions = np.clip(field, 0, 1) * (len(colors) - 1)
    low = positions.astype(int)
    fraction = (positions - low)[..., None]
    rgb = np.asarray(colors)
    return rgb[low] * (1 - fraction) + rgb[np.minimum(low + 1, len(colors) - 1)] * fraction


def byte(values):
    return np.rint(np.clip(values, 0, 255)).astype(np.uint8)


def image_from(rgb, alpha=255):
    return Image.fromarray(byte(np.dstack((rgb, np.broadcast_to(alpha, X.shape)))))


def mask_from(locked):
    return Image.fromarray(locked.astype(np.uint8) * 255)


def wrap_distance(coord, center):
    return np.abs((coord - center + SIZE // 2) % SIZE - SIZE // 2)


def wood_floor():
    seams = (0, 15, 31, 47, 64, 80, 96, 113, SIZE)
    joins = ((11, 82), (45, 112), (4, 66), (27, 96), (57, 121), (17, 76), (37, 103), (0, 62))
    glow = noise(3, 3, 114) - 0.5
    grain = noise(6, 42, 115) - 0.5
    warp = noise(3, 8, 119) - 0.5
    grain += 0.31 * np.sin(2 * np.pi * (Y / 4 + 0.63 * warp + 0.11 * np.sin(X * np.pi / 32)))
    for cx, cy in ((33, 22), (92, 73), (61, 105)):
        radius = np.hypot(wrap_distance(X, cx) / 3.2, wrap_distance(Y, cy))
        grain -= 0.56 * np.exp(-radius / 3.5) * (0.45 + 0.55 * np.cos(radius * 2.2))

    rgb = np.zeros((*X.shape, 3))
    locked = np.zeros(X.shape, dtype=bool)
    for row, (top, bottom) in enumerate(zip(seams, seams[1:])):
        for plank, (start, end) in enumerate(zip(joins[row], (*joins[row][1:], joins[row][0] + SIZE))):
            dx = (X - start) % SIZE
            local = (Y >= top) & (Y < bottom) & (dx < end - start)
            shade = 0.53 + 0.32 * glow + 0.21 * grain + ((row * 5 + plank * 3) % 7 - 3) * 0.041
            wood = (HONEY, CREAM_WOOD, HONEY, PLUM)[(row * 3 + plank) % 4]
            if wood is PLUM:
                shade += 0.34
            elif wood is CREAM_WOOD:
                shade -= 0.10
            board = tones(wood, shade)
            seam = local & ((Y == top) | (dx == 0))
            bevel = local & ((Y == top + 1) | (dx == 1))
            shoulder = local & ((Y == bottom - 1) | (dx == end - start - 1))
            board[seam] = tones(PLUM, 0.59 + 0.24 * glow)[seam]
            board[bevel] = tones(wood, shade + 0.20)[bevel]
            board[shoulder] = tones(wood, shade - 0.18)[shoulder]
            rgb[local] = board[local]
            locked |= seam | bevel | shoulder
    return image_from(rgb), palette(PLUM, HONEY, CREAM_WOOD), mask_from(locked)


def bedroom_wall():
    fog = noise(4, 3, 130) - 0.5
    fibers = noise(44, 5, 131) - 0.5
    stripes = 0.042 * np.cos(X * np.pi / 4) + 0.025 * np.cos(X * np.pi / 16)
    wallpaper = tones(PAPER, 0.79 + 0.24 * fog + stripes + 0.07 * fibers
                      - 0.29 * np.exp(-np.abs(Y - 66) / 6) - 0.18 * np.exp(-Y / 6))
    panel_x = (X + 4) % 32
    p = (0.52 + 0.22 * fog + 0.09 * fibers + 0.07 * np.cos(panel_x * np.pi / 16)
         - 0.22 * np.exp(-np.abs(Y - 112) / 7))
    rgb = np.where((Y < 69)[..., None], wallpaper, tones(HONEY, p))
    lock = np.zeros(X.shape, dtype=bool)

    def band(top, bottom, colors, value):
        rows = (Y >= top) & (Y < bottom)
        rgb[rows] = tones(colors, value + 0.19 * fog)[rows]
        lock[rows] = True

    panel_shadow = (Y >= 74) & (Y < 111) & (panel_x <= 1)
    panel_light = (Y >= 75) & (Y < 111) & (panel_x == 2)
    rgb[panel_shadow] = tones(PLUM, 0.66 + 0.16 * fog)[panel_shadow]
    rgb[panel_light] = tones(HONEY, p + 0.18)[panel_light]
    lock |= panel_shadow | panel_light
    band(0, 2, PLUM, 0.32)
    band(2, 4, HONEY, 0.64)
    band(66, 67, CREAM_WOOD, 0.69)
    band(67, 69, CREAM_WOOD, 0.91)
    band(69, 72, HONEY, 0.66)
    band(72, 74, PLUM, 0.56)
    band(111, 113, PLUM, 0.51)
    band(113, 115, CREAM_WOOD, 0.56)
    band(115, 120, HONEY, 0.44)
    band(120, 128, PLUM, 0.30)
    return image_from(rgb), palette(PAPER, PLUM, HONEY, accents="d5a773 e9c28b fadba6"), mask_from(lock)


def office_terrazzo():
    # A staggered seven-slab layout on the torus. The narrower column wraps in X.
    slabs = ((12, 12, 70, 84), (82, 38, 58, 64), (82, 102, 58, 64),
             (12, 96, 33, 22), (45, 96, 37, 22), (12, 118, 39, 22), (51, 118, 31, 22))
    wear = noise(4, 3, 151)
    grain = noise(21, 19, 152) - 0.5
    roughness = noise(37, 35, 153)
    surface = (wear - 0.51) * 0.53 + grain * 0.18
    rgb = np.zeros((*X.shape, 3))
    joint = np.zeros(X.shape, dtype=bool)
    for index, (x, y, w, h) in enumerate(slabs):
        dx, dy = (X - x) % SIZE, (Y - y) % SIZE
        inside = (dx < w) & (dy < h)
        band = (STONE, COOL_STONE, AGGREGATE, COOL_STONE, STONE, AGGREGATE, STONE)[index]
        base = (0.58, 0.51, 0.59, 0.38, 0.68, 0.43, 0.49)[index]
        slab = tones(band, base + surface)
        cut = inside & ((dx == 0) | (dy == 0))
        lip = inside & ((dx == 1) | (dy == 1))
        far = inside & ((dx == w - 1) | (dy == h - 1))
        # Worn stretches retain a shallow bevel while the dark cut fades away.
        depth = np.clip((0.71 - wear) * 2.20 + 0.16 * (roughness - 0.5), 0.03, 0.85)
        grout = tones(COOL_STONE, 0.18 + 0.20 * wear)
        slab[cut] = (slab * (1 - depth[..., None]) + grout * depth[..., None])[cut]
        slab[lip] = tones(band, base + surface + 0.27 * depth)[lip]
        slab[far] = tones(band, base + surface - 0.13 * depth)[far]
        rgb[inside] = slab[inside]
        joint |= (cut | lip) & (depth > 0.29)

    rng = random.Random(155)
    for _ in range(287):
        x, y = rng.randrange(SIZE), rng.randrange(SIZE)
        dab = rng.choice((((0, 0), (1, 0)), ((0, 0), (0, 1)), ((0, 0), (1, 0), (1, 1)),
                          ((0, 0), (0, 1), (-1, 0)), ((0, 0), (1, 0), (2, 0), (0, 1))))
        points = [((y + dy) % SIZE, (x + dx) % SIZE) for dx, dy in dab]
        if any(joint[row, col] for row, col in points):
            continue
        chip = rng.choice((AGGREGATE[0], AGGREGATE[-1], COOL_STONE[2], STONE[-1]))
        weight = rng.uniform(0.21, 0.46)
        for row, col in points:
            rgb[row, col] = rgb[row, col] * (1 - weight) + np.array(chip) * weight
    return image_from(rgb), palette(STONE, COOL_STONE, AGGREGATE), mask_from(joint)


def office_carpet():
    cloud = noise(4, 3, 175) - 0.5
    nap = noise(11, 17, 176) - 0.5
    warp = noise(47, 10, 177) - 0.5
    weft = noise(12, 54, 178) - 0.5
    fiber = 0.63 + 0.69 * cloud + 0.22 * nap + 0.21 * warp + 0.17 * weft
    first, second = tones(CARPET_BLUE, fiber), tones(CARPET_SLATE, fiber - 0.07)
    blend = np.clip(noise(5, 6, 179) * 1.6 - 0.3, 0, 1)[..., None]
    return image_from(first * blend + second * (1 - blend)), palette(CARPET_BLUE, CARPET_SLATE), None


def office_wall():
    grain = noise(8, 19, 186) - 0.5
    light = noise(4, 3, 187) - 0.5
    bay = (X - 9) % 64
    falloff = 0.36 * np.exp(-np.abs(Y - 110) / 13) + 0.18 * np.exp(-np.abs(Y - 12) / 6)
    tone = 0.73 + 0.25 * light + 0.13 * grain - falloff + 0.03 * np.cos(bay * np.pi / 32)
    rgb = tones(OFFICE_PANEL, tone)
    lock = np.zeros(X.shape, dtype=bool)

    def paint(area, colors, t):
        rgb[area] = tones(colors, t + 0.25 * light)[area]
        lock[area] = True

    panel = (Y >= 12) & (Y < 111)
    paint(panel & (bay == 0), OFFICE_TRIM, 0.91)
    paint(panel & (bay == 1), OFFICE_PANEL, 0.98)
    paint(panel & (bay == 63), OFFICE_PANEL, 0.23)
    paint(Y < 4, OFFICE_TRIM, 0.32)
    paint((Y >= 4) & (Y < 7), LIME, 0.46)
    paint((Y >= 7) & (Y < 8), LIME, 0.76)
    paint((Y >= 8) & (Y < 11), OFFICE_TRIM, 0.48)
    paint(Y == 11, OFFICE_PANEL, 0.33)
    paint(Y == 110, OFFICE_PANEL, 0.77)
    paint((Y >= 111) & (Y < 114), OFFICE_TRIM, 0.46)
    paint((Y >= 114) & (Y < 123), OFFICE_TRIM, 0.64)
    paint(Y >= 123, OFFICE_TRIM, 0.32)
    return image_from(rgb), palette(OFFICE_PANEL, OFFICE_TRIM, LIME), mask_from(lock)


def canvas():
    img = Image.new("RGBA", (SIZE, SIZE))
    return img, ImageDraw.Draw(img)


def softened(img, seed, amount=9):
    rgba = np.asarray(img).astype(float)
    pigment = (noise(10, 12, seed) - 0.5) * amount + (noise(41, 38, seed + 1) - 0.5) * 3
    return image_from(rgba[..., :3] + pigment[..., None], rgba[..., 3])


def star(draw, x, y, size, color):
    draw.polygon(((x, y - size), (x + 1, y - 1), (x + size, y), (x + 1, y + 1),
                  (x, y + size), (x - 1, y + 1), (x - size, y), (x - 1, y - 1)), fill=color)


def bedroom_rug():
    img, draw = canvas()
    rng = random.Random(221)
    draw.rounded_rectangle((13, 22, 115, 109), 12, fill=(*PLUM[3], 72))
    for x in range(23, 107, 4):
        top, bottom = rng.randrange(13, 18), rng.randrange(110, 117)
        draw.line((x, top, x, 25), fill=LINEN[5], width=2)
        draw.line((x, 102, x, bottom), fill=LINEN[3], width=2)
        draw.line((x, top, x, top + 2), fill=LINEN[7], width=2)
    draw.rounded_rectangle((13, 19, 114, 107), 11, fill=LINEN[1])
    draw.rounded_rectangle((15, 19, 112, 104), 10, fill=LINEN[7])
    draw.rounded_rectangle((19, 24, 108, 100), 8, fill=LIME[2])
    draw.rounded_rectangle((21, 26, 106, 98), 8, fill=LIME[5])
    draw.rounded_rectangle((25, 30, 102, 94), 6, fill=LINEN[5])
    draw.rounded_rectangle((27, 32, 100, 92), 5, fill=LINEN[7], outline=LIME[7])

    for y in range(35, 90, 4):
        for x in range(31 + (y % 3), 96, 6):
            if rng.random() < 0.74:
                draw.line((x, y, x + rng.choice((1, 2, 3)), y), rng.choice((LINEN[6], LINEN[8])))
    for x, y in ((45, 51), (82, 72)):
        cat = ((x - 8, y - 8), (x - 3, y - 5), (x + 3, y - 5), (x + 8, y - 8),
               (x + 9, y + 3), (x + 6, y + 7), (x - 5, y + 7), (x - 9, y + 3))
        draw.polygon(cat, fill=LINEN[4], outline=LINEN[3], width=2)
        draw.line((x - 5, y + 1, x - 3, y + 1), fill=LIME[2])
        draw.line((x + 3, y + 1, x + 5, y + 1), fill=LIME[2])
        draw.line((x - 1, y + 4, x + 1, y + 4), fill=LINEN[2])
    for x, y, scale in ((72, 43, 4), (59, 65, 5), (41, 79, 4), (88, 48, 3), (62, 82, 3)):
        star(draw, x, y, scale, LIME[5])
    return softened(img, 222, 14), palette(LINEN, LIME, PLUM), None


def sunbeam():
    def smoothstep(t):
        t = np.clip(t, 0, 1)
        return t * t * (3 - 2 * t)

    u = X - 0.61 * Y + 8
    v = Y + 0.15 * X
    window = (smoothstep((u - 3) / 11) * smoothstep((67 - u) / 13)
              * smoothstep((v - 13) / 10) * smoothstep((121 - v) / 21))
    mullion = 1 - 0.46 * np.exp(-((u - 34) / 2.7) ** 2) - 0.21 * np.exp(-((v - 64) / 3.0) ** 2)
    brush = noise(13, 12, 231)
    dust = noise(28, 22, 232)
    brightness = np.clip(1.04 - 0.0068 * v + 0.48 * (brush - 0.5) + 0.16 * (dust - 0.5), 0, 1)
    alpha = window * mullion * (66 + 100 * brightness + 13 * (dust - 0.5))
    rgb = np.where((window * mullion > 0.43)[..., None], tones(SUN, brightness), tones(GOLD, brightness - 0.10))
    return image_from(rgb, np.where(alpha >= 2, alpha, 0)), palette(GOLD, SUN), None


def inset_tile():
    img, draw = canvas()
    outline = ((20, 13), (107, 13), (116, 22), (116, 104), (106, 114), (21, 114), (12, 105), (12, 22))
    draw.polygon(tuple((x + 1, y + 3) for x, y in outline), fill=(*OFFICE_TRIM[0], 88))
    draw.polygon(outline, fill=OFFICE_TRIM[1])
    draw.line(outline[:3], fill=COOL_STONE[7], width=2)
    draw.line((outline[0], outline[-1], outline[-2]), fill=OFFICE_TRIM[7], width=2)
    edge = ((23, 19), (103, 19), (110, 25), (110, 101), (103, 108), (24, 108), (18, 102), (18, 25))
    draw.polygon(edge, fill=OFFICE_TRIM[4], outline=OFFICE_TRIM[6], width=2)
    pane = ((27, 24), (99, 24), (104, 29), (104, 97), (98, 103), (28, 103), (24, 99), (24, 29))
    field = Image.new("L", img.size)
    ImageDraw.Draw(field).polygon(pane, fill=255)
    sheen = (0.84 - (X + Y) / 381 + 0.29 * (noise(9, 8, 241) - 0.5))
    img.paste(image_from(tones(COOL_STONE, sheen)), mask=field)
    draw.line((27, 24, 99, 24, 104, 29, 104, 97), fill=OFFICE_TRIM[3], width=2)
    draw.line((25, 98, 29, 102, 97, 102, 102, 97), fill=COOL_STONE[8], width=2)
    for x, y, dx, dy in ((29, 29, 1, 1), (97, 29, -1, 1), (97, 97, -1, -1), (29, 97, 1, -1)):
        draw.line((x + 16 * dx, y, x, y, x, y + 16 * dy), fill=OFFICE_TRIM[6], width=2)
        draw.polygon(((x + dx, y + dy), (x + 7 * dx, y + dy), (x + dx, y + 7 * dy)), fill=LIME[4])
    draw.polygon(((63, 37), (88, 61), (63, 86), (38, 61)), fill=OFFICE_TRIM[5])
    draw.polygon(((63, 41), (83, 61), (63, 81), (43, 61)), fill=LIME[2])
    draw.line((43, 61, 63, 41, 83, 61), fill=LIME[7], width=2)
    draw.polygon(((63, 46), (78, 61), (63, 76), (48, 61)), fill=OFFICE_TRIM[5])
    draw.polygon(((63, 53), (71, 61), (63, 69), (55, 61)), fill=COOL_STONE[5])
    star(draw, 63, 61, 5, LIME[7])
    return softened(img, 242, 14), palette(OFFICE_TRIM, COOL_STONE, LIME), None


def dirt_wear():
    fog = noise(7, 8, 251)
    grit = noise(28, 31, 252)
    earth = ramp("68575a 7c6763 957a6b ac9078 c1a287")

    def oval(u, v, rx, ry):
        return (u / rx) ** 2 + (v / ry) ** 2

    stain = np.maximum(0, 1 - oval(X - 54, Y - 76 + (X - 54) * 0.34, 47, 32)) ** 1.65
    stain *= (0.43 + 0.88 * fog) * (0.39 + 0.95 * grit)
    prints = np.zeros(X.shape)
    for x, y, turn, strength in ((33, 43, -0.35, 0.76), (57, 79, 0.19, 0.61), (35, 108, -0.17, 0.40)):
        u, v = X - x, Y - y
        u, v = u * np.cos(turn) + v * np.sin(turn), v * np.cos(turn) - u * np.sin(turn)
        front = oval(u, v + 8, 6.9, 9.6)
        heel = oval(u - 0.4, v - 7, 4.9, 5.9)
        tread = 0.72 + 0.28 * np.cos((v + u * 0.24) * 1.48)
        sole = np.clip((1.21 - np.minimum(front, heel)) * 1.98, 0, 1)
        prints = np.maximum(prints, strength * sole * tread * (0.63 + grit * 0.52))
    cup = np.sqrt(oval(X - 91, Y - 50, 13.3, 10.6))
    ring = np.exp(-((cup - 1 + 0.15 * (fog - 0.5)) / 0.13) ** 2)
    ring *= np.clip((X - Y - 28) / 18, 0, 1) * (0.40 + 0.62 * grit)
    splash = np.clip(1 - oval(X - 102, Y - 57, 4.0, 2.4), 0, 1) * 0.7
    alpha = 41 * stain + 91 * prints + 63 * np.maximum(ring, splash)
    tone = 0.55 + 0.55 * (fog - 0.5) + 0.27 * (grit - 0.5)
    rgb = np.where((prints > stain * 0.36)[..., None], tones(COOL_STONE, tone - 0.26),
                   tones(earth, tone + np.where(ring > 0.2, -0.32, 0.04)))
    rgb = np.where(((stain > 0.10) & (grit > 0.63))[..., None], tones(AGGREGATE, tone - 0.27), rgb)
    return image_from(rgb, np.where(alpha >= 3, alpha, 0)), palette(earth, AGGREGATE, COOL_STONE), None


def sheet(draw, corners, face, edge, ink, fold, bars):
    """Draw a folded sheet and print columns in its local coordinates."""
    tl, tr, br, bl = corners

    def p(u, v):
        return tuple(round((a + (b - a) * u) * (1 - v) + (d + (c - d) * u) * v)
                     for a, b, c, d in zip(tl, tr, br, bl))

    draw.polygon(tuple((x + 2, y + 3) for x, y in corners), fill=(*INK[0], 99))
    face_shape = (tl, tr, p(1, 0.78), p(0.81, 1), bl)
    draw.polygon(face_shape, fill=face)
    draw.line((p(0, 0.98), p(0.81, 1), p(1, 0.78)), fill=edge, width=2)
    draw.polygon((p(0.81, 1), p(0.82, 0.80), p(1, 0.78)), fill=fold)
    for x0, x1, y, width in bars:
        draw.line((p(x0, y), p(x1, y)), fill=ink, width=width)
    return p


def scattered_papers():
    img, draw = canvas()
    accents = "c0ae71 d9be72 ead384 f0df99 f1e5ac"
    newspaper = ((12, 35), (49, 25), (61, 63), (24, 76))
    bars = [(0.10, 0.89, 0.16, 3), (0.09, 0.91, 0.27, 1)]
    for row, width in enumerate((0.36, 0.41, 0.33, 0.39, 0.29, 0.37)):
        y = 0.38 + row * 0.081
        bars.extend(((0.10, 0.10 + width, y, 1), (0.57, 0.92 - row % 3 * 0.065, y, 1)))
    p = sheet(draw, newspaper, NOTICE[5], NOTICE[1], INK[3], NOTICE[7], bars)
    draw.polygon((p(0.56, 0.35), p(0.91, 0.35), p(0.91, 0.56), p(0.56, 0.56)), fill=INK[6])
    draw.line((p(0.60, 0.50), p(0.71, 0.41), p(0.86, 0.46)), fill=INK[8], width=2)
    sheet(draw, ((54, 20), (84, 26), (77, 65), (45, 58)), OFFICE_PANEL[7], OFFICE_PANEL[2], INK[4], OFFICE_PANEL[8],
          ((0.13, 0.57, 0.15, 2), (0.13, 0.84, 0.31, 1), (0.13, 0.72, 0.40, 1), (0.13, 0.82, 0.49, 1),
           (0.13, 0.34, 0.66, 2), (0.13, 0.55, 0.75, 1)))
    p = sheet(draw, ((51, 71), (88, 59), (102, 101), (65, 112)), NOTICE[8], NOTICE[3], INK[5], NOTICE[6],
              ((0.14, 0.77, 0.18, 2), (0.14, 0.57, 0.31, 1), (0.14, 0.85, 0.47, 1),
               (0.14, 0.83, 0.55, 1), (0.14, 0.70, 0.63, 1), (0.14, 0.47, 0.77, 2)))
    draw.line((p(0.59, 0.34), p(0.64, 0.37), p(0.84, 0.27)), fill=INK[4], width=2)
    sheet(draw, ((91, 42), (108, 42), (109, 58), (94, 60)), "#ead384", "#c0ae71", INK[3], "#f1e5ac",
          ((0.16, 0.68, 0.27, 1), (0.16, 0.52, 0.45, 1)))
    sheet(draw, ((27, 88), (43, 93), (37, 109), (22, 103)), "#f0df99", "#d9be72", INK[3], "#f1e5ac",
          ((0.19, 0.80, 0.29, 1), (0.19, 0.63, 0.48, 1)))
    return softened(img, 260, 9), palette(NOTICE, OFFICE_PANEL, INK, accents=accents), None


def window_curtain():
    img, draw = canvas()
    draw.rounded_rectangle((14, 19, 115, 113), 5, fill=(*INK[0], 70))
    draw.rectangle((17, 14, 110, 109), fill=INK[2])
    draw.rectangle((19, 15, 107, 106), fill=LINEN[4])
    panes = (X >= 24) & (X <= 103) & (Y >= 21) & (Y <= 101)
    clouds = noise(5, 13, 271)
    sky = 0.27 + Y / 144 + 0.31 * clouds
    img.paste(image_from(tones(SKY, sky)), mask=mask_from(panes))
    draw.polygon(((26, 84), (41, 81), (55, 83), (69, 75), (82, 82), (101, 76), (101, 101), (26, 101)),
                 fill=SKY[3])
    draw.polygon(((25, 92), (42, 87), (56, 91), (73, 85), (91, 88), (102, 85), (102, 101), (25, 101)),
                 fill=SKY[4])
    for y, start, end in ((35, 44, 55), (37, 42, 59), (38, 49, 58), (60, 67, 85), (61, 70, 88)):
        draw.line((start, y, end, y), SKY[7], width=2)
    draw.rectangle((61, 19, 66, 103), fill=INK[5])
    draw.rectangle((62, 19, 64, 103), fill=LINEN[7])
    draw.rectangle((23, 58, 106, 62), fill=INK[5])
    draw.rectangle((23, 58, 106, 60), fill=LINEN[7])
    draw.line((21, 19, 106, 19, 106, 104), fill=INK[6], width=2)
    draw.rectangle((13, 106, 114, 109), fill=LINEN[7])
    draw.rectangle((14, 110, 113, 113), fill=INK[4])
    draw.line((16, 110, 111, 110), fill=LINEN[6])

    curtains = (
        ((15, 16), (45, 16), (45, 34), (42, 51), (36, 67), (28, 77), (33, 89),
         (43, 98), (49, 105), (43, 109), (35, 108), (29, 111), (21, 109), (12, 112),
         (9, 108), (13, 94), (15, 76), (12, 50), (12, 25)),
        ((89, 16), (114, 16), (115, 37), (113, 65), (111, 78), (117, 95), (120, 104),
         (116, 110), (109, 108), (102, 111), (94, 108), (85, 109), (82, 106), (94, 92),
         (101, 78), (95, 68), (90, 54), (87, 36)),
    )
    for index, path in enumerate(curtains):
        curtain = Image.new("L", img.size)
        ImageDraw.Draw(curtain).polygon(path, fill=255)
        pleat = X + (1 if index else -1) * (3 * np.sin(Y / 15) + 7 * np.exp(-((Y - 76) / 14) ** 2))
        folds = (0.62 + 0.23 * np.sin(pleat * 0.71) + 0.10 * np.cos(pleat * 1.43)
                 + 0.12 * noise(8, 9, 272 + index) - 0.15 * np.exp(-((Y - 97) / 9) ** 2))
        img.paste(image_from(tones(LINEN, folds)), mask=curtain)
        draw.line(path[10:15], fill=LINEN[3], width=2)
    draw.line((17, 77, 27, 78, 31, 75), fill=LINEN[2], width=2)
    draw.line((98, 77, 106, 79, 112, 76), fill=LINEN[2], width=2)
    draw.rounded_rectangle((8, 12, 119, 16), 2, fill=INK[2])
    draw.line((11, 13, 116, 13), fill=INK[5])
    draw.rectangle((7, 12, 10, 16), fill=LINEN[5])
    draw.rectangle((117, 12, 120, 16), fill=LINEN[5])
    return softened(img, 274, 10), palette(LINEN, SKY, INK), None


GLYPHS = {
    "C": (7, 4, 4, 4, 7), "E": (7, 4, 6, 4, 7), "F": (7, 4, 6, 4, 4),
    "I": (7, 2, 2, 2, 7), "L": (4, 4, 4, 4, 7), "N": (5, 7, 7, 7, 5),
    "O": (7, 5, 5, 5, 7), "P": (6, 5, 6, 4, 4), "S": (7, 4, 7, 1, 7),
    "T": (7, 2, 2, 2, 2), "V": (5, 5, 5, 5, 2),
}


def lettering(draw, text, x, y, color, scale=1):
    for index, char in enumerate(text):
        for row, bits in enumerate(GLYPHS[char]):
            for col in range(3):
                if bits & (4 >> col):
                    px, py = x + (4 * index + col) * scale, y + row * scale
                    draw.rectangle((px, py, px + scale - 1, py + scale - 1), fill=color)


def wall_posters():
    img, draw = canvas()
    pink = ramp("7f5269 a16a7d c48391 e0a0aa f1c0bd")
    night = ramp("453653 584166 715475 8f6186 ad779b")
    draw.rectangle((17, 17, 82, 110), fill=(*night[0], 105))
    draw.rectangle((14, 14, 79, 106), fill=night[1], outline=LINEN[5], width=2)
    draw.rectangle((18, 18, 75, 101), fill=night[3])
    for y in range(20, 101):
        draw.line((19, y, 74, y), fill=night[min(7, 2 + (y - 20) // 14)])
    for x, y, scale in ((25, 48, 3), (68, 53, 4), (31, 91, 3), (62, 92, 2), (64, 39, 2)):
        star(draw, x, y, scale, pink[6])
    draw.rectangle((24, 22, 68, 39), fill=night[0])
    lettering(draw, "LIVE", 30, 26, LINEN[8], scale=2)
    portrait = ((27, 66), (30, 48), (41, 56), (52, 55), (63, 48), (68, 68), (65, 80),
                (57, 87), (36, 87), (28, 80))
    draw.polygon(portrait, fill=LINEN[6], outline=night[1], width=2)
    draw.polygon(((32, 53), (38, 58), (33, 62)), fill=pink[5])
    draw.polygon(((62, 53), (56, 59), (64, 61)), fill=pink[5])
    draw.ellipse((31, 59, 62, 81), fill=LINEN[7])
    draw.rounded_rectangle((36, 65, 42, 73), radius=2, fill=night[1])
    draw.rounded_rectangle((53, 65, 59, 73), radius=2, fill=night[1])
    draw.line((37, 66, 39, 66), fill=LINEN[8], width=2)
    draw.line((54, 66, 56, 66), fill=LINEN[8], width=2)
    draw.line((44, 76, 47, 78, 50, 76), fill=pink[2], width=2)
    draw.line((33, 76, 38, 76), fill=pink[5], width=2)
    draw.line((57, 76, 62, 76), fill=pink[5], width=2)
    draw.line((24, 97, 69, 97), fill=LINEN[4], width=2)
    draw.rounded_rectangle((35, 10, 54, 17), 2, fill=(*LINEN[7], 215))

    sticker = ((86, 73), (88, 55), (97, 61), (106, 60), (114, 54), (118, 72),
               (116, 80), (108, 87), (94, 88), (86, 81))
    draw.polygon(sticker, fill=night[0], outline="#e8e5aa", width=2)
    draw.line((*sticker[1:6], sticker[6], sticker[7], sticker[8], sticker[9]), fill="#c0cc72", width=2)
    draw.line((91, 72, 95, 69, 98, 72), fill="#e8e5aa", width=2)
    draw.line((106, 72, 109, 69, 113, 71), fill="#e8e5aa", width=2)
    draw.line((100, 77, 103, 78, 105, 76), fill=pink[5], width=2)
    star(draw, 103, 46, 5, "#d4d990")
    return softened(img, 282, 10), palette(pink, night, LINEN, accents="c0cc72 d4d990 e8e5aa"), None


def notice_board():
    img, draw = canvas()
    draw.rounded_rectangle((9, 20, 119, 100), 4, fill=(*INK[0], 92))
    draw.rounded_rectangle((6, 16, 116, 96), 3, fill=CORK[0])
    draw.rounded_rectangle((7, 16, 115, 93), 3, fill=CORK[5])
    draw.line((10, 17, 112, 17, 114, 20), fill=CORK[8], width=2)
    cork = (X >= 12) & (X <= 110) & (Y >= 22) & (Y <= 89)
    texture = 0.46 + 0.36 * (noise(14, 14, 292) - 0.5) + 0.27 * (noise(39, 32, 293) - 0.5)
    img.paste(image_from(tones(CORK, texture)), mask=mask_from(cork))
    draw.line((12, 89, 110, 89, 110, 23), fill=CORK[7], width=2)
    draw.line((12, 89, 12, 22, 110, 22), fill=CORK[1], width=2)
    p = sheet(draw, ((20, 29), (52, 26), (58, 65), (24, 69)), NOTICE[6], NOTICE[2], INK[4], NOTICE[8],
              ((0.12, 0.78, 0.20, 2), (0.12, 0.86, 0.37, 1), (0.12, 0.77, 0.45, 1),
               (0.12, 0.81, 0.54, 1), (0.12, 0.52, 0.64, 1)))
    draw.line((p(0.13, 0.76), p(0.24, 0.82), p(0.39, 0.70)), fill="#6b826f", width=2)
    draw.rectangle((37, 27, 40, 30), fill="#b76f5f")
    sheet(draw, ((63, 27), (94, 29), (92, 49), (61, 47)), NOTICE[4], NOTICE[1], INK[2], NOTICE[6],
          ((0.14, 0.85, 0.26, 2), (0.14, 0.76, 0.47, 1), (0.14, 0.82, 0.64, 1)))
    draw.rectangle((76, 27, 79, 30), fill="#6b826f")
    sheet(draw, ((18, 74), (40, 71), (42, 84), (20, 88)), "#e3cf84", CORK[4], INK[4], NOTICE[6],
          ((0.16, 0.80, 0.44, 1), (0.16, 0.70, 0.62, 1)))
    draw.rectangle((29, 72, 31, 74), fill="#df9d76")

    # The taped anomaly notice overlaps the board and wall.
    draw.rectangle((57, 55, 117, 117), fill=(*INK[0], 77))
    draw.polygon(((54, 52), (114, 52), (114, 108), (108, 114), (54, 114)), fill=NOTICE[8])
    draw.rectangle((57, 55, 111, 65), fill=INK[1])
    lettering(draw, "NOTICE", 72, 58, NOTICE[8])
    draw.rectangle((58, 69, 80, 94), outline=INK[7])
    draw.line((62, 90, 62, 76, 75, 76, 75, 89, 67, 89, 67, 80, 71, 80, 71, 86), fill=INK[3], width=2)
    draw.rectangle((69, 83, 72, 86), fill="#b76f5f")
    for y, width in ((71, 23), (76, 19), (82, 24), (87, 16), (93, 20)):
        draw.line((85, y, 85 + width, y), fill=INK[4 if y == 71 else 6], width=2 if y == 71 else 1)
    draw.rectangle((58, 99, 109, 106), fill=NOTICE[3])
    for x in range(60, 104, 7):
        draw.line((x, 105, x + 5, 100), fill=CORK[2], width=2)
    draw.polygon(((108, 114), (108, 108), (114, 108)), fill=NOTICE[4])
    draw.rectangle((57, 50, 68, 56), fill=(*NOTICE[4], 228))
    draw.rectangle((101, 50, 111, 56), fill=(*NOTICE[4], 228))
    return softened(img, 294, 10), palette(CORK, NOTICE, INK, accents="6b826f b76f5f e3cf84 df9d76"), None


SURFACES = (
    ("Tex_F0_BedroomWoodFloor", "F0 Bedroom Wood Floor", wood_floor, True),
    ("Tex_F0_BedroomWall", "F0 Bedroom Wall", bedroom_wall, True),
    ("Tex_F1_OfficeTerrazzoSML", "F1 S/M/L Terrazzo", office_terrazzo, False),
    ("Tex_F1_OfficeCarpet", "F1 Office Carpet", office_carpet, False),
    ("Tex_F1_OfficeWall", "F1 Office Wall", office_wall, False),
)
DECALS = (
    ("Decal_F0_BedroomRug", "F0 Bedroom Rug", bedroom_rug),
    ("Decal_F0_SunbeamFloor", "F0 Sunbeam", sunbeam),
    ("Decal_F1_RecessedTileInset", "F1 Recessed Tile Inset", inset_tile),
    ("Decal_F1_FloorDirtWear", "F1 Floor Dirt and Wear", dirt_wear),
    ("Decal_F1_ScatteredPapers", "F1 Scattered Papers", scattered_papers),
    ("Decal_Shared_WindowCurtain", "Shared Window and Curtain", window_curtain),
    ("Decal_F0_WallPosters", "F0 Wall Posters", wall_posters),
    ("Decal_F1_WallNoticeBoard", "F1 Wall Notice Board", notice_board),
)


def color_counts(image):
    rgba = set(image.getdata())
    return len({p[:3] for p in rgba if p[3]}), len(rgba)


def preview_board(surfaces, decals):
    zoom_size = SIZE * 2
    board_width, board_height = 1432, 1060
    preview = Image.new("RGB", (board_width, board_height), "#182027")
    draw = ImageDraw.Draw(preview)
    title_font = ImageFont.load_default(size=31)
    sub_font = ImageFont.load_default(size=15)
    label_font = ImageFont.load_default(size=17)
    small_font = ImageFont.load_default(size=12)
    draw.text((28, 22), "F0 Bedroom / F1 Office", font=title_font, fill="#f4ead9")
    draw.text((30, 65), "V2 CLUSTER STIPPLE   /   128 PX RGBA SOURCES   /   2X NEAREST-NEIGHBOR DISPLAY",
              font=sub_font, fill="#aab7bf")

    checker = Image.new("RGBA", (zoom_size, zoom_size), "#b4bac0")
    squares = ImageDraw.Draw(checker)
    for y in range(0, zoom_size, 16):
        for x in range(0, zoom_size, 16):
            if (x // 16 + y // 16) % 2:
                squares.rectangle((x, y, x + 15, y + 15), fill="#959fa9")

    def card(title, img, x, y, transparent):
        enlarged = img.resize((zoom_size, zoom_size), Image.Resampling.NEAREST)
        tile = Image.alpha_composite(checker, enlarged) if transparent else enlarged
        preview.paste(tile.convert("RGB"), (x, y))
        draw.rectangle((x - 1, y - 1, x + zoom_size, y + zoom_size), outline="#52606c")
        rgb, _ = color_counts(img)
        draw.text((x, y + zoom_size + 8), title, font=label_font, fill="#f4ead9")
        draw.text((x + zoom_size, y + zoom_size + 29), f"{rgb} RGB COLORS", anchor="ra",
                  font=small_font, fill="#aab7bf")

    draw.text((28, 99), "TILEABLE SURFACES", font=sub_font, fill="#c7d399")
    for i, (title, image) in enumerate(surfaces):
        card(title, image, 28 + i * 280, 123, False)
    draw.text((28, 425), "TRANSPARENT DECALS", font=sub_font, fill="#c7d399")
    for i, (title, image) in enumerate(decals):
        card(title, image, 72 + i % 4 * 344, 450 + i // 4 * 307, True)
    return preview


def generate(output, preview):
    output.mkdir(parents=True, exist_ok=True)
    surface_images, decal_images = [], []
    for tileable, assets, board_row in ((True, SURFACES, surface_images), (False, DECALS, decal_images)):
        for index, (stem, title, build, *grain) in enumerate(assets):
            source, colors, lock = build()
            image = cluster_stipple_pixelize(
                source, colors, structure_mask=lock, tileable=tileable,
                directional_horizontal=bool(grain and grain[0]), seed=501 + index + (0 if tileable else 40),
            )
            image.save(output / f"{stem}.png")
            rgb, rgba = color_counts(image)
            print(f"{stem}.png  {image.width}x{image.height}  {rgb} visible RGB  {rgba} RGBA")
            board_row.append((title, image))
    preview.parent.mkdir(parents=True, exist_ok=True)
    preview_board(surface_images, decal_images).save(preview)
    print(f"Preview saved to {preview}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, default=OUTPUT, help="Directory for the 13 texture PNGs")
    parser.add_argument("--preview", type=Path, default=PREVIEW, help="Path to the PNG review board")
    args = parser.parse_args()
    generate(args.output, args.preview)


if __name__ == "__main__":
    main()
