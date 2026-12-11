#!/usr/bin/env python3
r"""
Tripo Smart Mesh P2 -> Dual-Species Articulated Low-Poly Mascot Pipeline for Lingjuli
(澪拒离 · SP 久远澪 KuonRei 粉丝形象：主形态棕耳蓝项圈小白猫 Lingjuli + 变种毛茸茸小白狗 Lingjuli_Dog).

Strictly follows Chu2uDungeon Monster SOP v1.2, SOP v2.4 (ellipsoidal smooth normal transfer +
16-color pure palette UV + conformal 8-expression FacePlate + 12 FPS motion), and 4-Profile Outline
Architecture (_InternalOutlineMask = 0.25 SoftChromaticActor).

Outputs two complete articulated packs under UnityProject/Assets/_Project/Art/Models/Characters/Lingjuli/:
  1. Cat/ (Main Form — Lingjuli, ear-tip height = 0.62m):
       - Part_Body.obj      : Plump sitting warm-milk-white kitten torso + 4 tucked paws +
                              sky-blue ring collar + raised royal-blue '∞' medallion!
       - Part_Head.obj      : Smooth ellipsoidal-normal mochi head (0 baked eyes/nose/mouth/whiskers!) +
                              3 crisp sculpted warm-brown forehead hair tuft stripes!
       - Part_EarL.obj      : Upright warm light-brown triangular cat ear L + cream-beige inner ear (pivoted at base)
       - Part_EarR.obj      : Upright warm light-brown triangular cat ear R + cream-beige inner ear (pivoted at base)
       - Part_Tail_0.obj    : Lower curled fluffy white cat tail segment (PixelSpringBone bone 0)
       - Part_Tail_1.obj    : Upper curled fluffy white cat tail segment w/ overlap (PixelSpringBone bone 1)
       - Part_FacePlate.obj : Smooth conformal curved front facial patch (+9.5mm outward, 1.45:1 UV aspect)
       - Part_EmotionFX.obj : Upright billboard quad above ears for 12 FPS DigitalHeart / SleepZzz / DizzyGlitch FX
       - rig_manifest.json  : Exact dimensions & Unity left-handed pivots
  2. Dog/ (Variant Form — Lingjuli_Dog, crown height = 0.565m matching Cat head/collar baseline!):
       - Part_Body.obj      : Plump sitting fluffy white puppy torso + 4 chubby paws +
                              sky-blue ring collar + warm milk-coffee brown '∞' hanging tag!
       - Part_Head.obj      : Fluffy cloud-rounded warm-milk-white puppy head (0 baked eyes/nose/mouth!)
       - Part_EarL.obj      : Big soft rounded floppy white dog ear L (pivoted at upper socket for 12 FPS PixelSpringBone!)
       - Part_EarR.obj      : Big soft rounded floppy white dog ear R (pivoted at upper socket for 12 FPS PixelSpringBone!)
       - Part_Tail.obj      : Plump cotton-puff white dog pom-pom tail (pivoted at rump root for snappy wag!)
       - Part_FacePlate.obj : Smooth conformal curved front facial patch (+9.5mm outward, 1.45:1 UV aspect)
       - Part_EmotionFX.obj : Upright billboard quad above crown
       - rig_manifest.json  : Exact dimensions & Unity left-handed pivots
"""

import argparse
import json
import math
import os
import subprocess
import tempfile
from collections import defaultdict, deque
import numpy as np

# 16-Color Palette Slot Indices (shared with Tools/generate_lingjuli_assets.py)
IDX_BODY_WHITE      = 0
IDX_BODY_SHADE      = 1
IDX_BODY_HI         = 2
IDX_CAT_EAR_OUTER   = 3
IDX_CAT_EAR_INNER   = 4
IDX_CAT_EAR_DEEP    = 5
IDX_FOREHEAD_MARK   = 6
IDX_COLLAR_SKY      = 7
IDX_COLLAR_DEEP     = 8
IDX_BADGE_CAT_BLUE  = 9
IDX_BADGE_CAT_HI    = 10
IDX_BADGE_DOG_BROWN = 11
IDX_BADGE_DOG_DEEP  = 12
IDX_DOG_EAR_SHADE   = 13
IDX_PAW_PINK        = 14
IDX_DIGITAL_CYAN    = 15

FACE_ASPECT_X = 1.45


def load_rgb_image(path):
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


def load_obj_rotated_plus_z(path):
    """Loads Tripo OBJ (+X forward) and rotates rigidly +90 deg around Y -> (-z, y, x) so character faces +Z."""
    verts, uvs, faces, face_uvs = [], [], [], []
    with open(path, "r", encoding="utf-8", errors="ignore") as f:
        for line in f:
            if line.startswith("v "):
                x, y, z = [float(t) for t in line.split()[1:4]]
                verts.append([-z, y, x])
            elif line.startswith("vt "):
                uvs.append([float(t) for t in line.split()[1:3]])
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

    visited = set()
    added = 0
    for start in list(open_next.keys()):
        for nxt in open_next[start]:
            if (start, nxt) in visited:
                continue
            loop = [start]
            cur = nxt
            visited.add((start, nxt))
            guard = 0
            while cur != start and guard < 256:
                loop.append(cur)
                guard += 1
                cands = [x for x in open_next.get(cur, []) if (cur, x) not in visited]
                if not cands:
                    break
                n2 = cands[0]
                visited.add((cur, n2))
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
                added += 1
    return added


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


