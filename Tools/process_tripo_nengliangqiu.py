#!/usr/bin/env python3
r"""
Tripo Smart Mesh P2 -> Articulated Floating Glowing Lightbulb Mascot Pipeline
for Nengliangqiu (能亮球 · 26期能能 Nori 粉丝 · 会飞的发光电灯泡).

Strictly follows Chu2uDungeon Monster SOP v2.0 & Pixel Rendering Architecture v1.2:
  - Main Bulb Body (Part_Body.obj):
      * Tripo C06 (Outer Creamy-White Shell, UV.x = 0.0) + C08 (Inner Warm Golden Glowing Core, UV.x = 1.0)
      * Silky analytical spherical-blended normals for lush multi-layer Fresnel & glass MatCap glow
      * Rendered with Chu2u/NengliangqiuBulb (_InternalOutlineMask = 0.50 LuminousWhiteActor, ZERO black inner ring!)
  - Articulated Short Floating Feet (Part_FootL.obj, Part_FootR.obj):
      * Split cleanly from Tripo C10 (FootL, +X_obj) and C09 (FootR, -X_obj), pivoted at foot tops for 12 FPS air-paddling!
  - Top Curved Blue Antenna Wire & Mini Glowing Bulb (Part_AntennaWire.obj, Part_AntennaBulb.obj):
      * Split cleanly from Tripo C11 (curved blue wire, slightly thickened +3mm so 0 pixel breaks at 53 px/m,
        rendered with PixelToonLit _InternalOutlineMask = 0.25) and C12 (mini glowing golden bulb,
        rendered with Chu2u/NengliangqiuBulb _BulbPartMode = 1, _InternalOutlineMask = 0.50)!
      * Both pivoted cleanly at antenna crown root for 12 FPS PixelSpringBone wobble!
  - Boss Retro Metal Screw Socket Base (Part_BossScrewBase.obj):
      * Watertight faceted vintage spiral lightbulb screw collar for 1.55x MegaBulbBoss variant
        (verified inconsistent_halfedges == 0 & signed_volume > 0), rendered with PixelToonLit _InternalOutlineMask = 0.25!
  - Conformal Curved FacePlate (Part_FacePlate.obj) + Overhead FlashSpark FX Billboard (Part_EmotionFX.obj).
"""

import argparse
import json
import math
import os
from collections import defaultdict, deque
import numpy as np

# 16-Color Accessory Palette Slots (shared with Tools/generate_nengliangqiu_assets.py)
IDX_WIRE_MAIN        = 0
IDX_WIRE_SHADE       = 1
IDX_WIRE_HI          = 2
IDX_SCREW_METAL_MAIN = 3
IDX_SCREW_METAL_HI   = 4
IDX_SCREW_METAL_SHD  = 5
IDX_SCREW_RIM_DARK   = 6
IDX_SCREW_CONTACT    = 7

FACE_ASPECT_X = 1.38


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
    """SOP v2.0 mandatory manifold & signed volume check for procedural watertight meshes."""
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


def extract_submesh(V, faces, face_indices, face_meta=None):
    vmap = {}
    sub_v, sub_f, sub_m = [], [], []
    for fi in face_indices:
        new_fa = []
        for vi in faces[fi]:
            if vi not in vmap:
                vmap[vi] = len(sub_v)
                sub_v.append(V[vi].tolist())
            new_fa.append(vmap[vi])
        sub_f.append(new_fa)
        if face_meta is not None:
            sub_m.append(face_meta[fi])
    return np.array(sub_v, dtype=np.float32), sub_f, sub_m


