#!/usr/bin/env python3
"""
Tripo Smart Mesh P2 -> Articulated Low-Poly Mascot Pipeline for PinkAxolotl (小粉螈 · 枝堇标志性粉丝/软萌美西螈).

Strictly follows Chu2uDungeon Monster SOP v1.2, SOP v2.4 (ellipsoidal smooth normal transfer +
16-color pure palette UV + matte no-highlight FacePlate + 12 FPS motion), and 4-Profile Outline
Architecture (_InternalOutlineMask = 0.25 SoftChromaticActor).

Outputs three clean asset packs under UnityProject/Assets/_Project/Art/Models/Characters/PinkAxolotl/:
  1. Adult/ (Standing Bipedal, crown height = 0.64m, matches CosmicCat/Chlorophyll; 1.60x Boss = 1.02m):
       - Part_Body.obj      : Ellipsoidal-smooth mochi head & pear belly + 3D crisp 'x' belly button +
                              5-petal Sumire violet clematis flower & 2 dark slate leaves + 2 dorsal spine fins + feet
       - Part_GillL.obj     : 3 left outer gill feathers pivoted at left head socket (12 FPS gill wiggle!)
       - Part_GillR.obj     : 3 right outer gill feathers pivoted at right head socket
       - Part_ArmL.obj      : Left stubby arm cleanly detached & capped at shoulder pivot (12 FPS wave!)
       - Part_ArmR.obj      : Right stubby arm cleanly detached & capped at shoulder pivot
       - Part_Tail.obj      : Thick creamy tail + rose-pink fin rim detached & capped at tail root (12 FPS wag!)
       - Part_FacePlate.obj : Smooth conformal front face patch (+9mm outward), 1.35:1 aspect UV [0..1]^2
       - Part_EmotionFX.obj : Upright billboard quad above crown for 6-frame 12 FPS pixel FX strips
       - rig_manifest.json  : Exact dimensions & Unity left-handed joint pivots
  2. Baby/ (Prone Quadruped, total height = 0.445m, length = ~0.75m, matching head width to Adult):
       - Part_Body.obj      : Cozy prone torso + 4 tiny resting paws + 3 pink dorsal spine fins
       - Part_Head.obj      : Separate watertight mochi head + violet clematis flower & leaves (12 FPS bob/peek!)
       - Part_GillL.obj     : 3 left outer gill feathers pivoted relative to HeadPivot
       - Part_GillR.obj     : 3 right outer gill feathers pivoted relative to HeadPivot
       - Part_Tail.obj      : Plump finned tail detached & capped at tail root (12 FPS wag!)
       - Part_FacePlate.obj : Smooth conformal front face patch (+8.5mm outward), exact same 1.35:1 UV aspect!
       - Part_EmotionFX.obj : Upright billboard quad above crown
       - rig_manifest.json  : Exact dimensions & Unity left-handed joint pivots
  3. Egg/ (Procedural Double-Walled Spotted Hatching Egg inspired by pink_axolotl_03_hatch_egg.jpg):
       - Part_EggBottom.obj : Lower half egg cradle with flat Y=0 base, inner cavity wall, jagged crack rim & lavender spots
       - Part_EggTopLid.obj : Interlocking upper egg dome pivoted at rear hinge for 12 FPS HatchingEgg animation!
       - egg_manifest.json  : Exact rear hinge pivot & baby nest anchor in Unity LH coordinates
"""

import argparse
import json
import math
import os
import subprocess
import tempfile
from collections import defaultdict, deque
import numpy as np

# 16-Color Palette Slot Indices (shared with Tools/generate_pink_axolotl_assets.py)
IDX_BODY_MILK    = 0
IDX_BODY_SHADE   = 1
IDX_GILL_ROSE    = 2
IDX_GILL_DEEP    = 3
IDX_TAIL_FIN     = 4
IDX_DORSAL_FIN   = 5
IDX_FLOWER_MAIN  = 6
IDX_FLOWER_DEEP  = 7
IDX_FLOWER_CORE  = 8
IDX_LEAF_SLATE   = 9
IDX_LEAF_DARK    = 10
IDX_BELLY_X      = 11
IDX_EGG_CREAM    = 12
IDX_EGG_SPOT     = 13
IDX_EGG_INNER    = 14
IDX_EGG_RIM      = 15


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
    """Detects any open directed boundary edges and closes them with clean fan caps so detached parts stay watertight."""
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
            # Cap face needs opposite winding (b -> a) to face outward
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