def smooth_front_face_region(V, faces, c0_verts, y_lo, y_hi, max_abs_x, min_z, iters=6, strength=0.45):
    """Gentle Laplacian smoothing strictly on front cheek/mouth dimple region so FacePlate sits spotless."""
    V = V.copy()
    adj = defaultdict(set)
    for fa in faces:
        if fa[0] not in c0_verts:
            continue
        n = len(fa)
        for k in range(n):
            a, b = fa[k], fa[(k + 1) % n]
            adj[a].add(b)
            adj[b].add(a)
    targets = [
        vi for vi in c0_verts
        if y_lo <= V[vi, 1] <= y_hi and abs(V[vi, 0]) <= max_abs_x and V[vi, 2] >= min_z
    ]
    for _ in range(iters):
        new_pos = {}
        for vi in targets:
            nbs = adj[vi]
            if not nbs:
                continue
            avg = np.mean([V[nb] for nb in nbs], axis=0)
            # Smooth mostly along Z & slightly X/Y to remove any open-mouth dimple without flattening roundness
            blended = V[vi] * (1.0 - strength) + avg * strength
            # Keep cheeks plump (don't shrink inward below original curve unnecessarily; mainly fill inward mouth dimple)
            if blended[2] < V[vi, 2]:
                blended[2] = V[vi, 2] * 0.72 + blended[2] * 0.28
            new_pos[vi] = blended
        for vi, p in new_pos.items():
            V[vi] = p
    return V


def append_forehead_stripes(V_list, faces_list, face_slots, head_pts, scale_h):
    """Adds 3 crisp sculpted warm-brown forehead fur tuft stripes curving over Cat's top-front dome!"""
    # Place 3 distinct stripes clearly visible from BOTH front and 34-deg top-down camera!
    # Parameterize each stripe along forehead dome arc (t in [0..1] from lower-front forehead up to crown top)
    stripes = [
        (-0.048, 0.0145, 0.08, 0.90),  # Left stripe
        ( 0.000, 0.0160, 0.00, 1.00),  # Center stripe (slightly longer, ref lingjuli_01!)
        ( 0.048, 0.0145,-0.08, 0.90),  # Right stripe
    ]
    upper = head_pts[(head_pts[:, 1] > scale_h * 0.66) & (head_pts[:, 2] > -0.02)]
    if len(upper) < 12:
        return

    # Forehead dome center for outward surface-normal extrusion (+Y and +Z!)
    dome_ctr = np.array([0.0, scale_h * 0.56, 0.0], dtype=np.float32)
    z_front_max = float(np.percentile(upper[:, 2], 95))
    y_crown_max = float(np.percentile(upper[:, 1], 97))

    def project_onto_dome(px, py_guess, pz_guess):
        # Find nearest surface points in 3D direction from dome_ctr
        d = np.sqrt((upper[:, 0] - px) ** 2 + (upper[:, 1] - py_guess) ** 2 + (upper[:, 2] - pz_guess) ** 2)
        k = min(8, len(d))
        near = np.argpartition(d, k - 1)[:k]
        w = 1.0 / (d[near] + 0.008) ** 1.8
        pt = np.sum(upper[near] * w[:, None], axis=0) / np.sum(w)
        nrm = pt - dome_ctr
        nl = float(np.linalg.norm(nrm))
        nrm = nrm / nl if nl > 1e-6 else np.array([0.0, 0.7, 0.7], dtype=np.float32)
        return pt, nrm

    lift_out = 0.0055  # +5.5mm proud along true dome normal so 34-deg camera sees all 3 stripes sharply!
    t_steps = [0.0, 0.25, 0.50, 0.75, 1.0]
    w_profile = [0.55, 1.00, 1.05, 0.95, 0.55]

    for cx0, half_w, splay, len_mul in stripes:
        front_ring, back_ring = [], []
        # Sweep from front-upper forehead (theta ~ 40 deg from +Y toward +Z) up near top crown (theta ~ 14 deg)
        for ti, t in enumerate(t_steps):
            theta = math.radians(46.0 - t * 34.0 * len_mul)
            r_approx = (y_crown_max - dome_ctr[1]) * 1.04
            py_g = dome_ctr[1] + r_approx * math.cos(theta)
            pz_g = min(z_front_max, r_approx * math.sin(theta))
            cx = cx0 + splay * (t - 0.5) * 0.06
            hw = half_w * w_profile[ti]

            pl, nl = project_onto_dome(cx - hw, py_g, pz_g)
            pr, nr = project_onto_dome(cx + hw, py_g, pz_g)
            front_ring.append(((pl + nl * lift_out).tolist(), (pr + nr * lift_out).tolist()))
            back_ring.append(((pl - nl * 0.004).tolist(), (pr - nr * 0.004).tolist()))

        base = len(V_list)
        for fl, fr in front_ring:
            V_list.append(fl)
            V_list.append(fr)
        for bl, br in back_ring:
            V_list.append(bl)
            V_list.append(br)

        n_r = len(t_steps)
        for r in range(n_r - 1):
            a0, b0 = base + r * 2, base + r * 2 + 1
            a1, b1 = base + (r + 1) * 2, base + (r + 1) * 2 + 1
            faces_list.append([a0, b0, b1, a1])
            face_slots.append(IDX_FOREHEAD_MARK)
            ba0, bb0 = base + n_r * 2 + r * 2, base + n_r * 2 + r * 2 + 1
            ba1, bb1 = base + n_r * 2 + (r + 1) * 2, base + n_r * 2 + (r + 1) * 2 + 1
            faces_list.append([a1, ba1, ba0, a0])
            face_slots.append(IDX_FOREHEAD_MARK)
            faces_list.append([b0, bb0, bb1, b1])
            face_slots.append(IDX_FOREHEAD_MARK)
        faces_list.append([base + 0, base + n_r * 2 + 0, base + n_r * 2 + 1, base + 1])
        face_slots.append(IDX_FOREHEAD_MARK)
        top_f = base + (n_r - 1) * 2
        top_b = base + n_r * 2 + (n_r - 1) * 2
        faces_list.append([top_f + 1, top_b + 1, top_b + 0, top_f + 0])
        face_slots.append(IDX_FOREHEAD_MARK)


