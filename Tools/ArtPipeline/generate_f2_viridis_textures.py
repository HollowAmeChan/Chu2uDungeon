"""Paint the original Viridis biome textures and build the combined review board."""

from __future__ import annotations

import argparse
import random

import numpy as np
from PIL import Image, ImageDraw, ImageFont

from generate_bedroom_office_textures import PREVIEW, SIZE, X, Y, image_from, mask_from, noise, palette, tones
from generate_f0_f1_extra_props import (
    ASSETS as OFFICE_ASSETS, OUTPUT as OFFICE_OUTPUT, HAZARD_DARK, HAZARD_GOLD,
    Asset, band, generate, gleam, hazard_paint, inset, lettering, paint_patch, verify_texture,
)


OUTPUT = OFFICE_OUTPUT.with_name("F2_Viridis")
REVIEW_BOARD = PREVIEW.with_name("f0f1_extra_and_f2_viridis_textures_preview.png")

LOAM = band("232329 2e2a2e 3b2e2e 47362f 553f35 644b3b 755742 86684c 9b7957 ad8965")
MOSS = band("1c322f 203d33 274a37 31583a 3b663e 477444 55824b 658f51 779e59 8daf65 a5be76")
STONE = band("515956 656861 7e7d70 989482 b0a690 c4b79e d6c8ab e7d8b9 f4e5c8 faf0d8")
FOLIAGE = band("192e34 203c3a 234841 285747 2d654d 377650 458657 54955d 65a263 7aad6b 90ba74 a3c47e b9d18c")
BLOSSOM = band("4a444e 74606a 9f7c84 c59a9d e1b5ad f3d5c2 f8e5d1 f8f1db f3d788 d0a85c")
WICKER = band("423333 604437 7e573c 9b6b41 b8834a d19d59 e6b570 f0cb87")
STEEL = band("202c3b 293a4b 35495a 42596a 526c7a 65818d 7b969c 94a9a8 acbbb3 c7d0bc")
MINT = band("769092 86a0a0 94adaa 9eb6b0 a9beb6 b2c6be bacdc6 c4d6cb cddcd2 d7e4da e2eae0 e9eee3 f1f3e9")
LIME = band("487c69 5f9073 74a17e 8eb38a a9c38b c2d491 d7e0a5")
DUSK = band("10232c 142a32 173038 19373e 1d3f45 21474a 265050 2a5954 306259 376b61 407465 4a7e6b 568873 65937c 759e84 89aa8c 9ab69a acc2a7")


def periodic_delta(coordinate, center):
    return (coordinate - center + SIZE / 2) % SIZE - SIZE / 2


def soil_layers(seed):
    broad = noise(4, 4, seed)
    medium = noise(9, 8, seed + 1)
    grain = noise(38, 33, seed + 2)
    fine = noise(65, 59, seed + 3)
    runoff = np.sin(2 * np.pi * (Y / SIZE + X / SIZE + .38 * medium))
    soil = .20 + .45 * broad + .17 * medium + .17 * (grain - .5) + .11 * (fine - .5) + .065 * runoff
    moss = .63 * noise(5, 4, seed + 4) + .29 * medium + .18 * grain + .05 * runoff
    moss_value = .20 + 1.65 * (moss - .46) + .36 * (grain - .5) + .15 * (fine - .5)
    soil -= .16 * np.maximum(0, (fine - .69) * 3) * (1 - broad)
    return tones(LOAM, soil), moss, moss_value


def garden_soil():
    rgb, moss, value = soil_layers(415)
    colonized = moss > .545
    rgb[colonized] = tones(MOSS, value)[colonized]
    wet_grit = (noise(69, 71, 439) > .86) & ~colonized
    rgb[wet_grit] = tones(LOAM, .64 + .31 * noise(21, 26, 435))[wet_grit]
    hummocks = (noise(32, 35, 440) > .73) & colonized
    rgb[hummocks] = tones(MOSS, value + .24)[hummocks]
    return image_from(rgb), palette(LOAM, MOSS), None


def stepping_stones():
    soil, moss, growth = soil_layers(451)
    rgb = np.where((moss > .46)[..., None], tones(MOSS, growth + .12), soil)
    grain = noise(31, 37, 458) - .5
    stone_cloud = noise(9, 8, 461) - .5
    weather = noise(22, 27, 462) - .5
    structure = np.zeros(X.shape, dtype=bool)
    # Irregular pavers continue on the torus along a diagonal garden trail.
    pavers = ((18, 4, 26, 15, -.20), (39, 41, 23, 16, .31), (75, 68, 26, 15, -.41),
              (110, 100, 21, 16, .22), (5, 105, 12, 8, -.47), (66, 88, 12, 8, .48),
              (45, 13, 11, 7, .30))
    for index, (cx, cy, rx, ry, angle) in enumerate(pavers):
        dx, dy = periodic_delta(X, cx), periodic_delta(Y, cy)
        cos, sin = np.cos(angle), np.sin(angle)
        u, v = (dx * cos - dy * sin) / rx, (dx * sin + dy * cos) / ry
        theta = np.arctan2(v, u)
        radius = np.hypot(u, v)
        radius -= .105 * np.cos(theta * 3 + index) + .055 * np.sin(theta * 6 - index)
        radius += .026 * np.cos(theta * 11 + index)
        rim = (radius < 1.05) & (radius > .83)
        shadow = (radius >= .97) & (radius < 1.19)
        rgb[shadow] = (rgb[shadow] * (.55 + .45 * (radius[shadow] - .97) / .22)[:, None])
        frontal = -.11 * v - .08 * u
        face_value = .69 + .34 * stone_cloud + .20 * grain + .19 * weather + frontal
        face_value -= .20 * np.exp(-((radius - .99) / .12) ** 2)
        face_value += .17 * np.exp(-((radius - .79) / .09) ** 2) * (v < -.12)
        quartz = (noise(60, 63, 463) > .90) & (radius < .82)
        face_value[quartz] += .15
        face = radius < 1
        rgb[face] = tones(STONE, face_value)[face]
        structure |= rim
    return image_from(rgb), palette(LOAM[1:7], MOSS[:9], STONE), mask_from(structure)