def write_palette_obj(out_path, V, faces, face_slots, pivot=(0.0, 0.0, 0.0),
                      crease_deg=50.0, ellipsoid_regions=None):
    """
    Writes a clean palette-UV OBJ shifted by -pivot:
      - Every face UV lands strictly on the center of its 16x16 palette swatch: u = (slot + 0.5) / 16.0, v = 0.5
      - Optional ellipsoid_regions: list of dicts {mask_fn(pos), center, scale_xyz, blend} for silky mochi spherical
        normal transfer (SOP v2.4) while non-masked parts use crease-aware smooth normals!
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

            # Apply ellipsoidal normal transfer if vertex belongs to a soft mochi region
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
        f.write(f"# Chu2uDungeon PinkAxolotl Part: {os.path.basename(out_path)}\n")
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
        f.write(f"# Chu2uDungeon PinkAxolotl UV Part: {os.path.basename(out_path)}\n")
        for x, y, z in V_arr:
            f.write(f"v {x:.6f} {y:.6f} {z:.6f}\n")
        for u, v in uvs:
            f.write(f"vt {u:.6f} {v:.6f}\n")
        for nx, ny, nz in vn:
            f.write(f"vn {nx:.6f} {ny:.6f} {nz:.6f}\n")
        for fa in faces:
            toks = [f"{vi+1}/{vi+1}/{vi+1}" for vi in fa]
            f.write("f " + " ".join(toks) + "\n")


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


def build_conformal_faceplate(front_pts, half_w, y_bot, y_top, offset_z, nx=8, ny=6):
    """Builds a smooth curved conformal facial patch hugging the front head surface."""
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
            # Slightly pull edges forward by 1.5mm so curved wide-set eyes never clip on cheek edge
            edge_lift = 0.0018 * ((abs(uf - 0.5) * 2.0) ** 2 + (abs(vf - 0.5) * 2.0) ** 2)
            mp_v.append([x, y, z_surf + offset_z + edge_lift])
            # Flip U so Unity LH (-X negation on OBJ import) maps Atlas Left -> Viewer Left!
            # Wait: let's verify! In OBJ, x = -half_w is at u=0, x = +half_w is at u=1.
            # When Unity imports OBJ, it negates X: OBJ -X -> Unity +X (viewer's LEFT when character faces +Z and camera looks from +Z!).
            # So u=0 is viewer's LEFT and u=1 is viewer's RIGHT -> standard non-flipped [uf, vf] matches FacePlate!
            mp_uv.append([uf, vf])
    mp_faces = []
    for j in range(ny):
        for i in range(nx):
            a = j * (nx + 1) + i
            mp_faces.append([a, a + 1, a + (nx + 1) + 1, a + (nx + 1)])
    return np.array(mp_v, dtype=np.float32), mp_faces, np.array(mp_uv, dtype=np.float32)


def append_belly_x_mark(V_list, faces_list, face_slots, front_belly_pts, cx, cy, arm_len=0.022, half_thick=0.0055, lift=0.004):
    """Adds a crisp, watertight low-poly rose-pink 'x' belly button right onto Adult's chubby front tummy!"""
    # Compute surface Z and slight tilt at (cx, cy)
    dxy = np.hypot(front_belly_pts[:, 0] - cx, front_belly_pts[:, 1] - cy)
    k = min(8, len(dxy))
    near = np.argpartition(dxy, k - 1)[:k]
    w = 1.0 / (dxy[near] + 0.012)
    z0 = float(np.sum(front_belly_pts[near, 2] * w) / np.sum(w)) + lift

    def surf_z(px, py):
        d = np.hypot(front_belly_pts[:, 0] - px, front_belly_pts[:, 1] - py)
        nr = np.argpartition(d, k - 1)[:k]
        ww = 1.0 / (d[nr] + 0.012)
        return float(np.sum(front_belly_pts[nr, 2] * ww) / np.sum(ww)) + lift

    # Build two crossed diagonal rectangular bars (thin 3D slabs so zero backface artifacts!)
    for ang_deg in (45.0, -45.0):
        a = math.radians(ang_deg)
        ux, uy = math.cos(a), math.sin(a)
        vx, vy = -uy, ux
        corners_2d = [
            (cx - ux * arm_len - vx * half_thick, cy - uy * arm_len - vy * half_thick),
            (cx + ux * arm_len - vx * half_thick, cy + uy * arm_len - vy * half_thick),
            (cx + ux * arm_len + vx * half_thick, cy + uy * arm_len + vy * half_thick),
            (cx - ux * arm_len + vx * half_thick, cy - uy * arm_len + vy * half_thick),
        ]
        base = len(V_list)
        # Front 4 verts + slightly recessed back 4 verts
        for px, py in corners_2d:
            V_list.append([px, py, surf_z(px, py) + 0.002])
        for px, py in corners_2d:
            V_list.append([px, py, surf_z(px, py) - 0.003])
        # Front quad + 4 side bevel quads
        faces_list.append([base + 0, base + 1, base + 2, base + 3])
        face_slots.append(IDX_BELLY_X)
        for s in range(4):
            s2 = (s + 1) % 4
            faces_list.append([base + s, base + 4 + s, base + 4 + s2, base + s2])
            face_slots.append(IDX_BELLY_X)


def build_billboard_quad(out_path, half_w=0.28):
    v = np.array([
        [-half_w, 0.0, 0.0],
        [ half_w, 0.0, 0.0],
        [ half_w, half_w * 2.0, 0.0],
        [-half_w, half_w * 2.0, 0.0],
    ], dtype=np.float32)
    uv = np.array([[0.0, 0.0], [1.0, 0.0], [1.0, 1.0], [0.0, 1.0]], dtype=np.float32)
    write_uv_obj(out_path, v, [[0, 1, 2, 3]], uv, smooth_normals=False)


def to_unity_lh(p):
    """OBJ import into Unity negates X! So OBJ (x, y, z) -> Unity LH (-x, y, z)."""
    return [round(-float(p[0]), 5), round(float(p[1]), 5), round(float(p[2]), 5)]


def heal_front_face_vertices(V, faces, head_mask):
    """Gentle Laplacian smoothing on front facial vertices so any tiny baked eye/mouth dimple is 100% smooth."""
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


