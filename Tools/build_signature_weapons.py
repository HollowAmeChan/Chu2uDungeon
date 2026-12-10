#!/usr/bin/env python3
"""
Builds Chu2uDungeon Canonical Signature Weapons (v1.3 — User-Refined Official Roster):
  - Shared 16-color pure palette PNG (`Tex_Weapons_Palette.png`, FilterMode.Point, _Cull = 0)
  - Canonical 5 Signature Weapons (+ optional MiniShield; unassigned chars like Chu2u use PlaceholderWand):
      1. `Weapon_WateringCan.obj`     -- KomatsuMidori: Cream-white & sage-green daisy garden watering can
      2. `Weapon_WisteriaGrimoire.obj`-- Sumire: Brightened gothic deep-plum hardcover magic grimoire
                                         (axolotl charm removed for 53 px/m clarity; clean silver-violet crest & strap)
      3. `Weapon_GiantSteelSpoon.obj` -- Diudiu (SP Hidden): Clean simple Ratatouille-meme giant gleaming iron/steel spoon!
      4. `Weapon_GreatGohei_Body.obj` + 3 dynamic spring chains:
                                         `GoheiShideL_0/1.obj`, `GoheiShideR_0/1.obj` (twin giant white zigzag shide) +
                                         `GoheiRibbon_0/1.obj` (top crimson silk ribbons with PixelSpringBone!)
                                      -- Buxianghuola (Original): Tall 0.98m ceremonial pole clearing sleeves & hair cleanly!
      5. `Weapon_KaguraSuzu_Body.obj` + dual 3-segment refined pastel-jewel 5-color silk ribbons
                                         (`SuzuRibbonA_0/1/2.obj`, `SuzuRibbonB_0/1/2.obj`)
                                      -- Buxianghuola (Swimsuit)
      6. `Weapon_MiniShield.obj`      -- Optional generic off-hand buckler.
"""

import json
import math
import os
import struct
import zlib
import numpy as np

OUT_DIR = os.path.abspath(
    os.path.join(os.path.dirname(__file__), "..", "UnityProject", "Assets", "_Project", "Art", "Models", "Weapons")
)

# 16-color curated pure weapon palette
WEAPON_PALETTE = [
    ("LacquerBlack",      ( 36,  32,  42)),  # 0  KaguraSuzu & GreatGohei black lacquer pole
    ("ShrineGold",        (228, 194,  92)),  # 1  Warm antique shrine gold (bells, Gohei crossbar/pommel, daisy core)
    ("GoldDeep",          (164, 126,  44)),  # 2  Bell slit groove, Gohei wood/gold accent
    ("SilkPurple",        (146,  92, 236)),  # 3  KaguraSuzu Ribbon #1 (Amethyst Purple) + Grimoire vertical strap
    ("SilkWhite",         (248, 248, 252)),  # 4  KaguraSuzu Ribbon #2 (Silk White) + Gohei shide + WateringCan pot & pages
    ("SilkCoralRed",      (236,  78,  94)),  # 5  KaguraSuzu Ribbon #3 (Coral-Vermilion) + Gohei top crimson silk ribbons
    ("SilkLemonGold",     (242, 224, 102)),  # 6  KaguraSuzu Ribbon #4 (Soft Lemon Gold) + Daisy center
    ("SilkJadeMint",      ( 76, 224, 186)),  # 7  KaguraSuzu Ribbon #5 (Jade-Mint Turquoise)
    ("GardenSage",        (124, 174,  94)),  # 8  Komatsu WateringCan spout & vine handle
    ("GardenLightMint",   (206, 226, 198)),  # 9  Komatsu WateringCan pale sage base rim
    ("PastelSkyBlue",     (130, 188, 236)),  # 10 Komatsu WateringCan sky-blue ribbon & tiny blue flower
    ("BlossomPink",       (244, 164, 192)),  # 11 Komatsu WateringCan tiny pastel pink flower
    ("GrimoirePlum",      ( 96,  78, 134)),  # 12 Sumire Grimoire lifted readable gothic plum-indigo hardcover!
    ("SilverMid",         (196, 206, 222)),  # 13 Grimoire silver trim, MiniShield rim, GiantSteelSpoon handle/back steel
    ("SteelLight",        (230, 236, 246)),  # 14 Diudiu GiantSteelSpoon bright gleaming stainless-steel face & rim!
    ("SteelShadow",       (138, 152, 176)),  # 15 Diudiu GiantSteelSpoon cool concave scoop interior & bevel depth
]


