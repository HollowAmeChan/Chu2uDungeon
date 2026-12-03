"""Draw the original F0/F1 prop, unexplored surface, and contact shadow textures."""

from __future__ import annotations

import math
import random

import numpy as np
from PIL import Image, ImageDraw, ImageFont

from cluster_stipple_pixelizer import build_rich_hue_ramp, cluster_stipple_pixelize
from generate_bedroom_office_textures import (
    OUTPUT, PREVIEW as BEDROOM_PREVIEW, SIZE, X, Y, canvas, color_counts,
    hex_rgb, image_from, lettering, mask_from, noise, palette, ramp, star, tones,
)


PREVIEW = BEDROOM_PREVIEW.with_name("f0_f1_prop_textures_v2_preview.png")
MINT = ramp("3b6e65 5d9b80 88b987 b9d699 e9eab3")
CREAM = ramp("938d80 b1ad96 d7ceb0 ece0ba fff1ce")
OAK = ramp("4c3438 70473c 9c623f c0884e e3b477")
OAK_LIGHT = ramp("875341 a46d48 c68b52 e1ae69 f5cf90")
NIGHT = ramp("14192c 1b2640 243650 304863 465e75")
SIGNAL = ramp("28525b 3b807b 69b299 a3ce8b d9e899")
NEON = ramp("325777 427994 56a1b7 8ecdd2 c9e9de")
ALLOY = ramp("47586a 647986 899da5 b5c6c9 e6e7dc")
GLASS = ramp("3f5d73 5d8095 82a9b8 abcbd0 d7e2dc")
METAL = ramp("303d53 515f70 758592 a2b0b6 cfd8d4")


def panel(draw, box, face, edge, rim, radius=3):
    x0, y0, x1, y1 = box
    draw.rounded_rectangle(box, radius, fill=edge)
    draw.rounded_rectangle((x0 + 1, y0 + 1, x1 - 1, y1 - 2), max(0, radius - 1), fill=face)
    draw.line((x0 + radius, y0 + 1, x1 - radius, y0 + 1), fill=rim)


def microtext(draw, xy, label, color):
    font = ImageFont.load_default(size=8)
    draw.fontmode = "1"
    draw.text(xy, label, font=font, fill=color, anchor="lt")


def bed_duvet():
    drape = Y + 5 * np.sin(X / 25) - 3 * np.cos(X / 12)
    broad = np.exp(-((drape - 44) / 10) ** 2) - 0.84 * np.exp(-((drape - 53) / 6) ** 2)
    fold = np.exp(-((Y - 81 + 0.34 * (X - 64)) / 7) ** 2)
    crease = np.exp(-((Y - 88 + 0.34 * (X - 64)) / 4) ** 2)
    light = 0.28 * np.exp(-(((X - 38) / 62) ** 2 + ((Y - 58) / 72) ** 2))
    weave = 0.075 * noise(54, 19, 611) + 0.066 * noise(23, 57, 612)
    cloth = 0.46 + light + 0.16 * broad + 0.14 * fold - 0.22 * crease + weave
    edge = np.minimum(X, SIZE - 1 - X)
    cloth -= 0.32 * np.exp(-edge / 6) + 0.20 * np.exp(-(127 - Y) / 8)
    rgb = tones(MINT, cloth)

    turnover = 24 + 3 * np.cos((X + 11) / 31) + 1.5 * np.sin(X / 13)
    seam = Y - turnover
    cream = tones(CREAM, 0.69 + light * 0.45 + weave - 0.26 * np.exp(-((seam + 1) / 3) ** 2)
                  - 0.28 * np.exp(-edge / 5) - 0.18 * np.exp(-Y / 4))
    rgb[seam < 0] = cream[seam < 0]
    rgb[(seam >= 0) & (seam < 1.3)] = CREAM[6]
    rgb[(seam >= 1.3) & (seam < 3)] = MINT[2]
    rgb[(seam >= 3) & (seam < 4)] = MINT[4]

    # A folded corner turns back up over a narrow stitched underside.
    corner = X + 1.30 * Y - 253
    flap = (corner >= 0) & (Y < 125) & (X < 124)
    rgb[flap] = tones(CREAM, 0.9 - 0.42 * np.exp(-corner / 8) + weave * 0.6)[flap]
    rgb[flap & (corner < 1.25)] = CREAM[8]
    trim = (edge == 3) | (Y == 124)
    rgb[trim & (seam < 0)] = CREAM[3]
    rgb[trim & (seam >= 0)] = MINT[2]
    piping = (edge == 4) | (Y == 123)
    rgb[piping & (seam < 0)] = CREAM[7]
    rgb[piping & (seam >= 0)] = MINT[5]
    stitches = (((X + 2) % 4 < 2) & ((Y == 120) | ((seam > 6) & (seam < 7))))
    rgb[stitches & (corner < 0)] = MINT[6]
    img = image_from(rgb)
    draw = ImageDraw.Draw(img)
    draw.line((17, 108, 87, 108, 91, 107), fill=MINT[4])
    draw.line((18, 109, 86, 109, 89, 108), fill=MINT[6])
    for x in range(22, 87, 5):
        draw.point((x, 111), fill=MINT[7])
    mask = trim | piping | (np.abs(seam) < 4) | (np.abs(corner) < 1.5)
    return img, palette(MINT, CREAM), mask_from(mask)


