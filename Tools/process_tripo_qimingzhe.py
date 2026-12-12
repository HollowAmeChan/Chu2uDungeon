#!/usr/bin/env python3
r"""
Tripo Smart Mesh P2 -> Articulated Comedy Black-Cat-Ball Mascot Pipeline
for Qimingzhe (契命者 · 25期命依 Mei 粉丝 · 极简搞笑呆萌黑猫球).

Strictly follows Chu2uDungeon Monster SOP v2.0 & Pixel Rendering Architecture v1.2:
  - Anti-coal warm charcoal-violet palette RGB(74, 72, 86) + _InternalOutlineMask = 0.25 (SoftChromaticActor)!
  - Core Shared Base (height = 0.56m to ear tips):
      * Part_Body.obj        : Seamless chubby mochi cat ball (C00) + cute pink-lined cat ears (C07, C08)
                               + crisp 3D white-rimmed pale-lavender 4-petal chest flower (C02) & pink center cross (C06)
                               (ALL 19 baked facial feature islands cleanly removed for 4 curated comedy expressions!)
      * Part_Tail.obj        : Independent big fluffy curved black cat tail (C03), pivoted at socket w/ overlap for
                               12 FPS TailWhipWag & PixelSpringBone inertia!
      * Part_FacePlate.obj   : Smooth conformal front face patch (+10mm outward, exact 1.62:1 UV aspect) mapped to 4x1 atlas
      * Part_EmotionFX.obj   : Upright billboard quad above crown for 6-frame 12 FPS ComedyFX strip
  - Official Comedy Variant Props (100% watertight, audited inconsistent_halfedges == 0 & signed_vol > 0):
      * Part_PixelShades.obj : 3D chunky stepped 8-bit voxel "Deal With It" sunglasses w/ raised white pixel glints
                               (PF_Mascot_Qimingzhe_Shades.prefab + Sandbox toggle!)
      * Part_WitchHat.obj    : Jauntily tilted chunky Halloween witch hat w/ exact rotated brim_up normal winding
                               + plump purple ribbon bow + sculpted orange Halloween pumpkin buckle w/ green stem!
                               (Pays homage to 384e699f...png bottom-right easter egg on 1.55x MegaBoss!)
      * Part_WitchHatTip.obj : Overlapping crooked witch hat pointed tip for 12 FPS PixelSpringBone wobble!
"""

import argparse
import json
import math
import os
import subprocess
import tempfile
from collections import defaultdict, deque
import numpy as np

# 16-Color Palette Slot Indices (shared 1:1 with Tools/generate_qimingzhe_assets.py)
IDX_BODY_MAIN       = 0
IDX_BODY_SHADE      = 1
IDX_BODY_LIGHT      = 2
IDX_EAR_PINK        = 3
IDX_EAR_PINK_DEEP   = 4
IDX_FLOWER_WHITE    = 5
IDX_FLOWER_LAVENDER = 6
IDX_FLOWER_CENTER   = 7
IDX_SHADES_BLACK    = 8
IDX_SHADES_WHITE    = 9
IDX_HAT_DARK        = 10
IDX_HAT_SHADE       = 11
IDX_BOW_PURPLE      = 12
IDX_BOW_PURPLE_HI   = 13
IDX_PUMPKIN_ORANGE  = 14
IDX_PUMPKIN_STEM    = 15

FACE_ASPECT_X = 1.62


def load_rgb_image(path):
    try:
        from PIL import Image
        return np.array(Image.open(path).convert("RGB"))
    except Exception:
        pass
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


def audit_closed_mesh(name, V, faces):
    """SOP v2.0 mandatory manifold & positive signed volume check (prevents Xiaobotu tilted-brim bug!)."""
    V_arr = np.asarray(V, dtype=np.float64)
    directed = defaultdict(int)
    undirected = defaultdict(int)
    vol6 = 0.0
    for fa in faces:
        n = len(fa)
        for k in range(n):
            a, b = fa[k], fa[(k + 1) % n]
            directed[(a, b)] += 1
            undirected[(min(a, b), max(a, b))] += 1
        p0 = V_arr[fa[0]]
        for k in range(1, n - 1):
            p1, p2 = V_arr[fa[k]], V_arr[fa[k + 1]]
            vol6 += float(np.dot(p0, np.cross(p1, p2)))
    inconsistent = sum(1 for (a, b), cnt in directed.items() if cnt != 1 or directed.get((b, a), 0) != 1)
    open_edges = sum(1 for cnt in undirected.values() if cnt != 2)
    vol = vol6 / 6.0
    print(f"  [AUDIT {name}] verts={len(V_arr)} faces={len(faces)} inconsistent_halfedges={inconsistent} open_edges={open_edges} signed_vol={vol:.6f}")
    assert inconsistent == 0 and open_edges == 0 and vol > 0.0, f"Mesh {name} failed manifold/volume audit!"


