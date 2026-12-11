#!/usr/bin/env python3
r"""
Tripo Smart Mesh P2 -> Modular Triple-Tier Low-Poly Mascot Pipeline for Manqu (满区 · 灰泽满标志性奶油分节蛆).

Strictly follows Chu2uDungeon Monster SOP v1.2, SOP v2.4 (ellipsoidal smooth normals +
16-color pure palette UV + conformal FacePlate + 12 FPS motion), and 4-Profile Outline
Architecture (_InternalOutlineMask = 0.25 SoftChromaticActor).

Outputs four clean asset packs under UnityProject/Assets/_Project/Art/Models/Characters/Manqu/:
  1. SharedHead/ (100% shared across Small, Large, and Giant for guaranteed visual unity!):
       - Part_Head.obj      : Pure warm chibi head + ears (ellipsoidal smooth normals, healed front face)
       - Part_Hair.obj      : Fluffy silver-grey bob hair & bangs (crisp low-poly crease normals, _StencilRef=4)
       - Part_SideTail.obj  : Character's LEFT curled short ponytail + bright crimson twin cherries +
                              pale mint ribbon & inner streak, pivoted at cherry-tie root for PixelSpringBone!
       - Part_FacePlate.obj : Conformal curved front face patch (+8.5mm outward), exact 1.35:1 UV aspect
       - Part_EmotionFX.obj : Upright billboard quad for 6-frame 12 FPS Sparkle / CryTears FX strips
  2. Small/ (Mini squat low-lying curled grub, total height = 0.52m, ref manqu_07_clay_3d_closeup.png):
       - Part_Body_Small.obj: Tripo's sculpted low-lying chubby curled cream grub + 2 tiny front nubs
       - rig_manifest.json  : Exact Unity LH pivots (HeadPivot, SideTail_UnderHead, EmotionFX)
  3. Large/ (Compact 3-4 ring upright-curved plump stack, total height = ~0.725m, ref Stage 0A v2 Center):
       - Part_SegBase.obj   : Plump grounded cream base with 2 tiny front nubs + chubby rear tail curve
       - Part_SegRing_1..3  : 3 articulated watertight overlapping cream rings (zero seam cracking!)
       - rig_manifest.json  : Exact Unity LH chain pivots (Seg1..Seg3 -> HeadPivot -> SideTailPivot)
  4. Giant/ (Tall 6-ring comical Jenga tower boss, total height = ~1.06m, ref manqu_03_large_tall_stacked.png):
       - Part_SegBase.obj   : Sturdy grounded cream base with 2 tiny front nubs + rear tail
       - Part_SegRing_1..6  : 6 articulated watertight overlapping cream rings for PixelSpringBone wave sway!
       - rig_manifest.json  : Exact Unity LH chain pivots (Seg1..Seg6 -> HeadPivot -> SideTailPivot)
"""

import argparse
import json
import math
import os
import subprocess
import tempfile
from collections import defaultdict, deque
import numpy as np

# 16-Color Palette Slot Indices (shared with Tools/generate_manqu_assets.py)
IDX_SKIN_BASE       = 0
IDX_SKIN_SHADE      = 1
IDX_HAIR_MAIN       = 2
IDX_HAIR_LIGHT      = 3
IDX_HAIR_SHADE      = 4
IDX_MINT_STREAK     = 5
IDX_MINT_RIBBON     = 6
IDX_CHERRY_RED      = 7
IDX_CHERRY_DEEP     = 8
IDX_CREAM_BODY      = 9
IDX_CREAM_RING_SHADE = 10
IDX_CREAM_BELLY     = 11
IDX_CREAM_TAIL_TIP  = 12
IDX_ACCENT_EAR      = 13
IDX_ACCENT_WARM     = 14
IDX_ACCENT_DARK     = 15


def load_rgb_image(path):
    """Loads JPG/PNG to RGB numpy array via .NET System.Drawing (zero external PIL dependency)."""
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


def compute_face_normals(V, faces):
    fns = np.zeros((len(faces), 3), dtype=np.float32)
    for fi, fa in enumerate(faces):
        p0, p1, p2 = V[fa[0]], V[fa[1]], V[fa[2]]
        n = np.cross(p1 - p0, p2 - p0)
        nl = float(np.linalg.norm(n))
        fns[fi] = (n / nl) if nl > 1e-8 else np.array([0.0, 1.0, 0.0], dtype=np.float32)
    return fns


def cap_open_boundary_loops(V_list, faces_list, face_slots, cap_slot):
    """Closes any open directed boundary edge loops with clean fan caps so detached parts stay watertight."""
    edge_count = defaultdict(int)
    directed_edges = []
    for fa in faces_list:
        n = len(fa)
        for k in range(n):
            a, b = fa[k], fa[(k + 1) % n]
            edge_count[(min(a, b), max(a, b))] += 1
            directed_edges.append((a, b))

    open_next = defaultdict(list)
    for a, b in directed_edges:
        if edge_count[(min(a, b), max(a, b))] == 1:
            open_next[b].append(a)

    visited_edges = set()
    added_caps = 0
    for start in list(open_next.keys()):
        for nxt in open_next[start]:
            if (start, nxt) in visited_edges:
                continue
            loop = [start]
            cur = nxt
            visited_edges.add((start, nxt))
            guard = 0
            while cur != start and guard < 512:
                loop.append(cur)
                guard += 1
                cands = [x for x in open_next.get(cur, []) if (cur, x) not in visited_edges]
                if not cands:
                    break
                n2 = cands[0]
                visited_edges.add((cur, n2))
                cur = n2
            if cur == start and len(loop) >= 3:
                pts = np.array([V_list[i] for i in loop], dtype=np.float32)
                ctr = pts.mean(axis=0)
                ci = len(V_list)
                V_list.append(ctr.tolist())
                for k in range(len(loop)):
                    a = loop[k]
                    b = loop[(k + 1) % len(loop)]
                    faces_list.append([a, b, ci])
                    face_slots.append(cap_slot)
                added_caps += 1
    return added_caps


def extract_submesh(V, faces, face_slots, face_indices, cap_slot=None):
    vmap = {}
    sub_v, sub_f, sub_s = [], [], []
    for fi in face_indices:
        new_fa = []
        for vi in faces[fi]:
            if vi not in vmap:
                vmap[vi] = len(sub_v)
                sub_v.append(V[vi].tolist())
            new_fa.append(vmap[vi])
        sub_f.append(new_fa)
        sub_s.append(face_slots[fi])
    caps = 0
    if cap_slot is not None and sub_f:
        caps = cap_open_boundary_loops(sub_v, sub_f, sub_s, cap_slot)
    return np.array(sub_v, dtype=np.float32), sub_f, sub_s, caps


