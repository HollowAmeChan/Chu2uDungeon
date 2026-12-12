#!/usr/bin/env python3
r"""
Tripo Smart Mesh P2 -> Articulated Ghost-Flame Lamb Pipeline for Yuzhuling
(雨烛灵 · 26期柚雨 Kioi 粉丝 · 鬼火角幽灵小羊).

Outputs under UnityProject/Assets/_Project/Art/Models/Characters/Yuzhuling/:
  - Part_Body.obj         : Full New Look icy-white wool hood cloak + scalloped cape + inner face dome +
                            4-flower chest garland + center cross + leaves (Palette UV, Profile 0.25, Cull Off)
  - Part_Body_Classic.obj : Classic 5f08c6c3 minimalist cloak + inner face dome + crisp blue-gray small chest cross ONLY
  - Part_EarL.obj         : Floppy lamb ear L (x_obj > 0, pivoted at hood ear base for 12 FPS twitch)
  - Part_EarR.obj         : Floppy lamb ear R (x_obj < 0, pivoted at hood ear base for 12 FPS twitch)
  - Part_EarFlower.obj    : 4-petal white/sky-blue flower hairclip mounted under EarRPivot (Standard & FlameBoss only!)
  - Part_HornL.obj        : Spiral ghost-flame horn L (x_obj > 0, vertical UV v in [0..1], Profile 0.50 Chu2u/YuzhulingFlameHorn)
  - Part_HornR.obj        : Spiral ghost-flame horn R (x_obj < 0, vertical UV v in [0..1], Profile 0.50 Chu2u/YuzhulingFlameHorn)
  - Part_RibbonL.obj      : Lower white hem ribbon L (x_obj > 0, pivoted at cape hem root for 12 FPS PixelSpringBone)
  - Part_RibbonR.obj      : Lower white hem ribbon R (x_obj < 0, pivoted at cape hem root for 12 FPS PixelSpringBone)
  - Part_FacePlate.obj    : Conformal curved facial patch (+8.5mm outward) calibrated 1:1 to 4x2 FacePlate atlas
  - Part_WispOrb.obj      : Procedural watertight 3D swirling teardrop ghost-flame wisp for FlameBoss (Profile 0.50)
  - Part_EmotionFX.obj    : Upright billboard quad above horns for 6-frame 12 FPS WispFX
  - rig_manifest.json     : Exact dimensions, hover base, Unity LH pivots & ribbon spring tips
"""

import argparse
import json
import math
import os
from collections import defaultdict, deque
import numpy as np
from PIL import Image

# 16-Color Wool/Garland/Ribbon Palette Slots (matches Tools/generate_yuzhuling_assets.py)
IDX_WOOL_MAIN     = 0
IDX_WOOL_SHADE    = 1
IDX_WOOL_HI       = 2
IDX_FACE_CREAM    = 3
IDX_FACE_EDGE     = 4
IDX_FLOWER_PETAL  = 5
IDX_FLOWER_CENTER = 6
IDX_CROSS_BLUE    = 7
IDX_LEAF_BLUE     = 8
IDX_RIBBON_WHITE  = 9
IDX_RIBBON_SHADE  = 10
IDX_EAR_INNER     = 11


def to_unity_lh(p):
    return [round(-float(p[0]), 5), round(float(p[1]), 5), round(float(p[2]), 5)]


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


def cap_open_boundary_loops(V_list, faces_list, face_slots=None, cap_slot=IDX_WOOL_SHADE):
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


def write_palette_obj(out_path, V, faces, face_slots, pivot=(0.0, 0.0, 0.0), crease_deg=54.0):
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
        f.write(f"# Chu2uDungeon Yuzhuling Palette Part: {os.path.basename(out_path)}\n")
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


def write_uv_obj(out_path, V, faces, uvs, pivot=(0.0, 0.0, 0.0), outward_center=None, crease_deg=75.0):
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
        f.write(f"# Chu2uDungeon Yuzhuling UV Part: {os.path.basename(out_path)}\n")
        for x, y, z in V_arr:
            f.write(f"v {x:.6f} {y:.6f} {z:.6f}\n")
        for u, v in uvs:
            f.write(f"vt {u:.6f} {v:.6f}\n")
        for nx, ny, nz in vn:
            f.write(f"vn {nx:.6f} {ny:.6f} {nz:.6f}\n")
        for fa in faces:
            f.write("f " + " ".join(f"{vi+1}/{vi+1}/{vi+1}" for vi in fa) + "\n")


