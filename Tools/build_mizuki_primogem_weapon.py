#!/usr/bin/env python3
"""
Builds Mizuki's Signature Weapon (`原石星晶` / `PrimogemCrystal`):
  - Dedicated 16-color pastel iridescent gemstone palette (`Tex_Weapon_PrimogemCrystal_Palette.png`, FilterMode.Point)
  - Exquisite 3D faceted concave 4-pointed cut-crystal Primogem bipyramid (`Weapon_PrimogemCrystal.obj`):
      * Raised silver-pearl beveled outer star rim/girdle frame
      * Luminous diamond core cross highlight
      * 4-quadrant prismatic iridescent crystal facets matching reference:
          UL (viewer left-top)   : Pearl-White / Diamond Milk-White
          UR (viewer right-top)  : Sakura-Pink / Rose-Lilac
          LL (viewer left-bot)   : Icy Mint-Aqua / Glacier Turquoise
          LR (viewer right-bot)  : Crystal Azure / Sky Sapphire
  - Two tiny orbiting crystal sparkle shards for 12 FPS zero-gravity levitation:
      * `Weapon_PrimogemCrystal_ShardPink.obj`
      * `Weapon_PrimogemCrystal_ShardCyan.obj`

Coordinate convention (matches `Tools/build_signature_weapons.py`):
  - Internal builder space is Unity local space (+X = character right / viewer left when looking at front +Z, +Y = up, +Z = front).
  - `write_obj()` negates X and reverses face winding so Unity's OBJ importer reconstructs exact Unity local space + outward normals.
"""

import math
import os
import struct
import zlib
import numpy as np

OUT_DIR = os.path.abspath(
    os.path.join(os.path.dirname(__file__), "..", "UnityProject", "Assets", "_Project", "Art", "Models", "Weapons")
)

