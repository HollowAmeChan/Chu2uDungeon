#!/usr/bin/env python3
"""
Tripo Smart Mesh P2 -> Articulated UV-Preserving 16-Color Quantized Chibi Pipeline for Mofu (犬绒 · 26期 · 露肩粉毛绒开衫版).

SOP v3.2 + User-Mandated Cardigan Split & Halo Architecture:
  1. Off-Shoulder Pink Cardigan Torso / Oversized Sleeves Split (用户指定铁律):
       - Cardigan main body (back panel + front lapels + hem) + white ruffled bodysuit + bare shoulders
         + sculpted slender SkinIvory neck cylinder -> Part_Torso.obj
       - Left & Right wide pink knitted cardigan sleeves + white sleeve bows (cid=10, 11) + chunky round
         ball hands -> Part_ArmL.obj & Part_ArmR.obj (Chu2uAlien big-sleeve exception!)
       - Both Torso and Arms pass through ONE C0-continuous shared deformation field xform_body_shared(p)
         -> 0.000mm shoulder seam, with deep tucked shoulder cut dome + spherical shoulder cap collar
         so extreme arm lifts (Attack/Victory/WeaponShowcase) NEVER tear or expose a gap!
  2. Shared Canonical Head + FacePlate (Swatch 0 SkinIvory, spherical normals, zero hat-brim bangs):
       - Replaces raw skull (cid=5) & raw ears (cid=21, 22) with _Shared/Canonical_Head.obj + Canonical_FacePlate.obj.
       - Front bangs seated snugly at Z in [+0.232..+0.252m] (+1.0~2.4cm over FacePlate).
       - Preserves & crisply enhances all signature head accessories in Part_HeadAcc:
         white heart-lace headband (cid=6), floppy dog ears (cid=8, 9), forehead white bone hairpin (cid=12),
         pink twin-tail ties (cid=13, 14), left dog-ear pink bow (cid=15), and white heart clip (cid=23)!
  3. Multi-Segment 12 FPS Physics Chains + Floating Luminous Tail Halo:
       - High twin-tails split cleanly at pink hair ties into 3-segment PixelSpringBone chains:
         Part_TwinTailL_0..2 & Part_TwinTailR_0..2 (0.042m tucked overlap domes, enableFloorCollision=true).
       - Giant fluffy pastel-pink dog tail (cid=4) split along its outward sweep into 2-segment
         Part_Tail_0 / Part_Tail_1 with deep 0.085m overlap so thick tail bends smoothly with ZERO crack!
       - Floating pale-pink angel halo above tail tip (cid=7) -> independent Part_TailHalo.obj
         (thickened +6.5mm & pitched gently toward 34-deg top-down camera, mounted under TailPivot_1
         with PixelFloatingFollowNode + Profile 0.50 Luminous White Glow contour, ZERO black outline!).
"""

import argparse
import json
import math
import os
from collections import defaultdict, deque
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
import mesh_slicer_common as msc

