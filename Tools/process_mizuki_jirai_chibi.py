#!/usr/bin/env python3
"""
Tripo Smart Mesh P2 -> Articulated UV-Preserving 16-Color Quantized Chibi Pipeline
for MizukiJirai (弥月(地雷服)).

SOP v3.2 Architecture:
  1. Preserves exact Tripo UVs across the pink/black jirai-kei suspender dress,
     white skirt XX mark, pastel-pink crossbody bag & white diagonal strap,
     white X-bandage puff sleeves, ruffled maid headband, and black platform Mary Janes
     inside a 1024x1024 FilterMode.Point 16-color quantized atlas (Swatch 0 = SkinIvory).
  2. Articulated hair, upright bunny ears, and 2-segment low twin-tails:
       - Part_Hair: creamy-blonde bob & bangs (raw skull/eyes stripped cleanly; bangs snug
         at Z in [0.236..0.250] for zero awning shadow; Hair Top strictly ~1.182m);
       - Part_EarL / Part_EarR: upright chunky black bunny ears on PixelSpringBone;
       - Part_TwinTailL_0/1 & Part_TwinTailR_0/1: low fluffy creamy-blonde twin-tails sliced
         cleanly at the pink hair-ties with tucked dome joints for 2-segment PixelSpringBone physics.
  3. C0 continuous shared body deformation (xform_body_shared) across Torso, ArmL, ArmR:
       - Keeps bare off-shoulder skin cutouts intact on Torso while slicing sleeves outside
         shoulder seam with deep tucked caps;
       - Bridges slim SkinIvory neck cylinder cleanly into _Shared/Canonical_Head.obj
         (chin ~0.690m, net_neck_clearance ~0.055m).
"""

import argparse
import json
import os
from collections import defaultdict, deque
import numpy as np
from PIL import Image, ImageDraw
import mesh_slicer_common as msc

