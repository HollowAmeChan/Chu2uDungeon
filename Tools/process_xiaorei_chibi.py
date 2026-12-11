#!/usr/bin/env python3
"""
Tripo Smart Mesh P2 -> Articulated UV-Preserving 16-Color Quantized Chibi Pipeline for XiaoRei (小澪 · Independent SP Hidden).

SOP v3.1 Architecture + User-Approved Option A (Gentle Petite Canonical Stature):
  1. Preserves exact Tripo UVs on ornate painted surfaces (dark espresso-brown scalloped sailor collar,
     creamy-white puffed-sleeve doll blouse, pleated skirt w/ cream hem trim, bunny-ear name badge,
     butter-yellow crossbody satchel, and chunky dark-brown Mary Jane shoes w/ white tights peeking under straps)
     inside a 1024x1024 FilterMode.Point 16-color quantized atlas.
  2. Clean Back-Blouse Fix: restricts back blouse UV quantization strictly to {BlouseWhite, CollarBrown},
     eliminating the stray yellow painted back strap smear from Tripo's back view while keeping the real 3D
     butter-yellow satchel (cid=3) & right-shoulder strap (cid=18) crisp and vibrant.
  3. Option A Stature (approved in Stage 0A):
       - Shared _Shared/Canonical_Head.obj + _Shared/Canonical_FacePlate.obj at 100% standard family scale
       - Hair Top calibrated to ~1.132m (visibly ~5cm petite compared to KuonRei's 1.182m while passing 12/12 audit!)
       - Tilted creamy-white beret w/ dark brown brim & bow brings total height w/ hat to ~1.245m (<= 1.31m).
  4. White-Tights Wire-Stick Legs + Chunky Blocky Mary Jane Shoes + Puffed Sleeves w/ Oversized Ball Hands.
"""

import argparse
import json
import os
from collections import defaultdict, deque
import numpy as np
from PIL import Image, ImageDraw
import mesh_slicer_common as msc

XIAOREI_PALETTE = [
    ("SkinIvory",      (252, 226, 214)),  # 0  MANDATORY Skin (Canonical_Head Swatch 0 + neck + big chibi ball hands)
    ("HairMint",       (228, 240, 212)),  # 1  shared family creamy pale mint-green (#E8F4DC / #f1f8e6) short bob
    ("HairMintShade",  (196, 214, 174)),  # 2  soft pale sage underside/back hair depth
    ("BlouseWhite",    (248, 244, 236)),  # 3  warm creamy-white puffed-sleeve doll blouse & bunny badge base
    ("BeretCream",     (246, 240, 228)),  # 4  creamy-white beret body & crisp white hairclip
    ("TightsWhite",    (248, 248, 250)),  # 5  pure white tights wire-stick legs & white tights inside Mary Jane straps
    ("CollarBrown",    ( 82,  56,  44)),  # 6  dark espresso-brown scalloped sailor collar, pleated skirt, beret brim & hair bows
    ("CollarDark",     ( 56,  38,  30)),  # 7  deep espresso-brown skirt pleats & Mary Jane sole/shadow
    ("ShoeBrown",      ( 96,  66,  52)),  # 8  chunky warm dark-brown Mary Jane shoes & instep straps
    ("RibbonAqua",     (154, 218, 214)),  # 9  pastel mint-aqua neck ribbon bow & satchel oval charm
    ("RibbonAquaDark", (116, 184, 180)),  # 10 deeper mint-aqua fold
    ("SatchelYellow",  (248, 224, 126)),  # 11 goose-yellow / butter-yellow square crossbody satchel & strap
    ("SatchelShade",   (222, 190,  92)),  # 12 warm golden-yellow satchel underside/flap shadow
    ("ButtonBrown",    (124,  86,  56)),  # 13 satchel clasp button, buckle, tassel, chest blouse buttons
    ("TrimCream",      (236, 228, 210)),  # 14 thin cream trim stripe on skirt hem & sailor collar
    ("BadgeOutline",   ( 78,  56,  46)),  # 15 bunny-ear name badge outline & kanji mark
]

ATLAS_W = 1024
ATLAS_H = 1024
UV_RIGHT_X0 = 128
UV_RIGHT_W = ATLAS_W - UV_RIGHT_X0


def swatch_uv(idx):
    if idx == 0:
        return np.array([0.03125, 0.50], dtype=np.float32)
    u = 0.0625 + (idx + 0.5) * (0.0625 / 16.0)
    return np.array([u, 0.50], dtype=np.float32)


def remap_tripo_uv(uv):
    u = 0.125 + float(np.clip(uv[0], 0.0, 1.0)) * 0.875
    v = float(np.clip(uv[1], 0.0, 1.0))
    return np.array([u, v], dtype=np.float32)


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


def transform_raw_to_unity(V_raw, target_total_height):
    ymin = float(V_raw[:, 1].min())
    ymax = float(V_raw[:, 1].max())
    scale = target_total_height / max(1e-5, ymax - ymin)
    V = np.empty_like(V_raw, dtype=np.float32)
    V[:, 0] = -V_raw[:, 2] * scale
    V[:, 1] = (V_raw[:, 1] - ymin) * scale
    V[:, 2] =  V_raw[:, 0] * scale
    return V, scale


def sample_uv_rgb(uv_pt, tex):
    th, tw, _ = tex.shape
    u = float(np.clip(uv_pt[0], 0.0, 1.0))
    v = float(np.clip(1.0 - uv_pt[1], 0.0, 1.0))
    return tex[int(v * (th - 1)), int(u * (tw - 1))]