def wood_furniture():
    face = (Y - 37) % 64
    join = (X - np.where(Y < 37, 70, np.where(Y < 101, 49, 70))) % SIZE
    warp = 0.68 * (noise(3, 9, 620) - 0.5) + 0.1 * np.sin(X * math.tau / SIZE)
    fine = np.sin(math.tau * (Y * 37 / SIZE + warp))
    fibers = noise(7, 58, 621) - 0.5
    pore = np.maximum(0, fine + 0.72 * fibers - 0.72) ** 2
    glow = noise(4, 4, 623) - 0.5
    body = 0.62 + 0.28 * glow + 0.20 * fibers + 0.07 * fine - 0.15 * pore
    body += 0.11 * np.exp(-((face - 8) / 8) ** 2) - 0.22 * np.exp(-((face - 60) / 6) ** 2)
    rgb = tones(OAK, body)
    bevel = (face == 2) | (join == 2)
    rgb[bevel] = tones(OAK_LIGHT, 0.70 + 0.36 * glow)[bevel]
    shoulder = (face == 3) | (join == 3)
    rgb[shoulder] = tones(OAK_LIGHT, 0.41 + 0.33 * glow)[shoulder]
    dark = (face < 2) | (join < 2) | (face == 63) | (join == 127)
    rgb[dark] = tones(OAK, 0.14 + 0.19 * glow)[dark]
    return image_from(rgb), palette(OAK, OAK_LIGHT), mask_from(bevel | shoulder | dark)


def streamer_screen():
    glow = np.exp(-(((X - 44) / 78) ** 2 + ((Y - 39) / 72) ** 2))
    img = image_from(tones(NIGHT, 0.19 + 0.53 * glow + 0.11 * noise(7, 8, 630)))
    draw = ImageDraw.Draw(img)
    coral = hex_rgb("c56c71")
    blush = hex_rgb("ffd4b0")
    lilac = hex_rgb("9794b1")
    draw.rounded_rectangle((3, 7, 124, 119), 7, fill=NIGHT[0], outline=NIGHT[7])
    panel(draw, (7, 12, 76, 110), NIGHT[3], NIGHT[1], NIGHT[6])
    panel(draw, (80, 12, 120, 110), NIGHT[2], NIGHT[1], NIGHT[7])
    draw.rectangle((9, 15, 74, 29), fill=NIGHT[4])
    draw.rounded_rectangle((12, 18, 34, 26), 2, fill=coral)
    lettering(draw, "LIVE", 16, 20, blush)
    draw.ellipse((39, 20, 43, 24), fill=SIGNAL[6])
    microtext(draw, (47, 19), "ON AIR", NEON[7])
    draw.rectangle((12, 35, 71, 74), fill=NIGHT[2], outline=NIGHT[5])
    for y in (45, 54, 64):
        draw.line((14, y, 69, y), fill=NIGHT[3])
    for i, height in enumerate((4, 9, 6, 16, 28, 21, 35, 17, 8, 12, 25, 18, 8, 13, 4, 6, 3)):
        x = 16 + i * 3
        top = 55 - height // 2
        draw.line((x, top, x, top + height), fill=SIGNAL[7 if i % 3 else 8], width=2)
        draw.point((x, top + height), fill=SIGNAL[4])
    for track, length in enumerate((39, 31, 46)):
        y = 81 + track * 7
        draw.rounded_rectangle((12, y, 70, y + 3), 1, fill=NIGHT[1])
        draw.line((15, y + 1, 15 + length, y + 1), fill=SIGNAL[5], width=2)
        draw.point((15 + length, y + 1), fill=SIGNAL[8])
    microtext(draw, (85, 18), "CHAT", NEON[8])
    draw.line((84, 29, 116, 29), fill=NIGHT[6])
    for i, (nick, message) in enumerate(zip((10, 15, 8, 14, 10, 17), (17, 13, 18, 9, 16, 12))):
        y = 35 + i * 10
        accent = (SIGNAL[7], lilac, NEON[6], coral)[i % 4]
        draw.ellipse((85, y, 89, y + 4), fill=accent)
        draw.line((92, y, 92 + nick, y), fill=accent)
        draw.line((92, y + 3, 92 + message, y + 3), fill=NEON[4])
    draw.rounded_rectangle((84, 98, 116, 105), 2, outline=NIGHT[6], fill=NIGHT[1])
    draw.line((87, 101, 104, 101), fill=NIGHT[7])
    draw.rectangle((34, 113, 90, 114), fill=NIGHT[5])
    draw.point((115, 115), fill=SIGNAL[8])
    return img, palette(NIGHT, SIGNAL, NEON[3:8], accents="c56c71 ffd4b0 9794b1 c9e9de"), None


