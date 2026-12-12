#!/usr/bin/env python3
"""
Tripo Smart Mesh P2 -> Articulated UV-Preserving 16-Color Quantized Chibi Pipeline
for Nori (能能 · 26期 · 朋克酒红露肩外套主播).

SOP v3.2 Architecture:
  1. Preserves Tripo's exact UVs on detailed painted surfaces (wine-red hair + silver-white front streak,
     retro dark sunglasses, off-shoulder wine-red punk jacket, chest red-black cross & strap, left-shoulder
     white ruffle & red heart badge, red-black Scottish tartan pleated mini-skirt, asymmetric right matte
     white chunky boot & left fishnet-stocking wine-red/charcoal boot) while strictly quantizing
     Tex_Nori_RawTripo.jpg to a curated 16-color matte toon palette (ZERO skin bleed on white cloth/boots).
  2. Off-shoulder jacket "Torso vs Lantern Sleeves" split:
     - Part_Torso.obj: jacket back, collar, camisole, chest cross & diagonal strap, left-shoulder white
       ruffle & red heart badge, pleated skirt & tartan flap, sleek SkinIvory neck cylinder.
     - Part_ArmL.obj / Part_ArmR.obj: wine-red lantern sleeves + black lace-up trim + white frilly cuffs
       + plump faceted ball hands, with deep spherical wine-red shoulder overlap domes (>= 4.5cm tuck)
       so raising arms never exposes seams or armpit holes!
     - Single C0 continuous xform_body_shared(p) across Torso, ArmL, ArmR.
  3. Mounts _Shared/Canonical_Head.obj + _Shared/Canonical_FacePlate.obj (Swatch 0 SkinIvory,
     snug forehead bangs +1.2..2.2cm with zero brow shadow, net_neck_clearance ~5.4cm).
  4. Exports right-side flared wine-red ponytail as Part_TwinTailR.obj (auto-mounted with lightweight
     PixelSpringBone under HeadPivot by Chu2uCoreAssetsBuilder.cs).
"""

import argparse
import json
import math
import os
from collections import defaultdict, deque
import numpy as np
from PIL import Image, ImageDraw
import mesh_slicer_common as msc