def write_palette_obj(out_path, V, faces, face_slots, pivot=(0.0, 0.0, 0.0),
                      crease_deg=52.0, ellipsoid_regions=None):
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
        f.write(f"# Chu2uDungeon Lingjuli Part: {os.path.basename(out_path)}\n")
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
        f.write(f"# Chu2uDungeon Lingjuli UV Part: {os.path.basename(out_path)}\n")
        for x, y, z in V_arr:
            f.write(f"v {x:.6f} {y:.6f} {z:.6f}\n")
        for u, v in uvs:
            f.write(f"vt {u:.6f} {v:.6f}\n")
        for nx, ny, nz in vn:
            f.write(f"vn {nx:.6f} {ny:.6f} {nz:.6f}\n")
        for fa in faces:
            toks = [f"{vi+1}/{vi+1}/{vi+1}" for vi in fa]
            f.write("f " + " ".join(toks) + "\n")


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
            edge_lift = 0.0022 * ((abs(uf - 0.5) * 2.0) ** 2 + (abs(vf - 0.5) * 2.0) ** 2)
            mp_v.append([x, y, z_surf + offset_z + edge_lift])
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


def obj_to_unity_lh(p):
    """Converts OBJ RH point (x, y, z) to Unity LH point (-x, y, z)."""
    return [round(-float(p[0]), 5), round(float(p[1]), 5), round(float(p[2]), 5)]


