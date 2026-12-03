"""Paint six original bedroom and office props at native pixel resolution."""

from __future__ import annotations

import random
from dataclasses import dataclass
from typing import Callable

import numpy as np
from PIL import Image, ImageDraw, ImageFont

from cluster_stipple_pixelizer import cluster_stipple_pixelize
from generate_bedroom_office_textures import (
    OUTPUT, SIZE, X, Y, image_from, mask_from, noise, palette, tones,
)


@dataclass(frozen=True)
class Asset:
    name: str
    label: str
    paint: Callable
    alpha: str = "opaque"
    tileable: bool = False
    horizontal: bool = False


def band(colors):
    return palette(accents=colors)


def gleam(x, y, rx, ry):
    return np.exp(-(((X - x) / rx) ** 2 + ((Y - y) / ry) ** 2))


def paint_patch(image, box, colors, field, radius=0):
    """Paste a shaded face with a crisp, rounded structural outline."""
    mask = Image.new("L", (SIZE, SIZE))
    ImageDraw.Draw(mask).rounded_rectangle(box, radius=radius, fill=255)
    image.paste(image_from(tones(colors, np.broadcast_to(field, X.shape))), mask=mask)


def lettering(draw, at, text, color, size=8):
    draw.fontmode = "1"
    draw.text(at, text, font=ImageFont.load_default(size=size), fill=color, anchor="lt")


def inset(draw, box, outline, body, top, radius=2):
    x0, y0, x1, y1 = box
    draw.rounded_rectangle(box, radius, fill=outline)
    draw.rounded_rectangle((x0 + 1, y0 + 1, x1 - 1, y1 - 2), max(0, radius - 1), fill=body)
    draw.line((x0 + radius, y0 + 1, x1 - radius, y0 + 1), fill=top)