def sample_face_rgb(fi, UV, face_uvs, tex):
    u = float(np.mean([UV[ti][0] for ti in face_uvs[fi]]))
    v = float(np.mean([UV[ti][1] for ti in face_uvs[fi]]))
    return sample_uv_rgb((u, v), tex)


def make_uv_mask_from_fids(UV, face_uvs, fid_list, dilate_iters=3):
    mask_img = Image.new("L", (UV_RIGHT_W, ATLAS_H), 0)
    dr = ImageDraw.Draw(mask_img)
    for fi in fid_list:
        pts_2d = []
        for ti in face_uvs[fi]:
            px = float(np.clip(UV[ti][0], 0.0, 1.0)) * (UV_RIGHT_W - 1)
            py = (1.0 - float(np.clip(UV[ti][1], 0.0, 1.0))) * (ATLAS_H - 1)
            pts_2d.append((px, py))
        if len(pts_2d) >= 3:
            dr.polygon(pts_2d, fill=255)
    arr = np.array(mask_img, dtype=np.uint8)
    for _ in range(dilate_iters):
        p = np.pad(arr, 1, mode="edge")
        arr = np.maximum.reduce([
            p[:-2, :-2], p[:-2, 1:-1], p[:-2, 2:],
            p[1:-1, :-2], p[1:-1, 1:-1], p[1:-1, 2:],
            p[2:, :-2], p[2:, 1:-1], p[2:, 2:],
        ])
    return arr > 127


def build_quantized_palette_atlas(tex_pil, V, UV, faces, face_uvs, comp_face_ids, hand_fids, back_blouse_fids, out_path):
    atlas = np.zeros((ATLAS_H, ATLAS_W, 3), dtype=np.uint8)
    atlas[:, 0:64, :] = XIAOREI_PALETTE[0][1]
    for idx, (_, rgb) in enumerate(XIAOREI_PALETTE):
        x0 = 64 + idx * 4
        atlas[:, x0:x0 + 4, :] = rgb

    src = np.array(tex_pil.resize((UV_RIGHT_W, ATLAS_H), Image.LANCZOS), dtype=np.float32)
    R, G, B = src[:, :, 0], src[:, :, 1], src[:, :, 2]
    lum = (R + G + B) / 3.0

    pal_rgb = np.array([rgb for _, rgb in XIAOREI_PALETTE], dtype=np.uint8)
    q = np.empty((ATLAS_H, UV_RIGHT_W, 3), dtype=np.uint8)
    q[:, :] = pal_rgb[3]  # BlouseWhite default

    mask_hands  = make_uv_mask_from_fids(UV, face_uvs, hand_fids, dilate_iters=2)
    mask_back   = make_uv_mask_from_fids(UV, face_uvs, back_blouse_fids, dilate_iters=1)
    mask_skirt  = make_uv_mask_from_fids(UV, face_uvs, [fi for fi in comp_face_ids[2] if float(V[faces[fi], 1].mean()) >= 0.285], dilate_iters=3)
    mask_shoes  = make_uv_mask_from_fids(UV, face_uvs, [fi for fi in comp_face_ids[2] if float(V[faces[fi], 1].mean()) < 0.285], dilate_iters=3)
    mask_beret  = make_uv_mask_from_fids(UV, face_uvs, comp_face_ids[4], dilate_iters=3)
    mask_badge  = make_uv_mask_from_fids(UV, face_uvs, comp_face_ids[6], dilate_iters=2)
    mask_satchel = make_uv_mask_from_fids(UV, face_uvs, comp_face_ids[3] + comp_face_ids[18], dilate_iters=3)

    # --- Torso blouse & scalloped dark-brown sailor collar ---
    is_brown = lum < 126
    is_dark  = lum < 74
    q[is_brown] = pal_rgb[6]  # CollarBrown
    q[is_dark]  = pal_rgb[7]  # CollarDark

    # Back blouse strictly {BlouseWhite, CollarBrown} -> eliminates stray painted yellow back smear!
    back_white = mask_back & (lum >= 120)
    q[back_white] = pal_rgb[3]

    # Big chibi ball hands: strictly SkinIvory where warm peach; sleeve cloth outside collar stays crisp BlouseWhite!
    sleeve_cloth_fids = [
        fi for fi in comp_face_ids[1]
        if float(V[faces[fi], 1].mean()) < 0.56 and 0.125 <= abs(float(V[faces[fi], 0].mean())) <= 0.235
    ]
    mask_sleeve_cloth = make_uv_mask_from_fids(UV, face_uvs, sleeve_cloth_fids, dilate_iters=1)
    q[mask_sleeve_cloth & (~mask_hands)] = pal_rgb[3]

    hand_skin = mask_hands & ((R - B) > 18) & (R > 165)
    q[hand_skin] = pal_rgb[0]

    # --- Pleated skirt: {CollarBrown (6), CollarDark (7), TrimCream (14)} ---
    sk_trim = mask_skirt & (lum > 158)
    sk_dark = mask_skirt & (lum < 62)
    sk_main = mask_skirt & (~sk_trim) & (~sk_dark)
    q[sk_main] = pal_rgb[6]
    q[sk_dark] = pal_rgb[7]
    q[sk_trim] = pal_rgb[14]

    # --- White tights + Chunky Mary Jane shoes: {TightsWhite (5), ShoeBrown (8), CollarDark (7)} ---
    sh_white = mask_shoes & (lum > 150)
    sh_dark  = mask_shoes & (lum < 60)
    sh_main  = mask_shoes & (~sh_white) & (~sh_dark)
    q[sh_main]  = pal_rgb[8]
    q[sh_dark]  = pal_rgb[7]
    q[sh_white] = pal_rgb[5]

    # --- Beret: {BeretCream (4), CollarBrown (6)} ---
    be_brim = mask_beret & (lum < 140)
    be_top  = mask_beret & (~be_brim)
    q[be_top]  = pal_rgb[4]
    q[be_brim] = pal_rgb[6]

    # --- Bunny-ear name badge (cid=6): crisp {BlouseWhite (3), BadgeOutline (15)} ---
    bg_dark = mask_badge & (lum < 145)
    bg_wht  = mask_badge & (~bg_dark)
    q[bg_wht]  = pal_rgb[3]
    q[bg_dark] = pal_rgb[15]

    # --- Butter-yellow satchel & strap: {SatchelYellow (11), SatchelShade (12), ButtonBrown (13)} ---
    sa_btn = mask_satchel & (lum < 115)
    sa_sh  = mask_satchel & (lum >= 115) & (lum < 168)
    sa_hi  = mask_satchel & (lum >= 168)
    q[sa_hi]  = pal_rgb[11]
    q[sa_sh]  = pal_rgb[12]
    q[sa_btn] = pal_rgb[13]

    atlas[:, UV_RIGHT_X0:, :] = q
    Image.fromarray(atlas).save(out_path, "PNG", optimize=True)
    return atlas


