#!/usr/bin/env python3
"""
Tripo Smart Mesh P2 -> Articulated UV-Preserving 16-Color Quantized Chibi Pipeline
for MizukiWitch (弥月(魔女服)).

SOP v3.2 Architecture:
  1. Preserves exact Tripo UVs across ornate black/blue-grey/gold witch cloak,
     white bunny+clover cloak emblem, tilted wide-brim witch hat (double-sided _Cull=0),
     silver bunny-ear buckle, and slate-cuffed chunky platform boots inside a
     1024x1024 FilterMode.Point 16-color quantized atlas (Swatch 0 = SkinIvory).
  2. Articulated hair & ears:
       - Part_Hair: creamy-blonde crown, blunt bangs (snug at Z in [0.236..0.252], ZERO awning shadow),
         cheek-wrapping side locks + left side braid + white streak;
       - Part_EarL / Part_EarR: droopy creamy-blonde lop bunny ears sliced cleanly from hair crown
         with tucked dome caps & PixelSpringBone soft bounce;
       - Part_Tail_0 / Part_Tail_1 (tailAsBackHair=true): 2-segment long straight blonde back-hair
         curtain below occiput with deep 10cm overlap under Part_Hair & PixelSpringBone floor collision.
  3. C0 continuous shared body deformation (xform_body_shared) across Torso, ArmL, ArmR:
       - Anchors skirt/leg junction cleanly while sloping outer shoulders down to ~0.625m,
         bridging a slim SkinIvory neck cylinder into _Shared/Canonical_Head.obj (chin ~0.688m,
         net_neck_clearance ~0.056m, Hair Top strictly ~1.182m, Hat Peak ~1.38-1.42m).
"""

import argparse
import json
import os
import shutil
from collections import defaultdict, deque
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
import mesh_slicer_common as msc

