#!/usr/bin/env python3
r"""
Tripo Smart Mesh P2 -> Articulated Dream-Jelly Mascot Pipeline for Rongrongmin
(绒绒民 · 26期犬绒 Mofu 粉丝 · 梦境系悬浮半透明飞行小狗).

Outputs under UnityProject/Assets/_Project/Art/Models/Characters/Rongrongmin/:
  - Part_Body.obj       : Smooth ellipsoidal-blended dream-jelly head + torso + 4 paws (watertight, Profile 0.50)
  - Part_EarL.obj       : Floppy puppy ear L (character's left, x_obj > 0, pivoted at ear socket for 12 FPS flap)
  - Part_EarR.obj       : Floppy puppy ear R (character's right, x_obj < 0, pivoted at ear socket for 12 FPS flap)
  - Part_Tail.obj       : Curly cloud tail (pivoted at rump root for 12 FPS wag/bob)
  - Part_EyeL.obj       : Independent 3D eye L (x_obj > 0, Profile 0.50 dream eye mode, pivoted at eye center)
  - Part_EyeR.obj       : Independent 3D eye R (x_obj < 0, Profile 0.50 dream eye mode, pivoted at eye center)
  - Part_Nose.obj       : Independent 3D pink heart nose (Palette UV)
  - Part_Bow.obj        : Pink ribbon bow + center knot + extruded neck collar band (Palette UV, Profile 0.25)
  - Part_FacePlate.obj  : Conformal front facial patch (+6.5mm outward) calibrated 1:1 to 4x2 FacePlate atlas
  - Part_AngelHalo.obj  : Procedural glowing angel halo ring for AngelBoss (watertight torus, Profile 0.50)
  - Part_TailHalo.obj   : Procedural mini tail halo ring for AngelBoss (watertight torus, Profile 0.50)
  - Part_ChestHeart.obj : Procedural plump beveled 3D glowing pink heart for AngelBoss (watertight, Profile 0.50)
  - Part_EmotionFX.obj  : Upright billboard quad above head for 6-frame 12 FPS DreamSparkFX
  - rig_manifest.json   : Exact dimensions & Unity left-handed pivots
"""

import argparse
import json
import math
import os
import struct
import zlib
from collections import defaultdict, deque
import numpy as np
from PIL import Image

# 16-Color Accessory Palette Slots (matches Tools/generate_rongrongmin_assets.py)
IDX_BOW_MAIN     = 0
IDX_BOW_SHADE    = 1
IDX_BOW_HI       = 2
IDX_BOW_KNOT     = 3
IDX_COLLAR_MAIN  = 4
IDX_COLLAR_SHADE = 5
IDX_NOSE_PINK    = 6
IDX_NOSE_HI      = 7
IDX_HALO_WHITE   = 8
IDX_HALO_GLOW    = 9
IDX_HEART_MAIN   = 10
IDX_HEART_HI     = 11
IDX_HEART_SHADE  = 12


def to_unity_lh(p):
    return [round(-float(p[0]), 5), round(float(p[1]), 5), round(float(p[2]), 5)]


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
            adj[a].add(b); adj[b].add(a)
    vis = set(); comps = []
    for i in range(num_verts):
        if i in vis: continue
        q = deque([i]); vis.add(i); c = []
        while q:
            u = q.popleft(); c.append(u)
            for nb in adj[u]:
                if nb not in vis:
                    vis.add(nb); q.append(nb)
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


def signed_volume(V, faces):
    vol = 0.0
    for fa in faces:
        p0 = V[fa[0]]
        for k in range(1, len(fa) - 1):
            p1, p2 = V[fa[k]], V[fa[k + 1]]
            vol += float(np.dot(p0, np.cross(p1, p2))) / 6.0
    return vol


def check_manifold(faces):
    half_edges = defaultdict(int)
    for fa in faces:
        n = len(fa)
        for k in range(n):
            half_edges[(fa[k], fa[(k + 1) % n])] += 1
    inconsistent = sum(1 for c in half_edges.values() if c > 1)
    open_edges = sum(1 for (a, b) in half_edges if (b, a) not in half_edges)
    return inconsistent, open_edges