def office_screen():
    copper = hex_rgb("db926e")
    alert = hex_rgb("f3c391")
    steel = hex_rgb("96a3b2")
    img = image_from(tones(NIGHT, 0.46 + 0.31 * noise(5, 6, 641)))
    draw = ImageDraw.Draw(img)
    draw.rounded_rectangle((4, 7, 123, 120), 7, outline=NEON[2], fill=NIGHT[0])
    panel(draw, (9, 13, 118, 114), NIGHT[2], NIGHT[5], NEON[2])
    draw.rectangle((11, 16, 116, 29), fill=NIGHT[5])
    draw.line((12, 16, 115, 16), fill=NEON[3])
    draw.line((12, 28, 115, 28), fill=NIGHT[4])
    microtext(draw, (15, 19), "SPATIAL TRACE", NEON[8])
    draw.polygon(((107, 18), (113, 26), (101, 26)), fill=alert)
    draw.line((107, 21, 107, 22), fill=NIGHT[0])
    draw.point((107, 24), fill=NIGHT[0])

    plot = (14, 34, 112, 76)
    draw.rectangle(plot, fill=NIGHT[1], outline=NEON[1])
    for x in range(21, 112, 10):
        draw.line((x, 36, x, 74), fill=NIGHT[3])
    for y in range(42, 75, 8):
        draw.line((15, y, 111, y), fill=NIGHT[3])
    for x in range(16, 110, 4):
        draw.line((x, 56, x + 1, 56), fill=NEON[2])
    points = ((17, 59), (24, 57), (32, 60), (39, 50), (46, 61), (52, 55),
              (58, 39), (63, 72), (70, 43), (76, 64), (84, 53), (94, 58), (105, 55), (110, 57))
    draw.line(points, fill=NEON[4], width=3)
    draw.line(points, fill=NEON[8])
    draw.ellipse((57, 38, 59, 40), fill=alert)
    draw.ellipse((62, 71, 64, 73), fill=alert)
    draw.rectangle((14, 81, 112, 107), fill=NIGHT[3], outline=NEON[2])
    draw.rectangle((15, 82, 111, 90), fill=NIGHT[5])
    microtext(draw, (19, 83), "SECTOR", NEON[7])
    microtext(draw, (60, 83), "DELTA", NEON[7])
    microtext(draw, (92, 83), "STA", NEON[7])
    for x in (54, 87):
        draw.line((x, 82, x, 106), fill=NEON[2])
    for i in range(2):
        y = 94 + i * 7
        draw.line((18, y, 37 + i * 3, y), fill=NEON[5])
        draw.line((59, y, 73 + i * 7, y), fill=NEON[4])
        draw.rectangle((93, y - 1, 105, y + 1), fill=(copper, NEON[5])[i])
    draw.line((16, 111, 41, 111), fill=NIGHT[6])
    draw.line((48, 111, 55, 111), fill=steel)
    draw.point((112, 111), fill=alert)
    return img, palette(NIGHT, NEON, accents="db926e f3c391 96a3b2"), None


def retro_tv_screen():
    cabinet = ramp("2e253a 51394b 805453 ac7663 d9a67b")
    space = ramp("242342 343253 504669 67688c 9baac0")
    sky = ramp("446e78 618c91 86a9a3 b1c4ae d9dac2")
    gold = hex_rgb("f2d797")
    peach = hex_rgb("d19e90")
    body = 0.51 + 0.25 * (1 - Y / 127) + 0.15 * noise(9, 4, 650)
    img = image_from(tones(cabinet, body))
    draw = ImageDraw.Draw(img)
    panel(draw, (3, 4, 124, 122), cabinet[4], cabinet[0], cabinet[7], 11)
    panel(draw, (8, 9, 119, 95), cabinet[1], cabinet[3], cabinet[8], 12)
    screen = Image.new("L", img.size)
    ImageDraw.Draw(screen).rounded_rectangle((13, 14, 114, 89), 12, fill=255)
    tube = ((X - 58) / 57) ** 2 + ((Y - 47) / 45) ** 2
    haze = 0.83 - 0.39 * tube + 0.09 * noise(8, 6, 652) + 0.04 * np.cos(Y * math.tau / 3)
    img.paste(image_from(tones(space, haze)), mask=screen)
    draw.arc((17, 21, 110, 81), 192, 342, fill=space[6])
    draw.arc((24, 32, 101, 73), 13, 171, fill=sky[3])
    draw.arc((24, 33, 101, 74), 15, 163, fill=space[6])
    for x, y, size in ((25, 32, 2), (38, 24, 1), (99, 34, 3), (92, 57, 1),
                       (29, 56, 3), (37, 68, 1), (101, 68, 1), (78, 22, 2)):
        star(draw, x, y, size, gold)
    # Original crescent-eyed cat station mascot.
    draw.ellipse((44, 34, 83, 67), fill=space[1])
    draw.polygon(((44, 48), (44, 30), (55, 37), (69, 36), (81, 29), (82, 53)), fill=space[1])
    draw.ellipse((46, 36, 81, 64), fill=gold)
    draw.polygon(((46, 45), (46, 34), (56, 40), (69, 39), (79, 33), (80, 48)), fill=gold)
    draw.polygon(((48, 36), (48, 43), (53, 40)), fill=peach)
    draw.polygon(((77, 36), (73, 40), (78, 42)), fill=peach)
    draw.arc((51, 47, 58, 54), 190, 348, fill=space[1])
    draw.arc((68, 47, 75, 54), 190, 348, fill=space[1])
    draw.polygon(((61, 53), (65, 53), (63, 55)), fill=cabinet[1])
    draw.line((49, 55, 51, 55), fill=peach)
    draw.line((74, 55, 76, 55), fill=peach)
    for i, color in enumerate((space[7], sky[6], gold, peach, cabinet[6], space[5])):
        left = 43 + i * 7
        draw.rectangle((left, 71, left + 6, 76), fill=color)
    microtext(draw, (44, 79), "STAR CAT", sky[8])
    draw.line((13, 98, 114, 98), fill=cabinet[7])
    for x in range(18, 61, 4):
        draw.line((x, 104, x, 113), fill=cabinet[2])
        draw.line((x + 1, 106, x + 1, 112), fill=cabinet[5])
    for x in (85, 105):
        draw.ellipse((x - 6, 103, x + 6, 115), fill=cabinet[1], outline=cabinet[0])
        draw.arc((x - 5, 104, x + 5, 113), 170, 326, fill=cabinet[7])
        draw.line((x - 1, 111, x + 2, 106), fill=gold)
    draw.point((72, 111), fill=sky[7])
    return img, palette(cabinet, space, sky[2:8], accents="f2d797 d19e90 d9dac2"), None