def write_png_rgb(out_path, arr):
    h, w, c = arr.shape
    assert c == 3
    raw_rows = b"".join(b"\x00" + arr[y].tobytes() for y in range(h))
    compressed = zlib.compress(raw_rows, 9)

    def chunk(ctype, data):
        return struct.pack(">I", len(data)) + ctype + data + struct.pack(">I", zlib.crc32(ctype + data) & 0xFFFFFFFF)

    ihdr = struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0)
    with open(out_path, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n")
        f.write(chunk(b"IHDR", ihdr))
        f.write(chunk(b"IDAT", compressed))
        f.write(chunk(b"IEND", b""))


def write_palette_png(out_path):
    arr = np.zeros((16, 16, 3), dtype=np.uint8)
    for idx, (_, rgb) in enumerate(WEAPON_PALETTE):
        arr[:, idx, :] = rgb
    write_png_rgb(out_path, arr)


class LowPolyMesh:
    """Clean right-handed OBJ builder that outputs faceted flat-shaded geometry in Unity meters."""

    def __init__(self, name="Weapon"):
        self.name = name
        self.verts = []
        self.faces = []
        self.pals = []

    def add_quad(self, p0, p1, p2, p3, pal):
        base = len(self.verts)
        for p in (p0, p1, p2, p3):
            self.verts.append([float(p[0]), float(p[1]), float(p[2])])
        self.faces.append([base, base + 1, base + 2, base + 3])
        self.pals.append(int(pal))

    def add_tri(self, p0, p1, p2, pal):
        base = len(self.verts)
        for p in (p0, p1, p2):
            self.verts.append([float(p[0]), float(p[1]), float(p[2])])
        self.faces.append([base, base + 1, base + 2])
        self.pals.append(int(pal))

    @staticmethod
    def _rot_mat(euler_deg):
        rx, ry, rz = [math.radians(a) for a in euler_deg]
        cx, sx = math.cos(rx), math.sin(rx)
        cy, sy = math.cos(ry), math.sin(ry)
        cz, sz = math.cos(rz), math.sin(rz)
        Rx = np.array([[1, 0, 0], [0, cx, -sx], [0, sx, cx]], dtype=np.float64)
        Ry = np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]], dtype=np.float64)
        Rz = np.array([[cz, -sz, 0], [sz, cz, 0], [0, 0, 1]], dtype=np.float64)
        return Ry @ Rx @ Rz

    def _xform(self, pts, center, euler_deg=(0, 0, 0)):
        arr = np.asarray(pts, dtype=np.float64)
        if euler_deg != (0, 0, 0):
            arr = arr @ self._rot_mat(euler_deg).T
        return arr + np.asarray(center, dtype=np.float64)

    def add_box(self, center, size, pal, euler_deg=(0, 0, 0)):
        hx, hy, hz = size[0] * 0.5, size[1] * 0.5, size[2] * 0.5
        raw = [
            [-hx, -hy, -hz], [ hx, -hy, -hz], [ hx,  hy, -hz], [-hx,  hy, -hz],
            [-hx, -hy,  hz], [ hx, -hy,  hz], [ hx,  hy,  hz], [-hx,  hy,  hz],
        ]
        p = self._xform(raw, center, euler_deg)
        quads = [
            (4, 5, 6, 7), (1, 0, 3, 2), (5, 1, 2, 6),
            (0, 4, 7, 3), (7, 6, 2, 3), (0, 1, 5, 4),
        ]
        for a, b, c, d in quads:
            self.add_quad(p[a], p[b], p[c], p[d], pal)

    def add_cylinder(self, center, radius_bot, radius_top, height, sides, pal, euler_deg=(0, 0, 0), cap_bot=True, cap_top=True):
        hy = height * 0.5
        bot, top = [], []
        for i in range(sides):
            ang = 2.0 * math.pi * i / sides
            c, s = math.cos(ang), math.sin(ang)
            bot.append([c * radius_bot, -hy, s * radius_bot])
            top.append([c * radius_top,  hy, s * radius_top])
        bot_p = self._xform(bot, center, euler_deg)
        top_p = self._xform(top, center, euler_deg)
        c_bot = self._xform([[0.0, -hy, 0.0]], center, euler_deg)[0]
        c_top = self._xform([[0.0,  hy, 0.0]], center, euler_deg)[0]
        for i in range(sides):
            j = (i + 1) % sides
            self.add_quad(bot_p[j], bot_p[i], top_p[i], top_p[j], pal)
            if cap_top:
                self.add_tri(c_top, top_p[j], top_p[i], pal)
            if cap_bot:
                self.add_tri(c_bot, bot_p[i], bot_p[j], pal)

    def add_faceted_sphere(self, center, rx, ry, rz, pal, lat=4, lon=8, euler_deg=(0, 0, 0), band_pal=None):
        rings = []
        for il in range(1, lat):
            phi = math.pi * il / lat
            y = math.cos(phi) * ry
            rr = math.sin(phi)
            ring = []
            for ig in range(lon):
                th = 2.0 * math.pi * ig / lon
                ring.append([math.cos(th) * rr * rx, y, math.sin(th) * rr * rz])
            rings.append(self._xform(ring, center, euler_deg))
        p_top = self._xform([[0.0,  ry, 0.0]], center, euler_deg)[0]
        p_bot = self._xform([[0.0, -ry, 0.0]], center, euler_deg)[0]
        for ig in range(lon):
            jg = (ig + 1) % lon
            self.add_tri(p_top, rings[0][jg], rings[0][ig], pal)
        for ir in range(len(rings) - 1):
            use_pal = band_pal if (band_pal is not None and ir == (len(rings) - 1) // 2) else pal
            for ig in range(lon):
                jg = (ig + 1) % lon
                self.add_quad(rings[ir + 1][jg], rings[ir + 1][ig], rings[ir][ig], rings[ir][jg], use_pal)
        last = rings[-1]
        for ig in range(lon):
            jg = (ig + 1) % lon
            self.add_tri(p_bot, last[ig], last[jg], pal)

    def add_ribbon_strip(self, x_top, x_bot, z_top, z_bot, y_top, y_bot, width, thickness, pal, taper_bot=0.95, sub_y=2):
        ht = thickness * 0.5
        ys = np.linspace(y_top, y_bot, sub_y + 1)
        for s in range(sub_y):
            t0, t1 = s / sub_y, (s + 1) / sub_y
            y0, y1 = float(ys[s]), float(ys[s + 1])
            xc0 = x_top * (1.0 - t0) + x_bot * t0
            xc1 = x_top * (1.0 - t1) + x_bot * t1
            zc0 = z_top * (1.0 - t0) + z_bot * t0
            zc1 = z_top * (1.0 - t1) + z_bot * t1
            w0 = width * (1.0 + (taper_bot - 1.0) * t0) * 0.5
            w1 = width * (1.0 + (taper_bot - 1.0) * t1) * 0.5

            f_tl, f_tr = [xc0 - w0, y0, zc0 + ht], [xc0 + w0, y0, zc0 + ht]
            f_br, f_bl = [xc1 + w1, y1, zc1 + ht], [xc1 - w1, y1, zc1 + ht]
            b_tl, b_tr = [xc0 - w0, y0, zc0 - ht], [xc0 + w0, y0, zc0 - ht]
            b_br, b_bl = [xc1 + w1, y1, zc1 - ht], [xc1 - w1, y1, zc1 - ht]

            self.add_quad(f_bl, f_br, f_tr, f_tl, pal)
            self.add_quad(b_br, b_bl, b_tl, b_tr, pal)
            self.add_quad(b_bl, f_bl, f_tl, b_tl, pal)
            self.add_quad(f_br, b_br, b_tr, f_tr, pal)
            if s == 0:
                self.add_quad(f_tl, f_tr, b_tr, b_tl, pal)
            if s == sub_y - 1:
                self.add_quad(b_bl, b_br, f_br, f_bl, pal)

    def write_obj(self, out_path):
        lines = [f"# Chu2uDungeon Canonical Signature Weapon OBJ: {self.name}\n"]
        for x, y, z in self.verts:
            lines.append(f"v {-x:.6f} {y:.6f} {z:.6f}\n")
        for idx in range(len(WEAPON_PALETTE)):
            u = (idx + 0.5) / 16.0
            lines.append(f"vt {u:.6f} 0.500000\n")

        V = np.array([[-v[0], v[1], v[2]] for v in self.verts], dtype=np.float32)
        vn_idx = 0
        for fi, fa in enumerate(self.faces):
            fa_out = list(reversed(fa))
            p0, p1, p2 = V[fa_out[0]], V[fa_out[1]], V[fa_out[2]]
            n = np.cross(p1 - p0, p2 - p0)
            nl = float(np.linalg.norm(n))
            n = n / nl if nl > 1e-8 else np.array([0.0, 1.0, 0.0], dtype=np.float32)
            vn_idx += 1
            lines.append(f"vn {n[0]:.6f} {n[1]:.6f} {n[2]:.6f}\n")
            ti = int(self.pals[fi]) + 1
            toks = [f"{vi + 1}/{ti}/{vn_idx}" for vi in fa_out]
            lines.append("f " + " ".join(toks) + "\n")

        with open(out_path, "w", encoding="utf-8", newline="\n") as f:
            f.writelines(lines)
        tri_count = sum(len(fa) - 2 for fa in self.faces)
        return len(self.verts), tri_count


# =============================================================================
# 1. KomatsuMidori — White & Sage-Green Daisy Watering Can (`WateringCan`)
# =============================================================================
def build_watering_can():
    m = LowPolyMesh("Weapon_WateringCan")
    m.add_cylinder((0.0, 0.0, 0.0), 0.022, 0.022, 0.16, 7, pal=8)
    m.add_box((0.0, 0.088, 0.048), (0.038, 0.036, 0.115), pal=8, euler_deg=(12, 0, 0))
    m.add_box((0.0, -0.075, 0.055), (0.038, 0.036, 0.115), pal=8, euler_deg=(-12, 0, 0))
    m.add_box((0.0, -0.095, 0.005), (0.078, 0.040, 0.032), pal=10, euler_deg=(0, 0, 8))
    m.add_box((-0.022, -0.145, -0.005), (0.032, 0.082, 0.022), pal=10, euler_deg=(0, 0, -14))
    m.add_box(( 0.022, -0.145, -0.005), (0.032, 0.082, 0.022), pal=10, euler_deg=(0, 0,  14))

    m.add_cylinder((0.0, 0.005, 0.165), 0.112, 0.104, 0.175, 10, pal=4)
    m.add_cylinder((0.0, -0.078, 0.165), 0.118, 0.112, 0.044, 10, pal=9)
    m.add_cylinder((0.0, 0.098, 0.165), 0.104, 0.110, 0.032, 10, pal=8)
    m.add_box((0.0, 0.125, 0.135), (0.145, 0.042, 0.095), pal=8, euler_deg=(14, 0, 0))

    for sx in (-1.0, 1.0):
        m.add_faceted_sphere((sx * 0.108, 0.032, 0.185), 0.036, 0.036, 0.026, pal=11, lat=3, lon=6)
        m.add_faceted_sphere((sx * 0.116, 0.032, 0.185), 0.016, 0.016, 0.016, pal=6,  lat=3, lon=6)
        m.add_faceted_sphere((sx * 0.106, 0.048, 0.135), 0.030, 0.030, 0.024, pal=10, lat=3, lon=6)
        m.add_box((sx * 0.102, 0.005, 0.155), (0.022, 0.034, 0.088), pal=8, euler_deg=(18, 0, 0))

    m.add_cylinder((0.0, 0.115, 0.305), 0.036, 0.024, 0.24, 8, pal=8, euler_deg=(48, 0, 0))
    m.add_box((-0.048, 0.155, 0.335), (0.068, 0.036, 0.030), pal=8, euler_deg=(18, 12, 24))
    m.add_box(( 0.048, 0.155, 0.335), (0.068, 0.036, 0.030), pal=8, euler_deg=(18, -12, -24))

    tip_pos = (0.0, 0.215, 0.405)
    m.add_cylinder(tip_pos, 0.028, 0.056, 0.052, 8, pal=8, euler_deg=(48, 0, 0))
    daisy_center = np.array([0.0, 0.242, 0.432], dtype=np.float64)
    rot = LowPolyMesh._rot_mat((48, 0, 0))
    for k in range(8):
        ang = 2.0 * math.pi * k / 8.0
        world_p = daisy_center + rot @ np.array([math.cos(ang) * 0.066, 0.010, math.sin(ang) * 0.066])
        m.add_faceted_sphere(world_p, 0.030, 0.024, 0.030, pal=4, lat=3, lon=6)
    m.add_faceted_sphere(daisy_center + rot @ np.array([0.0, 0.018, 0.0]), 0.042, 0.034, 0.042, pal=6, lat=3, lon=8)

    v, t = m.write_obj(os.path.join(OUT_DIR, "Weapon_WateringCan.obj"))
    print(f"  WateringCan     : verts={v:4d}, tris={t:4d}")


# =============================================================================
# 2. Sumire — Brightened Clean Gothic Plum Magic Grimoire (`WisteriaGrimoire`)
#    Lifted readable deep plum-indigo cover (NOT near-black!), NO tiny axolotl clutter,
#    crisp silver spine/frame trim, warm white pages, luminous violet vertical strap & clean magic diamond crest!
# =============================================================================
def build_wisteria_grimoire():
    m = LowPolyMesh("Weapon_WisteriaGrimoire")

    # Crisp cream-white page block recessed slightly inside hardcover boards
    m.add_box((0.008, 0.145, 0.0), (0.212, 0.282, 0.068), pal=4)
    # Lifted readable Gothic Plum-Indigo front & back hardcover boards (`pal=12`, NEVER muddy black!)
    m.add_box((0.0, 0.145,  0.044), (0.244, 0.314, 0.024), pal=12)
    m.add_box((0.0, 0.145, -0.044), (0.244, 0.314, 0.024), pal=12)
    # Luminous violet spine rib (`pal=3`)
    m.add_box((-0.118, 0.145, 0.0), (0.032, 0.316, 0.108), pal=3)

    # Clean bright silver metallic spine bands & top/bottom cover border trim (`pal=13`)
    m.add_box((-0.130, 0.245, 0.0), (0.018, 0.030, 0.114), pal=13)
    m.add_box((-0.130, 0.045, 0.0), (0.018, 0.030, 0.114), pal=13)
    m.add_box(( 0.0,   0.292,  0.056), (0.240, 0.024, 0.014), pal=13)
    m.add_box(( 0.0,  -0.002,  0.056), (0.240, 0.024, 0.014), pal=13)
    m.add_box(( 0.0,   0.292, -0.056), (0.240, 0.024, 0.014), pal=13)
    m.add_box(( 0.0,  -0.002, -0.056), (0.240, 0.024, 0.014), pal=13)

    # Bold vertical wisteria-purple elastic clasp strap wrapping front & back cover
    m.add_box((0.070, 0.145,  0.058), (0.042, 0.318, 0.016), pal=3)
    m.add_box((0.070, 0.145, -0.058), (0.042, 0.318, 0.016), pal=3)
    m.add_box((0.070, 0.304,  0.0),   (0.042, 0.018, 0.120), pal=3)
    m.add_box((0.070, -0.014, 0.0),   (0.042, 0.018, 0.120), pal=3)

    # Clean bold geometric silver & violet arcane diamond emblem centered on cover (zero tiny clutter!)
    m.add_box((-0.022, 0.148, 0.060), (0.078, 0.078, 0.016), pal=13, euler_deg=(0, 0, 45))
    m.add_box((-0.022, 0.148, 0.068), (0.044, 0.044, 0.014), pal=3,  euler_deg=(0, 0, 45))

    v, t = m.write_obj(os.path.join(OUT_DIR, "Weapon_WisteriaGrimoire.obj"))
    print(f"  WisteriaGrimoire: verts={v:4d}, tris={t:4d}")


# =============================================================================
# 3. Diudiu (SP Hidden) — Clean Simple Ratatouille-Meme Giant Steel Spoon (`GiantSteelSpoon`)
#    Gleaming simple stainless-steel oversized soup/rice spoon — zero fuss, pure comedic silhouette!
# =============================================================================
def build_giant_steel_spoon():
    m = LowPolyMesh("Weapon_GiantSteelSpoon")

    # Simple clean tapered gleaming stainless-steel handle (`y = -0.15 .. +0.22`)
    m.add_box((0.0, 0.02, 0.004), (0.048, 0.32, 0.026), pal=14)   # bright steel front face
    m.add_box((0.0, 0.02, -0.008), (0.054, 0.32, 0.018), pal=13)  # mid-steel bevel back
    # Clean rounded metallic handle end (classic stainless spoon pommel!)
    m.add_faceted_sphere((0.0, -0.148, 0.0), 0.036, 0.042, 0.020, pal=14, lat=3, lon=8)
    # Slightly narrower smooth steel neck into the big spoon bowl
    m.add_box((0.0, 0.205, 0.002), (0.064, 0.095, 0.026), pal=13)

    # Classic Giant Oval Stainless-Steel Spoon Bowl (`width = 0.22m x height = 0.29m`)
    # Outer gleaming steel shell (`pal=14`) + back rounded bowl (`pal=13`) + clean recessed inner scoop (`pal=15`)!
    m.add_faceted_sphere((0.0, 0.375, -0.012), 0.114, 0.150, 0.046, pal=13, lat=4, lon=10)  # rounded metal bowl back
    m.add_faceted_sphere((0.0, 0.375,  0.008), 0.110, 0.146, 0.020, pal=14, lat=4, lon=10)  # bright gleaming steel rim
    # Subtle concave cool-steel inner scoop dish on front (+Z) so spoon depth reads cleanly at 53 px/m!
    m.add_faceted_sphere((0.0, 0.375,  0.020), 0.080, 0.112, 0.012, pal=15, lat=4, lon=10)

    v, t = m.write_obj(os.path.join(OUT_DIR, "Weapon_GiantSteelSpoon.obj"))
    print(f"  GiantSteelSpoon : verts={v:4d}, tris={t:4d}")


# =============================================================================
# 4. Buxianghuola (Original Shrine-Maid) — TALL Ceremonial Great Gohei (`GreatGohei` / 加长大御币)
#    0.98m tall lacquer & gold pole clearing sleeves & fluffy green hair cleanly!
#    3 independent PixelSpringBone chains:
#      - Left & Right giant chunky white stepped zigzag shide (`GoheiShideL_0/1`, `GoheiShideR_0/1`)
#      - Top crimson ceremonial silk ribbon tails (`GoheiRibbon_0/1`) fluttering from the T-junction knot!
# =============================================================================
def build_great_gohei():
    m = LowPolyMesh("Weapon_GreatGohei_Body")

    # TALL sleek black-lacquer ceremonial staff (`y = -0.17 .. +0.80`, ~0.97m tall so head towers above hair/sleeves!)
    m.add_cylinder((0.0, 0.315, 0.0), 0.024, 0.026, 0.96, 8, pal=0)
    # Antique gold pommel, hand-guard collar, and upper accent collar
    m.add_cylinder((0.0, -0.175, 0.0), 0.032, 0.034, 0.048, 8, pal=1)
    m.add_cylinder((0.0,  0.125, 0.0), 0.032, 0.032, 0.028, 8, pal=1)
    m.add_cylinder((0.0,  0.460, 0.0), 0.030, 0.030, 0.026, 8, pal=1)
    # Upper ceremonial clip head & gold finial cap (`y = +0.78 .. +0.87`)
    m.add_box((0.0, 0.795, 0.0), (0.066, 0.095, 0.048), pal=2)
    m.add_cylinder((0.0, 0.858, 0.0), 0.032, 0.024, 0.046, 8, pal=1)

    # Wide gold-tipped horizontal Gohei crossbar (`y = +0.765`, width `0.34m`)
    m.add_box((0.0, 0.765, 0.0), (0.335, 0.042, 0.042), pal=1)
    m.add_faceted_sphere((-0.178, 0.765, 0.0), 0.030, 0.030, 0.030, pal=2, lat=3, lon=8)
    m.add_faceted_sphere(( 0.178, 0.765, 0.0), 0.030, 0.030, 0.030, pal=2, lat=3, lon=8)

    # Chunky crimson mizuhiki bow & gold bell right at the T-junction (`y = +0.735`)
    m.add_box((-0.056, 0.738, 0.028), (0.074, 0.044, 0.028), pal=5, euler_deg=(0, 0, -16))
    m.add_box(( 0.056, 0.738, 0.028), (0.074, 0.044, 0.028), pal=5, euler_deg=(0, 0,  16))
    m.add_faceted_sphere((0.0, 0.738, 0.034), 0.034, 0.034, 0.030, pal=1, lat=3, lon=8, band_pal=2)

    bv, bt = m.write_obj(os.path.join(OUT_DIR, "Weapon_GreatGohei_Body.obj"))
    print(f"  GreatGohei Body : verts={bv:4d}, tris={bt:4d}")

    gohei_chains = {}
    # 1 & 2. TWIN Giant Chunky White Stepped Zigzag Shide Paper Streamers (`y = 0.76 -> 0.25`)
    for side_name, sx in (("GoheiShideL", -1.0), ("GoheiShideR", 1.0)):
        piv0 = [sx * 0.135, 0.760, 0.0]
        piv1 = [sx * 0.135, 0.510, 0.0]
        gohei_chains[side_name] = {
            "pivots_local_unity": [piv0, piv1],
            "tip_local_unity": [sx * 0.02, -0.25, 0.0],
        }
        s0 = LowPolyMesh(f"Weapon_{side_name}_0")
        s0.add_box((sx * 0.005, -0.042,  0.004), (0.100, 0.120, 0.017), pal=4, euler_deg=(0, 0, sx * -10))
        s0.add_box((sx * 0.050, -0.142, -0.004), (0.108, 0.120, 0.017), pal=4, euler_deg=(0, 0, sx *  12))
        s0.add_box((sx * 0.002, -0.238,  0.004), (0.106, 0.112, 0.017), pal=4, euler_deg=(0, 0, sx * -10))
        v0, t0 = s0.write_obj(os.path.join(OUT_DIR, f"Weapon_{side_name}_0.obj"))

        s1 = LowPolyMesh(f"Weapon_{side_name}_1")
        s1.add_box((sx * 0.002,  0.005,  0.004), (0.104, 0.112, 0.017), pal=4, euler_deg=(0, 0, sx * -10))
        s1.add_box((sx * 0.054, -0.098, -0.004), (0.114, 0.122, 0.017), pal=4, euler_deg=(0, 0, sx *  12))
        s1.add_box((sx * 0.008, -0.205,  0.004), (0.118, 0.126, 0.017), pal=4, euler_deg=(0, 0, sx * -10))
        v1, t1 = s1.write_obj(os.path.join(OUT_DIR, f"Weapon_{side_name}_1.obj"))
        print(f"  {side_name}     : seg0=({v0}v/{t0}t), seg1=({v1}v/{t1}t)")

    # 3. Top Crimson Ceremonial Silk Ribbon Tails (`GoheiRibbon_0/1`) — 2-segment PixelSpringBone chain!
    piv_r0 = [0.0, 0.730, 0.032]
    piv_r1 = [0.0, 0.510, 0.032]
    gohei_chains["GoheiRibbon"] = {
        "pivots_local_unity": [piv_r0, piv_r1],
        "tip_local_unity": [0.0, -0.22, 0.02],
    }
    r0 = LowPolyMesh("Weapon_GoheiRibbon_0")
    r0.add_ribbon_strip(-0.018, -0.048, 0.0, 0.008, 0.022, -0.238, width=0.044, thickness=0.009, pal=5, taper_bot=0.98)
    r0.add_ribbon_strip( 0.018,  0.048, 0.0, 0.008, 0.022, -0.238, width=0.044, thickness=0.009, pal=5, taper_bot=0.98)
    vr0, tr0 = r0.write_obj(os.path.join(OUT_DIR, "Weapon_GoheiRibbon_0.obj"))

    r1 = LowPolyMesh("Weapon_GoheiRibbon_1")
    r1.add_ribbon_strip(-0.044, -0.072, 0.006, -0.006, 0.045, -0.235, width=0.044, thickness=0.009, pal=5, taper_bot=0.88)
    r1.add_ribbon_strip( 0.044,  0.072, 0.006, -0.006, 0.045, -0.205, width=0.044, thickness=0.009, pal=5, taper_bot=0.88)
    # Tiny antique-gold ribbon end tassels!
    r1.add_faceted_sphere((-0.072, -0.242, -0.006), 0.018, 0.022, 0.016, pal=1, lat=3, lon=6)
    r1.add_faceted_sphere(( 0.072, -0.212, -0.006), 0.018, 0.022, 0.016, pal=1, lat=3, lon=6)
    vr1, tr1 = r1.write_obj(os.path.join(OUT_DIR, "Weapon_GoheiRibbon_1.obj"))
    print(f"  GoheiRibbon     : seg0=({vr0}v/{tr0}t), seg1=({vr1}v/{tr1}t)")

    return gohei_chains


# =============================================================================
# 5. Buxianghuola (Swimsuit) — Three-Tier Golden Kagura Suzu + Refined 5-Color Silk Ribbons
# =============================================================================
def build_kagura_suzu():
    m = LowPolyMesh("Weapon_KaguraSuzu_Body")
    m.add_cylinder((0.0, 0.0, 0.0), 0.025, 0.026, 0.21, 8, pal=0)
    m.add_cylinder((0.0, 0.088, 0.0), 0.031, 0.031, 0.022, 8, pal=1)
    m.add_cylinder((0.0, -0.115, 0.0), 0.030, 0.034, 0.038, 8, pal=1)
    m.add_faceted_sphere((0.0, -0.142, 0.0), 0.022, 0.018, 0.022, pal=2, lat=3, lon=8)
    m.add_box((0.0, -0.168, 0.0), (0.074, 0.052, 0.026), pal=13)
    m.add_box((0.0, -0.168, 0.0), (0.078, 0.022, 0.028), pal=1)
    m.add_cylinder((0.0, 0.115, 0.0), 0.114, 0.118, 0.026, 10, pal=1)
    m.add_cylinder((0.0, 0.102, 0.0), 0.092, 0.106, 0.014, 10, pal=2)
    m.add_cylinder((0.0, 0.305, 0.0), 0.021, 0.019, 0.36, 8, pal=2)
    m.add_faceted_sphere((0.0, 0.492, 0.0), 0.028, 0.032, 0.024, pal=1, lat=3, lon=8)

    tiers = [
        (0.186, 0.088, 5, 0.035, 0.0),
        (0.288, 0.066, 4, 0.034, math.pi * 0.25),
        (0.386, 0.046, 3, 0.032, math.pi * 0.16),
    ]
    for ty, ring_r, count, bell_r, phase in tiers:
        m.add_cylinder((0.0, ty - 0.026, 0.0), ring_r + 0.006, ring_r + 0.006, 0.018, max(6, count * 2), pal=2)
        for k in range(count):
            ang = phase + 2.0 * math.pi * k / count
            bx, bz = math.cos(ang) * ring_r, math.sin(ang) * ring_r
            m.add_box((bx * 0.5, ty - 0.014, bz * 0.5), (ring_r * 0.9, 0.018, 0.018), pal=2, euler_deg=(0, -math.degrees(ang), 0))
            m.add_faceted_sphere((bx, ty, bz), bell_r, bell_r * 1.04, bell_r, pal=1, lat=4, lon=8, band_pal=2)

    bv, bt = m.write_obj(os.path.join(OUT_DIR, "Weapon_KaguraSuzu_Body.obj"))
    print(f"  KaguraSuzu Body : verts={bv:4d}, tris={bt:4d}")

    ribbon_defs = {
        "SuzuRibbonA": {
            "root_y": -0.172,
            "z_off": 0.007,
            "seg_step": -0.220,
            "strips": [
                (-0.022, -0.068, -0.118, -0.168, 3, -0.275),  # #1 Amethyst Purple
                ( 0.000,  0.000,  0.000,  0.000, 5, -0.245),  # #3 Coral-Vermilion Red
                ( 0.022,  0.068,  0.118,  0.168, 7, -0.225),  # #5 Jade-Mint Turquoise
            ],
        },
        "SuzuRibbonB": {
            "root_y": -0.175,
            "z_off": -0.018,
            "seg_step": -0.215,
            "strips": [
                (-0.011, -0.034, -0.060, -0.086, 4, -0.255),  # #2 Pure Silk White
                ( 0.011,  0.034,  0.060,  0.086, 6, -0.215),  # #4 Soft Lemon Gold
            ],
        },
    }

    manifest_chains = {}
    for cname, cfg in ribbon_defs.items():
        ry, z0, step = cfg["root_y"], cfg["z_off"], cfg["seg_step"]
        manifest_chains[cname] = {
            "pivots_local_unity": [[0.0, ry, z0], [0.0, ry + step, z0], [0.0, ry + step * 2.0, z0]],
            "tip_local_unity": [0.0, -0.24, 0.0],
        }
        for si in range(3):
            rm = LowPolyMesh(f"Weapon_{cname}_{si}")
            for (x0t, x0b, x1b, x2b, pal, seg2_len) in cfg["strips"]:
                if si == 0:
                    xt, xb, y_top, y_bot, zt, zb = x0t, x0b, 0.022, step - 0.018, 0.0, -0.005
                elif si == 1:
                    xt, xb, y_top, y_bot, zt, zb = x0b - (x1b - x0b) * 0.18, x1b, 0.048, step - 0.018, -0.004, 0.007
                else:
                    xt, xb, y_top, y_bot, zt, zb = x1b - (x2b - x1b) * 0.18, x2b, 0.048, seg2_len, 0.006, -0.008
                rm.add_ribbon_strip(xt, xb, zt, zb, y_top, y_bot, width=0.052, thickness=0.008, pal=pal, taper_bot=0.96, sub_y=2)
            rv, rt = rm.write_obj(os.path.join(OUT_DIR, f"Weapon_{cname}_{si}.obj"))
            print(f"  {cname}_{si:d}   : verts={rv:4d}, tris={rt:4d}")

    return manifest_chains


# =============================================================================
# 6. Optional Generic Off-Hand Buckler (`MiniShield`)
# =============================================================================
def build_mini_shield():
    m = LowPolyMesh("Weapon_MiniShield")
    m.add_box((0.0, 0.01, 0.0), (0.24, 0.25, 0.042), pal=13)
    m.add_box((0.0, -0.11, 0.0), (0.16, 0.08, 0.040), pal=13)
    m.add_box((0.0, 0.01, 0.016), (0.18, 0.19, 0.034), pal=12)
    m.add_box((0.0, -0.08, 0.016), (0.11, 0.06, 0.032), pal=12)
    m.add_faceted_sphere((0.0, 0.01, 0.036), 0.048, 0.048, 0.028, pal=1, lat=3, lon=8)
    v, t = m.write_obj(os.path.join(OUT_DIR, "Weapon_MiniShield.obj"))
    print(f"  MiniShield      : verts={v:4d}, tris={t:4d}")


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    pal_path = os.path.join(OUT_DIR, "Tex_Weapons_Palette.png")
    write_palette_png(pal_path)
    print(f"BUILDING CANONICAL SIGNATURE WEAPONS v1.3 -> {OUT_DIR}")
    print(f"  Palette PNG     : {os.path.getsize(pal_path)} B (16 curated swatches)")

    build_watering_can()
    build_wisteria_grimoire()
    build_giant_steel_spoon()
    gohei_chains = build_great_gohei()
    suzu_chains = build_kagura_suzu()
    build_mini_shield()

    manifest = {
        "palette": [name for name, _ in WEAPON_PALETTE],
        "great_gohei_chains": gohei_chains,
        "kagura_suzu_chains": suzu_chains,
    }
    manifest_path = os.path.join(OUT_DIR, "weapons_manifest.json")
    with open(manifest_path, "w", encoding="utf-8", newline="\n") as f:
        json.dump(manifest, f, indent=2)
    print(f"WEAPONS_V13_BUILD_OK -> {manifest_path}")


if __name__ == "__main__":
    main()
