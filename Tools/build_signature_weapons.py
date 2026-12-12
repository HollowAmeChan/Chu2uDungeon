#!/usr/bin/env python3
"""
Builds Chu2uDungeon Canonical Signature Weapons (v1.4 — Official Roster incl. Chu2u Zero-G Cosmic Cat Pillow):
  - Shared 16-color pure palette PNG (`Tex_Weapons_Palette.png`, FilterMode.Point, _Cull = 0)
  - Dedicated 128x128 pixel-art fabric cover PNG (`Tex_Weapon_CosmicCatPillow.png`, FilterMode.Point)
  - Canonical 6 Signature Weapons (unassigned future chars use PlaceholderWand; Guard uses two-handed brace + front hex force-field VFX instead of physical left-hand shield):
      1. `Weapon_CosmicCatPillow_*`   -- Chu2u & Chu2uAlien: Giant soft zero-gravity Cosmic Cat bolster pillow
                                         (5 articulated smooth-normal plush segments + twin springy alien antennae!)
      2. `Weapon_WateringCan.obj`     -- KomatsuMidori: Cream-white & sage-green daisy garden watering can
      3. `Weapon_WisteriaGrimoire.obj`-- Sumire: Brightened gothic deep-plum hardcover magic grimoire
                                         (axolotl charm removed for 53 px/m clarity; clean silver-violet crest & strap)
      4. `Weapon_GiantSteelSpoon.obj` -- Diudiu (SP Hidden): Clean simple Ratatouille-meme giant gleaming iron/steel spoon!
      5. `Weapon_GreatGohei_Body.obj` + 3 dynamic spring chains:
                                         `GoheiShideL_0/1.obj`, `GoheiShideR_0/1.obj` (twin giant white zigzag shide) +
                                         `GoheiRibbon_0/1.obj` (top crimson silk ribbons with PixelSpringBone!)
                                      -- Buxianghuola (Original): Tall 0.98m ceremonial pole clearing sleeves & hair cleanly!
      6. `Weapon_KaguraSuzu_Body.obj` + dual 3-segment refined pastel-jewel 5-color silk ribbons
                                         (`SuzuRibbonA_0/1/2.obj`, `SuzuRibbonB_0/1/2.obj`)
                                      -- Buxianghuola (Swimsuit)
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

# Dedicated 16-color palette for Hazel's Disciplinary Megaphone (`Tex_Weapon_Megaphone_Palette.png`)
# Keeps WEAPON_PALETTE 100% untouched for all existing 6 weapons while providing true disciplinary navy, red & gold!
MEGAPHONE_PALETTE = [
    ("GripCharcoal",    ( 38,  42,  56)),  # 0  chunky pistol-grip handle
    ("NavyBody",        ( 52,  66, 102)),  # 1  lifted readable disciplinary navy bell rim & motor housing
    ("NavyDeep",        ( 34,  44,  72)),  # 2  deep navy rear cap & rim inner bevel
    ("BellWhite",       (248, 248, 252)),  # 3  crisp white flared cone & central acoustic horn bullet
    ("BellShadow",      (206, 214, 228)),  # 4  cool silver-white shaded inner bell wall
    ("InnerDepth",      (124, 138, 162)),  # 5  deep recessed throat cavity contrasting the white central bullet
    ("DisciplinaryRed", (216,  46,  58)),  # 6  vivid red disciplinary stripe ring & trigger button
    ("AnchorGold",      (236, 198, 102)),  # 7  warm gold rear decorative ring & star pips
    ("GoldDeep",        (182, 144,  64)),  # 8  antique gold accent
    ("MintAccent",      (114, 218, 174)),  # 9  Hazel mint power indicator dot on rear cap
    ("Pad10",           ( 52,  66, 102)),
    ("Pad11",           (248, 248, 252)),
    ("Pad12",           (216,  46,  58)),
    ("Pad13",           (236, 198, 102)),
    ("Pad14",           ( 38,  42,  56)),
    ("Pad15",           (124, 138, 162)),
]

# Dedicated 16-color palette for Izayoi's Signature Katana & Back Gear (`Tex_Weapon_IzayoiGear_Palette.png`)
IZAYOI_GEAR_PALETTE = [
    ("SayaCharcoal",    ( 42,  48,  54)),  # 0  lifted readable dark lacquer scabbard & hilt cord (never pure black!)
    ("SayaSlate",       ( 66,  74,  84)),  # 1  dark lacquer highlight bevel
    ("HiltCrimson",     (196,  34,  52)),  # 2  vivid crimson diamond hilt wrap & wagasa lotus tip
    ("HiltCrimsonDark", (138,  22,  38)),  # 3  deep crimson accent/shadow
    ("TsubaGold",       (226, 186,  88)),  # 4  antique gold circular tsuba, pommel, habaki & scabbard gold wave bands
    ("GoldDeep",        (170, 130,  52)),  # 5  antique bronze-gold shadow/groove
    ("BladeSilver",     (240, 244, 250)),  # 6  bright gleaming silver-white katana cutting edge
    ("BladeBackSteel",  (166, 178, 198)),  # 7  cool steel katana spine bevel
    ("BladeShadow",     (122, 136, 158)),  # 8  steel ridge depth
    ("BambooLight",     (228, 208, 158)),  # 9  warm natural bamboo wagasa handle
    ("BambooGrip",      (132,  82,  56)),  # 10 dark-wood inner wagasa handle segment
    ("WagasaTeal",      ( 64, 118, 102)),  # 11 forest-teal wagasa oil-paper canopy body
    ("WagasaTealDark",  ( 44,  86,  74)),  # 12 deep wagasa rib fold shade
    ("BlossomWhite",    (248, 245, 236)),  # 13 chunky white blossom accents on wagasa canopy
    ("CordRed",         (178,  44,  58)),  # 14 scabbard sageo cord tie
    ("BrassRing",       (208, 172,  92)),  # 15 wagasa rib ring & fittings
]

# Dedicated 16-color palette for Liko's Simplified Alien Pistol (`Tex_Weapon_LikoAlienPistol_Palette.png`)
LIKO_PISTOL_PALETTE = [
    ("FrameCharcoal",   ( 44,  40,  50)),  # 0  lifted readable charcoal ribbed barrel collar, grip core & lower tank nozzle cap
    ("FrameViolet",     ( 78,  66, 102)),  # 1  sci-fi muted violet-slate receiver frame & thick trigger guard
    ("BarrelWhite",     (248, 248, 252)),  # 2  crisp pure white split square sci-fi muzzle, receiver shroud & tank lid ring
    ("BarrelShade",     (210, 214, 224)),  # 3  subtle cool silver-white recessed barrel seam & grip side plate
    ("GripOrange",      (244, 126,  38)),  # 4  vivid pumpkin-orange grip pommel, top/rear arch rail, funnel & carrot emblem
    ("OrangeDeep",      (202,  88,  24)),  # 5  warm shaded orange accent
    ("JuiceCoral",      (248, 104,  72)),  # 6  bright luminous coral-orange carrot juice canister main fill
    ("JuiceGlow",       (255, 178, 136)),  # 7  glowing peach-coral carrot juice pulp highlight & upper curved energy tube
    ("JuiceGlassRim",   (234, 240, 248)),  # 8  crisp pale glass canister shoulder/bottom rim
    ("NeonLime",        (144, 232,  66)),  # 9  sci-fi neon-lime receiver indicator bar & trigger accent
    ("LeafGreen",       ( 88, 174,  62)),  # 10 crisp carrot leaf green on flush side carrot emblem
    ("Pad11",           (248, 248, 252)),
    ("Pad12",           (244, 126,  38)),
    ("Pad13",           (248, 104,  72)),
    ("Pad14",           ( 78,  66, 102)),
    ("Pad15",           ( 44,  40,  50)),
]


def write_custom_palette_png(out_path, palette_list):
    arr = np.zeros((16, 16, 3), dtype=np.uint8)
    for idx, (_, rgb) in enumerate(palette_list):
        arr[:, idx, :] = rgb
    write_png_rgb(out_path, arr)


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
# 6. Chu2u & Chu2uAlien — Giant Soft Zero-Gravity Cosmic Cat Bolster Pillow (`CosmicCatPillow`)
#    Smooth analytical cushion normals (ZERO InnerCrease stripes across plush face!)
#    + Dedicated 128x128 pixel-clean pastel fabric cover PNG (alien eyes, w mouth, stars, Saturn!)
#    + 5 seamlessly overlapping articulated pillow segments + twin bouncy alien antennae!
# =============================================================================
class SmoothUVMesh:
    """Smooth-normal UV mesh exporter matching Unity's OBJ X-mirror convention cleanly."""

    def __init__(self, name="PlushPart"):
        self.name = name
        self.verts = []
        self.uvs = []
        self.norms = []
        self.faces = []

    def add_vert(self, p, uv, n):
        idx = len(self.verts)
        self.verts.append([float(p[0]), float(p[1]), float(p[2])])
        self.uvs.append([float(uv[0]), float(uv[1])])
        nn = np.asarray(n, dtype=np.float64)
        nl = float(np.linalg.norm(nn))
        nn = nn / nl if nl > 1e-8 else np.array([0.0, 1.0, 0.0])
        self.norms.append([float(nn[0]), float(nn[1]), float(nn[2])])
        return idx

    def add_quad_idx(self, a, b, c, d, ref_outward=None):
        if ref_outward is not None:
            pa, pb, pc = np.array(self.verts[a]), np.array(self.verts[b]), np.array(self.verts[c])
            cr = np.cross(pb - pa, pc - pa)
            if float(np.dot(cr, ref_outward)) < 0.0:
                b, d = d, b
        self.faces.append([a, b, c, d])

    def add_tri_idx(self, a, b, c, ref_outward=None):
        if ref_outward is not None:
            pa, pb, pc = np.array(self.verts[a]), np.array(self.verts[b]), np.array(self.verts[c])
            cr = np.cross(pb - pa, pc - pa)
            if float(np.dot(cr, ref_outward)) < 0.0:
                b, c = c, b
        self.faces.append([a, b, c])

    def add_ellipsoid(self, center, rx, ry, rz, u_center, v_center, u_span=0.03, v_span=0.03,
                      lat=6, lon=10, euler_deg=(0, 0, 0)):
        rot = LowPolyMesh._rot_mat(euler_deg) if euler_deg != (0, 0, 0) else np.eye(3)
        c_arr = np.asarray(center, dtype=np.float64)
        rings = []
        for il in range(1, lat):
            phi = math.pi * il / lat
            ny_l = math.cos(phi)
            rr = math.sin(phi)
            ring = []
            for ig in range(lon):
                th = 2.0 * math.pi * ig / lon
                nx_l, nz_l = math.cos(th) * rr, math.sin(th) * rr
                p_l = np.array([nx_l * rx, ny_l * ry, nz_l * rz])
                n_l = np.array([nx_l / max(1e-4, rx), ny_l / max(1e-4, ry), nz_l / max(1e-4, rz)])
                p_w = c_arr + rot @ p_l
                n_w = rot @ n_l
                uv = (u_center + (ig / lon - 0.5) * u_span, v_center + (0.5 - il / lat) * v_span)
                ring.append(self.add_vert(p_w, uv, n_w))
            rings.append(ring)

        p_top = self.add_vert(c_arr + rot @ np.array([0.0,  ry, 0.0]), (u_center, v_center + v_span * 0.5), rot @ np.array([0.0,  1.0, 0.0]))
        p_bot = self.add_vert(c_arr + rot @ np.array([0.0, -ry, 0.0]), (u_center, v_center - v_span * 0.5), rot @ np.array([0.0, -1.0, 0.0]))

        for ig in range(lon):
            jg = (ig + 1) % lon
            self.add_tri_idx(p_top, rings[0][jg], rings[0][ig], rot @ np.array([0.0, 1.0, 0.0]))
        for ir in range(len(rings) - 1):
            for ig in range(lon):
                jg = (ig + 1) % lon
                pa = np.array(self.verts[rings[ir + 1][jg]])
                outw = pa - c_arr
                self.add_quad_idx(rings[ir + 1][jg], rings[ir + 1][ig], rings[ir][ig], rings[ir][jg], outw)
        last = rings[-1]
        for ig in range(lon):
            jg = (ig + 1) % lon
            self.add_tri_idx(p_bot, last[ig], last[jg], rot @ np.array([0.0, -1.0, 0.0]))

    def write_obj(self, out_path):
        lines = [f"# Chu2uDungeon Smooth UV Plush OBJ: {self.name}\n"]
        for x, y, z in self.verts:
            lines.append(f"v {-x:.6f} {y:.6f} {z:.6f}\n")
        for u, v in self.uvs:
            lines.append(f"vt {u:.6f} {v:.6f}\n")
        for nx, ny, nz in self.norms:
            lines.append(f"vn {-nx:.6f} {ny:.6f} {nz:.6f}\n")
        for fa in self.faces:
            fa_out = list(reversed(fa))
            toks = [f"{vi + 1}/{vi + 1}/{vi + 1}" for vi in fa_out]
            lines.append("f " + " ".join(toks) + "\n")
        with open(out_path, "w", encoding="utf-8", newline="\n") as f:
            f.writelines(lines)
        tri_count = sum(len(fa) - 2 for fa in self.faces)
        return len(self.verts), tri_count