def place(image, prop, at, angle=0):
    if angle:
        prop = prop.rotate(angle, Image.Resampling.NEAREST, expand=True)
    image.alpha_composite(prop, (at[0] - prop.width // 2, at[1] - prop.height // 2))


def vending_machine():
    navy = band("16192d 202941 2f3e56 405871 566f87")
    lacquer = band("422638 602838 84313e a54348 c75c5b e9806a f5ab86")
    glass = band("203a52 28516b 3a6e88 4b91a5 71b8c3 a7ded7 e1f4d9")
    labels = band("ad638c e398ae b18cb8 b7cc76 f2cf77 dc9059")
    colors = palette(navy, lacquer, glass, labels)
    body_light = .34 + .52 * gleam(30, 15, 75, 124) + .075 * noise(15, 8, 201)
    image = image_from(tones(navy, .18 + .44 * gleam(67, 72, 89, 86)))
    d = ImageDraw.Draw(image)
    d.rounded_rectangle((4, 2, 124, 127), 10, fill=navy[0], outline=navy[3])
    paint_patch(image, (7, 4, 118, 125), lacquer, body_light, 8)
    d.line((13, 6, 107, 6, 115, 10), fill=lacquer[5])
    d.line((8, 18, 8, 113), fill=lacquer[4])
    d.rectangle((9, 95, 118, 98), fill=lacquer[1])
    d.rounded_rectangle((12, 11, 115, 27), 4, fill=navy[1], outline=lacquer[6])
    d.ellipse((19, 14, 28, 23), fill=labels[4])
    d.line((21, 19, 25, 16, 24, 21, 28, 18), fill=lacquer[3])
    lettering(d, (34, 14), "SODA  CLUB", glass[6], 11)
    d.line((90, 16, 107, 16), fill=glass[3])
    d.line((95, 21, 107, 21), fill=lacquer[4])

    d.rounded_rectangle((11, 30, 92, 96), 4, fill=navy[0], outline=lacquer[5])
    paint_patch(image, (14, 33, 89, 93), glass, .12 + .50 * gleam(20, 39, 70, 82), 2)
    d.line((16, 34, 87, 34), fill=glass[5])
    cans = ((lacquer[2], lacquer[4], labels[1]), (glass[2], glass[4], glass[6]),
            (glass[2], labels[3], glass[6]), (lacquer[3], labels[5], labels[4]),
            (navy[3], labels[2], labels[1]), (lacquer[2], labels[0], labels[1]))
    selection = ((0, 0, 2, 1, 4, 3, 3), (4, 4, 3, 5, 1, 2, 2),
                 (1, 2, 2, 0, 3, 3, 5), (5, 3, 4, 4, 1, 0, 2))
    for row, choices in enumerate(selection):
        y = 37 + row * 14
        for column, choice in enumerate(choices):
            x = 17 + column * 10
            dark, mid, light = cans[choice]
            d.rounded_rectangle((x, y, x + 7, y + 10), 2, fill=dark)
            d.rectangle((x + 1, y + 2, x + 5, y + 8), fill=mid)
            d.line((x + 1, y + 3, x + 1, y + 7), fill=light)
            d.line((x + 1, y, x + 6, y), fill=glass[5])
            d.line((x + 3, y + 6, x + 5, y + 5), fill=light)
        d.line((16, y + 11, 87, y + 11), fill=glass[4])
        d.line((16, y + 12, 87, y + 12), fill=navy[1])
    for x, y in ((69, 34), (78, 36)):
        d.line((x, y, x - 13, y + 20), fill=glass[5])
    d.line((87, 39, 87, 91), fill=glass[3])

    inset(d, (95, 32, 114, 95), navy[0], navy[2], navy[4], 3)
    inset(d, (98, 39, 111, 48), navy[1], glass[1], glass[3])
    d.line((101, 44, 108, 44), fill=labels[3])
    d.rounded_rectangle((99, 52, 110, 63), 2, fill=navy[4])
    d.line((104, 54, 104, 60), fill=navy[0], width=2)
    for y in (68, 75, 82):
        d.rectangle((99, y, 103, y + 3), fill=navy[4])
        d.rectangle((106, y, 110, y + 3), fill=glass[2])
    d.point((109, 89), fill=labels[1])
    inset(d, (18, 101, 94, 119), navy[0], navy[2], lacquer[5], 4)
    d.rounded_rectangle((24, 105, 88, 114), 2, fill=navy[0])
    d.line((25, 115, 86, 115), fill=navy[4])
    d.polygon(((100, 105), (110, 105), (105, 112)), fill=lacquer[6])
    return image, colors, None


def bookshelf():
    wood = band("2b2432 3d2b35 54363a 6c433c 864f40 a46345 bc794c d49058 e6a967 f3bd7e f6d99d")
    paper = band("6f7588 a3a4a4 d2bfaa f9e3ba")
    ornaments = band("49687b 659ca3 91c5bb 627854 94a862 d2d482 775779 a47b9b c86975 e99a91 e5ba71")
    colors = palette(wood, paper, ornaments)
    grain = .25 * (noise(5, 44, 221) - .5) + .12 * (noise(8, 90, 222) - .5)
    image = image_from(tones(wood, .21 + grain + .16 * gleam(48, 45, 74, 90)))
    d = ImageDraw.Draw(image)

    def books(start, end, floor, rng):
        x = start
        while x + 3 < end:
            width = min(end - x - 1, rng.randint(4, 8))
            height = rng.randint(11, 20)
            top = floor - height
            hue = rng.choice(ornaments)
            d.rectangle((x, top, x + width, floor - 1), fill=wood[1])
            d.rectangle((x + 1, top + 1, x + width - 1, floor - 2), fill=hue)
            d.line((x + 1, top, x + width - 1, top), fill=paper[3])
            d.line((x + 1, floor - 5, x + width - 1, floor - 5), fill=paper[2])
            if width >= 6:
                d.line((x + 2, top + 4, x + 2, top + 7), fill=paper[3])
            x += width + 1

    def cat(x, y):
        d.ellipse((x - 6, y + 7, x + 11, y + 10), fill=wood[0])
        d.arc((x + 4, y - 1, x + 15, y + 9), 185, 362, fill=ornaments[6], width=3)
        d.ellipse((x - 5, y, x + 8, y + 8), fill=ornaments[6])
        d.ellipse((x - 9, y - 10, x + 7, y + 4), fill=ornaments[0])
        d.polygon(((x - 9, y - 5), (x - 8, y - 14), (x - 2, y - 8),
                   (x + 4, y - 13), (x + 7, y - 5)), fill=ornaments[6])
        d.ellipse((x - 7, y - 8, x + 4, y + 1), fill=ornaments[1])
        d.point(((x - 4, y - 4), (x + 1, y - 4)), fill=wood[0])
        d.point((x - 1, y - 2), fill=ornaments[9])
        d.point((x + 4, y + 5), fill=ornaments[10])

    def figure_box(x, y, tint):
        d.rectangle((x, y, x + 19, y + 19), fill=tint, outline=wood[1])
        d.rectangle((x + 2, y + 4, x + 15, y + 15), fill=ornaments[0], outline=paper[2])
        d.ellipse((x + 6, y + 5, x + 11, y + 10), fill=paper[3])
        d.polygon(((x + 9, y + 9), (x + 13, y + 14), (x + 5, y + 14)), fill=ornaments[7])
        d.line((x + 16, y + 5, x + 16, y + 14), fill=paper[3])
        d.line((x + 3, y + 17, x + 9, y + 17), fill=wood[2])

    rng = random.Random(223)
    for row, floor in enumerate((31, 60, 89, 118)):
        cavity = (Y >= floor - 25) & (Y < floor)
        value = .20 + grain + .22 * gleam(63, floor - 12, 61, 10) - .1 * np.exp(-np.abs(Y - floor + 24) / 3)
        image.paste(image_from(tones(wood, value)), mask=mask_from(cavity))
        if row == 0:
            books(13, 48, floor, rng)
            figure_box(50, 11, ornaments[8])
            books(77, 116, floor, rng)
        elif row == 1:
            books(13, 49, floor, rng)
            cat(61, floor - 10)
            books(83, 116, floor, rng)
            d.line((61, 35, 61, 37), fill=ornaments[10])
            d.point(((60, 36), (62, 36), (78, 41)), fill=paper[3])
        elif row == 2:
            figure_box(14, 69, ornaments[4])
            books(40, 80, floor, rng)
            inset(d, (86, 69, 109, 87), wood[0], ornaments[7], paper[3])
            d.polygon(((88, 84), (95, 75), (99, 80), (104, 73), (107, 84)), fill=paper[3])
            d.line((91, 88, 112, 88), fill=wood[5])
        else:
            for i, (left, right) in enumerate(((14, 39), (17, 41), (13, 37))):
                y = floor - 5 - i * 4
                d.rectangle((left, y, right, y + 3), fill=ornaments[2 + i * 2])
                d.line((left + 3, y + 1, right - 1, y + 1), fill=paper[2])
            books(45, 87, floor, rng)
            figure_box(92, 98, ornaments[1])
        paint_patch(image, (4, floor, 123, floor + 4), wood,
                    .69 + grain + .15 * (Y == floor) - .24 * (Y == floor + 4))
        d.line((9, floor + 1, 116, floor + 1), fill=wood[8])

    for left, right in ((3, 10), (118, 124)):
        face = .50 + .28 * (X - left) / (right - left) + .17 * (noise(6, 11, 224) - .5)
        paint_patch(image, (left, 3, right, 126), wood, face, 2)
        d.line((left + 1, 10, left + 1, 119), fill=wood[7])
    inset(d, (2, 2, 125, 8), wood[2], wood[7], wood[10], 3)
    inset(d, (2, 122, 125, 127), wood[1], wood[5], wood[8], 2)
    return image, colors, None


def sofa_lounge():
    blue = band("222938 333d50 404d61 4b5d72 53667b 607387 708396 8192a3 92a1ad a3aeb5 b1baba")
    cream = band("776b70 928179 a08d80 b39d8a c7af96 d9c2a6 e6cfb0 efdbbd f7e8cf")
    wood = band("32262e 514047 745744 9c7557")
    colors = palette(blue, cream, wood)
    weave = .20 * (noise(52, 61, 241) - .5) + .085 * (noise(39, 15, 242) - .5)
    image = image_from(tones(blue, .08 + .27 * gleam(33, 37, 120, 66) + weave * .27))
    d = ImageDraw.Draw(image)
    d.ellipse((4, 108, 125, 125), fill=blue[0])
    for x in (16, 102):
        d.polygon(((x, 106), (x + 12, 106), (x + 10, 121), (x + 2, 121)), fill=wood[1])
        d.line((x + 3, 110, x + 4, 119), fill=wood[3], width=2)
    d.rounded_rectangle((4, 39, 123, 112), 12, fill=blue[0])
    paint_patch(image, (7, 84, 120, 109), blue, .33 + weave + .21 * gleam(51, 92, 111, 7), 8)
    d.arc((8, 88, 119, 108), 11, 169, fill=blue[2])
    for left in (14, 64):
        cx = left + 25
        d.rounded_rectangle((left - 1, 13, left + 51, 79), 12, fill=blue[1])
        fold = np.exp(-((X - left - 5 - .24 * (Y - 43)) / 2.5) ** 2) * np.exp(-((Y - 51) / 24) ** 2)
        field = .41 + .50 * gleam(cx - 6, 31, 31, 38) + weave - .23 * fold
        field -= .23 * np.exp(-((Y - 72) / 11) ** 2)
        paint_patch(image, (left, 14, left + 49, 76), blue, field, 11)
        d.arc((left + 1, 15, left + 48, 42), 182, 345, fill=blue[8])
        d.arc((left + 1, 48, left + 48, 76), 15, 161, fill=blue[3])
        d.line((left + 12, 16, left + 35, 16), fill=blue[9])

    d.polygon(((20, 45), (25, 29), (33, 27), (51, 34), (54, 53), (47, 62), (23, 62)), fill=blue[2])
    cushion_mask = Image.new("L", image.size)
    ImageDraw.Draw(cushion_mask).polygon(((21, 46), (26, 31), (34, 28), (50, 35),
                                          (53, 53), (47, 60), (24, 60)), fill=255)
    pillow_fold = np.exp(-((Y - (55 - .34 * (X - 30))) / 2.5) ** 2) * gleam(25, 53, 11, 16)
    image.paste(image_from(tones(cream, .35 + .64 * gleam(35, 39, 18, 20) + weave - .28 * pillow_fold)),
                mask=cushion_mask)
    d.line(((23, 45), (27, 33), (34, 30), (48, 36)), fill=cream[8])
    d.line(((24, 55), (27, 59), (45, 58), (50, 54)), fill=cream[2])

    for left in (14, 64):
        d.rounded_rectangle((left - 1, 66, left + 51, 96), 9, fill=blue[1])
        field = .40 + .53 * gleam(left + 22, 73, 37, 14) + weave
        field -= .22 * np.exp(-((Y - 86 - 2 * np.sin(X / 12)) / 3) ** 2)
        paint_patch(image, (left, 66, left + 49, 94), blue, field, 8)
        d.line((left + 8, 68, left + 41, 68), fill=blue[8])
        d.line((left + 4, 88, left + 12, 90, left + 39, 90, left + 46, 88), fill=blue[9])
        for x in range(left + 12, left + 40, 5):
            d.line((x, 92, x + 1, 92), fill=blue[6])
    for left in (3, 106):
        d.rounded_rectangle((left - 1, 51, left + 19, 105), 9, fill=blue[1])
        paint_patch(image, (left, 51, left + 17, 104), blue,
                    .31 + .57 * gleam(left + 5, 59, 12, 27) + weave, 8)
        d.arc((left + 1, 53, left + 15, 72), 187, 342, fill=blue[9])
    return image, colors, None


def water_cooler():
    shade = band("273442 344859 456075 577687 6e8b99")
    blue = band("2d5975 387791 4a92a7 62aebe 80c6cf a3dce0 c7edeb")
    white = band("677e8a 8199a5 9fb2b9 b5c7cc c8d6d6 d9e4e0 e8eeeb f8f5e7")
    red = band("703947 a94d56 d97172 f4a78e")
    colors = palette(shade, blue, white, red)
    image = image_from(tones(shade, .17 + .68 * gleam(51, 59, 69, 87) + .10 * noise(9, 7, 261)))
    d = ImageDraw.Draw(image)
    d.rounded_rectangle((24, 56, 105, 127), 8, fill=shade[0])
    paint_patch(image, (26, 54, 101, 125), white, .42 + .60 * gleam(36, 72, 55, 77), 7)
    d.line((34, 56, 95, 56), fill=white[-1])
    d.line((29, 63, 29, 113), fill=white[-1])
    d.line((97, 75, 97, 118), fill=white[1])
    inset(d, (33, 67, 90, 109), white[1], shade[3], white[-1], 4)
    paint_patch(image, (35, 70, 88, 105), shade, .31 + .49 * gleam(57, 92, 39, 23), 2)
    d.rounded_rectangle((38, 98, 84, 106), 2, fill=shade[1])
    for x in range(42, 82, 4):
        d.line((x, 101, x + 1, 103), fill=white[1])
    for x, tap in ((49, red), (72, blue[1:5])):
        inset(d, (x - 6, 74, x + 7, 81), tap[0], tap[2], tap[3])
        d.rectangle((x - 2, 80, x + 3, 88), fill=white[3])
        d.line((x, 82, x, 89), fill=white[-1])
        d.line((x - 2, 89, x + 3, 89), fill=shade[0])
    for x in (49, 55, 61, 67):
        d.line((x, 116, x + 3, 116), fill=white[0])
    inset(d, (100, 69, 115, 107), shade[0], shade[2], white[3], 3)
    for y in (76, 81, 86, 91):
        d.polygon(((103, y), (112, y), (110, y + 6), (105, y + 6)), fill=white[4])
        d.line((103, y, 112, y), fill=white[-1])
    d.line((103, 100, 112, 100), fill=blue[2])

    jug = ((48, 4), (77, 4), (86, 8), (91, 17), (91, 41), (86, 48),
           (72, 51), (72, 56), (51, 56), (51, 51), (39, 48), (34, 41),
           (34, 16), (39, 8))
    mask = Image.new("L", image.size)
    ImageDraw.Draw(mask).polygon(jug, fill=255)
    waterline = 21 + 1.5 * np.sin((X - 36) / 8)
    glow = .39 + .41 * gleam(47, 30, 36, 27) + .12 * gleam(85, 42, 7, 26)
    glow -= .27 * (Y < waterline) + .17 * np.exp(-((Y - 40) / 2.7) ** 2)
    glow += .15 * noise(13, 16, 262)
    image.paste(image_from(tones(blue, glow)), mask=mask)
    d.line((*jug, jug[0]), fill=blue[1])
    d.arc((36, 5, 89, 19), 191, 344, fill=blue[5])
    d.arc((37, 15, 89, 25), 8, 176, fill=blue[6])
    d.line((40, 18, 39, 36, 42, 41), fill=blue[5], width=2)
    d.line((45, 23, 44, 33), fill=blue[6])
    d.arc((37, 36, 89, 48), 13, 174, fill=blue[4])
    d.line((51, 54, 72, 54), fill=blue[3], width=2)
    for x, y, r in ((52, 33, 2), (64, 27, 1), (76, 40, 2), (70, 34, 1), (82, 26, 1)):
        d.ellipse((x - r, y - r, x + r, y + r), outline=blue[5])
    return image, colors, None


def clutter_mat():
    shade = band("272435 423044 645060")
    lime = band("3c5046 587450 75944f 99b755 bacc62 d8de86 eaf0b0")
    paper = band("576775 819199 aaabaa cbc0a8 e4d5b8 f6e9cb")
    rose = band("714559 945263 b86a78 d68b93 e8a4a0 f2c0aa")
    gold = band("986752 c08550 dfac5e f1ce77")
    colors = palette(shade, lime, paper, rose, gold)
    alpha = 80 * np.maximum(gleam(35, 41, 24, 14), gleam(86, 82, 36, 23))
    border_distance = np.minimum(np.minimum(X, 127 - X), np.minimum(Y, 127 - Y))
    alpha *= np.clip((border_distance - 2) / 8, 0, 1)
    alpha = np.where(alpha >= 10, alpha, 0)
    image = image_from(tones(shade, .42 + .26 * noise(8, 8, 281)), alpha)

    slipper = Image.new("RGBA", (26, 42))
    d = ImageDraw.Draw(slipper)
    d.rounded_rectangle((2, 2, 23, 40), 9, fill=shade[0], outline=shade[1])
    d.rounded_rectangle((3, 1, 22, 37), 8, fill=lime[1])
    d.rounded_rectangle((5, 3, 20, 35), 7, fill=lime[3])
    d.arc((5, 17, 20, 35), 5, 180, fill=lime[5])
    d.rounded_rectangle((3, 2, 22, 23), 8, fill=lime[4], outline=lime[2])
    d.arc((5, 4, 19, 19), 188, 349, fill=lime[6], width=2)
    d.line(((5, 18), (8, 21), (17, 21), (21, 18)), fill=lime[1], width=2)
    d.ellipse((9, 9, 16, 15), fill=lime[2], outline=lime[6])
    d.line((10, 12, 15, 11), fill=lime[5])
    place(image, slipper, (27, 40), 24)
    place(image, slipper, (53, 30), -9)

    pillow = Image.new("RGBA", (53, 40))
    d = ImageDraw.Draw(pillow)
    d.rounded_rectangle((2, 2, 50, 37), 10, fill=shade[1])
    d.rounded_rectangle((3, 2, 48, 34), 10, fill=rose[1])
    d.rounded_rectangle((5, 3, 47, 31), 9, fill=rose[2])
    d.rounded_rectangle((7, 4, 43, 27), 9, fill=rose[3])
    d.arc((7, 5, 43, 23), 205, 329, fill=rose[5], width=2)
    d.line(((7, 18), (13, 22), (17, 23)), fill=rose[2])
    d.line(((42, 23), (37, 25), (34, 25)), fill=rose[4])
    for x in range(12, 45, 4):
        d.point((x, 32), fill=rose[4])
    d.polygon(((25, 9), (27, 14), (33, 15), (28, 17), (25, 22), (23, 17), (18, 15), (23, 13)), fill=rose[5])
    place(image, pillow, (93, 41), -17)

    comic = Image.new("RGBA", (65, 48))
    d = ImageDraw.Draw(comic)
    d.polygon(((3, 5), (30, 3), (34, 6), (62, 4), (62, 43), (34, 46), (3, 43)), fill=shade[0])
    d.polygon(((4, 6), (27, 4), (33, 8), (33, 43), (4, 41)), fill=paper[4])
    d.polygon(((33, 8), (40, 5), (60, 4), (60, 40), (33, 43)), fill=paper[5])
    d.line((33, 9, 33, 42), fill=paper[1], width=2)
    for box in ((7, 10, 28, 25), (7, 28, 16, 37), (18, 28, 28, 37), (38, 9, 56, 21), (38, 24, 56, 37)):
        d.rectangle(box, fill=paper[2], outline=shade[2])
    d.ellipse((11, 12, 23, 22), fill=rose[4], outline=rose[1])
    d.polygon(((11, 18), (12, 10), (16, 15), (21, 14), (23, 9), (24, 18)), fill=rose[2])
    d.point(((15, 18), (20, 18)), fill=shade[0])
    d.ellipse((22, 12, 27, 16), fill=paper[5])
    d.ellipse((42, 11, 49, 18), fill=lime[4])
    d.line(((39, 36), (46, 27), (49, 32), (54, 26)), fill=paper[5])
    d.line((8, 39, 29, 40), fill=paper[5])
    d.line((36, 41, 58, 38), fill=paper[3])
    place(image, comic, (44, 87), 11)

    chips = Image.new("RGBA", (33, 47))
    d = ImageDraw.Draw(chips)
    d.polygon(((3, 2), (30, 2), (27, 9), (31, 36), (28, 44), (3, 44), (5, 37), (2, 10)), fill=shade[1])
    d.polygon(((4, 3), (29, 3), (25, 12), (29, 36), (27, 42), (4, 42), (7, 35), (4, 11)), fill=rose[2])
    d.polygon(((7, 8), (23, 7), (26, 35), (8, 38)), fill=rose[4])
    for y in (4, 6, 39, 41):
        d.line((7, y, 26, y), fill=rose[1])
    lettering(d, (9, 10), "POP", paper[5])
    for box in ((11, 21, 19, 29), (16, 24, 24, 33), (9, 28, 17, 34)):
        d.ellipse(box, fill=gold[2], outline=gold[0])
        d.arc(box, 182, 290, fill=gold[3])
    place(image, chips, (95, 91), -19)
    return image, colors, None


HAZARD_DARK = band("242b35 303743 3b424a 4c4b4d 5b5450 6c6257 77705e")
HAZARD_GOLD = band("8e6548 a87948 bb8c4b ca9c49 d8ac4f e2bb58 eaca65 f3d778 f7e398 f7ebbc")


def hazard_paint(seed):
    return .47 + .28 * noise(5, 7, seed) + .34 * (noise(48, 52, seed + 1) - .5)


def caution_tape():
    paint = hazard_paint(291)
    stripes = (X + Y * .88) % 20 < 9
    strip_y = Y - .35 * (X - 64)
    strip = (X >= 7) & (X <= 120) & (strip_y >= 51) & (strip_y <= 77)
    lane_y = Y + .24 * (X - 64)
    lane = (X >= 13) & (X <= 114) & (lane_y >= 81) & (lane_y <= 104)
    first_rim = strip & ((strip_y < 53) | (strip_y > 75))
    second_rim = lane & ((lane_y < 83) | (lane_y > 102))
    golden = (strip & ~stripes & ~first_rim) | (second_rim & ~strip)
    rgb = np.where(golden[..., None], tones(HAZARD_GOLD, paint), tones(HAZARD_DARK, paint * .86))
    wear = noise(61, 62, 293)
    alpha = np.where(strip | lane, np.where(wear > .93, 122, 255), 0)
    rgb[(strip | lane) & (wear > .86)] = HAZARD_DARK[6]
    rgb[golden & (wear > .76) & (wear <= .86)] = HAZARD_GOLD[1]
    rgb[golden & (wear > .71) & (wear <= .76)] = HAZARD_GOLD[0]
    image = image_from(rgb, alpha)

    arrow = Image.new("RGBA", (90, 20))
    d = ImageDraw.Draw(arrow)
    for x in (20, 37, 54, 71):
        d.line(((x - 6, 5), (x + 1, 10), (x - 6, 15)), fill=HAZARD_GOLD[3], width=4)
        d.line(((x - 6, 4), (x + 1, 9), (x - 6, 14)), fill=HAZARD_GOLD[7], width=2)
    place(image, arrow, (65, 93), 13)
    sign = Image.new("RGBA", (110, 31))
    d = ImageDraw.Draw(sign)
    inset(d, (21, 4, 89, 26), HAZARD_DARK[0], HAZARD_DARK[1], HAZARD_GOLD[8], 3)
    d.polygon(((33, 8), (40, 22), (26, 22)), fill=HAZARD_GOLD[7])
    d.line((33, 12, 33, 17), fill=HAZARD_DARK[0])
    d.point((33, 19), fill=HAZARD_DARK[0])
    lettering(d, (44, 8), "ANOMALY", HAZARD_GOLD[9], 9)
    d.line((45, 21, 82, 21), fill=HAZARD_GOLD[2])
    place(image, sign, (64, 64), -19)
    return image, palette(HAZARD_DARK, HAZARD_GOLD), mask_from(first_rim | second_rim)


ASSETS = (
    Asset("Tex_Prop_VendingMachine", "Vending Machine", vending_machine),
    Asset("Tex_Prop_Bookshelf", "Bookshelf", bookshelf, horizontal=True),
    Asset("Tex_Prop_SofaLounge", "Lounge Sofa", sofa_lounge, horizontal=True),
    Asset("Tex_Prop_WaterCooler", "Water Cooler", water_cooler),
    Asset("Decal_F0_ClutterMat", "Bedside Clutter", clutter_mat, "soft"),
    Asset("Decal_F1_CautionTape", "Anomaly Caution Tape", caution_tape, "soft"),
)


def tile_edge_metrics(rgb):
    """Compare the RGB jump across each wrap with adjacent interior pixels."""
    level = rgb.astype(np.int16)
    results = []
    for axis in (1, 0):
        columns = np.moveaxis(level, axis, 0)
        seam = np.abs(columns[0] - columns[-1]).max(axis=-1)
        interior = np.abs(np.diff(columns, axis=0)).max(axis=-1)
        local = np.concatenate((interior[:8], interior[-8:]))
        results.append((float(seam.mean()), int(seam.max()), float(local.mean()), int(local.max())))
    return results


def verify_texture(asset, texture, source=None):
    if texture.size != (SIZE, SIZE) or texture.mode != "RGBA":
        raise ValueError(f"{asset.name}: expected 128x128 RGBA")
    rgba = np.asarray(texture)
    alpha = rgba[..., 3]
    visible = alpha > 0
    count = len(np.unique(rgba[visible, :3], axis=0))
    if not 16 <= count <= 28:
        raise ValueError(f"{asset.name}: found {count} visible RGB colors")
    if source is not None and not np.array_equal(alpha, np.asarray(source.getchannel("A"))):
        raise ValueError(f"{asset.name}: V2 changed authored opacity")
    levels = np.unique(alpha)
    if asset.alpha == "opaque":
        if not np.all(alpha == 255):
            raise ValueError(f"{asset.name}: unexpected transparency")
    else:
        border = np.concatenate((alpha[0], alpha[-1], alpha[:, 0], alpha[:, -1]))
        if border.any() or np.any(rgba[~visible, :3]) or levels[0] != 0 or levels[-1] != 255:
            raise ValueError(f"{asset.name}: transparent edge or RGB cleanup failed")
        if (len(levels) == 2) != (asset.alpha == "cutout"):
            raise ValueError(f"{asset.name}: alpha does not match {asset.alpha}")

    seam = tile_edge_metrics(rgba[..., :3]) if asset.tileable else []
    for mean, peak, local_mean, local_peak in seam:
        if mean > max(3, 1.6 * local_mean) or peak > max(10, local_peak):
            raise ValueError(f"{asset.name}: wrap discontinuity {seam}")
    return count, len(levels), seam


def generate(assets, output, first_seed):
    output.mkdir(parents=True, exist_ok=True)
    for index, asset in enumerate(assets):
        image, colors, structure = asset.paint()
        if not 16 <= len(colors) <= 28:
            raise ValueError(f"{asset.name}: defined {len(colors)} palette colors")
        texture = cluster_stipple_pixelize(
            image, colors, structure_mask=structure, structure_halo=1,
            edge_threshold=.105, cel_contrast=1.0, cel_lock=.23,
            stipple_strength=.49, pigment_fleck_ratio=.027,
            directional_horizontal=asset.horizontal, tileable=asset.tileable,
            seed=first_seed + index,
        )
        verify_texture(asset, texture, image)
        path = output / f"{asset.name}.png"
        texture.save(path, optimize=True)
        with Image.open(path) as saved:
            count, levels, seam = verify_texture(asset, saved, image)
        wrap = "".join(f" {'XY'[i]} wrap {mean:.2f}/{peak}" for i, (mean, peak, _, _) in enumerate(seam))
        print(f"{path.name:37} 128x128 RGBA  {count:2} RGB  {asset.alpha:6} ({levels:3} alpha levels){wrap}")


if __name__ == "__main__":
    generate(ASSETS, OUTPUT, first_seed=2200)
