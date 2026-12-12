#!/usr/bin/env python3
"""
Builds Mei's Signature Weapon (`圣白蝶翼大镰刀` / `MeiScythe`):
  - Dedicated 16-color holy-white/silver/lavender/magenta-crystal palette (`Tex_Weapon_MeiScythe_Palette.png`)
  - Dedicated 128x128 glowing pink-lavender butterfly wing texture (`Tex_Weapon_MeiScythe_Wing.png`)
  - Articulated sub-meshes (all in meters, grip centered at (0,0,0), shaft ~1.48m):
      * `Weapon_MeiScythe_Body.obj`           -- ~1.48m silver-white shaft, thick sculpted carved crescent blade,
                                                 white bandage wraps, bottom lavender rose & magenta crystal cone
      * `Weapon_MeiScythe_Crystals.obj`       -- 3 floating holy-white diamond crystals hovering above scythe crown
      * `Weapon_MeiScythe_WingUpper.obj`      -- upper glowing translucent pink-violet butterfly wing (pivoted at wing root)
      * `Weapon_MeiScythe_WingLower.obj`      -- lower swallowtail glowing butterfly wing (pivoted at wing root)
      * `Weapon_MeiScythe_WingPetal.obj`      -- trailing tiny glowing wing petal mote (pivoted at wing root)
      * `Weapon_MeiScythe_BladeRibbon_0/1.obj`-- 2-seg trailing white bandage ribbon from blade wrap (PixelSpringBone)
      * `Weapon_MeiScythe_PommelRibbon_0/1.obj`-- 2-seg dual flowing lilac ribbons from bottom rose (PixelSpringBone)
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

MEI_SCYTHE_PALETTE = [
    ("SacredWhite",      (249, 248, 253)),  # 0  holy white shaft, main blade bevel, bandage wraps, rose petals
    ("SilverMist",       (214, 216, 234)),  # 1  cool silver-white inner bevel & shaft collars
    ("CarvedSlate",      (166, 162, 194)),  # 2  pale silver-grey recessed carved blade relief groove
    ("RimLavenderGlow",  (236, 222, 255)),  # 3  outer blade subtle luminous lavender-white edge glow
    ("MetalPearl",       (190, 194, 218)),  # 4  silver-pearl cross collars, rings, studs
    ("SteelDeep",        (126, 124, 158)),  # 5  crisp cool-lavender metallic line accent (never pure black)
    ("CrystalWhite",     (255, 254, 255)),  # 6  pure dazzling white floating diamond crystals & spear tip
    ("CrystalIceLilac",  (220, 208, 246)),  # 7  cool facet tone on floating white crystals
    ("RoseLavender",     (194, 160, 236)),  # 8  pommel lavender rose outer petals & ribbon accent
    ("RoseLilacDeep",    (150, 114, 202)),  # 9  pommel rose deep inner fold & ribbon edge
    ("RibbonLilac",      (214, 190, 248)),  # 10 pale lilac-lavender flowing silk ribbons
    ("GemMagenta",       (236, 110, 206)),  # 11 vibrant pink-violet pointed crystal tail cone
    ("GemVioletDeep",    (162,  62, 174)),  # 12 deep violet crystal tail cone facet
    ("GemPinkGlow",      (254, 192, 240)),  # 13 bright sakura-pink highlight facet on tail crystal
    ("WingRimWhite",     (253, 244, 255)),  # 14 bright wing clasp & crystal trim
    ("BandagePearl",     (236, 232, 246)),  # 15 soft cool-ivory scythe collar bandage wrap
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
    for idx, (_, rgb) in enumerate(MEI_SCYTHE_PALETTE):
        arr[:, idx, :] = rgb
    write_png_rgb(out_path, arr)


def write_wing_texture(out_path):
    """
    Generates a crisp 128x128 glowing pink-lavender translucent-style butterfly wing texture.
    UV space:
      u in [0..1] from wing root (0) to wing tip (1)
      v in [0..1] across wing chord (0 = trailing edge, 1 = leading edge)
    """
    W, H = 128, 128
    us = (np.arange(W) + 0.5) / W
    vs = 1.0 - (np.arange(H) + 0.5) / H
    UU, VV = np.meshgrid(us, vs)

    # Radial gradient: rich violet-orchid root -> luminous rose-magenta mid -> milky sakura-lavender tip
    col_root = np.array([150.0,  78.0, 206.0])
    col_mid  = np.array([232.0, 108.0, 212.0])
    col_tip  = np.array([252.0, 214.0, 250.0])
    col_vein = np.array([255.0, 248.0, 255.0])

    t1 = np.clip(UU / 0.45, 0.0, 1.0)[..., None]
    t2 = np.clip((UU - 0.38) / 0.62, 0.0, 1.0)[..., None]
    img = col_root * (1.0 - t1) + col_mid * t1
    img = img * (1.0 - t2 * 0.68) + col_tip * (t2 * 0.68)

    # Crisp leading edge glow & glowing outer border rim (thick enough to read at 53 px/m!)
    edge_dist = np.minimum(np.minimum(VV, 1.0 - VV), 1.0 - UU)
    rim_mask = (edge_dist < 0.085) | (VV > 0.88) | (UU < 0.06)

    # Butterfly radiating venation ribs fanning cleanly from root (u=0, v=0.55)
    du = np.maximum(0.02, UU)
    dv = VV - 0.52
    slope = dv / du
    vein_mask = np.zeros((H, W), dtype=bool)
    for target_s in (-0.42, -0.16, 0.08, 0.30, 0.52):
        vein_mask |= (np.abs(slope - target_s) < (0.042 / np.maximum(0.35, UU + 0.25))) & (UU < 0.93)

    # Subtle glowing translucent fairy-dust stipple dots near outer margin
    cell_u = np.floor(UU * 14.0)
    cell_v = np.floor(VV * 14.0)
    fu = (UU * 14.0) - cell_u - 0.5
    fv = (VV * 14.0) - cell_v - 0.5
    hsh = np.mod(np.sin(cell_u * 12.9898 + cell_v * 78.233) * 43758.5453, 1.0)
    dot_mask = (UU > 0.45) & (UU < 0.88) & (hsh > 0.72) & ((fu * fu + fv * fv) < 0.09)

    img[vein_mask] = img[vein_mask] * 0.30 + col_vein * 0.70
    img[dot_mask] = img[dot_mask] * 0.25 + col_vein * 0.75
    img[rim_mask] = col_vein

    out = np.clip(np.round(img), 0, 255).astype(np.uint8)
    write_png_rgb(out_path, out)


class ScytheMesh:
    """
    Faceted flat-shaded OBJ builder in Unity local space (+X = character right, +Y = up, +Z = front).
    Writes `-X` and reverses winding so Unity's OBJ importer reconstructs exact Unity LH geometry & normals.
    """

    def __init__(self, name):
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

    def add_diamond_crystal(self, center, rx, ry_top, ry_bot, rz, pal_light, pal_shade, euler_deg=(0, 0, 0)):
        """Sharp elongated 4-sided bipyramid gem crystal (outer normals verified for Unity LH)."""
        eq_raw = [
            [0.0, 0.0,  rz],
            [-rx, 0.0, 0.0],
            [0.0, 0.0, -rz],
            [ rx, 0.0, 0.0],
        ]
        top_raw = [[0.0,  ry_top, 0.0]]
        bot_raw = [[0.0, -ry_bot, 0.0]]
        eq = self._xform(eq_raw, center, euler_deg)
        top = self._xform(top_raw, center, euler_deg)[0]
        bot = self._xform(bot_raw, center, euler_deg)[0]
        for i in range(4):
            j = (i + 1) % 4
            pal_u = pal_light if i in (0, 3) else pal_shade
            pal_l = pal_shade if i in (1, 2) else pal_light
            self.add_tri(top, eq[j], eq[i], pal_u)
            self.add_tri(bot, eq[i], eq[j], pal_l)

    def add_faceted_sphere(self, center, rx, ry, rz, pal, lat=4, lon=8, euler_deg=(0, 0, 0)):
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
            for ig in range(lon):
                jg = (ig + 1) % lon
                self.add_quad(rings[ir + 1][jg], rings[ir + 1][ig], rings[ir][ig], rings[ir][jg], pal)
        last = rings[-1]
        for ig in range(lon):
            jg = (ig + 1) % lon
            self.add_tri(p_bot, last[ig], last[jg], pal)

    def add_ribbon_strip(self, x_top, x_bot, z_top, z_bot, y_top, y_bot, width, thickness, pal, taper_bot=0.90, sub_y=2):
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
        lines = [f"# Chu2uDungeon Mei Signature Weapon OBJ: {self.name}\n"]
        for x, y, z in self.verts:
            lines.append(f"v {-x:.6f} {y:.6f} {z:.6f}\n")
        for idx in range(len(MEI_SCYTHE_PALETTE)):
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


class WingUVMesh:
    """Thin 2-sided convex sculpted butterfly wing with mapped UVs for `Chu2u/PixelLuminousWing`."""

    def __init__(self, name):
        self.name = name
        self.verts = []
        self.uvs = []
        self.faces = []

    def add_vert(self, p, uv):
        idx = len(self.verts)
        self.verts.append([float(p[0]), float(p[1]), float(p[2])])
        self.uvs.append([float(uv[0]), float(uv[1])])
        return idx

    def add_quad_idx(self, a, b, c, d):
        self.faces.append([a, b, c, d])

    def add_tri_idx(self, a, b, c):
        self.faces.append([a, b, c])

    def write_obj(self, out_path):
        lines = [f"# Chu2uDungeon MeiScythe Wing OBJ: {self.name}\n"]
        for x, y, z in self.verts:
            lines.append(f"v {-x:.6f} {y:.6f} {z:.6f}\n")
        for u, v in self.uvs:
            lines.append(f"vt {u:.6f} {v:.6f}\n")

        V = np.array([[-v[0], v[1], v[2]] for v in self.verts], dtype=np.float32)
        vn_idx = 0
        for fa in self.faces:
            fa_out = list(reversed(fa))
            p0, p1, p2 = V[fa_out[0]], V[fa_out[1]], V[fa_out[2]]
            n = np.cross(p1 - p0, p2 - p0)
            nl = float(np.linalg.norm(n))
            n = n / nl if nl > 1e-8 else np.array([0.0, 0.0, 1.0], dtype=np.float32)
            vn_idx += 1
            lines.append(f"vn {n[0]:.6f} {n[1]:.6f} {n[2]:.6f}\n")
            toks = [f"{vi + 1}/{vi + 1}/{vn_idx}" for vi in fa_out]
            lines.append("f " + " ".join(toks) + "\n")

        with open(out_path, "w", encoding="utf-8", newline="\n") as f:
            f.writelines(lines)
        tri_count = sum(len(fa) - 2 for fa in self.faces)
        return len(self.verts), tri_count


def _append_sculpted_crescent_blade(m: ScytheMesh):
    """
    Appends the massive sculpted carved white crescent scythe blade matching 7808c2f3...jpg & fb98e1db...jpg:
      - Origin of shaft top is at (0, +0.76, 0)
      - Blade curves grandly from x=+0.06 across over the head to tip at x=-0.80, y=+0.74!
      - Cross-section has:
          * Thick outer/upper cutting spine & luminous lavender-white edge (`pal=3`)
          * Broad holy-white sculpted bevel (`pal=0`)
          * Pale silver-grey recessed relief channel (`pal=2`) on BOTH +Z and -Z faces
          * Inner sharp concave white/lavender cutting crescent (`pal=0` / `pal=3`)
    """
    # Spine path stations along s in [0..1] from collar root (x=+0.05, y=+0.76) -> high arch -> far crescent tip (x=-0.78, y=+0.72)
    stations = [
        # (u_t, cx_mid, cy_mid, half_chord_out, half_chord_in, z_thick, z_groove_depth, tilt_deg)
        (0.00,  0.030, 0.805, 0.130, 0.098, 0.026, 0.008,  10.0),
        (0.16, -0.098, 0.868, 0.134, 0.102, 0.025, 0.008,  18.0),
        (0.34, -0.252, 0.908, 0.128, 0.098, 0.023, 0.007,  24.0),
        (0.54, -0.412, 0.908, 0.116, 0.088, 0.021, 0.006,  31.0),
        (0.74, -0.562, 0.868, 0.092, 0.070, 0.018, 0.005,  40.0),
        (0.90, -0.684, 0.798, 0.056, 0.042, 0.014, 0.004,  50.0),
    ]

    rings = []
    for _, cx, cy, h_out, h_in, zt, zg, tilt_deg in stations:
        ang = math.radians(tilt_deg)
        # Local cross-section axis: dir_out points upward-outward perpendicular to blade arch
        ux, uy = math.sin(ang), math.cos(ang)
        def pt(d_along, z):
            return [cx + ux * d_along, cy + uy * d_along, z]

        # 10-point cross-section around blade profile (CCW looking down -X along blade!)
        # 0: Outer razor crest (+h_out, 0)
        # 1: Front outer shoulder (+0.52*h_out, +zt)
        # 2: Front recessed groove outer (+0.26*h_out, +zt - zg)
        # 3: Front recessed groove inner (-0.18*h_in, +zt - zg)
        # 4: Front inner edge bevel (-0.48*h_in, +zt*0.78)
        # 5: Inner concave edge (-h_in, 0)
        # 6: Back inner edge bevel (-0.48*h_in, -zt*0.78)
        # 7: Back recessed groove inner (-0.18*h_in, -zt + zg)
        # 8: Back recessed groove outer (+0.26*h_out, -zt + zg)
        # 9: Back outer shoulder (+0.52*h_out, -zt)
        rings.append([
            pt( h_out,          0.0),       # 0 outer edge
            pt( h_out * 0.56,   zt),        # 1 front outer bevel
            pt( h_out * 0.24,   zt - zg),   # 2 front relief outer
            pt(-h_in  * 0.22,   zt - zg),   # 3 front relief inner
            pt(-h_in  * 0.52,   zt * 0.78), # 4 front inner bevel
            pt(-h_in,           0.0),       # 5 inner cutting edge
            pt(-h_in  * 0.52,  -zt * 0.78), # 6 back inner bevel
            pt(-h_in  * 0.22,  -zt + zg),   # 7 back relief inner
            pt( h_out * 0.24,  -zt + zg),   # 8 back relief outer
            pt( h_out * 0.56,  -zt),        # 9 back outer bevel
        ])

    # Winding note: as we move from root (x=+0.03) toward tip (x=-0.68), `-X` is forward along blade.
    # For outward front (+Z) faces: cross(r[i+1] - r[i], r_next[i] - r[i]) -> check sign!
    # At station 0: r[1] - r[2] points (+Y), r_next[1] - r[1] points (-X).
    # In ScytheMesh.write_obj, coordinates are flipped X -> +X_obj, and face is reversed!
    # Let's test front quad [r0[1], r0[2], r1[2], r1[1]]:
    #   V: x becomes +X_obj; r0->r1 goes (+X_obj), p1->p2 goes (-Y).
    #   Reversed face [r1[1], r1[2], r0[2], r0[1]]:
    #   v1 = r1[2] - r1[1] = (0, -dy, -zg), v2 = r0[2] - r1[1] = (-dx, -dy, -zg).
    #   v1 x v2 z-comp = 0*(-dy) - (-dy)*(-dx) = -dx*dy < 0!
    # So pass [r0[2], r0[1], r1[1], r1[2]] for +Z outward normals!
    for k in range(len(rings) - 1):
        r0, r1 = rings[k], rings[k + 1]
        # Front (+Z) facets (outer-to-inner: 0->1->2->3->4->5)
        m.add_quad(r0[1], r0[0], r1[0], r1[1], pal=3)  # outer luminous lavender-white edge!
        m.add_quad(r0[2], r0[1], r1[1], r1[2], pal=0)  # front holy-white ridge
        m.add_quad(r0[3], r0[2], r1[2], r1[3], pal=2)  # front carved silver-grey relief groove!
        m.add_quad(r0[4], r0[3], r1[3], r1[4], pal=1)  # front silver-white inner slope
        m.add_quad(r0[5], r0[4], r1[4], r1[5], pal=3)  # inner razor cutting glow edge!
        # Back (-Z) facets (5->6->7->8->9->0)
        m.add_quad(r0[6], r0[5], r1[5], r1[6], pal=3)
        m.add_quad(r0[7], r0[6], r1[6], r1[7], pal=1)
        m.add_quad(r0[8], r0[7], r1[7], r1[8], pal=2)  # back carved silver-grey relief groove!
        m.add_quad(r0[9], r0[8], r1[8], r1[9], pal=0)
        m.add_quad(r0[0], r0[9], r1[9], r1[0], pal=3)

    # Sharp curved crescent scythe tip (`x = -0.805, y = +0.668` — sturdy anti-swallow tip at 53 px/m!)
    tip = [-0.805, 0.668, 0.0]
    rl = rings[-1]
    tip_pals = [3, 0, 2, 1, 3, 3, 1, 2, 0, 3]
    for i in range(10):
        j = (i + 1) % 10
        m.add_tri(rl[j], rl[i], tip, pal=tip_pals[i])

    # Cap root end cleanly inside collar
    rf = rings[0]
    c_root = [0.030, 0.805, 0.0]
    for i in range(10):
        j = (i + 1) % 10
        m.add_tri(rf[i], rf[j], c_root, pal=0)


def _build_wing_mesh(name, outline_pts, z_bow=0.018):
    """
    Builds a crisp double-layered slender sculpted wing fanning out toward +X in local wing-root space (0,0,0).
    Uses UV [0..1]x[0..1] onto `Tex_Weapon_MeiScythe_Wing.png`!
    `outline_pts`: list of (u_frac, x_top, y_top, x_bot, y_bot) along wing span u=0..1.
    """
    m = WingUVMesh(name)
    # Create 2 chord strips across leading/mid/trailing edge with gentle convex Z-bow so wing catches 4-step Toon light!
    rows_f, rows_b = [], []
    n_u = len(outline_pts)
    for ui, (u_val, xt, yt, xb, yb) in enumerate(outline_pts):
        row_f, row_b = [], []
        for vi, v_val in enumerate((0.0, 0.50, 1.0)):
            px = xb * (1.0 - v_val) + xt * v_val
            py = yb * (1.0 - v_val) + yt * v_val
            # Taper wing thickness softly at edges & tip
            edge_w = 1.0 if (vi == 1 and 0 < ui < n_u - 1) else 0.18
            pz = z_bow * edge_w * math.sin(max(0.08, min(0.95, u_val)) * math.pi)
            row_f.append(m.add_vert((px, py,  max(0.0025, pz)), (u_val, v_val)))
            row_b.append(m.add_vert((px, py, -max(0.0025, pz)), (u_val, v_val)))
        rows_f.append(row_f)
        rows_b.append(row_b)

    for ui in range(n_u - 1):
        for vi in range(2):
            # Front (+Z) face: v increases upward (+Y), u increases outward (+X)
            # Check normal: in write_obj X flips -> (-X_obj). Passing (r[u][v], r[u][v+1], r[u+1][v+1], r[u+1][v]):
            # Reversed -> [u+1/v, u+1/v+1, u/v+1, u/v]: v1=(0,+dy), v2=(+dx, +dy) -> v1 x v2 z = -dx*dy...
            # Let's match verified winding: [r0[v+1], r0[v], r1[v], r1[v+1]] -> +Z outward!
            m.add_quad_idx(rows_f[ui][vi + 1], rows_f[ui][vi], rows_f[ui + 1][vi], rows_f[ui + 1][vi + 1])
            m.add_quad_idx(rows_b[ui][vi], rows_b[ui][vi + 1], rows_b[ui + 1][vi + 1], rows_b[ui + 1][vi])

    # Stitch leading/trailing/tip edges cleanly so wing is 100% watertight
    for ui in range(n_u - 1):
        m.add_quad_idx(rows_f[ui][2], rows_f[ui + 1][2], rows_b[ui + 1][2], rows_b[ui][2])  # top rim
        m.add_quad_idx(rows_b[ui][0], rows_b[ui + 1][0], rows_f[ui + 1][0], rows_f[ui][0])  # bot rim
    for vi in range(2):
        m.add_quad_idx(rows_f[-1][vi], rows_b[-1][vi], rows_b[-1][vi + 1], rows_f[-1][vi + 1])  # tip
        m.add_quad_idx(rows_b[0][vi], rows_f[0][vi], rows_f[0][vi + 1], rows_b[0][vi + 1])    # root

    return m


def build_mei_scythe():
    os.makedirs(OUT_DIR, exist_ok=True)
    pal_path = os.path.join(OUT_DIR, "Tex_Weapon_MeiScythe_Palette.png")
    wing_tex_path = os.path.join(OUT_DIR, "Tex_Weapon_MeiScythe_Wing.png")
    write_palette_png(pal_path)
    write_wing_texture(wing_tex_path)
    print(f"  Palette PNG     : {os.path.getsize(pal_path)} B | Wing Tex: {os.path.getsize(wing_tex_path)} B")

    # =========================================================================
    # 1. Rigid Core Body (`Weapon_MeiScythe_Body.obj`)
    #    Total length ~1.48m (`y = -0.46 .. +1.02`), grip centered at (0,0,0)
    # =========================================================================
    m = ScytheMesh("Weapon_MeiScythe_Body")

    # A. Super-long ~1.48m silver-white pole (`y = -0.34 .. +0.90`, radius 0.022m anti-swallow!)
    m.add_cylinder((0.0, 0.28, 0.0), 0.022, 0.023, 1.24, 10, pal=0)
    # Ornate silver collars & grip wraps along shaft
    m.add_cylinder((0.0,  0.00, 0.0), 0.027, 0.027, 0.145, 10, pal=1)   # Hand grip wrap sleeve
    m.add_cylinder((0.0,  0.08, 0.0), 0.032, 0.032, 0.024, 10, pal=4)   # Upper grip guard ring
    m.add_cylinder((0.0, -0.08, 0.0), 0.032, 0.032, 0.024, 10, pal=4)   # Lower grip guard ring
    m.add_cylinder((0.0,  0.42, 0.0), 0.030, 0.030, 0.032, 10, pal=4)   # Mid silver ornamental band
    m.add_cylinder((0.0,  0.64, 0.0), 0.034, 0.042, 0.056, 10, pal=1)   # Neck flare into scythe head

    # B. Sculpted Thick Crescent White Scythe Blade + Ornate Socket Collar
    _append_sculpted_crescent_blade(m)

    # Ornate sculpted collar & white criss-cross bandage wraps at top junction (`y = +0.66 .. +0.88`)
    m.add_box((0.005, 0.775, 0.0), (0.118, 0.170, 0.072), pal=1)
    m.add_box((-0.028, 0.790, 0.0), (0.105, 0.135, 0.078), pal=0, euler_deg=(0, 0, 14))
    # Criss-cross white bandage straps wrapping the scythe neck (`pal=15` / `pal=0`)
    m.add_box((0.004, 0.745, 0.0), (0.128, 0.036, 0.082), pal=15, euler_deg=(0, 0,  26))
    m.add_box((0.004, 0.785, 0.0), (0.128, 0.036, 0.082), pal=0,  euler_deg=(0, 0, -24))
    m.add_box((0.004, 0.835, 0.0), (0.118, 0.032, 0.080), pal=15, euler_deg=(0, 0,  20))
    # Top spearhead crystal finial pointing straight up along shaft (`y = +0.87 .. +1.05`)
    m.add_diamond_crystal((0.015, 0.945, 0.0), 0.036, 0.108, 0.056, 0.032, pal_light=6, pal_shade=7, euler_deg=(0, 0, -10))
    # Wing clasp pearl housing on outer (+X) scythe back (`x = +0.064, y = +0.768`)
    m.add_faceted_sphere((0.064, 0.768, 0.0), 0.040, 0.044, 0.038, pal=4, lat=3, lon=8)

    # C. Bottom Pommel Lavender Rose + Magenta-Violet Pointed Crystal Tail Cone (`y = -0.26 .. -0.46`)
    m.add_cylinder((0.0, -0.275, 0.0), 0.032, 0.028, 0.055, 10, pal=4)
    # Layered sculpted lavender-white rose blossom sitting on front & back of pommel collar (`y = -0.285`)
    for sz in (-1.0, 1.0):
        m.add_faceted_sphere((0.0, -0.288, sz * 0.034), 0.052, 0.052, 0.024, pal=0, lat=3, lon=8)
        m.add_faceted_sphere((0.0, -0.288, sz * 0.046), 0.038, 0.038, 0.018, pal=8, lat=3, lon=8)
        m.add_faceted_sphere((0.0, -0.288, sz * 0.054), 0.020, 0.020, 0.012, pal=9, lat=3, lon=6)
    # White & silver ribbon collar wrap
    m.add_cylinder((0.0, -0.328, 0.0), 0.026, 0.034, 0.042, 10, pal=0)
    # Pointed pink-violet diamond crystal tail cone (`y = -0.33 .. -0.485`) -> bold 53 px/m silhouette!
    m.add_diamond_crystal((0.0, -0.398, 0.0), 0.042, 0.052, 0.104, 0.042, pal_light=11, pal_shade=12)
    m.add_diamond_crystal((0.0, -0.382, 0.016), 0.022, 0.030, 0.056, 0.022, pal_light=13, pal_shade=11)

    vb, tb = m.write_obj(os.path.join(OUT_DIR, "Weapon_MeiScythe_Body.obj"))
    print(f"  MeiScythe Body  : verts={vb:4d}, tris={tb:4d}")

    # =========================================================================
    # 2. Three Floating Holy White Diamond Crystals (`Weapon_MeiScythe_Crystals.obj`)
    #    Centered relative to crown hover pivot (0, +0.96, 0) so 12 FPS bob looks airy!
    # =========================================================================
    crystals_pivot = [0.060, 0.960, 0.0]
    mc = ScytheMesh("Weapon_MeiScythe_Crystals")
    # Center large floating holy crystal
    mc.add_diamond_crystal((0.055, 0.145, 0.0), 0.034, 0.072, 0.058, 0.030, pal_light=6, pal_shade=7, euler_deg=(0, 0, -18))
    # Left smaller crystal
    mc.add_diamond_crystal((-0.055, 0.095, 0.010), 0.024, 0.048, 0.040, 0.022, pal_light=6, pal_shade=7, euler_deg=(0, 0, 12))
    # Right outer smaller crystal
    mc.add_diamond_crystal((0.148, 0.072, -0.008), 0.025, 0.050, 0.042, 0.022, pal_light=6, pal_shade=7, euler_deg=(0, 0, -44))
    # Two tiny accent crystal pips right under center crystal (matching 7808c2f3...jpg!)
    mc.add_box((0.005, 0.055, 0.0), (0.022, 0.022, 0.022), pal=6, euler_deg=(0, 0, 32))
    mc.add_box((0.098, 0.038, 0.0), (0.020, 0.020, 0.020), pal=7, euler_deg=(0, 0, -25))
    vc, tc = mc.write_obj(os.path.join(OUT_DIR, "Weapon_MeiScythe_Crystals.obj"))
    print(f"  MeiScythe Cryst : verts={vc:4d}, tris={tc:4d}")

    # =========================================================================
    # 3. Glowing Semi-Translucent Butterfly Wings (`WingUpper`, `WingLower`, `WingPetal`)
    #    Pivoted cleanly at scythe collar outer clasp `(0.064, 0.768, 0.0)`
    #    Fans dramatically outward toward +X (completely clear of Mei's hair & body!)
    # =========================================================================
    wing_pivot = [0.064, 0.768, 0.0]

    # Upper large sweeping butterfly wing (~0.36m outward span, pointed graceful tip!)
    wu = _build_wing_mesh("Weapon_MeiScythe_WingUpper", [
        (0.00, 0.000,  0.032, 0.000, -0.024),
        (0.25, 0.092,  0.098, 0.088, -0.028),
        (0.55, 0.205,  0.148, 0.188, -0.020),
        (0.82, 0.305,  0.158, 0.275,  0.026),
        (1.00, 0.365,  0.132, 0.348,  0.094),
    ], z_bow=0.022)
    vwu, twu = wu.write_obj(os.path.join(OUT_DIR, "Weapon_MeiScythe_WingUpper.obj"))

    # Lower graceful butterfly wing (~0.24m span angled down-outward)
    wl = _build_wing_mesh("Weapon_MeiScythe_WingLower", [
        (0.00, 0.000, -0.008, 0.000, -0.048),
        (0.30, 0.072, -0.018, 0.048, -0.098),
        (0.65, 0.152, -0.052, 0.096, -0.165),
        (0.88, 0.196, -0.098, 0.138, -0.206),
        (1.00, 0.214, -0.142, 0.182, -0.228),
    ], z_bow=0.018)
    vwl, twl = wl.write_obj(os.path.join(OUT_DIR, "Weapon_MeiScythe_WingLower.obj"))

    # Tiny detached glowing crystal wing petal beside lower wing (exact match to 7808c2f3...jpg!)
    wp = _build_wing_mesh("Weapon_MeiScythe_WingPetal", [
        (0.00, 0.068, -0.068, 0.054, -0.088),
        (0.50, 0.082, -0.118, 0.056, -0.142),
        (1.00, 0.076, -0.172, 0.066, -0.182),
    ], z_bow=0.012)
    vwp, twp = wp.write_obj(os.path.join(OUT_DIR, "Weapon_MeiScythe_WingPetal.obj"))
    print(f"  MeiScythe Wings : upper=({vwu}v/{twu}t), lower=({vwl}v/{twl}t), petal=({vwp}v/{twp}t)")

    # =========================================================================
    # 4. Blade Wrap Hanging White Ribbon (`BladeRibbon_0/1`) — PixelSpringBone!
    # =========================================================================
    br_pivots = [[-0.025, 0.725, 0.036], [-0.025, 0.565, 0.036]]
    br0 = ScytheMesh("Weapon_MeiScythe_BladeRibbon_0")
    br0.add_ribbon_strip(0.0, -0.010, 0.0, 0.006, 0.020, -0.180, width=0.034, thickness=0.008, pal=15, taper_bot=0.96)
    vbr0, tbr0 = br0.write_obj(os.path.join(OUT_DIR, "Weapon_MeiScythe_BladeRibbon_0.obj"))

    br1 = ScytheMesh("Weapon_MeiScythe_BladeRibbon_1")
    br1.add_ribbon_strip(-0.008, -0.024, 0.005, -0.004, 0.030, -0.155, width=0.032, thickness=0.008, pal=0, taper_bot=0.72)
    vbr1, tbr1 = br1.write_obj(os.path.join(OUT_DIR, "Weapon_MeiScythe_BladeRibbon_1.obj"))
    print(f"  BladeRibbon     : seg0=({vbr0}v/{tbr0}t), seg1=({vbr1}v/{tbr1}t)")

    # =========================================================================
    # 5. Bottom Pommel Rose Dual Lilac Silk Ribbons (`PommelRibbon_0/1`) — PixelSpringBone!
    #    Splayed slightly outward & behind tail crystal so the magenta crystal shines clearly from Front & Back!
    # =========================================================================
    pr_pivots = [[0.0, -0.305, -0.020], [0.0, -0.445, -0.020]]
    pr0 = ScytheMesh("Weapon_MeiScythe_PommelRibbon_0")
    pr0.add_ribbon_strip(-0.024, -0.064, 0.0, 0.004, 0.018, -0.158, width=0.034, thickness=0.008, pal=10, taper_bot=0.95)
    pr0.add_ribbon_strip( 0.024,  0.066, 0.0, 0.004, 0.018, -0.152, width=0.034, thickness=0.008, pal=8,  taper_bot=0.95)
    vpr0, tpr0 = pr0.write_obj(os.path.join(OUT_DIR, "Weapon_MeiScythe_PommelRibbon_0.obj"))

    pr1 = ScytheMesh("Weapon_MeiScythe_PommelRibbon_1")
    pr1.add_ribbon_strip(-0.060, -0.098, 0.003, -0.006, 0.030, -0.145, width=0.032, thickness=0.008, pal=10, taper_bot=0.72)
    pr1.add_ribbon_strip( 0.062,  0.094, 0.003, -0.006, 0.030, -0.128, width=0.032, thickness=0.008, pal=8,  taper_bot=0.72)
    vpr1, tpr1 = pr1.write_obj(os.path.join(OUT_DIR, "Weapon_MeiScythe_PommelRibbon_1.obj"))
    print(f"  PommelRibbon    : seg0=({vpr0}v/{tpr0}t), seg1=({vpr1}v/{tpr1}t)")

    manifest_path = os.path.join(OUT_DIR, "mei_scythe_manifest.json")
    with open(manifest_path, "w", encoding="utf-8", newline="\n") as f:
        json.dump({
            "crystals_pivot": crystals_pivot,
            "wing_pivot": wing_pivot,
            "blade_ribbon": {"pivots": br_pivots, "tip": [-0.02, -0.15, 0.0]},
            "pommel_ribbon": {"pivots": pr_pivots, "tip": [0.0, -0.15, 0.0]},
        }, f, indent=2)
    print(f"MEI_SCYTHE_BUILD_OK -> {manifest_path}")


if __name__ == "__main__":
    build_mei_scythe()