def write_palette_obj(out_path, V, faces, face_slots, pivot=(0.0, 0.0, 0.0),
                      crease_deg=48.0, ellipsoid_regions=None):
    V_arr = np.asarray(V, dtype=np.float32)
    piv = np.asarray(pivot, dtype=np.float32)
    V_local = V_arr - piv[None, :]
    fns = compute_face_normals(V_local, faces)
    cos_thresh = float(np.cos(np.radians(crease_deg)))

    vert_faces = defaultdict(list)
    for fi, fa in enumerate(faces):
        for vi in fa:
            vert_faces[vi].append(fi)

    corner_normals = []
    face_norm_indices = []
    for fi, fa in enumerate(faces):
        fn = fns[fi]
        nis = []
        for vi in fa:
            acc = np.zeros(3, dtype=np.float32)
            for nb_fi in vert_faces[vi]:
                if float(np.dot(fn, fns[nb_fi])) >= cos_thresh:
                    acc += fns[nb_fi]
            nl = float(np.linalg.norm(acc))
            cn = (acc / nl) if nl > 1e-8 else fn

            if ellipsoid_regions:
                p_world = V_arr[vi]
                for reg in ellipsoid_regions:
                    if reg["mask_fn"](p_world, face_slots[fi]):
                        d = (p_world - reg["center"]) * reg["scale_xyz"]
                        dl = float(np.linalg.norm(d))
                        if dl > 1e-6:
                            sn = d / dl
                            blend = reg.get("blend", 0.88)
                            m = cn * (1.0 - blend) + sn * blend
                            ml = float(np.linalg.norm(m))
                            if ml > 1e-6:
                                cn = m / ml
                        break

            nis.append(len(corner_normals))
            corner_normals.append(cn)
        face_norm_indices.append(nis)

    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    with open(out_path, "w", encoding="utf-8", newline="\n") as f:
        f.write(f"# Chu2uDungeon Manqu Part: {os.path.basename(out_path)}\n")
        for x, y, z in V_local:
            f.write(f"v {x:.6f} {y:.6f} {z:.6f}\n")
        for s in range(16):
            u = (s + 0.5) / 16.0
            f.write(f"vt {u:.6f} 0.500000\n")
        for nx, ny, nz in corner_normals:
            f.write(f"vn {nx:.6f} {ny:.6f} {nz:.6f}\n")
        for fi, fa in enumerate(faces):
            vt_idx = int(face_slots[fi]) + 1
            nis = face_norm_indices[fi]
            toks = [f"{vi+1}/{vt_idx}/{nis[k]+1}" for k, vi in enumerate(fa)]
            f.write("f " + " ".join(toks) + "\n")


def write_uv_obj(out_path, V, faces, uvs, pivot=(0.0, 0.0, 0.0), smooth_normals=True, outward_sphere=None):
    V_arr = np.asarray(V, dtype=np.float32) - np.asarray(pivot, dtype=np.float32)[None, :]
    fns = compute_face_normals(V_arr, faces)
    vn = np.zeros_like(V_arr)
    if outward_sphere is not None:
        ctr = np.asarray(outward_sphere["center"], dtype=np.float32) - np.asarray(pivot, dtype=np.float32)
        sc = np.asarray(outward_sphere["scale_xyz"], dtype=np.float32)
        for vi in range(len(V_arr)):
            d = (V_arr[vi] - ctr) * sc
            dl = float(np.linalg.norm(d))
            vn[vi] = d / dl if dl > 1e-6 else np.array([0.0, 0.0, 1.0], dtype=np.float32)
    elif smooth_normals:
        for fi, fa in enumerate(faces):
            for vi in fa:
                vn[vi] += fns[fi]
        nl = np.linalg.norm(vn, axis=1, keepdims=True)
        vn = np.where(nl > 1e-8, vn / np.maximum(nl, 1e-8), np.array([0.0, 0.0, 1.0], dtype=np.float32))
    else:
        vn = np.tile(np.array([[0.0, 0.0, 1.0]], dtype=np.float32), (len(V_arr), 1))

    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    with open(out_path, "w", encoding="utf-8", newline="\n") as f:
        f.write(f"# Chu2uDungeon Manqu UV Part: {os.path.basename(out_path)}\n")
        for x, y, z in V_arr:
            f.write(f"v {x:.6f} {y:.6f} {z:.6f}\n")
        for u, v in uvs:
            f.write(f"vt {u:.6f} {v:.6f}\n")
        for nx, ny, nz in vn:
            f.write(f"vn {nx:.6f} {ny:.6f} {nz:.6f}\n")
        for fa in faces:
            toks = [f"{vi+1}/{vi+1}/{vi+1}" for vi in fa]
            f.write("f " + " ".join(toks) + "\n")


def build_billboard_quad(out_path, half_w=0.26):
    v = np.array([
        [-half_w, 0.0, 0.0],
        [ half_w, 0.0, 0.0],
        [ half_w, half_w * 2.0, 0.0],
        [-half_w, half_w * 2.0, 0.0],
    ], dtype=np.float32)
    uv = np.array([[0.0, 0.0], [1.0, 0.0], [1.0, 1.0], [0.0, 1.0]], dtype=np.float32)
    write_uv_obj(out_path, v, [[0, 1, 2, 3]], uv, smooth_normals=False)


def build_conformal_faceplate(front_pts, half_w, y_bot, y_top, offset_z, nx=8, ny=6):
    mp_v, mp_uv = [], []
    for j in range(ny + 1):
        vf = j / float(ny)
        y = y_bot + (y_top - y_bot) * vf
        for i in range(nx + 1):
            uf = i / float(nx)
            x = -half_w + (2.0 * half_w) * uf
            dxy = np.hypot(front_pts[:, 0] - x, front_pts[:, 1] - y)
            k = min(8, len(dxy))
            near = np.argpartition(dxy, k - 1)[:k]
            w = 1.0 / (dxy[near] + 0.015) ** 1.4
            z_surf = float(np.sum(front_pts[near, 2] * w) / np.sum(w))
            edge_lift = 0.0020 * ((abs(uf - 0.5) * 2.0) ** 2 + (abs(vf - 0.5) * 2.0) ** 2)
            mp_v.append([x, y, z_surf + offset_z + edge_lift])
            mp_uv.append([uf, vf])
    mp_faces = []
    for j in range(ny):
        for i in range(nx):
            a = j * (nx + 1) + i
            mp_faces.append([a, a + 1, a + (nx + 1) + 1, a + (nx + 1)])
    return np.array(mp_v, dtype=np.float32), mp_faces, np.array(mp_uv, dtype=np.float32)


