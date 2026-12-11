#!/usr/bin/env python3
"""
Tripo Smart Mesh P2 -> Articulated UV-Preserving 16-Color Quantized Chibi Pipeline for Liko (莉蔻 · 27期 · 不戴帽官方设定).

SOP v3.1 Architecture:
  1. Preserves Tripo's exact UVs on all detailed painted surfaces (hair orange inner streaks & left-bang
     orange braid, black/orange tall bunny ears, crisp white off-shoulder ruffled blouse + bunny brooch,
     orange plush bunny crossbody pouch with tiny dot-eye face, belted charcoal shorts + orange side laces,
     and chunky black platform combat boots) while pixel-quantizing Tex_Liko_RawTripo.jpg STRICTLY to a
     curated 16-color flat toon palette with per-part restricted sub-palettes (ZERO baked lighting, ZERO
     skin bleed on white sleeves/blouse, ZERO sub-pixel noise).
  2. Packs Tex_Liko_Palette.png (1024x1024, FilterMode.Point):
       - u in [0.0000 .. 0.0625]: pure Swatch 0 SkinIvory (Canonical_Head UV u=0.03125 works automatically!)
       - u in [0.0625 .. 0.1250]: 16 solid pure swatches for rigid/capped parts
       - u in [0.1250 .. 1.0000]: per-island restricted-palette quantized crisp toon atlas
  3. Mounts _Shared/Canonical_Head.obj + _Shared/Canonical_FacePlate.obj with snug forehead bangs (+1..2cm),
     enlarged chunky right-forehead carrot hairclip (+green leaves) in Part_HeadAcc (_StencilRef=0),
     symmetrical upright black-orange bunny ears (Part_EarL, Part_EarR) with PixelSpringBone tips, and a
     2-segment UV-preserving flowing back-hair curtain (Part_Tail_0, Part_Tail_1) with vivid orange inner
     streaks hung from HeadPivot (tailAsBackHair: true, centered X=0, 7.5cm segment overlap, 10cm skull tuck).
  4. Drops sub-pixel thin silver hip chain clutter (cid=13,40,42) for ultra-clean 53 px/m shorts silhouette.
"""

import argparse
import json
import os
from collections import defaultdict, deque
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
import mesh_slicer_common as msc

