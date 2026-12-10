#!/usr/bin/env python3
"""
Tripo Smart Mesh P2 -> Articulated Palette-UV Chibi Pipeline for Chu2u (羽啾).

Strictly follows Chu2uDungeon SOP v2.4 golden visual & technical constants:
  1. Normalized (+Z forward, Y=0 ground, X anatomically centered on spine, Hair Top = 1.18m)
     articulated rigid part OBJs (default head_scale = 1.00, ZERO blind 1.20x stretch!):
       Part_Torso.obj     (off-shoulder white T-shirt + sky-blue sleeve stripes + lime-green cat chest graphic
                           + dark chest accents + lime inner hem lining + white ruffled shorts + neck + pink-blue cat choker + collar pin)
       Part_Head.obj      (clean skin-only skull + ears + hidden inner skull cap, ZERO baked eyes/mouth,
                           MANDATORY Spherical Normal Transfer for artifact-free NPR cheek lighting!)
       Part_Hair.obj      (fluffy silver-white short bob + dual straight low twin-tails with 3-band lime gradient tips, _StencilRef=4)
       Part_HeadAcc.obj   (center ahoge + right yellow-star antenna + left lime-bud antenna + left bangs green cloud clip & dark bars
                           + right green & left blue simplified cosmic cat twin-tail ties)
       Part_FacePlate.obj (smooth conformal front surface +0.015m outward, rectilinear [0..1]x[0..1] UV)
       Part_ArmL.obj      (wire-stick arm + light-blue star bracelet + oversized round warm-ivory blob hand)
       Part_ArmR.obj      (wire-stick arm + wide blue-purple ribbed wristband + oversized round warm-ivory blob hand)
       Part_LegL.obj / Part_LegR.obj (wire-stick over-the-knee caramel-orange socks with crisp double white stripes + shoeless rounded orange sock feet)
       Part_Tail.obj      (independent articulated blue-purple electric cord + lime-green 2-prong plug pivoted at tail root!)
  2. Crisp 16x16 pure-color Palette Atlas PNG (Tex_Chu2u_Palette.png, FilterMode.Point, 0 UV bleed).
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

# Curated 16-color pure palette for Chu2u (cool silver-lavender hair cleanly separates from crisp white T-shirt!)
CHU2U_PALETTE = [
    ("SkinIvory",     (252, 224, 210)),  # 0  face skull, ears, neck, bare left shoulder, stick arms, blob hands, tiny thigh peek
    ("HairSilver",    (216, 222, 240)),  # 1  cool silver-lavender bob hair & upper twin-tails (NOT blinding white -> pops vs T-shirt!)
    ("HairLimeMid",   (204, 218, 168)),  # 2  soft creamy sage-lime mid twin-tail transition
    ("HairLimeTip",   (176, 204, 114)),  # 3  harmonized soft matcha-lime (#D4DA7B family) twin-tail tips (zero neon glare!)
    ("TshirtWhite",   (248, 250, 254)),  # 4  crisp off-shoulder white T-shirt & sock stripes
    ("ShortsCream",   (222, 228, 244)),  # 5  cool-shaded ruffled bloomer shorts (clean separation below T-shirt hem)
    ("CatGreen",      (138, 198, 126)),  # 6  harmonized soft pastel sage-mint (cat tie, clip, bud, chest cat, hem lining, plug)
    ("CatBlue",       ( 98, 178, 246)),  # 7  blue cat tie, collar tag, collar clip, sleeve stripes, star bracelet
    ("AntennaBlue",   ( 84, 114, 226)),  # 8  royal blue-purple antenna bases, wide right ribbed wristband
    ("StarYellow",    (254, 226,  82)),  # 9  right antenna yellow 5-pointed star
    ("CollarPink",    (246, 168, 200)),  # 10 pink cat choker strap
    ("WirePurple",    (132, 136, 226)),  # 11 thickened bold blue-purple electric cord tail
    ("SockCaramel",   (224, 144,  74)),  # 12 over-the-knee caramel-orange socks & plump shoeless sock feet
    ("SockShade",     (184, 108,  46)),  # 13 warm deeper caramel sock foot underside shading (pure shoeless socks!)
    ("CharcoalInk",   ( 44,  48,  62)),  # 14 bangs clip dark pins, thigh garter straps, restrained chest dark accents
    ("ProngSilver",   (176, 186, 206)),  # 15 metallic silver-slate 2-prong plug tips
]


def load_rgb_image(path):
    if HAS_PIL:
        return np.array(Image.open(path).convert("RGB"))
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
    Pure +90 deg Y rotation (det = +1) from Tripo raw (+X front, +Y up, +Z char-right)
    to right-handed OBJ (+Z front, +Y up, +X char-left / viewer-right; Unity negates X on import).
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


def build_face_adjacency(faces):
    edge_to_faces = defaultdict(list)
    for fi, fa in enumerate(faces):
        n = len(fa)
        for i in range(n):
            a, b = fa[i], fa[(i + 1) % n]
            e = (a, b) if a < b else (b, a)
            edge_to_faces[e].append(fi)
    adj = defaultdict(list)
    for flist in edge_to_faces.values():
        if len(flist) == 2:
            a, b = flist
            adj[a].append(b)
            adj[b].append(a)
    return adj


def classify_chu2u_faces(V, UV, faces, face_uvs, comps, vert_to_comp, tex):
    """
    Classifies every face of Chu2u's Tripo Smart Mesh P2 output into articulated parts
    and assigns crisp bleed-free 16-color palette indices.
    """
    comp_face_ids = defaultdict(list)
    for fi, fa in enumerate(faces):
        comp_face_ids[vert_to_comp[fa[0]]].append(fi)

    face_adj = build_face_adjacency(faces)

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
            "ymin": float(pts[:, 1].min()),
            "ymax": float(pts[:, 1].max()),
            "yc": float(pts[:, 1].mean()),
            "xmin": float(pts[:, 0].min()),
            "xmax": float(pts[:, 0].max()),
            "xc": float(pts[:, 0].mean()),
            "zmin": float(pts[:, 2].min()),
            "zmax": float(pts[:, 2].max()),
            "zc": float(pts[:, 2].mean()),
            "rgb": med_rgb,
            "p90": p90_rgb,
            "nverts": len(verts_idx),
        }

    face_part = {}
    face_pal = np.zeros(len(faces), dtype=np.int32)
    front_face_ids = []

    for cid, info in island_info.items():
        ymin, ymax, yc = info["ymin"], info["ymax"], info["yc"]
        xmin, xmax, xc = info["xmin"], info["xmax"], info["xc"]
        zmin, zmax, zc = info["zmin"], info["zmax"], info["zc"]
        r, g, b = [float(x) for x in info["rgb"]]
        n = info["nverts"]
        fids = info["fids"]

        # 1. C00: Combined Hair Bob + Face Skull -> cleanly split Head vs Hair!
        if cid == 0 and ymax >= 1.10:
            is_head = {}
            for fi in fids:
                fa = faces[fi]
                fc = V[fa].mean(axis=0)
                fr, fg, fb = [int(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
                # Compute face normal Y to catch shadowed chin underside
                fn = np.cross(V[fa[1]] - V[fa[0]], V[fa[2]] - V[fa[0]])
                fn_l = float(np.linalg.norm(fn))
                fn_y = float(fn[1] / fn_l) if fn_l > 1e-8 else 0.0

                # Strict front-face spatial envelope (excludes bangs overhanging Z > 0.267 and outer hair locks |X| > 0.192)
                in_face_box = (abs(fc[0]) <= 0.192 and 0.675 <= fc[1] <= 0.992 and 0.060 <= fc[2] <= 0.267)
                is_warm_skin = ((fr - fb) >= 9 and fr >= 175)
                is_baked_eye = (fc[2] >= 0.215 and abs(fc[0]) <= 0.175 and 0.745 <= fc[1] <= 0.965 and
                                ((fb - fr) >= 14 and fr < 195 or (fr < 135 and fg < 135 and fb < 170)))
                is_sclera = (fc[2] >= 0.220 and abs(fc[0]) <= 0.165 and 0.785 <= fc[1] <= 0.925 and fr > 215 and fg > 215 and fb > 215)
                is_chin_under = (abs(fc[0]) <= 0.165 and fc[1] <= 0.745 and fc[2] >= 0.055 and fn_y < -0.25)

                is_head[fi] = bool(in_face_box and (is_warm_skin or is_baked_eye or is_sclera or is_chin_under))

            # 2-pass majority smoothing strictly within C00 to eliminate stray boundary triangles
            for _ in range(2):
                updates = {}
                for fi in fids:
                    nbs = [nb for nb in face_adj[fi] if nb in is_head]
                    if len(nbs) >= 2:
                        h_cnt = sum(1 for nb in nbs if is_head[nb])
                        if is_head[fi] and h_cnt == 0:
                            updates[fi] = False
                        elif (not is_head[fi]) and h_cnt >= max(2, len(nbs) - 1):
                            fc = V[faces[fi]].mean(axis=0)
                            if fc[2] <= 0.267 and abs(fc[0]) <= 0.192 and fc[1] <= 0.985:
                                updates[fi] = True
                is_head.update(updates)

            for fi in fids:
                if is_head[fi]:
                    face_part[fi] = "Head"
                    face_pal[fi] = 0  # Clean uniform SkinIvory (FacePlate owns 100% of eyes & mouth!)
                    front_face_ids.append(fi)
                else:
                    face_part[fi] = "Hair"
                    face_pal[fi] = 1  # Crisp HairSilver

        # 2. Ears (C16/C17): Y in [0.74..0.90], |X| in [0.14..0.24], warm skin
        elif 0.74 <= ymin and ymax <= 0.92 and 0.14 <= abs(xc) <= 0.24 and (r - b) > 12 and r > 190:
            for fi in fids:
                face_part[fi] = "Head"
                face_pal[fi] = 0

        # 3. Dual Low Twin-Tails (C07/C08): split into independent articulated parts TwinTailL / TwinTailR for PixelSpringBone physics!
        elif abs(xc) >= 0.18 and ymin <= 0.38 and ymax >= 0.62 and zc < -0.05 and n >= 80:
            tt_part = "TwinTailL" if xc > 0.0 else "TwinTailR"
            tt_ymin, tt_ymax = ymin, ymax
            tt_h = max(1e-5, tt_ymax - tt_ymin)
            for fi in fids:
                face_part[fi] = tt_part
                fy = float(V[faces[fi], 1].mean())
                t = (fy - tt_ymin) / tt_h
                if t < 0.28:
                    face_pal[fi] = 3  # HairLimeTip (harmonized soft yellow-green tip)
                elif t < 0.44:
                    face_pal[fi] = 2  # HairLimeMid (soft transition)
                else:
                    face_pal[fi] = 1  # HairSilver

        # 4. Top Head Accessories (Antennas, Ahoge, Bangs Clip & Dark Bars, Cosmic Cat Twin-Tail Ties)
        elif ymin >= 0.95 or (0.64 <= ymin and ymax <= 0.78 and abs(xc) >= 0.15 and zc < -0.03):
            for fi in fids:
                face_part[fi] = "HeadAcc"
                fr, fg, fb = [int(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
                fc = V[faces[fi]].mean(axis=0)
                # Center Ahoge (C21: |X| < 0.08, Y > 1.12)
                if abs(xc) < 0.08 and ymin >= 1.10:
                    face_pal[fi] = 1  # HairSilver
                # Right Antenna Yellow Star (C23: X < -0.14, Y > 1.14, warm yellow)
                elif xc < -0.14 and ymin >= 1.14 and r > 180 and g > 140 and b < 90:
                    face_pal[fi] = 9  # StarYellow
                # Right Antenna Base + Stem (C13: X < -0.11, Y > 1.08)
                elif xc < -0.11 and ymin >= 1.08:
                    face_pal[fi] = 6 if (fg > fb + 10 or fc[1] > 1.155) else 8  # Green stem vs AntennaBlue base
                # Left Antenna Base + Stem + Teardrop Bud (C04: X > +0.11, Y > 1.08)
                elif xc > 0.11 and ymin >= 1.08:
                    face_pal[fi] = 8 if (fc[1] < 1.168 and fb > fg + 5) else 6  # AntennaBlue base vs CatGreen stem/bud
                # Bangs Clip Dark Bar Pins (C30/C31: Z > 0.18, small dark bars) - check BEFORE green cloud!
                elif zc > 0.18 and n <= 20:
                    face_pal[fi] = 14  # CharcoalInk
                # Bangs Green Cloud Clip (C10: Z > 0.20, green)
                elif zc > 0.20 and g > r + 15:
                    face_pal[fi] = 6  # CatGreen
                # Right Green Cosmic Cat Tie (C14: X < -0.15, Y ~ 0.67..0.75)
                elif xc < -0.15:
                    face_pal[fi] = 6  # CatGreen
                # Left Blue Cosmic Cat Tie (C15: X > +0.15, Y ~ 0.67..0.75)
                else:
                    face_pal[fi] = 7  # CatBlue

        # 5. Electric Cord Tail + Green Plug + 4 Metal Prongs (C06, C25..C28: Zc < -0.05, Y in [0.12..0.50])
        elif zc < -0.05 and ymin >= 0.12 and ymax <= 0.50:
            for fi in fids:
                face_part[fi] = "Tail"
                if n <= 20:  # Plug prongs (C25..C28)
                    face_pal[fi] = 15  # ProngSilver
                else:
                    fr, fg, fb = [int(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
                    fc = V[faces[fi]].mean(axis=0)
                    # Green plug housing at outer-lower end (X > 0.138, Y < 0.235) vs purple electric cord
                    if (fg > fb + 8) or (fc[0] > 0.140 and fc[1] < 0.228):
                        face_pal[fi] = 6  # CatGreen plug body
                    else:
                        face_pal[fi] = 11  # WirePurple cord

        # 6. Legs: Shoeless Chunky Orange Sock Feet (C02/C03) & Over-the-Knee Wire-Stick Legs (C18/C20)
        elif ymax <= 0.40 and abs(xc) <= 0.15 and zc > -0.05:
            leg_part = "LegL" if xc > 0.0 else "LegR"
            for fi in fids:
                face_part[fi] = leg_part
                fc = V[faces[fi]].mean(axis=0)
                if ymin < 0.04:  # Shoeless rounded caramel-orange sock foot (C02/C03)
                    face_pal[fi] = 13 if fc[1] < 0.022 else 12  # Warm deeper caramel sole underside vs SockCaramel upper
                else:  # Wire-stick upper thigh above tall caramel-orange sock column (Y > 0.212m is bare SkinIvory + black garter!)
                    face_pal[fi] = 0 if fc[1] > 0.205 else 12

        # 7. Arms: Wire-Stick Arms (C12/C19), Oversized Round Hands (C05/C09), Wristband (in C05), Star Bracelet Beads (C32..C39)
        elif abs(xc) >= 0.14 and 0.34 <= ymin and ymax <= 0.60 and zc > -0.04:
            arm_part = "ArmL" if xc > 0.0 else "ArmR"
            for fi in fids:
                face_part[fi] = arm_part
                if n <= 20 and xc > 0.14:  # Light-blue star bracelet beads on Left Arm (C32..C39)
                    face_pal[fi] = 7  # CatBlue
                elif arm_part == "ArmR" and n >= 80:  # Right Blob Hand + Wide Blue-Purple Ribbed Wristband (C05)
                    fr, fg, fb = [int(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
                    fc = V[faces[fi]].mean(axis=0)
                    if (fb > fr + 12) or (fc[1] > 0.440 and fc[0] > -0.215):
                        face_pal[fi] = 8  # AntennaBlue wide ribbed wristband
                    else:
                        face_pal[fi] = 0  # SkinIvory oversized round blob hand
                else:
                    face_pal[fi] = 0  # SkinIvory wire-stick arm or left blob hand

        # 8. Torso: Main Off-Shoulder T-Shirt + Ruffled Shorts (C01), Neck & Pink Choker (C11), Blue Cat Tag (C22/C24), Collar Clip (C29)
        else:
            for fi in fids:
                face_part[fi] = "Torso"
                fc = V[faces[fi]].mean(axis=0)
                fr, fg, fb = [int(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]

                if cid != 1:
                    if ymin >= 0.64 and abs(xc) < 0.045 and n >= 50:  # Clean slender SkinIvory neck stem (NO bulky choker!)
                        face_pal[fi] = 0  # SkinIvory
                    else:
                        face_pal[fi] = 4
                else:
                    # Main Torso C01: keep chest & sleeves crisp TshirtWhite (conformal patches draw sharp cat graphic + sleeve stripes!),
                    # while preserving bare off-shoulder left shoulder skin, lime side-slit inner hem lining, and ruffled cream shorts!
                    if (fr - fb) >= 12 and fr >= 180 and fc[1] >= 0.560:
                        face_pal[fi] = 0  # SkinIvory bare off-shoulder left shoulder / upper neck
                    elif (fg - fr) >= 12 and (fg - fb) >= 12 and fc[1] < 0.445:
                        face_pal[fi] = 6  # CatGreen lime inner hem lining (side slits & back lower hem ONLY!)
                    elif fc[1] < 0.388:
                        face_pal[fi] = 5  # ShortsCream (ruffled bloomer shorts cleanly separated from T-shirt white!)
                    else:
                        face_pal[fi] = 4  # TshirtWhite

    return face_part, face_pal, island_info, front_face_ids


def append_hidden_inner_skull_dome(local_verts, local_faces, local_pals, head_pivot, face_world_pts):
    """
    Appends a 100% hidden inner skull ellipsoid buried strictly INSIDE Part_Hair so that:
      1. Zero seam or gap appears behind the bangs/hair from any oblique camera angle;
      2. Part_Head has a full canonical 0.43x0.43x0.43m skull (D/W ~ 1.00) for audit & Spherical Normal Transfer.
    """
    cx = 0.0
    ymin = float(face_world_pts[:, 1].min())
    cy = ymin + 0.215
    cz = 0.030  # Buried safely inside Hair Z=[-0.31..+0.31] with front face at +0.255!
    rx, ry, rz = 0.214, 0.215, 0.214  # Total W=0.428, H=0.430, D=0.428 (strictly inside Hair 0.675x0.510x0.628!)

    n_lat, n_lon = 8, 12
    base = len(local_verts)
    for j in range(n_lat + 1):
        phi = -0.5 * math.pi + math.pi * (j / float(n_lat))
        cphi, sphi = math.cos(phi), math.sin(phi)
        for i in range(n_lon):
            theta = 2.0 * math.pi * (i / float(n_lon))
            wx = cx + rx * cphi * math.sin(theta)
            wy = cy + ry * sphi
            wz = cz + rz * cphi * math.cos(theta)
            # Keep front hemisphere slightly recessed behind real Tripo face surface so zero Z-fighting!
            if wz > 0.185:
                wz = 0.185 + (wz - 0.185) * 0.45
            local_verts.append([wx - head_pivot[0], wy - head_pivot[1], wz - head_pivot[2]])

    for j in range(n_lat):
        for i in range(n_lon):
            ni = (i + 1) % n_lon
            a = base + j * n_lon + i
            b = base + j * n_lon + ni
            c = base + (j + 1) * n_lon + ni
            d = base + (j + 1) * n_lon + i
            local_faces.append([a, b, c, d])
            local_pals.append(0)  # SkinIvory


def append_conformal_torso_details(local_verts, local_faces, local_pals, torso_pivot, c01_world_pts):
    """
    SOP v2.4 Rule B: Adds crisp, flush (+0.008m) low-poly 3D details hugging Chu2u's white T-shirt:
      1. Clean tender-green alien-cat head silhouette + 2 small dark-charcoal geometric block accents on front chest;
      2. Crisp 360-deg sky-blue horizontal cuff stripe bands around both short sleeves!
    """
    front_pts = c01_world_pts[c01_world_pts[:, 2] > 0.05]

    def project_front(wx, wy, offset=0.009):
        d = np.hypot(front_pts[:, 0] - wx, front_pts[:, 1] - wy)
        k = min(4, len(d))
        idx = np.argpartition(d, k - 1)[:k]
        z = float(np.max(front_pts[idx, 2])) + offset
        return np.array([wx, wy, z], dtype=np.float32)

    def add_front_poly(pts_xy, pal_idx, offset=0.009):
        pts_w = [project_front(wx, wy, offset) for wx, wy in pts_xy]
        # Ensure outward +Z normal winding (right-handed OBJ: cross(p1-p0, p2-p0).z > 0)
        n_test = np.cross(pts_w[1] - pts_w[0], pts_w[2] - pts_w[0])
        if n_test[2] < 0:
            pts_w = list(reversed(pts_w))
        base = len(local_verts)
        for pw in pts_w:
            local_verts.append((pw - torso_pivot).tolist())
        n = len(pts_w)
        if n == 4:
            local_faces.append([base, base + 1, base + 2, base + 3])
            local_pals.append(pal_idx)
        else:
            for i in range(1, n - 1):
                local_faces.append([base, base + i, base + i + 1])
                local_pals.append(pal_idx)

    # 1. Clean alien-cat head silhouette on front chest (centered slightly viewer-left, Y ~ 0.45..0.54)
    cx, cy = -0.004, 0.494
    cat_body = [
        (cx - 0.048, cy - 0.022),
        (cx - 0.024, cy - 0.036),
        (cx + 0.024, cy - 0.036),
        (cx + 0.048, cy - 0.022),
        (cx + 0.050, cy + 0.018),
        (cx + 0.026, cy + 0.034),
        (cx - 0.026, cy + 0.034),
        (cx - 0.050, cy + 0.018),
    ]
    add_front_poly(cat_body, 6, offset=0.009)
    # Two cute low-poly cat ears
    add_front_poly([(cx - 0.048, cy + 0.014), (cx - 0.016, cy + 0.028), (cx - 0.040, cy + 0.058)], 6, offset=0.009)
    add_front_poly([(cx + 0.016, cy + 0.028), (cx + 0.048, cy + 0.014), (cx + 0.040, cy + 0.058)], 6, offset=0.009)

    # 2. Restrained dark-charcoal geometric accent marks (upper-right of alien cat, matching Stage 0!)
    add_front_poly([(cx + 0.042, cy + 0.044), (cx + 0.054, cy + 0.040), (cx + 0.062, cy + 0.066), (cx + 0.050, cy + 0.070)], 14, offset=0.0105)
    add_front_poly([(cx + 0.062, cy + 0.026), (cx + 0.078, cy + 0.030), (cx + 0.075, cy + 0.042), (cx + 0.059, cy + 0.038)], 14, offset=0.0105)
    # Note: Floating sky-blue sleeve rings intentionally removed (keeps short sleeves spotless with zero floating debris!).


def append_sock_stripes(local_verts, local_faces, local_pals, leg_pivot, leg_stick_world_pts):
    """
    Appends crisp 360-deg dark-charcoal thigh garter strap right below white shorts hem (authentic official Chu2u detail!)
    on the bare-skin upper wire-stick thigh (double white sock stripes live directly on the tall sock column below!).
    """
    cx = float(leg_stick_world_pts[:, 0].mean())
    cz = float(leg_stick_world_pts[:, 2].mean())
    r_est = float(np.percentile(np.hypot(leg_stick_world_pts[:, 0] - cx, leg_stick_world_pts[:, 2] - cz), 85))
    rad = r_est + 0.0022
    sides = 10
    bands = [
        (0.276, 0.291, 14),  # CharcoalInk official thigh garter ring on bare ivory thigh below white shorts!
    ]
    for y0, y1, pal_idx in bands:
        base = len(local_verts)
        for yy in (y0, y1):
            for i in range(sides):
                ang = 2.0 * math.pi * (i / float(sides))
                wx = cx + rad * math.sin(ang)
                wz = cz + rad * math.cos(ang)
                local_verts.append([wx - leg_pivot[0], yy - leg_pivot[1], wz - leg_pivot[2]])
        for i in range(sides):
            ni = (i + 1) % sides
            a = base + i
            b = base + ni
            c = base + sides + ni
            d = base + sides + i
            local_faces.append([a, b, c, d])
            local_pals.append(pal_idx)


def append_shoeless_sock_column_foot(local_verts, local_faces, local_pals, leg_pivot, cx, cz):
    """
    SOP v3.0 Option-A Plush Chibi Over-the-Knee Sock Column + Soft Rounded Extruded Sock Toe:
      1. Balanced A-line plush caramel-orange OTK sock column (Y = 0.000 .. 0.216m):
           - Top cuff (double white stripes): W = 0.116..0.120m (6.2 px @ 53 px/m)
           - Mid calf:                        W = 0.124m        (6.6 px @ 53 px/m)
           - Ankle & plump soft foot base:    W = 0.140m        (7.4 px @ 53 px/m)
      2. Soft rounded forward-extruded shoeless sock toe (D = 0.230m, subtle SockShade floor underside, ZERO shoe sole!).
      Harmonizes ground anchor weight with booted cast (8.2..8.9 px) while preserving airy shoeless sock identity!
    """
    def add_oriented_face(idxs, pal_idx, ref_pt):
        pts = [np.array(local_verts[k], dtype=np.float32) for k in idxs]
        fc = np.mean(pts, axis=0)
        n = np.cross(pts[1] - pts[0], pts[2] - pts[0])
        if float(np.dot(n, fc - ref_pt)) < 0.0:
            idxs = list(reversed(idxs))
        local_faces.append(idxs)
        local_pals.append(pal_idx)

    # --- Part A: Plump 12-sided A-line plush sock column (Y = 0.000 .. 0.216m) ---
    # Each ring: (y, rx, rz, pal_below_to_this_ring)
    rings = [
        (0.000, 0.066, 0.069, 13),  # ground contact ring (W=0.132m)
        (0.015, 0.070, 0.072, 13),  # SockShade soft floor shadow (W=0.140m = 7.4 px)
        (0.068, 0.066, 0.068, 12),  # SockCaramel plump ankle (W=0.132m)
        (0.124, 0.062, 0.063, 12),  # SockCaramel mid calf (W=0.124m = 6.6 px)
        (0.164, 0.058, 0.059, 12),  # SockCaramel below stripe 1 (W=0.116m)
        (0.177, 0.060, 0.0605, 4),  # TshirtWhite crisp OTK stripe 1!
        (0.187, 0.058, 0.059, 12),  # SockCaramel gap
        (0.200, 0.060, 0.0605, 4),  # TshirtWhite crisp OTK stripe 2!
        (0.216, 0.057, 0.058, 12),  # SockCaramel top cuff rim!
    ]
    sides = 12
    col_ring_bases = []
    for y, rx, rz, _ in rings:
        b = len(local_verts)
        col_ring_bases.append(b)
        for i in range(sides):
            ang = 2.0 * math.pi * (i / float(sides))
            wx = cx + rx * math.sin(ang)
            wz = cz + rz * math.cos(ang)
            local_verts.append([wx - leg_pivot[0], y - leg_pivot[1], wz - leg_pivot[2]])

    for r_idx in range(len(rings) - 1):
        b0 = col_ring_bases[r_idx]
        b1 = col_ring_bases[r_idx + 1]
        ymid = 0.5 * (rings[r_idx][0] + rings[r_idx + 1][0])
        pal = rings[r_idx + 1][3]
        ref = np.array([cx - leg_pivot[0], ymid - leg_pivot[1], cz - leg_pivot[2]], dtype=np.float32)
        for i in range(sides):
            ni = (i + 1) % sides
            add_oriented_face([b0 + i, b0 + ni, b1 + ni, b1 + i], pal, ref)

    # Bottom cap (Y = 0.000) & top cuff cap (Y = 0.216) -> 100% watertight!
    bot_ctr_idx = len(local_verts)
    local_verts.append([cx - leg_pivot[0], 0.0 - leg_pivot[1], cz - leg_pivot[2]])
    top_ctr_idx = len(local_verts)
    local_verts.append([cx - leg_pivot[0], 0.216 - leg_pivot[1], cz - leg_pivot[2]])
    ref_bot = np.array([cx - leg_pivot[0], 0.06 - leg_pivot[1], cz - leg_pivot[2]], dtype=np.float32)
    ref_top = np.array([cx - leg_pivot[0], 0.16 - leg_pivot[1], cz - leg_pivot[2]], dtype=np.float32)
    for i in range(sides):
        ni = (i + 1) % sides
        add_oriented_face([bot_ctr_idx, col_ring_bases[0] + ni, col_ring_bases[0] + i], 13, ref_bot)
        add_oriented_face([top_ctr_idx, col_ring_bases[-1] + i, col_ring_bases[-1] + ni], 12, ref_top)

    # --- Part B: Plush rounded forward-extruded shoeless sock toe (+Z extrusion, W=0.140m, D=0.230m!) ---
    arch_uv = [
        (-0.88, 0.00),  # 0 bottom-left
        ( 0.88, 0.00),  # 1 bottom-right
        ( 1.00, 0.30),  # 2 lower-right side
        ( 0.82, 0.80),  # 3 upper-right instep
        ( 0.35, 1.00),  # 4 top-right ridge
        (-0.35, 1.00),  # 5 top-left ridge
        (-0.82, 0.80),  # 6 upper-left instep
        (-1.00, 0.30),  # 7 lower-left side
    ]
    n_arch = len(arch_uv)
    toe_slices = [
        (cz + 0.015, 0.066, 0.076),  # tucked seamlessly inside plump ankle
        (cz + 0.072, 0.070, 0.068),  # plump instep emerging forward (W=0.140m)
        (cz + 0.120, 0.064, 0.055),  # rounded forefoot
        (cz + 0.148, 0.048, 0.038),  # soft rounded sock toe front
    ]
    toe_ring_bases = []
    for z_pos, hw, ht in toe_slices:
        b = len(local_verts)
        toe_ring_bases.append(b)
        for u, v in arch_uv:
            wx = cx + u * hw
            wy = v * ht
            local_verts.append([wx - leg_pivot[0], wy - leg_pivot[1], z_pos - leg_pivot[2]])

    for s_idx in range(len(toe_slices) - 1):
        b0 = toe_ring_bases[s_idx]
        b1 = toe_ring_bases[s_idx + 1]
        zmid = 0.5 * (toe_slices[s_idx][0] + toe_slices[s_idx + 1][0])
        hmid = 0.25 * (toe_slices[s_idx][2] + toe_slices[s_idx + 1][2])
        ref = np.array([cx - leg_pivot[0], hmid - leg_pivot[1], zmid - leg_pivot[2]], dtype=np.float32)
        for i in range(n_arch):
            ni = (i + 1) % n_arch
            pal = 13 if i == 0 else 12
            add_oriented_face([b0 + i, b0 + ni, b1 + ni, b1 + i], pal, ref)

    # Rounded front sock toe apex cap (cz + 0.158, y = 0.018)
    tip_idx = len(local_verts)
    local_verts.append([cx - leg_pivot[0], 0.018 - leg_pivot[1], (cz + 0.158) - leg_pivot[2]])
    ref_tip = np.array([cx - leg_pivot[0], 0.018 - leg_pivot[1], (cz + 0.115) - leg_pivot[2]], dtype=np.float32)
    for i in range(n_arch):
        ni = (i + 1) % n_arch
        pal = 13 if i == 0 else 12
        add_oriented_face([tip_idx, toe_ring_bases[-1] + i, toe_ring_bases[-1] + ni], pal, ref_tip)


def build_conformal_faceplate(V, front_face_verts_idx, head_pivot):
    """
    Builds a smooth 8x4 conformal FacePlate (+0.015m outward from Chu2u's front face surface)
    LOCKED 1:1 to Komatsu Midori's golden eye size, vertical height above chin & inter-eye spacing!
    """
    pts = V[front_face_verts_idx]
    h_ymin = float(pts[:, 1].min())
    h_zfront = float(pts[:, 2].max())
    front_pts = pts[pts[:, 2] > (h_zfront - 0.075)]
    if len(front_pts) < 12:
        front_pts = pts

    # LOCKED 1:1 Komatsu Midori Golden FacePlate Constants:
    #   half_w = 0.192m (W=0.384m), y_bot = chin + 0.026m, y_top = chin + 0.248m (H=0.222m, W/H=1.73!)
    half_w = 0.192
    y_bot = h_ymin + 0.026
    y_top = h_ymin + 0.248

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
            z = max(z_surface, h_zfront - 0.022) + 0.015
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


def compute_spherical_head_normals(v_arr):
    """
    SOP v2.4 Anime Spherical Normal Transfer for Part_Head.obj:
    Sphere center at (0, ymin + 0.42*H, zc - 0.10*D), normalize(dx, 0.72*dy, dz).
    """
    core = v_arr[np.abs(v_arr[:, 0]) < 0.216]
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


def _append_swept_hair_lock(local_verts, local_faces, local_pals, centers, radii_wh, pal_per_ring):
    """
    Appends a watertight faceted 6-sided sculpted low-poly chibi hair lock swept along 3D centerline points.
    centers: list of (x, y, z) in Head-local space (root -> tip)
    radii_wh: list of (rx_tangent_width, rz_depth_thick) per ring
    pal_per_ring: palette index per ring (last ring tapers to a crisp faceted hair tip!).
    """
    n_sides = 6
    ring_bases = []
    n_pts = len(centers)
    for k in range(n_pts):
        c = np.array(centers[k], dtype=np.float32)
        if k == 0:
            t = np.array(centers[1], dtype=np.float32) - c
        elif k == n_pts - 1:
            t = c - np.array(centers[k - 1], dtype=np.float32)
        else:
            t = np.array(centers[k + 1], dtype=np.float32) - np.array(centers[k - 1], dtype=np.float32)
        tl = float(np.linalg.norm(t))
        t = t / tl if tl > 1e-6 else np.array([0.0, -1.0, 0.0], dtype=np.float32)
        # Build stable lateral frame: u along radial X-Z outward, v perpendicular
        ref = np.array([0.0, 0.0, 1.0], dtype=np.float32)
        u = np.cross(ref, t)
        ul = float(np.linalg.norm(u))
        if ul < 1e-4:
            u = np.array([1.0, 0.0, 0.0], dtype=np.float32)
        else:
            u /= ul
        v = np.cross(t, u)
        vl = float(np.linalg.norm(v))
        v = v / vl if vl > 1e-6 else np.array([0.0, 0.0, 1.0], dtype=np.float32)

        rw, rd = radii_wh[k]
        b = len(local_verts)
        ring_bases.append(b)
        for i in range(n_sides):
            ang = 2.0 * math.pi * (i / float(n_sides))
            pt = c + u * (rw * math.cos(ang)) + v * (rd * math.sin(ang))
            local_verts.append([float(pt[0]), float(pt[1]), float(pt[2])])

    def add_oriented(idxs, pal, ref_pt):
        pts = [np.array(local_verts[k], dtype=np.float32) for k in idxs]
        fc = np.mean(pts, axis=0)
        n = np.cross(pts[1] - pts[0], pts[2] - pts[0])
        if float(np.dot(n, fc - ref_pt)) < 0.0:
            idxs = list(reversed(idxs))
        local_faces.append(idxs)
        local_pals.append(pal)

    for k in range(n_pts - 1):
        b0, b1 = ring_bases[k], ring_bases[k + 1]
        ref = 0.5 * (np.array(centers[k], dtype=np.float32) + np.array(centers[k + 1], dtype=np.float32))
        pal = pal_per_ring[k + 1]
        for i in range(n_sides):
            ni = (i + 1) % n_sides
            add_oriented([b0 + i, b0 + ni, b1 + ni, b1 + i], pal, ref)

    # Root cap & crisp tapered anime hair tip cap
    root_ctr = len(local_verts)
    local_verts.append([float(x) for x in centers[0]])
    tip_pt = np.array(centers[-1], dtype=np.float32) + (np.array(centers[-1], dtype=np.float32) - np.array(centers[-2], dtype=np.float32)) * 0.35
    tip_ctr = len(local_verts)
    local_verts.append([float(x) for x in tip_pt])
    ref_root = np.array(centers[1], dtype=np.float32)
    ref_tip = np.array(centers[-2], dtype=np.float32)
    for i in range(n_sides):
        ni = (i + 1) % n_sides
        add_oriented([root_ctr, ring_bases[0] + ni, ring_bases[0] + i], pal_per_ring[0], ref_root)
        add_oriented([tip_ctr, ring_bases[-1] + i, ring_bases[-1] + ni], pal_per_ring[-1], ref_tip)


def deform_round_bob_crown(verts_list, crown_x_boost=0.130, crown_y_lift=0.016, lower_tuck=0.075):
    """
    Reshapes Tripo's pinched triangular upper hair crown into Chu2u's signature round, plush apple/egg bob
    (plumping the upper temples y=0.28..0.46 while tucking the wide A-frame lower flare softly inward!).
    Operates in Head-local space (y=0 at chin) so apex hair_top_y stays unchanged for proportion audit!
    """
    for p in verts_list:
        x, y, z = p[0], p[1], p[2]
        bell_x = math.exp(-((y - 0.375) / 0.108) ** 2)
        x_scale = 1.0 + crown_x_boost * bell_x
        z_scale = 1.0 + 0.055 * bell_x

        # Tuck wide lower outer flare slightly inward (y < 0.20) so bob curves like ( ) instead of / \
        if y < 0.20 and abs(x) > 0.16:
            low_t = min(1.0, max(0.0, (0.20 - y) / 0.20))
            outer_t = min(1.0, max(0.0, (abs(x) - 0.16) / 0.14))
            x_scale -= lower_tuck * low_t * outer_t

        # Lift sloping crown shoulders slightly to form a plump dome (0 lift at x=0 apex!)
        shoulder_w = math.exp(-((y - 0.40) / 0.095) ** 2) * min(1.0, max(0.0, (abs(x) - 0.04) / 0.18))
        p[0] = x * x_scale
        p[1] = y + crown_y_lift * shoulder_w
        p[2] = z * z_scale


def mount_chu2u_sculpted_egg_head(shared_dir, out_dir, z_offset=-0.015):
    """
    Option 3A Midpoint (Chu2u & Chu2uAlien ONLY — leaves _Shared/Canonical_Head.obj untouched!):
    Softens the flat square jaw corners of Canonical_Head halfway into a plump, cute chibi baby-oval chin
    (retaining cute Q-version cheek fullness without either square boxiness or a pointy V-chin!).
    """
    src_p = os.path.join(shared_dir, "Canonical_Head.obj")
    dst_p = os.path.join(out_dir, "Part_Head.obj")
    verts, uvs, faces_raw = [], [], []
    with open(src_p, "r", encoding="utf-8") as sf:
        for line in sf:
            if line.startswith("v "):
                ps = line.split()
                verts.append([float(ps[1]), float(ps[2]), float(ps[3])])
            elif line.startswith("vt "):
                uvs.append(line)
            elif line.startswith("f "):
                faces_raw.append(line)

    v_arr = np.array(verts, dtype=np.float32)
    xc_ref = 0.005
    for i in range(len(v_arr)):
        x, y, z = float(v_arr[i, 0]), float(v_arr[i, 1]), float(v_arr[i, 2])
        dx = x - xc_ref
        if y < 0.160:
            t = min(1.0, max(0.0, (0.160 - y) / 0.160))
            x_scale = 0.985 - 0.135 * (t ** 1.45)
        else:
            x_scale = 0.985
        x_new = xc_ref * 0.45 + dx * x_scale

        y_new = y
        z_new = z
        if y < 0.110:
            jaw_w = ((0.110 - y) / 0.110) ** 1.20
            nx = min(1.0, abs(dx) / 0.185)
            # Gentle midpoint corner rounding (halfway between flat canonical & pointy V!)
            y_new = y + jaw_w * (0.013 * (nx ** 1.60) - 0.0015 * (1.0 - nx ** 1.40))
            if z > 0.06:
                z_new = z - 0.007 * jaw_w * (nx ** 1.80)

        v_arr[i, 0] = x_new
        v_arr[i, 1] = y_new
        v_arr[i, 2] = z_new + z_offset

    vn_arr = compute_spherical_head_normals(v_arr)
    out_l = ["# Chu2u Midpoint Baby-Oval Chibi Head (Option 3A, SOP Spherical Normals)\n"]
    for p in v_arr:
        out_l.append(f"v {p[0]:.6f} {p[1]:.6f} {p[2]:.6f}\n")
    out_l.extend(uvs)
    for n in vn_arr:
        out_l.append(f"vn {n[0]:.6f} {n[1]:.6f} {n[2]:.6f}\n")
    tcnt = 0
    for fl in faces_raw:
        toks = fl.split()[1:]
        remapped = []
        for tk in toks:
            parts = tk.split("/")
            vi = parts[0]
            vti = parts[1] if len(parts) > 1 and parts[1] else "1"
            remapped.append(f"{vi}/{vti}/{vi}")
        out_l.append("f " + " ".join(remapped) + "\n")
        tcnt += len(toks) - 2

    with open(dst_p, "w", encoding="utf-8", newline="\n") as df:
        df.writelines(out_l)
    return {"file": "Part_Head.obj", "verts": len(v_arr), "polys": len(faces_raw), "tris": tcnt}


def append_plush_cheek_wrapping_sidelocks(local_verts, local_faces, local_pals, z_face_front=0.268, lower_pal=15):
    """
    Sculpts lush, airy cheek-framing side-locks (鬓发) into Part_Hair around the midpoint baby-oval chin:
    keeps eyes & cheeks bright and unpinched while hugging the lower jaw softly inward!
    """
    for sign in (-1.0, 1.0):
        extra_drop = 0.014 if sign > 0 else 0.0

        # 1. Primary Inner Cheek-Framing Side-Lock (stays cleanly outside cheek/eyes, curves gently around lower jaw!)
        inner_centers = [
            (sign * 0.204,  0.312, z_face_front - 0.052),
            (sign * 0.218,  0.212, z_face_front - 0.020),
            (sign * 0.212,  0.108, z_face_front - 0.012),
            (sign * 0.184,  0.022, z_face_front - 0.022),
            (sign * 0.146, -0.030 - extra_drop, z_face_front - 0.040),
        ]
        inner_radii = [
            (0.024, 0.020),
            (0.029, 0.024),
            (0.027, 0.022),
            (0.021, 0.018),
            (0.010, 0.009),
        ]
        inner_pals = [1, 1, 1, 1, lower_pal]
        _append_swept_hair_lock(local_verts, local_faces, local_pals, inner_centers, inner_radii, inner_pals)

        # 2. Mid Round-Bob Volume Lock (full & fluffy at upper-mid cheek, soft inward curve at jaw!)
        mid_centers = [
            (sign * 0.232,  0.322, z_face_front - 0.105),
            (sign * 0.262,  0.212, z_face_front - 0.088),
            (sign * 0.252,  0.102, z_face_front - 0.082),
            (sign * 0.214,  0.018, z_face_front - 0.085),
            (sign * 0.172, -0.026, z_face_front - 0.095),
        ]
        mid_radii = [
            (0.034, 0.032),
            (0.042, 0.038),
            (0.038, 0.034),
            (0.028, 0.026),
            (0.012, 0.011),
        ]
        mid_pals = [1, 1, 1, 1, 1]
        _append_swept_hair_lock(local_verts, local_faces, local_pals, mid_centers, mid_radii, mid_pals)

        # 3. Rear-Jaw Ear-Cover Round Lock (rounds out Side profile jawline!)
        rear_centers = [
            (sign * 0.228,  0.295, z_face_front - 0.175),
            (sign * 0.248,  0.178, z_face_front - 0.168),
            (sign * 0.232,  0.070, z_face_front - 0.158),
            (sign * 0.194, -0.010, z_face_front - 0.152),
        ]
        rear_radii = [
            (0.036, 0.038),
            (0.040, 0.042),
            (0.034, 0.036),
            (0.014, 0.015),
        ]
        rear_pals = [1, 1, 1, 1]
        _append_swept_hair_lock(local_verts, local_faces, local_pals, rear_centers, rear_radii, rear_pals)


def append_chu2u_big_glasses(local_verts, local_faces, local_pals, z_front=0.285):
    """
    Sculpts Chu2u's signature TOP-WIDE / BOTTOM-NARROW Wellington/Boston OPEN-LENS glasses into Part_HeadAcc
    (strictly matching 04_chu2u_face_closeup.png: flat sleek brow bar, gently flared upper-outer corners,
     distinctly tapered rounded U-bottom, high nose bridge, refined delicate frame thickness, 100% open lenses!).
    """
    def add_oriented_quad(idxs, pal, ref_pt):
        pts = [np.array(local_verts[k], dtype=np.float32) for k in idxs]
        fc = np.mean(pts, axis=0)
        n = np.cross(pts[1] - pts[0], pts[2] - pts[0])
        if float(np.dot(n, fc - ref_pt)) < 0.0:
            idxs = list(reversed(idxs))
        local_faces.append(idxs)
        local_pals.append(pal)

    def add_box(cx, cy, cz, sx, sy, sz, pal):
        hx, hy, hz = sx * 0.5, sy * 0.5, sz * 0.5
        b = len(local_verts)
        corners = [
            (cx - hx, cy - hy, cz - hz), (cx + hx, cy - hy, cz - hz),
            (cx + hx, cy + hy, cz - hz), (cx - hx, cy + hy, cz - hz),
            (cx - hx, cy - hy, cz + hz), (cx + hx, cy - hy, cz + hz),
            (cx + hx, cy + hy, cz + hz), (cx - hx, cy + hy, cz + hz),
        ]
        for p in corners:
            local_verts.append([p[0], p[1], p[2]])
        ref = np.array([cx, cy, cz], dtype=np.float32)
        for quad in (
            [b+0, b+3, b+2, b+1], [b+4, b+5, b+6, b+7],
            [b+0, b+1, b+5, b+4], [b+2, b+3, b+7, b+6],
            [b+0, b+4, b+7, b+3], [b+1, b+2, b+6, b+5],
        ):
            add_oriented_quad(quad, pal, ref)

    # 1. Twin TOP-WIDE / BOTTOM-NARROW tapered open rims (20 segs for silky smooth brow + U-bottom!)
    n_seg = 20
    rx_in, ry_in = 0.075, 0.068
    z_back = z_front - 0.014
    for sign in (-1.0, 1.0):
        cx = sign * 0.106
        cy = 0.150
        rings = []
        for (is_outer, zz) in (
            (False, z_front),
            (True,  z_front),
            (True,  z_back),
            (False, z_back),
        ):
            b = len(local_verts)
            rings.append(b)
            for i in range(n_seg):
                ang = 2.0 * math.pi * (i / float(n_seg))
                ca, sa = math.cos(ang), math.sin(ang)
                # ca > 0 = outer temple side, ca < 0 = inner nose side (mirrored via sign)
                sx_raw = math.copysign(abs(ca) ** 0.72, ca)
                if sa >= 0.0:
                    # Sleek flat top brow bar + subtle outer-top Wellington flare!
                    sy = sa ** 0.50
                    taper_x = 1.0 + 0.12 * (sa ** 0.65) + (0.075 * (sa ** 0.60) if ca > 0.0 else 0.0)
                else:
                    # Distinctly tapered, softly rounded U-bowl bottom (-26% narrower at chin!)
                    bb = -sa
                    sy = -(bb ** 0.80)
                    taper_x = 1.0 - 0.26 * (bb ** 1.10)

                bar_w = (0.0125 + 0.0032 * max(0.0, sa)) if is_outer else 0.0
                rx = rx_in + bar_w
                ry = ry_in + bar_w
                px = cx + sign * (rx * sx_raw * taper_x)
                py = cy + ry * sy
                # Subtle facial curvature recess for outer corners
                pz = zz - 0.015 * ((px / 0.21) ** 2)
                local_verts.append([px, py, pz])

        for i in range(n_seg):
            ni = (i + 1) % n_seg
            p_mid = 0.25 * (
                np.array(local_verts[rings[0] + i]) + np.array(local_verts[rings[1] + i]) +
                np.array(local_verts[rings[2] + i]) + np.array(local_verts[rings[3] + i])
            )
            for r0, r1 in ((0, 1), (1, 2), (2, 3), (3, 0)):
                add_oriented_quad([rings[r0] + i, rings[r0] + ni, rings[r1] + ni, rings[r1] + i], 14, p_mid)

        # High temple arm attached cleanly to upper-outer brow corner + official green (left) / pink (right) hinge tag!
        arm_x = sign * 0.200
        arm_y = 0.196
        arm_z0 = z_front - 0.018
        add_box(arm_x, arm_y, arm_z0 - 0.074, 0.011, 0.013, 0.150, 14)
        accent_pal = 6 if sign < 0 else 10
        add_box(arm_x + sign * 0.004, arm_y, arm_z0 - 0.003, 0.009, 0.017, 0.015, accent_pal)

    # 2. High sleek nose bridge connecting both inner upper rims (at upper ~1/3 just like 04_chu2u_face_closeup!)
    add_box(0.0, 0.190, z_front - 0.007, 0.050, 0.013, 0.013, 14)


def write_palette_png(out_path):
    arr = np.zeros((16, 16, 3), dtype=np.uint8)
    for i, (_, rgb) in enumerate(CHU2U_PALETTE):
        arr[:, i, :] = rgb
    if HAS_PIL:
        Image.fromarray(arr, mode="RGB").save(out_path, "PNG", optimize=True)
    else:
        write_png_rgb(out_path, arr)


def write_part_obj(out_path, verts_local, faces_local, face_pal_indices=None, custom_uvs=None, flat_normals=True, spherical_normals=False):
    v_arr = np.array(verts_local, dtype=np.float32)
    with open(out_path, "w", encoding="utf-8", newline="\n") as f:
        f.write(f"# Chu2uDungeon Articulated Palette Part (Chu2u SOP v2.4): {os.path.basename(out_path)}\n")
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


def process_chu2u(
    raw_obj,
    raw_tex,
    out_dir,
    target_height=1.212,
    head_scale_x=1.00,
    head_scale_y=1.09,
    head_scale_z=1.02,
    head_lift_y=0.036,
    foot_width_scale=1.15,
):
    os.makedirs(out_dir, exist_ok=True)
    V_raw, UV, faces, face_uvs = load_obj(raw_obj)
    tex = load_rgb_image(raw_tex)
    # Always normalize at 1.268m BEFORE classify_chu2u_faces so all absolute meter thresholds match 100% cleanly!
    V, _ = transform_raw_to_unity(V_raw, 1.268)
    comps, vert_to_comp = find_connected_components(len(V), faces)

    # Spine-center X symmetrically using the two shoeless sock feet (C02 & C03)
    foot_xs = []
    for cid, vs in enumerate(comps):
        pts = V[vs]
        if len(vs) >= 100 and float(pts[:, 1].max()) < 0.16:
            foot_xs.append(float(pts[:, 0].mean()))
    if len(foot_xs) >= 2:
        x_sym = 0.5 * (min(foot_xs) + max(foot_xs))
        V[:, 0] -= x_sym
        print(f"Spine-centered X by {-x_sym:+.5f} m")

    # Classify BEFORE any post-scale or geometric silhouette amplification!
    face_part, face_pal, island_info, front_face_ids = classify_chu2u_faces(V, UV, faces, face_uvs, comps, vert_to_comp, tex)

    # Optional uniform pre-scale if target_height differs from 1.268 (keeps hair_top right on 1.185m after head lift!)
    post_scale = target_height / 1.268
    if abs(post_scale - 1.0) > 1e-4:
        V *= post_scale

    part_faces = defaultdict(list)
    part_face_pals = defaultdict(list)
    for fi, fa in enumerate(faces):
        p = face_part[fi]
        part_faces[p].append(fa)
        part_face_pals[p].append(int(face_pal[fi]))

    front_face_verts_set = sorted({vi for fi in front_face_ids for vi in faces[fi]})
    neck_base_y = float(V[front_face_verts_set, 1].min())
    head_center_x = float(V[front_face_verts_set, 0].mean())
    head_center_z = float(V[front_face_verts_set, 2].mean())

    # 1. DROP bulky Tripo round potato-ball foot islands (C02/C03) from LegL/LegR -> replaced cleanly below
    #    with our procedural crisp tall shoeless sock column + forward-extruded sock toe!
    potato_foot_cids = {
        cid for cid, vs in enumerate(comps)
        if len(vs) >= 100 and float(V[vs, 1].max()) < 0.16
    }
    for leg_key in ("LegL", "LegR"):
        kept_f, kept_p = [], []
        for fa, pal in zip(part_faces[leg_key], part_face_pals[leg_key]):
            if vert_to_comp[fa[0]] not in potato_foot_cids:
                kept_f.append(fa)
                kept_p.append(pal)
        part_faces[leg_key] = kept_f
        part_face_pals[leg_key] = kept_p

    # 1b. DROP dangling blue choker tag (C22/C24) and collarbone blue clip (C29) from Torso (keeps neck & tee spotless!)
    drop_torso_cids = {
        cid for cid, info in island_info.items()
        if cid != 1 and face_part[info["fids"][0]] == "Torso" and not (info["ymin"] >= 0.60 and abs(info["xc"]) < 0.05 and info["nverts"] >= 50)
    }
    if drop_torso_cids:
        kept_tf, kept_tp = [], []
        for fa, pal in zip(part_faces["Torso"], part_face_pals["Torso"]):
            if vert_to_comp[fa[0]] not in drop_torso_cids:
                kept_tf.append(fa)
                kept_tp.append(pal)
        part_faces["Torso"] = kept_tf
        part_face_pals["Torso"] = kept_tp
    if len(comps) > 1:
        c01_vs = comps[1]
        c01_ymin = float(V[c01_vs, 1].min())
        c01_ymax = float(V[c01_vs, 1].max())
        c01_span = max(1e-5, c01_ymax - c01_ymin)
        for vi in c01_vs:
            t_y = (V[vi, 1] - c01_ymin) / c01_span  # 0 = shorts hem, 1 = shoulder/neck
            # Progressive relaxed Komatsu-style flare: wider & roomier at shorts/T-shirt hem (1.18x) and relaxed shoulders (1.10x), deeper Z (1.22x)!
            sx = 1.18 - 0.08 * t_y
            sz = 1.24 - 0.06 * t_y
            V[vi, 0] *= sx
            V[vi, 2] *= sz
            # Gently drop bottom shorts hem -0.022m for fuller cozy shorts volume & shorter exposed stick legs!
            if t_y < 0.35:
                V[vi, 1] -= 0.022 * (1.0 - t_y / 0.35)

    # 3. SHIFT ARMS OUTWARD TO MATCH WIDER RELAXED SLEEVES & ENLARGE ROUND HANDS (1.22x)!
    for arm_name, sign in (("ArmL", +1.0), ("ArmR", -1.0)):
        arm_vs = sorted({vi for fa in part_faces[arm_name] for vi in fa})
        if not arm_vs:
            continue
        pts_a = V[arm_vs]
        ay_min, ay_max = float(pts_a[:, 1].min()), float(pts_a[:, 1].max())
        hand_cut = ay_min + (ay_max - ay_min) * 0.50
        hand_vs = [vi for vi in arm_vs if V[vi, 1] <= hand_cut]
        hand_ctr = V[hand_vs].mean(axis=0) if hand_vs else pts_a.mean(axis=0)
        for vi in arm_vs:
            V[vi, 0] += sign * 0.020
            if vi in hand_vs:
                V[vi] = hand_ctr + np.array([sign * 0.020, 0.0, 0.0], dtype=np.float32) + (V[vi] - (hand_ctr + np.array([sign * 0.020, 0.0, 0.0], dtype=np.float32))) * 1.22

    # 4. LIFT HEAD + LENGTHEN SLENDER NECK (matching Komatsu Midori's cute visible neck, ZERO head shrinking!)
    if any(abs(s - 1.0) > 1e-4 for s in (head_scale_x, head_scale_y, head_scale_z)) or abs(head_lift_y) > 1e-4:
        head_group_verts = sorted({
            vi
            for part_name in ("Head", "Hair", "HeadAcc", "TwinTailL", "TwinTailR")
            for fa in part_faces[part_name]
            for vi in fa
        })
        for vi in head_group_verts:
            V[vi, 0] = head_center_x + (V[vi, 0] - head_center_x) * head_scale_x
            V[vi, 1] = neck_base_y + head_lift_y + (V[vi, 1] - neck_base_y) * head_scale_y
            V[vi, 2] = head_center_z + (V[vi, 2] - head_center_z) * head_scale_z

        # Extend & slim slender SkinIvory neck stem cleanly upward so ZERO collar gap opens below canonical chin!
        if head_lift_y > 0.002:
            for cid, info in island_info.items():
                if cid != 1 and 0.60 <= info["ymin"] <= 0.74 and info["ymax"] <= 0.82 and abs(info["xc"]) < 0.05:
                    n_ymin = float(V[info["verts"], 1].min())
                    n_ymax = float(V[info["verts"], 1].max())
                    n_span = max(1e-5, n_ymax - n_ymin)
                    ncx = float(V[info["verts"], 0].mean())
                    ncz = float(V[info["verts"], 2].mean())
                    for vi in info["verts"]:
                        t = (V[vi, 1] - n_ymin) / n_span
                        V[vi, 0] = ncx + (V[vi, 0] - ncx) * 0.78
                        V[vi, 2] = ncz + (V[vi, 2] - ncz) * 0.78
                        V[vi, 1] += (head_lift_y + 0.015) * t

    # 5. SCULPTED ROUNDED-CROWN + LUSH CHEEK-FLARED BOB HAIR (eliminates boxy front corners & narrow notched side-locks!)
    head_all_set = {vi for fa in part_faces["Head"] for vi in fa}
    hair_bob_verts = sorted({vi for fa in part_faces["Hair"] for vi in fa} - head_all_set)
    if hair_bob_verts:
        hb_pts = V[hair_bob_verts]
        hb_ymin = float(hb_pts[:, 1].min())
        hb_ymax = float(hb_pts[:, 1].max())
        for vi in hair_bob_verts:
            dx = float(V[vi, 0] - head_center_x)
            dy = float(V[vi, 1])
            dz = float(V[vi, 2] - head_center_z)
            adx = abs(dx)

            # A. Softly round off boxy upper crown corners (Y > 1.00m & |X| > 0.13m) + gentle center crown dome curve!
            t_top = np.clip((dy - 0.99) / max(0.05, hb_ymax - 0.99), 0.0, 1.0)
            corner_mask = np.clip((adx - 0.11) / 0.18, 0.0, 1.0)
            crown_squeeze = 1.0 - 0.145 * (t_top ** 1.45) * corner_mask
            crown_dome_y = 0.014 * (t_top ** 1.3) * math.exp(-((adx / 0.19) ** 2)) - 0.018 * (t_top ** 1.6) * corner_mask

            # B. Widen & plump narrow lower-cheek side-locks (Y ~ 0.70..0.95m, |X| > 0.15m) for lush Front & Side bob curve!
            t_cheek = math.exp(-(((dy - 0.80) / 0.115) ** 2))
            side_mask = np.clip((adx - 0.15) / 0.12, 0.0, 1.0)
            cheek_flare_x = 1.05 + 0.075 * t_cheek * side_mask
            # Fill out narrow notched temple/side strands smoothly along Z so Side view silhouette curves cleanly!
            side_z_plump = 1.08 + 0.08 * t_cheek * side_mask
            # Pull narrow forward cheek tips slightly forward/fuller without ever poking into bangs
            z_cheek_fill = (0.016 * t_cheek * side_mask) if (-0.06 < dz < 0.16) else 0.0

            V[vi, 0] = head_center_x + dx * cheek_flare_x * crown_squeeze
            V[vi, 1] = dy + crown_dome_y
            V[vi, 2] = head_center_z + dz * side_z_plump * (1.0 - 0.06 * (t_top ** 1.5)) + z_cheek_fill

    # 6. SIGNATURE SILHOUETTE AMPLIFICATION FOR CHU2U'S INDEPENDENT TWIN-TAILS & ICONIC ACCESSORIES!
    twintail_roots = {}
    for tt_name in ("TwinTailL", "TwinTailR"):
        tt_vs = sorted({vi for fa in part_faces[tt_name] for vi in fa})
        if not tt_vs:
            continue
        pts = V[tt_vs]
        ymin_i, ymax_i = float(pts[:, 1].min()), float(pts[:, 1].max())
        xc_i = float(pts[:, 0].mean())
        sign = 1.0 if xc_i > 0 else -1.0
        top_pts = pts[pts[:, 1] >= (ymax_i - 0.04)]
        root_pt = top_pts.mean(axis=0) if len(top_pts) else pts.mean(axis=0)
        # Shift root slightly outward to seat right inside the enlarged Cosmic Cat hair tie
        root_anchor = root_pt + np.array([sign * 0.036, 0.008, 0.004], dtype=np.float32)
        tt_h = max(1e-5, ymax_i - ymin_i)
        for vi in tt_vs:
            rel = V[vi] - root_pt
            t_down = np.clip((root_pt[1] - V[vi, 1]) / tt_h, 0.0, 1.0)
            rel[0] = rel[0] * 1.38 + sign * (0.009 + 0.105 * (t_down ** 1.05))
            rel[1] = rel[1] * 1.38
            rel[2] = rel[2] * 1.35 - 0.025 * t_down
            V[vi] = root_anchor + rel
        twintail_roots[tt_name] = root_anchor

    for cid, info in island_info.items():
        if face_part[info["fids"][0]] != "HeadAcc":
            continue
        vs = info["verts"]
        pts = V[vs]
        ymin_i, ymax_i = float(pts[:, 1].min()), float(pts[:, 1].max())
        xc_i, zc_i = float(pts[:, 0].mean()), float(pts[:, 2].mean())

        # B. ENLARGED GREEN & BLUE COSMIC CAT HAIR ORNAMENTS at twin-tail roots (1.65x plump toy silhouette!)
        if 0.62 <= ymin_i and ymax_i <= 0.86 and abs(xc_i) >= 0.14 and zc_i < 0.0:
            sign = 1.0 if xc_i > 0 else -1.0
            ctr = pts.mean(axis=0)
            for vi in vs:
                V[vi] = ctr + np.array([sign * 0.036, 0.008, 0.006], dtype=np.float32) + (V[vi] - ctr) * 1.65

        # C. ENLARGED TOP ANTENNAE (star + sprout + ahoge, seated cleanly on rounded crown!)
        elif ymin_i >= 1.04:
            base_pts = pts[pts[:, 1] <= (ymin_i + 0.025)]
            anchor = base_pts.mean(axis=0) if len(base_pts) else pts.mean(axis=0)
            # Seat antennas snugly on rounded upper crown
            y_seat = -0.012 if abs(anchor[0]) > 0.08 else 0.006
            anchor_shift = np.array([anchor[0] * 0.02, y_seat, anchor[2] * 0.04], dtype=np.float32)
            for vi in vs:
                V[vi] = anchor + anchor_shift + (V[vi] - anchor) * 1.45

        # D. BANGS GREEN CLOUD CLIP & DARK PINS (shift cleanly onto plumper bangs front surface + 1.28x size!)
        elif zc_i > 0.15:
            ctr = pts.mean(axis=0)
            for vi in vs:
                V[vi] = ctr + np.array([ctr[0] * 0.06, 0.0, 0.024], dtype=np.float32) + (V[vi] - ctr) * 1.28

    # 7. HUGE, THICK, BOLD ELECTRIC CORD TAIL + ENLARGED LIME-GREEN 2-PRONG PLUG (matching Sumire's bold tail scale!)
    tail_all_verts = sorted({vi for fa in part_faces["Tail"] for vi in fa})
    if tail_all_verts:
        tail_pts_init = V[tail_all_verts]
        tail_sorted_init = sorted(tail_pts_init, key=lambda p: (abs(p[0]) - p[2] - p[1] * 0.5))
        tail_root_init = np.mean(tail_sorted_init[:4], axis=0)
        # Sweep wider (+X 1.62x) & lift boldly upward (+0.235m) so thick purple cord + huge lime plug clear the twin-tail cleanly!
        for vi in tail_all_verts:
            rel = V[vi] - tail_root_init
            t_out = np.clip(rel[0] / 0.24, 0.0, 1.0)
            rel[0] = rel[0] * 1.62
            rel[1] = rel[1] * 1.15 + 0.235 * (t_out ** 1.10)
            rel[2] = rel[2] * 1.25 - 0.015
            V[vi] = tail_root_init + rel

        # Radially thicken cord & plug (+0.0085m along smooth vertex normals) so it stays bold 2-3px wide at 53 px/m!
        t_vn = defaultdict(lambda: np.zeros(3, dtype=np.float32))
        for fa in part_faces["Tail"]:
            p0, p1, p2 = V[fa[0]], V[fa[1]], V[fa[2]]
            n = np.cross(p1 - p0, p2 - p0)
            nl = float(np.linalg.norm(n))
            if nl > 1e-8:
                n /= nl
                for vi in fa:
                    t_vn[vi] += n
        for vi in tail_all_verts:
            n = t_vn[vi]
            nl = float(np.linalg.norm(n))
            if nl > 1e-8:
                dist_r = float(np.linalg.norm(V[vi] - tail_root_init))
                # Extra plump plug head at tip (dist_r > 0.24)
                thick = (0.0125 if dist_r > 0.24 else 0.0080) * min(1.0, dist_r / 0.06)
                V[vi] += (n / nl) * thick

    def bounds_of(part_name):
        vset = sorted({vi for fa in part_faces[part_name] for vi in fa})
        pts = V[vset]
        return pts.min(axis=0), pts.max(axis=0), pts.mean(axis=0), pts

    # Align Chu2u leg stance cleanly to canonical cast width (+/- 0.088m, matching Diudiu & Chu2uAlien)
    # so Option-A 0.140m plush sock feet keep a crisp ~2px center gap at 53 px/m!
    for lkey, target_x in (("LegL", 0.088), ("LegR", -0.088)):
        l_vs = sorted({vi for fa in part_faces[lkey] for vi in fa})
        if l_vs:
            dx_leg = target_x - float(V[l_vs, 0].mean())
            V[l_vs, 0] += dx_leg

    t_min, t_max, _, _ = bounds_of("Torso")
    h_min, _, _, _ = bounds_of("Head")
    al_min, al_max, _, _ = bounds_of("ArmL")
    ar_min, ar_max, _, _ = bounds_of("ArmR")
    ll_min, ll_max, ll_avg, _ = bounds_of("LegL")
    lr_min, lr_max, lr_avg, _ = bounds_of("LegR")
    _, _, _, tail_pts = bounds_of("Tail")

    # Find exact tail root pivot (average of the 4 tail vertices closest to back shorts center)
    tail_sorted = sorted(tail_pts, key=lambda p: (abs(p[0]) - p[2] - p[1] * 0.5))
    tail_root = np.mean(tail_sorted[:4], axis=0)

    pivots = {
        "Torso":     [0.0, float(t_min[1] + 0.04), 0.0],
        "Head":      [0.0, float(h_min[1]), 0.0],
        "Hair":      [0.0, float(h_min[1]), 0.0],
        "HeadAcc":   [0.0, float(h_min[1]), 0.0],
        "FacePlate": [0.0, float(h_min[1]), 0.0],
        "TwinTailL": [float(x) for x in twintail_roots.get("TwinTailL", [ 0.24, float(h_min[1] + 0.04), -0.10])],
        "TwinTailR": [float(x) for x in twintail_roots.get("TwinTailR", [-0.24, float(h_min[1] + 0.04), -0.10])],
        "ArmL":      [float(al_min[0] + 0.01), float(al_max[1] - 0.015), float(0.5 * (al_min[2] + al_max[2]))],
        "ArmR":      [float(ar_max[0] - 0.01), float(ar_max[1] - 0.015), float(0.5 * (ar_min[2] + ar_max[2]))],
        "LegL":      [float(ll_avg[0]), float(ll_max[1] - 0.01), float(ll_avg[2] * 0.35)],
        "LegR":      [float(lr_avg[0]), float(lr_max[1] - 0.01), float(lr_avg[2] * 0.35)],
        "Tail":      [float(tail_root[0]), float(tail_root[1]), float(tail_root[2])],
    }

    manifest = {
        "character": "Chu2u",
        "height_meters": round(float(V[:, 1].max() - V[:, 1].min()), 4),
        "pivots_obj_rh": {k: [round(x, 5) for x in v] for k, v in pivots.items()},
        "pivots_unity_lh": {k: [round(-v[0], 5), round(v[1], 5), round(v[2], 5)] for k, v in pivots.items()},
        "spring_tips_unity_lh": {},
        "parts": {},
    }

    c01_verts_world = V[comps[1]]
    leg_stick_l_world = None
    leg_stick_r_world = None
    for cid, info in island_info.items():
        if info["ymin"] >= 0.06 and info["ymax"] <= 0.40 and abs(info["xc"]) <= 0.12 and info["nverts"] <= 60:
            if info["xc"] > 0:
                leg_stick_l_world = V[info["verts"]]
            else:
                leg_stick_r_world = V[info["verts"]]

    for part_name in ["Torso", "Hair", "HeadAcc", "ArmL", "ArmR", "LegL", "LegR"]:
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
            append_conformal_torso_details(local_verts, local_faces, plist, piv, c01_verts_world)
        elif part_name == "Hair":
            deform_round_bob_crown(local_verts, crown_x_boost=0.130, crown_y_lift=0.016, lower_tuck=0.075)
            append_plush_cheek_wrapping_sidelocks(local_verts, local_faces, plist, z_face_front=0.268, lower_pal=15)
        elif part_name == "HeadAcc":
            # Move clips/antennas gently with the rounded crown BEFORE appending the glasses!
            deform_round_bob_crown(local_verts, crown_x_boost=0.130, crown_y_lift=0.016, lower_tuck=0.040)
            append_chu2u_big_glasses(local_verts, local_faces, plist, z_front=0.285)
        elif part_name == "LegL" and leg_stick_l_world is not None:
            append_sock_stripes(local_verts, local_faces, plist, piv, leg_stick_l_world)
            append_shoeless_sock_column_foot(local_verts, local_faces, plist, piv,
                                             float(leg_stick_l_world[:, 0].mean()), float(leg_stick_l_world[:, 2].mean()))
        elif part_name == "LegR" and leg_stick_r_world is not None:
            append_sock_stripes(local_verts, local_faces, plist, piv, leg_stick_r_world)
            append_shoeless_sock_column_foot(local_verts, local_faces, plist, piv,
                                             float(leg_stick_r_world[:, 0].mean()), float(leg_stick_r_world[:, 2].mean()))

        obj_file = os.path.join(out_dir, f"Part_{part_name}.obj")
        write_part_obj(obj_file, local_verts, local_faces, face_pal_indices=plist, flat_normals=True, spherical_normals=False)
        manifest["parts"][part_name] = {
            "file": f"Part_{part_name}.obj",
            "verts": len(local_verts),
            "polys": len(local_faces),
            "tris": sum(len(fa) - 2 for fa in local_faces),
        }

    def emit_chained_part(base_name, flist, plist, root_piv, cut_planes, overlap=0.042):
        segs = msc.slice_part_into_chain(V, flist, plist, root_piv, cut_planes, overlap_depth=overlap)
        for seg_idx, seg in enumerate(segs):
            seg_key = f"{base_name}_{seg_idx}"
            piv_rh = [round(float(x), 5) for x in seg["pivot_rh"]]
            piv_lh = [round(float(-seg["pivot_rh"][0]), 5), round(float(seg["pivot_rh"][1]), 5), round(float(seg["pivot_rh"][2]), 5)]
            manifest["pivots_obj_rh"][seg_key] = piv_rh
            manifest["pivots_unity_lh"][seg_key] = piv_lh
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
        # Clean up stale unsplit single-piece OBJ if present
        stale_obj = os.path.join(out_dir, f"Part_{base_name}.obj")
        if os.path.exists(stale_obj):
            os.remove(stale_obj)

    # Slice Left & Right Twin-Tails into 3 articulated segments with zero-gap ball-joint collars!
    for tt_name in ("TwinTailL", "TwinTailR"):
        tt_flist = part_faces[tt_name]
        tt_plist = list(part_face_pals[tt_name])
        tt_vs = sorted({vi for fa in tt_flist for vi in fa})
        tt_pts = V[tt_vs]
        y_top = float(tt_pts[:, 1].max())
        y_bot = float(tt_pts[:, 1].min())
        y_cut1 = y_top - 0.34 * (y_top - y_bot)
        y_cut2 = y_top - 0.67 * (y_top - y_bot)
        # Normal points down (0, -1, 0), so dot(p, n) = -p.y <= -y_cut is UPPER segment (y >= y_cut)!
        cut_planes = [
            ([0.0, -1.0, 0.0], -y_cut1),
            ([0.0, -1.0, 0.0], -y_cut2),
        ]
        emit_chained_part(tt_name, tt_flist, tt_plist, np.array(pivots[tt_name], dtype=np.float32), cut_planes, overlap=0.042)

    # Slice Electric Cord Tail into 2 articulated segments cleanly before the green plug (+X cut at x = tail_root.x + 0.128m)!
    tail_flist = part_faces["Tail"]
    tail_plist = list(part_face_pals["Tail"])
    tail_root_arr = np.array(pivots["Tail"], dtype=np.float32)
    tail_cut_x = float(tail_root_arr[0] + 0.128)
    emit_chained_part("Tail", tail_flist, tail_plist, tail_root_arr, [([1.0, 0.0, 0.0], tail_cut_x)], overlap=0.028)

    # SOP v2.5 SHARED CANONICAL HEAD + FACEPLATE MOUNT:
    # Directly mounts Komatsu Midori's golden spherical-normal Canonical_Head.obj & Canonical_FacePlate.obj
    # (UV Swatch 0 = SkinIvory, wide flat cheek slope, ZERO overhanging eye corners, generous 34-deg mouth space!),
    # shifted Z = -0.015m so Chu2u's bangs hug the canonical forehead with exact Komatsu +4.0cm bangs clearance!
    shared_dir = os.path.normpath(os.path.join(out_dir, "..", "_Shared"))
    def mount_shared_obj(src_name, dst_name, z_offset=-0.015):
        src_p = os.path.join(shared_dir, src_name)
        dst_p = os.path.join(out_dir, dst_name)
        out_l = []
        vcnt, fcnt, tcnt = 0, 0, 0
        with open(src_p, "r", encoding="utf-8") as sf:
            for line in sf:
                if line.startswith("v "):
                    ps = line.split()
                    x, y, z = float(ps[1]), float(ps[2]), float(ps[3]) + z_offset
                    out_l.append(f"v {x:.6f} {y:.6f} {z:.6f}\n")
                    vcnt += 1
                else:
                    if line.startswith("f "):
                        fcnt += 1
                        tcnt += len(line.split()) - 3
                    out_l.append(line)
        with open(dst_p, "w", encoding="utf-8", newline="\n") as df:
            df.writelines(out_l)
        return {"file": dst_name, "verts": vcnt, "polys": fcnt, "tris": tcnt}

    manifest["parts"]["Head"] = mount_chu2u_sculpted_egg_head(shared_dir, out_dir, z_offset=-0.015)
    manifest["parts"]["FacePlate"] = mount_shared_obj("Canonical_FacePlate.obj", "Part_FacePlate.obj", z_offset=-0.015)

    pal_path = os.path.join(out_dir, "Tex_Chu2u_Palette.png")
    write_palette_png(pal_path)

    manifest_path = os.path.join(out_dir, "rig_manifest.json")
    with open(manifest_path, "w", encoding="utf-8") as mf:
        json.dump(manifest, mf, indent=2)

    print(f"PROCESSED_OK -> {out_dir}")
    print(f"Palette PNG: {os.path.getsize(pal_path)} bytes | Final Total Height (incl. antennas): {manifest['height_meters']} m")
    total_tris = sum(p["tris"] for p in manifest["parts"].values())
    print(f"Total parts: {len(manifest['parts'])}, Total tris: {total_tris}")
    for k, info in manifest["parts"].items():
        print(f"  {k:10s}: verts={info['verts']:4d}, tris={info['tris']:4d}, pivot_unity={manifest['pivots_unity_lh'][k]}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--obj", required=True)
    parser.add_argument("--tex", required=True)
    parser.add_argument("--out", required=True)
    parser.add_argument("--height", type=float, default=1.212)
    parser.add_argument("--head-scale-x", type=float, default=1.00)
    parser.add_argument("--head-scale-y", type=float, default=1.09)
    parser.add_argument("--head-scale-z", type=float, default=1.02)
    parser.add_argument("--head-lift", type=float, default=0.036)
    parser.add_argument("--foot-width-scale", type=float, default=1.15)
    args = parser.parse_args()
    process_chu2u(args.obj, args.tex, args.out, args.height, args.head_scale_x, args.head_scale_y, args.head_scale_z, args.head_lift, args.foot_width_scale)