def write_cosmic_cat_pillow_texture(out_path):
    """Generates a crisp 128x128 pixel-art fabric cover texture for Chu2u's Cosmic Cat bolster pillow."""
    W, H = 128, 128
    # Base warm milky-cream ivory plush cloth (#FCFDF0 — bright & huggable under 4-step Toon shading!)
    img = np.zeros((H, W, 3), dtype=np.uint8)
    cream = np.array([252, 253, 240], dtype=np.uint8)
    cream_edge = np.array([242, 246, 224], dtype=np.uint8)
    back_tint = np.array([246, 249, 232], dtype=np.uint8)
    eye_rim = np.array([150, 192, 108], dtype=np.uint8)
    eye_fill = np.array([184, 220, 138], dtype=np.uint8)
    eye_hi = np.array([228, 244, 202], dtype=np.uint8)
    mouth_col = np.array([82, 94, 72], dtype=np.uint8)
    star_fill = np.array([178, 214, 132], dtype=np.uint8)
    star_hi = np.array([244, 249, 232], dtype=np.uint8)
    dot_sage = np.array([194, 224, 150], dtype=np.uint8)
    dot_soft = np.array([214, 234, 180], dtype=np.uint8)
    saturn_col = np.array([168, 208, 122], dtype=np.uint8)
    saturn_shade = np.array([144, 186, 98], dtype=np.uint8)
    saturn_ring = np.array([249, 252, 240], dtype=np.uint8)
    ear_inner = np.array([222, 236, 196], dtype=np.uint8)
    ant_stem = np.array([152, 194, 108], dtype=np.uint8)
    ant_bulb = np.array([188, 224, 140], dtype=np.uint8)
    ant_hi = np.array([236, 248, 212], dtype=np.uint8)

    img[:, :] = cream

    # UV grid in pixel centers: u in [0,1], v in [0,1] (row 0 = v=1.0 top!)
    us = (np.arange(W) + 0.5) / W
    vs = 1.0 - (np.arange(H) + 0.5) / H
    UU, VV = np.meshgrid(us, vs)

    # Region 1: Front pillow face u in [0.00, 0.44] (center u = 0.22)
    # Soft pillow side-edge gradient near u=0.02 and u=0.42
    front_side = (UU < 0.05) | ((UU > 0.39) & (UU < 0.44))
    img[front_side] = cream_edge

    # Region 2: Back pillow face u in [0.44, 0.80] (center u = 0.62)
    back_mask = (UU >= 0.44) & (UU < 0.80)
    img[back_mask] = back_tint

    # Region 3: Cat Ears swatch u in [0.80, 0.90]
    ear_mask = (UU >= 0.80) & (UU < 0.90)
    img[ear_mask] = cream
    img[(UU >= 0.85) & (UU < 0.90)] = ear_inner

    # Region 4: Alien Antennae swatch u in [0.90, 1.00] (v<0.45 stem, v>=0.45 luminous bulb)
    img[(UU >= 0.90) & (VV < 0.46)] = ant_stem
    img[(UU >= 0.90) & (VV >= 0.46)] = ant_bulb
    img[(UU >= 0.90) & (VV >= 0.78)] = ant_hi

    def draw_rot_ellipse(uc, vc, ru, rv, deg, col, clip_u=(0.0, 0.44)):
        ang = math.radians(deg)
        ca, sa = math.cos(ang), math.sin(ang)
        du = UU - uc
        dv = VV - vc
        xr = du * ca + dv * sa
        yr = -du * sa + dv * ca
        m = ((xr / ru) ** 2 + (yr / rv) ** 2 <= 1.0) & (UU >= clip_u[0]) & (UU <= clip_u[1])
        img[m] = col

    def draw_star(uc, vc, r_out, r_in, col, rot_deg=18.0, clip_u=(0.0, 0.44)):
        du = UU - uc
        dv = VV - vc
        rr = np.sqrt(du * du + dv * dv)
        ang = np.arctan2(dv, du) - math.radians(rot_deg)
        # Smooth rounded 5-point star profile
        wave = 0.5 + 0.5 * np.cos(5.0 * ang)
        r_lim = r_in + (r_out - r_in) * (wave ** 1.35)
        m = (rr <= r_lim) & (UU >= clip_u[0]) & (UU <= clip_u[1])
        img[m] = col

    def draw_dot(uc, vc, r, col, clip_u=(0.0, 0.80)):
        m = ((UU - uc) ** 2 + (VV - vc) ** 2 <= r * r) & (UU >= clip_u[0]) & (UU <= clip_u[1])
        img[m] = col

    # -------------------------------------------------------------------------
    # A. TOP FACE (v ~ 0.72..0.93): Iconic Cosmic Cat Big Slanted Alien Eyes + w Mouth!
    # -------------------------------------------------------------------------
    # Left & right slanted alien eyes (\  / matching reference: outer corners high, inner corners pointing toward w mouth!)
    for side in (-1.0, 1.0):
        ec_u = 0.22 + side * 0.088
        ec_v = 0.828
        tilt = 34.0 * side
        # Crisp soft sage rim + pastel lime fill + luminous top-inner crescent!
        draw_rot_ellipse(ec_u, ec_v, 0.068, 0.044, tilt, eye_rim)
        draw_rot_ellipse(ec_u, ec_v, 0.060, 0.036, tilt, eye_fill)
        draw_rot_ellipse(ec_u + side * 0.008, ec_v + 0.011, 0.036, 0.018, tilt, eye_hi)

    # Adorable centered 'w' cat mouth right between lower eyes (v ~ 0.774)
    for side in (-1.0, 1.0):
        # Two tiny rounded U-arcs joined in the middle -> unmistakable crisp 'w' at 53 px/m!
        mc_u = 0.22 + side * 0.017
        mc_v = 0.776
        rr = np.sqrt((UU - mc_u) ** 2 + (VV - mc_v) ** 2)
        m_arc = (rr >= 0.006) & (rr <= 0.020) & (VV <= mc_v + 0.004) & (UU >= 0.175) & (UU <= 0.265)
        img[m_arc] = mouth_col

    # -------------------------------------------------------------------------
    # B. UPPER CHEST & WAIST (v ~ 0.30..0.68): Big Glowing Star + Constellation Stars & Dots!
    # -------------------------------------------------------------------------
    # Prominent soft-glow chest star (matching reference below left eye!)
    draw_star(0.145, 0.615, 0.062, 0.030, star_fill, rot_deg=14.0)
    draw_star(0.145, 0.615, 0.032, 0.016, star_hi,   rot_deg=14.0)
    draw_dot(0.295, 0.650, 0.014, dot_soft)
    draw_dot(0.325, 0.560, 0.018, dot_sage)
    draw_dot(0.088, 0.515, 0.014, dot_soft)

    # Mid-belly star + scattered pastel mint polka dots
    draw_star(0.245, 0.435, 0.044, 0.022, star_fill, rot_deg=26.0)
    draw_dot(0.125, 0.465, 0.019, dot_soft)
    draw_dot(0.315, 0.380, 0.015, dot_soft)
    draw_dot(0.145, 0.345, 0.024, dot_sage)
    draw_dot(0.255, 0.315, 0.014, dot_soft)
    draw_star(0.320, 0.295, 0.028, 0.014, dot_sage, rot_deg=10.0)

    # -------------------------------------------------------------------------
    # C. BOTTOM BOLSTER (v ~ 0.06..0.28): Big Pastel Sage Saturn Ringed Planet!
    # -------------------------------------------------------------------------
    sc_u, sc_v = 0.235, 0.165
    sr = 0.088
    # Back half of diagonal white ring (lower-left to upper-right, matching reference!)
    ang = math.radians(24.0)
    ca, sa = math.cos(ang), math.sin(ang)
    du = UU - sc_u
    dv = VV - sc_v
    xr = du * ca + dv * sa
    yr = -du * sa + dv * ca
    ring_outer = (xr / 0.142) ** 2 + (yr / 0.040) ** 2 <= 1.0
    ring_inner = (xr / 0.102) ** 2 + (yr / 0.022) ** 2 <= 1.0
    ring_band = ring_outer & (~ring_inner) & (UU >= 0.02) & (UU <= 0.42)
    img[ring_band & (yr >= 0.0)] = saturn_ring

    # Planet sphere with subtle lower shadow crescent
    p_dist = np.sqrt(du * du + dv * dv)
    p_mask = (p_dist <= sr) & (UU >= 0.02) & (UU <= 0.42)
    img[p_mask] = saturn_col
    p_shade = p_mask & ((du * 0.4 - dv * 0.9) > 0.032)
    img[p_shade] = saturn_shade

    # Front half of diagonal creamy-white planetary ring crossing in front!
    img[ring_band & (yr < 0.012)] = saturn_ring
    draw_dot(0.095, 0.215, 0.018, dot_sage)
    draw_dot(0.110, 0.105, 0.013, dot_soft)
    draw_dot(0.355, 0.240, 0.014, dot_soft)

    # -------------------------------------------------------------------------
    # D. BACK SIDE DECOR (u in [0.44, 0.80]): Cozy constellation stars & dots
    #    so the pillow also looks adorable from behind in 3rd-person dungeon view!
    # -------------------------------------------------------------------------
    draw_star(0.62, 0.74, 0.052, 0.026, star_fill, rot_deg=18.0, clip_u=(0.45, 0.79))
    draw_star(0.62, 0.74, 0.025, 0.012, star_hi,   rot_deg=18.0, clip_u=(0.45, 0.79))
    draw_star(0.55, 0.42, 0.042, 0.020, dot_sage,  rot_deg=8.0,  clip_u=(0.45, 0.79))
    draw_star(0.69, 0.22, 0.048, 0.023, star_fill, rot_deg=24.0, clip_u=(0.45, 0.79))
    for bu, bv, br in [(0.52, 0.84, 0.018), (0.71, 0.64, 0.020), (0.64, 0.52, 0.016),
                       (0.53, 0.28, 0.018), (0.72, 0.38, 0.015), (0.58, 0.14, 0.017)]:
        draw_dot(bu, bv, br, dot_soft, clip_u=(0.45, 0.79))

    write_png_rgb(out_path, img)


