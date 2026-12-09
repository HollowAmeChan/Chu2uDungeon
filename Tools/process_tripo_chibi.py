#!/usr/bin/env python3
"""
Reusable Tripo Smart Mesh P2 -> Articulated Palette-UV Chibi Pipeline for Chu2uDungeon.

Takes a raw Tripo Smart Mesh P2 OBJ + diffuse texture and produces:
  1. Normalized (+Z forward, Y=0 ground, target height) articulated rigid part OBJs
     (Torso, Head, Hair, HeadAcc, FacePlate, ArmL, ArmR, LegL, LegR), each centered at its
     anatomical joint pivot for zero-skinning-artifact 12 FPS procedural animation in Unity!
  2. Tiny (<1 KB) 16x16 crisp Palette Atlas PNG (eliminating 1024x1024 UV seam bleeds).
  3. Clean skin-only Head + separate Hair (for Stencil Eyes-Through-Hair) + conformal FacePlate.
  4. Crisp 128x64 (4x2 = 8 expressions) pixel-art Face Expression Atlas PNG.
  5. rig_manifest.json with exact joint pivot coordinates for Unity Editor prefab assembly.
"""

import argparse
import json
import os
from collections import defaultdict, deque
import numpy as np
from PIL import Image, ImageDraw

# Curated 16-color palette for Komatsu Midori (clean, vibrant, mud-free pixel palette)
KOMATSU_PALETTE = [
    ("SkinPeach",      (244, 198, 158)),  # 0
    ("HairOlive",      (154, 161,  95)),  # 1
    ("BeretBrown",     (126,  82,  66)),  # 2
    ("CreamWhite",     (246, 236, 218)),  # 3  egg white, shirt, socks, bow
    ("EggYolk",        (242, 184,  34)),  # 4  egg yolk, tie pin
    ("SunflowerGold",  (246, 174,  24)),  # 5  sunflower & cheek flower petals
    ("DarkBrown",      ( 96,  62,  48)),  # 6  sunflower center, shorts, stick limbs, boot soles
    ("PinkBlossom",    (236, 114, 132)),  # 7  pink flower, pink pom-pom
    ("VestOlive",      (146, 163,  94)),  # 8  knitted vest
    ("VestCream",      (228, 222, 188)),  # 9  vest knit pattern & wrist cuffs
    ("BagCaramel",     (186, 114,  42)),  # 10 crossbody strap & basket bag
    ("BunnyCream",     (238, 200, 162)),  # 11 tiny bunny inside basket
    ("BluePom",        ( 96, 146, 214)),  # 12 blue pom-pom
    ("BootTan",        (178, 134,  94)),  # 13 chunky boots leather
    ("BootLaceBrown",  (118,  82,  54)),  # 14 boot laces & straps
    ("DeepInk",        ( 68,  44,  40)),  # 15 dark crease accents
]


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
    Normalizes Tripo OBJ (+X forward, Y up, +Z char-right) to Unity convention (+Z forward, Y up, +X char-left / viewer-right):
      x_u = -z_raw  (viewer-left = -X, viewer-right = +X when looking from +Z toward origin; wait: in Unity character faces +Z,
                     so character's RIGHT is -X when facing +Z? Let's verify right-handed vs left-handed!)
    Wait: Unity is LEFT-HANDED (+X right, +Y up, +Z forward)!
    When Unity imports an OBJ file, Unity negates X (obj_x -> -unity_x) to convert right-handed OBJ to left-handed Unity!
    In standard right-handed OBJ (matching Mesh_Chu2u_Chibi.obj!):
      Front = +Z, Up = +Y, Character's Left = +X (so when looking at Front from +Z, Character's Left is on Viewer's Right = +X?
      NO: looking from +Z toward origin in right-handed coords, +X is Viewer's RIGHT, which IS Character's LEFT!
      And in Unity's left-handed OBJ import (x negated), looking from +Z toward origin, Unity -X is Viewer's RIGHT!).
    Let's check Mesh_Chu2u_Chibi.obj vs Tripo raw:
      Tripo raw had Front = +X, Up = +Y, Character's Right = +Z, Character's Left = -Z.
      Wait: rotating +90 deg around Y in right-handed OBJ:
        x_new = -z_raw  -> Character's Left (-z_raw > 0) maps to +X! Character's Right (+z_raw > 0) maps to -X!
        y_new = y_raw   -> Up stays +Y!
        z_new = +x_raw  -> Front (+x_raw > 0) maps to +Z!
      Check determinant of [[0,0,-1],[0,1,0],[1,0,0]] = +1 (PURE rigid rotation, preserves outward face winding 100%!).
      AND verify asymmetric details in right-handed view from +Z looking at origin:
        - Sunflower was at SideZ = +0.18 (Character's Right) -> x_new = -0.18 (Viewer's LEFT!) — EXACT MATCH to ref!
        - Bunny bag & small yellow cheek flower were at SideZ = -0.16 (Character's Left) -> x_new = +0.16 (Viewer's RIGHT!) — EXACT MATCH to ref!
      AND check Unity OBJ import (which mirrors X across the whole model): wait — Unity OBJ importer mirrors X so if a model is asymmetric,
      let's check whether Unity's Mesh_Chu2u_Chibi.obj puts Chu2u's lime hairpin on viewer's right or left!
      Wait: in our earlier Python simulation (`komatsu_vs_chu2u_pixelworld_sim.png`), `x' = -z, z' = +x` rendered Sunflower on Viewer's LEFT and Bag on Viewer's RIGHT!
      When Unity imports an OBJ, Unity negates X AND flips triangle winding — so to keep Sunflower on Viewer's LEFT inside Unity (facing +Z),
      we must mirror-compensate OR check `x' = +z, z' = +x`? NO — NEVER mirror winding (negative determinant breaks normals!).
      WAIT: Verify Unity OBJ import math right here!
      In Unity left-handed (+X right, +Y up, +Z forward):
        If a camera looks from +Z toward origin (Front view of character facing +Z):
          Camera right = -X (viewer's RIGHT is Unity -X; viewer's LEFT is Unity +X!).
        When Unity imports an OBJ vertex `(obj_x, obj_y, obj_z)`:
          Unity converts it to `unity = (-obj_x, obj_y, obj_z)`!
        So our `obj_x = -0.18` (Sunflower) becomes `unity_x = +0.18` = **Viewer's LEFT** when viewing character's front from +Z!!
        And `obj_x = +0.16` (Bunny Bag) becomes `unity_x = -0.16` = **Viewer's RIGHT** when viewing character's front from +Z!!
      BOTH Python right-handed AND Unity left-handed OBJ import put Sunflower on Viewer's LEFT and Bunny Bag on Viewer's RIGHT!! 100% IDENTICAL!!
    """
    ymin = float(V_raw[:, 1].min())
    ymax = float(V_raw[:, 1].max())
    scale = target_height / max(1e-5, ymax - ymin)
    V = np.empty_like(V_raw, dtype=np.float32)
    V[:, 0] = -V_raw[:, 2] * scale
    V[:, 1] = (V_raw[:, 1] - ymin) * scale
    V[:, 2] =  V_raw[:, 0] * scale
    return V, scale


def nearest_palette_idx(rgb, allowed_indices, pal_rgb):
    best_i = allowed_indices[0]
    best_d = 1e18
    r, g, b = float(rgb[0]), float(rgb[1]), float(rgb[2])
    for idx in allowed_indices:
        pr, pg, pb = pal_rgb[idx]
        # Weighted perceptual RGB distance
        dr, dg, db = r - pr, g - pg, b - pb
        d = 2.0 * dr * dr + 4.0 * dg * dg + 3.0 * db * db
        if d < best_d:
            best_d = d
            best_i = idx
    return best_i


def classify_islands_and_palettes(V, UV, faces, face_uvs, comps, vert_to_comp, tex):
    """
    Classifies each topological island into a rigid articulated rig slot AND assigns clean
    bleed-free palette swatch indices per face.
    Normalized coordinates: X = char-left(+)/char-right(-), Y = height [0..H], Z = front(+)/back(-).
    """
    H = float(V[:, 1].max())
    th, tw, _ = tex.shape
    pal_rgb = np.array([c[1] for c in KOMATSU_PALETTE], dtype=np.float32)

    # Precompute island stats in normalized coordinates
    island_info = {}
    comp_face_ids = defaultdict(list)
    for fi, fa in enumerate(faces):
        comp_face_ids[vert_to_comp[fa[0]]].append(fi)

    for cid, verts_idx in enumerate(comps):
        pts = V[verts_idx]
        fids = comp_face_ids[cid]
        cols = []
        for fi in fids:
            u = np.mean([UV[ti][0] for ti in face_uvs[fi]])
            v = 1.0 - np.mean([UV[ti][1] for ti in face_uvs[fi]])
            cols.append(tex[int(np.clip(v * (th - 1), 0, th - 1)), int(np.clip(u * (tw - 1), 0, tw - 1))])
        med_rgb = np.median(cols, axis=0) if cols else np.array([128, 128, 128])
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
            "nverts": len(verts_idx),
        }

    # First identify core Head (skin-toned large island in upper half) & Hair (largest upper island)
    head_cid = None
    hair_cid = None
    torso_cid = None
    for cid, info in island_info.items():
        if torso_cid is None and 0.20 <= info["ymin"] <= 0.35 and 0.45 <= info["ymax"] <= 0.65 and info["nverts"] > 300:
            torso_cid = cid
        elif hair_cid is None and info["ymin"] >= 0.45 and info["ymax"] >= 0.85 and info["nverts"] > 300:
            hair_cid = cid
        elif head_cid is None and 0.50 <= info["ymin"] <= 0.62 and 0.78 <= info["ymax"] <= 0.92 and 100 <= info["nverts"] <= 260:
            head_cid = cid

    part_of_comp = {}
    for cid, info in island_info.items():
        ymin, ymax, yc, xc, zc, n = info["ymin"], info["ymax"], info["yc"], info["xc"], info["zc"], info["nverts"]
        if cid == torso_cid:
            part_of_comp[cid] = "Torso"
        elif cid == hair_cid:
            part_of_comp[cid] = "Hair"
        elif cid == head_cid:
            part_of_comp[cid] = "Head"
        # Internal trapped skull spheres (strictly inside head Z < 0.06 & Y in 0.60..0.70, small n)
        elif 0.58 <= ymin and ymax <= 0.72 and info["zmax"] < 0.08 and abs(xc) < 0.12 and n < 60:
            part_of_comp[cid] = "CULL"
        # Neck cylinder (tiny skin cylinder between torso and head)
        elif 0.50 <= ymin <= 0.56 and ymax <= 0.62 and abs(xc) < 0.05 and n < 50:
            part_of_comp[cid] = "Torso"
        # Legs, socks, boots & laces (all geometry below Y = 0.32 split cleanly by X > 0 -> LegL, X < 0 -> LegR!)
        elif ymax <= 0.33:
            part_of_comp[cid] = "LegL" if xc > 0.0 else "LegR"
        # Arms & mitten hands (lateral |X| > 0.115 and Y in 0.25..0.48!)
        elif 0.26 <= ymin and ymax <= 0.48 and abs(xc) > 0.115:
            part_of_comp[cid] = "ArmL" if xc > 0.0 else "ArmR"
        # Head accessories (beret, egg, sunflower, pink flower, cheek flower: Y >= 0.66)
        elif ymin >= 0.66:
            part_of_comp[cid] = "HeadAcc"
        # Remaining torso attachments (bunny, ribbon, pom-poms in bag)
        else:
            part_of_comp[cid] = "Torso"

    # Assign crisp palette index per face
    face_pal = np.zeros(len(faces), dtype=np.int32)

    # Pre-build face adjacency within each island for 1-pass anti-speckle smoothing
    edge_to_faces = defaultdict(list)
    for fi, fa in enumerate(faces):
        n = len(fa)
        for i in range(n):
            e = (min(fa[i], fa[(i + 1) % n]), max(fa[i], fa[(i + 1) % n]))
            edge_to_faces[e].append(fi)
    face_neighbors = defaultdict(list)
    for flist in edge_to_faces.values():
        if len(flist) == 2:
            a, b = flist
            face_neighbors[a].append(b)
            face_neighbors[b].append(a)

    for cid, info in island_info.items():
        part = part_of_comp[cid]
        if part == "CULL":
            continue
        fids = info["fids"]
        med = info["rgb"]

        if part == "Head":
            # Clean uniform skin peach (FacePlate owns 100% of eyes & mouth!)
            for fi in fids:
                face_pal[fi] = 0
        elif part == "Hair":
            for fi in fids:
                face_pal[fi] = 1
        elif part == "HeadAcc":
            # Distinguish Beret (top-large brown), FriedEgg (top white+yolk), Sunflower (left/right yellow+brown center),
            # PinkFlower (pink), CheekFlower (small yellow+white center)
            if info["nverts"] > 150:  # Beret
                for fi in fids:
                    face_pal[fi] = 2
            elif info["ymin"] >= 0.85 and info["nverts"] >= 80:  # Fried Egg!
                for fi in fids:
                    u = np.mean([UV[ti][0] for ti in face_uvs[fi]])
                    v = 1.0 - np.mean([UV[ti][1] for ti in face_uvs[fi]])
                    rgb = tex[int(np.clip(v * (th - 1), 0, th - 1)), int(np.clip(u * (tw - 1), 0, tw - 1))]
                    face_pal[fi] = nearest_palette_idx(rgb, [3, 4], pal_rgb)
            elif med[0] > 185 and med[1] < 120:  # Pink Blossom!
                # Tiny pale center on front-most central faces
                pts_all = V[info["verts"]]
                center = pts_all.mean(axis=0)
                for fi in fids:
                    fc = V[faces[fi]].mean(axis=0)
                    d_xy = np.hypot(fc[0] - center[0], fc[1] - center[1])
                    face_pal[fi] = 3 if (d_xy < 0.016 * H and fc[2] > center[2]) else 7
            elif info["xc"] > 0.08:  # Small yellow cheek flower (char left = +X)
                pts_all = V[info["verts"]]
                center = pts_all.mean(axis=0)
                for fi in fids:
                    fc = V[faces[fi]].mean(axis=0)
                    d_xy = np.hypot(fc[0] - center[0], fc[1] - center[1])
                    face_pal[fi] = 3 if (d_xy < 0.012 * H and fc[2] > center[2]) else 5
            else:  # Sunflower & sunflower petals (char right = -X)!
                # Fix Tripo's washed-out sunflower center: paint center dome warm DarkBrown (#6)!
                if info["nverts"] >= 70:
                    pts_all = V[info["verts"]]
                    center = pts_all.mean(axis=0)
                    for fi in fids:
                        fc = V[faces[fi]].mean(axis=0)
                        d_center = np.hypot(fc[0] - center[0], fc[1] - center[1])
                        face_pal[fi] = 6 if (d_center < 0.032 * H and fc[2] > center[2] - 0.01 * H) else 5
                else:
                    for fi in fids:
                        face_pal[fi] = 5
        elif part in ("ArmL", "ArmR"):
            if info["nverts"] >= 55:  # Mitten Hand (+ pale wrist cuff at upper/inner end!)
                for fi in fids:
                    u = np.mean([UV[ti][0] for ti in face_uvs[fi]])
                    v = 1.0 - np.mean([UV[ti][1] for ti in face_uvs[fi]])
                    rgb = tex[int(np.clip(v * (th - 1), 0, th - 1)), int(np.clip(u * (tw - 1), 0, tw - 1))]
                    # Wrist cuff is light sage/cream near top of hand
                    fc = V[faces[fi]].mean(axis=0)
                    if fc[1] / H > 0.372 and rgb[0] < 228:
                        face_pal[fi] = 9
                    elif rgb[0] < 155 and rgb[1] < 120:  # crisp mitten finger crease
                        face_pal[fi] = 14
                    else:
                        face_pal[fi] = 0
            else:  # Stick Arm
                for fi in fids:
                    face_pal[fi] = 6
        elif part in ("LegL", "LegR"):
            if info["nverts"] >= 100:  # Chunky Boot (tan upper + dark brown sole!)
                for fi in fids:
                    fc = V[faces[fi]].mean(axis=0)
                    if fc[1] / H < 0.038:
                        face_pal[fi] = 6  # crisp dark brown rubber sole
                    else:
                        face_pal[fi] = 13  # tan leather boot
            elif info["ymin"] > 0.14:  # Stick Leg
                for fi in fids:
                    face_pal[fi] = 6
            elif info["nverts"] <= 20 and med[0] > 200:  # White Sock
                for fi in fids:
                    face_pal[fi] = 3
            else:  # Boot Laces
                for fi in fids:
                    face_pal[fi] = 14
        elif part == "Torso":
            if cid != torso_cid:
                if info["ymin"] >= 0.50:  # Neck
                    c_idx = 0
                elif info["nverts"] >= 120:  # Tiny Bunny!
                    c_idx = 11
                elif med[0] > 210 and med[1] > 180 and med[2] > 150:  # Bag Ribbon Bow
                    c_idx = 3
                elif med[2] > med[0] + 15:  # Blue Pom-Pom
                    c_idx = 12
                elif med[0] > 175 and med[1] < 120:  # Pink Pom-Pom
                    c_idx = 7
                else:
                    c_idx = nearest_palette_idx(med, [0, 3, 7, 10, 11, 12], pal_rgb)
                for fi in fids:
                    face_pal[fi] = c_idx
            else:
                # Main torso C00: shirt white(3), tie pin gold(4), shorts dark brown(6),
                # vest olive(8), vest cream pattern(9), strap/bag caramel(10)
                allowed = [3, 4, 6, 8, 9, 10]
                for fi in fids:
                    fc = V[faces[fi]].mean(axis=0)
                    u = np.mean([UV[ti][0] for ti in face_uvs[fi]])
                    v = 1.0 - np.mean([UV[ti][1] for ti in face_uvs[fi]])
                    rgb = tex[int(np.clip(v * (th - 1), 0, th - 1)), int(np.clip(u * (tw - 1), 0, tw - 1))]
                    # Shorts sit cleanly at bottom of torso (Y/H < 0.32)
                    if fc[1] / H < 0.312 and fc[2] / H < 0.10:
                        face_pal[fi] = 6
                    else:
                        face_pal[fi] = nearest_palette_idx(rgb, allowed, pal_rgb)

                # 1-pass majority smoothing on Torso C00 to remove isolated 1-face texture noise speckles
                smoothed = {}
                for fi in fids:
                    nbs = [nb for nb in face_neighbors[fi] if vert_to_comp[faces[nb][0]] == cid]
                    if len(nbs) >= 3:
                        counts = defaultdict(int)
                        for nb in nbs:
                            counts[face_pal[nb]] += 1
                        top_c, top_n = max(counts.items(), key=lambda kv: kv[1])
                        if top_c != face_pal[fi] and top_n >= len(nbs) - 1:
                            smoothed[fi] = top_c
                for fi, new_c in smoothed.items():
                    face_pal[fi] = new_c

    return part_of_comp, face_pal, island_info, head_cid


def build_conformal_faceplate(V, faces, head_cid, vert_to_comp, head_pivot):
    """
    Builds a crisp 8x4 gently curved FacePlate mesh that conforms to Head's front surface (+8mm outward)
    with exact rectilinear [0..1]x[0..1] UVs calibrated 1:1 to Tripo's measured original eye/mouth bounds!
    Measured on raw Tripo head:
      Lash fracY = [0.396, 0.439], Iris fracY = [0.175, 0.402], Mouth fracY = [0.116, 0.165], |X| = [0.052, 0.162]
    """
    head_verts = np.array([V[i] for i in range(len(V)) if vert_to_comp[i] == head_cid], dtype=np.float32)
    h_ymin, h_ymax = float(head_verts[:, 1].min()), float(head_verts[:, 1].max())
    h_height = h_ymax - h_ymin
    h_width = float(head_verts[:, 0].max() - head_verts[:, 0].min())
    h_zfront = float(head_verts[:, 2].max())

    # Exact 1:1 bounds matching original Tripo head: fracY [0.06 .. 0.56] (span = 0.50*h_height), half_w = 0.44*h_width
    half_w = h_width * 0.44
    y_bot = h_ymin + h_height * 0.06
    y_top = h_ymin + h_height * 0.56

    # Sample Head front Z at each grid vertex by nearest front-facing head vertices so patch hugs cheek curvature cleanly
    front_pts = head_verts[head_verts[:, 2] > (h_zfront - 0.12)]
    nx, ny = 8, 4
    grid_v = []
    grid_uv = []
    for j in range(ny + 1):
        vf = j / float(ny)  # 0 = bottom (fracY=0.06), 1 = top (fracY=0.56)
        y = y_bot + (y_top - y_bot) * vf
        for i in range(nx + 1):
            uf = i / float(nx)  # 0 = viewer-left (-X in OBJ), 1 = viewer-right (+X in OBJ)
            x = -half_w + (2.0 * half_w) * uf
            dist_xy = np.hypot(front_pts[:, 0] - x, front_pts[:, 1] - y)
            k = min(6, len(dist_xy))
            nearest = np.argpartition(dist_xy, k - 1)[:k]
            w = 1.0 / (dist_xy[nearest] + 0.015)
            z_surface = float(np.sum(front_pts[nearest, 2] * w) / np.sum(w))
            # Push +0.015m outward from skin surface so chin/lower cheek NEVER clips mouth, still cleanly behind bangs!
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
    img = Image.new("RGB", (16, 16), KOMATSU_PALETTE[0][1])
    px = img.load()
    for i, (_, rgb) in enumerate(KOMATSU_PALETTE):
        for y in range(16):
            px[i, y] = rgb
    img.save(out_path, "PNG", optimize=True)


def write_face_expression_sheet(out_path):
    """
    Generates a crisp 128x64 (4 columns x 2 rows, each 32x32 px) pixel-art expression atlas for Komatsu Midori!
    Calibrated 1:1 to original Tripo & concept art proportions:
      - HUGE square eyes: 10px wide (px=2..11 & 20..29), 17px tall (py=7..23 -> fracY 0.18..0.45!)
      - Bold 4px dark plum upper lash bar (py=7..10 -> fracY 0.39..0.45) + vivid 3-band crimson-rose iris (py=11..23)
      - Cute mouth positioned HIGHER (py=22..24, tucked snugly right between the lower inner eye corners!)
    """
    cell = 32
    img = Image.new("RGBA", (cell * 4, cell * 2), (0, 0, 0, 0))
    px = img.load()

    lash   = ( 62,  36,  42, 255)  # deep warm plum-brown upper lash bar
    iris_t = (148,  54,  76, 255)  # rich upper crimson-rose iris
    iris_m = (192,  76, 102, 255)  # mid ruby-rose iris
    iris_b = (228, 118, 140, 255)  # bright lower rose glow
    white  = (252, 246, 240, 255)  # sclera / highlight
    blush  = (238, 128, 138, 185)  # soft pixel cheek blush
    mouth  = ( 78,  46,  48, 255)  # crisp dark brown mouth line
    mouth_in = (218, 104, 116, 255)

    def put(cx, cy, x, y, col):
        if 0 <= x < cell and 0 <= y < cell:
            px[cx * cell + x, cy * cell + y] = col

    def rect(cx, cy, x0, y0, x1, y1, col):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                put(cx, cy, x, y, col)

    def draw_u_smile(cx, cy, y=25):
        # Delicate 1px cute u-smile restored to its natural lower cheek position (below the eyes!)
        put(cx, cy, 14, y, mouth)
        put(cx, cy, 17, y, mouth)
        rect(cx, cy, 15, y + 1, 16, y + 1, mouth)

    def draw_big_square_eye(cx, cy, ex0, top_y=7, height=17, sparkle=False, lid_extra=0):
        # Iconic 10x17 huge square chibi eye matching the reference & original Tripo 1:1!
        lash_h = 4 + lid_extra
        rect(cx, cy, ex0, top_y, ex0 + 9, top_y + lash_h - 1, lash)
        y_start = top_y + lash_h
        y_end = top_y + height - 1
        # Crisp white sclera background
        rect(cx, cy, ex0, y_start, ex0 + 9, y_end, white)
        # Huge crimson-rose iris (8px wide, slightly inner-aligned like concept art!)
        ix0 = ex0 + 2 if ex0 < 16 else ex0
        ix1 = ix0 + 7
        for y in range(y_start, y_end + 1):
            frac = (y - y_start) / max(1.0, (y_end - y_start))
            col = iris_t if frac < 0.36 else (iris_m if frac < 0.72 else iris_b)
            rect(cx, cy, ix0, y, ix1, y, col)
        if sparkle:
            rect(cx, cy, ix0 + 1, y_start + 1, ix0 + 2, y_start + 2, white)
            put(cx, cy, ix1 - 1, y_end - 1, white)

    # 0: Idle (0,0) - Iconic huge half-lidded square crimson eyes + delicate natural lower u smile
    draw_big_square_eye(0, 0, 2, top_y=7, height=16)
    draw_big_square_eye(0, 0, 20, top_y=7, height=16)
    draw_u_smile(0, 0, 25)

    # 1: Blink (1,0) - Bold wide horizontal closed eyes
    rect(1, 0, 2, 16, 11, 19, lash)
    rect(1, 0, 20, 16, 29, 19, lash)
    draw_u_smile(1, 0, 25)

    # 2: Happy / Victory (2,0) - Bold wide cheerful ^ ^ arcs + rosy blush + cute lower happy smile
    for bx in (2, 20):
        rect(2, 0, bx, 17, bx + 2, 19, lash)
        rect(2, 0, bx + 2, 14, bx + 7, 16, lash)
        rect(2, 0, bx + 7, 17, bx + 9, 19, lash)
    rect(2, 0, 2, 22, 7, 25, blush)
    rect(2, 0, 24, 22, 29, 25, blush)
    rect(2, 0, 14, 24, 17, 24, mouth)
    rect(2, 0, 14, 25, 17, 26, mouth_in)
    rect(2, 0, 15, 27, 16, 27, mouth)

    # 3: Battle / Determined (3,0) - Bold angled brows + sparkling fierce-cute big crimson eyes
    draw_big_square_eye(3, 0, 2, top_y=8, height=15, sparkle=True)
    draw_big_square_eye(3, 0, 20, top_y=8, height=15, sparkle=True)
    rect(3, 0, 2, 4, 7, 6, lash); rect(3, 0, 7, 6, 11, 8, lash)
    rect(3, 0, 24, 4, 29, 6, lash); rect(3, 0, 20, 6, 24, 8, lash)
    rect(3, 0, 14, 25, 17, 26, mouth)

    # 4: Surprised (0,1) - Extra tall sparkling wide eyes + cute lower o mouth
    draw_big_square_eye(0, 1, 2, top_y=6, height=17, sparkle=True)
    draw_big_square_eye(0, 1, 20, top_y=6, height=17, sparkle=True)
    rect(0, 1, 15, 24, 16, 24, mouth)
    put(0, 1, 14, 25, mouth); put(0, 1, 17, 25, mouth)
    rect(0, 1, 15, 25, 16, 26, mouth_in)
    rect(0, 1, 15, 27, 16, 27, mouth)

    # 5: Hurt / Hit (1,1) - Bold > < wincing eyes + wavy lower mouth
    rect(1, 1, 2, 11, 6, 13, lash); rect(1, 1, 6, 14, 11, 17, lash); rect(1, 1, 2, 18, 6, 20, lash)
    rect(1, 1, 25, 11, 29, 13, lash); rect(1, 1, 20, 14, 25, 17, lash); rect(1, 1, 25, 18, 29, 20, lash)
    put(1, 1, 13, 26, mouth); put(1, 1, 14, 25, mouth); put(1, 1, 15, 26, mouth)
    put(1, 1, 16, 25, mouth); put(1, 1, 17, 26, mouth); put(1, 1, 18, 25, mouth)

    # 6: Sleepy (2,1) - Heavy droopy lids over big eyes + tiny calm mouth
    draw_big_square_eye(2, 1, 2, top_y=7, height=16, lid_extra=4)
    draw_big_square_eye(2, 1, 20, top_y=7, height=16, lid_extra=4)
    rect(2, 1, 15, 26, 16, 26, mouth)

    # 7: Smug (3,1) - Confident half-lid sparkle + delicate :3 cat smile
    draw_big_square_eye(3, 1, 2, top_y=7, height=16, lid_extra=2, sparkle=True)
    draw_big_square_eye(3, 1, 20, top_y=7, height=16, lid_extra=2, sparkle=True)
    put(3, 1, 13, 25, mouth); put(3, 1, 14, 26, mouth); put(3, 1, 15, 25, mouth)
    put(3, 1, 16, 25, mouth); put(3, 1, 17, 26, mouth); put(3, 1, 18, 25, mouth)

    img.save(out_path, "PNG", optimize=True)


def compute_spherical_head_normals(v_arr):
    """SOP v2.3 Anime Spherical Normal Transfer for Part_Head.obj: smooth ellipsoid normals eliminating faceted cheek shadows."""
    core = v_arr[np.abs(v_arr[:, 0]) < 0.20]
    if len(core) < 12:
        core = v_arr
    ymin, ymax = float(core[:, 1].min()), float(core[:, 1].max())
    zmin, zmax = float(core[:, 2].min()), float(core[:, 2].max())
    cy = ymin + 0.42 * (ymax - ymin)
    cz = 0.5 * (zmin + zmax) - 0.10 * (zmax - zmin)
    center = np.array([0.0, cy, cz], dtype=np.float32)
    d = v_arr - center[None, :]
    d[:, 1] *= 0.72
    norms = np.linalg.norm(d, axis=1, keepdims=True)
    return np.where(norms > 1e-8, d / np.maximum(norms, 1e-8), np.array([0.0, 0.0, 1.0], dtype=np.float32))


def write_part_obj(out_path, verts_local, faces_local, face_pal_indices=None, custom_uvs=None, flat_normals=True, spherical_normals=False):
    """Writes a clean OBJ with spherical head normals (Part_Head), smooth normals (FacePlate), or crisp faceted normals."""
    v_arr = np.array(verts_local, dtype=np.float32)

    with open(out_path, "w", encoding="utf-8", newline="\n") as f:
        f.write(f"# Chu2uDungeon Articulated Palette Part (SOP v2.3): {os.path.basename(out_path)}\n")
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
            # Crisp faceted low-poly normals per face — preserves iconic blocky charm without smooth-shading mud!
            face_normals = []
            for fa in faces_local:
                p0, p1, p2 = v_arr[fa[0]], v_arr[fa[1]], v_arr[fa[2]]
                n = np.cross(p1 - p0, p2 - p0)
                nl = np.linalg.norm(n)
                n = (n / nl) if nl > 1e-8 else np.array([0.0, 1.0, 0.0], dtype=np.float32)
                face_normals.append(n)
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


def process_character(raw_obj, raw_tex, out_dir, target_height=1.18, head_scale_x=1.00, head_scale_y=1.20, head_scale_z=1.20, head_lift_y=0.022):
    os.makedirs(out_dir, exist_ok=True)
    V_raw, UV, faces, face_uvs = load_obj(raw_obj)
    tex = np.array(Image.open(raw_tex).convert("RGB"))
    V, scale = transform_raw_to_unity(V_raw, target_height)
    comps, vert_to_comp = find_connected_components(len(V), faces)
    part_of_comp, face_pal, island_info, head_cid = classify_islands_and_palettes(
        V, UV, faces, face_uvs, comps, vert_to_comp, tex
    )

    # Oblique-camera proportion calibration (compensates 34-deg downward foreshortening while preserving uniform 3D head volume!):
    # 1. Stretch tiny neck cylinder slightly upward so lifting HeadPivot never opens a collar gap.
    # 2. Scale Head/Hair/HeadAcc independently on X/Y/Z (default Y=1.20, Z=1.20 keeps Z/Y=1.006 plump 3D head thickness from Side & 3/4!)
    head_parts = {"Head", "Hair", "HeadAcc"}
    head_base_verts = [i for i in range(len(V)) if vert_to_comp[i] == head_cid]
    neck_base_y = float(V[head_base_verts, 1].min())
    head_center_x = float(V[head_base_verts, 0].mean())
    head_center_z = float(V[head_base_verts, 2].mean())

    for cid, info in island_info.items():
        part = part_of_comp[cid]
        if part in head_parts:
            for vi in info["verts"]:
                V[vi, 0] = head_center_x + (V[vi, 0] - head_center_x) * head_scale_x
                V[vi, 1] = neck_base_y + head_lift_y + (V[vi, 1] - neck_base_y) * head_scale_y
                V[vi, 2] = head_center_z + (V[vi, 2] - head_center_z) * head_scale_z
        elif part == "Torso" and info["ymin"] >= 0.49 and info["nverts"] < 60:
            # Extend neck cylinder top cleanly into the lifted head base (zero gap from any angle!)
            n_ymin = float(V[info["verts"], 1].min())
            for vi in info["verts"]:
                if V[vi, 1] > n_ymin + 0.015:
                    V[vi, 1] += head_lift_y + 0.015

    # Group faces by part
    part_faces = defaultdict(list)
    part_face_pals = defaultdict(list)
    for fi, fa in enumerate(faces):
        part = part_of_comp[vert_to_comp[fa[0]]]
        if part == "CULL":
            continue
        part_faces[part].append(fa)
        part_face_pals[part].append(int(face_pal[fi]))

    # Compute exact anatomical joint pivots in normalized meters (right-handed OBJ coords, +Z forward)
    def bounds_of(part_name):
        vset = sorted({vi for fa in part_faces[part_name] for vi in fa})
        pts = V[vset]
        return pts.min(axis=0), pts.max(axis=0), pts.mean(axis=0)

    t_min, t_max, t_avg = bounds_of("Torso")
    h_min, h_max, h_avg = bounds_of("Head")
    al_min, al_max, _ = bounds_of("ArmL")
    ar_min, ar_max, _ = bounds_of("ArmR")
    ll_min, ll_max, ll_avg = bounds_of("LegL")
    lr_min, lr_max, lr_avg = bounds_of("LegR")

    # Anatomical joint positions (right-handed OBJ coords; Unity importer negates X!)
    pivots = {
        "Torso":   [0.0, float(t_min[1] + 0.04), 0.0],
        "Head":    [0.0, float(h_min[1]), 0.0],
        "Hair":    [0.0, float(h_min[1]), 0.0],
        "HeadAcc": [0.0, float(h_min[1]), 0.0],
        "FacePlate": [0.0, float(h_min[1]), 0.0],
        # Shoulder sockets: inner-top of each stick arm!
        "ArmL":    [float(al_min[0] + 0.01), float(al_max[1] - 0.015), float(0.5 * (al_min[2] + al_max[2]))],
        "ArmR":    [float(ar_max[0] - 0.01), float(ar_max[1] - 0.015), float(0.5 * (ar_min[2] + ar_max[2]))],
        # Hip sockets: top center of each stick leg!
        "LegL":    [float(ll_avg[0]), float(ll_max[1] - 0.01), float(ll_avg[2] * 0.35)],
        "LegR":    [float(lr_avg[0]), float(lr_max[1] - 0.01), float(lr_avg[2] * 0.35)],
    }

    manifest = {
        "character": "KomatsuMidori",
        "height_meters": round(float(V[:, 1].max() - V[:, 1].min()), 4),
        "pivots_obj_rh": {k: [round(x, 5) for x in v] for k, v in pivots.items()},
        # Unity left-handed coordinates (OBJ X negated by Unity importer!)
        "pivots_unity_lh": {k: [round(-v[0], 5), round(v[1], 5), round(v[2], 5)] for k, v in pivots.items()},
        "parts": {},
    }

    for part_name in ["Torso", "Head", "Hair", "HeadAcc", "ArmL", "ArmR", "LegL", "LegR"]:
        flist = part_faces[part_name]
        plist = part_face_pals[part_name]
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
        obj_file = os.path.join(out_dir, f"Part_{part_name}.obj")
        use_sph = (part_name == "Head")
        write_part_obj(obj_file, local_verts, local_faces, face_pal_indices=plist, flat_normals=(not use_sph), spherical_normals=use_sph)
        manifest["parts"][part_name] = {
            "file": f"Part_{part_name}.obj",
            "verts": len(local_verts),
            "polys": len(local_faces),
            "tris": sum(len(fa) - 2 for fa in local_faces),
        }

    # Build conformal FacePlate!
    fp_verts, fp_uvs, fp_faces = build_conformal_faceplate(V, faces, head_cid, vert_to_comp, np.array(pivots["FacePlate"], dtype=np.float32))
    write_part_obj(os.path.join(out_dir, "Part_FacePlate.obj"), fp_verts, fp_faces, custom_uvs=fp_uvs, flat_normals=False)
    manifest["parts"]["FacePlate"] = {
        "file": "Part_FacePlate.obj",
        "verts": len(fp_verts),
        "polys": len(fp_faces),
        "tris": len(fp_faces) * 2,
    }

    pal_path = os.path.join(out_dir, "Tex_KomatsuMidori_Palette.png")
    face_path = os.path.join(out_dir, "Tex_Face_KomatsuMidori_Sheet.png")
    write_palette_png(pal_path)
    write_face_expression_sheet(face_path)

    manifest_path = os.path.join(out_dir, "rig_manifest.json")
    with open(manifest_path, "w", encoding="utf-8") as mf:
        json.dump(manifest, mf, indent=2)

    print(f"PROCESSED_OK -> {out_dir}")
    print(f"Palette PNG: {os.path.getsize(pal_path)} bytes | Face Sheet PNG: {os.path.getsize(face_path)} bytes")
    total_tris = sum(p["tris"] for p in manifest["parts"].values())
    print(f"Total parts: {len(manifest['parts'])}, Total tris: {total_tris}")
    for k, info in manifest["parts"].items():
        print(f"  {k:10s}: verts={info['verts']:4d}, tris={info['tris']:4d}, pivot_unity={manifest['pivots_unity_lh'][k]}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--obj", required=True)
    parser.add_argument("--tex", required=True)
    parser.add_argument("--out", required=True)
    parser.add_argument("--height", type=float, default=1.18)
    parser.add_argument("--head-scale-x", type=float, default=1.00)
    parser.add_argument("--head-scale-y", type=float, default=1.20)
    parser.add_argument("--head-scale-z", type=float, default=1.20)
    parser.add_argument("--head-lift", type=float, default=0.022)
    args = parser.parse_args()
    process_character(args.obj, args.tex, args.out, args.height, args.head_scale_x, args.head_scale_y, args.head_scale_z, args.head_lift)
