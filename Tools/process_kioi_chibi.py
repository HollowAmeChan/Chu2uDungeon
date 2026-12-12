#!/usr/bin/env python3
"""
Tripo Smart Mesh P2 -> Articulated UV-Preserving 16-Color Quantized Chibi Pipeline
for Kioi (柚雨 · 26期 · 幽焰提灯精灵主播).

SOP v3.2 High-Spec Architecture (Kloa-Tier):
  1. Preserves Tripo's exact UVs on detailed painted surfaces (layered white/lavender ruffled dress,
     lavender chest bow, gold trim, asymmetric right-leg lilac clover sock & left-leg white bandages,
     side 4-petal white flowers) while strictly quantizing Tex_Kioi_RawTripo.jpg to a curated
     16-color matte toon palette (ZERO skin bleed on dress/socks/flowers, ZERO baked dark smudges).
  2. Mounts _Shared/Canonical_Head.obj + _Shared/Canonical_FacePlate.obj (Swatch 0 SkinIvory,
     spherical normals, snug forehead bangs +1.2..2.2cm with zero brow shadow, net_neck_clearance ~5.6cm),
     preserving crisp symmetric Elf Ears on Part_Hair (Swatch 0 SkinIvory), gold bun halo rings,
     white 4-petal flowers, and the iconic black 'X' bangs hairpin on Part_HeadAcc.
  3. Shoeless Over-the-Knee Sock Columns (--shoeless): smooth lilac-grey gradient tall socks
     + right-leg clover accents + left-leg white bandages + gentle forward-extruded soft sock toes.
  4. Sweeping Ice-Blue -> Lavender Long Back Hair (tailAsBackHair=true): Part_Tail_0 & Part_Tail_1
     parented under HeadPivot on a 2-segment PixelSpringBone chain with generous occiput tuck.
  5. Three Kloa-Tier Hero Attachments:
     a) Translucent Long Veil (Part_VeilCap + Part_Veil_0..2 + Tex_Kioi_Veil.png):
        Milky sheer double-sided bridal/ghost veil draping outside buns & behind back hair with
        delicate pale-gold edge trim, subtle sheen pleats, and pale-lavender cross motifs;
        3 overlapping spring segments on HeadPivot (Chu2u/PixelTranslucentVeil, NO DepthNormals).
     b) Extra-Long Twin White-Gold Ribbon Trails (Part_RibbonTrailL_0..2 & Part_RibbonTrailR_0..2):
        Bold wide (>= 0.088m anti-53px/m swallow), 10mm beveled 3D ribbons (~0.76m sweep) emerging
        from the back waist bow with inlaid gold borders, gold 4-point cross markings, and
        pale-lavender swallowtail tips — 3 overlapping segments each for sweeping 12 FPS curves!
     c) Twin Floating Spiral Will-o'-the-Wisps (Part_WillOWispL / Part_WillOWispR + Tex_Kioi_WillOWisp.png):
        Sculpted 3D spiral ghost flames (ice-mint core -> ghostly cyan -> lavender-blue swirl)
        outside both shoulders for PixelFloatingFollowNode + _InternalOutlineMask = 0.50!
"""

import argparse
import json
import math
import os
from collections import defaultdict, deque
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