JIRAI_PALETTE = [
    ("SkinIvory",       (252, 226, 214)),  # 0  MANDATORY Skin (matches Mizuki Swatch 0 for shared 24 faces!)
    ("HairCream",       (238, 226, 192)),  # 1  warm luminous creamy light-blonde bob & low twin-tails
    ("HairCreamShade",  (206, 190, 152)),  # 2  subtle champagne-beige underside hair depth
    ("HairWhiteStreak", (252, 250, 252)),  # 3  crisp white front highlight strand, white bunny hairclip
    ("DressCharcoal",   ( 54,  49,  62)),  # 4  lifted readable matte charcoal-black pinafore skirt, bows, upright bunny ears
    ("DressDeep",       ( 38,  34,  45)),  # 5  deeper charcoal shadow & chunky Mary Jane sole
    ("SakuraPink",      (246, 174, 196)),  # 6  signature jirai pastel sakura-pink blouse, puff sleeves, bag, headband band, ruffle hem
    ("SakuraPinkShade", (222, 140, 168)),  # 7  soft rose-pink fold & shadow accent
    ("PureWhite",       (248, 246, 252)),  # 8  crisp pure white sleeve X-bandages, skirt XX, crossbody strap, maid frills, chest bunny
    ("WhiteCoolShade",  (224, 222, 232)),  # 9  subtle cool shadow inside maid headband ruffles
    ("SilverBuckle",    (198, 204, 216)),  # 10 silver heart shoe buckles & chest heart trim
    ("StockingCharcoal",( 58,  52,  62)),  # 11 lifted charcoal over-knee stockings & thigh garter
    ("ShoeCharcoal",    ( 48,  44,  56)),  # 12 chunky matte charcoal platform Mary Janes
    ("CrimsonHeart",    (216,  92, 134)),  # 13 muted rose-magenta chest heart gem accent
    ("PinkTie",         (236, 156, 182)),  # 14 twin-tail pink hair ties & thigh garter bow
    ("ReservedSlate",   ( 88,  84, 102)),  # 15 cool charcoal-slate highlight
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


def build_face_adjacency(faces):
    edge_to_faces = defaultdict(list)
    for fi, fa in enumerate(faces):
        n = len(fa)
        for i in range(n):
            a, b = fa[i], fa[(i + 1) % n]
            e = (a, b) if a < b else (b, a)
            edge_to_faces[e].append(fi)
    adj = defaultdict(list)
    for flist in edge_to_faces.values():
        if len(flist) == 2:
            a, b = flist
            adj[a].append(b)
            adj[b].append(a)
    return adj


def transform_raw_to_unity(V_raw, target_total_height):
    ymin = float(V_raw[:, 1].min())
    ymax = float(V_raw[:, 1].max())
    scale = target_total_height / max(1e-5, ymax - ymin)
    V = np.empty_like(V_raw, dtype=np.float32)
    V[:, 0] = -V_raw[:, 2] * scale
    V[:, 1] = (V_raw[:, 1] - ymin) * scale
    V[:, 2] =  V_raw[:, 0] * scale
    return V, scale


def sample_face_rgb(fi, UV, face_uvs, tex):
    th, tw, _ = tex.shape
    u = float(np.mean([UV[ti][0] for ti in face_uvs[fi]]))
    v = float(np.mean([UV[ti][1] for ti in face_uvs[fi]]))
    return tex[int(np.clip(1.0 - v, 0.0, 1.0) * (th - 1)), int(np.clip(u, 0.0, 1.0) * (tw - 1))]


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


def build_quantized_palette_atlas(tex_pil, V, UV, faces, face_uvs, comp_face_ids, out_path):
    atlas = np.zeros((ATLAS_H, ATLAS_W, 3), dtype=np.uint8)
    atlas[:, 0:64, :] = JIRAI_PALETTE[0][1]
    for idx, (_, rgb) in enumerate(JIRAI_PALETTE):
        x0 = 64 + idx * 4
        atlas[:, x0:x0 + 4, :] = rgb

    src = np.array(tex_pil.resize((UV_RIGHT_W, ATLAS_H), Image.LANCZOS), dtype=np.float32)
    R, G, B = src[:, :, 0], src[:, :, 1], src[:, :, 2]
    lum = (R + G + B) / 3.0

    pal_rgb = np.array([rgb for _, rgb in JIRAI_PALETTE], dtype=np.uint8)
    q = np.empty((ATLAS_H, UV_RIGHT_W, 3), dtype=np.uint8)
    q[:, :] = pal_rgb[6]  # SakuraPink default

    mask_torso    = make_uv_mask_from_fids(UV, face_uvs, comp_face_ids[1], dilate_iters=2)
    mask_headband = make_uv_mask_from_fids(UV, face_uvs, comp_face_ids[2], dilate_iters=2)
    mask_bag      = make_uv_mask_from_fids(UV, face_uvs, comp_face_ids[6] + comp_face_ids[16], dilate_iters=2)
    mask_shoes    = make_uv_mask_from_fids(UV, face_uvs, comp_face_ids[3] + comp_face_ids[4], dilate_iters=2)
    mask_legs     = make_uv_mask_from_fids(UV, face_uvs, comp_face_ids[33] + comp_face_ids[34], dilate_iters=3)

    # STRICT bare-skin UV mask on cid=1: ONLY off-shoulder cutouts + upper throat opening!
    bare_skin_fids = []
    for fi in comp_face_ids[1]:
        c = V[faces[fi]].mean(axis=0)
        in_off_shoulder = (0.085 <= abs(c[0]) <= 0.145 and c[1] >= 0.615)
        in_throat = (abs(c[0]) < 0.050 and c[1] >= 0.675)
        if in_off_shoulder or in_throat:
            bare_skin_fids.append(fi)
    mask_bare_skin = make_uv_mask_from_fids(UV, face_uvs, bare_skin_fids, dilate_iters=1)

    # --- 1. Torso & Off-Shoulder Puff Sleeves (cid=1): {DressCharcoal, SakuraPink, SakuraPinkShade, PureWhite (XX + bandages), SkinIvory} ---
    # Note: blonde hair gutters have G-B > 18 whereas real pink/white have B >= G - 10!
    is_dark   = mask_torso & (lum < 104)
    is_white  = mask_torso & (~is_dark) & (lum > 186) & ((R - G) < 22) & ((G - B) < 16)
    is_skin   = mask_bare_skin & (~is_dark) & (~is_white) & (R > 168) & ((R - B) > 20) & ((G - B) > 8)
    is_pink_s = mask_torso & (~is_dark) & (~is_white) & (~is_skin) & (lum < 174) & ((R - G) > 16)
    is_pink   = mask_torso & (~is_dark) & (~is_white) & (~is_skin) & (~is_pink_s)

    q[is_pink]   = pal_rgb[6]
    q[is_pink_s] = pal_rgb[7]
    q[is_white]  = pal_rgb[8]
    q[is_dark]   = pal_rgb[4]
    q[is_skin]   = pal_rgb[0]

    # --- 2. Pink & White Ruffled Maid Headband (cid=2): STRICTLY {PureWhite, WhiteCoolShade, SakuraPink} ---
    hb_dark  = mask_headband & (lum < 110)
    hb_pink  = mask_headband & (~hb_dark) & ((R - G) > 20) & (B >= G - 6)
    hb_shade = mask_headband & (~hb_dark) & (~hb_pink) & (lum < 198)
    hb_white = mask_headband & (~hb_dark) & (~hb_pink) & (~hb_shade)
    q[hb_white] = pal_rgb[8]
    q[hb_shade] = pal_rgb[9]
    q[hb_pink]  = pal_rgb[6]
    q[hb_dark]  = pal_rgb[4]

    # --- 3. Pink Crossbody Bag & Bunny Charm (cid=6, 16): {SakuraPink, SakuraPinkShade, PureWhite} ---
    bg_white = mask_bag & (lum > 206) & ((R - G) < 18)
    bg_dark  = mask_bag & (lum < 115)
    bg_shade = mask_bag & (~bg_white) & (~bg_dark) & (lum < 170)
    bg_pink  = mask_bag & (~bg_white) & (~bg_dark) & (~bg_shade)
    q[bg_pink]  = pal_rgb[6]
    q[bg_shade] = pal_rgb[7]
    q[bg_white] = pal_rgb[8]
    q[bg_dark]  = pal_rgb[4]

    # --- 4. Chunky Mary Jane Shoes (cid=3, 4): {ShoeCharcoal, DressDeep, SilverBuckle} ---
    sh_silver = mask_shoes & (lum > 118) & (np.abs(R - B) < 22)
    sh_sole   = mask_shoes & (~sh_silver) & (lum < 26)
    sh_body   = mask_shoes & (~sh_silver) & (~sh_sole)
    q[sh_body]   = pal_rgb[12]
    q[sh_sole]   = pal_rgb[5]
    q[sh_silver] = pal_rgb[10]

    # --- 5. Wire-Stick Legs (cid=33, 34): Bare thigh SkinIvory + pink bow (PinkTie) + garter + StockingCharcoal ---
    lg_pink   = mask_legs & ((R - G) > 22) & (B > G - 6) & (R > 165)
    lg_skin   = mask_legs & (~lg_pink) & (R > 135) & ((R - B) > 18) & (lum > 102)
    lg_garter = mask_legs & (~lg_pink) & (~lg_skin) & (lum < 26)
    lg_stock  = mask_legs & (~lg_pink) & (~lg_skin) & (~lg_garter)
    q[lg_stock]  = pal_rgb[11]
    q[lg_garter] = pal_rgb[5]
    q[lg_skin]   = pal_rgb[0]
    q[lg_pink]   = pal_rgb[14]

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
            out_p.append(b.copy()); out_u.append(ub.copy())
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
            out_p.append(b.copy()); out_u.append(ub.copy())
    cp, cu = [], []
    for p, u in zip(out_p, out_u):
        if not cp or np.linalg.norm(p - cp[-1]) > 1e-6:
            cp.append(p); cu.append(u)
    if len(cp) >= 2 and np.linalg.norm(cp[0] - cp[-1]) <= 1e-6:
        cp.pop(); cu.pop()
    return (cp, cu) if len(cp) >= 3 else ([], [])


def clip_uv_mesh_by_plane_with_caps(polys_uv, n_out, d_val, cap_swatch_idx=6, cap_tuck_depth=0.036):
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
    for pts, _ in in_list:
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
        (0.0, 1.00),
        (cap_tuck_depth * 0.42, 0.90),
        (cap_tuck_depth * 0.80, 0.66),
        (cap_tuck_depth * 1.00, 0.00),
    ]
    for pa, pb in cut_edges:
        qa_prev, qb_prev = pa, pb
        for depth, shrink in ring_specs[1:]:
            if shrink <= 1e-4:
                tip = centroid - n_u * depth
                tri = [p.copy() for p in msc._orient_face([qa_prev, qb_prev, tip], -n_u)]
                out_list.append((tri, [cap_uv.copy(), cap_uv.copy(), cap_uv.copy()]))
            else:
                qa_cur = centroid + (pa - centroid) * shrink - n_u * depth
                qb_cur = centroid + (pb - centroid) * shrink - n_u * depth
                mid = 0.25 * (qa_prev + qb_prev + qb_cur + qa_cur)
                rad = mid - centroid
                rad = rad - np.dot(rad, n_u) * n_u
                out_n = rad if np.linalg.norm(rad) > 1e-6 else (-n_u)
                quad = [p.copy() for p in msc._orient_face([qa_prev, qb_prev, qb_cur, qa_cur], out_n)]
                out_list.append((quad, [cap_uv.copy() for _ in range(4)]))
                qa_prev, qb_prev = qa_cur, qb_cur

    return in_list, out_list, centroid