def heal_front_face_vertices(V, faces, mask_fn, iters=3):
    adj = defaultdict(set)
    for fa in faces:
        n = len(fa)
        for k in range(n):
            a, b = fa[k], fa[(k + 1) % n]
            adj[a].add(b)
            adj[b].add(a)
    V_out = V.copy()
    targets = [vi for vi in range(len(V)) if mask_fn(V[vi])]
    for _ in range(iters):
        V_next = V_out.copy()
        for vi in targets:
            nbs = list(adj[vi])
            if nbs:
                avg = V_out[nbs].mean(axis=0)
                V_next[vi] = 0.65 * V_out[vi] + 0.35 * avg
        V_out = V_next
    return V_out


def to_unity_lh(p):
    """OBJ import into Unity negates X! So OBJ (x, y, z) -> Unity LH (-x, y, z)."""
    return [round(-float(p[0]), 5), round(float(p[1]), 5), round(float(p[2]), 5)]


def rotate_y(V, deg, center_xz=(0.0, 0.0)):
    rad = math.radians(deg)
    ca, sa = math.cos(rad), math.sin(rad)
    V2 = V.copy()
    dx = V[:, 0] - center_xz[0]
    dz = V[:, 2] - center_xz[1]
    V2[:, 0] = center_xz[0] + dx * ca + dz * sa
    V2[:, 2] = center_xz[1] - dx * sa + dz * ca
    return V2


# =============================================================================
# Parametric Low-Poly Sculpted Creamy Grub Segment Generators (Large & Giant!)
# =============================================================================

def append_ellipsoid(V_list, F_list, S_list, center, radii, n_lon=14, n_lat=8, slot=IDX_CREAM_BODY,
                     y_floor=None, slot_fn=None):
    """Appends a clean watertight low-poly sculpted ellipsoid (optionally flattened at y_floor)."""
    cx, cy, cz = center
    rx, ry, rz = radii
    base_idx = len(V_list)
    rings = []
    # Top pole & bottom pole
    top_y = cy + ry
    bot_y = max(y_floor, cy - ry) if y_floor is not None else (cy - ry)
    idx_bot = len(V_list)
    V_list.append([cx, bot_y, cz])
    for j in range(1, n_lat):
        phi = -0.5 * math.pi + math.pi * (j / float(n_lat))
        cp, sp = math.cos(phi), math.sin(phi)
        ring = []
        for i in range(n_lon):
            th = 2.0 * math.pi * (i / float(n_lon))
            px = cx + rx * cp * math.cos(th)
            py = cy + ry * sp
            if y_floor is not None and py < y_floor:
                py = y_floor
            pz = cz + rz * cp * math.sin(th)
            ring.append(len(V_list))
            V_list.append([px, py, pz])
        rings.append(ring)
    idx_top = len(V_list)
    V_list.append([cx, top_y, cz])

    def pick_slot(fa):
        if slot_fn is None:
            return slot
        pts = np.mean([V_list[vi] for vi in fa], axis=0)
        return slot_fn(pts)

    # Bottom cap
    r0 = rings[0]
    for i in range(n_lon):
        fa = [idx_bot, r0[i], r0[(i + 1) % n_lon]]
        F_list.append(fa)
        S_list.append(pick_slot(fa))
    # Middle quad bands
    for j in range(len(rings) - 1):
        ra, rb = rings[j], rings[j + 1]
        for i in range(n_lon):
            i2 = (i + 1) % n_lon
            fa = [ra[i], rb[i], rb[i2], ra[i2]]
            F_list.append(fa)
            S_list.append(pick_slot(fa))
    # Top cap
    rt = rings[-1]
    for i in range(n_lon):
        fa = [rt[i], idx_top, rt[(i + 1) % n_lon]]
        F_list.append(fa)
        S_list.append(pick_slot(fa))


def build_cream_ring_segment(radius_x, radius_z, ring_height, z_tilt=0.0, n_lon=18):
    """
    Builds one plump, watertight, low-poly clay cream grub ring segment pivoted at (0, 0, 0):
      - Lower overlap ball (-0.022m..0.0m) nests cleanly into the segment below (ZERO cracking on bend!)
      - Squishy plump middle belly bulge (y in 0..ring_height) with pinched cream crease rims!
      - Upper overlap dome (ring_height..ring_height+0.022m) nests cleanly into segment above!
    """
    # Vertical profile (y_norm, radial_scale, slot_hint)
    h = ring_height
    profile = [
        (-0.022, 0.42, IDX_CREAM_RING_SHADE),
        (-0.012, 0.72, IDX_CREAM_RING_SHADE),
        ( 0.002, 0.85, IDX_CREAM_RING_SHADE),  # lower inter-segment crease groove!
        ( h * 0.22, 0.99, IDX_CREAM_BODY),
        ( h * 0.52, 1.03, IDX_CREAM_BODY),     # plump squishy cream bulge!
        ( h * 0.82, 0.98, IDX_CREAM_BODY),
        ( h * 0.98, 0.85, IDX_CREAM_RING_SHADE),  # upper inter-segment crease groove!
        ( h + 0.012, 0.72, IDX_CREAM_RING_SHADE),
        ( h + 0.022, 0.42, IDX_CREAM_RING_SHADE),
    ]
    V_list = []
    F_list = []
    S_list = []

    idx_bot = len(V_list)
    V_list.append([0.0, -0.026, 0.0])

    rings = []
    for py, rs, _ in profile:
        ring = []
        # Slight playful organic lean along Z if requested
        z_off = z_tilt * (py / max(1e-4, h))
        for i in range(n_lon):
            th = 2.0 * math.pi * (i / float(n_lon))
            px = radius_x * rs * math.cos(th)
            pz = radius_z * rs * math.sin(th) + z_off
            ring.append(len(V_list))
            V_list.append([px, py, pz])
        rings.append(ring)

    idx_top = len(V_list)
    V_list.append([0.0, h + 0.026, z_tilt])

    # Bottom cap
    for i in range(n_lon):
        F_list.append([idx_bot, rings[0][i], rings[0][(i + 1) % n_lon]])
        S_list.append(IDX_CREAM_RING_SHADE)
    # Side quad bands
    for j in range(len(rings) - 1):
        ra, rb = rings[j], rings[j + 1]
        # Groove bands right at bottom & top seam get warm cream shade; middle plump bulge gets bright cream!
        is_groove = (j <= 1) or (j >= len(rings) - 3)
        for i in range(n_lon):
            i2 = (i + 1) % n_lon
            fa = [ra[i], rb[i], rb[i2], ra[i2]]
            F_list.append(fa)
            if is_groove:
                S_list.append(IDX_CREAM_RING_SHADE)
            else:
                ctr = np.mean([V_list[vi] for vi in fa], axis=0)
                # Subtle brighter cream highlight on front-center belly bulge
                if ctr[2] > radius_z * 0.55 and j in (3, 4):
                    S_list.append(IDX_CREAM_BELLY)
                else:
                    S_list.append(IDX_CREAM_BODY)
    # Top cap
    for i in range(n_lon):
        F_list.append([rings[-1][i], idx_top, rings[-1][(i + 1) % n_lon]])
        S_list.append(IDX_CREAM_RING_SHADE)

    return np.array(V_list, dtype=np.float32), F_list, S_list