def extract_submesh(V, faces, face_slots, face_indices):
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
    return np.array(sub_v, dtype=np.float32), sub_f, sub_s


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
                            blend = reg.get("blend", 0.78)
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
        f.write(f"# Chu2uDungeon Qimingzhe Part: {os.path.basename(out_path)}\n")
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
        f.write(f"# Chu2uDungeon Qimingzhe UV Part: {os.path.basename(out_path)}\n")
        for x, y, z in V_arr:
            f.write(f"v {x:.6f} {y:.6f} {z:.6f}\n")
        for u, v in uvs:
            f.write(f"vt {u:.6f} {v:.6f}\n")
        for nx, ny, nz in vn:
            f.write(f"vn {nx:.6f} {ny:.6f} {nz:.6f}\n")
        for fa in faces:
            toks = [f"{vi+1}/{vi+1}/{vi+1}" for vi in fa]
            f.write("f " + " ".join(toks) + "\n")


def build_conformal_faceplate(front_pts, half_w, y_bot, y_top, offset_z, nx=12, ny=8):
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
            edge_lift = 0.0032 * ((abs(uf - 0.5) * 2.0) ** 2 + (abs(vf - 0.5) * 2.0) ** 2)
            mp_v.append([x, y, z_surf + offset_z + edge_lift])
            mp_uv.append([uf, vf])
    mp_faces = []
    for j in range(ny):
        for i in range(nx):
            a = j * (nx + 1) + i
            mp_faces.append([a, a + 1, a + (nx + 1) + 1, a + (nx + 1)])
    return np.array(mp_v, dtype=np.float32), mp_faces, np.array(mp_uv, dtype=np.float32)


# --- Procedural Watertight Low-Poly Props (3D Voxel Pixel Shades & Halloween Witch Hat!) ---

def append_box(V, faces, slots, x0, x1, y0, y1, z0, z1, slot):
    """Appends a clean outward-oriented watertight axis-aligned box."""
    b = len(V)
    pts = [
        [x0, y0, z0], [x1, y0, z0], [x1, y1, z0], [x0, y1, z0],
        [x0, y0, z1], [x1, y0, z1], [x1, y1, z1], [x0, y1, z1],
    ]
    V.extend(pts)
    quads = [
        [b + 4, b + 5, b + 6, b + 7],  # +Z front
        [b + 1, b + 0, b + 3, b + 2],  # -Z back
        [b + 0, b + 4, b + 7, b + 3],  # -X right
        [b + 5, b + 1, b + 2, b + 6],  # +X left
        [b + 3, b + 7, b + 6, b + 2],  # +Y top
        [b + 0, b + 1, b + 5, b + 4],  # -Y bottom
    ]
    for q in quads:
        faces.append(q)
        slots.append(slot)


def append_ellipsoid(V, faces, slots, center, radii, slot, n_lat=8, n_lon=12, rib_amp=0.0, rib_freq=0):
    cx, cy, cz = center
    rx, ry, rz = radii
    top_idx = len(V)
    V.append([cx, cy + ry, cz])
    ring_idx = []
    for j in range(1, n_lat):
        phi = math.pi * j / float(n_lat)
        sp, cp = math.sin(phi), math.cos(phi)
        row = []
        for i in range(n_lon):
            th = 2.0 * math.pi * i / float(n_lon)
            rib = 1.0 + rib_amp * abs(math.cos(0.5 * rib_freq * th)) if rib_freq > 0 else 1.0
            row.append(len(V))
            V.append([cx + rx * rib * sp * math.cos(th), cy + ry * cp, cz + rz * rib * sp * math.sin(th)])
        ring_idx.append(row)
    bot_idx = len(V)
    V.append([cx, cy - ry, cz])

    c_arr = np.array(center, dtype=np.float32)

    def add_f(fidx):
        p0, p1, p2 = np.array(V[fidx[0]]), np.array(V[fidx[1]]), np.array(V[fidx[2]])
        fn = np.cross(p1 - p0, p2 - p0)
        fc = np.mean([V[k] for k in fidx], axis=0) - c_arr
        faces.append(fidx if float(np.dot(fn, fc)) >= 0.0 else list(reversed(fidx)))
        slots.append(slot)

    for i in range(n_lon):
        i2 = (i + 1) % n_lon
        add_f([top_idx, ring_idx[0][i2], ring_idx[0][i]])
    for j in range(len(ring_idx) - 1):
        for i in range(n_lon):
            i2 = (i + 1) % n_lon
            add_f([ring_idx[j][i], ring_idx[j][i2], ring_idx[j + 1][i2], ring_idx[j + 1][i]])
    for i in range(n_lon):
        i2 = (i + 1) % n_lon
        add_f([bot_idx, ring_idx[-1][i], ring_idx[-1][i2]])


def make_ellipse_ring(center, rx, rz, n_seg=18, tilt_x_rad=0.0, tilt_z_rad=0.0, wave_fn=None):
    cx, cy, cz = center
    c_tx, s_tx = math.cos(tilt_x_rad), math.sin(tilt_x_rad)
    c_tz, s_tz = math.cos(tilt_z_rad), math.sin(tilt_z_rad)
    pts = []
    for i in range(n_seg):
        th = (2.0 * math.pi * i) / float(n_seg)
        lx = rx * math.cos(th)
        lz = rz * math.sin(th)
        ly = wave_fn(th) if wave_fn is not None else 0.0
        y1 = ly * c_tx - lz * s_tx
        z1 = ly * s_tx + lz * c_tx
        x2 = lx * c_tz - y1 * s_tz
        y2 = lx * s_tz + y1 * c_tz
        pts.append([cx + x2, cy + y2, cz + z1])
    return pts