def conservatory_wall():
    iron = band("17282d 203538 294749 355b57 4e7062 6d8870")
    glass = band("344c43 41634f 547954 668d5c 81a56d 9bb67b b8c995 d4dbad")
    brick = band("433037 5d3b3d 774644 935449 a56051 b66f59 cd8668 dea384")
    mortar = band("755e58 9a7c68 b5a080")
    colors = palette(iron, glass, brick, mortar)
    foliage = noise(8, 6, 481)
    veil = noise(4, 4, 482)
    glow = .25 + .46 * gleam(41, 19, 67, 50) + .30 * foliage + .17 * veil
    glow -= .26 * np.exp(-((Y - 81) / 14) ** 2)
    image = image_from(tones(glass, glow))
    d = ImageDraw.Draw(image)
    for x in (12, 36, 67, 89, 111):
        d.line((x, 74, x + 9, 36), fill=glass[2])
        d.line((x + 5, 41, x + 15, 36), fill=glass[3])
        d.line((x + 2, 58, x - 6, 50), fill=glass[3])
    for left in (0, 32, 64, 96):
        for y in (4, 30, 56):
            d.line(((left + 4, y + 12), (left + 17, y + 1), (left + 25, y + 1)), fill=glass[6])
            d.line((left + 4, y + 16, left + 13, y + 9), fill=glass[5])
    for x in (0, 32, 64, 96, 127):
        d.line((x, 0, x, 81), fill=iron[0], width=5)
        d.line((x + 1, 0, x + 1, 81), fill=iron[4])
    for y in (0, 24, 50, 77):
        d.line((0, y, 127, y), fill=iron[0], width=4)
        d.line((0, y + 1, 127, y + 1), fill=iron[4])
        for x in (1, 33, 65, 97, 125):
            d.point((x, y), fill=iron[5])

    texture = np.asarray(image).copy()[..., :3]
    pores = noise(41, 28, 485) - .5
    row = (Y - 84) // 11
    by = (Y - 84) % 11
    bx = (X + 15 * (row % 2)) % 30
    brick_index = (X + 15 * (row % 2)) // 30
    value = .68 + .19 * pores + .067 * ((row * 5 + brick_index * 3) % 5 - 2)
    value += .16 * (by == 2) - .18 * ((by == 10) | (bx == 29))
    value -= .41 * np.exp(-(127 - Y) / 5) + .16 * np.exp(-np.abs(Y - 84) / 4)
    texture[Y >= 84] = tones(brick, value)[Y >= 84]
    grout = (Y >= 84) & ((by < 2) | (bx < 1))
    texture[grout] = tones(mortar, .37 + .28 * veil - .38 * np.exp(-(127 - Y) / 6))[grout]
    image = image_from(texture)
    d = ImageDraw.Draw(image)
    d.rectangle((0, 80, 127, 83), fill=iron[1])
    d.line((0, 80, 127, 80), fill=iron[5])
    d.line((0, 83, 127, 83), fill=brick[0])
    return image, colors, None


def leaf(draw, x, y, length, width, angle, dark, light, mid=None):
    """Draw a four-sided leaf with a separate lit shoulder."""
    ux, uy = np.cos(angle), np.sin(angle)
    vx, vy = -uy, ux

    def pt(forward, side):
        return round(x + ux * forward + vx * side), round(y + uy * forward + vy * side)

    base, top = pt(0, 0), pt(length, 0)
    shoulder, heel = pt(length * .47, -width), pt(length * .42, width)
    draw.polygon((base, shoulder, top, heel), fill=dark)
    draw.polygon((pt(1, 0), pt(length * .48, -max(1, width - 1)), top), fill=light)
    if mid is not None and length > 6:
        draw.line((pt(1, 0), pt(length * .74, 0)), fill=mid)