def cap_open_boundary_loops(V_list, faces_list, face_slots=None, cap_slot=0):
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
            if (start, nxt) in visited: continue
            loop = [start]; cur = nxt; visited.add((start, nxt)); guard = 0
            while cur != start and guard < 256:
                loop.append(cur); guard += 1
                cands = [x for x in open_next.get(cur, []) if (cur, x) not in visited]
                if not cands: break
                n2 = cands[0]; visited.add((cur, n2)); cur = n2
            if cur == start and len(loop) >= 3:
                pts = np.array([V_list[i] for i in loop], dtype=np.float32)
                ctr = pts.mean(axis=0)
                ci = len(V_list)
                V_list.append(ctr.tolist())
                for k in range(len(loop)):
                    a, b = loop[k], loop[(k + 1) % len(loop)]
                    faces_list.append([a, b, ci])
                    if face_slots is not None:
                        face_slots.append(cap_slot)
                added += 1
    return added


def extract_submesh(V, faces, face_indices, face_slots=None, cap_slot=None):
    vmap = {}; sub_v = []; sub_f = []; sub_s = [] if face_slots is not None else None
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
    caps = 0
    if cap_slot is not None and sub_f:
        caps = cap_open_boundary_loops(sub_v, sub_f, sub_s, cap_slot)
    return np.array(sub_v, dtype=np.float32), sub_f, sub_s, caps


def largest_face_cluster(faces, face_ids):
    if not face_ids:
        return []
    fset = set(face_ids)
    v2f = defaultdict(list)
    for fi in face_ids:
        for vi in faces[fi]:
            v2f[vi].append(fi)
    vis = set(); best = []
    for fi in face_ids:
        if fi in vis: continue
        q = deque([fi]); vis.add(fi); comp = []
        while q:
            u = q.popleft(); comp.append(u)
            for vi in faces[u]:
                for nb in v2f[vi]:
                    if nb in fset and nb not in vis:
                        vis.add(nb); q.append(nb)
        if len(comp) > len(best):
            best = comp
    return best


def write_jelly_obj(out_path, V, faces, pivot=(0.0, 0.0, 0.0), crease_deg=82.0, ellipsoid_regions=None):
    V_arr = np.asarray(V, dtype=np.float32)
    piv = np.asarray(pivot, dtype=np.float32)
    V_local = V_arr - piv[None, :]
    fns = compute_face_normals(V_local, faces)
    cos_thresh = float(np.cos(np.radians(crease_deg)))
    vert_faces = defaultdict(list)
    for fi, fa in enumerate(faces):
        for vi in fa:
            vert_faces[vi].append(fi)
    corner_normals = []; face_norm_indices = []
    for fi, fa in enumerate(faces):
        fn = fns[fi]; nis = []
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
                            blend = reg.get("blend", 0.45)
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
        f.write(f"# Chu2uDungeon Rongrongmin Dream-Jelly Part: {os.path.basename(out_path)}\n")
        for x, y, z in V_local:
            f.write(f"v {x:.6f} {y:.6f} {z:.6f}\n")
        f.write("vt 0.500000 0.500000\n")
        for nx, ny, nz in corner_normals:
            f.write(f"vn {nx:.6f} {ny:.6f} {nz:.6f}\n")
        for fi, fa in enumerate(faces):
            nis = face_norm_indices[fi]
            f.write("f " + " ".join(f"{vi+1}/1/{nis[k]+1}" for k, vi in enumerate(fa)) + "\n")


def write_palette_obj(out_path, V, faces, face_slots, pivot=(0.0, 0.0, 0.0), crease_deg=48.0):
    V_arr = np.asarray(V, dtype=np.float32)
    piv = np.asarray(pivot, dtype=np.float32)
    V_local = V_arr - piv[None, :]
    fns = compute_face_normals(V_local, faces)
    cos_thresh = float(np.cos(np.radians(crease_deg)))
    vert_faces = defaultdict(list)
    for fi, fa in enumerate(faces):
        for vi in fa:
            vert_faces[vi].append(fi)
    corner_normals = []; face_norm_indices = []
    for fi, fa in enumerate(faces):
        fn = fns[fi]; nis = []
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
        f.write(f"# Chu2uDungeon Rongrongmin Palette Part: {os.path.basename(out_path)}\n")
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
            f.write("f " + " ".join(f"{vi+1}/{vt_idx}/{nis[k]+1}" for k, vi in enumerate(fa)) + "\n")