def process_adult(raw_obj, raw_tex, out_dir, target_crown_height=0.64):
    os.makedirs(out_dir, exist_ok=True)
    V_raw, UV, faces, face_uvs = load_obj(raw_obj)
    tex = load_rgb_image(raw_tex)
    th, tw, _ = tex.shape

    # Tripo raw (+X forward, +Y up, -Z left) -> RH OBJ (+Z forward, +Y up, +X left)
    Vn = np.column_stack([-V_raw[:, 2], V_raw[:, 1] - V_raw[:, 1].min(), V_raw[:, 0]]).astype(np.float32)
    comps, v2c = find_connected_components(len(Vn), faces)

    # Crown height from comp[0] (head top excluding flower tip) -> 0.64m!
    c0_pts = Vn[comps[0]]
    raw_crown = float(c0_pts[:, 1].max())
    scale = target_crown_height / max(1e-5, raw_crown)
    # Keep X centered on symmetry plane (0.0), center Z on spine/head center (0.232)
    z_spine = 0.232
    V = np.empty_like(Vn)
    V[:, 0] = Vn[:, 0] * scale
    V[:, 1] = Vn[:, 1] * scale
    V[:, 2] = (Vn[:, 2] - z_spine) * scale

    # Gentle heal of any minor front-face eye/mouth dimples inside face box
    V = heal_front_face_vertices(
        V, faces,
        lambda p: (abs(p[0]) < 0.145) and (0.35 < p[1] < 0.48) and (p[2] > 0.13)
    )

    # Sample raw albedo per face
    face_rgb = np.zeros((len(faces), 3), dtype=np.float32)
    face_ctr = np.zeros((len(faces), 3), dtype=np.float32)
    for fi, fa in enumerate(faces):
        face_ctr[fi] = V[fa].mean(axis=0)
        u = np.mean([UV[ti][0] for ti in face_uvs[fi]])
        v = 1.0 - np.mean([UV[ti][1] for ti in face_uvs[fi]])
        face_rgb[fi] = tex[int(np.clip(v * (th - 1), 0, th - 1)), int(np.clip(u * (tw - 1), 0, tw - 1))]

    # Classify each connected component semantically
    comp_role = {}
    for cid, c in enumerate(comps):
        pts = V[c]
        ctr = pts.mean(axis=0)
        if cid == 0:
            comp_role[cid] = "MainBody"
            continue
        # Sample median RGB of this component
        c_faces = [fi for fi, fa in enumerate(faces) if v2c[fa[0]] == cid]
        med = np.median(face_rgb[c_faces], axis=0) if c_faces else np.array([250, 200, 205])
        r, g, b = float(med[0]), float(med[1]), float(med[2])

        if r < 95 and g < 95 and b < 110:
            comp_role[cid] = "Leaf"
        elif b > r + 15 and g < 130:
            comp_role[cid] = "Flower"
        elif r > 215 and g > 180 and b > 190 and ctr[1] > 0.50 and ctr[0] > 0.05:
            comp_role[cid] = "FlowerCore"
        elif r > 200 and g < 150:
            # Rose-pink island: gill, tail fin, or dorsal fin!
            if ctr[1] > 0.32 and abs(ctr[0]) > 0.14:
                comp_role[cid] = "GillL" if ctr[0] > 0 else "GillR"
            elif ctr[2] < -0.18 and ctr[1] < 0.22:
                comp_role[cid] = "TailFin"
            else:
                comp_role[cid] = "DorsalFin"
        else:
            comp_role[cid] = "MainBody"

    # Partition faces into Body, GillL, GillR, ArmL, ArmR, Tail + assign 16-color palette slot!
    body_faces, gillL_faces, gillR_faces, armL_faces, armR_faces, tail_faces = [], [], [], [], [], []
    face_slots = [IDX_BODY_MILK] * len(faces)

    # Identify LeafDark vs LeafSlate (2 leaf components: lower one darker!)
    leaf_cids = sorted([cid for cid, r in comp_role.items() if r == "Leaf"], key=lambda cid: V[comps[cid]][:, 1].mean())
    gill_l_cids = sorted([cid for cid, r in comp_role.items() if r == "GillL"], key=lambda cid: V[comps[cid]][:, 1].mean())
    gill_r_cids = sorted([cid for cid, r in comp_role.items() if r == "GillR"], key=lambda cid: V[comps[cid]][:, 1].mean())

    for fi, fa in enumerate(faces):
        cid = v2c[fa[0]]
        role = comp_role[cid]
        fc = face_ctr[fi]
        r, g, b = face_rgb[fi]

        if role == "GillL":
            gillL_faces.append(fi)
            face_slots[fi] = IDX_GILL_DEEP if (cid == gill_l_cids[0]) else IDX_GILL_ROSE
        elif role == "GillR":
            gillR_faces.append(fi)
            face_slots[fi] = IDX_GILL_DEEP if (cid == gill_r_cids[0]) else IDX_GILL_ROSE
        elif role == "Flower":
            body_faces.append(fi)
            # Subtle depth tone on lower-back petals
            face_slots[fi] = IDX_FLOWER_DEEP if (fc[2] < 0.085 or fc[1] < 0.565) else IDX_FLOWER_MAIN
        elif role == "FlowerCore":
            body_faces.append(fi)
            face_slots[fi] = IDX_FLOWER_CORE
        elif role == "Leaf":
            body_faces.append(fi)
            face_slots[fi] = IDX_LEAF_DARK if (leaf_cids and cid == leaf_cids[0]) else IDX_LEAF_SLATE
        elif role == "DorsalFin":
            body_faces.append(fi)
            face_slots[fi] = IDX_DORSAL_FIN
        elif role == "TailFin":
            tail_faces.append(fi)
            face_slots[fi] = IDX_TAIL_FIN
        else:
            # MainBody (comp 0): cleanly split ArmL (+X), ArmR (-X), and Tail (-Z)!
            # Arm bounds in scaled meters: y in [0.11..0.31], |x| > 0.128, z > -0.14
            is_arm_l = (fc[0] > 0.128) and (0.115 < fc[1] < 0.305) and (fc[2] > -0.13)
            is_arm_r = (fc[0] < -0.128) and (0.115 < fc[1] < 0.305) and (fc[2] > -0.13)
            # Tail bounds in scaled meters: behind hip z < -0.175 and y < 0.215
            is_tail = (fc[2] < -0.175) and (fc[1] < 0.215)

            if is_arm_l:
                armL_faces.append(fi)
                face_slots[fi] = IDX_BODY_MILK
            elif is_arm_r:
                armR_faces.append(fi)
                face_slots[fi] = IDX_BODY_MILK
            elif is_tail:
                tail_faces.append(fi)
                # Preserve Tripo's rose-pink lower tail fin rim via albedo!
                is_pink_rim = (r > 195.0 and g < 165.0)
                face_slots[fi] = IDX_TAIL_FIN if is_pink_rim else IDX_BODY_MILK
            else:
                body_faces.append(fi)
                # Keep all front face/belly pure clean BodyMilk (FacePlate handles eyes/mouth/blush!)
                # Subtle BodySoftShade only on foot soles (y < 0.012)
                face_slots[fi] = IDX_BODY_SHADE if (fc[1] < 0.012) else IDX_BODY_MILK

    # Extract each submesh & cap open cuts watertight!
    Vb, Fb, Sb, caps_b = extract_submesh(V, faces, face_slots, body_faces, cap_slot=IDX_BODY_MILK)
    Vgl, Fgl, Sgl, _ = extract_submesh(V, faces, face_slots, gillL_faces)
    Vgr, Fgr, Sgr, _ = extract_submesh(V, faces, face_slots, gillR_faces)
    Val, Fal, Sal, caps_al = extract_submesh(V, faces, face_slots, armL_faces, cap_slot=IDX_BODY_MILK)
    Var, Far, Sar, caps_ar = extract_submesh(V, faces, face_slots, armR_faces, cap_slot=IDX_BODY_MILK)
    Vt, Ft, St, caps_t = extract_submesh(V, faces, face_slots, tail_faces, cap_slot=IDX_BODY_MILK)

    # Add crisp low-poly rose-pink 'x' belly button onto Adult's front pear belly!
    front_belly = Vb[(Vb[:, 2] > 0.04) & (np.abs(Vb[:, 0]) < 0.12) & (Vb[:, 1] > 0.06) & (Vb[:, 1] < 0.24)]
    Vb_list = Vb.tolist()
    append_belly_x_mark(Vb_list, Fb, Sb, front_belly, cx=0.0, cy=0.132, arm_len=0.018, half_thick=0.005, lift=0.0035)
    Vb = np.array(Vb_list, dtype=np.float32)

    # Anatomical pivots (in RH OBJ space)
    piv_gill_l = np.array([float(Vgl[:, 0].min()) + 0.015, float(Vgl[:, 1].mean()), float(Vgl[:, 2].mean())], dtype=np.float32)
    piv_gill_r = np.array([float(Vgr[:, 0].max()) - 0.015, float(Vgr[:, 1].mean()), float(Vgr[:, 2].mean())], dtype=np.float32)
    piv_arm_l  = np.array([float(Val[:, 0].min()) + 0.008, float(Val[:, 1].max()) - 0.025, float(Val[:, 2].mean())], dtype=np.float32)
    piv_arm_r  = np.array([float(Var[:, 0].max()) - 0.008, float(Var[:, 1].max()) - 0.025, float(Var[:, 2].mean())], dtype=np.float32)
    # Tail pivot right at rear hip root (max Z of tail)
    tail_root_pts = Vt[Vt[:, 2] > float(Vt[:, 2].max()) - 0.04]
    piv_tail = np.array([0.0, float(tail_root_pts[:, 1].mean()), float(Vt[:, 2].max()) - 0.01], dtype=np.float32)

    # Ellipsoidal smooth normal regions for silky mochi head + chubby pear belly (SOP v2.4)
    head_ctr = np.array([0.0, 0.462, -0.006], dtype=np.float32)
    belly_ctr = np.array([0.0, 0.165, 0.000], dtype=np.float32)
    body_ellipsoids = [
        {
            "mask_fn": lambda p, sl: sl in (IDX_BODY_MILK, IDX_BODY_SHADE) and p[1] >= 0.320,
            "center": head_ctr,
            "scale_xyz": np.array([1.0, 1.18, 1.05], dtype=np.float32),
            "blend": 0.90,
        },
        {
            "mask_fn": lambda p, sl: sl in (IDX_BODY_MILK, IDX_BODY_SHADE) and 0.045 < p[1] < 0.320,
            "center": belly_ctr,
            "scale_xyz": np.array([1.05, 0.95, 1.05], dtype=np.float32),
            "blend": 0.72,
        },
    ]

    write_palette_obj(os.path.join(out_dir, "Part_Body.obj"),  Vb,  Fb,  Sb,  pivot=(0, 0, 0), crease_deg=48.0, ellipsoid_regions=body_ellipsoids)
    write_palette_obj(os.path.join(out_dir, "Part_GillL.obj"), Vgl, Fgl, Sgl, pivot=piv_gill_l, crease_deg=42.0)
    write_palette_obj(os.path.join(out_dir, "Part_GillR.obj"), Vgr, Fgr, Sgr, pivot=piv_gill_r, crease_deg=42.0)
    write_palette_obj(os.path.join(out_dir, "Part_ArmL.obj"),  Val, Fal, Sal, pivot=piv_arm_l,  crease_deg=65.0)
    write_palette_obj(os.path.join(out_dir, "Part_ArmR.obj"),  Var, Far, Sar, pivot=piv_arm_r,  crease_deg=65.0)
    write_palette_obj(os.path.join(out_dir, "Part_Tail.obj"),  Vt,  Ft,  St,  pivot=piv_tail,   crease_deg=46.0)

    # Conformal FacePlate calibrated to exact 1.35:1 aspect (shared 1:1 with Baby!)
    # Eyes in scaled Adult: x = +-0.107, y = 0.421 -> FacePlate width = 0.296m (half=0.148), height = 0.219m (y=[0.330..0.549])
    front_head = V[(V[:, 2] > 0.05) & (np.abs(V[:, 0]) < 0.21) & (V[:, 1] > 0.31) & (V[:, 1] < 0.62)]
    fp_v, fp_f, fp_uv = build_conformal_faceplate(front_head, half_w=0.148, y_bot=0.330, y_top=0.549, offset_z=0.009)
    write_uv_obj(
        os.path.join(out_dir, "Part_FacePlate.obj"), fp_v, fp_f, fp_uv,
        outward_sphere={"center": head_ctr, "scale_xyz": [1.0, 1.18, 1.05]}
    )

    build_billboard_quad(os.path.join(out_dir, "Part_EmotionFX.obj"), half_w=0.28)

    H = float(V[:, 1].max() - V[:, 1].min())
    W = float(V[:, 0].max() - V[:, 0].min())
    D = float(V[:, 2].max() - V[:, 2].min())
    manifest = {
        "creature": "PinkAxolotl_Adult",
        "crown_height_meters": round(target_crown_height, 4),
        "total_height_meters": round(H, 4),
        "width_meters": round(W, 4),
        "depth_meters": round(D, 4),
        "emotion_fx_anchor_unity_lh": [0.0, round(H + 0.04, 4), 0.0],
        "pivots_unity_lh": {
            "GillL": to_unity_lh(piv_gill_l),
            "GillR": to_unity_lh(piv_gill_r),
            "ArmL":  to_unity_lh(piv_arm_l),
            "ArmR":  to_unity_lh(piv_arm_r),
            "Tail":  to_unity_lh(piv_tail),
        },
        "parts": {
            "Body":      {"file": "Part_Body.obj",      "verts": len(Vb),   "tris": sum(len(f) - 2 for f in Fb)},
            "GillL":     {"file": "Part_GillL.obj",     "verts": len(Vgl),  "tris": sum(len(f) - 2 for f in Fgl)},
            "GillR":     {"file": "Part_GillR.obj",     "verts": len(Vgr),  "tris": sum(len(f) - 2 for f in Fgr)},
            "ArmL":      {"file": "Part_ArmL.obj",      "verts": len(Val),  "tris": sum(len(f) - 2 for f in Fal)},
            "ArmR":      {"file": "Part_ArmR.obj",      "verts": len(Var),  "tris": sum(len(f) - 2 for f in Far)},
            "Tail":      {"file": "Part_Tail.obj",      "verts": len(Vt),   "tris": sum(len(f) - 2 for f in Ft)},
            "FacePlate": {"file": "Part_FacePlate.obj", "verts": len(fp_v), "tris": len(fp_f) * 2},
            "EmotionFX": {"file": "Part_EmotionFX.obj", "verts": 4,         "tris": 2},
        },
    }
    with open(os.path.join(out_dir, "rig_manifest.json"), "w", encoding="utf-8") as mf:
        json.dump(manifest, mf, indent=2)

    print(
        f"ADULT_OK -> {out_dir}\n"
        f"  Size: W={W:.3f}m H_total={H:.3f}m (crown={target_crown_height:.3f}m) D={D:.3f}m | caps(B/AL/AR/T)={caps_b}/{caps_al}/{caps_ar}/{caps_t}\n"
        f"  Tris: Body={manifest['parts']['Body']['tris']} GillL/R={manifest['parts']['GillL']['tris']}/{manifest['parts']['GillR']['tris']} "
        f"ArmL/R={manifest['parts']['ArmL']['tris']}/{manifest['parts']['ArmR']['tris']} Tail={manifest['parts']['Tail']['tris']}"
    )
    return manifest