LIKO_PALETTE = [
    ("SkinIvory",        (252, 224, 206)),  # 0  MANDATORY Skin (Canonical_Head Swatch 0 + neck/off-shoulders/hands/legs)
    ("HairCharcoal",     ( 52,  44,  44)),  # 1  lifted readable deep charcoal-espresso hair, space-buns & outer bunny ears
    ("HairCharcoalDeep", ( 38,  32,  34)),  # 2  deeper charcoal inner hair depth & collar bow
    ("PumpkinOrange",    (244, 126,  38)),  # 3  signature vivid pumpkin-orange: inner bunny ears, hair streaks/braid, bunny bag, carrot clip, side laces
    ("OrangeDeep",       (206,  92,  26)),  # 4  warm shaded orange accent
    ("CarrotLeafGreen",  ( 96, 174,  66)),  # 5  crisp leafy green carrot hairclip stem
    ("BlouseWhite",      (248, 247, 250)),  # 6  pure crisp white off-shoulder ruffled lantern-sleeve blouse & bunny brooch center
    ("BlouseShade",      (226, 224, 232)),  # 7  subtle cool-white ruffle/fold accent
    ("ShortsCharcoal",   ( 48,  43,  48)),  # 8  lifted readable charcoal-black high-waisted shorts
    ("BeltCharcoal",     ( 34,  30,  36)),  # 9  deep charcoal waist belt, collar bow & boot laces
    ("MetalSilver",      (194, 198, 208)),  # 10 crisp silver belt buckle, zipper line & eyelets
    ("BootCharcoal",     ( 50,  44,  48)),  # 11 chunky matte charcoal-black combat ankle boots
    ("BootSoleDark",     ( 36,  32,  36)),  # 12 deep dark chunky platform boot soles
    ("BagInkDark",       ( 44,  34,  32)),  # 13 tiny crisp dark ink dot eyes & 'w' mouth on orange plush bunny bag
    ("BroochOrange",     (248, 138,  48)),  # 14 bright warm orange bunny chest brooch rim
    ("StrapOrange",      (236, 118,  36)),  # 15 crossbody bag strap orange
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
    Builds Liko's 1024x1024 FilterMode.Point per-part restricted-palette quantized toon atlas.
    Guarantees:
      - Pure Swatch 0 SkinIvory in x=[0..63] for _Shared/Canonical_Head.obj
      - Crisp pure white off-shoulder lantern sleeves with ZERO skin bleed
      - Razor-sharp vivid orange inner hair streaks, left-bang braid, and inner bunny ears
      - Clean readable lifted charcoal shorts & boots (never pitch black!)
      - Preserves the cute dark dot eyes & 'w' mouth on the orange plush bunny bag!
    """
    atlas = np.zeros((ATLAS_H, ATLAS_W, 3), dtype=np.uint8)
    atlas[:, 0:64, :] = LIKO_PALETTE[0][1]
    for idx, (_, rgb) in enumerate(LIKO_PALETTE):
        x0 = 64 + idx * 4
        atlas[:, x0:x0 + 4, :] = rgb

    # Gentle median filter (size=3) removes JPG compression speckles while preserving crisp bunny pouch eyes & orange streaks!
    tex_clean = tex_pil.resize((UV_RIGHT_W, ATLAS_H), Image.LANCZOS)
    tex_med = tex_clean.filter(ImageFilter.MedianFilter(size=3))
    src = np.array(tex_med, dtype=np.float32)
    src_raw = np.array(tex_clean, dtype=np.float32)
    R, G, B = src[:, :, 0], src[:, :, 1], src[:, :, 2]
    Rr, Gr, Br = src_raw[:, :, 0], src_raw[:, :, 1], src_raw[:, :, 2]
    lum = (R + G + B) / 3.0
    lum_r = (Rr + Gr + Br) / 3.0

    pal_rgb = np.array([rgb for _, rgb in LIKO_PALETTE], dtype=np.uint8)
    q = np.empty((ATLAS_H, UV_RIGHT_W, 3), dtype=np.uint8)
    q[:, :] = pal_rgb[1]  # Default HairCharcoal

    # 3. Blouse + Off-Shoulder Lantern Sleeves + Ball Hands (cid 1):
    #    STRICT bare-skin mask ONLY on neck, exposed upper off-shoulders, and outer spherical ball hands!
    #    Use tight dilate_iters=1 on blouse so pure white padding NEVER bleeds onto neighboring dark hair/ear UV seams!
    bare_skin_fids = []
    for fi in comp_face_ids[1]:
        ctr = V[faces[fi]].mean(axis=0)
        in_neck = (abs(ctr[0]) < 0.088 and ctr[1] > 0.675)
        in_shoulder = (0.075 <= abs(ctr[0]) <= 0.165 and ctr[1] > 0.635)
        in_hands = (abs(ctr[0]) > 0.240)
        if in_neck or in_shoulder or in_hands:
            bare_skin_fids.append(fi)
    mask_blouse = make_uv_mask_from_fids(UV, face_uvs, comp_face_ids[1], dilate_iters=1)
    mask_bare_skin = make_uv_mask_from_fids(UV, face_uvs, bare_skin_fids, dilate_iters=1)

    is_skin_c1 = mask_bare_skin & (R > 175) & (G > 130) & (B > 95) & ((R - B) > 18)
    q[mask_blouse] = pal_rgb[6]       # Pure crisp BlouseWhite everywhere on sleeves/bodice!
    q[is_skin_c1] = pal_rgb[0]        # Pure SkinIvory strictly on neck/off-shoulders/ball hands!

    # 4. High-Waisted Charcoal Shorts & Double Belt (cid 2): STRICTLY {ShortsCharcoal (8), BeltCharcoal (9), MetalSilver (10)}
    mask_shorts = make_uv_mask_from_fids(UV, face_uvs, comp_face_ids[2], dilate_iters=2)
    shorts_silver = mask_shorts & (lum_r > 138) & (np.abs(Rr - Br) < 34)
    shorts_belt = mask_shorts & (~shorts_silver) & (lum < 42)
    q[mask_shorts] = pal_rgb[8]
    q[shorts_belt] = pal_rgb[9]
    q[shorts_silver] = pal_rgb[10]

    # 5. Chest Bunny Brooch (cid 8): STRICTLY {BlouseWhite (6), BroochOrange (14)}
    mask_brooch = make_uv_mask_from_fids(UV, face_uvs, comp_face_ids[8], dilate_iters=2)
    brooch_orange = mask_brooch & ((R - B) > 35) & (R > 150)
    q[mask_brooch] = pal_rgb[6]
    q[brooch_orange] = pal_rgb[14]

    # 6. Plush Orange Bunny Crossbody Bag (cid 9): STRICTLY {PumpkinOrange (3), BagInkDark (13)}
    #    Use raw unfiltered texture so tiny cute dark dot eyes & 'w' mouth stay razor-sharp!
    mask_bag = make_uv_mask_from_fids(UV, face_uvs, comp_face_ids[9], dilate_iters=2)
    bag_ink = mask_bag & (lum_r < 115) & (Rr < 155)
    q[mask_bag] = pal_rgb[3]
    q[bag_ink] = pal_rgb[13]

    # 7. Chunky Black Platform Combat Boots (cid 3, 4): STRICTLY {BootCharcoal (11), BootSoleDark (12), MetalSilver (10)}
    mask_boots = make_uv_mask_from_fids(UV, face_uvs, comp_face_ids[3] + comp_face_ids[4], dilate_iters=2)
    boot_silver = mask_boots & (lum_r > 135) & (np.abs(Rr - Br) < 34)
    boot_sole = mask_boots & (~boot_silver) & (lum < 34)
    q[mask_boots] = pal_rgb[11]
    q[boot_sole] = pal_rgb[12]
    q[boot_silver] = pal_rgb[10]

    # 8. Hair + Side Buns + Cheek Locks + Ears written LAST with tight clean boundaries -> ZERO white seam flecks!
    #    Lower orange threshold slightly so back-hair orange inner streaks & left-bang braid POP cleanly!
    mask_hair = make_uv_mask_from_fids(UV, face_uvs, comp_face_ids[0] + comp_face_ids[14] + comp_face_ids[15] + comp_face_ids[17] + comp_face_ids[19], dilate_iters=3)
    hair_orange = mask_hair & (Rr > 86) & ((Rr - Br) > 30) & ((Rr - Gr) > 12)
    q[mask_hair] = pal_rgb[1]
    q[hair_orange] = pal_rgb[3]

    mask_ears = make_uv_mask_from_fids(UV, face_uvs, comp_face_ids[10] + comp_face_ids[12], dilate_iters=3)
    ear_orange = mask_ears & (Rr > 98) & ((Rr - Br) > 36)
    q[mask_ears] = pal_rgb[1]
    q[ear_orange] = pal_rgb[3]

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


def clip_uv_mesh_by_plane_with_caps(polys_uv, n_out, d_val, cap_swatch_idx=6, cap_tuck_depth=0.022):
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


def inflate_and_scale_uv_polys(polys_uv, center, scale_xyz, inflate_dist=0.004):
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
    V_loc = center + (V_loc - center) * np.array(scale_xyz, dtype=np.float32)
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


def mirror_uv_polys_x(polys_uv):
    out = []
    for pts, uvs in polys_uv:
        m_pts = [np.array([-p[0], p[1], p[2]], dtype=np.float32) for p in reversed(pts)]
        m_uvs = [u.copy() for u in reversed(uvs)]
        out.append((m_pts, m_uvs))
    return out


def add_faceted_cylinder_uv(polys_list, cx, cz, y0, y1, r_bot, r_top, sides=10, pal_idx=0):
    """Appends a clean closed faceted cylinder (e.g. slender SkinIvory chibi neck) into a UV-poly list."""
    su = swatch_uv(pal_idx)
    ring_b, ring_t = [], []
    for i in range(sides):
        ang = 2.0 * np.pi * i / sides
        ca, sa = float(np.cos(ang)), float(np.sin(ang))
        ring_b.append(np.array([cx + ca * r_bot, y0, cz + sa * r_bot], dtype=np.float32))
        ring_t.append(np.array([cx + ca * r_top, y1, cz + sa * r_top], dtype=np.float32))
    c_bot = np.array([cx, y0, cz], dtype=np.float32)
    c_top = np.array([cx, y1, cz], dtype=np.float32)
    for i in range(sides):
        j = (i + 1) % sides
        # Outward-facing side quad
        polys_list.append(([ring_b[j].copy(), ring_b[i].copy(), ring_t[i].copy(), ring_t[j].copy()], [su.copy()] * 4))
        polys_list.append(([c_top.copy(), ring_t[j].copy(), ring_t[i].copy()], [su.copy()] * 3))
        polys_list.append(([c_bot.copy(), ring_b[i].copy(), ring_b[j].copy()], [su.copy()] * 3))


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

    lines = ["# Chu2uDungeon Liko UV-Preserving 16-Color Quantized Part\n"]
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


def process_liko(
    obj_path,
    tex_path,
    out_dir,
    total_height=1.425,
    body_scale_y=0.925,
    torso_scale_x=0.96,
    hair_scale_z=1.14,
    canonical_z_off=-0.024,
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

    # Center spine strictly on X = 0 AND Z = 0 using the bare stick legs (cid 16 & 18)!
    leg_stick_verts = comps[16] + comps[18]
    spine_x = float(V[leg_stick_verts, 0].mean())
    spine_z = float(V[leg_stick_verts, 2].mean())
    V[:, 0] -= spine_x
    V[:, 2] -= spine_z
    print(f"Centered Liko spine by dx={-spine_x:+.4f}, dz={-spine_z:+.4f}")

    # Build 1024x1024 FilterMode.Point quantized hybrid palette PNG
    pal_path = os.path.join(out_dir, "Tex_Liko_Palette.png")
    build_quantized_palette_atlas(tex_pil, V, UV, faces, face_uvs, comp_face_ids, pal_path)

    part_polys = defaultdict(list)
    back_hair_uv_polys = []

    # -------------------------------------------------------------------------
    # 1. CID 1 (Off-Shoulder White Lantern-Sleeve Blouse + Bare Neck/Shoulders + Ball Hands)
    #    Split cleanly along angled shoulder planes into Torso, ArmL, ArmR!
    # -------------------------------------------------------------------------
    cid1_cuttable, cid1_torso_only = [], []
    for fi in comp_face_ids[1]:
        fa = faces[fi]
        fuv = face_uvs[fi]
        pts = [V[vi].copy() for vi in fa]
        uvs = [remap_tripo_uv(UV[ti]) for ti in fuv]
        ctr = np.mean(pts, axis=0)
        if ctr[1] > 0.675 and abs(ctr[0]) < 0.115:
            cid1_torso_only.append((pts, uvs))
        else:
            cid1_cuttable.append((pts, uvs))

    # Plane passes cleanly right along the off-shoulder white lantern-sleeve rim (|x| ≈ 0.147 at y ≈ 0.62)
    # keeping the ENTIRE bare off-shoulder skin smoothly intact on Torso (ZERO white cap poking through bare skin!)
    n_armL = np.array([ 0.945, 0.327, 0.0], dtype=np.float32)
    n_armR = np.array([-0.945, 0.327, 0.0], dtype=np.float32)
    d_arm = 0.330

    torso_tmp, armL_uv, armL_cut_ctr = clip_uv_mesh_by_plane_with_caps(cid1_cuttable, n_armL, d_arm, cap_swatch_idx=6, cap_tuck_depth=0.020)
    torso_uv, armR_uv, armR_cut_ctr = clip_uv_mesh_by_plane_with_caps(torso_tmp, n_armR, d_arm, cap_swatch_idx=6, cap_tuck_depth=0.020)
    part_polys["Torso"].extend(cid1_torso_only)
    part_polys["Torso"].extend(torso_uv)
    part_polys["ArmL"].extend(armL_uv)
    part_polys["ArmR"].extend(armR_uv)

    # -------------------------------------------------------------------------
    # 2. CID 0 (Main Hair + Long Flowing Back Hair with Orange Inner Streaks + ~18 raw face quads to drop)
    #    Keep exact Tripo UVs so the left-bang orange braid and inner orange streaks stay razor-sharp!
    # -------------------------------------------------------------------------
    hair_cut_y = 0.785
    back_hair_top_y = 0.890  # 10.5cm deep tuck inside upper hair skull cap!
    dropped_face_quads = 0
    for fi in comp_face_ids[0]:
        fa = faces[fi]
        fuv = face_uvs[fi]
        pts = [V[vi].copy() for vi in fa]
        uvs = [remap_tripo_uv(UV[ti]) for ti in fuv]
        ctr = np.mean(pts, axis=0)
        fr, fg, fb = [float(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]

        # Drop the ~18 raw Tripo face/eye/chin quads cleanly (never touching dark hair or vivid orange braid/streaks!)
        is_raw_face_quad = (
            abs(ctr[0]) < 0.165 and 0.730 <= ctr[1] <= 0.960 and ctr[2] > 0.020
            and fr > 180 and fg > 125 and fb > 60
        )
        if is_raw_face_quad:
            dropped_face_quads += 1
            continue

        if ctr[2] >= 0.00:
            # Front bangs, orange left braid, and front-side temple hair stay on rigid Part_Hair
            part_polys["Hair"].append((pts, uvs))
        else:
            # Split long straight back hair below back-of-skull dome into UV-preserving Part_Tail_0/1!
            p_up, u_up = clip_poly_uv_halfspace(pts, uvs, np.array([0.0, -1.0, 0.0], dtype=np.float32), -hair_cut_y, keep_le=True)
            p_dn, u_dn = clip_poly_uv_halfspace(pts, uvs, np.array([0.0, -1.0, 0.0], dtype=np.float32), -back_hair_top_y, keep_le=False)
            if p_up:
                part_polys["Hair"].append((p_up, u_up))
            if p_dn:
                back_hair_uv_polys.append((p_dn, u_dn))
    print(f"Dropped {dropped_face_quads} raw Tripo face/eye quads from cid=0")

    # -------------------------------------------------------------------------
    # 3. Remaining Islands (cid 2..48)
    # -------------------------------------------------------------------------
    carrot_uv = []
    # Explicit crisp mapping verified from topological inspection:
    #   cid 2: Charcoal high-waisted shorts + belt (Torso, UV-preserved)
    #   cid 3 (LegL), 4 (LegR): Chunky black platform boots (UV-preserved)
    #   cid 16 (LegR), 18 (LegL): Bare wire-thin stick legs (SkinIvory)
    #   cid 20,25,29 (LegR), 21,26,31 (LegL): Chunky boot laces (BeltCharcoal)
    #   cid 5: Orange crossbody strap (Torso, StrapOrange)
    #   cid 9: Orange plush bunny bag body (Torso, UV-preserved for cute face!)
    #   cid 23,24: Orange plush bunny bag ears (Torso, PumpkinOrange)
    #   cid 6,7,30,32,41,43: Orange crisscross side laces on shorts (Torso, PumpkinOrange, thickened slightly!)
    #   cid 8: Chest bunny brooch (Torso, UV-preserved white+orange!)
    #   cid 22,44,45: Collar black ribbon bow + tails (Torso, BeltCharcoal)
    #   cid 33,34,35,36,38,46,47,48: Belt loops, buckle & zipper hardware (Torso)
    #   cid 13,40,42: Thin silver hip chain -> DROP for ultra-clean 53 px/m readability!
    #   cid 10 (EarL), 12 (EarR): Tall upright black/orange bunny ears (UV-preserved!)
    #   cid 11 (carrot body), 37,39 (green carrot leaves): Right-forehead carrot hairclip (HeadAcc, enlarged 1.14x!)
    #   cid 14,15: Twin fluffy side space-buns (Hair, UV-preserved + orange underside band!)
    #   cid 17,19: Front cheek-framing hair locks with orange inner streaks (Hair, UV-preserved!)
    #   cid 27,28: Small raw human ears -> DROP (clean Canonical_Head!)

    drop_cids = {13, 27, 28, 40, 42}
    side_lace_cids = {6, 7, 30, 32, 41, 43}
    boot_lace_r_cids = {20, 25, 29}
    boot_lace_l_cids = {21, 26, 31}
    belt_hw_cids = {33, 34, 35, 36, 38, 46, 47, 48}

    # Collect bunny bag & ears separately so we keep the plush bunny pouch plump (not vertically squashed!)
    bag_polys = []

    for cid in range(2, len(comps)):
        if cid in drop_cids:
            continue
        fids = comp_face_ids[cid]

        if cid in (2, 8):
            # UV-preserved Torso hero parts: shorts/belt, chest bunny brooch
            for fi in fids:
                pts = [V[vi].copy() for vi in faces[fi]]
                uvs = [remap_tripo_uv(UV[ti]) for ti in face_uvs[fi]]
                part_polys["Torso"].append((pts, uvs))
        elif cid == 9:
            for fi in fids:
                pts = [V[vi].copy() for vi in faces[fi]]
                uvs = [remap_tripo_uv(UV[ti]) for ti in face_uvs[fi]]
                bag_polys.append((pts, uvs))
        elif cid == 5:
            su = swatch_uv(15)  # StrapOrange
            for fi in fids:
                pts = [V[vi].copy() for vi in faces[fi]]
                part_polys["Torso"].append((pts, [su.copy() for _ in pts]))
        elif cid in (23, 24):
            su = swatch_uv(3)   # PumpkinOrange bunny pouch ears
            for fi in fids:
                pts = [V[vi].copy() for vi in faces[fi]]
                bag_polys.append((pts, [su.copy() for _ in pts]))
        elif cid in side_lace_cids:
            su = swatch_uv(3)   # PumpkinOrange side X-laces, slightly thickened for 53 px/m readability!
            raw_l = [([V[vi].copy() for vi in faces[fi]], [su.copy() for _ in faces[fi]]) for fi in fids]
            c_l = V[comps[cid]].mean(axis=0)
            part_polys["Torso"].extend(inflate_and_scale_uv_polys(raw_l, c_l, (1.12, 1.04, 1.12), inflate_dist=0.003))
        elif cid in (22, 44, 45):
            su = swatch_uv(9)   # BeltCharcoal collar ribbon bow
            for fi in fids:
                pts = [V[vi].copy() for vi in faces[fi]]
                part_polys["Torso"].append((pts, [su.copy() for _ in pts]))
        elif cid in belt_hw_cids:
            cols = [sample_face_rgb(fi, UV, face_uvs, tex) for fi in fids]
            med_lum = float(np.mean(cols))
            su = swatch_uv(10 if med_lum > 105 else 9)
            for fi in fids:
                pts = [V[vi].copy() for vi in faces[fi]]
                part_polys["Torso"].append((pts, [su.copy() for _ in pts]))
        elif cid in (3, 4):
            lkey = "LegL" if cid == 3 else "LegR"
            for fi in fids:
                pts = [V[vi].copy() for vi in faces[fi]]
                uvs = [remap_tripo_uv(UV[ti]) for ti in face_uvs[fi]]
                part_polys[lkey].append((pts, uvs))
        elif cid in (16, 18):
            lkey = "LegR" if cid == 16 else "LegL"
            su = swatch_uv(0)   # Pure SkinIvory bare wire-stick legs!
            for fi in fids:
                pts = [V[vi].copy() for vi in faces[fi]]
                for p in pts:
                    if p[1] > 0.400:
                        p[1] = 0.400
                part_polys[lkey].append((pts, [su.copy() for _ in pts]))
        elif cid in boot_lace_r_cids or cid in boot_lace_l_cids:
            lkey = "LegR" if cid in boot_lace_r_cids else "LegL"
            su = swatch_uv(9)
            for fi in fids:
                pts = [V[vi].copy() for vi in faces[fi]]
                part_polys[lkey].append((pts, [su.copy() for _ in pts]))
        elif cid in (10, 12):
            # Symmetrical upright black/orange bunny ears -> mirror cleanest ear (cid=12 Right -> EarL) preserving exact UV!
            if cid == 12:
                ear_r = []
                for fi in fids:
                    pts = [V[vi].copy() for vi in faces[fi]]
                    uvs = [remap_tripo_uv(UV[ti]) for ti in face_uvs[fi]]
                    ear_r.append((pts, uvs))
                ear_l = mirror_uv_polys_x(ear_r)
                part_polys["EarR"].extend(ear_r)
                part_polys["EarL"].extend(ear_l)
        elif cid == 11:
            su = swatch_uv(3)   # PumpkinOrange carrot body
            for fi in fids:
                pts = [V[vi].copy() for vi in faces[fi]]
                carrot_uv.append((pts, [su.copy() for _ in pts]))
        elif cid in (37, 39):
            su = swatch_uv(5)   # CarrotLeafGreen leaves
            for fi in fids:
                pts = [V[vi].copy() for vi in faces[fi]]
                carrot_uv.append((pts, [su.copy() for _ in pts]))
        elif cid in (14, 15):
            # Twin fluffy side space-buns: paint lower-front underside curl in crisp PumpkinOrange for signature 53 px/m pop!
            bun_pts = V[comps[cid]]
            bun_ymin = float(bun_pts[:, 1].min())
            bun_ymax = float(bun_pts[:, 1].max())
            for fi in fids:
                pts = [V[vi].copy() for vi in faces[fi]]
                ctr = np.mean(pts, axis=0)
                if ctr[1] < bun_ymin + 0.24 * (bun_ymax - bun_ymin) and ctr[2] > -0.02:
                    su = swatch_uv(3)  # Delicate PumpkinOrange underside curl on space-buns!
                else:
                    su = swatch_uv(1)  # HairCharcoal
                part_polys["Hair"].append((pts, [su.copy() for _ in pts]))
        elif cid in (17, 19):
            # Cheek-framing side locks with vivid orange inner streaks (UV-preserved!)
            for fi in fids:
                pts = [V[vi].copy() for vi in faces[fi]]
                uvs = [remap_tripo_uv(UV[ti]) for ti in face_uvs[fi]]
                part_polys["Hair"].append((pts, uvs))
        else:
            print(f"  [WARN] Unhandled cid={cid}")

    # Enlarge & slightly thicken the iconic right-forehead carrot hairclip (+green leaves) in Part_HeadAcc (_StencilRef=0)
    if carrot_uv:
        cpts = np.array([p for pts, _ in carrot_uv for p in pts], dtype=np.float32)
        c_ctr = cpts.mean(axis=0)
        part_polys["HeadAcc"].extend(inflate_and_scale_uv_polys(carrot_uv, c_ctr, (1.16, 1.16, 1.18), inflate_dist=0.005))

    # =========================================================================
    # SOP v3.1 DOWNSTREAM OVERHEAD ADAPTATION & CANONICAL NECK + BODY CALIBRATION
    #   Matches KomatsuMidori & Kloa canonical silhouette:
    #     - Chin Y = 0.695m (inside [0.63..0.71])
    #     - Compact lowered torso (shorts hem ~0.345m, shoulders ~0.555m, collar top ~0.642m)
    #     - Crisp ~5.3cm visible slender SkinIvory neck cylinder (Y = 0.630..0.735m, r=0.043m)
    #       cleanly revealing white collar, black ribbon bow & orange-white bunny brooch in 34-deg view!
    #     - Uniformly scaled ArmL/ArmR so spherical ball hands stay 100% round!
    # =========================================================================
    chin_y = 0.695  # Matches Komatsu/Buxianghuola/Kloa -> cleanly opens visible slender bare neck + collar bow!
    head_pivot_y = chin_y

    torso_y_hip_raw = 0.326
    torso_y_hip_new = 0.338
    torso_sy = 0.745  # Compacts raw torso [0.326..0.725] -> [0.338..0.635] -> crisp ~6.0cm visible bare neck even in 34-deg top-down view!

    def map_torso_y(y_raw):
        return torso_y_hip_new + (y_raw - torso_y_hip_raw) * torso_sy

    # Single C0-continuous body transform shared IDENTICALLY by Torso, ArmL, ArmR, and shoulder pivots
    # so EVERY vertex along the off-shoulder cut seam matches bit-for-bit (0.000mm step, 0.000mm gap)!
    # Outer ball hands (|x| > 0.22) smoothly relax vertical compression so spherical hands stay plump & round!
    hand_cy_raw = 0.435

    def xform_body_shared(p):
        ax = abs(p[0])
        sgn = 1.0 if p[0] >= 0.0 else -1.0
        # Piecewise C0-continuous X: torso_scale_x inside |x|<=0.175, gentle 0.94x outside along sleeves/hands
        x_in = min(ax, 0.175)
        x_out = max(0.0, ax - 0.175)
        nx = sgn * (x_in * torso_scale_x + x_out * 0.94)

        # Smoothly relax vertical compression ONLY past the shoulder cut (|x| > 0.185) so ball hands stay 100% spherical!
        hand_t = float(np.clip((ax - 0.185) / 0.075, 0.0, 1.0))
        sy_eff = torso_sy * (1.0 - hand_t) + 0.90 * hand_t
        y_base = map_torso_y(p[1])
        y_hand = map_torso_y(hand_cy_raw) + (p[1] - hand_cy_raw) * 0.90
        ny = y_base * (1.0 - hand_t) + y_hand * hand_t
        nz = p[2] * 0.96

        # Slenderize raw Tripo neck cap strictly above collar (p[1] > 0.712, |x| < 0.068)
        if p[1] > 0.712 and ax < 0.068:
            t_nk = float(np.clip((p[1] - 0.712) / (0.779 - 0.712), 0.0, 1.0))
            nx = p[0] * (torso_scale_x * (1.0 - t_nk) + 0.52 * t_nk)
            ny = map_torso_y(0.712) + t_nk * (0.726 - map_torso_y(0.712))
            nz = nz * (1.0 - 0.45 * t_nk) + (canonical_z_off * 0.55) * t_nk
        return np.array([nx, ny, nz], dtype=np.float32)

    part_polys["Torso"] = [([xform_body_shared(p) for p in pts], uvs) for pts, uvs in part_polys["Torso"]]

    # Keep plush orange bunny crossbody pouch plump (uniform ~0.90x around its hip anchor, zero vertical squish!)
    if bag_polys:
        b_all = np.array([p for pts, _ in bag_polys for p in pts], dtype=np.float32)
        b_ctr = b_all.mean(axis=0)
        b_ctr_new = xform_body_shared(b_ctr)
        for pts, uvs in bag_polys:
            new_pts = [b_ctr_new + (p - b_ctr) * np.array([0.92, 0.88, 0.92], dtype=np.float32) for p in pts]
            part_polys["Torso"].append((new_pts, uvs))

    # Add a clean centered slender SkinIvory chibi neck cylinder (Y = 0.615..0.735m, r=0.034..0.037m -> crisp Komatsu-style slender neck!)
    add_faceted_cylinder_uv(
        part_polys["Torso"],
        cx=0.0, cz=canonical_z_off * 0.55,
        y0=0.615, y1=0.735,
        r_bot=0.037, r_top=0.034,
        sides=12, pal_idx=0,
    )

    # Apply the EXACT SAME C0-continuous xform_body_shared to ArmL, ArmR, and both shoulder cut centers -> 100% seamless shoulder boundary!
    for akey in ("ArmL", "ArmR"):
        part_polys[akey] = [([xform_body_shared(p) for p in pts], uvs) for pts, uvs in part_polys[akey]]

    armL_cut_ctr = xform_body_shared(armL_cut_ctr)
    armR_cut_ctr = xform_body_shared(armR_cut_ctr)

    # Legs + chunky boots: keep canonical leg_h ~ 0.370m (band [0.32..0.40]) cleanly tucked +2.5cm inside shorts hem (0.345m)!
    for lkey in ("LegL", "LegR"):
        part_polys[lkey] = [
            ([np.array([p[0] * 0.94, p[1] * body_scale_y, p[2]], dtype=np.float32) for p in pts], uvs)
            for pts, uvs in part_polys[lkey]
        ]

    # Seat Hair + HeadAcc + Bunny Ears cleanly around _Shared/Canonical_Head (Y in [0.695..1.136], Z in [-0.242..+0.202])!
    hair_pts_all = np.array([p for pts, _ in part_polys["Hair"] for p in pts], dtype=np.float32)
    raw_hair_top = float(hair_pts_all[:, 1].max())
    raw_hair_w = float(hair_pts_all[:, 0].max() - hair_pts_all[:, 0].min())
    print(f"Raw Part_Hair (after back-hair split): top={raw_hair_top:.3f}, w={raw_hair_w:.3f}, z=[{hair_pts_all[:,2].min():+.3f},{hair_pts_all[:,2].max():+.3f}]")

    target_hair_top = 1.214  # Inside [1.13..1.23], balanced over chin_y=0.695!
    target_hair_w = 0.692    # Dead-center in [0.63..0.74], matches KomatsuMidori 0.684m!
    hx_scale = target_hair_w / max(1e-5, raw_hair_w)
    raw_chin_y = 0.755
    hy_scale = (target_hair_top - chin_y) / max(1e-5, raw_hair_top - raw_chin_y)
    hz_scale = hair_scale_z
    hair_z_shift = 0.062

    head_ctr = np.array([0.0, chin_y + 0.221, 0.004 + canonical_z_off], dtype=np.float32)
    clear_radii = np.array([0.242, 0.242, 0.236], dtype=np.float32)

    def xform_head_pt(p, enforce_skull_wrap=False, tuck_front_bangs=False):
        nx = p[0] * hx_scale
        ny = chin_y + (p[1] - raw_chin_y) * hy_scale
        # Keep lower tips of front cheek locks gracefully tucked above Y=0.585 so hair_w_over_h stays >= 1.12!
        if ny < 0.595:
            ny = 0.595 + (ny - 0.595) * 0.20
        if p[2] > 0.04:
            nz = 0.04 * hz_scale + (p[2] - 0.04) * 1.06 + hair_z_shift
        else:
            nz = p[2] * hz_scale + hair_z_shift
            back_t = float(np.clip((0.04 - p[2]) / 0.16, 0.0, 1.0))
            nz -= 0.032 * back_t
        pt = np.array([nx, ny, nz], dtype=np.float32)
        if enforce_skull_wrap:
            # Gently wrap front cheek locks around jawline without obscuring eyes
            if 0.62 <= pt[1] <= 0.92 and 0.145 <= abs(pt[0]) <= 0.255 and pt[2] >= 0.02:
                cheek_t = float(np.clip((0.92 - pt[1]) / 0.22, 0.0, 1.0))
                pt[2] += 0.014 * cheek_t
            # Face window strictly covers ONLY lower eyes/mouth below bangs (Y <= chin_y + 0.175) so forehead bangs NEVER fall behind skull!
            in_face_window = (abs(pt[0]) < 0.105 and (chin_y - 0.01) <= pt[1] <= (chin_y + 0.175) and pt[2] > (0.150 + canonical_z_off))
            if not in_face_window:
                d = pt - head_ctr
                norm_r = float(np.sqrt((d[0] / clear_radii[0]) ** 2 + (d[1] / clear_radii[1]) ** 2 + (d[2] / clear_radii[2]) ** 2))
                if 0.15 < norm_r < 1.0:
                    pt = head_ctr + d * (1.0 / norm_r)
        if tuck_front_bangs and pt[2] > (0.254 + canonical_z_off) and abs(pt[0]) < 0.22 and pt[1] < 1.16:
            # SOP v3.1 snug forehead bangs (+1.4..2.4cm over FacePlate -> ZERO hat-brim shadow, ZERO skull clipping!)
            z_cap = 0.254 + canonical_z_off
            pt[2] = z_cap + (pt[2] - z_cap) * 0.26
        return pt

    part_polys["Hair"] = [([xform_head_pt(p, enforce_skull_wrap=True, tuck_front_bangs=True) for p in pts], uvs) for pts, uvs in part_polys["Hair"]]
    # Transform carrot clip (HeadAcc) and seat snugly against bangs (no floating!)
    part_polys["HeadAcc"] = [([xform_head_pt(p, enforce_skull_wrap=False, tuck_front_bangs=True) for p in pts], uvs) for pts, uvs in part_polys["HeadAcc"]]
    # Transform tall upright bunny ears and tilt slightly forward (+8 deg / slight top -Z pitch? Keep crisp upright + bold!)
    for ekey in ("EarL", "EarR"):
        part_polys[ekey] = [([xform_head_pt(p, enforce_skull_wrap=False, tuck_front_bangs=False) for p in pts], uvs) for pts, uvs in part_polys[ekey]]

    # Transform UV-preserving flowing back-hair curtain with deep 10cm skull tuck!
    seam_y_new = chin_y + (hair_cut_y - raw_chin_y) * hy_scale

    def xform_back_hair_pt(p):
        t_dn = float(np.clip((hair_cut_y - p[1]) / max(1e-5, hair_cut_y - 0.30), 0.0, 1.0))
        sx_local = hx_scale * (1.0 - t_dn) + 0.90 * t_dn
        nz = p[2] * hz_scale + hair_z_shift
        if p[2] < 0.04:
            back_t = float(np.clip((0.04 - p[2]) / 0.16, 0.0, 1.0))
            nz -= 0.032 * back_t
        if p[1] > hair_cut_y:
            ov_t = float(np.clip((p[1] - hair_cut_y) / max(1e-5, back_hair_top_y - hair_cut_y), 0.0, 1.0))
            ny = seam_y_new + (p[1] - hair_cut_y) * hy_scale
            nz += 0.020 * ov_t  # Deep skull tuck -> ZERO gap during 18 deg sway!
        else:
            ny = seam_y_new - (hair_cut_y - p[1]) * body_scale_y
            nz -= 0.010 * t_dn
        return np.array([p[0] * sx_local, ny, nz], dtype=np.float32)

    bh_xformed_uv = [([xform_back_hair_pt(p) for p in pts], uvs) for pts, uvs in back_hair_uv_polys]

    # Slice UV-preserving back hair cleanly into 2 overlapping segments (Part_Tail_0, Part_Tail_1) with 7.5cm overlap!
    bh_all_pts = np.array([p for pts, _ in bh_xformed_uv for p in pts], dtype=np.float32)
    y_bh_top, y_bh_bot = float(bh_all_pts[:, 1].max()), float(bh_all_pts[:, 1].min())
    y_bh_mid = y_bh_top - 0.50 * (y_bh_top - y_bh_bot)
    ov_half = 0.038  # 7.6cm total vertical overlap between Tail_0 and Tail_1!

    tail0_uv, tail1_uv = [], []
    n_dn = np.array([0.0, -1.0, 0.0], dtype=np.float32)
    for pts, uvs in bh_xformed_uv:
        p0, u0 = clip_poly_uv_halfspace(pts, uvs, n_dn, -(y_bh_mid - ov_half), keep_le=True)
        p1, u1 = clip_poly_uv_halfspace(pts, uvs, n_dn, -(y_bh_mid + ov_half), keep_le=False)
        if p0:
            tail0_uv.append((p0, u0))
        if p1:
            # Sleek symmetrical vivid orange inner hair streaks matching Stage 0B back.jpg (narrow vertical inner accents, no chunky blocks!)
            c1 = np.mean(p1, axis=0)
            is_back_streak = (0.38 <= c1[1] <= 0.60 and 0.182 <= abs(c1[0]) <= 0.214)
            is_inner_tip   = (0.37 <= c1[1] <= 0.47 and abs(c1[0]) >= 0.315 and c1[2] > -0.20)
            if is_back_streak or is_inner_tip:
                orange_u = swatch_uv(3)
                u1 = [orange_u.copy() for _ in p1]
            tail1_uv.append((p1, u1))

    # Compute exact anatomical pivots in RH world space
    def poly_bounds_uv(plist):
        arr = np.array([p for pts, _ in plist for p in pts], dtype=np.float32)
        return arr.min(axis=0), arr.max(axis=0), arr.mean(axis=0), arr

    t_min, _, _, _ = poly_bounds_uv(part_polys["Torso"])
    _, ll_max, ll_avg, _ = poly_bounds_uv(part_polys["LegL"])
    _, lr_max, lr_avg, _ = poly_bounds_uv(part_polys["LegR"])

    top_bh = bh_all_pts[bh_all_pts[:, 1] >= y_bh_top - 0.045]
    tail0_piv = top_bh.mean(axis=0) if len(top_bh) else np.array([0.0, seam_y_new, -0.14], dtype=np.float32)
    tail0_piv[0] = 0.0

    t1_pts = np.array([p for pts, _ in tail1_uv for p in pts], dtype=np.float32)
    t1_band = t1_pts[np.abs(t1_pts[:, 1] - y_bh_mid) <= 0.05]
    tail1_piv = t1_band.mean(axis=0) if len(t1_band) else np.array([0.0, y_bh_mid, tail0_piv[2] - 0.02], dtype=np.float32)
    tail1_piv[0] = 0.0
    tail1_piv[1] = y_bh_mid

    tail0_tip = tail1_piv - tail0_piv
    bot_t1 = t1_pts[t1_pts[:, 1] <= float(t1_pts[:, 1].min()) + 0.08]
    bot_ctr = bot_t1.mean(axis=0) if len(bot_t1) else t1_pts.mean(axis=0)
    tail1_tip = np.array([0.0, float(bot_ctr[1] - tail1_piv[1]), float(bot_ctr[2] - tail1_piv[2])], dtype=np.float32)

    def compute_ear_pivot_tip(plist):
        _, _, _, arr = poly_bounds_uv(plist)
        ymin, ymax = float(arr[:, 1].min()), float(arr[:, 1].max())
        base_pts = arr[arr[:, 1] <= ymin + 0.085]
        tip_pts = arr[arr[:, 1] >= ymax - 0.045]
        piv = base_pts.mean(axis=0)
        piv[1] = ymin + 0.015  # Anchor cleanly inside hair crown at ear base center!
        tip_vec = tip_pts.mean(axis=0) - piv
        return piv, tip_vec

    earL_piv, earL_tip = compute_ear_pivot_tip(part_polys["EarL"])
    earR_piv, earR_tip = compute_ear_pivot_tip(part_polys["EarR"])

    pivots = {
        "Torso":     [0.0, float(t_min[1] + 0.04), 0.0],
        "Head":      [0.0, float(head_pivot_y), 0.0],
        "Hair":      [0.0, float(head_pivot_y), 0.0],
        "HeadAcc":   [0.0, float(head_pivot_y), 0.0],
        "FacePlate": [0.0, float(head_pivot_y), 0.0],
        "EarL":      [float(earL_piv[0]), float(earL_piv[1]), float(earL_piv[2])],
        "EarR":      [float(earR_piv[0]), float(earR_piv[1]), float(earR_piv[2])],
        "ArmL":      [float(armL_cut_ctr[0]), float(armL_cut_ctr[1] + 0.015), float(armL_cut_ctr[2])],
        "ArmR":      [float(armR_cut_ctr[0]), float(armR_cut_ctr[1] + 0.015), float(armR_cut_ctr[2])],
        "LegL":      [float(ll_avg[0]), float(ll_max[1] - 0.01), float(ll_avg[2] * 0.35)],
        "LegR":      [float(lr_avg[0]), float(lr_max[1] - 0.01), float(lr_avg[2] * 0.35)],
        "Tail":      [float(tail0_piv[0]), float(tail0_piv[1]), float(tail0_piv[2])],
        "Tail_0":    [float(tail0_piv[0]), float(tail0_piv[1]), float(tail0_piv[2])],
        "Tail_1":    [float(tail1_piv[0]), float(tail1_piv[1]), float(tail1_piv[2])],
    }

    all_y_max = max(float(poly_bounds_uv(part_polys[k])[1][1]) for k in ("Hair", "HeadAcc", "EarL", "EarR"))
    manifest = {
        "character": "Liko",
        "height_meters": round(all_y_max, 4),
        "pivots_obj_rh": {k: [round(x, 5) for x in v] for k, v in pivots.items()},
        "pivots_unity_lh": {k: [round(-v[0], 5), round(v[1], 5), round(v[2], 5)] for k, v in pivots.items()},
        "spring_tips_unity_lh": {
            "EarL":   [round(float(-earL_tip[0]), 5), round(float(earL_tip[1]), 5), round(float(earL_tip[2]), 5)],
            "EarR":   [round(float(-earR_tip[0]), 5), round(float(earR_tip[1]), 5), round(float(earR_tip[2]), 5)],
            "Tail_0": [round(float(-tail0_tip[0]), 5), round(float(tail0_tip[1]), 5), round(float(tail0_tip[2]), 5)],
            "Tail_1": [round(float(-tail1_tip[0]), 5), round(float(tail1_tip[1]), 5), round(float(tail1_tip[2]), 5)],
        },
        "parts": {},
    }

    part_polys["Tail_0"] = tail0_uv
    part_polys["Tail_1"] = tail1_uv

    for part_name in ["Torso", "Hair", "HeadAcc", "EarL", "EarR", "ArmL", "ArmR", "LegL", "LegR", "Tail_0", "Tail_1"]:
        piv = np.array(pivots[part_name], dtype=np.float32)
        obj_file = os.path.join(out_dir, f"Part_{part_name}.obj")
        nv, npoly, ntri = write_uv_part_obj(obj_file, part_polys[part_name], piv)
        manifest["parts"][part_name] = {"file": f"Part_{part_name}.obj", "verts": nv, "polys": npoly, "tris": ntri}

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

    manifest_path = os.path.join(out_dir, "rig_manifest.json")
    with open(manifest_path, "w", encoding="utf-8", newline="\n") as mf:
        json.dump(manifest, mf, indent=2)

    print(f"PROCESSED_LIKO_SOP_V31_OK -> {out_dir}")
    print(f"Quantized Atlas PNG: {os.path.getsize(pal_path)} B | Total Height (incl. bunny ears): {manifest['height_meters']} m")
    print(f"Total parts: {len(manifest['parts'])}, Total tris: {sum(p['tris'] for p in manifest['parts'].values())}")
    for k, info in manifest["parts"].items():
        print(f"  {k:12s}: verts={info['verts']:4d}, tris={info['tris']:4d}, pivot_unity={manifest['pivots_unity_lh'][k]}")


if __name__ == "__main__":
    base = os.path.join(
        os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
        "UnityProject", "Assets", "_Project", "Art", "Models", "Characters", "Liko"
    )
    parser = argparse.ArgumentParser()
    parser.add_argument("--obj", default=os.path.join(base, "RawBaseline", "Mesh_Liko_RawTripo.obj"))
    parser.add_argument("--tex", default=os.path.join(base, "RawBaseline", "Tex_Liko_RawTripo.jpg"))
    parser.add_argument("--out", default=base)
    parser.add_argument("--height", type=float, default=1.425)
    parser.add_argument("--body-scale-y", type=float, default=0.925)
    parser.add_argument("--torso-scale-x", type=float, default=0.96)
    parser.add_argument("--hair-scale-z", type=float, default=1.14)
    parser.add_argument("--canonical-z-off", type=float, default=-0.024)
    args = parser.parse_args()
    process_liko(
        args.obj, args.tex, args.out,
        total_height=args.height,
        body_scale_y=args.body_scale_y,
        torso_scale_x=args.torso_scale_x,
        hair_scale_z=args.hair_scale_z,
        canonical_z_off=args.canonical_z_off,
    )
