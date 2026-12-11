#!/usr/bin/env python3
"""
Tripo Smart Mesh P2 -> Articulated UV-Preserving 16-Color Quantized Chibi Pipeline for KuonRei (久远澪 · SP Hidden).

SOP v3.1 Architecture:
  1. Preserves exact Tripo UVs on ornate painted surfaces (white sailor collar w/ dark brown border stripe,
     pastel coral-pink neckerchief bow, pleated white mini skirt w/ dark brown hem stripe, open taupe-brown
     knitted cardigan & ribbed oversized moe sleeves) inside a 1024x1024 FilterMode.Point 16-color quantized atlas.
  2. Oversized Moe Sleeves Exception (大袖子例外规范, aligned with Chu2uAlien):
       - Part_ArmL / Part_ArmR preserve full drooping oversized knitted moe sleeves with ribbed cuffs
         hiding hands, cleanly plane-sliced at ArmLPivot / ArmRPivot with tucked taupe shoulder dome caps.
       - All 5 dark brown XX/XXX criss-cross lacing islands (cid=6..10) ride on Part_ArmL (slightly thickened
         for crisp 53 px/m readability).
       - HandRSocket / HandLSocket placed cleanly at outer sleeve cuff openings.
  3. Shoeless Pure-White Over-the-Knee Sock Columns + Forward-Extruded Soft Sock Toes + Slender Bare Wire-Stick Thighs
     (--shoeless audit PASS!).
  4. Shared _Shared/Canonical_Head.obj + _Shared/Canonical_FacePlate.obj (Swatch 0 SkinIvory, spherical normals),
     creamy pale mint-green short bob hair (#E8F4DC / #f1f8e6 family) with forehead-hugging front bangs (zero brow shadow!),
     and crisp asymmetric HeadAcc (silver infinity clip on left, dark brown ribbon bow + dangling tails + silver bar clip on right).
"""

import argparse
import json
import os
from collections import defaultdict, deque
import numpy as np
from PIL import Image, ImageDraw
import mesh_slicer_common as msc