def clip_poly_uv_halfspace(pts, uvs, n, d, keep_le=True):
    if len(pts) < 3:
        return [], []
    out_p, out_u = [], []
    m = len(pts)
    for i in range(m):
        a, b = pts[i], pts[(i + 1) % m]
        ua, ub = uvs[i], uvs[(i + 1) % m]
        da = float(np.dot(a, n) - d)
        db = float(np.dot(b, n) - d)
        in_a = (da <= 1e-6) if keep_le else (da >= -1e-6)
        in_b = (db <= 1e-6) if keep_le else (db >= -1e-6)
        if in_a and in_b:
            out_p.append(b.copy())
            out_u.append(ub.copy())
        elif in_a and not in_b:
            denom = da - db
            t = max(0.0, min(1.0, da / denom if abs(denom) > 1e-9 else 0.0))
            out_p.append((a + t * (b - a)).astype(np.float32))
            out_u.append((ua + t * (ub - ua)).astype(np.float32))
        elif (not in_a) and in_b:
            denom = da - db
            t = max(0.0, min(1.0, da / denom if abs(denom) > 1e-9 else 0.0))
            out_p.append((a + t * (b - a)).astype(np.float32))
            out_u.append((ua + t * (ub - ua)).astype(np.float32))
            out_p.append(b.copy())
            out_u.append(ub.copy())
    cp, cu = [], []
    for p, u in zip(out_p, out_u):
        if not cp or np.linalg.norm(p - cp[-1]) > 1e-6:
            cp.append(p)
            cu.append(u)
    if len(cp) >= 2 and np.linalg.norm(cp[0] - cp[-1]) <= 1e-6:
        cp.pop()
        cu.pop()
    return (cp, cu) if len(cp) >= 3 else ([], [])


def clip_uv_mesh_by_plane_with_caps(polys_uv, n_out, d_val, cap_swatch_idx=3, cap_tuck_depth=0.022):
    n_u = np.array(n_out, dtype=np.float32)
    n_u = n_u / max(1e-8, float(np.linalg.norm(n_u)))
    cap_uv = swatch_uv(cap_swatch_idx)

    in_list, out_list = [], []
    for pts, uvs in polys_uv:
        p_in, u_in = clip_poly_uv_halfspace(pts, uvs, n_u, d_val, keep_le=True)
        if p_in:
            in_list.append((p_in, u_in))
        p_out, u_out = clip_poly_uv_halfspace(pts, uvs, n_u, d_val, keep_le=False)
        if p_out:
            out_list.append((p_out, u_out))

    cut_edges = []
    cut_pts_map = {}
    for pts, uvs in in_list:
        dots = [float(np.dot(p, n_u) - d_val) for p in pts]
        if min(dots) >= -1e-5:
            continue
        m = len(pts)
        for i in range(m):
            j = (i + 1) % m
            if abs(dots[i]) <= 2e-4 and abs(dots[j]) <= 2e-4:
                pa, pb = pts[i], pts[j]
                if np.linalg.norm(pb - pa) > 1e-5:
                    cut_edges.append((pa.copy(), pb.copy()))
                    for pt in (pa, pb):
                        key = (round(float(pt[0]), 4), round(float(pt[1]), 4), round(float(pt[2]), 4))
                        cut_pts_map[key] = pt.copy()

    centroid = np.mean(list(cut_pts_map.values()), axis=0).astype(np.float32) if cut_pts_map else np.zeros(3, dtype=np.float32)

    for pa, pb in cut_edges:
        tri = [p.copy() for p in msc._orient_face([pb, pa, centroid], n_u)]
        in_list.append((tri, [cap_uv.copy(), cap_uv.copy(), cap_uv.copy()]))

    ring_specs = [
        (0.000, 1.00),
        (cap_tuck_depth * 0.40, 0.90),
        (cap_tuck_depth * 0.85, 0.65),
    ]
    apex = centroid - n_u * (cap_tuck_depth * 1.05)
    for pa, pb in cut_edges:
        ra = pa - centroid
        rb = pb - centroid
        rad_out = 0.5 * (ra + rb)
        if np.linalg.norm(rad_out) < 1e-6:
            continue
        for r_idx in range(len(ring_specs) - 1):
            off0, sc0 = ring_specs[r_idx]
            off1, sc1 = ring_specs[r_idx + 1]
            a0 = centroid + ra * sc0 - n_u * off0
            b0 = centroid + rb * sc0 - n_u * off0
            a1 = centroid + ra * sc1 - n_u * off1
            b1 = centroid + rb * sc1 - n_u * off1
            q = [p.copy() for p in msc._orient_face([a0, b0, b1, a1], rad_out)]
            out_list.append((q, [cap_uv.copy()] * 4))
        off_l, sc_l = ring_specs[-1]
        al = centroid + ra * sc_l - n_u * off_l
        bl = centroid + rb * sc_l - n_u * off_l
        t = [p.copy() for p in msc._orient_face([al, bl, apex], rad_out - n_u * cap_tuck_depth)]
        out_list.append((t, [cap_uv.copy()] * 3))

    return in_list, out_list, centroid