def parcel_cardboard():
    kraft = ramp("795547 996b4e b58357 d2a46c e6bf81")
    tape = ramp("8b674f aa824f c5a16b e1bf85 f3d9a2")
    paper = ramp("9b8b7d b6a793 d8c7a6 e9dabb f8ebcd")
    ink = hex_rgb("554450")
    wear = noise(6, 5, 662) - 0.5
    grain = noise(61, 9, 663) - 0.5
    rib = 0.046 * np.sin(X * math.tau * 42 / SIZE + 1.9 * wear)
    edge = np.minimum.reduce((X, SIZE - 1 - X, Y, SIZE - 1 - Y))
    tone = 0.59 + 0.31 * wear + 0.16 * grain + rib - 0.36 * np.exp(-edge / 4.8)
    rgb = tones(kraft, tone)
    cross = (np.abs(X - 64) <= 10) | (np.abs(Y - 55) <= 9)
    tape_light = 0.57 + 0.15 * wear + 0.10 * grain + 0.12 * np.sin((X + Y) / 13)
    tape_light += 0.12 * (np.abs(X - 64) <= 10) * (np.abs(Y - 55) <= 9)
    rgb[cross] = tones(tape, tape_light)[cross]
    lip = cross & ((X == 54) | (Y == 46))
    tail = cross & ((X == 74) | (Y == 64))
    rgb[lip] = tape[8]
    rgb[tail] = tape[3]
    rgb[(Y == 56) & ((X < 55) | (X > 73))] = tape[3]
    img = image_from(rgb)
    draw = ImageDraw.Draw(img)
    draw.line((8, 8, 47, 8, 50, 10), fill=kraft[7])
    draw.line((5, 110, 5, 20, 8, 14), fill=kraft[2])
    draw.line((120, 83, 120, 117, 113, 121), fill=kraft[1])
    draw.line((85, 8, 117, 8, 121, 14), fill=kraft[7])
    panel(draw, (13, 16, 57, 44), paper[6], kraft[2], paper[8], 2)
    microtext(draw, (17, 19), "F0  012", ink)
    draw.line((17, 28, 51, 28), fill=paper[2])
    x = 17
    for i, width in enumerate((1, 2, 1, 1, 3, 1, 2, 2, 1, 1, 3, 1)):
        draw.rectangle((x, 31, x + width - 1, 40 - (i % 4 == 2)), fill=ink)
        x += width + 1
    draw.rounded_rectangle((86, 75, 115, 109), 3, outline=kraft[1])
    # Printed fragile mark with a wineglass and two orientation arrows.
    draw.line(((93, 82), (93, 87), (96, 90), (100, 90), (103, 87), (103, 82), (93, 82)), fill=ink)
    draw.line((98, 90, 98, 97), fill=ink)
    draw.line((94, 97, 102, 97), fill=ink)
    for x in (107, 111):
        draw.line((x, 96, x, 84), fill=ink)
        draw.line(((x - 2, 86), (x, 84), (x + 2, 86)), fill=ink)
    microtext(draw, (91, 101), "CARE", ink)
    return img, palette(kraft, tape[:8], paper, accents="554450 f3d9a2"), mask_from(lip | tail)


def office_partition():
    slats = (X - 5) % 11
    diagonal = Y + 0.71 * X
    reflection = 0.31 * np.exp(-((diagonal - 57) / 7) ** 2)
    reflection += 0.17 * np.exp(-((diagonal - 72) / 3.5) ** 2)
    frost = 0.09 * (noise(47, 43, 671) - 0.5) + 0.13 * noise(5, 6, 672)
    wash = 0.62 + reflection + frost - 0.23 * (Y / 72)
    rgb = tones(GLASS, wash)
    wood = 0.76 - 0.32 * ((Y - 74) / 55) + 0.22 * (noise(38, 5, 673) - 0.5)
    wood += np.choose(np.minimum(slats, 10), [-0.15, 0.19, 0.10, 0.07, 0.04, 0, -0.09, -0.38, -0.46, -0.31, -0.24])
    rgb[Y >= 70] = tones(OAK, wood)[Y >= 70]
    img = image_from(rgb)
    draw = ImageDraw.Draw(img)
    for top, bottom in ((0, 5), (66, 73), (121, 127)):
        draw.rectangle((0, top, 127, bottom), fill=METAL[4])
        draw.line((0, top, 127, top), fill=METAL[8])
        draw.line((0, bottom, 127, bottom), fill=METAL[0])
    for x in (0, 123):
        draw.rectangle((x, 0, x + 4, 127), fill=METAL[3])
        draw.line((x + 1, 0, x + 1, 127), fill=METAL[7])
        draw.line((x + 4, 0, x + 4, 127), fill=METAL[1])
    for x in (9, 118):
        for y in (69, 124):
            draw.point((x, y), fill=METAL[8])
    frame = (X < 5) | (X >= 123) | (Y <= 5) | (np.abs(Y - 69) <= 4) | (Y >= 121)
    return img, palette(GLASS, OAK, METAL), mask_from(frame | ((Y > 73) & (slats == 7)))