def inflate_and_scale_uv_polys(polys_uv, center=None, scale_xyz=(1.0, 1.0, 1.0), inflate_dist=0.0):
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
    c = np.array(center, dtype=np.float32) if center is not None else V_loc.mean(axis=0)
    V_loc = c + (V_loc - c) * np.array(scale_xyz, dtype=np.float32)
    if abs(inflate_dist) > 1e-6:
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


def make_cylinder_uv_polys(cx, cz, y_bot, y_top, r_bot, r_top, pal_idx=0, sides=12):
    su = swatch_uv(pal_idx)
    ring_b, ring_t = [], []
    for i in range(sides):
        ang = 2.0 * np.pi * i / sides
        c, s = float(np.cos(ang)), float(np.sin(ang))
        ring_b.append(np.array([cx + r_bot * c, y_bot, cz + r_bot * s], dtype=np.float32))
        ring_t.append(np.array([cx + r_top * c, y_top, cz + r_top * s], dtype=np.float32))
    out = []
    center = np.array([cx, 0.5 * (y_bot + y_top), cz], dtype=np.float32)
    for i in range(sides):
        j = (i + 1) % sides
        pts = [ring_b[i], ring_b[j], ring_t[j], ring_t[i]]
        fc = np.mean(pts, axis=0)
        fn = np.cross(pts[1] - pts[0], pts[2] - pts[0])
        if float(np.dot(fn, np.array([fc[0] - center[0], 0.0, fc[2] - center[2]]))) < 0.0:
            pts = list(reversed(pts))
        out.append(([p.copy() for p in pts], [su.copy() for _ in pts]))
    return out


def write_uv_part_obj(out_path, polys_uv, pivot_rh):
    v_map, vt_map = {}, {}
    verts, uvs = [], []
    face_records = []

    for pts, p_uvs in polys_uv:
        if len(pts) < 3:
            continue
        sub = [(pts, p_uvs)] if len(pts) <= 4 else [
            ([pts[0], pts[k], pts[k + 1]], [p_uvs[0], p_uvs[k], p_uvs[k + 1]])
            for k in range(1, len(pts) - 1)
        ]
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

    lines = ["# Chu2uDungeon MizukiJirai SOP v3.2 Articulated Part\n"]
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


