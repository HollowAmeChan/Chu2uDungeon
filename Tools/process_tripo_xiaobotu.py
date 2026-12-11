#!/usr/bin/env python3
r"""
Tripo Smart Mesh P2 -> Dual-Hat Modular Low-Poly Mascot Pipeline for Xiaobotu (小博兔 · 弥月 Mizuki 粉丝迷你站立白兔).

Strictly follows Chu2uDungeon Monster SOP v1.2, SOP v2.4 (ellipsoidal smooth normal transfer +
16-color pure palette UV + matte no-highlight FacePlate + 12 FPS motion), and 4-Profile Outline
Architecture (_InternalOutlineMask = 0.25 SoftChromaticActor).

Outputs 100% shared mini standing white bunny base + 2 independent hat attachment packs under:
  UnityProject/Assets/_Project/Art/Models/Characters/Xiaobotu/
    Shared Mini Standing White Bunny Base (100% identical between Xiaobotu & Xiaobotu_Witch!):
      - Part_Body.obj         : Seamless no-waist marshmallow-cylinder white bunny torso + standing short feet
                                (1x smooth-healed front cheek, watertight capped ear sockets, ellipsoidal smooth normals)
      - Part_EarL.obj         : Character's LEFT upright bunny ear + soft pastel pink inner ear (pivoted at ear root)
      - Part_EarR.obj         : Character's RIGHT upright bunny ear + soft pastel pink inner ear (pivoted at ear root)
      - Part_ArmL.obj         : Character's LEFT ultra-short stubby nub arm (pivoted at shoulder socket)
      - Part_ArmR.obj         : Character's RIGHT ultra-short stubby nub arm (pivoted at shoulder socket)
      - Part_Tail.obj         : Faceted fluffy white pom-pom bunny tail (pivoted at tail root)
      - Part_FacePlate.obj    : Smooth conformal front facial patch (+9mm outward, 1.35:1 UV aspect, zero highlight)
      - Part_EmotionFX.obj    : Upright billboard quad above crown for 6-frame 12 FPS StarSpark / Dizzy FX strips
    Variant 1 — Default Scholar Cap (Xiaobotu):
      - Part_Cap_Doctor.obj   : Thick matte charcoal-black square mortarboard + skullcap + top button + top gold cord
                                (thickened >= 2.0cm to survive 53 px/m inner outline cleanly!)
      - Part_CapTassel.obj    : Chunky golden-yellow tassel knot & bell pivoted at board drop edge (12 FPS PixelSpringBone!)
    Variant 2 — Witch Hat (Xiaobotu_Witch, ref xiaobotu_05_variant_witch_hat.png & Stage 0A v2):
      - Part_Cap_Witch.obj    : Deep charcoal-violet wide wavy thick brim (>= 2.2cm) + lower conical crown hugging
                                between EarL & EarR (both ears poke cleanly up through brim!) + raised 3D white
                                4-pointed star emblem ('✦') on front viewer-left!
      - Part_WitchHatTip_0.obj: Overlapping lower crooked witch hat tip segment (PixelSpringBone bone 0)
      - Part_WitchHatTip_1.obj: Overlapping upper pointed witch hat tip segment (PixelSpringBone bone 1)
    Manifest:
      - rig_manifest.json     : Exact dimensions & Unity LH attachment pivots for Chu2uCoreAssetsBuilder.
"""

import argparse
import json
import math
import os
import subprocess
import tempfile
from collections import defaultdict, deque
import numpy as np

# 16-Color Palette Slot Indices (shared with Tools/generate_xiaobotu_assets.py)
IDX_BODY_WHITE     = 0
IDX_BODY_SHADE     = 1
IDX_EAR_PINK       = 2
IDX_EAR_DEEP       = 3
IDX_TAIL_WHITE     = 4
IDX_DOCCAP_MAIN    = 5
IDX_DOCCAP_SHADE   = 6
IDX_DOCCAP_HI      = 7
IDX_TASSEL_GOLD    = 8
IDX_TASSEL_DEEP    = 9
IDX_WITCH_MAIN     = 10
IDX_WITCH_SHADE    = 11
IDX_WITCH_BAND     = 12
IDX_WITCH_STAR     = 13
IDX_ACCENT_PINK    = 14
IDX_ACCENT_VIOLET  = 15


def load_rgb_image(path):
    """Loads any JPG/PNG to RGB numpy array via .NET System.Drawing (zero external PIL dependency)."""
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


def find_connected_components(num_verts, faces):
    adj = defaultdict(set)
    for fa in faces:
        n = len(fa)
        for k in range(n):
            a, b = fa[k], fa[(k + 1) % n]
            adj[a].add(b)
            adj[b].add(a)
    vis = set()
    comps = []
    for i in range(num_verts):
        if i in vis:
            continue
        q = deque([i])
        vis.add(i)
        c = []
        while q:
            u = q.popleft()
            c.append(u)
            for nb in adj[u]:
                if nb not in vis:
                    vis.add(nb)
                    q.append(nb)
        comps.append(c)
    comps.sort(key=len, reverse=True)
    v2c = {vi: cid for cid, c in enumerate(comps) for vi in c}
    return comps, v2c


def compute_face_normals(V, faces):
    fns = np.zeros((len(faces), 3), dtype=np.float32)
    for fi, fa in enumerate(faces):
        p0, p1, p2 = V[fa[0]], V[fa[1]], V[fa[2]]
        n = np.cross(p1 - p0, p2 - p0)
        nl = float(np.linalg.norm(n))
        fns[fi] = (n / nl) if nl > 1e-8 else np.array([0.0, 1.0, 0.0], dtype=np.float32)
    return fns