def office_printer():
    porcelain = ramp("697281 909da6 afbbbd d2d6d1 f3eee1")
    recess = ramp("1b2335 2d3649 465467 647583 849498")
    shade = 0.85 - 0.27 * (Y / 127) + 0.09 * (noise(8, 6, 681) - 0.5)
    shade -= 0.25 * np.exp(-np.minimum(X, 127 - X) / 7)
    img = image_from(tones(porcelain, shade))
    draw = ImageDraw.Draw(img)
    panel(draw, (4, 5, 123, 39), porcelain[6], porcelain[1], porcelain[8], 7)
    draw.rounded_rectangle((10, 12, 47, 31), 3, fill=porcelain[4])
    draw.line((13, 15, 43, 15), fill=porcelain[7])
    for x in range(13, 43, 4):
        draw.line((x, 22, x + 1, 25), fill=porcelain[2])
    draw.polygon(((65, 9), (112, 9), (118, 32), (58, 32)), fill=recess[3])
    panel(draw, (66, 13, 110, 28), SIGNAL[1], recess[0], recess[7], 3)
    draw.line((72, 18, 85, 18), fill=SIGNAL[8])
    draw.line((72, 22, 92, 22), fill=SIGNAL[6])
    draw.ellipse((100, 17, 105, 22), fill=SIGNAL[7])
    draw.point((100, 18), fill=SIGNAL[8])
    # Recessed paper cavity, tray lip, and a partially queued sheet.
    panel(draw, (8, 41, 119, 78), recess[1], porcelain[2], porcelain[8], 5)
    draw.polygon(((14, 48), (114, 48), (106, 63), (20, 63)), fill=recess[0])
    draw.polygon(((20, 63), (106, 63), (115, 73), (11, 73)), fill=recess[4])
    draw.line((25, 54, 102, 54), fill=recess[3])
    draw.polygon(((37, 61), (88, 61), (94, 70), (33, 70)), fill=porcelain[7])
    draw.line((39, 65, 61, 65), fill=porcelain[4])
    draw.line((38, 67, 85, 67), fill=porcelain[5])
    draw.line((13, 75, 114, 75), fill=porcelain[8])
    for y in (81, 101):
        panel(draw, (9, y, 118, y + 18), porcelain[6 if y == 81 else 5], porcelain[1], porcelain[8], 3)
        draw.rounded_rectangle((49, y + 5, 78, y + 11), 3, fill=recess[4])
        draw.line((53, y + 7, 74, y + 7), fill=recess[1])
        draw.line((54, y + 10, 73, y + 10), fill=porcelain[4])
        draw.rectangle((108, y + 6, 113, y + 8), fill=porcelain[3])
    draw.rectangle((8, 122, 119, 127), fill=recess[3])
    draw.line((9, 122, 117, 122), fill=recess[7])
    return img, palette(porcelain, recess, SIGNAL), None