def bloom(draw, x, y, size, shadow, petal, light, center):
    draw.ellipse((x - size, y - size, x + size, y + size), fill=shadow)
    for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
        cx, cy = x + dx * size // 2, y + dy * size // 2
        r = max(1, size // 2)
        draw.ellipse((cx - r, cy - r, cx + r, cy + r), fill=light if dx < 0 or dy < 0 else petal)
    draw.point((x, y), fill=center)


def flower_basket():
    green = FOLIAGE[1:12]
    petals = BLOSSOM[2:]
    colors = palette(green, petals, WICKER)
    image = image_from(tones(green, .025 + .43 * gleam(55, 54, 68, 67) + .13 * noise(6, 8, 485)))
    d = ImageDraw.Draw(image)
    d.ellipse((12, 110, 119, 125), fill=green[0])
    d.arc((27, 10, 104, 109), 193, 347, fill=WICKER[0], width=9)
    d.arc((29, 10, 101, 110), 193, 346, fill=WICKER[4], width=5)
    d.arc((31, 11, 99, 112), 192, 347, fill=WICKER[6], width=2)
    d.ellipse((17, 61, 112, 91), fill=WICKER[2], outline=WICKER[6], width=2)
    d.ellipse((23, 66, 106, 86), fill=green[0])
    rng = random.Random(487)
    blooms = ((21, 57, 7, 1), (33, 44, 7, 0), (52, 35, 8, 2), (61, 53, 9, 0),
              (74, 38, 8, 1), (88, 48, 7, 2), (106, 59, 6, 0), (91, 66, 7, 1),
              (54, 66, 5, 1), (40, 59, 6, 2), (73, 70, 6, 2), (26, 70, 4, 2))
    for x, y, size, _ in blooms:
        base = 65 + (x - 65) // 2
        d.line((base, 77, (base + x) // 2, y + size, x, y), fill=green[4], width=2)
    for _ in range(95):
        x, y = rng.randint(20, 106), rng.randint(33, 78)
        if ((x - 64) / 47) ** 2 + ((y - 63) / 30) ** 2 > 1:
            continue
        index = rng.randrange(1, 7)
        leaf(d, x, y, rng.randint(4, 14), rng.randint(1, 3), rng.uniform(-3.15, .4),
             green[index], green[index + 3])
    for x, y, size, shade in blooms:
        petal, light, center = ((BLOSSOM[4], BLOSSOM[6], BLOSSOM[9]),
                                (BLOSSOM[9], BLOSSOM[8], WICKER[4]),
                                (BLOSSOM[5], BLOSSOM[7], green[8]))[shade]
        bloom(d, x, y, size, BLOSSOM[2], petal, light, center)

    basket = Image.new("L", image.size)
    ImageDraw.Draw(basket).polygon(((17, 78), (112, 78), (107, 91), (97, 108), (85, 116),
                                    (44, 116), (31, 109), (23, 94)), fill=255)
    rows = Y + .0026 * (X - 64) ** 2
    weave = (X + 4 * ((rows // 5).astype(int) % 2)) % 8
    value = .18 + .57 * gleam(51, 91, 59, 23) + .16 * np.sin(rows * np.pi * 2 / 5)
    value += .12 * (weave < 2) - .10 * (weave == 7) + .14 * (noise(48, 46, 488) - .5)
    image.paste(image_from(tones(WICKER, value)), mask=basket)
    d.line(((18, 80), (23, 94), (32, 109), (43, 116), (85, 116), (97, 108), (107, 92), (112, 78)), fill=WICKER[0])
    d.arc((17, 65, 112, 91), 5, 175, fill=WICKER[0], width=6)
    d.arc((17, 63, 112, 89), 5, 175, fill=WICKER[5], width=4)
    d.arc((17, 62, 112, 87), 6, 175, fill=WICKER[7])
    return image, colors, None


def garden_bush():
    fronds = ((31, 80, 21, 29), (42, 60, 22, 33), (62, 49, 23, 34),
              (80, 61, 25, 31), (96, 78, 22, 26), (62, 82, 35, 32), (48, 97, 30, 19),
              (84, 99, 26, 14))
    image = Image.new("RGBA", (SIZE, SIZE))
    d = ImageDraw.Draw(image)
    rng = random.Random(511)
    for cx, cy, rx, ry in fronds:
        points = []
        for i in range(31):
            theta = i * np.pi * 2 / 31
            scale = rng.uniform(.83, 1.02)
            points.append((round(cx + rx * scale * np.cos(theta)), round(cy + ry * scale * np.sin(theta))))
        d.polygon(points, fill=FOLIAGE[2 if cy < 82 else 1])
    canopy = np.asarray(image.getchannel("A")) > 0
    form = .18 + .21 * gleam(55, 49, 29, 25) + .16 * gleam(38, 75, 20, 20) + .16 * gleam(79, 74, 33, 24)
    form += .29 * noise(10, 10, 513) + .22 * (noise(39, 43, 514) - .5)
    form -= .18 * np.exp(-((Y - 112) / 14) ** 2)
    image = image_from(tones(FOLIAGE, form), canopy * 255)
    d = ImageDraw.Draw(image)
    for _ in range(480):
        x, y = rng.randrange(12, 113), rng.randrange(19, 113)
        if not canopy[y, x]:
            continue
        light = min(10, max(1, round(form[y, x] * 12) + rng.randrange(-1, 4)))
        angle = np.arctan2(y - 102, x - 64) + rng.uniform(-.9, .9)
        leaf(d, x, y, rng.randrange(3, 9), rng.randrange(1, 4), angle,
             FOLIAGE[light - 1], FOLIAGE[min(12, light + 2)], FOLIAGE[light + 1])
    for x, y, size in ((42, 48, 3), (47, 44, 2), (71, 37, 3), (77, 67, 3), (83, 63, 2),
                       (28, 76, 3), (32, 79, 2), (91, 80, 3), (58, 83, 3), (65, 70, 2), (101, 91, 2)):
        bloom(d, x, y, size, FOLIAGE[4], BLOSSOM[5], BLOSSOM[7], BLOSSOM[9])
    colors = palette(FOLIAGE, BLOSSOM[4:], accents="29453e 32704e 3d7e50 4c8d57 5b9a5e 6fa663")
    return image, colors, None


def garden_bench():
    wood = band("30292d 433238 553b3a 6b483b 80553d 976541 af7746 c78c50 db9f5e ebb677 f5c889 f8dba2")
    steel = band("35464c 4f6264 6b807b 93a197 b9b7a3 d6c8a6")
    paint = band("3d5e4d 567456 729262 8ba471 a9ba84")
    colors = palette(wood, steel, paint, BLOSSOM[5:8])
    fiber = .21 * (noise(8, 63, 533) - .5) + .12 * (noise(12, 37, 534) - .5)
    swirl = np.sin(Y * 1.9 + .86 * np.sin(X / 15) + 2.8 * noise(4, 10, 536))
    fiber += .05 * swirl
    image = image_from(tones(wood, .13 + .22 * gleam(40, 44, 67, 60) + fiber))
    d = ImageDraw.Draw(image)
    for left in (12, 103):
        inset(d, (left, 29, left + 13, 123), wood[0], wood[4], wood[7], 2)
        paint_patch(image, (left + 1, 31, left + 11, 121), wood,
                    .28 + .26 * gleam(left + 2, 72, 8, 51) + .22 * noise(74, 9, 535), 1)
        d.line((left + 2, 34, left + 2, 118), fill=wood[8])
    for top, bottom, value in ((15, 24, .78), (25, 36, .64), (39, 69, .56), (78, 91, .55),
                               (94, 105, .59), (106, 114, .45)):
        d.rounded_rectangle((7, top - 1, 120, bottom + 1), 2, fill=wood[1])
        light = value + fiber - .19 * np.exp(-((Y - bottom) / 2.8) ** 2)
        light += .13 * gleam(37, top + 4, 54, 7)
        paint_patch(image, (8, top, 119, bottom), wood, light, 2)
        d.line((10, top + 1, 114, top + 1), fill=wood[9 if top < 27 else 8])
        for cx in (12, 115):
            d.point((cx, top + 4), fill=steel[1])
            d.point((cx, top + 5), fill=wood[9])
    for left in (13, 64):
        inset(d, (left, 44, left + 48, 65), wood[2], wood[6], wood[9], 2)
        paint_patch(image, (left + 2, 47, left + 46, 62), wood,
                    .57 + fiber + .17 * gleam(left + 16, 50, 27, 11), 1)
        inset(d, (left + 16, 51, left + 32, 58), wood[1], steel[2], steel[4], 3)
        d.line((left + 19, 54, left + 29, 54), fill=steel[5], width=2)
    inset(d, (23, 79, 57, 94), wood[1], paint[1], paint[4])
    for y in (83, 88):
        d.line((25, y, 55, y), fill=paint[2])
    inset(d, (30, 83, 49, 90), paint[0], paint[2], steel[5])
    lettering(d, (32, 84), "SEED", BLOSSOM[7], 7)
    d.line((74, 92, 91, 77), fill=wood[9], width=3)
    d.line((77, 90, 91, 77), fill=wood[10])
    d.polygon(((89, 75), (98, 71), (98, 77), (94, 84), (89, 79)), fill=steel[2], outline=steel[4])
    return image, colors, None


def moss_creep():
    dull = band("302d2b 483b32 63503a 7a6341 9d794b bc9657 d3af6b")
    field = .24 * noise(6, 8, 548) + .31 * noise(16, 17, 549) + .27 * noise(37, 42, 550)
    front = Y - 82 + 12 * np.sin((X + 11) / 16) + 6 * np.sin(X / 6)
    growth = .62 * np.exp(-(front / 25) ** 2) * np.clip((Y - 21) / 55, 0, 1) + field
    margin = np.minimum.reduce((X, Y, 127 - X, 127 - Y))
    strength = np.clip((growth - .55) * 3.5, 0, 1) * np.clip((margin - 2) / 9, 0, 1)
    alpha = np.where(strength > .11, 255 * strength, 0)
    rgb = tones(MOSS, .23 + .66 * noise(22, 26, 553) + .22 * noise(42, 37, 552))
    image = image_from(rgb, alpha)
    d = ImageDraw.Draw(image)
    rng = random.Random(554)
    for _ in range(85):
        x, y = rng.randrange(10, 118), rng.randrange(34, 114)
        if alpha[y, x] > 140:
            index = rng.randrange(2, 7)
            leaf(d, x, y, rng.randrange(2, 6), 1, rng.uniform(-3, 0), MOSS[index], MOSS[index + 3])
    fallen = ((18, 58, .74), (41, 98, -.46), (92, 59, -.75), (112, 86, -2.4),
              (68, 104, .58), (32, 42, 1.06), (87, 107, -2.4), (71, 73, .19))
    for index, (x, y, angle) in enumerate(fallen):
        shade = index % 4
        leaf(d, x, y, rng.randrange(7, 12), rng.randrange(2, 4), angle,
             dull[shade], dull[shade + 3], dull[6])
    return image, palette(MOSS, dull, FOLIAGE[3:10:2]), None


def vine_hang():
    bark = band("363638 4d483b 66573e 83694a a18252")
    flower = BLOSSOM[1:10]
    colors = palette(FOLIAGE, bark, flower)
    image = Image.new("RGBA", (SIZE, SIZE))
    d = ImageDraw.Draw(image)
    rng = random.Random(571)
    tendrils = ((17, 52, 8, .8), (35, 82, 11, .4), (58, 112, 13, 1.2),
                (78, 93, 7, -.4), (100, 69, 13, 1.7), (110, 51, 8, -.9))
    for start, end, amp, phase in tendrils:
        stem = [(round(start + amp * np.sin(y / 17 + phase) * (0.48 + y / 150)), y)
                for y in range(7, end)]
        d.line(stem, fill=bark[0], width=3)
        d.line(stem, fill=bark[3])
        for i in range(7, len(stem) - 2, 8):
            x, y = stem[i]
            left = (i // 8) % 2 == 0
            side = -1 if left else 1
            dx, dy = side * rng.randrange(4, 8), rng.randrange(2, 7)
            d.line((x, y, x + dx, y + dy), fill=bark[2])
            light = min(10, max(3, 9 - y // 21 + rng.randrange(-1, 3)))
            length = rng.randrange(7, 14)
            angle = np.arctan2(dy, dx) + rng.uniform(-.27, .27)
            leaf(d, x + dx, y + dy, length, rng.randrange(3, 5), angle,
                 FOLIAGE[light - 3], FOLIAGE[light], FOLIAGE[light + 1])
            leaf(d, x + dx, y + dy, max(4, length - 4), 2, angle - .65,
                 FOLIAGE[light - 2], FOLIAGE[light + 2], None)
        if start in (35, 58, 78, 100):
            x, y = stem[-2]
            d.arc((x - 5, y - 2, x + 8, y + 8), 15, 245, fill=bark[3])
    for x, y, size in ((28, 27, 4), (50, 47, 4), (85, 37, 4), (97, 30, 3),
                       (74, 74, 3), (63, 87, 4), (105, 52, 3), (37, 65, 3)):
        bloom(d, x, y, size, flower[0], flower[3], flower[6], flower[8])
    bbox = image.getbbox()
    # Keep the card within a transparent margin even where a leaf points sideways.
    if bbox[0] < 2 or bbox[2] > 126:
        art = image.crop(bbox)
        art = art.resize((min(124, art.width), art.height), Image.Resampling.NEAREST)
        image = Image.new("RGBA", (SIZE, SIZE))
        image.alpha_composite(art, ((SIZE - art.width) // 2, bbox[1]))
    return image, colors, None


def lab_epoxy_floor():
    epoxy = band("779193 819b9d 8aa3a3 91abaa 97b0ae 9cb4b1 a1b8b4 a6bcb7 aabfba b0c4be b5c8c1 b9cbc4 bed0c7 c3d4ca c8d8ce cddcd2 d2e0d5 d8e4d9 dee8dd")
    cloud = noise(4, 4, 603) - .5
    trowel = noise(7, 11, 604) - .5
    grit = noise(56, 61, 605) - .5
    vein = np.sin(2 * np.pi * (X / SIZE + Y / SIZE + .59 * trowel))
    tone = .54 + .72 * cloud + .27 * trowel + .13 * grit + .09 * vein
    joint = np.abs(periodic_delta(Y, 92))
    tone -= .135 * np.exp(-(joint / .8) ** 2)
    tone += .07 * np.exp(-((periodic_delta(Y, 93)) / 1.2) ** 2)
    pinholes = noise(72, 67, 606) > .94
    tone[pinholes] -= .1
    return image_from(tones(epoxy, tone)), epoxy, mask_from(joint <= 1)


def lab_tile_accent():
    mortar = band("537479 628487 709196 7fa0a0")
    colors = palette(MINT, LIME, mortar)
    layout = ((0, 0, 76, 75, .67), (76, 0, 52, 40, .49), (76, 40, 52, 35, .57),
              (0, 75, 43, 53, .51), (43, 75, 40, 53, .65), (83, 75, 45, 27, .43),
              (83, 102, 45, 26, .48))
    haze = noise(4, 5, 622) - .5
    grain = noise(51, 55, 623) - .5
    structure = np.zeros(X.shape, dtype=bool)
    rgb = tones(mortar, .46 + .29 * haze)
    for left, top, width, height, tone in layout:
        # Offset the tiled layout to keep continuity verifiable through the panels.
        u, v = (X - left - 19) % SIZE, (Y - top - 17) % SIZE
        face = (u < width) & (v < height)
        border = face & ((u == 0) | (v == 0))
        light = face & ((u == 1) | (v == 1))
        bevel = face & ((u == width - 1) | (v == height - 1))
        value = tone + .4 * haze + .16 * grain + .19 * light - .18 * bevel
        rgb[face & ~border] = tones(MINT, value)[face & ~border]
        structure |= border | light | bevel
    # The pale lane bands wrap; their spacing is independent of the slab joints.
    inset_lane = (Y - 61) % SIZE
    lane = (inset_lane < 3) | (inset_lane == 9)
    rgb[lane] = tones(LIME, .46 + .45 * haze + .15 * grain + .12 * (inset_lane == 1))[lane]
    structure |= lane
    return image_from(rgb), colors, mask_from(structure)


def lab_wall():
    colors = palette(MINT, LIME, STEEL[:8])
    panel_x = (X + 3) % 42
    field = .75 + .25 * gleam(28, 26, 101, 45) + .10 * (noise(8, 9, 642) - .5)
    field -= .19 * np.exp(-Y / 6) + .24 * np.exp(-np.abs(Y - 105) / 6)
    field -= .17 * np.exp(-panel_x / 2.2) + .096 * np.exp(-(41 - panel_x) / 5)
    rgb = tones(MINT, field)
    seam = (panel_x == 0) & (Y < 109)
    bevel = (panel_x == 1) & (Y < 109)
    rgb[seam] = tones(MINT, .36 + field * .15)[seam]
    rgb[bevel] = tones(MINT, field + .17)[bevel]
    lower = Y >= 68
    rgb[lower] = tones(MINT, field - .16)[lower]
    stripe = (Y >= 62) & (Y <= 66)
    rgb[stripe] = tones(LIME, .68 + .22 * gleam(39, 63, 94, 9) - .24 * (Y == 66))[stripe]
    rgb[Y == 61] = MINT[-1]
    trim = Y >= 109
    trim_value = .38 + .55 * np.exp(-np.abs(Y - 111) / 5) + .24 * gleam(45, 117, 74, 16)
    trim_value -= .21 * np.exp(-(127 - Y) / 2.8)
    rgb[trim] = tones(STEEL[:8], trim_value)[trim]
    image = image_from(rgb)
    d = ImageDraw.Draw(image)
    d.line((0, 110, 127, 110), fill=STEEL[7])
    d.line((0, 125, 127, 125), fill=STEEL[0])
    for x in (19, 62, 104):
        d.point((x, 116), fill=STEEL[2])
        d.point((x, 117), fill=STEEL[5])
    return image, colors, mask_from(seam | bevel | stripe | (Y == 110) | (Y == 125))


def lab_bench():
    cabinet = band("161d2b 1e2836 293543 344451 3f505b 4b5d66 596c72 687c80 7d908c")
    tag = band("578b7b 80a895 9dbb9e c8d4b0 e5dec5")
    signal = band("ba8060 eab47a")
    colors = palette(cabinet, STEEL, tag, signal)
    cloud = .24 * gleam(36, 31, 80, 72) + .13 * (noise(7, 51, 658) - .5)
    image = image_from(tones(cabinet, .17 + cloud))
    d = ImageDraw.Draw(image)
    d.rounded_rectangle((5, 11, 122, 121), 4, fill=cabinet[0])
    paint_patch(image, (7, 13, 120, 116), cabinet, .36 + cloud, 3)
    for y, identifier in ((26, "A1"), (52, "A2"), (78, "B3")):
        d.rounded_rectangle((12, y, 67, y + 22), 2, fill=cabinet[0])
        paint_patch(image, (13, y + 1, 66, y + 20), cabinet,
                    .36 + cloud + .12 * gleam(30, y + 6, 27, 13), 2)
        d.line((15, y + 1, 64, y + 1), fill=cabinet[6])
        d.line((16, y + 20, 63, y + 20), fill=cabinet[1])
        inset(d, (27, y + 8, 56, y + 15), cabinet[0], STEEL[4], STEEL[9], 3)
        d.line((33, y + 12, 53, y + 12), fill=STEEL[6])
        d.rectangle((16, y + 5, 25, y + 13), fill=tag[3])
        lettering(d, (17, y + 6), identifier, cabinet[1], 7)
    d.rounded_rectangle((71, 26, 116, 101), 3, fill=cabinet[0])
    paint_patch(image, (72, 27, 115, 99), cabinet,
                .32 + cloud + .17 * gleam(77, 50, 7, 57), 2)
    d.line((74, 28, 113, 28), fill=cabinet[6])
    d.line((74, 31, 74, 96), fill=cabinet[5])
    inset(d, (77, 57, 85, 82), cabinet[0], STEEL[4], STEEL[8])
    d.line((81, 61, 81, 77), fill=STEEL[9], width=2)
    inset(d, (84, 36, 109, 50), cabinet[1], tag[1], tag[4])
    lettering(d, (86, 39), "REAG", cabinet[1])
    d.line((87, 47, 106, 47), fill=tag[3])
    d.polygon(((101, 78), (107, 89), (95, 89)), fill=signal[0], outline=signal[1])
    d.line((101, 81, 101, 84), fill=cabinet[1])
    d.point((101, 87), fill=cabinet[1])
    for y in (105, 108, 111):
        d.line((81, y, 110, y), fill=cabinet[0])
        d.line((83, y + 1, 108, y + 1), fill=cabinet[5])
    paint_patch(image, (2, 8, 125, 21), cabinet, .23 + cloud + .31 * (Y < 15), 3)
    d.line((5, 9, 122, 9), fill=cabinet[8])
    d.line((5, 18, 122, 18), fill=cabinet[0], width=2)
    d.line((7, 21, 120, 21), fill=cabinet[6])
    return image, colors, None


def bio_tank():
    frame = band("112630 193642 254a52 346262 4a7a73 71958a")
    liquid = band("173f3d 1b5147 22634f 2a7654 398c5d 4aa368 62b974 7dcc84 98dc97 b6e9ac d6f4c0 e9f8d4")
    plant = band("133b39 19483b 205943 2d6c47 3b824a 58a05b 83be6d b0d789")
    colors = palette(frame, liquid, plant)
    image = image_from(tones(frame, .12 + .55 * gleam(62, 58, 59, 72)))
    d = ImageDraw.Draw(image)
    d.rounded_rectangle((7, 9, 120, 120), 16, fill=frame[0], outline=frame[4])
    waterline = 33 + 3.2 * np.sin(np.pi * (X - 19) / 98)
    field = .11 + .56 * gleam(58, 73, 48, 43) + .20 * gleam(33, 49, 17, 48)
    field += .13 * (noise(9, 11, 677) - .5) + .09 * gleam(72, 105, 38, 12)
    field -= .46 * (Y < waterline)
    field += .29 * np.exp(-((Y - waterline - 1) / 2.15) ** 2)
    paint_patch(image, (12, 15, 115, 112), liquid, field, 11)
    d.arc((13, 15, 114, 45), 194, 344, fill=liquid[4])
    d.arc((14, 81, 113, 111), 12, 167, fill=liquid[8])
    d.line(((16, 29), (14, 48), (14, 88), (20, 99)), fill=liquid[9], width=2)
    d.line((21, 39, 21, 77), fill=liquid[8])
    d.line((110, 29, 110, 98), fill=liquid[4], width=2)
    d.line((105, 39, 105, 81), fill=liquid[7])

    stem = ((62, 93), (60, 84), (62, 74), (61, 63), (65, 51))
    d.line(stem, fill=plant[0], width=4)
    d.line(stem, fill=plant[4])
    for x, y, length, width, angle in ((62, 75, 27, 7, -2.62), (61, 68, 26, 8, -.96),
                                        (65, 53, 18, 6, -1.97), (60, 85, 20, 5, -.38),
                                        (61, 86, 15, 4, 2.64)):
        leaf(d, x, y, length, width, angle, plant[0], plant[3], plant[6])
    d.line(((62, 91), (60, 97), (54, 102), (56, 106)), fill=plant[3])
    d.line(((61, 94), (67, 99), (66, 103)), fill=plant[4])
    d.line(((61, 97), (60, 102), (62, 106)), fill=plant[4])
    bubbles = ((29, 55, 3), (35, 67, 2), (40, 91, 3), (29, 81, 4), (44, 56, 2),
               (81, 48, 3), (87, 75, 5), (91, 52, 2), (90, 90, 3), (77, 97, 2),
               (53, 97, 2), (75, 60, 2), (51, 45, 1), (42, 78, 1), (96, 81, 1),
               (50, 85, 1), (32, 45, 1), (82, 86, 1))
    for x, y, radius in bubbles:
        d.ellipse((x - radius, y - radius, x + radius, y + radius), outline=liquid[6])
        d.point((x - radius + 1, y - radius), fill=liquid[11])
    for y in range(44, 96, 5):
        d.line((104 if y % 10 == 4 else 101, y, 109, y), fill=liquid[8])
    inset(d, (10, 4, 117, 19), frame[0], frame[2], frame[5], 4)
    inset(d, (10, 109, 117, 124), frame[0], frame[2], frame[5], 4)
    for x in (17, 110):
        d.line((x, 7, x, 14), fill=frame[4])
        d.line((x, 112, x, 120), fill=frame[4])
    lettering(d, (38, 8), "SPECIMEN  07", liquid[10], 9)
    d.rectangle((23, 113, 41, 117), fill=frame[1])
    d.line((25, 115, 36, 115), fill=liquid[7])
    for x in (89, 94, 99):
        d.point((x, 115), fill=liquid[9])
    return image, colors, None


def lab_whiteboard():
    frame = band("33434e 475f67 607a80 7c9595 9dad9f b5bdac")
    chalk = band("829791 99aaa1 b0beb1 c1cec1 ced8c9 dbe2d3 e5eadd eef0e2 f6f3e4")
    ink = band("416f6b 547f78 699c8b 83b19b 596b90 798eb0 9a6480 bd8092 dfa0a3")
    note = band("b58a5d e1b570 f3d397 b9ce89")
    colors = palette(frame, chalk, ink, note)
    image = Image.new("RGBA", (SIZE, SIZE))
    d = ImageDraw.Draw(image)
    for x in (19, 103):
        d.rounded_rectangle((x, 19, x + 6, 37), 2, fill=frame[1])
        d.point((x + 3, 22), fill=frame[5])
    d.rounded_rectangle((4, 26, 124, 100), 5, fill=frame[0])
    paint_patch(image, (5, 25, 122, 98), frame, .22 + .64 * gleam(21, 45, 101, 71), 4)
    d.line((9, 26, 117, 26), fill=frame[5])
    board = .77 + .30 * gleam(35, 48, 65, 48) + .12 * (noise(14, 10, 692) - .5)
    board -= .15 * np.exp(-((Y - 91) / 5) ** 2)
    paint_patch(image, (8, 29, 119, 93), chalk, board, 2)
    d.line((10, 30, 117, 30), fill=chalk[-1])
    d.line((9, 92, 118, 92), fill=chalk[1])

    lettering(d, (14, 36), "ROOT DNA", ink[0])
    lettering(d, (70, 36), "FIELD", ink[4])
    d.line((14, 44, 44, 44), fill=ink[3])
    d.line((70, 44, 92, 44), fill=ink[5])
    helix = [(x, 58 + round(6 * np.sin((x - 17) / 5))) for x in range(15, 61)]
    for x, y in helix[2::4]:
        d.line((x, y, x, 116 - y), fill=ink[5])
    d.line(helix, fill=ink[0])
    d.line([(x, 116 - y) for x, y in helix], fill=ink[6])
    d.line(((34, 85), (35, 76), (34, 71)), fill=ink[0])
    leaf(d, 35, 78, 11, 3, -.71, ink[0], ink[2])
    leaf(d, 34, 77, 11, 3, -2.62, ink[0], ink[3])
    d.arc((27, 80, 41, 89), 5, 170, fill=ink[1])
    d.line((14, 83, 25, 83), fill=ink[2])
    d.line((45, 79, 58, 79), fill=ink[4])
    d.line((46, 83, 55, 83), fill=ink[5])
    d.line(((70, 48), (70, 70), (112, 70)), fill=chalk[1])
    d.line(((71, 61), (78, 61), (82, 57), (85, 66), (89, 50), (94, 64),
            (98, 55), (102, 62), (111, 59)), fill=ink[4])
    d.line((74, 64, 84, 64), fill=ink[5])
    d.point((89, 49), fill=ink[6])
    for polygon, color, writing in ((((69, 74), (82, 74), (83, 87), (71, 89)), note[2], note[0]),
                                     (((88, 77), (102, 75), (104, 87), (91, 88)), note[3], ink[2]),
                                     (((100, 34), (112, 32), (114, 43), (102, 45)), ink[8], ink[6])):
        d.polygon(polygon, fill=color)
        px, py = polygon[0]
        d.line((px + 3, py + 4, px + 9, py + 4), fill=writing)
        d.line((px + 4, py + 7, px + 8, py + 7), fill=writing)
    inset(d, (26, 96, 106, 104), frame[0], frame[1], frame[5], 3)
    for x, color in ((34, ink[6]), (51, ink[4]), (72, ink[1])):
        d.line((x, 99, x + 13, 99), fill=chalk[7], width=2)
        d.line((x + 9, 99, x + 13, 99), fill=color, width=2)
    return image, colors, None


def lab_spill():
    fluid = band("22584d 2e7356 3f8d5e 57a66a 73bd7c 94d291 b4e0a1 d6efb7")
    colors = palette(fluid, HAZARD_DARK, HAZARD_GOLD)
    # Mark the corners of a foreshortened floor area without obscuring the spill.
    corners = ((20, 24), (108, 24), (121, 97), (7, 97))
    tape = Image.new("L", (SIZE, SIZE))
    d = ImageDraw.Draw(tape)
    for index, (x, y) in enumerate(corners):
        next_x, next_y = corners[(index + 1) % 4]
        prev_x, prev_y = corners[index - 1]
        left = (round(x + .22 * (next_x - x)), round(y + .22 * (next_y - y)))
        right = (round(x + .22 * (prev_x - x)), round(y + .22 * (prev_y - y)))
        d.line((left, (x, y), right), fill=255, width=7, joint="curve")
    d.line((44, 97, 84, 97), width=6, fill=255)
    taped = np.asarray(tape) > 0
    paint = hazard_paint(701)
    stripes = (X - .85 * Y) % 14 < 7
    paint_rgb = np.where(stripes[..., None], tones(HAZARD_GOLD, paint), tones(HAZARD_DARK, paint))
    paint_rgb[taped & stripes & (Y <= 23)] = HAZARD_GOLD[9]
    paint_rgb[taped & ~stripes & (Y >= 98)] = HAZARD_DARK[0]
    image = image_from(paint_rgb, taped * 255)
    largest = gleam(58, 61, 27, 16)
    largest += .45 * gleam(78, 72, 28, 13) + .43 * gleam(43, 70, 16, 12)
    coat = largest + .30 * (noise(15, 20, 703) - .5)
    glow = np.exp(-((coat - .41) / .12) ** 2)
    body = (coat > .43) & (X > 17) & (X < 110) & (Y > 29) & (Y < 93)
    shade = .22 + .49 * glow + .38 * noise(10, 13, 704) + .13 * (noise(44, 39, 706) - .5)
    alpha = np.where(body, 255, np.where(coat > .30, 80 * glow, 0))
    image.alpha_composite(image_from(tones(fluid, shade), alpha))
    d = ImageDraw.Draw(image)
    for x, y, radius in ((34, 48, 2), (91, 49, 2), (99, 76, 2), (49, 81, 3),
                         (48, 59, 3), (60, 52, 2), (67, 66, 3), (79, 73, 2), (53, 71, 1)):
        d.ellipse((x - radius, y - 1, x + radius, y + 1), outline=fluid[5])
        d.point((x, y - 1), fill=fluid[7])
    for x, y in ((25, 56), (105, 61), (35, 79), (80, 43)):
        d.ellipse((x - 2, y - 1, x + 2, y + 1), fill=fluid[2])
        d.point((x - 1, y - 1), fill=fluid[6])
    return image, colors, None


def unexplored_floor():
    drift = noise(4, 4, 727) - .5
    cloud = noise(9, 7, 728) - .5
    grain = noise(38, 34, 729) - .5
    striation = np.sin(2 * np.pi * ((Y + 2 * X) / SIZE + .68 * cloud))
    tide = .35 + .50 * drift + .22 * cloud + .15 * grain + .105 * striation
    tide += .20 * np.exp(-((drift + .22 * cloud + .15 * striation - .12) / .105) ** 2)
    tide += .10 * np.exp(-((drift + .13 * cloud + .075 * striation - .28) / .085) ** 2)
    ground = tones(DUSK, tide)
    spark = (noise(71, 64, 730) > .87) & (tide > .33)
    ground[spark] = tones(DUSK, tide + .22)[spark]
    return image_from(ground), DUSK, None


def unexplored_wall():
    mist = noise(3, 4, 746) - .5
    rock = noise(8, 13, 747) - .5
    mineral = noise(32, 48, 748) - .5
    drift = Y + 4 * np.sin(2 * np.pi * X / SIZE) + 21 * mist
    sediment = np.sin(2 * np.pi * (drift * 3 / SIZE + .28 * rock))
    strata = np.sin(2 * np.pi * (drift * 8 / SIZE + .55 * rock))
    field = .29 + .48 * mist + .23 * rock + .16 * mineral + .13 * sediment + .07 * strata
    # A diffuse mineral vein bends through the border on a periodic curve.
    vein = np.abs(periodic_delta(drift, 45))
    field += .27 * np.exp(-(vein / 9) ** 2) + .13 * np.exp(-((vein - 3) / 2) ** 2)
    spores = (noise(65, 66, 749) > .89) & (field > .35)
    rgb = tones(DUSK, field)
    rgb[spores] = tones(DUSK, field + .26)[spores]
    return image_from(rgb), DUSK, None


GARDEN_ASSETS = (
    Asset("Tex_F2A_GardenSoilMoss", "Wet Garden Soil", garden_soil, tileable=True),
    Asset("Tex_F2A_SteppingStones", "Mossy Stepping Stones", stepping_stones, tileable=True),
    Asset("Tex_F2A_ConservatoryWall", "Conservatory Wall", conservatory_wall),
    Asset("Tex_Prop_FlowerBasket", "Wicker Flower Basket", flower_basket),
    Asset("Tex_Prop_GardenBush", "Flowering Garden Bush", garden_bush, "cutout"),
    Asset("Tex_Prop_GardenBench", "Garden Workbench", garden_bench, horizontal=True),
    Asset("Decal_F2A_MossCreep", "Creeping Moss and Leaves", moss_creep, "soft"),
    Asset("Decal_F2A_VineHang", "Hanging Ivy", vine_hang, "cutout"),
)
LAB_ASSETS = (
    Asset("Tex_F2B_LabEpoxyFloor", "Poured Epoxy Floor", lab_epoxy_floor, tileable=True),
    Asset("Tex_F2B_LabTileAccent", "Lab Zone Floor Panels", lab_tile_accent, tileable=True),
    Asset("Tex_F2B_LabWall", "Lab Wall", lab_wall),
    Asset("Tex_Prop_LabBench", "Acid-Resistant Lab Bench", lab_bench, horizontal=True),
    Asset("Tex_Prop_BioTank", "Botanical Culture Tank", bio_tank),
    Asset("Decal_F2B_LabWhiteboard", "Research Whiteboard", lab_whiteboard, "cutout"),
    Asset("Decal_F2B_LabSpill", "Culture Spill", lab_spill, "soft"),
)
UNEXPLORED_ASSETS = (
    Asset("Tex_F2_UnexploredFloor", "Unexplored Floor", unexplored_floor, tileable=True),
    Asset("Tex_F2_UnexploredWall", "Unexplored Wall", unexplored_wall, tileable=True, horizontal=True),
)
ASSETS = GARDEN_ASSETS + LAB_ASSETS + UNEXPLORED_ASSETS


def preview_board():
    groups = (
        ("0F Bedroom / 1F Office", "#edaf99", OFFICE_OUTPUT, OFFICE_ASSETS),
        ("2A Conservatory", "#afd48d", OUTPUT, GARDEN_ASSETS),
        ("2B Research Lab", "#a5cdc8", OUTPUT, LAB_ASSETS),
        ("2F Unexplored", "#87baac", OUTPUT, UNEXPLORED_ASSETS),
    )
    tile_size, margin, gap, pitch, top = 2 * SIZE, 24, 19, 325, 132
    columns = 6
    width = margin * 2 + columns * tile_size + (columns - 1) * gap
    rows = (len(OFFICE_ASSETS) + len(ASSETS) + columns - 1) // columns
    height = top + (rows - 1) * pitch + tile_size + 47
    board = Image.new("RGB", (width, height), "#151d24")
    d = ImageDraw.Draw(board)
    title = ImageFont.load_default(size=31)
    heading = ImageFont.load_default(size=22)
    label = ImageFont.load_default(size=16)
    caption = ImageFont.load_default(size=13)
    d.text((margin, 18), "Chu2uDungeon  /  Biome Texture Review", font=title, fill="#f1ebdf")
    d.text((margin, 60), "23 original textures  /  128 × 128 source  /  nearest-neighbor 2× preview", font=label, fill="#b9c9cd")
    check = Image.new("RGBA", (tile_size, tile_size), "#868d8c")
    squares = ImageDraw.Draw(check)
    for y in range(0, tile_size, 16):
        for x in range(0, tile_size, 16):
            if (x // 16 + y // 16) % 2:
                squares.rectangle((x, y, x + 15, y + 15), fill="#a2a6a1")

    start = 0
    for name, accent, folder, assets in groups:
        for i, asset in enumerate(assets, start):
            x = margin + (tile_size + gap) * (i % columns)
            y = top + pitch * (i // columns)
            if i == start:
                d.text((x, y - 30), name, font=heading, fill=accent)
            with Image.open(folder / f"{asset.name}.png") as texture:
                count, levels, _ = verify_texture(asset, texture)
                enlarged = texture.resize((tile_size, tile_size), Image.Resampling.NEAREST)
            board.paste(Image.alpha_composite(check, enlarged).convert("RGB"), (x, y))
            d.rectangle((x - 1, y - 1, x + tile_size, y + tile_size), outline=accent)
            d.text((x, y + tile_size + 5), asset.label, font=label, fill="#f1ebdf")
            if asset.tileable:
                note = "Seamless XY"
            elif levels == 1:
                note = "Opaque"
            else:
                note = "Binary alpha" if levels == 2 else "Transparent / soft alpha"
            d.text((x, y + tile_size + 25), f"{count} RGB colors  /  {note}", font=caption, fill="#b9c9cd")
        start += len(assets)
    return board


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--preview", action="store_true", help="Also review the six existing F0/F1 outputs")
    args = parser.parse_args()
    generate(ASSETS, OUTPUT, first_seed=3200)
    if args.preview:
        REVIEW_BOARD.parent.mkdir(parents=True, exist_ok=True)
        preview_board().save(REVIEW_BOARD, optimize=True)
        print(f"Preview saved to {REVIEW_BOARD}")


if __name__ == "__main__":
    main()