def _pillow_profile_rx_rz(y_w):
    """Smooth continuous chubby bolster cushion half-width (rx) & half-depth (rz) along world Y [-0.385 .. +0.490]."""
    # Chubby huggable dakimakura proportions matching official art: soft cinched waist at y=0, plump head & foot!
    waist = 1.0 - 0.16 * math.exp(-((y_w / 0.13) ** 2))
    head_flare = 1.0 + 0.09 * math.exp(-(((y_w - 0.34) / 0.16) ** 2))
    foot_flare = 1.0 + 0.05 * math.exp(-(((y_w + 0.27) / 0.13) ** 2))
    rx = 0.156 * waist * head_flare * foot_flare
    rz = 0.108 * waist * (0.98 + 0.04 * head_flare)
    # Smooth pillow dome closure at top (+0.420 -> +0.490) and bottom (-0.315 -> -0.385)
    if y_w > 0.420:
        t = min(1.0, (y_w - 0.420) / 0.070)
        cap = math.sqrt(max(0.0, 1.0 - t * t))
        rx *= max(0.04, cap)
        rz *= max(0.04, cap)
    elif y_w < -0.315:
        t = min(1.0, (-0.315 - y_w) / 0.070)
        cap = math.sqrt(max(0.0, 1.0 - t * t))
        rx *= max(0.04, cap)
        rz *= max(0.04, cap)
    return rx, rz


def _pillow_uv_for_point(x, y_w, z, rx, rz):
    """Continuous front/back pillow cover UV mapping across all 5 articulated bolster segments."""
    v = (y_w - (-0.385)) / (0.490 - (-0.385))
    v = max(0.015, min(0.985, v))
    # Front (+Z) maps to u in [0.02, 0.42]; Back (-Z) maps to u in [0.46, 0.78]
    nx = max(-1.0, min(1.0, x / max(1e-4, rx)))
    ang = math.atan2(x / max(1e-4, rx), z / max(1e-4, rz))  # 0 at +Z front, +/-pi at -Z back
    if abs(ang) <= math.pi * 0.52:
        # Smooth front wrap: +X (screen left from +Z camera) -> smaller u, -X -> larger u
        t = ang / (math.pi * 0.52)  # -1 .. +1
        u = 0.22 - t * 0.195
    else:
        # Back wrap
        s = (ang - math.pi) if ang > 0 else (ang + math.pi)
        t = max(-1.0, min(1.0, s / (math.pi * 0.48)))
        u = 0.62 + t * 0.16
    return u, v


def _build_bolster_segment(name, pivot_y, y_world_min, y_world_max, round_bot_taper=False, round_top_taper=False,
                           is_global_top=False, is_global_bot=False, n_rings=10, n_sides=16):
    """Builds one smooth-normal pillow bolster segment with rounded overlapping ball-joint ends (zero cracks!)."""
    m = SmoothUVMesh(name)
    ys = np.linspace(y_world_min, y_world_max, n_rings)
    rings = []
    # Split along the side seam (angle = +/-pi/2) so front & back UVs NEVER stretch across the texture!
    angles = []
    # Front arc: -pi/2 -> +pi/2 (n_sides//2 + 1 verts), Back arc: +pi/2 -> +3pi/2 (n_sides//2 + 1 verts)
    half = n_sides // 2
    front_angs = [(-0.5 * math.pi + math.pi * i / half) for i in range(half + 1)]
    back_angs  = [( 0.5 * math.pi + math.pi * i / half) for i in range(half + 1)]

    def make_arc_rings(arc_angs, is_front):
        arc_rings = []
        for ri, yw in enumerate(ys):
            rx, rz = _pillow_profile_rx_rz(float(yw))
            # Soft spherical dome taper on overlapping internal ball-joint ends so adjacent segments nest seamlessly!
            joint_scale = 1.0
            ny_bias = 0.0
            if round_bot_taper and yw < y_world_min + 0.048:
                u_t = max(0.0, (y_world_min + 0.048 - yw) / 0.048)
                joint_scale = math.sqrt(max(0.08, 1.0 - 0.72 * u_t * u_t)) * 0.965
                ny_bias = -0.65 * u_t
            if round_top_taper and yw > y_world_max - 0.048:
                u_t = max(0.0, (yw - (y_world_max - 0.048)) / 0.048)
                joint_scale = min(joint_scale, math.sqrt(max(0.08, 1.0 - 0.72 * u_t * u_t)) * 0.965)
                ny_bias = 0.65 * u_t
            if is_global_top and yw > 0.425:
                ny_bias = max(ny_bias, (yw - 0.425) / 0.065)
            if is_global_bot and yw < -0.320:
                ny_bias = min(ny_bias, -(-0.320 - yw) / 0.065)

            rx_s = rx * joint_scale
            rz_s = rz * joint_scale
            yl = float(yw) - pivot_y
            ring = []
            for ai, ang in enumerate(arc_angs):
                sx, cz = math.sin(ang), math.cos(ang)
                # Subtle squircle plumpness (p = 0.88) so the pillow feels plush & flat-fronted like a dakimakura!
                sq_x = math.copysign(abs(sx) ** 0.86, sx)
                sq_z = math.copysign(abs(cz) ** 0.88, cz)
                px = sq_x * rx_s
                pz = sq_z * rz_s
                # Smooth analytical cushion normal (no flat facets -> zero InnerCrease stripes across face!)
                nx = sx / max(0.02, rx)
                nz = cz / max(0.02, rz)
                ny = ny_bias * 6.5
                v_uv = max(0.015, min(0.985, (float(yw) - (-0.385)) / (0.490 - (-0.385))))
                if is_front:
                    # Front: ang in [-pi/2, +pi/2]; +X -> smaller u (screen left), -X -> larger u (screen right)
                    t_u = ang / (0.5 * math.pi)
                    u_uv = 0.22 - t_u * 0.195
                else:
                    t_u = (ang - math.pi) / (0.5 * math.pi)
                    u_uv = 0.62 + t_u * 0.165
                ring.append(m.add_vert((px, yl, pz), (u_uv, v_uv), (nx, ny, nz)))
            arc_rings.append(ring)

        for ri in range(len(arc_rings) - 1):
            for ai in range(len(arc_angs) - 1):
                a = arc_rings[ri][ai]
                b = arc_rings[ri][ai + 1]
                c = arc_rings[ri + 1][ai + 1]
                d = arc_rings[ri + 1][ai]
                mid_p = 0.25 * (np.array(m.verts[a]) + np.array(m.verts[b]) + np.array(m.verts[c]) + np.array(m.verts[d]))
                outw = np.array([mid_p[0], 0.0, mid_p[2]])
                m.add_quad_idx(a, b, c, d, outw)
        return arc_rings

    f_rings = make_arc_rings(front_angs, True)
    b_rings = make_arc_rings(back_angs, False)

    # Close top & bottom caps cleanly with smooth normals
    v_top = max(0.015, min(0.985, (y_world_max - (-0.385)) / (0.490 - (-0.385))))
    v_bot = max(0.015, min(0.985, (y_world_min - (-0.385)) / (0.490 - (-0.385))))
    c_top = m.add_vert((0.0, y_world_max - pivot_y, 0.0), (0.22, v_top), (0.0,  1.0, 0.0))
    c_bot = m.add_vert((0.0, y_world_min - pivot_y, 0.0), (0.22, v_bot), (0.0, -1.0, 0.0))
    for rset in (f_rings, b_rings):
        for ai in range(len(rset[0]) - 1):
            m.add_tri_idx(c_bot, rset[0][ai], rset[0][ai + 1], np.array([0.0, -1.0, 0.0]))
            m.add_tri_idx(c_top, rset[-1][ai + 1], rset[-1][ai], np.array([0.0,  1.0, 0.0]))
    return m