# 16-color curated pastel iridescent gemstone palette (vivid enough to read all 4 crystal quadrants crisply at 53 px/m!)
PRIMOGEM_PALETTE = [
    ("CoreWhite",       (255, 255, 255)),  # 0  dazzling white diamond core & sparkle crown
    ("RimSilverLight",  (234, 244, 255)),  # 1  luminous silver-pearl upper bevel frame
    ("RimSilverMid",    (176, 198, 228)),  # 2  metallic cool-silver outer girdle rim
    ("RimSilverShade",  (124, 152, 194)),  # 3  lower metallic cool-blue bezel edge
    ("Q1_PearlLight",   (250, 253, 255)),  # 4  UL quadrant bright pearl-white facet
    ("Q1_PearlSoft",    (216, 230, 248)),  # 5  UL quadrant pearlescent ice-white sub-facet
    ("Q2_SakuraLight",  (255, 174, 214)),  # 6  UR quadrant vivid sakura-pink facet (pops at 53 px/m!)
    ("Q2_LilacRose",    (226, 134, 212)),  # 7  UR quadrant iridescent rose-lilac sub-facet
    ("Q3_AquaLight",    (140, 234, 244)),  # 8  LL quadrant luminous icy mint-aqua facet
    ("Q3_MintGlacier",  ( 82, 196, 222)),  # 9  LL quadrant rich glacier-turquoise sub-facet
    ("Q4_AzureLight",   ( 96, 184, 252)),  # 10 LR quadrant bright crystal sky-azure facet
    ("Q4_SapphireDeep", ( 54, 132, 226)),  # 11 LR quadrant rich cerulean-sapphire sub-facet
    ("CoreTintPink",    (255, 218, 240)),  # 12 delicate sakura-white inner apex highlight
    ("CoreTintAqua",    (204, 248, 255)),  # 13 delicate aqua-white inner apex highlight
    ("SparklePink",     (255, 156, 212)),  # 14 orbiting sakura-pink diamond mote
    ("SparkleCyan",     (112, 224, 255)),  # 15 orbiting crystal-cyan diamond mote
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


def write_palette_png(out_path, palette_list):
    arr = np.zeros((16, 16, 3), dtype=np.uint8)
    for idx, (_, rgb) in enumerate(palette_list):
        arr[:, idx, :] = rgb
    write_png_rgb(out_path, arr)


class FacetedGemMesh:
    """Clean flat-shaded faceted mesh builder in Unity local space (meters)."""

    def __init__(self, name="PrimogemCrystal"):
        self.name = name
        self.verts = []
        self.faces = []
        self.pals = []

    def add_tri(self, p0, p1, p2, pal):
        base = len(self.verts)
        for p in (p0, p1, p2):
            self.verts.append([float(p[0]), float(p[1]), float(p[2])])
        self.faces.append([base, base + 1, base + 2])
        self.pals.append(int(pal))

    def add_quad(self, p0, p1, p2, p3, pal):
        # Split into 2 crisp triangles so faceted shading stays strictly planar & clean
        self.add_tri(p0, p1, p2, pal)
        self.add_tri(p0, p2, p3, pal)

    def write_obj(self, out_path):
        lines = [f"# Chu2uDungeon Mizuki Signature Weapon OBJ: {self.name}\n"]
        for x, y, z in self.verts:
            lines.append(f"v {-x:.6f} {y:.6f} {z:.6f}\n")
        for idx in range(len(PRIMOGEM_PALETTE)):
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
        return len(self.verts), len(self.faces)


def make_star_ring(rx, ry, wx, wy, z):
    """
    Returns 8 perimeter points of the 4-pointed concave Primogem star in CCW order
    when viewed from +Z looking toward -Z (Unity local +X is viewer LEFT, +Y is UP):
      0: Top tip        ( 0,  +ry)
      1: Upper-Right    (-wx, +wy)   <- viewer upper-right
      2: Right tip      (-rx,   0)   <- viewer right
      3: Lower-Right    (-wx, -wy)   <- viewer lower-right
      4: Bottom tip     ( 0,  -ry)
      5: Lower-Left     (+wx, -wy)   <- viewer lower-left
      6: Left tip       (+rx,   0)   <- viewer left
      7: Upper-Left     (+wx, +wy)   <- viewer upper-left
    Note: With Unity +X pointing left in front view, CCW from +Z goes:
          (0, +ry) -> (-wx, +wy) -> (-rx, 0) -> (-wx, -wy) -> (0, -ry) -> (+wx, -wy) -> (+rx, 0) -> (+wx, +wy).
          Wait: check cross product in Unity LH:
            v1 = p1 - p0 = (-wx, wy - ry, 0)
            v2 = p2 - p0 = (-rx, -ry, 0)
            In RH/Obj math (before X flip): let's check our write_obj winding!
    """
    return [
        (0.0,  ry, z),   # 0 Top
        (-wx,  wy, z),   # 1 UR waist (viewer right-top)
        (-rx, 0.0, z),   # 2 Right tip (viewer right)
        (-wx, -wy, z),   # 3 LR waist (viewer right-bot)
        (0.0, -ry, z),   # 4 Bottom
        ( wx, -wy, z),   # 5 LL waist (viewer left-bot)
        ( rx, 0.0, z),   # 6 Left tip (viewer left)
        ( wx,  wy, z),   # 7 UL waist (viewer left-top)
    ]


def build_primogem_crystal():
    """
    Constructs the exquisite faceted Genshin Primogem crystal bipyramid.
    Winding verification for `write_obj()`:
      In `LowPolyMesh.write_obj` / `FacetedGemMesh.write_obj`:
      Original points `(x, y, z)` in Unity LH are written as `V = (-x, y, z)` and face order is REVERSED (`fa_out`).
      For a front face (+Z) in Unity LH to have outward normal `+Z`:
      In `V` space (where `Vx = -x`), `cross(V[b] - V[a], V[c] - V[a])` must have `z > 0` for `fa_out = [c, b, a]`,
      which means `cross(V[b] - V[c], V[a] - V[c]).z > 0`.
      Let's test directly with `(p_center=(0,0,0.1), p_top=(0,1,0), p_ur=(-0.3,0.3,0))`:
        If we pass `add_tri(p0, p1, p2)` with `p0=center, p1=ring[i], p2=ring[i+1]`:
        `V0=(0,0,0.1)`, `V1=(0,1,0)`, `V2=(0.3,0.3,0)`.
        `fa_out = [2, 1, 0]`:
        `V1 - V2 = (-0.3, 0.7, 0)`, `V0 - V2 = (-0.3, -0.3, 0.1)`.
        `cross.z = (-0.3)*(-0.3) - (0.7)*(-0.3) = +0.09 + 0.21 = +0.30 > 0`!
        So `ring[0..7]` in order `0 -> 1 -> 2 -> ... -> 7` has `+Z` outward normal for `add_tri(center, ring[i], ring[i+1])`!
        And for quads going radially outward (`inner` -> `outer`):
        `add_quad(inner[i], outer[i], outer[i+1], inner[i+1])` has `+Z` outward normal!
    """
    m = FacetedGemMesh("Weapon_PrimogemCrystal")

    # Iconic Primogem proportions (meters): ~0.44m wide x 0.48m tall x 0.20m thick (~23 x 25 x 10 px at 53 px/m!)
    rx, ry = 0.218, 0.242
    wx, wy = 0.078, 0.086

    # 4 concentric star tiers from outer knife-edge girdle -> silver bezel -> crystal table -> bright diamond core -> apex
    ring_girdle = make_star_ring(rx * 1.03, ry * 1.03, wx * 1.04, wy * 1.04, 0.0)

    ring_rim_f   = make_star_ring(rx * 0.94, ry * 0.94, wx * 0.96, wy * 0.96,  0.022)
    ring_inner_f = make_star_ring(rx * 0.80, ry * 0.80, wx * 0.82, wy * 0.82,  0.040)
    ring_core_f  = make_star_ring(rx * 0.23, ry * 0.23, wx * 0.26, wy * 0.26,  0.086)
    apex_f       = (0.0, 0.0, 0.104)

    ring_rim_b   = make_star_ring(rx * 0.94, ry * 0.94, wx * 0.96, wy * 0.96, -0.022)
    ring_inner_b = make_star_ring(rx * 0.80, ry * 0.80, wx * 0.82, wy * 0.82, -0.040)
    ring_core_b  = make_star_ring(rx * 0.23, ry * 0.23, wx * 0.26, wy * 0.26, -0.086)
    apex_b       = (0.0, 0.0, -0.104)

    # 8 sectors i = 0..7 around the star:
    #   i=0: Top -> UR waist       (Q2 Viewer Upper-Right: Sakura-Pink light)
    #   i=1: UR waist -> Right tip (Q2 Viewer Upper-Right: Rose-Lilac)
    #   i=2: Right tip -> LR waist (Q4 Viewer Lower-Right: Crystal Azure)
    #   i=3: LR waist -> Bot tip   (Q4 Viewer Lower-Right: Deep Sapphire)
    #   i=4: Bot tip -> LL waist   (Q3 Viewer Lower-Left:  Glacier Mint)
    #   i=5: LL waist -> Left tip  (Q3 Viewer Lower-Left:  Icy Aqua light)
    #   i=6: Left tip -> UL waist  (Q1 Viewer Upper-Left:  Pearlescent Soft White)
    #   i=7: UL waist -> Top tip   (Q1 Viewer Upper-Left:  Bright Pearl White)
    main_facet_pals = [
        6,   # 0: UR SakuraLight
        7,   # 1: UR LilacRose
        10,  # 2: LR AzureLight
        11,  # 3: LR SapphireDeep
        9,   # 4: LL MintGlacier
        8,   # 5: LL AquaLight
        5,   # 6: UL PearlSoft
        4,   # 7: UL PearlLight
    ]

    # Silver-pearl outer bevel shading (brighter on top/left, cool silver-blue on bottom/right)
    girdle_bevel_pals = [1, 2, 2, 3, 3, 2, 1, 1]
    rim_step_pals     = [1, 1, 2, 3, 2, 1, 0, 0]

    # Inner diamond crown core highlight per sector (bright glistening star center!)
    core_pals = [
        12,  # 0: CoreTintPink
        12,  # 1: CoreTintPink
        13,  # 2: CoreTintAqua
        13,  # 3: CoreTintAqua
        13,  # 4: CoreTintAqua
        13,  # 5: CoreTintAqua
        0,   # 6: CoreWhite
        0,   # 7: CoreWhite
    ]

    for i in range(8):
        j = (i + 1) % 8
        # --- FRONT (+Z) ---
        # 1. Outer girdle knife-bevel (silver-pearl rim)
        m.add_quad(ring_rim_f[i], ring_girdle[i], ring_girdle[j], ring_rim_f[j], girdle_bevel_pals[i])
        # 2. Raised metallic-pearl bezel step into crystal crown
        m.add_quad(ring_inner_f[i], ring_rim_f[i], ring_rim_f[j], ring_inner_f[j], rim_step_pals[i])
        # 3. Main cut-crystal iridescent facet (large luminous jewel face!)
        m.add_quad(ring_core_f[i], ring_inner_f[i], ring_inner_f[j], ring_core_f[j], main_facet_pals[i])
        # 4. Central gleaming diamond star apex
        m.add_tri(apex_f, ring_core_f[i], ring_core_f[j], core_pals[i])

        # --- BACK (-Z) (reversed winding for -Z outward normal) ---
        m.add_quad(ring_girdle[i], ring_rim_b[i], ring_rim_b[j], ring_girdle[j], girdle_bevel_pals[i])
        m.add_quad(ring_rim_b[i], ring_inner_b[i], ring_inner_b[j], ring_rim_b[j], rim_step_pals[i])
        m.add_quad(ring_inner_b[i], ring_core_b[i], ring_core_b[j], ring_inner_b[j], main_facet_pals[i])
        m.add_tri(apex_b, ring_core_b[j], ring_core_b[i], core_pals[i])

    return m


def build_orbit_shard(name, pal_top, pal_bot, rx=0.030, ry=0.044, rz=0.030):
    """Builds a crisp miniature cut-diamond crystal mote (~3x4.5 px at 53 px/m) for 12 FPS orbital sparkle."""
    m = FacetedGemMesh(name)
    top = (0.0,  ry, 0.0)
    bot = (0.0, -ry, 0.0)
    # 4 equatorial corners in CCW order when viewed from +Y? Let's verify winding directly!
    # For upper pyramid face with outward normal pointing toward +Z:
    # Let eq = [(0, 0, +rz), (-rx, 0, 0), (0, 0, -rz), (+rx, 0, 0)]
    # Check face (top, eq[0], eq[1]):
    #   V_top=(0, ry, 0), V0=(0, 0, rz), V1=(rx, 0, 0).
    #   fa_out = [1, 0, top]:
    #   (V0 - V1) x (V_top - V1) = (-rx, 0, rz) x (-rx, ry, 0)
    #     = (0*0 - rz*ry, rz*(-rx) - (-rx)*0, (-rx)*ry - 0*(-rx)) = (-rz*ry, -rx*rz, -rx*ry) -> inward!
    # So pass add_tri(top, eq[1], eq[0]) for outward upper faces, and add_tri(bot, eq[0], eq[1]) for outward lower faces!
    eq = [
        (0.0, 0.0,  rz),
        (-rx, 0.0, 0.0),
        (0.0, 0.0, -rz),
        ( rx, 0.0, 0.0),
    ]
    for i in range(4):
        j = (i + 1) % 4
        m.add_tri(top, eq[j], eq[i], pal_top)
        m.add_tri(bot, eq[i], eq[j], pal_bot)
    return m


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    pal_path = os.path.join(OUT_DIR, "Tex_Weapon_PrimogemCrystal_Palette.png")
    write_palette_png(pal_path, PRIMOGEM_PALETTE)

    gem = build_primogem_crystal()
    gem_path = os.path.join(OUT_DIR, "Weapon_PrimogemCrystal.obj")
    gv, gf = gem.write_obj(gem_path)

    shard_pink = build_orbit_shard("Weapon_PrimogemCrystal_ShardPink", pal_top=0, pal_bot=14, rx=0.042, ry=0.062, rz=0.042)
    sp_path = os.path.join(OUT_DIR, "Weapon_PrimogemCrystal_ShardPink.obj")
    spv, spf = shard_pink.write_obj(sp_path)

    shard_cyan = build_orbit_shard("Weapon_PrimogemCrystal_ShardCyan", pal_top=0, pal_bot=15, rx=0.036, ry=0.054, rz=0.036)
    sc_path = os.path.join(OUT_DIR, "Weapon_PrimogemCrystal_ShardCyan.obj")
    scv, scf = shard_cyan.write_obj(sc_path)

    print(f"[PrimogemCrystal] Palette -> {pal_path}")
    print(f"[PrimogemCrystal] Main gem -> {gem_path} ({gv} verts, {gf} tris)")
    print(f"[PrimogemCrystal] ShardPink -> {sp_path} ({spv} verts, {spf} tris)")
    print(f"[PrimogemCrystal] ShardCyan -> {sc_path} ({scv} verts, {scf} tris)")


if __name__ == "__main__":
    main()