def cap_open_boundary_loops(V_list, faces_list, face_slots, cap_slot):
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
            while cur != start and guard < 256:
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
    sub_v = []
    sub_f = []
    sub_s = []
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
                      crease_deg=50.0, ellipsoid_regions=None):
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
                            blend = reg.get("blend", 0.85)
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
        f.write(f"# Chu2uDungeon Xiaobotu Part: {os.path.basename(out_path)}\n")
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
        f.write(f"# Chu2uDungeon Xiaobotu UV Part: {os.path.basename(out_path)}\n")
        for x, y, z in V_arr:
            f.write(f"v {x:.6f} {y:.6f} {z:.6f}\n")
        for u, v in uvs:
            f.write(f"vt {u:.6f} {v:.6f}\n")
        for nx, ny, nz in vn:
            f.write(f"vn {nx:.6f} {ny:.6f} {nz:.6f}\n")
        for fa in faces:
            toks = [f"{vi+1}/{vi+1}/{vi+1}" for vi in fa]
            f.write("f " + " ".join(toks) + "\n")


def build_conformal_faceplate(front_pts, half_w, y_bot, y_top, offset_z, nx=10, ny=7):
    """Builds a smooth curved conformal front facial patch hugging Xiaobotu's cylindrical cheek."""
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
            w = 1.0 / (dxy[near] + 0.012) ** 1.5
            z_surf = float(np.sum(front_pts[near, 2] * w) / np.sum(w))
            edge_lift = 0.0022 * ((abs(uf - 0.5) * 2.0) ** 2 + (abs(vf - 0.5) * 2.0) ** 2)
            mp_v.append([x, y, z_surf + offset_z + edge_lift])
            # OBJ -X -> Unity +X (viewer's LEFT when character faces +Z), so uf in [0..1] maps cleanly Left->Right!
            mp_uv.append([uf, vf])
    mp_faces = []
    for j in range(ny):
        for i in range(nx):
            a = j * (nx + 1) + i
            mp_faces.append([a, a + 1, a + (nx + 1) + 1, a + (nx + 1)])
    return np.array(mp_v, dtype=np.float32), mp_faces, np.array(mp_uv, dtype=np.float32)


def build_billboard_quad(out_path, half_w=0.22):
    v = np.array([
        [-half_w, 0.0, 0.0],
        [ half_w, 0.0, 0.0],
        [ half_w, half_w * 2.0, 0.0],
        [-half_w, half_w * 2.0, 0.0],
    ], dtype=np.float32)
    uv = np.array([[0.0, 0.0], [1.0, 0.0], [1.0, 1.0], [0.0, 1.0]], dtype=np.float32)
    write_uv_obj(out_path, v, [[0, 1, 2, 3]], uv, smooth_normals=False)


def append_closed_tube(verts, faces, slots, rings, ring_slots, cap_bottom_slot=None, cap_top_slot=None):
    """
    Appends a watertight faceted tube/cone defined by a list of rings (each ring = list of N 3D points).
    Rings are assumed ordered counter-clockwise when viewed from +Y (top), so outward normals point radially out!
    """
    n_rings = len(rings)
    n_seg = len(rings[0])
    ring_idx = []
    for r in rings:
        row = []
        for p in r:
            row.append(len(verts))
            verts.append([float(p[0]), float(p[1]), float(p[2])])
        ring_idx.append(row)

    for j in range(n_rings - 1):
        sl = ring_slots[j]
        for i in range(n_seg):
            i2 = (i + 1) % n_seg
            a = ring_idx[j][i]
            b = ring_idx[j][i2]
            c = ring_idx[j + 1][i2]
            d = ring_idx[j + 1][i]
            # Check outward orientation against ring centroid
            p0, p1, p2 = np.array(verts[a]), np.array(verts[b]), np.array(verts[d])
            fn = np.cross(p1 - p0, p2 - p0)
            ctr = np.mean([verts[k] for k in ring_idx[j]], axis=0)
            rad = ((p0 + p1 + p2) / 3.0) - ctr
            if float(np.dot(fn, rad)) >= 0.0:
                faces.append([a, b, c, d])
            else:
                faces.append([a, d, c, b])
            slots.append(sl)

    if cap_bottom_slot is not None:
        ctr_b = np.mean([verts[k] for k in ring_idx[0]], axis=0)
        cb = len(verts)
        verts.append(ctr_b.tolist())
        for i in range(n_seg):
            i2 = (i + 1) % n_seg
            a, b = ring_idx[0][i], ring_idx[0][i2]
            p0, p1, p2 = np.array(verts[cb]), np.array(verts[b]), np.array(verts[a])
            fn = np.cross(p1 - p0, p2 - p0)
            if fn[1] <= 0.0:
                faces.append([cb, b, a])
            else:
                faces.append([cb, a, b])
            slots.append(cap_bottom_slot)

    if cap_top_slot is not None:
        ctr_t = np.mean([verts[k] for k in ring_idx[-1]], axis=0)
        ct = len(verts)
        verts.append(ctr_t.tolist())
        for i in range(n_seg):
            i2 = (i + 1) % n_seg
            a, b = ring_idx[-1][i], ring_idx[-1][i2]
            p0, p1, p2 = np.array(verts[ct]), np.array(verts[a]), np.array(verts[b])
            fn = np.cross(p1 - p0, p2 - p0)
            if fn[1] >= 0.0:
                faces.append([ct, a, b])
            else:
                faces.append([ct, b, a])
            slots.append(cap_top_slot)


def make_ellipse_ring(center, rx, rz, n_seg=18, tilt_x_rad=0.0, tilt_z_rad=0.0, wave_fn=None):
    """Builds a 3D ring of points around center with optional X/Z tilt and organic brim wave."""
    cx, cy, cz = center
    c_tx, s_tx = math.cos(tilt_x_rad), math.sin(tilt_x_rad)
    c_tz, s_tz = math.cos(tilt_z_rad), math.sin(tilt_z_rad)
    pts = []
    for i in range(n_seg):
        th = (2.0 * math.pi * i) / float(n_seg)
        lx = rx * math.cos(th)
        lz = rz * math.sin(th)
        ly = wave_fn(th) if wave_fn is not None else 0.0
        # Rotate around X then Z
        y1 = ly * c_tx - lz * s_tx
        z1 = ly * s_tx + lz * c_tx
        x2 = lx * c_tz - y1 * s_tz
        y2 = lx * s_tz + y1 * c_tz
        pts.append([cx + x2, cy + y2, cz + z1])
    return pts