def build_cosmic_cat_pillow():
    """Builds Chu2u's Giant Soft Zero-Gravity Cosmic Cat Bolster Pillow (`CosmicCatPillow`)."""
    tex_path = os.path.join(OUT_DIR, "Tex_Weapon_CosmicCatPillow.png")
    write_cosmic_cat_pillow_texture(tex_path)
    print(f"  Pillow Cover PNG: {os.path.getsize(tex_path)} B (128x128 crisp pixel fabric)")

    # 1. Core gripped waist (`y = -0.115 .. +0.115`)
    core = _build_bolster_segment(
        "Weapon_CosmicCatPillow_Core", pivot_y=0.0,
        y_world_min=-0.115, y_world_max=0.115,
        round_bot_taper=True, round_top_taper=True, n_rings=9, n_sides=16)
    vc, tc = core.write_obj(os.path.join(OUT_DIR, "Weapon_CosmicCatPillow_Core.obj"))
    print(f"  Pillow Core     : verts={vc:4d}, tris={tc:4d}")

    # 2. Upper Soft Zero-G Chain: PillowTop_0 (pivot y=+0.075) -> PillowTop_1 (pivot y=+0.245, head + cat ears!)
    top0 = _build_bolster_segment(
        "Weapon_CosmicCatPillow_Top_0", pivot_y=0.075,
        y_world_min=0.022, y_world_max=0.292,
        round_bot_taper=True, round_top_taper=True, n_rings=10, n_sides=16)
    vt0, tt0 = top0.write_obj(os.path.join(OUT_DIR, "Weapon_CosmicCatPillow_Top_0.obj"))

    top1 = _build_bolster_segment(
        "Weapon_CosmicCatPillow_Top_1", pivot_y=0.245,
        y_world_min=0.192, y_world_max=0.488,
        round_bot_taper=True, round_top_taper=False, is_global_top=True, n_rings=11, n_sides=16)
    # Add two clean single-piece tapered soft plush cat ears at top-left & top-right corners of PillowTop_1!
    for sx in (-1.0, 1.0):
        # Smooth 6-ring tapered cat-ear loft (wide plush base blending into crown -> cute rounded triangular tip!)
        ear_base = np.array([sx * 0.112, 0.200, 0.002], dtype=np.float64)
        ear_axis = np.array([sx * 0.50, 0.866, 0.0], dtype=np.float64)   # tilts outward 30 deg
        ear_perp = np.array([-sx * 0.866, 0.50, 0.0], dtype=np.float64)
        ear_z    = np.array([0.0, 0.0, 1.0], dtype=np.float64)
        ear_h = 0.088
        ear_rings = []
        n_er = 6
        n_es = 10
        for ir in range(n_er):
            t = ir / (n_er - 1)  # 0 at base -> 1 at rounded tip
            # Smooth triangular cushion profile with soft rounded tip
            r_x = 0.052 * ((1.0 - t * 0.86) ** 0.78) * math.sqrt(max(0.06, 1.0 - max(0.0, (t - 0.72) / 0.28) ** 2))
            r_z = 0.044 * ((1.0 - t * 0.82) ** 0.82) * math.sqrt(max(0.06, 1.0 - max(0.0, (t - 0.72) / 0.28) ** 2))
            ring = []
            for iside in range(n_es):
                th = 2.0 * math.pi * iside / n_es
                ca, sa = math.cos(th), math.sin(th)
                p = ear_base + ear_axis * (t * ear_h) + ear_perp * (ca * r_x) + ear_z * (sa * r_z)
                n = ear_perp * (ca / max(0.01, r_x)) + ear_z * (sa / max(0.01, r_z)) + ear_axis * (0.45 + 1.4 * t)
                # Subtle pale inner ear tint on front center faces (sa > 0.45)
                u_e = 0.875 if (sa > 0.45 and 0.18 < t < 0.72) else 0.825
                ring.append(top1.add_vert(p, (u_e, 0.50), n))
            ear_rings.append(ring)
        for ir in range(n_er - 1):
            for iside in range(n_es):
                js = (iside + 1) % n_es
                pa = np.array(top1.verts[ear_rings[ir][iside]])
                outw = pa - (ear_base + ear_axis * ((ir / (n_er - 1)) * ear_h))
                top1.add_quad_idx(ear_rings[ir][iside], ear_rings[ir][js], ear_rings[ir + 1][js], ear_rings[ir + 1][iside], outw)
        tip_v = top1.add_vert(ear_base + ear_axis * (ear_h + 0.006), (0.825, 0.50), ear_axis)
        for iside in range(n_es):
            js = (iside + 1) % n_es
            top1.add_tri_idx(tip_v, ear_rings[-1][js], ear_rings[-1][iside], ear_axis)
    vt1, tt1 = top1.write_obj(os.path.join(OUT_DIR, "Weapon_CosmicCatPillow_Top_1.obj"))
    print(f"  PillowTop       : seg0=({vt0}v/{tt0}t), seg1=({vt1}v/{tt1}t)")

    # 3. Lower Soft Zero-G Chain: PillowBot_0 (pivot y=-0.075) -> PillowBot_1 (pivot y=-0.220, Saturn foot!)
    bot0 = _build_bolster_segment(
        "Weapon_CosmicCatPillow_Bot_0", pivot_y=-0.075,
        y_world_min=-0.268, y_world_max=-0.022,
        round_bot_taper=True, round_top_taper=True, n_rings=10, n_sides=16)
    vb0, tb0 = bot0.write_obj(os.path.join(OUT_DIR, "Weapon_CosmicCatPillow_Bot_0.obj"))

    bot1 = _build_bolster_segment(
        "Weapon_CosmicCatPillow_Bot_1", pivot_y=-0.220,
        y_world_min=-0.385, y_world_max=-0.168,
        round_bot_taper=False, round_top_taper=True, is_global_bot=True, n_rings=11, n_sides=16)
    # Soft tucked pillow bottom corners (subtle dakimakura cushion drape, never sticking out like tiny feet!)
    for sx in (-1.0, 1.0):
        bot1.add_ellipsoid(
            center=(sx * 0.098, -0.108, 0.0),
            rx=0.054, ry=0.048, rz=0.054,
            u_center=0.825, v_center=0.50, u_span=0.02, v_span=0.02,
            lat=4, lon=8)
    vb1, tb1 = bot1.write_obj(os.path.join(OUT_DIR, "Weapon_CosmicCatPillow_Bot_1.obj"))
    print(f"  PillowBot       : seg0=({vb0}v/{tb0}t), seg1=({vb1}v/{tb1}t)")

    # 4. Twin Bouncy Zero-G Alien Antennae (`AntL`, `AntR` — children of PillowTop_1!)
    for ant_name, tilt_z, stalk_h in (("AntL", 16.0, 0.088), ("AntR", -24.0, 0.080)):
        am = SmoothUVMesh(f"Weapon_CosmicCatPillow_{ant_name}")
        # Plump sage-green stalk (rounded capsule from y=-0.015 tucked into crown up to bulb)
        am.add_ellipsoid(
            center=(0.0, stalk_h * 0.45, 0.0),
            rx=0.016, ry=stalk_h * 0.62, rz=0.016,
            u_center=0.95, v_center=0.25, u_span=0.04, v_span=0.14,
            lat=5, lon=8, euler_deg=(0.0, 0.0, tilt_z))
        # Cute plump luminous sage-lime bobble bulb at tip!
        rad = math.radians(tilt_z)
        bx = -math.sin(rad) * (stalk_h + 0.012)
        by =  math.cos(rad) * (stalk_h + 0.012)
        am.add_ellipsoid(
            center=(bx, by, 0.0),
            rx=0.036, ry=0.032, rz=0.034,
            u_center=0.95, v_center=0.72, u_span=0.04, v_span=0.38,
            lat=5, lon=10, euler_deg=(0.0, 0.0, tilt_z))
        va, ta = am.write_obj(os.path.join(OUT_DIR, f"Weapon_CosmicCatPillow_{ant_name}.obj"))
        print(f"  Pillow{ant_name:4s}      : verts={va:4d}, tris={ta:4d}")

    return {
        "PillowTop": {
            "pivots_local_unity": [[0.0, 0.075, 0.0], [0.0, 0.245, 0.0]],
            "tip_local_unity": [0.0, 0.245, 0.0],
        },
        "PillowBot": {
            "pivots_local_unity": [[0.0, -0.075, 0.0], [0.0, -0.220, 0.0]],
            "tip_local_unity": [0.0, -0.170, 0.0],
        },
        "PillowAntL": {
            "pivot_on_top1_unity": [-0.034, 0.224, 0.008],
            "tip_local_unity": [-0.032, 0.115, 0.0],
        },
        "PillowAntR": {
            "pivot_on_top1_unity": [0.036, 0.220, 0.008],
            "tip_local_unity": [0.044, 0.105, 0.0],
        },
    }


# =============================================================================
# 7. Hazel — Disciplinary Committee Handheld Megaphone (`Megaphone`)
#    Classic white & navy flared bullhorn with bold gold & crimson disciplinary rings,
#    chunky recessed bell + prominent white acoustic bullet cone, anti-swallow 53 px/m proportions!
# =============================================================================
def build_megaphone():
    pal_path = os.path.join(OUT_DIR, "Tex_Weapon_Megaphone_Palette.png")
    write_custom_palette_png(pal_path, MEGAPHONE_PALETTE)

    m = LowPolyMesh("Weapon_Megaphone")
    sides = 12
    yc = 0.128  # Barrel centerline height above hand grip center (0, 0, 0)

    def add_z_frustum(z0, z1, r0, r1, pal, cap0=False, cap1=False, invert=False):
        ring0, ring1 = [], []
        for i in range(sides):
            ang = 2.0 * math.pi * i / sides
            ca, sa = math.cos(ang), math.sin(ang)
            ring0.append([ca * r0, yc + sa * r0, z0])
            ring1.append([ca * r1, yc + sa * r1, z1])
        c0 = [0.0, yc, z0]
        c1 = [0.0, yc, z1]
        for i in range(sides):
            j = (i + 1) % sides
            if not invert:
                m.add_quad(ring0[i], ring0[j], ring1[j], ring1[i], pal)
            else:
                m.add_quad(ring0[j], ring0[i], ring1[i], ring1[j], pal)
            if cap0:
                if not invert:
                    m.add_tri(c0, ring0[j], ring0[i], pal)
                else:
                    m.add_tri(c0, ring0[i], ring0[j], pal)
            if cap1:
                if not invert:
                    m.add_tri(c1, ring1[i], ring1[j], pal)
                else:
                    m.add_tri(c1, ring1[j], ring1[i], pal)

    # 1. Chunky angled pistol-grip handle centered cleanly at (0, 0, 0) + red trigger & pommel cap
    m.add_box((0.0,  0.004, -0.004), (0.048, 0.148, 0.056), pal=0, euler_deg=(-14, 0, 0))
    m.add_box((0.0, -0.068, -0.022), (0.056, 0.024, 0.066), pal=1, euler_deg=(-14, 0, 0))
    m.add_box((0.0,  0.068,  0.012), (0.058, 0.040, 0.072), pal=1)  # Grip collar socket into motor housing
    m.add_box((0.0,  0.032,  0.034), (0.026, 0.036, 0.026), pal=6, euler_deg=(-14, 0, 0))  # Vivid red trigger switch

    # 2. Rear Navy Motor Housing + Bold AnchorGold & DisciplinaryRed Decorative Rings!
    add_z_frustum(-0.118, -0.098, 0.052, 0.068, pal=2, cap0=True)   # Rear dark navy endcap
    m.add_faceted_sphere((0.0, yc, -0.118), 0.022, 0.022, 0.012, pal=9, lat=3, lon=8)  # Mint power LED button
    add_z_frustum(-0.098, -0.072, 0.068, 0.074, pal=1)              # Rear navy sleeve
    add_z_frustum(-0.074, -0.048, 0.080, 0.080, pal=7, cap0=True, cap1=True)  # Bold AnchorGold decorative ring!
    for k in range(4):
        ang = k * math.pi * 0.5
        m.add_box((math.cos(ang) * 0.082, yc + math.sin(ang) * 0.082, -0.061), (0.020, 0.020, 0.020), pal=7, euler_deg=(0, 0, 45))
    add_z_frustum(-0.050, -0.020, 0.078, 0.078, pal=6, cap0=True, cap1=True)  # Bold DisciplinaryRed warning ring!
    add_z_frustum(-0.022,  0.046, 0.074, 0.076, pal=1)              # Main navy barrel housing

    # 3. Crisp White Flared Megaphone Bell Exterior (2-stage flare -> wide 0.296m mouth!)
    add_z_frustum(0.044, 0.145, 0.075, 0.112, pal=3)
    add_z_frustum(0.145, 0.242, 0.112, 0.146, pal=3)

    # 4. Thick Navy Front Rim Band (anti-swallow >= 0.032m wide, 0.026m thick lip!)
    add_z_frustum(0.236, 0.274, 0.148, 0.156, pal=1)
    # Front annular lip face connecting outer rim (r=0.156) -> inner lip (r=0.128)
    outer_lip, inner_lip = [], []
    for i in range(sides):
        ang = 2.0 * math.pi * i / sides
        ca, sa = math.cos(ang), math.sin(ang)
        outer_lip.append([ca * 0.156, yc + sa * 0.156, 0.274])
        inner_lip.append([ca * 0.128, yc + sa * 0.128, 0.274])
    for i in range(sides):
        j = (i + 1) % sides
        m.add_quad(outer_lip[i], outer_lip[j], inner_lip[j], inner_lip[i], pal=1)

    # 5. Deep Recessed Bell Interior (shaded silver-white outer inner wall + deeper slate throat)
    add_z_frustum(0.165, 0.274, 0.088, 0.128, pal=4, invert=True)
    add_z_frustum(0.068, 0.165, 0.048, 0.088, pal=5, cap0=True, invert=True)

    # 6. Prominent White Central Acoustic Compression Horn Bullet (signature megaphone silhouette!)
    add_z_frustum(0.072, 0.165, 0.038, 0.046, pal=3)
    add_z_frustum(0.165, 0.228, 0.046, 0.032, pal=3, cap1=True)
    add_z_frustum(0.160, 0.180, 0.048, 0.048, pal=7)  # Subtle gold accent band on acoustic bullet!

    v, t = m.write_obj(os.path.join(OUT_DIR, "Weapon_Megaphone.obj"))
    print(f"  Megaphone       : verts={v:4d}, tris={t:4d} (+ dedicated palette {os.path.getsize(pal_path)} B)")