def build_ghost_wisp_orb(radius=0.056, height=0.165, n_rings=10, n_seg=12):
    """Builds a watertight swirling teardrop ghost-flame wisp with UV.y in [0..1] for Chu2u/YuzhulingFlameHorn."""
    V = []
    UV = []
    # Bottom pole
    V.append([0.0, -radius * 0.85, 0.0])
    UV.append([0.5, 0.0])

    # Intermediate rings from plump orb bottom to swirling flickered flame tip!
    for j in range(1, n_rings):
        t = j / float(n_rings)  # 0..1
        y = -radius * 0.85 + t * height
        # Plump flame teardrop profile
        if t < 0.38:
            ang = (t / 0.38) * (0.5 * math.pi)
            r = radius * math.sin(ang)
        else:
            u = (t - 0.38) / 0.62
            r = radius * ((1.0 - u) ** 1.35) * (1.0 + 0.14 * math.sin(u * math.pi * 2.0))
        # Subtle graceful flame S-flicker toward tip
        sway_x = math.sin(t * math.pi * 1.45) * radius * 0.34 * (t ** 1.6)
        sway_z = math.cos(t * math.pi * 1.20) * radius * 0.18 * (t ** 1.8)
        for i in range(n_seg):
            th = 2.0 * math.pi * i / n_seg
            V.append([sway_x + r * math.cos(th), y, sway_z + r * math.sin(th)])
            UV.append([i / float(n_seg), t])

    # Top flame tip pole
    top_idx = len(V)
    V.append([math.sin(math.pi * 1.45) * radius * 0.38, -radius * 0.85 + height, -radius * 0.16])
    UV.append([0.5, 1.0])

    V_arr = np.array(V, dtype=np.float32)
    UV_arr = np.array(UV, dtype=np.float32)
    faces = []

    # Consistent CCW outward winding around the swayed centerline (guaranteed 0 inconsistent half-edges!):
    # Note: ring angle th increases from +X toward +Z (in RH coords, (cos th, 0, sin th) goes clockwise when viewed from +Y,
    # so [r0+i, r1+i, r1+ni, r0+ni] has outward normal +r!).
    # Bottom cap fan (outward = -Y)
    for i in range(n_seg):
        ni = (i + 1) % n_seg
        faces.append([0, 1 + i, 1 + ni])

    # Side rings (outward = radial away from centerline)
    for j in range(n_rings - 2):
        r0 = 1 + j * n_seg
        r1 = 1 + (j + 1) * n_seg
        for i in range(n_seg):
            ni = (i + 1) % n_seg
            faces.append([r0 + i, r1 + i, r1 + ni, r0 + ni])

    # Top cap fan (outward = +Y)
    last_r = 1 + (n_rings - 2) * n_seg
    for i in range(n_seg):
        ni = (i + 1) % n_seg
        faces.append([top_idx, last_r + ni, last_r + i])

    # Flip all faces uniformly if signed volume is negative
    if signed_volume(V_arr, faces) < 0.0:
        faces = [list(reversed(fa)) for fa in faces]

    return V_arr, faces, UV_arr