def build_cream_base_segment(radius_x, radius_z, base_height, tail_len=0.145):
    """
    Builds the grounded bottom cream grub base (Y=0 flat base):
      - Main plump lower caterpillar ring resting on Y=0
      - Two adorable tiny stubby front nubs (+Z left/right) matching Manqu_Small!
      - Plump curving 2-lobe rear grub tail (-Z) matching approved Stage 0A v2 Center figurine!
    """
    V_list, F_list, S_list = [], [], []

    # 1. Main grounded plump bottom ring (slightly flattened at Y=0)
    V_ring, F_ring, S_ring = build_cream_ring_segment(radius_x, radius_z, base_height, z_tilt=0.0, n_lon=18)
    # Clamp underside of main base gently to Y=0 so it sits flush on floor!
    V_ring[:, 1] = np.maximum(V_ring[:, 1], 0.0)
    V_list.extend(V_ring.tolist())
    F_list.extend(F_ring)
    S_list.extend(S_ring)

    # 2. Two adorable stubby front nubs (matching Stage 0A v2 Center figurine!)
    nub_x = radius_x * 0.56
    nub_z = radius_z * 0.86
    for sx in (-1.0, 1.0):
        append_ellipsoid(
            V_list, F_list, S_list,
            center=(sx * nub_x, 0.025, nub_z),
            radii=(0.032, 0.028, 0.040),
            n_lon=10, n_lat=6,
            slot=IDX_CREAM_BELLY,
            y_floor=0.0,
        )

    # 3. Plump 2-lobe curving rear grub tail extending gracefully backward (-Z)
    append_ellipsoid(
        V_list, F_list, S_list,
        center=(radius_x * 0.14, base_height * 0.44, -radius_z * 0.72),
        radii=(radius_x * 0.82, base_height * 0.48, tail_len * 0.58),
        n_lon=14, n_lat=8,
        slot=IDX_CREAM_BODY,
        y_floor=0.0,
        slot_fn=lambda p: IDX_CREAM_RING_SHADE if p[1] < 0.015 else IDX_CREAM_BODY,
    )
    append_ellipsoid(
        V_list, F_list, S_list,
        center=(radius_x * 0.30, base_height * 0.34, -radius_z * 0.72 - tail_len * 0.55),
        radii=(radius_x * 0.58, base_height * 0.36, tail_len * 0.44),
        n_lon=12, n_lat=7,
        slot=IDX_CREAM_TAIL_TIP,
        y_floor=0.0,
    )

    return np.array(V_list, dtype=np.float32), F_list, S_list


def append_inward_cheek_bang_lock(V_list, F_list, S_list, side_sign, piv_head_world, n_seg=7):
    """
    Appends a chunky, watertight sculpted low-poly inward-curling side-bang hair lock
    (刘海内翘包脸发簇, matching manqu_07_clay_3d_closeup.png!) curving smoothly down,
    forward, and INWARD to cup the outer lower cheek & chin corner on side_sign (+1 Left / -1 Right).
    """
    # Spine points in world RH OBJ space relative to piv_head_world:
    # Starts tucked cleanly inside temple hair -> sweeps down-forward -> curls INWARD under cheek blush!
    px0, py0, pz0 = float(piv_head_world[0]), float(piv_head_world[1]), float(piv_head_world[2])
    spine_rel = [
        (0.168, 0.145, 0.118, 0.032, 0.024),  # root tucked in temple bob
        (0.166, 0.108, 0.138, 0.032, 0.025),  # sweeping down beside eye outer edge
        (0.154, 0.072, 0.158, 0.030, 0.024),  # curving forward past outer cheek
        (0.132, 0.040, 0.172, 0.026, 0.021),  # hooking INWARD across lower cheek!
        (0.106, 0.018, 0.178, 0.020, 0.016),  # hugging under blush / jaw corner!
        (0.082, 0.012, 0.174, 0.011, 0.010),  # cute tapered inward-curled tip!
    ]
    n_ring = 8
    rings = []
    # Root cap center
    r0 = spine_rel[0]
    idx_start = len(V_list)
    V_list.append([px0 + side_sign * r0[0], py0 + r0[1], pz0 + r0[2]])

    for k, (ax, ay, az, rx, rz) in enumerate(spine_rel):
        cx = px0 + side_sign * ax
        cy = py0 + ay
        cz = pz0 + az
        # Local tangent along spine for clean cross-section orientation
        if k < len(spine_rel) - 1:
            nx_a, ny_a, nz_a = spine_rel[k + 1][0], spine_rel[k + 1][1], spine_rel[k + 1][2]
            tvec = np.array([side_sign * (nx_a - ax), ny_a - ay, nz_a - az], dtype=np.float32)
        else:
            px_a, py_a, pz_a = spine_rel[k - 1][0], spine_rel[k - 1][1], spine_rel[k - 1][2]
            tvec = np.array([side_sign * (ax - px_a), ay - py_a, az - pz_a], dtype=np.float32)
        tl = float(np.linalg.norm(tvec))
        tvec = tvec / tl if tl > 1e-6 else np.array([0.0, -1.0, 0.0], dtype=np.float32)
        # Outward normal roughly pointing along (side_sign*0.4, 0, +0.9) orthogonalized to tangent
        ref_f = np.array([side_sign * 0.35, 0.05, 0.93], dtype=np.float32)
        u_dir = ref_f - float(np.dot(ref_f, tvec)) * tvec
        ul = float(np.linalg.norm(u_dir))
        u_dir = u_dir / ul if ul > 1e-6 else np.array([0.0, 0.0, 1.0], dtype=np.float32)
        v_dir = np.cross(tvec, u_dir)
        vl = float(np.linalg.norm(v_dir))
        v_dir = v_dir / vl if vl > 1e-6 else np.array([1.0, 0.0, 0.0], dtype=np.float32)

        ring = []
        for i in range(n_ring):
            th = 2.0 * math.pi * (i / float(n_ring))
            # Slightly flattened ribbon-chunk cross-section hugging cheek!
            pt = np.array([cx, cy, cz], dtype=np.float32) + u_dir * (rz * math.cos(th)) + v_dir * (rx * math.sin(th))
            ring.append(len(V_list))
            V_list.append(pt.tolist())
        rings.append(ring)

    rt = spine_rel[-1]
    idx_tip = len(V_list)
    V_list.append([px0 + side_sign * (rt[0] - 0.012), py0 + rt[1] - 0.002, pz0 + rt[2] - 0.004])

    # Winding depends on side_sign because v_dir flips handedness if we mirror X; ensure outward normals!
    def add_face(fa, slot):
        p0, p1, p2 = np.array(V_list[fa[0]]), np.array(V_list[fa[1]]), np.array(V_list[fa[2]])
        fn = np.cross(p1 - p0, p2 - p0)
        ctr = np.mean([V_list[vi] for vi in fa], axis=0)
        # Rough outward reference from spine center
        s_mid = np.array([px0 + side_sign * 0.135, py0 + 0.065, pz0 + 0.150])
        if float(np.dot(fn, ctr - s_mid)) < 0.0:
            fa = list(reversed(fa))
        F_list.append(fa)
        S_list.append(slot)

    for i in range(n_ring):
        add_face([idx_start, rings[0][i], rings[0][(i + 1) % n_ring]], IDX_HAIR_MAIN)
    for k in range(len(rings) - 1):
        ra, rb = rings[k], rings[k + 1]
        for i in range(n_ring):
            i2 = (i + 1) % n_ring
            fa = [ra[i], rb[i], rb[i2], ra[i2]]
            ctr = np.mean([V_list[vi] for vi in fa], axis=0)
            sl = IDX_HAIR_SHADE if ctr[1] < py0 + 0.032 else IDX_HAIR_MAIN
            add_face(fa, sl)
    for i in range(n_ring):
        add_face([rings[-1][i], idx_tip, rings[-1][(i + 1) % n_ring]], IDX_HAIR_SHADE)