def append_4point_star_emblem(verts, faces, slots, center, normal_dir, up_dir, rx=0.028, ry=0.036, thick=0.011, slot=IDX_WITCH_STAR):
    """Sculpts a bold, crisp, watertight 3D 4-pointed star ('✦') emblem hugging the front witch hat cone!"""
    n = np.asarray(normal_dir, dtype=np.float32)
    n /= max(1e-6, float(np.linalg.norm(n)))
    u = np.asarray(up_dir, dtype=np.float32)
    u = u - n * float(np.dot(u, n))
    u /= max(1e-6, float(np.linalg.norm(u)))
    r = np.cross(u, n)
    r /= max(1e-6, float(np.linalg.norm(r)))

    c = np.asarray(center, dtype=np.float32)
    # 8 alternating outer tips + inner waist corners (sharp diamond 4-point star!)
    inner_scale = 0.28
    outline_2d = [
        (0.0, ry),                         # Top tip
        (rx * inner_scale, ry * inner_scale),
        (rx, 0.0),                         # Right tip
        (rx * inner_scale, -ry * inner_scale),
        (0.0, -ry),                        # Bottom tip
        (-rx * inner_scale, -ry * inner_scale),
        (-rx, 0.0),                        # Left tip
        (-rx * inner_scale, ry * inner_scale),
    ]

    front_ring = []
    back_ring = []
    for px, py in outline_2d:
        p_base = c + r * px + u * py
        front_ring.append(len(verts))
        verts.append((p_base + n * (thick * 0.65)).tolist())
        back_ring.append(len(verts))
        verts.append((p_base - n * (thick * 0.55)).tolist())

    # Front apex slightly domed for cute faceted catch-light!
    f_ctr = len(verts)
    verts.append((c + n * (thick * 0.95)).tolist())
    b_ctr = len(verts)
    verts.append((c - n * (thick * 0.55)).tolist())

    m = len(outline_2d)
    for i in range(m):
        i2 = (i + 1) % m
        # Front cap
        p0, p1, p2 = np.array(verts[f_ctr]), np.array(verts[front_ring[i]]), np.array(verts[front_ring[i2]])
        fn = np.cross(p1 - p0, p2 - p0)
        if float(np.dot(fn, n)) >= 0.0:
            faces.append([f_ctr, front_ring[i], front_ring[i2]])
            faces.append([b_ctr, back_ring[i2], back_ring[i]])
            faces.append([front_ring[i], back_ring[i], back_ring[i2], front_ring[i2]])
        else:
            faces.append([f_ctr, front_ring[i2], front_ring[i]])
            faces.append([b_ctr, back_ring[i], back_ring[i2]])
            faces.append([front_ring[i2], back_ring[i2], back_ring[i], front_ring[i]])
        slots.extend([slot, slot, slot])