def write_bulb_obj(out_path, V, faces, face_core_masks, pivot=(0.0, 0.0, 0.0),
                   crease_deg=85.0, sphere_center=None, sphere_blend=0.72):
    """Exports a glowing bulb OBJ where UV.x encodes CoreMask (0.0=CreamyShell, 1.0=GlowingCore)."""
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

            if sphere_center is not None:
                d = V_arr[vi] - sphere_center
                dl = float(np.linalg.norm(d))
                if dl > 1e-6:
                    sn = d / dl
                    m = cn * (1.0 - sphere_blend) + sn * sphere_blend
                    ml = float(np.linalg.norm(m))
                    if ml > 1e-6:
                        cn = m / ml

            nis.append(len(corner_normals))
            corner_normals.append(cn)
        face_norm_indices.append(nis)

    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    with open(out_path, "w", encoding="utf-8", newline="\n") as f:
        f.write(f"# Chu2uDungeon Nengliangqiu Bulb Part: {os.path.basename(out_path)}\n")
        for x, y, z in V_local:
            f.write(f"v {x:.6f} {y:.6f} {z:.6f}\n")
        # 2 UV entries: vt 1 -> CoreMask=0.0 (Outer Shell), vt 2 -> CoreMask=1.0 (Inner Glow Core)
        f.write("vt 0.000000 0.500000\n")
        f.write("vt 1.000000 0.500000\n")
        for nx, ny, nz in corner_normals:
            f.write(f"vn {nx:.6f} {ny:.6f} {nz:.6f}\n")
        for fi, fa in enumerate(faces):
            vt_idx = 2 if face_core_masks[fi] > 0.5 else 1
            nis = face_norm_indices[fi]
            toks = [f"{vi+1}/{vt_idx}/{nis[k]+1}" for k, vi in enumerate(fa)]
            f.write("f " + " ".join(toks) + "\n")


def write_palette_obj(out_path, V, faces, face_slots, pivot=(0.0, 0.0, 0.0), crease_deg=44.0):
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
        f.write(f"# Chu2uDungeon Nengliangqiu Palette Part: {os.path.basename(out_path)}\n")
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
        for vi in range(len(V_arr)):
            d = V_arr[vi] - ctr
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
        f.write(f"# Chu2uDungeon Nengliangqiu UV Part: {os.path.basename(out_path)}\n")
        for x, y, z in V_arr:
            f.write(f"v {x:.6f} {y:.6f} {z:.6f}\n")
        for u, v in uvs:
            f.write(f"vt {u:.6f} {v:.6f}\n")
        for nx, ny, nz in vn:
            f.write(f"vn {nx:.6f} {ny:.6f} {nz:.6f}\n")
        for fa in faces:
            toks = [f"{vi+1}/{vi+1}/{vi+1}" for vi in fa]
            f.write("f " + " ".join(toks) + "\n")


def thicken_wire_along_normals(V, faces, expand_m=0.0045):
    """Slightly thickens the curved blue wire antenna along smooth normals so it stays bold at 53 px/m."""
    fns = compute_face_normals(V, faces)
    vn = np.zeros_like(V)
    for fi, fa in enumerate(faces):
        for vi in fa:
            vn[vi] += fns[fi]
    nl = np.linalg.norm(vn, axis=1, keepdims=True)
    vn = np.where(nl > 1e-8, vn / np.maximum(nl, 1e-8), np.array([0.0, 1.0, 0.0], dtype=np.float32))
    return V + vn * expand_m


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
            edge_lift = 0.0024 * ((abs(uf - 0.5) * 2.0) ** 2 + (abs(vf - 0.5) * 2.0) ** 2)
            mp_v.append([x, y, z_surf + offset_z + edge_lift])
            mp_uv.append([uf, vf])
    mp_faces = []
    for j in range(ny):
        for i in range(nx):
            a = j * (nx + 1) + i
            mp_faces.append([a, a + 1, a + (nx + 1) + 1, a + (nx + 1)])
    return np.array(mp_v, dtype=np.float32), mp_faces, np.array(mp_uv, dtype=np.float32)