def process_manqu(raw_obj, raw_tex, out_root, small_height=0.52):
    os.makedirs(out_root, exist_ok=True)
    shared_dir = os.path.join(out_root, "SharedHead")
    small_dir  = os.path.join(out_root, "Small")
    large_dir  = os.path.join(out_root, "Large")
    giant_dir  = os.path.join(out_root, "Giant")
    for d in (shared_dir, small_dir, large_dir, giant_dir):
        os.makedirs(d, exist_ok=True)

    V_raw, UV, faces, face_uvs = load_obj(raw_obj)
    tex = load_rgb_image(raw_tex)
    th, tw, _ = tex.shape

    # 1. Transform Tripo raw (+X forward, +Y up, -Z char-left) -> RH OBJ (+Z forward, +Y up, +X char-left)
    Vn = np.column_stack([-V_raw[:, 2], V_raw[:, 1] - V_raw[:, 1].min(), V_raw[:, 0]]).astype(np.float32)
    scale = small_height / max(1e-5, float(Vn[:, 1].max()))
    V = Vn * scale

    # Rotate +7.1 deg around Y so the front face normal aims dead-straight +Z (zero 3/4 yaw skew!)
    V = rotate_y(V, +7.1, center_xz=(0.0, 0.02))

    # Sample raw albedo RGB per face
    face_rgb = np.zeros((len(faces), 3), dtype=np.float32)
    face_ctr = np.zeros((len(faces), 3), dtype=np.float32)
    for fi, fa in enumerate(faces):
        face_ctr[fi] = V[fa].mean(axis=0)
        u = np.mean([UV[ti][0] for ti in face_uvs[fi]])
        v = 1.0 - np.mean([UV[ti][1] for ti in face_uvs[fi]])
        face_rgb[fi] = tex[int(np.clip(v * (th - 1), 0, th - 1)), int(np.clip(u * (tw - 1), 0, tw - 1))]

    # Recenter X cleanly on the front face midline, and Z cleanly under the head center!
    skin_front_idx = [
        fi for fi in range(len(faces))
        if face_ctr[fi, 1] > 0.165 and face_ctr[fi, 2] > 0.07
        and face_rgb[fi, 0] > 230 and face_rgb[fi, 1] > 170 and (face_rgb[fi, 0] - face_rgb[fi, 2]) > 22
    ]
    sf_pts = face_ctr[skin_front_idx]
    x_mid = 0.5 * (float(sf_pts[:, 0].min()) + float(sf_pts[:, 0].max()))
    head_all_pts = V[V[:, 1] > 0.19]
    z_mid = 0.5 * (float(head_all_pts[:, 2].min()) + float(head_all_pts[:, 2].max())) - 0.015
    V[:, 0] -= x_mid
    V[:, 2] -= z_mid
    V[:, 1] -= float(V[:, 1].min())
    for fi, fa in enumerate(faces):
        face_ctr[fi] = V[fa].mean(axis=0)

    # Gentle Laplacian heal on front face skin vertices so baked eye/mouth dimples are 100% smooth
    V = heal_front_face_vertices(
        V, faces,
        lambda p: (abs(p[0]) < 0.145) and (0.175 < p[1] < 0.305) and (p[2] > 0.105),
        iters=3,
    )
    for fi, fa in enumerate(faces):
        face_ctr[fi] = V[fa].mean(axis=0)
    fns = compute_face_normals(V, faces)

    # 2. Classify every face into: SmallBody / SideTail / Hair / Head + 16-color palette slot!
    # First detect crimson cherry faces & left ponytail seed faces
    neck_y = 0.168 * (small_height / 0.54)

    def is_red_cherry(rgb):
        r, g, b = rgb
        return r > 135.0 and g < 110.0 and (r - b) > 32.0

    def is_cream_grub(rgb):
        r, g, b = rgb
        return r > 195.0 and g > 155.0 and (r - b) > 19.0 and (r - g) < 34.0

    def is_neutral_grey_hair(rgb):
        r, g, b = rgb
        return abs(r - b) <= 18.0 and r > 100.0 and r < 228.0

    def is_mint_accent(rgb):
        r, g, b = rgb
        return g > r + 2.0 and g > 135.0

    # Build face adjacency graph to grow the left ponytail cleanly from the red cherries downward!
    edge_to_faces = defaultdict(list)
    for fi, fa in enumerate(faces):
        n = len(fa)
        for k in range(n):
            e = (min(fa[k], fa[(k + 1) % n]), max(fa[k], fa[(k + 1) % n]))
            edge_to_faces[e].append(fi)
    face_adj = defaultdict(set)
    for fl in edge_to_faces.values():
        if len(fl) == 2:
            face_adj[fl[0]].add(fl[1])
            face_adj[fl[1]].add(fl[0])

    cherry_faces = {
        fi for fi in range(len(faces))
        if is_red_cherry(face_rgb[fi]) and face_ctr[fi, 0] > 0.10
    }
    # Flood-fill hanging silver-grey / mint ponytail faces starting from cherries, restricted to outer left-side drop!
    sidetail_set = set(cherry_faces)
    q = deque(cherry_faces)
    while q:
        u = q.popleft()
        for nb in face_adj[u]:
            if nb in sidetail_set:
                continue
            p = face_ctr[nb]
            rgb = face_rgb[nb]
            # Only absorb hanging ponytail hair/mint below cherry top (y < 0.225), outward on character-left (x > 0.125),
            # never creeping into cream grub body or face skin!
            if p[0] > 0.128 and p[1] < 0.218 and p[2] < 0.085 and (is_neutral_grey_hair(rgb) or is_mint_accent(rgb) or is_red_cherry(rgb)):
                sidetail_set.add(nb)
                q.append(nb)

    body_faces, head_faces, hair_faces, sidetail_faces = [], [], [], []
    face_slots = [IDX_SKIN_BASE] * len(faces)

    for fi, fa in enumerate(faces):
        p = face_ctr[fi]
        rgb = face_rgb[fi]
        fn = fns[fi]

        if fi in sidetail_set:
            sidetail_faces.append(fi)
            if is_red_cherry(rgb):
                face_slots[fi] = IDX_CHERRY_DEEP if fn[1] < -0.15 else IDX_CHERRY_RED
            elif is_mint_accent(rgb):
                face_slots[fi] = IDX_MINT_RIBBON if p[1] > 0.155 else IDX_MINT_STREAK
            else:
                # Subtle pale mint ribbon/inner highlight accent on outer-mid ponytail streak so it reads crisply at 53 px/m!
                if 0.145 < p[1] < 0.178 and p[0] > 0.165 and abs(p[2] + 0.015) < 0.045:
                    face_slots[fi] = IDX_MINT_RIBBON
                elif 0.085 < p[1] <= 0.148 and p[0] > 0.182 and p[2] > -0.045:
                    face_slots[fi] = IDX_MINT_STREAK
                else:
                    face_slots[fi] = IDX_HAIR_SHADE if fn[1] < -0.35 else IDX_HAIR_MAIN
            continue

        # Grub body below neck crease!
        is_body = (p[1] < neck_y) or (p[1] < neck_y + 0.014 and is_cream_grub(rgb) and p[2] < 0.13)
        if is_body:
            body_faces.append(fi)
            # Clean anime ring shading: underside / deep vertical groove valleys get CreamRingShade,
            # front nubs get CreamBelly, rear tail tip gets CreamTailTip!
            if p[1] < 0.048 and p[2] > 0.085:
                face_slots[fi] = IDX_CREAM_BELLY
            elif p[2] < -0.165:
                face_slots[fi] = IDX_CREAM_TAIL_TIP
            elif abs(fn[1]) > 0.62 and p[1] > 0.025 and p[1] < neck_y - 0.01:
                face_slots[fi] = IDX_CREAM_RING_SHADE
            elif p[1] < 0.015:
                face_slots[fi] = IDX_CREAM_RING_SHADE
            else:
                face_slots[fi] = IDX_CREAM_BODY
            continue

        # Head vs Hair above neck crease!
        # Hair: neutral grey albedo, OR top crown (y > 0.345), OR back of head (z < -0.02 and not ear)
        is_ear = (abs(p[0]) > 0.132 and 0.195 < p[1] < 0.295 and abs(p[2] - 0.005) < 0.055 and (rgb[0] - rgb[2]) > 20.0)
        is_hair = (not is_ear) and (
            is_neutral_grey_hair(rgb)
            or p[1] > 0.345
            or (p[2] < -0.035 and p[1] > 0.175)
            or (abs(p[0]) > 0.155 and p[1] > 0.255)
        )
        if is_hair:
            hair_faces.append(fi)
            if p[1] > 0.445 and fn[1] > 0.45:
                face_slots[fi] = IDX_HAIR_LIGHT
            elif fn[1] < -0.40:
                face_slots[fi] = IDX_HAIR_SHADE
            else:
                face_slots[fi] = IDX_HAIR_MAIN
        else:
            head_faces.append(fi)
            if is_ear:
                face_slots[fi] = IDX_ACCENT_EAR if p[2] > 0.005 else IDX_SKIN_BASE
            elif fn[1] < -0.55 and p[1] < 0.195:
                face_slots[fi] = IDX_SKIN_SHADE
            else:
                face_slots[fi] = IDX_SKIN_BASE

    # Extract watertight capped submeshes!
    Vb_s, Fb_s, Sb_s, caps_bs = extract_submesh(V, faces, face_slots, body_faces, cap_slot=IDX_CREAM_BODY)
    Vh,   Fh,   Sh,   caps_h  = extract_submesh(V, faces, face_slots, head_faces, cap_slot=IDX_SKIN_BASE)
    Vhr,  Fhr,  Shr,  caps_hr = extract_submesh(V, faces, face_slots, hair_faces, cap_slot=IDX_HAIR_SHADE)
    Vst,  Fst,  Sst,  caps_st = extract_submesh(V, faces, face_slots, sidetail_faces, cap_slot=IDX_CHERRY_DEEP)

    # Add a clean hidden neck plug dome under Part_Head so tilting HeadPivot +-18 deg NEVER exposes a seam!
    Vh_list = Vh.tolist()
    append_ellipsoid(
        Vh_list, Fh, Sh,
        center=(0.0, neck_y + 0.005, 0.010),
        radii=(0.095, 0.036, 0.092),
        n_lon=14, n_lat=6,
        slot=IDX_SKIN_SHADE,
    )
    Vh = np.array(Vh_list, dtype=np.float32)

    # Compute exact anatomical pivots in RH OBJ space!
    piv_head_small = np.array([0.0, neck_y, 0.010], dtype=np.float32)
    cherry_pts = np.array([face_ctr[fi] for fi in cherry_faces], dtype=np.float32)
    piv_sidetail = np.array([
        float(cherry_pts[:, 0].min()) + 0.012,
        float(cherry_pts[:, 1].mean()) + 0.006,
        float(cherry_pts[:, 2].mean()),
    ], dtype=np.float32)

    # Ellipsoidal smooth normals for silky chubby chibi cheeks (Part_Head) & soft cream Small body!
    head_ctr = np.array([0.0, float(Vh[:, 1].mean()) + 0.015, 0.005], dtype=np.float32)
    head_ellipsoids = [{
        "mask_fn": lambda p, sl: sl in (IDX_SKIN_BASE, IDX_SKIN_SHADE) and p[2] > 0.02 and abs(p[0]) < 0.145,
        "center": head_ctr,
        "scale_xyz": np.array([1.0, 1.15, 1.05], dtype=np.float32),
        "blend": 0.90,
    }]

    # Sculpt authentic manqu_07 inward-curling cheek-hugging side-bangs (刘海内翘包脸发簇) on BOTH sides of Part_Hair!
    # 1. Softly pull existing front-lower side hair locks slightly inward & forward toward the cheeks
    for vi in range(len(Vhr)):
        px, py, pz = float(Vhr[vi, 0]), float(Vhr[vi, 1]), float(Vhr[vi, 2])
        if py < neck_y + 0.135 and pz > 0.055 and abs(px) > 0.095:
            wt = max(0.0, min(1.0, (neck_y + 0.135 - py) / 0.125))
            sgn = 1.0 if px > 0.0 else -1.0
            Vhr[vi, 0] -= sgn * 0.018 * wt
            Vhr[vi, 2] += 0.014 * wt
    # 2. Append clean watertight inward-curling cheek-hugger hair locks cupping left (+1) & right (-1) lower cheeks!
    Vhr_list = Vhr.tolist()
    append_inward_cheek_bang_lock(Vhr_list, Fhr, Shr, side_sign=+1.0, piv_head_world=piv_head_small)
    append_inward_cheek_bang_lock(Vhr_list, Fhr, Shr, side_sign=-1.0, piv_head_world=piv_head_small)
    Vhr = np.array(Vhr_list, dtype=np.float32)

    # Slightly pop SideTail outward/forward (+12mm X, +18mm Z, 1.10x) so bright red twin cherries read clearly at 53 px/m!
    Vst = piv_sidetail[None, :] + (Vst - piv_sidetail[None, :]) * 1.10 + np.array([[0.012, 0.004, 0.018]], dtype=np.float32)
    piv_sidetail = piv_sidetail + np.array([0.010, 0.004, 0.016], dtype=np.float32)

    # Write SharedHead parts (all relative to piv_head_small, except SideTail relative to piv_sidetail!)
    write_palette_obj(os.path.join(shared_dir, "Part_Head.obj"),     Vh,  Fh,  Sh,  pivot=piv_head_small, crease_deg=52.0, ellipsoid_regions=head_ellipsoids)
    write_palette_obj(os.path.join(shared_dir, "Part_Hair.obj"),     Vhr, Fhr, Shr, pivot=piv_head_small, crease_deg=44.0)
    write_palette_obj(os.path.join(shared_dir, "Part_SideTail.obj"), Vst, Fst, Sst, pivot=piv_sidetail,   crease_deg=42.0)

    # Conformal FacePlate hugging Part_Head front skin (+8.5mm outward, exact 1.35:1 UV aspect!)
    front_skin = Vh[(Vh[:, 2] > 0.06) & (np.abs(Vh[:, 0]) < 0.16) & (Vh[:, 1] > neck_y + 0.005) & (Vh[:, 1] < 0.36)]
    fp_half_w = 0.118  # width = 0.236m -> height = 0.236 / 1.35 = 0.175m!
    fp_y_bot = neck_y + 0.020
    fp_y_top = fp_y_bot + (fp_half_w * 2.0) / 1.35
    fp_v, fp_f, fp_uv = build_conformal_faceplate(front_skin, half_w=fp_half_w, y_bot=fp_y_bot, y_top=fp_y_top, offset_z=0.0085)
    write_uv_obj(
        os.path.join(shared_dir, "Part_FacePlate.obj"), fp_v, fp_f, fp_uv,
        pivot=piv_head_small,
        outward_sphere={"center": head_ctr, "scale_xyz": [1.0, 1.15, 1.05]},
    )
    build_billboard_quad(os.path.join(shared_dir, "Part_EmotionFX.obj"), half_w=0.25)

    # Head crown offset above HeadPivot
    head_top_rel_y = float(Vhr[:, 1].max() - piv_head_small[1])
    sidetail_rel = piv_sidetail - piv_head_small

    # =========================================================================
    # 1. Small/ (Mini squat low-lying curled grub, total height = 0.52m)
    # =========================================================================
    write_palette_obj(os.path.join(small_dir, "Part_Body_Small.obj"), Vb_s, Fb_s, Sb_s, pivot=(0, 0, 0), crease_deg=54.0)
    small_manifest = {
        "creature": "Manqu_Small",
        "total_height_meters": round(float(V[:, 1].max()), 4),
        "width_meters": round(float(V[:, 0].max() - V[:, 0].min()), 4),
        "depth_meters": round(float(V[:, 2].max() - V[:, 2].min()), 4),
        "head_scale": 1.0,
        "emotion_fx_anchor_unity_lh": [0.0, round(float(V[:, 1].max()) + 0.04, 4), 0.0],
        "pivots_unity_lh": {
            "Head": to_unity_lh(piv_head_small),
            "SideTail_UnderHead": to_unity_lh(sidetail_rel),
        },
        "segments_unity_lh": [],
        "parts": {
            "BodySmall": {"file": "Part_Body_Small.obj", "verts": len(Vb_s), "tris": sum(len(f) - 2 for f in Fb_s)},
            "Head":      {"file": "../SharedHead/Part_Head.obj",      "verts": len(Vh),  "tris": sum(len(f) - 2 for f in Fh)},
            "Hair":      {"file": "../SharedHead/Part_Hair.obj",      "verts": len(Vhr), "tris": sum(len(f) - 2 for f in Fhr)},
            "SideTail":  {"file": "../SharedHead/Part_SideTail.obj",  "verts": len(Vst), "tris": sum(len(f) - 2 for f in Fst)},
            "FacePlate": {"file": "../SharedHead/Part_FacePlate.obj", "verts": len(fp_v),"tris": len(fp_f) * 2},
        },
    }
    with open(os.path.join(small_dir, "rig_manifest.json"), "w", encoding="utf-8") as mf:
        json.dump(small_manifest, mf, indent=2)

    # =========================================================================
    # 2. Large/ (Compact 3-ring upright-curved plump stack + base = 4 plump rolls, H ~ 0.725m!)
    # =========================================================================
    large_base_h = 0.110
    Vb_l, Fb_l, Sb_l = build_cream_base_segment(radius_x=0.128, radius_z=0.122, base_height=large_base_h, tail_len=0.145)
    write_palette_obj(os.path.join(large_dir, "Part_SegBase.obj"), Vb_l, Fb_l, Sb_l, pivot=(0, 0, 0), crease_deg=54.0)

    large_ring_specs = [
        # (rx, rz, height, z_tilt) — plump cozy middle, snugly supporting chin at top!
        (0.130, 0.124, 0.086,  0.004),
        (0.126, 0.120, 0.084,  0.004),
        (0.118, 0.114, 0.078,  0.002),
    ]
    large_seg_pivots = []
    cur_y = large_base_h
    cur_z = 0.0
    for idx, (rx, rz, rh, zt) in enumerate(large_ring_specs, start=1):
        Vr, Fr, Sr = build_cream_ring_segment(rx, rz, rh, z_tilt=zt, n_lon=18)
        write_palette_obj(os.path.join(large_dir, f"Part_SegRing_{idx}.obj"), Vr, Fr, Sr, pivot=(0, 0, 0), crease_deg=54.0)
        # Store relative offset from parent pivot!
        if idx == 1:
            large_seg_pivots.append({"name": f"Seg{idx}Pivot", "file": f"Part_SegRing_{idx}.obj", "local_pos_unity_lh": [0.0, round(large_base_h, 5), 0.0]})
        else:
            prev_h = large_ring_specs[idx - 2][2]
            prev_zt = large_ring_specs[idx - 2][3]
            large_seg_pivots.append({"name": f"Seg{idx}Pivot", "file": f"Part_SegRing_{idx}.obj", "local_pos_unity_lh": [0.0, round(prev_h, 5), round(prev_zt, 5)]})
        cur_y += rh
        cur_z += zt

    large_head_rel_y = large_ring_specs[-1][2] - 0.008  # snug chin nestle!
    large_total_h = cur_y - 0.008 + head_top_rel_y
    large_manifest = {
        "creature": "Manqu_Large",
        "total_height_meters": round(large_total_h, 4),
        "head_scale": 1.04,
        "emotion_fx_anchor_unity_lh": [0.0, round(large_total_h + 0.05, 4), round(cur_z, 4)],
        "pivots_unity_lh": {
            "Head_UnderTopSeg": [0.0, round(large_head_rel_y, 5), round(large_ring_specs[-1][3], 5)],
            "SideTail_UnderHead": to_unity_lh(sidetail_rel),
        },
        "segments_unity_lh": large_seg_pivots,
    }
    with open(os.path.join(large_dir, "rig_manifest.json"), "w", encoding="utf-8") as mf:
        json.dump(large_manifest, mf, indent=2)

    # =========================================================================
    # 3. Giant/ (Tall 6-ring comical Jenga tower boss = 7 rolls total, H ~ 1.06m!)
    # =========================================================================
    giant_base_h = 0.122
    Vb_g, Fb_g, Sb_g = build_cream_base_segment(radius_x=0.148, radius_z=0.140, base_height=giant_base_h, tail_len=0.165)
    write_palette_obj(os.path.join(giant_dir, "Part_SegBase.obj"), Vb_g, Fb_g, Sb_g, pivot=(0, 0, 0), crease_deg=54.0)

    giant_ring_specs = [
        # 6 articulated stacked plump rings with playful subtle S-curve!
        (0.146, 0.138, 0.094, -0.004),
        (0.142, 0.135, 0.092, -0.003),
        (0.138, 0.132, 0.092,  0.003),
        (0.134, 0.128, 0.090,  0.005),
        (0.128, 0.122, 0.088,  0.004),
        (0.122, 0.118, 0.084,  0.002),
    ]
    giant_seg_pivots = []
    cur_y = giant_base_h
    cur_z = 0.0
    for idx, (rx, rz, rh, zt) in enumerate(giant_ring_specs, start=1):
        Vr, Fr, Sr = build_cream_ring_segment(rx, rz, rh, z_tilt=zt, n_lon=18)
        write_palette_obj(os.path.join(giant_dir, f"Part_SegRing_{idx}.obj"), Vr, Fr, Sr, pivot=(0, 0, 0), crease_deg=54.0)
        if idx == 1:
            giant_seg_pivots.append({"name": f"Seg{idx}Pivot", "file": f"Part_SegRing_{idx}.obj", "local_pos_unity_lh": [0.0, round(giant_base_h, 5), 0.0]})
        else:
            prev_h = giant_ring_specs[idx - 2][2]
            prev_zt = giant_ring_specs[idx - 2][3]
            giant_seg_pivots.append({"name": f"Seg{idx}Pivot", "file": f"Part_SegRing_{idx}.obj", "local_pos_unity_lh": [0.0, round(prev_h, 5), round(prev_zt, 5)]})
        cur_y += rh
        cur_z += zt

    giant_head_scale = 1.08
    giant_head_rel_y = giant_ring_specs[-1][2] - 0.010
    giant_total_h = cur_y - 0.010 + head_top_rel_y * giant_head_scale
    giant_manifest = {
        "creature": "Manqu_Giant",
        "total_height_meters": round(giant_total_h, 4),
        "head_scale": giant_head_scale,
        "emotion_fx_anchor_unity_lh": [0.0, round(giant_total_h + 0.06, 4), round(cur_z, 4)],
        "pivots_unity_lh": {
            "Head_UnderTopSeg": [0.0, round(giant_head_rel_y, 5), round(giant_ring_specs[-1][3], 5)],
            "SideTail_UnderHead": to_unity_lh(sidetail_rel),
        },
        "segments_unity_lh": giant_seg_pivots,
    }
    with open(os.path.join(giant_dir, "rig_manifest.json"), "w", encoding="utf-8") as mf:
        json.dump(giant_manifest, mf, indent=2)

    print(
        f"MANQU_PIPELINE_OK -> {out_root}\n"
        f"  SharedHead: Head={len(Vh)}v/{len(Fh)}f (caps={caps_h}), Hair={len(Vhr)}v/{len(Fhr)}f (caps={caps_hr}), "
        f"SideTail={len(Vst)}v/{len(Fst)}f (caps={caps_st}), FacePlate={len(fp_v)}v\n"
        f"  Small : H={small_manifest['total_height_meters']:.3f}m | BodySmall={len(Vb_s)}v/{len(Fb_s)}f (caps={caps_bs})\n"
        f"  Large : H={large_manifest['total_height_meters']:.3f}m | Base + 3 articulated cream rings\n"
        f"  Giant : H={giant_manifest['total_height_meters']:.3f}m | Base + 6 articulated cream rings"
    )


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("--obj", default=r"d:\Unity_ProjectGame\Chu2uDungeon\UnityProject\Assets\_Project\Art\Models\Characters\Manqu\RawBaseline\Mesh_Manqu_RawTripo.obj")
    ap.add_argument("--tex", default=r"d:\Unity_ProjectGame\Chu2uDungeon\UnityProject\Assets\_Project\Art\Models\Characters\Manqu\RawBaseline\Tex_Manqu_RawTripo.jpg")
    ap.add_argument("--out", default=r"d:\Unity_ProjectGame\Chu2uDungeon\UnityProject\Assets\_Project\Art\Models\Characters\Manqu")
    ap.add_argument("--small-height", type=float, default=0.56)
    args = ap.parse_args()
    process_manqu(args.obj, args.tex, args.out, small_height=args.small_height)
