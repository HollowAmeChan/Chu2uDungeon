#!/usr/bin/env python3
r"""
Tripo Smart Mesh P2 -> Articulated Solid-Jelly Mascot Pipeline for Lvdong (绿冻 · 灰泽满粉丝果冻兔子).

Strictly follows Chu2uDungeon Monster SOP v1.2 & Pixel Rendering Architecture v1.1:
  - Layered dual-material design:
      * Jelly Body parts (Part_Body, Part_EarL, Part_EarR, Part_ArmL, Part_ArmR, Part_Tail):
        Smooth jelly normals (silky ellipsoidal/smooth vertex normals for lush multi-layer Fresnel optics!),
        rendered with Chu2u/LvdongSolidJelly (_InternalOutlineMask = 0.50 LuminousWhiteActor).
      * Opaque Crown Cake Topper (Part_CrownCake):
        Cleanly split from Tripo's top islands (Cake Base + Whipped Cream + Red Cherry + thickened Cocoa Stem),
        mapped to our 16x16 pure-color palette PNG with crisp 42-deg crease normals,
        rendered with Chu2u/PixelToonLit (_InternalOutlineMask = 0.25 SoftChromaticActor).
      * Conformal Front FacePlate (Part_FacePlate):
        Smooth curved facial patch (+9.5mm outward) mapped [0..1]^2 to 4x2 (256x128) 8-expression FacePlate atlas.
      * Overhead EmotionFX Quad (Part_EmotionFX):
        Upright billboard quad above the cherry for 6-frame 12 FPS pixel bounce sparkles.
"""

import argparse
import json
import math
import os
import subprocess
import tempfile
from collections import defaultdict, deque
import numpy as np

# 16-Color Cake Palette Slot Indices (matches Tools/generate_lvdong_assets.py)
IDX_CAKE_MAIN   = 0
IDX_CAKE_SHADE  = 1
IDX_CREAM_MAIN  = 2
IDX_CREAM_SHADE = 3
IDX_CHERRY_MAIN = 4
IDX_CHERRY_SHD  = 5
IDX_CHERRY_SPEC = 6
IDX_STEM_COCOA  = 7


def load_rgb_image(path):
    """Loads any JPG/PNG to RGB numpy array via .NET System.Drawing (zero PIL dependency)."""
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


def extract_submesh(V, faces, face_indices, face_slots=None):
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
        if face_slots is not None:
            sub_s.append(face_slots[fi])
    return np.array(sub_v, dtype=np.float32), sub_f, sub_s


def write_jelly_obj(out_path, V, faces, pivot=(0.0, 0.0, 0.0), crease_deg=85.0, ellipsoid_regions=None):
    """
    Exports a smooth jelly part OBJ shifted by -pivot with silky Fresnel-friendly vertex normals
    (optional ellipsoidal normal blend on rounded head/torso domes to eliminate any low-poly facet stepping).
    """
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
                    if reg["mask_fn"](p_world):
                        d = (p_world - reg["center"]) * reg["scale_xyz"]
                        dl = float(np.linalg.norm(d))
                        if dl > 1e-6:
                            sn = d / dl
                            blend = reg.get("blend", 0.55)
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
        f.write(f"# Chu2uDungeon Lvdong Solid-Jelly Part: {os.path.basename(out_path)}\n")
        for x, y, z in V_local:
            f.write(f"v {x:.6f} {y:.6f} {z:.6f}\n")
        f.write("vt 0.500000 0.500000\n")
        for nx, ny, nz in corner_normals:
            f.write(f"vn {nx:.6f} {ny:.6f} {nz:.6f}\n")
        for fi, fa in enumerate(faces):
            nis = face_norm_indices[fi]
            toks = [f"{vi+1}/1/{nis[k]+1}" for k, vi in enumerate(fa)]
            f.write("f " + " ".join(toks) + "\n")


def write_palette_obj(out_path, V, faces, face_slots, pivot=(0.0, 0.0, 0.0), crease_deg=44.0):
    """Exports an opaque 16-color palette-UV OBJ (used for Part_CrownCake.obj)."""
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
            nis.append(len(corner_normals))
            corner_normals.append(cn)
        face_norm_indices.append(nis)

    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    with open(out_path, "w", encoding="utf-8", newline="\n") as f:
        f.write(f"# Chu2uDungeon Lvdong Opaque Cake Part: {os.path.basename(out_path)}\n")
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


