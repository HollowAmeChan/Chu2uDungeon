#!/usr/bin/env python3
"""
Tripo Smart Mesh P2 -> Articulated Palette-UV Chibi Pipeline for Chu2uAlien (羽啾 · 外星人机能外套形态).

Strictly follows Chu2uDungeon SOP v3.0 + Chu2uAlien Character-Specific Hard Rules:
  1. NO glasses (clean bare face with Canonical_Head + Canonical_FacePlate).
  2. Oversized Flared Sleeves Exception (大袖子例外规则):
       - Part_ArmL / Part_ArmR preserve the full iconic oversized white flared sleeves
         (dual sage-green + black straps, hanging black cuff loop straps, hands tucked inside),
         cleanly plane-sliced at ArmLPivot / ArmRPivot with tucked shoulder ball-joint collars
         for all 20 universal animations; HandLSocket / HandRSocket placed at sleeve cuff openings!
  3. Shoeless Caramel-Orange Over-the-Knee Sock Columns + Soft Extruded Sock Toes (--shoeless audit),
     with crisp 360-deg double white sock stripes & black thigh garter rings.
  4. Multi-segment PixelSpringBone chains with zero-gap ball collars & floor collision:
       - Long low twin-tails (TwinTailL_0..2, TwinTailR_0..2, 3-seg each) + green/blue cat hair ties
       - Purple electric cord + sage-green 2-prong plug tail (Tail_0..1, 2-seg, duplicate floating plug dropped)
  5. All head accessories preserved (center ahoge, yellow star & green sprout antennas + blue bases,
     viewer's right bangs green cat hair clip + black bobby pin, green & blue cat twin-tail ties).
  6. Shared _Shared/Canonical_Head.obj + _Shared/Canonical_FacePlate.obj (Swatch 0 SkinIvory, spherical normals),
     curated 16-color pure palette PNG (Tex_Chu2uAlien_Palette.png, FilterMode.Point) + rig_manifest.json.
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

# Curated 16-color pure palette for Chu2uAlien (shared tones aligned 1:1 with Chu2u!)
CHU2U_ALIEN_PALETTE = [
    ("SkinIvory",     (252, 224, 210)),  # 0  MANDATORY Skin (Canonical_Head Swatch 0 + neck + upper bare thigh peek)
    ("HairSilver",    (216, 222, 240)),  # 1  cool silver-lavender bob hair, upper twin-tails & ahoge
    ("HairLavUnder",  (202, 200, 226)),  # 2  ultra-soft airy silver-lilac BACK/inner underside shadow ONLY (zero dark front purple!)
    ("HairLimeTip",   (176, 204, 114)),  # 3  harmonized soft matcha-lime twin-tail tips
    ("JacketWhite",   (246, 248, 252)),  # 4  crisp matte off-white techwear jacket, oversized sleeves & white sock stripes
    ("ShortsCream",   (222, 228, 244)),  # 5  cool-shaded inner shorts & underside lining
    ("SageStrap",     (128, 186, 130)),  # 6  bean-paste sage green: sleeve straps, chest clasp, collar stripe, green cat clip/tie, sprout, plug body
    ("LimeAccent",    (178, 212,  94)),  # 7  matcha-lime jacket bottom hem trim, diagonal pocket trims, cloud UFO emblems & mid twin-tail blend
    ("CatBlue",       ( 98, 178, 246)),  # 8  left blue cat hair tie
    ("AntennaBlue",   ( 84, 114, 226)),  # 9  twin royal blue-purple antenna bases
    ("StarYellow",    (254, 226,  82)),  # 10 right antenna yellow 5-pointed star
    ("WirePurple",    (132, 136, 226)),  # 11 thickened bold blue-purple electric cord tail
    ("SockCaramel",   (224, 144,  74)),  # 12 over-the-knee caramel-orange socks & soft shoeless sock feet
    ("SockShade",     (184, 108,  46)),  # 13 warm deeper caramel sock foot underside shading
    ("TechCharcoal",  ( 42,  46,  56)),  # 14 padded black collar, chest/back/vertical straps, cuff loops, cloud hem, bobby pin, thigh garters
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


def write_palette_png(out_path):
    arr = np.zeros((16, 16, 3), dtype=np.uint8)
    for idx, (_, rgb) in enumerate(CHU2U_ALIEN_PALETTE):
        arr[:, idx, :] = rgb
    write_png_rgb(out_path, arr)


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
    vert_to_comp = {vi: cid for cid, c in enumerate(comps) for vi in c}
    return comps, vert_to_comp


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


def transform_raw_to_unity(V_raw, target_total_height):
    """+90 deg Y rotation from Tripo raw (+X front, +Y up, +Z right) to right-handed OBJ (+Z front, +Y up, +X left)."""
    ymin = float(V_raw[:, 1].min())
    ymax = float(V_raw[:, 1].max())
    scale = target_total_height / max(1e-5, ymax - ymin)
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


def write_part_obj(out_path, verts, faces, face_pal_indices):
    lines = ["# Chu2uDungeon Chu2uAlien Articulated Chibi Part\n"]
    for x, y, z in verts:
        lines.append(f"v {x:.6f} {y:.6f} {z:.6f}\n")
    for idx in range(len(CHU2U_ALIEN_PALETTE)):
        u = (idx + 0.5) / 16.0
        lines.append(f"vt {u:.6f} 0.500000\n")

    V_arr = np.array(verts, dtype=np.float32) if verts else np.zeros((0, 3), dtype=np.float32)
    vn_count = 0
    for fi, fa in enumerate(faces):
        if len(fa) < 3:
            continue
        p0, p1, p2 = V_arr[fa[0]], V_arr[fa[1]], V_arr[fa[2]]
        n = np.cross(p1 - p0, p2 - p0)
        nl = float(np.linalg.norm(n))
        n = n / nl if nl > 1e-8 else np.array([0.0, 1.0, 0.0], dtype=np.float32)
        vn_count += 1
        lines.append(f"vn {n[0]:.6f} {n[1]:.6f} {n[2]:.6f}\n")
        ti = int(face_pal_indices[fi]) + 1
        f_toks = [f"{vi + 1}/{ti}/{vn_count}" for vi in fa]
        lines.append("f " + " ".join(f_toks) + "\n")

    with open(out_path, "w", encoding="utf-8", newline="\n") as f:
        f.writelines(lines)


def append_cylinder(local_verts, local_faces, local_pals, piv, cx, cz, y0, y1, r0, r1, pal_idx, sides=10, cap_top=True, cap_bot=True):
    base = len(local_verts)
    for yy, rr in ((y0, r0), (y1, r1)):
        for i in range(sides):
            ang = 2.0 * math.pi * (i / float(sides))
            wx = cx + rr * math.sin(ang)
            wz = cz + rr * math.cos(ang)
            local_verts.append([wx - piv[0], yy - piv[1], wz - piv[2]])
    for i in range(sides):
        ni = (i + 1) % sides
        a, b, c, d = base + i, base + ni, base + sides + ni, base + sides + i
        local_faces.append([a, b, c, d])
        local_pals.append(pal_idx)
    if cap_top:
        tc = len(local_verts)
        local_verts.append([cx - piv[0], y1 - piv[1], cz - piv[2]])
        for i in range(sides):
            ni = (i + 1) % sides
            local_faces.append([tc, base + sides + i, base + sides + ni])
            local_pals.append(pal_idx)
    if cap_bot:
        bc = len(local_verts)
        local_verts.append([cx - piv[0], y0 - piv[1], cz - piv[2]])
        for i in range(sides):
            ni = (i + 1) % sides
            local_faces.append([bc, base + ni, base + i])
            local_pals.append(pal_idx)


def build_plush_shoeless_leg(leg_pivot, cx, cz, hip_top_y=0.356):
    """
    Unified Chu2u SOP v3.0 Option-A Plush Chibi Over-the-Knee Sock Column + Soft Rounded Extruded Sock Toe
    + Slender Bare Thigh & Black Thigh Garter (1:1 identical silhouette to Chu2u original!).
      - Upper bare thigh (Y = 0.210..0.356m): slender chibi wire-stick (W=0.056m) + black thigh garter ring
      - Plush A-line OTK sock column (Y = 0.000..0.216m):
          * Double-white-stripe cuff: W = 0.116..0.120m (6.2 px @ 53 px/m)
          * Mid calf:                 W = 0.124m        (6.6 px @ 53 px/m)
          * Ankle & plump foot base:  W = 0.140m        (7.4 px @ 53 px/m)
      - Soft forward-extruded rounded sock toe (D = 0.230m, subtle SockShade floor shadow, ZERO hard shoe sole!).
    """
    local_verts, local_faces, local_pals = [], [], []

    def add_oriented_face(idxs, pal_idx, ref_pt):
        pts = [np.array(local_verts[k], dtype=np.float32) for k in idxs]
        fc = np.mean(pts, axis=0)
        n = np.cross(pts[1] - pts[0], pts[2] - pts[0])
        if float(np.dot(n, fc - ref_pt)) < 0.0:
            idxs = list(reversed(idxs))
        local_faces.append(idxs)
        local_pals.append(pal_idx)

    # 1. Slender bare ivory thigh wire-stick (Y = 0.205 .. hip_top_y) + crisp 360-deg black thigh garter ring!
    append_cylinder(local_verts, local_faces, local_pals, leg_pivot, cx, cz, 0.205, hip_top_y, 0.028, 0.029, pal_idx=0, sides=10, cap_top=True, cap_bot=False)
    append_cylinder(local_verts, local_faces, local_pals, leg_pivot, cx, cz, 0.278, 0.294, 0.0325, 0.0325, pal_idx=14, sides=10, cap_top=False, cap_bot=False)

    # 2. Plump 12-sided A-line plush caramel-orange OTK sock column (Y = 0.000 .. 0.216m)
    rings = [
        (0.000, 0.066, 0.069, 13),  # SockShade ground contact (W=0.132m)
        (0.015, 0.070, 0.072, 13),  # SockShade soft underside (W=0.140m = 7.4 px)
        (0.068, 0.066, 0.068, 12),  # SockCaramel plump ankle (W=0.132m)
        (0.124, 0.062, 0.063, 12),  # SockCaramel mid calf (W=0.124m = 6.6 px)
        (0.164, 0.058, 0.059, 12),  # SockCaramel below stripe 1 (W=0.116m)
        (0.177, 0.060, 0.0605, 4),  # JacketWhite crisp OTK stripe 1!
        (0.187, 0.058, 0.059, 12),  # SockCaramel gap
        (0.200, 0.060, 0.0605, 4),  # JacketWhite crisp OTK stripe 2!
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

    # 3. Plush rounded forward-extruded shoeless sock toe (+Z extrusion, W=0.140m, D=0.230m!)
    arch_uv = [
        (-0.88, 0.00), ( 0.88, 0.00), ( 1.00, 0.30), ( 0.82, 0.80),
        ( 0.35, 1.00), (-0.35, 1.00), (-0.82, 0.80), (-1.00, 0.30),
    ]
    n_arch = len(arch_uv)
    toe_slices = [
        (cz + 0.015, 0.066, 0.076),
        (cz + 0.072, 0.070, 0.068),
        (cz + 0.120, 0.064, 0.055),
        (cz + 0.148, 0.048, 0.038),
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

    tip_idx = len(local_verts)
    local_verts.append([cx - leg_pivot[0], 0.018 - leg_pivot[1], (cz + 0.158) - leg_pivot[2]])
    ref_tip = np.array([cx - leg_pivot[0], 0.018 - leg_pivot[1], (cz + 0.115) - leg_pivot[2]], dtype=np.float32)
    for i in range(n_arch):
        ni = (i + 1) % n_arch
        pal = 13 if i == 0 else 12
        add_oriented_face([tip_idx, toe_ring_bases[-1] + i, toe_ring_bases[-1] + ni], pal, ref_tip)

    return local_verts, local_faces, local_pals


def _append_swept_hair_lock(local_verts, local_faces, local_pals, centers, radii_wh, pal_per_ring):
    """Appends a watertight faceted 6-sided sculpted low-poly chibi hair lock swept along 3D centerline points."""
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
        ref = np.array([0.0, 0.0, 1.0], dtype=np.float32)
        u = np.cross(ref, t)
        ul = float(np.linalg.norm(u))
        u = (u / ul) if ul >= 1e-4 else np.array([1.0, 0.0, 0.0], dtype=np.float32)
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


def compute_spherical_head_normals(v_arr):
    """SOP Anime Spherical Normal Transfer for Part_Head.obj (artifact-free cheek shading!)."""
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


def deform_round_bob_crown(verts_list, crown_x_boost=0.115, crown_y_lift=0.015, lower_tuck=0.085):
    """
    Reshapes Tripo's pinched triangular upper hair crown into Chu2u's signature round, plush apple/egg bob
    (plumping the upper temples y=0.28..0.46 while tucking the wide A-frame lower flare softly inward!).
    """
    for p in verts_list:
        x, y, z = p[0], p[1], p[2]
        bell_x = math.exp(-((y - 0.375) / 0.108) ** 2)
        x_scale = 1.0 + crown_x_boost * bell_x
        z_scale = 1.0 + 0.055 * bell_x

        if y < 0.20 and abs(x) > 0.16:
            low_t = min(1.0, max(0.0, (0.20 - y) / 0.20))
            outer_t = min(1.0, max(0.0, (abs(x) - 0.16) / 0.14))
            x_scale -= lower_tuck * low_t * outer_t

        shoulder_w = math.exp(-((y - 0.40) / 0.095) ** 2) * min(1.0, max(0.0, (abs(x) - 0.04) / 0.18))
        p[0] = x * x_scale
        p[1] = y + crown_y_lift * shoulder_w
        p[2] = z * z_scale


def mount_chu2u_sculpted_egg_head(shared_dir, out_dir, z_offset=-0.042):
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
            y_new = y + jaw_w * (0.013 * (nx ** 1.60) - 0.0015 * (1.0 - nx ** 1.40))
            if z > 0.06:
                z_new = z - 0.007 * jaw_w * (nx ** 1.80)

        v_arr[i, 0] = x_new
        v_arr[i, 1] = y_new
        v_arr[i, 2] = z_new + z_offset

    vn_arr = compute_spherical_head_normals(v_arr)
    out_l = ["# Chu2uAlien Midpoint Baby-Oval Chibi Head (Option 3A, SOP Spherical Normals)\n"]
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


def append_plush_cheek_wrapping_sidelocks(local_verts, local_faces, local_pals, z_face_front=0.240, lower_pal=1):
    """
    Sculpts clean, bright silver-white airy cheek-framing side-locks (鬓发) matching chu2u_official_01_techwear_jacket.png
    & Chu2u_AlienJacket_Stage0A_ClayLowPoly_LookDev.jpg:
      - ZERO dark purple blotches on front bangs/cheeks (pure luminous HairSilver!)
      - Stays cleanly outside cheeks & eyes so her bare face stays bright, cute, and unpinched!
      - Curves gracefully inward ONLY along the lower jawline to frame her midpoint baby-oval chin!
    """
    for sign in (-1.0, 1.0):
        extra_drop = 0.014 if sign > 0 else 0.0

        # 1. Primary Inner Cheek-Framing Side-Lock (bright HairSilver, open cheeks, soft lower jaw hug!)
        inner_centers = [
            (sign * 0.204,  0.312, z_face_front - 0.050),
            (sign * 0.218,  0.212, z_face_front - 0.018),
            (sign * 0.212,  0.108, z_face_front - 0.010),
            (sign * 0.184,  0.022, z_face_front - 0.020),
            (sign * 0.146, -0.030 - extra_drop, z_face_front - 0.038),
        ]
        inner_radii = [
            (0.024, 0.020), (0.029, 0.024), (0.027, 0.022), (0.021, 0.018), (0.010, 0.009),
        ]
        _append_swept_hair_lock(local_verts, local_faces, local_pals, inner_centers, inner_radii, [1, 1, 1, 1, lower_pal])

        # 2. Mid Fluffy Round-Bob Volume Lock (pure HairSilver, preserves Stage 0A fluffy anime bob silhouette!)
        mid_centers = [
            (sign * 0.232,  0.322, z_face_front - 0.102),
            (sign * 0.262,  0.212, z_face_front - 0.085),
            (sign * 0.252,  0.102, z_face_front - 0.080),
            (sign * 0.214,  0.018, z_face_front - 0.084),
            (sign * 0.172, -0.026, z_face_front - 0.092),
        ]
        mid_radii = [
            (0.034, 0.032), (0.042, 0.038), (0.038, 0.034), (0.028, 0.026), (0.012, 0.011),
        ]
        _append_swept_hair_lock(local_verts, local_faces, local_pals, mid_centers, mid_radii, [1, 1, 1, 1, 1])

        # 3. Rear-Jaw Ear-Cover Round Lock (pure HairSilver outer, ultra-subtle lilac whisper only at rear lower tip!)
        rear_centers = [
            (sign * 0.228,  0.295, z_face_front - 0.172),
            (sign * 0.248,  0.178, z_face_front - 0.165),
            (sign * 0.232,  0.070, z_face_front - 0.155),
            (sign * 0.194, -0.010, z_face_front - 0.148),
        ]
        rear_radii = [
            (0.036, 0.038), (0.040, 0.042), (0.034, 0.036), (0.014, 0.015),
        ]
        _append_swept_hair_lock(local_verts, local_faces, local_pals, rear_centers, rear_radii, [1, 1, 1, 2])


def merge_world_part_from_segments(base_verts, base_faces, base_pals, piv, extra_verts_local, extra_faces, extra_pals):
    """Combines sliced world-origin local vertices/faces with extra world-indexed faces."""
    lv = [list(p) for p in base_verts]
    lf = [list(f) for f in base_faces]
    lp = [int(p) for p in base_pals]
    v_off = len(lv)
    lv.extend(extra_verts_local)
    for fa, pal in zip(extra_faces, extra_pals):
        lf.append([vi + v_off for vi in fa])
        lp.append(int(pal))
    return lv, lf, lp


def process_chu2u_alien(
    obj_path,
    tex_path,
    out_dir,
    total_height=1.265,
    hair_scale_x=0.955,
    hair_scale_y=1.000,
    hair_scale_z=1.01,
    head_lift_y=0.015,
    canonical_z_off=-0.042,
):
    os.makedirs(out_dir, exist_ok=True)
    V_raw, UV, faces, face_uvs = load_obj(obj_path)
    tex = load_rgb_image(tex_path)

    V, _ = transform_raw_to_unity(V_raw, total_height)
    comps, vert_to_comp = find_connected_components(len(V), faces)
    face_adj = build_face_adjacency(faces)

    comp_face_ids = defaultdict(list)
    for fi, fa in enumerate(faces):
        comp_face_ids[vert_to_comp[fa[0]]].append(fi)

    # Center anatomical spine strictly on X=0, Z=0 using the two symmetric orange sock columns (c01 calves Y in [0.14..0.32])!
    c01_pts = V[comps[1]]
    calf_pts = c01_pts[(c01_pts[:, 1] >= 0.14) & (c01_pts[:, 1] <= 0.32)]
    V[:, 0] -= float(calf_pts[:, 0].mean())
    V[:, 2] -= float(calf_pts[:, 2].mean())

    # Inspect connected islands
    island_info = {}
    for cid, vs in enumerate(comps):
        pts = V[vs]
        fids = comp_face_ids[cid]
        cols = [sample_face_rgb(fi, UV, face_uvs, tex) for fi in fids[::max(1, len(fids) // 50)]]
        med_rgb = np.median(cols, axis=0) if cols else np.array([128, 128, 128])
        island_info[cid] = {
            "verts": vs,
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
            "nverts": len(vs),
        }

    # Semantic classification of faces (before oblique shoulder cut & multi-segment chain slicing)
    part_faces = defaultdict(list)
    part_face_pals = defaultdict(list)
    c00_body_faces = []
    c00_body_pals = []
    c01_all_faces = []
    c01_all_pals = []
    dropped_cids = set()

    # Scale-relative vertical cut thresholds
    y_neck_cut = 0.652 * (total_height / 1.32)   # ~0.625m (clean neck pinch in c00!)
    y_tie_cut  = 0.662 * (total_height / 1.32)   # ~0.634m (separates green/blue cat hair ties from twin-tails!)
    y_hip_cut  = 0.352 * (total_height / 1.32)   # ~0.337m (separates white shorts pelvis from orange sock legs!)

    for cid, info in island_info.items():
        ymin, ymax, yc = info["ymin"], info["ymax"], info["yc"]
        xc, zc = info["xc"], info["zc"]
        r, g, b = [float(x) for x in info["rgb"]]
        n = info["nverts"]
        fids = info["fids"]

        # ---------------------------------------------------------------------
        # 1. DROP floating detached duplicate rear plug (c10 + c41, c46, c47, c48: Zc < -0.40)
        # ---------------------------------------------------------------------
        if zc < -0.40 and ymax < 0.25:
            dropped_cids.add(cid)
            continue

        # ---------------------------------------------------------------------
        # 2. MAIN COMBINED BODY + SLEEVES + HAIR + RAW HEAD (c00)
        # ---------------------------------------------------------------------
        if cid == 0:
            # First classify upper head/hair faces (Y >= y_neck_cut) into raw_face (DROP!) vs Hair (KEEP!)
            upper_fids = [fi for fi in fids if float(V[faces[fi], 1].mean()) >= y_neck_cut]
            lower_fids = [fi for fi in fids if float(V[faces[fi], 1].mean()) < y_neck_cut]

            is_raw_face = {}
            for fi in upper_fids:
                fa = faces[fi]
                fc = V[fa].mean(axis=0)
                fr, fg, fb = [int(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
                fn = np.cross(V[fa[1]] - V[fa[0]], V[fa[2]] - V[fa[0]])
                fn_l = float(np.linalg.norm(fn))
                fn_y = float(fn[1] / fn_l) if fn_l > 1e-8 else 0.0

                # Strict front face envelope (never touches outer hair locks |X|>0.205 or bangs overhanging Z>0.235)
                in_face_env = (abs(fc[0]) <= 0.205 and y_neck_cut <= fc[1] <= 0.945 and 0.015 <= fc[2] <= 0.232)
                is_warm_skin = ((fr - fb) >= 9 and fr >= 165)
                is_baked_eye = (
                    fc[2] >= 0.145 and abs(fc[0]) <= 0.175 and 0.70 <= fc[1] <= 0.92 and
                    ((fb - fr) >= 16 and fr < 190 or (fr < 135 and fg < 135 and fb < 170))
                )
                is_sclera = (
                    fc[2] >= 0.165 and abs(fc[0]) <= 0.165 and 0.72 <= fc[1] <= 0.89 and
                    fr > 205 and fg > 205 and fb > 205
                )
                is_chin_under = (
                    abs(fc[0]) <= 0.170 and fc[1] <= 0.725 and fc[2] >= 0.010 and fn_y < -0.22
                )
                is_neck_stem = (abs(fc[0]) <= 0.125 and fc[1] <= y_neck_cut + 0.068 and fc[2] >= -0.065)

                is_raw_face[fi] = bool((in_face_env and (is_warm_skin or is_baked_eye or is_sclera or is_chin_under)) or is_neck_stem)

            # 2-pass majority smoothing strictly within upper_fids to avoid stray boundary triangles
            for _ in range(2):
                upd = {}
                for fi in upper_fids:
                    nbs = [nb for nb in face_adj[fi] if nb in is_raw_face]
                    if len(nbs) >= 2:
                        fcnt = sum(1 for nb in nbs if is_raw_face[nb])
                        if is_raw_face[fi] and fcnt == 0:
                            upd[fi] = False
                        elif (not is_raw_face[fi]) and fcnt >= max(2, len(nbs) - 1):
                            fc = V[faces[fi]].mean(axis=0)
                            if abs(fc[0]) <= 0.200 and fc[1] <= 0.920 and fc[2] <= 0.225:
                                upd[fi] = True
                is_raw_face.update(upd)

            for fi in upper_fids:
                if is_raw_face[fi]:
                    continue  # DROPPED -> replaced cleanly by _Shared/Canonical_Head + Canonical_FacePlate!
                fa = faces[fi]
                fc = V[fa].mean(axis=0)
                fr, fg, fb = [float(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
                # Pure silver-white front hair/bangs (ZERO front purple streaks — matches official techwear art!);
                # reserve ultra-soft pale silver-lilac (pal=2) strictly for the BACK lower underside shadow (Z < -0.02)!
                is_back_under = (fc[2] < -0.02 and fc[1] < 0.78 and fb > fg + 10 and fb > fr + 4 and fr < 208)
                part_faces["Hair"].append(fa)
                part_face_pals["Hair"].append(2 if is_back_under else 1)

            # Lower c00 faces (Y < y_neck_cut): techwear jacket torso + oversized flared sleeves!
            for fi in lower_fids:
                fa = faces[fi]
                fc = V[fa].mean(axis=0)
                fr, fg, fb = [float(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
                lum = (fr + fg + fb) / 3.0
                if lum < 102:
                    pal = 14  # TechCharcoal (cloud-wave hem, chest/back/sleeve dark borders)
                elif fc[1] < 0.375 and (fg - fb) >= 24 and fg > 118 and abs(fc[0]) < 0.22:
                    pal = 7   # LimeAccent (bottom hem trim & cloud-wave UFO emblems!)
                elif (fg - fr) >= 8 and (fg - fb) >= 8 and fg > 88:
                    pal = 6   # SageStrap (double sage-green sleeve straps!)
                elif fc[1] < 0.44 and abs(fc[0]) < 0.11 and fc[2] > 0.04 and lum < 195:
                    pal = 5   # ShortsCream (inner white shorts/lining peeking inside jacket opening)
                elif lum < 145 and (fg - fb) >= 12:
                    pal = 6   # Shadowed SageStrap
                else:
                    pal = 4   # JacketWhite
                c00_body_faces.append(fa)
                c00_body_pals.append(pal)
            continue

        # ---------------------------------------------------------------------
        # 3. LEGS + SHORTS PELVIS (c01)
        # ---------------------------------------------------------------------
        if cid == 1:
            for fi in fids:
                fa = faces[fi]
                fc = V[fa].mean(axis=0)
                if fc[1] >= y_hip_cut:
                    fr, fg, fb = [float(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
                    lum = (fr + fg + fb) / 3.0
                    pal = 14 if lum < 95 else (0 if (fr - fb > 18 and fc[1] < y_hip_cut + 0.03) else 5)
                    part_faces["Torso"].append(fa)
                    part_face_pals["Torso"].append(pal)
                else:
                    if fc[1] < 0.016:
                        pal = 13  # SockShade (soft caramel underside)
                    elif fc[1] > 0.264:
                        pal = 0   # SkinIvory upper bare thigh peek (above crisp double white sock stripes!)
                    else:
                        pal = 12  # SockCaramel
                    c01_all_faces.append(fa)
                    c01_all_pals.append(pal)
            continue

        # ---------------------------------------------------------------------
        # 4. LONG LOW TWIN-TAILS + GREEN/BLUE CAT HAIR TIES (c02 Right, c03 Left)
        # ---------------------------------------------------------------------
        if cid in (2, 3):
            is_left = (xc > 0.0)
            tt_key = "TwinTailL" if is_left else "TwinTailR"
            tie_pal = 8 if is_left else 6  # CatBlue (left) vs SageStrap (right)
            tt_ymin = ymin
            tt_span = max(1e-5, y_tie_cut - tt_ymin)
            for fi in fids:
                fa = faces[fi]
                fc = V[fa].mean(axis=0)
                if fc[1] >= y_tie_cut:
                    part_faces["HeadAcc"].append(fa)
                    part_face_pals["HeadAcc"].append(tie_pal)
                else:
                    fr, fg, fb = [float(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
                    t = (fc[1] - tt_ymin) / tt_span
                    if t < 0.22:
                        pal = 3   # HairLimeTip
                    elif t < 0.34:
                        pal = 7   # LimeAccent soft transition
                    elif fb > fg + 8 and fb > fr + 3 and fr < 205:
                        pal = 2   # HairLavUnder inner twin-tail shading
                    else:
                        pal = 1   # HairSilver
                    part_faces[tt_key].append(fa)
                    part_face_pals[tt_key].append(pal)
            continue

        # ---------------------------------------------------------------------
        # 5. OFF-SHOULDER BLACK PADDED COLLAR + GREEN STRIPE (c04) -> Torso
        # ---------------------------------------------------------------------
        if cid == 4:
            c4_ymin, c4_ymax = ymin, ymax
            c4_ymid = c4_ymin + 0.64 * (c4_ymax - c4_ymin)
            for fi in fids:
                fa = faces[fi]
                fc = V[fa].mean(axis=0)
                fr, fg, fb = [float(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
                is_stripe = (fg > fr + 3 and fg > fb + 3 and fg > 44) or (abs(fc[1] - c4_ymid) < 0.011 and abs(fc[2]) > 0.04)
                part_faces["Torso"].append(fa)
                part_face_pals["Torso"].append(6 if is_stripe else 14)
            continue

        # ---------------------------------------------------------------------
        # 6. ALL HEAD ACCESSORIES (NEVER DROP GREEN CAT CLIP OR BOBBY PIN!)
        #    c06 (ahoge), c18 (star), c19/c20 (blue bases), c26/c27/c05 (stems+sprout),
        #    c25 (green cat clip), c22 (bobby pin)
        # ---------------------------------------------------------------------
        if ymin >= 0.88:
            for fi in fids:
                fa = faces[fi]
                if cid == 6:
                    pal = 1   # HairSilver center ahoge loop
                elif cid == 18 or (r > 185 and g > 150 and b < 120):
                    pal = 10  # StarYellow
                elif cid in (19, 20) or (b > r + 20 and b > g + 20):
                    pal = 9   # AntennaBlue bases
                elif cid == 22 or ((r + g + b) / 3.0 < 70):
                    pal = 14  # TechCharcoal bangs bobby pin!
                else:
                    pal = 6   # SageStrap (c25 green cat bangs clip + c26/c27/c05 stems & sprout leaf!)
                part_faces["HeadAcc"].append(fa)
                part_face_pals["HeadAcc"].append(pal)
            continue

        # ---------------------------------------------------------------------
        # 7. PURPLE ELECTRIC CORD TAIL + CONNECTED GREEN 2-PRONG PLUG + PRONGS
        #    c07 (cord), c17 (plug body), c42..c45 (4 metal prongs)
        # ---------------------------------------------------------------------
        if cid == 7 or (cid == 17) or (ymax < 0.12 and zc < -0.05 and xc > 0.12):
            for fi in fids:
                fa = faces[fi]
                if cid == 7:
                    pal = 11  # WirePurple cord
                elif cid == 17:
                    pal = 6   # SageStrap green plug housing
                else:
                    pal = 15  # ProngSilver 2-prong metal tips
                part_faces["Tail"].append(fa)
                part_face_pals["Tail"].append(pal)
            continue

        # ---------------------------------------------------------------------
        # 8. SLEEVE CUFF HANGING BLACK LOOPS & SLEEVE BUCKLES -> ArmL / ArmR!
        #    (c08..c16, c28, c31, c32, c33, c34, c39, c40)
        # ---------------------------------------------------------------------
        if abs(xc) >= 0.195 and ymax < 0.62:
            akey = "ArmL" if xc > 0.0 else "ArmR"
            is_sage_buckle = (g > r + 10 and g > b + 10 and g > 105)
            pal = 6 if is_sage_buckle else 14
            for fi in fids:
                part_faces[akey].append(faces[fi])
                part_face_pals[akey].append(pal)
            continue

        # ---------------------------------------------------------------------
        # 9. TORSO JACKET STRAPS, CHEST BUCKLE & LIME DIAGONAL POCKET TRIMS
        #    (c21 chest buckle, c23/c24 pocket trims, c29/c30/c35..c38 straps)
        # ---------------------------------------------------------------------
        if ymax < 0.68 and abs(xc) < 0.195:
            for fi in fids:
                fa = faces[fi]
                fr, fg, fb = [float(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
                if cid in (23, 24) or (fg > fb + 22 and fg > 145):
                    pal = 7   # LimeAccent diagonal pocket trims
                elif cid == 21 and fg > fr + 4 and fg > fb + 4:
                    pal = 6   # SageStrap center chest buckle clasp
                else:
                    pal = 14  # TechCharcoal vertical/collar straps
                part_faces["Torso"].append(fa)
                part_face_pals["Torso"].append(pal)
            continue

        print(f"  [WARN] Unclassified island cid={cid} nv={n} xc={xc:+.3f} yc={yc:+.3f} zc={zc:+.3f} rgb=({r:.0f},{g:.0f},{b:.0f})")
        for fi in fids:
            part_faces["Torso"].append(faces[fi])
            part_face_pals["Torso"].append(4)

    # =========================================================================
    # SOP v3.0 DOWNSTREAM ENGINE OVERHEAD ADAPTATION:
    #   - Align Hair + HeadAcc + TwinTails around shared _Shared/Canonical_Head.obj
    #     (Chin Y = 0.675m, Hair Top = 1.18m, Hair W ~ 0.684m, +4.0cm bangs clearance!)
    #   - Cleanly tuck tail root under back hem, lift plug off floor (+0.090m), thicken cord!
    # =========================================================================
    # Clean breathing gap between soft chin and black padded jacket collar (chin_y = 0.686m, matching Stage 0A!)
    chin_y = 0.686
    head_pivot_y = chin_y

    head_group_vs = sorted({
        vi for p in ("Hair", "HeadAcc", "TwinTailL", "TwinTailR")
        for fa in part_faces[p] for vi in fa
    })
    for vi in head_group_vs:
        V[vi, 0] *= hair_scale_x
        V[vi, 1] = chin_y + head_lift_y + (V[vi, 1] - chin_y) * hair_scale_y
        V[vi, 2] *= hair_scale_z

    # Ensure bangs green cat clip (c25) & black bobby pin (c22) sit crisply proud on the front bangs
    # with zero z-fighting and unmistakable silhouette at 53 px/m!
    for clip_cid in (25, 22):
        if clip_cid < len(comps):
            for vi in comps[clip_cid]:
                V[vi, 2] += 0.010

    # Refine Tail (c07 + c17 + c42..c45):
    #   1) Gently tuck root down under lower back jacket hem (Y ~ 0.36m instead of poking mid-back!)
    #   2) Smoothly lift outer tail & sage-green 2-prong plug (+0.095m) so plug hovers cleanly above ground!
    #   3) Smooth radial normal thickening (+0.005m) on cord so 2px bold read at 53 px/m!
    tail_vs = sorted({vi for fa in part_faces["Tail"] for vi in fa})
    if tail_vs:
        c07_vs = set(comps[7])
        # Root is the highest-Y, largest-Z end of c07
        c07_pts_init = V[list(c07_vs)]
        root_sorted = sorted(c07_pts_init, key=lambda p: (-p[1] - p[2] * 1.2))
        t_root_init = np.mean(root_sorted[:4], axis=0)

        for vi in tail_vs:
            rel = V[vi] - t_root_init
            # Distance progress from root toward plug end (max dist ~ 0.42m)
            dist = float(np.linalg.norm(rel))
            t_prog = np.clip(dist / 0.38, 0.0, 1.0)
            # Tuck root cleanly down underneath back cloud-wave hem (Y ~ 0.335m instead of poking mid-back!)
            tuck_y = -0.118 * ((1.0 - np.clip(t_prog / 0.56, 0.0, 1.0)) ** 1.35)
            # Lift outer plug (+0.095m at t=1) so green 2-prong plug clears floor & socks!
            lift_y = 0.098 * (t_prog ** 1.15)
            V[vi, 1] += tuck_y + lift_y

        # Radial normal thickening strictly on purple cord c07
        t_vn = defaultdict(lambda: np.zeros(3, dtype=np.float32))
        for fa in part_faces["Tail"]:
            if fa[0] not in c07_vs:
                continue
            p0, p1, p2 = V[fa[0]], V[fa[1]], V[fa[2]]
            n = np.cross(p1 - p0, p2 - p0)
            nl = float(np.linalg.norm(n))
            if nl > 1e-8:
                n /= nl
                for vi in fa:
                    t_vn[vi] += n
        for vi in c07_vs:
            n = t_vn[vi]
            nl = float(np.linalg.norm(n))
            if nl > 1e-8:
                V[vi] += (n / nl) * 0.0052

    # =========================================================================
    # CLEAN OBLIQUE SHOULDER PLANE CUTS FOR OVERSIZED FLARED SLEEVES (ArmL / ArmR)
    # Using mesh_slicer_common's exact Sutherland-Hodgman plane slicer so:
    #   - Torso gets clean watertight shoulder caps (width ~ 0.38m -> headw/bodyw ~ 1.80x!)
    #   - ArmL & ArmR keep 100% of the huge white flared sleeves + straps + tucked ball shoulder collars!
    # =========================================================================
    sc_r = total_height / 1.32
    # Oblique shoulder seam: at Y=0.56*sc_r -> |X|=0.158*sc_r; at Y=0.33*sc_r -> |X|=0.210*sc_r
    # Plane normal pointing from Torso into ArmL (+X, +Y tilt): n = (0.975, 0.222, 0)
    # Check dot(p, n) at (0.158, 0.56): 0.975*0.158 + 0.222*0.56 = 0.154 + 0.124 = 0.278 (* sc_r)
    # Check dot(p, n) at (0.210, 0.33): 0.975*0.210 + 0.222*0.33 = 0.205 + 0.073 = 0.278 (* sc_r)  <-- EXACT!
    n_armL = np.array([ 0.975, 0.222, 0.0], dtype=np.float32)
    n_armL /= float(np.linalg.norm(n_armL))
    d_armL = 0.278 * sc_r

    n_armR = np.array([-0.975, 0.222, 0.0], dtype=np.float32)
    n_armR /= float(np.linalg.norm(n_armR))
    d_armR = 0.278 * sc_r

    # Slice c00_body into (Torso_plus_R, ArmL_sleeve) first, then slice Torso_plus_R into (Torso_core, ArmR_sleeve)!
    armL_split = msc.slice_part_into_chain(
        V, c00_body_faces, c00_body_pals,
        root_pivot_rh=np.array([0.0, 0.34, 0.0], dtype=np.float32),
        cut_planes=[(n_armL, d_armL)],
        overlap_depth=0.034,
    )
    # Reconstruct world verts/faces for Torso_plus_R (seg 0) to slice off ArmR!
    seg0_piv = armL_split[0]["pivot_rh"]
    V_t0 = np.array(armL_split[0]["verts"], dtype=np.float32) + seg0_piv[None, :]
    armR_split = msc.slice_part_into_chain(
        V_t0, armL_split[0]["faces"], armL_split[0]["pals"],
        root_pivot_rh=seg0_piv,
        cut_planes=[(n_armR, d_armR)],
        overlap_depth=0.034,
    )

    torso_seg = armR_split[0]
    armL_seg = armL_split[1]
    armR_seg = armR_split[1]

    # Compute exact anatomical shoulder pivots for ArmL / ArmR (top-inner center of shoulder cut!)
    armL_world = np.array(armL_seg["verts"], dtype=np.float32) + armL_seg["pivot_rh"][None, :]
    armR_world = np.array(armR_seg["verts"], dtype=np.float32) + armR_seg["pivot_rh"][None, :]
    al_top = armL_world[armL_world[:, 1] >= armL_world[:, 1].max() - 0.07]
    ar_top = armR_world[armR_world[:, 1] >= armR_world[:, 1].max() - 0.07]
    p_armL = np.array([float(al_top[:, 0].min() + 0.015), float(al_top[:, 1].mean() - 0.010), float(al_top[:, 2].mean())], dtype=np.float32)
    p_armR = np.array([float(ar_top[:, 0].max() - 0.015), float(ar_top[:, 1].mean() - 0.010), float(ar_top[:, 2].mean())], dtype=np.float32)

    # Compute exact sleeve cuff opening centers for HandLSocket / HandRSocket!
    # Lowest 0.05m of white sleeve geometry (EXCLUDING the dangling black cuff loops!)
    al_cuff = armL_world[armL_world[:, 1] <= armL_world[:, 1].min() + 0.055]
    ar_cuff = armR_world[armR_world[:, 1] <= armR_world[:, 1].min() + 0.055]
    handL_world = al_cuff.mean(axis=0)
    handR_world = ar_cuff.mean(axis=0)

    # Split c01 legs into LegL (X > 0) & LegR (X < 0) with clean hip caps (clamp stray crotch bridge verts to |X|>=0.012)!
    legL_faces, legL_pals, legR_faces, legR_pals = [], [], [], []
    for fa, pal in zip(c01_all_faces, c01_all_pals):
        if float(V[fa, 0].mean()) >= 0.0:
            legL_faces.append(fa)
            legL_pals.append(pal)
        else:
            legR_faces.append(fa)
            legR_pals.append(pal)
    for fa in legL_faces:
        for vi in fa:
            if V[vi, 0] < 0.012:
                V[vi, 0] = 0.012
    for fa in legR_faces:
        for vi in fa:
            if V[vi, 0] > -0.012:
                V[vi, 0] = -0.012

    def bounds_of_faces(flist):
        vset = sorted({vi for fa in flist for vi in fa})
        pts = V[vset]
        return pts.min(axis=0), pts.max(axis=0), pts.mean(axis=0), pts

    ll_min, ll_max, ll_avg, ll_pts = bounds_of_faces(legL_faces)
    lr_min, lr_max, lr_avg, lr_pts = bounds_of_faces(legR_faces)
    _, _, _, tail_pts_final = bounds_of_faces(part_faces["Tail"])

    # Tail root (highest-Y, largest-Z end of c07 after tucking!)
    c07_pts_final = V[comps[7]]
    tail_sorted_f = sorted(c07_pts_final, key=lambda p: (-p[1] - p[2] * 1.2))
    tail_root = np.mean(tail_sorted_f[:4], axis=0)

    twintail_roots = {}
    for tt_name in ("TwinTailL", "TwinTailR"):
        tt_vs = sorted({vi for fa in part_faces[tt_name] for vi in fa})
        pts = V[tt_vs]
        ymax_tt = float(pts[:, 1].max())
        top_pts = pts[pts[:, 1] >= ymax_tt - 0.032]
        twintail_roots[tt_name] = top_pts.mean(axis=0) if len(top_pts) else pts.mean(axis=0)

    torso_world_all = np.array(torso_seg["verts"], dtype=np.float32) + torso_seg["pivot_rh"][None, :]
    t_ymin = float(torso_world_all[:, 1].min())

    pivots = {
        "Torso":     [0.0, float(t_ymin + 0.035), 0.0],
        "Head":      [0.0, float(head_pivot_y), 0.0],
        "Hair":      [0.0, float(head_pivot_y), 0.0],
        "HeadAcc":   [0.0, float(head_pivot_y), 0.0],
        "FacePlate": [0.0, float(head_pivot_y), 0.0],
        "TwinTailL": [float(x) for x in twintail_roots["TwinTailL"]],
        "TwinTailR": [float(x) for x in twintail_roots["TwinTailR"]],
        "ArmL":      [float(p_armL[0]), float(p_armL[1]), float(p_armL[2])],
        "ArmR":      [float(p_armR[0]), float(p_armR[1]), float(p_armR[2])],
        "LegL":      [ 0.088, 0.346, 0.006],
        "LegR":      [-0.088, 0.346, 0.006],
        "Tail":      [float(tail_root[0]), float(tail_root[1]), float(tail_root[2])],
    }

    # Explicit sleeve cuff socket positions (in ArmL / ArmR local space -> converted to Unity LH!)
    handL_local_rh = handL_world - p_armL
    handR_local_rh = handR_world - p_armR

    manifest = {
        "character": "Chu2uAlien",
        "height_meters": round(float(V[:, 1].max() - V[:, 1].min()), 4),
        "pivots_obj_rh": {k: [round(x, 5) for x in v] for k, v in pivots.items()},
        "pivots_unity_lh": {k: [round(-v[0], 5), round(v[1], 5), round(v[2], 5)] for k, v in pivots.items()},
        "sockets_local_unity_lh": {
            "HandL": [round(float(-handL_local_rh[0]), 5), round(float(handL_local_rh[1]), 5), round(float(handL_local_rh[2]), 5)],
            "HandR": [round(float(-handR_local_rh[0]), 5), round(float(handR_local_rh[1]), 5), round(float(handR_local_rh[2]), 5)],
        },
        "spring_tips_unity_lh": {},
        "parts": {},
    }

    def collect_world_faces_local(flist, plist, piv_arr):
        old_to_new = {}
        lv, lf, lp = [], [], []
        for fa, pal in zip(flist, plist):
            nfa = []
            for vi in fa:
                if vi not in old_to_new:
                    old_to_new[vi] = len(lv)
                    lv.append((V[vi] - piv_arr).tolist())
                nfa.append(old_to_new[vi])
            lf.append(nfa)
            lp.append(int(pal))
        return lv, lf, lp

    # --- Emit Torso (sliced torso_seg + collar/straps/pockets/shorts + clean SkinIvory neck cylinder!) ---
    piv_torso = np.array(pivots["Torso"], dtype=np.float32)
    t_lv = [(np.array(p, dtype=np.float32) + torso_seg["pivot_rh"] - piv_torso).tolist() for p in torso_seg["verts"]]
    t_lf = [list(f) for f in torso_seg["faces"]]
    t_lp = [int(p) for p in torso_seg["pals"]]
    ex_lv, ex_lf, ex_lp = collect_world_faces_local(part_faces["Torso"], part_face_pals["Torso"], piv_torso)
    t_lv, t_lf, t_lp = merge_world_part_from_segments(t_lv, t_lf, t_lp, piv_torso, ex_lv, ex_lf, ex_lp)
    # Clean slender SkinIvory neck stem connecting collar up into Canonical_Head base (zero gap, Body H ~ 0.722m!)
    append_cylinder(t_lv, t_lf, t_lp, piv_torso, 0.0, 0.005, 0.610, 0.722, 0.040, 0.036, pal_idx=0, sides=10)
    write_part_obj(os.path.join(out_dir, "Part_Torso.obj"), t_lv, t_lf, t_lp)
    manifest["parts"]["Torso"] = {"file": "Part_Torso.obj", "verts": len(t_lv), "polys": len(t_lf), "tris": sum(len(f) - 2 for f in t_lf)}

    # --- Emit ArmL & ArmR (oversized flared white sleeves + straps + hanging black cuff loops!) ---
    for akey, aseg, apiv in (("ArmL", armL_seg, p_armL), ("ArmR", armR_seg, p_armR)):
        a_lv = [(np.array(p, dtype=np.float32) + aseg["pivot_rh"] - apiv).tolist() for p in aseg["verts"]]
        a_lf = [list(f) for f in aseg["faces"]]
        a_lp = [int(p) for p in aseg["pals"]]
        ex_lv, ex_lf, ex_lp = collect_world_faces_local(part_faces[akey], part_face_pals[akey], apiv)
        a_lv, a_lf, a_lp = merge_world_part_from_segments(a_lv, a_lf, a_lp, apiv, ex_lv, ex_lf, ex_lp)
        write_part_obj(os.path.join(out_dir, f"Part_{akey}.obj"), a_lv, a_lf, a_lp)
        manifest["parts"][akey] = {"file": f"Part_{akey}.obj", "verts": len(a_lv), "polys": len(a_lf), "tris": sum(len(f) - 2 for f in a_lf)}

    # --- Emit Hair & HeadAcc (round apple-egg bob crown + clean silver-white cheek-wrapping side-locks, NO glasses!) ---
    for pname in ("Hair", "HeadAcc"):
        piv_p = np.array(pivots[pname], dtype=np.float32)
        lv, lf, lp = collect_world_faces_local(part_faces[pname], part_face_pals[pname], piv_p)
        if pname == "Hair":
            deform_round_bob_crown(lv, crown_x_boost=0.115, crown_y_lift=0.015, lower_tuck=0.035)
            append_plush_cheek_wrapping_sidelocks(lv, lf, lp, z_face_front=0.240, lower_pal=1)
        elif pname == "HeadAcc":
            deform_round_bob_crown(lv, crown_x_boost=0.115, crown_y_lift=0.015, lower_tuck=0.020)
        write_part_obj(os.path.join(out_dir, f"Part_{pname}.obj"), lv, lf, lp)
        manifest["parts"][pname] = {"file": f"Part_{pname}.obj", "verts": len(lv), "polys": len(lf), "tris": sum(len(f) - 2 for f in lf)}

    # --- Emit LegL & LegR (Unified Chu2u SOP v3.0 Option-A plush orange OTK socks + slender bare thighs + black garters!) ---
    for lkey, leg_cx in (("LegL", 0.088), ("LegR", -0.088)):
        piv_l = np.array(pivots[lkey], dtype=np.float32)
        lv, lf, lp = build_plush_shoeless_leg(piv_l, cx=leg_cx, cz=0.006, hip_top_y=0.356)
        write_part_obj(os.path.join(out_dir, f"Part_{lkey}.obj"), lv, lf, lp)
        manifest["parts"][lkey] = {"file": f"Part_{lkey}.obj", "verts": len(lv), "polys": len(lf), "tris": sum(len(f) - 2 for f in lf)}

    # --- Emit multi-segment PixelSpringBone chains: 3-seg TwinTailL/R & 2-seg Tail! ---
    def emit_chained_part(base_name, flist, plist, root_piv, cut_planes, overlap=0.038):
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
            write_part_obj(obj_file, seg["verts"], seg["faces"], seg["pals"])
            manifest["parts"][seg_key] = {
                "file": f"Part_{seg_key}.obj",
                "verts": len(seg["verts"]),
                "polys": len(seg["faces"]),
                "tris": sum(len(fa) - 2 for fa in seg["faces"]),
            }

    for tt_name in ("TwinTailL", "TwinTailR"):
        tt_flist = part_faces[tt_name]
        tt_plist = list(part_face_pals[tt_name])
        tt_vs = sorted({vi for fa in tt_flist for vi in fa})
        tt_pts = V[tt_vs]
        y_top, y_bot = float(tt_pts[:, 1].max()), float(tt_pts[:, 1].min())
        y_c1 = y_top - 0.34 * (y_top - y_bot)
        y_c2 = y_top - 0.68 * (y_top - y_bot)
        emit_chained_part(
            tt_name, tt_flist, tt_plist,
            np.array(pivots[tt_name], dtype=np.float32),
            [([0.0, -1.0, 0.0], -y_c1), ([0.0, -1.0, 0.0], -y_c2)],
            overlap=0.036,
        )

    # 2-segment purple electric cord + green plug tail!
    # Cut cleanly halfway along the cord curve from root toward plug!
    tail_root_arr = np.array(pivots["Tail"], dtype=np.float32)
    plug_ctr = V[comps[17]].mean(axis=0)
    tail_dir = plug_ctr - tail_root_arr
    tail_dir_u = tail_dir / max(1e-6, float(np.linalg.norm(tail_dir)))
    tail_mid_pt = tail_root_arr + 0.50 * tail_dir
    tail_cut_d = float(np.dot(tail_mid_pt, tail_dir_u))
    emit_chained_part("Tail", part_faces["Tail"], list(part_face_pals["Tail"]), tail_root_arr, [(tail_dir_u, tail_cut_d)], overlap=0.024)

    # --- Mount SOP v3.0 Shared Canonical Head + FacePlate (UV Swatch 0 = SkinIvory, spherical normals!) ---
    shared_dir = os.path.normpath(os.path.join(out_dir, "..", "_Shared"))

    def mount_shared_obj(src_name, dst_name, z_offset):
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

    manifest["parts"]["Head"] = mount_chu2u_sculpted_egg_head(shared_dir, out_dir, canonical_z_off)
    manifest["parts"]["FacePlate"] = mount_shared_obj("Canonical_FacePlate.obj", "Part_FacePlate.obj", canonical_z_off)

    pal_path = os.path.join(out_dir, "Tex_Chu2uAlien_Palette.png")
    write_palette_png(pal_path)

    manifest_path = os.path.join(out_dir, "rig_manifest.json")
    with open(manifest_path, "w", encoding="utf-8") as mf:
        json.dump(manifest, mf, indent=2)

    print(f"PROCESSED_CHU2U_ALIEN_OK -> {out_dir}")
    print(f"Dropped islands (duplicate floating plug): {sorted(dropped_cids)}")
    print(f"Palette PNG: {os.path.getsize(pal_path)} B | Total parts: {len(manifest['parts'])}, Total tris: {sum(p['tris'] for p in manifest['parts'].values())}")
    print(f"Sockets (Arm-local Unity LH): {manifest['sockets_local_unity_lh']}")
    for k, info in manifest["parts"].items():
        print(f"  {k:12s}: verts={info['verts']:4d}, tris={info['tris']:4d}, pivot_unity={manifest['pivots_unity_lh'][k]}")


if __name__ == "__main__":
    base = os.path.join(
        os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
        "UnityProject", "Assets", "_Project", "Art", "Models", "Characters", "Chu2uAlien"
    )
    parser = argparse.ArgumentParser()
    parser.add_argument("--obj", default=os.path.join(base, "RawBaseline", "Mesh_Chu2uAlien_RawTripo.obj"))
    parser.add_argument("--tex", default=os.path.join(base, "RawBaseline", "Tex_Chu2uAlien_RawTripo.jpg"))
    parser.add_argument("--out", default=base)
    parser.add_argument("--height", type=float, default=1.265)
    parser.add_argument("--hair-scale-x", type=float, default=0.955)
    parser.add_argument("--hair-scale-y", type=float, default=1.000)
    parser.add_argument("--hair-scale-z", type=float, default=1.01)
    parser.add_argument("--head-lift", type=float, default=0.015)
    parser.add_argument("--canonical-z", type=float, default=-0.042)
    args = parser.parse_args()
    process_chu2u_alien(
        args.obj, args.tex, args.out,
        total_height=args.height,
        hair_scale_x=args.hair_scale_x,
        hair_scale_y=args.hair_scale_y,
        hair_scale_z=args.hair_scale_z,
        head_lift_y=args.head_lift,
        canonical_z_off=args.canonical_z,
    )