def process_baby(raw_obj, raw_tex, out_dir, target_total_height=0.445):
    os.makedirs(out_dir, exist_ok=True)
    V_raw, UV, faces, face_uvs = load_obj(raw_obj)
    tex = load_rgb_image(raw_tex)
    th, tw, _ = tex.shape

    Vn = np.column_stack([-V_raw[:, 2], V_raw[:, 1] - V_raw[:, 1].min(), V_raw[:, 0]]).astype(np.float32)
    comps, v2c = find_connected_components(len(Vn), faces)

    raw_h = float(Vn[:, 1].max() - Vn[:, 1].min())
    scale = target_total_height / max(1e-5, raw_h)
    z_center = 0.08
    V = np.empty_like(Vn)
    V[:, 0] = Vn[:, 0] * scale
    V[:, 1] = Vn[:, 1] * scale
    V[:, 2] = (Vn[:, 2] - z_center) * scale

    # Gentle heal on Baby front head face
    V = heal_front_face_vertices(
        V, faces,
        lambda p: (abs(p[0]) < 0.145) and (0.12 < p[1] < 0.30) and (p[2] > 0.25)
    )

    face_rgb = np.zeros((len(faces), 3), dtype=np.float32)
    face_ctr = np.zeros((len(faces), 3), dtype=np.float32)
    for fi, fa in enumerate(faces):
        face_ctr[fi] = V[fa].mean(axis=0)
        u = np.mean([UV[ti][0] for ti in face_uvs[fi]])
        v = 1.0 - np.mean([UV[ti][1] for ti in face_uvs[fi]])
        face_rgb[fi] = tex[int(np.clip(v * (th - 1), 0, th - 1)), int(np.clip(u * (tw - 1), 0, tw - 1))]

    # Classify Baby's 14 connected components
    comp_role = {}
    for cid, c in enumerate(comps):
        pts = V[c]
        ctr = pts.mean(axis=0)
        if cid == 0:
            comp_role[cid] = "Torso"
            continue
        c_faces = [fi for fi, fa in enumerate(faces) if v2c[fa[0]] == cid]
        med = np.median(face_rgb[c_faces], axis=0) if c_faces else np.array([250, 200, 205])
        r, g, b = float(med[0]), float(med[1]), float(med[2])

        if r < 95 and g < 95 and b < 110:
            comp_role[cid] = "Leaf"
        elif b > r + 15 and g < 135:
            comp_role[cid] = "Flower"
        elif r > 220 and g > 175 and b > 175:
            # Either Head (wide across X=0, span > 0.25m) or FlowerCore (small cluster near top-left flower)!
            span_x = float(pts[:, 0].max() - pts[:, 0].min())
            comp_role[cid] = "Head" if span_x > 0.25 else "FlowerCore"
        elif r > 200 and g < 150:
            if abs(ctr[0]) > 0.12:
                comp_role[cid] = "GillL" if ctr[0] > 0 else "GillR"
            else:
                comp_role[cid] = "DorsalFin"
        else:
            comp_role[cid] = "Torso"

    body_faces, head_faces, gillL_faces, gillR_faces, tail_faces = [], [], [], [], []
    face_slots = [IDX_BODY_MILK] * len(faces)

    leaf_cids = sorted([cid for cid, r in comp_role.items() if r == "Leaf"], key=lambda cid: V[comps[cid]][:, 1].mean())
    gill_l_cids = sorted([cid for cid, r in comp_role.items() if r == "GillL"], key=lambda cid: V[comps[cid]][:, 1].mean())
    gill_r_cids = sorted([cid for cid, r in comp_role.items() if r == "GillR"], key=lambda cid: V[comps[cid]][:, 1].mean())

    for fi, fa in enumerate(faces):
        cid = v2c[fa[0]]
        role = comp_role[cid]
        fc = face_ctr[fi]
        r, g, b = face_rgb[fi]

        if role == "Head":
            head_faces.append(fi)
            face_slots[fi] = IDX_BODY_MILK
        elif role == "Flower":
            head_faces.append(fi)
            face_slots[fi] = IDX_FLOWER_DEEP if (fc[2] < 0.205 or fc[1] < 0.345) else IDX_FLOWER_MAIN
        elif role == "FlowerCore":
            head_faces.append(fi)
            face_slots[fi] = IDX_FLOWER_CORE
        elif role == "Leaf":
            head_faces.append(fi)
            face_slots[fi] = IDX_LEAF_DARK if (leaf_cids and cid == leaf_cids[0]) else IDX_LEAF_SLATE
        elif role == "GillL":
            gillL_faces.append(fi)
            face_slots[fi] = IDX_GILL_DEEP if (cid == gill_l_cids[0]) else IDX_GILL_ROSE
        elif role == "GillR":
            gillR_faces.append(fi)
            face_slots[fi] = IDX_GILL_DEEP if (cid == gill_r_cids[0]) else IDX_GILL_ROSE
        elif role == "DorsalFin":
            body_faces.append(fi)
            face_slots[fi] = IDX_DORSAL_FIN
        else:
            # Torso (comp 0): cleanly detach tail behind z < -0.185 (scaled)
            is_tail = (fc[2] < -0.185)
            if is_tail:
                tail_faces.append(fi)
                is_pink_rim = (r > 195.0 and g < 165.0)
                face_slots[fi] = IDX_TAIL_FIN if is_pink_rim else IDX_BODY_MILK
            else:
                body_faces.append(fi)
                face_slots[fi] = IDX_BODY_SHADE if (fc[1] < 0.012) else IDX_BODY_MILK

    Vb, Fb, Sb, caps_b = extract_submesh(V, faces, face_slots, body_faces, cap_slot=IDX_BODY_MILK)
    Vh, Fh, Sh, _ = extract_submesh(V, faces, face_slots, head_faces)
    Vgl, Fgl, Sgl, _ = extract_submesh(V, faces, face_slots, gillL_faces)
    Vgr, Fgr, Sgr, _ = extract_submesh(V, faces, face_slots, gillR_faces)
    Vt, Ft, St, caps_t = extract_submesh(V, faces, face_slots, tail_faces, cap_slot=IDX_BODY_MILK)

    # Pivots (HeadPivot sits at lower-rear neck junction; GillL/R are children of HeadPivot!)
    head_only_pts = np.concatenate([V[comps[cid]] for cid, r in comp_role.items() if r == "Head"], axis=0)
    head_ctr = head_only_pts.mean(axis=0)
    piv_head   = np.array([0.0, float(head_only_pts[:, 1].min()) + 0.08, float(head_only_pts[:, 2].min()) + 0.06], dtype=np.float32)
    piv_gill_l = np.array([float(Vgl[:, 0].min()) + 0.014, float(Vgl[:, 1].mean()), float(Vgl[:, 2].mean())], dtype=np.float32)
    piv_gill_r = np.array([float(Vgr[:, 0].max()) - 0.014, float(Vgr[:, 1].mean()), float(Vgr[:, 2].mean())], dtype=np.float32)
    tail_root_pts = Vt[Vt[:, 2] > float(Vt[:, 2].max()) - 0.04]
    piv_tail   = np.array([0.0, float(tail_root_pts[:, 1].mean()), float(Vt[:, 2].max()) - 0.01], dtype=np.float32)

    head_ellipsoids = [{
        "mask_fn": lambda p, sl: sl in (IDX_BODY_MILK, IDX_BODY_SHADE),
        "center": head_ctr,
        "scale_xyz": np.array([1.0, 1.18, 1.05], dtype=np.float32),
        "blend": 0.90,
    }]
    torso_ctr = np.array([0.0, 0.11, -0.02], dtype=np.float32)
    torso_ellipsoids = [{
        "mask_fn": lambda p, sl: sl in (IDX_BODY_MILK, IDX_BODY_SHADE) and p[1] > 0.03,
        "center": torso_ctr,
        "scale_xyz": np.array([1.05, 1.15, 0.85], dtype=np.float32),
        "blend": 0.65,
    }]

    write_palette_obj(os.path.join(out_dir, "Part_Body.obj"),  Vb,  Fb,  Sb,  pivot=(0, 0, 0), crease_deg=48.0, ellipsoid_regions=torso_ellipsoids)
    write_palette_obj(os.path.join(out_dir, "Part_Head.obj"),  Vh,  Fh,  Sh,  pivot=piv_head,   crease_deg=48.0, ellipsoid_regions=head_ellipsoids)
    write_palette_obj(os.path.join(out_dir, "Part_GillL.obj"), Vgl, Fgl, Sgl, pivot=piv_gill_l, crease_deg=42.0)
    write_palette_obj(os.path.join(out_dir, "Part_GillR.obj"), Vgr, Fgr, Sgr, pivot=piv_gill_r, crease_deg=42.0)
    write_palette_obj(os.path.join(out_dir, "Part_Tail.obj"),  Vt,  Ft,  St,  pivot=piv_tail,   crease_deg=46.0)

    # Conformal FacePlate parented under HeadPivot, EXACT SAME 1.35:1 aspect as Adult!
    # Baby head span: y in [0.067..0.415], x in [-0.207..+0.207] -> half_w = 0.138 (w=0.276m), h = 0.204m (y=[0.105..0.309])
    front_head = head_only_pts[head_only_pts[:, 2] > float(head_ctr[2]) + 0.02]
    fp_v, fp_f, fp_uv = build_conformal_faceplate(front_head, half_w=0.138, y_bot=0.105, y_top=0.309, offset_z=0.0085)
    write_uv_obj(
        os.path.join(out_dir, "Part_FacePlate.obj"), fp_v, fp_f, fp_uv,
        pivot=piv_head,
        outward_sphere={"center": head_ctr, "scale_xyz": [1.0, 1.18, 1.05]}
    )

    build_billboard_quad(os.path.join(out_dir, "Part_EmotionFX.obj"), half_w=0.26)

    H = float(V[:, 1].max() - V[:, 1].min())
    W = float(V[:, 0].max() - V[:, 0].min())
    D = float(V[:, 2].max() - V[:, 2].min())
    # Relative pivots for GillL/GillR under HeadPivot!
    manifest = {
        "creature": "PinkAxolotl_Baby",
        "total_height_meters": round(H, 4),
        "width_meters": round(W, 4),
        "depth_meters": round(D, 4),
        "emotion_fx_anchor_unity_lh": [0.0, round(H + 0.03, 4), round(float(head_ctr[2]) * 0.5, 4)],
        "pivots_unity_lh": {
            "Head":            to_unity_lh(piv_head),
            "GillL_UnderHead": to_unity_lh(piv_gill_l - piv_head),
            "GillR_UnderHead": to_unity_lh(piv_gill_r - piv_head),
            "Tail":            to_unity_lh(piv_tail),
        },
        "parts": {
            "Body":      {"file": "Part_Body.obj",      "verts": len(Vb),   "tris": sum(len(f) - 2 for f in Fb)},
            "Head":      {"file": "Part_Head.obj",      "verts": len(Vh),   "tris": sum(len(f) - 2 for f in Fh)},
            "GillL":     {"file": "Part_GillL.obj",     "verts": len(Vgl),  "tris": sum(len(f) - 2 for f in Fgl)},
            "GillR":     {"file": "Part_GillR.obj",     "verts": len(Vgr),  "tris": sum(len(f) - 2 for f in Fgr)},
            "Tail":      {"file": "Part_Tail.obj",      "verts": len(Vt),   "tris": sum(len(f) - 2 for f in Ft)},
            "FacePlate": {"file": "Part_FacePlate.obj", "verts": len(fp_v), "tris": len(fp_f) * 2},
            "EmotionFX": {"file": "Part_EmotionFX.obj", "verts": 4,         "tris": 2},
        },
    }
    with open(os.path.join(out_dir, "rig_manifest.json"), "w", encoding="utf-8") as mf:
        json.dump(manifest, mf, indent=2)

    print(
        f"BABY_OK -> {out_dir}\n"
        f"  Size: W={W:.3f}m H_total={H:.3f}m D={D:.3f}m | caps(B/T)={caps_b}/{caps_t}\n"
        f"  Tris: Body={manifest['parts']['Body']['tris']} Head={manifest['parts']['Head']['tris']} "
        f"GillL/R={manifest['parts']['GillL']['tris']}/{manifest['parts']['GillR']['tris']} Tail={manifest['parts']['Tail']['tris']}"
    )
    return manifest