def process_yuzhuling(raw_obj, raw_tex, out_dir, target_height=0.66):
    os.makedirs(out_dir, exist_ok=True)
    V_raw, UV, faces, face_uvs = load_obj_rotated_plus_z(raw_obj)
    tex = np.array(Image.open(raw_tex).convert("RGB"))
    th, tw, _ = tex.shape

    # Normalize height (ribbon tips to flame-horn tips = target_height), center X/Z
    ymin, ymax = float(V_raw[:, 1].min()), float(V_raw[:, 1].max())
    scale = target_height / max(1e-5, ymax - ymin)
    V = np.empty_like(V_raw, dtype=np.float32)
    V[:, 0] = V_raw[:, 0] * scale
    V[:, 1] = (V_raw[:, 1] - ymin) * scale
    V[:, 2] = V_raw[:, 2] * scale
    V[:, 0] -= 0.5 * (float(V[:, 0].min()) + float(V[:, 0].max()))
    V[:, 2] -= 0.5 * (float(V[:, 2].min()) + float(V[:, 2].max()))

    comps, v2c = find_connected_components(len(V), faces)
    comp_faces = defaultdict(list)
    for fi, fa in enumerate(faces):
        comp_faces[v2c[fa[0]]].append(fi)

    face_rgb = np.zeros((len(faces), 3), dtype=np.float32)
    face_ctr = np.zeros((len(faces), 3), dtype=np.float32)
    for fi, fa in enumerate(faces):
        face_ctr[fi] = V[fa].mean(axis=0)
        u = np.mean([UV[ti][0] for ti in face_uvs[fi]])
        v = 1.0 - np.mean([UV[ti][1] for ti in face_uvs[fi]])
        face_rgb[fi] = tex[int(np.clip(v * (th - 1), 0, th - 1)), int(np.clip(u * (tw - 1), 0, tw - 1))]

    # Classify Tripo components robustly by spatial position & count (independent of small count order shifts!)
    # Known layout after +90 deg Y rotation (front = +Z, left = +X, right = -X):
    #   Comp 0: Main cloak + ears + bottom ribbons
    #   Face dome: wide single component around y ~ 0.34, z > 0.08, |x_center| < 0.03, faces ~ 90..150
    #   Horns (2): y_center > 0.52 (near top!), |x_center| ~ 0.08..0.12
    #   Ear flower clip (1): y_center > 0.42, |x_center| > 0.14
    #   Baked eyes (2): small (~20 faces) dark blue discs at y ~ 0.33, |x| ~ 0.08, z > 0.14
    #   Baked mouth (1): small (~48 faces) dark blue at y ~ 0.31, |x| < 0.02, z > 0.16
    #   Chest cross (4 tiny petals at |x| < 0.03, y ~ 0.17..0.23)
    #   Garland flowers & leaves (remaining components at y ~ 0.15..0.26)
    horn_cids = []
    ear_flower_cids = []
    face_dome_cids = []
    baked_face_cids = []
    cross_cids = []
    garland_flower_cids = []
    garland_leaf_cids = []

    for cid in range(1, len(comps)):
        pts = V[comps[cid]]
        ctr = pts.mean(axis=0)
        n_f = len(comp_faces[cid])
        mrgb = np.mean([face_rgb[fi] for fi in comp_faces[cid]], axis=0)
        if ctr[1] > 0.50:
            horn_cids.append(cid)
        elif ctr[1] > 0.40 and abs(ctr[0]) > 0.13:
            ear_flower_cids.append(cid)
        elif ctr[1] > 0.27 and abs(ctr[0]) < 0.04 and n_f >= 80:
            face_dome_cids.append(cid)
        elif ctr[1] > 0.27 and (mrgb[0] < 165.0 or n_f <= 65):
            baked_face_cids.append(cid)
        elif ctr[1] <= 0.27 and abs(ctr[0]) < 0.022 and n_f <= 40:
            cross_cids.append(cid)
        elif ctr[1] <= 0.27 and n_f >= 120:
            garland_flower_cids.append(cid)
        else:
            garland_leaf_cids.append(cid)

    print(f"Classified comps: horns={horn_cids}, ear_flower={ear_flower_cids}, face_dome={face_dome_cids}, "
          f"baked_discard={baked_face_cids}, cross={cross_cids}, garland_flowers={garland_flower_cids}, leaves={garland_leaf_cids}")

    # 1. Split Comp 0 into CloakBody, EarL (x_obj > 0), EarR (x_obj < 0), RibbonL (x_obj > 0), RibbonR (x_obj < 0)!
    c0_faces = comp_faces[0]
    earL_cands = [fi for fi in c0_faces if face_ctr[fi, 0] > 0.190 and face_ctr[fi, 1] > 0.280]
    earR_cands = [fi for fi in c0_faces if face_ctr[fi, 0] < -0.190 and face_ctr[fi, 1] > 0.280]
    earL_faces = set(largest_face_cluster(faces, earL_cands))
    earR_faces = set(largest_face_cluster(faces, earR_cands))

    # Lower double ribbons sit strictly below y = 0.128m (scaled from raw y ~ 0.185) split by x_obj > 0 / < 0!
    ribL_cands = [fi for fi in c0_faces if face_ctr[fi, 1] < 0.126 and face_ctr[fi, 0] > 0.005]
    ribR_cands = [fi for fi in c0_faces if face_ctr[fi, 1] < 0.126 and face_ctr[fi, 0] < -0.005]
    ribL_faces = set(largest_face_cluster(faces, ribL_cands))
    ribR_faces = set(largest_face_cluster(faces, ribR_cands))

    cloak_faces = [
        fi for fi in c0_faces
        if fi not in earL_faces and fi not in earR_faces and fi not in ribL_faces and fi not in ribR_faces
    ]

    # Assign 16-color wool/flower/garland/ribbon slots cleanly!
    face_slots = [IDX_WOOL_MAIN] * len(faces)
    for fi in cloak_faces:
        r, g, b = face_rgb[fi]
        lum = 0.3 * r + 0.59 * g + 0.11 * b
        if face_ctr[fi, 1] > 0.48:
            face_slots[fi] = IDX_WOOL_HI
        elif lum < 192.0 or (face_ctr[fi, 1] < 0.16):
            face_slots[fi] = IDX_WOOL_SHADE
        else:
            face_slots[fi] = IDX_WOOL_MAIN
    for fi in list(earL_faces) + list(earR_faces):
        fns_i = compute_face_normals(V, [faces[fi]])[0]
        if fns_i[1] < -0.35:
            face_slots[fi] = IDX_EAR_INNER
        else:
            face_slots[fi] = IDX_WOOL_MAIN
    for fi in list(ribL_faces) + list(ribR_faces):
        fns_i = compute_face_normals(V, [faces[fi]])[0]
        face_slots[fi] = IDX_RIBBON_SHADE if fns_i[2] < -0.1 else IDX_RIBBON_WHITE
    for cid in face_dome_cids:
        for fi in comp_faces[cid]:
            face_slots[fi] = IDX_FACE_CREAM
    for cid in cross_cids:
        for fi in comp_faces[cid]:
            face_slots[fi] = IDX_CROSS_BLUE
    for cid in garland_leaf_cids:
        for fi in comp_faces[cid]:
            face_slots[fi] = IDX_LEAF_BLUE
    for cid in garland_flower_cids + ear_flower_cids:
        pts_c = V[comps[cid]].mean(axis=0)
        for fi in comp_faces[cid]:
            dist_xy = math.hypot(float(face_ctr[fi, 0] - pts_c[0]), float(face_ctr[fi, 1] - pts_c[1]))
            face_slots[fi] = IDX_FLOWER_CENTER if dist_xy < 0.015 else IDX_FLOWER_PETAL

    # 2. Extract & Export Part_Body.obj (Full New Look: cloak + face dome + 4 flowers + leaves + cross)
    full_body_faces = list(cloak_faces)
    for cid in face_dome_cids + garland_flower_cids + garland_leaf_cids + cross_cids:
        full_body_faces.extend(comp_faces[cid])
    V_body, F_body, S_body, caps_body = extract_submesh(V, faces, full_body_faces, face_slots=face_slots, cap_slot=IDX_WOOL_SHADE)
    write_palette_obj(os.path.join(out_dir, "Part_Body.obj"), V_body, F_body, S_body, pivot=(0, 0, 0), crease_deg=54.0)

    # 3. Extract & Export Part_Body_Classic.obj (Minimalist Classic 5f08c6c3: cloak + face dome + bold chest cross ONLY!)
    classic_V = V.copy()
    if cross_cids:
        cross_verts = [vi for cid in cross_cids for vi in comps[cid]]
        cross_ctr = classic_V[cross_verts].mean(axis=0)
        for vi in cross_verts:
            # Make minimalist cross slightly bolder (1.25x) and proud (+3mm) for crisp 53 px/m readability!
            classic_V[vi] = cross_ctr + (classic_V[vi] - cross_ctr) * np.array([1.25, 1.25, 1.15], dtype=np.float32) + np.array([0.0, -0.006, 0.003], dtype=np.float32)
    classic_body_faces = list(cloak_faces)
    for cid in face_dome_cids + cross_cids:
        classic_body_faces.extend(comp_faces[cid])
    V_cls, F_cls, S_cls, caps_cls = extract_submesh(classic_V, faces, classic_body_faces, face_slots=face_slots, cap_slot=IDX_WOOL_SHADE)
    write_palette_obj(os.path.join(out_dir, "Part_Body_Classic.obj"), V_cls, F_cls, S_cls, pivot=(0, 0, 0), crease_deg=54.0)

    # 4. Extract & Export Lamb Ears (Part_EarL, Part_EarR) + Ear Flower Clip (Part_EarFlower)
    V_earL, F_earL, S_earL, caps_earL = extract_submesh(V, faces, list(earL_faces), face_slots=face_slots, cap_slot=IDX_WOOL_SHADE)
    V_earR, F_earR, S_earR, caps_earR = extract_submesh(V, faces, list(earR_faces), face_slots=face_slots, cap_slot=IDX_WOOL_SHADE)
    earL_pivot = np.array([float(np.percentile(V_earL[:, 0], 10)), float(np.percentile(V_earL[:, 1], 72)), float(np.mean(V_earL[:, 2]))], dtype=np.float32)
    earR_pivot = np.array([float(np.percentile(V_earR[:, 0], 90)), float(np.percentile(V_earR[:, 1], 72)), float(np.mean(V_earR[:, 2]))], dtype=np.float32)
    # Tuck ear bases slightly inward (-/+5mm) so 12 FPS twitching never exposes a gap
    V_earL[:, 0] -= 0.005
    V_earR[:, 0] += 0.005
    write_palette_obj(os.path.join(out_dir, "Part_EarL.obj"), V_earL, F_earL, S_earL, pivot=earL_pivot, crease_deg=56.0)
    write_palette_obj(os.path.join(out_dir, "Part_EarR.obj"), V_earR, F_earR, S_earR, pivot=earR_pivot, crease_deg=56.0)

    # Ear flower clip (sits on earR side x_obj < 0; export relative to earR_pivot or earL_pivot depending on side!)
    ef_faces = [fi for cid in ear_flower_cids for fi in comp_faces[cid]]
    V_ef, F_ef, S_ef, _ = extract_submesh(V, faces, ef_faces, face_slots=face_slots)
    ef_on_left = float(V_ef[:, 0].mean()) > 0.0 if len(V_ef) > 0 else False
    ef_parent_piv = earL_pivot if ef_on_left else earR_pivot
    write_palette_obj(os.path.join(out_dir, "Part_EarFlower.obj"), V_ef, F_ef, S_ef, pivot=ef_parent_piv, crease_deg=48.0)

    # 5. Extract & Export Twin Ghost-Flame Horns (Part_HornL x_obj > 0, Part_HornR x_obj < 0) with vertical UV v in [0..1]!
    assert len(horn_cids) == 2, f"Expected 2 horn components, got {horn_cids}"
    h0_x = float(V[comps[horn_cids[0]], 0].mean())
    h1_x = float(V[comps[horn_cids[1]], 0].mean())
    hornL_cid, hornR_cid = (horn_cids[0], horn_cids[1]) if h0_x >= h1_x else (horn_cids[1], horn_cids[0])

    def export_horn(cid, out_name):
        Vh, Fh, _, _ = extract_submesh(V, faces, comp_faces[cid])
        ymin_h, ymax_h = float(Vh[:, 1].min()), float(Vh[:, 1].max())
        piv = np.array([float(Vh[:, 0].mean()), ymin_h + (ymax_h - ymin_h) * 0.12, float(Vh[:, 2].mean())], dtype=np.float32)
        uv_h = np.zeros((len(Vh), 2), dtype=np.float32)
        uv_h[:, 0] = 0.5
        uv_h[:, 1] = np.clip((Vh[:, 1] - ymin_h) / max(1e-5, ymax_h - ymin_h), 0.0, 1.0)
        write_uv_obj(os.path.join(out_dir, out_name), Vh, Fh, uv_h, pivot=piv)
        return piv, len(Fh)

    hornL_pivot, hornL_fc = export_horn(hornL_cid, "Part_HornL.obj")
    hornR_pivot, hornR_fc = export_horn(hornR_cid, "Part_HornR.obj")

    # 6. Extract & Export Dual White Hem Ribbons (Part_RibbonL, Part_RibbonR) for 12 FPS PixelSpringBone!
    V_ribL, F_ribL, S_ribL, caps_ribL = extract_submesh(V, faces, list(ribL_faces), face_slots=face_slots, cap_slot=IDX_RIBBON_SHADE)
    V_ribR, F_ribR, S_ribR, caps_ribR = extract_submesh(V, faces, list(ribR_faces), face_slots=face_slots, cap_slot=IDX_RIBBON_SHADE)
    # Pivot right at top attachment under scalloped cape!
    ribL_top_pts = V_ribL[V_ribL[:, 1] >= np.percentile(V_ribL[:, 1], 85)]
    ribR_top_pts = V_ribR[V_ribR[:, 1] >= np.percentile(V_ribR[:, 1], 85)]
    ribL_pivot = np.array([float(ribL_top_pts[:, 0].mean()), float(V_ribL[:, 1].max()), float(ribL_top_pts[:, 2].mean())], dtype=np.float32)
    ribR_pivot = np.array([float(ribR_top_pts[:, 0].mean()), float(V_ribR[:, 1].max()), float(ribR_top_pts[:, 2].mean())], dtype=np.float32)
    # Gently elongate dangling ribbons downward (1.42x) so twin white spring ribbons read crisply at 53 px/m!
    V_ribL[:, 1] = ribL_pivot[1] - (ribL_pivot[1] - V_ribL[:, 1]) * 1.42 + 0.006
    V_ribR[:, 1] = ribR_pivot[1] - (ribR_pivot[1] - V_ribR[:, 1]) * 1.42 + 0.006
    ribL_tip_rel = np.array([float(V_ribL[:, 0].mean()) - ribL_pivot[0], float(V_ribL[:, 1].min()) - ribL_pivot[1], float(V_ribL[:, 2].mean()) - ribL_pivot[2]], dtype=np.float32)
    ribR_tip_rel = np.array([float(V_ribR[:, 0].mean()) - ribR_pivot[0], float(V_ribR[:, 1].min()) - ribR_pivot[1], float(V_ribR[:, 2].mean()) - ribR_pivot[2]], dtype=np.float32)
    write_palette_obj(os.path.join(out_dir, "Part_RibbonL.obj"), V_ribL, F_ribL, S_ribL, pivot=ribL_pivot, crease_deg=48.0)
    write_palette_obj(os.path.join(out_dir, "Part_RibbonR.obj"), V_ribR, F_ribR, S_ribR, pivot=ribR_pivot, crease_deg=48.0)

    # 7. Build Conformal Curved Part_FacePlate.obj hugging Comp 8 (inner face dome)
    fd_pts = V[[vi for cid in face_dome_cids for vi in comps[cid]]]
    fd_ctr = fd_pts.mean(axis=0)
    # Match original baked eyes width/height cleanly inside the face window!
    half_w = min(0.145, (float(fd_pts[:, 0].max()) - float(fd_pts[:, 0].min())) * 0.45)
    plate_h = (half_w * 2.0) / 1.46
    y_mid = float(fd_ctr[1]) - 0.004
    y_bot = y_mid - plate_h * 0.50
    y_top = y_mid + plate_h * 0.50

    nx, ny = 10, 8
    mp_v, mp_uv = [], []
    for j in range(ny + 1):
        vf = j / float(ny)
        y = y_bot + (y_top - y_bot) * vf
        for i in range(nx + 1):
            uf = i / float(nx)
            x = -half_w + (2.0 * half_w) * uf
            dxy = np.hypot(fd_pts[:, 0] - x, fd_pts[:, 1] - y)
            k = min(8, len(dxy))
            near = np.argpartition(dxy, k - 1)[:k]
            w = 1.0 / (dxy[near] + 0.015) ** 1.4
            z_surf = float(np.sum(fd_pts[near, 2] * w) / np.sum(w))
            edge_lift = 0.0020 * ((abs(uf - 0.5) * 2.0) ** 2 + (abs(vf - 0.5) * 2.0) ** 2)
            mp_v.append([x, y, z_surf + 0.0090 + edge_lift])
            mp_uv.append([uf, vf])
    mp_faces = []
    for j in range(ny):
        for i in range(nx):
            a = j * (nx + 1) + i
            mp_faces.append([a, a + 1, a + (nx + 1) + 1, a + (nx + 1)])
    face_out_ctr = np.array([0.0, y_mid, float(fd_ctr[2]) - 0.14], dtype=np.float32)
    write_uv_obj(os.path.join(out_dir, "Part_FacePlate.obj"), np.array(mp_v, dtype=np.float32), mp_faces, np.array(mp_uv, dtype=np.float32), outward_center=face_out_ctr)

    # 8. Procedural FlameBoss Ghost-Flame Wisp Orb (Part_WispOrb.obj)
    V_wisp, F_wisp, UV_wisp = build_ghost_wisp_orb(radius=0.056, height=0.168, n_rings=10, n_seg=12)
    inc, oe = check_manifold(F_wisp)
    vol = signed_volume(V_wisp, F_wisp)
    assert inc == 0 and oe == 0 and vol > 0.0, f"WispOrb failed manifold check: inc={inc}, open={oe}, vol={vol}"
    write_uv_obj(os.path.join(out_dir, "Part_WispOrb.obj"), V_wisp, F_wisp, UV_wisp, pivot=(0, 0, 0))

    # 9. EmotionFX upright billboard quad above horns
    fx_half = 0.25
    fx_v = np.array([[-fx_half, 0.0, 0.0], [fx_half, 0.0, 0.0], [fx_half, fx_half * 2.0, 0.0], [-fx_half, fx_half * 2.0, 0.0]], dtype=np.float32)
    fx_uv = np.array([[0.0, 0.0], [1.0, 0.0], [1.0, 1.0], [0.0, 1.0]], dtype=np.float32)
    write_uv_obj(os.path.join(out_dir, "Part_EmotionFX.obj"), fx_v, [[0, 1, 2, 3]], fx_uv)

    H = float(V[:, 1].max() - V[:, 1].min())
    W = float(V[:, 0].max() - V[:, 0].min())
    D = float(V[:, 2].max() - V[:, 2].min())

    wispL_pos = np.array([ 0.34, 0.44, 0.06], dtype=np.float32)
    wispR_pos = np.array([-0.34, 0.40, 0.04], dtype=np.float32)
    fx_pos    = np.array([ 0.00, H - 0.02, 0.02], dtype=np.float32)

    manifest = {
        "creature": "Yuzhuling",
        "height_meters": round(H, 4),
        "width_meters": round(W, 4),
        "depth_meters": round(D, 4),
        "hover_base_y": 0.23,
        "ear_flower_on_ear_l": ef_on_left,
        "pivots_unity_lh": {
            "EarL": to_unity_lh(earL_pivot),
            "EarR": to_unity_lh(earR_pivot),
            "HornL": to_unity_lh(hornL_pivot),
            "HornR": to_unity_lh(hornR_pivot),
            "RibbonL": to_unity_lh(ribL_pivot),
            "RibbonR": to_unity_lh(ribR_pivot),
            "RibbonL_SpringTip": to_unity_lh(ribL_tip_rel),
            "RibbonR_SpringTip": to_unity_lh(ribR_tip_rel),
            "WispL": to_unity_lh(wispL_pos),
            "WispR": to_unity_lh(wispR_pos),
            "EmotionFX": to_unity_lh(fx_pos),
        },
        "counts": {
            "Body_faces": len(F_body), "Body_caps": caps_body,
            "BodyClassic_faces": len(F_cls), "BodyClassic_caps": caps_cls,
            "EarL_faces": len(F_earL), "EarR_faces": len(F_earR),
            "EarFlower_faces": len(F_ef),
            "HornL_faces": hornL_fc, "HornR_faces": hornR_fc,
            "RibbonL_faces": len(F_ribL), "RibbonR_faces": len(F_ribR),
            "WispOrb_faces": len(F_wisp),
        }
    }
    with open(os.path.join(out_dir, "rig_manifest.json"), "w", encoding="utf-8") as mf:
        json.dump(manifest, mf, indent=2)

    print(f"YUZHULING_PROCESSED_OK -> {out_dir}")
    print(f"  Size: W={W:.3f}m H={H:.3f}m D={D:.3f}m | Counts: {manifest['counts']}")
    print(f"  Unity LH Pivots: {manifest['pivots_unity_lh']}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--obj", default="UnityProject/Assets/_Project/Art/Models/Characters/Yuzhuling/RawBaseline/Mesh_Yuzhuling_RawTripo.obj")
    parser.add_argument("--tex", default="UnityProject/Assets/_Project/Art/Models/Characters/Yuzhuling/RawBaseline/Tex_Yuzhuling_RawTripo.jpg")
    parser.add_argument("--out", default="UnityProject/Assets/_Project/Art/Models/Characters/Yuzhuling")
    parser.add_argument("--height", type=float, default=0.66)
    args = parser.parse_args()
    process_yuzhuling(args.obj, args.tex, args.out, args.height)