def process_mizuki_jirai(
    obj_path,
    tex_path,
    out_dir,
    total_height=1.38,
    torso_scale_x=0.83,
    body_scale_y=0.975,
    hair_scale_z=1.08,
    canonical_z_off=-0.044,
):
    os.makedirs(out_dir, exist_ok=True)
    V_raw, UV, faces, face_uvs = load_obj(obj_path)
    tex_pil = Image.open(tex_path).convert("RGB")
    tex = np.array(tex_pil)
    V, _ = transform_raw_to_unity(V_raw, total_height)

    comps, vert_to_comp = find_connected_components(len(V), faces)
    face_adj = build_face_adjacency(faces)
    comp_face_ids = defaultdict(list)
    for fi, fa in enumerate(faces):
        comp_face_ids[vert_to_comp[fa[0]]].append(fi)

    # Center spine on X=0, Z=0 using symmetric wire legs (cid=33, 34)
    leg_pts = np.vstack([V[comps[33]], V[comps[34]]])
    V[:, 0] -= float(leg_pts[:, 0].mean())
    V[:, 2] -= float(leg_pts[:, 2].mean())

    pal_path = os.path.join(out_dir, "Tex_MizukiJirai_Palette.png")
    build_quantized_palette_atlas(tex_pil, V, UV, faces, face_uvs, comp_face_ids, pal_path)

    def island_uv_polys(cid, force_swatch=None):
        out = []
        for fi in comp_face_ids[cid]:
            pts = [V[vi].copy() for vi in faces[fi]]
            if force_swatch is not None:
                su = swatch_uv(force_swatch)
                uvs = [su.copy() for _ in faces[fi]]
            else:
                uvs = [remap_tripo_uv(UV[ti]) for ti in face_uvs[fi]]
            out.append((pts, uvs))
        return out

    part_polys = defaultdict(list)

    # --- 1. Classify cid=0 into Raw Skull/Face (DROP) vs Hair + Low Twin-Tails ---
    c0_fids = comp_face_ids[0]
    is_raw_face = {}
    for fi in c0_fids:
        fa = faces[fi]
        fc = V[fa].mean(axis=0)
        fr, fg, fb = [int(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
        fn = np.cross(V[fa[1]] - V[fa[0]], V[fa[2]] - V[fa[0]])
        fn_l = float(np.linalg.norm(fn))
        fn_y = float(fn[1] / fn_l) if fn_l > 1e-8 else 0.0

        # Front face window sits inside z <= 0.168, |x| <= 0.165, y in [0.69..0.88]
        # Creamy blonde hair has warm yellow (fr - fg < 34 and fb < 165 and z > 0.17 for bangs)
        is_eye_or_lash = (abs(fc[0]) <= 0.165 and 0.72 <= fc[1] <= 0.90 and 0.10 <= fc[2] <= 0.172 and ((fb > fr) or (fr - fg > 28) or (fr < 145)))
        is_cheek_or_skin = (abs(fc[0]) <= 0.160 and 0.69 <= fc[1] <= 0.87 and -0.04 <= fc[2] <= 0.170 and (fr - fg >= 30 or (fr > 218 and fg > 175)))
        is_chin_under = (abs(fc[0]) <= 0.155 and 0.685 <= fc[1] <= 0.745 and -0.04 <= fc[2] <= 0.165 and fn_y < -0.35)
        is_neck_stem = (abs(fc[0]) <= 0.075 and fc[1] <= 0.735 and -0.055 <= fc[2] <= 0.085)
        is_raw_face[fi] = bool(is_eye_or_lash or is_cheek_or_skin or is_chin_under or is_neck_stem)

    for _ in range(2):
        upd = {}
        for fi in c0_fids:
            nbs = [nb for nb in face_adj[fi] if nb in is_raw_face]
            if len(nbs) >= 2:
                fcnt = sum(1 for nb in nbs if is_raw_face[nb])
                if is_raw_face[fi] and fcnt == 0:
                    upd[fi] = False
                elif (not is_raw_face[fi]) and fcnt >= max(2, len(nbs) - 1):
                    fc = V[faces[fi]].mean(axis=0)
                    if abs(fc[0]) <= 0.160 and 0.69 <= fc[1] <= 0.88 and fc[2] <= 0.168:
                        upd[fi] = True
        is_raw_face.update(upd)

    c0_hair_polys = []
    for fi in c0_fids:
        if is_raw_face[fi]:
            continue
        pts = [V[vi].copy() for vi in faces[fi]]
        ctr = np.mean(pts, axis=0)
        if ctr[1] < 0.700 and abs(ctr[0]) < 0.145:
            continue
        fr, fg, fb = [float(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
        lum = (fr + fg + fb) / 3.0
        # Preserve cute pink hair ties at twin-tail roots!
        if abs(ctr[0]) > 0.16 and ctr[1] < 0.78 and (fr - fg) > 26 and fb > fg - 8:
            pal_idx = 14  # PinkTie
        elif lum < 172 or (ctr[2] < -0.04 and ctr[1] < 0.80 and lum < 188):
            pal_idx = 2   # HairCreamShade
        else:
            pal_idx = 1   # HairCream
        su = swatch_uv(pal_idx)
        c0_hair_polys.append((pts, [su.copy() for _ in pts]))

    # Add white highlight hair streak (cid=22)
    c22_raw = island_uv_polys(22, force_swatch=3)
    part_polys["Hair"].extend(inflate_and_scale_uv_polys(c22_raw, scale_xyz=(1.03, 1.0, 1.03), inflate_dist=0.0015))

    # --- Slice Left (+X) & Right (-X) Low Fluffy Twin-Tails cleanly at pink hair ties ---
    # Hair ties sit at |x| ~ 0.195, y ~ 0.72, z ~ -0.055; front cheek locks sit at z > +0.02!
    tt_zone_polys, main_bob_polys = [], []
    for pts, uvs in c0_hair_polys:
        ctr = np.mean(pts, axis=0)
        if ctr[1] <= 0.775 and abs(ctr[0]) >= 0.160 and ctr[2] <= 0.025:
            tt_zone_polys.append((pts, uvs))
        else:
            main_bob_polys.append((pts, uvs))

    n_ttL = np.array([0.74, -0.66, -0.14], dtype=np.float32)
    n_ttL /= float(np.linalg.norm(n_ttL))
    n_ttR = np.array([-0.74, -0.66, -0.14], dtype=np.float32)
    n_ttR /= float(np.linalg.norm(n_ttR))
    d_tt = float(np.dot(np.array([0.195, 0.725, -0.055]), n_ttL))

    tmp_bob, ttL_all, ttL_root_cut = clip_uv_mesh_by_plane_with_caps(tt_zone_polys, n_ttL, d_tt, cap_swatch_idx=1, cap_tuck_depth=0.032)
    bob_rem, ttR_all, ttR_root_cut = clip_uv_mesh_by_plane_with_caps(tmp_bob, n_ttR, d_tt, cap_swatch_idx=1, cap_tuck_depth=0.032)
    part_polys["Hair"].extend(main_bob_polys)
    part_polys["Hair"].extend(bob_rem)

    # Slice each low twin-tail into 2 articulated segments (_0 and _1)
    ttL_0, ttL_1, ttL_mid_cut = clip_uv_mesh_by_plane_with_caps(
        ttL_all, np.array([0.36, -0.92, -0.10], dtype=np.float32), -0.495, cap_swatch_idx=1, cap_tuck_depth=0.036
    )
    ttR_0, ttR_1, ttR_mid_cut = clip_uv_mesh_by_plane_with_caps(
        ttR_all, np.array([-0.36, -0.92, -0.10], dtype=np.float32), -0.495, cap_swatch_idx=1, cap_tuck_depth=0.036
    )
    part_polys["TwinTailL_0"] = ttL_0
    part_polys["TwinTailL_1"] = ttL_1
    part_polys["TwinTailR_0"] = ttR_0
    part_polys["TwinTailR_1"] = ttR_1

    # --- 2. Upright Black Bunny Ears (EarL=cid 8, EarR=cid 7) & Ruffled Maid Headband + Clips (HeadAcc) ---
    part_polys["EarL"].extend(island_uv_polys(8, force_swatch=4))
    part_polys["EarR"].extend(island_uv_polys(7, force_swatch=4))

    part_polys["HeadAcc"].extend(island_uv_polys(2))  # Pink & white ruffled maid headband
    for cid in (15, 17, 19):
        part_polys["HeadAcc"].extend(inflate_and_scale_uv_polys(island_uv_polys(cid, force_swatch=4), inflate_dist=0.002))  # 3 black headband bows
    part_polys["HeadAcc"].extend(inflate_and_scale_uv_polys(island_uv_polys(9, force_swatch=8), scale_xyz=(1.10, 1.10, 1.10), inflate_dist=0.002))   # White bunny clip
    part_polys["HeadAcc"].extend(inflate_and_scale_uv_polys(island_uv_polys(35, force_swatch=6), scale_xyz=(1.12, 1.12, 1.12), inflate_dist=0.002))  # Pink heart clip
    for cid in (41, 42, 43):
        part_polys["HeadAcc"].extend(inflate_and_scale_uv_polys(island_uv_polys(cid, force_swatch=4), scale_xyz=(1.15, 1.15, 1.15), inflate_dist=0.0022)) # 3 black pins

    # --- 3. Torso & Off-Shoulder Puff Sleeves Slice (cid=1) ---
    c1_polys = island_uv_polys(1)
    # Cut strictly outside the bare off-shoulder skin cutout (|x|<=0.145, y>=0.615) so 100% bare shoulders stay on Torso!
    n_armL = np.array([0.95, 0.31, 0.0], dtype=np.float32)
    n_armR = np.array([-0.95, 0.31, 0.0], dtype=np.float32)
    d_arm = 0.320

    torso_tmp, armL_sl, armL_cut_ctr = clip_uv_mesh_by_plane_with_caps(c1_polys, n_armL, d_arm, cap_swatch_idx=6, cap_tuck_depth=0.038)
    torso_main, armR_sl, armR_cut_ctr = clip_uv_mesh_by_plane_with_caps(torso_tmp, n_armR, d_arm, cap_swatch_idx=6, cap_tuck_depth=0.038)
    part_polys["Torso"].extend(torso_main)

    # Crossbody strap + pink pouch + chest bows + bunny badge + waist bows -> Torso
    for cid in (5, 28):
        part_polys["Torso"].extend(island_uv_polys(cid, force_swatch=8))  # PureWhite crossbody strap
    part_polys["Torso"].extend(island_uv_polys(6))
    part_polys["Torso"].extend(island_uv_polys(16, force_swatch=8))  # White bunny charm on pink pouch
    for cid in (10, 47, 49):
        part_polys["Torso"].extend(island_uv_polys(cid, force_swatch=4))  # Black chest heart bow
    part_polys["Torso"].extend(island_uv_polys(25, force_swatch=13)) # CrimsonHeart center gem
    part_polys["Torso"].extend(island_uv_polys(18, force_swatch=8))  # White bunny chest badge
    for cid in (29, 30):
        part_polys["Torso"].extend(island_uv_polys(cid, force_swatch=6))  # Twin waist pink bows
    part_polys["Torso"].extend(island_uv_polys(31, force_swatch=8))  # Center waist white bow
    for cid in (32, 46):
        part_polys["Torso"].extend(island_uv_polys(cid, force_swatch=6))
    part_polys["Torso"].extend(island_uv_polys(48, force_swatch=4))

    # --- 4. Arms: Puff Sleeves + Pink Frills + Black Ties + Wrist Bows + Ball Hands ---
    part_polys["ArmL"].extend(armL_sl)
    part_polys["ArmL"].extend(island_uv_polys(14, force_swatch=6))  # Pink shoulder frill (+X)
    for cid in (12, 27, 39):
        part_polys["ArmL"].extend(island_uv_polys(cid, force_swatch=4))  # Black shoulder/cuff bows (+X)
    part_polys["ArmL"].extend(island_uv_polys(37, force_swatch=8))  # White arm detail (+X)
    part_polys["ArmL"].extend(island_uv_polys(21, force_swatch=0))  # Spherical SkinIvory hand (+X)

    part_polys["ArmR"].extend(armR_sl)
    part_polys["ArmR"].extend(island_uv_polys(13, force_swatch=6))  # Pink shoulder frill (-X)
    for cid in (11, 24, 38):
        part_polys["ArmR"].extend(island_uv_polys(cid, force_swatch=4))  # Black shoulder/cuff bows (-X)
    part_polys["ArmR"].extend(island_uv_polys(36, force_swatch=8))  # White arm detail (-X)
    part_polys["ArmR"].extend(island_uv_polys(20, force_swatch=0))  # Spherical SkinIvory hand (-X)

    # --- 5. Legs & Chunky Mary Janes ---
    part_polys["LegL"].extend(island_uv_polys(34))  # Left wire leg (+X, with garter & pink bow!)
    part_polys["LegL"].extend(island_uv_polys(3))   # Left chunky Mary Jane shoe (+X)
    for cid in (26, 44):
        part_polys["LegL"].extend(island_uv_polys(cid, force_swatch=10))  # Silver heart buckle

    part_polys["LegR"].extend(island_uv_polys(33))  # Right wire leg (-X)
    for cid in (45, 50):
        part_polys["LegR"].extend(island_uv_polys(cid, force_swatch=0))   # Upper thigh skin specks (-X)
    part_polys["LegR"].extend(island_uv_polys(4))   # Right chunky Mary Jane shoe (-X)
    for cid in (23, 40):
        part_polys["LegR"].extend(island_uv_polys(cid, force_swatch=10))  # Silver heart buckle

    handled = {
        0, 22, 7, 8, 2, 15, 17, 19, 9, 35, 41, 42, 43,
        1, 5, 28, 6, 16, 10, 47, 49, 25, 18, 29, 30, 31, 32, 46, 48,
        14, 12, 27, 39, 37, 21, 13, 11, 24, 38, 36, 20,
        34, 3, 26, 44, 33, 45, 50, 4, 23, 40,
    }
    for cid in range(len(comps)):
        if cid not in handled:
            print(f"  [WARN] Unhandled island cid={cid} (nv={len(comps[cid])})")

    # =========================================================================
    # SOP v3.2 C0 CONTINUOUS BODY & OVERHEAD ADAPTATION
    # =========================================================================
    chin_y = 0.690
    head_pivot_y = chin_y
    y_hem = 0.315
    body_y_scale = 0.930

    def map_body_y(raw_y):
        if raw_y >= y_hem:
            return y_hem + (raw_y - y_hem) * body_y_scale
        return raw_y * 0.96

    def xform_body_shared(p):
        sh_t = float(np.clip((p[1] - 0.42) / 0.24, 0.0, 1.0))
        sx = torso_scale_x * (1.0 - 0.10 * sh_t)
        nx = p[0] * sx
        ny = map_body_y(p[1])
        if p[1] > 0.48 and abs(p[0]) > 0.075:
            out_t = float(np.clip((abs(p[0]) - 0.075) / 0.13, 0.0, 1.0))
            ny -= 0.018 * sh_t * out_t
        if p[1] > 0.650:
            t_top = float(np.clip((p[1] - 0.650) / 0.060, 0.0, 1.0))
            ny = min(ny, 0.628 + (p[1] - 0.650) * 0.14)
            nx *= (1.0 - 0.24 * t_top)
        return np.array([nx, ny, p[2] * 0.95], dtype=np.float32)

    part_polys["Torso"] = [([xform_body_shared(p) for p in pts], uvs) for pts, uvs in part_polys["Torso"]]
    part_polys["Torso"].extend(make_cylinder_uv_polys(0.0, 0.004, 0.580, 0.730, 0.034, 0.030, pal_idx=0, sides=12))

    for akey in ("ArmL", "ArmR"):
        part_polys[akey] = [([xform_body_shared(p) for p in pts], uvs) for pts, uvs in part_polys[akey]]
    armL_cut_ctr = xform_body_shared(armL_cut_ctr)
    armR_cut_ctr = xform_body_shared(armR_cut_ctr)

    # Legs & chunky Mary Janes: leg_top ~0.356m, boot_w ~0.165m
    boot_y_split = 0.155
    raw_leg_top = 0.391
    leg_top_target = 0.356
    for lkey, sign in (("LegL", +1.0), ("LegR", -1.0)):
        l_arr = np.array([p for pts, _ in part_polys[lkey] for p in pts], dtype=np.float32)
        cx_raw = float(l_arr[:, 0].mean())
        cx_new = sign * 0.088
        new_polys = []
        for pts, uvs in part_polys[lkey]:
            npts = []
            for p in pts:
                is_shoe = (p[1] <= 0.155)
                wx_scale = 1.40 if is_shoe else 0.92
                nx = cx_new + (p[0] - cx_raw) * wx_scale
                if p[1] <= boot_y_split:
                    ny = p[1] * 1.05
                else:
                    t = (p[1] - boot_y_split) / max(1e-5, raw_leg_top - boot_y_split)
                    ny = boot_y_split * 1.05 + t * (leg_top_target - boot_y_split * 1.05)
                nz = p[2] * (1.04 if is_shoe else 0.95)
                npts.append(np.array([nx, ny, nz], dtype=np.float32))
            new_polys.append((npts, uvs))
        part_polys[lkey] = new_polys

    # --- Head, Bob Hair (Hair Top = 1.182m), Headband (HeadAcc), Bunny Ears (EarL/R), Twin-Tails ---
    hair_pts_all = np.array([p for pts, _ in part_polys["Hair"] for p in pts], dtype=np.float32)
    raw_hair_top = float(hair_pts_all[:, 1].max())
    raw_hair_bot = float(hair_pts_all[:, 1].min())
    raw_hair_w = float(hair_pts_all[:, 0].max() - hair_pts_all[:, 0].min())

    target_hair_top = 1.182
    target_hair_w = 0.678
    hair_bot_target = chin_y - 0.022  # Reveals dainty neck & pink jirai collar bow cleanly!
    hx_scale = target_hair_w / max(1e-5, raw_hair_w)
    hy_scale = (target_hair_top - hair_bot_target) / max(1e-5, raw_hair_top - raw_hair_bot)
    hz_scale = hair_scale_z
    hair_z_shift = -0.015

    head_ctr = np.array([0.0, chin_y + 0.221, 0.004], dtype=np.float32)
    clear_radii = np.array([0.236, 0.236, 0.236], dtype=np.float32)

    def xform_head_pt(p, enforce_skull_wrap=False, tuck_front_bangs=False):
        nx = p[0] * hx_scale
        ny = hair_bot_target + (p[1] - raw_hair_bot) * hy_scale
        if p[2] > 0.05:
            nz = 0.05 * hz_scale + (p[2] - 0.05) * 0.96 + hair_z_shift
        else:
            nz = p[2] * hz_scale + hair_z_shift
            back_t = float(np.clip((0.05 - p[2]) / 0.16, 0.0, 1.0))
            nz -= 0.020 * back_t
        pt = np.array([nx, ny, nz], dtype=np.float32)

        if enforce_skull_wrap:
            in_face_window = (abs(pt[0]) < 0.115 and (chin_y - 0.01) <= pt[1] <= (chin_y + 0.135) and pt[2] > 0.165)
            if not in_face_window:
                d = pt - head_ctr
                norm_r = float(np.sqrt((d[0] / clear_radii[0]) ** 2 + (d[1] / clear_radii[1]) ** 2 + (d[2] / clear_radii[2]) ** 2))
                if 0.15 < norm_r < 1.0:
                    pt = head_ctr + d * (1.0 / norm_r)

        if tuck_front_bangs and pt[2] > 0.242 and abs(pt[0]) < 0.22 and pt[1] < 1.14:
            pt[2] = 0.242 + (pt[2] - 0.242) * 0.24

        return pt

    for k in ("Hair", "HeadAcc", "EarL", "EarR"):
        do_wrap = (k == "Hair")
        part_polys[k] = [([xform_head_pt(p, enforce_skull_wrap=do_wrap, tuck_front_bangs=do_wrap) for p in pts], uvs) for pts, uvs in part_polys[k]]

    # Transform 2-segment twin-tails using same head transform!
    for k in ("TwinTailL_0", "TwinTailL_1", "TwinTailR_0", "TwinTailR_1"):
        part_polys[k] = [([xform_head_pt(p) for p in pts], uvs) for pts, uvs in part_polys[k]]

    ttL0_piv = xform_head_pt(ttL_root_cut)
    ttL1_piv = xform_head_pt(ttL_mid_cut)
    ttR0_piv = xform_head_pt(ttR_root_cut)
    ttR1_piv = xform_head_pt(ttR_mid_cut)

    def poly_bounds_uv(plist):
        arr = np.array([p for pts, _ in plist for p in pts], dtype=np.float32)
        return arr.min(axis=0), arr.max(axis=0), arr.mean(axis=0), arr

    t_min, _, _, _ = poly_bounds_uv(part_polys["Torso"])
    _, ll_max, ll_avg, _ = poly_bounds_uv(part_polys["LegL"])
    _, lr_max, lr_avg, _ = poly_bounds_uv(part_polys["LegR"])

    def compute_upright_ear_pivot_tip(plist):
        _, _, _, arr = poly_bounds_uv(plist)
        ymin, ymax = float(arr[:, 1].min()), float(arr[:, 1].max())
        base_pts = arr[arr[:, 1] <= ymin + 0.030]
        tip_pts = arr[arr[:, 1] >= ymax - 0.030]
        piv = base_pts.mean(axis=0)
        piv[1] -= 0.010
        return piv, tip_pts.mean(axis=0) - piv

    earL_piv, earL_tip = compute_upright_ear_pivot_tip(part_polys["EarL"])
    earR_piv, earR_tip = compute_upright_ear_pivot_tip(part_polys["EarR"])

    _, _, _, ttL1_arr = poly_bounds_uv(part_polys["TwinTailL_1"])
    _, _, _, ttR1_arr = poly_bounds_uv(part_polys["TwinTailR_1"])
    ttL1_tip = ttL1_arr[ttL1_arr[:, 1] <= float(ttL1_arr[:, 1].min()) + 0.045].mean(axis=0) - ttL1_piv
    ttR1_tip = ttR1_arr[ttR1_arr[:, 1] <= float(ttR1_arr[:, 1].min()) + 0.045].mean(axis=0) - ttR1_piv

    _, _, _, al_arr = poly_bounds_uv(part_polys["ArmL"])
    _, _, _, ar_arr = poly_bounds_uv(part_polys["ArmR"])
    handL_ctr = al_arr[al_arr[:, 0] >= np.percentile(al_arr[:, 0], 84)].mean(axis=0)
    handR_ctr = ar_arr[ar_arr[:, 0] <= np.percentile(ar_arr[:, 0], 16)].mean(axis=0)

    armL_piv_rh = np.array([float(armL_cut_ctr[0]), float(armL_cut_ctr[1] + 0.015), float(armL_cut_ctr[2])], dtype=np.float32)
    armR_piv_rh = np.array([float(armR_cut_ctr[0]), float(armR_cut_ctr[1] + 0.015), float(armR_cut_ctr[2])], dtype=np.float32)

    pivots = {
        "Torso":       [0.0, float(t_min[1] + 0.04), 0.0],
        "Head":        [0.0, float(head_pivot_y), 0.0],
        "Hair":        [0.0, float(head_pivot_y), 0.0],
        "HeadAcc":     [0.0, float(head_pivot_y), 0.0],
        "FacePlate":   [0.0, float(head_pivot_y), 0.0],
        "EarL":        [float(earL_piv[0]), float(earL_piv[1]), float(earL_piv[2])],
        "EarR":        [float(earR_piv[0]), float(earR_piv[1]), float(earR_piv[2])],
        "TwinTailL":   [float(ttL0_piv[0]), float(ttL0_piv[1]), float(ttL0_piv[2])],
        "TwinTailL_0": [float(ttL0_piv[0]), float(ttL0_piv[1]), float(ttL0_piv[2])],
        "TwinTailL_1": [float(ttL1_piv[0]), float(ttL1_piv[1]), float(ttL1_piv[2])],
        "TwinTailR":   [float(ttR0_piv[0]), float(ttR0_piv[1]), float(ttR0_piv[2])],
        "TwinTailR_0": [float(ttR0_piv[0]), float(ttR0_piv[1]), float(ttR0_piv[2])],
        "TwinTailR_1": [float(ttR1_piv[0]), float(ttR1_piv[1]), float(ttR1_piv[2])],
        "ArmL":        [float(armL_piv_rh[0]), float(armL_piv_rh[1]), float(armL_piv_rh[2])],
        "ArmR":        [float(armR_piv_rh[0]), float(armR_piv_rh[1]), float(armR_piv_rh[2])],
        "LegL":        [float(ll_avg[0]), float(ll_max[1] - 0.01), float(ll_avg[2] * 0.35)],
        "LegR":        [float(lr_avg[0]), float(lr_max[1] - 0.01), float(lr_avg[2] * 0.35)],
    }

    all_y_max = max(float(poly_bounds_uv(part_polys[k])[1][1]) for k in ("Hair", "HeadAcc", "EarL", "EarR"))
    handL_rel_rh = handL_ctr - armL_piv_rh
    handR_rel_rh = handR_ctr - armR_piv_rh

    manifest = {
        "character": "MizukiJirai",
        "height_meters": round(all_y_max, 4),
        "floating_ears": False,
        "pivots_obj_rh": {k: [round(x, 5) for x in v] for k, v in pivots.items()},
        "pivots_unity_lh": {k: [round(-v[0], 5), round(v[1], 5), round(v[2], 5)] for k, v in pivots.items()},
        "spring_tips_unity_lh": {
            "EarL":        [round(float(-earL_tip[0]), 5), round(float(earL_tip[1]), 5), round(float(earL_tip[2]), 5)],
            "EarR":        [round(float(-earR_tip[0]), 5), round(float(earR_tip[1]), 5), round(float(earR_tip[2]), 5)],
            "TwinTailL_1": [round(float(-ttL1_tip[0]), 5), round(float(ttL1_tip[1]), 5), round(float(ttL1_tip[2]), 5)],
            "TwinTailR_1": [round(float(-ttR1_tip[0]), 5), round(float(ttR1_tip[1]), 5), round(float(ttR1_tip[2]), 5)],
        },
        "sockets_local_unity_lh": {
            "HandL": [round(float(-handL_rel_rh[0]), 5), round(float(handL_rel_rh[1]), 5), round(float(handL_rel_rh[2]), 5)],
            "HandR": [round(float(-handR_rel_rh[0]), 5), round(float(handR_rel_rh[1]), 5), round(float(handR_rel_rh[2]), 5)],
        },
        "parts": {},
    }

    for part_name in ["Torso", "Hair", "HeadAcc", "EarL", "EarR", "TwinTailL_0", "TwinTailL_1", "TwinTailR_0", "TwinTailR_1", "ArmL", "ArmR", "LegL", "LegR"]:
        piv = np.array(pivots[part_name], dtype=np.float32)
        obj_file = os.path.join(out_dir, f"Part_{part_name}.obj")
        nv, npoly, ntri = write_uv_part_obj(obj_file, part_polys[part_name], piv)
        manifest["parts"][part_name] = {"file": f"Part_{part_name}.obj", "verts": nv, "polys": npoly, "tris": ntri}

    shared_dir = os.path.normpath(os.path.join(out_dir, "..", "_Shared"))

    def mount_shared_obj(src_name, dst_name, z_offset):
        src_p = os.path.join(shared_dir, src_name)
        dst_p = os.path.join(out_dir, dst_name)
        out_l, vcnt, fcnt, tcnt = [], 0, 0, 0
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

    with open(os.path.join(out_dir, "rig_manifest.json"), "w", encoding="utf-8") as mf:
        json.dump(manifest, mf, indent=2)

    print(f"PROCESSED_MIZUKI_JIRAI_OK -> {out_dir}")
    print(f"Atlas PNG: {os.path.getsize(pal_path)} B | Total Height (with ears): {manifest['height_meters']} m")
    print(f"Total parts: {len(manifest['parts'])}, Total tris: {sum(p['tris'] for p in manifest['parts'].values())}")
    for k, info in manifest["parts"].items():
        print(f"  {k:12s}: verts={info['verts']:4d}, tris={info['tris']:4d}, pivot_unity={manifest['pivots_unity_lh'][k]}")


if __name__ == "__main__":
    base = os.path.join(
        os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
        "UnityProject", "Assets", "_Project", "Art", "Models", "Characters", "MizukiJirai"
    )
    parser = argparse.ArgumentParser()
    parser.add_argument("--obj", default=os.path.join(base, "RawBaseline", "Mesh_MizukiJirai_RawTripo.obj"))
    parser.add_argument("--tex", default=os.path.join(base, "RawBaseline", "Tex_MizukiJirai_RawTripo.jpg"))
    parser.add_argument("--out", default=base)
    args = parser.parse_args()
    process_mizuki_jirai(args.obj, args.tex, args.out)