def build_hatching_egg(out_dir):
    """
    Procedurally builds a chunky, double-walled, watertight Low-Poly Spotted Hatching Egg
    (inspired by pink_axolotl_03_hatch_egg.jpg) mapped directly onto palette slots 12..15:
      - Part_EggBottom.obj : Lower half egg cradle (Y=0 flat base, jagged zigzag rim at ~Y=0.255m)
      - Part_EggTopLid.obj : Interlocking upper egg dome pivoted cleanly at rear hinge for 12 FPS HatchingEgg!
    """
    os.makedirs(out_dir, exist_ok=True)

    N_SEG = 20          # 10 crisp zigzag teeth around perimeter (20 vertices per ring)
    H_EGG = 0.62        # Full closed egg height (~0.62m)
    R_MAX = 0.285       # Plump horizontal radius so Baby (0.41m wide) pops adorably out of the rim!
    THICK = 0.024       # Chunky low-poly shell thickness (clean silhouette & zero paper-thin edges)
    SPLIT_T_BASE = 0.44 # Crack midline at ~44% height
    ZIG_AMP = 0.068     # Crisp cartoon jagged crack teeth!

    def egg_radius_y(t, inner=False):
        """Returns (radius, y) for normalized height parameter t in [0..1] on a cute ovoid egg."""
        # Subtle flat base for t < 0.06 so the egg sits planted solidly on Y=0
        theta = (t - 0.5) * math.pi  # -pi/2 .. +pi/2
        # Plump lower half, slightly tapered upper half (classic cute egg!)
        r_base = R_MAX * math.cos(theta) * (1.08 - 0.20 * t)
        r_base = max(0.0, r_base)
        y_base = 0.5 * H_EGG * (1.0 + math.sin(theta))
        if y_base < 0.016:
            y_base = 0.0
        if inner:
            r_in = max(0.0, r_base - THICK)
            y_in = min(H_EGG - THICK, max(THICK * 1.1, y_base))
            return r_in, y_in
        return r_base, y_base

    # Lavender polka-dot spot centers on unit sphere (azimuth deg, t_height, angular radius)
    spots = [
        (  22.0, 0.24, 0.115),
        ( 105.0, 0.22, 0.105),
        (-135.0, 0.28, 0.115),
        ( -48.0, 0.20, 0.100),
        (  55.0, 0.68, 0.115),
        ( 160.0, 0.72, 0.105),
        ( -85.0, 0.66, 0.115),
        ( -10.0, 0.82, 0.095),
    ]

    def is_spot(x, y, z):
        t = y / H_EGG
        ang = math.degrees(math.atan2(x, z))  # 0 = +Z front
        for sa, st, sr in spots:
            da = ((ang - sa + 180.0) % 360.0) - 180.0
            d = math.hypot((da / 180.0) * math.pi * 0.48, (t - st) * 1.15)
            if d < sr:
                return True
        return False

    def build_half(is_top):
        verts = []
        faces = []
        slots = []

        # Build 4 latitude rings from pole to jagged crack edge (outer + inner)
        # Note: at crack edge (ring index -1), t alternates +ZIG_AMP / -ZIG_AMP around N_SEG!
        n_rings = 5
        outer_rings = []
        inner_rings = []
        for ri in range(n_rings):
            frac = ri / float(n_rings - 1)  # 0 = pole ring, 1 = crack rim
            oring = []
            iring = []
            for s in range(N_SEG):
                phi = 2.0 * math.pi * s / float(N_SEG)
                # Ensure rear hinge (phi = pi -> -Z) sits at a clean valley/mid so top lid pivots cleanly!
                zig = ZIG_AMP if (s % 2 == 0) else -ZIG_AMP
                t_crack = SPLIT_T_BASE + zig
                if not is_top:
                    t_val = 0.04 + (t_crack - 0.04) * frac
                else:
                    t_val = 0.96 - (0.96 - t_crack) * frac

                ro, yo = egg_radius_y(t_val, inner=False)
                ri_r, yi = egg_radius_y(t_val, inner=True)
                # Keep rim inner/outer at identical Y so rim bevel is crisp!
                if ri == n_rings - 1:
                    yi = yo

                oring.append(len(verts))
                verts.append([ro * math.sin(phi), yo, ro * math.cos(phi)])
                iring.append(len(verts))
                verts.append([ri_r * math.sin(phi), yi, ri_r * math.cos(phi)])
            outer_rings.append(oring)
            inner_rings.append(iring)

        # Poles (bottom flat center / top dome peak)
        y_pole_out = 0.0 if not is_top else H_EGG
        y_pole_in  = THICK * 1.15 if not is_top else H_EGG - THICK
        po = len(verts); verts.append([0.0, y_pole_out, 0.0])
        pi = len(verts); verts.append([0.0, y_pole_in, 0.0])

        def add_face(idxs, slot, flip=False):
            if flip:
                idxs = list(reversed(idxs))
            faces.append(idxs)
            slots.append(slot)

        # Winding convention: for bottom half (rings go up +Y), outer quad [r0[s], r0[s+1], r1[s+1], r1[s]]
        # Let's check normal at phi=0 (z=+R, x=0): s+1 has +x, r1 has +y -> (+x) x (+y) = +z (outward!).
        # For top half (rings go down -Y), flip outer winding so normals still face outward!
        flip_out = is_top
        flip_in  = not is_top

        # Pole fans
        for s in range(N_SEG):
            s2 = (s + 1) % N_SEG
            o0, o1 = outer_rings[0][s], outer_rings[0][s2]
            ctr = (np.array(verts[po]) + np.array(verts[o0]) + np.array(verts[o1])) / 3.0
            sl = IDX_EGG_SPOT if is_spot(ctr[0], ctr[1], ctr[2]) else IDX_EGG_CREAM
            add_face([po, o1, o0], sl, flip=flip_out)
            add_face([pi, inner_rings[0][s], inner_rings[0][s2]], IDX_EGG_INNER, flip=flip_out)

        # Shell bands (outer + inner)
        for ri in range(n_rings - 1):
            for s in range(N_SEG):
                s2 = (s + 1) % N_SEG
                oa, ob = outer_rings[ri][s], outer_rings[ri][s2]
                oc, od = outer_rings[ri + 1][s2], outer_rings[ri + 1][s]
                ctr = (np.array(verts[oa]) + np.array(verts[ob]) + np.array(verts[oc]) + np.array(verts[od])) * 0.25
                sl = IDX_EGG_SPOT if is_spot(ctr[0], ctr[1], ctr[2]) else IDX_EGG_CREAM
                add_face([oa, ob, oc, od], sl, flip=flip_out)

                ia, ib = inner_rings[ri][s], inner_rings[ri][s2]
                ic, id_ = inner_rings[ri + 1][s2], inner_rings[ri + 1][s]
                add_face([ia, ib, ic, id_], IDX_EGG_INNER, flip=flip_in)

        # Jagged crack rim bevel connecting outer_rings[-1] to inner_rings[-1]!
        ro_rim = outer_rings[-1]
        ri_rim = inner_rings[-1]
        for s in range(N_SEG):
            s2 = (s + 1) % N_SEG
            add_face([ro_rim[s], ro_rim[s2], ri_rim[s2], ri_rim[s]], IDX_EGG_RIM, flip=flip_out)

        return np.array(verts, dtype=np.float32), faces, slots

    V_bot, F_bot, S_bot = build_half(is_top=False)
    V_top, F_top, S_top = build_half(is_top=True)

    # Rear hinge pivot for TopLid: at back (-Z) along the crack rim!
    r_hinge, y_hinge = egg_radius_y(SPLIT_T_BASE + ZIG_AMP, inner=False)
    piv_hinge = np.array([0.0, y_hinge, -r_hinge * 0.94], dtype=np.float32)

    write_palette_obj(os.path.join(out_dir, "Part_EggBottom.obj"), V_bot, F_bot, S_bot, pivot=(0, 0, 0), crease_deg=38.0)
    write_palette_obj(os.path.join(out_dir, "Part_EggTopLid.obj"), V_top, F_top, S_top, pivot=piv_hinge, crease_deg=38.0)

    manifest = {
        "prop": "PinkAxolotl_HatchEgg",
        "closed_height_meters": round(H_EGG, 4),
        "radius_meters": round(R_MAX, 4),
        "pivots_unity_lh": {
            "EggTopLid": to_unity_lh(piv_hinge),
            "BabyNestInside": [0.0, 0.085, 0.03],
        },
        "parts": {
            "EggBottom": {"file": "Part_EggBottom.obj", "verts": len(V_bot), "tris": sum(len(f) - 2 for f in F_bot)},
            "EggTopLid": {"file": "Part_EggTopLid.obj", "verts": len(V_top), "tris": sum(len(f) - 2 for f in F_top)},
        },
    }
    with open(os.path.join(out_dir, "egg_manifest.json"), "w", encoding="utf-8") as mf:
        json.dump(manifest, mf, indent=2)

    print(
        f"EGG_OK -> {out_dir}\n"
        f"  Closed H={H_EGG:.3f}m R={R_MAX:.3f}m | Hinge LH={manifest['pivots_unity_lh']['EggTopLid']}\n"
        f"  Tris: Bottom={manifest['parts']['EggBottom']['tris']} TopLid={manifest['parts']['EggTopLid']['tris']}"
    )
    return manifest


def main():
    base = r"d:\Unity_ProjectGame\Chu2uDungeon\UnityProject\Assets\_Project\Art\Models\Characters\PinkAxolotl"
    parser = argparse.ArgumentParser()
    parser.add_argument("--root", default=base)
    args = parser.parse_args()

    raw = os.path.join(args.root, "RawBaseline")
    process_adult(
        os.path.join(raw, "Mesh_PinkAxolotl_Adult_RawTripo.obj"),
        os.path.join(raw, "Tex_PinkAxolotl_Adult_RawTripo.jpg"),
        os.path.join(args.root, "Adult"),
        target_crown_height=0.64,
    )
    process_baby(
        os.path.join(raw, "Mesh_PinkAxolotl_Baby_RawTripo.obj"),
        os.path.join(raw, "Tex_PinkAxolotl_Baby_RawTripo.jpg"),
        os.path.join(args.root, "Baby"),
        target_total_height=0.445,
    )
    build_hatching_egg(os.path.join(args.root, "Egg"))


if __name__ == "__main__":
    main()