def process_cat(raw_dir, out_root, target_height=0.62):
    obj_path = os.path.join(raw_dir, "Mesh_Lingjuli_Cat_RawTripo.obj")
    tex_path = os.path.join(raw_dir, "Tex_Lingjuli_Cat_RawTripo.jpg")
    out_dir = os.path.join(out_root, "Cat")
    os.makedirs(out_dir, exist_ok=True)

    V, UVs, faces, fuvs = load_obj_rotated_plus_z(obj_path)
    tex = load_rgb_image(tex_path)
    th, tw = tex.shape[:2]

    # Identify components before scaling
    comps, v2c = find_connected_components(len(V), faces)
    c0_set = set(comps[0])

    # Classify non-C0 components by median RGB & position:
    #   Collar = sky-blue (B > R + 20, around y=0.30..0.46)
    #   Badge  = deep blue (B > R + 35, dark, front z > 0.30)
    #   Drop   = eyes, whiskers, nose (everything else!)
    collar_comps, badge_comps = set(), set()
    for cid, c in enumerate(comps[1:], 1):
        pts = V[c]
        ctr = pts.mean(axis=0)
        cset = set(c)
        rgbs = []
        for fi, fa in enumerate(faces):
            if fa[0] in cset:
                uv_m = UVs[fuvs[fi]].mean(axis=0)
                px = int(np.clip(uv_m[0] * (tw - 1), 0, tw - 1))
                py = int(np.clip((1.0 - uv_m[1]) * (th - 1), 0, th - 1))
                rgbs.append(tex[py, px])
        mrgb = np.median(rgbs, axis=0) if rgbs else np.zeros(3)
        if mrgb[2] > mrgb[0] + 25 and ctr[1] < 0.48:
            if mrgb[0] < 80 and ctr[2] > 0.30:
                badge_comps.add(cid)
            else:
                collar_comps.add(cid)
    print(f"[Cat] Keep components: C0(body/head/ears/tail), Collar={collar_comps}, Badge={badge_comps}; dropped eyes/whiskers/nose!")

    # Heal front mouth dimple on raw C0 before scaling
    V = smooth_front_face_region(V, faces, c0_set, y_lo=0.44, y_hi=0.64, max_abs_x=0.20, min_z=0.33, iters=7, strength=0.46)

    # Normalize & scale so Ymin=0, centered X=0 (using C0 body/head only so slightly asymmetric tail doesn't shift X!), Z centered on torso
    c0_pts = V[list(c0_set)]
    y_min = float(c0_pts[:, 1].min())
    y_max = float(c0_pts[:, 1].max())
    scale = target_height / max(1e-5, (y_max - y_min))
    # Center X using head vertices (y > 0.50) which are 100% symmetric!
    head_x_mid = float(0.5 * (c0_pts[c0_pts[:, 1] > 0.50, 0].min() + c0_pts[c0_pts[:, 1] > 0.50, 0].max()))
    # Center Z around torso center (excluding tail z < -0.22)
    torso_z_pts = c0_pts[(c0_pts[:, 1] < 0.45) & (c0_pts[:, 2] > -0.22), 2]
    torso_z_mid = float(0.5 * (torso_z_pts.min() + torso_z_pts.max()))

    V[:, 0] = (V[:, 0] - head_x_mid) * scale
    V[:, 1] = (V[:, 1] - y_min) * scale
    V[:, 2] = (V[:, 2] - torso_z_mid) * scale

    # Assign semantic palette slot & part bucket to every kept face
    neck_y = 0.385 * scale
    # Find tail root Z threshold in scaled space
    tail_z_cut = (-0.23 - torso_z_mid) * scale

    body_faces, head_faces, ear_l_faces, ear_r_faces, tail_all_faces = [], [], [], [], []
    face_slots = [IDX_BODY_WHITE] * len(faces)
    fns = compute_face_normals(V, faces)

    for fi, fa in enumerate(faces):
        cid = v2c[fa[0]]
        ctr = V[fa].mean(axis=0)
        uv_m = UVs[fuvs[fi]].mean(axis=0)
        px = int(np.clip(uv_m[0] * (tw - 1), 0, tw - 1))
        py = int(np.clip((1.0 - uv_m[1]) * (th - 1), 0, th - 1))
        rgb = tex[py, px]

        if cid in collar_comps:
            face_slots[fi] = IDX_COLLAR_DEEP if fns[fi][1] < -0.35 else IDX_COLLAR_SKY
            body_faces.append(fi)
        elif cid in badge_comps:
            face_slots[fi] = IDX_BADGE_CAT_HI if fns[fi][1] > 0.35 else IDX_BADGE_CAT_BLUE
            body_faces.append(fi)
        elif cid == 0:
            # 1. Tail check (behind rump)
            if ctr[2] < tail_z_cut and ctr[1] < 0.62 * scale:
                face_slots[fi] = IDX_BODY_HI if (ctr[1] > 0.35 * scale and fns[fi][1] > 0.2) else IDX_BODY_WHITE
                tail_all_faces.append(fi)
                continue

            # 2. Cat Upright Ears check (clean continuous geometric plane — ZERO patchy dots on side of head!)
            raw_y = ctr[1] / scale
            raw_ax = abs(ctr[0]) / scale
            raw_z = (ctr[2] / scale) + torso_z_mid
            ear_base_y = 0.775 + 0.14 * max(0.0, 0.24 - raw_ax)
            is_ear = (raw_y > ear_base_y) and (raw_ax > 0.120) and (raw_z < 0.21)
            if is_ear:
                # Inner ear faces point forward (+Z) and are lighter cream-beige; outer/back ear is solid warm brown!
                facing_front_in = (fns[fi][2] > 0.45) and (raw_y < 0.955) and (raw_ax < 0.305)
                if facing_front_in:
                    face_slots[fi] = IDX_CAT_EAR_INNER
                elif fns[fi][1] < -0.20:
                    face_slots[fi] = IDX_CAT_EAR_DEEP
                else:
                    face_slots[fi] = IDX_CAT_EAR_OUTER
                if ctr[0] >= 0.0:
                    ear_l_faces.append(fi)
                else:
                    ear_r_faces.append(fi)
                continue

            # 3. Head vs Body split at neck_y (hidden inside sky-blue collar!)
            if ctr[1] >= neck_y:
                # Subtle warm underside chin shading vs clean warm milk-white head
                face_slots[fi] = IDX_BODY_SHADE if (fns[fi][1] < -0.58 and ctr[1] < 0.48 * scale) else IDX_BODY_WHITE
                head_faces.append(fi)
            else:
                face_slots[fi] = IDX_BODY_SHADE if (ctr[1] < 0.045 * scale or fns[fi][1] < -0.55) else IDX_BODY_WHITE
                body_faces.append(fi)

    # Extract Body, Head, EarL, EarR
    body_v, body_f, body_s, _ = extract_submesh(V, faces, face_slots, body_faces, cap_slot=IDX_BODY_WHITE)
    head_v, head_f, head_s, _ = extract_submesh(V, faces, face_slots, head_faces, cap_slot=IDX_BODY_WHITE)
    earl_v, earl_f, earl_s, _ = extract_submesh(V, faces, face_slots, ear_l_faces, cap_slot=IDX_CAT_EAR_OUTER)
    earr_v, earr_f, earr_s, _ = extract_submesh(V, faces, face_slots, ear_r_faces, cap_slot=IDX_CAT_EAR_OUTER)

    # Append 3 crisp sculpted warm-brown forehead hair tuft stripes onto Part_Head!
    head_v_list = head_v.tolist()
    append_forehead_stripes(head_v_list, head_f, head_s, head_v, target_height)
    head_v = np.array(head_v_list, dtype=np.float32)

    # Split Cat Tail into 2 overlapping segments (Tail_0 lower, Tail_1 upper) for silky 2-bone PixelSpringBone!
    tail_pts_all = np.array([V[vi] for fi in tail_all_faces for vi in faces[fi]], dtype=np.float32)
    t_ymin, t_ymax = float(tail_pts_all[:, 1].min()), float(tail_pts_all[:, 1].max())
    t_ymid = t_ymin + (t_ymax - t_ymin) * 0.48
    t_overlap = 0.022  # 2.2cm overlap prevents any seam cracking during 12 FPS swing!
    tail0_faces = [fi for fi in tail_all_faces if V[faces[fi]].mean(axis=0)[1] <= t_ymid + t_overlap]
    tail1_faces = [fi for fi in tail_all_faces if V[faces[fi]].mean(axis=0)[1] >= t_ymid - t_overlap]
    if not tail1_faces:
        tail1_faces = tail_all_faces
    t0_v, t0_f, t0_s, _ = extract_submesh(V, faces, face_slots, tail0_faces, cap_slot=IDX_BODY_WHITE)
    t1_v, t1_f, t1_s, _ = extract_submesh(V, faces, face_slots, tail1_faces, cap_slot=IDX_BODY_WHITE)

    # Compute exact anatomical pivots in OBJ RH space
    head_piv = (0.0, float(neck_y), 0.0)
    earl_piv = (float(np.percentile(earl_v[:, 0], 25)), float(earl_v[:, 1].min() + 0.012), float(earl_v[:, 2].mean()))
    earr_piv = (float(np.percentile(earr_v[:, 0], 75)), float(earr_v[:, 1].min() + 0.012), float(earr_v[:, 2].mean()))
    # Tail root at front-most bottom of Tail_0 (closest to rump)
    root_mask = t0_v[:, 2] >= np.percentile(t0_v[:, 2], 78)
    t0_piv = (float(t0_v[root_mask, 0].mean()), float(t0_v[root_mask, 1].mean()), float(t0_v[root_mask, 2].mean()))
    # Tail_1 pivot at lower center of Tail_1
    t1_bot_mask = t1_v[:, 1] <= np.percentile(t1_v[:, 1], 28)
    t1_piv = (float(t1_v[t1_bot_mask, 0].mean()), float(t1_v[t1_bot_mask, 1].mean()), float(t1_v[t1_bot_mask, 2].mean()))
    t1_tip = (float(t1_v[t1_v[:, 1].argmax(), 0]), float(t1_v[:, 1].max()), float(t1_v[t1_v[:, 1].argmax(), 2]))

    # Ellipsoidal smooth normals for silky 4-step Toon shading on mochi head & body!
    head_ctr = np.array([0.0, float(0.5 * (head_v[:, 1].min() + head_v[:, 1].max())), float(head_v[:, 2].mean() - 0.015)], dtype=np.float32)
    head_ellip = [{
        "mask_fn": lambda p, sl: sl in (IDX_BODY_WHITE, IDX_BODY_SHADE),
        "center": head_ctr,
        "scale_xyz": np.array([1.0, 1.12, 1.0], dtype=np.float32),
        "blend": 0.82,
    }]
    body_ctr = np.array([0.0, float(neck_y * 0.52), 0.0], dtype=np.float32)
    body_ellip = [{
        "mask_fn": lambda p, sl: sl in (IDX_BODY_WHITE, IDX_BODY_SHADE),
        "center": body_ctr,
        "scale_xyz": np.array([1.0, 1.05, 1.0], dtype=np.float32),
        "blend": 0.45,
    }]

    write_palette_obj(os.path.join(out_dir, "Part_Body.obj"), body_v, body_f, body_s, pivot=(0.0, 0.0, 0.0), crease_deg=48.0, ellipsoid_regions=body_ellip)
    write_palette_obj(os.path.join(out_dir, "Part_Head.obj"), head_v, head_f, head_s, pivot=head_piv, crease_deg=55.0, ellipsoid_regions=head_ellip)
    write_palette_obj(os.path.join(out_dir, "Part_EarL.obj"), earl_v, earl_f, earl_s, pivot=earl_piv, crease_deg=42.0)
    write_palette_obj(os.path.join(out_dir, "Part_EarR.obj"), earr_v, earr_f, earr_s, pivot=earr_piv, crease_deg=42.0)
    write_palette_obj(os.path.join(out_dir, "Part_Tail_0.obj"), t0_v, t0_f, t0_s, pivot=t0_piv, crease_deg=55.0)
    write_palette_obj(os.path.join(out_dir, "Part_Tail_1.obj"), t1_v, t1_f, t1_s, pivot=t1_piv, crease_deg=55.0)

    # Conformal FacePlate calibrated 1:1 to Cat's front cheek (raised slightly for 34-deg overhead camera clarity!)
    front_head_pts = head_v[head_v[:, 2] > head_ctr[2] + 0.02]
    fp_y_bot = 0.482 * scale
    fp_y_top = 0.752 * scale
    fp_h = fp_y_top - fp_y_bot
    fp_half_w = 0.5 * fp_h * FACE_ASPECT_X
    fp_v, fp_f, fp_uv = build_conformal_faceplate(front_head_pts, fp_half_w, fp_y_bot, fp_y_top, offset_z=0.0105)
    write_uv_obj(
        os.path.join(out_dir, "Part_FacePlate.obj"),
        fp_v, fp_f, fp_uv,
        pivot=head_piv,
        outward_sphere={"center": head_ctr, "scale_xyz": [1.0, 1.1, 1.0]},
    )

    build_billboard_quad(os.path.join(out_dir, "Part_EmotionFX.obj"), half_w=0.22)

    # Compute relative pivots in Unity LH
    head_lh = obj_to_unity_lh(head_piv)
    earl_under_head = [round((-earl_piv[0]) - head_lh[0], 5), round(earl_piv[1] - head_lh[1], 5), round(earl_piv[2] - head_lh[2], 5)]
    earr_under_head = [round((-earr_piv[0]) - head_lh[0], 5), round(earr_piv[1] - head_lh[1], 5), round(earr_piv[2] - head_lh[2], 5)]
    t0_lh = obj_to_unity_lh(t0_piv)
    t1_under_t0 = [round((-t1_piv[0]) - t0_lh[0], 5), round(t1_piv[1] - t0_lh[1], 5), round(t1_piv[2] - t0_lh[2], 5)]
    t1_leaf_tip = [round((-t1_tip[0]) - (-t1_piv[0]), 5), round(t1_tip[1] - t1_piv[1], 5), round(t1_tip[2] - t1_piv[2], 5)]

    manifest = {
        "species": "Lingjuli_Cat",
        "height_m": round(float(max(earl_v[:, 1].max(), head_v[:, 1].max())), 4),
        "width_m": round(float(head_v[:, 0].max() - head_v[:, 0].min()), 4),
        "pivots_unity_lh": {
            "Head": head_lh,
            "EarL_UnderHead": earl_under_head,
            "EarR_UnderHead": earr_under_head,
            "Tail0": t0_lh,
            "Tail1_UnderTail0": t1_under_t0,
            "Tail1_LeafTip": t1_leaf_tip,
            "EmotionFX": [0.0, round(target_height + 0.04, 4), 0.0],
        },
        "part_stats": {
            "Body_faces": len(body_f),
            "Head_faces": len(head_f),
            "EarL_faces": len(earl_f),
            "EarR_faces": len(earr_f),
            "Tail0_faces": len(t0_f),
            "Tail1_faces": len(t1_f),
        },
    }
    with open(os.path.join(out_dir, "rig_manifest.json"), "w", encoding="utf-8") as mf:
        json.dump(manifest, mf, indent=2)
    print(f"[Cat] EXPORT_OK: {manifest['part_stats']} | H={manifest['height_m']}m W={manifest['width_m']}m")