def inflate_uv_polys(polys_uv, inflate_dist=0.004):
    vmap = {}
    verts, faces_idx, faces_uv = [], [], []
    for pts, uvs in polys_uv:
        fa = []
        for p in pts:
            key = (round(float(p[0]), 5), round(float(p[1]), 5), round(float(p[2]), 5))
            if key not in vmap:
                vmap[key] = len(verts)
                verts.append(p.copy())
            fa.append(vmap[key])
        if len(set(fa)) >= 3:
            faces_idx.append(fa)
            faces_uv.append(uvs)
    if not verts:
        return polys_uv
    V_loc = np.array(verts, dtype=np.float32)
    vn = np.zeros_like(V_loc)
    for fa in faces_idx:
        n = np.cross(V_loc[fa[1]] - V_loc[fa[0]], V_loc[fa[2]] - V_loc[fa[0]])
        nl = float(np.linalg.norm(n))
        if nl > 1e-8:
            n /= nl
            for vi in fa:
                vn[vi] += n
    for vi in range(len(V_loc)):
        nl = float(np.linalg.norm(vn[vi]))
        if nl > 1e-8:
            V_loc[vi] += (vn[vi] / nl) * inflate_dist
    return [([V_loc[vi].copy() for vi in fa], [u.copy() for u in uvs]) for fa, uvs in zip(faces_idx, faces_uv)]


def make_cylinder_uv_polys(cx, cz, y0, y1, r0, r1, pal_idx, sides=10):
    su = swatch_uv(pal_idx)
    ring0, ring1 = [], []
    for i in range(sides):
        ang = 2.0 * np.pi * i / float(sides)
        ring0.append(np.array([cx + r0 * np.sin(ang), y0, cz + r0 * np.cos(ang)], dtype=np.float32))
        ring1.append(np.array([cx + r1 * np.sin(ang), y1, cz + r1 * np.cos(ang)], dtype=np.float32))
    polys = []
    for i in range(sides):
        ni = (i + 1) % sides
        polys.append(([ring0[i], ring0[ni], ring1[ni], ring1[i]], [su.copy()] * 4))
    tc = np.array([cx, y1, cz], dtype=np.float32)
    bc = np.array([cx, y0, cz], dtype=np.float32)
    for i in range(sides):
        ni = (i + 1) % sides
        polys.append(([tc, ring1[i], ring1[ni]], [su.copy()] * 3))
        polys.append(([bc, ring0[ni], ring0[i]], [su.copy()] * 3))
    return polys


def write_uv_part_obj(out_path, polys_uv, pivot_rh):
    v_map, vt_map = {}, {}
    verts, uvs = [], []
    face_records = []

    for pts, p_uvs in polys_uv:
        if len(pts) < 3:
            continue
        sub = [(pts, p_uvs)] if len(pts) <= 4 else [([pts[0], pts[k], pts[k + 1]], [p_uvs[0], p_uvs[k], p_uvs[k + 1]]) for k in range(1, len(pts) - 1)]
        for sp, su in sub:
            v_idxs, t_idxs = [], []
            for p, u in zip(sp, su):
                vkey = (round(float(p[0]), 5), round(float(p[1]), 5), round(float(p[2]), 5))
                if vkey not in v_map:
                    v_map[vkey] = len(verts)
                    verts.append((np.array(p, dtype=np.float32) - pivot_rh).tolist())
                v_idxs.append(v_map[vkey])

                tkey = (round(float(u[0]), 5), round(float(u[1]), 5))
                if tkey not in vt_map:
                    vt_map[tkey] = len(uvs)
                    uvs.append([float(u[0]), float(u[1])])
                t_idxs.append(vt_map[tkey])

            if len(set(v_idxs)) >= 3:
                face_records.append((v_idxs, t_idxs))

    lines = ["# Chu2uDungeon XiaoRei UV-Preserving 16-Color Quantized Part\n"]
    for x, y, z in verts:
        lines.append(f"v {x:.6f} {y:.6f} {z:.6f}\n")
    for u, v in uvs:
        lines.append(f"vt {u:.6f} {v:.6f}\n")

    V_arr = np.array(verts, dtype=np.float32) if verts else np.zeros((0, 3), dtype=np.float32)
    vn_count = 0
    tris = 0
    for v_idxs, t_idxs in face_records:
        p0, p1, p2 = V_arr[v_idxs[0]], V_arr[v_idxs[1]], V_arr[v_idxs[2]]
        n = np.cross(p1 - p0, p2 - p0)
        nl = float(np.linalg.norm(n))
        n = n / nl if nl > 1e-8 else np.array([0.0, 1.0, 0.0], dtype=np.float32)
        vn_count += 1
        lines.append(f"vn {n[0]:.6f} {n[1]:.6f} {n[2]:.6f}\n")
        f_toks = [f"{vi + 1}/{ti + 1}/{vn_count}" for vi, ti in zip(v_idxs, t_idxs)]
        lines.append("f " + " ".join(f_toks) + "\n")
        tris += len(v_idxs) - 2

    with open(out_path, "w", encoding="utf-8", newline="\n") as f:
        f.writelines(lines)
    return len(verts), len(face_records), tris


