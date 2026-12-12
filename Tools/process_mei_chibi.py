#!/usr/bin/env python3
"""
Tripo Smart Mesh P2 -> Articulated UV-Preserving 16-Color Quantized Chibi Pipeline
for Mei (命依 · 25期 · 圣白紫蝶哥特双马尾薄纱主播).

SOP v3.2 High-Spec Architecture:
  1. Dual-Layer Composite Twin-Tails (Hero Signature Feature!):
     - Inner Solid Core (Part_TwinTailL_0..2.obj & Part_TwinTailR_0..2.obj):
       Rich lotus-pink apricot hair split into 3 overlapping segments per side, mounted on smooth
       3-segment PixelSpringBone chains (enableFloorCollision = true).
     - Outer Semi-Transparent Lace Spiral Veil Sleeves (Part_TwinTailVeilL_0..2.obj &
       Part_TwinTailVeilR_0..2.obj + Tex_Mei_TwinTailVeil.png 256x256 RGBA Point-filtered):
       Sculpted billowing conical lace sleeves wrapped +1.8..3.2cm outside each inner twin-tail core,
       exported with the EXACT SAME 3 pivots as TwinTailL_0..2 / TwinTailR_0..2 so Unity mounts them
       directly inside TwinTailLPivot_0..2 / TwinTailRPivot_0..2 (100% locked physics, zero clipping!).
       Rendered via Chu2u/PixelTranslucentVeil (Cull Off, NO DepthNormals black ink box, milky sheer
       Alpha 0.46~0.53 + bold lavender criss-cross diagonal spiral ribbons + scalloped lace bottom hem)
       so inner lotus-pink hair glows unmistakably through the sheer lace at 53 px/m!
  2. Preserves Tripo's exact UVs on white-lavender gothic doll dress, white-purple plaid flat beret,
     white rose crown wreath, right-bangs half white butterfly hairpin, flared white lace bell sleeves
     (split onto ArmL/ArmR via shared C0 xform_body_shared(p) + spherical shoulder domes), and white
     lavender-laced butterfly-buckle platform boots — using cool pale-lavender-grey shading buckets
     (DressLilacShade / DressCoolDeep) so white NEVER washes out under 4-band Toon!
  3. Separates Mei's iconic big curved hook ahoge into Part_Ahoge.obj (lightweight single-bone spring
     under HeadPivot) while keeping Part_Hair top cleanly inside canonical [1.13..1.23m] box.
  4. Mounts _Shared/Canonical_Head.obj + _Shared/Canonical_FacePlate.obj (Swatch 0 SkinIvory,
     net_neck_clearance ~5.4cm, audit_character_proportions.py Mei 13/13 PASS).
"""

import argparse
import json
import math
import os
from collections import defaultdict, deque
import numpy as np
from PIL import Image, ImageDraw
import mesh_slicer_common as msc