def build_witch_hat_assembly(crown_y, ear_x_abs, scale):
    """
    Sculpts Xiaobotu_Witch's iconic oversized crooked charcoal-violet witch hat (ref xiaobotu_05 & Stage 0A v2):
      - Part_Cap_Witch: Thick wide wavy brim (>= 2.2cm) + snug lower conical crown sitting BETWEEN EarL & EarR
        so BOTH white pink-lined ears poke cleanly upward through the wide brim with ZERO clipping!
      - Raised crisp white 4-pointed star emblem ('✦') on the front cone viewer-left (OBJ -X -> Unity +X)!
      - Part_WitchHatTip_0 & Part_WitchHatTip_1: Two overlapping watertight crooked cone tip segments leaning
        toward viewer-right (OBJ +X -> Unity -X) for silky 12 FPS PixelSpringBone bounce!
    """
    n_seg = 18
    # Scale factors anchored to crown_y (~0.464m at height=0.58m)
    s = scale / 0.58
    brim_y = crown_y - 0.004 * s  # Raised +1.2cm so overhead 50 deg camera NEVER clips Xiaobotu's eyes!
    hat_cz = -0.004 * s

    # --- 1. Part_Cap_Witch (Wide Wavy Brim + Hatband + Lower Cone + Raised White 4-Point Star) ---
    wv, wf, ws = [], [], []

    # Thick watertight wide brim: playful sideways tilt + overhead-friendly backward tilt (-11.5 deg) so front brim clears eyes 100%!
    brim_tilt_z = math.radians(-4.5)
    brim_tilt_x = math.radians(-11.5)

    def brim_wave(th):
        # Gentle organic witch hat brim ripple: slight front lift (+Z -> sin(th) > 0) for wide-open face visibility!
        return (0.006 * math.cos(2.0 * th - 0.4) + 0.011 * math.sin(th)) * s

    brim_thick = 0.022 * s  # >= 2.2cm thick so brim NEVER breaks at 53 px/m!
    r_in_x, r_in_z   = 0.068 * s, 0.074 * s
    r_mid_x, r_mid_z = 0.156 * s, 0.144 * s
    r_out_x, r_out_z = 0.240 * s, 0.210 * s

    # Construct brim as a closed annular loop (top-inner -> top-mid -> top-outer -> bot-outer -> bot-mid -> bot-inner -> top-inner)
    ring_ti = make_ellipse_ring((0.0, brim_y + 0.012 * s, hat_cz), r_in_x,  r_in_z,  n_seg, brim_tilt_x, brim_tilt_z)
    ring_tm = make_ellipse_ring((0.0, brim_y + 0.003 * s, hat_cz), r_mid_x, r_mid_z, n_seg, brim_tilt_x, brim_tilt_z, lambda th: 0.5 * brim_wave(th))
    ring_to = make_ellipse_ring((0.0, brim_y - 0.012 * s, hat_cz), r_out_x, r_out_z, n_seg, brim_tilt_x, brim_tilt_z, brim_wave)
    ring_bo = make_ellipse_ring((0.0, brim_y - 0.012 * s - brim_thick, hat_cz), r_out_x * 0.99, r_out_z * 0.99, n_seg, brim_tilt_x, brim_tilt_z, brim_wave)
    ring_bm = make_ellipse_ring((0.0, brim_y + 0.003 * s - brim_thick, hat_cz), r_mid_x, r_mid_z, n_seg, brim_tilt_x, brim_tilt_z, lambda th: 0.5 * brim_wave(th))
    ring_bi = make_ellipse_ring((0.0, brim_y + 0.012 * s - brim_thick, hat_cz), r_in_x,  r_in_z,  n_seg, brim_tilt_x, brim_tilt_z)

    brim_rings = [ring_ti, ring_tm, ring_to, ring_bo, ring_bm, ring_bi]
    brim_idx = []
    for r in brim_rings:
        row = []
        for p in r:
            row.append(len(wv))
            wv.append(p)
        brim_idx.append(row)

    # Connect consecutive annular rings with 100% tilt-exact outward normals (zero backface flipping on tilted rear brim!)
    ring_pair_slots = [IDX_WITCH_MAIN, IDX_WITCH_MAIN, IDX_WITCH_SHADE, IDX_WITCH_SHADE, IDX_WITCH_SHADE, IDX_WITCH_SHADE]
    # Exact brim local +Y up vector after rotating by (brim_tilt_x, brim_tilt_z)
    up_x0 = 0.0
    up_y1 = math.cos(brim_tilt_x)
    up_z1 = math.sin(brim_tilt_x)
    brim_up = np.array([-up_y1 * math.sin(brim_tilt_z), up_y1 * math.cos(brim_tilt_z), up_z1], dtype=np.float32)
    brim_center = np.array([0.0, brim_y - 0.5 * brim_thick, hat_cz], dtype=np.float32)

    for k in range(len(brim_rings)):
        k2 = (k + 1) % len(brim_rings)
        sl = ring_pair_slots[k]
        for i in range(n_seg):
            i2 = (i + 1) % n_seg
            a, b, c, d = brim_idx[k][i], brim_idx[k][i2], brim_idx[k2][i2], brim_idx[k2][i]
            p0, p1, p2, p3 = np.array(wv[a]), np.array(wv[b]), np.array(wv[c]), np.array(wv[d])
            fn = np.cross(p1 - p0, p3 - p0)
            fc = 0.25 * (p0 + p1 + p2 + p3)
            rad_xz = fc - brim_center
            rad_xz[1] = 0.0
            if k in (0, 1):
                expected = brim_up          # Top surface of brim -> always points along tilted +Up!
            elif k == 2:
                expected = rad_xz           # Outer brim edge -> always points radially outward!
            elif k in (3, 4):
                expected = -brim_up         # Bottom underside of brim -> always points along tilted -Up!
            else:
                expected = -rad_xz          # Inner collar inside head -> always points radially inward!
            if float(np.dot(fn, expected)) >= 0.0:
                wf.append([a, b, c, d])
            else:
                wf.append([a, d, c, b])
            ws.append(sl)

    # Lower conical crown sitting cleanly BETWEEN EarL (+X) and EarR (-X) so BOTH white ears poke cleanly through brim!
    # Ear inner edge is around |X| ~ 0.058*s -> keep cone base Rx ~ 0.088*s (tapers quickly to 0.068*s at ear mid-height,
    # hugging snugly between the ears just like xiaobotu_05 & Stage 0A v2!).
    c0_y = brim_y - 0.008 * s
    cone_rings = [
        make_ellipse_ring((0.000 * s, c0_y,            hat_cz + 0.004 * s), 0.092 * s, 0.104 * s, n_seg, brim_tilt_x, brim_tilt_z),
        make_ellipse_ring((0.002 * s, c0_y + 0.028 * s, hat_cz + 0.003 * s), 0.094 * s, 0.102 * s, n_seg, brim_tilt_x, brim_tilt_z), # subtle hatband
        make_ellipse_ring((0.006 * s, c0_y + 0.056 * s, hat_cz + 0.001 * s), 0.080 * s, 0.088 * s, n_seg, brim_tilt_x, brim_tilt_z * 1.3),
        make_ellipse_ring((0.015 * s, c0_y + 0.098 * s, hat_cz - 0.004 * s), 0.062 * s, 0.068 * s, n_seg, brim_tilt_x, brim_tilt_z * 1.8),
        make_ellipse_ring((0.028 * s, c0_y + 0.132 * s, hat_cz - 0.010 * s), 0.047 * s, 0.051 * s, n_seg, brim_tilt_x, brim_tilt_z * 2.2),
    ]
    append_closed_tube(
        wv, wf, ws, cone_rings,
        ring_slots=[IDX_WITCH_BAND, IDX_WITCH_MAIN, IDX_WITCH_MAIN, IDX_WITCH_MAIN],
        cap_bottom_slot=IDX_WITCH_SHADE, cap_top_slot=IDX_WITCH_MAIN
    )

    # Raised crisp pure-white 4-pointed star emblem ('✦') on front cone viewer-left (OBJ -X -> Unity +X)!
    # Matches xiaobotu_05_variant_witch_hat.png & Stage 0A v2!
    star_y = c0_y + 0.072 * s
    star_x = -0.022 * s   # Viewer's left on front view!
    star_z = hat_cz + 0.080 * s
    append_4point_star_emblem(
        wv, wf, ws,
        center=(star_x, star_y, star_z),
        normal_dir=(-0.26, 0.24, 0.93),
        up_dir=(0.06, 0.96, -0.24),
        rx=0.030 * s, ry=0.039 * s, thick=0.012 * s,
        slot=IDX_WITCH_STAR
    )

    # --- 2. Part_WitchHatTip_0 (Lower Crooked Tip Segment — PixelSpringBone Bone 0!) ---
    # Overlaps -1.4cm inside lower cone so bending NEVER exposes gaps!
    piv_tip0 = np.array([0.024 * s, c0_y + 0.120 * s, hat_cz - 0.008 * s], dtype=np.float32)
    t0v, t0f, t0s = [], [], []
    tip0_rings = [
        make_ellipse_ring((0.020 * s, c0_y + 0.110 * s, hat_cz - 0.006 * s), 0.052 * s, 0.056 * s, n_seg, brim_tilt_x, math.radians(-12.0)),
        make_ellipse_ring((0.038 * s, c0_y + 0.148 * s, hat_cz - 0.014 * s), 0.040 * s, 0.043 * s, n_seg, brim_tilt_x, math.radians(-22.0)),
        make_ellipse_ring((0.062 * s, c0_y + 0.180 * s, hat_cz - 0.024 * s), 0.028 * s, 0.030 * s, n_seg, brim_tilt_x, math.radians(-32.0)),
    ]
    append_closed_tube(
        t0v, t0f, t0s, tip0_rings,
        ring_slots=[IDX_WITCH_MAIN, IDX_WITCH_MAIN],
        cap_bottom_slot=IDX_WITCH_SHADE, cap_top_slot=IDX_WITCH_MAIN
    )

    # --- 3. Part_WitchHatTip_1 (Upper Crooked Pointed Tip — PixelSpringBone Bone 1!) ---
    piv_tip1 = np.array([0.056 * s, c0_y + 0.172 * s, hat_cz - 0.022 * s], dtype=np.float32)
    t1v, t1f, t1s = [], [], []
    tip1_rings = [
        make_ellipse_ring((0.053 * s, c0_y + 0.166 * s, hat_cz - 0.020 * s), 0.031 * s, 0.033 * s, n_seg, brim_tilt_x, math.radians(-30.0)),
        make_ellipse_ring((0.082 * s, c0_y + 0.198 * s, hat_cz - 0.032 * s), 0.018 * s, 0.019 * s, n_seg, brim_tilt_x, math.radians(-42.0)),
        make_ellipse_ring((0.114 * s, c0_y + 0.218 * s, hat_cz - 0.042 * s), 0.005 * s, 0.005 * s, n_seg, brim_tilt_x, math.radians(-50.0)),
    ]
    append_closed_tube(
        t1v, t1f, t1s, tip1_rings,
        ring_slots=[IDX_WITCH_MAIN, IDX_WITCH_MAIN],
        cap_bottom_slot=IDX_WITCH_SHADE, cap_top_slot=IDX_WITCH_MAIN
    )

    return (
        (np.array(wv, dtype=np.float32), wf, ws),
        (np.array(t0v, dtype=np.float32), t0f, t0s, piv_tip0),
        (np.array(t1v, dtype=np.float32), t1f, t1s, piv_tip1),
    )