KUONREI_PALETTE = [
    ("SkinIvory",      (252, 226, 214)),  # 0  MANDATORY Skin (Canonical_Head Swatch 0 + neck + bare wire-stick thighs)
    ("HairMint",       (228, 240, 212)),  # 1  creamy pale mint-green (#E8F4DC / #f1f8e6 family) bob hair
    ("HairMintShade",  (196, 214, 174)),  # 2  soft pale sage underside/back hair depth
    ("SailorWhite",    (248, 248, 246)),  # 3  crisp off-white sailor collar, blouse, pleated mini skirt
    ("WhiteShade",     (224, 224, 228)),  # 4  cool soft white shadow
    ("SockWhite",      (246, 246, 248)),  # 5  pure white over-the-knee sock columns & forward-extruded sock toes
    ("SockShade",      (216, 218, 224)),  # 6  subtle shoeless sock sole underside shadow
    ("ScarfPink",      (244, 178, 184)),  # 7  soft pastel coral-pink sailor neckerchief bow
    ("ScarfPinkShade", (218, 144, 152)),  # 8  deeper coral-pink neckerchief fold
    ("CardiganTaupe",  (148, 134, 126)),  # 9  warm taupe-grey-brown knitted cardigan & oversized moe sleeves
    ("CardiganRib",    (118, 104,  96)),  # 10 darker ribbed cardigan cuffs, bottom hem & front placket
    ("TrimBrown",      ( 68,  50,  44)),  # 11 dark espresso-brown sailor stripe, skirt stripe, choker, XXX lacing, right hair bow
    ("TrimBrownDark",  ( 48,  34,  30)),  # 12 deep espresso dark accent
    ("ClipSilver",     (194, 198, 206)),  # 13 metallic silver infinity hairclip, bangs bar pin & choker buckle
    ("ClipSilverDark", (146, 152, 162)),  # 14 shaded silver accent
    ("ButtonBrown",    ( 92,  72,  62)),  # 15 cardigan front buttons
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


def build_quantized_palette_atlas(tex_pil, V, UV, faces, face_uvs, torso_fids, sleeve_fids, out_path):
    atlas = np.zeros((ATLAS_H, ATLAS_W, 3), dtype=np.uint8)
    atlas[:, 0:64, :] = KUONREI_PALETTE[0][1]
    for idx, (_, rgb) in enumerate(KUONREI_PALETTE):
        x0 = 64 + idx * 4
        atlas[:, x0:x0 + 4, :] = rgb

    src = np.array(tex_pil.resize((UV_RIGHT_W, ATLAS_H), Image.LANCZOS), dtype=np.float32)
    R, G, B = src[:, :, 0], src[:, :, 1], src[:, :, 2]
    lum = (R + G + B) / 3.0

    pal_rgb = np.array([rgb for _, rgb in KUONREI_PALETTE], dtype=np.uint8)
    q = np.empty((ATLAS_H, UV_RIGHT_W, 3), dtype=np.uint8)
    q[:, :] = pal_rgb[3]  # SailorWhite default

    # Strict bare-skin mask ONLY at front neck collar opening (Z > 0.02 -> NEVER bleeds onto white back sailor collar!)
    neck_fids = [
        fi for fi in torso_fids
        if float(V[faces[fi], 1].mean()) > 0.615
        and abs(float(V[faces[fi], 0].mean())) < 0.068
        and float(V[faces[fi], 2].mean()) > 0.020
    ]
    mask_neck_skin = make_uv_mask_from_fids(UV, face_uvs, neck_fids, dilate_iters=1)

    # Pink neckerchief region (front center chest)
    scarf_fids = [
        fi for fi in torso_fids
        if 0.45 <= float(V[faces[fi], 1].mean()) <= 0.64 and abs(float(V[faces[fi], 0].mean())) <= 0.11 and float(V[faces[fi], 2].mean()) > 0.05
    ]
    mask_scarf_zone = make_uv_mask_from_fids(UV, face_uvs, scarf_fids, dilate_iters=3)

    # Oversized sleeve UV mask (purely CardiganTaupe / CardiganRib / TrimBrown!)
    mask_sleeve = make_uv_mask_from_fids(UV, face_uvs, sleeve_fids, dilate_iters=3)

    # Strict cardigan UV mask (for smooth speckle-free CardiganTaupe vs SailorWhite!)
    tex_arr = np.array(tex_pil)
    cardigan_fids = []
    for fi in torso_fids:
        ctr = V[faces[fi]].mean(axis=0)
        fr, fg, fb = [float(x) for x in sample_face_rgb(fi, UV, face_uvs, tex_arr)]
        lum_f = (fr + fg + fb) / 3.0
        # Cardigan panels sit outside the central white blouse (|X| > 0.075) or on the back below sailor collar (Z < -0.02, Y < 0.54)
        is_cardigan_region = (
            (abs(ctr[0]) > 0.075 and 0.37 <= ctr[1] <= 0.62)
            or (ctr[2] < -0.02 and 0.37 <= ctr[1] <= 0.55)
        )
        if is_cardigan_region and lum_f < 196 and not ((fr - fg) > 18):
            cardigan_fids.append(fi)
    mask_cardigan = make_uv_mask_from_fids(UV, face_uvs, cardigan_fids, dilate_iters=2)

    # --- Torso & Cardigan quantized rules ---
    is_pink = mask_scarf_zone & ((R - G) > 22) & ((R - B) > 16) & (R > 165)
    is_pink_sh = mask_scarf_zone & (~is_pink) & ((R - G) > 16) & ((R - B) > 12) & (R > 130) & (lum < 175)
    is_dark_trim = (~is_pink) & (~is_pink_sh) & (lum < 92)
    is_rib = (~is_pink) & (~is_pink_sh) & (~is_dark_trim) & (lum < 128) & ((R - B) < 28)
    is_taupe = (~is_pink) & (~is_pink_sh) & (~is_dark_trim) & (~is_rib) & (
        ((lum < 186) & ((R - B) < 34)) | (mask_cardigan & (lum < 216))
    )
    is_neck_skin = mask_neck_skin & (~is_dark_trim) & ((R - B) >= 24) & (R > 185) & (G > 140)

    q[is_taupe]     = pal_rgb[9]   # CardiganTaupe
    q[is_rib]       = pal_rgb[10]  # CardiganRib
    q[is_dark_trim] = pal_rgb[11]  # TrimBrown (crisp sailor collar & skirt hem stripes!)
    q[is_pink_sh]   = pal_rgb[8]   # ScarfPinkShade
    q[is_pink]      = pal_rgb[7]   # ScarfPink
    q[is_neck_skin] = pal_rgb[0]   # SkinIvory

    # --- Sleeve UV island: strictly {CardiganTaupe (9), CardiganRib (10), TrimBrown (11)} ---
    sl_dark = mask_sleeve & (lum < 88)
    sl_rib  = mask_sleeve & (lum >= 88) & (lum < 126)
    sl_main = mask_sleeve & (lum >= 126)
    q[sl_main] = pal_rgb[9]
    q[sl_rib]  = pal_rgb[10]
    q[sl_dark] = pal_rgb[11]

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


def clip_uv_mesh_by_plane_with_caps(polys_uv, n_out, d_val, cap_swatch_idx=9, cap_tuck_depth=0.024):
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

    lines = ["# Chu2uDungeon KuonRei UV-Preserving 16-Color Quantized Part\n"]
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


def process_kuonrei(
    obj_path,
    tex_path,
    out_dir,
    total_height=1.182,
    body_scale_y=0.945,
    torso_y_shift=0.006,
    torso_scale_x=0.90,
    hair_scale_z=1.00,
    canonical_z_off=-0.036,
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

    # Center anatomical spine on X=0, Z=0 using the two symmetric wire-stick thighs (cid=4) & socks (cid=1, 2)
    thigh_pts = V[comps[4]]
    V[:, 0] -= float(thigh_pts[:, 0].mean())
    V[:, 2] -= float(thigh_pts[:, 2].mean())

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

    # --- Classify cid=0 into Hair / RawFace (DROP) / Torso+Sleeves ---
    c0_fids = comp_face_ids[0]
    y_neck_split = 0.655
    upper_fids = [fi for fi in c0_fids if float(V[faces[fi], 1].mean()) >= y_neck_split]
    lower_fids = [fi for fi in c0_fids if float(V[faces[fi], 1].mean()) < y_neck_split]

    is_raw_face = {}
    for fi in upper_fids:
        fa = faces[fi]
        fc = V[fa].mean(axis=0)
        fr, fg, fb = [int(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
        fn = np.cross(V[fa[1]] - V[fa[0]], V[fa[2]] - V[fa[0]])
        fn_l = float(np.linalg.norm(fn))
        fn_y = float(fn[1] / fn_l) if fn_l > 1e-8 else 0.0

        # Mint hair is distinctly green/pale (fg >= fr - 4 and fg > fb + 6)
        is_mint_hair = (fg >= fr - 4 and fg >= fb + 8 and fr >= 120)
        in_face_env = (abs(fc[0]) <= 0.215 and y_neck_split <= fc[1] <= 0.960 and -0.020 <= fc[2] <= 0.230)
        is_warm_skin = ((fr - fb) >= 14 and (fr - fg) >= 8 and fr >= 165)
        is_baked_eye = (
            fc[2] >= 0.115 and abs(fc[0]) <= 0.185 and 0.72 <= fc[1] <= 0.93 and
            (not is_mint_hair) and ((fr - fg) >= 10 or (fr < 135 and fg < 115))
        )
        is_sclera = (
            fc[2] >= 0.135 and abs(fc[0]) <= 0.175 and 0.74 <= fc[1] <= 0.90 and
            (not is_mint_hair) and fr > 205 and fg > 200 and fb > 195
        )
        is_chin_under = (
            abs(fc[0]) <= 0.175 and fc[1] <= 0.745 and fc[2] >= -0.020 and fn_y < -0.25 and (not is_mint_hair)
        )
        is_neck_stem = (abs(fc[0]) <= 0.095 and fc[1] <= 0.725 and -0.065 <= fc[2] <= 0.090 and (not is_mint_hair))

        is_raw_face[fi] = bool((not is_mint_hair) and ((in_face_env and (is_warm_skin or is_baked_eye or is_sclera or is_chin_under)) or is_neck_stem))

    for _ in range(2):
        upd = {}
        for fi in upper_fids:
            nbs = [nb for nb in face_adj[fi] if nb in is_raw_face]
            if len(nbs) >= 2:
                fcnt = sum(1 for nb in nbs if is_raw_face[nb])
                if is_raw_face[fi] and fcnt == 0:
                    upd[fi] = False
                elif (not is_raw_face[fi]) and fcnt >= max(2, len(nbs) - 1):
                    fc = V[faces[fi]].mean(axis=0)
                    if abs(fc[0]) <= 0.195 and fc[1] <= 0.915 and fc[2] <= 0.215:
                        upd[fi] = True
        is_raw_face.update(upd)

    part_polys = defaultdict(list)
    torso_uv_fids = []
    sleeve_uv_fids = []

    for fi in upper_fids:
        if is_raw_face[fi]:
            continue
        fa = faces[fi]
        pts = [V[vi].copy() for vi in fa]
        fc = np.mean(pts, axis=0)
        if fc[1] < 0.715 and abs(fc[0]) < 0.145:
            continue  # Trim stray neck-edge hair shard under chin
        fr, fg, fb = [float(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
        lum = (fr + fg + fb) / 3.0
        # Back/lower underside gets HairMintShade (2), front/crown stays bright creamy HairMint (1)
        is_under = (fc[2] < -0.04 and fc[1] < 0.80 and lum < 178) or (lum < 152 and fc[1] < 0.78)
        su = swatch_uv(2 if is_under else 1)
        part_polys["Hair"].append((pts, [su.copy() for _ in pts]))

    # Slice lower cid=0 into Torso vs Oversized Moe Sleeves (ArmL / ArmR)
    cid0_cuttable, cid0_torso_only = [], []
    for fi in lower_fids:
        fa = faces[fi]
        fuv = face_uvs[fi]
        pts = [V[vi].copy() for vi in fa]
        uvs = [remap_tripo_uv(UV[ti]) for ti in fuv]
        ctr = np.mean(pts, axis=0)
        # Keep pleated skirt & front torso center untouched; only cut shoulder/arm sleeve regions!
        if abs(ctr[0]) < 0.125 and ctr[1] < 0.56:
            cid0_torso_only.append((pts, uvs))
            torso_uv_fids.append(fi)
        elif ctr[1] < 0.38 and abs(ctr[0]) < 0.175:
            cid0_torso_only.append((pts, uvs))
            torso_uv_fids.append(fi)
        else:
            cid0_cuttable.append((pts, uvs))
            if abs(ctr[0]) >= 0.160:
                sleeve_uv_fids.append(fi)
            else:
                torso_uv_fids.append(fi)

    # Steep oblique shoulder cut planes separating KuonRei's oversized moe sleeves cleanly from cardigan torso!
    n_armL = np.array([0.978, 0.208, 0.0], dtype=np.float32)
    n_armR = np.array([-0.978, 0.208, 0.0], dtype=np.float32)
    d_arm = 0.262

    torso_tmp, armL_uv, armL_cut_ctr = clip_uv_mesh_by_plane_with_caps(cid0_cuttable, n_armL, d_arm, cap_swatch_idx=9, cap_tuck_depth=0.034)
    torso_uv, armR_uv, armR_cut_ctr = clip_uv_mesh_by_plane_with_caps(torso_tmp, n_armR, d_arm, cap_swatch_idx=9, cap_tuck_depth=0.034)
    part_polys["Torso"].extend(cid0_torso_only)
    part_polys["Torso"].extend(torso_uv)
    part_polys["ArmL"].extend(armL_uv)
    part_polys["ArmR"].extend(armR_uv)

    # Build 1024x1024 16-color quantized atlas PNG!
    pal_path = os.path.join(out_dir, "Tex_KuonRei_Palette.png")
    build_quantized_palette_atlas(tex_pil, V, UV, faces, face_uvs, torso_uv_fids, sleeve_uv_fids, pal_path)

    # --- Process remaining topological islands (cid=1..N-1) ---
    lacing_polys = []
    bow_polys = []
    for cid, info in island_info.items():
        if cid == 0:
            continue
        ymin, ymax, yc = info["ymin"], info["ymax"], info["yc"]
        xc, zc = info["xc"], info["zc"]
        r, g, b = [float(x) for x in info["rgb"]]
        fids = info["fids"]

        # 1. Pure-white over-the-knee shoeless sock columns (cid=1 Right, cid=2 Left)
        if cid in (1, 2):
            lkey = "LegL" if xc > 0 else "LegR"
            for fi in fids:
                pts = [V[vi].copy() for vi in faces[fi]]
                ctr = np.mean(pts, axis=0)
                su = swatch_uv(6 if ctr[1] < 0.015 else 5)
                part_polys[lkey].append((pts, [su.copy() for _ in pts]))
            continue

        # 2. Slender bare peach wire-stick upper thighs (cid=4, split X>0 -> LegL, X<0 -> LegR)
        if cid == 4:
            skin_uv = swatch_uv(0)
            for fi in fids:
                pts = [V[vi].copy() for vi in faces[fi]]
                ctr = np.mean(pts, axis=0)
                lkey = "LegL" if ctr[0] >= 0.0 else "LegR"
                part_polys[lkey].append((pts, [skin_uv.copy() for _ in pts]))
            continue

        # 3. DROP baked raw face eye/lash/brow fragments (cid=23, 24, 27, 28, 29, 30)
        if 0.78 <= ymin and ymax <= 0.945 and abs(xc) <= 0.195 and zc > 0.11:
            continue

        # 4. Silver infinity hairclip (cid=3, 25) & silver bangs bar clip (cid=22) -> HeadAcc
        if ymin >= 0.94 and ymax <= 1.03 and (r + g + b) / 3.0 > 155:
            su = swatch_uv(13)
            raw_clip = [([V[vi].copy() for vi in faces[fi]], [su.copy() for _ in faces[fi]]) for fi in fids]
            part_polys["HeadAcc"].extend(inflate_uv_polys(raw_clip, inflate_dist=0.004))
            continue

        # 5. Dark brown right-side hair ribbon bow & dangling tails (cid=11, 13, 14, 15, 16, 21) -> HeadAcc (thickened for 53 px/m!)
        if ymin >= 0.69 and xc < -0.20:
            su = swatch_uv(11)
            raw_bow = [([V[vi].copy() for vi in faces[fi]], [su.copy() for _ in faces[fi]]) for fi in fids]
            bow_polys.extend(inflate_uv_polys(raw_bow, inflate_dist=0.005))
            continue

        # 6. Dark brown neck choker (cid=5) & silver rectangular buckle (cid=12, 26) -> kept separate so we place it centered on the slender bare neck!
        if 0.65 <= ymin and ymax <= 0.73 and abs(xc) <= 0.06:
            lum = (r + g + b) / 3.0
            su = swatch_uv(13 if lum > 120 else 11)
            raw_choker = []
            for fi in fids:
                pts = [V[vi].copy() for vi in faces[fi]]
                raw_choker.append((pts, [su.copy() for _ in pts]))
            part_polys["Choker"].extend(inflate_uv_polys(raw_choker, inflate_dist=0.002))
            continue

        # 7. Left-sleeve dark brown XX + XXX criss-cross lacing (cid=6, 7, 8, 9, 10) -> ArmL (thickened!)
        if 0.35 <= ymin and ymax <= 0.64 and xc > 0.13:
            su = swatch_uv(11)
            raw_lace = [([V[vi].copy() for vi in faces[fi]], [su.copy() for _ in faces[fi]]) for fi in fids]
            lacing_polys.extend(inflate_uv_polys(raw_lace, inflate_dist=0.004))
            continue

        # 8. Cardigan front buttons (cid=17, 18, 19, 20) -> Torso
        if 0.39 <= ymin and ymax <= 0.58 and -0.12 <= xc <= -0.05 and zc > 0.07:
            su = swatch_uv(15)
            for fi in fids:
                pts = [V[vi].copy() for vi in faces[fi]]
                part_polys["Torso"].append((pts, [su.copy() for _ in pts]))
            continue

        print(f"  [WARN] Unmatched island cid={cid} nv={info['nverts']} xc={xc:+.3f} yc={yc:.3f} zc={zc:+.3f} rgb=({r:.0f},{g:.0f},{b:.0f})")

    part_polys["HeadAcc"].extend(bow_polys)
    part_polys["ArmL"].extend(lacing_polys)

    # =========================================================================
    # SOP v3.1 DOWNSTREAM OVERHEAD PROPORTION CALIBRATION
    #   - Balanced chibi neck (~5.8-6.3cm visible bare neck with buckled choker centered cleanly at Y=0.656m!)
    #   - Narrow sloped A-line shoulders (Kloa / Komatsu Midori silhouette: zero boxy width, zero shrug, zero giraffe!)
    # =========================================================================
    chin_y = 0.688
    head_pivot_y = chin_y

    def xform_torso_pt(p):
        # Smooth A-line upper-shoulder inward taper above waist (Y > 0.44): dainty narrow shoulders, cute flared hem!
        sh_t = float(np.clip((p[1] - 0.44) / 0.22, 0.0, 1.0))
        sx = torso_scale_x * (1.0 - 0.15 * sh_t)
        nx = p[0] * sx
        ny = p[1] * body_scale_y + torso_y_shift
        # Gently slope outer upper shoulders downward (-2.2cm at outer shoulder peak)
        if p[1] > 0.48 and abs(p[0]) > 0.07:
            out_t = float(np.clip((abs(p[0]) - 0.07) / 0.11, 0.0, 1.0))
            ny -= 0.022 * sh_t * out_t
        return np.array([nx, ny, p[2] * 0.94], dtype=np.float32)

    part_polys["Torso"] = [([xform_torso_pt(p) for p in pts], uvs) for pts, uvs in part_polys["Torso"]]

    # Place dark brown buckled choker snugly centered on the slender bare neck at Y ~ 0.656m (clear bare skin above & below!)
    if part_polys["Choker"]:
        chk_arr = np.array([p for pts, _ in part_polys["Choker"] for p in pts], dtype=np.float32)
        chk_cy = float(chk_arr[:, 1].mean())
        chk_cz = float(chk_arr[:, 2].mean())
        def xform_choker_pt(p):
            nx = p[0] * 0.78
            ny = 0.656 + (p[1] - chk_cy) * 0.78
            nz = (p[2] - chk_cz) * 0.78 + 0.008
            return np.array([nx, ny, nz], dtype=np.float32)
        part_polys["Torso"].extend([([xform_choker_pt(p) for p in pts], uvs) for pts, uvs in part_polys["Choker"]])

    # Clean dainty SkinIvory neck cylinder (r=0.030m) bridging sailor collar (0.59m) cleanly up into Canonical_Head base (0.728m)!
    part_polys["Torso"].extend(make_cylinder_uv_polys(0.0, 0.004, 0.590, 0.728, 0.031, 0.029, pal_idx=0, sides=10))

    # Transform ArmL & ArmR using the EXACT SAME continuous xform_torso_pt(p) -> 0.000mm watertight shoulder-sleeve seam!
    for akey in ("ArmL", "ArmR"):
        part_polys[akey] = [([xform_torso_pt(p) for p in pts], uvs) for pts, uvs in part_polys[akey]]

    armL_cut_ctr = xform_torso_pt(armL_cut_ctr)
    armR_cut_ctr = xform_torso_pt(armR_cut_ctr)

    # Scale legs gently to match leg_h ~ 0.355m and shoeless sock width ~ 0.128m
    for lkey in ("LegL", "LegR"):
        l_pts_arr = np.array([p for pts, _ in part_polys[lkey] for p in pts], dtype=np.float32)
        l_cx = float(l_pts_arr[:, 0].mean())
        l_ymax = float(l_pts_arr[:, 1].max())
        leg_sy = 0.352 / max(1e-5, l_ymax)
        def xform_leg_pt(p):
            ny = p[1] * leg_sy
            sx_loc = 1.06 if p[1] < 0.196 else 0.96
            nx = l_cx * 0.92 + (p[0] - l_cx) * sx_loc
            return np.array([nx, ny, p[2] * 1.02], dtype=np.float32)
        part_polys[lkey] = [([xform_leg_pt(p) for p in pts], uvs) for pts, uvs in part_polys[lkey]]

    # 2. Wrap Hair + HeadAcc around Canonical_Head (chin_y=0.695, hair_top_y=1.188, hair_w ~ 0.678)
    hair_pts_all = np.array([p for pts, _ in part_polys["Hair"] for p in pts], dtype=np.float32)
    raw_hair_top = float(hair_pts_all[:, 1].max())
    raw_hair_bot = float(hair_pts_all[:, 1].min())
    raw_hair_w = float(hair_pts_all[:, 0].max() - hair_pts_all[:, 0].min())

    target_hair_top = 1.188
    target_hair_w = 0.678
    hx_scale = target_hair_w / max(1e-5, raw_hair_w)
    hy_scale = (target_hair_top - 0.662) / max(1e-5, raw_hair_top - raw_hair_bot)
    hz_scale = hair_scale_z
    hair_z_shift = -0.012

    head_ctr = np.array([0.0, chin_y + 0.221, 0.008], dtype=np.float32)
    clear_radii = np.array([0.244, 0.244, 0.236], dtype=np.float32)

    def xform_head_pt(p, enforce_skull_wrap=False, tuck_front_bangs=False):
        nx = p[0] * hx_scale
        ny = 0.662 + (p[1] - raw_hair_bot) * hy_scale
        if p[2] > 0.05:
            nz = 0.05 * hz_scale + (p[2] - 0.05) * 1.02 + hair_z_shift
        else:
            nz = p[2] * hz_scale + hair_z_shift
            back_t = float(np.clip((0.05 - p[2]) / 0.18, 0.0, 1.0))
            nz -= 0.008 * back_t
        pt = np.array([nx, ny, nz], dtype=np.float32)
        if enforce_skull_wrap:
            in_face_window = (abs(pt[0]) < 0.120 and (chin_y - 0.01) <= pt[1] <= (chin_y + 0.195) and pt[2] > 0.160)
            if not in_face_window:
                d = pt - head_ctr
                norm_r = float(np.sqrt((d[0] / clear_radii[0]) ** 2 + (d[1] / clear_radii[1]) ** 2 + (d[2] / clear_radii[2]) ** 2))
                if 0.15 < norm_r < 1.0:
                    pt = head_ctr + d * (1.0 / norm_r)
        if tuck_front_bangs and pt[2] > 0.242 and abs(pt[0]) < 0.22 and pt[1] < 1.14:
            pt[2] = 0.242 + (pt[2] - 0.242) * 0.25
        return pt

    part_polys["Hair"] = [([xform_head_pt(p, enforce_skull_wrap=True, tuck_front_bangs=True) for p in pts], uvs) for pts, uvs in part_polys["Hair"]]
    part_polys["HeadAcc"] = [([xform_head_pt(p, enforce_skull_wrap=False, tuck_front_bangs=False) for p in pts], uvs) for pts, uvs in part_polys["HeadAcc"]]

    # 3. Compute exact anatomical pivots & sleeve cuff sockets
    def poly_bounds_uv(plist):
        arr = np.array([p for pts, _ in plist for p in pts], dtype=np.float32)
        return arr.min(axis=0), arr.max(axis=0), arr.mean(axis=0), arr

    t_min, t_max, _, _ = poly_bounds_uv(part_polys["Torso"])
    ll_min, ll_max, ll_avg, _ = poly_bounds_uv(part_polys["LegL"])
    lr_min, lr_max, lr_avg, _ = poly_bounds_uv(part_polys["LegR"])
    _, _, _, al_arr = poly_bounds_uv(part_polys["ArmL"])
    _, _, _, ar_arr = poly_bounds_uv(part_polys["ArmR"])

    # Sleeve cuff socket openings (lowest outer tips of the oversized moe sleeves)
    al_cuff_pts = al_arr[al_arr[:, 1] <= float(al_arr[:, 1].min()) + 0.055]
    ar_cuff_pts = ar_arr[ar_arr[:, 1] <= float(ar_arr[:, 1].min()) + 0.055]
    handL_world = al_cuff_pts.mean(axis=0) + np.array([0.025, -0.010, 0.025], dtype=np.float32)
    handR_world = ar_cuff_pts.mean(axis=0) + np.array([-0.025, -0.010, 0.025], dtype=np.float32)

    # Symmetric top-inner anatomical shoulder pivots (matching Chu2uAlien big-moe-sleeve spec so shoulders stay 100% locked during Idle/Walk swing!)
    al_top = al_arr[al_arr[:, 1] >= float(al_arr[:, 1].max()) - 0.065]
    ar_top = ar_arr[ar_arr[:, 1] >= float(ar_arr[:, 1].max()) - 0.065]
    arm_piv_y = 0.5 * (float(al_top[:, 1].mean()) + float(ar_top[:, 1].mean())) - 0.012
    p_armL = np.array([float(al_top[:, 0].min() + 0.014), arm_piv_y, float(al_top[:, 2].mean())], dtype=np.float32)
    p_armR = np.array([float(ar_top[:, 0].max() - 0.014), arm_piv_y, float(ar_top[:, 2].mean())], dtype=np.float32)

    pivots = {
        "Torso":     [0.0, float(t_min[1] + 0.04), 0.0],
        "Head":      [0.0, float(head_pivot_y), 0.0],
        "Hair":      [0.0, float(head_pivot_y), 0.0],
        "HeadAcc":   [0.0, float(head_pivot_y), 0.0],
        "FacePlate": [0.0, float(head_pivot_y), 0.0],
        "ArmL":      p_armL.tolist(),
        "ArmR":      p_armR.tolist(),
        "LegL":      [float(ll_avg[0]), float(ll_max[1] - 0.01), float(ll_avg[2] * 0.35)],
        "LegR":      [float(lr_avg[0]), float(lr_max[1] - 0.01), float(lr_avg[2] * 0.35)],
    }

    handL_local_rh = handL_world - p_armL
    handR_local_rh = handR_world - p_armR

    all_y_max = max(float(poly_bounds_uv(part_polys[k])[1][1]) for k in ("Hair", "HeadAcc"))
    manifest = {
        "character": "KuonRei",
        "height_meters": round(all_y_max, 4),
        "pivots_obj_rh": {k: [round(x, 5) for x in v] for k, v in pivots.items()},
        "pivots_unity_lh": {k: [round(-v[0], 5), round(v[1], 5), round(v[2], 5)] for k, v in pivots.items()},
        "sockets_local_unity_lh": {
            "HandL": [round(float(-handL_local_rh[0]), 5), round(float(handL_local_rh[1]), 5), round(float(handL_local_rh[2]), 5)],
            "HandR": [round(float(-handR_local_rh[0]), 5), round(float(handR_local_rh[1]), 5), round(float(handR_local_rh[2]), 5)],
        },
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

    print(f"PROCESSED_KUONREI_OK -> {out_dir}")
    print(f"Quantized Atlas PNG: {os.path.getsize(pal_path)} B | Total Height: {manifest['height_meters']} m")
    print(f"Total parts: {len(manifest['parts'])}, Total tris: {sum(p['tris'] for p in manifest['parts'].values())}")
    for k, info in manifest["parts"].items():
        print(f"  {k:12s}: verts={info['verts']:4d}, tris={info['tris']:4d}, pivot_unity={manifest['pivots_unity_lh'][k]}")


if __name__ == "__main__":
    base = os.path.join(
        os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
        "UnityProject", "Assets", "_Project", "Art", "Models", "Characters", "KuonRei"
    )
    parser = argparse.ArgumentParser()
    parser.add_argument("--obj", default=os.path.join(base, "RawBaseline", "Mesh_KuonRei_RawTripo.obj"))
    parser.add_argument("--tex", default=os.path.join(base, "RawBaseline", "Tex_KuonRei_RawTripo.jpg"))
    parser.add_argument("--out", default=base)
    parser.add_argument("--height", type=float, default=1.182)
    args = parser.parse_args()
    process_kuonrei(args.obj, args.tex, args.out, total_height=args.height)