def build_boss_screw_base(shell_bottom_y, center_z=0.0):
    """
    Sculpts a chunky, watertight, faceted retro metal spiral lightbulb screw socket collar
    for 1.55x MegaBulbBoss (sits neatly at the bottom neck of the glowing sphere, framing the dangling feet!).
    """
    n_seg = 16
    # Ring stations from top brass lip embedded into bottom of bulb -> 3 bold spiral screw ribs -> dark insulator ring -> metal contact cap!
    stations = [
        (shell_bottom_y + 0.052, 0.168, IDX_SCREW_METAL_SHD),   # 0: embedded collar top inside bulb shell
        (shell_bottom_y + 0.036, 0.172, IDX_SCREW_METAL_HI),    # 1: flared brass collar rim
        (shell_bottom_y + 0.022, 0.148, IDX_SCREW_METAL_SHD),   # 2: groove 1
        (shell_bottom_y + 0.008, 0.162, IDX_SCREW_METAL_HI),    # 3: spiral thread rib 1 crest
        (shell_bottom_y - 0.006, 0.138, IDX_SCREW_METAL_SHD),   # 4: groove 2
        (shell_bottom_y - 0.020, 0.150, IDX_SCREW_METAL_MAIN),  # 5: spiral thread rib 2 crest
        (shell_bottom_y - 0.034, 0.124, IDX_SCREW_METAL_SHD),   # 6: groove 3
        (shell_bottom_y - 0.046, 0.132, IDX_SCREW_METAL_MAIN),  # 7: spiral thread rib 3 crest
        (shell_bottom_y - 0.060, 0.098, IDX_SCREW_RIM_DARK),    # 8: dark glass/ceramic insulator taper
        (shell_bottom_y - 0.074, 0.062, IDX_SCREW_CONTACT),     # 9: bottom solder contact tip
    ]

    V, faces, slots = [], [], []
    ring_idx = []
    for k, (y_base, rad, _sl) in enumerate(stations):
        row = []
        # Subtle helical pitch offset on thread ribs (stations 2..7) for authentic spiral lightbulb screw look!
        helical = 0.0045 if (2 <= k <= 7) else 0.0
        for i in range(n_seg):
            th = (2.0 * math.pi * i) / float(n_seg)
            y_cur = y_base + helical * ((i / float(n_seg)) - 0.5)
            row.append(len(V))
            V.append([rad * math.cos(th), y_cur, center_z + rad * math.sin(th)])
        ring_idx.append(row)

    # Side walls (strictly outward orientation)
    for k in range(len(stations) - 1):
        sl = stations[k + 1][2]
        y_mid = 0.5 * (stations[k][0] + stations[k + 1][0])
        ctr = np.array([0.0, y_mid, center_z], dtype=np.float32)
        for i in range(n_seg):
            i2 = (i + 1) % n_seg
            a, b = ring_idx[k][i], ring_idx[k][i2]
            c, d = ring_idx[k + 1][i2], ring_idx[k + 1][i]
            p0, p1, p2 = np.array(V[a]), np.array(V[b]), np.array(V[d])
            fn = np.cross(p1 - p0, p2 - p0)
            out_dir = ((p0 + p1 + p2) / 3.0) - ctr
            if float(np.dot(fn, out_dir)) >= 0.0:
                faces.append([a, b, c, d])
            else:
                faces.append([a, d, c, b])
            slots.append(sl)

    # Top cap (+Y)
    ct = len(V)
    V.append([0.0, stations[0][0], center_z])
    for i in range(n_seg):
        i2 = (i + 1) % n_seg
        a, b = ring_idx[0][i], ring_idx[0][i2]
        fn = np.cross(np.array(V[a]) - np.array(V[ct]), np.array(V[b]) - np.array(V[ct]))
        faces.append([ct, a, b] if fn[1] >= 0.0 else [ct, b, a])
        slots.append(IDX_SCREW_METAL_SHD)

    # Bottom cap (-Y)
    cb = len(V)
    V.append([0.0, stations[-1][0] - 0.008, center_z])
    for i in range(n_seg):
        i2 = (i + 1) % n_seg
        a, b = ring_idx[-1][i], ring_idx[-1][i2]
        fn = np.cross(np.array(V[a]) - np.array(V[cb]), np.array(V[b]) - np.array(V[cb]))
        faces.append([cb, a, b] if fn[1] <= 0.0 else [cb, b, a])
        slots.append(IDX_SCREW_CONTACT)

    audit_closed_mesh("Nengliangqiu_BossScrewBase", V, faces)
    return np.array(V, dtype=np.float32), faces, slots


def to_unity_lh(p):
    return [round(-float(p[0]), 5), round(float(p[1]), 5), round(float(p[2]), 5)]