def write_uv_obj(out_path, V, faces, uvs, pivot=(0.0, 0.0, 0.0), outward_center=None):
    V_arr = np.asarray(V, dtype=np.float32) - np.asarray(pivot, dtype=np.float32)[None, :]
    fns = compute_face_normals(V_arr, faces)
    vn = np.zeros_like(V_arr)
    if outward_center is not None:
        ctr = np.asarray(outward_center, dtype=np.float32) - np.asarray(pivot, dtype=np.float32)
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
        f.write(f"# Chu2uDungeon Rongrongmin UV Part: {os.path.basename(out_path)}\n")
        for x, y, z in V_arr:
            f.write(f"v {x:.6f} {y:.6f} {z:.6f}\n")
        for u, v in uvs:
            f.write(f"vt {u:.6f} {v:.6f}\n")
        for nx, ny, nz in vn:
            f.write(f"vn {nx:.6f} {ny:.6f} {nz:.6f}\n")
        for fa in faces:
            f.write("f " + " ".join(f"{vi+1}/{vi+1}/{vi+1}" for vi in fa) + "\n")


def build_torus(major_r, minor_r, n_maj=20, n_min=10, slot_main=IDX_HALO_WHITE, slot_hi=IDX_HALO_GLOW):
    V, faces, slots = [], [], []
    for i in range(n_maj):
        th = 2.0 * math.pi * i / n_maj
        ct, st = math.cos(th), math.sin(th)
        for j in range(n_min):
            ph = 2.0 * math.pi * j / n_min
            cp, sp = math.cos(ph), math.sin(ph)
            r = major_r + minor_r * cp
            V.append([r * ct, minor_r * sp, r * st])
    for i in range(n_maj):
        ni = (i + 1) % n_maj
        for j in range(n_min):
            nj = (j + 1) % n_min
            a = i * n_min + j
            b = ni * n_min + j
            c = ni * n_min + nj
            d = i * n_min + nj
            # Right-handed outward winding check
            p0, p1, p2 = np.array(V[a]), np.array(V[b]), np.array(V[c])
            # Center of tube cross-section at i
            th = 2.0 * math.pi * (i + 0.5) / n_maj
            tube_c = np.array([major_r * math.cos(th), 0.0, major_r * math.sin(th)])
            fc = 0.25 * (p0 + p1 + p2 + np.array(V[d]))
            out_dir = fc - tube_c
            fn = np.cross(p1 - p0, p2 - p0)
            if float(np.dot(fn, out_dir)) >= 0.0:
                faces.append([a, b, c, d])
            else:
                faces.append([a, d, c, b])
            slots.append(slot_main if fc[1] >= 0.0 else slot_hi)
    return np.array(V, dtype=np.float32), faces, slots