def to_unity_lh(p):
    """OBJ import into Unity negates X! So OBJ (x, y, z) -> Unity LH (-x, y, z)."""
    return [round(-float(p[0]), 5), round(float(p[1]), 5), round(float(p[2]), 5)]


def process_xiaobotu(raw_obj, raw_tex, out_dir, target_ear_height=0.58):
    os.makedirs(out_dir, exist_ok=True)
    V_raw, UV, faces, face_uvs = load_obj(raw_obj)
    tex = load_rgb_image(raw_tex)
    th, tw, _ = tex.shape

    # Tripo raw (+X forward, +Y up, -Z char-left) -> RH OBJ (+Z forward, +Y up, +X char-left)
    Vn = np.column_stack([-V_raw[:, 2], V_raw[:, 1] - V_raw[:, 1].min(), V_raw[:, 0]]).astype(np.float32)
    comps, v2c = find_connected_components(len(Vn), faces)
    c_faces = defaultdict(list)
    for fi, fa in enumerate(faces):
        c_faces[v2c[fa[0]]].append(fi)

    # Scale so C00 ear tips reach target_ear_height (default 0.58m -> mini standing bunny!)
    c0_pts = Vn[comps[0]]
    raw_ear_h = float(c0_pts[:, 1].max() - c0_pts[:, 1].min())
    scale = target_ear_height / max(1e-5, raw_ear_h)

    V = Vn * scale
    # Center X symmetrically on C00 body & center Z on main cylinder center
    x_mid = 0.5 * (float(V[comps[0], 0].min()) + float(V[comps[0], 0].max()))
    z_mid = 0.5 * (float(V[comps[0], 2].min()) + float(V[comps[0], 2].max()))
    V[:, 0] -= x_mid
    V[:, 2] -= z_mid

    # Sample raw albedo per face
    face_rgb = np.zeros((len(faces), 3), dtype=np.float32)
    face_ctr = np.zeros((len(faces), 3), dtype=np.float32)
    for fi, fa in enumerate(faces):
        face_ctr[fi] = V[fa].mean(axis=0)
        u = np.mean([UV[ti][0] for ti in face_uvs[fi]])
        v = 1.0 - np.mean([UV[ti][1] for ti in face_uvs[fi]])
        face_rgb[fi] = tex[int(np.clip(v * (th - 1), 0, th - 1)), int(np.clip(u * (tw - 1), 0, tw - 1))]

    # Classify every connected component semantically
    comp_role = {}
    eye_face_pts = []
    for cid, vs in enumerate(comps):
        pts = V[vs]
        ctr = pts.mean(axis=0)
        if cid == 0:
            comp_role[cid] = "MainBunny"
            continue
        med = np.median(face_rgb[c_faces[cid]], axis=0)
        r, g, b = float(med[0]), float(med[1]), float(med[2])
        yc_n = ctr[1] / target_ear_height

        # Gold tassel islands (yellow-gold: R > 180, G > 130, B < 110)
        if r > 175 and g > 125 and b < 115:
            # Top cord on mortarboard (yc_n > 0.82) vs hanging knot & bell (yc_n <= 0.82)
            comp_role[cid] = "DocCapCord" if yc_n > 0.82 else "DocCapTassel"
        # Dark charcoal islands: either Doctor Cap (yc_n > 0.72) or baked Eyes/Lids/Mouth (0.45 < yc_n < 0.68)!
        elif r < 80 and g < 80 and b < 85:
            if yc_n > 0.70:
                comp_role[cid] = "DocCapDark"
            else:
                comp_role[cid] = "BakedFaceDrop"
                eye_face_pts.append(pts)
        # Pure white islands: ArmL (+X), ArmR (-X), Tail (-Z)!
        else:
            if ctr[2] < -0.10 * (target_ear_height / 0.58):
                comp_role[cid] = "Tail"
            elif ctr[0] > 0.08 * (target_ear_height / 0.58):
                comp_role[cid] = "ArmL"
            elif ctr[0] < -0.08 * (target_ear_height / 0.58):
                comp_role[cid] = "ArmR"
            else:
                comp_role[cid] = "MainBunny"

    print("Classified components:", {cid: (comp_role[cid], len(comps[cid])) for cid in range(len(comps))})

    # Partition faces cleanly into shared bunny parts + Doctor Cap parts!
    body_faces, earL_faces, earR_faces = [], [], []
    armL_faces, armR_faces, tail_faces = [], [], []
    doccap_faces, tassel_faces = [], []
    face_slots = [IDX_BODY_WHITE] * len(faces)

    ear_cut_y = 0.785 * target_ear_height
    ear_cut_x = 0.042 * target_ear_height
    fns_all = compute_face_normals(V, faces)

    for fi, fa in enumerate(faces):
        cid = v2c[fa[0]]
        role = comp_role[cid]
        fc = face_ctr[fi]
        fn = fns_all[fi]
        r, g, b = face_rgb[fi]

        if role == "BakedFaceDrop":
            continue
        elif role == "ArmL":
            armL_faces.append(fi)
            face_slots[fi] = IDX_BODY_WHITE
        elif role == "ArmR":
            armR_faces.append(fi)
            face_slots[fi] = IDX_BODY_WHITE
        elif role == "Tail":
            tail_faces.append(fi)
            face_slots[fi] = IDX_TAIL_WHITE
        elif role == "DocCapDark":
            doccap_faces.append(fi)
            # Slightly lighter top button/top board vs dark underside
            if fn[1] < -0.45:
                face_slots[fi] = IDX_DOCCAP_SHADE
            elif fc[1] > 0.875 * target_ear_height and abs(fc[0]) < 0.03:
                face_slots[fi] = IDX_DOCCAP_HI
            else:
                face_slots[fi] = IDX_DOCCAP_MAIN
        elif role == "DocCapCord":
            doccap_faces.append(fi)
            face_slots[fi] = IDX_TASSEL_GOLD
        elif role == "DocCapTassel":
            tassel_faces.append(fi)
            face_slots[fi] = IDX_TASSEL_DEEP if (fn[1] < -0.35 or fc[1] < 0.735 * target_ear_height) else IDX_TASSEL_GOLD
        else:
            # MainBunny (C00): split upright EarL (+X) and EarR (-X) cleanly from seamless cylinder Body!
            is_ear_l = (fc[1] > ear_cut_y) and (fc[0] > ear_cut_x)
            is_ear_r = (fc[1] > ear_cut_y) and (fc[0] < -ear_cut_x)
            if is_ear_l or is_ear_r:
                if is_ear_l:
                    earL_faces.append(fi)
                else:
                    earR_faces.append(fi)
                # Detect pastel pink inner ear via albedo + front-facing geometric concavity check!
                is_pink_albedo = (r - g > 9.0) and (r > 195.0)
                is_front_cavity = (fn[2] > 0.42) and (fc[2] > -0.008 * target_ear_height) and (
                    0.825 * target_ear_height < fc[1] < 0.962 * target_ear_height
                ) and (0.105 * target_ear_height < abs(fc[0]) < 0.205 * target_ear_height)
                if is_pink_albedo or is_front_cavity:
                    face_slots[fi] = IDX_EAR_DEEP if fc[1] < 0.865 * target_ear_height else IDX_EAR_PINK
                else:
                    face_slots[fi] = IDX_BODY_WHITE
            else:
                body_faces.append(fi)
                # Subtle soft shade only on foot soles
                face_slots[fi] = IDX_BODY_SHADE if (fc[1] < 0.015 * target_ear_height) else IDX_BODY_WHITE

    # Extract each submesh watertight!
    Vb, Fb, Sb, caps_b    = extract_submesh(V, faces, face_slots, body_faces, cap_slot=IDX_BODY_WHITE)
    Vel, Fel, Sel, caps_el = extract_submesh(V, faces, face_slots, earL_faces, cap_slot=IDX_BODY_WHITE)
    Ver, Fer, Ser, caps_er = extract_submesh(V, faces, face_slots, earR_faces, cap_slot=IDX_BODY_WHITE)
    Val, Fal, Sal, _       = extract_submesh(V, faces, face_slots, armL_faces)
    Var, Far, Sar, _       = extract_submesh(V, faces, face_slots, armR_faces)
    Vt, Ft, St, _          = extract_submesh(V, faces, face_slots, tail_faces)
    Vdc, Fdc, Sdc, _       = extract_submesh(V, faces, face_slots, doccap_faces)
    Vts, Fts, Sts, _       = extract_submesh(V, faces, face_slots, tassel_faces)

    # Thicken mortarboard square plate slightly along Y (+-4mm) so it stays chunky & bold at 53 px/m!
    for vi in range(len(Vdc)):
        if Vdc[vi, 1] > 0.835 * target_ear_height and (abs(Vdc[vi, 0]) > 0.055 or abs(Vdc[vi, 2]) > 0.065):
            Vdc[vi, 1] += 0.0035

    # Shift hanging golden tassel cleanly to outer-right corner of mortarboard so it NEVER overlaps Xiaobotu's right eye!
    s_rel = target_ear_height / 0.58
    tassel_shift = np.array([0.026 * s_rel, 0.016 * s_rel, -0.026 * s_rel], dtype=np.float32)
    Vts = Vts + tassel_shift[None, :]
    for vi in range(len(Vdc)):
        if Vdc[vi, 0] > 0.030 * s_rel and Vdc[vi, 1] > 0.82 * target_ear_height and Vdc[vi, 2] > 0.045 * s_rel:
            t_pull = np.clip((Vdc[vi, 0] - 0.030 * s_rel) / (0.045 * s_rel), 0.0, 1.0)
            Vdc[vi] += tassel_shift * t_pull

    # Anatomical pivots (RH OBJ coordinates)
    crown_y = float(Vb[:, 1].max())
    ear_x_abs = 0.5 * (abs(float(Vel[:, 0].mean())) + abs(float(Ver[:, 0].mean())))
    piv_ear_l = np.array([ float(Vel[:, 0].mean()), float(Vel[:, 1].min()) + 0.008, float(Vel[:, 2].mean())], dtype=np.float32)
    piv_ear_r = np.array([ float(Ver[:, 0].mean()), float(Ver[:, 1].min()) + 0.008, float(Ver[:, 2].mean())], dtype=np.float32)
    piv_arm_l = np.array([ float(Val[:, 0].min()) + 0.012, float(Val[:, 1].max()) - 0.018, float(Val[:, 2].mean())], dtype=np.float32)
    piv_arm_r = np.array([ float(Var[:, 0].max()) - 0.012, float(Var[:, 1].max()) - 0.018, float(Var[:, 2].mean())], dtype=np.float32)
    piv_tail  = np.array([ 0.0, float(Vt[:, 1].mean()), float(Vt[:, 2].max()) - 0.008], dtype=np.float32)
    piv_hat   = np.array([ 0.0, crown_y - 0.012, 0.005], dtype=np.float32)
    # Golden tassel spring pivot sits right at the top of the hanging tassel knot!
    piv_tassel = np.array([ float(Vts[:, 0].mean()), float(Vts[:, 1].max()) - 0.004, float(Vts[:, 2].mean())], dtype=np.float32)

    # Silky smooth cylindrical/ellipsoidal normals on Xiaobotu's marshmallow body (zero faceted smudges on white cheek!)
    body_ctr = np.array([0.0, crown_y * 0.50, 0.0], dtype=np.float32)
    body_ellipsoids = [{
        "mask_fn": lambda p, sl: sl == IDX_BODY_WHITE and p[1] > 0.055 * target_ear_height,
        "center": body_ctr,
        "scale_xyz": np.array([1.12, 0.72, 1.12], dtype=np.float32),
        "blend": 0.78,
    }]

    # Export 100% shared mini standing white bunny parts!
    write_palette_obj(os.path.join(out_dir, "Part_Body.obj"), Vb, Fb, Sb, pivot=(0, 0, 0), crease_deg=50.0, ellipsoid_regions=body_ellipsoids)
    write_palette_obj(os.path.join(out_dir, "Part_EarL.obj"), Vel, Fel, Sel, pivot=piv_ear_l, crease_deg=48.0)
    write_palette_obj(os.path.join(out_dir, "Part_EarR.obj"), Ver, Fer, Ser, pivot=piv_ear_r, crease_deg=48.0)
    write_palette_obj(os.path.join(out_dir, "Part_ArmL.obj"), Val, Fal, Sal, pivot=piv_arm_l, crease_deg=60.0)
    write_palette_obj(os.path.join(out_dir, "Part_ArmR.obj"), Var, Far, Sar, pivot=piv_arm_r, crease_deg=60.0)
    write_palette_obj(os.path.join(out_dir, "Part_Tail.obj"), Vt, Ft, St, pivot=piv_tail, crease_deg=55.0)

    # Export Variant 1: Doctor Cap + Golden Tassel (relative to HatPivot / TasselPivot!)
    write_palette_obj(os.path.join(out_dir, "Part_Cap_Doctor.obj"), Vdc, Fdc, Sdc, pivot=piv_hat, crease_deg=38.0)
    write_palette_obj(os.path.join(out_dir, "Part_CapTassel.obj"),  Vts, Fts, Sts, pivot=piv_tassel, crease_deg=45.0)

    # Build & export Variant 2: Oversized Crooked Witch Hat + 2-Segment Spring Tip!
    (Vw, Fw, Sw), (Vt0, Ft0, St0, piv_tip0), (Vt1, Ft1, St1, piv_tip1) = build_witch_hat_assembly(crown_y, ear_x_abs, target_ear_height)
    write_palette_obj(os.path.join(out_dir, "Part_Cap_Witch.obj"),     Vw,  Fw,  Sw,  pivot=piv_hat,  crease_deg=36.0)
    write_palette_obj(os.path.join(out_dir, "Part_WitchHatTip_0.obj"), Vt0, Ft0, St0, pivot=piv_tip0, crease_deg=42.0)
    write_palette_obj(os.path.join(out_dir, "Part_WitchHatTip_1.obj"), Vt1, Ft1, St1, pivot=piv_tip1, crease_deg=42.0)

    # Calibrate Conformal FacePlate slightly lower & wider so BOTH DocCap & WitchHat keep eyes 100% open at 50 deg overhead!
    half_w = 0.224 * target_ear_height
    fp_h = (2.0 * half_w) / 1.35
    # Place eye line cleanly at 0.538 * H (well below WitchHat front brim & clear of DocCap tassel!)
    y_bot = 0.538 * target_ear_height - 0.562 * fp_h
    y_top = y_bot + fp_h

    front_body = Vb[(Vb[:, 2] > 0.04) & (np.abs(Vb[:, 0]) < half_w * 1.18) & (Vb[:, 1] > y_bot - 0.04) & (Vb[:, 1] < y_top + 0.04)]
    fp_v, fp_f, fp_uv = build_conformal_faceplate(front_body, half_w=half_w, y_bot=y_bot, y_top=y_top, offset_z=0.0095)
    write_uv_obj(
        os.path.join(out_dir, "Part_FacePlate.obj"), fp_v, fp_f, fp_uv,
        outward_sphere={"center": body_ctr, "scale_xyz": [1.12, 0.72, 1.12]}
    )

    build_billboard_quad(os.path.join(out_dir, "Part_EmotionFX.obj"), half_w=0.22)

    witch_total_h = float(Vt1[:, 1].max())
    doc_total_h = max(float(Vel[:, 1].max()), float(Vdc[:, 1].max()))
    W = float(V[:, 0].max() - V[:, 0].min())
    D = float(V[:, 2].max() - V[:, 2].min())

    # Relative pivots for spring chains under HatPivot:
    # TasselPivot is child of HatPivot; WitchHatTip0Pivot is child of HatPivot; WitchHatTip1Pivot is child of WitchHatTip0Pivot!
    tassel_rel = piv_tassel - piv_hat
    tip0_rel   = piv_tip0 - piv_hat
    tip1_rel   = piv_tip1 - piv_tip0

    manifest = {
        "creature": "Xiaobotu",
        "ear_tip_height_meters": round(target_ear_height, 4),
        "crown_height_meters": round(crown_y, 4),
        "doccap_total_height_meters": round(doc_total_h, 4),
        "witch_total_height_meters": round(witch_total_h, 4),
        "width_meters": round(W, 4),
        "depth_meters": round(D, 4),
        "pivots_unity_lh": {
            "EarL": to_unity_lh(piv_ear_l),
            "EarR": to_unity_lh(piv_ear_r),
            "ArmL": to_unity_lh(piv_arm_l),
            "ArmR": to_unity_lh(piv_arm_r),
            "Tail": to_unity_lh(piv_tail),
            "Hat":  to_unity_lh(piv_hat),
            "Tassel_UnderHat":       to_unity_lh(tassel_rel),
            "WitchTip0_UnderHat":    to_unity_lh(tip0_rel),
            "WitchTip1_UnderTip0":   to_unity_lh(tip1_rel),
            "EmotionFX_DocCap":      [0.0, round(doc_total_h + 0.04, 4), 0.0],
            "EmotionFX_Witch":       [0.0, round(witch_total_h + 0.04, 4), 0.0],
        },
        "parts": {
            "Body":         {"file": "Part_Body.obj",         "verts": len(Vb),   "tris": sum(len(f) - 2 for f in Fb)},
            "EarL":         {"file": "Part_EarL.obj",         "verts": len(Vel),  "tris": sum(len(f) - 2 for f in Fel)},
            "EarR":         {"file": "Part_EarR.obj",         "verts": len(Ver),  "tris": sum(len(f) - 2 for f in Fer)},
            "ArmL":         {"file": "Part_ArmL.obj",         "verts": len(Val),  "tris": sum(len(f) - 2 for f in Fal)},
            "ArmR":         {"file": "Part_ArmR.obj",         "verts": len(Var),  "tris": sum(len(f) - 2 for f in Far)},
            "Tail":         {"file": "Part_Tail.obj",         "verts": len(Vt),   "tris": sum(len(f) - 2 for f in Ft)},
            "Cap_Doctor":   {"file": "Part_Cap_Doctor.obj",   "verts": len(Vdc),  "tris": sum(len(f) - 2 for f in Fdc)},
            "CapTassel":    {"file": "Part_CapTassel.obj",    "verts": len(Vts),  "tris": sum(len(f) - 2 for f in Fts)},
            "Cap_Witch":    {"file": "Part_Cap_Witch.obj",    "verts": len(Vw),   "tris": sum(len(f) - 2 for f in Fw)},
            "WitchHatTip0": {"file": "Part_WitchHatTip_0.obj","verts": len(Vt0),  "tris": sum(len(f) - 2 for f in Ft0)},
            "WitchHatTip1": {"file": "Part_WitchHatTip_1.obj","verts": len(Vt1),  "tris": sum(len(f) - 2 for f in Ft1)},
            "FacePlate":    {"file": "Part_FacePlate.obj",    "verts": len(fp_v), "tris": len(fp_f) * 2},
            "EmotionFX":    {"file": "Part_EmotionFX.obj",    "verts": 4,         "tris": 2},
        },
    }
    with open(os.path.join(out_dir, "rig_manifest.json"), "w", encoding="utf-8") as mf:
        json.dump(manifest, mf, indent=2)

    print(
        f"XIAOBOTU_PROCESSED_OK -> {out_dir}\n"
        f"  Size: W={W:.3f}m D={D:.3f}m Crown={crown_y:.3f}m EarTip={target_ear_height:.3f}m DocH={doc_total_h:.3f}m WitchH={witch_total_h:.3f}m\n"
        f"  Caps(Body/EarL/EarR)={caps_b}/{caps_el}/{caps_er}\n"
        f"  Tris: Body={manifest['parts']['Body']['tris']} Ears={manifest['parts']['EarL']['tris']}/{manifest['parts']['EarR']['tris']} "
        f"Arms={manifest['parts']['ArmL']['tris']}/{manifest['parts']['ArmR']['tris']} Tail={manifest['parts']['Tail']['tris']}\n"
        f"  Hats: DocCap={manifest['parts']['Cap_Doctor']['tris']}+Tassel={manifest['parts']['CapTassel']['tris']} | "
        f"Witch={manifest['parts']['Cap_Witch']['tris']}+Tips={manifest['parts']['WitchHatTip0']['tris']}/{manifest['parts']['WitchHatTip1']['tris']}"
    )
    print("Unity LH Pivots:", json.dumps(manifest["pivots_unity_lh"], indent=2))


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--obj", default=r"UnityProject/Assets/_Project/Art/Models/Characters/Xiaobotu/RawBaseline/Mesh_Xiaobotu_RawTripo.obj")
    parser.add_argument("--tex", default=r"UnityProject/Assets/_Project/Art/Models/Characters/Xiaobotu/RawBaseline/Tex_Xiaobotu_RawTripo.jpg")
    parser.add_argument("--out", default=r"UnityProject/Assets/_Project/Art/Models/Characters/Xiaobotu")
    parser.add_argument("--height", type=float, default=0.58)
    args = parser.parse_args()
    process_xiaobotu(args.obj, args.tex, args.out, args.height)