def process_dog(raw_dir, out_root, target_height=0.565):
    obj_path = os.path.join(raw_dir, "Mesh_Lingjuli_Dog_RawTripo.obj")
    tex_path = os.path.join(raw_dir, "Tex_Lingjuli_Dog_RawTripo.jpg")
    out_dir = os.path.join(out_root, "Dog")
    os.makedirs(out_dir, exist_ok=True)

    V, UVs, faces, fuvs = load_obj_rotated_plus_z(obj_path)
    tex = load_rgb_image(tex_path)
    th, tw = tex.shape[:2]

    comps, v2c = find_connected_components(len(V), faces)
    c0_set = set(comps[0])

    # Classify non-C0 components:
    #   Collar = sky-blue (B > R + 20, y < 0.48)
    #   Badge  = warm-brown tag + strap loop (y < 0.42, front z > 0.24)
    #   Drop   = eyes & nose (y > 0.50)
    collar_comps, badge_comps = set(), set()
    for cid, c in enumerate(comps[1:], 1):
        pts = V[c]
        ctr = pts.mean(axis=0)
        cset = set(c)
        rgbs = []
        for fi, fa in enumerate(faces):
            if fa[0] in cset:
                uv_m = UVs[fuvs[fi]].mean(axis=0)
                px = int(np.clip(uv_m[0] * (tw - 1), 0, tw - 1))
                py = int(np.clip((1.0 - uv_m[1]) * (th - 1), 0, th - 1))
                rgbs.append(tex[py, px])
        mrgb = np.median(rgbs, axis=0) if rgbs else np.zeros(3)
        if ctr[1] < 0.48:
            if mrgb[2] > mrgb[0] + 15:
                collar_comps.add(cid)
            elif ctr[2] > 0.24:
                badge_comps.add(cid)
    print(f"[Dog] Keep components: C0(body/head/floppyEars/tail), Collar={collar_comps}, Badge={badge_comps}; dropped eyes/nose!")

    # Gentle front muzzle smoothing so FacePlate sits smoothly
    V = smooth_front_face_region(V, faces, c0_set, y_lo=0.48, y_hi=0.68, max_abs_x=0.20, min_z=0.31, iters=4, strength=0.35)

    c0_pts = V[list(c0_set)]
    y_min = float(c0_pts[:, 1].min())
    y_max = float(c0_pts[:, 1].max())
    scale = target_height / max(1e-5, (y_max - y_min))
    head_x_mid = float(0.5 * (c0_pts[:, 0].min() + c0_pts[:, 0].max()))
    torso_z_pts = c0_pts[(c0_pts[:, 1] < 0.45) & (c0_pts[:, 2] > -0.25), 2]
    torso_z_mid = float(0.5 * (torso_z_pts.min() + torso_z_pts.max()))

    V[:, 0] = (V[:, 0] - head_x_mid) * scale
    V[:, 1] = (V[:, 1] - y_min) * scale
    V[:, 2] = (V[:, 2] - torso_z_mid) * scale

    neck_y = 0.390 * scale
    tail_z_cut = (-0.265 - torso_z_mid) * scale

    body_faces, head_faces, ear_l_faces, ear_r_faces, tail_faces = [], [], [], [], []
    face_slots = [IDX_BODY_WHITE] * len(faces)
    fns = compute_face_normals(V, faces)

    for fi, fa in enumerate(faces):
        cid = v2c[fa[0]]
        ctr = V[fa].mean(axis=0)

        if cid in collar_comps:
            face_slots[fi] = IDX_COLLAR_DEEP if fns[fi][1] < -0.35 else IDX_COLLAR_SKY
            body_faces.append(fi)
        elif cid in badge_comps:
            face_slots[fi] = IDX_BADGE_DOG_DEEP if fns[fi][1] < -0.30 else IDX_BADGE_DOG_BROWN
            body_faces.append(fi)
        elif cid == 0:
            # 1. Round pom-pom dog tail at rear (z < -0.265 raw, y < 0.42 raw)
            if ctr[2] < tail_z_cut and ctr[1] < 0.42 * scale:
                face_slots[fi] = IDX_BODY_HI if fns[fi][1] > 0.25 else IDX_BODY_WHITE
                tail_faces.append(fi)
                continue

            # 2. Big soft floppy white dog ears on left/right sides of head!
            # Raw coords: floppy ears hang cleanly at |x| > 0.265, y in [0.43..0.84], z in [-0.15..0.24]
            raw_ax = abs(ctr[0]) / scale
            raw_y = ctr[1] / scale
            raw_z = (ctr[2] / scale) + torso_z_mid
            is_floppy_ear = (raw_y > 0.42 and raw_y < 0.855 and raw_z > -0.16 and raw_z < 0.245) and (
                raw_ax > (0.285 if raw_y > 0.72 else 0.260)
            )
            if is_floppy_ear:
                # Slight soft warm-cream underside shading on inner/bottom floppy ear
                face_slots[fi] = IDX_DOG_EAR_SHADE if (fns[fi][1] < -0.35 or (ctr[0] * fns[fi][0] < -0.25)) else IDX_BODY_WHITE
                if ctr[0] >= 0.0:
                    ear_l_faces.append(fi)
                else:
                    ear_r_faces.append(fi)
                continue

            # 3. Head vs Body split at neck_y (inside sky-blue collar!)
            if ctr[1] >= neck_y:
                face_slots[fi] = IDX_BODY_SHADE if (fns[fi][1] < -0.58 and ctr[1] < 0.49 * scale) else IDX_BODY_WHITE
                head_faces.append(fi)
            else:
                face_slots[fi] = IDX_BODY_SHADE if (ctr[1] < 0.045 * scale or fns[fi][1] < -0.55) else IDX_BODY_WHITE
                body_faces.append(fi)

    body_v, body_f, body_s, _ = extract_submesh(V, faces, face_slots, body_faces, cap_slot=IDX_BODY_WHITE)
    head_v, head_f, head_s, _ = extract_submesh(V, faces, face_slots, head_faces, cap_slot=IDX_BODY_WHITE)
    earl_v, earl_f, earl_s, _ = extract_submesh(V, faces, face_slots, ear_l_faces, cap_slot=IDX_BODY_WHITE)
    earr_v, earr_f, earr_s, _ = extract_submesh(V, faces, face_slots, ear_r_faces, cap_slot=IDX_BODY_WHITE)
    tail_v, tail_f, tail_s, _ = extract_submesh(V, faces, face_slots, tail_faces, cap_slot=IDX_BODY_WHITE)

    # Pivots in OBJ RH space
    head_piv = (0.0, float(neck_y), 0.0)
    # Floppy ear hinge pivots at the TOP-INNER root of each ear so ears swing downward/outward naturally!
    earl_top = earl_v[earl_v[:, 1] >= np.percentile(earl_v[:, 1], 75)]
    earr_top = earr_v[earr_v[:, 1] >= np.percentile(earr_v[:, 1], 75)]
    earl_piv = (float(earl_top[:, 0].min() + 0.008), float(earl_top[:, 1].mean()), float(earl_top[:, 2].mean()))
    earr_piv = (float(earr_top[:, 0].max() - 0.008), float(earr_top[:, 1].mean()), float(earr_top[:, 2].mean()))
    # Floppy ear bottom tip vector for PixelSpringBone!
    earl_tip = (float(earl_v[:, 0].mean()), float(earl_v[:, 1].min()), float(earl_v[:, 2].mean()))
    earr_tip = (float(earr_v[:, 0].mean()), float(earr_v[:, 1].min()), float(earr_v[:, 2].mean()))

    tail_root_mask = tail_v[:, 2] >= np.percentile(tail_v[:, 2], 78)
    tail_piv = (0.0, float(tail_v[tail_root_mask, 1].mean()), float(tail_v[tail_root_mask, 2].mean()))

    head_ctr = np.array([0.0, float(0.5 * (head_v[:, 1].min() + head_v[:, 1].max())), float(head_v[:, 2].mean() - 0.015)], dtype=np.float32)
    head_ellip = [{
        "mask_fn": lambda p, sl: sl in (IDX_BODY_WHITE, IDX_BODY_SHADE),
        "center": head_ctr,
        "scale_xyz": np.array([1.0, 1.05, 1.0], dtype=np.float32),
        "blend": 0.78,
    }]
    body_ctr = np.array([0.0, float(neck_y * 0.52), 0.0], dtype=np.float32)
    body_ellip = [{
        "mask_fn": lambda p, sl: sl in (IDX_BODY_WHITE, IDX_BODY_SHADE),
        "center": body_ctr,
        "scale_xyz": np.array([1.0, 1.05, 1.0], dtype=np.float32),
        "blend": 0.45,
    }]

    write_palette_obj(os.path.join(out_dir, "Part_Body.obj"), body_v, body_f, body_s, pivot=(0.0, 0.0, 0.0), crease_deg=48.0, ellipsoid_regions=body_ellip)
    write_palette_obj(os.path.join(out_dir, "Part_Head.obj"), head_v, head_f, head_s, pivot=head_piv, crease_deg=55.0, ellipsoid_regions=head_ellip)
    write_palette_obj(os.path.join(out_dir, "Part_EarL.obj"), earl_v, earl_f, earl_s, pivot=earl_piv, crease_deg=54.0)
    write_palette_obj(os.path.join(out_dir, "Part_EarR.obj"), earr_v, earr_f, earr_s, pivot=earr_piv, crease_deg=54.0)
    write_palette_obj(os.path.join(out_dir, "Part_Tail.obj"), tail_v, tail_f, tail_s, pivot=tail_piv, crease_deg=52.0)

    # Conformal FacePlate calibrated 1:1 to Dog's fluffy front face (raised slightly for 34-deg overhead camera clarity!)
    front_head_pts = head_v[head_v[:, 2] > head_ctr[2] + 0.015]
    fp_y_bot = 0.492 * scale
    fp_y_top = 0.762 * scale
    fp_h = fp_y_top - fp_y_bot
    fp_half_w = 0.5 * fp_h * FACE_ASPECT_X
    fp_v, fp_f, fp_uv = build_conformal_faceplate(front_head_pts, fp_half_w, fp_y_bot, fp_y_top, offset_z=0.0105)
    write_uv_obj(
        os.path.join(out_dir, "Part_FacePlate.obj"),
        fp_v, fp_f, fp_uv,
        pivot=head_piv,
        outward_sphere={"center": head_ctr, "scale_xyz": [1.0, 1.05, 1.0]},
    )

    build_billboard_quad(os.path.join(out_dir, "Part_EmotionFX.obj"), half_w=0.22)

    head_lh = obj_to_unity_lh(head_piv)
    earl_under_head = [round((-earl_piv[0]) - head_lh[0], 5), round(earl_piv[1] - head_lh[1], 5), round(earl_piv[2] - head_lh[2], 5)]
    earr_under_head = [round((-earr_piv[0]) - head_lh[0], 5), round(earr_piv[1] - head_lh[1], 5), round(earr_piv[2] - head_lh[2], 5)]
    earl_tip_rel = [round((-earl_tip[0]) - (-earl_piv[0]), 5), round(earl_tip[1] - earl_piv[1], 5), round(earl_tip[2] - earl_piv[2], 5)]
    earr_tip_rel = [round((-earr_tip[0]) - (-earr_piv[0]), 5), round(earr_tip[1] - earr_piv[1], 5), round(earr_tip[2] - earr_piv[2], 5)]

    manifest = {
        "species": "Lingjuli_Dog",
        "height_m": round(float(head_v[:, 1].max()), 4),
        "width_m": round(float(earl_v[:, 0].max() - earr_v[:, 0].min()), 4),
        "pivots_unity_lh": {
            "Head": head_lh,
            "EarL_UnderHead": earl_under_head,
            "EarR_UnderHead": earr_under_head,
            "EarL_SpringTip": earl_tip_rel,
            "EarR_SpringTip": earr_tip_rel,
            "Tail": obj_to_unity_lh(tail_piv),
            "EmotionFX": [0.0, round(target_height + 0.04, 4), 0.0],
        },
        "part_stats": {
            "Body_faces": len(body_f),
            "Head_faces": len(head_f),
            "EarL_faces": len(earl_f),
            "EarR_faces": len(earr_f),
            "Tail_faces": len(tail_f),
        },
    }
    with open(os.path.join(out_dir, "rig_manifest.json"), "w", encoding="utf-8") as mf:
        json.dump(manifest, mf, indent=2)
    print(f"[Dog] EXPORT_OK: {manifest['part_stats']} | H={manifest['height_m']}m W={manifest['width_m']}m")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--raw", default=r"d:\Unity_ProjectGame\Chu2uDungeon\UnityProject\Assets\_Project\Art\Models\Characters\Lingjuli\RawBaseline")
    ap.add_argument("--out", default=r"d:\Unity_ProjectGame\Chu2uDungeon\UnityProject\Assets\_Project\Art\Models\Characters\Lingjuli")
    ap.add_argument("--cat-height", type=float, default=0.62)
    ap.add_argument("--dog-height", type=float, default=0.565)
    args = ap.parse_args()

    process_cat(args.raw, args.out, target_height=args.cat_height)
    process_dog(args.raw, args.out, target_height=args.dog_height)


if __name__ == "__main__":
    main()