# =============================================================================
# 8. Izayoi — Signature Katana (`IzayoiKatana`) + Back Weapon Mount Scabbard (`IzayoiBackSaya`)
#    & Fixed Back Closed Wagasa Umbrella (`IzayoiBackWagasa`)
#    Reference: izayoi_katana_and_back_weapons_crop.png (hero 53 px/m anti-swallow proportions!)
# =============================================================================
def _append_katana_hilt_and_tsuba(m, y_base, y_tsuba, scale_r=1.0):
    """Appends Izayoi's iconic charcoal-and-crimson diamond-wrapped hilt + antique gold pommel & circular tsuba."""
    hilt_len = y_tsuba - y_base
    y_mid = 0.5 * (y_base + y_tsuba)
    # Chunky charcoal hilt core (`pal=0`)
    m.add_box((0.0, y_mid, 0.0), (0.042 * scale_r, hilt_len, 0.050 * scale_r), pal=0)
    # Antique gold pommel cap (`kashira`, pal=4) + collar (`fuchi`, pal=4)
    m.add_box((0.0, y_base - 0.016, 0.0), (0.052 * scale_r, 0.038, 0.060 * scale_r), pal=4)
    m.add_box((0.0, y_tsuba - 0.018, 0.0), (0.052 * scale_r, 0.028, 0.060 * scale_r), pal=4)
    # Raised vivid crimson diamond hilt-wrap blocks (`tsuka-ito` hishigami, pal=2) visible from ALL 4 sides (±X and ±Z)!
    n_dia = 5
    for k in range(n_dia):
        ty = y_base + 0.038 + (k + 0.5) * ((hilt_len - 0.076) / n_dia)
        m.add_box((0.0, ty, 0.0), (0.052 * scale_r, 0.034, 0.034 * scale_r), pal=2, euler_deg=(45, 0, 0))
        m.add_box((0.0, ty, 0.0), (0.032 * scale_r, 0.034, 0.060 * scale_r), pal=2, euler_deg=(0, 0, 45))
    # Thick antique gold circular tsuba guard (`r=0.066m * scale_r`, pal=4 + dark inner groove pal=5)
    m.add_cylinder((0.0, y_tsuba, 0.0), 0.066 * scale_r, 0.066 * scale_r, 0.028, 12, pal=4)
    m.add_cylinder((0.0, y_tsuba, 0.0), 0.050 * scale_r, 0.050 * scale_r, 0.033, 12, pal=5)


def build_izayoi_katana_and_back_gear():
    pal_path = os.path.join(OUT_DIR, "Tex_Weapon_IzayoiGear_Palette.png")
    write_custom_palette_png(pal_path, IZAYOI_GEAR_PALETTE)

    # 1. Hand-held Drawn Signature Katana (`Weapon_IzayoiKatana.obj`) — grip centered at (0, 0, 0), blade along +Y!
    #    Heroic enlarged chibi proportions (~1.25m total length, ~10.4cm broad gleaming curved blade) so it reads unmistakably at 53 px/m!
    mk = LowPolyMesh("Weapon_IzayoiKatana")
    _append_katana_hilt_and_tsuba(mk, y_base=-0.195, y_tsuba=0.165, scale_r=1.18)
    # Chunky antique gold habaki blade collar right above tsuba
    mk.add_box((0.0, 0.200, 0.0), (0.044, 0.050, 0.088), pal=4)

    # Bold gracefully curved 5-segment katana blade (`y = 0.222 .. 1.065`, sweeping toward -Z by 0.125m!)
    # Cross-section: broad gleaming silver cutting bevel (+Z, pal=6) & cool-steel back flat (-Z, pal=7) + dark spine (pal=8)
    blade_rings = []
    segs = [
        (0.222,  0.000, 0.058, -0.046, 0.018),
        (0.395, -0.010, 0.056, -0.045, 0.018),
        (0.575, -0.028, 0.054, -0.043, 0.017),
        (0.760, -0.056, 0.050, -0.040, 0.016),
        (0.930, -0.092, 0.044, -0.034, 0.014),  # yokote shoulder before sharp kissaki tip
    ]
    for y, zc, z_front, z_back, hx in segs:
        blade_rings.append([
            [ 0.0, y, zc + z_front],        # 0: gleaming cutting edge (+Z)
            [  hx, y, zc + 0.006],          # 1: right ridge (+X)
            [  hx * 0.74, y, zc + z_back],  # 2: right spine
            [ -hx * 0.74, y, zc + z_back],  # 3: left spine
            [ -hx, y, zc + 0.006],          # 4: left ridge (-X)
        ])
    for i in range(len(blade_rings) - 1):
        r0, r1 = blade_rings[i], blade_rings[i + 1]
        mk.add_quad(r0[0], r0[1], r1[1], r1[0], pal=6)  # bright silver front-right edge
        mk.add_quad(r0[4], r0[0], r1[0], r1[4], pal=6)  # bright silver front-left edge
        mk.add_quad(r0[1], r0[2], r1[2], r1[1], pal=7)  # cool steel back-right flat
        mk.add_quad(r0[3], r0[4], r1[4], r1[3], pal=7)  # cool steel back-left flat
        mk.add_quad(r0[2], r0[3], r1[3], r1[2], pal=8)  # dark steel spine (mune)
    # Sharp diagonal kissaki blade tip (`y = 1.065, z = -0.128`)
    tip = [0.0, 1.065, -0.128]
    rl = blade_rings[-1]
    mk.add_tri(rl[0], rl[1], tip, pal=6)
    mk.add_tri(rl[4], rl[0], tip, pal=6)
    mk.add_tri(rl[1], rl[2], tip, pal=7)
    mk.add_tri(rl[3], rl[4], tip, pal=7)
    mk.add_tri(rl[2], rl[3], tip, pal=8)

    vk, tk = mk.write_obj(os.path.join(OUT_DIR, "Weapon_IzayoiKatana.obj"))
    print(f"  IzayoiKatana    : verts={vk:4d}, tris={tk:4d} (+ dedicated palette {os.path.getsize(pal_path)} B)")

    # 2. Enlarged Back Weapon Mount Scabbard (`Weapon_IzayoiBackSaya.obj`, mouth at y=+0.17 -> tip at y=-0.72, ~1.35x bolder!)
    ms = LowPolyMesh("Weapon_IzayoiBackSaya")
    saya_segs = [
        ( 0.170,  0.000, 0.035, 0.046, 4),  # bold gold koiguchi mouth ring
        ( 0.132, -0.002, 0.033, 0.043, 0),  # charcoal lacquer body
        (-0.055, -0.011, 0.033, 0.043, 0),
        (-0.160, -0.020, 0.037, 0.047, 14), # vivid red sageo cord band
        (-0.245, -0.028, 0.033, 0.043, 0),
        (-0.455, -0.050, 0.032, 0.042, 0),
        (-0.515, -0.058, 0.036, 0.046, 4),  # bold gold wave accent band 1
        (-0.585, -0.068, 0.032, 0.042, 0),
        (-0.640, -0.076, 0.036, 0.046, 4),  # bold gold wave accent band 2
        (-0.720, -0.088, 0.034, 0.044, 4),  # chunky antique-gold kojiri end cap
    ]
    s_sides = 10
    s_rings = []
    for y, zc, rx, rz, _ in saya_segs:
        ring = []
        for i in range(s_sides):
            ang = 2.0 * math.pi * i / s_sides
            ring.append([math.cos(ang) * rx, y, zc + math.sin(ang) * rz])
        s_rings.append(ring)
    for k in range(len(s_rings) - 1):
        r0, r1 = s_rings[k], s_rings[k + 1]
        pal = saya_segs[k][4]
        for i in range(s_sides):
            j = (i + 1) % s_sides
            ms.add_quad(r0[j], r0[i], r1[i], r1[j], pal)
    c_top = [0.0, saya_segs[0][0], saya_segs[0][1]]
    c_bot = [0.0, saya_segs[-1][0], saya_segs[-1][1]]
    for i in range(s_sides):
        j = (i + 1) % s_sides
        ms.add_tri(c_top, s_rings[0][i], s_rings[0][j], pal=1)
        ms.add_tri(c_bot, s_rings[-1][j], s_rings[-1][i], pal=4)
    vs, ts = ms.write_obj(os.path.join(OUT_DIR, "Weapon_IzayoiBackSaya.obj"))
    print(f"  IzayoiBackSaya  : verts={vs:4d}, tris={ts:4d}")

    # 2B. Enlarged Matching Sheathed Katana Hilt + Tsuba (`Weapon_IzayoiBackSaya_Hilt.obj`, y=+0.185..+0.555)
    mh = LowPolyMesh("Weapon_IzayoiBackSaya_Hilt")
    y_tsuba, y_pommel = 0.185, 0.555
    y_mid = 0.5 * (y_tsuba + y_pommel)
    mh.add_box((0.0, y_mid, 0.0), (0.049, y_pommel - y_tsuba, 0.058), pal=0)
    mh.add_box((0.0, y_pommel + 0.016, 0.0), (0.060, 0.042, 0.068), pal=4)
    mh.add_box((0.0, y_tsuba + 0.020, 0.0), (0.058, 0.032, 0.068), pal=4)
    for k in range(5):
        ty = y_tsuba + 0.044 + (k + 0.5) * ((y_pommel - y_tsuba - 0.084) / 5.0)
        mh.add_box((0.0, ty, 0.0), (0.060, 0.038, 0.038), pal=2, euler_deg=(45, 0, 0))
        mh.add_box((0.0, ty, 0.0), (0.038, 0.038, 0.068), pal=2, euler_deg=(0, 0, 45))
    mh.add_cylinder((0.0, y_tsuba, 0.0), 0.078, 0.078, 0.030, 12, pal=4)
    mh.add_cylinder((0.0, y_tsuba, 0.0), 0.060, 0.060, 0.035, 12, pal=5)
    vh, th = mh.write_obj(os.path.join(OUT_DIR, "Weapon_IzayoiBackSaya_Hilt.obj"))
    print(f"  IzayoiBackHilt  : verts={vh:4d}, tris={th:4d}")

    # 3. Enlarged Fixed Closed Back Wagasa Umbrella (`Weapon_IzayoiBackWagasa.obj`, ~1.32x bolder, total ~1.12m!)
    mw = LowPolyMesh("Weapon_IzayoiBackWagasa")
    # Chunky bamboo handle (`y = +0.21 .. +0.54`) + dark wooden inner grip (`y = +0.10 .. +0.22`) + brass end ring
    mw.add_cylinder((0.0, 0.375, 0.0), 0.030, 0.032, 0.32, 10, pal=9)
    mw.add_cylinder((0.0, 0.532, 0.0), 0.036, 0.036, 0.030, 10, pal=15)
    mw.add_cylinder((0.0, 0.165, 0.0), 0.029, 0.030, 0.13, 10, pal=10)
    # Bold scalloped bamboo rib rim (`y = +0.105`)
    mw.add_cylinder((0.0, 0.105, 0.0), 0.076, 0.068, 0.044, 12, pal=15)
    # Plump closed forest-teal oil-paper canopy body tapering from rim (`y = +0.088`) down to lotus tip (`y = -0.455`)
    mw.add_cylinder((0.0, -0.058, 0.0), 0.066, 0.076, 0.29, 12, pal=11)
    mw.add_cylinder((0.0, -0.325, 0.0), 0.042, 0.066, 0.25, 12, pal=11)
    # Subtle darker rib accent bands along the closed canopy
    mw.add_cylinder((0.0, -0.195, 0.0), 0.068, 0.068, 0.030, 12, pal=12)
    # 4 bold chunky white plum-blossom relief medallions (super crisp at 53 px/m!)
    for by, bang, br in ((-0.02, 0.35, 0.065), (-0.16, 2.35, 0.058), (-0.28, -0.55, 0.050), (-0.36, 1.55, 0.045)):
        bx = math.cos(bang) * br
        bz = math.sin(bang) * br
        mw.add_faceted_sphere((bx, by, bz), 0.033, 0.033, 0.033, pal=13, lat=3, lon=6)
    # Vivid crimson lotus-petal umbrella cap & tip (`y = -0.450 .. -0.575`)
    mw.add_cylinder((0.0, -0.475, 0.0), 0.056, 0.042, 0.065, 10, pal=2)
    mw.add_cylinder((0.0, -0.535, 0.0), 0.020, 0.045, 0.070, 10, pal=2)
    mw.add_faceted_sphere((0.0, -0.572, 0.0), 0.025, 0.025, 0.025, pal=3, lat=3, lon=6)
    vw, tw = mw.write_obj(os.path.join(OUT_DIR, "Weapon_IzayoiBackWagasa.obj"))
    print(f"  IzayoiBackWagasa: verts={vw:4d}, tris={tw:4d}")


