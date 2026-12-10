#!/usr/bin/env python3
"""
Tripo Smart Mesh P2 -> Articulated Palette-UV Chibi Pipeline for Sumire (枝堇).

Strictly follows Chu2uDungeon SOP v2.2 golden visual & technical constants:
  1. Normalized (+Z forward, Y=0 ground, X anatomically centered on spine, Hair Top = 1.18m)
     articulated rigid part OBJs (default head_scale = 1.00, ZERO blind 1.20x stretch!):
       Part_Torso.obj (longer charcoal corset dress + white scalloped capelet + purple bow/gem + skirt motifs + neck)
       Part_Head.obj  (clean skin-only skull + ears, ZERO baked eyes/mouth)
       Part_Hair.obj  (smoky lavender wide bob + bangs + enlarged single right-side bun, _StencilRef=4)
       Part_HeadAcc.obj (enlarged left-side deep purple flower + black lace + enlarged right-side periwinkle ribbons)
       Part_FacePlate.obj (smooth conformal front surface +0.015m outward, rectilinear [0..1]x[0..1] UV)
       Part_ArmL.obj / Part_ArmR.obj (wire-stick arms + oversized round charcoal-black gloves)
       Part_LegL.obj / Part_LegR.obj (wire-stick legs + left-leg purple vine + lavender socks + oversized X-laced boots)
       Part_Tail.obj  (independent articulated S-curved purple leaf-vine tail pivoted at tail root!)
  2. Crisp 16x16 pure-color Palette Atlas PNG (Tex_Sumire_Palette.png, FilterMode.Point, 0 UV bleed).
  3. rig_manifest.json with exact right-handed OBJ and left-handed Unity joint pivots (including Tail).
"""

import argparse
import json
import math
import os
import struct
import subprocess
import tempfile
import zlib
from collections import defaultdict, deque
import numpy as np
import mesh_slicer_common as msc

try:
    from PIL import Image
    HAS_PIL = True
except ImportError:
    HAS_PIL = False

# Curated 16-color palette for Sumire (luminous dark charcoal-plums preserve 4-band Toon & soft inner lines at 53 px/m)
SUMIRE_PALETTE = [
    ("SkinIvory",        (248, 222, 212)),  # 0  face, ears, neck, wire-stick arms & legs
    ("HairSmokyLilac",   (162, 146, 168)),  # 1  smoky lavender-gray hair, bangs, enlarged right-side bun
    ("LaceSmokyMauve",   (138, 116, 162)),  # 2  luminous smoky mauve-lavender skirt lace petticoat hem & trim
    ("CapeWhite",        (242, 238, 246)),  # 3  clean opaque white scalloped shoulder capelet
    ("CorsetCharcoal",   ( 74,  64,  90)),  # 4  raised lit skirt pleats, high-waisted corset bodice, dark collar
    ("SkirtDeepPlum",    ( 46,  39,  60)),  # 5  recessed shadow pleats, dark geometric lace backing
    ("GloveBootBlack",   ( 42,  37,  50)),  # 6  oversized round black gloves, thick boot soles
    ("BootMidSlate",     ( 78,  69,  94)),  # 7  combat boot upper leather, subtle corset trim
    ("FlowerDeepViolet", ( 92,  38, 184)),  # 8  signature enlarged deep violet clematis petals
    ("FlowerIndigoCore", ( 56,  22, 118)),  # 9  deep violet flower shadow petals & core
    ("RibbonPeriwinkle", (136, 126, 230)),  # 10 enlarged right-side periwinkle ribbon tails & woven crown ribbon
    ("BowRoyalPurple",   (142,  86, 236)),  # 11 enlarged neck bow, 360-deg skirt violet blossoms, vivid tail leaves
    ("GemSkyBlue",       (120, 178, 244)),  # 12 neck brooch blue-violet crystal gem
    ("SockLavender",     (178, 152, 232)),  # 13 ruffled lavender sock cuffs
    ("SilverLace",       (204, 200, 222)),  # 14 skirt geometric silver diamonds, corset lacing, flower star, boot X-laces
    ("VineTailPurple",   (108,  60, 170)),  # 15 waist sash accent, skirt vine embroidery, bold S-curved tail & left-leg vine
]


def load_rgb_image(path):
    if HAS_PIL:
        return np.array(Image.open(path).convert("RGB"))
    # Fallback using Windows .NET System.Drawing via PowerShell (zero external dependencies)
    with tempfile.NamedTemporaryFile(suffix=".bgra", delete=False) as tf:
        raw_path = tf.name
    try:
        ps = (
            "Add-Type -AssemblyName System.Drawing; "
            f"$b = [System.Drawing.Bitmap]::FromFile('{path}'); "
            "$w = $b.Width; $h = $b.Height; "
            "$b32 = New-Object System.Drawing.Bitmap($w, $h, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb); "
            "$g = [System.Drawing.Graphics]::FromImage($b32); $g.DrawImage($b, 0, 0, $w, $h); $g.Dispose(); $b.Dispose(); "
            "$r = New-Object System.Drawing.Rectangle(0, 0, $w, $h); "
            "$d = $b32.LockBits($r, [System.Drawing.Imaging.ImageLockMode]::ReadOnly, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb); "
            "$bytes = New-Object byte[] ($w * $h * 4); "
            "[System.Runtime.InteropServices.Marshal]::Copy($d.Scan0, $bytes, 0, $bytes.Length); "
            "$b32.UnlockBits($d); $b32.Dispose(); "
            f"[System.IO.File]::WriteAllBytes('{raw_path}', $bytes); "
            "Write-Host $w $h"
        )
        res = subprocess.run(["powershell", "-NoProfile", "-Command", ps], capture_output=True, text=True, check=True)
        w, h = [int(x) for x in res.stdout.strip().split()]
        arr = np.fromfile(raw_path, dtype=np.uint8).reshape(h, w, 4)
        return arr[:, :, [2, 1, 0]].copy()
    finally:
        if os.path.exists(raw_path):
            os.remove(raw_path)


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


def load_obj(path):
    verts, uvs, faces, face_uvs = [], [], [], []
    with open(path, "r", encoding="utf-8", errors="ignore") as f:
        for line in f:
            if line.startswith("v "):
                verts.append([float(x) for x in line.split()[1:4]])
            elif line.startswith("vt "):
                uvs.append([float(x) for x in line.split()[1:3]])
            elif line.startswith("f "):
                ps = line.split()[1:]
                faces.append([int(p.split("/")[0]) - 1 for p in ps])
                face_uvs.append([int(p.split("/")[1]) - 1 if len(p.split("/")) > 1 and p.split("/")[1] else 0 for p in ps])
    return np.array(verts, dtype=np.float32), np.array(uvs, dtype=np.float32), faces, face_uvs