def process_nengliangqiu(raw_obj, out_dir, target_height=0.64):
    os.makedirs(out_dir, exist_ok=True)
    V_raw, UV, faces, face_uvs = load_obj(raw_obj)

    # Raw Tripo (+X forward, +Y up, -Z char-left) -> RH OBJ (+Z forward, +Y up, +X char-left)
    ymin_raw = float(V_raw[:, 1].min())
    ymax_raw = float(V_raw[:, 1].max())
    scale = target_height / max(1e-5, ymax_raw - ymin_raw)

    V = np.empty_like(V_raw, dtype=np.float32)
    V[:, 0] = -V_raw[:, 2] * scale
    V[:, 1] = (V_raw[:, 1] - ymin_raw) * scale
    V[:, 2] =  V_raw[:, 0] * scale

    comps, v2c = find_connected_components(len(V), faces)
    c_faces = defaultdict(list)
    for fi, fa in enumerate(faces):
        c_faces[v2c[fa[0]]].append(fi)

    # Classify the 13 super-clean Tripo components semantically!
    comp_role = {}
    for cid, vs in enumerate(comps):
        pts = V[vs]
        ymn = float(pts[:, 1].min()) / target_height
        ymx = float(pts[:, 1].max()) / target_height
        zmn = float(pts[:, 2].min()) / target_height
        zmx = float(pts[:, 2].max()) / target_height
        xc  = float(pts[:, 0].mean())
        span_y = ymx - ymn
        span_z = zmx - zmn

        if span_y > 0.55:
            # Main spheres: C06 (Outer Creamy Shell) vs C08 (Inner Glowing Core)
            # Outer Shell spans slightly larger Y & deeper back Z than Inner Core!
            if zmx > 0.34:
                comp_role[cid] = "GlowCore"
            else:
                comp_role[cid] = "OuterShell"
        elif ymx > 0.96:
            comp_role[cid] = "AntennaBulb"
        elif ymn > 0.78:
            comp_role[cid] = "AntennaWire"
        elif ymn < 0.04 and ymx < 0.28:
            comp_role[cid] = "FootL" if xc > 0.0 else "FootR"
        elif zmn > 0.28 and 0.32 < ymn and ymx < 0.54:
            comp_role[cid] = "BakedFaceDrop"
        else:
            comp_role[cid] = "BakedFaceDrop"

    print("Classified Nengliangqiu components:")
    for cid, role in comp_role.items():
        print(f"  C{cid:02d} -> {role:14s} (verts={len(comps[cid]):3d}, faces={len(c_faces[cid]):3d})")

    # Center X & Z cleanly on the OuterShell sphere center!
    shell_cids = [cid for cid, r in comp_role.items() if r == "OuterShell"]
    core_cids  = [cid for cid, r in comp_role.items() if r == "GlowCore"]
    shell_pts = np.vstack([V[comps[c]] for c in shell_cids])
    x_mid = 0.5 * (float(shell_pts[:, 0].min()) + float(shell_pts[:, 0].max()))
    z_mid = 0.5 * (float(shell_pts[:, 2].min()) + float(shell_pts[:, 2].max()))
    V[:, 0] -= x_mid
    V[:, 2] -= z_mid

    shell_pts = np.vstack([V[comps[c]] for c in shell_cids])
    core_pts  = np.vstack([V[comps[c]] for c in core_cids])
    bulb_ctr = 0.5 * (shell_pts.min(axis=0) + shell_pts.max(axis=0))
    shell_bot_y = float(shell_pts[:, 1].min())
    shell_top_y = float(shell_pts[:, 1].max())

    body_faces, body_masks = [], []
    footL_faces, footR_faces = [], []
    wire_faces, wire_slots = [], []
    abulb_faces = []

    fns = compute_face_normals(V, faces)
    for fi, fa in enumerate(faces):
        role = comp_role[v2c[fa[0]]]
        if role == "OuterShell":
            body_faces.append(fi)
            body_masks.append(0.0)
        elif role == "GlowCore":
            body_faces.append(fi)
            body_masks.append(1.0)
        elif role == "FootL":
            footL_faces.append(fi)
        elif role == "FootR":
            footR_faces.append(fi)
        elif role == "AntennaWire":
            wire_faces.append(fi)
            fn = fns[fi]
            wire_slots.append(IDX_WIRE_HI if fn[1] > 0.35 else (IDX_WIRE_SHADE if fn[1] < -0.35 else IDX_WIRE_MAIN))
        elif role == "AntennaBulb":
            abulb_faces.append(fi)

    # Extract each watertight submesh!
    mask_lookup = [0.0] * len(faces)
    for fi, m in zip(body_faces, body_masks):
        mask_lookup[fi] = m
    slot_lookup = [IDX_WIRE_MAIN] * len(faces)
    for fi, sl in zip(wire_faces, wire_slots):
        slot_lookup[fi] = sl

    Vb,  Fb,  Mb = extract_submesh(V, faces, body_faces, mask_lookup)
    Vfl, Ffl, _  = extract_submesh(V, faces, footL_faces)
    Vfr, Ffr, _  = extract_submesh(V, faces, footR_faces)
    Vw,  Fw,  Sw = extract_submesh(V, faces, wire_faces, slot_lookup)
    Vab, Fab, _  = extract_submesh(V, faces, abulb_faces)

    # Slightly thicken curved blue antenna wire (+4.5mm) so it stays bold & crisp at 53 px/m!
    Vw = thicken_wire_along_normals(Vw, Fw, expand_m=0.0045)

    # Compute exact anatomical pivots (RH OBJ space)
    piv_foot_l = np.array([float(Vfl[:, 0].mean()), float(Vfl[:, 1].max()) - 0.014, float(Vfl[:, 2].mean())], dtype=np.float32)
    piv_foot_r = np.array([float(Vfr[:, 0].mean()), float(Vfr[:, 1].max()) - 0.014, float(Vfr[:, 2].mean())], dtype=np.float32)
    # Antenna root sits at lowest wire point embedded in top crown
    wire_min_idx = int(np.argmin(Vw[:, 1]))
    piv_antenna = np.array([float(Vw[wire_min_idx, 0]), shell_top_y - 0.010, float(Vw[wire_min_idx, 2])], dtype=np.float32)
    abulb_ctr = 0.5 * (Vab.min(axis=0) + Vab.max(axis=0))

    # 1. Write glowing bulb parts (Chu2u/NengliangqiuBulb, _InternalOutlineMask = 0.50!)
    write_bulb_obj(os.path.join(out_dir, "Part_Body.obj"), Vb, Fb, Mb, pivot=(0, 0, 0), sphere_center=bulb_ctr, sphere_blend=0.72)
    write_bulb_obj(os.path.join(out_dir, "Part_FootL.obj"), Vfl, Ffl, [0.0] * len(Ffl), pivot=piv_foot_l, crease_deg=75.0)
    write_bulb_obj(os.path.join(out_dir, "Part_FootR.obj"), Vfr, Ffr, [0.0] * len(Ffr), pivot=piv_foot_r, crease_deg=75.0)
    write_bulb_obj(os.path.join(out_dir, "Part_AntennaBulb.obj"), Vab, Fab, [1.0] * len(Fab), pivot=piv_antenna, sphere_center=abulb_ctr, sphere_blend=0.82)

    # 2. Write opaque palette parts (AntennaWire & BossScrewBase -> PixelToonLit, _InternalOutlineMask = 0.25!)
    write_palette_obj(os.path.join(out_dir, "Part_AntennaWire.obj"), Vw, Fw, Sw, pivot=piv_antenna, crease_deg=42.0)

    Vsc, Fsc, Ssc = build_boss_screw_base(shell_bot_y, center_z=float(bulb_ctr[2]))
    write_palette_obj(os.path.join(out_dir, "Part_BossScrewBase.obj"), Vsc, Fsc, Ssc, pivot=(0, 0, 0), crease_deg=36.0)

    # 3. Build Conformal Curved FacePlate hugging the glowing front yellow core dome!
    # Look at Stage 0A: eyes at Y ~ 0.455 * H, blush at Y ~ 0.400 * H, mouth at Y ~ 0.392 * H!
    # Raise slightly (+2.5cm) per SOP v2.0 overhead 34 deg camera rule so face reads center-front!
    front_core = core_pts[core_pts[:, 2] > float(bulb_ctr[2]) + 0.06]
    fp_y_bot = 0.200 * (target_height / 0.64)
    fp_y_top = 0.405 * (target_height / 0.64)
    fp_h = fp_y_top - fp_y_bot
    fp_half_w = 0.5 * fp_h * FACE_ASPECT_X
    fp_v, fp_f, fp_uv = build_conformal_faceplate(front_core, fp_half_w, fp_y_bot, fp_y_top, offset_z=0.0105)
    write_uv_obj(
        os.path.join(out_dir, "Part_FacePlate.obj"), fp_v, fp_f, fp_uv,
        pivot=(0, 0, 0), outward_sphere={"center": bulb_ctr}
    )

    # 4. Build Overhead FlashSpark FX billboard quad
    fx_half = 0.28
    fx_v = np.array([
        [-fx_half, 0.0,           0.0],
        [ fx_half, 0.0,           0.0],
        [ fx_half, fx_half * 2.0, 0.0],
        [-fx_half, fx_half * 2.0, 0.0],
    ], dtype=np.float32)
    fx_uv = np.array([[0.0, 0.0], [1.0, 0.0], [1.0, 1.0], [0.0, 1.0]], dtype=np.float32)
    write_uv_obj(os.path.join(out_dir, "Part_EmotionFX.obj"), fx_v, [[0, 1, 2, 3]], fx_uv)

    H = float(V[:, 1].max() - V[:, 1].min())
    W = float(shell_pts[:, 0].max() - shell_pts[:, 0].min())
    D = float(shell_pts[:, 2].max() - shell_pts[:, 2].min())

    # Tip vector of antenna in local Unity LH space for PixelSpringBone!
    tip_offset_rh = abulb_ctr - piv_antenna
    manifest = {
        "creature": "Nengliangqiu",
        "total_height_meters": round(H, 4),
        "shell_width_meters": round(W, 4),
        "shell_depth_meters": round(D, 4),
        "hover_base_y": 0.28,
        "pivots_unity_lh": {
            "FootL":       to_unity_lh(piv_foot_l),
            "FootR":       to_unity_lh(piv_foot_r),
            "Antenna":     to_unity_lh(piv_antenna),
            "AntennaTipLocal": to_unity_lh(tip_offset_rh),
            "EmotionFX":   [0.0, round(H - 0.06, 4), 0.0],
        },
        "parts": {
            "Body":          {"file": "Part_Body.obj",          "verts": len(Vb),   "tris": sum(len(f) - 2 for f in Fb)},
            "FootL":         {"file": "Part_FootL.obj",         "verts": len(Vfl),  "tris": sum(len(f) - 2 for f in Ffl)},
            "FootR":         {"file": "Part_FootR.obj",         "verts": len(Vfr),  "tris": sum(len(f) - 2 for f in Ffr)},
            "AntennaWire":   {"file": "Part_AntennaWire.obj",   "verts": len(Vw),   "tris": sum(len(f) - 2 for f in Fw)},
            "AntennaBulb":   {"file": "Part_AntennaBulb.obj",   "verts": len(Vab),  "tris": sum(len(f) - 2 for f in Fab)},
            "BossScrewBase": {"file": "Part_BossScrewBase.obj", "verts": len(Vsc),  "tris": sum(len(f) - 2 for f in Fsc)},
            "FacePlate":     {"file": "Part_FacePlate.obj",     "verts": len(fp_v), "tris": len(fp_f) * 2},
            "EmotionFX":     {"file": "Part_EmotionFX.obj",     "verts": 4,         "tris": 2},
        },
    }
    with open(os.path.join(out_dir, "rig_manifest.json"), "w", encoding="utf-8") as mf:
        json.dump(manifest, mf, indent=2)

    print(f"NENGLIANGQIU_PROCESSED_OK -> {out_dir}")
    print(f"  Size: W={W:.3f}m H={H:.3f}m D={D:.3f}m | Pivots LH: {manifest['pivots_unity_lh']}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--obj", default=r"d:\Unity_ProjectGame\Chu2uDungeon\UnityProject\Assets\_Project\Art\Models\Characters\Nengliangqiu\RawBaseline\Mesh_Nengliangqiu_RawTripo.obj")
    parser.add_argument("--out", default=r"d:\Unity_ProjectGame\Chu2uDungeon\UnityProject\Assets\_Project\Art\Models\Characters\Nengliangqiu")
    parser.add_argument("--height", type=float, default=0.64)
    args = parser.parse_args()
    process_nengliangqiu(args.obj, args.out, args.height)