def append_closed_tube(V, faces, slots, rings, ring_slots, cap_bottom_slot=None, cap_top_slot=None):
    n_rings = len(rings)
    n_seg = len(rings[0])
    ring_idx = []
    for r in rings:
        row = []
        for p in r:
            row.append(len(V))
            V.append([float(p[0]), float(p[1]), float(p[2])])
        ring_idx.append(row)

    for j in range(n_rings - 1):
        sl = ring_slots[j]
        ctr = np.mean([V[k] for k in ring_idx[j]], axis=0)
        for i in range(n_seg):
            i2 = (i + 1) % n_seg
            a, b = ring_idx[j][i], ring_idx[j][i2]
            c, d = ring_idx[j + 1][i2], ring_idx[j + 1][i]
            p0, p1, p2 = np.array(V[a]), np.array(V[b]), np.array(V[d])
            fn = np.cross(p1 - p0, p2 - p0)
            rad = ((p0 + p1 + p2) / 3.0) - ctr
            faces.append([a, b, c, d] if float(np.dot(fn, rad)) >= 0.0 else [a, d, c, b])
            slots.append(sl)

    if cap_bottom_slot is not None:
        ctr_b = np.mean([V[k] for k in ring_idx[0]], axis=0)
        cb = len(V)
        V.append(ctr_b.tolist())
        t_dir = np.mean([V[k] for k in ring_idx[1]], axis=0) - ctr_b
        for i in range(n_seg):
            i2 = (i + 1) % n_seg
            a, b = ring_idx[0][i], ring_idx[0][i2]
            fn = np.cross(np.array(V[a]) - ctr_b, np.array(V[b]) - ctr_b)
            faces.append([cb, a, b] if float(np.dot(fn, -t_dir)) >= 0.0 else [cb, b, a])
            slots.append(cap_bottom_slot)

    if cap_top_slot is not None:
        ctr_t = np.mean([V[k] for k in ring_idx[-1]], axis=0)
        ct = len(V)
        V.append(ctr_t.tolist())
        t_dir = ctr_t - np.mean([V[k] for k in ring_idx[-2]], axis=0)
        for i in range(n_seg):
            i2 = (i + 1) % n_seg
            a, b = ring_idx[-1][i], ring_idx[-1][i2]
            fn = np.cross(np.array(V[a]) - ctr_t, np.array(V[b]) - ctr_t)
            faces.append([ct, a, b] if float(np.dot(fn, t_dir)) >= 0.0 else [ct, b, a])
            slots.append(cap_top_slot)


def build_pixel_shades_3d(eye_y, front_z):
    """
    Sculpts 3D chunky 8-bit voxel "Deal With It" pixel sunglasses (ref 7862b405...png!):
      - Thick >= 2.2cm solid voxel bars so every pixel step reads RAZOR CRISP at 53 px/m!
      - Stepped black bridge, twin stepped blocky lenses, side temple arms hugging cheeks,
        and raised pure-white 3-pixel diagonal glint cubes on both lenses!
    """
    V, faces, slots = [], [], []
    z_back = front_z - 0.008
    z_front = front_z + 0.022
    z_glint_back = z_front - 0.004
    z_glint_front = z_front + 0.008

    # 1. Top brow bar spanning across both eyes (+Z proud front)
    append_box(V, faces, slots, -0.228, 0.228, eye_y + 0.024, eye_y + 0.052, z_back, z_front, IDX_SHADES_BLACK)

    # 2. Left & Right stepped blocky pixel lenses!
    for sx in (-1.0, +1.0):
        x_in = 0.036
        x_out = 0.200
        def xr(a, b):
            return (min(sx * a, sx * b), max(sx * a, sx * b))
        # Upper lens slab
        xa, xb = xr(x_in, x_out)
        append_box(V, faces, slots, xa, xb, eye_y - 0.024, eye_y + 0.028, z_back, z_front, IDX_SHADES_BLACK)
        # Middle stepped tier
        xa, xb = xr(x_in + 0.018, x_out - 0.018)
        append_box(V, faces, slots, xa, xb, eye_y - 0.046, eye_y - 0.020, z_back, z_front, IDX_SHADES_BLACK)
        # Bottom narrow stepped tier
        xa, xb = xr(x_in + 0.036, x_out - 0.036)
        append_box(V, faces, slots, xa, xb, eye_y - 0.062, eye_y - 0.042, z_back, z_front, IDX_SHADES_BLACK)

        # Side temple arms extending backward along cheeks
        tx0, tx1 = xr(0.208, 0.236)
        append_box(V, faces, slots, tx0, tx1, eye_y + 0.020, eye_y + 0.048, front_z - 0.145, z_front - 0.004, IDX_SHADES_BLACK)

    # 3. Crisp 8-bit WHITE diagonal pixel glint blocks on BOTH lenses (viewer-left side of each lens!)
    # Note: In RH OBJ, viewer-left is -X_obj, viewer-right is +X_obj!
    for lens_cx in (-0.118, +0.118):
        # 3 crisp diagonal pixel steps + upper side sparkle pixel (matches 7862b405!)
        px = 0.020
        py = 0.018
        gx0 = lens_cx - 0.050
        gy0 = eye_y + 0.004
        append_box(V, faces, slots, gx0,          gx0 + px,     gy0,          gy0 + py,     z_glint_back, z_glint_front, IDX_SHADES_WHITE)
        append_box(V, faces, slots, gx0 + px,     gx0 + 2 * px, gy0 - py,     gy0,          z_glint_back, z_glint_front, IDX_SHADES_WHITE)
        append_box(V, faces, slots, gx0 + 2 * px, gx0 + 3 * px, gy0 - 2 * py, gy0 - py,     z_glint_back, z_glint_front, IDX_SHADES_WHITE)
        append_box(V, faces, slots, gx0 + 1.4*px, gx0 + 2.4*px, gy0 + 0.2*py, gy0 + 1.1*py, z_glint_back, z_glint_front, IDX_SHADES_WHITE)

    audit_closed_mesh("Qimingzhe_PixelShades", V, faces)
    return np.array(V, dtype=np.float32), faces, slots