def process_xiaorei(
    obj_path,
    tex_path,
    out_dir,
    total_height=1.240,
    body_scale_y=0.920,
    torso_y_shift=0.036,
    torso_scale_x=0.95,
    hair_scale_z=1.08,
    canonical_z_off=-0.036,
):
    os.makedirs(out_dir, exist_ok=True)
    V_raw, UV, faces, face_uvs = load_obj(obj_path)
    tex_pil = Image.open(tex_path).convert("RGB")
    tex = np.array(tex_pil)

    V, _ = transform_raw_to_unity(V_raw, total_height)
    comps, vert_to_comp = find_connected_components(len(V), faces)
    comp_face_ids = defaultdict(list)
    for fi, fa in enumerate(faces):
        comp_face_ids[vert_to_comp[fa[0]]].append(fi)

    # Center anatomical spine on X=0, Z=0 using the symmetric white-tights wire-stick legs (cid=2, Y in [0.16..0.28])
    c2_pts = V[comps[2]]
    stick_pts = c2_pts[(c2_pts[:, 1] >= 0.16) & (c2_pts[:, 1] <= 0.28)]
    V[:, 0] -= float(stick_pts[:, 0].mean())
    V[:, 2] -= float(stick_pts[:, 2].mean())

    # Identify ball hands & back blouse fids inside cid=1 for clean quantized UV atlas
    hand_fids = []
    back_blouse_fids = []
    for fi in comp_face_ids[1]:
        ctr = V[faces[fi]].mean(axis=0)
        if ctr[1] < 0.640:
            if abs(ctr[0]) >= 0.205 and ctr[1] <= 0.485:
                hand_fids.append(fi)
            if ctr[2] < -0.010 and ctr[1] <= 0.560 and abs(ctr[0]) <= 0.155:
                back_blouse_fids.append(fi)

    pal_path = os.path.join(out_dir, "Tex_XiaoRei_Palette.png")
    build_quantized_palette_atlas(tex_pil, V, UV, faces, face_uvs, comp_face_ids, hand_fids, back_blouse_fids, pal_path)

    island_info = {}
    for cid, vs in enumerate(comps):
        pts = V[vs]
        fids = comp_face_ids[cid]
        cols = [sample_face_rgb(fi, UV, face_uvs, tex) for fi in fids[::max(1, len(fids) // 40)]]
        med_rgb = np.median(cols, axis=0) if cols else np.array([128, 128, 128])
        island_info[cid] = {
            "verts": vs, "fids": fids,
            "ymin": float(pts[:, 1].min()), "ymax": float(pts[:, 1].max()), "yc": float(pts[:, 1].mean()),
            "xmin": float(pts[:, 0].min()), "xmax": float(pts[:, 0].max()), "xc": float(pts[:, 0].mean()),
            "zmin": float(pts[:, 2].min()), "zmax": float(pts[:, 2].max()), "zc": float(pts[:, 2].mean()),
            "rgb": med_rgb, "nverts": len(vs),
        }

    part_polys = defaultdict(list)

    # 1. CID 0: Pure mint-green short bob Hair!
    for fi in comp_face_ids[0]:
        pts = [V[vi].copy() for vi in faces[fi]]
        fc = np.mean(pts, axis=0)
        fr, fg, fb = [float(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
        lum = (fr + fg + fb) / 3.0
        is_under = (fc[2] < -0.04 and fc[1] < 0.78 and lum < 178) or (lum < 152 and fc[1] < 0.76)
        su = swatch_uv(2 if is_under else 1)
        part_polys["Hair"].append((pts, [su.copy() for _ in pts]))

    # 2. CID 1: Raw Head (DROP Y >= 0.640) + Blouse/Collar Torso + Puffed Sleeves & Ball Hands (slice at shoulders!)
    cid1_cuttable, cid1_torso_only = [], []
    for fi in comp_face_ids[1]:
        fa = faces[fi]
        fuv = face_uvs[fi]
        pts = [V[vi].copy() for vi in fa]
        ctr = np.mean(pts, axis=0)
        if ctr[1] >= 0.640:
            continue  # DROP raw Tripo head -> replaced by _Shared/Canonical_Head + Canonical_FacePlate!
        uvs = [remap_tripo_uv(UV[ti]) for ti in fuv]
        if abs(ctr[0]) < 0.090:
            cid1_torso_only.append((pts, uvs))
        else:
            cid1_cuttable.append((pts, uvs))

    n_armL = np.array([0.936, 0.352, 0.0], dtype=np.float32)
    n_armR = np.array([-0.936, 0.352, 0.0], dtype=np.float32)
    d_arm = 0.312

    torso_tmp, armL_uv, armL_cut_ctr = clip_uv_mesh_by_plane_with_caps(cid1_cuttable, n_armL, d_arm, cap_swatch_idx=3, cap_tuck_depth=0.024)
    torso_uv, armR_uv, armR_cut_ctr = clip_uv_mesh_by_plane_with_caps(torso_tmp, n_armR, d_arm, cap_swatch_idx=3, cap_tuck_depth=0.024)
    part_polys["Torso"].extend(cid1_torso_only)
    part_polys["Torso"].extend(torso_uv)
    part_polys["ArmL"].extend(armL_uv)
    part_polys["ArmR"].extend(armR_uv)

    # 3. CID 2: Dark brown pleated mini skirt (Y >= 0.285 -> Torso) + White tights wire-stick legs & chunky Mary Janes (LegL / LegR)!
    y_hip_cut = 0.285
    tights_uv = swatch_uv(5)
    for fi in comp_face_ids[2]:
        fa = faces[fi]
        fuv = face_uvs[fi]
        pts = [V[vi].copy() for vi in fa]
        ctr = np.mean(pts, axis=0)
        if ctr[1] >= y_hip_cut:
            uvs = [remap_tripo_uv(UV[ti]) for ti in fuv]
            part_polys["Torso"].append((pts, uvs))
        else:
            lkey = "LegL" if ctr[0] >= 0.0 else "LegR"
            if ctr[1] >= 0.165:
                uvs = [tights_uv.copy() for _ in fa]  # Pure crisp white tights wire-stick legs!
            else:
                uvs = [remap_tripo_uv(UV[ti]) for ti in fuv]  # Chunky dark-brown Mary Janes + white strap openings!
            part_polys[lkey].append((pts, uvs))

    # Cap tops of white-tights wire-stick legs cleanly inside pleated skirt (up to Y=0.330)
    for lkey in ("LegL", "LegR"):
        l_arr = np.array([p for pts, _ in part_polys[lkey] for p in pts], dtype=np.float32)
        upper_pts = l_arr[l_arr[:, 1] >= 0.19]
        cx_l = float(upper_pts[:, 0].mean()) if len(upper_pts) else float(l_arr[:, 0].mean())
        cz_l = float(upper_pts[:, 2].mean()) if len(upper_pts) else 0.0
        part_polys[lkey].extend(make_cylinder_uv_polys(cx_l, cz_l, 0.265, 0.335, 0.022, 0.024, pal_idx=5, sides=8))

    # 4. Remaining accessories (cid=3..N-1)
    for cid, info in island_info.items():
        if cid in (0, 1, 2):
            continue
        ymin, ymax, yc = info["ymin"], info["ymax"], info["yc"]
        xc, zc = info["xc"], info["zc"]
        r, g, b = [float(x) for x in info["rgb"]]
        fids = info["fids"]

        # Beret (cid=4) -> preserve clean quantized UV (BeretCream + CollarBrown brim)
        if cid == 4:
            for fi in fids:
                pts = [V[vi].copy() for vi in faces[fi]]
                uvs = [remap_tripo_uv(UV[ti]) for ti in face_uvs[fi]]
                part_polys["HeadAcc"].append((pts, uvs))
            continue

        # Beret ribbon bow tails (cid=19, 20) & right-side dark brown ribbon bow + tails (cid=5, 9, 10) -> HeadAcc
        if cid in (5, 9, 10, 19, 20):
            su = swatch_uv(6)
            raw_bow = [([V[vi].copy() for vi in faces[fi]], [su.copy() for _ in faces[fi]]) for fi in fids]
            part_polys["HeadAcc"].extend(inflate_uv_polys(raw_bow, inflate_dist=0.004))
            continue

        # White straight bar hairclip (cid=13) -> HeadAcc
        if cid == 13:
            su = swatch_uv(4)
            raw_clip = [([V[vi].copy() for vi in faces[fi]], [su.copy() for _ in faces[fi]]) for fi in fids]
            part_polys["HeadAcc"].extend(inflate_uv_polys(raw_clip, inflate_dist=0.004))
            continue

        # Butter-yellow crossbody satchel & right-shoulder strap (cid=3, 18) -> preserve clean quantized UV!
        if cid in (3, 18):
            for fi in fids:
                pts = [V[vi].copy() for vi in faces[fi]]
                uvs = [remap_tripo_uv(UV[ti]) for ti in face_uvs[fi]]
                part_polys["Torso"].append((pts, uvs))
            continue

        # Bunny-ear name badge (cid=6) -> preserve clean quantized UV (BlouseWhite + BadgeOutline)!
        if cid == 6:
            for fi in fids:
                pts = [V[vi].copy() for vi in faces[fi]]
                uvs = [remap_tripo_uv(UV[ti]) for ti in face_uvs[fi]]
                part_polys["Torso"].append((pts, uvs))
            continue

        # Mint-aqua neck bow (cid=8, 22, 23) & mint-aqua oval strap charm (cid=14) -> RibbonAqua (9)
        if cid in (8, 14, 22, 23):
            su = swatch_uv(9)
            for fi in fids:
                pts = [V[vi].copy() for vi in faces[fi]]
                part_polys["Torso"].append((pts, [su.copy() for _ in pts]))
            continue

        # Yellow strap loop (cid=12) -> SatchelYellow (11)
        if cid == 12:
            su = swatch_uv(11)
            for fi in fids:
                pts = [V[vi].copy() for vi in faces[fi]]
                part_polys["Torso"].append((pts, [su.copy() for _ in pts]))
            continue

        # Brown buttons, satchel clasp, strap buckle & charm tassel (cid=7, 11, 15, 16, 17, 21) -> ButtonBrown (13)
        if cid in (7, 11, 15, 16, 17, 21):
            su = swatch_uv(13)
            for fi in fids:
                pts = [V[vi].copy() for vi in faces[fi]]
                part_polys["Torso"].append((pts, [su.copy() for _ in pts]))
            continue

        print(f"  [WARN] Unmatched island cid={cid} nv={info['nverts']} xc={xc:+.3f} yc={yc:.3f} zc={zc:+.3f} rgb=({r:.0f},{g:.0f},{b:.0f})")

    # =========================================================================
    # SOP v3.1 + OPTION A (GENTLE PETITE CANONICAL STATURE) + KOMATSU/KLOA DAINTY NECK & SLOPED SHOULDERS
    #   - Crisp ~4.5cm slender bare chibi neck (Y=0.620..0.665m, matching Komatsu Midori's golden silhouette!)
    #   - Narrow sloped A-line doll shoulders (sx=0.72 at shoulders, -2.6cm outer slope; cute flared skirt & satchel!)
    #   - Shared Canonical_Head at 100% family scale; Hair Top ~1.148m (~4cm petite vs KuonRei's 1.188m!)
    # =========================================================================
    chin_y = 0.665
    head_pivot_y = chin_y

    def xform_torso_pt(p):
        # Smooth A-line upper-shoulder inward taper above skirt waist (Y > 0.38): keeps pleated skirt & satchel flared while making shoulders dainty & narrow (sx=0.72 at shoulders)!
        sh_t = float(np.clip((p[1] - 0.38) / 0.20, 0.0, 1.0))
        sx = torso_scale_x * (1.0 - 0.24 * sh_t)
        nx = p[0] * sx
        ny = p[1] * body_scale_y + torso_y_shift
        # Gently slope outer upper shoulders downward (-2.6cm at outer shoulder peak)
        if p[1] > 0.45 and abs(p[0]) > 0.055:
            out_t = float(np.clip((abs(p[0]) - 0.055) / 0.10, 0.0, 1.0))
            ny -= 0.026 * sh_t * out_t
        return np.array([nx, ny, p[2] * 0.92], dtype=np.float32)

    part_polys["Torso"] = [([xform_torso_pt(p) for p in pts], uvs) for pts, uvs in part_polys["Torso"]]
    # Clean dainty SkinIvory neck cylinder (r=0.029m) bridging sailor collar (0.585m) cleanly up into Canonical_Head base (0.708m)!
    part_polys["Torso"].extend(make_cylinder_uv_polys(0.0, 0.004, 0.585, 0.708, 0.030, 0.028, pal_idx=0, sides=10))

    # Transform ArmL & ArmR using the EXACT SAME continuous xform_torso_pt(p) -> 0.000mm watertight shoulder-sleeve seam!
    for akey in ("ArmL", "ArmR"):
        part_polys[akey] = [([xform_torso_pt(p) for p in pts], uvs) for pts, uvs in part_polys[akey]]

    armL_cut_ctr = xform_torso_pt(armL_cut_ctr)
    armR_cut_ctr = xform_torso_pt(armR_cut_ctr)

    # Legs + chunky Mary Janes (graceful Komatsu-matching wire-stick leg_h ~ 0.352m, boot_w ~ 0.163m)
    for lkey in ("LegL", "LegR"):
        l_pts_arr = np.array([p for pts, _ in part_polys[lkey] for p in pts], dtype=np.float32)
        l_cx = float(l_pts_arr[:, 0].mean())
        l_ymax = float(l_pts_arr[:, 1].max())
        leg_sy = 0.352 / max(1e-5, l_ymax)
        def xform_leg_pt(p):
            ny = p[1] * leg_sy
            sx_loc = 1.02 if p[1] < 0.17 else 0.95
            nx = l_cx * 0.90 + (p[0] - l_cx) * sx_loc
            return np.array([nx, ny, p[2] * 1.00], dtype=np.float32)
        part_polys[lkey] = [([xform_leg_pt(p) for p in pts], uvs) for pts, uvs in part_polys[lkey]]

    # Wrap Hair + HeadAcc around Canonical_Head (chin_y=0.668, hair_top_y=1.148, hair_w ~ 0.656)
    hair_pts_all = np.array([p for pts, _ in part_polys["Hair"] for p in pts], dtype=np.float32)
    raw_hair_top = float(hair_pts_all[:, 1].max())
    raw_hair_bot = float(hair_pts_all[:, 1].min())
    raw_hair_w = float(hair_pts_all[:, 0].max() - hair_pts_all[:, 0].min())

    target_hair_top = 1.148
    target_hair_w = 0.656
    hx_scale = target_hair_w / max(1e-5, raw_hair_w)
    hy_scale = (target_hair_top - 0.648) / max(1e-5, raw_hair_top - raw_hair_bot)
    hz_scale = hair_scale_z
    hair_z_shift = -0.012

    head_ctr = np.array([0.0, chin_y + 0.221, 0.008], dtype=np.float32)
    clear_radii = np.array([0.244, 0.244, 0.236], dtype=np.float32)

    def xform_head_pt(p, enforce_skull_wrap=False, tuck_front_bangs=False):
        nx = p[0] * hx_scale
        ny = 0.648 + (p[1] - raw_hair_bot) * hy_scale
        if p[2] > 0.05:
            nz = 0.05 * hz_scale + (p[2] - 0.05) * 1.02 + hair_z_shift
        else:
            nz = p[2] * hz_scale + hair_z_shift
            back_t = float(np.clip((0.05 - p[2]) / 0.18, 0.0, 1.0))
            nz -= 0.032 * back_t
        pt = np.array([nx, ny, nz], dtype=np.float32)
        if enforce_skull_wrap:
            in_face_window = (abs(pt[0]) < 0.120 and (chin_y - 0.01) <= pt[1] <= (chin_y + 0.195) and pt[2] > 0.160)
            if not in_face_window:
                d = pt - head_ctr
                norm_r = float(np.sqrt((d[0] / clear_radii[0]) ** 2 + (d[1] / clear_radii[1]) ** 2 + (d[2] / clear_radii[2]) ** 2))
                if 0.15 < norm_r < 1.0:
                    pt = head_ctr + d * (1.0 / norm_r)
        if tuck_front_bangs and pt[2] > 0.242 and abs(pt[0]) < 0.22 and pt[1] < 1.10:
            pt[2] = 0.242 + (pt[2] - 0.242) * 0.25
        return pt

    part_polys["Hair"] = [([xform_head_pt(p, enforce_skull_wrap=True, tuck_front_bangs=True) for p in pts], uvs) for pts, uvs in part_polys["Hair"]]
    part_polys["HeadAcc"] = [([xform_head_pt(p, enforce_skull_wrap=False, tuck_front_bangs=False) for p in pts], uvs) for pts, uvs in part_polys["HeadAcc"]]

    def poly_bounds_uv(plist):
        arr = np.array([p for pts, _ in plist for p in pts], dtype=np.float32)
        return arr.min(axis=0), arr.max(axis=0), arr.mean(axis=0), arr

    t_min, t_max, _, _ = poly_bounds_uv(part_polys["Torso"])
    ll_min, ll_max, ll_avg, _ = poly_bounds_uv(part_polys["LegL"])
    lr_min, lr_max, lr_avg, _ = poly_bounds_uv(part_polys["LegR"])

    pivots = {
        "Torso":     [0.0, float(t_min[1] + 0.04), 0.0],
        "Head":      [0.0, float(head_pivot_y), 0.0],
        "Hair":      [0.0, float(head_pivot_y), 0.0],
        "HeadAcc":   [0.0, float(head_pivot_y), 0.0],
        "FacePlate": [0.0, float(head_pivot_y), 0.0],
        "ArmL":      [float(armL_cut_ctr[0]), float(armL_cut_ctr[1] + 0.015), float(armL_cut_ctr[2])],
        "ArmR":      [float(armR_cut_ctr[0]), float(armR_cut_ctr[1] + 0.015), float(armR_cut_ctr[2])],
        "LegL":      [float(ll_avg[0]), float(ll_max[1] - 0.01), float(ll_avg[2] * 0.35)],
        "LegR":      [float(lr_avg[0]), float(lr_max[1] - 0.01), float(lr_avg[2] * 0.35)],
    }

    all_y_max = max(float(poly_bounds_uv(part_polys[k])[1][1]) for k in ("Hair", "HeadAcc"))
    manifest = {
        "character": "XiaoRei",
        "height_meters": round(all_y_max, 4),
        "pivots_obj_rh": {k: [round(x, 5) for x in v] for k, v in pivots.items()},
        "pivots_unity_lh": {k: [round(-v[0], 5), round(v[1], 5), round(v[2], 5)] for k, v in pivots.items()},
        "spring_tips_unity_lh": {},
        "parts": {},
    }

    for part_name in ["Torso", "Hair", "HeadAcc", "ArmL", "ArmR", "LegL", "LegR"]:
        piv = np.array(pivots[part_name], dtype=np.float32)
        obj_file = os.path.join(out_dir, f"Part_{part_name}.obj")
        nv, npoly, ntri = write_uv_part_obj(obj_file, part_polys[part_name], piv)
        manifest["parts"][part_name] = {"file": f"Part_{part_name}.obj", "verts": nv, "polys": npoly, "tris": ntri}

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

    manifest["parts"]["Head"] = mount_shared_obj("Canonical_Head.obj", "Part_Head.obj", canonical_z_off)
    manifest["parts"]["FacePlate"] = mount_shared_obj("Canonical_FacePlate.obj", "Part_FacePlate.obj", canonical_z_off)

    manifest_path = os.path.join(out_dir, "rig_manifest.json")
    with open(manifest_path, "w", encoding="utf-8") as mf:
        json.dump(manifest, mf, indent=2)

    print(f"PROCESSED_XIAOREI_OK -> {out_dir}")
    print(f"Quantized Atlas PNG: {os.path.getsize(pal_path)} B | Total Height (incl. beret): {manifest['height_meters']} m")
    print(f"Total parts: {len(manifest['parts'])}, Total tris: {sum(p['tris'] for p in manifest['parts'].values())}")
    for k, info in manifest["parts"].items():
        print(f"  {k:12s}: verts={info['verts']:4d}, tris={info['tris']:4d}, pivot_unity={manifest['pivots_unity_lh'][k]}")


if __name__ == "__main__":
    base = os.path.join(
        os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
        "UnityProject", "Assets", "_Project", "Art", "Models", "Characters", "XiaoRei"
    )
    parser = argparse.ArgumentParser()
    parser.add_argument("--obj", default=os.path.join(base, "RawBaseline", "Mesh_XiaoRei_RawTripo.obj"))
    parser.add_argument("--tex", default=os.path.join(base, "RawBaseline", "Tex_XiaoRei_RawTripo.jpg"))
    parser.add_argument("--out", default=base)
    parser.add_argument("--height", type=float, default=1.240)
    args = parser.parse_args()
    process_xiaorei(args.obj, args.tex, args.out, total_height=args.height)