KIOI_PALETTE = [
    ("SkinIvory",        (252, 226, 214)),  # 0  MANDATORY Skin (Canonical_Head Swatch 0, elf ears, bare neck/thighs, ball hands)
    ("HairIceBlue",      (204, 224, 238)),  # 1  luminous pastel ice-blue crown, bangs, double buns, upper back hair
    ("HairIceShade",     (168, 192, 214)),  # 2  cool mid-tone hair fold & inner bangs shading
    ("HairLavender",     (178, 166, 214)),  # 3  dreamy lavender-periwinkle lower back hair gradient
    ("HairLavenderDeep", (142, 130, 186)),  # 4  deeper lavender lower hair tips & underside depth
    ("DressWhite",       (248, 248, 253)),  # 5  pure crisp porcelain-white dress, bell sleeves, bandages, flowers, ribbon base
    ("DressCoolShade",   (222, 222, 236)),  # 6  cool matte white pleat/ruffle shadow & inner skirt lining
    ("BowLavender",      (176, 162, 216)),  # 7  signature lavender chest bow & dress waist accents
    ("BowLavenderShade", (140, 126, 186)),  # 8  deeper lavender-violet bow folds & chest cross detail
    ("SockLilacGrey",    (186, 184, 206)),  # 9  pastel lilac-grey upper over-the-knee socks
    ("SockLilacDeep",    (142, 140, 172)),  # 10 deeper grey-purple lower socks & toes
    ("SockClover",       (124, 120, 168)),  # 11 cute muted periwinkle-violet clover patterns on socks
    ("MetalGold",        (226, 194, 124)),  # 12 warm champagne-gold bun rings, flower centers, dress trim & ribbon crosses
    ("MetalGoldShade",   (184, 150,  84)),  # 13 deeper antique gold trim/shade
    ("ClipCharcoal",     ( 72,  70,  88)),  # 14 lifted deep slate-charcoal for iconic 'X' bangs hairpin
    ("RibbonTipLilac",   (194, 186, 226)),  # 15 pastel periwinkle-lilac swallowtail ribbon tips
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


def clip_poly_uv_plane(pts, uvs, normal, d, keep_ge=True):
    """Sutherland-Hodgman clip of a polygon + UVs against dot(normal, p) >= d (or <= d)."""
    out_p, out_u = [], []
    n = len(pts)
    if n < 3:
        return [], []
    vals = [float(np.dot(normal, p) - d) for p in pts]
    for i in range(n):
        j = (i + 1) % n
        vi, vj = vals[i], vals[j]
        in_i = (vi >= 0.0) if keep_ge else (vi <= 0.0)
        in_j = (vj >= 0.0) if keep_ge else (vj <= 0.0)
        if in_i:
            out_p.append(pts[i].copy())
            out_u.append(uvs[i].copy())
        if in_i != in_j:
            denom = vi - vj
            t = vi / denom if abs(denom) > 1e-8 else 0.5
            t = float(np.clip(t, 0.0, 1.0))
            out_p.append(pts[i] + t * (pts[j] - pts[i]))
            out_u.append(uvs[i] + t * (uvs[j] - uvs[i]))
    return out_p, out_u


def clip_uv_mesh_by_plane_with_caps(polys_uv, normal, d, cap_swatch_idx=0, cap_tuck_depth=0.018):
    """Splits UV polys into (neg_side, pos_side, cut_center) with watertight tucked socket caps."""
    n_vec = normal / max(1e-8, float(np.linalg.norm(normal)))
    neg_polys, pos_polys = [], []
    cut_pts = []
    for pts, uvs in polys_uv:
        vals = [float(np.dot(n_vec, p) - d) for p in pts]
        if all(v <= 1e-6 for v in vals):
            neg_polys.append((pts, uvs))
        elif all(v >= -1e-6 for v in vals):
            pos_polys.append((pts, uvs))
        else:
            np_, nu_ = clip_poly_uv_plane(pts, uvs, n_vec, d, keep_ge=False)
            pp_, pu_ = clip_poly_uv_plane(pts, uvs, n_vec, d, keep_ge=True)
            if len(np_) >= 3:
                neg_polys.append((np_, nu_))
            if len(pp_) >= 3:
                pos_polys.append((pp_, pu_))
            for p in pp_:
                if abs(float(np.dot(n_vec, p) - d)) < 1e-3:
                    cut_pts.append(p.copy())

    if cut_pts:
        ctr = np.mean(cut_pts, axis=0)
        # Build radial fan cap tucked slightly inward for both sides
        ref = np.array([0.0, 1.0, 0.0], dtype=np.float32)
        if abs(float(np.dot(ref, n_vec))) > 0.9:
            ref = np.array([0.0, 0.0, 1.0], dtype=np.float32)
        u_ax = np.cross(n_vec, ref)
        u_ax /= max(1e-8, float(np.linalg.norm(u_ax)))
        v_ax = np.cross(n_vec, u_ax)
        ring = sorted(cut_pts, key=lambda p: math.atan2(float(np.dot(p - ctr, v_ax)), float(np.dot(p - ctr, u_ax))))
        # Deduplicate close points
        dedup = []
        for p in ring:
            if not dedup or float(np.linalg.norm(p - dedup[-1])) > 0.003:
                dedup.append(p)
        if len(dedup) >= 3:
            cap_uv = swatch_uv(cap_swatch_idx)
            neg_ctr = ctr - n_vec * (cap_tuck_depth * 0.5)
            pos_ctr = ctr - n_vec * cap_tuck_depth
            m = len(dedup)
            for i in range(m):
                a, b = dedup[i], dedup[(i + 1) % m]
                neg_polys.append(([a.copy(), b.copy(), neg_ctr.copy()], [cap_uv.copy()] * 3))
                pos_polys.append(([b.copy(), a.copy(), pos_ctr.copy()], [cap_uv.copy()] * 3))
    else:
        ctr = np.zeros(3, dtype=np.float32)
    return neg_polys, pos_polys, ctr


def make_cylinder_uv_polys(cx, cz, y0, y1, r_bot, r_top, pal_idx=0, sides=12):
    su = swatch_uv(pal_idx)
    polys = []
    ring0, ring1 = [], []
    for i in range(sides):
        ang = 2.0 * math.pi * i / sides
        ca, sa = math.cos(ang), math.sin(ang)
        ring0.append(np.array([cx + r_bot * ca, y0, cz + r_bot * sa], dtype=np.float32))
        ring1.append(np.array([cx + r_top * ca, y1, cz + r_top * sa], dtype=np.float32))
    for i in range(sides):
        j = (i + 1) % sides
        polys.append(([ring0[i], ring0[j], ring1[j], ring1[i]], [su.copy()] * 4))
    return polys


def split_curtain_into_overlapping_segments(polys_uv, cut_ys, overlap_y, root_pivot_rh):
    """Splits a downward-hanging curtain (back hair or veil) into N overlapping segments."""
    n_segs = len(cut_ys) + 1
    seg_lists = [[] for _ in range(n_segs)]
    n_up = np.array([0.0, 1.0, 0.0], dtype=np.float32)

    for s_idx in range(n_segs):
        y_hi = cut_ys[s_idx - 1] + overlap_y if s_idx > 0 else 10.0
        y_lo = cut_ys[s_idx] - (overlap_y * 0.35) if s_idx < n_segs - 1 else -10.0
        for pts, uvs in polys_uv:
            ys = [p[1] for p in pts]
            if max(ys) < y_lo or min(ys) > y_hi:
                continue
            cur_p, cur_u = pts, uvs
            if y_hi < 9.0:
                cur_p, cur_u = clip_poly_uv_plane(cur_p, cur_u, n_up, y_hi, keep_ge=False)
                if len(cur_p) < 3:
                    continue
            if y_lo > -9.0:
                cur_p, cur_u = clip_poly_uv_plane(cur_p, cur_u, n_up, y_lo, keep_ge=True)
                if len(cur_p) < 3:
                    continue
            seg_lists[s_idx].append((cur_p, cur_u))

    pivots, tips = [], []
    for s_idx in range(n_segs):
        arr = np.array([p for pts, _ in seg_lists[s_idx] for p in pts], dtype=np.float32)
        if s_idx == 0:
            piv = root_pivot_rh.copy()
        else:
            y_cut = cut_ys[s_idx - 1]
            band = arr[np.abs(arr[:, 1] - y_cut) <= 0.05] if len(arr) else arr
            if len(band) == 0:
                band = arr
            piv = np.array([0.0, float(y_cut), float(band[:, 2].mean()) if len(band) else float(root_pivot_rh[2])], dtype=np.float32)
        pivots.append(piv)

    for s_idx in range(n_segs):
        if s_idx < n_segs - 1:
            tips.append(pivots[s_idx + 1] - pivots[s_idx])
        else:
            arr = np.array([p for pts, _ in seg_lists[s_idx] for p in pts], dtype=np.float32)
            bot = arr[arr[:, 1] <= float(arr[:, 1].min()) + 0.07] if len(arr) else arr
            bctr = bot.mean(axis=0) if len(bot) else pivots[s_idx] + np.array([0.0, -0.20, -0.02], dtype=np.float32)
            tips.append(np.array([0.0, float(bctr[1] - pivots[s_idx][1]), float(bctr[2] - pivots[s_idx][2])], dtype=np.float32))

    return seg_lists, pivots, tips


def write_uv_part_obj(out_path, polys_uv, pivot_rh, smooth_normals=False):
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

    lines = ["# Chu2uDungeon Kioi SOP v3.2 Articulated Part\n"]
    for x, y, z in verts:
        lines.append(f"v {x:.6f} {y:.6f} {z:.6f}\n")
    for u, v in uvs:
        lines.append(f"vt {u:.6f} {v:.6f}\n")

    V_arr = np.array(verts, dtype=np.float32) if verts else np.zeros((0, 3), dtype=np.float32)
    tris = 0
    if smooth_normals and len(verts) > 0:
        vnorm = np.zeros_like(V_arr)
        for v_idxs, _ in face_records:
            p0, p1, p2 = V_arr[v_idxs[0]], V_arr[v_idxs[1]], V_arr[v_idxs[2]]
            n = np.cross(p1 - p0, p2 - p0)
            for vi in v_idxs:
                vnorm[vi] += n
        lens = np.linalg.norm(vnorm, axis=1, keepdims=True)
        vnorm = np.where(lens > 1e-8, vnorm / np.maximum(lens, 1e-8), np.array([0.0, 1.0, 0.0], dtype=np.float32))
        for nx, ny, nz in vnorm:
            lines.append(f"vn {nx:.6f} {ny:.6f} {nz:.6f}\n")
        for v_idxs, t_idxs in face_records:
            f_toks = [f"{vi + 1}/{ti + 1}/{vi + 1}" for vi, ti in zip(v_idxs, t_idxs)]
            lines.append("f " + " ".join(f_toks) + "\n")
            tris += len(v_idxs) - 2
    else:
        vn_count = 0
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


def build_quantized_palette_atlas(tex_pil, V, UV, faces, face_uvs, comp_face_ids, out_path):
    """
    1024x1024 FilterMode.Point 16-color palette-locked atlas for Kioi:
      - x=[0..63]: pure SkinIvory Swatch 0 (Canonical_Head!)
      - x=[64..127]: 16 pure solid swatches (4px each)
      - x=[128..1023]: per-island restricted-palette clean toon quantization
        (ZERO skin bleed on white dress/socks/flowers/sleeves!)
    """
    atlas = np.zeros((ATLAS_H, ATLAS_W, 3), dtype=np.uint8)
    atlas[:, 0:64, :] = KIOI_PALETTE[0][1]
    for idx, (_, rgb) in enumerate(KIOI_PALETTE):
        x0 = 64 + idx * 4
        atlas[:, x0:x0 + 4, :] = rgb

    src_pil = tex_pil.resize((UV_RIGHT_W, ATLAS_H), Image.LANCZOS).filter(ImageFilter.MedianFilter(3))
    src = np.array(src_pil, dtype=np.float32)
    pal_rgb = np.array([rgb for _, rgb in KIOI_PALETTE], dtype=np.float32)

    def make_uv_mask(fid_list, dilate_iters=4):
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

    def quantize_subset(region_mask, allowed_indices, out_img, weight_rgb=(1.0, 1.0, 1.0)):
        if not np.any(region_mask):
            return
        pix = src[region_mask]
        sub_pal = pal_rgb[allowed_indices]
        w = np.array(weight_rgb, dtype=np.float32)[None, None, :]
        diff = (pix[:, None, :] - sub_pal[None, :, :]) * w
        d2 = np.sum(diff * diff, axis=2)
        best = np.argmin(d2, axis=1)
        out_img[region_mask] = sub_pal[best].astype(np.uint8)

    # Identify bare skin regions on torso (upper chest/neck/bare shoulders) and thighs on legs
    torso_skin_fids = []
    torso_cloth_fids = []
    for fi in comp_face_ids[1]:
        pts = V[faces[fi]]
        c = pts.mean(axis=0)
        r, g, b = [float(x) for x in sample_face_rgb(fi, UV, face_uvs, np.array(tex_pil))]
        is_warm_skin = (r > 195 and (r - b) > 16 and (r - g) > 5)
        if is_warm_skin and (c[1] > 0.545 or c[1] < 0.30):
            torso_skin_fids.append(fi)
        else:
            torso_cloth_fids.append(fi)

    leg_skin_fids = []
    leg_sock_fids = []
    for fi in comp_face_ids[2]:
        pts = V[faces[fi]]
        c = pts.mean(axis=0)
        r, g, b = [float(x) for x in sample_face_rgb(fi, UV, face_uvs, np.array(tex_pil))]
        is_warm_skin = (r > 195 and (r - b) > 15 and (r - g) > 5 and c[1] > 0.255)
        if is_warm_skin:
            leg_skin_fids.append(fi)
        else:
            leg_sock_fids.append(fi)

    mask_hair = make_uv_mask(comp_face_ids[0], dilate_iters=4)
    mask_torso_cloth = make_uv_mask(torso_cloth_fids + comp_face_ids[3] + comp_face_ids[13] + comp_face_ids[14] + comp_face_ids[15] + comp_face_ids[16] + comp_face_ids[20] + comp_face_ids[21], dilate_iters=4)
    mask_torso_skin = make_uv_mask(torso_skin_fids, dilate_iters=2)
    mask_legs_sock = make_uv_mask(leg_sock_fids + comp_face_ids[19], dilate_iters=4)
    mask_legs_skin = make_uv_mask(leg_skin_fids, dilate_iters=2)
    mask_flowers = make_uv_mask(comp_face_ids[8] + comp_face_ids[9], dilate_iters=4)
    mask_gold = make_uv_mask(comp_face_ids[4] + comp_face_ids[5] + comp_face_ids[18], dilate_iters=4)

    out_right = np.full((ATLAS_H, UV_RIGHT_W, 3), KIOI_PALETTE[5][1], dtype=np.uint8)
    # Default fallback across whole right atlas (white/lavender/ice/gold)
    quantize_subset(np.ones((ATLAS_H, UV_RIGHT_W), dtype=bool), [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 12, 13], out_right)

    # Hair: strictly ice-blue -> lavender gradient (no skin, no white dress)
    quantize_subset(mask_hair, [1, 2, 3, 4], out_right, weight_rgb=(1.1, 1.0, 1.25))

    # Dress & chest bow: crisp porcelain white + cool shade + lavender bow + gold accents (ZERO skin!)
    quantize_subset(mask_torso_cloth, [5, 6, 7, 8, 12, 13], out_right, weight_rgb=(1.15, 1.0, 1.15))

    # Lift near-white dress pixels cleanly to DressWhite (5) so dress reads luminous porcelain white
    R, G, B = src[:, :, 0], src[:, :, 1], src[:, :, 2]
    lum = (R + G + B) / 3.0
    sat = np.maximum(np.maximum(R, G), B) - np.minimum(np.minimum(R, G), B)
    bright_white_dress = mask_torso_cloth & (lum > 208) & (sat < 22)
    out_right[bright_white_dress] = KIOI_PALETTE[5][1]

    # Bare upper chest/collar skin (strictly masked!)
    quantize_subset(mask_torso_skin, [0, 5, 7, 12], out_right)

    # Socks & bandages: crisp white bandages (5) + lilac-grey socks (9, 10) + violet clovers (11)
    quantize_subset(mask_legs_sock, [5, 6, 9, 10, 11], out_right, weight_rgb=(1.1, 1.0, 1.2))
    # Crisp white bandages on left leg (high lum, low sat)
    bright_bandage = mask_legs_sock & (lum > 205) & (sat < 20)
    out_right[bright_bandage] = KIOI_PALETTE[5][1]
    quantize_subset(mask_legs_skin, [0, 5, 9], out_right)

    # Side 4-petal flowers: crisp white petals + champagne-gold centers
    quantize_subset(mask_flowers, [5, 6, 12, 13], out_right)
    # Gold bun halo rings & collar brooch
    quantize_subset(mask_gold, [12, 13], out_right)

    atlas[:, UV_RIGHT_X0:, :] = out_right
    Image.fromarray(atlas, "RGB").save(out_path)


def build_translucent_veil_texture(out_path):
    """
    512x512 RGBA sheer bridal/ghost veil texture (Tex_Kioi_Veil.png):
      - Airy milky ice-white sheer fabric (alpha ~0.52..0.60)
      - Subtle vertical translucent pleat stripes
      - Crisp pale-gold hairline hem border + soft lavender inner trim (alpha ~0.86)
      - Small crisp pale-gold 4-point cross motifs along lower skirt hem
      - Special UV v=[0.85..1.00] band for Part_VeilCap forehead trim: scalloped pale-gold rim
        and central pale-lavender 4-petal cross emblem (matching official ref b8d9b00e & kioi_02!).
    """
    W, H = 512, 512
    img = np.zeros((H, W, 4), dtype=np.uint8)
    # Base sheer milky ice-white
    img[:, :, 0] = 242
    img[:, :, 1] = 246
    img[:, :, 2] = 255
    img[:, :, 3] = 140  # ~0.55 alpha

    # Subtle vertical sheer pleats (like fine chiffon folds)
    xs = np.linspace(0.0, 1.0, W, dtype=np.float32)
    pleat = 0.5 + 0.5 * np.cos(xs * 2.0 * math.pi * 12.0)
    img[:, :, 0] = np.clip(234 + pleat * 16, 0, 255).astype(np.uint8)[None, :]
    img[:, :, 1] = np.clip(238 + pleat * 14, 0, 255).astype(np.uint8)[None, :]
    img[:, :, 2] = np.clip(250 + pleat * 5, 0, 255).astype(np.uint8)[None, :]
    img[:, :, 3] = np.clip(126 + pleat * 28, 0, 255).astype(np.uint8)[None, :]

    pil = Image.fromarray(img, "RGBA")
    dr = ImageDraw.Draw(pil)

    # Note: OBJ v=0 is bottom of image (y = H-1), v=1 is top of image (y = 0)!
    # Veil curtain uses v in [0.02..0.78] (v=0.02 = bottom hem, v=0.78 = top crown anchor)
    # 1. Soft pale-lavender band right above bottom hem (v ~ 0.02..0.09 -> y ~ 466..502)
    dr.rectangle([0, 466, W - 1, 502], fill=(216, 214, 240, 178))
    # 2. Crisp pale-gold double hairline hem border (v ~ 0.08..0.105 and v ~ 0.015..0.03)
    dr.rectangle([0, 456, W - 1, 466], fill=(232, 206, 144, 224))
    dr.rectangle([0, 498, W - 1, 508], fill=(232, 206, 144, 230))
    # 3. Left & right outer edge pale-gold trim (u near 0 and 1, y in [105..511])
    dr.rectangle([0, 105, 11, 511], fill=(232, 206, 144, 218))
    dr.rectangle([W - 12, 105, W - 1, 511], fill=(232, 206, 144, 218))
    dr.rectangle([12, 105, 20, 511], fill=(214, 212, 238, 170))
    dr.rectangle([W - 21, 105, W - 13, 511], fill=(214, 212, 238, 170))

    # 4. Delicate pale-gold 4-point cross motifs scattered along lower veil skirt
    def draw_cross(cx, cy, r_main, r_thick, col):
        dr.polygon([
            (cx, cy - r_main), (cx + r_thick, cy - r_thick),
            (cx + r_main, cy), (cx + r_thick, cy + r_thick),
            (cx, cy + r_main), (cx - r_thick, cy + r_thick),
            (cx - r_main, cy), (cx - r_thick, cy - r_thick),
        ], fill=col)

    for k in range(7):
        cx = int(44 + k * 70)
        draw_cross(cx, 424, 13, 3, (234, 208, 146, 222))
        if k < 6:
            draw_cross(cx + 35, 376, 8, 2, (206, 200, 236, 198))

    # 5. Upper band (y in [0..104] -> v in [0.80..1.00]) for Part_VeilCap (crown veil + delicate high forehead trim!)
    dr.rectangle([0, 0, W - 1, 104], fill=(242, 246, 255, 142))
    # Subtle refined pale-gold hairline along forehead edge (thin 5px so it frames gracefully without cutting bangs!)
    dr.rectangle([0, 91, W - 1, 96], fill=(228, 204, 152, 205))
    dr.rectangle([0, 97, W - 1, 104], fill=(248, 248, 255, 168))
    # Iconic central lavender clover-cross emblem on the forehead cap (u=0.50 -> x=256, y=54)
    cx_cap, cy_cap = W // 2, 54
    for dx, dy in [(-14, 0), (14, 0), (0, -14), (0, 14)]:
        dr.ellipse([cx_cap + dx - 11, cy_cap + dy - 11, cx_cap + dx + 11, cy_cap + dy + 11], fill=(178, 170, 224, 215))
    dr.ellipse([cx_cap - 7, cy_cap - 7, cx_cap + 7, cy_cap + 7], fill=(236, 212, 154, 225))

    pil.save(out_path)


def build_willowisp_texture(out_path):
    """
    256x256 RGB stepped pixel-toon gradient for Kioi's floating spiral Will-o'-the-Wisps:
      v=0 (outer/lower coil): soft lavender-blue (150, 162, 224)
      v=0.45 (mid flame):     luminous ghostly ice-cyan (168, 232, 248)
      v=0.80..1.0 (core/tip): radiant frosty mint-white (234, 255, 250)
    """
    W, H = 256, 256
    img = np.zeros((H, W, 3), dtype=np.uint8)
    bands = [
        (0.00, 0.22, (144, 154, 218)),
        (0.22, 0.44, (164, 188, 236)),
        (0.44, 0.66, (166, 230, 246)),
        (0.66, 0.84, (206, 248, 250)),
        (0.84, 1.01, (238, 255, 252)),
    ]
    for y in range(H):
        v = 1.0 - (y / float(H - 1))
        for lo, hi, col in bands:
            if lo <= v < hi:
                img[y, :, :] = col
                break
    Image.fromarray(img, "RGB").save(out_path)


def generate_translucent_veil_parts(hair_top_y, back_hair_z_profile):
    """
    Generates Kioi's gorgeous sheer bridal/ghost translucent veil:
      - Part_VeilCap: soft draped dome resting cleanly over crown & between buns with a slight
        scalloped forehead peak (y >= 1.07m -> well above eyes, ZERO shadow!).
      - Part_Veil_0..2: sweeping pleated single-sheet veil wrapping outside buns & flowing
        smoothly ~4cm behind back hair down to y = 0.21m (smooth continuous curvature, ZERO shelf!).
    """
    # --- 1. Part_VeilCap (UV v in [0.80..1.00]) ---
    cap_polys = []
    nu_cap, nv_cap = 20, 7
    grid_cap = []
    for iv in range(nv_cap + 1):
        tv = iv / float(nv_cap)  # 0 = top crown back, 1 = front forehead rim
        row = []
        for iu in range(nu_cap + 1):
            tu = iu / float(nu_cap)
            ang = (tu - 0.5) * math.pi * 1.06
            rx = 0.224 + 0.028 * tv
            scallop = -0.015 * math.exp(-((tu - 0.5) / 0.18) ** 2) * (tv ** 1.6)
            x = math.sin(ang) * rx
            # Arch higher over crown (forehead trim sits at y ~ 1.15m -> cleanly ABOVE bangs & behind outer twin flowers!)
            y = (1.252 - 0.095 * (tv ** 1.35)) - 0.062 * (abs(math.sin(ang)) ** 1.7) + scallop
            z = (-0.09 + 0.315 * tv) * math.cos(ang * 0.85) - 0.02 * (1.0 - math.cos(ang))
            u_uv = tu
            v_uv = 0.99 - 0.175 * tv
            row.append((np.array([x, y, z], dtype=np.float32), np.array([u_uv, v_uv], dtype=np.float32)))
        grid_cap.append(row)

    for iv in range(nv_cap):
        for iu in range(nu_cap):
            p00, u00 = grid_cap[iv][iu]
            p10, u10 = grid_cap[iv][iu + 1]
            p11, u11 = grid_cap[iv + 1][iu + 1]
            p01, u01 = grid_cap[iv + 1][iu]
            cap_polys.append(([p00, p01, p11, p10], [u00, u01, u11, u10]))

    # --- 2. Grand Sweeping Flowing Veil Curtain (Part_Veil_0, UV v in [0.02..0.77]) ---
    # Extended down to near-ankle height (y_bot=0.048m) with wide forward-sweeping cathedral side wings
    # so even under the 34-degree top-down camera, lush translucent veil frames BOTH sides of Kioi down past her ankle-length hair!
    nu, nv = 28, 28
    y_top_center = hair_top_y + 0.022
    y_bot = 0.048
    grid = []
    for iv in range(nv + 1):
        tv = iv / float(nv)
        half_w = 0.238 + 0.345 * (tv ** 0.80)
        y_ref = y_top_center * (1.0 - tv) + y_bot * tv
        bh_z = back_hair_z_profile(y_ref)
        back_z = min(-0.155 - 0.255 * (tv ** 0.85), bh_z - 0.085)
        side_forward = 0.165 + 0.245 * (tv ** 0.76)
        row = []
        for iu in range(nu + 1):
            tu = iu / float(nu)
            s = (tu - 0.5) * 2.0  # -1..+1
            ang = s * (math.pi * 0.54)
            pleat = 0.012 * math.sin(tu * math.pi * 10.0) * (tv ** 1.1)
            x = math.sin(ang) * half_w
            z = back_z + (1.0 - math.cos(ang)) * side_forward + pleat
            # Smooth rounded arch at top (tv=0) draping cleanly down around buns, full grand side hem sweep at bottom!
            top_arch = -0.105 * (s * s) * ((1.0 - tv) ** 1.6)
            bot_arch = -0.012 * (s * s) * (tv ** 1.2)
            y_loc = max(0.040, y_ref + top_arch + bot_arch)
            u_uv = tu
            v_uv = 0.76 * (1.0 - tv) + 0.02 * tv
            row.append((np.array([x, y_loc, z], dtype=np.float32), np.array([u_uv, v_uv], dtype=np.float32)))
        grid.append(row)

    veil_all = []
    for iv in range(nv):
        for iu in range(nu):
            p00, u00 = grid[iv][iu]
            p10, u10 = grid[iv][iu + 1]
            p11, u11 = grid[iv + 1][iu + 1]
            p01, u01 = grid[iv + 1][iu]
            veil_all.append(([p00, p10, p11, p01], [u00, u10, u11, u01]))

    veil_root = np.array([0.0, 1.15, -0.150], dtype=np.float32)
    # Single continuous seamless translucent veil curtain -> ZERO middle break, ZERO double-alpha stripes!
    # Dynamic billowing comes from single-bone PixelSpringBone + 12 FPS wind-ripple vertex wave in Chu2u/PixelTranslucentVeil!
    veil_bot = np.array([p for pts, _ in veil_all for p in pts], dtype=np.float32)
    b_low = veil_bot[veil_bot[:, 1] <= float(veil_bot[:, 1].min()) + 0.08]
    b_ctr = b_low.mean(axis=0) if len(b_low) else np.array([0.0, 0.24, -0.38], dtype=np.float32)
    veil_tip = np.array([0.0, float(b_ctr[1] - veil_root[1]), float(b_ctr[2] - veil_root[2])], dtype=np.float32)
    return cap_polys, [veil_all], [veil_root], [veil_tip]


def generate_twin_ribbon_trails():
    """
    Generates Kioi's LUSH, EXTRA-WIDE twin white-gold-lavender ribbon sashes (Part_RibbonTrailL/R_0..2)!
      - Anchored strictly to back dress waist bow (x=±0.085, y=0.49, z=-0.145 -> cleanly on dress back, NEVER near hands!).
      - EXTRA WIDE (0.132m -> 0.178m broad swallowtail sash!) so they richly fill out the character's back silhouette!
      - Bottom tip stops cleanly at y = 0.145m (zero ground contact!) for silky ZERO-GRAVITY dreamy float!
      - Faceted pure DressWhite center, crisp MetalGold outer borders + bold gold 4-point cross inlays, lilac tips!
    """
    white_uv = swatch_uv(5)
    shade_uv = swatch_uv(6)
    gold_uv = swatch_uv(12)
    lilac_uv = swatch_uv(15)

    def build_one_ribbon(side):
        N = 30
        ts = np.linspace(0.0, 1.0, N + 1)
        centers = []
        widths = []
        for t in ts:
            # Graceful lush back-filling S-sweep behind skirt (anchored strictly at back waist z=-0.145 -> z=-0.31, y>=0.145!)
            x = side * (0.085 + 0.295 * (t ** 0.90) + 0.036 * math.sin(t * math.pi * 1.5))
            y = 0.495 - 0.350 * (t ** 0.94) + 0.016 * math.sin(t * math.pi * 1.8) * t
            z = -0.145 - 0.165 * (t ** 0.88) + 0.024 * math.sin(t * math.pi * 1.4)
            # EXTRA WIDE back-filling sash: 0.132m at waist flaring to 0.178m broad flowing wing, then crisp swallowtail tip!
            if t < 0.74:
                w = 0.132 + 0.046 * math.sin((t / 0.74) * math.pi * 0.5)
            else:
                u_tip = (t - 0.74) / 0.26
                w = 0.178 * (1.0 - 0.76 * (u_tip ** 1.55))
            centers.append(np.array([x, y, z], dtype=np.float32))
            widths.append(w)

        frames = []
        for i in range(N + 1):
            t_vec = centers[min(N, i + 1)] - centers[max(0, i - 1)]
            t_vec /= max(1e-6, float(np.linalg.norm(t_vec)))
            # Face squarely backward/outward so the broad white-gold sash fills the back silhouette maximally!
            ref_n = np.array([side * 0.26, 0.16, -0.95], dtype=np.float32)
            b_vec = np.cross(ref_n, t_vec)
            b_vec /= max(1e-6, float(np.linalg.norm(b_vec)))
            n_vec = np.cross(t_vec, b_vec)
            n_vec /= max(1e-6, float(np.linalg.norm(n_vec)))
            frames.append((t_vec, b_vec, n_vec))

        thick = 0.0065
        u_stations = [-1.0, -0.84, 0.0, 0.84, 1.0]
        rings_f, rings_b = [], []
        for i in range(N + 1):
            c = centers[i]
            w = widths[i]
            _, b_vec, n_vec = frames[i]
            rf, rb = [], []
            for us in u_stations:
                edge_taper = 0.45 if abs(us) > 0.9 else 1.0
                off = b_vec * (us * 0.5 * w)
                rf.append(c + off + n_vec * (thick * edge_taper))
                rb.append(c + off - n_vec * (thick * edge_taper))
            rings_f.append(rf)
            rings_b.append(rb)

        def build_segment_polys(i_start, i_end):
            polys = []
            for i in range(i_start, i_end):
                t_mid = 0.5 * (ts[i] + ts[i + 1])
                is_tip = t_mid >= 0.78
                for k in range(len(u_stations) - 1):
                    is_gold_border = (k == 0 or k == len(u_stations) - 2)
                    if is_tip:
                        uv_f = lilac_uv if not is_gold_border else gold_uv
                        uv_b = lilac_uv if not is_gold_border else gold_uv
                    elif is_gold_border:
                        uv_f = gold_uv
                        uv_b = gold_uv
                    else:
                        uv_f = white_uv
                        uv_b = shade_uv
                    polys.append(([rings_f[i][k], rings_f[i][k + 1], rings_f[i + 1][k + 1], rings_f[i + 1][k]], [uv_f.copy()] * 4))
                    polys.append(([rings_b[i][k + 1], rings_b[i][k], rings_b[i + 1][k], rings_b[i + 1][k + 1]], [uv_b.copy()] * 4))
                polys.append(([rings_b[i][0], rings_f[i][0], rings_f[i + 1][0], rings_b[i + 1][0]], [gold_uv.copy()] * 4))
                polys.append(([rings_f[i][-1], rings_b[i][-1], rings_b[i + 1][-1], rings_f[i + 1][-1]], [gold_uv.copy()] * 4))

            cross_ts = [0.24, 0.52, 0.72]
            for ct in cross_ts:
                ci = int(round(ct * N))
                if i_start + 1 <= ci <= i_end - 1:
                    c = centers[ci]
                    t_vec, b_vec, n_vec = frames[ci]
                    r_len = 0.036
                    r_wid = 0.030
                    r_arm = 0.0085
                    for sign_n in (1.0, -1.0):
                        base = c + n_vec * (sign_n * (thick + 0.0025))
                        q_v = [
                            base - t_vec * r_len,
                            base + b_vec * (sign_n * r_arm),
                            base + t_vec * r_len,
                            base - b_vec * (sign_n * r_arm),
                        ]
                        q_h = [
                            base - b_vec * (sign_n * r_wid),
                            base - t_vec * r_arm,
                            base + b_vec * (sign_n * r_wid),
                            base + t_vec * r_arm,
                        ]
                        polys.append((q_v, [gold_uv.copy()] * 4))
                        polys.append((q_h, [gold_uv.copy()] * 4))

            for end_i, flip in ((i_start, False), (i_end, True)):
                for k in range(len(u_stations) - 1):
                    q = [rings_f[end_i][k], rings_b[end_i][k], rings_b[end_i][k + 1], rings_f[end_i][k + 1]]
                    if flip:
                        q = list(reversed(q))
                    polys.append((q, [lilac_uv.copy() if end_i == N else white_uv.copy()] * 4))
            return polys

        ranges = [(0, 12), (9, 22), (19, N)]
        piv_idxs = [0, 10, 20]
        segs = [build_segment_polys(a, b) for a, b in ranges]
        pivs = [centers[idx].copy() for idx in piv_idxs]
        tips = [
            pivs[1] - pivs[0],
            pivs[2] - pivs[1],
            centers[N] - pivs[2],
        ]
        return segs, pivs, tips

    l_segs, l_pivs, l_tips = build_one_ribbon(+1.0)
    r_segs, r_pivs, r_tips = build_one_ribbon(-1.0)
    return (l_segs, l_pivs, l_tips), (r_segs, r_pivs, r_tips)


def generate_spiral_willowisps():
    """
    Generates Kioi's iconic BOLD, LARGE twin floating spiral ghost flames (Part_WillOWispL / Part_WillOWispR)
    (~0.29m tall x ~0.19m wide — 1.75x amplified for unmistakable 53 px/m visual presence!):
      - Plump luminous teardrop/spiral base coil swirling upward into a dramatic S-curved flame tip!
      - UV v runs 0 (lavender-blue outer coil) -> 1 (bright frosty mint-white inner core & flame tip).
    """
    def build_wisp(side):
        center = np.array([side * 0.465, 0.895, 0.045], dtype=np.float32)
        sc = 1.72  # Bold heroic scale for crisp 53 px/m readability!
        polys = []

        # 1. Sculpted S-curved teardrop main ghost flame body (lofts along t in [0..1])
        M, K = 18, 12
        rings = []
        for i in range(M + 1):
            t = i / float(M)
            cx = side * sc * (0.020 * math.sin(t * math.pi * 1.9) - 0.012 * (t ** 1.5))
            cy = sc * (-0.064 + 0.176 * t)
            cz = sc * (0.008 * math.sin(t * math.pi * 1.4))
            if t < 0.28:
                r = sc * 0.050 * (math.sin((t / 0.28) * math.pi * 0.5) ** 0.72)
                r = max(0.008, r)
            else:
                u = (t - 0.28) / 0.72
                r = sc * 0.050 * ((1.0 - u) ** 1.30) + 0.004
            ring = []
            for j in range(K):
                ang = 2.0 * math.pi * j / K
                twist = ang + side * t * 2.2
                rx = r * (1.0 + 0.14 * math.cos(twist * 2.0))
                rz = r * 0.88
                p = center + np.array([cx + rx * math.cos(ang), cy, cz + rz * math.sin(ang)], dtype=np.float32)
                v_uv = float(np.clip(0.28 + 0.68 * (t ** 0.75) + 0.08 * math.sin(ang), 0.02, 0.98))
                ring.append((p, np.array([j / float(K), v_uv], dtype=np.float32)))
            rings.append(ring)

        for i in range(M):
            for j in range(K):
                jn = (j + 1) % K
                p00, u00 = rings[i][j]
                p10, u10 = rings[i][jn]
                p11, u11 = rings[i + 1][jn]
                p01, u01 = rings[i + 1][j]
                polys.append(([p00, p10, p11, p01], [u00, u10, u11, u01]))

        # 2. Bold outer spiral coil swirl wrapping around lower belly (unmistakable ghost-wisp signature!)
        S_N, S_K = 20, 8
        coil_rings = []
        for i in range(S_N + 1):
            t = i / float(S_N)
            ang_sp = -0.45 + t * math.pi * 2.25
            rad_sp = sc * 0.058 * (1.0 - 0.50 * t)
            c_pt = center + np.array([
                side * (math.cos(ang_sp) * rad_sp * 0.94),
                sc * (-0.028 + 0.032 * t) + math.sin(ang_sp) * rad_sp * 0.88,
                sc * (0.020 + 0.014 * math.sin(t * math.pi)),
            ], dtype=np.float32)
            tube_r = sc * (0.016 * math.sin(max(0.08, min(0.92, t)) * math.pi) + 0.005)
            tang = np.array([-side * math.sin(ang_sp), math.cos(ang_sp), 0.08], dtype=np.float32)
            tang /= max(1e-6, float(np.linalg.norm(tang)))
            u_ax = np.cross(tang, np.array([0.0, 0.0, 1.0], dtype=np.float32))
            if float(np.linalg.norm(u_ax)) < 1e-4:
                u_ax = np.array([1.0, 0.0, 0.0], dtype=np.float32)
            u_ax /= float(np.linalg.norm(u_ax))
            v_ax = np.cross(tang, u_ax)
            ring = []
            for j in range(S_K):
                a = 2.0 * math.pi * j / S_K
                p = c_pt + (u_ax * math.cos(a) + v_ax * math.sin(a)) * tube_r
                v_uv = float(np.clip(0.08 + 0.38 * t, 0.04, 0.50))
                ring.append((p, np.array([j / float(S_K), v_uv], dtype=np.float32)))
            coil_rings.append(ring)

        for i in range(S_N):
            for j in range(S_K):
                jn = (j + 1) % S_K
                p00, u00 = coil_rings[i][j]
                p10, u10 = coil_rings[i][jn]
                p11, u11 = coil_rings[i + 1][jn]
                p01, u01 = coil_rings[i + 1][j]
                polys.append(([p00, p10, p11, p01], [u00, u10, u11, u01]))

        return polys, center

    l_polys, l_piv = build_wisp(+1.0)
    r_polys, r_piv = build_wisp(-1.0)
    return (l_polys, l_piv), (r_polys, r_piv)


def generate_sculpted_side_hime_locks():
    """
    Sculpts Kioi's iconic thick, vertical, softly S-curving long front side-locks (长垂鬓发)
    framing BOTH cheeks straight down past her jaw onto her upper chest (y = 1.01 -> 0.545m)!
    - Prevents her face from reading chubby/round at 53 px/m by giving clean vertical framing lines
      just outside her eyes (matching official Live2D ref & RawTripo!).
    - Main thick vertical lock (width ~0.072m -> ~3.8 px at 53 px/m, zero pixel-breakup!)
      plus a tapered inner cheek-hugging sub-lock right beside the eye corners.
    - Clean HairIceBlue (Swatch 1) along cheeks smoothly stepping to HairIceShade (Swatch 2) on lower curls.
    """
    ice_uv = swatch_uv(1)
    shade_uv = swatch_uv(2)
    polys = []

    def loft_lock(spine_pts, widths, depths, uvs_per_ring, sides=8):
        N = len(spine_pts) - 1
        rings = []
        for i in range(N + 1):
            p = spine_pts[i]
            if i == 0:
                tang = spine_pts[1] - spine_pts[0]
            elif i == N:
                tang = spine_pts[N] - spine_pts[N - 1]
            else:
                tang = spine_pts[i + 1] - spine_pts[i - 1]
            tl = float(np.linalg.norm(tang))
            tang = tang / tl if tl > 1e-6 else np.array([0.0, -1.0, 0.0], dtype=np.float32)
            # Local width axis (mostly X) & thickness axis (mostly Z)
            fwd = np.array([0.0, 0.0, 1.0], dtype=np.float32)
            x_ax = np.cross(fwd, tang)
            xl = float(np.linalg.norm(x_ax))
            x_ax = x_ax / xl if xl > 1e-5 else np.array([1.0, 0.0, 0.0], dtype=np.float32)
            z_ax = np.cross(tang, x_ax)
            zl = float(np.linalg.norm(z_ax))
            z_ax = z_ax / zl if zl > 1e-5 else fwd
            w = widths[i] * 0.5
            d = depths[i] * 0.5
            ring = []
            for j in range(sides):
                ang = 2.0 * math.pi * j / sides
                # Crisp anime-lock almond cross-section (slightly fuller front face, gently tapered edges)
                ca = math.cos(ang)
                sa = math.sin(ang)
                pt = p + x_ax * (w * ca) + z_ax * (d * sa * (1.0 - 0.18 * (ca * ca)))
                ring.append(pt)
            rings.append(ring)

        for i in range(N):
            uv_val = uvs_per_ring[i]
            for j in range(sides):
                jn = (j + 1) % sides
                quad = [rings[i][j], rings[i][jn], rings[i + 1][jn], rings[i + 1][j]]
                polys.append((quad, [uv_val.copy() for _ in range(4)]))

        # Close top & bottom tips cleanly so mesh is watertight
        top_ctr = spine_pts[0]
        bot_ctr = spine_pts[-1]
        for j in range(sides):
            jn = (j + 1) % sides
            polys.append(([top_ctr.copy(), rings[0][jn], rings[0][j]], [uvs_per_ring[0].copy() for _ in range(3)]))
            polys.append(([bot_ctr.copy(), rings[N][j], rings[N][jn]], [uvs_per_ring[-1].copy() for _ in range(3)]))

    for side in (+1.0, -1.0):
        # 1. Main thick vertical hanging hime-lock (temples y=1.01 -> straight past cheeks -> gentle S-curl at chest y=0.545!)
        M = 16
        spine, ws, ds, uvs = [], [], [], []
        for i in range(M + 1):
            t = i / float(M)
            y = 1.015 - 0.470 * t  # 1.015m down to 0.545m (right over upper chest!)
            # Straight vertical cheek frame (t in [0.10..0.68]), subtle graceful inward S-curl at bottom tip!
            if t < 0.62:
                # Hugs straight vertically right outside cheeks (|x| ~ 0.192 -> 0.184) -> slims face dramatically!
                x = side * (0.196 - 0.012 * (t / 0.62))
            else:
                u = (t - 0.62) / 0.38
                # Graceful S-wave curl: swings slightly outward then curls softly inward like Kioi's Live2D locks!
                x = side * (0.184 + 0.022 * math.sin(u * math.pi * 1.15) - 0.026 * (u ** 1.6))
            # Sits cleanly in front of cheeks (z ~ 0.150..0.162) & clears chest/collar cleanly down to 0.545m
            z = 0.128 + 0.036 * math.sin(min(1.0, t * 1.45) * math.pi * 0.5) - 0.014 * max(0.0, (t - 0.65) / 0.35)
            spine.append(np.array([x, y, z], dtype=np.float32))
            # Bold substantial width (~0.076m across cheeks!) tapering gracefully to a crisp pointed curl tip!
            if t < 0.12:
                w = 0.056 + 0.020 * (t / 0.12)
                d = 0.038 + 0.012 * (t / 0.12)
            elif t < 0.72:
                u = (t - 0.12) / 0.60
                w = 0.076 - 0.012 * u
                d = 0.050 - 0.008 * u
            else:
                u = (t - 0.72) / 0.28
                w = 0.064 * ((1.0 - u) ** 0.85) + 0.006
                d = 0.042 * ((1.0 - u) ** 0.85) + 0.005
            ws.append(w)
            ds.append(d)
            uvs.append(ice_uv if t < 0.72 else shade_uv)
        loft_lock(spine, ws, ds, uvs, sides=8)

        # 2. Inner tapered cheek-framing sub-lock (y = 0.965 -> 0.735m, tucks softly right outside eye corner!)
        M2 = 10
        spine2, ws2, ds2, uvs2 = [], [], [], []
        for i in range(M2 + 1):
            t = i / float(M2)
            y = 0.968 - 0.233 * t  # 0.968m down to 0.735m (jawline!)
            x = side * (0.166 - 0.018 * (t ** 1.1))  # gently tapers inward toward jawline -> oval anime face!
            z = 0.156 + 0.014 * math.sin(t * math.pi)
            spine2.append(np.array([x, y, z], dtype=np.float32))
            w = 0.046 * (1.0 - 0.82 * (t ** 1.15)) + 0.005
            d = 0.032 * (1.0 - 0.80 * (t ** 1.15)) + 0.004
            ws2.append(w)
            ds2.append(d)
            uvs2.append(ice_uv)
        loft_lock(spine2, ws2, ds2, uvs2, sides=6)

    return polys


def process_kioi(
    obj_path,
    tex_path,
    out_dir,
    total_height=1.280,
    canonical_z_off=-0.052,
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

    # Center strictly on X=0 and Z=0 using legs (CID 2) so Torso, Legs, Head, and FacePlate share exact spine!
    leg_pts_raw = V[comps[2]]
    spine_x = float(0.5 * (leg_pts_raw[:, 0].min() + leg_pts_raw[:, 0].max()))
    spine_z = float(leg_pts_raw[:, 2].mean())
    V[:, 0] -= spine_x
    V[:, 2] -= spine_z

    # Build 1024x1024 16-color quantized atlas + Veil RGBA + WillOWisp gradient textures!
    pal_path = os.path.join(out_dir, "Tex_Kioi_Palette.png")
    veil_tex_path = os.path.join(out_dir, "Tex_Kioi_Veil.png")
    wisp_tex_path = os.path.join(out_dir, "Tex_Kioi_WillOWisp.png")
    build_quantized_palette_atlas(tex_pil, V, UV, faces, face_uvs, comp_face_ids, pal_path)
    build_translucent_veil_texture(veil_tex_path)
    build_willowisp_texture(wisp_tex_path)

    part_polys = defaultdict(list)
    back_hair_raw_polys = []

    skin_uv = swatch_uv(0)
    white_uv = swatch_uv(5)
    shade_uv = swatch_uv(6)
    gold_uv = swatch_uv(12)
    clip_uv = swatch_uv(14)

    # =========================================================================
    # 1. CID 0: Head + Raw Face + Elf Ears + Upper Hair/Buns + Sweeping Back Hair
    # =========================================================================
    # Build face adjacency within CID 0 for clean raw-face flood cleanup
    edge_to_f = defaultdict(list)
    for fi in comp_face_ids[0]:
        fa = faces[fi]
        for i in range(len(fa)):
            a, b = fa[i], fa[(i + 1) % len(fa)]
            edge_to_f[(min(a, b), max(a, b))].append(fi)
    face_adj = defaultdict(set)
    for flist in edge_to_f.values():
        if len(flist) == 2:
            face_adj[flist[0]].add(flist[1])
            face_adj[flist[1]].add(flist[0])

    # Identify raw Tripo face vs elf ears vs hair
    is_raw_face = {}
    is_elf_ear = {}
    for fi in comp_face_ids[0]:
        pts = V[faces[fi]]
        fc = pts.mean(axis=0)
        fr, fg, fb = [float(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
        is_warm_skin = (fr > 190 and (fr - fb) > 14 and (fr - fg) > 4)
        # Elf ears stick cleanly outward at |x| > 0.215, y in [0.79..0.93], z in [-0.07..+0.05]
        if is_warm_skin and abs(fc[0]) > 0.210 and 0.78 <= fc[1] <= 0.94:
            is_elf_ear[fi] = True
            is_raw_face[fi] = False
            continue
        is_elf_ear[fi] = False
        # Baked eyes & face skin inside central face volume:
        # STRICTLY protect ALL cool ice-blue bangs (fb >= fr + 3) AND protruding front bangs (fc[2] > 0.168)
        # so Kioi's iconic long pointed center V-bang and side cheek locks survive 100% intact!
        is_cool_hair = ((fb >= fr + 3 and (fr + fg + fb) / 3.0 > 135) or fc[2] > 0.172)
        in_face_box = (abs(fc[0]) <= 0.195 and 0.72 <= fc[1] <= 0.995 and -0.05 <= fc[2] <= 0.172)
        is_baked_eye = (
            (not is_cool_hair) and in_face_box and fc[2] >= 0.06 and abs(fc[0]) <= 0.155 and 0.79 <= fc[1] <= 0.935 and
            ((fg - fr) > 12 or (fr < 115 and fg < 120))
        )
        is_mouth_or_brow = (
            (not is_cool_hair) and in_face_box and fc[2] >= 0.08 and abs(fc[0]) <= 0.145 and 0.75 <= fc[1] <= 0.955 and
            (fr < 145 and fb < 135)
        )
        p0, p1, p2 = pts[0], pts[1], pts[2]
        fn = np.cross(p1 - p0, p2 - p0)
        fn_y = float(fn[1] / max(1e-6, float(np.linalg.norm(fn))))
        is_chin = ((not is_cool_hair) and in_face_box and fc[1] <= 0.785 and fn_y < -0.25)
        is_raw_face[fi] = bool((not is_cool_hair) and in_face_box and (is_warm_skin or is_baked_eye or is_mouth_or_brow or is_chin))

    # 2 passes of neighborhood smoothing so zero stray face triangles survive inside hair bangs
    for _ in range(2):
        upd = {}
        for fi in comp_face_ids[0]:
            if is_elf_ear[fi]:
                continue
            nbs = [nb for nb in face_adj[fi] if nb in is_raw_face]
            if len(nbs) >= 2:
                fcnt = sum(1 for nb in nbs if is_raw_face[nb])
                if is_raw_face[fi] and fcnt == 0:
                    upd[fi] = False
                elif (not is_raw_face[fi]) and fcnt >= max(2, len(nbs) - 1):
                    fc = V[faces[fi]].mean(axis=0)
                    if abs(fc[0]) <= 0.195 and 0.74 <= fc[1] <= 0.98 and fc[2] >= 0.03:
                        upd[fi] = True
        is_raw_face.update(upd)

    for fi in comp_face_ids[0]:
        if is_raw_face[fi]:
            continue
        fa = faces[fi]
        fuv = face_uvs[fi]
        pts = [V[vi].copy() for vi in fa]
        fc = np.mean(pts, axis=0)
        if is_elf_ear[fi]:
            part_polys["ElfEars"].append((pts, [skin_uv.copy() for _ in fa]))
            continue
        # Remove tiny neck-under-chin hair slivers
        if fc[1] < 0.73 and abs(fc[0]) < 0.13 and fc[2] > -0.02:
            continue
        uvs = [remap_tripo_uv(UV[ti]) for ti in fuv]
        # Separate sweeping long back hair (z <= -0.03 and y < 0.80, with overlap up to 0.84 for occiput tuck!)
        # Front cheek locks (z > -0.02) stay rigid on Part_Hair so they frame her face neatly!
        if fc[2] <= -0.015 and fc[1] < 0.80:
            back_hair_raw_polys.append((pts, uvs))
            if fc[1] >= 0.71:
                part_polys["Hair"].append((pts, uvs))  # generous occiput overlap
        else:
            part_polys["Hair"].append((pts, uvs))

    # =========================================================================
    # 2. CID 1: Layered White Dress Torso + Flared Bell Sleeves (C^0 shoulder cut!)
    # =========================================================================
    cid1_cuttable, cid1_torso_only = [], []
    for fi in comp_face_ids[1]:
        fa = faces[fi]
        fuv = face_uvs[fi]
        pts = [V[vi].copy() for vi in fa]
        ctr = np.mean(pts, axis=0)
        uvs = [remap_tripo_uv(UV[ti]) for ti in fuv]
        # Keep skirt & central torso untouched; only cut shoulder/sleeve wings
        if ctr[1] >= 0.455 and abs(ctr[0]) >= 0.095:
            cid1_cuttable.append((pts, uvs))
        else:
            cid1_torso_only.append((pts, uvs))

    # Oblique shoulder cut planes separating flared bell sleeves cleanly from upper bodice
    n_armL = np.array([0.955, 0.296, 0.0], dtype=np.float32)
    n_armR = np.array([-0.955, 0.296, 0.0], dtype=np.float32)
    d_arm = 0.292

    torso_tmp, armL_uv, armL_cut_ctr = clip_uv_mesh_by_plane_with_caps(cid1_cuttable, n_armL, d_arm, cap_swatch_idx=5, cap_tuck_depth=0.024)
    torso_uv, armR_uv, armR_cut_ctr = clip_uv_mesh_by_plane_with_caps(torso_tmp, n_armR, d_arm, cap_swatch_idx=5, cap_tuck_depth=0.024)
    part_polys["Torso"].extend(cid1_torso_only)
    part_polys["Torso"].extend(torso_uv)
    part_polys["ArmL"].extend(armL_uv)
    part_polys["ArmR"].extend(armR_uv)

    # =========================================================================
    # 3. CID 2: Both Legs (Shoeless Over-the-Knee Socks + Left-Leg White Bandages)
    # =========================================================================
    for fi in comp_face_ids[2]:
        fa = faces[fi]
        fuv = face_uvs[fi]
        pts = [V[vi].copy() for vi in fa]
        uvs = [remap_tripo_uv(UV[ti]) for ti in fuv]
        cx = float(np.mean([p[0] for p in pts]))
        if cx >= 0.0:
            part_polys["LegL"].append((pts, uvs))
        else:
            part_polys["LegR"].append((pts, uvs))

    # =========================================================================
    # 4. Remaining CIDs (3..N-1)
    # =========================================================================
    for cid in range(3, len(comps)):
        fids = comp_face_ids[cid]
        if not fids:
            continue
        pts_c = V[comps[cid]]
        xc = float(pts_c[:, 0].mean())
        yc = float(pts_c[:, 1].mean())
        zc = float(pts_c[:, 2].mean())

        # CID 3: Front lavender chest bow -> Torso (preserve UV)
        if cid == 3:
            for fi in fids:
                part_polys["Torso"].append(([V[vi].copy() for vi in faces[fi]], [remap_tripo_uv(UV[ti]) for ti in face_uvs[fi]]))
        # CID 4, 5: Gold bun halo rings -> HeadAcc (crisp MetalGold)
        elif cid in (4, 5):
            for fi in fids:
                fa = faces[fi]
                part_polys["HeadAcc"].append(([V[vi].copy() for vi in fa], [gold_uv.copy() for _ in fa]))
        # CID 6, 7, 29, 30, 31, 32: Small rigid raw ribbons/drops -> REPLACED by high-spec 3-seg RibbonTrailL/R!
        elif cid in (6, 7, 29, 30, 31, 32):
            continue
        # CID 8, 9: Hero White 4-Petal Side Flowers -> route to SideFlowers so we enlarge 1.30x,
        # place OUTSIDE the translucent veil, and add a crisp dark slate-lavender backing outline!
        elif cid in (8, 9):
            for fi in fids:
                part_polys["SideFlowers"].append(([V[vi].copy() for vi in faces[fi]], [remap_tripo_uv(UV[ti]) for ti in face_uvs[fi]]))
        # CID 10: Tiny stray ankle loop on ground -> omit for crisp foot silhouette
        elif cid == 10:
            continue
        # CID 11 (x<0 ArmR), CID 12 (x>0 ArmL): Oversized round SkinIvory ball hands!
        elif cid in (11, 12):
            akey = "ArmL" if xc > 0.0 else "ArmR"
            for fi in fids:
                fa = faces[fi]
                part_polys[akey].append(([V[vi].copy() for vi in fa], [skin_uv.copy() for _ in fa]))
        # CID 13, 14, 20, 21: White sleeve bows -> ArmL / ArmR
        elif cid in (13, 14, 20, 21):
            akey = "ArmL" if xc > 0.0 else "ArmR"
            for fi in fids:
                fa = faces[fi]
                part_polys[akey].append(([V[vi].copy() for vi in fa], [white_uv.copy() for _ in fa]))
        # CID 15, 16: Back waist bow loops -> Torso (anchor for our dramatic 3-seg ribbon trails!)
        elif cid in (15, 16):
            for fi in fids:
                fa = faces[fi]
                part_polys["Torso"].append(([V[vi].copy() for vi in fa], [white_uv.copy() for _ in fa]))
        # CID 17: Iconic black 'X' hairpin on front right bangs -> HeadAcc (ClipCharcoal)
        elif cid == 17:
            for fi in fids:
                fa = faces[fi]
                part_polys["HeadAcc"].append(([V[vi].copy() for vi in fa], [clip_uv.copy() for _ in fa]))
        # CID 18: Gold neck collar brooch -> Torso
        elif cid == 18:
            for fi in fids:
                fa = faces[fi]
                part_polys["Torso"].append(([V[vi].copy() for vi in fa], [gold_uv.copy() for _ in fa]))
        # CID 19: Right thigh-high sock lace cuff -> LegR
        elif cid == 19:
            for fi in fids:
                fa = faces[fi]
                part_polys["LegR"].append(([V[vi].copy() for vi in fa], [white_uv.copy() for _ in fa]))
        # CID 22..25: Small waist dress beads -> Torso
        elif cid in (22, 23, 24, 25):
            for fi in fids:
                fa = faces[fi]
                part_polys["Torso"].append(([V[vi].copy() for vi in fa], [shade_uv.copy() for _ in fa]))
        # CID 26..28: Tiny bangs braid detail -> Hair
        elif cid in (26, 27, 28):
            for fi in fids:
                fa = faces[fi]
                part_polys["Hair"].append(([V[vi].copy() for vi in fa], [swatch_uv(1).copy() for _ in fa]))
        else:
            # Safe spatial routing for any minor remaining fragment
            if yc > 0.72:
                for fi in fids:
                    part_polys["Hair"].append(([V[vi].copy() for vi in faces[fi]], [remap_tripo_uv(UV[ti]) for ti in face_uvs[fi]]))
            else:
                for fi in fids:
                    part_polys["Torso"].append(([V[vi].copy() for vi in faces[fi]], [remap_tripo_uv(UV[ti]) for ti in face_uvs[fi]]))

    # =========================================================================
    # 5. SOP v3.2 PROPORTION CALIBRATION (13/13 KomatsuMidori Canonical Box + --shoeless)
    # =========================================================================
    chin_y = 0.688
    head_pivot_y = chin_y

    # --- 5A. Torso + ArmL + ArmR: C^0 Continuous Shoulder Transform! ---
    # Target torso width ~0.370m (for headw_over_bodyw ~ 1.85), outer shoulder top ~0.630m (net_neck_clearance ~ 0.058m!)
    torso_arr_raw = np.array([p for pts, _ in part_polys["Torso"] for p in pts], dtype=np.float32)
    raw_torso_w = float(torso_arr_raw[:, 0].max() - torso_arr_raw[:, 0].min())
    torso_scale_x = 0.368 / max(1e-5, raw_torso_w)
    body_scale_y = 0.875
    torso_y_shift = 0.012

    def xform_torso_pt(p):
        # Full, cozy upper bodice & broad chibi shoulders matching Mofu's golden silhouette (NO skinny pinched chest!):
        #   - Broadens upper chest/shoulders smoothly (+24% above waist) so head feels well-supported
        #   - Lifts shoulders slightly so net_neck_clearance sits at ~0.048..0.052m (matching Mofu's 0.051m!)
        sh_t = float(np.clip((p[1] - 0.38) / 0.24, 0.0, 1.0))
        sx = torso_scale_x * (1.0 + 0.24 * sh_t)
        nx = p[0] * sx
        ny = p[1] * body_scale_y + torso_y_shift + 0.014 * sh_t
        nz = p[2] * (0.98 + 0.08 * sh_t)
        # Sculpt longer, flared flowing back & side skirt tails (simulating graceful side-bustle skirt flaps!)
        # Keeps front thigh center clear so gradient socks & bandages still read cleanly from Front!
        if p[1] < 0.435:
            hem_t = float(np.clip((0.435 - p[1]) / 0.165, 0.0, 1.0)) ** 1.15
            side_w = float(np.clip((abs(p[0]) - 0.048) / 0.095, 0.0, 1.0))
            back_w = float(np.clip((0.025 - p[2]) / 0.105, 0.0, 1.0))
            tail_w = max(side_w, back_w)
            # Graceful downward sweep + moderate outward side-bustle flare (reaches mid-calf ~0.14m on sides/back while keeping 13/13 audit!)
            ny -= (0.145 * tail_w + 0.015 * (1.0 - tail_w)) * hem_t
            nx *= (1.0 + 0.16 * side_w * hem_t)
            nz -= 0.044 * back_w * hem_t
        return np.array([nx, ny, nz], dtype=np.float32)

    for key in ("Torso", "ArmL", "ArmR"):
        part_polys[key] = [([xform_torso_pt(p) for p in pts], uvs) for pts, uvs in part_polys[key]]
    armL_cut_ctr = xform_torso_pt(armL_cut_ctr)
    armR_cut_ctr = xform_torso_pt(armR_cut_ctr)

    # Trim only extreme collar spikes above 0.648m so net_neck_clearance stays cleanly around ~0.048..0.052m (matching Mofu!)
    t_check = np.array([p for pts, _ in part_polys["Torso"] for p in pts], dtype=np.float32)
    r_xz = np.sqrt(t_check[:, 0] ** 2 + t_check[:, 2] ** 2)
    sh_m = (r_xz > 0.068) & (np.abs(t_check[:, 0]) > 0.055)
    if np.any(sh_m):
        sh_max = float(t_check[sh_m, 1].max())
        if sh_max > 0.648:
            drop = sh_max - 0.640
            def clamp_sh(p):
                if p[1] > 0.54:
                    t = float(np.clip((p[1] - 0.54) / 0.14, 0.0, 1.0))
                    return np.array([p[0], p[1] - drop * t, p[2]], dtype=np.float32)
                return p
            for key in ("Torso", "ArmL", "ArmR"):
                part_polys[key] = [([clamp_sh(p) for p in pts], uvs) for pts, uvs in part_polys[key]]
            armL_cut_ctr = clamp_sh(armL_cut_ctr)
            armR_cut_ctr = clamp_sh(armR_cut_ctr)

    # Lift & open ArmL / ArmR smoothly outward (+19 deg A-pose lift around shoulder pivot + slight plush scale 1.06x)
    # Matches Mofu's energetic lifted chibi hands (hand reach |X| ~ 0.32m, hand bottom Y ~ 0.33m, ZERO shoulder seam gap!)
    for akey, side_sign, cut_ctr in (("ArmL", +1.0, armL_cut_ctr), ("ArmR", -1.0, armR_cut_ctr)):
        piv_a = np.array([cut_ctr[0], cut_ctr[1] + 0.015, cut_ctr[2]], dtype=np.float32)
        def lift_arm_pt(p):
            rel = p - piv_a
            # Smoothly ramp rotation & fullness from 0 at shoulder cut seam to full +19 deg along sleeve & hand!
            dist = float(np.linalg.norm(rel))
            w = float(np.clip((dist - 0.012) / 0.075, 0.0, 1.0))
            ang = side_sign * math.radians(19.5) * w
            ca, sa = math.cos(ang), math.sin(ang)
            sc = 1.0 + 0.06 * w
            rx = (rel[0] * ca - rel[1] * sa) * sc
            ry = (rel[0] * sa + rel[1] * ca) * sc
            rz = rel[2] * sc
            return np.array([piv_a[0] + rx, piv_a[1] + ry + 0.014 * w, piv_a[2] + rz], dtype=np.float32)
        part_polys[akey] = [([lift_arm_pt(p) for p in pts], uvs) for pts, uvs in part_polys[akey]]

    # Clean dainty SkinIvory neck cylinder bridging collar (0.58m) smoothly into Canonical_Head (0.728m)!
    part_polys["Torso"].extend(make_cylinder_uv_polys(0.0, 0.002, 0.580, 0.728, 0.032, 0.029, pal_idx=0, sides=12))

    # --- 5B. Shoeless Over-the-Knee Sock Columns (LegL & LegR, width ~ 0.125m, height ~ 0.362m!) ---
    for lkey in ("LegL", "LegR"):
        l_arr = np.array([p for pts, _ in part_polys[lkey] for p in pts], dtype=np.float32)
        l_cx = float(l_arr[:, 0].mean())
        l_w = float(l_arr[:, 0].max() - l_arr[:, 0].min())
        l_ymin = float(l_arr[:, 1].min())
        l_ymax = float(l_arr[:, 1].max())
        leg_sy = 0.360 / max(1e-5, l_ymax - l_ymin)
        leg_sx = 0.122 / max(1e-5, l_w)

        def xform_leg_pt(p):
            ny = (p[1] - l_ymin) * leg_sy
            # Subtle forward-extruded soft sock toe near sole (y < 0.095m)
            toe_t = float(np.clip((0.095 - ny) / 0.095, 0.0, 1.0))
            nz = p[2] * 1.02 + (0.016 * toe_t if p[2] > 0.01 else 0.0)
            nx = (l_cx * 0.90) + (p[0] - l_cx) * leg_sx
            return np.array([nx, ny, nz], dtype=np.float32)

        part_polys[lkey] = [([xform_leg_pt(p) for p in pts], uvs) for pts, uvs in part_polys[lkey]]

    # --- 5C. Hair + ElfEars + HeadAcc + BackHair wrapped snugly around Canonical_Head! ---
    hair_raw_arr = np.array([p for pts, _ in part_polys["Hair"] for p in pts], dtype=np.float32)
    raw_h_top = float(hair_raw_arr[:, 1].max())
    raw_h_bot = float(np.percentile(hair_raw_arr[:, 1], 4))
    raw_h_w = float(hair_raw_arr[:, 0].max() - hair_raw_arr[:, 0].min())

    target_hair_top = 1.218  # lush enlarged crown + double buns cleanly inside [1.13..1.23]!
    target_hair_w = 0.728    # enlarged plush side-hair envelope wrapping fully around Canonical_Head cheeks!
    hx_scale = target_hair_w / max(1e-5, raw_h_w)
    hy_scale = (target_hair_top - 0.652) / max(1e-5, raw_h_top - raw_h_bot)
    hz_scale = 1.18

    head_ctr = np.array([0.0, chin_y + 0.221, canonical_z_off], dtype=np.float32)
    # Tight outer wrap radii around Canonical_Head (0.217, 0.221, 0.222) so side locks & V-bangs NEVER clip into skull!
    clear_radii = np.array([0.232, 0.232, 0.232], dtype=np.float32)

    def xform_head_pt(p, enforce_skull_wrap=False, tuck_front_bangs=False, hug_cheeks=False):
        # Keep top crown (y >= 0.97) 100% untouched so hair/buns NEVER clip out above the veil cap!
        # For side cheek locks (y < 0.96, |x| > 0.12, z > -0.04): boldly plump AND pull inward to hug & frame her cheeks!
        ax = abs(p[0])
        ny = 0.652 + (p[1] - raw_h_bot) * hy_scale
        is_cheek_lock = (ny < 0.965 and ax > 0.115 and p[2] > -0.045)
        # Smooth vertical envelope: 0 at crown (ny >= 0.965), peaks at eye/cheek level (ny in [0.72..0.90])!
        cheek_env = float(np.clip((0.965 - ny) / 0.115, 0.0, 1.0)) * float(np.clip((ny - 0.63) / 0.09, 0.0, 1.0))
        cheek_flare = 1.0 + (0.14 * cheek_env if is_cheek_lock else 0.08 * cheek_env) * math.exp(-((ax - 0.22) / 0.095) ** 2)
        nx = p[0] * hx_scale * cheek_flare
        nz = p[2] * hz_scale + (0.040 * cheek_env + 0.020 * (1.0 - cheek_env) if is_cheek_lock else 0.022)
        # Inward cheek-hugging pull on front-inner side locks so her face looks dainty & framed (zero top distortion!)
        if hug_cheeks and is_cheek_lock and p[2] > 0.015 and 0.115 < ax < 0.255:
            sign_x = 1.0 if nx >= 0.0 else -1.0
            inner_w = math.exp(-((ax - 0.175) / 0.062) ** 2)
            nx -= sign_x * (0.036 * cheek_env * inner_w)
            nz += 0.024 * cheek_env * inner_w
        q = np.array([nx, ny, nz], dtype=np.float32)
        if enforce_skull_wrap:
            rel = q - head_ctr
            d_ell = math.sqrt((rel[0] / clear_radii[0]) ** 2 + (rel[1] / clear_radii[1]) ** 2 + (rel[2] / clear_radii[2]) ** 2)
            if d_ell < 1.05 and d_ell > 1e-5:
                if rel[2] > 0.05 and q[1] > 0.72:
                    sx_term = (rel[0] / clear_radii[0]) ** 2
                    sy_term = (rel[1] / clear_radii[1]) ** 2
                    rem = max(0.05, 1.08 - sx_term - sy_term)
                    q[2] = max(q[2], head_ctr[2] + clear_radii[2] * math.sqrt(rem))
                else:
                    q = head_ctr + rel * (1.05 / d_ell)
        if tuck_front_bangs and q[2] > head_ctr[2] + 0.14 and q[1] > 0.76 and abs(q[0]) < 0.24:
            max_z = head_ctr[2] + 0.272
            if q[2] > max_z:
                q[2] = max_z + (q[2] - max_z) * 0.28
        return q

    # Smooth localized puff-up for Kioi's twin upper hair buns (stronger 53 px/m top silhouette signal!)
    # Keeps hair_top_y <= 1.226m (100% PASS inside canonical [1.13..1.23m] band!)
    def puff_twin_buns(q, is_ring=False):
        if q[1] < 1.045 or abs(q[0]) < 0.130 or q[2] > 0.075:
            return q
        s = 1.0 if q[0] >= 0.0 else -1.0
        bctr = np.array([s * 0.215, 1.125, -0.080], dtype=np.float32)
        d = q - bctr
        # Smooth envelope ramping in cleanly above y=1.055 and |x|=0.140 so crown transition has zero crease!
        wy = float(np.clip((q[1] - 1.050) / 0.045, 0.0, 1.0))
        wx = float(np.clip((abs(q[0]) - 0.135) / 0.045, 0.0, 1.0))
        wz = float(np.clip((0.070 - q[2]) / 0.065, 0.0, 1.0))
        w = 1.0 if is_ring else (wy * wx * wz)
        if w <= 1e-4:
            return q
        sx = 1.0 + 0.30 * w
        sy = 1.0 + (0.24 if is_ring else 0.18) * w
        sz = 1.0 + 0.28 * w
        out = np.array([
            bctr[0] + d[0] * sx + s * 0.022 * w,
            bctr[1] + d[1] * sy + (0.012 if is_ring else 0.008) * w,
            bctr[2] + d[2] * sz + 0.008 * w,
        ], dtype=np.float32)
        if not is_ring and out[1] > 1.226:
            out[1] = 1.226
        return out

    # Transform Hair + enlarge twin buns + sharpen front bangs & cheek-framing side locks to clean seamless HairIceBlue!
    # Also prune thin stringy raw Tripo front cheek twigs below y < 0.76 (replaced by thick sculpted vertical hime-locks!)
    hair_xformed = []
    ice_uv = swatch_uv(1)
    for pts, uvs in part_polys["Hair"]:
        npts = [puff_twin_buns(xform_head_pt(p, enforce_skull_wrap=True, tuck_front_bangs=True, hug_cheeks=True), is_ring=False) for p in pts]
        ctr = np.mean(npts, axis=0)
        if ctr[1] < 0.755 and ctr[2] > 0.055 and 0.11 <= abs(ctr[0]) <= 0.24:
            continue
        # Smooth seamless front bangs & cheek locks up to upper crown (y <= 1.13) so ZERO horizontal forehead band!
        if ctr[2] > 0.03 and 0.67 <= ctr[1] <= 1.13 and abs(ctr[0]) <= 0.30:
            hair_xformed.append((npts, [ice_uv.copy() for _ in npts]))
        else:
            hair_xformed.append((npts, uvs))
    # Mount sculpted thick vertical long side-locks (长垂鬓发) framing both cheeks down onto upper chest!
    hair_xformed.extend(generate_sculpted_side_hime_locks())
    part_polys["Hair"] = hair_xformed

    # Add symmetric crisp Elf Ears directly into Part_Hair (Swatch 0 SkinIvory, cleanly poking outside hair!)
    elf_transformed = [
        ([xform_head_pt(p, enforce_skull_wrap=False, tuck_front_bangs=False) for p in pts], uvs)
        for pts, uvs in part_polys["ElfEars"]
    ]
    def crisp_ear_pt(p):
        if abs(p[0]) > 0.24:
            sign_x = 1.0 if p[0] > 0 else -1.0
            t = float(np.clip((abs(p[0]) - 0.24) / 0.10, 0.0, 1.0))
            return np.array([p[0] + sign_x * 0.014 * t, p[1] + 0.008 * t, p[2] + 0.008], dtype=np.float32)
        return p
    part_polys["Hair"].extend([([crisp_ear_pt(p) for p in pts], uvs) for pts, uvs in elf_transformed])

    # Transform HeadAcc (gold bun rings scaled harmoniously with enlarged twin buns, plus 'X' bangs hairpin)
    headacc_xformed = []
    for pts, uvs in part_polys["HeadAcc"]:
        npts = [xform_head_pt(p, enforce_skull_wrap=False, tuck_front_bangs=True) for p in pts]
        ctr = np.mean(npts, axis=0)
        if ctr[1] > 1.045 and abs(ctr[0]) > 0.130 and ctr[2] < 0.075:
            npts = [puff_twin_buns(q, is_ring=True) for q in npts]
        headacc_xformed.append((npts, uvs))
    part_polys["HeadAcc"] = headacc_xformed

    # Export Twin White 4-Petal Side Flowers as dedicated Part_SideFlowers.obj (1.34x enlarged, cleanly OUTSIDE veil,
    # ZERO fake black backing mesh -> rendered via material-driven ArticulatedAccent Profile 0.85 post-process 1px outline!)
    side_flowers_clean = []
    if part_polys["SideFlowers"]:
        sf_xformed = [([xform_head_pt(p, enforce_skull_wrap=False, tuck_front_bangs=False) for p in pts], uvs) for pts, uvs in part_polys["SideFlowers"]]
        for side_sign in (+1.0, -1.0):
            side_polys = [(pts, uvs) for pts, uvs in sf_xformed if np.mean([p[0] for p in pts]) * side_sign > 0.0]
            if not side_polys:
                continue
            arr = np.array([p for pts, _ in side_polys for p in pts], dtype=np.float32)
            fctr = arr.mean(axis=0)
            push = np.array([side_sign * 0.020, 0.008, 0.036], dtype=np.float32)
            for pts, uvs in side_polys:
                big_pts = [fctr + (p - fctr) * 1.34 + push for p in pts]
                side_flowers_clean.append((big_pts, uvs))
    part_polys["SideFlowers"] = side_flowers_clean

    # Transform sweeping long back hair with C1-continuous occiput Z matching Part_Hair (ZERO horizontal step/gap!)
    # Extended gracefully down to ankle-level (y=0.085m) with gentle lower flare so under 34-deg top-down view
    # back hair clearly separates well below front side locks & waist (unmistakably luxurious long hair!)
    def xform_backhair_pt(p):
        t_dn = float(np.clip((0.76 - p[1]) / max(1e-5, 0.76 - 0.15), 0.0, 1.0))
        occ_nx = p[0] * hx_scale
        occ_ny = 0.652 + (p[1] - raw_h_bot) * hy_scale
        occ_nz = p[2] * hz_scale + 0.022
        if p[1] >= 0.76:
            return np.array([occ_nx, occ_ny, occ_nz], dtype=np.float32)
        occ_y_anchor = 0.652 + (0.76 - raw_h_bot) * hy_scale
        # Gentle outward flare toward lower lavender wavy tips (+13%) so lush back hair reads clearly in front 34-deg view!
        nx = p[0] * hx_scale * (1.0 + 0.13 * (t_dn ** 1.25))
        ny = occ_y_anchor - t_dn * (occ_y_anchor - 0.085)
        # Smooth C1 transition from occ_nz (t_dn=0) to safely behind torso (t_dn -> 1, z ~ -0.15..-0.24)
        blend_z = t_dn * t_dn * (3.0 - 2.0 * t_dn)
        nz = occ_nz - 0.075 * blend_z
        if ny < 0.72 and nz > -0.105:
            nz = -0.105 - (0.72 - ny) * 0.08
        return np.array([nx, ny, nz], dtype=np.float32)

    back_hair_xformed = [([xform_backhair_pt(p) for p in pts], uvs) for pts, uvs in back_hair_raw_polys]
    bh_arr = np.array([p for pts, _ in back_hair_xformed for p in pts], dtype=np.float32)
    hair_all_arr = np.vstack([np.array([p for pts, _ in part_polys["Hair"] for p in pts], dtype=np.float32), bh_arr]) if len(bh_arr) else np.array([p for pts, _ in part_polys["Hair"] for p in pts], dtype=np.float32)

    def back_hair_z_profile(y_val):
        band = hair_all_arr[(np.abs(hair_all_arr[:, 1] - y_val) <= 0.12) & (np.abs(hair_all_arr[:, 0]) <= 0.28)]
        if len(band) >= 4:
            return float(np.percentile(band[:, 2], 5))
        return -0.22 - 0.14 * float(np.clip((1.15 - y_val) / 0.90, 0.0, 1.0))

    # =========================================================================
    # 6. GENERATE THREE KLOA-TIER HERO ATTACHMENTS!
    # =========================================================================
    hair_final_arr = np.array([p for pts, _ in part_polys["Hair"] for p in pts], dtype=np.float32)
    actual_hair_top = float(hair_final_arr[:, 1].max())

    # 6A. Translucent Long Veil (Part_VeilCap + Part_Veil_0) + Unified Seamless Back Hair (Part_Tail_0 sharing Veil_0 pivot!)
    veil_cap_polys, veil_segs, veil_pivs, veil_tips = generate_translucent_veil_parts(actual_hair_top, back_hair_z_profile)
    tail_segs = [back_hair_xformed]
    tail_pivs = [veil_pivs[0].copy()]
    tail_tips = [veil_tips[0].copy()]

    # 6B. Extra-Long Twin White-Gold Ribbon Trails (Part_RibbonTrailL_0..2, Part_RibbonTrailR_0..2)
    (ribL_segs, ribL_pivs, ribL_tips), (ribR_segs, ribR_pivs, ribR_tips) = generate_twin_ribbon_trails()

    # 6C. Twin Floating Spiral Will-o'-the-Wisps (Part_WillOWispL, Part_WillOWispR)
    (wispL_polys, wispL_piv), (wispR_polys, wispR_piv) = generate_spiral_willowisps()

    # =========================================================================
    # 7. COMPUTE PIVOTS, WRITE ALL OBJ PARTS & RIG MANIFEST
    # =========================================================================
    ll_arr = np.array([p for pts, _ in part_polys["LegL"] for p in pts], dtype=np.float32)
    lr_arr = np.array([p for pts, _ in part_polys["LegR"] for p in pts], dtype=np.float32)
    ll_avg, ll_max = ll_arr.mean(axis=0), ll_arr.max(axis=0)
    lr_avg, lr_max = lr_arr.mean(axis=0), lr_arr.max(axis=0)
    hacc_arr = np.array([p for pts, _ in part_polys["HeadAcc"] for p in pts], dtype=np.float32)
    total_top_y = max(actual_hair_top, float(hacc_arr[:, 1].max()) if len(hacc_arr) else actual_hair_top)

    pivots = {
        "Torso":     [0.0, 0.34, 0.0],
        "Head":      [0.0, float(head_pivot_y), 0.0],
        "Hair":        [0.0, float(head_pivot_y), 0.0],
        "HeadAcc":     [0.0, float(head_pivot_y), 0.0],
        "SideFlowers": [0.0, float(head_pivot_y), 0.0],
        "VeilCap":     [0.0, float(head_pivot_y), 0.0],
        "FacePlate": [0.0, float(head_pivot_y), 0.0],
        "ArmL":      [float(armL_cut_ctr[0]), float(armL_cut_ctr[1] + 0.010), float(armL_cut_ctr[2])],
        "ArmR":      [float(armR_cut_ctr[0]), float(armR_cut_ctr[1] + 0.010), float(armR_cut_ctr[2])],
        "LegL":      [float(ll_avg[0]), float(ll_max[1] - 0.01), float(ll_avg[2] * 0.35)],
        "LegR":      [float(lr_avg[0]), float(lr_max[1] - 0.01), float(lr_avg[2] * 0.35)],
        "Tail":        [float(tail_pivs[0][0]), float(tail_pivs[0][1]), float(tail_pivs[0][2])],
        "Tail_0":      [float(tail_pivs[0][0]), float(tail_pivs[0][1]), float(tail_pivs[0][2])],
        "Veil_0":      [float(veil_pivs[0][0]), float(veil_pivs[0][1]), float(veil_pivs[0][2])],
        "RibbonTrailL_0": [float(ribL_pivs[0][0]), float(ribL_pivs[0][1]), float(ribL_pivs[0][2])],
        "RibbonTrailL_1": [float(ribL_pivs[1][0]), float(ribL_pivs[1][1]), float(ribL_pivs[1][2])],
        "RibbonTrailL_2": [float(ribL_pivs[2][0]), float(ribL_pivs[2][1]), float(ribL_pivs[2][2])],
        "RibbonTrailR_0": [float(ribR_pivs[0][0]), float(ribR_pivs[0][1]), float(ribR_pivs[0][2])],
        "RibbonTrailR_1": [float(ribR_pivs[1][0]), float(ribR_pivs[1][1]), float(ribR_pivs[1][2])],
        "RibbonTrailR_2": [float(ribR_pivs[2][0]), float(ribR_pivs[2][1]), float(ribR_pivs[2][2])],
        "WillOWispL":     [float(wispL_piv[0]), float(wispL_piv[1]), float(wispL_piv[2])],
        "WillOWispR":     [float(wispR_piv[0]), float(wispR_piv[1]), float(wispR_piv[2])],
    }

    def rh_to_lh_tip(v):
        return [round(float(-v[0]), 5), round(float(v[1]), 5), round(float(v[2]), 5)]

    manifest = {
        "character": "Kioi",
        "height_meters": round(float(total_top_y), 4),
        "translucent_veil": True,
        "unified_veil_backhair": True,
        "floating_wisps": True,
        "ribbon_trails": True,
        "pivots_obj_rh": {k: [round(x, 5) for x in v] for k, v in pivots.items()},
        "pivots_unity_lh": {k: [round(-v[0], 5), round(v[1], 5), round(v[2], 5)] for k, v in pivots.items()},
        "spring_tips_unity_lh": {
            "Tail_0": rh_to_lh_tip(tail_tips[0]),
            "Veil_0": rh_to_lh_tip(veil_tips[0]),
            "RibbonTrailL_0": rh_to_lh_tip(ribL_tips[0]),
            "RibbonTrailL_1": rh_to_lh_tip(ribL_tips[1]),
            "RibbonTrailL_2": rh_to_lh_tip(ribL_tips[2]),
            "RibbonTrailR_0": rh_to_lh_tip(ribR_tips[0]),
            "RibbonTrailR_1": rh_to_lh_tip(ribR_tips[1]),
            "RibbonTrailR_2": rh_to_lh_tip(ribR_tips[2]),
        },
        "parts": {},
    }

    for part_name in ["Torso", "Hair", "HeadAcc", "SideFlowers", "ArmL", "ArmR", "LegL", "LegR"]:
        piv = np.array(pivots[part_name], dtype=np.float32)
        nv, npoly, ntri = write_uv_part_obj(os.path.join(out_dir, f"Part_{part_name}.obj"), part_polys[part_name], piv)
        manifest["parts"][part_name] = {"file": f"Part_{part_name}.obj", "verts": nv, "polys": npoly, "tris": ntri}

    for idx, seg_p in enumerate(tail_segs):
        key = f"Tail_{idx}"
        nv, npoly, ntri = write_uv_part_obj(os.path.join(out_dir, f"Part_{key}.obj"), seg_p, np.array(pivots[key], dtype=np.float32))
        manifest["parts"][key] = {"file": f"Part_{key}.obj", "verts": nv, "polys": npoly, "tris": ntri}

    nv, npoly, ntri = write_uv_part_obj(os.path.join(out_dir, "Part_VeilCap.obj"), veil_cap_polys, np.array(pivots["VeilCap"], dtype=np.float32), smooth_normals=True)
    manifest["parts"]["VeilCap"] = {"file": "Part_VeilCap.obj", "verts": nv, "polys": npoly, "tris": ntri}

    for idx, seg_p in enumerate(veil_segs):
        key = f"Veil_{idx}"
        nv, npoly, ntri = write_uv_part_obj(os.path.join(out_dir, f"Part_{key}.obj"), seg_p, np.array(pivots[key], dtype=np.float32), smooth_normals=True)
        manifest["parts"][key] = {"file": f"Part_{key}.obj", "verts": nv, "polys": npoly, "tris": ntri}

    for side_tag, segs in (("RibbonTrailL", ribL_segs), ("RibbonTrailR", ribR_segs)):
        for idx, seg_p in enumerate(segs):
            key = f"{side_tag}_{idx}"
            nv, npoly, ntri = write_uv_part_obj(os.path.join(out_dir, f"Part_{key}.obj"), seg_p, np.array(pivots[key], dtype=np.float32))
            manifest["parts"][key] = {"file": f"Part_{key}.obj", "verts": nv, "polys": npoly, "tris": ntri}

    for key, w_polys in (("WillOWispL", wispL_polys), ("WillOWispR", wispR_polys)):
        nv, npoly, ntri = write_uv_part_obj(os.path.join(out_dir, f"Part_{key}.obj"), w_polys, np.array(pivots[key], dtype=np.float32), smooth_normals=True)
        manifest["parts"][key] = {"file": f"Part_{key}.obj", "verts": nv, "polys": npoly, "tris": ntri}

    # Mount Shared Canonical Head + FacePlate (Swatch 0 u=0.03125 -> pure SkinIvory!)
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

    with open(os.path.join(out_dir, "rig_manifest.json"), "w", encoding="utf-8") as mf:
        json.dump(manifest, mf, indent=2)

    print(f"PROCESSED_KIOI_SOP_V32_OK -> {out_dir}")
    print(f"Palette: {os.path.getsize(pal_path)}B | Veil: {os.path.getsize(veil_tex_path)}B | Wisp: {os.path.getsize(wisp_tex_path)}B | Height: {manifest['height_meters']}m")
    print(f"Total parts: {len(manifest['parts'])}, Total tris: {sum(p['tris'] for p in manifest['parts'].values())}")
    for k, info in manifest["parts"].items():
        print(f"  {k:16s}: verts={info['verts']:4d}, tris={info['tris']:4d}, pivot_lh={manifest['pivots_unity_lh'][k]}")


if __name__ == "__main__":
    base = os.path.join(
        os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
        "UnityProject", "Assets", "_Project", "Art", "Models", "Characters", "Kioi"
    )
    parser = argparse.ArgumentParser()
    parser.add_argument("--obj", default=os.path.join(base, "RawBaseline", "Mesh_Kioi_RawTripo.obj"))
    parser.add_argument("--tex", default=os.path.join(base, "RawBaseline", "Tex_Kioi_RawTripo.jpg"))
    parser.add_argument("--out", default=base)
    args = parser.parse_args()
    process_kioi(args.obj, args.tex, args.out)