def foliage_leaves():
    emerald = ramp("163c43 205b51 327964 51936a 79ad71")
    lime = ramp("275047 367654 559960 86b86f bcd681")
    teal = ramp("193642 244953 2d6465 418477 639c82")
    img, draw = canvas()
    rng = random.Random(690)
    sheen = noise(13, 11, 692) - 0.5
    leaf_specs = (
        ((62, 109), (24, 58), 13, teal, 0.42, 0.10, True),
        ((67, 113), (100, 56), 15, teal, 0.46, -0.11, True),
        ((62, 104), (37, 16), 15, emerald, 0.52, 0.12, True),
        ((65, 109), (81, 9), 13, teal, 0.56, -0.08, False),
        ((64, 110), (108, 21), 15, emerald, 0.65, 0.14, True),
        ((60, 114), (12, 30), 17, lime, 0.64, -0.10, True),
        ((70, 111), (115, 72), 13, teal, 0.48, 0.15, False),
        ((58, 116), (14, 91), 12, emerald, 0.52, 0.12, True),
        ((65, 115), (112, 96), 14, emerald, 0.59, -0.09, True),
        ((65, 113), (62, 29), 17, lime, 0.63, -0.12, True),
        ((61, 117), (23, 75), 13, lime, 0.59, 0.10, True),
        ((66, 117), (91, 59), 16, emerald, 0.69, -0.12, True),
    )
    for base, tip, *_ in leaf_specs:
        join = tuple(round(a + (b - a) * 0.31) for a, b in zip(base, tip))
        draw.line(((64, 123), base, join), fill=teal[2], width=2)
        draw.line((base, join), fill=emerald[4])

    for base, tip, width, colors, light, bend, split in leaf_specs:
        dx, dy = tip[0] - base[0], tip[1] - base[1]
        length = math.hypot(dx, dy)
        ux, uy = dx / length, dy / length
        vx, vy = -uy, ux
        lobes = (0.30, 0.46, 0.61, 0.74, 0.84)
        offsets = tuple(rng.uniform(-0.028, 0.028) for _ in lobes)

        def point(t, side):
            curve = bend * length * math.sin(math.pi * t)
            along = t * length
            return (round(base[0] + ux * along + vx * (curve + side)),
                    round(base[1] + uy * along + vy * (curve + side)))

        def breadth(t, side):
            f = 1 - t
            body = width * math.sin(math.pi * f) ** 0.80 * (1.23 - 0.49 * f)
            if split:
                dip = max(math.exp(-((f - notch - side * delta) / 0.027) ** 2)
                          for notch, delta in zip(lobes, offsets))
                body *= 1 - 0.64 * dip
            return side * body * (1 + 0.12 * side * math.sin(math.pi * f))

        samples = np.linspace(0.22, 1, 65)
        outline = [point(t, breadth(t, 1)) for t in samples]
        outline += [point(t, breadth(t, -1)) for t in reversed(samples)]
        mask = Image.new("L", img.size)
        silhouette = ImageDraw.Draw(mask)
        silhouette.polygon(outline, fill=255)
        if split:
            for t, side in ((0.49, -1), (0.57, 1)):
                cx, cy = point(t, width * 0.39 * side)
                silhouette.ellipse((cx - 2, cy - 1, cx + 2, cy + 1), fill=0)

        along = ((X - base[0]) * ux + (Y - base[1]) * uy) / length
        across = (X - base[0]) * vx + (Y - base[1]) * vy - bend * length * np.sin(math.pi * along)
        folded = 0.16 * np.tanh(-across / 3.1) - 0.11 * np.abs(across) / width
        gloss = 0.18 * np.exp(-((across + width * 0.30) / (width * 0.35)) ** 2 - ((along - 0.72) / 0.23) ** 2)
        ridges = 0.045 * np.cos((along + across * 0.009) * 45)
        values = light + folded + gloss + ridges + 0.10 * sheen - 0.11 * (1 - along)
        leaf = image_from(tones(colors, values))
        ink = ImageDraw.Draw(leaf)
        ink.line(outline + outline[:1], fill=colors[1])
        ink.line([point(t, 0) for t in np.linspace(0.22, 0.96, 32)], fill=colors[6])
        for t in (0.39, 0.48, 0.57, 0.67, 0.77, 0.86):
            for side in (-1, 1):
                reach = breadth(t + 0.09, side)
                ink.line((point(t - 0.05, 0), point(t + 0.04, reach * 0.47),
                          point(t + 0.09, reach * 0.83)), fill=colors[4 if side > 0 else 6])
        img.paste(leaf, mask=mask)
    return img, palette(emerald, lime, teal), None


def office_pillar():
    panel_x = (X - 10) % 26
    joint = panel_x == 0
    reflection = 0.19 * np.cos((X - 35) * math.tau / SIZE)
    shoulder = 0.16 * np.exp(-np.minimum(X, 127 - X) / 6)
    haze = 0.19 * (noise(13, 9, 701) - 0.5)
    light = 0.68 + reflection - shoulder + haze - 0.19 * np.exp(-((Y - 99) / 14) ** 2)
    rgb = tones(ALLOY, light)
    rgb[joint] = tones(ALLOY, light - 0.34)[joint]
    rgb[panel_x == 1] = tones(ALLOY, light + 0.17)[panel_x == 1]
    cap = (Y < 17) | (Y > 105)
    trim = 0.56 + reflection + 0.24 * haze - 0.32 * np.exp(-((Y - 125) / 5) ** 2)
    rgb[cap] = tones(NIGHT, trim)[cap]
    img = image_from(rgb)
    draw = ImageDraw.Draw(img)
    draw.line((0, 2, 127, 2), fill=ALLOY[6])
    draw.rectangle((5, 7, 122, 13), fill=NIGHT[0])
    draw.line((7, 8, 120, 8), fill=SIGNAL[3])
    draw.line((8, 9, 119, 9), fill=SIGNAL[8], width=2)
    draw.line((7, 11, 120, 11), fill=SIGNAL[6])
    draw.line((0, 17, 127, 17), fill=ALLOY[2])
    draw.line((0, 18, 127, 18), fill=ALLOY[8])
    draw.rectangle((0, 30, 127, 52), fill=ALLOY[3])
    draw.line((0, 30, 127, 30), fill=ALLOY[6])
    draw.line((0, 52, 127, 52), fill=ALLOY[1])
    panel(draw, (42, 26, 87, 55), NIGHT[3], NIGHT[0], ALLOY[7], 4)
    draw.rectangle((46, 31, 48, 50), fill=SIGNAL[6])
    draw.line(((55, 36), (58, 33), (58, 48)), fill=ALLOY[8], width=3)
    draw.line((54, 49, 62, 49), fill=ALLOY[8], width=2)
    lettering(draw, "F", 68, 33, ALLOY[8], scale=3)
    draw.line((0, 104, 127, 104), fill=ALLOY[5])
    draw.line((0, 105, 127, 105), fill=ALLOY[8])
    draw.line((0, 106, 127, 106), fill=NIGHT[0])
    draw.line((0, 108, 127, 108), fill=NIGHT[7])
    draw.line((0, 122, 127, 122), fill=NIGHT[2])
    for x in (10, 118):
        draw.ellipse((x - 1, 114, x + 1, 116), fill=NIGHT[7])
        draw.point((x, 115), fill=NIGHT[1])
    return img, palette(ALLOY, NIGHT, SIGNAL), mask_from(joint | cap)