def find_connected_components(num_verts, faces):
    adj = defaultdict(set)
    for fa in faces:
        n = len(fa)
        for i in range(n):
            a, b = fa[i], fa[(i + 1) % n]
            adj[a].add(b)
            adj[b].add(a)
    vis = set()
    comps = []
    for i in range(num_verts):
        if i in vis:
            continue
        q = deque([i])
        vis.add(i)
        comp = []
        while q:
            u = q.popleft()
            comp.append(u)
            for nb in adj[u]:
                if nb not in vis:
                    vis.add(nb)
                    q.append(nb)
        comps.append(comp)
    comps.sort(key=len, reverse=True)
    vert_to_comp = {}
    for cid, c in enumerate(comps):
        for vi in c:
            vert_to_comp[vi] = cid
    return comps, vert_to_comp


def transform_raw_to_unity(V_raw, target_height):
    """
    Rotates Tripo raw (+X forward, +Y up, +Z char-right) by +90 deg around Y (det = +1, pure rigid rotation):
      x_new = -z_raw  (char-left = +X, char-right = -X in right-handed OBJ; Unity negates X on import -> viewer-right!)
      y_new = y_raw - ymin
      z_new = +x_raw  (Front = +Z)
    """
    ymin = float(V_raw[:, 1].min())
    ymax = float(V_raw[:, 1].max())
    scale = target_height / max(1e-5, ymax - ymin)
    V = np.empty_like(V_raw, dtype=np.float32)
    V[:, 0] = -V_raw[:, 2] * scale
    V[:, 1] = (V_raw[:, 1] - ymin) * scale
    V[:, 2] =  V_raw[:, 0] * scale
    return V, scale


def sample_face_rgb(fi, UV, face_uvs, tex):
    th, tw, _ = tex.shape
    u = float(np.mean([UV[ti][0] for ti in face_uvs[fi]]))
    v = 1.0 - float(np.mean([UV[ti][1] for ti in face_uvs[fi]]))
    return tex[int(np.clip(v * (th - 1), 0, th - 1)), int(np.clip(u * (tw - 1), 0, tw - 1))]