# =============================================================================
# 9. Liko — Simplified Sci-Fi Carrot-Juice Alien Pistol (`LikoAlienPistol`)
#    Heavily simplified 4-block 53 px/m silhouette (NO dangling bunny charm or thin chains!):
#      1. Crisp split white square sci-fi muzzle + 3-ring charcoal ribbed neck + white/violet receiver
#      2. Angled charcoal/white grip + vivid orange pommel & curved rear arch bridge + lime indicator
#      3. Glowing peach-orange upper arched energy feed tube
#      4. Prominent under-barrel glowing coral-orange carrot juice canister magazine + flush carrot emblem
#    Grip centered at (0, 0, 0); muzzle points cleanly along +Z (matching Megaphone convention!).
# =============================================================================
def build_liko_alien_pistol():
    pal_path = os.path.join(OUT_DIR, "Tex_Weapon_LikoAlienPistol_Palette.png")
    write_custom_palette_png(pal_path, LIKO_PISTOL_PALETTE)

    m = LowPolyMesh("Weapon_LikoAlienPistol")
    yc = 0.128  # Main barrel centerline height above hand grip center (0, 0, 0)

    # 1. Chunky angled pistol grip centered cleanly at (0, 0, 0) + orange pommel + violet trigger guard
    m.add_box((0.0,  0.002, -0.004), (0.048, 0.146, 0.058), pal=0, euler_deg=(-16, 0, 0))   # Main grip core
    m.add_box((0.0,  0.006, -0.002), (0.056, 0.088, 0.036), pal=2, euler_deg=(-16, 0, 0))   # Crisp white side grip panel
    m.add_box((0.0, -0.068, -0.026), (0.056, 0.036, 0.070), pal=4, euler_deg=(-16, 0, 0))   # Vivid orange grip pommel
    m.add_box((0.0, -0.086, -0.032), (0.048, 0.018, 0.056), pal=0, euler_deg=(-16, 0, 0))   # Dark charcoal butt cap
    m.add_box((0.0,  0.062,  0.016), (0.058, 0.044, 0.072), pal=1)                          # Grip-to-receiver violet collar
    # Thick violet trigger guard loop + neon-lime trigger block
    m.add_box((0.0,  0.012,  0.054), (0.032, 0.022, 0.068), pal=1)                          # Lower guard bar
    m.add_box((0.0,  0.048,  0.082), (0.032, 0.068, 0.022), pal=1)                          # Front guard strut
    m.add_box((0.0,  0.040,  0.042), (0.024, 0.038, 0.024), pal=9, euler_deg=(-14, 0, 0))   # Neon-lime trigger

    # 2. Sci-Fi Receiver Body (white side shroud over muted violet-slate core + neon-lime energy bar!)
    m.add_box((0.0, yc - 0.006,  0.052), (0.066, 0.086, 0.168), pal=1)                      # Violet-slate inner frame
    m.add_box((0.0, yc + 0.002,  0.058), (0.078, 0.072, 0.146), pal=2)                      # Crisp white outer shroud
    m.add_box((0.0, yc + 0.038,  0.046), (0.056, 0.020, 0.142), pal=0)                      # Dark charcoal top rail
    m.add_box((0.0, yc + 0.006,  0.064), (0.084, 0.018, 0.056), pal=9)                      # Bright neon-lime side bar!

    # 3. Bold 3-Ring Charcoal Ribbed Barrel Collar (`z = +0.138 .. +0.218`)
    m.add_cylinder((0.0, yc, 0.178), 0.030, 0.030, 0.086, 8, pal=1, euler_deg=(90, 0, 0))   # Inner violet barrel core
    for rz in (0.148, 0.176, 0.204):
        m.add_cylinder((0.0, yc, rz), 0.041, 0.041, 0.019, 8, pal=0, euler_deg=(90, 0, 0))  # 3 bold dark ribbed rings!

    # 4. Crisp Split White Square Sci-Fi Muzzle Block (`z = +0.218 .. +0.348`)
    m.add_box((0.0, yc, 0.276), (0.044, 0.066, 0.118), pal=0)                               # Recessed dark center channel
    for sx in (-1.0, 1.0):
        m.add_box((sx * 0.025, yc, 0.282), (0.026, 0.078, 0.128), pal=2)                    # Split crisp white muzzle plates
    m.add_box((0.0, yc + 0.030, 0.326), (0.062, 0.018, 0.022), pal=4)                       # Tiny bold orange tip sight notch!

    # 5. Bold Curved Orange Rear Arch Rail + Forward Glowing Energy Feed Tube
    # Rear/top vivid orange arched guard bridge (`z = -0.058 .. +0.022`, chunky anti-swallow!)
    m.add_box((0.0, yc + 0.056, -0.022), (0.036, 0.030, 0.105), pal=4, euler_deg=(12, 0, 0))
    m.add_box((0.0, yc + 0.018, -0.066), (0.036, 0.082, 0.030), pal=4, euler_deg=(-18, 0, 0))
    # Forward glowing peach-orange curved energy tube connecting barrel collar -> tank top funnel!
    m.add_cylinder((0.0, yc - 0.008, 0.166), 0.018, 0.018, 0.062, 8, pal=7, euler_deg=(58, 0, 0))
    m.add_cylinder((0.0, yc - 0.044, 0.186), 0.018, 0.018, 0.056, 8, pal=7, euler_deg=(12, 0, 0))
    m.add_cylinder((0.0, yc - 0.068, 0.164), 0.028, 0.018, 0.032, 8, pal=4)                 # Orange funnel nozzle into tank!

    # 6. Prominent Under-Barrel Glowing Coral-Orange Carrot Juice Canister Magazine (`z = +0.156, y = -0.022`)
    tank_z = 0.156
    m.add_cylinder((0.0,  0.044, tank_z), 0.060, 0.060, 0.026, 10, pal=2)                   # Crisp white top lid ring
    m.add_cylinder((0.0,  0.026, tank_z), 0.056, 0.058, 0.014, 10, pal=8)                   # Pale glass rim shoulder
    m.add_cylinder((0.0, -0.036, tank_z), 0.055, 0.056, 0.114, 10, pal=6)                   # Glowing coral-orange carrot juice!
    # Vertical luminous peach-coral juice pulp highlight blocks (readable at 53 px/m on both sides!)
    for sx in (-1.0, 1.0):
        m.add_box((sx * 0.045, -0.036, tank_z + 0.024), (0.024, 0.088, 0.026), pal=7)
    m.add_cylinder((0.0, -0.098, tank_z), 0.052, 0.056, 0.018, 10, pal=8)                   # Lower glass base rim
    m.add_faceted_sphere((0.0, -0.118, tank_z), 0.040, 0.032, 0.040, pal=2, lat=3, lon=8)   # Cute simplified white puff tail cap
    m.add_cylinder((0.0, -0.148, tank_z), 0.022, 0.028, 0.036, 8, pal=0)                    # Charcoal bottom nozzle plug

    # 7. Flush Chunky Side Carrot Emblem (on both ±X sides, ZERO dangling chains or charms!)
    for sx in (-1.0, 1.0):
        m.add_box((sx * 0.046, yc - 0.018, 0.032), (0.020, 0.036, 0.064), pal=4, euler_deg=(12, 0, 0))  # Orange carrot body
        m.add_box((sx * 0.046, yc - 0.012, -0.008), (0.020, 0.032, 0.028), pal=10, euler_deg=(12, 0, 0)) # Green leaf tuft

    vl, tl = m.write_obj(os.path.join(OUT_DIR, "Weapon_LikoAlienPistol.obj"))
    print(f"  LikoAlienPistol : verts={vl:4d}, tris={tl:4d} (+ dedicated palette {os.path.getsize(pal_path)} B)")