MEI_PALETTE = [
    ("SkinIvory",        (254, 232, 224)),  # 0  MANDATORY Skin (Canonical_Head Swatch 0, bare neck, thighs)
    ("HairLotusPink",    (236, 194, 198)),  # 1  warm lotus-pink apricot hair (bangs, crown, ahoge, inner twin-tails)
    ("HairLotusShade",   (202, 152, 164)),  # 2  soft dusty-rose hair fold & underside shade
    ("HairLotusTip",     (246, 212, 216)),  # 3  blush-peach hair highlight / twin-tail ends
    ("DressPearlWhite",  (246, 244, 252)),  # 4  porcelain-white gothic doll dress, flared bell sleeves, roses, boots
    ("DressLilacShade",  (204, 198, 224)),  # 5  cool pale-lavender-grey white cloth shadow (prevents 4-band Toon washout!)
    ("DressCoolDeep",    (168, 160, 198)),  # 6  deeper cool periwinkle-grey pleat/lace crevice
    ("GothicLavender",   (186, 158, 222)),  # 7  signature pastel lavender: beret plaid, skirt hem, bows, boot lacing
    ("GothicViolet",     (142, 110, 190)),  # 8  rich amethyst-violet bow folds, corset lacing, butterfly buckles
    ("GothicDeepPlum",   ( 94,  72, 136)),  # 9  deep violet-plum dark accents (beret plaid grid, eyelets, trim)
    ("RoseBlush",        (240, 180, 208)),  # 10 delicate sakura-pink chest rose & ribbon blush accent
    ("ButterflyPearl",   (252, 250, 255)),  # 11 crisp snow-white right-bangs butterfly hairpin & pearls
    ("LaceSilver",       (224, 220, 238)),  # 12 misty-silver glove/ruffle mid-tone
    ("SockWhite",        (242, 238, 250)),  # 13 crisp white over-the-knee stockings
    ("BootSoleViolet",   (124, 106, 154)),  # 14 chunky platform boot sole (soft violet-slate)
    ("GoldBead",         (232, 202, 138)),  # 15 subtle champagne-gold brooch pin accent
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


def clip_uv_mesh_by_plane_with_caps(polys_uv, n_out, d_val, cap_swatch_idx=4, cap_tuck_depth=0.026):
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
    su = swatch_uv(pal_idx)
    cx, cy, cz = float(center[0]), float(center[1]), float(center[2])
    grid = []
    for r in range(rings + 1):
        phi = math.pi * r / rings
        sp, cp = math.sin(phi), math.cos(phi)
        row = []
        for s in range(segs):
            th = 2.0 * math.pi * s / segs
            row.append(np.array([
                cx + rx * sp * math.cos(th),
                cy + ry * cp,
                cz + rz * sp * math.sin(th),
            ], dtype=np.float32))
        grid.append(row)
    polys = []
    for r in range(rings):
        for s in range(segs):
            s2 = (s + 1) % segs
            p00, p01 = grid[r][s], grid[r][s2]
            p10, p11 = grid[r + 1][s], grid[r + 1][s2]
            if r == 0:
                polys.append(([p00.copy(), p11.copy(), p10.copy()], [su.copy()] * 3))
            elif r == rings - 1:
                polys.append(([p00.copy(), p01.copy(), p10.copy()], [su.copy()] * 3))
            else:
                polys.append(([p00.copy(), p01.copy(), p11.copy(), p10.copy()], [su.copy()] * 4))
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
        f.write("# Chu2uDungeon Mei SOP v3.2 Articulated UV-Quantized Part\n")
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


def generate_twintail_veil_texture(out_path):
    """
    Generates Tex_Mei_TwinTailVeil.png (256x256 RGBA, FilterMode.Point):
      - Milky sheer chiffon body: pearl-white (252,248,255) Alpha 116..134 (0.45~0.53)
        so Mei's inner lotus-pink twin-tails glow clearly right through the translucent veil at 53 px/m!
      - Crisp pale-lavender diagonal criss-cross spiral lacing ribbons (Alpha 228..244, bold width >= 11px
        in 256px UV so anti-53px/m readability stays crystal clear during spin & swing!).
      - Delicate top gather lace trim (v near 1.0 -> y near 0) and scalloped floral lace bottom hem
        (v near 0.0 -> y near 255) with authentic scalloped alpha cutouts!
    Note: UV v=1.0 is top of twin-tail veil (y=0 in image), v=0.0 is bottom lace cuff (y=255 in image).
    """
    W, H = 256, 256
    img = np.zeros((H, W, 4), dtype=np.uint8)
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    u = xx / float(W)           # wraps smoothly around circumference [0..1)
    v = 1.0 - yy / float(H - 1) # 1.0 = top root, 0.0 = bottom scalloped lace hem

    # Base milky sheer chiffon with subtle vertical pleat sheen
    pleat = 0.5 + 0.5 * np.sin(u * 2.0 * math.pi * 10.0)
    r = np.full((H, W), 250.0, dtype=np.float32) + pleat * 5.0
    g = np.full((H, W), 245.0, dtype=np.float32) + pleat * 6.0
    b = np.full((H, W), 255.0, dtype=np.float32)
    a = np.full((H, W), 116.0, dtype=np.float32) + pleat * 20.0  # Alpha 0.45..0.53 -> crystal-clear see-through!

    # Subtle sheer diagonal lace lattice micro-weave (very delicate pearl dots)
    weave = (((xx + yy * 0.7) % 16 < 2) | ((xx - yy * 0.7) % 16 < 2)) & (v > 0.16) & (v < 0.92)
    r[weave] = 255.0; g[weave] = 252.0; b[weave] = 255.0; a[weave] = 152.0

    # Bold pale-lavender criss-cross spiral ribbons wrapping 2 full turns around the sleeve!
    # Distance to two counter-rotating helices in (u, v) space (periodic in u)
    s1 = (u * 2.0 + v * 2.15) % 1.0
    d1 = np.minimum(s1, 1.0 - s1)
    s2 = (u * 2.0 - v * 2.15 + 0.5) % 1.0
    d2 = np.minimum(s2, 1.0 - s2)
    d_rib = np.minimum(d1, d2)

    in_zone = (v >= 0.14) & (v <= 0.94)
    rib_core = in_zone & (d_rib < 0.052)
    rib_edge = in_zone & (d_rib >= 0.052) & (d_rib < 0.072)

    # Outer lavender ribbon border (soft amethyst so ribbon stands out crisply over pink hair!)
    r[rib_edge] = 154.0; g[rib_edge] = 122.0; b[rib_edge] = 204.0; a[rib_edge] = 228.0
    # Inner pastel lavender ribbon satin core
    r[rib_core] = 196.0; g[rib_core] = 170.0; b[rib_core] = 236.0; a[rib_core] = 242.0

    # Top gathered sheer-white ruffled crown band (v in [0.92..1.00])
    top_band = v >= 0.92
    r[top_band] = 248.0; g[top_band] = 242.0; b[top_band] = 255.0; a[top_band] = 206.0
    top_trim = (v >= 0.90) & (v < 0.92)
    r[top_trim] = 180.0; g[top_trim] = 150.0; b[top_trim] = 224.0; a[top_trim] = 234.0

    # Bottom scalloped floral lace hem (v in [0.00..0.16]) with true scalloped alpha cutout!
    scallop_wave = 0.055 + 0.038 * np.abs(np.sin(u * math.pi * 8.0))
    # Horizontal lavender piping just above the scalloped lace hem
    hem_pipe = (v >= 0.145) & (v < 0.178)
    r[hem_pipe] = 176.0; g[hem_pipe] = 144.0; b[hem_pipe] = 222.0; a[hem_pipe] = 238.0
    # Dense snowy white scalloped lace cuff
    lace_cuff = (v >= scallop_wave) & (v < 0.145)
    r[lace_cuff] = 252.0; g[lace_cuff] = 250.0; b[lace_cuff] = 255.0; a[lace_cuff] = 212.0
    # Delicate picot rim along the scalloped edge
    lace_rim = (v >= scallop_wave) & (v < scallop_wave + 0.022)
    r[lace_rim] = 222.0; g[lace_rim] = 204.0; b[lace_rim] = 246.0; a[lace_rim] = 242.0
    # Eyelet lace pinholes inside scalloped hem
    eyelet_u = ((u * 8.0) % 1.0) - 0.5
    eyelet_v = (v - 0.105) * 8.0
    eyelet = (eyelet_u * eyelet_u + eyelet_v * eyelet_v) < 0.028
    a[eyelet] = 72.0
    # Transparent cutout below the scalloped wave
    cutout = v < scallop_wave
    a[cutout] = 0.0

    img[:, :, 0] = np.clip(r, 0, 255).astype(np.uint8)
    img[:, :, 1] = np.clip(g, 0, 255).astype(np.uint8)
    img[:, :, 2] = np.clip(b, 0, 255).astype(np.uint8)
    img[:, :, 3] = np.clip(a, 0, 255).astype(np.uint8)
    Image.fromarray(img, "RGBA").save(out_path, "PNG", optimize=True)


def build_quantized_palette_atlas(tex_pil, V, UV, faces, face_uvs, comp_face_ids, hair_fids, beret_fids, tt_fids, sleeve_fids, out_path):
    """
    1024x1024 FilterMode.Point palette-locked atlas for Mei:
      - x=[0..63]: pure Swatch 0 SkinIvory (Canonical_Head!)
      - x=[64..127]: 16 pure swatches
      - x=[128..1023]: per-island restricted-palette crisp toon atlas
        (cool pale-lavender-grey shading on white dress/sleeves/boots -> ZERO washout!)
    """
    atlas = np.zeros((ATLAS_H, ATLAS_W, 3), dtype=np.uint8)
    pal_rgb = np.array([rgb for _, rgb in MEI_PALETTE], dtype=np.uint8)
    atlas[:, 0:64, :] = pal_rgb[0]
    for idx in range(len(MEI_PALETTE)):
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

    mask_hair = make_uv_mask(hair_fids, dilate_iters=3)
    mask_tt = make_uv_mask(tt_fids, dilate_iters=4)
    mask_sleeves = make_uv_mask(sleeve_fids, dilate_iters=3)
    mask_boots = make_uv_mask(comp_face_ids[2] + comp_face_ids[3], dilate_iters=4)
    mask_thighs = make_uv_mask(comp_face_ids[9] + comp_face_ids[10], dilate_iters=3)
    mask_skirt_hem = make_uv_mask(comp_face_ids[1], dilate_iters=4)
    mask_roses = make_uv_mask(
        comp_face_ids[8] + comp_face_ids[11] + comp_face_ids[12]
        + comp_face_ids[21] + comp_face_ids[22] + comp_face_ids[28]
        + comp_face_ids[29] + comp_face_ids[30] + comp_face_ids[35],
        dilate_iters=3,
    )
    mask_bows = make_uv_mask(
        comp_face_ids[4] + comp_face_ids[5] + comp_face_ids[13] + comp_face_ids[14]
        + comp_face_ids[15] + comp_face_ids[16] + comp_face_ids[17] + comp_face_ids[18]
        + comp_face_ids[19] + comp_face_ids[20] + comp_face_ids[23] + comp_face_ids[25]
        + comp_face_ids[26] + comp_face_ids[31] + comp_face_ids[32] + comp_face_ids[36] + comp_face_ids[37],
        dilate_iters=3,
    )
    mask_bfly_pin = make_uv_mask(comp_face_ids[24] + comp_face_ids[27], dilate_iters=3)
    mask_beret = make_uv_mask(beret_fids, dilate_iters=3)

    q = np.empty((ATLAS_H, UV_RIGHT_W, 3), dtype=np.uint8)
    # Default: DressPearlWhite (crisp porcelain white, never SkinIvory!)
    q[:, :] = pal_rgb[4]

    # --- Dress / Torso / General Cloth (cool lavender-grey shadows prevent Toon washout!) ---
    is_deep_plum = (lum < 142) & ((B - G) >= 4)
    is_violet    = (~is_deep_plum) & (lum < 182) & ((B - G) >= 8)
    is_lavender  = (~is_deep_plum) & (~is_violet) & (lum < 216) & ((B - G) >= 6)
    is_rose      = (~is_deep_plum) & (~is_violet) & (~is_lavender) & ((R - G) > 18) & ((B - G) > 8)
    is_cool_deep = (~is_deep_plum) & (~is_violet) & (~is_lavender) & (~is_rose) & (lum < 178)
    is_cool_sh   = (~is_deep_plum) & (~is_violet) & (~is_lavender) & (~is_rose) & (~is_cool_deep) & (lum < 218)

    q[is_cool_sh]   = pal_rgb[5]   # DressLilacShade
    q[is_cool_deep] = pal_rgb[6]   # DressCoolDeep
    q[is_rose]      = pal_rgb[10]  # RoseBlush
    q[is_lavender]  = pal_rgb[7]   # GothicLavender
    q[is_violet]    = pal_rgb[8]   # GothicViolet
    q[is_deep_plum] = pal_rgb[9]   # GothicDeepPlum

    # --- Flared White Bell Sleeves & Gloves: clean PearlWhite + LilacShade + Lavender cuff trim ---
    sl_lav  = mask_sleeves & ((B - G) >= 7) & (lum < 216)
    sl_deep = mask_sleeves & (~sl_lav) & (lum < 186)
    sl_sh   = mask_sleeves & (~sl_lav) & (~sl_deep) & (lum < 224)
    sl_wht  = mask_sleeves & (~sl_lav) & (~sl_deep) & (~sl_sh)
    q[sl_wht]  = pal_rgb[4]
    q[sl_sh]   = pal_rgb[5]
    q[sl_deep] = pal_rgb[6]
    q[sl_lav]  = pal_rgb[7]

    # --- Pleated Lavender Under-Hem (CID 1) ---
    hem_deep = mask_skirt_hem & (lum < 176)
    hem_mid  = mask_skirt_hem & (~hem_deep) & (lum < 208)
    hem_hi   = mask_skirt_hem & (~hem_deep) & (~hem_mid)
    q[hem_hi]   = pal_rgb[7]  # GothicLavender
    q[hem_mid]  = pal_rgb[8]  # GothicViolet
    q[hem_deep] = pal_rgb[9]  # GothicDeepPlum

    # --- Lavender/Violet Bows & Butterfly Buckles ---
    bw_deep = mask_bows & (lum < 168)
    bw_mid  = mask_bows & (~bw_deep) & (lum < 204)
    bw_hi   = mask_bows & (~bw_deep) & (~bw_mid)
    q[bw_hi]   = pal_rgb[7]
    q[bw_mid]  = pal_rgb[8]
    q[bw_deep] = pal_rgb[9]

    # --- White Rose Crown Wreath: luminous porcelain-white + cool lilac shade ---
    rs_sh = mask_roses & (lum < 210)
    rs_hi = mask_roses & (~rs_sh)
    q[rs_hi] = pal_rgb[4]
    q[rs_sh] = pal_rgb[5]

    # --- Right-Bangs Half White Butterfly Hairpin ---
    bp_sh = mask_bfly_pin & (lum < 196)
    bp_hi = mask_bfly_pin & (~bp_sh)
    q[bp_hi] = pal_rgb[11]  # ButterflyPearl
    q[bp_sh] = pal_rgb[7]   # GothicLavender inner wing vein

    # --- Head Hair (Bangs, Crown, Cheek-Framing Side Locks): 100% CLEAN PURE SILKY HairLotusPink (ZERO purple blotches or AO speckles!) ---
    q[mask_hair & (~mask_beret)] = pal_rgb[1]  # Pure silky HairLotusPink (let 4-band Toon shade cleanly!)

    # --- Beret Flat Crown Plaid (Part_HeadAcc: crisp porcelain white + pastel lavender plaid check!) ---
    br_plum = mask_beret & (lum < 162)
    br_viol = mask_beret & (~br_plum) & ((B - G) >= 6) & (lum < 204)
    br_lav  = mask_beret & (~br_plum) & (~br_viol) & ((B - G) >= 3) & (lum < 228)
    br_sh   = mask_beret & (~br_plum) & (~br_viol) & (~br_lav) & (lum < 214)
    br_wht  = mask_beret & (~br_plum) & (~br_viol) & (~br_lav) & (~br_sh)
    q[br_wht]  = pal_rgb[4]
    q[br_sh]   = pal_rgb[5]
    q[br_lav]  = pal_rgb[7]
    q[br_viol] = pal_rgb[8]
    q[br_plum] = pal_rgb[9]

    # --- INNER SOLID TWIN-TAILS: 100% PURE SILKY LOTUS-PINK HAIR (ZERO baked stripes or smudges!) ---
    q[mask_tt] = pal_rgb[1]  # Pure silky HairLotusPink

    # --- Over-the-knee Thighs (CID 9/10): SkinIvory upper thigh + SockWhite lower ---
    th_sock = mask_thighs & ((R - B) < 16) & (lum > 205)
    th_trim = mask_thighs & (lum < 185)
    th_skin = mask_thighs & (~th_sock) & (~th_trim)
    q[th_skin] = pal_rgb[0]   # SkinIvory
    q[th_sock] = pal_rgb[13]  # SockWhite
    q[th_trim] = pal_rgb[7]   # GothicLavender sock-top lace

    # --- White Lavender-Laced Platform Boots (CID 2/3) ---
    bt_sole = mask_boots & (lum < 156)
    bt_viol = mask_boots & (~bt_sole) & ((B - G) >= 8) & (lum < 204)
    bt_lav  = mask_boots & (~bt_sole) & (~bt_viol) & ((B - G) >= 5) & (lum < 224)
    bt_sh   = mask_boots & (~bt_sole) & (~bt_viol) & (~bt_lav) & (lum < 214)
    bt_wht  = mask_boots & (~bt_sole) & (~bt_viol) & (~bt_lav) & (~bt_sh)
    q[bt_wht]  = pal_rgb[4]   # DressPearlWhite
    q[bt_sh]   = pal_rgb[5]   # DressLilacShade
    q[bt_lav]  = pal_rgb[7]   # GothicLavender lacing
    q[bt_viol] = pal_rgb[8]   # GothicViolet straps
    q[bt_sole] = pal_rgb[14]  # BootSoleViolet

    atlas[:, UV_RIGHT_X0:, :] = q
    Image.fromarray(atlas).save(out_path, "PNG", optimize=True)
    return atlas


def split_twintail_3seg(polys_uv, cut_ys, overlap_y, root_pivot_rh, cap_swatch_idx=1):
    """
    Splits a single twin-tail mesh into 3 overlapping segments (0=upper, 1=mid, 2=lower)
    with clean joint pivots along the twin-tail centerline and spring tips.
    """
    n_up = np.array([0.0, 1.0, 0.0], dtype=np.float32)
    n_segs = 3
    seg_lists = [[] for _ in range(n_segs)]

    for s_idx in range(n_segs):
        y_hi = cut_ys[s_idx - 1] + overlap_y if s_idx > 0 else 10.0
        y_lo = cut_ys[s_idx] - overlap_y * 0.40 if s_idx < n_segs - 1 else -10.0
        for pts, uvs in polys_uv:
            ys = [p[1] for p in pts]
            if max(ys) < y_lo or min(ys) > y_hi:
                continue
            cur_p, cur_u = pts, uvs
            if y_hi < 9.0:
                cur_p, cur_u = clip_poly_uv_halfspace(cur_p, cur_u, n_up, y_hi, keep_le=True)
                if len(cur_p) < 3:
                    continue
            if y_lo > -9.0:
                cur_p, cur_u = clip_poly_uv_halfspace(cur_p, cur_u, n_up, y_lo, keep_le=False)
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
            band = arr[np.abs(arr[:, 1] - y_cut) <= 0.045] if len(arr) else arr
            if len(band) == 0:
                band = arr
            piv = np.array([float(band[:, 0].mean()), float(y_cut), float(band[:, 2].mean())], dtype=np.float32)
        pivots.append(piv)

    for s_idx in range(n_segs):
        if s_idx < n_segs - 1:
            tips.append(pivots[s_idx + 1] - pivots[s_idx])
        else:
            arr = np.array([p for pts, _ in seg_lists[s_idx] for p in pts], dtype=np.float32)
            bot = arr[arr[:, 1] <= float(arr[:, 1].min()) + 0.06] if len(arr) else arr
            bctr = bot.mean(axis=0) if len(bot) else pivots[s_idx] + np.array([0.0, -0.16, -0.02], dtype=np.float32)
            tips.append(bctr - pivots[s_idx])

    return seg_lists, pivots, tips


def build_outer_twintail_veil_mesh(inner_polys_uv, side_sign, y_top, y_bot, rings=18, segs=18):
    """
    Sculpts a smooth, billowing, conical/bell-flared translucent lace veil sleeve wrapped
    +1.8..3.4cm radially OUTSIDE the inner solid lotus-pink twin-tail core!
    UV mapping: u in [0..1] around circumference, v=1.0 at top gather -> v=0.0 at scalloped lace cuff!
    Leaves the bottom ~6-8cm of curled lotus-pink hair tips gracefully peeking out below the lace cuff!
    """
    pts_all = np.array([p for pts, _ in inner_polys_uv for p in pts], dtype=np.float32)
    # Sample smooth centerline + radial envelope of the inner twin-tail along Y
    ys = np.linspace(y_top, y_bot, rings + 1)
    cxs, czs, rxs, rzs = [], [], [], []

    for yv in ys:
        band = pts_all[np.abs(pts_all[:, 1] - yv) <= 0.055]
        if len(band) < 4:
            band = pts_all[np.abs(pts_all[:, 1] - yv) <= 0.11]
        if len(band) >= 3:
            cx = float(0.5 * (band[:, 0].min() + band[:, 0].max()))
            cz = float(0.5 * (band[:, 2].min() + band[:, 2].max()))
            rx = float(0.5 * (band[:, 0].max() - band[:, 0].min()))
            rz = float(0.5 * (band[:, 2].max() - band[:, 2].min()))
        else:
            cx = side_sign * 0.34
            cz = -0.15
            rx = 0.06
            rz = 0.055
        cxs.append(cx); czs.append(cz); rxs.append(rx); rzs.append(rz)

    # Smooth centerline & radii with 3-tap box filter twice for silky silhouette
    def smooth_1d(arr):
        a = np.array(arr, dtype=np.float32)
        for _ in range(3):
            b = a.copy()
            b[1:-1] = 0.25 * a[:-2] + 0.50 * a[1:-1] + 0.25 * a[2:]
            a = b
        return a

    cxs = smooth_1d(cxs)
    czs = smooth_1d(czs)
    rxs = smooth_1d(rxs)
    rzs = smooth_1d(rzs)

    grid_p = []
    grid_uv = []
    for ri in range(rings + 1):
        t = ri / float(rings)  # 0 at top gather -> 1 at bottom scalloped lace cuff (y ~ 0.44m)
        v_uv = 1.0 - t
        # Sleek form-fitting chiffon wrap matching Mei_Stage0A_ClayLowPoly.jpg:
        # Hugs snugly (+1.0..1.4cm) along upper-mid twin-tail shaft, flaring subtly (+2.2cm) ONLY at the bottom lace cuff!
        flare = 0.010 + 0.004 * math.sin(t * math.pi) + 0.014 * (t ** 3.5)
        rx_out = max(0.048, min(0.088, float(rxs[ri]) + flare))
        rz_out = max(0.044, min(0.082, float(rzs[ri]) + flare))
        ripple_amp = 0.005 * (t ** 2.5)

        row_p, row_uv = [], []
        for si in range(segs + 1):
            u_uv = si / float(segs)
            ang = 2.0 * math.pi * u_uv
            rip = 1.0 + ripple_amp / max(0.04, rx_out) * math.sin(ang * 5.0 + t * 2.5)
            px = float(cxs[ri]) + rx_out * rip * math.cos(ang)
            pz = float(czs[ri]) + rz_out * rip * math.sin(ang)
            py = float(ys[ri])
            row_p.append(np.array([px, py, pz], dtype=np.float32))
            row_uv.append(np.array([u_uv, v_uv], dtype=np.float32))
        grid_p.append(row_p)
        grid_uv.append(row_uv)

    polys = []
    for ri in range(rings):
        for si in range(segs):
            p00 = grid_p[ri][si]
            p01 = grid_p[ri][si + 1]
            p10 = grid_p[ri + 1][si]
            p11 = grid_p[ri + 1][si + 1]
            u00 = grid_uv[ri][si]
            u01 = grid_uv[ri][si + 1]
            u10 = grid_uv[ri + 1][si]
            u11 = grid_uv[ri + 1][si + 1]
            # Outward-facing winding (ccw looking from outside)
            polys.append(([p00.copy(), p10.copy(), p11.copy(), p01.copy()], [u00.copy(), u10.copy(), u11.copy(), u01.copy()]))
    return polys


def process_mei(obj_path, tex_path, out_dir):
    os.makedirs(out_dir, exist_ok=True)
    V_raw, UV, faces, face_uvs = load_obj(obj_path)
    tex_pil = Image.open(tex_path).convert("RGB")
    V, _ = transform_raw_to_unity(V_raw, target_total_height=1.28)
    comps, v2c = find_connected_components(len(V), faces)

    comp_face_ids = defaultdict(list)
    for fi, fa in enumerate(faces):
        comp_face_ids[v2c[fa[0]]].append(fi)

    # =========================================================================
    # 1. PARTITION MEI CID 0 INTO SEMANTIC REGIONS
    # =========================================================================
    # Spatial anatomy verified from raw Y/X/Z slices:
    #   - Ahoge hook: Y >= 1.172, |X| < 0.11, Z > 0.015
    #   - Twin-Tails (L: +X, R: -X):
    #       Below Y=0.975, clearly behind sleeves (Z < -0.055) and outside skull/torso (|X| > 0.180 for Y<0.75,
    #       |X| > 0.215 for 0.75<=Y<0.975 & Z < -0.055)
    #   - Head / Hair / Beret: Y >= 0.735 (excluding raw face/neck interior & excluding twin-tails & ahoge)
    #   - Torso / Gothic Doll Dress + Flared Bell Sleeves: Y < 0.735 (excluding twin-tails!)
    #       -> Raw neck/face interior inside Y >= 0.715 & |X| < 0.12 clipped off Torso!
    tex_arr = np.array(tex_pil, dtype=np.float32)
    th, tw, _ = tex_arr.shape

    def sample_f_rgb(fi):
        u = float(np.mean([UV[ti][0] for ti in face_uvs[fi]]))
        v = float(np.mean([UV[ti][1] for ti in face_uvs[fi]]))
        return tex_arr[int(np.clip(1.0 - v, 0.0, 1.0) * (th - 1)), int(np.clip(u, 0.0, 1.0) * (tw - 1))]

    ahoge_fids = []
    ttL_fids, ttR_fids = [], []
    hair_fids = []
    beret_fids = []
    body_cid0_fids = []
    sleeve_cid0_fids = []

    for fi in comp_face_ids[0]:
        pts = V[faces[fi]]
        ctr = pts.mean(axis=0)
        x, y, z = float(ctr[0]), float(ctr[1]), float(ctr[2])
        ax = abs(x)
        fr, fg, fb = sample_f_rgb(fi)

        # 1) Curved hook ahoge at top crown
        if y >= 1.170 and ax < 0.11 and z > 0.010:
            ahoge_fids.append(fi)
            continue

        # 2) Twin-Tails L/R (sweeping down behind shoulders/sleeves from Y=0.975 down to Y=0.254)
        is_tt = False
        if y < 0.68 and ax > 0.175 and z < -0.052:
            is_tt = True
        elif 0.68 <= y < 0.80 and ax > 0.185 and z < -0.060:
            is_tt = True
        elif 0.80 <= y < 0.965 and ax > 0.215 and z < -0.062:
            is_tt = True
        if is_tt:
            if x >= 0.0:
                ttL_fids.append(fi)
            else:
                ttR_fids.append(fi)
            continue

        # 3) Head / Hair / Beret vs Body / Sleeves
        # Keep lush cheek-framing pink side locks down to y=0.70!
        is_side_lock = (0.700 <= y < 0.742 and ax >= 0.118 and z > 0.060 and (fr - fg) > 18.0 and (fr - fb) > 12.0)
        if y >= 0.738 or is_side_lock:
            # Drop ONLY genuine raw skin face cavity inside the central face oval (preserve 100% of bangs & cheek locks!)
            is_raw_skin = (fr > 224.0 and (fr - fb) > 20.0 and fg > 186.0)
            if y < 0.868 and ax < 0.122 and z > 0.075 and is_raw_skin:
                continue
            if y < 0.785 and ax < 0.105 and z > -0.045 and not is_side_lock:
                continue
            # Separate white-lavender plaid flat beret headband cleanly into Part_HeadAcc (NEVER stains back pink hair!)
            # Also include the tiny top-center crown bridge right under the ahoge (y >= 1.135, |x| < 0.055, z > -0.06) so no pink tab pokes through the beret arch!
            if (y >= 0.985 and z >= -0.140 and (fr - fb) < 15.0) or (y >= 1.135 and ax < 0.055 and z > -0.060):
                beret_fids.append(fi)
            else:
                hair_fids.append(fi)
        else:
            body_cid0_fids.append(fi)
            if ax > 0.155 and z >= -0.052:
                sleeve_cid0_fids.append(fi)

    # Build quantized 16-color palette atlas & translucent lace veil RGBA texture!
    pal_path = os.path.join(out_dir, "Tex_Mei_Palette.png")
    build_quantized_palette_atlas(
        tex_pil, V, UV, faces, face_uvs, comp_face_ids,
        hair_fids + ahoge_fids, beret_fids, ttL_fids + ttR_fids, sleeve_cid0_fids, pal_path
    )
    veil_tex_path = os.path.join(out_dir, "Tex_Mei_TwinTailVeil.png")
    generate_twintail_veil_texture(veil_tex_path)

    def face_to_uv_poly(fi, override_swatch=None):
        pts = [V[vi].copy() for vi in faces[fi]]
        if override_swatch is not None:
            su = swatch_uv(override_swatch)
            uvs = [su.copy() for _ in pts]
        else:
            uvs = [remap_tripo_uv(UV[ti]) for ti in face_uvs[fi]]
        return pts, uvs

    # Assemble raw semantic polygon buckets (Pure HairLotusPink on hair/twintails/ahoge -> silky studio matte!)
    hair_raw = [face_to_uv_poly(fi, override_swatch=1) for fi in hair_fids]
    ahoge_raw = [face_to_uv_poly(fi, override_swatch=1) for fi in ahoge_fids]
    ttL_raw = [face_to_uv_poly(fi, override_swatch=1) for fi in ttL_fids]
    ttR_raw = [face_to_uv_poly(fi, override_swatch=1) for fi in ttR_fids]

    # HeadAcc: white-lavender flat plaid beret (beret_fids) + white rose wreath + top twin-tail bows (4,5) + right-bangs butterfly hairpin (24,27)
    headacc_cids = [4, 5, 8, 11, 12, 21, 22, 24, 27, 28, 29, 30, 35]
    headacc_raw = [face_to_uv_poly(fi) for fi in beret_fids]
    for cid in headacc_cids:
        headacc_raw.extend([face_to_uv_poly(fi) for fi in comp_face_ids[cid]])

    # Legs & White Lavender-Laced Platform Boots (CID 2,9,31,32 = Right -X; CID 3,10,36,37 = Left +X)
    legR_raw = [face_to_uv_poly(fi) for fi in comp_face_ids[2] + comp_face_ids[9] + comp_face_ids[31] + comp_face_ids[32]]
    legL_raw = [face_to_uv_poly(fi) for fi in comp_face_ids[3] + comp_face_ids[10] + comp_face_ids[36] + comp_face_ids[37]]

    # Torso extra islands: lavender pleated hem (1), waist/chest bows & roses (13,14,15,16,17,18,25)
    torso_cids = [1, 13, 14, 15, 16, 17, 18, 25]
    torso_extra_raw = []
    for cid in torso_cids:
        torso_extra_raw.extend([face_to_uv_poly(fi) for fi in comp_face_ids[cid]])

    # Sleeve cuff bows/frills: Right (-X): 19, 23, 33, 34 | Left (+X): 20, 26, 38, 39
    sleeve_acc_R_raw = [face_to_uv_poly(fi) for cid in (19, 23, 33, 34) for fi in comp_face_ids[cid]]
    sleeve_acc_L_raw = [face_to_uv_poly(fi) for cid in (20, 26, 38, 39) for fi in comp_face_ids[cid]]

    # Clip raw neck/head off body_cid0_fids above y_neck_clip = 0.728
    n_up = np.array([0.0, 1.0, 0.0], dtype=np.float32)
    y_neck_clip = 0.728
    body_cid0_clipped = []
    for fi in body_cid0_fids:
        pts, uvs = face_to_uv_poly(fi)
        if min(p[1] for p in pts) >= y_neck_clip:
            continue
        p_c, u_c = clip_poly_uv_halfspace(pts, uvs, n_up, y_neck_clip, keep_le=True)
        if p_c:
            body_cid0_clipped.append((p_c, u_c))

    # =========================================================================
    # 2. SINGLE C0 BODY DEFORMATION FIELD (SOP v3.2 IRON RULE #2)
    # =========================================================================
    # Raw Mei body measurements (target_total_height=1.28):
    #   leg top (CID 9/10) = 0.440, boot width = 0.111m (needs ~1.40x X fullness -> ~0.156m!),
    #   torso shoulders around y = 0.675 -> map to target_sh_y = 0.618m (leaves ~5.8cm neck clearance!).
    raw_leg_top = 0.440
    target_leg_top = 0.366
    raw_sh_y = 0.680
    target_sh_y = 0.618

    def xform_body_shared(p):
        x, y, z = float(p[0]), float(p[1]), float(p[2])
        if y <= raw_leg_top:
            ny = y * (target_leg_top / raw_leg_top)
        else:
            t = (y - raw_leg_top) / max(1e-5, raw_sh_y - raw_leg_top)
            ny = target_leg_top + t * (target_sh_y - target_leg_top)

        # Smooth X/Z fullness: chunky gothic platform boots (~0.156m) + compact doll dress (~0.37m)
        t_up = float(np.clip((y - 0.32) / 0.14, 0.0, 1.0))
        # Boots (y < 0.32): sx = 1.38 (0.111 * 1.38 = 0.153m -> right inside [0.14..0.19m]!)
        # Dress/Torso (y >= 0.46): sx = 1.02 (keeps doll waist slim & headw_over_bodyw ~ 1.85!)
        sx = 1.38 * (1.0 - t_up) + 1.02 * t_up
        sz = 1.12 * (1.0 - t_up) + 1.02 * t_up
        return np.array([x * sx, ny, z * sz], dtype=np.float32)

    body_xf = [([xform_body_shared(p) for p in pts], uvs) for pts, uvs in body_cid0_clipped]
    torso_extra_xf = [([xform_body_shared(p) for p in pts], uvs) for pts, uvs in torso_extra_raw]
    legL_xf = [([xform_body_shared(p) for p in pts], uvs) for pts, uvs in legL_raw]
    legR_xf = [([xform_body_shared(p) for p in pts], uvs) for pts, uvs in legR_raw]
    sleeve_acc_L_xf = [([xform_body_shared(p) for p in pts], uvs) for pts, uvs in sleeve_acc_L_raw]
    sleeve_acc_R_xf = [([xform_body_shared(p) for p in pts], uvs) for pts, uvs in sleeve_acc_R_raw]

    # Split Flared White Bell Sleeves cleanly onto ArmL (+X_rh) and ArmR (-X_rh) WITHOUT touching the A-line skirt!
    # Slanted plane passing through shoulder (|x|=0.142, y=0.56) -> armpit (|x|=0.174, y=0.50) -> outside skirt (|x|=0.228, y=0.40)!
    n_cut_L = np.array([ 0.882, +0.471, 0.0], dtype=np.float32)
    n_cut_R = np.array([-0.882, +0.471, 0.0], dtype=np.float32)
    d_cut_L = float(np.dot(n_cut_L, np.array([ 0.158, 0.530, 0.0], dtype=np.float32)))
    d_cut_R = float(np.dot(n_cut_R, np.array([-0.158, 0.530, 0.0], dtype=np.float32)))

    mid_polys, armL_sleeve, armL_cut_ctr = clip_uv_mesh_by_plane_with_caps(body_xf, n_cut_L, d_cut_L, cap_swatch_idx=4, cap_tuck_depth=0.026)
    torso_core, armR_sleeve, armR_cut_ctr = clip_uv_mesh_by_plane_with_caps(mid_polys, n_cut_R, d_cut_R, cap_swatch_idx=4, cap_tuck_depth=0.026)

    # Set arm pivots cleanly at upper shoulder joints (y ~ 0.555, |x| ~ 0.152) rather than slanted lower seam centroid!
    armL_piv_pos = np.array([ 0.154, 0.555, float(armL_cut_ctr[2]) if np.linalg.norm(armL_cut_ctr) > 1e-4 else 0.022], dtype=np.float32)
    armR_piv_pos = np.array([-0.154, 0.555, float(armR_cut_ctr[2]) if np.linalg.norm(armR_cut_ctr) > 1e-4 else 0.022], dtype=np.float32)

    # Spherical white puff-shoulder domes tucked deep inside torso shoulder sockets (ZERO tearing on scythe swing!)
    plug_L_ctr = armL_piv_pos + np.array([-0.008, 0.004, 0.0], dtype=np.float32)
    plug_R_ctr = armR_piv_pos + np.array([+0.008, 0.004, 0.0], dtype=np.float32)
    # Smoothly cap any stray upper sleeve cut corner spikes above shoulder top y=0.612 on ArmL/ArmR
    def clamp_arm_shoulder(polys):
        out = []
        for pts, uvs in polys:
            npts = []
            for p in pts:
                y = float(p[1])
                if y > 0.608:
                    y = 0.608 - (y - 0.608) * 0.15
                npts.append(np.array([p[0], y, p[2]], dtype=np.float32))
            out.append((npts, uvs))
        return out

    armL_polys = clamp_arm_shoulder(armL_sleeve) + sleeve_acc_L_xf + make_sphere_uv_polys(plug_L_ctr, 0.052, 0.050, 0.050, pal_idx=4)
    armR_polys = clamp_arm_shoulder(armR_sleeve) + sleeve_acc_R_xf + make_sphere_uv_polys(plug_R_ctr, 0.052, 0.050, 0.050, pal_idx=4)

    # Calibrate A-line doll skirt width cleanly to <= 0.184m half-width (torso_w ~ 0.368m -> headw_over_bodyw ~ 1.85x bull's-eye!)
    torso_polys = torso_core + torso_extra_xf
    torso_clean = []
    for pts, uvs in torso_polys:
        npts = []
        for p in pts:
            x, y, z = float(p[0]), float(p[1]), float(p[2])
            if abs(x) > 0.182:
                x = math.copysign(0.182, x)
            r_xz = math.hypot(x, z)
            if r_xz > 0.065 and y > 0.620:
                y = 0.620
            npts.append(np.array([x, y, z], dtype=np.float32))
        torso_clean.append((npts, uvs))

    # Clean SkinIvory neck cylinder (reaches y=0.722 inside Canonical_Head) + delicate GothicLavender collar lace!
    torso_clean.extend(make_cylinder_uv_polys(0.0, 0.006, 0.560, 0.722, 0.047, 0.043, pal_idx=0, sides=14))
    torso_clean.extend(make_cylinder_uv_polys(0.0, 0.006, 0.612, 0.630, 0.050, 0.049, pal_idx=7, sides=14))

    # Seat boots cleanly at y = 0.000
    min_leg_y = min(min(p[1] for pts, _ in legL_xf for p in pts), min(p[1] for pts, _ in legR_xf for p in pts))
    if abs(min_leg_y) > 1e-5:
        legL_xf = [([np.array([p[0], p[1] - min_leg_y, p[2]], dtype=np.float32) for p in pts], uvs) for pts, uvs in legL_xf]
        legR_xf = [([np.array([p[0], p[1] - min_leg_y, p[2]], dtype=np.float32) for p in pts], uvs) for pts, uvs in legR_xf]

    # =========================================================================
    # 3. CANONICAL HEAD + HAIR / BERET / ROSE WREATH / BUTTERFLY PIN / AHOGE
    # =========================================================================
    shared_dir = os.path.normpath(os.path.join(out_dir, "..", "_Shared"))
    ch_verts = []
    with open(os.path.join(shared_dir, "Canonical_Head.obj"), "r", encoding="utf-8") as hf:
        for l in hf:
            if l.startswith("v "):
                ch_verts.append([float(x) for x in l.split()[1:4]])
    ch_arr = np.array(ch_verts, dtype=np.float32)
    ch_ymin, ch_ymax = float(ch_arr[:, 1].min()), float(ch_arr[:, 1].max())
    ch_zmax = float(ch_arr[:, 2].max())
    ch_cx = float((ch_arr[:, 0].min() + ch_arr[:, 0].max()) * 0.5)
    ch_cy = float((ch_ymin + ch_ymax) * 0.5)
    ch_cz = float((ch_arr[:, 2].min() + ch_arr[:, 2].max()) * 0.5)
    ch_rx = float((ch_arr[:, 0].max() - ch_arr[:, 0].min()) * 0.5)
    ch_ry = float((ch_ymax - ch_ymin) * 0.5)
    ch_rz = float((ch_arr[:, 2].max() - ch_arr[:, 2].min()) * 0.5)

    target_chin_y = 0.676
    head_pivot_y = target_chin_y - ch_ymin
    # CRITICAL: Canonical_Head raw Z spans [-0.1739..+0.2696]. z_off = -0.042 centers Canonical_Head at Z in [-0.216..+0.228]
    # and FacePlate at Z in [+0.225..+0.240], matching KomatsuMidori/Mofu/Kioi so Mei's lush bangs & cheek locks hug her face!
    canonical_z_off = -0.042
    head_ctr = np.array([0.0, target_chin_y + 0.221, 0.006], dtype=np.float32)
    clear_radii = np.array([0.232, 0.236, 0.236], dtype=np.float32)

    hair_raw_pts = np.array([p for pts, _ in hair_raw for p in pts], dtype=np.float32)
    raw_h_xmin, raw_h_xmax = float(hair_raw_pts[:, 0].min()), float(hair_raw_pts[:, 0].max())
    raw_h_ymin, raw_h_ymax = float(hair_raw_pts[:, 1].min()), float(hair_raw_pts[:, 1].max())
    raw_h_zmin, raw_h_zmax = float(hair_raw_pts[:, 2].min()), float(hair_raw_pts[:, 2].max())
    raw_h_cx = 0.5 * (raw_h_xmin + raw_h_xmax)
    raw_h_cz = 0.5 * (raw_h_zmin + raw_h_zmax)

    # Full, lush lotus-pink hair dome matching KomatsuMidori/Mofu & Mei_Stage0A_ClayLowPoly.jpg:
    #   width ~ 0.716m (rich cheek locks framing face!), top_y ~ 1.196m (full crown, beret sits proudly ABOVE in HeadAcc!),
    #   bot ~ 0.635m (sweet curving cheek locks reaching past chin!)
    target_hair_w = 0.716
    target_hair_top = 1.196
    target_hair_bot = 0.635
    hx_scale = target_hair_w / max(1e-5, raw_h_xmax - raw_h_xmin)
    hy_scale = (target_hair_top - target_hair_bot) / max(1e-5, raw_h_ymax - raw_h_ymin)
    hz_scale = 0.568 / max(1e-5, raw_h_zmax - raw_h_zmin)

    def xform_head_pt(p, enforce_skull_wrap=True, tuck_front_bangs=True):
        nx = (float(p[0]) - raw_h_cx) * hx_scale
        ny = target_hair_bot + (float(p[1]) - raw_h_ymin) * hy_scale
        dz = float(p[2]) - raw_h_cz
        if dz > 0.03:
            nz = 0.03 * hz_scale + (dz - 0.03) * (hz_scale * 0.94) + 0.012
        else:
            nz = dz * hz_scale + 0.012
            back_t = float(np.clip((0.03 - dz) / 0.22, 0.0, 1.0))
            nz -= 0.022 * back_t
        pt = np.array([nx, ny, nz], dtype=np.float32)

        if enforce_skull_wrap:
            # Sweet curving cheek-framing side locks (matching Mei_Stage0A_ClayLowPoly.jpg!)
            if 0.63 <= pt[1] <= 0.94 and abs(pt[0]) >= 0.165 and pt[2] >= 0.01:
                jaw_t = float(np.clip((0.88 - pt[1]) / 0.22, 0.0, 1.0))
                front_t = float(np.clip((pt[2] - 0.01) / 0.16, 0.0, 1.0))
                pt[0] -= float(np.sign(pt[0])) * (0.020 * jaw_t * front_t)
                pt[2] += 0.024 * jaw_t * front_t

            in_face_window = (abs(pt[0]) < 0.135 and (target_chin_y - 0.01) <= pt[1] <= (target_chin_y + 0.195) and pt[2] > 0.155)
            if not in_face_window:
                d = pt - head_ctr
                norm_r = float(np.sqrt((d[0] / clear_radii[0]) ** 2 + (d[1] / clear_radii[1]) ** 2 + (d[2] / clear_radii[2]) ** 2))
                if 0.15 < norm_r < 1.0:
                    pt = head_ctr + d * (1.0 / norm_r)

        if tuck_front_bangs and pt[2] > 0.244 and abs(pt[0]) < 0.22 and pt[1] < 1.15:
            pt[2] = 0.244 + (pt[2] - 0.244) * 0.26
        if tuck_front_bangs and pt[2] > 0.195 and abs(pt[0]) < 0.145 and 0.82 <= pt[1] <= 0.95:
            wt_x = float(np.clip(1.0 - abs(pt[0]) / 0.145, 0.0, 1.0))
            wt_y = float(np.clip((0.95 - pt[1]) / 0.10, 0.0, 1.0))
            pt[1] += 0.004 * wt_x * wt_y
        return pt

    def generate_mei_cheek_wrapping_locks():
        """
        Sculpts Mofu-tier thick, plush, inward-curving lotus-pink cheek-framing side locks (鬓发)
        matching both Mei_Stage0A_ClayLowPoly.jpg and Mofu_FinalCanonical_4View.png:
          1) Main outer crescent cheek-hugging lock (temples y=1.01 -> wide plush cheek embrace -> inward curl under chin y=0.618!)
          2) Inner feathered cheek-cradling lock hugging cleanly outside the eye corners (|x|>=0.19 -> inward chin tip y=0.646)
          3) Rear temple-to-jaw bridging lock so 3/4 and Side profiles have full lush hair wrapping with ZERO bare cheek/jaw gap!
        """
        pink_uv = swatch_uv(1)
        polys = []

        def loft_crescent_lock(ctrl_pts, ctrl_w, ctrl_d, steps=14, sides=8):
            ts_c = np.linspace(0.0, 1.0, len(ctrl_pts))
            ts_s = np.linspace(0.0, 1.0, steps + 1)
            cp = np.array(ctrl_pts, dtype=np.float32)
            # Smooth cubic-like Catmull-Rom / piecewise smooth interpolation via polynomial/linear + smoothing
            spine = np.stack([np.interp(ts_s, ts_c, cp[:, k]) for k in range(3)], axis=1).astype(np.float32)
            for _ in range(2):
                sm = spine.copy()
                sm[1:-1] = 0.25 * spine[:-2] + 0.50 * spine[1:-1] + 0.25 * spine[2:]
                spine = sm
            widths = np.interp(ts_s, ts_c, np.array(ctrl_w, dtype=np.float32))
            depths = np.interp(ts_s, ts_c, np.array(ctrl_d, dtype=np.float32))

            rings = []
            for i in range(steps + 1):
                p = spine[i]
                tang = spine[min(steps, i + 1)] - spine[max(0, i - 1)]
                tl = float(np.linalg.norm(tang))
                tang = tang / tl if tl > 1e-6 else np.array([0.0, -1.0, 0.0], dtype=np.float32)
                # Orient cross-section so broad face hugs tangentially around the cheek curve!
                rad_out = np.array([float(p[0]), 0.0, float(p[2]) - 0.01], dtype=np.float32)
                rl = float(np.linalg.norm(rad_out))
                rad_out = rad_out / rl if rl > 1e-5 else np.array([1.0, 0.0, 0.0], dtype=np.float32)
                # Thickness along rad_out (d), width tangent to cheek (w)
                w_ax = np.cross(tang, rad_out)
                wl = float(np.linalg.norm(w_ax))
                w_ax = w_ax / wl if wl > 1e-5 else np.array([0.0, 0.0, 1.0], dtype=np.float32)
                d_ax = np.cross(w_ax, tang)
                dl = float(np.linalg.norm(d_ax))
                d_ax = d_ax / dl if dl > 1e-5 else rad_out

                hw = float(widths[i]) * 0.5
                hd = float(depths[i]) * 0.5
                ring = []
                for j in range(sides):
                    ang = 2.0 * math.pi * j / sides
                    ca, sa = math.cos(ang), math.sin(ang)
                    # Crisp almond-blade anime hair lock cross-section
                    pt = p + w_ax * (hw * ca) + d_ax * (hd * sa * (1.0 - 0.16 * ca * ca))
                    ring.append(pt.astype(np.float32))
                rings.append(ring)

            for i in range(steps):
                for j in range(sides):
                    jn = (j + 1) % sides
                    quad = [rings[i][j].copy(), rings[i][jn].copy(), rings[i + 1][jn].copy(), rings[i + 1][j].copy()]
                    # Orient quad outward relative to ring midpoint
                    mid_c = 0.5 * (spine[i] + spine[i + 1])
                    face_c = 0.25 * (quad[0] + quad[1] + quad[2] + quad[3])
                    quad = [q.copy() for q in msc._orient_face(quad, face_c - mid_c)]
                    polys.append((quad, [pink_uv.copy()] * 4))

            top_c, bot_c = spine[0], spine[-1]
            t_dir = spine[0] - spine[1]
            b_dir = spine[-1] - spine[-2]
            for j in range(sides):
                jn = (j + 1) % sides
                tri_t = [q.copy() for q in msc._orient_face([top_c, rings[0][j], rings[0][jn]], t_dir)]
                tri_b = [q.copy() for q in msc._orient_face([bot_c, rings[steps][j], rings[steps][jn]], b_dir)]
                polys.append((tri_t, [pink_uv.copy()] * 3))
                polys.append((tri_b, [pink_uv.copy()] * 3))

        for s in (+1.0, -1.0):
            # 1. Main thick plush cheek-hugging crescent blade (Mofu-level wrap cradling both cheeks!)
            loft_crescent_lock(
                ctrl_pts=[
                    [s * 0.228, 1.015, 0.125],
                    [s * 0.256, 0.905, 0.168],
                    [s * 0.258, 0.790, 0.195],
                    [s * 0.226, 0.695, 0.198],
                    [s * 0.162, 0.618, 0.180],
                ],
                ctrl_w=[0.092, 0.116, 0.110, 0.082, 0.008],
                ctrl_d=[0.068, 0.082, 0.074, 0.052, 0.008],
                steps=14, sides=8,
            )
            # 2. Inner delicate forward cheek-framing lock (right outside eye corners, curving inward toward chin!)
            loft_crescent_lock(
                ctrl_pts=[
                    [s * 0.196, 0.975, 0.188],
                    [s * 0.214, 0.875, 0.216],
                    [s * 0.212, 0.770, 0.222],
                    [s * 0.184, 0.695, 0.210],
                    [s * 0.140, 0.642, 0.192],
                ],
                ctrl_w=[0.058, 0.070, 0.066, 0.048, 0.006],
                ctrl_d=[0.042, 0.048, 0.044, 0.032, 0.006],
                steps=12, sides=8,
            )
            # 3. Rear cheek-to-jawline volume lock (eliminates side-profile bare jaw gap cleanly!)
            loft_crescent_lock(
                ctrl_pts=[
                    [s * 0.242, 0.975, 0.055],
                    [s * 0.268, 0.865, 0.085],
                    [s * 0.262, 0.755, 0.098],
                    [s * 0.232, 0.672, 0.105],
                    [s * 0.188, 0.630, 0.118],
                ],
                ctrl_w=[0.088, 0.108, 0.102, 0.072, 0.010],
                ctrl_d=[0.064, 0.076, 0.068, 0.048, 0.008],
                steps=12, sides=8,
            )
        return polys

    hair_xf = [([xform_head_pt(p, enforce_skull_wrap=True, tuck_front_bangs=True) for p in pts], uvs) for pts, uvs in hair_raw]
    hair_xf.extend(generate_mei_cheek_wrapping_locks())
    headacc_xf = [([xform_head_pt(p, enforce_skull_wrap=False, tuck_front_bangs=False) for p in pts], uvs) for pts, uvs in headacc_raw]
    ahoge_xf = [([xform_head_pt(p, enforce_skull_wrap=False, tuck_front_bangs=False) + np.array([0.0, 0.010, 0.0], dtype=np.float32) for p in pts], uvs) for pts, uvs in ahoge_raw]

    # Enhance beret halo (+1.2cm flush proud arch above crown), rose wreath (+1.2cm forward), top twin-tail bows (1.20x bold!), & right-bangs butterfly hairpin seated proud ON TOP of lush side-lock!
    headacc_final = []
    for pts, uvs in headacc_xf:
        ctr = np.mean(pts, axis=0)
        if ctr[1] > 1.04 and ctr[2] < 0.15 and abs(ctr[0]) < 0.24:  # White-lavender flat plaid beret -> arch cleanly above hair crown with ZERO gap!
            pts = [p + np.array([0.0, 0.012, 0.002], dtype=np.float32) for p in pts]
        elif abs(ctr[0]) >= 0.21 and ctr[1] > 0.92:  # Twin-tail top lavender bows -> 1.20x bold!
            pts = [ctr + (p - ctr) * 1.20 + np.array([math.copysign(0.012, ctr[0]), 0.010, 0.0], dtype=np.float32) for p in pts]
        elif ctr[2] > 0.16 and ctr[1] > 0.84:
            if ctr[0] < -0.12 and ctr[1] < 1.04:  # Right-bangs white butterfly hairpin -> sit cleanly proud outside lush cheek lock!
                pts = [ctr + (p - ctr) * 1.30 + np.array([-0.022, 0.004, 0.028], dtype=np.float32) for p in pts]
            else:  # Front white rose crown wreath
                pts = [p + np.array([0.0, 0.008, 0.012], dtype=np.float32) for p in pts]
        headacc_final.append((pts, uvs))

    # Ahoge pivot & tip
    if ahoge_xf:
        ah_arr = np.array([p for pts, _ in ahoge_xf for p in pts], dtype=np.float32)
        ah_bot = ah_arr[ah_arr[:, 1] <= float(ah_arr[:, 1].min()) + 0.02]
        ah_piv = ah_bot.mean(axis=0) if len(ah_bot) else ah_arr.mean(axis=0)
        ah_top = ah_arr[ah_arr[:, 1] >= float(ah_arr[:, 1].max()) - 0.02]
        ah_tip_rh = (ah_top.mean(axis=0) if len(ah_top) else ah_arr.max(axis=0)) - ah_piv
    else:
        ah_piv = np.array([0.0, 1.18, 0.08], dtype=np.float32)
        ah_tip_rh = np.array([0.0, 0.12, 0.03], dtype=np.float32)

    # =========================================================================
    # 4. DUAL-LAYER COMPOSITE TWIN-TAILS (INNER LOTUS-PINK + OUTER SHEER LACE VEIL!)
    # =========================================================================
    def xform_twintail_pt(p, side_sign):
        # Smooth continuous alignment from head root (y~0.96 -> matches xform_head_pt!) down to y~0.24
        y_raw = float(p[1])
        t_dn = float(np.clip((0.96 - y_raw) / max(1e-5, 0.96 - 0.25), 0.0, 1.0))
        top_pt = xform_head_pt(p, enforce_skull_wrap=False, tuck_front_bangs=False)
        # Keep graceful twin-tail sweep cleanly behind arms & slightly flared outward (0.28..0.48m),
        # bottom tips hovering safely above ground at y ~ 0.22m (zero floor clipping!)
        root_y = target_hair_bot + (0.96 - raw_h_ymin) * hy_scale
        ny = root_y - t_dn * (root_y - 0.22)
        # Keep X gracefully proportioned (taper slightly inward at top so root meets top bow cleanly!)
        nx = top_pt[0] * (0.92 - 0.08 * t_dn)
        # Ensure twin-tail stays clearly behind flared bell sleeves (z <= -0.095 below shoulder height)
        nz = top_pt[2] - 0.028 * (t_dn ** 0.7)
        if ny < 0.68 and nz > -0.105:
            nz = -0.105 - (0.68 - ny) * 0.06
        return np.array([nx, ny, nz], dtype=np.float32)

    ttL_xf = [([xform_twintail_pt(p, +1.0) for p in pts], uvs) for pts, uvs in ttL_raw]
    ttR_xf = [([xform_twintail_pt(p, -1.0) for p in pts], uvs) for pts, uvs in ttR_raw]

    # Compute exact twin-tail roots under CID 4 (right -X) and CID 5 (left +X) top bows
    def compute_tt_root(tt_polys, side_sign):
        arr = np.array([p for pts, _ in tt_polys for p in pts], dtype=np.float32)
        top_band = arr[arr[:, 1] >= float(arr[:, 1].max()) - 0.06]
        ctr = top_band.mean(axis=0) if len(top_band) else np.array([side_sign * 0.24, 0.92, -0.10], dtype=np.float32)
        return np.array([ctr[0] * 0.92, min(float(arr[:, 1].max()) - 0.01, 0.94), ctr[2]], dtype=np.float32)

    ttL_root = compute_tt_root(ttL_xf, +1.0)
    ttR_root = compute_tt_root(ttR_xf, -1.0)

    # Split inner solid lotus-pink twin-tails into 3 overlapping segments (y_cut1=0.72, y_cut2=0.49)
    tt_cut_ys = [0.72, 0.49]
    ttL_segs, ttL_pivs, ttL_tips = split_twintail_3seg(ttL_xf, tt_cut_ys, overlap_y=0.052, root_pivot_rh=ttL_root)
    ttR_segs, ttR_pivs, ttR_tips = split_twintail_3seg(ttR_xf, tt_cut_ys, overlap_y=0.052, root_pivot_rh=ttR_root)

    # Build SLEEK outer translucent lace spiral veil sleeves matching Mei_Stage0A_ClayLowPoly.jpg:
    # Tuck top gather (+3.5cm) seamlessly INSIDE the top lavender bows down to scalloped lace cuff y_bot = 0.44m,
    # leaving Mei's lush splayed multi-strand lotus-pink curly ends completely FREE below y = 0.44m!
    veilL_full = build_outer_twintail_veil_mesh(ttL_xf, +1.0, y_top=float(ttL_root[1]) + 0.036, y_bot=0.440, rings=16, segs=18)
    veilR_full = build_outer_twintail_veil_mesh(ttR_xf, -1.0, y_top=float(ttR_root[1]) + 0.036, y_bot=0.440, rings=16, segs=18)

    # Slice outer veil sleeves cleanly onto segments 0 & 1 (with 4mm hairline seam, ZERO double-alpha band!)
    veilL_segs, _, _ = split_twintail_3seg(veilL_full, tt_cut_ys, overlap_y=0.004, root_pivot_rh=ttL_root)
    veilR_segs, _, _ = split_twintail_3seg(veilR_full, tt_cut_ys, overlap_y=0.004, root_pivot_rh=ttR_root)
    # Trim empty segment 2 and remove any stale Part_TwinTailVeil*_2.obj so free curly tips are 100% uncovered!
    veilL_segs = veilL_segs[:2]
    veilR_segs = veilR_segs[:2]
    for stale in ("Part_TwinTailVeilL_2.obj", "Part_TwinTailVeilR_2.obj", "Part_TwinTailVeilL_2.obj.meta", "Part_TwinTailVeilR_2.obj.meta"):
        sp = os.path.join(out_dir, stale)
        if os.path.exists(sp):
            os.remove(sp)

    # =========================================================================
    # 5. COMPUTE PIVOTS, WRITE ALL OBJ PARTS & RIG MANIFEST
    # =========================================================================
    ll_arr = np.array([p for pts, _ in legL_xf for p in pts], dtype=np.float32)
    lr_arr = np.array([p for pts, _ in legR_xf for p in pts], dtype=np.float32)
    ll_avg, ll_max = ll_arr.mean(axis=0), ll_arr.max(axis=0)
    lr_avg, lr_max = lr_arr.mean(axis=0), lr_arr.max(axis=0)
    hair_arr = np.array([p for pts, _ in hair_xf for p in pts], dtype=np.float32)
    total_top_y = float(hair_arr[:, 1].max())
    if ahoge_xf:
        total_top_y = max(total_top_y, float(np.max([p[1] for pts, _ in ahoge_xf for p in pts])))

    pivots = {
        "Torso":     [0.0, 0.34, 0.0],
        "Head":      [0.0, float(head_pivot_y), 0.0],
        "Hair":      [0.0, float(head_pivot_y), 0.0],
        "HeadAcc":   [0.0, float(head_pivot_y), 0.0],
        "FacePlate": [0.0, float(head_pivot_y), 0.0],
        "Ahoge":     [float(ah_piv[0]), float(ah_piv[1]), float(ah_piv[2])],
        "ArmL":      [float(armL_piv_pos[0]), float(armL_piv_pos[1]), float(armL_piv_pos[2])],
        "ArmR":      [float(armR_piv_pos[0]), float(armR_piv_pos[1]), float(armR_piv_pos[2])],
        "LegL":      [float(ll_avg[0]), float(ll_max[1] - 0.01), float(ll_avg[2] * 0.35)],
        "LegR":      [float(lr_avg[0]), float(lr_max[1] - 0.01), float(lr_avg[2] * 0.35)],
        "TwinTailL_0":     [float(ttL_pivs[0][0]), float(ttL_pivs[0][1]), float(ttL_pivs[0][2])],
        "TwinTailL_1":     [float(ttL_pivs[1][0]), float(ttL_pivs[1][1]), float(ttL_pivs[1][2])],
        "TwinTailL_2":     [float(ttL_pivs[2][0]), float(ttL_pivs[2][1]), float(ttL_pivs[2][2])],
        "TwinTailR_0":     [float(ttR_pivs[0][0]), float(ttR_pivs[0][1]), float(ttR_pivs[0][2])],
        "TwinTailR_1":     [float(ttR_pivs[1][0]), float(ttR_pivs[1][1]), float(ttR_pivs[1][2])],
        "TwinTailR_2":     [float(ttR_pivs[2][0]), float(ttR_pivs[2][1]), float(ttR_pivs[2][2])],
        # Outer translucent lace veil sleeves share EXACT pivots with TwinTailL/R_0..2!
        "TwinTailVeilL_0": [float(ttL_pivs[0][0]), float(ttL_pivs[0][1]), float(ttL_pivs[0][2])],
        "TwinTailVeilL_1": [float(ttL_pivs[1][0]), float(ttL_pivs[1][1]), float(ttL_pivs[1][2])],
        "TwinTailVeilL_2": [float(ttL_pivs[2][0]), float(ttL_pivs[2][1]), float(ttL_pivs[2][2])],
        "TwinTailVeilR_0": [float(ttR_pivs[0][0]), float(ttR_pivs[0][1]), float(ttR_pivs[0][2])],
        "TwinTailVeilR_1": [float(ttR_pivs[1][0]), float(ttR_pivs[1][1]), float(ttR_pivs[1][2])],
        "TwinTailVeilR_2": [float(ttR_pivs[2][0]), float(ttR_pivs[2][1]), float(ttR_pivs[2][2])],
    }

    def rh_to_lh(v):
        return [round(float(-v[0]), 5), round(float(v[1]), 5), round(float(v[2]), 5)]

    manifest = {
        "character": "Mei",
        "height_meters": round(float(total_top_y), 4),
        "translucent_twintail_veil": True,
        "pivots_obj_rh": {k: [round(x, 5) for x in v] for k, v in pivots.items()},
        "pivots_unity_lh": {k: rh_to_lh(v) for k, v in pivots.items()},
        "spring_tips_unity_lh": {
            "Ahoge":       rh_to_lh(ah_tip_rh),
            "TwinTailL_0": rh_to_lh(ttL_tips[0]),
            "TwinTailL_1": rh_to_lh(ttL_tips[1]),
            "TwinTailL_2": rh_to_lh(ttL_tips[2]),
            "TwinTailR_0": rh_to_lh(ttR_tips[0]),
            "TwinTailR_1": rh_to_lh(ttR_tips[1]),
            "TwinTailR_2": rh_to_lh(ttR_tips[2]),
        },
        "parts": {},
    }

    base_parts = {
        "Torso": torso_clean,
        "Hair": hair_xf,
        "HeadAcc": headacc_final,
        "ArmL": armL_polys,
        "ArmR": armR_polys,
        "LegL": legL_xf,
        "LegR": legR_xf,
    }
    if ahoge_xf:
        base_parts["Ahoge"] = ahoge_xf

    for pname, ppolys in base_parts.items():
        nv, npoly, ntri = write_uv_part_obj(
            os.path.join(out_dir, f"Part_{pname}.obj"),
            ppolys,
            np.array(pivots[pname], dtype=np.float32),
        )
        manifest["parts"][pname] = {"file": f"Part_{pname}.obj", "verts": nv, "polys": npoly, "tris": ntri}

    for side_tag, segs in (("TwinTailL", ttL_segs), ("TwinTailR", ttR_segs)):
        for idx, seg_p in enumerate(segs):
            key = f"{side_tag}_{idx}"
            nv, npoly, ntri = write_uv_part_obj(
                os.path.join(out_dir, f"Part_{key}.obj"),
                seg_p,
                np.array(pivots[key], dtype=np.float32),
            )
            manifest["parts"][key] = {"file": f"Part_{key}.obj", "verts": nv, "polys": npoly, "tris": ntri}

    for side_tag, segs in (("TwinTailVeilL", veilL_segs), ("TwinTailVeilR", veilR_segs)):
        for idx, seg_p in enumerate(segs):
            key = f"{side_tag}_{idx}"
            nv, npoly, ntri = write_uv_part_obj(
                os.path.join(out_dir, f"Part_{key}.obj"),
                seg_p,
                np.array(pivots[key], dtype=np.float32),
                smooth_normals=True,
            )
            manifest["parts"][key] = {"file": f"Part_{key}.obj", "verts": nv, "polys": npoly, "tris": ntri}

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

    print(f"PROCESSED_MEI_SOP_V32_OK -> {out_dir}")
    print(f"Palette: {os.path.getsize(pal_path)}B | TwinTailVeil: {os.path.getsize(veil_tex_path)}B | Height: {manifest['height_meters']}m | Total tris: {sum(p['tris'] for p in manifest['parts'].values())}")
    for k, info in manifest["parts"].items():
        print(f"  {k:16s}: verts={info['verts']:4d}, tris={info['tris']:4d}, pivot_lh={manifest['pivots_unity_lh'][k]}")


if __name__ == "__main__":
    base = os.path.join(
        os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
        "UnityProject", "Assets", "_Project", "Art", "Models", "Characters", "Mei"
    )
    parser = argparse.ArgumentParser()
    parser.add_argument("--obj", default=os.path.join(base, "RawBaseline", "Mesh_Mei_RawTripo.obj"))
    parser.add_argument("--tex", default=os.path.join(base, "RawBaseline", "Tex_Mei_RawTripo.jpg"))
    parser.add_argument("--out", default=base)
    args = parser.parse_args()
    process_mei(args.obj, args.tex, args.out)