def build_beveled_heart(scale_x=0.075, scale_y=0.072, thickness=0.036, n_contour=24):
    """Builds a plump watertight 3D low-poly heart centered at origin (+Z front, +Y up)."""
    # Parametric heart curve
    ring_xy = []
    for i in range(n_contour):
        t = 2.0 * math.pi * i / n_contour
        hx = 16.0 * (math.sin(t) ** 3)
        hy = 13.0 * math.cos(t) - 5.0 * math.cos(2 * t) - 2.0 * math.cos(3 * t) - math.cos(4 * t)
        ring_xy.append((hx / 16.0 * scale_x, (hy + 2.2) / 16.0 * scale_y))

    # Build 3 concentric scaled layers front & back + center poles for lush plump cushion shape
    layers = [
        (0.45, +thickness),
        (0.84, +thickness * 0.68),
        (1.00, 0.0),
        (0.84, -thickness * 0.68),
        (0.45, -thickness),
    ]
    V = []
    for sc, z in layers:
        for rx, ry in ring_xy:
            V.append([rx * sc, ry * sc, z])
    front_pole = len(V); V.append([0.0, 0.012 * scale_y / 0.072, +thickness * 1.10])
    back_pole  = len(V); V.append([0.0, 0.012 * scale_y / 0.072, -thickness * 1.10])
    V_arr = np.array(V, dtype=np.float32)

    faces, slots = [], []
    def add_oriented(tri_or_quad, out_ref, slot):
        p0, p1, p2 = V_arr[tri_or_quad[0]], V_arr[tri_or_quad[1]], V_arr[tri_or_quad[2]]
        fn = np.cross(p1 - p0, p2 - p0)
        if float(np.dot(fn, out_ref)) >= 0.0:
            faces.append(list(tri_or_quad))
        else:
            faces.append(list(reversed(tri_or_quad)))
        slots.append(slot)

    # Front pole fan
    for i in range(n_contour):
        ni = (i + 1) % n_contour
        add_oriented([front_pole, i, ni], np.array([0.0, 0.0, 1.0]), IDX_HEART_HI)

    # Side bands
    for li in range(len(layers) - 1):
        r0 = li * n_contour
        r1 = (li + 1) * n_contour
        for i in range(n_contour):
            ni = (i + 1) % n_contour
            q = [r0 + i, r1 + i, r1 + ni, r0 + ni]
            fc = V_arr[q].mean(axis=0)
            slot = IDX_HEART_HI if (fc[2] > 0.01 and fc[1] > 0.01) else (IDX_HEART_SHADE if fc[1] < -0.025 else IDX_HEART_MAIN)
            add_oriented(q, fc, slot)

    # Back pole fan
    last_r = (len(layers) - 1) * n_contour
    for i in range(n_contour):
        ni = (i + 1) % n_contour
        add_oriented([back_pole, last_r + ni, last_r + i], np.array([0.0, 0.0, -1.0]), IDX_HEART_SHADE)

    return V_arr, faces, slots