# =============================================================================
# 12. KIOI LANTERN (幽焰提灯 — 柚雨 & 小柚雨专属武器)
#    Faithful to kioi_04_lantern_weapon_closeup.png + anti-53px/m chunky silhouette:
#      - Weapon_KioiLantern_Handle.obj: rigid silver carrying loop + top hook at HandRSocket (0,0,0)
#      - Weapon_KioiLantern_Body.obj: swinging pendulum cage (dark slate-indigo dome cap & saucer base,
#        4 thick silver arched frame ribs, ice-blue 4-petal flowers w/ gold center!) pivoted at (0,-0.042,0)
#      - Weapon_KioiLantern_Glass.obj: smooth tapered periwinkle-violet translucent glass jar
#      - Weapon_KioiLantern_Flame.obj: glowing spiral mint-cyan central ghost wisp!
# =============================================================================
KIOI_LANTERN_PALETTE = [
    ("SlateCapDark",     ( 64,  68,  88)),  # 0  deep slate-indigo lantern dome top & heavy saucer base
    ("SlateCapMid",      ( 96, 102, 128)),  # 1  mid slate-blue bevel highlight on cap & base
    ("SilverFrame",      (204, 210, 224)),  # 2  crisp luminous silver-pewter carrying ring & 4 thick ribs
    ("SilverShade",      (152, 160, 180)),  # 3  cool silver underside/collar shadow
    ("IceFlowerLight",   (208, 232, 248)),  # 4  signature ice-blue 4-petal flower petals
    ("IceFlowerShade",   (166, 198, 224)),  # 5  deeper ice-blue petal inner fold
    ("FlowerGold",       (232, 202, 128)),  # 6  warm champagne-gold flower center & collar rivets
    ("GlassTintIndigo",  (138, 146, 206)),  # 7  translucent smoky lavender-indigo glass dome tint
    ("WispCoreMint",     (236, 255, 250)),  # 8  radiant frosty mint-white spiral ghost-flame core
    ("WispMidCyan",      (154, 232, 246)),  # 9  luminous ghostly aqua-cyan outer spiral flame
    ("WispOuterViolet",  (152, 168, 228)),  # 10 ethereal lavender-blue flame coil base
    ("SilverBright",     (232, 236, 246)),  # 11 bright silver rim highlight
    ("DarkTrim",         ( 48,  52,  70)),  # 12 deep dark shadow accent
    ("GlassRimPale",     (188, 198, 240)),  # 13 pale glass rim
    ("PetalWhite",       (238, 246, 254)),  # 14 crisp bright ice-white petal tip
    ("GoldShade",        (188, 156,  88)),  # 15 deeper antique gold
]


def build_kioi_lantern():
    pal_path = os.path.join(OUT_DIR, "Tex_Weapon_KioiLantern_Palette.png")
    write_custom_palette_png(pal_path, KIOI_LANTERN_PALETTE)

    # --- 1. Handle (rigidly held at HandRSocket (0, 0, 0)): compact silver grip loop + swivel hook ---
    mh = LowPolyMesh("Weapon_KioiLantern_Handle")
    bail_pts = []
    n_bail = 12
    for i in range(n_bail + 1):
        t = i / float(n_bail)
        ang = 2.0 * math.pi * t
        bx = 0.032 * math.cos(ang)
        by = -0.004 + 0.032 * math.sin(ang)
        bail_pts.append((bx, by, 0.0))
    for i in range(n_bail):
        p0, p1 = bail_pts[i], bail_pts[i + 1]
        mid = ((p0[0] + p1[0]) * 0.5, (p0[1] + p1[1]) * 0.5, 0.0)
        dx, dy = p1[0] - p0[0], p1[1] - p0[1]
        seg_l = math.hypot(dx, dy) + 0.006
        rz = math.degrees(math.atan2(dy, dx)) - 90.0
        mh.add_cylinder(mid, 0.0105, 0.0105, seg_l, 8, pal=2, euler_deg=(0, 0, rz))
    mh.add_faceted_sphere((0.0, -0.036, 0.0), 0.013, 0.013, 0.013, pal=11, lat=3, lon=8)
    vh, th = mh.write_obj(os.path.join(OUT_DIR, "Weapon_KioiLantern_Handle.obj"))

    # --- 1B. Single Compact Gravity-Simulated Silver Chain Link (`Chain0`: 0.044m short drop -> ZERO floor drag!) ---
    mc = LowPolyMesh("Weapon_KioiLantern_Chain0")
    for sx in (-0.015, 0.015):
        mc.add_cylinder((sx, -0.022, 0.0), 0.0085, 0.0085, 0.034, 6, pal=2)
    mc.add_cylinder((0.0, -0.006, 0.0), 0.0085, 0.0085, 0.034, 6, pal=11, euler_deg=(0, 0, 90))
    mc.add_cylinder((0.0, -0.038, 0.0), 0.0085, 0.0085, 0.034, 6, pal=3, euler_deg=(0, 0, 90))
    vc0, tc0 = mc.write_obj(os.path.join(OUT_DIR, "Weapon_KioiLantern_Chain0.obj"))

    # --- 2. Compact Pendulum Body Cage (height ~0.255m -> hangs cleanly off ground!) ---
    mb = LowPolyMesh("Weapon_KioiLantern_Body")
    mb.add_cylinder((0.0, -0.010, 0.0), 0.024, 0.016, 0.022, 10, pal=0)
    mb.add_cylinder((0.0, -0.028, 0.0), 0.042, 0.026, 0.020, 10, pal=0)
    mb.add_cylinder((0.0, -0.042, 0.0), 0.054, 0.044, 0.016, 10, pal=1)
    mb.add_cylinder((0.0, -0.058, 0.0), 0.068, 0.062, 0.020, 12, pal=2)
    mb.add_cylinder((0.0, -0.070, 0.0), 0.062, 0.066, 0.010, 12, pal=3)

    rib_angles = [45.0, 135.0, 225.0, 315.0]
    rib_ys = [-0.060, -0.104, -0.154, -0.200, -0.226]
    rib_rs = [0.064,  0.086,  0.094,  0.088,  0.070]
    for deg in rib_angles:
        rad = math.radians(deg)
        ca, sa = math.cos(rad), math.sin(rad)
        for i in range(len(rib_ys) - 1):
            p0 = (ca * rib_rs[i], rib_ys[i], sa * rib_rs[i])
            p1 = (ca * rib_rs[i + 1], rib_ys[i + 1], sa * rib_rs[i + 1])
            mid = ((p0[0] + p1[0]) * 0.5, (p0[1] + p1[1]) * 0.5, (p0[2] + p1[2]) * 0.5)
            dv = (p1[0] - p0[0], p1[1] - p0[1], p1[2] - p0[2])
            seg_l = math.sqrt(dv[0] ** 2 + dv[1] ** 2 + dv[2] ** 2) + 0.008
            horiz = math.hypot(dv[0], dv[2])
            pitch = math.degrees(math.atan2(horiz, -dv[1]))
            mb.add_cylinder(mid, 0.0115, 0.0115, seg_l, 8, pal=2, euler_deg=(0, -deg, -pitch))
        mb.add_faceted_sphere((ca * 0.086, -0.210, sa * 0.086), 0.013, 0.013, 0.013, pal=11, lat=3, lon=6)

    mb.add_cylinder((0.0, -0.218, 0.0), 0.078, 0.078, 0.012, 12, pal=2)
    mb.add_cylinder((0.0, -0.232, 0.0), 0.082, 0.070, 0.018, 12, pal=1)
    mb.add_cylinder((0.0, -0.246, 0.0), 0.066, 0.080, 0.014, 12, pal=0)
    mb.add_faceted_sphere((0.0, -0.258, 0.0), 0.024, 0.015, 0.024, pal=0, lat=3, lon=8)

    def add_ice_flower(fc, fscale=1.0, yaw_deg=0.0):
        for pd in (0.0, 90.0, 180.0, 270.0):
            pr = math.radians(pd)
            lx = math.cos(pr) * 0.023 * fscale
            ly = math.sin(pr) * 0.023 * fscale
            yr = math.radians(yaw_deg)
            wx = fc[0] + lx * math.cos(yr)
            wy = fc[1] + ly
            wz = fc[2] - lx * math.sin(yr)
            mb.add_faceted_sphere((wx, wy, wz), 0.019 * fscale, 0.019 * fscale, 0.010 * fscale, pal=4, lat=3, lon=8)
        mb.add_faceted_sphere(fc, 0.011 * fscale, 0.011 * fscale, 0.012 * fscale, pal=6, lat=3, lon=8)

    add_ice_flower((0.042, -0.060, 0.060), fscale=1.18, yaw_deg=32.0)
    add_ice_flower((-0.042, -0.060, -0.060), fscale=1.02, yaw_deg=212.0)
    add_ice_flower((-0.052, -0.222, 0.054), fscale=0.80, yaw_deg=-38.0)

    vb, tb = mb.write_obj(os.path.join(OUT_DIR, "Weapon_KioiLantern_Body.obj"))

    # --- 3. Translucent Tapered Periwinkle-Indigo Glass Chamber (compact y = -0.074 .. -0.216) ---
    mg = LowPolyMesh("Weapon_KioiLantern_Glass")
    mg.add_cylinder((0.0, -0.098, 0.0), 0.066, 0.054, 0.048, 12, pal=7)
    mg.add_cylinder((0.0, -0.146, 0.0), 0.072, 0.066, 0.052, 12, pal=7)
    mg.add_cylinder((0.0, -0.194, 0.0), 0.064, 0.072, 0.046, 12, pal=7)
    vg, tg = mg.write_obj(os.path.join(OUT_DIR, "Weapon_KioiLantern_Glass.obj"))

    # --- 4. Glowing Central Spiral Ghost-Flame Core (center at y = -0.150) ---
    mf = LowPolyMesh("Weapon_KioiLantern_Flame")
    mf.add_faceted_sphere((0.0, -0.010, 0.0), 0.032, 0.036, 0.032, pal=9, lat=4, lon=10)
    mf.add_faceted_sphere((0.0, -0.006, 0.0), 0.023, 0.027, 0.023, pal=8, lat=4, lon=10)
    mf.add_cylinder((0.004, 0.024, 0.0), 0.021, 0.005, 0.044, 8, pal=8, euler_deg=(0, 0, -10))
    mf.add_cylinder((-0.005, 0.052, 0.0), 0.007, 0.002, 0.022, 6, pal=8, euler_deg=(0, 0, 16))
    mf.add_faceted_sphere((-0.021, -0.018, 0.014), 0.014, 0.014, 0.014, pal=10, lat=3, lon=8)
    mf.add_faceted_sphere((0.019, -0.022, -0.012), 0.013, 0.013, 0.013, pal=10, lat=3, lon=8)
    vf, tf = mf.write_obj(os.path.join(OUT_DIR, "Weapon_KioiLantern_Flame.obj"))

    # --- 5. Tiny Glowing Diamond Ghost-Mote Particle (`Weapon_KioiLantern_Mote.obj`) ---
    mm = LowPolyMesh("Weapon_KioiLantern_Mote")
    mm.add_cylinder((0.0,  0.011, 0.0), 0.013, 0.001, 0.022, 4, pal=8)
    mm.add_cylinder((0.0, -0.011, 0.0), 0.001, 0.013, 0.022, 4, pal=9)
    vm, tm = mm.write_obj(os.path.join(OUT_DIR, "Weapon_KioiLantern_Mote.obj"))

    print(f"  KioiLantern     : handle={vh}v/{th}t, chain0={vc0}v, body={vb}v/{tb}t, glass={vg}v/{tg}t, flame={vf}v/{tf}t, mote={vm}v/{tm}t (+ palette {os.path.getsize(pal_path)} B)")
    return {
        "chain0_offset_lh": [0.0, -0.036, 0.0],
        "body_offset_lh": [0.0, -0.044, 0.0],
        "flame_offset_from_body_lh": [0.0, -0.150, 0.0],
        "spring_tip_lh": [0.0, -0.240, 0.0],
    }