def write_uv_obj(out_path, V, faces, uvs, pivot=(0.0, 0.0, 0.0), outward_sphere=None):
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
    else:
        for fi, fa in enumerate(faces):
            for vi in fa:
                vn[vi] += fns[fi]
        nl = np.linalg.norm(vn, axis=1, keepdims=True)
        vn = np.where(nl > 1e-8, vn / np.maximum(nl, 1e-8), np.array([0.0, 0.0, 1.0], dtype=np.float32))

    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    with open(out_path, "w", encoding="utf-8", newline="\n") as f:
        f.write(f"# Chu2uDungeon Lvdong UV Part: {os.path.basename(out_path)}\n")
        for x, y, z in V_arr:
            f.write(f"v {x:.6f} {y:.6f} {z:.6f}\n")
        for u, v in uvs:
            f.write(f"vt {u:.6f} {v:.6f}\n")
        for nx, ny, nz in vn:
            f.write(f"vn {nx:.6f} {ny:.6f} {nz:.6f}\n")
        for fa in faces:
            toks = [f"{vi+1}/{vi+1}/{vi+1}" for vi in fa]
            f.write("f " + " ".join(toks) + "\n")


def build_conformal_faceplate(front_pts, half_w, y_bot, y_top, offset_z, nx=10, ny=8):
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


def heal_front_face_vertices(V, faces, head_mask):
    adj = defaultdict(set)
    for fa in faces:
        n = len(fa)
        for k in range(n):
            a, b = fa[k], fa[(k + 1) % n]
            adj[a].add(b)
            adj[b].add(a)
    V_out = V.copy()
    targets = [vi for vi in range(len(V)) if head_mask(V[vi])]
    for _ in range(3):
        V_next = V_out.copy()
        for vi in targets:
            nbs = list(adj[vi])
            if nbs:
                avg = V_out[nbs].mean(axis=0)
                V_next[vi] = 0.65 * V_out[vi] + 0.35 * avg
        V_out = V_next
    return V_out


def thicken_cherry_stem(V, stem_vert_indices, expand_m=0.0055):
    """Slightly thickens the thin curved cherry stem radially so it never breaks at 53 px/m."""
    if len(stem_vert_indices) < 6:
        return
    pts = V[stem_vert_indices]
    y_min, y_max = float(pts[:, 1].min()), float(pts[:, 1].max())
    # Slice along Y into 8 bins to find local stem centerline, then push radially outward
    bins = np.linspace(y_min - 1e-4, y_max + 1e-4, 9)
    for bi in range(8):
        idx_bin = [vi for vi in stem_vert_indices if bins[bi] <= V[vi, 1] < bins[bi + 1]]
        if len(idx_bin) < 3:
            continue
        ctr = V[idx_bin].mean(axis=0)
        for vi in idx_bin:
            d = V[vi] - ctr
            d[1] *= 0.25
            dl = float(np.linalg.norm(d))
            if dl > 1e-5:
                V[vi] += (d / dl) * expand_m


def to_unity_lh(p):
    """Unity OBJ importer negates X: RH OBJ (x, y, z) -> Unity LH (-x, y, z)."""
    return [round(-float(p[0]), 5), round(float(p[1]), 5), round(float(p[2]), 5)]