def unexplored_floor():
    stone = build_rich_hue_ramp("171d30 1e2739 253144 2c3b4b 344551 3c4d56 45565b".split(), 4)
    row = (Y - 9) % 32
    courses = ((Y - 9) % SIZE) // 32
    bay = (X - (16 + 26 * (courses % 2))) % 64
    dist = np.minimum(np.minimum(row, 31 - row), np.minimum(bay, 63 - bay))
    cloud = noise(4, 4, 714) - 0.5
    mineral = noise(27, 24, 715) - 0.5
    slab = 0.53 + 0.22 * cloud + 0.13 * mineral + 0.06 * np.cos((bay - 24) * math.tau / 64)
    slab += np.choose((courses + ((X - (16 + 26 * (courses % 2))) % SIZE) // 64) % 4,
                      [-0.14, 0.09, -0.065, 0.14])
    slab -= 0.19 * np.exp(-dist / 2.8)
    cut = (row == 0) | (bay == 0)
    lip = ((row == 1) | (bay == 1)) & ~cut
    slab[cut] = (0.10 + 0.12 * cloud + 0.10 * mineral)[cut]
    slab[lip] += 0.20
    return image_from(tones(stone, slab)), stone, mask_from(cut | lip)


def unexplored_wall():
    slate = build_rich_hue_ramp("1a2032 21283b 293245 303b4a 374351 404d59 49555f".split(), 4)
    bay = (X - 19) % 64
    band = (Y - 17) % SIZE
    halo = 0.19 * np.cos((band - 35) * math.tau / SIZE)
    mist = noise(6, 4, 722) - 0.5
    dust = noise(25, 19, 723) - 0.5
    facet = 0.065 * np.cos((bay - 17) * math.tau / 64)
    toe = 0.22 * np.exp(-((band - 104) / 15) ** 2)
    base = 0.54 + halo + facet + 0.17 * mist + 0.11 * dust - toe
    seam = bay == 0
    base[seam] -= 0.16
    base[bay == 1] += 0.10
    slit = (band >= 96) & (band < 98)
    base[slit] -= 0.13
    base[band == 98] += 0.078
    return image_from(tones(slate, base)), slate, mask_from(seam | (bay == 1) | slit)


def contact_shadow():
    indigo = build_rich_hue_ramp("1b2239 212941 272e47 2e344d 353a52 3d4158 45485e".split(), 4)
    # Smooth rounded footprint. RGB shifts subtly toward the penumbra while
    # the analytic opacity makes the fade independent of palette quantization.
    u = np.abs((X - 63.5) / 61)
    v = np.abs((Y - 63.5) / 29)
    distance = (u ** 3.4 + v ** 3.4) ** (1 / 3.4)
    fade = np.clip((distance - 0.13) / 0.87, 0, 1)
    alpha = 107 * (1 - fade * fade * (3 - 2 * fade)) ** 1.32
    color = 0.01 + 0.97 * fade
    return image_from(tones(indigo, color), alpha), indigo, None


ASSETS = (
    ("Tex_Prop_BedDuvet", "Bed Duvet", bed_duvet),
    ("Tex_Prop_WoodFurniture", "Honey Oak Furniture", wood_furniture),
    ("Tex_Prop_StreamerScreen", "Streamer Screen", streamer_screen),
    ("Tex_Prop_OfficeScreen", "Office Terminal", office_screen),
    ("Tex_Prop_RetroTVScreen", "Star Cat CRT", retro_tv_screen),
    ("Tex_Prop_ParcelCardboard", "Parcel Cardboard", parcel_cardboard),
    ("Tex_Prop_OfficePartition", "Office Partition", office_partition),
    ("Tex_Prop_OfficePrinter", "Office Printer", office_printer),
    ("Tex_Prop_FoliageLeaves", "Monstera Foliage", foliage_leaves),
    ("Tex_Prop_OfficePillar", "Office Pillar", office_pillar),
    ("Tex_Env_UnexploredFloor", "Unexplored Floor", unexplored_floor),
    ("Tex_Env_UnexploredWall", "Unexplored Wall", unexplored_wall),
    ("Decal_Prop_ContactShadow", "Contact Shadow", contact_shadow),
)
TILEABLE = (wood_furniture, unexplored_floor, unexplored_wall)


def verify_texture(name, build, source, texture):
    rgb_count, rgba_count = color_counts(texture)
    alpha = np.asarray(texture.getchannel("A"))
    border = np.concatenate((alpha[0], alpha[-1], alpha[1:-1, 0], alpha[1:-1, -1]))
    if texture.size != (SIZE, SIZE) or texture.mode != "RGBA" or not 16 <= rgb_count <= 28:
        raise ValueError(f"{name}: invalid dimensions, mode or visible palette ({rgb_count} RGB colors)")
    if not np.array_equal(alpha, np.asarray(source.getchannel("A"))):
        raise ValueError(f"{name}: V2 processing modified alpha")

    visible = alpha > 0
    if build in (foliage_leaves, contact_shadow):
        if border.any() or np.any(np.asarray(texture)[~visible]):
            raise ValueError(f"{name}: transparent border or hidden RGB failed")
        if build is foliage_leaves and not np.all(alpha[visible] == 255):
            raise ValueError(f"{name}: foliage requires binary cutout alpha")
        if build is contact_shadow:
            core = alpha[SIZE // 2, SIZE // 2]
            delta_x = np.diff(alpha.astype(int), axis=1)
            delta_y = np.diff(alpha.astype(int), axis=0)
            if (core != 107 or alpha.max() != core or len(np.unique(alpha)) != 108
                    or np.abs(delta_x).max() > 7 or np.abs(delta_y).max() > 7
                    or np.any(delta_x[:, :SIZE // 2] < 0) or np.any(delta_x[:, SIZE // 2:] > 0)
                    or np.any(delta_y[:SIZE // 2, :] < 0) or np.any(delta_y[SIZE // 2:, :] > 0)):
                raise ValueError(f"{name}: unexpected contact shadow falloff")
    elif not np.all(alpha == 255):
        raise ValueError(f"{name}: texture must be opaque")

    print(f"{name}.png  {SIZE}x{SIZE}  {rgb_count} visible RGB  {rgba_count} RGBA  "
          f"alpha {alpha.min()}..{alpha.max()} ({len(np.unique(alpha))} levels)  "
          f"border {border.min()}..{border.max()}")


def preview_board(textures):
    tile_size = 2 * SIZE
    gap, margin, top, stride = 22, 28, 96, 309
    preview = Image.new("RGB", (4 * tile_size + 3 * gap + 2 * margin, top + 4 * stride + 6), "#172127")
    draw = ImageDraw.Draw(preview)
    title = ImageFont.load_default(size=28)
    label = ImageFont.load_default(size=17)
    detail = ImageFont.load_default(size=13)
    draw.text((margin, 17), "F0 Bedroom / F1 Office", font=title, fill="#f4ead9")
    draw.text((margin, 56), "V2 cluster stipple  /  128 px RGBA  /  2x nearest-neighbor",
              font=label, fill="#bac7c8")

    checker = Image.new("RGBA", (tile_size, tile_size), "#b6b5ad")
    squares = ImageDraw.Draw(checker)
    for y in range(0, tile_size, 16):
        for x in range(0, tile_size, 16):
            if (x // 16 + y // 16) % 2:
                squares.rectangle((x, y, x + 15, y + 15), fill="#9a9d99")

    def card(index, tile, name, note):
        x = margin + (tile_size + gap) * (index % 4)
        y = top + stride * (index // 4)
        preview.paste(tile.convert("RGB"), (x, y))
        draw.rectangle((x - 1, y - 1, x + tile_size, y + tile_size), outline="#55656b")
        draw.text((x, y + tile_size + 7), name, font=label, fill="#f4ead9")
        draw.text((x, y + tile_size + 29), note, font=detail, fill="#bac7c8")

    for index, (_, label_text, build, texture) in enumerate(textures):
        enlarged = texture.resize((tile_size, tile_size), Image.Resampling.NEAREST)
        tile = Image.alpha_composite(checker, enlarged) if build in (foliage_leaves, contact_shadow) else enlarged
        alpha_type = {foliage_leaves: "Cutout", contact_shadow: "Soft alpha / 42% peak"}.get(build, "Opaque")
        card(index, tile, label_text, f"{color_counts(texture)[0]} RGB colors   /   {alpha_type}")

    index = len(textures)
    for _, label_text, build, texture in textures:
        if build not in TILEABLE:
            continue
        tiled = Image.new("RGBA", (tile_size, tile_size))
        for y in (0, SIZE):
            for x in (0, SIZE):
                tiled.paste(texture, (x, y))
        card(index, tiled, label_text, "2x2 tile repeat   /   native scale")
        index += 1
    return preview


def main():
    textures = []
    for index, (name, title, build) in enumerate(ASSETS):
        source, colors, lock = build()
        soft = build in (*TILEABLE, contact_shadow)
        texture = cluster_stipple_pixelize(
            source, colors, structure_mask=lock, structure_halo=1, seed=800 + index,
            tileable=build in TILEABLE, directional_horizontal=build is wood_furniture,
            cel_contrast=1.04 if soft else 1.10, edge_threshold=0.10,
            stipple_strength=0.40 if soft else 0.48,
        )
        verify_texture(name, build, source, texture)
        textures.append((name, title, build, texture))

    OUTPUT.mkdir(parents=True, exist_ok=True)
    for name, _, _, texture in textures:
        texture.save(OUTPUT / f"{name}.png", optimize=True)
    PREVIEW.parent.mkdir(parents=True, exist_ok=True)
    preview_board(textures).save(PREVIEW, optimize=True)
    print(f"Preview saved to {PREVIEW}")


if __name__ == "__main__":
    main()