# =============================================================================
# 13. XIAOKIOI ELECTRIC BASS GUITAR (蔚蓝幽灵电吉他 — 小柚雨专属武器!)
#    Faithful to official XiaoKioi bass reference (cobalt royal-blue Jazz/Precision offset body,
#    crisp snowy-white curved pickguard, dark rosewood fretboard w/ silver frets & 4 strings,
#    warm honey-maple bass headstock w/ 4 silver tuning pegs, twin black pickups & silver bridge!).
#    Centered near neck-body heel (0, 0, 0); body sits at -X/-Y, neck slants cleanly up-right (+X/+Y)!
# =============================================================================
XIAOKIOI_GUITAR_PALETTE = [
    ("CobaltBlue",       ( 22,  92, 186)),  # 0  iconic vibrant royal cobalt-blue electric bass body!
    ("CobaltLight",      ( 48, 126, 224)),  # 1  crisp cobalt top bevel highlight
    ("CobaltDeep",       ( 14,  58, 134)),  # 2  deep cobalt side rim / lower body depth
    ("PickguardWhite",   (248, 250, 255)),  # 3  snowy-white sculpted Jazz-bass pickguard
    ("PickguardShade",   (222, 228, 240)),  # 4  cool white pickguard edge
    ("MapleWood",        (198, 128,  60)),  # 5  warm honey-maple bass headstock & back of neck
    ("MapleShade",       (154,  92,  38)),  # 6  deeper caramel-maple headstock edge
    ("RosewoodFret",     ( 74,  48,  38)),  # 7  rich dark espresso-rosewood fretboard
    ("RosewoodDeep",     ( 50,  32,  26)),  # 8  darker rosewood edge
    ("PickupCharcoal",   ( 34,  38,  46)),  # 9  matte ink-black pickups & volume/tone control knobs
    ("SilverHardware",   (212, 218, 232)),  # 10 luminous silver bridge plate, control jack & 4 tuning pegs
    ("SilverBright",     (240, 244, 252)),  # 11 crisp silver fret bars & bass strings
    ("SilverShade",      (154, 162, 180)),  # 12 deeper metallic bridge shadow
    ("MintAccent",       ( 88, 226, 198)),  # 13 tiny mint-cyan ghost pick / strap button accent!
    ("DotInlay",         (238, 236, 224)),  # 14 warm pearl fretboard dot inlays
    ("DarkShadow",       ( 24,  28,  36)),  # 15 crisp dark bridge slot
]


def build_xiaokioi_guitar():
    pal_path = os.path.join(OUT_DIR, "Tex_Weapon_XiaoKioiGuitar_Palette.png")
    write_custom_palette_png(pal_path, XIAOKIOI_GUITAR_PALETTE)

    m = LowPolyMesh("Weapon_XiaoKioiGuitar")
    # Build guitar horizontally along +X (body at x = -0.28..+0.02, neck x = +0.02..+0.42, headstock x = +0.42..+0.58)
    # Front face looks toward +Z!
    # 1. Offset Double-Cutaway Cobalt Royal-Blue Bass Body (thick 0.048m anti-53px/m swallow!)
    # Main wide lower bout + waist + upper/lower cutaway horns
    m.add_box((-0.175, -0.015, 0.0), (0.235, 0.215, 0.048), pal=0)                              # Core cobalt body
    m.add_faceted_sphere((-0.265, -0.015, 0.0), 0.115, 0.118, 0.026, pal=0, lat=4, lon=10)      # Round rear bout
    m.add_faceted_sphere((-0.160,  0.075, 0.0), 0.095, 0.072, 0.025, pal=1, lat=3, lon=8)       # Upper rounded shoulder
    m.add_faceted_sphere((-0.165, -0.095, 0.0), 0.105, 0.075, 0.025, pal=2, lat=3, lon=8)       # Lower rounded bout
    # Iconic upper horn (reaching forward along neck) & shorter lower horn!
    m.add_box((-0.035,  0.088, 0.0), (0.118, 0.056, 0.046), pal=1, euler_deg=(0, 0, -14))       # Upper cutaway horn
    m.add_faceted_sphere((0.020,  0.078, 0.0), 0.032, 0.028, 0.024, pal=1, lat=3, lon=8)        # Upper horn tip + strap pin
    m.add_box((-0.065, -0.082, 0.0), (0.088, 0.048, 0.046), pal=0, euler_deg=(0, 0,  18))       # Lower cutaway horn
    m.add_faceted_sphere((-0.020, -0.072, 0.0), 0.026, 0.024, 0.024, pal=0, lat=3, lon=8)       # Lower horn tip
    # Cute mint strap buttons on rear & upper horn!
    m.add_cylinder((-0.378, -0.015, 0.0), 0.012, 0.012, 0.020, 8, pal=13, euler_deg=(0, 0, 90))
    m.add_cylinder(( 0.048,  0.076, 0.0), 0.010, 0.010, 0.018, 8, pal=13, euler_deg=(0, 0, 90))

    # 2. Crisp Snowy-White Sculpted Pickguard (raised +0.008m on +Z front face -> unmistakable cobalt+white contrast!)
    m.add_box((-0.125, -0.005, 0.026), (0.168, 0.155, 0.010), pal=3)
    m.add_faceted_sphere((-0.175, -0.015, 0.026), 0.078, 0.082, 0.006, pal=3, lat=3, lon=8)
    m.add_box((-0.055,  0.056, 0.026), (0.085, 0.044, 0.010), pal=3, euler_deg=(0, 0, -14))
    m.add_box((-0.078, -0.065, 0.026), (0.075, 0.042, 0.010), pal=4, euler_deg=(0, 0,  14))

    # 3. Hardware on Front Face: Silver Bridge Plate, Twin Black Pickups, Control Plate + Black Knobs!
    # Chunky silver bridge plate near rear bout
    m.add_box((-0.268,  0.000, 0.028), (0.058, 0.088, 0.014), pal=10)
    m.add_box((-0.254,  0.000, 0.036), (0.016, 0.072, 0.010), pal=11)                           # Bridge saddles bar
    # Twin bold charcoal-black pickups (neck + bridge Jazz pickups!)
    m.add_box((-0.172,  0.000, 0.034), (0.028, 0.092, 0.014), pal=9)
    m.add_box((-0.096,  0.000, 0.034), (0.028, 0.088, 0.014), pal=9)
    # Lower control plate + 2 black volume/tone knobs (just like reference!)
    m.add_box((-0.180, -0.082, 0.030), (0.092, 0.032, 0.010), pal=10, euler_deg=(0, 0, 16))
    m.add_cylinder((-0.205, -0.088, 0.038), 0.014, 0.014, 0.016, 8, pal=9, euler_deg=(90, 0, 0))
    m.add_cylinder((-0.158, -0.075, 0.038), 0.014, 0.014, 0.016, 8, pal=9, euler_deg=(90, 0, 0))

    # 4. Warm Maple Neck + Rich Rosewood Fretboard + Bold Silver Frets & 4 Bass Strings (`x = -0.02 .. +0.41`)
    m.add_box((0.195, 0.000, -0.004), (0.435, 0.056, 0.024), pal=5)                             # Maple neck back
    m.add_box((0.195, 0.000,  0.014), (0.432, 0.058, 0.014), pal=7)                             # Rosewood fretboard top
    # Crisp bright silver fret bars along neck (8 bold spaced frets readable at 53 px/m!)
    for fx in (0.03, 0.085, 0.14, 0.195, 0.25, 0.305, 0.355, 0.402):
        m.add_box((fx, 0.000, 0.023), (0.008, 0.060, 0.006), pal=11)
    # 4 crisp bass strings running from silver bridge (-0.255) to headstock nut (+0.405)!
    for sy in (-0.018, -0.006, 0.006, 0.018):
        m.add_box((0.075, sy, 0.028), (0.655, 0.005, 0.005), pal=11)

    # 5. Warm Honey-Maple Classic Bass Headstock + 4 Chunky Silver Tuning Pegs (`x = +0.41 .. +0.58`)
    m.add_box((0.485,  0.008, 0.004), (0.145, 0.082, 0.024), pal=5, euler_deg=(0, 0, 8))        # Main maple headstock
    m.add_faceted_sphere((0.558,  0.016, 0.004), 0.044, 0.044, 0.014, pal=5, lat=3, lon=8)      # Rounded bass headstock tip
    # 4 chunky anti-53px/m silver clover tuning pegs sticking cleanly out the upper edge!
    for i, px in enumerate((0.435, 0.472, 0.508, 0.544)):
        py_base = 0.048 + i * 0.006
        m.add_cylinder((px, py_base, 0.006), 0.008, 0.008, 0.032, 6, pal=10)                    # Tuning post
        m.add_box((px, py_base + 0.022, 0.006), (0.024, 0.022, 0.012), pal=11)                  # Clover tuning key!

    # Mirror X (keeping front +Z facing forward!) so when held by 180-deg facing XiaoKioi,
    # the cobalt body sits on viewer-left and maple headstock slants UP to viewer-right (matching reference photo!)
    m.verts = [(-x, y, z) for (x, y, z) in m.verts]
    m.faces = [list(reversed(fa)) for fa in m.faces]

    vg, tg = m.write_obj(os.path.join(OUT_DIR, "Weapon_XiaoKioiGuitar.obj"))
    print(f"  XiaoKioiGuitar  : verts={vg:4d}, tris={tg:4d} (+ dedicated palette {os.path.getsize(pal_path)} B)")


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    pal_path = os.path.join(OUT_DIR, "Tex_Weapons_Palette.png")
    write_palette_png(pal_path)
    print(f"BUILDING CANONICAL SIGNATURE WEAPONS v1.5 -> {OUT_DIR}")
    print(f"  Palette PNG     : {os.path.getsize(pal_path)} B (16 curated swatches)")

    pillow_chains = build_cosmic_cat_pillow()
    build_watering_can()
    build_wisteria_grimoire()
    build_giant_steel_spoon()
    gohei_chains = build_great_gohei()
    suzu_chains = build_kagura_suzu()
    build_megaphone()
    build_izayoi_katana_and_back_gear()
    build_liko_alien_pistol()
    kioi_lantern_info = build_kioi_lantern()
    build_xiaokioi_guitar()

    manifest = {
        "palette": [name for name, _ in WEAPON_PALETTE],
        "cosmic_cat_pillow_chains": pillow_chains,
        "great_gohei_chains": gohei_chains,
        "kagura_suzu_chains": suzu_chains,
        "kioi_lantern": kioi_lantern_info,
    }
    manifest_path = os.path.join(OUT_DIR, "weapons_manifest.json")
    with open(manifest_path, "w", encoding="utf-8", newline="\n") as f:
        json.dump(manifest, f, indent=2)
    print(f"WEAPONS_V14_BUILD_OK -> {manifest_path}")


if __name__ == "__main__":
    main()