def classify_sumire_faces(V, UV, faces, face_uvs, comps, vert_to_comp, tex):
    """
    Classifies every face into an articulated rig part AND assigns its exact 16-color palette swatch.
    Designed for SOP v2.2 canonical Tripo P2 topology where Head Skull, Ears, Hair+Bun, Flower+Lace,
    Periwinkle Ribbons, Capelet, Longer Skirt, Wire Arms+Gloves, Wire Legs+Boots+Laces+Vine, and Tail
    are clean watertight topological islands.
    """
    H = float(V[:, 1].max())
    comp_face_ids = defaultdict(list)
    for fi, fa in enumerate(faces):
        comp_face_ids[vert_to_comp[fa[0]]].append(fi)

    island_info = {}
    for cid, verts_idx in enumerate(comps):
        pts = V[verts_idx]
        fids = comp_face_ids[cid]
        cols = [sample_face_rgb(fi, UV, face_uvs, tex) for fi in fids]
        med_rgb = np.median(cols, axis=0) if cols else np.array([128, 128, 128])
        p90_rgb = np.percentile(cols, 90, axis=0) if cols else np.array([128, 128, 128])
        island_info[cid] = {
            "verts": verts_idx,
            "fids": fids,
            "ymin": float(pts[:, 1].min()) / H,
            "ymax": float(pts[:, 1].max()) / H,
            "yc": float(pts[:, 1].mean()) / H,
            "xmin": float(pts[:, 0].min()) / H,
            "xmax": float(pts[:, 0].max()) / H,
            "xc": float(pts[:, 0].mean()) / H,
            "zmin": float(pts[:, 2].min()) / H,
            "zmax": float(pts[:, 2].max()) / H,
            "zc": float(pts[:, 2].mean()) / H,
            "rgb": med_rgb,
            "p90": p90_rgb,
            "nverts": len(verts_idx),
        }

    face_part = {}
    face_pal = np.zeros(len(faces), dtype=np.int32)
    skull_face_ids = []

    for cid, info in island_info.items():
        ymin, ymax, yc = info["ymin"], info["ymax"], info["yc"]
        xmin, xmax, xc = info["xmin"], info["xmax"], info["xc"]
        zmin, zmax, zc = info["zmin"], info["zmax"], info["zc"]
        r, g, b = [float(x) for x in info["rgb"]]
        p90r, p90g, p90b = [float(x) for x in info["p90"]]
        n = info["nverts"]
        fids = info["fids"]

        # 1. Pure Head Skull (separate from Hair! Y in [0.55..0.90], centered X, high skin p90)
        if abs(xc) < 0.05 and ymin >= 0.55 and ymax <= 0.90 and n >= 80 and p90r > 215 and p90g > 180:
            for fi in fids:
                face_part[fi] = "Head"
                face_pal[fi] = 0  # Clean uniform SkinIvory (FacePlate owns 100% of eyes & mouth!)
                skull_face_ids.append(fi)

        # 2. Left & Right Ears (warm ivory skin, Y in [0.60..0.75], lateral |X| in [0.13..0.22])
        elif 0.60 <= ymin and ymax <= 0.76 and 0.13 <= abs(xc) <= 0.22 and r > 205 and g > 170 and r > b + 20:
            for fi in fids:
                face_part[fi] = "Head"
                face_pal[fi] = 0  # SkinIvory

        # 3. Main Hair + Bangs + Enlarged Right-Side Bun (largest upper smoky-lilac island)
        elif cid == 0 and ymax >= 0.95:
            for fi in fids:
                face_part[fi] = "Hair"
                fc = V[faces[fi]].mean(axis=0)
                fr, fg, fb = [int(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
                # Woven periwinkle hair ribbon along upper-right crown (char right = -X)
                if fb > fr + 18 and fb > 155 and fc[1] / H > 0.68 and fc[0] / H < -0.05:
                    face_pal[fi] = 10  # RibbonPeriwinkle
                else:
                    face_pal[fi] = 1   # HairSmokyLilac

        # 4. Small Smoky-Lilac Hair Braid / Wisps on Character Right (X < -0.18, Y in 0.70..0.90)
        elif xc < -0.18 and ymin >= 0.70 and ymax <= 0.90 and abs(r - b) < 35 and 125 <= r <= 185:
            for fi in fids:
                face_part[fi] = "Hair"
                fr, fg, fb = [int(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
                face_pal[fi] = 10 if (fb > fr + 25 and fb > 175) else 1

        # 5. Enlarged Periwinkle Side-Bun Ribbon Tails on Character Right (X < -0.12, Y in 0.44..0.68, bluish-purple)
        elif xc < -0.12 and 0.43 <= ymin and ymax <= 0.68 and b > r + 25 and b > 170:
            for fi in fids:
                face_part[fi] = "HeadAcc"
                face_pal[fi] = 10  # RibbonPeriwinkle

        # 6. Enlarged Deep-Violet Clematis Flowers + Black Geometric Lace on Character Left (X > +0.06, Y >= 0.70)
        elif xc > 0.06 and ymin >= 0.70:
            is_lace_backing = (n >= 120 and r < 70 and b < 75)
            # For main big violet flower (C12: n>=50, b>r+20), find centroid to give a crisp SilverLace star center!
            f_pts = np.array([V[faces[fi]].mean(axis=0) for fi in fids])
            f_ctr = f_pts.mean(axis=0)
            f_dists = np.linalg.norm(f_pts - f_ctr, axis=1)
            star_cutoff = float(np.percentile(f_dists, 6)) if (not is_lace_backing and n >= 50) else -1.0
            for idx_in_c, fi in enumerate(fids):
                face_part[fi] = "HeadAcc"
                fr, fg, fb = [int(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
                if is_lace_backing:
                    # Solid clean dark geometric lace backing (zero hair-bleed checkerboard specks!)
                    if (fb - fg) > 34 and fb > 105:
                        face_pal[fi] = 8 if fb > 128 else 9
                    else:
                        face_pal[fi] = 5  # Clean dark geometric lace
                else:
                    if (fr > 155 and fg > 145 and fb > 180) or (star_cutoff > 0 and f_dists[idx_in_c] <= star_cutoff and V[faces[fi], 2].mean() > f_ctr[2]):
                        face_pal[fi] = 14  # Crisp SilverLace star center
                    elif (fb - fg) > 22 and fb > 85:
                        face_pal[fi] = 8 if fb > 118 else 9
                    elif (fb - fr) > 16 and fb > 85:
                        face_pal[fi] = 8 if fb > 118 else 9
                    else:
                        face_pal[fi] = 5   # Dark backing edge

        # 7. Independent S-Curved Purple Leaf-Vine Tail + 4 Violet Leaves (behind back Zc < -0.04, Y in 0.34..0.55)
        elif zc < -0.04 and ymax <= 0.56 and ymin >= 0.34:
            is_leaf = (n <= 20)
            pal_idx = 11 if is_leaf else 15  # Leaves: BowRoyalPurple, Stem: VineTailPurple
            for fi in fids:
                face_part[fi] = "Tail"
                face_pal[fi] = pal_idx

        # 8. Legs: Oversized Boots, Crisp Silver X-Laces, Lavender Socks, Wire-Stick Legs, Left-Leg Vine Wrap
        # Exclude skirt charcoal pleats (C52/C53: ymin >= 0.30, dark charcoal) and skirt front motifs (zmin >= 0.070, ymin >= 0.26)
        elif ymax <= 0.38 and abs(xc) < 0.14 and zc > -0.04 and not (ymin >= 0.30 and r < 100 and b < 100):
            if zmin >= 0.070 and ymin >= 0.26:
                for fi in fids:
                    face_part[fi] = "Torso"
                    fr, fg, fb = [int(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
                    if fr > 140 and fg > 135 and fb > 145:
                        face_pal[fi] = 14  # SilverLace diamond
                    else:
                        face_pal[fi] = 11  # BowRoyalPurple skirt flower
            else:
                leg_part = "LegL" if xc > 0.0 else "LegR"
                for fi in fids:
                    face_part[fi] = leg_part
                    fc = V[faces[fi]].mean(axis=0)
                    if n >= 100 and ymin < 0.05:  # Oversized Chunky Combat Boot (C04/C05)
                        if fc[1] / H < 0.038:
                            face_pal[fi] = 6  # Thick black rubber sole
                        else:
                            face_pal[fi] = 7 if fc[1] / H > 0.072 else 6  # Crisp two-tone boot leather
                    elif ymin >= 0.10 and ymax >= 0.28 and p90r > 210:  # Wire-Stick Bare Leg (C36/C38)
                        face_pal[fi] = 0  # SkinIvory
                    elif ymin >= 0.18 and n >= 50 and (b > g + 15):  # Left-Leg Purple Thorny Vine Wrap (C02)
                        face_pal[fi] = 15  # VineTailPurple
                    elif 0.12 <= ymin and ymax <= 0.20 and zmin < 0.05:  # Lavender Ruffled Sock Cuffs (C37/C39)
                        face_pal[fi] = 13  # SockLavender
                    else:  # Crisp Silver X-Laces on Boots (C15..C22)
                        face_pal[fi] = 14  # SilverLace

        # 9. Left-Leg Purple Vine Wrap if its top tucked slightly above 0.38 inside skirt (C02: ymin~0.195, ymax~0.370)
        elif 0.18 <= ymin <= 0.24 and 0.02 <= xc <= 0.12 and (b > g + 15):
            for fi in fids:
                face_part[fi] = "LegL"
                face_pal[fi] = 15

        # 10. Wire-Stick Arms + Oversized Round Black Gloves (C07/C08: lateral |X| > 0.14, Y in 0.30..0.54, p90 skin!)
        elif 0.30 <= ymin and ymax <= 0.54 and abs(xc) > 0.14 and n >= 80 and p90r > 205:
            arm_part = "ArmL" if xc > 0.0 else "ArmR"
            for fi in fids:
                face_part[fi] = arm_part
                fr, fg, fb = [int(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
                fc = V[faces[fi]].mean(axis=0)
                # Ivory wire-stick arm (upper/inner rod) vs oversized round charcoal-black glove!
                if (fr > 145 and fg > 120) or (fc[1] / H > 0.445 and abs(fc[0]) < 0.195):
                    face_pal[fi] = 0  # SkinIvory wire-stick arm
                else:
                    face_pal[fi] = 6  # GloveBootBlack oversized round glove

        # 11. Torso: Neck, White Sawtooth Capelet + Dark Collar, Enlarged Purple Bow + Gem, Longer Corset & Pleated Skirt + Motifs
        else:
            for fi in fids:
                face_part[fi] = "Torso"
                fc = V[faces[fi]].mean(axis=0)
                fr, fg, fb = [int(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]

                if ymin >= 0.54 and abs(xc) < 0.04 and r > 200:  # Neck cylinder (C44)
                    face_pal[fi] = 0
                elif p90r > 215 and p90g > 215 and ymin >= 0.43 and ymax <= 0.59:  # White Sawtooth Capelet + Dark Collar (C11)
                    # Keep inner neck collar rim crisp dark charcoal, all outer sawtooth capelet crisp CapeWhite!
                    if fc[1] / H > 0.535 and abs(fc[0] / H) < 0.065 and fr < 130:
                        face_pal[fi] = 4  # Dark collar rim
                    else:
                        face_pal[fi] = 3  # Pure crisp CapeWhite
                elif zmin >= 0.055 and ymin >= 0.46 and ymax <= 0.58 and abs(xc) < 0.07:  # Enlarged Neck Bow & Sky-Blue Gem
                    if b > r + 25 and g > 145:  # Sky-blue crystal gem brooch (C25)
                        face_pal[fi] = 12
                    else:  # Royal purple bow & tails (C31/C34/C45/C46)
                        face_pal[fi] = 11
                elif zmin >= 0.070 and ymin >= 0.25 and ymax <= 0.40:  # Skirt front violet flowers & silver diamonds
                    if fr > 145 and fg > 140 and fb > 145:
                        face_pal[fi] = 14  # SilverLace diamond
                    elif (fb - fg) > 18 and fb > 95:
                        face_pal[fi] = 11  # BowRoyalPurple skirt flower
                    else:
                        face_pal[fi] = 14 if r > 145 else 11
                else:  # Longer Charcoal Corset & Pleated Skirt (C03/C23/C52/C53) with SYMMETRIC 2-tier checkered pleat rhythm!
                    fa_v = V[faces[fi]]
                    fn = np.cross(fa_v[1] - fa_v[0], fa_v[2] - fa_v[0])
                    fn_l = float(np.linalg.norm(fn))
                    fn_y = float(fn[1] / fn_l) if fn_l > 1e-8 else 0.0
                    abs_ang = abs(math.degrees(math.atan2(float(fc[0]), float(fc[2]))))
                    # Mirror-symmetric azimuth columns around Front (0 deg) and Back (180 deg)!
                    if abs_ang < 22.0:
                        sym_col = 0
                    elif abs_ang < 40.0:
                        sym_col = 1
                    elif abs_ang < 66.0:
                        sym_col = 0
                    elif abs_ang < 106.0:
                        sym_col = 1
                    elif abs_ang < 138.0:
                        sym_col = 0
                    else:
                        sym_col = 1

                    if fn_y < -0.55:
                        face_pal[fi] = 5  # Underside skirt cap stays deep shadow plum
                    elif fc[1] < 0.307:
                        # 360-deg Mirror-Symmetric Gothic Lace Petticoat Hem Trim!
                        hem_col = int(math.floor(abs_ang / 22.5)) % 2
                        face_pal[fi] = 2 if hem_col == 0 else 15
                    elif 0.468 <= fc[1] < 0.514:
                        # Authentic dark charcoal gothic corset waist (NO glaring bright purple horizontal stripe!)
                        face_pal[fi] = 4
                    elif 0.514 <= fc[1] < 0.535:
                        # Subtle deep-plum upper corset seam
                        face_pal[fi] = 5
                    elif 0.416 <= fc[1] < 0.468:
                        # UPPER SKIRT TIER: staggered offset (+1) vs lower tier -> crisp symmetric 2-tier gothic checker grid!
                        face_pal[fi] = 4 if ((sym_col + 1) % 2 == 0) else 5
                    elif fc[1] < 0.416:
                        # LOWER SKIRT TIER: clean mirror-symmetric alternating charcoal / deep plum pleats!
                        face_pal[fi] = 4 if (sym_col == 0) else 5
                    else:
                        face_pal[fi] = 4  # Upper corset bodice

    return face_part, face_pal, island_info, skull_face_ids


def build_conformal_faceplate(V, skull_verts_idx, head_pivot, face_ymin=None, face_ymax=None):
    """
    Builds a crisp 8x4 gently curved FacePlate mesh that conforms to Sumire's Head skull front surface (+0.015m outward)
    with rectilinear [0..1]x[0..1] UVs calibrated 1:1 to her eye & mouth bounds.
    Uses skull_verts_idx ONLY (excluding lateral ears) so FacePlate hugs cheeks tightly!
    """
    head_verts = V[skull_verts_idx]
    h_ymin = float(head_verts[:, 1].min()) if face_ymin is None else face_ymin
    h_ymax = float(head_verts[:, 1].max()) if face_ymax is None else face_ymax
    h_height = h_ymax - h_ymin
    h_width = float(head_verts[:, 0].max() - head_verts[:, 0].min())
    h_zfront = float(head_verts[:, 2].max())

    # LOCKED 1:1 Shared Canonical FacePlate Constants (+0.012m Y mouth-clearance lift for 34-deg top-down pitch!):
    #   half_w = 0.192m (W=0.384m), y_bot = chin + 0.038m, y_top = chin + 0.260m (H=0.222m, W/H=1.73!)
    half_w = 0.192
    y_bot = h_ymin + 0.038
    y_top = h_ymin + 0.260

    front_pts = head_verts[head_verts[:, 2] > (h_zfront - 0.12)]
    nx, ny = 8, 4
    grid_v = []
    grid_uv = []
    for j in range(ny + 1):
        vf = j / float(ny)
        y = y_bot + (y_top - y_bot) * vf
        for i in range(nx + 1):
            uf = i / float(nx)
            x = -half_w + (2.0 * half_w) * uf
            dist_xy = np.hypot(front_pts[:, 0] - x, front_pts[:, 1] - y)
            k = min(6, len(dist_xy))
            nearest = np.argpartition(dist_xy, k - 1)[:k]
            w = 1.0 / (dist_xy[nearest] + 0.015)
            z_surface = float(np.sum(front_pts[nearest, 2] * w) / np.sum(w))
            z = max(z_surface, h_zfront - 0.018) + 0.015
            grid_v.append([x - head_pivot[0], y - head_pivot[1], z - head_pivot[2]])
            grid_uv.append([uf, vf])

    grid_faces = []
    for j in range(ny):
        for i in range(nx):
            a = j * (nx + 1) + i
            b = a + 1
            c = a + (nx + 1) + 1
            d = a + (nx + 1)
            grid_faces.append([a, b, c, d])
    return np.array(grid_v, dtype=np.float32), np.array(grid_uv, dtype=np.float32), grid_faces


def write_palette_png(out_path):
    arr = np.zeros((16, 16, 3), dtype=np.uint8)
    for i, (_, rgb) in enumerate(SUMIRE_PALETTE):
        arr[:, i, :] = rgb
    if HAS_PIL:
        Image.fromarray(arr, mode="RGB").save(out_path, "PNG", optimize=True)
    else:
        write_png_rgb(out_path, arr)


def compute_spherical_head_normals(v_arr):
    """
    SOP v2.3 Anime Spherical Normal Transfer for Part_Head.obj:
    Computes smooth ellipsoid-transferred vertex normals from a sphere center slightly below and behind
    the skull centroid, eliminating jagged polygonal cheek shadows and stray normal-crease noise under Toon lighting.
    """
    # Use core skull vertices (exclude protruding lateral ears |x| > 0.195) to find clean skull centroid
    core = v_arr[np.abs(v_arr[:, 0]) < 0.195]
    if len(core) < 12:
        core = v_arr
    ymin, ymax = float(core[:, 1].min()), float(core[:, 1].max())
    zmin, zmax = float(core[:, 2].min()), float(core[:, 2].max())
    cy = ymin + 0.42 * (ymax - ymin)
    cz = 0.5 * (zmin + zmax) - 0.10 * (zmax - zmin)
    center = np.array([0.0, cy, cz], dtype=np.float32)

    d = v_arr - center[None, :]
    # Slight vertical flattening (0.72) keeps chin/lower cheek cleanly lit under 34 deg top-down key light!
    d[:, 1] *= 0.72
    norms = np.linalg.norm(d, axis=1, keepdims=True)
    return np.where(norms > 1e-8, d / np.maximum(norms, 1e-8), np.array([0.0, 0.0, 1.0], dtype=np.float32))


def append_conformal_skirt_motifs(local_verts, local_faces, local_pals, torso_pivot, skirt_verts_world):
    """
    Appends crisp low-poly 3D floral blossoms, silver geometric diamonds, corset center clasp,
    and vine sprigs hugging Sumire's skirt outer surface (+0.008m outward) on the front waist,
    left/right sides, and back so her dress has authentic gothic embroidery from all 360 degrees.
    """
    # Compute skirt horizontal radius & outward normal at any (world_y, azimuth_rad) by sampling nearest outer skirt verts
    sk = skirt_verts_world
    sk_ang = np.arctan2(sk[:, 0], sk[:, 2])
    sk_r = np.hypot(sk[:, 0], sk[:, 2])

    def sample_surface(wy, ang_deg, offset=0.0085):
        ang = math.radians(ang_deg)
        # Angular distance wrapped to [-pi, pi]
        da = np.abs(np.arctan2(np.sin(sk_ang - ang), np.cos(sk_ang - ang)))
        dy = np.abs(sk[:, 1] - wy)
        score = da * 0.18 + dy
        k = min(6, len(score))
        idx = np.argpartition(score, k - 1)[:k]
        w = 1.0 / (score[idx] + 0.008)
        r = float(np.sum(sk_r[idx] * w) / np.sum(w)) + offset
        # Skirt flare slope dr/dy for tilted outward normal
        nx = math.sin(ang) * 0.96
        nz = math.cos(ang) * 0.96
        ny = 0.28
        n = np.array([nx, ny, nz], dtype=np.float32)
        n /= np.linalg.norm(n)
        t_right = np.array([math.cos(ang), 0.0, -math.sin(ang)], dtype=np.float32)
        t_up = np.cross(n, t_right)
        t_up /= np.linalg.norm(t_up)
        pos = np.array([r * math.sin(ang), wy, r * math.cos(ang)], dtype=np.float32)
        return pos, t_right, t_up, n

    def add_diamond(wy, ang_deg, rx, ry, pal_idx, offset=0.0085, tilt_deg=0.0):
        pos, tr, tu, n = sample_surface(wy, ang_deg, offset)
        ct, st = math.cos(math.radians(tilt_deg)), math.sin(math.radians(tilt_deg))
        u_dir = tr * ct + tu * st
        v_dir = -tr * st + tu * ct
        pts_w = [
            pos + v_dir * ry,
            pos - u_dir * rx,
            pos - v_dir * ry,
            pos + u_dir * rx,
        ]
        base = len(local_verts)
        for p in pts_w:
            local_verts.append((p - torso_pivot).tolist())
        # Ensure outward winding matches +n
        local_faces.append([base, base + 1, base + 2, base + 3])
        local_pals.append(pal_idx)

    def add_blossom(wy, ang_deg, size=0.025):
        # 4 crisp faceted petals (BowRoyalPurple 11) + raised bright SilverLace (14) center star, hugging skirt flush!
        for p_ang in (0.0, 90.0):
            add_diamond(wy, ang_deg, size * 0.48, size * 1.05, 11, offset=0.0045, tilt_deg=p_ang)
        add_diamond(wy, ang_deg, size * 0.36, size * 0.36, 14, offset=0.0068, tilt_deg=45.0)

    # 1. Subtle low-contrast dark-slate corset lacing detail (no glaring horizontal belt!)
    add_diamond(0.492, 0.0, 0.011, 0.011, 7, offset=0.0045, tilt_deg=0.0)

    # 2. Left & Right Skirt Side Gothic Floral + Silver Diamond + Vine Sprig Embroidery (ang=+-80 deg)
    for sign in (-1.0, 1.0):
        add_blossom(0.365, sign * 78.0, size=0.025)
        add_diamond(0.330, sign * 64.0, 0.013, 0.016, 14, offset=0.0050, tilt_deg=0.0)
        add_diamond(0.340, sign * 96.0, 0.012, 0.015, 14, offset=0.0050, tilt_deg=0.0)
        add_diamond(0.402, sign * 84.0, 0.009, 0.022, 15, offset=0.0045, tilt_deg=sign * 30.0)

    # 3. Back Skirt Symmetrical Violet Blossoms & Silver Diamonds (ang=+-145 deg, below tail root)
    for sign in (-1.0, 1.0):
        add_blossom(0.352, sign * 145.0, size=0.026)
        add_diamond(0.324, sign * 124.0, 0.013, 0.016, 14, offset=0.0050, tilt_deg=0.0)
        add_diamond(0.328, sign * 168.0, 0.012, 0.015, 14, offset=0.0050, tilt_deg=0.0)


def write_part_obj(out_path, verts_local, faces_local, face_pal_indices=None, custom_uvs=None, flat_normals=True, spherical_normals=False):
    v_arr = np.array(verts_local, dtype=np.float32)
    with open(out_path, "w", encoding="utf-8", newline="\n") as f:
        f.write(f"# Chu2uDungeon Articulated Palette Part (Sumire SOP v2.3): {os.path.basename(out_path)}\n")
        for x, y, z in v_arr:
            f.write(f"v {x:.6f} {y:.6f} {z:.6f}\n")
        if custom_uvs is not None:
            for u, v in custom_uvs:
                f.write(f"vt {u:.6f} {v:.6f}\n")
        else:
            for idx in range(16):
                u = (idx + 0.5) / 16.0
                f.write(f"vt {u:.6f} 0.500000\n")

        if spherical_normals:
            vn_sph = compute_spherical_head_normals(v_arr)
            for nx, ny, nz in vn_sph:
                f.write(f"vn {nx:.6f} {ny:.6f} {nz:.6f}\n")
            for fi, fa in enumerate(faces_local):
                if custom_uvs is not None:
                    tokens = [f"{vi+1}/{vi+1}/{vi+1}" for vi in fa]
                else:
                    ti = int(face_pal_indices[fi]) + 1
                    tokens = [f"{vi+1}/{ti}/{vi+1}" for vi in fa]
                f.write("f " + " ".join(tokens) + "\n")
        elif flat_normals:
            for fa in faces_local:
                p0, p1, p2 = v_arr[fa[0]], v_arr[fa[1]], v_arr[fa[2]]
                n = np.cross(p1 - p0, p2 - p0)
                nl = np.linalg.norm(n)
                n = (n / nl) if nl > 1e-8 else np.array([0.0, 1.0, 0.0], dtype=np.float32)
                f.write(f"vn {n[0]:.6f} {n[1]:.6f} {n[2]:.6f}\n")
            for fi, fa in enumerate(faces_local):
                ni = fi + 1
                if custom_uvs is not None:
                    tokens = [f"{vi+1}/{vi+1}/{ni}" for vi in fa]
                else:
                    ti = int(face_pal_indices[fi]) + 1
                    tokens = [f"{vi+1}/{ti}/{ni}" for vi in fa]
                f.write("f " + " ".join(tokens) + "\n")
        else:
            vn_acc = np.zeros_like(v_arr)
            for fa in faces_local:
                p0, p1, p2 = v_arr[fa[0]], v_arr[fa[1]], v_arr[fa[2]]
                n = np.cross(p1 - p0, p2 - p0)
                nl = np.linalg.norm(n)
                if nl > 1e-8:
                    n /= nl
                for vi in fa:
                    vn_acc[vi] += n
            norms = np.linalg.norm(vn_acc, axis=1, keepdims=True)
            vn_acc = np.where(norms > 1e-8, vn_acc / np.maximum(norms, 1e-8), np.array([0, 1, 0], dtype=np.float32))
            for nx, ny, nz in vn_acc:
                f.write(f"vn {nx:.6f} {ny:.6f} {nz:.6f}\n")
            for fi, fa in enumerate(faces_local):
                if custom_uvs is not None:
                    tokens = [f"{vi+1}/{vi+1}/{vi+1}" for vi in fa]
                else:
                    ti = int(face_pal_indices[fi]) + 1
                    tokens = [f"{vi+1}/{ti}/{vi+1}" for vi in fa]
                f.write("f " + " ".join(tokens) + "\n")


def process_sumire(
    raw_obj,
    raw_tex,
    out_dir,
    target_height=1.158,
    head_scale_x=1.00,
    head_scale_y=1.03,
    head_scale_z=1.12,
    head_lift_y=0.022,
    hair_plump_xz=1.07,
):
    os.makedirs(out_dir, exist_ok=True)
    V_raw, UV, faces, face_uvs = load_obj(raw_obj)
    tex = load_rgb_image(raw_tex)
    V, _ = transform_raw_to_unity(V_raw, target_height)
    H = float(V[:, 1].max())
    comps, vert_to_comp = find_connected_components(len(V), faces)

    # Center anatomical body spine to X = 0 using boots (compensates asymmetric bun/tail bbox shift!)
    boot_xs = []
    for cid, vs in enumerate(comps):
        pts = V[vs]
        if len(vs) >= 100 and float(pts[:, 1].max()) / H < 0.22:
            boot_xs.append(float(pts[:, 0].mean()))
    if len(boot_xs) >= 2:
        x_sym = 0.5 * (min(boot_xs) + max(boot_xs))
        V[:, 0] -= x_sym
        print(f"Spine-centered X by {-x_sym:+.5f} m (boots now symmetric around X=0)")

    face_part, face_pal, island_info, skull_face_ids = classify_sumire_faces(V, UV, faces, face_uvs, comps, vert_to_comp, tex)

    part_faces = defaultdict(list)
    part_face_pals = defaultdict(list)
    for fi, fa in enumerate(faces):
        p = face_part[fi]
        part_faces[p].append(fa)
        part_face_pals[p].append(int(face_pal[fi]))

    # Compute Head/Hair/HeadAcc scaling pivot from Head Skull vertices
    skull_verts_set = sorted({vi for fi in skull_face_ids for vi in faces[fi]})
    if not skull_verts_set:
        skull_verts_set = sorted({vi for fa in part_faces["Head"] for vi in fa})
    neck_base_y = float(V[skull_verts_set, 1].min())
    head_center_x = float(V[skull_verts_set, 0].mean())
    head_center_z = float(V[skull_verts_set, 2].mean())

    # Record original skull Y bounds BEFORE extending hidden crown cap so FacePlate stays locked 1:1 on face cheeks!
    orig_skull_ymin = float(V[skull_verts_set, 1].min())
    orig_skull_ymax = float(V[skull_verts_set, 1].max())

    # Apply residual calibration ONLY if explicitly requested (defaults 1.00 / 0.00 per SOP v2.2!)
    if any(abs(s - 1.0) > 1e-4 for s in (head_scale_x, head_scale_y, head_scale_z)) or abs(head_lift_y) > 1e-4:
        head_group_verts = sorted({
            vi
            for part_name in ("Head", "Hair", "HeadAcc")
            for fa in part_faces[part_name]
            for vi in fa
        })
        for vi in head_group_verts:
            V[vi, 0] = head_center_x + (V[vi, 0] - head_center_x) * head_scale_x
            V[vi, 1] = neck_base_y + head_lift_y + (V[vi, 1] - neck_base_y) * head_scale_y
            V[vi, 2] = head_center_z + (V[vi, 2] - head_center_z) * head_scale_z

        orig_skull_ymin = neck_base_y + head_lift_y + (orig_skull_ymin - neck_base_y) * head_scale_y
        orig_skull_ymax = neck_base_y + head_lift_y + (orig_skull_ymax - neck_base_y) * head_scale_y

        # Extend neck cylinder top cleanly if head was lifted so ZERO collar gap opens
        if head_lift_y > 0.002:
            for cid, info in island_info.items():
                if info["ymin"] >= 0.54 and abs(info["xc"]) < 0.04 and info["nverts"] <= 40:
                    n_ymin = float(V[info["verts"], 1].min())
                    for vi in info["verts"]:
                        if V[vi, 1] > n_ymin + 0.012:
                            V[vi, 1] += head_lift_y + 0.015

    # Plump Hair & HeadAcc horizontally/front-to-back (keeping FULL canonical head height untouched!)
    if abs(hair_plump_xz - 1.0) > 1e-4:
        hair_acc_verts = sorted({
            vi
            for part_name in ("Hair", "HeadAcc")
            for fa in part_faces[part_name]
            for vi in fa
        })
        for vi in hair_acc_verts:
            V[vi, 0] = head_center_x + (V[vi, 0] - head_center_x) * hair_plump_xz
            V[vi, 2] = head_center_z + (V[vi, 2] - head_center_z) * hair_plump_xz

    # Restore full rounded hidden inner skull cap inside Hair (Tripo truncates the hidden top of C06 under bangs at ~1.015m)
    # Taper lifted cap inward (0.82x X/Z) so it stays 100% buried inside C00 Hair with ZERO forehead poke-through!
    if orig_skull_ymax - orig_skull_ymin < 0.38:
        cap_lift = (orig_skull_ymin + 0.420) - orig_skull_ymax
        for vi in skull_verts_set:
            if V[vi, 1] > orig_skull_ymin + 0.275:
                t = (V[vi, 1] - (orig_skull_ymin + 0.275)) / max(1e-5, orig_skull_ymax - (orig_skull_ymin + 0.275))
                V[vi, 1] += cap_lift * t
                inward = 1.0 - 0.18 * t
                V[vi, 0] = head_center_x + (V[vi, 0] - head_center_x) * inward
                V[vi, 2] = head_center_z + (V[vi, 2] - head_center_z) * inward

    # Clamp invisible upper tail of left-leg vine wrap tucked deep inside opaque skirt (> 0.367m) cleanly to hip height!
    leg_r_verts = sorted({vi for fa in part_faces["LegR"] for vi in fa})
    leg_r_top = float(V[leg_r_verts, 1].max())
    for fa in part_faces["LegL"]:
        for vi in fa:
            if V[vi, 1] > leg_r_top:
                V[vi, 1] = leg_r_top

    def bounds_of(part_name):
        vset = sorted({vi for fa in part_faces[part_name] for vi in fa})
        pts = V[vset]
        return pts.min(axis=0), pts.max(axis=0), pts.mean(axis=0), pts

    t_min, t_max, t_avg, _ = bounds_of("Torso")
    h_min, h_max, h_avg, _ = bounds_of("Head")
    al_min, al_max, _, _ = bounds_of("ArmL")
    ar_min, ar_max, _, _ = bounds_of("ArmR")
    ll_min, ll_max, ll_avg, _ = bounds_of("LegL")
    lr_min, lr_max, lr_avg, _ = bounds_of("LegR")
    _, _, _, tail_pts = bounds_of("Tail")

    # Find exact tail root pivot (average of the 4 tail vertices closest to the back waist center!)
    tail_sorted = sorted(tail_pts, key=lambda p: (abs(p[0]) - p[2]))
    tail_root = np.mean(tail_sorted[:4], axis=0)

    # SOP v2.4 Signature Silhouette Amplification for Sumire's S-curved vine tail:
    # Expand tail stem & sweep it wider (+X past left glove) and higher (+Y above left shoulder/capelet)
    # so the tail silhouette reads unmistakably even from direct Front view and at 53 px/m!
    tail_stem_cids = []
    tail_leaf_cids = []
    for cid, inf in island_info.items():
        if face_part[inf["fids"][0]] == "Tail":
            if inf["nverts"] <= 20:
                tail_leaf_cids.append(cid)
            else:
                tail_stem_cids.append(cid)

    # 1. Scale entire Tail assembly around tail_root: wider +X (1.42x), higher +Y (1.75x with gentle upward lift), fuller Z (1.20x)
    tail_all_verts = sorted({vi for fa in part_faces["Tail"] for vi in fa})
    for vi in tail_all_verts:
        rel = V[vi] - tail_root
        # Progressive upward/outward sweep as we travel from root to tip (t in 0..1)
        t_x = np.clip(rel[0] / 0.28, 0.0, 1.0)
        rel[0] = rel[0] * 1.42
        rel[1] = rel[1] * 1.55 + 0.145 * (t_x ** 1.15)
        rel[2] = rel[2] * 1.18
        V[vi] = tail_root + rel

    # 2. Thicken stem cross-section (+0.006m outward along vertex normals) so it stays solid 2-3px wide at 53 px/m!
    stem_verts_set = sorted({vi for cid in tail_stem_cids for vi in island_info[cid]["verts"]})
    if stem_verts_set:
        stem_vn = defaultdict(lambda: np.zeros(3, dtype=np.float32))
        for fa in part_faces["Tail"]:
            if fa[0] in stem_verts_set:
                p0, p1, p2 = V[fa[0]], V[fa[1]], V[fa[2]]
                n = np.cross(p1 - p0, p2 - p0)
                nl = float(np.linalg.norm(n))
                if nl > 1e-8:
                    n /= nl
                    for vi in fa:
                        stem_vn[vi] += n
        for vi in stem_verts_set:
            n = stem_vn[vi]
            nl = float(np.linalg.norm(n))
            if nl > 1e-8:
                # Taper thickening smoothly near root so attachment stays neat
                dist_root = float(np.linalg.norm(V[vi] - tail_root))
                thick = 0.0065 * min(1.0, dist_root / 0.08)
                V[vi] += (n / nl) * thick

    # 3. Enlarge each of the 4 faceted bright-violet leaves (1.50x around own centroid) for iconic silhouette spikes!
    for cid in tail_leaf_cids:
        lverts = island_info[cid]["verts"]
        lctr = V[lverts].mean(axis=0)
        for vi in lverts:
            V[vi] = lctr + (V[vi] - lctr) * 1.52

    # Note: LegL may include left-leg vine tucked up inside skirt, so compute hip pivot from clean leg top (~0.36m)
    leg_l_piv_y = min(float(ll_max[1] - 0.01), float(lr_max[1] - 0.01))
    pivots = {
        "Torso":     [0.0, float(t_min[1] + 0.04), 0.0],
        "Head":      [0.0, float(h_min[1]), 0.0],
        "Hair":      [0.0, float(h_min[1]), 0.0],
        "HeadAcc":   [0.0, float(h_min[1]), 0.0],
        "FacePlate": [0.0, float(h_min[1]), 0.0],
        "ArmL":      [float(al_min[0] + 0.01), float(al_max[1] - 0.015), float(0.5 * (al_min[2] + al_max[2]))],
        "ArmR":      [float(ar_max[0] - 0.01), float(ar_max[1] - 0.015), float(0.5 * (ar_min[2] + ar_max[2]))],
        "LegL":      [float(ll_avg[0]), leg_l_piv_y, float(ll_avg[2] * 0.35)],
        "LegR":      [float(lr_avg[0]), float(lr_max[1] - 0.01), float(lr_avg[2] * 0.35)],
        "Tail":      [float(tail_root[0]), float(tail_root[1]), float(tail_root[2])],
    }

    manifest = {
        "character": "Sumire",
        "height_meters": round(float(V[:, 1].max() - V[:, 1].min()), 4),
        "pivots_obj_rh": {k: [round(x, 5) for x in v] for k, v in pivots.items()},
        "pivots_unity_lh": {k: [round(-v[0], 5), round(v[1], 5), round(v[2], 5)] for k, v in pivots.items()},
        "spring_tips_unity_lh": {},
        "parts": {},
    }

    # Gather C03 skirt outer vertices in world space for conformal 360-deg floral/lace embroidery!
    c03_verts = V[comps[3]] if len(comps) > 3 else V

    for part_name in ["Torso", "Head", "Hair", "HeadAcc", "ArmL", "ArmR", "LegL", "LegR"]:
        flist = part_faces[part_name]
        plist = list(part_face_pals[part_name])
        old_to_new = {}
        local_verts = []
        local_faces = []
        piv = np.array(pivots[part_name], dtype=np.float32)
        for fa in flist:
            new_fa = []
            for vi in fa:
                if vi not in old_to_new:
                    old_to_new[vi] = len(local_verts)
                    local_verts.append((V[vi] - piv).tolist())
                new_fa.append(old_to_new[vi])
            local_faces.append(new_fa)
        if part_name == "Torso":
            append_conformal_skirt_motifs(local_verts, local_faces, plist, piv, c03_verts)
        obj_file = os.path.join(out_dir, f"Part_{part_name}.obj")
        use_sph = (part_name == "Head")
        write_part_obj(obj_file, local_verts, local_faces, face_pal_indices=plist, flat_normals=(not use_sph), spherical_normals=use_sph)
        manifest["parts"][part_name] = {
            "file": f"Part_{part_name}.obj",
            "verts": len(local_verts),
            "polys": len(local_faces),
            "tris": sum(len(fa) - 2 for fa in local_faces),
        }

    # Slice Sumire's S-curved vine tail into 2 articulated segments cleanly before the 4 violet leaves!
    tail_flist = part_faces["Tail"]
    tail_plist = list(part_face_pals["Tail"])
    tail_root_arr = np.array(pivots["Tail"], dtype=np.float32)
    tail_rel = np.array([V[vi] - tail_root_arr for fa in tail_flist for vi in fa], dtype=np.float32)
    t_dists = np.linalg.norm(tail_rel, axis=1)
    t_tip = tail_rel[t_dists >= np.percentile(t_dists, 88)].mean(axis=0)
    t_axis = t_tip / max(1e-6, float(np.linalg.norm(t_tip)))
    d_cut = float(np.dot(tail_root_arr, t_axis)) + 0.150
    tail_segs = msc.slice_part_into_chain(V, tail_flist, tail_plist, tail_root_arr, [(t_axis, d_cut)], overlap_depth=0.026)
    for seg_idx, seg in enumerate(tail_segs):
        seg_key = f"Tail_{seg_idx}"
        manifest["pivots_obj_rh"][seg_key] = [round(float(x), 5) for x in seg["pivot_rh"]]
        manifest["pivots_unity_lh"][seg_key] = [round(float(-seg["pivot_rh"][0]), 5), round(float(seg["pivot_rh"][1]), 5), round(float(seg["pivot_rh"][2]), 5)]
        tip_rh = seg["tip_rh"]
        manifest["spring_tips_unity_lh"][seg_key] = [round(float(-tip_rh[0]), 5), round(float(tip_rh[1]), 5), round(float(tip_rh[2]), 5)]
        obj_file = os.path.join(out_dir, f"Part_{seg_key}.obj")
        write_part_obj(obj_file, seg["verts"], seg["faces"], face_pal_indices=seg["pals"], flat_normals=True, spherical_normals=False)
        manifest["parts"][seg_key] = {
            "file": f"Part_{seg_key}.obj",
            "verts": len(seg["verts"]),
            "polys": len(seg["faces"]),
            "tris": sum(len(fa) - 2 for fa in seg["faces"]),
        }
    stale_tail = os.path.join(out_dir, "Part_Tail.obj")
    if os.path.exists(stale_tail):
        os.remove(stale_tail)

    # Build conformal FacePlate using skull_verts_set ONLY (excludes ears) and original face bounds!
    fp_verts, fp_uvs, fp_faces = build_conformal_faceplate(
        V, skull_verts_set, np.array(pivots["FacePlate"], dtype=np.float32),
        face_ymin=orig_skull_ymin, face_ymax=orig_skull_ymax
    )
    write_part_obj(os.path.join(out_dir, "Part_FacePlate.obj"), fp_verts, fp_faces, custom_uvs=fp_uvs, flat_normals=False)
    manifest["parts"]["FacePlate"] = {
        "file": "Part_FacePlate.obj",
        "verts": len(fp_verts),
        "polys": len(fp_faces),
        "tris": len(fp_faces) * 2,
    }

    pal_path = os.path.join(out_dir, "Tex_Sumire_Palette.png")
    write_palette_png(pal_path)

    manifest_path = os.path.join(out_dir, "rig_manifest.json")
    with open(manifest_path, "w", encoding="utf-8") as mf:
        json.dump(manifest, mf, indent=2)

    print(f"PROCESSED_OK -> {out_dir}")
    print(f"Palette PNG: {os.path.getsize(pal_path)} bytes | Final Height: {manifest['height_meters']} m")
    total_tris = sum(p["tris"] for p in manifest["parts"].values())
    print(f"Total parts: {len(manifest['parts'])}, Total tris: {total_tris}")
    for k, info in manifest["parts"].items():
        print(f"  {k:10s}: verts={info['verts']:4d}, tris={info['tris']:4d}, pivot_unity={manifest['pivots_unity_lh'][k]}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--obj", required=True)
    parser.add_argument("--tex", required=True)
    parser.add_argument("--out", required=True)
    parser.add_argument("--height", type=float, default=1.158)
    parser.add_argument("--head-scale-x", type=float, default=1.00)
    parser.add_argument("--head-scale-y", type=float, default=1.03)
    parser.add_argument("--head-scale-z", type=float, default=1.12)
    parser.add_argument("--head-lift", type=float, default=0.022)
    parser.add_argument("--hair-plump", type=float, default=1.07)
    args = parser.parse_args()
    process_sumire(args.obj, args.tex, args.out, args.height, args.head_scale_x, args.head_scale_y, args.head_scale_z, args.head_lift, args.hair_plump)