def process_lvdong(raw_obj, raw_tex, out_dir, target_total_height=0.725):
    os.makedirs(out_dir, exist_ok=True)
    V_raw, UV, faces, face_uvs = load_obj(raw_obj)
    tex = load_rgb_image(raw_tex)
    th, tw, _ = tex.shape

    # Tripo raw (+X forward, +Y up, -Z char-left) -> RH OBJ (+Z forward, +Y up, +X char-left)
    ymin_raw = float(V_raw[:, 1].min())
    ymax_raw = float(V_raw[:, 1].max())
    raw_h = max(1e-5, ymax_raw - ymin_raw)
    scale = target_total_height / raw_h

    V = np.empty_like(V_raw, dtype=np.float32)
    V[:, 0] = -V_raw[:, 2] * scale
    V[:, 1] = (V_raw[:, 1] - ymin_raw) * scale
    V[:, 2] =  V_raw[:, 0] * scale
    # Center X symmetrically on 0, center Z on torso/head core
    V[:, 0] -= 0.5 * (float(V[:, 0].min()) + float(V[:, 0].max()))

    comps, v2c = find_connected_components(len(V), faces)
    c_faces = defaultdict(list)
    for fi, fa in enumerate(faces):
        c_faces[v2c[fa[0]]].append(fi)

    # Sample raw albedo per face
    face_rgb = np.zeros((len(faces), 3), dtype=np.float32)
    face_ctr = np.zeros((len(faces), 3), dtype=np.float32)
    for fi, fa in enumerate(faces):
        face_ctr[fi] = V[fa].mean(axis=0)
        u = np.mean([UV[ti][0] for ti in face_uvs[fi]])
        v = 1.0 - np.mean([UV[ti][1] for ti in face_uvs[fi]])
        face_rgb[fi] = tex[int(np.clip(v * (th - 1), 0, th - 1)), int(np.clip(u * (tw - 1), 0, tw - 1))]

    # Semantically classify all 12 clean watertight Tripo components!
    comp_role = {}
    for cid, vs in enumerate(comps):
        pts = V[vs]
        yn_min = float(pts[:, 1].min()) / target_total_height
        yn_max = float(pts[:, 1].max()) / target_total_height
        yc_n   = float(pts[:, 1].mean()) / target_total_height
        xc     = float(pts[:, 0].mean())
        zc     = float(pts[:, 2].mean())
        med    = np.median(face_rgb[c_faces[cid]], axis=0)
        r, g, b = float(med[0]), float(med[1]), float(med[2])
        is_green = (g > r + 40.0) and (g > b + 35.0)

        if not is_green and yn_min > 0.65:
            # Crown cake islands (CakeBase, WhippedCream, Cherry+Stem)
            if yn_max > 0.94:
                comp_role[cid] = "CakeCherryStem"
            elif yn_min < 0.74:
                comp_role[cid] = "CakeBase"
            else:
                comp_role[cid] = "CakeCream"
        elif yn_max < 0.14:
            comp_role[cid] = "FootL" if xc > 0 else "FootR"
        elif zc < -0.09 and yc_n < 0.25 and abs(xc) < 0.05:
            comp_role[cid] = "Tail"
        elif yn_min > 0.58 and abs(xc) > 0.05:
            comp_role[cid] = "EarL" if xc > 0 else "EarR"
        elif abs(xc) > 0.10 and 0.14 < yc_n < 0.42:
            comp_role[cid] = "ArmL" if xc > 0 else "ArmR"
        elif yc_n >= 0.42:
            comp_role[cid] = "Head"
        else:
            comp_role[cid] = "Torso"

    print("Classified Tripo components:")
    for cid, role in comp_role.items():
        print(f"  C{cid:02d} -> {role:15s} (verts={len(comps[cid]):3d}, faces={len(c_faces[cid]):3d})")

    # Align Z cleanly to Torso+Head centerline (so model pivots centered in XZ!)
    core_cids = [cid for cid, r in comp_role.items() if r in ("Head", "Torso")]
    core_pts = np.vstack([V[comps[c]] for c in core_cids])
    z_shift = float(0.5 * (core_pts[:, 2].min() + core_pts[:, 2].max()))
    V[:, 2] -= z_shift

    # Gently nudge CrownCake slightly backward (-0.028m along Z) so it sits centered snugly between the two bunny ears!
    cake_cids = [cid for cid, r in comp_role.items() if r.startswith("Cake")]
    cake_verts = sorted({vi for c in cake_cids for vi in comps[c]})
    for vi in cake_verts:
        V[vi, 2] -= 0.028

    # Thicken the cherry stem slightly (+5.5mm) so it stays solid & unbroken at 53 px/m!
    stem_cids = [cid for cid, r in comp_role.items() if r == "CakeCherryStem"]
    stem_verts = [vi for c in stem_cids for vi in comps[c] if V[vi, 1] > target_total_height * 0.916]
    thicken_cherry_stem(V, stem_verts, expand_m=0.0055)

    # Gentle heal on front face of Head so FacePlate sits over 100% smooth jelly cheeks!
    head_cids = [cid for cid, r in comp_role.items() if r == "Head"]
    head_pts = np.vstack([V[comps[c]] for c in head_cids])
    head_ctr = head_pts.mean(axis=0)
    V = heal_front_face_vertices(
        V, faces,
        lambda p: (abs(p[0]) < 0.14) and (0.28 < p[1] < 0.46) and (p[2] > head_ctr[2] + 0.08)
    )

    # Recompute face centers & normals after nudge/heal
    fns = compute_face_normals(V, faces)
    for fi, fa in enumerate(faces):
        face_ctr[fi] = V[fa].mean(axis=0)

    # Group faces into clean articulated parts:
    body_faces, earL_faces, earR_faces, armL_faces, armR_faces, tail_faces, cake_faces = [], [], [], [], [], [], []
    cake_slots = [IDX_CREAM_MAIN] * len(faces)

    # Compute cherry Y midpoint for subtle specular highlight swatch on upper-front cherry dome
    cherry_ys = [
        face_ctr[fi, 1] for fi in range(len(faces))
        if comp_role[v2c[faces[fi][0]]].startswith("Cake")
        and face_rgb[fi, 0] > 155 and face_rgb[fi, 1] < 115 and face_rgb[fi, 2] < 125
    ]
    cherry_mid_y = float(np.mean(cherry_ys)) if cherry_ys else target_total_height * 0.875

    for fi, fa in enumerate(faces):
        cid = v2c[fa[0]]
        role = comp_role[cid]
        if role in ("Head", "Torso", "FootL", "FootR"):
            body_faces.append(fi)
        elif role == "EarL":
            earL_faces.append(fi)
        elif role == "EarR":
            earR_faces.append(fi)
        elif role == "ArmL":
            armL_faces.append(fi)
        elif role == "ArmR":
            armR_faces.append(fi)
        elif role == "Tail":
            tail_faces.append(fi)
        elif role.startswith("Cake"):
            cake_faces.append(fi)
            r, g, b = face_rgb[fi]
            fn = fns[fi]
            yn = float(face_ctr[fi, 1]) / target_total_height
            is_stem = (yn >= 0.916) or (r < 145.0 and g < 100.0 and b < 100.0)
            is_cherry = (not is_stem) and (
                (r > 152.0 and g < 118.0 and b < 128.0) or (role == "CakeCherryStem")
            )
            is_cake_base = (not is_stem) and (not is_cherry) and (
                (role == "CakeBase" and yn < 0.752) or (r > 175.0 and g > 145.0 and b < 170.0 and (r - b) > 38.0)
            )
            if is_stem:
                cake_slots[fi] = IDX_STEM_COCOA
            elif is_cherry:
                if face_ctr[fi, 1] > cherry_mid_y + 0.004 and fn[1] > 0.25 and fn[2] > 0.22 and fn[0] < 0.35:
                    cake_slots[fi] = IDX_CHERRY_SPEC
                elif fn[1] < -0.22:
                    cake_slots[fi] = IDX_CHERRY_SHD
                else:
                    cake_slots[fi] = IDX_CHERRY_MAIN
            elif is_cake_base:
                cake_slots[fi] = IDX_CAKE_SHADE if (fn[1] < -0.22) else IDX_CAKE_MAIN
            else:
                cake_slots[fi] = IDX_CREAM_SHADE if (fn[1] < -0.15) else IDX_CREAM_MAIN

    # Extract each submesh cleanly
    Vb,  Fb,  _  = extract_submesh(V, faces, body_faces)
    Vel, Fel, _  = extract_submesh(V, faces, earL_faces)
    Ver, Fer, _  = extract_submesh(V, faces, earR_faces)
    Val, Fal, _  = extract_submesh(V, faces, armL_faces)
    Var, Far, _  = extract_submesh(V, faces, armR_faces)
    Vt,  Ft,  _  = extract_submesh(V, faces, tail_faces)
    Vc,  Fc,  Sc = extract_submesh(V, faces, cake_faces, cake_slots)

    # Compute exact anatomical pivots (in RH OBJ space)
    piv_ear_l = np.array([float(Vel[:, 0].mean()) - 0.012, float(Vel[:, 1].min()) + 0.015, float(Vel[:, 2].mean())], dtype=np.float32)
    piv_ear_r = np.array([float(Ver[:, 0].mean()) + 0.012, float(Ver[:, 1].min()) + 0.015, float(Ver[:, 2].mean())], dtype=np.float32)
    piv_arm_l = np.array([float(Val[:, 0].min()) + 0.012, float(Val[:, 1].max()) - 0.024, float(Val[:, 2].mean())], dtype=np.float32)
    piv_arm_r = np.array([float(Var[:, 0].max()) - 0.012, float(Var[:, 1].max()) - 0.024, float(Var[:, 2].mean())], dtype=np.float32)
    piv_tail  = np.array([0.0, float(Vt[:, 1].mean()), float(Vt[:, 2].max()) - 0.012], dtype=np.float32)
    piv_cake  = np.array([0.0, float(Vc[:, 1].min()) + 0.008, float(Vc[:, 2].mean())], dtype=np.float32)

    # Smooth ellipsoidal normal blend for silky Fresnel optics on Head & Torso!
    torso_cids = [cid for cid, r in comp_role.items() if r == "Torso"]
    torso_pts = np.vstack([V[comps[c]] for c in torso_cids])
    torso_ctr = torso_pts.mean(axis=0)
    body_ellipsoids = [
        {
            "mask_fn": lambda p: p[1] >= 0.275,
            "center": head_ctr,
            "scale_xyz": np.array([1.0, 1.12, 1.02], dtype=np.float32),
            "blend": 0.62,
        },
        {
            "mask_fn": lambda p: 0.060 < p[1] < 0.275,
            "center": torso_ctr,
            "scale_xyz": np.array([1.02, 0.96, 1.02], dtype=np.float32),
            "blend": 0.55,
        },
    ]

    write_jelly_obj(os.path.join(out_dir, "Part_Body.obj"), Vb,  Fb,  pivot=(0, 0, 0), crease_deg=88.0, ellipsoid_regions=body_ellipsoids)
    write_jelly_obj(os.path.join(out_dir, "Part_EarL.obj"), Vel, Fel, pivot=piv_ear_l, crease_deg=85.0)
    write_jelly_obj(os.path.join(out_dir, "Part_EarR.obj"), Ver, Fer, pivot=piv_ear_r, crease_deg=85.0)
    write_jelly_obj(os.path.join(out_dir, "Part_ArmL.obj"), Val, Fal, pivot=piv_arm_l, crease_deg=85.0)
    write_jelly_obj(os.path.join(out_dir, "Part_ArmR.obj"), Var, Far, pivot=piv_arm_r, crease_deg=85.0)
    write_jelly_obj(os.path.join(out_dir, "Part_Tail.obj"), Vt,  Ft,  pivot=piv_tail,  crease_deg=85.0)
    write_palette_obj(os.path.join(out_dir, "Part_CrownCake.obj"), Vc, Fc, Sc, pivot=piv_cake, crease_deg=44.0)

    # Conformal curved FacePlate calibrated to exact 1.35:1 aspect matching generate_lvdong_assets.py!
    # Head scaled Y=[0.236..0.544], X=[-0.181..+0.181], eyes at Y~0.387, blush at Y~0.336
    front_head = head_pts[head_pts[:, 2] > float(head_ctr[2]) + 0.02]
    fp_v, fp_f, fp_uv = build_conformal_faceplate(front_head, half_w=0.156, y_bot=0.258, y_top=0.490, offset_z=0.0095)
    write_uv_obj(
        os.path.join(out_dir, "Part_FacePlate.obj"), fp_v, fp_f, fp_uv,
        outward_sphere={"center": head_ctr, "scale_xyz": [1.0, 1.12, 1.02]},
    )

    # Overhead 12 FPS Pixel EmotionFX billboard quad
    fx_half = 0.25
    fx_v = np.array([
        [-fx_half, 0.0,           0.0],
        [ fx_half, 0.0,           0.0],
        [ fx_half, fx_half * 2.0, 0.0],
        [-fx_half, fx_half * 2.0, 0.0],
    ], dtype=np.float32)
    fx_uv = np.array([[0.0, 0.0], [1.0, 0.0], [1.0, 1.0], [0.0, 1.0]], dtype=np.float32)
    write_uv_obj(os.path.join(out_dir, "Part_EmotionFX.obj"), fx_v, [[0, 1, 2, 3]], fx_uv)

    H = float(V[:, 1].max() - V[:, 1].min())
    W = float(V[:, 0].max() - V[:, 0].min())
    D = float(V[:, 2].max() - V[:, 2].min())
    ear_top_y = max(float(Vel[:, 1].max()), float(Ver[:, 1].max()))

    slot_counts = {s: Sc.count(s) for s in sorted(set(Sc))}
    manifest = {
        "creature": "Lvdong",
        "total_height_meters": round(H, 4),
        "ear_tip_height_meters": round(ear_top_y, 4),
        "width_meters": round(W, 4),
        "depth_meters": round(D, 4),
        "pivots_unity_lh": {
            "EarL":      to_unity_lh(piv_ear_l),
            "EarR":      to_unity_lh(piv_ear_r),
            "ArmL":      to_unity_lh(piv_arm_l),
            "ArmR":      to_unity_lh(piv_arm_r),
            "Tail":      to_unity_lh(piv_tail),
            "CrownCake": to_unity_lh(piv_cake),
            "EmotionFX": [0.0, round(H + 0.03, 4), 0.0],
        },
        "cake_palette_face_counts": slot_counts,
        "parts": {
            "Body":      {"file": "Part_Body.obj",      "verts": len(Vb),   "tris": sum(len(f) - 2 for f in Fb)},
            "EarL":      {"file": "Part_EarL.obj",      "verts": len(Vel),  "tris": sum(len(f) - 2 for f in Fel)},
            "EarR":      {"file": "Part_EarR.obj",      "verts": len(Ver),  "tris": sum(len(f) - 2 for f in Fer)},
            "ArmL":      {"file": "Part_ArmL.obj",      "verts": len(Val),  "tris": sum(len(f) - 2 for f in Fal)},
            "ArmR":      {"file": "Part_ArmR.obj",      "verts": len(Var),  "tris": sum(len(f) - 2 for f in Far)},
            "Tail":      {"file": "Part_Tail.obj",      "verts": len(Vt),   "tris": sum(len(f) - 2 for f in Ft)},
            "CrownCake": {"file": "Part_CrownCake.obj", "verts": len(Vc),   "tris": sum(len(f) - 2 for f in Fc)},
            "FacePlate": {"file": "Part_FacePlate.obj", "verts": len(fp_v), "tris": len(fp_f) * 2},
            "EmotionFX": {"file": "Part_EmotionFX.obj", "verts": 4,         "tris": 2},
        },
    }
    with open(os.path.join(out_dir, "rig_manifest.json"), "w", encoding="utf-8") as mf:
        json.dump(manifest, mf, indent=2)

    print(f"LVDONG_PROCESSED_OK -> {out_dir}")
    print(
        f"  Size: W={W:.3f}m H_total={H:.3f}m (ears={ear_top_y:.3f}m) D={D:.3f}m\n"
        f"  Tris: Body={manifest['parts']['Body']['tris']} Ears={manifest['parts']['EarL']['tris']}/{manifest['parts']['EarR']['tris']} "
        f"Arms={manifest['parts']['ArmL']['tris']}/{manifest['parts']['ArmR']['tris']} Tail={manifest['parts']['Tail']['tris']} "
        f"Cake={manifest['parts']['CrownCake']['tris']}"
    )
    print("  Cake palette face counts:", slot_counts)
    print("  Unity LH pivots:", manifest["pivots_unity_lh"])


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--obj", default=r"d:\Unity_ProjectGame\Chu2uDungeon\UnityProject\Assets\_Project\Art\Models\Characters\Lvdong\RawBaseline\Mesh_Lvdong_RawTripo.obj")
    parser.add_argument("--tex", default=r"d:\Unity_ProjectGame\Chu2uDungeon\UnityProject\Assets\_Project\Art\Models\Characters\Lvdong\RawBaseline\Tex_Lvdong_RawTripo.jpg")
    parser.add_argument("--out", default=r"d:\Unity_ProjectGame\Chu2uDungeon\UnityProject\Assets\_Project\Art\Models\Characters\Lvdong")
    parser.add_argument("--height", type=float, default=0.725)
    args = parser.parse_args()
    process_lvdong(args.obj, args.tex, args.out, args.height)