NORI_PALETTE = [
    ("SkinIvory",        (252, 224, 210)),  # 0  MANDATORY Skin (Canonical_Head Swatch 0, neck, shoulders, hands, right thigh)
    ("HairWineRed",      (164,  34,  52)),  # 1  rich punk wine-crimson main hair & flared right ponytail
    ("HairWineShade",    (112,  20,  36)),  # 2  deep wine-crimson underside & inner hair lock shade
    ("HairWhiteStreak",  (248, 244, 248)),  # 3  iconic silver-white front bangs highlight streak
    ("JacketWine",       (150,  26,  44)),  # 4  off-shoulder wine-red punk jacket & lantern sleeves
    ("JacketWineDark",   (100,  16,  32)),  # 5  deep burgundy jacket folds & left boot wine-red accent
    ("ClothWhite",       (248, 246, 250)),  # 6  crisp white tank top, shoulder ruffles, sleeve cuffs, right chunky boot
    ("ClothCoolShade",   (212, 206, 218)),  # 7  cool lavender-grey cloth & white boot shading (prevents Toon washout)
    ("PunkCharcoal",     ( 50,  44,  54)),  # 8  lifted charcoal-black skirt, choker, cross strap, sunglasses, lacing, soles
    ("PunkSlate",        ( 84,  76,  88)),  # 9  mid slate-charcoal sunglasses rim sheen & strap highlight
    ("TartanRed",        (194,  42,  60)),  # 10 vivid crimson Scottish tartan plaid, chest cross & heart badge
    ("TartanAccent",     ( 72,  36,  48)),  # 11 deep plum-crimson tartan plaid cross-grid
    ("MetalSilver",      (210, 214, 224)),  # 12 bright punk silver buckles, rivets, hoop earring, cross trim
    ("MetalSilverShade", (146, 150, 166)),  # 13 pewter silver hardware shade
    ("FishnetSkin",      (204, 174, 168)),  # 14 stylized warm-mauve fishnet tight base on left thigh
    ("FishnetGrid",      ( 68,  52,  64)),  # 15 crisp dark charcoal fishnet lattice on left thigh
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


def clip_uv_mesh_by_plane_with_caps(polys_uv, n_out, d_val, cap_swatch_idx=4, cap_tuck_depth=0.028):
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
        in_list.append((tri, [cap_uv.copy()] * 3))

    ring_specs = [
        (0.000, 1.00),
        (cap_tuck_depth * 0.42, 0.90),
        (cap_tuck_depth * 0.85, 0.62),
    ]
    tip_pt = centroid - n_u * (cap_tuck_depth * 1.15)
    for pa, pb in cut_edges:
        for r_i in range(len(ring_specs) - 1):
            d0, s0 = ring_specs[r_i]
            d1, s1 = ring_specs[r_i + 1]
            c0 = centroid - n_u * d0
            c1 = centroid - n_u * d1
            qa0 = c0 + (pa - centroid) * s0
            qb0 = c0 + (pb - centroid) * s0
            qa1 = c1 + (pa - centroid) * s1
            qb1 = c1 + (pb - centroid) * s1
            out_dir = ((qa0 + qb0) * 0.5 - c0)
            q_face = [p.copy() for p in msc._orient_face([qa0, qb0, qb1, qa1], out_dir)]
            out_list.append((q_face, [cap_uv.copy()] * 4))
        d_last, s_last = ring_specs[-1]
        c_last = centroid - n_u * d_last
        qa_l = c_last + (pa - centroid) * s_last
        qb_l = c_last + (pb - centroid) * s_last
        t_face = [p.copy() for p in msc._orient_face([qa_l, qb_l, tip_pt], -n_u)]
        out_list.append((t_face, [cap_uv.copy()] * 3))

    return in_list, out_list, centroid


def make_cylinder_uv_polys(cx, cz, y0, y1, r_bot, r_top, pal_idx=0, sides=14):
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


def make_sphere_uv_polys(center, rx, ry, rz, pal_idx=4, rings=7, segs=12):
    """Generates a watertight faceted ellipsoid (used for spherical shoulder plugs)."""
    su = swatch_uv(pal_idx)
    cx, cy, cz = float(center[0]), float(center[1]), float(center[2])
    grid = []
    for r in range(rings + 1):
        phi = math.pi * r / rings
        sp, cp = math.sin(phi), math.cos(phi)
        row = []
        for s in range(segs):
            th = 2.0 * math.pi * s / segs
            p = np.array([
                cx + rx * sp * math.cos(th),
                cy + ry * cp,
                cz + rz * sp * math.sin(th),
            ], dtype=np.float32)
            row.append(p)
        grid.append(row)
    polys = []
    for r in range(rings):
        for s in range(segs):
            s2 = (s + 1) % segs
            p00, p01 = grid[r][s], grid[r][s2]
            p10, p11 = grid[r + 1][s], grid[r + 1][s2]
            if r == 0:
                tri = [p00.copy(), p11.copy(), p10.copy()]
                polys.append((tri, [su.copy()] * 3))
            elif r == rings - 1:
                tri = [p00.copy(), p01.copy(), p10.copy()]
                polys.append((tri, [su.copy()] * 3))
            else:
                quad = [p00.copy(), p01.copy(), p11.copy(), p10.copy()]
                polys.append((quad, [su.copy()] * 4))
    return polys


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
                lp = p - pivot_rh
                vk = (round(float(lp[0]), 5), round(float(lp[1]), 5), round(float(lp[2]), 5))
                if vk not in v_map:
                    v_map[vk] = len(verts) + 1
                    verts.append(lp)
                tk = (round(float(u[0]), 5), round(float(u[1]), 5))
                if tk not in vt_map:
                    vt_map[tk] = len(uvs) + 1
                    uvs.append(u)
                v_idxs.append(v_map[vk])
                t_idxs.append(vt_map[tk])
            if len(set(v_idxs)) >= 3:
                face_records.append((v_idxs, t_idxs))

    v_norms = None
    if smooth_normals and verts:
        v_norms = np.zeros((len(verts), 3), dtype=np.float32)
        for v_idxs, _ in face_records:
            p0, p1, p2 = verts[v_idxs[0] - 1], verts[v_idxs[1] - 1], verts[v_idxs[2] - 1]
            fn = np.cross(p1 - p0, p2 - p0)
            for vi in v_idxs:
                v_norms[vi - 1] += fn
        lens = np.linalg.norm(v_norms, axis=1, keepdims=True)
        v_norms = np.where(lens > 1e-8, v_norms / np.maximum(lens, 1e-8), np.array([0.0, 1.0, 0.0], dtype=np.float32))

    ntris = 0
    with open(out_path, "w", encoding="utf-8", newline="\n") as f:
        f.write(f"# Chu2uDungeon Nori SOP v3.2 Articulated UV-Quantized Part\n")
        for v in verts:
            f.write(f"v {v[0]:.6f} {v[1]:.6f} {v[2]:.6f}\n")
        for t in uvs:
            f.write(f"vt {t[0]:.6f} {t[1]:.6f}\n")
        if v_norms is not None:
            for vn in v_norms:
                f.write(f"vn {vn[0]:.6f} {vn[1]:.6f} {vn[2]:.6f}\n")
            for v_idxs, t_idxs in face_records:
                f.write("f " + " ".join(f"{vi}/{ti}/{vi}" for vi, ti in zip(v_idxs, t_idxs)) + "\n")
                ntris += len(v_idxs) - 2
        else:
            for v_idxs, t_idxs in face_records:
                f.write("f " + " ".join(f"{vi}/{ti}" for vi, ti in zip(v_idxs, t_idxs)) + "\n")
                ntris += len(v_idxs) - 2
    return len(verts), len(face_records), ntris


def build_quantized_palette_atlas(tex_pil, V, UV, faces, face_uvs, comp_face_ids, out_path):
    """
    1024x1024 FilterMode.Point palette-locked atlas for Nori:
      - x=[0..63]: pure Swatch 0 SkinIvory (Canonical_Head!)
      - x=[64..127]: 16 pure solid swatches
      - x=[128..1023]: per-island restricted-palette clean toon atlas
    """
    atlas = np.zeros((ATLAS_H, ATLAS_W, 3), dtype=np.uint8)
    pal_rgb = np.array([rgb for _, rgb in NORI_PALETTE], dtype=np.uint8)
    atlas[:, 0:64, :] = pal_rgb[0]
    for idx in range(len(NORI_PALETTE)):
        x0 = 64 + idx * 4
        atlas[:, x0:x0 + 4, :] = pal_rgb[idx]

    src = np.array(tex_pil.resize((UV_RIGHT_W, ATLAS_H), Image.LANCZOS), dtype=np.float32)
    R, G, B = src[:, :, 0], src[:, :, 1], src[:, :, 2]
    lum = (R + G + B) / 3.0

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

    mask_hair = make_uv_mask(comp_face_ids[0] + comp_face_ids[7] + comp_face_ids[28], dilate_iters=4)
    mask_shades = make_uv_mask(comp_face_ids[5], dilate_iters=4)
    mask_skirt = make_uv_mask(comp_face_ids[2] + comp_face_ids[3], dilate_iters=4)
    mask_boot_r = make_uv_mask(comp_face_ids[4], dilate_iters=4)
    mask_boot_l = make_uv_mask(comp_face_ids[6], dilate_iters=4)
    mask_thigh_r = make_uv_mask(comp_face_ids[10], dilate_iters=3)
    mask_thigh_l = make_uv_mask(comp_face_ids[11], dilate_iters=3)
    mask_ruffle = make_uv_mask(comp_face_ids[12] + comp_face_ids[17], dilate_iters=3)
    mask_heart_cross = make_uv_mask(comp_face_ids[13] + comp_face_ids[14], dilate_iters=3)

    # Strictly identify bare-skin faces on CID 1 (neck/chest V-zone & bare upper shoulders ONLY!)
    bare_skin_fids = []
    for fi in comp_face_ids[1]:
        ctr = V[faces[fi]].mean(axis=0)
        # Neck & upper collarbone / bare shoulder zone (excluding white cuffs/ruffles below y=0.58)
        in_collarbone = (ctr[1] > 0.625 and abs(ctr[0]) < 0.165 and ctr[2] > -0.020)
        in_mid_chest = (0.560 <= ctr[1] <= 0.635 and abs(ctr[0]) < 0.085 and ctr[2] > 0.055)
        if in_collarbone or in_mid_chest:
            bare_skin_fids.append(fi)
    mask_bare_skin = make_uv_mask(bare_skin_fids, dilate_iters=1)

    q = np.empty((ATLAS_H, UV_RIGHT_W, 3), dtype=np.uint8)
    # Default: ClothWhite for clean white trims/tank/cuffs
    q[:, :] = pal_rgb[6]

    # --- General Torso / Sleeves / Jacket / Straps / Hardware ---
    is_red_hi = (R > 105) & ((R - G) > 36) & ((R - B) > 26)
    is_red_lo = (~is_red_hi) & (R > 68) & ((R - G) > 22) & ((R - B) > 16) & (lum < 115)
    is_dark   = (~is_red_hi) & (~is_red_lo) & (lum < 78)
    is_slate  = (~is_red_hi) & (~is_red_lo) & (lum >= 78) & (lum < 126) & (np.abs(R - B) < 26)
    is_silver = (~is_red_hi) & (~is_red_lo) & (lum >= 126) & (lum < 176) & (np.abs(R - B) < 20)
    is_skin   = mask_bare_skin & (~is_red_hi) & (~is_red_lo) & (R > 165) & (G > 118) & (B > 96) & ((R - B) > 16) & ((R - G) < 58)
    is_cool_w = (~is_red_hi) & (~is_red_lo) & (~is_dark) & (~is_slate) & (~is_silver) & (~is_skin) & (lum < 206)

    q[is_cool_w] = pal_rgb[7]   # ClothCoolShade
    q[is_silver] = pal_rgb[12]  # MetalSilver
    q[is_slate]  = pal_rgb[9]   # PunkSlate
    q[is_dark]   = pal_rgb[8]   # PunkCharcoal
    q[is_red_lo] = pal_rgb[5]   # JacketWineDark
    q[is_red_hi] = pal_rgb[4]   # JacketWine
    q[is_skin]   = pal_rgb[0]   # SkinIvory (STRICTLY collarbone/shoulder!)

    # --- White Shoulder Ruffles (CID 12/17): crisp white + cool shade only ---
    ruff_shade = mask_ruffle & (lum < 192)
    ruff_hi = mask_ruffle & (~ruff_shade)
    q[ruff_hi] = pal_rgb[6]
    q[ruff_shade] = pal_rgb[7]

    # --- Chest Cross (CID 13) & Left-Shoulder Heart Badge (CID 14): vivid TartanRed + PunkCharcoal + MetalSilver ---
    hc_red = mask_heart_cross & ((R - G) > 28)
    hc_dark = mask_heart_cross & (~hc_red) & (lum < 110)
    hc_white = mask_heart_cross & (~hc_red) & (~hc_dark) & (lum >= 175)
    hc_silv = mask_heart_cross & (~hc_red) & (~hc_dark) & (~hc_white)
    q[hc_silv] = pal_rgb[12]
    q[hc_white] = pal_rgb[6]
    q[hc_dark] = pal_rgb[8]
    q[hc_red] = pal_rgb[10]

    # --- Hair (CID 0, 7, 28): CLEAN pure silky HairWineRed + iconic crisp HairWhiteStreak (ZERO noisy AO speckles!) ---
    hair_white = mask_hair & (lum > 146) & ((R - G) < 46)
    hair_main  = mask_hair & (~hair_white)
    q[hair_main]  = pal_rgb[1]
    q[hair_white] = pal_rgb[3]

    # --- Retro Sunglasses (CID 5): crisp PunkCharcoal + PunkSlate lens + MetalSilver rivets ---
    sh_silv = mask_shades & (lum > 135)
    sh_slate = mask_shades & (~sh_silv) & (lum > 62)
    sh_dark = mask_shades & (~sh_silv) & (~sh_slate)
    q[sh_dark] = pal_rgb[8]
    q[sh_slate] = pal_rgb[9]
    q[sh_silv] = pal_rgb[12]

    # --- Pleated Mini-Skirt & Tartan Plaid Flap (CID 2, 3) ---
    sk_red   = mask_skirt & (R > 108) & ((R - G) > 26)
    sk_plum  = mask_skirt & (~sk_red) & (R > 76) & ((R - G) > 14) & (lum < 125)
    sk_white = mask_skirt & (~sk_red) & (~sk_plum) & (lum > 168)
    sk_silv  = mask_skirt & (~sk_red) & (~sk_plum) & (~sk_white) & (lum > 118)
    sk_slate = mask_skirt & (~sk_red) & (~sk_plum) & (~sk_white) & (~sk_silv) & (lum > 76)
    sk_dark  = mask_skirt & (~sk_red) & (~sk_plum) & (~sk_white) & (~sk_silv) & (~sk_slate)
    q[sk_dark]  = pal_rgb[8]
    q[sk_slate] = pal_rgb[9]
    q[sk_silv]  = pal_rgb[12]
    q[sk_white] = pal_rgb[6]
    q[sk_plum]  = pal_rgb[11]
    q[sk_red]   = pal_rgb[10]

    # --- Right Chunky Matte White Boot (CID 4) ---
    br_sole  = mask_boot_r & (lum < 85)
    br_lace  = mask_boot_r & (~br_sole) & (lum < 142)
    br_shade = mask_boot_r & (~br_sole) & (~br_lace) & (lum < 194)
    br_white = mask_boot_r & (~br_sole) & (~br_lace) & (~br_shade)
    q[br_white] = pal_rgb[6]
    q[br_shade] = pal_rgb[7]
    q[br_lace]  = pal_rgb[9]
    q[br_sole]  = pal_rgb[8]

    # --- Left Punk Wine-Red & Charcoal Boot (CID 6) ---
    bl_red  = mask_boot_l & ((R - G) > 24) & (R > 76)
    bl_silv = mask_boot_l & (~bl_red) & (lum > 136)
    bl_slat = mask_boot_l & (~bl_red) & (~bl_silv) & (lum > 78)
    bl_dark = mask_boot_l & (~bl_red) & (~bl_silv) & (~bl_slat)
    q[bl_dark] = pal_rgb[8]
    q[bl_slat] = pal_rgb[9]
    q[bl_silv] = pal_rgb[12]
    q[bl_red]  = pal_rgb[4]

    # --- Right Bare Thigh + Sock Cuff (CID 10) ---
    tr_dark = mask_thigh_r & (lum < 95)
    tr_wht  = mask_thigh_r & (~tr_dark) & (lum > 188) & ((R - B) < 22)
    tr_skin = mask_thigh_r & (~tr_dark) & (~tr_wht)
    q[tr_skin] = pal_rgb[0]
    q[tr_wht]  = pal_rgb[6]
    q[tr_dark] = pal_rgb[8]

    # --- Left Fishnet Stocking Thigh (CID 11) ---
    # Add clean procedural diagonal fishnet diamond lattice on left thigh UV region!
    yy, xx = np.mgrid[0:ATLAS_H, 0:UV_RIGHT_W]
    diag1 = ((xx + yy) % 14) < 3
    diag2 = ((xx - yy) % 14) < 3
    fishnet_line = diag1 | diag2
    tl_cuff = mask_thigh_l & (lum < 85)
    tl_net  = mask_thigh_l & (~tl_cuff) & (fishnet_line | (lum < 126))
    tl_base = mask_thigh_l & (~tl_cuff) & (~tl_net)
    q[tl_base] = pal_rgb[14]  # FishnetSkin
    q[tl_net]  = pal_rgb[15]  # FishnetGrid
    q[tl_cuff] = pal_rgb[8]   # PunkCharcoal

    atlas[:, UV_RIGHT_X0:, :] = q
    Image.fromarray(atlas).save(out_path, "PNG", optimize=True)
    return atlas


def process_nori(obj_path, tex_path, out_dir):
    os.makedirs(out_dir, exist_ok=True)
    V_raw, UV, faces, face_uvs = load_obj(obj_path)
    tex_pil = Image.open(tex_path).convert("RGB")
    V, _ = transform_raw_to_unity(V_raw, target_total_height=1.24)
    comps, v2c = find_connected_components(len(V), faces)

    comp_face_ids = defaultdict(list)
    for fi, fa in enumerate(faces):
        comp_face_ids[v2c[fa[0]]].append(fi)

    pal_path = os.path.join(out_dir, "Tex_Nori_Palette.png")
    build_quantized_palette_atlas(tex_pil, V, UV, faces, face_uvs, comp_face_ids, pal_path)

    # =========================================================================
    # 1. COLLECT RAW POLYGONS BY SEMANTIC PART
    # =========================================================================
    def face_to_uv_poly(fi, override_swatch=None):
        pts = [V[vi].copy() for vi in faces[fi]]
        if override_swatch is not None:
            su = swatch_uv(override_swatch)
            uvs = [su.copy() for _ in pts]
        else:
            uvs = [remap_tripo_uv(UV[ti]) for ti in face_uvs[fi]]
        return pts, uvs

    # Hair: CID 0 + CID 28 (red hair strand)
    hair_raw = [face_to_uv_poly(fi) for fi in comp_face_ids[0] + comp_face_ids[28]]
    # HeadAcc: CID 5 (sunglasses) + CID 24 (silver hoop earring -> MetalSilver) + CID 20 (ponytail hair-tie -> PunkCharcoal)
    headacc_raw = (
        [face_to_uv_poly(fi) for fi in comp_face_ids[5]]
        + [face_to_uv_poly(fi, override_swatch=12) for fi in comp_face_ids[24]]
        + [face_to_uv_poly(fi, override_swatch=8) for fi in comp_face_ids[20]]
    )
    # Right flared ponytail: CID 7 -> Part_TwinTailR (single-bone spring under HeadPivot!)
    twintail_r_raw = [face_to_uv_poly(fi) for fi in comp_face_ids[7]]

    # Legs & Asymmetric Boots
    legR_raw = [face_to_uv_poly(fi) for fi in comp_face_ids[4] + comp_face_ids[10]]
    legL_raw = [face_to_uv_poly(fi) for fi in comp_face_ids[6] + comp_face_ids[11]]

    # Hands (CID 8 = right ball hand at -X, CID 9 = left ball hand at +X -> pure Swatch 0 SkinIvory)
    handR_raw = [face_to_uv_poly(fi, override_swatch=0) for fi in comp_face_ids[8]]
    handL_raw = [face_to_uv_poly(fi, override_swatch=0) for fi in comp_face_ids[9]]

    # Torso solid islands: skirt (2), tartan flap (3), chest cross (13), left-shoulder red heart (14),
    # straps/buckles/choker (15, 16, 18, 19, 23, 25, 26, 27, 29), left-shoulder white ruffle (17)
    torso_islands = [2, 3, 13, 14, 15, 16, 18, 19, 23, 25, 26, 27, 29]
    torso_extra_raw = []
    for cid in torso_islands:
        torso_extra_raw.extend([face_to_uv_poly(fi) for fi in comp_face_ids[cid]])

    # Shoulder white ruffles (CID 12 right at X[-0.211,-0.119], CID 17 left at X[+0.128,+0.215]):
    # Keep inner part (|X| <= 0.165) on Torso and outer sleeve-top part on ArmL/ArmR via the SAME shoulder cut plane!
    ruffle_all_raw = [face_to_uv_poly(fi) for fi in comp_face_ids[12] + comp_face_ids[17]]

    # Clip raw head/neck off CID 1 above y_neck_clip = 0.708
    cid1_body_raw = []
    n_up = np.array([0.0, 1.0, 0.0], dtype=np.float32)
    y_neck_clip = 0.708
    for fi in comp_face_ids[1]:
        pts, uvs = face_to_uv_poly(fi)
        if min(p[1] for p in pts) >= y_neck_clip:
            continue
        p_c, u_c = clip_poly_uv_halfspace(pts, uvs, n_up, y_neck_clip, keep_le=True)
        if p_c:
            cid1_body_raw.append((p_c, u_c))

    # =========================================================================
    # 2. SINGLE C0 BODY DEFORMATION FIELD (SOP v3.2 IRON RULE #2)
    # =========================================================================
    # Raw measurements:
    #   ground=0.0, leg_top=0.413 (CID 10/11), skirt/body y=[0.358..0.708],
    #   raw torso width (|x| <= 0.155) ~ 0.31m, raw boot width ~ 0.139m.
    # Canonical targets:
    #   leg_h ~ 0.362m, boot_w ~ 0.162m, torso_w ~ 0.365m, outer_sh_top ~ 0.620m,
    #   chin_y ~ 0.676m -> net_neck_clearance ~ 0.056m, body_h (ground to neck plug top) ~ 0.720m!
    raw_sh_y = 0.680
    target_sh_y = 0.620  # Leaves ~5.6cm crisp neck clearance below chin_y=0.676!
    raw_leg_top = 0.413
    target_leg_top = 0.364

    def xform_body_shared(p):
        x, y, z = float(p[0]), float(p[1]), float(p[2])
        # Continuous piecewise Y mapping:
        # [0 .. raw_leg_top] -> [0 .. target_leg_top]
        # [raw_leg_top .. raw_sh_y] -> [target_leg_top .. target_sh_y]
        if y <= raw_leg_top:
            ny = y * (target_leg_top / raw_leg_top)
        else:
            t = (y - raw_leg_top) / max(1e-5, raw_sh_y - raw_leg_top)
            ny = target_leg_top + t * (target_sh_y - target_leg_top)

        # Continuous X/Z fullness: widen boots & torso gently to match canonical ~0.162m boot & ~0.365m torso!
        # Lower skirt/legs (y < 0.45): 1.15x X, 1.08x Z
        # Upper torso/sleeves (y >= 0.45): 1.12x X, 1.08x Z
        t_up = float(np.clip((y - 0.36) / 0.16, 0.0, 1.0))
        sx = 1.155 * (1.0 - t_up) + 1.120 * t_up
        sz = 1.080
        nx = x * sx
        nz = z * sz
        return np.array([nx, ny, nz], dtype=np.float32)

    # Apply shared C0 body transform BEFORE splitting sleeves from torso so cut plane is exact!
    body_to_split = [([xform_body_shared(p) for p in pts], uvs) for pts, uvs in (cid1_body_raw + ruffle_all_raw)]
    torso_extra_xf = [([xform_body_shared(p) for p in pts], uvs) for pts, uvs in torso_extra_raw]
    legL_xf = [([xform_body_shared(p) for p in pts], uvs) for pts, uvs in legL_raw]
    legR_xf = [([xform_body_shared(p) for p in pts], uvs) for pts, uvs in legR_raw]
    handL_xf = [([xform_body_shared(p) for p in pts], uvs) for pts, uvs in handL_raw]
    handR_xf = [([xform_body_shared(p) for p in pts], uvs) for pts, uvs in handR_raw]

    # Split Left Sleeve (+X_rh) and Right Sleeve (-X_rh) cleanly at the off-shoulder jacket seam!
    # Cut planes angled slightly inward toward armpit so upper collar stays on Torso and puffed lantern sleeves go to Arms.
    n_cut_L = np.array([ 0.985, -0.172, 0.0], dtype=np.float32)
    n_cut_R = np.array([-0.985, -0.172, 0.0], dtype=np.float32)
    # Shoulder seam point in transformed space: x = ±0.166, y = 0.560
    d_cut_L = float(np.dot(n_cut_L, np.array([ 0.166, 0.560, 0.0], dtype=np.float32)))
    d_cut_R = float(np.dot(n_cut_R, np.array([-0.166, 0.560, 0.0], dtype=np.float32)))

    mid_polys, armL_sleeve, armL_cut_ctr = clip_uv_mesh_by_plane_with_caps(body_to_split, n_cut_L, d_cut_L, cap_swatch_idx=4, cap_tuck_depth=0.030)
    torso_core, armR_sleeve, armR_cut_ctr = clip_uv_mesh_by_plane_with_caps(mid_polys, n_cut_R, d_cut_R, cap_swatch_idx=4, cap_tuck_depth=0.030)

    # Fallback if cut center empty
    if np.linalg.norm(armL_cut_ctr) < 1e-4:
        armL_cut_ctr = np.array([ 0.180, 0.555, 0.008], dtype=np.float32)
    if np.linalg.norm(armR_cut_ctr) < 1e-4:
        armR_cut_ctr = np.array([-0.180, 0.555, 0.008], dtype=np.float32)

    # Add deep spherical wine-red shoulder overlap domes (>= 4.8cm radius) centered inside each shoulder pivot
    # so lifting arms in Happy/Jump/AttackMelee NEVER reveals a gap between off-shoulder jacket & lantern sleeves!
    plug_L_ctr = armL_cut_ctr + np.array([-0.012, 0.006, 0.002], dtype=np.float32)
    plug_R_ctr = armR_cut_ctr + np.array([+0.012, 0.006, 0.002], dtype=np.float32)
    armL_polys = armL_sleeve + handL_xf + make_sphere_uv_polys(plug_L_ctr, 0.056, 0.054, 0.054, pal_idx=4)
    armR_polys = armR_sleeve + handR_xf + make_sphere_uv_polys(plug_R_ctr, 0.056, 0.054, 0.054, pal_idx=4)

    # Assemble Torso + clean SkinIvory neck cylinder (extends up to y=0.720 inside Canonical_Head!)
    # Outer shoulder max Y stays <= 0.622 -> net_neck_clearance = chin_y(0.676) - 0.622 = 0.054m (bull's-eye!)
    torso_polys = torso_core + torso_extra_xf
    # Clamp any stray outer-shoulder vertices above y=0.624 slightly down to guarantee clean neck clearance
    torso_clamped = []
    for pts, uvs in torso_polys:
        npts = []
        for p in pts:
            r_xz = math.hypot(float(p[0]), float(p[2]))
            if r_xz > 0.065 and p[1] > 0.622:
                p = np.array([p[0], 0.622, p[2]], dtype=np.float32)
            npts.append(p)
        torso_clamped.append((npts, uvs))
    # Slim central SkinIvory neck column (r=0.044m < 0.055m so audit recognizes it as neck plug, reaches y=0.722m)
    torso_clamped.extend(make_cylinder_uv_polys(0.0, 0.006, 0.560, 0.722, 0.048, 0.044, pal_idx=0, sides=14))
    # Sleek PunkCharcoal choker ring around the middle of the visible neck (y=0.632..0.650, r=0.049m)
    torso_clamped.extend(make_cylinder_uv_polys(0.0, 0.006, 0.632, 0.650, 0.050, 0.050, pal_idx=8, sides=14))
    # Ensure legs sit solidly on ground y=0.000
    min_leg_y = min(min(p[1] for pts, _ in legL_xf for p in pts), min(p[1] for pts, _ in legR_xf for p in pts))
    if abs(min_leg_y) > 1e-5:
        legL_xf = [([np.array([p[0], p[1] - min_leg_y, p[2]], dtype=np.float32) for p in pts], uvs) for pts, uvs in legL_xf]
        legR_xf = [([np.array([p[0], p[1] - min_leg_y, p[2]], dtype=np.float32) for p in pts], uvs) for pts, uvs in legR_xf]

    # =========================================================================
    # 3. CANONICAL HEAD ALIGNMENT + HAIR / HEADACC / RIGHT PONYTAIL
    # =========================================================================
    # Shared Canonical_Head has chin_y = head_pivot_y - 0.015 (Wait: let's inspect Canonical_Head.obj bounds directly!)
    shared_dir = os.path.normpath(os.path.join(out_dir, "..", "_Shared"))
    ch_verts = []
    with open(os.path.join(shared_dir, "Canonical_Head.obj"), "r", encoding="utf-8") as hf:
        for l in hf:
            if l.startswith("v "):
                ch_verts.append([float(x) for x in l.split()[1:4]])
    ch_arr = np.array(ch_verts, dtype=np.float32)
    ch_ymin = float(ch_arr[:, 1].min())
    ch_ymax = float(ch_arr[:, 1].max())
    ch_zmax = float(ch_arr[:, 2].max())
    ch_cx = float((ch_arr[:, 0].min() + ch_arr[:, 0].max()) * 0.5)
    ch_cy = float((ch_ymin + ch_ymax) * 0.5)
    ch_cz = float((ch_arr[:, 2].min() + ch_arr[:, 2].max()) * 0.5)
    ch_rx = float((ch_arr[:, 0].max() - ch_arr[:, 0].min()) * 0.5)
    ch_ry = float((ch_ymax - ch_ymin) * 0.5)
    ch_rz = float((ch_arr[:, 2].max() - ch_arr[:, 2].min()) * 0.5)

    target_chin_y = 0.676
    head_pivot_y = target_chin_y - ch_ymin
    # CRITICAL: Canonical_Head raw Z spans [-0.1739..+0.2696] (center +0.0478).
    # z_off = -0.042 centers Canonical_Head at Z in [-0.216..+0.228] and FacePlate at Z in [+0.225..+0.240],
    # matching KomatsuMidori / Mofu / Kioi / Kloa so hair hugs the cheeks & forehead lushly instead of lagging behind!
    canonical_z_off = -0.042
    head_ctr = np.array([0.0, target_chin_y + 0.221, 0.006], dtype=np.float32)
    clear_radii = np.array([0.232, 0.236, 0.236], dtype=np.float32)

    # Measure raw head/hair center using CID 0 hair dome
    hair_raw_pts = np.array([p for pts, _ in hair_raw for p in pts], dtype=np.float32)
    raw_h_xmin, raw_h_xmax = float(hair_raw_pts[:, 0].min()), float(hair_raw_pts[:, 0].max())
    raw_h_ymin, raw_h_ymax = float(hair_raw_pts[:, 1].min()), float(hair_raw_pts[:, 1].max())
    raw_h_zmin, raw_h_zmax = float(hair_raw_pts[:, 2].min()), float(hair_raw_pts[:, 2].max())
    raw_h_cx = 0.5 * (raw_h_xmin + raw_h_xmax)
    raw_h_cz = 0.5 * (raw_h_zmin + raw_h_zmax)

    # Full, fluffy choppy punk bob matching KomatsuMidori/Mofu & Nori_Stage0A_ClayLowPoly.jpg:
    #   width ~ 0.722m (band [0.63..0.74]), top_y ~ 1.214m (band [1.13..1.23]), bot ~ 0.636m (flared bob framing jaw!)
    target_hair_w = 0.722
    target_hair_top = 1.214
    target_hair_bot = 0.636
    hx_scale = target_hair_w / max(1e-5, raw_h_xmax - raw_h_xmin)
    hy_scale = (target_hair_top - target_hair_bot) / max(1e-5, raw_h_ymax - raw_h_ymin)
    hz_scale = 0.575 / max(1e-5, raw_h_zmax - raw_h_zmin)

    def xform_head_pt(p, enforce_skull_wrap=True, tuck_front_bangs=True):
        nx = (float(p[0]) - raw_h_cx) * hx_scale
        ny = target_hair_bot + (float(p[1]) - raw_h_ymin) * hy_scale
        dz = float(p[2]) - raw_h_cz
        # Keep rich fluffy back-of-head volume & crisp forward bangs framing the centered skull!
        if dz > 0.03:
            nz = 0.03 * hz_scale + (dz - 0.03) * (hz_scale * 0.94) + 0.012
        else:
            nz = dz * hz_scale + 0.012
            back_t = float(np.clip((0.03 - dz) / 0.22, 0.0, 1.0))
            nz -= 0.022 * back_t
        pt = np.array([nx, ny, nz], dtype=np.float32)

        if enforce_skull_wrap:
            # Cozy cheek-wrapping choppy side locks framing both cheeks cleanly!
            if 0.63 <= pt[1] <= 0.94 and abs(pt[0]) >= 0.170 and pt[2] >= 0.01:
                jaw_t = float(np.clip((0.88 - pt[1]) / 0.22, 0.0, 1.0))
                front_t = float(np.clip((pt[2] - 0.01) / 0.16, 0.0, 1.0))
                pt[0] -= float(np.sign(pt[0])) * (0.016 * jaw_t * front_t)
                pt[2] += 0.020 * jaw_t * front_t

            # Keep hair cap cleanly outside Canonical_Head skull without crushing front eye/mouth window!
            in_face_window = (abs(pt[0]) < 0.135 and (target_chin_y - 0.01) <= pt[1] <= (target_chin_y + 0.195) and pt[2] > 0.155)
            if not in_face_window:
                d = pt - head_ctr
                norm_r = float(np.sqrt((d[0] / clear_radii[0]) ** 2 + (d[1] / clear_radii[1]) ** 2 + (d[2] / clear_radii[2]) ** 2))
                if 0.15 < norm_r < 1.0:
                    pt = head_ctr + d * (1.0 / norm_r)

        if tuck_front_bangs and pt[2] > 0.244 and abs(pt[0]) < 0.22 and pt[1] < 1.15:
            # Seat front bangs snugly at Z in [+0.238..+0.254m] (+1.2..2.4cm over FacePlate -> ZERO hat-brim shadow!)
            pt[2] = 0.244 + (pt[2] - 0.244) * 0.26
        if tuck_front_bangs and pt[2] > 0.195 and abs(pt[0]) < 0.145 and 0.82 <= pt[1] <= 0.95:
            # Keep upper eyelashes & purple-pink matte eyes 100% crisp & unoccluded
            wt_x = float(np.clip(1.0 - abs(pt[0]) / 0.145, 0.0, 1.0))
            wt_y = float(np.clip((0.95 - pt[1]) / 0.10, 0.0, 1.0))
            pt[1] += 0.010 * wt_x * wt_y
        return pt

    hair_xf = [([xform_head_pt(p, enforce_skull_wrap=True, tuck_front_bangs=True) for p in pts], uvs) for pts, uvs in hair_raw]
    headacc_xf = [([xform_head_pt(p, enforce_skull_wrap=False, tuck_front_bangs=False) for p in pts], uvs) for pts, uvs in headacc_raw]
    # Tuck right-side ponytail (at -X) gently inward (+0.022m) so hair-tie sits flush with the fuller bob!
    twintail_r_xf = [
        ([xform_head_pt(p, enforce_skull_wrap=False, tuck_front_bangs=False) + np.array([+0.022, 0.0, 0.0], dtype=np.float32) for p in pts], uvs)
        for pts, uvs in twintail_r_raw
    ]

    # Seat sunglasses (CID 5) snugly proud on top-right bangs (+0.010m Z) & enlarge silver hoop earring (1.28x)!
    headacc_final = []
    for pts, uvs in headacc_xf:
        ctr = np.mean(pts, axis=0)
        if ctr[1] > 0.98 and ctr[2] > 0.08:  # Sunglasses
            pts = [p + np.array([0.0, 0.008, 0.012], dtype=np.float32) for p in pts]
        elif ctr[0] < -0.22 and 0.84 < ctr[1] < 1.04:  # Hair-tie band at right ponytail root
            pts = [p + np.array([+0.020, 0.0, 0.0], dtype=np.float32) for p in pts]
        elif ctr[0] > 0.14 and ctr[1] < 0.88:  # Silver hoop earring -> enlarge 1.28x for 53 px/m clarity!
            pts = [ctr + (p - ctr) * 1.28 + np.array([0.016, 0.0, 0.006], dtype=np.float32) for p in pts]
        headacc_final.append((pts, uvs))

    # Compute right ponytail pivot (at the top-inner hair-tie attachment point) & spring tip!
    tt_arr = np.array([p for pts, _ in twintail_r_xf for p in pts], dtype=np.float32)
    tt_top_mask = tt_arr[:, 1] >= (float(tt_arr[:, 1].max()) - 0.045)
    tt_piv = tt_arr[tt_top_mask].mean(axis=0) if np.any(tt_top_mask) else tt_arr.mean(axis=0)
    tt_piv[0] = float(tt_arr[:, 0].max()) - 0.015  # Anchor snugly on inner skull side
    tt_bot_mask = tt_arr[:, 1] <= (float(tt_arr[:, 1].min()) + 0.055)
    tt_tip_pt = tt_arr[tt_bot_mask].mean(axis=0) if np.any(tt_bot_mask) else tt_arr.min(axis=0)
    tt_tip_rh = tt_tip_pt - tt_piv

    # =========================================================================
    # 4. COMPUTE PIVOTS, WRITE OBJ PARTS & RIG MANIFEST
    # =========================================================================
    ll_arr = np.array([p for pts, _ in legL_xf for p in pts], dtype=np.float32)
    lr_arr = np.array([p for pts, _ in legR_xf for p in pts], dtype=np.float32)
    ll_avg, ll_max = ll_arr.mean(axis=0), ll_arr.max(axis=0)
    lr_avg, lr_max = lr_arr.mean(axis=0), lr_arr.max(axis=0)
    hair_arr = np.array([p for pts, _ in hair_xf for p in pts], dtype=np.float32)
    hacc_arr = np.array([p for pts, _ in headacc_final for p in pts], dtype=np.float32)
    total_top_y = max(float(hair_arr[:, 1].max()), float(hacc_arr[:, 1].max()) if len(hacc_arr) else 0.0)

    pivots = {
        "Torso":     [0.0, 0.34, 0.0],
        "Head":      [0.0, float(head_pivot_y), 0.0],
        "Hair":      [0.0, float(head_pivot_y), 0.0],
        "HeadAcc":   [0.0, float(head_pivot_y), 0.0],
        "FacePlate": [0.0, float(head_pivot_y), 0.0],
        "ArmL":      [float(armL_cut_ctr[0]), float(armL_cut_ctr[1] + 0.008), float(armL_cut_ctr[2])],
        "ArmR":      [float(armR_cut_ctr[0]), float(armR_cut_ctr[1] + 0.008), float(armR_cut_ctr[2])],
        "LegL":      [float(ll_avg[0]), float(ll_max[1] - 0.01), float(ll_avg[2] * 0.35)],
        "LegR":      [float(lr_avg[0]), float(lr_max[1] - 0.01), float(lr_avg[2] * 0.35)],
        "TwinTailR": [float(tt_piv[0]), float(tt_piv[1]), float(tt_piv[2])],
    }

    def rh_to_lh(v):
        return [round(float(-v[0]), 5), round(float(v[1]), 5), round(float(v[2]), 5)]

    manifest = {
        "character": "Nori",
        "height_meters": round(float(total_top_y), 4),
        "pivots_obj_rh": {k: [round(x, 5) for x in v] for k, v in pivots.items()},
        "pivots_unity_lh": {k: rh_to_lh(v) for k, v in pivots.items()},
        "spring_tips_unity_lh": {
            "TwinTailR": rh_to_lh(tt_tip_rh),
        },
        "parts": {},
    }

    part_map = {
        "Torso": torso_clamped,
        "Hair": hair_xf,
        "HeadAcc": headacc_final,
        "ArmL": armL_polys,
        "ArmR": armR_polys,
        "LegL": legL_xf,
        "LegR": legR_xf,
        "TwinTailR": twintail_r_xf,
    }
    for pname, ppolys in part_map.items():
        nv, npoly, ntri = write_uv_part_obj(
            os.path.join(out_dir, f"Part_{pname}.obj"),
            ppolys,
            np.array(pivots[pname], dtype=np.float32),
        )
        manifest["parts"][pname] = {"file": f"Part_{pname}.obj", "verts": nv, "polys": npoly, "tris": ntri}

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

    print(f"PROCESSED_NORI_SOP_V32_OK -> {out_dir}")
    print(f"Palette: {os.path.getsize(pal_path)}B | Height: {manifest['height_meters']}m | Total tris: {sum(p['tris'] for p in manifest['parts'].values())}")
    for k, info in manifest["parts"].items():
        print(f"  {k:12s}: verts={info['verts']:4d}, tris={info['tris']:4d}, pivot_lh={manifest['pivots_unity_lh'][k]}")


if __name__ == "__main__":
    base = os.path.join(
        os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
        "UnityProject", "Assets", "_Project", "Art", "Models", "Characters", "Nori"
    )
    parser = argparse.ArgumentParser()
    parser.add_argument("--obj", default=os.path.join(base, "RawBaseline", "Mesh_Nori_RawTripo.obj"))
    parser.add_argument("--tex", default=os.path.join(base, "RawBaseline", "Tex_Nori_RawTripo.jpg"))
    parser.add_argument("--out", default=base)
    args = parser.parse_args()
    process_nori(args.obj, args.tex, args.out)