def process_rongrongmin(raw_obj, raw_tex, out_dir, target_height=0.58):
    os.makedirs(out_dir, exist_ok=True)
    V_raw, UV, faces, face_uvs = load_obj(raw_obj)
    tex = np.array(Image.open(raw_tex).convert("RGB"))
    th, tw, _ = tex.shape

    comps, v2c = find_connected_components(len(V_raw), faces)
    comp_faces = defaultdict(list)
    for fi, fa in enumerate(faces):
        comp_faces[v2c[fa[0]]].append(fi)

    # Identify eyes (Comp 2 & 3), heart nose (Comp 4), bow (Comp 1 & 5)
    eye_a_c = V_raw[comps[2]].mean(axis=0)
    eye_b_c = V_raw[comps[3]].mean(axis=0)
    nose_c  = V_raw[comps[4]].mean(axis=0)
    eye_mid = 0.5 * (eye_a_c + eye_b_c)
    eye_vec = eye_b_c - eye_a_c
    perp = np.array([-eye_vec[2], eye_vec[0]], dtype=np.float32)
    perp /= np.linalg.norm(perp)
    fwd = np.array([nose_c[0] - eye_mid[0], nose_c[2] - eye_mid[2]], dtype=np.float32)
    if float(np.dot(perp, fwd)) < 0.0:
        perp = -perp

    # Rotate strictly around Y so perp -> +Z
    c_a, s_a = float(perp[1]), float(perp[0])
    V = np.empty_like(V_raw, dtype=np.float32)
    V[:, 0] = V_raw[:, 0] * c_a - V_raw[:, 2] * s_a
    V[:, 1] = V_raw[:, 1]
    V[:, 2] = V_raw[:, 0] * s_a + V_raw[:, 2] * c_a

    # Scale height to target_height & ground ymin = 0
    ymin, ymax = float(V[:, 1].min()), float(V[:, 1].max())
    scale = target_height / max(1e-5, ymax - ymin)
    V[:, 0] *= scale
    V[:, 1] = (V[:, 1] - ymin) * scale
    V[:, 2] *= scale

    # Center X by face midpoint (eyes+nose), center Z by overall bbox mid
    eye_a_rot = V[comps[2]].mean(axis=0)
    eye_b_rot = V[comps[3]].mean(axis=0)
    nose_rot  = V[comps[4]].mean(axis=0)
    cx_face = 0.5 * (float(eye_a_rot[0]) + float(eye_b_rot[0]))
    cz_mid = 0.5 * (float(V[:, 2].min()) + float(V[:, 2].max()))
    V[:, 0] -= cx_face
    V[:, 2] -= cz_mid

    # Sample raw texture RGB per face
    face_rgb = np.zeros((len(faces), 3), dtype=np.float32)
    face_ctr = np.zeros((len(faces), 3), dtype=np.float32)
    for fi, fa in enumerate(faces):
        face_ctr[fi] = V[fa].mean(axis=0)
        u = np.mean([UV[ti][0] for ti in face_uvs[fi]])
        v = 1.0 - np.mean([UV[ti][1] for ti in face_uvs[fi]])
        face_rgb[fi] = tex[int(np.clip(v * (th - 1), 0, th - 1)), int(np.clip(u * (tw - 1), 0, tw - 1))]

    # Recompute centers after recentering
    eye_a_rot = V[comps[2]].mean(axis=0)
    eye_b_rot = V[comps[3]].mean(axis=0)
    nose_rot  = V[comps[4]].mean(axis=0)
    bow_rot   = V[comps[1]].mean(axis=0)
    head_y_mid = float(eye_a_rot[1])

    # Determine EyeL (x_obj > 0) vs EyeR (x_obj < 0)
    if eye_a_rot[0] >= eye_b_rot[0]:
        eyeL_cid, eyeR_cid = 2, 3
    else:
        eyeL_cid, eyeR_cid = 3, 2

    # 1. Split Comp 0 into Body, EarL (x_obj > 0), EarR (x_obj < 0), Tail, plus extract Collar band!
    c0_faces = comp_faces[0]
    earL_cands = [
        fi for fi in c0_faces
        if face_ctr[fi, 0] > 0.145 and face_ctr[fi, 1] > 0.255 and face_ctr[fi, 2] > -0.055
    ]
    earR_cands = [
        fi for fi in c0_faces
        if face_ctr[fi, 0] < -0.145 and face_ctr[fi, 1] > 0.255 and face_ctr[fi, 2] > -0.055
    ]
    earL_faces = set(largest_face_cluster(faces, earL_cands))
    earR_faces = set(largest_face_cluster(faces, earR_cands))

    # Curly cloud tail sits at the back (-Z) above the hind legs!
    tail_cands = [
        fi for fi in c0_faces
        if fi not in earL_faces and fi not in earR_faces
        and face_ctr[fi, 2] < -0.185 and face_ctr[fi, 1] > 0.125
    ]
    tail_faces = set(largest_face_cluster(faces, tail_cands))

    body_faces = [fi for fi in c0_faces if fi not in earL_faces and fi not in earR_faces and fi not in tail_faces]

    # Pink neck collar faces on Comp 0 (will be copied & pushed +2.5mm outward into Part_Bow so Part_Body stays 100% watertight!)
    collar_faces = [
        fi for fi in body_faces
        if 0.12 < face_ctr[fi, 1] < 0.275 and -0.06 < face_ctr[fi, 2] < 0.22
        and (face_rgb[fi, 0] > 215.0 and face_rgb[fi, 1] < 178.0 and (face_rgb[fi, 0] - face_rgb[fi, 1]) > 48.0)
    ]

    # Smooth Vertex Normals for extruding collar cleanly
    fns_all = compute_face_normals(V, faces)
    vn_all = np.zeros_like(V)
    for fi, fa in enumerate(faces):
        for vi in fa:
            vn_all[vi] += fns_all[fi]
    vnl = np.linalg.norm(vn_all, axis=1, keepdims=True)
    vn_all = np.where(vnl > 1e-8, vn_all / np.maximum(vnl, 1e-8), np.array([0, 0, 1], dtype=np.float32))

    # Extract Body, EarL, EarR, Tail (with watertight boundary caps!)
    V_body, F_body, _, caps_body = extract_submesh(V, faces, body_faces, cap_slot=0)
    V_earL, F_earL, _, caps_earL = extract_submesh(V, faces, list(earL_faces), cap_slot=0)
    V_earR, F_earR, _, caps_earR = extract_submesh(V, faces, list(earR_faces), cap_slot=0)
    V_tail, F_tail, _, caps_tail = extract_submesh(V, faces, list(tail_faces), cap_slot=0)

    # Compute Ear & Tail pivots right at their attachment sockets (top-inner root for floppy ears, front-inner root for tail!)
    earL_pivot = np.array([
        float(np.percentile(V_earL[:, 0], 12)),
        float(np.percentile(V_earL[:, 1], 84)),
        float(np.mean(V_earL[:, 2])),
    ], dtype=np.float32)
    earR_pivot = np.array([
        float(np.percentile(V_earR[:, 0], 88)),
        float(np.percentile(V_earR[:, 1], 84)),
        float(np.mean(V_earR[:, 2])),
    ], dtype=np.float32)
    tail_pivot = np.array([
        float(np.percentile(V_tail[:, 0], 35)),
        float(np.percentile(V_tail[:, 1], 24)),
        float(np.percentile(V_tail[:, 2], 88)),
    ], dtype=np.float32)

    # Slightly tuck ear & tail root caps inward (~6mm) toward head/rump so flapping never shows a crack
    V_earL[:, 0] -= 0.006
    V_earR[:, 0] += 0.006
    V_tail[:, 2] += 0.008

    # Ellipsoidal normal blend regions for silky dream-jelly Fresnel on head dome!
    head_ctr = np.array([0.0, head_y_mid + 0.015, float(nose_rot[2]) - 0.145], dtype=np.float32)
    body_ellip = [
        {
            "center": head_ctr,
            "scale_xyz": np.array([1.0, 1.05, 1.0], dtype=np.float32),
            "blend": 0.42,
            "mask_fn": lambda p: p[1] > 0.25 and p[2] > -0.08,
        }
    ]

    write_jelly_obj(os.path.join(out_dir, "Part_Body.obj"), V_body, F_body, pivot=(0, 0, 0), crease_deg=85.0, ellipsoid_regions=body_ellip)
    write_jelly_obj(os.path.join(out_dir, "Part_EarL.obj"), V_earL, F_earL, pivot=earL_pivot, crease_deg=85.0)
    write_jelly_obj(os.path.join(out_dir, "Part_EarR.obj"), V_earR, F_earR, pivot=earR_pivot, crease_deg=85.0)
    write_jelly_obj(os.path.join(out_dir, "Part_Tail.obj"), V_tail, F_tail, pivot=tail_pivot, crease_deg=85.0)

    # 2. Extract Independent 3D Eyes (Part_EyeL & Part_EyeR, pushed +3mm forward, pivoted at each eye center!)
    V_eyeL, F_eyeL, _, _ = extract_submesh(V, faces, comp_faces[eyeL_cid])
    V_eyeR, F_eyeR, _, _ = extract_submesh(V, faces, comp_faces[eyeR_cid])
    V_eyeL[:, 2] += 0.0030
    V_eyeR[:, 2] += 0.0030
    eyeL_pivot = V_eyeL.mean(axis=0)
    eyeR_pivot = V_eyeR.mean(axis=0)
    write_jelly_obj(os.path.join(out_dir, "Part_EyeL.obj"), V_eyeL, F_eyeL, pivot=eyeL_pivot, crease_deg=90.0)
    write_jelly_obj(os.path.join(out_dir, "Part_EyeR.obj"), V_eyeR, F_eyeR, pivot=eyeR_pivot, crease_deg=90.0)

    # 3. Extract Independent 3D Pink Heart Nose (Part_Nose, pushed +4mm forward so it sits proud of FacePlate!)
    V_nose, F_nose, _, _ = extract_submesh(V, faces, comp_faces[4])
    V_nose[:, 2] += 0.0040
    nose_slots = [IDX_NOSE_HI if V_nose[fa].mean(axis=0)[1] > V_nose[:, 1].mean() + 0.004 else IDX_NOSE_PINK for fa in F_nose]
    write_palette_obj(os.path.join(out_dir, "Part_Nose.obj"), V_nose, F_nose, nose_slots, pivot=(0, 0, 0), crease_deg=60.0)

    # 4. Extract Pink Bow + Knot + Extruded Collar Ring (Part_Bow.obj -> Profile 0.25!)
    bow_V_list = []
    bow_F_list = []
    bow_S_list = []
    def append_part_to_bow(face_ids, slot_fn, extrude_mm=0.0):
        vmap = {}
        for fi in face_ids:
            new_fa = []
            for vi in faces[fi]:
                if vi not in vmap:
                    vmap[vi] = len(bow_V_list)
                    p = V[vi] + (vn_all[vi] * extrude_mm if extrude_mm > 0 else 0.0)
                    bow_V_list.append(p.tolist())
                new_fa.append(vmap[vi])
            bow_F_list.append(new_fa)
            bow_S_list.append(slot_fn(fi))

    bow_y_mean = float(bow_rot[1])
    append_part_to_bow(
        comp_faces[1],
        lambda fi: IDX_BOW_HI if face_ctr[fi, 1] > bow_y_mean + 0.022 else (IDX_BOW_SHADE if face_ctr[fi, 1] < bow_y_mean - 0.024 else IDX_BOW_MAIN),
        extrude_mm=0.0,
    )
    append_part_to_bow(comp_faces[5], lambda fi: IDX_BOW_KNOT, extrude_mm=0.0)
    if collar_faces:
        append_part_to_bow(
            collar_faces,
            lambda fi: IDX_COLLAR_SHADE if face_ctr[fi, 1] < bow_y_mean - 0.015 else IDX_COLLAR_MAIN,
            extrude_mm=0.0028,
        )
    V_bow = np.array(bow_V_list, dtype=np.float32)
    write_palette_obj(os.path.join(out_dir, "Part_Bow.obj"), V_bow, bow_F_list, bow_S_list, pivot=(0, 0, 0), crease_deg=48.0)

    # 5. Build Conformal Curved Part_FacePlate.obj calibrated 1:1 to EyeL/EyeR & Mouth!
    # In our 256x256 FaceAtlas:
    #   ex_l = 66/256 = 0.2578, ex_r = 190/256 = 0.7422 -> span between eyes = 0.4844 of plate width!
    #   ey = 102/256 from top -> vf_eye = 1.0 - 102/256 = 0.6016 from bottom!
    eye_dist = abs(float(eyeL_pivot[0]) - float(eyeR_pivot[0]))
    half_w = (eye_dist / 0.4844) * 0.5
    plate_h = (half_w * 2.0) / 1.48
    eye_y_avg = 0.5 * (float(eyeL_pivot[1]) + float(eyeR_pivot[1]))
    y_bot = eye_y_avg - 0.6016 * plate_h
    y_top = y_bot + plate_h

    front_pts = V_body[(V_body[:, 2] > 0.08) & (np.abs(V_body[:, 0]) < half_w * 1.25) & (V_body[:, 1] > y_bot - 0.05) & (V_body[:, 1] < y_top + 0.05)]
    nx, ny = 10, 8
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
            mp_v.append([x, y, z_surf + 0.0075 + edge_lift])
            mp_uv.append([uf, vf])
    mp_faces = []
    for j in range(ny):
        for i in range(nx):
            a = j * (nx + 1) + i
            mp_faces.append([a, a + 1, a + (nx + 1) + 1, a + (nx + 1)])
    write_uv_obj(os.path.join(out_dir, "Part_FacePlate.obj"), np.array(mp_v, dtype=np.float32), mp_faces, np.array(mp_uv, dtype=np.float32), outward_center=head_ctr)

    # 6. Procedural AngelBoss Watertight Accessories (AngelHalo, TailHalo, ChestHeart)
    V_halo, F_halo, S_halo = build_torus(major_r=0.145, minor_r=0.023, n_maj=22, n_min=10)
    V_thalo, F_thalo, S_thalo = build_torus(major_r=0.052, minor_r=0.014, n_maj=16, n_min=8)
    V_heart, F_heart, S_heart = build_beveled_heart(scale_x=0.088, scale_y=0.084, thickness=0.038, n_contour=24)

    for name, Vm, Fm in [("AngelHalo", V_halo, F_halo), ("TailHalo", V_thalo, F_thalo), ("ChestHeart", V_heart, F_heart)]:
        inc, oe = check_manifold(Fm)
        vol = signed_volume(Vm, Fm)
        assert inc == 0 and oe == 0 and vol > 0.0, f"{name} failed manifold check: inc={inc}, open={oe}, vol={vol}"

    write_palette_obj(os.path.join(out_dir, "Part_AngelHalo.obj"), V_halo, F_halo, S_halo, pivot=(0, 0, 0), crease_deg=70.0)
    write_palette_obj(os.path.join(out_dir, "Part_TailHalo.obj"), V_thalo, F_thalo, S_thalo, pivot=(0, 0, 0), crease_deg=70.0)
    write_palette_obj(os.path.join(out_dir, "Part_ChestHeart.obj"), V_heart, F_heart, S_heart, pivot=(0, 0, 0), crease_deg=60.0)

    # 7. EmotionFX upright billboard quad
    fx_half = 0.25
    fx_v = np.array([[-fx_half, 0.0, 0.0], [fx_half, 0.0, 0.0], [fx_half, fx_half * 2.0, 0.0], [-fx_half, fx_half * 2.0, 0.0]], dtype=np.float32)
    fx_uv = np.array([[0.0, 0.0], [1.0, 0.0], [1.0, 1.0], [0.0, 1.0]], dtype=np.float32)
    write_uv_obj(os.path.join(out_dir, "Part_EmotionFX.obj"), fx_v, [[0, 1, 2, 3]], fx_uv)

    H = float(V[:, 1].max() - V[:, 1].min())
    W = float(V[:, 0].max() - V[:, 0].min())
    D = float(V[:, 2].max() - V[:, 2].min())

    angel_halo_pos = np.array([0.0, H + 0.095, float(head_ctr[2]) + 0.020], dtype=np.float32)
    tail_halo_pos  = np.array([float(V_tail[:, 0].mean()), float(V_tail[:, 1].max()) + 0.010, float(V_tail[:, 2].min()) - 0.032], dtype=np.float32)
    chest_heart_pos = np.array([0.0, float(bow_rot[1]) - 0.055, float(bow_rot[2]) + 0.115], dtype=np.float32)
    fx_pos = np.array([0.0, H + 0.065, float(head_ctr[2]) + 0.01], dtype=np.float32)

    manifest = {
        "creature": "Rongrongmin",
        "height_meters": round(H, 4),
        "width_meters": round(W, 4),
        "depth_meters": round(D, 4),
        "hover_base_y": 0.30,
        "pivots_unity_lh": {
            "EarL": to_unity_lh(earL_pivot),
            "EarR": to_unity_lh(earR_pivot),
            "Tail": to_unity_lh(tail_pivot),
            "EyeL": to_unity_lh(eyeL_pivot),
            "EyeR": to_unity_lh(eyeR_pivot),
            "AngelHalo": to_unity_lh(angel_halo_pos),
            "TailHalo": to_unity_lh(tail_halo_pos),
            "ChestHeart": to_unity_lh(chest_heart_pos),
            "EmotionFX": to_unity_lh(fx_pos),
        },
        "counts": {
            "Body_faces": len(F_body), "Body_caps": caps_body,
            "EarL_faces": len(F_earL), "EarL_caps": caps_earL,
            "EarR_faces": len(F_earR), "EarR_caps": caps_earR,
            "Tail_faces": len(F_tail), "Tail_caps": caps_tail,
            "EyeL_faces": len(F_eyeL), "EyeR_faces": len(F_eyeR),
            "Nose_faces": len(F_nose), "Bow_faces": len(bow_F_list),
            "Collar_faces_extracted": len(collar_faces),
        }
    }
    with open(os.path.join(out_dir, "rig_manifest.json"), "w", encoding="utf-8") as mf:
        json.dump(manifest, mf, indent=2)

    print(f"RONGRONGMIN_PROCESSED_OK -> {out_dir}")
    print(f"  Size: W={W:.3f}m H={H:.3f}m D={D:.3f}m | Counts: {manifest['counts']}")
    print(f"  Unity LH Pivots: {manifest['pivots_unity_lh']}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--obj", default="UnityProject/Assets/_Project/Art/Models/Characters/Rongrongmin/RawBaseline/Mesh_Rongrongmin_RawTripo.obj")
    parser.add_argument("--tex", default="UnityProject/Assets/_Project/Art/Models/Characters/Rongrongmin/RawBaseline/Tex_Rongrongmin_RawTripo.jpg")
    parser.add_argument("--out", default="UnityProject/Assets/_Project/Art/Models/Characters/Rongrongmin")
    parser.add_argument("--height", type=float, default=0.58)
    args = parser.parse_args()
    process_rongrongmin(args.obj, args.tex, args.out, args.height)