def build_halloween_witch_hat(crown_y):
    """
    Sculpts 1.55x Qimingzhe_MegaBoss's iconic chunky Halloween Mini Witch Hat
    (paying homage to 384e699f...png bottom-right easter egg!):
      - Jauntily tilted chunky charcoal-black brim (>= 2.4cm thick) with EXACT rotated brim_up normal orientation!
      - Snug conical crown + bold purple Halloween ribbon bow (twin fluffy bow loops + knot)
      - Chunky sculpted orange Halloween pumpkin buckle (8-ribbed plump pumpkin + green stem!) centered on the bow!
      - Part_WitchHatTip.obj: overlapping crooked pointed tip for 12 FPS PixelSpringBone!
    """
    n_seg = 18
    brim_y = crown_y + 0.016
    hat_cx = 0.042  # cocked playfully toward character's left (viewer-right) just like 384e699f!
    hat_cz = -0.014

    brim_tilt_x = math.radians(-10.0)  # subtle backward lift so overhead 34 deg camera NEVER clips eyes!
    brim_tilt_z = math.radians(-11.0)  # jaunty sideways tilt!

    def brim_wave(th):
        return 0.008 * math.cos(2.0 * th) + 0.010 * math.sin(th)

    brim_thick = 0.024
    r_in_x,  r_in_z  = 0.088, 0.086
    r_mid_x, r_mid_z = 0.164, 0.156
    r_out_x, r_out_z = 0.236, 0.216

    wv, wf, ws = [], [], []
    ring_ti = make_ellipse_ring((hat_cx, brim_y + 0.012, hat_cz), r_in_x,  r_in_z,  n_seg, brim_tilt_x, brim_tilt_z)
    ring_tm = make_ellipse_ring((hat_cx, brim_y + 0.004, hat_cz), r_mid_x, r_mid_z, n_seg, brim_tilt_x, brim_tilt_z, lambda th: 0.5 * brim_wave(th))
    ring_to = make_ellipse_ring((hat_cx, brim_y - 0.010, hat_cz), r_out_x, r_out_z, n_seg, brim_tilt_x, brim_tilt_z, brim_wave)
    ring_bo = make_ellipse_ring((hat_cx, brim_y - 0.010 - brim_thick, hat_cz), r_out_x * 0.99, r_out_z * 0.99, n_seg, brim_tilt_x, brim_tilt_z, brim_wave)
    ring_bm = make_ellipse_ring((hat_cx, brim_y + 0.004 - brim_thick, hat_cz), r_mid_x, r_mid_z, n_seg, brim_tilt_x, brim_tilt_z, lambda th: 0.5 * brim_wave(th))
    ring_bi = make_ellipse_ring((hat_cx, brim_y + 0.012 - brim_thick, hat_cz), r_in_x,  r_in_z,  n_seg, brim_tilt_x, brim_tilt_z)

    brim_rings = [ring_ti, ring_tm, ring_to, ring_bo, ring_bm, ring_bi]
    brim_idx = []
    for r in brim_rings:
        row = []
        for p in r:
            row.append(len(wv))
            wv.append(p)
        brim_idx.append(row)

    # Exact rotated brim_up vector (SOP v2.0 Xiaobotu da15168 iron law!)
    up_y1 = math.cos(brim_tilt_x)
    up_z1 = math.sin(brim_tilt_x)
    brim_up = np.array([-up_y1 * math.sin(brim_tilt_z), up_y1 * math.cos(brim_tilt_z), up_z1], dtype=np.float32)
    brim_ctr = np.array([hat_cx, brim_y - 0.5 * brim_thick, hat_cz], dtype=np.float32)
    ring_pair_slots = [IDX_HAT_DARK, IDX_HAT_DARK, IDX_HAT_SHADE, IDX_HAT_SHADE, IDX_HAT_SHADE, IDX_HAT_SHADE]

    for k in range(len(brim_rings)):
        k2 = (k + 1) % len(brim_rings)
        sl = ring_pair_slots[k]
        for i in range(n_seg):
            i2 = (i + 1) % n_seg
            a, b, c, d = brim_idx[k][i], brim_idx[k][i2], brim_idx[k2][i2], brim_idx[k2][i]
            p0, p1, p2, p3 = np.array(wv[a]), np.array(wv[b]), np.array(wv[c]), np.array(wv[d])
            fn = np.cross(p1 - p0, p3 - p0)
            fc = 0.25 * (p0 + p1 + p2 + p3)
            rad_xz = fc - brim_ctr
            rad_xz -= brim_up * float(np.dot(rad_xz, brim_up))
            if k in (0, 1):
                expected = brim_up
            elif k == 2:
                expected = rad_xz
            elif k in (3, 4):
                expected = -brim_up
            else:
                expected = -rad_xz
            wf.append([a, b, c, d] if float(np.dot(fn, expected)) >= 0.0 else [a, d, c, b])
            ws.append(sl)

    # Lower conical crown + purple hatband
    c0_y = brim_y - 0.008
    cone_rings = [
        make_ellipse_ring((hat_cx + 0.000, c0_y,         hat_cz + 0.004), 0.132, 0.128, n_seg, brim_tilt_x, brim_tilt_z),
        make_ellipse_ring((hat_cx + 0.006, c0_y + 0.036, hat_cz + 0.001), 0.134, 0.130, n_seg, brim_tilt_x, brim_tilt_z),
        make_ellipse_ring((hat_cx + 0.015, c0_y + 0.072, hat_cz - 0.004), 0.110, 0.106, n_seg, brim_tilt_x, brim_tilt_z * 1.25),
        make_ellipse_ring((hat_cx + 0.028, c0_y + 0.128, hat_cz - 0.014), 0.078, 0.075, n_seg, brim_tilt_x, brim_tilt_z * 1.55),
        make_ellipse_ring((hat_cx + 0.044, c0_y + 0.172, hat_cz - 0.024), 0.052, 0.050, n_seg, brim_tilt_x, brim_tilt_z * 1.85),
    ]
    append_closed_tube(
        wv, wf, ws, cone_rings,
        ring_slots=[IDX_BOW_PURPLE, IDX_HAT_DARK, IDX_HAT_DARK, IDX_HAT_DARK],
        cap_bottom_slot=IDX_HAT_SHADE, cap_top_slot=IDX_HAT_DARK
    )

    # Plump Purple Halloween Ribbon Bow + Sculpted Orange Pumpkin Buckle centered on front hatband!
    bow_cx = hat_cx - 0.008
    bow_cy = c0_y + 0.036
    bow_cz = hat_cz + 0.132
    # Left & Right plump purple bow wings (matching 384e699f!)
    append_ellipsoid(wv, wf, ws, (bow_cx - 0.068, bow_cy + 0.008, bow_cz - 0.008), (0.056, 0.040, 0.026), IDX_BOW_PURPLE, n_lat=7, n_lon=10)
    append_ellipsoid(wv, wf, ws, (bow_cx + 0.068, bow_cy - 0.004, bow_cz - 0.008), (0.056, 0.040, 0.026), IDX_BOW_PURPLE, n_lat=7, n_lon=10)
    # Upper bow accent pleats
    append_ellipsoid(wv, wf, ws, (bow_cx - 0.064, bow_cy + 0.022, bow_cz + 0.002), (0.038, 0.018, 0.018), IDX_BOW_PURPLE_HI, n_lat=5, n_lon=8)
    append_ellipsoid(wv, wf, ws, (bow_cx + 0.064, bow_cy + 0.010, bow_cz + 0.002), (0.038, 0.018, 0.018), IDX_BOW_PURPLE_HI, n_lat=5, n_lon=8)

    # Sculpted 8-ribbed Orange Halloween Pumpkin Buckle centered proudly on bow knot!
    p_ctr = (bow_cx, bow_cy + 0.004, bow_cz + 0.016)
    append_ellipsoid(wv, wf, ws, p_ctr, (0.042, 0.034, 0.028), IDX_PUMPKIN_ORANGE, n_lat=8, n_lon=16, rib_amp=0.14, rib_freq=8)
    # Cute green pumpkin stem perched on top!
    append_ellipsoid(wv, wf, ws, (p_ctr[0], p_ctr[1] + 0.036, p_ctr[2]), (0.011, 0.018, 0.011), IDX_PUMPKIN_STEM, n_lat=5, n_lon=8)

    audit_closed_mesh("Qimingzhe_WitchHat", wv, wf)

    # Crooked pointed witch hat tip (Part_WitchHatTip.obj -> 12 FPS PixelSpringBone!)
    piv_tip = np.array([hat_cx + 0.038, c0_y + 0.158, hat_cz - 0.020], dtype=np.float32)
    tv, tf, ts = [], [], []
    tip_rings = [
        make_ellipse_ring((hat_cx + 0.036, c0_y + 0.150, hat_cz - 0.018), 0.058, 0.056, n_seg, brim_tilt_x, math.radians(-22.0)),
        make_ellipse_ring((hat_cx + 0.068, c0_y + 0.210, hat_cz - 0.036), 0.036, 0.035, n_seg, brim_tilt_x, math.radians(-38.0)),
        make_ellipse_ring((hat_cx + 0.114, c0_y + 0.252, hat_cz - 0.056), 0.016, 0.016, n_seg, brim_tilt_x, math.radians(-52.0)),
        make_ellipse_ring((hat_cx + 0.150, c0_y + 0.268, hat_cz - 0.068), 0.005, 0.005, n_seg, brim_tilt_x, math.radians(-60.0)),
    ]
    append_closed_tube(
        tv, tf, ts, tip_rings,
        ring_slots=[IDX_HAT_DARK, IDX_HAT_DARK, IDX_HAT_DARK],
        cap_bottom_slot=IDX_HAT_SHADE, cap_top_slot=IDX_HAT_DARK
    )
    audit_closed_mesh("Qimingzhe_WitchHatTip", tv, tf)

    hat_pivot = np.array([hat_cx, brim_y - 0.010, hat_cz], dtype=np.float32)
    tip_end = np.array([hat_cx + 0.150, c0_y + 0.268, hat_cz - 0.068], dtype=np.float32)
    return (
        (np.array(wv, dtype=np.float32), wf, ws, hat_pivot),
        (np.array(tv, dtype=np.float32), tf, ts, piv_tip, tip_end - piv_tip),
    )