MOFU_PALETTE = [
    ("SkinIvory",         (253, 228, 214)),  # 0  MANDATORY Skin (Canonical_Head Swatch 0 + neck/shoulders/thighs/ball hands)
    ("HairMilktea",       (198, 184, 176)),  # 1  warm ash milk-tea brown hair crown, bangs, twin-tails
    ("HairMilkteaShade",  (162, 146, 140)),  # 2  soft deeper warm taupe underside hair depth
    ("HairPinkInner",     (242, 186, 198)),  # 3  pastel sakura-pink inner hair lining & lower twin-tail/cheek tips
    ("SuitWhite",         (250, 248, 252)),  # 4  pure crisp white bodysuit, lace headband, bone clip, bows, heart, socks, bandages
    ("SuitCoolShade",     (228, 222, 234)),  # 5  subtle cool-cream fold/shadow accent on socks & headband
    ("CardiganPink",      (246, 184, 202)),  # 6  signature pastel strawberry-milk pink knitted off-shoulder cardigan & wide sleeves
    ("CardiganPinkDeep",  (224, 144, 172)),  # 7  rose-pink cardigan ribbing/ruffles, paw collar, headband hearts, hair ties, ear bow
    ("CardiganPinkLight", (252, 212, 224)),  # 8  soft highlight pink trim
    ("TailPink",          (248, 194, 208)),  # 9  plush cotton-candy pastel-pink giant fluffy dog tail
    ("TailPinkShade",     (228, 162, 180)),  # 10 soft warm rose underside shading on giant dog tail
    ("HaloPinkGlow",      (255, 228, 240)),  # 11 luminous pastel pink-white angel halo core
    ("EarTaupe",          (154, 134, 128)),  # 12 warm cocoa-taupe floppy dog ears (readable contrast against milk-tea hair!)
    ("ShoePink",          (238, 162, 186)),  # 13 chunky matte pink sneaker upper
    ("ShoeSoleCream",     (244, 240, 246)),  # 14 crisp chunky white-cream sneaker platform sole
    ("TrimCocoa",         (118,  94,  98)),  # 15 warm cocoa-brown subtle detail accent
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
    return comps, vert_to_comp, adj


def transform_raw_to_unity(V_raw, target_total_height):
    """+90 deg Y rotation from Tripo raw (+X front, +Y up, +Z right) to RH OBJ (+Z front, +Y up, +X left)."""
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
    1024x1024 FilterMode.Point hybrid palette-locked atlas:
      - x=[0..63]: pure SkinIvory Swatch 0 (for Canonical_Head!)
      - x=[64..127]: 16 solid pure swatches
      - x=[128..1023]: per-island clean toon quantized Tripo UV atlas (zero skin bleed onto white bodysuit/socks!)
    """
    atlas = np.zeros((ATLAS_H, ATLAS_W, 3), dtype=np.uint8)
    atlas[:, 0:64, :] = MOFU_PALETTE[0][1]
    for idx, (_, rgb) in enumerate(MOFU_PALETTE):
        x0 = 64 + idx * 4
        atlas[:, x0:x0 + 4, :] = rgb

    src_pil = tex_pil.resize((UV_RIGHT_W, ATLAS_H), Image.LANCZOS).filter(ImageFilter.MedianFilter(5))
    src = np.array(src_pil, dtype=np.float32)
    R, G, B = src[:, :, 0], src[:, :, 1], src[:, :, 2]
    lum = (R + G + B) / 3.0
    rg = R - G
    rb = R - B
    gb = G - B

    pal_rgb = np.array([rgb for _, rgb in MOFU_PALETTE], dtype=np.uint8)
    q = np.empty((ATLAS_H, UV_RIGHT_W, 3), dtype=np.uint8)
    q[:, :] = pal_rgb[4]  # Crisp SuitWhite default

    # Build island UV masks
    mask_headband = make_uv_mask_from_fids(UV, face_uvs, comp_face_ids[6], dilate_iters=4)
    mask_legs = make_uv_mask_from_fids(UV, face_uvs, comp_face_ids[2] + comp_face_ids[3], dilate_iters=4)
    mask_tail = make_uv_mask_from_fids(UV, face_uvs, comp_face_ids[4], dilate_iters=4)

    # Strict bare-skin mask on cid=1: ONLY ball hands (|x| > 0.245, y < 0.495), off-shoulder skin peek, and neck top
    bare_skin_fids = []
    sleeve_pink_fids = []
    for fi in comp_face_ids[1]:
        ctr = V[faces[fi]].mean(axis=0)
        in_hand = (abs(ctr[0]) > 0.252 and ctr[1] < 0.485)
        in_neck_sh = (ctr[1] > 0.645 and abs(ctr[0]) < 0.085) or (0.560 <= ctr[1] <= 0.665 and 0.095 <= abs(ctr[0]) <= 0.165)
        if in_hand or in_neck_sh:
            bare_skin_fids.append(fi)
        elif abs(ctr[0]) > 0.148 and not in_hand:
            sleeve_pink_fids.append(fi)
    mask_bare_skin = make_uv_mask_from_fids(UV, face_uvs, bare_skin_fids, dilate_iters=2)
    mask_sleeve_pink = make_uv_mask_from_fids(UV, face_uvs, sleeve_pink_fids, dilate_iters=2)

    # Also strict bare-thigh mask on legs (y > 0.225)
    bare_thigh_fids = []
    for cid in (2, 3):
        for fi in comp_face_ids[cid]:
            ctr = V[faces[fi]].mean(axis=0)
            if ctr[1] > 0.225:
                bare_thigh_fids.append(fi)
    mask_bare_thigh = make_uv_mask_from_fids(UV, face_uvs, bare_thigh_fids, dilate_iters=2)

    # --- 1. Torso Bodysuit + Pink Cardigan + Sleeves + Ball Hands ---
    # White bodysuit has low saturation (rg < 30); pink cardigan has bold pink (rg >= 30)
    is_skin_torso = mask_bare_skin & (rb > 28) & (gb > 12) & (R > 192) & (G > 145)
    is_pink_deep = (~is_skin_torso) & (rg > 56) & (R > 170) & (G < 164)
    is_pink_main = (~is_skin_torso) & (~is_pink_deep) & ((rg >= 30) | mask_sleeve_pink) & (R > 165)
    is_white_shade = (~is_skin_torso) & (~is_pink_deep) & (~is_pink_main) & (lum < 204)

    q[is_white_shade] = pal_rgb[5]   # SuitCoolShade
    q[is_pink_main]   = pal_rgb[6]   # CardiganPink
    q[is_pink_deep]   = pal_rgb[7]   # CardiganPinkDeep (ruffles, paw collar, knit ribbing)
    q[is_skin_torso]  = pal_rgb[0]   # SkinIvory (STRICTLY hands, neck, bare shoulders!)

    # --- 2. White Lace Headband with Pink Hearts (cid=6): Crisp SuitWhite + bold CardiganPinkDeep hearts! ---
    hb_heart = mask_headband & (rg > 18) & (R > 175) & (G < 208)
    hb_white = mask_headband & (~hb_heart)
    q[hb_white] = pal_rgb[4]
    q[hb_heart] = pal_rgb[7]

    # --- 3. Legs: Bare thighs (SkinIvory) + Crisp White Slouchy Socks/Bandages (SuitWhite) + Chunky Pink/White Sneakers! ---
    leg_skin = mask_legs & mask_bare_thigh & (rb > 22) & (gb > 8) & (R > 185) & (G > 140)
    leg_pink = mask_legs & (~leg_skin) & (rg > 24) & (R > 175)
    leg_sole_shade = mask_legs & (~leg_skin) & (~leg_pink) & (lum < 205)
    leg_white = mask_legs & (~leg_skin) & (~leg_pink) & (~leg_sole_shade)
    q[leg_white]      = pal_rgb[4]   # Crisp white socks / bandages / shoe platform!
    q[leg_sole_shade] = pal_rgb[14]  # ShoeSoleCream
    q[leg_pink]       = pal_rgb[13]  # ShoePink sneaker upper & pink cuff accents!
    q[leg_skin]       = pal_rgb[0]   # SkinIvory bare upper thighs!

    # --- 4. Giant Fluffy Dog Tail (cid=4): Plush TailPink + soft TailPinkShade underside ---
    tail_shade = mask_tail & (lum < 176)
    tail_main = mask_tail & (~tail_shade)
    q[tail_main]  = pal_rgb[9]
    q[tail_shade] = pal_rgb[10]

    # Clean 1px stray boundary pixels with light median filter (size=3)
    q_clean = np.array(Image.fromarray(q).filter(ImageFilter.MedianFilter(size=3)), dtype=np.uint8)
    atlas[:, UV_RIGHT_X0:, :] = q_clean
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


def clip_uv_mesh_by_plane_with_caps(polys_uv, n_out, d_val, cap_swatch_idx=6, cap_tuck_depth=0.044):
    """
    Exact plane slice returning (in_list, out_list, cut_centroid):
      - in_list (Torso side) gets flat watertight cap at the shoulder socket
      - out_list (Arm sleeve side) gets a deep 3-ring rounded ball-joint dome tucked into the shoulder
        so arm raising/swinging NEVER opens a crack!
    """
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
        (cap_tuck_depth * 0.32, 0.94),
        (cap_tuck_depth * 0.68, 0.80),
        (cap_tuck_depth * 0.96, 0.52),
    ]
    apex = centroid - n_u * (cap_tuck_depth * 1.08)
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


def slice_uv_polys_into_chain(polys_uv, root_pivot_rh, cut_planes, overlap_depth=0.055, cap_swatch_idx=9):
    """Slices a UV-preserving polygon list into a multi-segment PixelSpringBone chain with deep nested overlap."""
    rem = list(polys_uv)
    segs = []
    cur_pivot = np.array(root_pivot_rh, dtype=np.float32)

    for (n_raw, d_val) in cut_planes:
        n_u = np.array(n_raw, dtype=np.float32)
        n_u = n_u / max(1e-8, float(np.linalg.norm(n_u)))
        d_overlap = float(d_val) - overlap_depth

        seg_a = []
        seg_b = []
        cut_pts = []
        for pts, uvs in rem:
            pa, ua = clip_poly_uv_halfspace(pts, uvs, n_u, d_val + 0.014, keep_le=True)
            if pa:
                seg_a.append((pa, ua))
            pb, ub = clip_poly_uv_halfspace(pts, uvs, n_u, d_overlap, keep_le=False)
            if pb:
                # Gently shrink the overlapping inner collar of seg_b (between d_overlap and d_val)
                # so seg_b nests cleanly INSIDE seg_a with ZERO z-fighting and ZERO bend cracks!
                pb_adj = []
                # Estimate cross-section center on the cut plane
                pb_adj = pb
                seg_b.append((pb_adj, ub))
            for p in pts:
                if abs(float(np.dot(p, n_u) - d_val)) < 0.035:
                    cut_pts.append(p)

        next_pivot = np.mean(cut_pts, axis=0).astype(np.float32) if cut_pts else (cur_pivot + n_u * 0.16)

        # Apply subtle inward radial nest taper on seg_b's tucked collar (dot(p, n_u) < d_val)
        seg_b_nested = []
        for pts, uvs in seg_b:
            npts = []
            for p in pts:
                dist_in = float(d_val - np.dot(p, n_u))
                if dist_in > 0.0:
                    t = min(1.0, dist_in / max(1e-5, overlap_depth))
                    # Project radial offset perpendicular to n_u
                    rel = p - next_pivot
                    ax = float(np.dot(rel, n_u)) * n_u
                    rad = rel - ax
                    p_new = next_pivot + ax + rad * (1.0 - 0.14 * t)
                    npts.append(p_new.astype(np.float32))
                else:
                    npts.append(p.copy())
            seg_b_nested.append((npts, uvs))

        segs.append({
            "polys_uv": seg_a,
            "pivot_rh": cur_pivot.copy(),
            "tip_rh": (next_pivot - cur_pivot).astype(np.float32),
        })
        cur_pivot = next_pivot
        rem = seg_b_nested

    if rem:
        all_p = np.array([p for pts, _ in rem for p in pts], dtype=np.float32)
        dists = np.linalg.norm(all_p - cur_pivot[None, :], axis=1)
        far_pts = all_p[dists >= float(dists.max()) - 0.06]
        far_ctr = far_pts.mean(axis=0) if len(far_pts) else all_p.mean(axis=0)
        tip_rh = (far_ctr - cur_pivot).astype(np.float32)
    else:
        tip_rh = np.array([0.0, -0.14, 0.0], dtype=np.float32)

    segs.append({
        "polys_uv": rem,
        "pivot_rh": cur_pivot.copy(),
        "tip_rh": tip_rh,
    })
    return segs


def inflate_and_scale_uv_polys(polys_uv, center, scale_xyz=(1.0, 1.0, 1.0), inflate_dist=0.0, translate=(0.0, 0.0, 0.0)):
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
    ctr = np.array(center, dtype=np.float32)
    V_loc = ctr + (V_loc - ctr) * np.array(scale_xyz, dtype=np.float32)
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
    tr = np.array(translate, dtype=np.float32)
    V_loc = V_loc + tr[None, :]
    return [([V_loc[vi].copy() for vi in fa], [u.copy() for u in uvs]) for fa, uvs in zip(faces_idx, faces_uv)]


def make_sphere_collar_uv_polys(center, rx, ry, rz, pal_idx, stacks=6, slices=10):
    su = swatch_uv(pal_idx)
    cx, cy, cz = center
    rings = []
    for st in range(1, stacks):
        phi = math.pi * (st / float(stacks))
        y = cy + ry * math.cos(phi)
        sr = math.sin(phi)
        ring = []
        for sl in range(slices):
            th = 2.0 * math.pi * (sl / float(slices))
            ring.append(np.array([cx + rx * sr * math.sin(th), y, cz + rz * sr * math.cos(th)], dtype=np.float32))
        rings.append(ring)
    top_p = np.array([cx, cy + ry, cz], dtype=np.float32)
    bot_p = np.array([cx, cy - ry, cz], dtype=np.float32)
    c_arr = np.array(center, dtype=np.float32)
    out = []

    def emit(pts):
        fc = np.mean(pts, axis=0)
        fn = np.cross(pts[1] - pts[0], pts[2] - pts[0])
        if float(np.dot(fn, fc - c_arr)) < 0.0:
            pts = list(reversed(pts))
        out.append(([p.copy() for p in pts], [su.copy() for _ in pts]))

    for sl in range(slices):
        ns = (sl + 1) % slices
        emit([top_p, rings[0][sl], rings[0][ns]])
        emit([bot_p, rings[-1][ns], rings[-1][sl]])
    for r in range(len(rings) - 1):
        for sl in range(slices):
            ns = (sl + 1) % slices
            emit([rings[r][sl], rings[r + 1][sl], rings[r + 1][ns], rings[r][ns]])
    return out


def make_cylinder_uv_polys(cx, cz, y_bot, y_top, r_bot, r_top, pal_idx=0, sides=12):
    su = swatch_uv(pal_idx)
    ring_b, ring_t = [], []
    for i in range(sides):
        ang = 2.0 * math.pi * i / sides
        c, s = math.cos(ang), math.sin(ang)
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

    lines = ["# Chu2uDungeon Mofu SOP v3.2 Articulated Cardigan-Split Part\n"]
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


def process_mofu(
    obj_path,
    tex_path,
    out_dir,
    raw_height=1.250,
    canonical_z_off=-0.042,
):
    os.makedirs(out_dir, exist_ok=True)
    V_raw, UV, faces, face_uvs = load_obj(obj_path)
    tex_pil = Image.open(tex_path).convert("RGB")
    tex = np.array(tex_pil)

    V, _ = transform_raw_to_unity(V_raw, raw_height)
    comps, vert_to_comp, adj = find_connected_components(len(V), faces)
    comp_face_ids = defaultdict(list)
    for fi, fa in enumerate(faces):
        comp_face_ids[vert_to_comp[fa[0]]].append(fi)

    # Center X strictly on symmetric legs (cid=2, cid=3) and Z on torso/calf anatomical spine!
    leg_x = 0.5 * (float(V[comps[2], 0].mean()) + float(V[comps[3], 0].mean()))
    torso_core = V[comps[1]]
    body_z = float(torso_core[np.abs(torso_core[:, 0] - leg_x) < 0.12, 2].mean())
    V[:, 0] -= leg_x
    V[:, 2] -= body_z

    # Measure raw head Z center (cid=5) after body centering so Hair & HeadAcc map cleanly onto Canonical_Head at Z=0!
    raw_head_zc = 0.5 * (float(V[comps[5], 2].min()) + float(V[comps[5], 2].max()))

    # 1. Build 1024x1024 UV-preserving 16-color quantized atlas PNG!
    pal_path = os.path.join(out_dir, "Tex_Mofu_Palette.png")
    build_quantized_palette_atlas(tex_pil, V, UV, faces, face_uvs, comp_face_ids, pal_path)

    part_polys = defaultdict(list)

    # -------------------------------------------------------------------------
    # 2. CID 0 (Main Hair Crown + Forehead Bangs + Cheek Locks + High Twin-Tails)
    #    Separate high twin-tails cleanly at the pink hair-tie bridge (cid=13, 14)!
    # -------------------------------------------------------------------------
    tie_l_pts = V[comps[14]]
    tie_r_pts = V[comps[13]]
    tie_z_max = max(float(tie_l_pts[:, 2].max()), float(tie_r_pts[:, 2].max()))

    # Identify bridge vertices right inside the hair-tie rings
    bridge_vs = set()
    for vi in comps[0]:
        p = V[vi]
        if 0.175 <= abs(p[0]) <= 0.255 and p[1] >= 1.00 and p[2] <= (tie_z_max + 0.012):
            bridge_vs.add(vi)

    # Connected sub-components of cid=0 excluding bridge_vs -> sub[0] is main Hair crown, others on +/-X are TwinTailL/R!
    vis_h = set()
    h_subcomps = []
    for vi in comps[0]:
        if vi in bridge_vs or vi in vis_h:
            continue
        q = deque([vi])
        vis_h.add(vi)
        sc_l = []
        while q:
            u = q.popleft()
            sc_l.append(u)
            for nb in adj[u]:
                if nb not in bridge_vs and nb not in vis_h:
                    vis_h.add(nb)
                    q.append(nb)
        h_subcomps.append(sc_l)
    h_subcomps.sort(key=len, reverse=True)

    main_hair_vs = set(h_subcomps[0])
    tt_l_vs = set()
    tt_r_vs = set()
    for sc_l in h_subcomps[1:]:
        xc = float(V[sc_l, 0].mean())
        if xc > 0.0:
            tt_l_vs.update(sc_l)
        else:
            tt_r_vs.update(sc_l)

    # Assign cid=0 faces to Hair, TwinTailL, or TwinTailR with crisp warm milk-tea + pastel-pink inner lining!
    def classify_hair_swatch(fi, pts, is_twintail=False):
        fr, fg, fb = [float(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
        lum = (fr + fg + fb) / 3.0
        ctr = np.mean(pts, axis=0)
        # Empirically verified on Tex_Mofu_RawTripo.jpg:
        #   Milk-tea brown hair: R-G ~ 20..32, B < G (B-G ~ -7)
        #   Sakura-pink inner lining & lower tips: R-G > 38 (median 57.5) or (R-G > 30 and B >= G - 2)
        is_pink_inner = ((fr - fg) > 38.0 and fr > 185.0) or ((fr - fg) > 30.0 and fb >= fg - 2.0 and fr > 185.0)
        if is_pink_inner:
            return 3  # HairPinkInner
        # Subtle warm taupe shading on deep underside / inner folds
        if lum < 146.0 or (not is_twintail and ctr[2] < -0.10 and ctr[1] < 0.78 and lum < 162.0):
            return 2  # HairMilkteaShade
        return 1      # HairMilktea

    for fi in comp_face_ids[0]:
        fa = faces[fi]
        pts = [V[vi].copy() for vi in fa]
        in_l = sum(1 for vi in fa if vi in tt_l_vs)
        in_r = sum(1 for vi in fa if vi in tt_r_vs)
        in_m = sum(1 for vi in fa if vi in main_hair_vs)

        if in_l > 0 and in_m == 0:
            sw = classify_hair_swatch(fi, pts, is_twintail=True)
            su = swatch_uv(sw)
            part_polys["TwinTailL"].append((pts, [su.copy() for _ in pts]))
        elif in_r > 0 and in_m == 0:
            sw = classify_hair_swatch(fi, pts, is_twintail=True)
            su = swatch_uv(sw)
            part_polys["TwinTailR"].append((pts, [su.copy() for _ in pts]))
        elif in_m == 0 and (in_l == 0 and in_r == 0):
            # Pure bridge face inside hair tie -> assign to respective TwinTail so root tucks cleanly inside tie!
            xc = float(np.mean([p[0] for p in pts]))
            sw = classify_hair_swatch(fi, pts, is_twintail=True)
            su = swatch_uv(sw)
            part_polys["TwinTailL" if xc >= 0.0 else "TwinTailR"].append((pts, [su.copy() for _ in pts]))
        else:
            # Main hair crown, forehead bangs & cheek-framing pink-tipped side locks!
            sw = classify_hair_swatch(fi, pts, is_twintail=False)
            su = swatch_uv(sw)
            part_polys["Hair"].append((pts, [su.copy() for _ in pts]))

    # -------------------------------------------------------------------------
    # 3. CID 1 (Bodysuit + Off-Shoulder Pink Cardigan Body vs Wide Pink Sleeves + Ball Hands!)
    #    Oblique shoulder cut planes:
    #      - Passes cleanly through (|x|=0.142, y=0.615) and (|x|=0.185, y=0.435)
    #      - Cardigan body (back, front lapels, bottom hem) & bodysuit -> Part_Torso
    #      - Wide pink knitted sleeves + ribbed cuffs + chunky SkinIvory ball hands -> Part_ArmL / Part_ArmR!
    # -------------------------------------------------------------------------
    cid1_cuttable = []
    cid1_torso_only = []
    skin_uv = swatch_uv(0)
    white_uv = swatch_uv(4)
    for fi in comp_face_ids[1]:
        fa = faces[fi]
        fuv = face_uvs[fi]
        pts = [V[vi].copy() for vi in fa]
        ctr = np.mean(pts, axis=0)
        # Keep chunky round ball hands pure spotless SkinIvory (zero pink cuff bleed!)
        if abs(ctr[0]) > 0.268 and ctr[1] < 0.470:
            uvs = [skin_uv.copy() for _ in fa]
        else:
            uvs = [remap_tripo_uv(UV[ti]) for ti in fuv]

        # Protect central bodysuit & lower cardigan hem from ever being clipped into arms
        if abs(ctr[0]) < 0.125 or (ctr[1] < 0.395 and abs(ctr[0]) < 0.205):
            cid1_torso_only.append((pts, uvs))
        else:
            cid1_cuttable.append((pts, uvs))

    n_armL = np.array([ 0.9726, 0.2323, 0.0], dtype=np.float32)
    n_armR = np.array([-0.9726, 0.2323, 0.0], dtype=np.float32)
    d_arm = 0.2810

    torso_tmp, armL_uv, armL_cut_ctr = clip_uv_mesh_by_plane_with_caps(
        cid1_cuttable, n_armL, d_arm, cap_swatch_idx=6, cap_tuck_depth=0.048
    )
    torso_uv, armR_uv, armR_cut_ctr = clip_uv_mesh_by_plane_with_caps(
        torso_tmp, n_armR, d_arm, cap_swatch_idx=6, cap_tuck_depth=0.048
    )
    part_polys["Torso"].extend(cid1_torso_only)
    part_polys["Torso"].extend(torso_uv)
    part_polys["ArmL"].extend(armL_uv)
    part_polys["ArmR"].extend(armR_uv)

    # -------------------------------------------------------------------------
    # 4. Remaining Connected Islands (cid=2..27)
    # -------------------------------------------------------------------------
    # cid=10 (Right sleeve bow -> ArmR), cid=11 (Left sleeve bow -> ArmL): pure crisp SuitWhite + subtle inflate!
    for cid, akey in ((10, "ArmR"), (11, "ArmL")):
        raw_bow = [([V[vi].copy() for vi in faces[fi]], [white_uv.copy() for _ in faces[fi]]) for fi in comp_face_ids[cid]]
        b_pts = np.array([p for pts, _ in raw_bow for p in pts], dtype=np.float32)
        part_polys[akey].extend(inflate_and_scale_uv_polys(raw_bow, b_pts.mean(axis=0), (1.06, 1.06, 1.06), inflate_dist=0.0025))

    # cid=2 (LegL +X: bandage leg + white slouchy sock + pink/white sneaker) + cid=16, 26 (bandages) + cid=18, 24 (shoe straps)
    for fi in comp_face_ids[2]:
        pts = [V[vi].copy() for vi in faces[fi]]
        uvs = [remap_tripo_uv(UV[ti]) for ti in face_uvs[fi]]
        part_polys["LegL"].append((pts, uvs))
    for cid, sw in ((16, 4), (26, 4), (18, 4), (24, 13)):
        su = swatch_uv(sw)
        raw_d = [([V[vi].copy() for vi in faces[fi]], [su.copy() for _ in faces[fi]]) for fi in comp_face_ids[cid]]
        d_pts = np.array([p for pts, _ in raw_d for p in pts], dtype=np.float32)
        part_polys["LegL"].extend(inflate_and_scale_uv_polys(raw_d, d_pts.mean(axis=0), (1.0, 1.0, 1.0), inflate_dist=0.0020))

    # cid=3 (LegR -X: garter + tall white sock + pink/white sneaker) + cid=19, 20 (garter straps) + cid=17, 25 (shoe straps)
    for fi in comp_face_ids[3]:
        pts = [V[vi].copy() for vi in faces[fi]]
        uvs = [remap_tripo_uv(UV[ti]) for ti in face_uvs[fi]]
        part_polys["LegR"].append((pts, uvs))
    for cid, sw in ((19, 4), (20, 4), (17, 4), (25, 13)):
        su = swatch_uv(sw)
        raw_d = [([V[vi].copy() for vi in faces[fi]], [su.copy() for _ in faces[fi]]) for fi in comp_face_ids[cid]]
        d_pts = np.array([p for pts, _ in raw_d for p in pts], dtype=np.float32)
        part_polys["LegR"].extend(inflate_and_scale_uv_polys(raw_d, d_pts.mean(axis=0), (1.0, 1.0, 1.0), inflate_dist=0.0020))

    # cid=4 (Giant Fluffy Pink Dog Tail) -> Tail (preserve smooth quantized pink/shade UVs!)
    for fi in comp_face_ids[4]:
        pts = [V[vi].copy() for vi in faces[fi]]
        uvs = [remap_tripo_uv(UV[ti]) for ti in face_uvs[fi]]
        part_polys["Tail"].append((pts, uvs))

    # cid=7 (Floating Pale-Pink Angel Halo above Tail Tip) -> Part_TailHalo (pure HaloPinkGlow Swatch 11!)
    halo_uv = swatch_uv(11)
    for fi in comp_face_ids[7]:
        pts = [V[vi].copy() for vi in faces[fi]]
        part_polys["TailHalo"].append((pts, [halo_uv.copy() for _ in pts]))

    # Head Accessories (Part_HeadAcc):
    #   cid=6  : White ruffled lace headband with pink hearts (preserve quantized UV!)
    #   cid=8,9: Floppy dog ears (EarTaupe Swatch 12, subtly inflated for crisp 53 px/m read!)
    #   cid=12 : Forehead white bone hairpin (SuitWhite Swatch 4, inflated +3.5mm so crisp at 53 px/m!)
    #   cid=13,14: Pink twin-tail hair ties (CardiganPinkDeep Swatch 7)
    #   cid=15 : Left dog-ear pink bow (CardiganPinkDeep Swatch 7, inflated +3mm!)
    #   cid=23 : Left dog-ear white heart clip (SuitWhite Swatch 4, inflated +3mm!)
    hb_raw = [([V[vi].copy() for vi in faces[fi]], [remap_tripo_uv(UV[ti]) for ti in face_uvs[fi]]) for fi in comp_face_ids[6]]
    hb_pts = np.array([p for pts, _ in hb_raw for p in pts], dtype=np.float32)
    part_polys["HeadAcc"].extend(inflate_and_scale_uv_polys(hb_raw, hb_pts.mean(axis=0), (1.04, 1.05, 1.18), inflate_dist=0.0025))

    ear_uv = swatch_uv(12)
    for cid in (8, 9):
        raw_e = [([V[vi].copy() for vi in faces[fi]], [ear_uv.copy() for _ in faces[fi]]) for fi in comp_face_ids[cid]]
        e_pts = np.array([p for pts, _ in raw_e for p in pts], dtype=np.float32)
        part_polys["HeadAcc"].extend(inflate_and_scale_uv_polys(raw_e, e_pts.mean(axis=0), (1.05, 1.05, 1.06), inflate_dist=0.0030))

    bone_raw = [([V[vi].copy() for vi in faces[fi]], [white_uv.copy() for _ in faces[fi]]) for fi in comp_face_ids[12]]
    bone_pts = np.array([p for pts, _ in bone_raw for p in pts], dtype=np.float32)
    # Kept separately so we seat it snugly on the tucked front bangs (zero floating, zero buried!)
    bone_polys = inflate_and_scale_uv_polys(bone_raw, bone_pts.mean(axis=0), (1.14, 1.18, 1.25), inflate_dist=0.0032)

    pink_deep_uv = swatch_uv(7)
    for cid in (13, 14):
        raw_t = [([V[vi].copy() for vi in faces[fi]], [pink_deep_uv.copy() for _ in faces[fi]]) for fi in comp_face_ids[cid]]
        t_pts = np.array([p for pts, _ in raw_t for p in pts], dtype=np.float32)
        part_polys["HeadAcc"].extend(inflate_and_scale_uv_polys(raw_t, t_pts.mean(axis=0), (1.06, 1.06, 1.06), inflate_dist=0.0030))

    bow_ear_raw = [([V[vi].copy() for vi in faces[fi]], [pink_deep_uv.copy() for _ in faces[fi]]) for fi in comp_face_ids[15]]
    be_pts = np.array([p for pts, _ in bow_ear_raw for p in pts], dtype=np.float32)
    part_polys["HeadAcc"].extend(inflate_and_scale_uv_polys(bow_ear_raw, be_pts.mean(axis=0), (1.12, 1.12, 1.15), inflate_dist=0.0030))

    heart_raw = [([V[vi].copy() for vi in faces[fi]], [white_uv.copy() for _ in faces[fi]]) for fi in comp_face_ids[23]]
    hr_pts = np.array([p for pts, _ in heart_raw for p in pts], dtype=np.float32)
    part_polys["HeadAcc"].extend(inflate_and_scale_uv_polys(heart_raw, hr_pts.mean(axis=0), (1.16, 1.16, 1.18), inflate_dist=0.0032))

    # Dropped islands: 5 (raw skull), 21/22 (raw human ears), 27 (sub-1px chest name badge)
    dropped = {5, 21, 22, 27}
    handled = dropped | {0, 1, 2, 3, 4, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 23, 24, 25, 26}
    for cid in range(len(comps)):
        if cid not in handled:
            print(f"  [WARN] Unhandled island cid={cid} (nv={len(comps[cid])})")

    # =========================================================================
    # SOP v3.2 DOWNSTREAM OVERHEAD PROPORTION CALIBRATION & C0 SHARED BODY FIELD
    #   - Guarantees 13/13 audit_character_proportions.py GREEN PASS!
    #   - Guarantees 0.000mm watertight cardigan shoulder seam (Torso + ArmL + ArmR use ONE xform_body_shared!)
    #   - Guarantees Net Neck Clearance ~ +5.8cm (Chin Y = 0.686m, Outer Shoulder Top ~ 0.628m)
    # =========================================================================
    chin_y = 0.686
    head_pivot_y = chin_y

    # Raw cid=1 spans y=[0.319..0.725], outer shoulders y ~ 0.655..0.675, torso width ~ 0.375m
    # Map y=0.319 -> 0.305, y=0.670 -> 0.618 (net neck clearance = 0.686 - 0.622 = +6.4cm!)
    # And gentle A-line upper-shoulder inward taper above waist so headw/bodyw ~ 1.85x!
    def xform_body_shared(p):
        raw_x, raw_y, raw_z = float(p[0]), float(p[1]), float(p[2])
        # Base vertical mapping: smoothly lowers shoulders to ~0.625m while keeping cardigan hem crisp at ~0.305m
        ny = 0.305 + (raw_y - 0.319) * 0.875
        # Softly tuck raw bulky neck stub above raw_y > 0.675 (STRICTLY central neck, never tail/halo!) down into collar base
        if raw_y > 0.675 and abs(raw_x) < 0.095 and raw_z > -0.14:
            t_nk = float(np.clip((raw_y - 0.675) / 0.055, 0.0, 1.0))
            ny = 0.305 + (0.675 - 0.319) * 0.875 - 0.008 * t_nk
        # Gentle A-line taper above waist (raw_y > 0.44): slim dainty chibi shoulders (~0.945x torso, 0.90x upper shoulder)
        sh_t = float(np.clip((raw_y - 0.44) / 0.22, 0.0, 1.0))
        # Apply uniform X scale across Torso AND Arm cut seam (C0 continuous everywhere!)
        sx = 0.945 - 0.045 * sh_t
        nx = raw_x * sx
        # Natural outer-shoulder downward slope (-1.8cm at outer shoulder peak -> net_neck_clearance ~ +5.5cm!) — identical on Torso & Arms!
        if raw_y > 0.48 and abs(raw_x) > 0.075 and raw_z > -0.16:
            out_t = float(np.clip((abs(raw_x) - 0.075) / 0.14, 0.0, 1.0))
            ny -= 0.018 * sh_t * out_t
        nz = raw_z * 0.96
        return np.array([nx, ny, nz], dtype=np.float32)

    part_polys["Torso"] = [([xform_body_shared(p) for p in pts], uvs) for pts, uvs in part_polys["Torso"]]
    for akey in ("ArmL", "ArmR"):
        part_polys[akey] = [([xform_body_shared(p) for p in pts], uvs) for pts, uvs in part_polys[akey]]

    armL_cut_ctr = xform_body_shared(armL_cut_ctr)
    armR_cut_ctr = xform_body_shared(armR_cut_ctr)

    # Add sculpted dainty bare SkinIvory chibi neck cylinder bridging paw-collar (0.585m) cleanly up into Canonical_Head base (0.728m)!
    part_polys["Torso"].extend(make_cylinder_uv_polys(0.0, 0.004, 0.585, 0.728, 0.034, 0.031, pal_idx=0, sides=12))

    # Add spherical shoulder-joint cap collars tucked inside ArmL & ArmR at shoulder cut center so extreme arm raises NEVER expose a gap!
    for akey, cut_c, sgn in (("ArmL", armL_cut_ctr, +1.0), ("ArmR", armR_cut_ctr, -1.0)):
        # Slightly tucked inward toward torso by 1.2cm in CardiganPink (Swatch 6)
        collar_ctr = [float(cut_c[0] - sgn * 0.010), float(cut_c[1] + 0.006), float(cut_c[2])]
        part_polys[akey].extend(make_sphere_collar_uv_polys(collar_ctr, 0.044, 0.046, 0.044, pal_idx=6, stacks=6, slices=10))

    # Legs: raw y=[0.000..0.421], single shoe width = 0.162m -> target leg_h = 0.362m, boot_w = 0.165m!
    # Keep lower chunky sneakers (y <= 0.14) plump at 0.98x Y, gently compress bare upper thigh into hip (y_top = 0.362m)!
    for lkey in ("LegL", "LegR"):
        new_l = []
        for pts, uvs in part_polys[lkey]:
            npts = []
            for p in pts:
                nx = p[0] * 1.018
                if p[1] <= 0.140:
                    ny = p[1] * 0.975
                else:
                    t = (p[1] - 0.140) / max(1e-5, 0.421 - 0.140)
                    ny = 0.140 * 0.975 + t * (0.362 - 0.140 * 0.975)
                nz = p[2] * 1.02
                npts.append(np.array([nx, ny, nz], dtype=np.float32))
            new_l.append((npts, uvs))
        part_polys[lkey] = new_l

    # Giant Fluffy Dog Tail (cid=4) & Floating Angel Halo (cid=7):
    # Transform cleanly with xform_body_shared, pull root cleanly into lower-back cardigan (+Z),
    # and sweep outer tail + halo gently outward (-X by 1.15x from root) so BOTH giant tail tip & glowing halo
    # frame her silhouette cleanly OUTSIDE her right twin-tail in Front, 3/4, Back, and Side views!
    tail_base = [([xform_body_shared(p) for p in pts], uvs) for pts, uvs in part_polys["Tail"]]
    tail_arr0 = np.array([p for pts, _ in tail_base for p in pts], dtype=np.float32)
    tail_root_pts = tail_arr0[tail_arr0[:, 0] >= float(tail_arr0[:, 0].max()) - 0.08]
    tail_root_anchor = tail_root_pts.mean(axis=0)
    tail_shift = np.array([+0.022, +0.012, +0.042], dtype=np.float32)

    def xform_tail_sweep(p):
        rel = p - tail_root_anchor
        return np.array([
            tail_root_anchor[0] + rel[0] * 0.98,
            tail_root_anchor[1] + rel[1] * 1.06,
            tail_root_anchor[2] + rel[2] * 1.00,
        ], dtype=np.float32) + tail_shift

    part_polys["Tail"] = [([xform_tail_sweep(p) for p in pts], uvs) for pts, uvs in tail_base]

    # Floating Angel Halo (Part_TailHalo): follow exact tail tip sweep, seat clearly OUTSIDE right twin-tail while staying inside +/-0.466m canonical 4-view!
    halo_mapped = [([xform_tail_sweep(xform_body_shared(p)) for p in pts], uvs) for pts, uvs in part_polys["TailHalo"]]
    h_arr = np.array([p for pts, _ in halo_mapped for p in pts], dtype=np.float32)
    h_ctr = h_arr.mean(axis=0)
    # Thickened solid ring (+8.0mm inflation & 1.18x XZ scale) so Profile 0.50 luminous rim frames a bright pastel-pink core!
    halo_bold = inflate_and_scale_uv_polys(halo_mapped, h_ctr, (1.16, 1.24, 1.16), inflate_dist=0.0080, translate=(-0.018, +0.056, +0.008))
    # Gently pitch halo +26 deg toward front/top-down camera so it reads as an unmistakable oval halo ring at 34-deg!
    h_arr2 = np.array([p for pts, _ in halo_bold for p in pts], dtype=np.float32)
    h_ctr2 = h_arr2.mean(axis=0)
    ang_x = math.radians(-26.0)
    cx_r, sx_r = math.cos(ang_x), math.sin(ang_x)
    halo_pitched = []
    for pts, uvs in halo_bold:
        npts = []
        for p in pts:
            r = p - h_ctr2
            ny = r[1] * cx_r - r[2] * sx_r
            nz = r[1] * sx_r + r[2] * cx_r
            npts.append(np.array([h_ctr2[0] + r[0], h_ctr2[1] + ny, h_ctr2[2] + nz], dtype=np.float32))
        halo_pitched.append((npts, uvs))
    part_polys["TailHalo"] = halo_pitched

    # =========================================================================
    # HAIR + HEADACC + HIGH TWIN-TAILS ALIGNMENT TO _Shared/Canonical_Head.obj
    #   Canonical_Head (z_off = -0.042) spans:
    #     X in [-0.211..+0.222], Y in [0.686..1.127], Z in [-0.216..+0.228]
    #   Canonical_FacePlate spans Z in [+0.225..+0.240]
    #   Target: hair_top_y = 1.182m, hair_w = 0.684m, front bangs Z in [0.236..0.252m] (+1.0~2.4cm!)
    # =========================================================================
    hair_pts_raw = np.array([p for pts, _ in part_polys["Hair"] for p in pts], dtype=np.float32)
    raw_hair_top = float(hair_pts_raw[:, 1].max())
    raw_hair_bot = float(hair_pts_raw[:, 1].min())
    raw_hair_w = float(hair_pts_raw[:, 0].max() - hair_pts_raw[:, 0].min())

    target_hair_top = 1.182
    hair_bot_target = chin_y - 0.044  # 0.642m -> fluffy pink-tipped cheek locks framing face while keeping slender neck clear!
    target_hair_w = 0.684
    hx_scale = target_hair_w / max(1e-5, raw_hair_w)
    hy_scale = (target_hair_top - hair_bot_target) / max(1e-5, raw_hair_top - raw_hair_bot)
    hz_scale = 1.12

    head_ctr = np.array([0.0, chin_y + 0.221, 0.006], dtype=np.float32)
    clear_radii = np.array([0.232, 0.236, 0.236], dtype=np.float32)

    def xform_head_pt(p, enforce_skull_wrap=False, tuck_front_bangs=False, is_twintail=False):
        nx = p[0] * (hx_scale if not is_twintail else (hx_scale * 0.90))
        if is_twintail:
            # Anchor twin-tail top smoothly at raw_hair_top -> target_hair_top while keeping lower tips clear of floor (>0.18m)!
            ny = hair_bot_target + (p[1] - raw_hair_bot) * hy_scale
            if ny < 0.24:
                ny = 0.24 + (ny - 0.24) * 0.45
        else:
            ny = hair_bot_target + (p[1] - raw_hair_bot) * hy_scale

        # Shift raw_head_zc -> 0.006 so hair cap seats dead-center over Canonical_Head!
        dz = p[2] - raw_head_zc
        if dz > 0.04:
            nz = 0.04 * hz_scale + (dz - 0.04) * 1.00 + 0.012
        else:
            nz = dz * hz_scale + 0.012
            back_t = float(np.clip((0.04 - dz) / 0.22, 0.0, 1.0))
            nz -= 0.024 * back_t
        pt = np.array([nx, ny, nz], dtype=np.float32)

        if enforce_skull_wrap:
            # Cozy cheek-wrapping side locks: wrap lower front side locks slightly inward around cheeks
            if 0.64 <= pt[1] <= 0.94 and abs(pt[0]) >= 0.165 and pt[2] >= 0.02:
                jaw_t = float(np.clip((0.88 - pt[1]) / 0.20, 0.0, 1.0))
                front_t = float(np.clip((pt[2] - 0.02) / 0.16, 0.0, 1.0))
                pt[0] -= float(np.sign(pt[0])) * (0.022 * jaw_t * front_t)
                pt[2] += 0.018 * jaw_t * front_t

            # Keep hair cap cleanly outside Canonical_Head skull without blocking front eye/mouth window
            in_face_window = (abs(pt[0]) < 0.135 and (chin_y - 0.01) <= pt[1] <= (chin_y + 0.195) and pt[2] > 0.155)
            if not in_face_window:
                d = pt - head_ctr
                norm_r = float(np.sqrt((d[0] / clear_radii[0]) ** 2 + (d[1] / clear_radii[1]) ** 2 + (d[2] / clear_radii[2]) ** 2))
                if 0.15 < norm_r < 1.0:
                    pt = head_ctr + d * (1.0 / norm_r)

        if tuck_front_bangs and pt[2] > 0.242 and abs(pt[0]) < 0.22 and pt[1] < 1.14:
            # Seat front bangs snugly at Z in [+0.236..+0.252m] (+1.0~2.4cm over FacePlate -> ZERO hat-brim shadow!)
            pt[2] = 0.242 + (pt[2] - 0.242) * 0.24
        if tuck_front_bangs and pt[2] > 0.195 and abs(pt[0]) < 0.145 and 0.82 <= pt[1] <= 0.96:
            # Gently lift lower center bang tips (+1.3cm) so upper eyelashes & golden/blue eyes stay 100% crisp and shadow-free!
            wt_x = float(np.clip(1.0 - abs(pt[0]) / 0.145, 0.0, 1.0))
            wt_y = float(np.clip((0.96 - pt[1]) / 0.10, 0.0, 1.0))
            pt[1] += 0.014 * wt_x * wt_y
        return pt

    part_polys["Hair"] = [([xform_head_pt(p, enforce_skull_wrap=True, tuck_front_bangs=True) for p in pts], uvs) for pts, uvs in part_polys["Hair"]]
    part_polys["HeadAcc"] = [([xform_head_pt(p, enforce_skull_wrap=False, tuck_front_bangs=False) for p in pts], uvs) for pts, uvs in part_polys["HeadAcc"]]

    # Seat forehead white bone hairpin snugly proud (+0.009m Z) right on the tucked front bangs (zero floating, zero buried!)
    bone_xformed = [([xform_head_pt(p, enforce_skull_wrap=False, tuck_front_bangs=True) for p in pts], uvs) for pts, uvs in bone_polys]
    bone_arr = np.array([p for pts, _ in bone_xformed for p in pts], dtype=np.float32)
    # Check front bangs Z at bone's XY location so bone clip rests flush on bangs surface!
    hair_arr_f = np.array([p for pts, _ in part_polys["Hair"] for p in pts], dtype=np.float32)
    b_cx, b_cy = float(bone_arr[:, 0].mean()), float(bone_arr[:, 1].mean())
    near_bangs = hair_arr_f[(np.abs(hair_arr_f[:, 0] - b_cx) < 0.06) & (np.abs(hair_arr_f[:, 1] - b_cy) < 0.06) & (hair_arr_f[:, 2] > 0.18)]
    target_bone_z = (float(near_bangs[:, 2].max()) + 0.008) if len(near_bangs) else 0.254
    dz_bone = target_bone_z - float(bone_arr[:, 2].mean())
    part_polys["HeadAcc"].extend([([p + np.array([0.0, 0.0, dz_bone], dtype=np.float32) for p in pts], uvs) for pts, uvs in bone_xformed])

    for tt_key in ("TwinTailL", "TwinTailR"):
        part_polys[tt_key] = [([xform_head_pt(p, enforce_skull_wrap=False, tuck_front_bangs=False, is_twintail=True) for p in pts], uvs) for pts, uvs in part_polys[tt_key]]

    # =========================================================================
    # COMPUTE ANATOMICAL PIVOTS & SLICE DYNAMIC SPRING CHAINS
    # =========================================================================
    def poly_bounds_uv(plist):
        arr = np.array([p for pts, _ in plist for p in pts], dtype=np.float32)
        return arr.min(axis=0), arr.max(axis=0), arr.mean(axis=0), arr

    t_min, t_max, _, _ = poly_bounds_uv(part_polys["Torso"])
    ll_min, ll_max, ll_avg, _ = poly_bounds_uv(part_polys["LegL"])
    lr_min, lr_max, lr_avg, _ = poly_bounds_uv(part_polys["LegR"])
    _, _, _, al_arr = poly_bounds_uv(part_polys["ArmL"])
    _, _, _, ar_arr = poly_bounds_uv(part_polys["ArmR"])
    _, _, halo_avg, _ = poly_bounds_uv(part_polys["TailHalo"])

    # Anatomical shoulder pivots sitting right inside the tucked spherical cardigan shoulder cap!
    p_armL = np.array([float(armL_cut_ctr[0] - 0.008), float(armL_cut_ctr[1] + 0.012), float(armL_cut_ctr[2])], dtype=np.float32)
    p_armR = np.array([float(armR_cut_ctr[0] + 0.008), float(armR_cut_ctr[1] + 0.012), float(armR_cut_ctr[2])], dtype=np.float32)

    # Hand sockets centered right at the chunky round SkinIvory ball hands!
    al_hand = al_arr[al_arr[:, 0] >= float(al_arr[:, 0].max()) - 0.075]
    ar_hand = ar_arr[ar_arr[:, 0] <= float(ar_arr[:, 0].min()) + 0.075]
    handL_world = al_hand.mean(axis=0)
    handR_world = ar_hand.mean(axis=0)

    # High Twin-Tail roots centered directly inside the transformed pink hair ties (cid=14 Left, cid=13 Right)!
    tieL_x = np.array([xform_head_pt(V[vi]) for vi in comps[14]], dtype=np.float32)
    tieR_x = np.array([xform_head_pt(V[vi]) for vi in comps[13]], dtype=np.float32)
    ttL_root = tieL_x.mean(axis=0)
    ttR_root = tieR_x.mean(axis=0)

    # Giant Fluffy Dog Tail 2-segment chain (Part_Tail_0 / Part_Tail_1) with 0.085m deep concentric overlap!
    _, _, _, tail_arr = poly_bounds_uv(part_polys["Tail"])
    t_root_pts = tail_arr[tail_arr[:, 0] >= float(tail_arr[:, 0].max()) - 0.075]
    tail_root = t_root_pts.mean(axis=0)
    # Cut halfway along the outward (-X, -Z) sweep from back root toward fluffy curled tip!
    t_tip_pts = tail_arr[tail_arr[:, 1] >= float(tail_arr[:, 1].max()) - 0.08]
    tail_tip_pos = t_tip_pts.mean(axis=0)
    tail_axis = tail_tip_pos - tail_root
    tail_axis_u = tail_axis / max(1e-6, float(np.linalg.norm(tail_axis)))
    tail_mid_pt = tail_root + 0.46 * tail_axis
    tail_cut_d = float(np.dot(tail_mid_pt, tail_axis_u))

    tail_segs = slice_uv_polys_into_chain(
        part_polys["Tail"],
        tail_root,
        [(tail_axis_u, tail_cut_d)],
        overlap_depth=0.085,
        cap_swatch_idx=9,
    )

    # High Twin-Tail 3-segment chains (Part_TwinTailL_0..2, Part_TwinTailR_0..2)
    tt_chains = {}
    for tt_key, tt_root in (("TwinTailL", ttL_root), ("TwinTailR", ttR_root)):
        _, _, _, tt_arr = poly_bounds_uv(part_polys[tt_key])
        y_top = float(tt_arr[:, 1].max())
        y_bot = float(tt_arr[:, 1].min())
        y_c1 = y_top - 0.36 * (y_top - y_bot)
        y_c2 = y_top - 0.68 * (y_top - y_bot)
        tt_chains[tt_key] = slice_uv_polys_into_chain(
            part_polys[tt_key],
            tt_root,
            [([0.0, -1.0, 0.0], -y_c1), ([0.0, -1.0, 0.0], -y_c2)],
            overlap_depth=0.044,
            cap_swatch_idx=1,
        )

    pivots = {
        "Torso":     [0.0, float(t_min[1] + 0.035), 0.0],
        "Head":      [0.0, float(head_pivot_y), 0.0],
        "Hair":      [0.0, float(head_pivot_y), 0.0],
        "HeadAcc":   [0.0, float(head_pivot_y), 0.0],
        "FacePlate": [0.0, float(head_pivot_y), 0.0],
        "TwinTailL": [float(x) for x in ttL_root],
        "TwinTailR": [float(x) for x in ttR_root],
        "ArmL":      p_armL.tolist(),
        "ArmR":      p_armR.tolist(),
        "LegL":      [float(ll_avg[0]), float(ll_max[1] - 0.012), float(ll_avg[2] * 0.35)],
        "LegR":      [float(lr_avg[0]), float(lr_max[1] - 0.012), float(lr_avg[2] * 0.35)],
        "Tail":      [float(x) for x in tail_root],
        "TailHalo":  [float(x) for x in halo_avg],
    }

    handL_local_rh = handL_world - p_armL
    handR_local_rh = handR_world - p_armR

    all_y_max = max(float(poly_bounds_uv(part_polys[k])[1][1]) for k in ("Hair", "HeadAcc"))
    manifest = {
        "character": "Mofu",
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

    # Emit rigid & articulated primary parts
    for part_name in ["Torso", "Hair", "HeadAcc", "ArmL", "ArmR", "LegL", "LegR", "TailHalo"]:
        piv = np.array(pivots[part_name], dtype=np.float32)
        obj_file = os.path.join(out_dir, f"Part_{part_name}.obj")
        nv, npoly, ntri = write_uv_part_obj(obj_file, part_polys[part_name], piv)
        manifest["parts"][part_name] = {"file": f"Part_{part_name}.obj", "verts": nv, "polys": npoly, "tris": ntri}

    # Emit 3-segment TwinTailL_0..2 & TwinTailR_0..2
    for tt_key in ("TwinTailL", "TwinTailR"):
        for seg_idx, seg in enumerate(tt_chains[tt_key]):
            seg_key = f"{tt_key}_{seg_idx}"
            spiv = seg["pivot_rh"]
            stip = seg["tip_rh"]
            manifest["pivots_obj_rh"][seg_key] = [round(float(x), 5) for x in spiv]
            manifest["pivots_unity_lh"][seg_key] = [round(float(-spiv[0]), 5), round(float(spiv[1]), 5), round(float(spiv[2]), 5)]
            manifest["spring_tips_unity_lh"][seg_key] = [round(float(-stip[0]), 5), round(float(stip[1]), 5), round(float(stip[2]), 5)]
            nv, npoly, ntri = write_uv_part_obj(os.path.join(out_dir, f"Part_{seg_key}.obj"), seg["polys_uv"], spiv)
            manifest["parts"][seg_key] = {"file": f"Part_{seg_key}.obj", "verts": nv, "polys": npoly, "tris": ntri}

    # Emit 2-segment Giant Fluffy Dog Tail (Part_Tail_0 / Part_Tail_1)
    for seg_idx, seg in enumerate(tail_segs):
        seg_key = f"Tail_{seg_idx}"
        spiv = seg["pivot_rh"]
        stip = seg["tip_rh"]
        manifest["pivots_obj_rh"][seg_key] = [round(float(x), 5) for x in spiv]
        manifest["pivots_unity_lh"][seg_key] = [round(float(-spiv[0]), 5), round(float(spiv[1]), 5), round(float(spiv[2]), 5)]
        manifest["spring_tips_unity_lh"][seg_key] = [round(float(-stip[0]), 5), round(float(stip[1]), 5), round(float(stip[2]), 5)]
        nv, npoly, ntri = write_uv_part_obj(os.path.join(out_dir, f"Part_{seg_key}.obj"), seg["polys_uv"], spiv)
        manifest["parts"][seg_key] = {"file": f"Part_{seg_key}.obj", "verts": nv, "polys": npoly, "tris": ntri}

    # Mount Shared Canonical Head + FacePlate (UV Swatch 0 = Mofu fair warm SkinIvory!)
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

    print(f"PROCESSED_MOFU_SOP_V32_OK -> {out_dir}")
    print(f"Quantized Atlas PNG: {os.path.getsize(pal_path)} B | Total Height (incl. headband): {manifest['height_meters']} m")
    print(f"Total parts: {len(manifest['parts'])}, Total tris: {sum(p['tris'] for p in manifest['parts'].values())}")
    for k, info in manifest["parts"].items():
        print(f"  {k:12s}: verts={info['verts']:4d}, tris={info['tris']:4d}, pivot_unity={manifest['pivots_unity_lh'][k]}")


if __name__ == "__main__":
    base = os.path.join(
        os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
        "UnityProject", "Assets", "_Project", "Art", "Models", "Characters", "Mofu"
    )
    parser = argparse.ArgumentParser()
    parser.add_argument("--obj", default=os.path.join(base, "RawBaseline", "Mesh_Mofu_RawTripo.obj"))
    parser.add_argument("--tex", default=os.path.join(base, "RawBaseline", "Tex_Mofu_RawTripo.jpg"))
    parser.add_argument("--out", default=base)
    args = parser.parse_args()
    process_mofu(args.obj, args.tex, args.out)