WITCH_PALETTE = [
    ("SkinIvory",       (252, 226, 214)),  # 0  MANDATORY Skin (matches Mizuki Swatch 0 for shared 24 faces!)
    ("HairCream",       (238, 226, 192)),  # 1  warm luminous creamy light-blonde hair & droopy lop ears
    ("HairCreamShade",  (206, 190, 152)),  # 2  subtle champagne-beige underside hair depth
    ("HairWhiteStreak", (252, 250, 252)),  # 3  crisp white front highlight lock, temple X clip, bunny emblem, 4-leaf clover
    ("CloakCharcoal",   ( 54,  50,  64)),  # 4  lifted readable matte charcoal-black witch cloak, skirt & hat crown
    ("CloakDeep",       ( 38,  35,  46)),  # 5  deeper charcoal pleated skirt / boot upper / hat underside shadow
    ("HatSlate",        ( 86,  94, 118)),  # 6  distinct slate blue-grey witch hat brim underside & folded boot cuffs
    ("BowNavy",         ( 64,  72,  96)),  # 7  dark navy-slate chest collar ribbon bow
    ("GoldTrim",        (222, 194, 128)),  # 8  warm antique gold frog clasps, chest chains & cuff diamond trims
    ("SilverBuckle",    (198, 204, 216)),  # 9  crisp silver bunny-ear hat buckle & boot buckles
    ("StockingCharcoal",( 58,  52,  62)),  # 10 lifted charcoal over-knee stockings & garter strap
    ("PureWhite",       (248, 246, 252)),  # 11 pure white cloak bunny silhouette & clover detail
    ("CloakMidGrey",    (112, 112, 128)),  # 12 subtle grey trim / pinstripe highlight
    ("BootSoleDark",    ( 34,  31,  40)),  # 13 chunky platform boot sole
    ("HairBraidShade",  (184, 166, 130)),  # 14 slightly warmer braid shadow accent
    ("AccReserved",     (154, 160, 178)),  # 15 cool pewter accent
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


def sample_face_rgb(fi, UV, face_uvs, tex):
    th, tw, _ = tex.shape
    u = float(np.mean([UV[ti][0] for ti in face_uvs[fi]]))
    v = float(np.mean([UV[ti][1] for ti in face_uvs[fi]]))
    return tex[int(np.clip(1.0 - v, 0.0, 1.0) * (th - 1)), int(np.clip(u, 0.0, 1.0) * (tw - 1))]


def make_uv_mask_from_fids(UV, face_uvs, fid_list, dilate_iters=4):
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
    """
    1024x1024 FilterMode.Point hybrid palette atlas:
      - x=[0..63]: pure SkinIvory Swatch 0 (Canonical_Head!)
      - x=[64..127]: 16 pure swatches
      - x=[128..1023]: per-region restricted-palette clean toon atlas preserving white bunny+clover,
        gold frog clasps, navy bow, slate hat lining, slate boot cuffs, and crisp thigh garter!
    """
    atlas = np.zeros((ATLAS_H, ATLAS_W, 3), dtype=np.uint8)
    atlas[:, 0:64, :] = WITCH_PALETTE[0][1]
    for idx, (_, rgb) in enumerate(WITCH_PALETTE):
        x0 = 64 + idx * 4
        atlas[:, x0:x0 + 4, :] = rgb

    clean_pil = tex_pil.resize((UV_RIGHT_W, ATLAS_H), Image.LANCZOS)
    src = np.array(clean_pil, dtype=np.float32)
    R, G, B = src[:, :, 0], src[:, :, 1], src[:, :, 2]
    lum = (R + G + B) / 3.0
    warm_rg = R - B

    pal_rgb = np.array([rgb for _, rgb in WITCH_PALETTE], dtype=np.uint8)
    q = np.empty((ATLAS_H, UV_RIGHT_W, 3), dtype=np.uint8)
    q[:, :] = pal_rgb[4]  # Lifted readable CloakCharcoal default!

    # Strictly scope upper torso clasps so lower skirt bounce (y <= 0.48) never maps to GoldTrim!
    upper_torso_fids = [fi for fi in comp_face_ids[1] if float(V[faces[fi], 1].mean()) > 0.48] + list(comp_face_ids[4])
    mask_torso = make_uv_mask_from_fids(UV, face_uvs, comp_face_ids[1] + comp_face_ids[4], dilate_iters=4)
    mask_torso_upper = make_uv_mask_from_fids(UV, face_uvs, upper_torso_fids, dilate_iters=3)
    mask_hat   = make_uv_mask_from_fids(UV, face_uvs, comp_face_ids[5] + comp_face_ids[6], dilate_iters=1)
    mask_boots = make_uv_mask_from_fids(UV, face_uvs, comp_face_ids[2] + comp_face_ids[3], dilate_iters=4)
    mask_legs  = make_uv_mask_from_fids(UV, face_uvs, comp_face_ids[7] + comp_face_ids[11], dilate_iters=4)
    mask_bow   = make_uv_mask_from_fids(UV, face_uvs, comp_face_ids[16] + comp_face_ids[34] + comp_face_ids[36] + comp_face_ids[44] + comp_face_ids[45], dilate_iters=3)

    # --- 1. Cloak / Sleeves / Skirt (cid=1, 4): CloakCharcoal, CloakDeep, PureWhite (bunny+clover!), GoldTrim (clasps!), CloakMidGrey ---
    # Strictly scoped to mask_torso so ZERO blonde hair UV islands turn gold! High-neck black collar needs NO bare skin mask!
    is_white_emblem = mask_torso & (lum > 106) & (np.abs(R - B) < 28)
    is_gold_clasp   = mask_torso_upper & (~is_white_emblem) & (R > 92) & (G > 78) & (warm_rg > 20) & (lum > 64)
    is_mid_trim     = mask_torso & (~is_white_emblem) & (~is_gold_clasp) & (lum >= 58) & (lum <= 106)
    is_deep_shadow  = mask_torso & (~is_white_emblem) & (~is_gold_clasp) & (~is_mid_trim) & (lum < 22)

    q[is_deep_shadow]  = pal_rgb[5]
    q[is_mid_trim]     = pal_rgb[12]
    q[is_gold_clasp]   = pal_rgb[8]
    q[is_white_emblem] = pal_rgb[11]

    # --- 2. Navy Collar Bow (cid=16, 34, 36, 44, 45) ---
    bow_hi = mask_bow & (lum > 72)
    bow_base = mask_bow & (~bow_hi)
    q[bow_base] = pal_rgb[7]
    q[bow_hi]   = pal_rgb[12]

    # --- 3. Witch Hat (cid=5, 6): Slate blue-grey underside + lifted charcoal top + gold star/cord + strict high-threshold white ---
    hat_white = mask_hat & (lum > 152) & (np.abs(R - B) < 20)
    hat_gold  = mask_hat & (~hat_white) & (R > 102) & (warm_rg > 22) & (lum > 70)
    hat_slate = mask_hat & (~hat_white) & (~hat_gold) & ((B - R) > 10.0) & (lum >= 54)
    hat_dark  = mask_hat & (~hat_white) & (~hat_gold) & (~hat_slate)
    q[hat_dark]  = pal_rgb[4]
    q[hat_slate] = pal_rgb[6]
    q[hat_gold]  = pal_rgb[8]
    q[hat_white] = pal_rgb[11]

    # --- 4. Chunky Boots (cid=2, 3): HatSlate folded cuffs + CloakCharcoal boot body + GoldTrim star + SilverBuckle ---
    boot_silver = mask_boots & (lum > 135) & (np.abs(R - B) < 22)
    boot_gold   = mask_boots & (~boot_silver) & (R > 105) & (warm_rg > 22)
    boot_slate  = mask_boots & (~boot_silver) & (~boot_gold) & ((B - R) >= 4.0) & (lum >= 45)
    boot_sole   = mask_boots & (~boot_silver) & (~boot_gold) & (~boot_slate) & (lum < 24)
    boot_body   = mask_boots & (~boot_silver) & (~boot_gold) & (~boot_slate) & (~boot_sole)
    q[boot_body]   = pal_rgb[4]
    q[boot_sole]   = pal_rgb[5]
    q[boot_slate]  = pal_rgb[6]
    q[boot_gold]   = pal_rgb[8]
    q[boot_silver] = pal_rgb[9]

    # --- 5. Wire-Stick Legs (cid=7, 11): Bare ivory thighs + black thigh garter + lifted charcoal over-knee stockings ---
    leg_skin = mask_legs & (R > 128) & ((R - B) > 18) & (lum > 100)
    leg_silver = mask_legs & (~leg_skin) & (lum > 130) & (np.abs(R - B) < 20)
    leg_garter = mask_legs & (~leg_skin) & (~leg_silver) & (lum < 22)
    leg_stock = mask_legs & (~leg_skin) & (~leg_silver) & (~leg_garter)
    q[leg_stock]  = pal_rgb[10]
    q[leg_garter] = pal_rgb[13]
    q[leg_silver] = pal_rgb[9]
    q[leg_skin]   = pal_rgb[0]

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


def clip_uv_mesh_by_plane_with_caps(polys_uv, n_out, d_val, cap_swatch_idx=4, cap_tuck_depth=0.036):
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

    lines = ["# Chu2uDungeon MizukiWitch SOP v3.2 Articulated Part\n"]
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


def process_mizuki_witch(
    obj_path,
    tex_path,
    out_dir,
    total_height=1.38,
    torso_scale_x=0.83,
    body_scale_y=0.98,
    hair_scale_z=1.08,
    canonical_z_off=-0.044,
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

    # Center anatomical spine on X=0, Z=0 using symmetric wire legs (cid=7, 11)
    leg_pts = np.vstack([V[comps[7]], V[comps[11]]])
    V[:, 0] -= float(leg_pts[:, 0].mean())
    V[:, 2] -= float(leg_pts[:, 2].mean())

    pal_path = os.path.join(out_dir, "Tex_MizukiWitch_Palette.png")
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

    DROP_ISLANDS = {
        29,          # Raw Tripo head skull (replaced by Canonical_Head + Canonical_FacePlate)
        42, 43,      # Raw baked eyes
        31, 35, 38,  # Thin loose brim chain lines (already painted cleanly onto cid=5 hat brim!)
        50,          # 1-face stray speck
    }

    # --- 1. Hair, Droopy Lop Bunny Ears, and 2-Segment Back Hair Curtain ---
    # Slice droopy bunny ears off cid=0 at |X| ~= 0.228 (y in [0.74..0.98]),
    # then split back hair below y_occiput = 0.785 into Part_Tail_0 + Part_Tail_1!
    c0_hair_polys = []
    for fi in comp_face_ids[0]:
        pts = [V[vi].copy() for vi in faces[fi]]
        fr, fg, fb = [float(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
        lum = (fr + fg + fb) / 3.0
        ctr = np.mean(pts, axis=0)
        pal_idx = 2 if (lum < 176 or (ctr[2] < -0.05 and ctr[1] < 0.78 and lum < 192)) else 1
        su = swatch_uv(pal_idx)
        c0_hair_polys.append((pts, [su.copy() for _ in pts]))

    # Add side hair strands & braid (cid=8, 28, 9, 14, 15)
    # cid=8, 28: left side braid (HairCream / HairBraidShade) -> stays in Hair (front side cheek!)
    for cid in (8, 28):
        for fi in comp_face_ids[cid]:
            pts = [V[vi].copy() for vi in faces[fi]]
            su = swatch_uv(14 if cid == 28 else 1)
            part_polys["Hair"].append((pts, [su.copy() for _ in pts]))
    # cid=9: crisp white front highlight hair streak
    c9_raw = island_uv_polys(9, force_swatch=3)
    part_polys["Hair"].extend(inflate_and_scale_uv_polys(c9_raw, scale_xyz=(1.03, 1.0, 1.03), inflate_dist=0.0015))
    # cid=14, 15: back side-hair wisps -> merge into c0_hair_polys BEFORE splitting back hair curtain!
    for cid in (14, 15):
        for fi in comp_face_ids[cid]:
            pts = [V[vi].copy() for vi in faces[fi]]
            su = swatch_uv(1)
            c0_hair_polys.append((pts, [su.copy() for _ in pts]))

    # Slice Left (+X) & Right (-X) Droopy Lop Bunny Ears from c0_hair_polys (only faces in y in [0.74..0.98]!)
    ear_band_polys, non_ear_polys = [], []
    for pts, uvs in c0_hair_polys:
        ctr = np.mean(pts, axis=0)
        if 0.745 <= ctr[1] <= 0.975 and abs(ctr[0]) >= 0.195 and -0.130 <= ctr[2] <= 0.125:
            ear_band_polys.append((pts, uvs))
        else:
            non_ear_polys.append((pts, uvs))

    n_earL = np.array([0.96, -0.28, 0.0], dtype=np.float32)
    n_earR = np.array([-0.96, -0.28, 0.0], dtype=np.float32)
    d_ear = float(np.dot(np.array([0.225, 0.87, 0.0]), n_earL))  # 0.96*0.225 - 0.28*0.87 = -0.0276

    tmp_mid, earL_polys, earL_cut = clip_uv_mesh_by_plane_with_caps(ear_band_polys, n_earL, d_ear, cap_swatch_idx=1, cap_tuck_depth=0.026)
    ear_mid_kept, earR_polys, earR_cut = clip_uv_mesh_by_plane_with_caps(tmp_mid, n_earR, d_ear, cap_swatch_idx=1, cap_tuck_depth=0.026)
    non_ear_polys.extend(ear_mid_kept)

    part_polys["EarL"].extend(inflate_and_scale_uv_polys(earL_polys, center=earL_cut, scale_xyz=(1.14, 1.12, 1.15), inflate_dist=0.003))
    part_polys["EarR"].extend(inflate_and_scale_uv_polys(earR_polys, center=earR_cut, scale_xyz=(1.14, 1.12, 1.15), inflate_dist=0.003))

    # Split Back Hair Curtain below occiput (z < 0.035 & y < 0.86) into Part_Hair (upper) + back_hair_polys (lower)
    hair_cut_y = 0.790
    back_hair_top_y = 0.885
    back_hair_polys = []
    for pts, uvs in non_ear_polys:
        ctr = np.mean(pts, axis=0)
        if ctr[2] >= 0.035 or ctr[1] >= back_hair_top_y:
            part_polys["Hair"].append((pts, uvs))
        elif ctr[1] < hair_cut_y:
            back_hair_polys.append((pts, uvs))
        else:
            # Overlap zone [0.790..0.885] goes to BOTH Part_Hair and Part_Tail_0 (10cm overlap inside hair cap -> 0 gap!)
            part_polys["Hair"].append((pts, uvs))
            back_hair_polys.append((pts, uvs))

    # --- 2. HeadAcc: Large Back-Tilted Witch Hat + Bunny Buckle + White Clover (hat) + Temple Clip + Black Bow (pinned to bangs) ---
    hat_polys = []
    # Hat brim (cid=5) & crown (cid=6) -> keep UV!
    hat_polys.extend(island_uv_polys(5))
    hat_polys.extend(island_uv_polys(6))
    # Silver bunny-ear buckle (cid=10, 21, 22, 41, 46) -> moves with witch hat!
    for cid in (10, 21, 22, 41, 46):
        hat_polys.extend(inflate_and_scale_uv_polys(island_uv_polys(cid, force_swatch=9), inflate_dist=0.0022))
    # White 4-leaf clover (cid=30, 33) -> moves with witch hat!
    for cid in (30, 33):
        hat_polys.extend(inflate_and_scale_uv_polys(island_uv_polys(cid, force_swatch=11), scale_xyz=(1.12, 1.12, 1.12), inflate_dist=0.0022))
    # White temple X clip (cid=25) -> stays pinned onto front hair bangs!
    part_polys["HeadAcc"].extend(inflate_and_scale_uv_polys(island_uv_polys(25, force_swatch=11), scale_xyz=(1.12, 1.12, 1.12), inflate_dist=0.0025))
    # Left-side black ribbon bow on bang (cid=39, 40, 47, 48, 49) -> stays pinned onto side hair!
    for cid in (39, 40, 47, 48, 49):
        part_polys["HeadAcc"].extend(inflate_and_scale_uv_polys(island_uv_polys(cid, force_swatch=4), scale_xyz=(1.12, 1.12, 1.12), inflate_dist=0.0025))

    # --- 3. Torso + Sleeves Slice (cid=1 + cid=4 + bows/chains) ---
    c1_polys = island_uv_polys(1)
    # Oblique shoulder slice planes separating flaring sleeves cleanly & symmetrically around c1 shoulder center!
    c1_pts = np.array([V[vi] for vi in comps[1]], dtype=np.float32)
    sh_c1 = c1_pts[c1_pts[:, 1] > 0.45]
    x_torso_ctr = 0.5 * (float(sh_c1[:, 0].min()) + float(sh_c1[:, 0].max())) if len(sh_c1) else 0.0
    n_armL = np.array([0.94, 0.34, 0.0], dtype=np.float32)
    n_armR = np.array([-0.94, 0.34, 0.0], dtype=np.float32)
    d_armL = 0.350 + 0.94 * x_torso_ctr
    d_armR = 0.350 - 0.94 * x_torso_ctr

    torso_tmp, armL_sl, armL_cut_ctr = clip_uv_mesh_by_plane_with_caps(c1_polys, n_armL, d_armL, cap_swatch_idx=4, cap_tuck_depth=0.036)
    torso_main, armR_sl, armR_cut_ctr = clip_uv_mesh_by_plane_with_caps(torso_tmp, n_armR, d_armR, cap_swatch_idx=4, cap_tuck_depth=0.036)
    part_polys["Torso"].extend(torso_main)
    part_polys["Torso"].extend(island_uv_polys(4))  # Black pleated skirt
    for cid in (16, 34, 36, 44, 45):
        part_polys["Torso"].extend(island_uv_polys(cid))  # Navy collar bow
    for cid in (23, 24):
        part_polys["Torso"].extend(island_uv_polys(cid, force_swatch=4))  # Shoulder capelet bows
    for cid in (17, 18, 32, 37):
        part_polys["Torso"].extend(island_uv_polys(cid, force_swatch=8))  # Gold cloak chains & chest clasps

    # --- 4. Arms & Spherical Hands ---
    part_polys["ArmL"].extend(armL_sl)
    part_polys["ArmL"].extend(island_uv_polys(13, force_swatch=0))  # SkinIvory spherical ball hand (+X)
    part_polys["ArmR"].extend(armR_sl)
    part_polys["ArmR"].extend(island_uv_polys(12, force_swatch=0))  # SkinIvory spherical ball hand (-X)

    # --- 5. Legs & Chunky Slate-Cuffed Boots ---
    part_polys["LegL"].extend(island_uv_polys(11))  # Left wire leg (+X)
    for cid in (3, 20, 27):
        part_polys["LegL"].extend(island_uv_polys(cid))
    part_polys["LegR"].extend(island_uv_polys(7))   # Right wire leg with thigh garter (-X)
    for cid in (2, 19, 26):
        part_polys["LegR"].extend(island_uv_polys(cid))

    handled = DROP_ISLANDS | {0, 8, 28, 9, 14, 15, 5, 6, 10, 21, 22, 41, 46, 30, 33, 25, 39, 40, 47, 48, 49, 1, 4, 16, 34, 36, 44, 45, 23, 24, 17, 18, 32, 37, 13, 12, 11, 3, 20, 27, 7, 2, 19, 26}
    for cid in range(len(comps)):
        if cid not in handled:
            print(f"  [WARN] Unhandled island cid={cid} (nv={len(comps[cid])})")

    # =========================================================================
    # SOP v3.2 C0 CONTINUOUS BODY & OVERHEAD ADAPTATION
    #   - Anchors cloak/skirt hem & leg height cleanly;
    #   - Slopes outer shoulders smoothly down to ~0.625m -> net_neck_clearance ~0.056m!
    #   - Applies IDENTICAL xform_body_shared(p) across Torso, ArmL, ArmR, cut pivots!
    # =========================================================================
    chin_y = 0.692
    head_pivot_y = chin_y
    y_hem = 0.320
    body_y_scale = 0.935

    def map_body_y(raw_y):
        if raw_y >= y_hem:
            return y_hem + (raw_y - y_hem) * body_y_scale
        return raw_y * 0.96

    def xform_body_shared(p):
        sh_t = float(np.clip((p[1] - 0.42) / 0.24, 0.0, 1.0))
        sx = torso_scale_x * (1.0 - 0.09 * sh_t)
        nx = p[0] * sx
        ny = map_body_y(p[1])
        # Smoothly slope outer upper shoulders downward (-1.6cm outside |x|>0.075)
        if p[1] > 0.48 and abs(p[0]) > 0.075:
            out_t = float(np.clip((abs(p[0]) - 0.075) / 0.13, 0.0, 1.0))
            ny -= 0.016 * sh_t * out_t
        # Tuck upper collar/throat peak cleanly below chin so bare neck shines cleanly!
        if p[1] > 0.650:
            t_top = float(np.clip((p[1] - 0.650) / 0.065, 0.0, 1.0))
            ny = min(ny, 0.630 + (p[1] - 0.650) * 0.14)
            nx *= (1.0 - 0.22 * t_top)
        return np.array([nx, ny, p[2] * 0.95], dtype=np.float32)

    part_polys["Torso"] = [([xform_body_shared(p) for p in pts], uvs) for pts, uvs in part_polys["Torso"]]
    # Dainty SkinIvory neck cylinder bridging cloak collar (0.58m) cleanly into Canonical_Head base (0.732m)!
    part_polys["Torso"].extend(make_cylinder_uv_polys(0.0, 0.004, 0.580, 0.732, 0.034, 0.030, pal_idx=0, sides=12))

    # Transform ArmL & ArmR via IDENTICAL xform_body_shared -> 0.000mm watertight shoulder seam!
    for akey in ("ArmL", "ArmR"):
        part_polys[akey] = [([xform_body_shared(p) for p in pts], uvs) for pts, uvs in part_polys[akey]]
    armL_cut_ctr = xform_body_shared(armL_cut_ctr)
    armR_cut_ctr = xform_body_shared(armR_cut_ctr)

    # Legs & chunky slate-cuffed boots: align leg_top ~0.358m, boot_w ~0.165m
    boot_y_split = 0.180
    raw_leg_top = 0.422
    leg_top_target = 0.358
    for lkey, sign in (("LegL", +1.0), ("LegR", -1.0)):
        l_arr = np.array([p for pts, _ in part_polys[lkey] for p in pts], dtype=np.float32)
        cx_raw = float(l_arr[:, 0].mean())
        cx_new = sign * 0.088
        new_polys = []
        for pts, uvs in part_polys[lkey]:
            npts = []
            for p in pts:
                is_boot = (p[1] <= 0.195)
                wx_scale = 1.38 if is_boot else 0.92
                nx = cx_new + (p[0] - cx_raw) * wx_scale
                if p[1] <= boot_y_split:
                    ny = p[1] * 1.04
                else:
                    t = (p[1] - boot_y_split) / max(1e-5, raw_leg_top - boot_y_split)
                    ny = boot_y_split * 1.04 + t * (leg_top_target - boot_y_split * 1.04)
                nz = p[2] * (1.06 if is_boot else 0.95)
                npts.append(np.array([nx, ny, nz], dtype=np.float32))
            new_polys.append((npts, uvs))
        part_polys[lkey] = new_polys

    # --- Head, Hair (Hair Top = 1.182m), Droopy Ears, and Witch Hat (HeadAcc) ---
    hair_pts_all = np.array([p for pts, _ in part_polys["Hair"] for p in pts], dtype=np.float32)
    raw_hair_top = float(hair_pts_all[:, 1].max())
    raw_hair_bot = float(hair_pts_all[:, 1].min())
    raw_hair_w = float(hair_pts_all[:, 0].max() - hair_pts_all[:, 0].min())

    target_hair_top = 1.182
    target_hair_w = 0.678
    hair_bot_target = chin_y - 0.045  # Front cheek locks frame chin nicely while revealing slender neck!
    hx_scale = target_hair_w / max(1e-5, raw_hair_w)
    hy_scale = (target_hair_top - hair_bot_target) / max(1e-5, raw_hair_top - raw_hair_bot)
    hz_scale = hair_scale_z
    hair_z_shift = -0.016

    head_ctr = np.array([0.0, chin_y + 0.221, 0.004], dtype=np.float32)
    clear_radii = np.array([0.236, 0.236, 0.236], dtype=np.float32)

    def xform_head_pt(p, enforce_skull_wrap=False, tuck_front_bangs=False, is_hat=False):
        nx = p[0] * (hx_scale * 0.98 if is_hat else hx_scale)
        ny = hair_bot_target + (p[1] - raw_hair_bot) * hy_scale
        if is_hat:
            # Keep witch hat seated snugly onto hair crown (~1.00..1.40m) with crisp tilt!
            ny += 0.018
        if p[2] > 0.05:
            nz = 0.05 * hz_scale + (p[2] - 0.05) * (1.00 if is_hat else 0.96) + hair_z_shift
        else:
            nz = p[2] * hz_scale + hair_z_shift
            back_t = float(np.clip((0.05 - p[2]) / 0.16, 0.0, 1.0))
            nz -= (0.015 if is_hat else 0.022) * back_t
        pt = np.array([nx, ny, nz], dtype=np.float32)

        if enforce_skull_wrap:
            in_face_window = (abs(pt[0]) < 0.115 and (chin_y - 0.01) <= pt[1] <= (chin_y + 0.135) and pt[2] > 0.165)
            if not in_face_window:
                d = pt - head_ctr
                norm_r = float(np.sqrt((d[0] / clear_radii[0]) ** 2 + (d[1] / clear_radii[1]) ** 2 + (d[2] / clear_radii[2]) ** 2))
                if 0.15 < norm_r < 1.0:
                    pt = head_ctr + d * (1.0 / norm_r)

        if tuck_front_bangs and pt[2] > 0.242 and abs(pt[0]) < 0.22 and pt[1] < 1.14:
            # Seat front bangs snugly at Z in [0.238..0.249] -> ZERO floating awning shadow!
            pt[2] = 0.242 + (pt[2] - 0.242) * 0.24

        return pt

    def xform_hat_pt(p):
        # Back-tilt (+16 deg lifting front +Z brim UP & shifting crown UP/BACK) so bangs & both eyes read clearly under 34-deg top-down pitch!
        nx = p[0] * 1.14
        ny = hair_bot_target + (p[1] - raw_hair_bot) * hy_scale
        nz = p[2] * (0.80 if p[2] > 0.0 else 0.96) + hair_z_shift
        th = np.deg2rad(16.5)
        c_t, s_t = float(np.cos(th)), float(np.sin(th))
        cy, cz = 1.07, -0.02
        dy0, dz0 = ny - cy, nz - cz
        ny2 = cy + dy0 * c_t + dz0 * s_t + 0.064
        nz2 = cz - dy0 * s_t + dz0 * c_t - 0.036
        return np.array([nx, ny2, nz2], dtype=np.float32)

    part_polys["Hair"] = [([xform_head_pt(p, enforce_skull_wrap=True, tuck_front_bangs=True) for p in pts], uvs) for pts, uvs in part_polys["Hair"]]
    # Slightly depress back hair crown (z < -0.07) inside hat cone so tilted brim never shows hair poke-through!
    for pts, _ in part_polys["Hair"]:
        for pt in pts:
            if pt[2] < -0.07 and pt[1] > 1.142 and abs(pt[0]) < 0.25:
                pt[1] = 1.142
    part_polys["HeadAcc"] = [([xform_head_pt(p, is_hat=False) for p in pts], uvs) for pts, uvs in part_polys["HeadAcc"]]
    part_polys["HeadAcc"].extend(([xform_hat_pt(p) for p in pts], uvs) for pts, uvs in hat_polys)
    for ekey in ("EarL", "EarR"):
        part_polys[ekey] = [([xform_head_pt(p, is_hat=False) for p in pts], uvs) for pts, uvs in part_polys[ekey]]

    # Transform & slice Back Hair Curtain (Part_Tail_0 + Part_Tail_1) below occiput!
    seam_y_new = hair_bot_target + (hair_cut_y - raw_hair_bot) * hy_scale

    def xform_back_hair_pt(p):
        t_dn = float(np.clip((hair_cut_y - p[1]) / max(1e-5, hair_cut_y - 0.42), 0.0, 1.0))
        sx_local = hx_scale * (1.0 - 0.04 * t_dn)
        nz = p[2] * hz_scale + hair_z_shift
        if p[2] < 0.05:
            back_t = float(np.clip((0.05 - p[2]) / 0.16, 0.0, 1.0))
            nz -= 0.022 * back_t
        if p[1] > hair_cut_y:
            ny = hair_bot_target + (p[1] - raw_hair_bot) * hy_scale
        else:
            ny = seam_y_new - (hair_cut_y - p[1]) * 0.94
            nz -= 0.014 * t_dn  # Gently clears capelet back!
        return np.array([p[0] * sx_local, ny, nz], dtype=np.float32)

    bh_xformed = [([xform_back_hair_pt(p) for p in pts], uvs) for pts, uvs in back_hair_polys]
    bh_arr = np.array([p for pts, _ in bh_xformed for p in pts], dtype=np.float32)
    bh_ymin, bh_ymax = float(bh_arr[:, 1].min()), float(bh_arr[:, 1].max())
    bh_mid_y = 0.52 * bh_ymin + 0.48 * bh_ymax  # Split right around mid-back hair

    tail0_uv, tail1_uv, tail1_cut = clip_uv_mesh_by_plane_with_caps(
        bh_xformed, np.array([0.0, -1.0, 0.0], dtype=np.float32), -bh_mid_y, cap_swatch_idx=1, cap_tuck_depth=0.065
    )
    # Also ensure Part_Tail_1 overlaps upward slightly inside Tail_0
    part_polys["Tail_0"] = tail0_uv
    part_polys["Tail_1"] = tail1_uv

    def poly_bounds_uv(plist):
        arr = np.array([p for pts, _ in plist for p in pts], dtype=np.float32)
        return arr.min(axis=0), arr.max(axis=0), arr.mean(axis=0), arr

    t_min, _, _, _ = poly_bounds_uv(part_polys["Torso"])
    _, ll_max, ll_avg, _ = poly_bounds_uv(part_polys["LegL"])
    _, lr_max, lr_avg, _ = poly_bounds_uv(part_polys["LegR"])

    # Ear pivots (top-inner root near hair crown) & tips (outer-lower droopy tip)
    def compute_droopy_ear_pivot_tip(plist, sign):
        _, _, _, arr = poly_bounds_uv(plist)
        scores = -arr[:, 0] * sign + arr[:, 1] * 0.8
        root_pts = arr[scores >= np.percentile(scores, 82)]
        tip_pts = arr[scores <= np.percentile(scores, 18)]
        piv = root_pts.mean(axis=0)
        return piv, tip_pts.mean(axis=0) - piv

    earL_piv, earL_tip = compute_droopy_ear_pivot_tip(part_polys["EarL"], +1.0)
    earR_piv, earR_tip = compute_droopy_ear_pivot_tip(part_polys["EarR"], -1.0)

    top_bh = bh_arr[bh_arr[:, 1] >= bh_ymax - 0.04]
    tail0_piv = top_bh.mean(axis=0) if len(top_bh) else np.array([0.0, seam_y_new, -0.14], dtype=np.float32)
    tail0_piv[0] = 0.0
    tail1_piv = np.array([0.0, float(tail1_cut[1]), float(tail1_cut[2])], dtype=np.float32)
    bot_bh = bh_arr[bh_arr[:, 1] <= bh_ymin + 0.05]
    tail1_tip = (bot_bh.mean(axis=0) if len(bot_bh) else np.array([0.0, bh_ymin, tail1_piv[2]], dtype=np.float32)) - tail1_piv
    tail1_tip[0] = 0.0

    # Hand sockets at outer ball hands
    _, _, _, al_arr = poly_bounds_uv(part_polys["ArmL"])
    _, _, _, ar_arr = poly_bounds_uv(part_polys["ArmR"])
    handL_ctr = al_arr[al_arr[:, 0] >= np.percentile(al_arr[:, 0], 84)].mean(axis=0)
    handR_ctr = ar_arr[ar_arr[:, 0] <= np.percentile(ar_arr[:, 0], 16)].mean(axis=0)

    armL_piv_rh = np.array([float(armL_cut_ctr[0]), float(armL_cut_ctr[1] + 0.015), float(armL_cut_ctr[2])], dtype=np.float32)
    armR_piv_rh = np.array([float(armR_cut_ctr[0]), float(armR_cut_ctr[1] + 0.015), float(armR_cut_ctr[2])], dtype=np.float32)

    pivots = {
        "Torso":     [0.0, float(t_min[1] + 0.04), 0.0],
        "Head":      [0.0, float(head_pivot_y), 0.0],
        "Hair":      [0.0, float(head_pivot_y), 0.0],
        "HeadAcc":   [0.0, float(head_pivot_y), 0.0],
        "FacePlate": [0.0, float(head_pivot_y), 0.0],
        "EarL":      [float(earL_piv[0]), float(earL_piv[1]), float(earL_piv[2])],
        "EarR":      [float(earR_piv[0]), float(earR_piv[1]), float(earR_piv[2])],
        "ArmL":      [float(armL_piv_rh[0]), float(armL_piv_rh[1]), float(armL_piv_rh[2])],
        "ArmR":      [float(armR_piv_rh[0]), float(armR_piv_rh[1]), float(armR_piv_rh[2])],
        "LegL":      [float(ll_avg[0]), float(ll_max[1] - 0.01), float(ll_avg[2] * 0.35)],
        "LegR":      [float(lr_avg[0]), float(lr_max[1] - 0.01), float(lr_avg[2] * 0.35)],
        "Tail":      [float(tail0_piv[0]), float(tail0_piv[1]), float(tail0_piv[2])],
        "Tail_0":    [float(tail0_piv[0]), float(tail0_piv[1]), float(tail0_piv[2])],
        "Tail_1":    [float(tail1_piv[0]), float(tail1_piv[1]), float(tail1_piv[2])],
    }

    all_y_max = max(float(poly_bounds_uv(part_polys[k])[1][1]) for k in ("Hair", "HeadAcc"))
    handL_rel_rh = handL_ctr - armL_piv_rh
    handR_rel_rh = handR_ctr - armR_piv_rh

    manifest = {
        "character": "MizukiWitch",
        "height_meters": round(all_y_max, 4),
        "floating_ears": False,
        "pivots_obj_rh": {k: [round(x, 5) for x in v] for k, v in pivots.items()},
        "pivots_unity_lh": {k: [round(-v[0], 5), round(v[1], 5), round(v[2], 5)] for k, v in pivots.items()},
        "spring_tips_unity_lh": {
            "EarL":   [round(float(-earL_tip[0]), 5), round(float(earL_tip[1]), 5), round(float(earL_tip[2]), 5)],
            "EarR":   [round(float(-earR_tip[0]), 5), round(float(earR_tip[1]), 5), round(float(earR_tip[2]), 5)],
            "Tail_1": [round(float(-tail1_tip[0]), 5), round(float(tail1_tip[1]), 5), round(float(tail1_tip[2]), 5)],
        },
        "sockets_local_unity_lh": {
            "HandL": [round(float(-handL_rel_rh[0]), 5), round(float(handL_rel_rh[1]), 5), round(float(handL_rel_rh[2]), 5)],
            "HandR": [round(float(-handR_rel_rh[0]), 5), round(float(handR_rel_rh[1]), 5), round(float(handR_rel_rh[2]), 5)],
        },
        "parts": {},
    }

    for part_name in ["Torso", "Hair", "HeadAcc", "EarL", "EarR", "ArmL", "ArmR", "LegL", "LegR", "Tail_0", "Tail_1"]:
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

    print(f"PROCESSED_MIZUKI_WITCH_OK -> {out_dir}")
    print(f"Atlas PNG: {os.path.getsize(pal_path)} B | Total Height (with hat): {manifest['height_meters']} m")
    print(f"Total parts: {len(manifest['parts'])}, Total tris: {sum(p['tris'] for p in manifest['parts'].values())}")
    for k, info in manifest["parts"].items():
        print(f"  {k:12s}: verts={info['verts']:4d}, tris={info['tris']:4d}, pivot_unity={manifest['pivots_unity_lh'][k]}")


if __name__ == "__main__":
    base = os.path.join(
        os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
        "UnityProject", "Assets", "_Project", "Art", "Models", "Characters", "MizukiWitch"
    )
    parser = argparse.ArgumentParser()
    parser.add_argument("--obj", default=os.path.join(base, "RawBaseline", "Mesh_MizukiWitch_RawTripo.obj"))
    parser.add_argument("--tex", default=os.path.join(base, "RawBaseline", "Tex_MizukiWitch_RawTripo.jpg"))
    parser.add_argument("--out", default=base)
    args = parser.parse_args()
    process_mizuki_witch(args.obj, args.tex, args.out)