def to_unity_lh(p):
    return [round(-float(p[0]), 5), round(float(p[1]), 5), round(float(p[2]), 5)]


def process_qimingzhe(raw_obj, raw_tex, out_dir, target_ear_height=0.56):
    os.makedirs(out_dir, exist_ok=True)
    V_raw, UV, faces, face_uvs = load_obj(raw_obj)
    tex = load_rgb_image(raw_tex)
    th, tw, _ = tex.shape

    # Raw Tripo (+X forward, +Y up, -Z char-left) -> RH OBJ (+Z forward, +Y up, +X char-left)
    ymin_raw = float(V_raw[:, 1].min())
    ymax_raw = float(V_raw[:, 1].max())
    scale = target_ear_height / max(1e-5, ymax_raw - ymin_raw)

    V = np.empty_like(V_raw, dtype=np.float32)
    V[:, 0] = -V_raw[:, 2] * scale
    V[:, 1] = (V_raw[:, 1] - ymin_raw) * scale
    V[:, 2] =  V_raw[:, 0] * scale

    comps, v2c = find_connected_components(len(V), faces)
    c_faces = defaultdict(list)
    for fi, fa in enumerate(faces):
        c_faces[v2c[fa[0]]].append(fi)

    # Center X & Z strictly on C00 (main round cat body, NOT biased by big right tail C03!)
    c0_pts = V[comps[0]]
    x_mid = 0.5 * (float(c0_pts[:, 0].min()) + float(c0_pts[:, 0].max()))
    z_mid = 0.5 * (float(c0_pts[:, 2].min()) + float(c0_pts[:, 2].max()))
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

    # Classify all 25 components semantically!
    comp_role = {}
    for cid, vs in enumerate(comps):
        pts = V[vs]
        ymn = float(pts[:, 1].min()) / target_ear_height
        ymx = float(pts[:, 1].max()) / target_ear_height
        xm  = float(pts[:, 0].mean())
        zm  = float(pts[:, 2].mean())
        med = np.median(face_rgb[c_faces[cid]], axis=0)
        r, g, b = float(med[0]), float(med[1]), float(med[2])

        if cid == 0:
            comp_role[cid] = "MainBody"
        elif ymx > 0.92 and len(vs) > 60:
            comp_role[cid] = "EarL" if xm > 0.0 else "EarR"
        elif xm > 0.24 and len(vs) > 80:
            comp_role[cid] = "Tail"
        elif zm > 0.25 and ymx < 0.42 and (b > 180 or r > 175):
            # Chest 4-petal lavender flower (C02) & pink center cross (C06)
            span_y = ymx - ymn
            comp_role[cid] = "FlowerCenter" if span_y < 0.12 else "FlowerPetals"
        else:
            comp_role[cid] = "BakedFaceDrop"

    print("Classified Qimingzhe components:")
    for cid, role in comp_role.items():
        if role != "BakedFaceDrop":
            print(f"  C{cid:02d} -> {role:14s} (verts={len(comps[cid]):3d}, faces={len(c_faces[cid]):3d})")
    print(f"  Dropped baked face islands: {sum(1 for r in comp_role.values() if r == 'BakedFaceDrop')}")

    # Compute normals & assign 16-color palette slots cleanly!
    fns = compute_face_normals(V, faces)
    body_faces, tail_faces = [], []
    face_slots = [IDX_BODY_MAIN] * len(faces)

    # Find flower bounding center so outer rim faces get crisp WHITE border!
    flw_cids = [cid for cid, r in comp_role.items() if r == "FlowerPetals"]
    flw_pts = np.vstack([V[comps[c]] for c in flw_cids]) if flw_cids else np.zeros((1, 3))
    flw_zmax = float(flw_pts[:, 2].max())

    for fi, fa in enumerate(faces):
        role = comp_role[v2c[fa[0]]]
        fc = face_ctr[fi]
        fn = fns[fi]
        r, g, b = face_rgb[fi]

        if role == "BakedFaceDrop":
            continue
        elif role == "Tail":
            tail_faces.append(fi)
            face_slots[fi] = IDX_BODY_LIGHT if (fc[1] > 0.34 and fn[1] > 0.2) else (IDX_BODY_SHADE if fn[1] < -0.45 else IDX_BODY_MAIN)
        elif role == "MainBody":
            body_faces.append(fi)
            face_slots[fi] = IDX_BODY_SHADE if (fc[1] < 0.025 or fn[1] < -0.65) else IDX_BODY_MAIN
        elif role in ("EarL", "EarR"):
            body_faces.append(fi)
            is_pink = (r - b > 18.0 and r > 110.0) or (r - g > 22.0 and r > 115.0)
            if is_pink and fn[2] > 0.15:
                face_slots[fi] = IDX_EAR_PINK_DEEP if fc[1] < 0.44 * target_ear_height else IDX_EAR_PINK
            else:
                face_slots[fi] = IDX_BODY_MAIN
        elif role == "FlowerCenter":
            body_faces.append(fi)
            face_slots[fi] = IDX_FLOWER_CENTER
        elif role == "FlowerPetals":
            body_faces.append(fi)
            # Outer white border of the 4-petal flower: side bevel walls OR white-albedo rim faces!
            is_white_albedo = (r > 218.0 and g > 214.0 and b > 220.0 and (b - r) < 18.0)
            is_rim_bevel = (fn[2] < 0.68) or (fc[2] < flw_zmax - 0.011)
            face_slots[fi] = IDX_FLOWER_WHITE if (is_white_albedo or is_rim_bevel) else IDX_FLOWER_LAVENDER

    Vb, Fb, Sb = extract_submesh(V, faces, face_slots, body_faces)
    Vt, Ft, St = extract_submesh(V, faces, face_slots, tail_faces)

    # Nudge tail slightly inward (-1.4cm along X) so socket embeds solidly in cat body during 12 FPS TailWhipWag!
    Vt[:, 0] -= 0.014

    c0_pts = V[comps[0]]
    body_ctr = 0.5 * (c0_pts.min(axis=0) + c0_pts.max(axis=0))
    body_w = float(c0_pts[:, 0].max() - c0_pts[:, 0].min())
    body_h = float(c0_pts[:, 1].max() - c0_pts[:, 1].min())
    body_d = float(c0_pts[:, 2].max() - c0_pts[:, 2].min())
    crown_y = float(c0_pts[:, 1].max())

    # Tail pivot sits at lower inner socket on character-left (+X_obj)
    tail_low = Vt[Vt[:, 1] < float(Vt[:, 1].min()) + 0.09]
    piv_tail = np.array([
        float(tail_low[:, 0].min()) + 0.018,
        float(tail_low[:, 1].mean()) + 0.012,
        float(tail_low[:, 2].mean()),
    ], dtype=np.float32)
    tail_tip_local = np.array([
        float(Vt[:, 0].max()) - piv_tail[0],
        float(Vt[:, 1].max()) - piv_tail[1],
        float(Vt[:, 2].mean()) - piv_tail[2],
    ], dtype=np.float32)

    # 1. Write Part_Body.obj (smooth ellipsoidal normals on main mochi body; crisp 44 deg on ears & chest flower!)
    body_ellipsoid = [{
        "mask_fn": lambda p, sl: (sl in (IDX_BODY_MAIN, IDX_BODY_SHADE)) and (p[1] < crown_y - 0.015),
        "center": body_ctr,
        "scale_xyz": np.array([1.0 / max(0.1, body_w * 0.5), 1.0 / max(0.1, body_h * 0.5), 1.0 / max(0.1, body_d * 0.5)], dtype=np.float32),
        "blend": 0.72,
    }]
    write_palette_obj(os.path.join(out_dir, "Part_Body.obj"), Vb, Fb, Sb, pivot=(0, 0, 0), crease_deg=44.0, ellipsoid_regions=body_ellipsoid)

    # 2. Write Part_Tail.obj (pivoted at tail root!)
    write_palette_obj(os.path.join(out_dir, "Part_Tail.obj"), Vt, Ft, St, pivot=piv_tail, crease_deg=54.0)

    # 3. Build Conformal FacePlate hugging front cheek CLEANLY ABOVE the 3D chest 4-petal flower!
    flw_top_y = float(flw_pts[:, 1].max()) if len(flw_pts) > 1 else 0.215
    front_body = c0_pts[c0_pts[:, 2] > float(body_ctr[2]) + 0.06]
    # Raised slightly (+1.5cm) so 34 deg overhead camera sees huge hilarious eyes & mouth clearly above the flower!
    fp_y_bot = max(flw_top_y - 0.010, 0.205)
    fp_y_top = min(crown_y - 0.020, 0.455)
    fp_h = fp_y_top - fp_y_bot
    fp_half_w = 0.5 * fp_h * FACE_ASPECT_X
    fp_v, fp_f, fp_uv = build_conformal_faceplate(front_body, fp_half_w, fp_y_bot, fp_y_top, offset_z=0.0115)
    write_uv_obj(
        os.path.join(out_dir, "Part_FacePlate.obj"), fp_v, fp_f, fp_uv,
        pivot=(0, 0, 0),
        outward_sphere={"center": body_ctr, "scale_xyz": [1.0, 1.0, 1.0]}
    )

    # 4. Build 3D Voxel Pixel Shades (Part_PixelShades.obj) aligned to FacePlate eye center!
    eye_center_y = fp_y_bot + fp_h * (1.0 - 114.0 / 256.0)
    front_z_eye = float(np.percentile(fp_v[:, 2], 82))
    sh_v, sh_f, sh_s = build_pixel_shades_3d(eye_center_y, front_z_eye)
    write_palette_obj(os.path.join(out_dir, "Part_PixelShades.obj"), sh_v, sh_f, sh_s, pivot=(0, 0, 0), crease_deg=25.0)

    # 5. Build Halloween Mini Witch Hat + Spring Tip (Part_WitchHat.obj & Part_WitchHatTip.obj)!
    (hw_v, hw_f, hw_s, piv_hat), (ht_v, ht_f, ht_s, piv_htip, htip_local) = build_halloween_witch_hat(crown_y)
    write_palette_obj(os.path.join(out_dir, "Part_WitchHat.obj"), hw_v, hw_f, hw_s, pivot=piv_hat, crease_deg=38.0)
    write_palette_obj(os.path.join(out_dir, "Part_WitchHatTip.obj"), ht_v, ht_f, ht_s, pivot=piv_htip, crease_deg=40.0)

    # 6. Overhead ComedyFX billboard quad
    fx_half = 0.26
    fx_v = np.array([
        [-fx_half, 0.0,           0.0],
        [ fx_half, 0.0,           0.0],
        [ fx_half, fx_half * 2.0, 0.0],
        [-fx_half, fx_half * 2.0, 0.0],
    ], dtype=np.float32)
    fx_uv = np.array([[0.0, 0.0], [1.0, 0.0], [1.0, 1.0], [0.0, 1.0]], dtype=np.float32)
    write_uv_obj(os.path.join(out_dir, "Part_EmotionFX.obj"), fx_v, [[0, 1, 2, 3]], fx_uv)

    H = float(V[:, 1].max() - V[:, 1].min())
    W_all = float(V[:, 0].max() - V[:, 0].min())
    D = float(c0_pts[:, 2].max() - c0_pts[:, 2].min())

    manifest = {
        "creature": "Qimingzhe",
        "ear_height_meters": round(H, 4),
        "body_width_meters": round(body_w, 4),
        "total_width_with_tail_meters": round(W_all, 4),
        "depth_meters": round(D, 4),
        "pivots_unity_lh": {
            "Tail":         to_unity_lh(piv_tail),
            "TailTipLocal": to_unity_lh(tail_tip_local),
            "WitchHat":     to_unity_lh(piv_hat),
            "WitchHatTip":  to_unity_lh(piv_htip - piv_hat),
            "WitchHatTipLocal": to_unity_lh(htip_local),
            "EmotionFX":    [0.0, round(H + 0.04, 4), 0.0],
        },
        "parts": {
            "Body":        {"file": "Part_Body.obj",        "verts": len(Vb),   "tris": sum(len(f) - 2 for f in Fb)},
            "Tail":        {"file": "Part_Tail.obj",        "verts": len(Vt),   "tris": sum(len(f) - 2 for f in Ft)},
            "PixelShades": {"file": "Part_PixelShades.obj", "verts": len(sh_v), "tris": sum(len(f) - 2 for f in sh_f)},
            "WitchHat":    {"file": "Part_WitchHat.obj",    "verts": len(hw_v), "tris": sum(len(f) - 2 for f in hw_f)},
            "WitchHatTip": {"file": "Part_WitchHatTip.obj", "verts": len(ht_v), "tris": sum(len(f) - 2 for f in ht_f)},
            "FacePlate":   {"file": "Part_FacePlate.obj",   "verts": len(fp_v), "tris": len(fp_f) * 2},
            "EmotionFX":   {"file": "Part_EmotionFX.obj",   "verts": 4,         "tris": 2},
        },
    }
    with open(os.path.join(out_dir, "rig_manifest.json"), "w", encoding="utf-8") as mf:
        json.dump(manifest, mf, indent=2)

    print(f"QIMINGZHE_PROCESSED_OK -> {out_dir}")
    print(f"  Size: W_body={body_w:.3f}m W_all={W_all:.3f}m H_ear={H:.3f}m D={D:.3f}m")
    print(f"  Pivots LH: {manifest['pivots_unity_lh']}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--obj", default=r"d:\Unity_ProjectGame\Chu2uDungeon\UnityProject\Assets\_Project\Art\Models\Characters\Qimingzhe\RawBaseline\Mesh_Qimingzhe_RawTripo.obj")
    parser.add_argument("--tex", default=r"d:\Unity_ProjectGame\Chu2uDungeon\UnityProject\Assets\_Project\Art\Models\Characters\Qimingzhe\RawBaseline\Tex_Qimingzhe_RawTripo.jpg")
    parser.add_argument("--out", default=r"d:\Unity_ProjectGame\Chu2uDungeon\UnityProject\Assets\_Project\Art\Models\Characters\Qimingzhe")
    parser.add_argument("--height", type=float, default=0.56)
    args = parser.parse_args()
    process_qimingzhe(args.obj, args.tex, args.out, args.height)
