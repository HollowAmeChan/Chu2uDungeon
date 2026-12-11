#!/usr/bin/env python3
"""
Tripo Smart Mesh P2 -> Articulated UV-Preserving 16-Color Quantized Chibi Pipeline for Hazel (灰泽满 · Disciplinary Officer).

Strictly follows Chu2uDungeon SOP v3.1:
  1. Preserves Tripo's exact UVs on ornate painted surfaces (double-breasted navy coat, gold piping & buttons,
     white sailor collar, necktie, red '风纪' armband, peaked cap trim, white cuffs, socks & chunky loafers)
     while strictly pixel-quantizing Tex_Hazel_RawTripo.jpg to our curated 16-color flat toon palette
     with per-island restricted sub-palettes (ZERO baked lighting, ZERO JPG mud, ZERO skin bleed on cloth/socks!).
  2. Packs Tex_Hazel_Palette.png (1024x1024, FilterMode.Point):
       - u in [0.0000 .. 0.0625]: pure Swatch 0 SkinIvory (Canonical_Head UV u=0.03125 works automatically!)
       - u in [0.0625 .. 0.1250]: 16 solid pure swatches for rigid/sculpted/capped parts
       - u in [0.1250 .. 1.0000]: per-island restricted-palette quantized crisp toon atlas (u' = 0.125 + u * 0.875)
  3. Cleanly strips Tripo's fused inner head/face faces from c00 while preserving 100% of Hazel's silver-grey
     bob hair, parted bangs, and back helmet, then mounts shared _Shared/Canonical_Head.obj + Canonical_FacePlate.obj
     (Spherical Normal Transfer, Swatch 0 SkinIvory, +1.0..2.2cm snug front bangs with ZERO forehead shadow!).
  4. Keeps peaked officer cap + bold gold anchor-wings emblem + twin red cherries on Part_HeadAcc (cap top <= 1.31m).
  5. Splits left low curled spiral ponytail (c02, silver-grey + mint-green inner streak) into a 2-bone
     PixelSpringBone chain (Part_TwinTailL_0.obj + Part_TwinTailL_1.obj) anchored cleanly behind the red cherries!
  6. Exports waist swallowtail ribbons + mint jelly charm as optional gentle-pendulum Part_WaistRibbon.obj on TorsoPivot.
  7. Mounts bold red '风纪' armband (c11) onto Part_ArmL so it articulates naturally with Hazel's left arm.
"""

import argparse
import json
import os
from collections import defaultdict, deque
import numpy as np
from PIL import Image, ImageDraw
import mesh_slicer_common as msc

HAZEL_PALETTE = [
    ("SkinIvory",       (252, 226, 212)),  # 0  MANDATORY Skin (Canonical_Head Swatch 0 + neck/wrists/hands/thighs)
    ("HairSilver",      (206, 210, 216)),  # 1  warm light silver/ash-grey main bob hair & curled ponytail
    ("HairSilverShade", (166, 172, 182)),  # 2  cool silver-grey hair underside & inner shadow depth
    ("MintStreak",      (114, 218, 174)),  # 3  vivid translucent-feel mint jelly waist charm
    ("HairMintSoft",    (152, 200, 184)),  # 4  delicate low-saturation pale sage-mint inner ponytail streak (matches RawTripo!)
    ("CherryRed",       (210,  42,  54)),  # 5  vivid red twin cherries & left-arm '风纪' disciplinary armband
    ("CherryRedDark",   (150,  28,  40)),  # 6  deep crimson armband/cherry shadow
    ("CoatNavy",        ( 58,  72, 112)),  # 7  lifted readable disciplinary navy coat, sleeves & peaked cap crown
    ("CoatNavyDark",    ( 38,  46,  72)),  # 8  deep navy cap band, visor, necktie & loafer upper shadow
    ("BeltCharcoal",    ( 44,  46,  58)),  # 9  dark charcoal double waist belt & loafer sole
    ("UniformWhite",    (248, 248, 252)),  # 10 crisp white sailor collar, shirt, cuffs, skirt hem, bow, socks, armband text
    ("WhiteShade",      (214, 218, 232)),  # 11 cool white fold & inner lining depth
    ("AnchorGold",      (234, 196, 102)),  # 12 bright warm gold: cap badge, trim, buttons, cord, brooch, helm wheel, studs
    ("GoldDeep",        (178, 140,  62)),  # 13 antique gold shadow depth
    ("LoaferNavy",      ( 64,  74, 108)),  # 14 lifted slate-navy loafer upper (clean contrast against dark sole)
    ("ArmbandCream",    (244, 238, 226)),  # 15 crisp armband border/character highlight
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


def build_quantized_palette_atlas(tex_pil, V, UV, faces, face_uvs, comp_face_ids, out_path):
    """
    Builds the 1024x1024 FilterMode.Point palette-locked texture:
      - x=[0..63]: pure Swatch 0 SkinIvory (Canonical_Head UV u=0.03125)
      - x=[64..127]: 16 pure swatches (4px each)
      - x=[128..1023]: per-island restricted-palette pixel-quantized crisp toon atlas!
    """
    atlas = np.zeros((ATLAS_H, ATLAS_W, 3), dtype=np.uint8)
    atlas[:, 0:64, :] = HAZEL_PALETTE[0][1]
    for idx, (_, rgb) in enumerate(HAZEL_PALETTE):
        x0 = 64 + idx * 4
        atlas[:, x0:x0 + 4, :] = rgb

    src = np.array(tex_pil.resize((UV_RIGHT_W, ATLAS_H), Image.LANCZOS), dtype=np.float32)
    R, G, B = src[:, :, 0], src[:, :, 1], src[:, :, 2]
    lum = (R + G + B) / 3.0

    def make_uv_mask_from_fids(fid_list, dilate_iters=4):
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

    mask_cap = make_uv_mask_from_fids(comp_face_ids[3], dilate_iters=4)
    mask_leg = make_uv_mask_from_fids(comp_face_ids[4] + comp_face_ids[5], dilate_iters=4)
    mask_armband = make_uv_mask_from_fids(comp_face_ids[11], dilate_iters=4)
    mask_ribbon = make_uv_mask_from_fids(comp_face_ids[13], dilate_iters=4)
    mask_ponytail = make_uv_mask_from_fids(comp_face_ids[2], dilate_iters=4)

    # STRICT bare-skin UV mask on c01: ONLY neck top cylinder (y > 0.655, |x| < 0.065) & bare wrist tips!
    bare_skin_fids = []
    for fi in comp_face_ids[1]:
        ctr = V[faces[fi]].mean(axis=0)
        in_neck = (ctr[1] > 0.655 and abs(ctr[0]) < 0.072)
        in_wrist = (abs(ctr[0]) > 0.215 and ctr[1] < 0.515)
        if in_neck or in_wrist:
            bare_skin_fids.append(fi)
    mask_bare_skin = make_uv_mask_from_fids(bare_skin_fids, dilate_iters=1)

    pal_rgb = np.array([rgb for _, rgb in HAZEL_PALETTE], dtype=np.uint8)
    q = np.empty((ATLAS_H, UV_RIGHT_W, 3), dtype=np.uint8)

    # --- Default (Torso Coat + Sleeves c01): {CoatNavy, CoatNavyDark, BeltCharcoal, UniformWhite, AnchorGold, GoldDeep, SkinIvory} ---
    q[:, :] = pal_rgb[7]  # CoatNavy default

    is_white = (lum > 158) & ((R - B) < 34)
    is_gold = (~is_white) & (R > 118) & (G > 86) & ((R - B) > 26) & ((G - B) > 10)
    is_skin = mask_bare_skin & (~is_gold) & (R > 165) & ((R - B) > 18) & ((R - G) > 6)
    is_dark = (~is_white) & (~is_gold) & (~is_skin) & (lum < 52)
    is_navy_hi = (~is_white) & (~is_gold) & (~is_skin) & (~is_dark)

    q[is_navy_hi] = pal_rgb[7]   # CoatNavy
    q[is_dark] = pal_rgb[9]      # BeltCharcoal (belt & dark tie)
    q[is_gold] = pal_rgb[12]     # AnchorGold (piping, buttons, trim!)
    q[is_white] = pal_rgb[10]    # UniformWhite (sailor collar, shirt, wide cuffs, pleated hem!)
    q[is_skin] = pal_rgb[0]      # SkinIvory (neck & stick wrists ONLY!)

    # --- Peaked Cap (c03): {CoatNavy, CoatNavyDark, AnchorGold} ---
    cap_gold = mask_cap & (R > 125) & (G > 90) & ((R - B) > 28)
    cap_dark = mask_cap & (~cap_gold) & (lum < 56)
    cap_navy = mask_cap & (~cap_gold) & (~cap_dark)
    q[cap_navy] = pal_rgb[7]     # CoatNavy crown
    q[cap_dark] = pal_rgb[8]     # CoatNavyDark band & visor
    q[cap_gold] = pal_rgb[12]    # AnchorGold cap piping!

    # --- Left Arm Red '风纪' Armband (c11): {CherryRed, CherryRedDark, ArmbandCream, AnchorGold} ---
    ab_white = mask_armband & (lum > 142) & ((R - G) < 38)
    ab_gold = mask_armband & (~ab_white) & (R > 145) & (G > 105) & ((R - B) > 35)
    ab_red_lo = mask_armband & (~ab_white) & (~ab_gold) & (lum < 68)
    ab_red_hi = mask_armband & (~ab_white) & (~ab_gold) & (~ab_red_lo)
    q[ab_red_hi] = pal_rgb[5]    # CherryRed
    q[ab_red_lo] = pal_rgb[6]    # CherryRedDark
    q[ab_gold] = pal_rgb[12]     # AnchorGold trim
    q[ab_white] = pal_rgb[15]    # ArmbandCream ('风纪' white lettering & border)

    # --- Waist Hanging Swallowtail Ribbons (c13): {UniformWhite, AnchorGold} ---
    rib_gold = mask_ribbon & ((R - B) > 26) & (lum < 205)
    rib_white = mask_ribbon & (~rib_gold)
    q[rib_white] = pal_rgb[10]   # UniformWhite
    q[rib_gold] = pal_rgb[12]    # AnchorGold edge/tips

    # --- Socks + Chunky Penny Loafers (c04, c05): {UniformWhite, LoaferNavy, BeltCharcoal, AnchorGold} ---
    leg_white = mask_leg & (lum > 142)
    leg_gold = mask_leg & (~leg_white) & (R > 128) & ((R - B) > 28)
    leg_sole = mask_leg & (~leg_white) & (~leg_gold) & (lum < 48)
    leg_upper = mask_leg & (~leg_white) & (~leg_gold) & (~leg_sole)
    q[leg_white] = pal_rgb[10]   # Crisp UniformWhite mid-calf socks
    q[leg_upper] = pal_rgb[14]   # Lifted LoaferNavy upper
    q[leg_sole] = pal_rgb[9]     # BeltCharcoal thick sole
    q[leg_gold] = pal_rgb[12]    # AnchorGold strap stud

    # --- Left Curled Spiral Ponytail (c02): PRESERVE EXACT SMOOTH UV RIBBON strictly in {HairSilver, HairSilverShade, HairMintSoft}! ---
    pt_mint  = mask_ponytail & ((G - R) > 4.5) & (G > 118)
    pt_shade = mask_ponytail & (~pt_mint) & ((lum < 148) | ((R - G) > 22))
    pt_light = mask_ponytail & (~pt_mint) & (~pt_shade)
    q[pt_light] = pal_rgb[1]     # HairSilver
    q[pt_shade] = pal_rgb[2]     # HairSilverShade (cleanly strips red cherry bounce!)
    q[pt_mint]  = pal_rgb[4]     # Delicate soft sage-mint HairMintSoft ribbon!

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


def clip_uv_mesh_by_plane_with_caps(polys_uv, n_out, d_val, cap_swatch_idx=7, cap_tuck_depth=0.022):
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


def make_cylinder_uv_polys(cx, cz, y_bot, y_top, r_bot, r_top, pal_idx=0, sides=12):
    su = swatch_uv(pal_idx)
    out = []
    ang = np.linspace(0.0, 2.0 * np.pi, sides, endpoint=False)
    ring_b = [np.array([cx + r_bot * np.cos(a), y_bot, cz + r_bot * np.sin(a)], dtype=np.float32) for a in ang]
    ring_t = [np.array([cx + r_top * np.cos(a), y_top, cz + r_top * np.sin(a)], dtype=np.float32) for a in ang]
    for i in range(sides):
        j = (i + 1) % sides
        out.append(([ring_b[i].copy(), ring_b[j].copy(), ring_t[j].copy(), ring_t[i].copy()], [su.copy()] * 4))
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

    lines = ["# Chu2uDungeon Hazel SOP v3.1 UV-Preserving 16-Color Quantized Part\n"]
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


def process_hazel(
    obj_path,
    tex_path,
    out_dir,
    total_height=1.28,
    body_scale_y=1.00,
    torso_scale_x=0.98,
    hair_scale_z=1.18,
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

    # Center spine strictly on X = 0 using LegL (cid=4) & LegR (cid=5)
    spine_x = float(0.5 * (V[comps[4], 0].mean() + V[comps[5], 0].mean()))
    V[:, 0] -= spine_x

    # Build 1024x1024 16-color quantized atlas PNG
    pal_path = os.path.join(out_dir, "Tex_Hazel_Palette.png")
    build_quantized_palette_atlas(tex_pil, V, UV, faces, face_uvs, comp_face_ids, pal_path)

    part_polys = defaultdict(list)
    ponytail_polys_uv = []   # (pts, uvs) preserving Tripo's exact smooth UV ribbon on TwinTailL!
    waist_ribbon_uv = []     # (pts, uvs) for gentle pendulum spring on TorsoPivot!

    # -------------------------------------------------------------------------
    # 1. CID 1 (Torso Coat + Sleeves): PRESERVE EXACT QUANTIZED UVs & Slice Arms cleanly!
    # -------------------------------------------------------------------------
    cid1_cuttable, cid1_torso_only = [], []
    for fi in comp_face_ids[1]:
        fa = faces[fi]
        fuv = face_uvs[fi]
        pts = [V[vi].copy() for vi in fa]
        ctr = np.mean(pts, axis=0)
        uvs = [remap_tripo_uv(UV[ti]) for ti in fuv]
        # Keep skirt hem (< 0.43) and collar/neck (> 0.67) strictly in Torso; slice shoulder sleeves cleanly!
        if ctr[1] < 0.435 or ctr[1] > 0.670:
            cid1_torso_only.append((pts, uvs))
        else:
            cid1_cuttable.append((pts, uvs))

    # Diagonal shoulder cut planes clearing the white sailor collar cleanly & placing the red armband inside ArmL!
    n_armL = np.array([0.9285, 0.3714, 0.0], dtype=np.float32)
    n_armR = np.array([-0.9285, 0.3714, 0.0], dtype=np.float32)
    d_arm = 0.3260

    torso_tmp, armL_uv, armL_cut_ctr = clip_uv_mesh_by_plane_with_caps(cid1_cuttable, n_armL, d_arm, cap_swatch_idx=7, cap_tuck_depth=0.022)
    torso_uv, armR_uv, armR_cut_ctr = clip_uv_mesh_by_plane_with_caps(torso_tmp, n_armR, d_arm, cap_swatch_idx=7, cap_tuck_depth=0.022)
    part_polys["Torso"].extend(cid1_torso_only)
    part_polys["Torso"].extend(torso_uv)
    part_polys["ArmL"].extend(armL_uv)
    part_polys["ArmR"].extend(armR_uv)

    # -------------------------------------------------------------------------
    # 2. CID 0 (Silver-Grey Bob Hair with Fused Raw Head): Strip raw head cleanly, KEEP 100% of hair!
    # -------------------------------------------------------------------------
    for fi in comp_face_ids[0]:
        fa = faces[fi]
        pts = [V[vi].copy() for vi in fa]
        ctr = np.mean(pts, axis=0)
        r, g, b = [float(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
        rad_xz = float(np.hypot(ctr[0], ctr[2]))

        # Protect ALL outer back-of-head hair (Z < -0.145) & top crown (Y > 1.015)!
        # Front bangs have neutral silver-grey R-B <= 17, whereas fused raw face skin has warm R-B > 24!
        is_back_or_crown_hair = (ctr[2] < -0.145) or (ctr[1] > 1.015)
        is_skin_inner = (not is_back_or_crown_hair) and (rad_xz < 0.255) and (r > 138 and (r - b) > 24 and (r - g) > 9)
        is_eye_paint = (
            abs(ctr[0]) < 0.175 and 0.74 <= ctr[1] <= 0.91 and 0.135 <= ctr[2] <= 0.184
            and ((r + g + b) / 3.0 < 125 or (b - r) > 8)
        )
        is_chin_bottom = (ctr[1] < 0.755 and abs(ctr[0]) < 0.165 and -0.14 < ctr[2] < 0.18)
        is_lower_face_speck = (abs(ctr[0]) < 0.132 and ctr[1] < 0.825 and 0.130 <= ctr[2] <= 0.184)
        if is_skin_inner or is_eye_paint or is_chin_bottom or is_lower_face_speck:
            continue

        lum = (r + g + b) / 3.0
        pal = 2 if lum < 142 else 1  # HairSilverShade vs HairSilver
        su = swatch_uv(pal)
        part_polys["Hair"].append((pts, [su.copy() for _ in pts]))

    # -------------------------------------------------------------------------
    # 3. CID 2 (Character-LEFT Low Curled Spiral Ponytail -> UV-Preserving 2-Bone PixelSpringBone TwinTailL!)
    # -------------------------------------------------------------------------
    for fi in comp_face_ids[2]:
        fa = faces[fi]
        fuv = face_uvs[fi]
        pts = [V[vi].copy() for vi in fa]
        uvs = [remap_tripo_uv(UV[ti]) for ti in fuv]
        ponytail_polys_uv.append((pts, uvs))

    # -------------------------------------------------------------------------
    # 4. Remaining Islands (cid = 3..36)
    # -------------------------------------------------------------------------
    for cid in range(3, len(comps)):
        fids = comp_face_ids[cid]

        # c03: Navy Peaked Officer Cap (UV-preserving quantized!)
        if cid == 3:
            for fi in fids:
                fa = faces[fi]
                fuv = face_uvs[fi]
                pts = [V[vi].copy() for vi in fa]
                uvs = [remap_tripo_uv(UV[ti]) for ti in fuv]
                part_polys["HeadAcc"].append((pts, uvs))
            continue

        # c06, c18, c19, c32, c33: Cap Gold Anchor-Wings Badge & Side Buttons (bold AnchorGold!)
        if cid in (6, 18, 19, 32, 33):
            su = swatch_uv(12)
            raw = [([V[vi].copy() for vi in faces[fi]], [su.copy() for _ in faces[fi]]) for fi in fids]
            if cid in (6, 18, 19):
                pts_a = np.array([p for pts, _ in raw for p in pts], dtype=np.float32)
                raw = inflate_and_scale_uv_polys(raw, pts_a.mean(axis=0), (1.06, 1.06, 1.12), inflate_dist=0.003)
            part_polys["HeadAcc"].extend(raw)
            continue

        # c14, c15, c16: Red Twin Cherries anchoring left ponytail root (mounted on HeadAcc -> hides spring joint cleanly!)
        if cid in (14, 15, 16):
            su = swatch_uv(5)  # Vivid CherryRed!
            raw = [([V[vi].copy() for vi in faces[fi]], [su.copy() for _ in faces[fi]]) for fi in fids]
            pts_a = np.array([p for pts, _ in raw for p in pts], dtype=np.float32)
            raw = inflate_and_scale_uv_polys(raw, pts_a.mean(axis=0), (1.08, 1.08, 1.08), inflate_dist=0.003)
            part_polys["HeadAcc"].extend(raw)
            continue

        # c04 (LegL) & c05 (LegR): Wire-thin bare SkinIvory thighs + crisp white socks + chunky navy loafers!
        if cid in (4, 5):
            lkey = "LegL" if cid == 4 else "LegR"
            skin_uv = swatch_uv(0)
            for fi in fids:
                fa = faces[fi]
                fuv = face_uvs[fi]
                pts = [V[vi].copy() for vi in fa]
                ctr = np.mean(pts, axis=0)
                if ctr[1] >= 0.258:
                    uvs = [skin_uv.copy() for _ in fa]
                else:
                    uvs = [remap_tripo_uv(UV[ti]) for ti in fuv]
                part_polys[lkey].append((pts, uvs))
            continue

        # c24 (Right Loafer gold stud) & c25 (Left Loafer gold stud)
        if cid in (24, 25):
            lkey = "LegL" if cid == 25 else "LegR"
            su = swatch_uv(12)
            for fi in fids:
                pts = [V[vi].copy() for vi in faces[fi]]
                part_polys[lkey].append((pts, [su.copy() for _ in pts]))
            continue

        # c08 (Right Hand) & c09 (Left Hand): Oversized faceted clay SkinIvory sphere hands!
        if cid in (8, 9):
            akey = "ArmL" if cid == 9 else "ArmR"
            su = swatch_uv(0)
            for fi in fids:
                pts = [V[vi].copy() for vi in faces[fi]]
                part_polys[akey].append((pts, [su.copy() for _ in pts]))
            continue

        # c11: Bold Red '风纪' Disciplinary Armband on Left Arm (UV-preserving quantized -> articulates with ArmL!)
        if cid == 11:
            raw = [([V[vi].copy() for vi in faces[fi]], [remap_tripo_uv(UV[ti]) for ti in face_uvs[fi]]) for fi in fids]
            pts_a = np.array([p for pts, _ in raw for p in pts], dtype=np.float32)
            raw = inflate_and_scale_uv_polys(raw, pts_a.mean(axis=0), (1.03, 1.03, 1.03), inflate_dist=0.002)
            part_polys["ArmL"].extend(raw)
            continue

        # c12: 3D White Waist Bow Loops (solid UniformWhite on Torso!)
        if cid == 12:
            su = swatch_uv(10)
            for fi in fids:
                pts = [V[vi].copy() for vi in faces[fi]]
                part_polys["Torso"].append((pts, [su.copy() for _ in pts]))
            continue

        # c13 (White Swallowtail Waist Ribbons) & c20 (Mint Jelly Charm) -> Gentle pendulum spring Part_WaistRibbon!
        if cid == 13:
            for fi in fids:
                pts = [V[vi].copy() for vi in faces[fi]]
                uvs = [remap_tripo_uv(UV[ti]) for ti in face_uvs[fi]]
                waist_ribbon_uv.append((pts, uvs))
            continue

        if cid == 20:
            su = swatch_uv(3)  # Vivid MintStreak jelly charm!
            raw = [([V[vi].copy() for vi in faces[fi]], [su.copy() for _ in faces[fi]]) for fi in fids]
            pts_a = np.array([p for pts, _ in raw for p in pts], dtype=np.float32)
            raw = inflate_and_scale_uv_polys(raw, pts_a.mean(axis=0), (1.12, 1.12, 1.12), inflate_dist=0.003)
            waist_ribbon_uv.extend(raw)
            continue

        # c07 (Gold Shoulder Cord), c10/c34/c35 (Gold Ship's Helm Wheel), c17 (Belt Buckles), c21..c31, c36 (Gold Anchor & Buttons)
        if cid in (7, 10, 17, 21, 22, 23, 26, 27, 28, 29, 30, 31, 34, 35, 36):
            if cid == 36:
                continue  # Tiny 1-face stray artifact behind brooch
            su = swatch_uv(12)  # AnchorGold
            raw = [([V[vi].copy() for vi in faces[fi]], [su.copy() for _ in faces[fi]]) for fi in fids]
            if cid in (10, 21):
                pts_a = np.array([p for pts, _ in raw for p in pts], dtype=np.float32)
                raw = inflate_and_scale_uv_polys(raw, pts_a.mean(axis=0), (1.06, 1.06, 1.08), inflate_dist=0.002)
            part_polys["Torso"].extend(raw)
            continue

        print(f"  [WARN] Unmatched island cid={cid}")

    part_polys["WaistRibbon"].extend(waist_ribbon_uv)

    # =========================================================================
    # SOP v3.1 DOWNSTREAM OVERHEAD ADAPTATION (Canonical 12-Metric Alignment + Slender Chibi Neck!)
    #   - Anchors coat hem cleanly at ~0.292m while lowering sailor collar (~0.646m) & shoulders (~0.585m)
    #   - Reveals a crisp ~4.6cm slender SkinIvory bare neck up into chin_y=0.692m (matches KomatsuMidori / Kuonrei!)
    # =========================================================================
    chin_y = 0.692  # Clean inside [0.63..0.71] -> reveals slender bare chibi neck + crisp sailor collar & black tie!
    head_pivot_y = chin_y

    def map_body_y(raw_y):
        # Anchor coat hem at Y=0.291 -> 0.292m, smoothly lower sailor collar (raw 0.717 -> 0.646m)
        return 0.292 + (raw_y - 0.291) * 0.831

    # 1. Single C0-continuous body transform shared identically by Torso, WaistRibbon, ArmL, and ArmR
    #    so EVERY vertex along the shoulder cut seam matches bit-for-bit (ZERO overlap / ZERO step)!
    def xform_body_shared(p):
        sh_t = float(np.clip((p[1] - 0.45) / 0.22, 0.0, 1.0))
        ax = abs(p[0])
        x_in = min(ax, 0.130)
        x_out = max(0.0, ax - 0.130)
        sgn = 1.0 if p[0] >= 0.0 else -1.0
        sx_in = torso_scale_x * (1.0 - 0.07 * sh_t)
        nx = sgn * (x_in * sx_in + x_out * 0.96)
        out_t = float(np.clip((x_in - 0.075) / 0.055, 0.0, 1.0))
        ny = map_body_y(p[1]) - 0.012 * sh_t * out_t
        nz = p[2] * 0.96
        return np.array([nx, ny, nz], dtype=np.float32)

    part_polys["Torso"] = [([xform_body_shared(p) for p in pts], uvs) for pts, uvs in part_polys["Torso"]]
    # Dainty slender SkinIvory chibi neck cylinder bridging sailor collar (0.605m) cleanly into Canonical_Head base (0.732m)!
    part_polys["Torso"].extend(make_cylinder_uv_polys(0.0, 0.004, 0.605, 0.732, 0.032, 0.029, pal_idx=0, sides=12))
    part_polys["WaistRibbon"] = [([xform_body_shared(p) for p in pts], uvs) for pts, uvs in part_polys["WaistRibbon"]]

    for akey in ("ArmL", "ArmR"):
        part_polys[akey] = [([xform_body_shared(p) for p in pts], uvs) for pts, uvs in part_polys[akey]]

    armL_cut_ctr = xform_body_shared(armL_cut_ctr)
    armR_cut_ctr = xform_body_shared(armR_cut_ctr)

    leg_sy = 0.94  # Raw leg height ~0.390 -> 0.390 * 0.94 = 0.367m (target 0.362m!)
    for lkey in ("LegL", "LegR"):
        part_polys[lkey] = [
            ([np.array([p[0] * 1.00, p[1] * leg_sy, p[2] * 0.96], dtype=np.float32) for p in pts], uvs)
            for pts, uvs in part_polys[lkey]
        ]

    # 2. Wrap Silver-Grey Bob Hair + Peaked Cap + Cherries + Left Curled Ponytail cleanly around Canonical_Head!
    hair_pts_all = np.array([p for pts, _ in part_polys["Hair"] for p in pts], dtype=np.float32)
    raw_hair_top = float(hair_pts_all[:, 1].max())
    raw_hair_bot = float(hair_pts_all[:, 1].min())
    raw_hair_w = float(hair_pts_all[:, 0].max() - hair_pts_all[:, 0].min())

    target_hair_top = 1.198  # Clean inside [1.13..1.23], aligns hair_w_over_h right onto 1.22x!
    target_hair_w = 0.676    # Clean inside [0.63..0.74]
    hair_bot_target = chin_y - 0.022  # 0.670m -> frames jawline warmly while cleanly showcasing slender bare neck!
    hx_scale = target_hair_w / max(1e-5, raw_hair_w)
    hy_scale = (target_hair_top - hair_bot_target) / max(1e-5, raw_hair_top - raw_hair_bot)
    hz_scale = hair_scale_z
    hair_z_shift = +0.008

    # Canonical_Head (after canonical_z_off = -0.044) spans Z in [-0.218..+0.226] and Canonical_FacePlate reaches Z = +0.241!
    # Keep head_ctr centered on Canonical_Head (z = +0.004) with clear_radii Z = 0.244 so ALL center bangs sit cleanly
    # OUTSIDE Canonical_Head (+0.226) and Canonical_FacePlate (+0.241) at Z in [+0.246..+0.264] (ZERO buried bangs, ZERO forehead shadow!).
    head_ctr = np.array([0.0, chin_y + 0.221, 0.004], dtype=np.float32)
    clear_radii = np.array([0.246, 0.244, 0.244], dtype=np.float32)

    def xform_head_pt(p, enforce_skull_wrap=False, tuck_front_bangs=False, cap_compress=False):
        nx = p[0] * hx_scale
        ny = hair_bot_target + (p[1] - raw_hair_bot) * hy_scale
        # Keep cap crown gracefully inside <= 1.31m while keeping visor & gold anchor badge crisp & bold!
        if cap_compress and ny > 1.150:
            ny = 1.150 + (ny - 1.150) * 0.56
        if p[2] > 0.06:
            nz = 0.06 * hz_scale + (p[2] - 0.06) * 1.06 + hair_z_shift
        else:
            nz = p[2] * hz_scale + hair_z_shift
            back_t = float(np.clip((0.06 - p[2]) / 0.16, 0.0, 1.0))
            nz -= 0.030 * back_t
        pt = np.array([nx, ny, nz], dtype=np.float32)
        if enforce_skull_wrap:
            # Ensure ALL center bangs & side locks stay cleanly OUTSIDE Canonical_Head (+0.226) & Canonical_FacePlate (+0.241)!
            d = pt - head_ctr
            norm_r = float(np.sqrt((d[0] / clear_radii[0]) ** 2 + (d[1] / clear_radii[1]) ** 2 + (d[2] / clear_radii[2]) ** 2))
            if 0.15 < norm_r < 1.0:
                pt = head_ctr + d * (1.0 / norm_r)
        if tuck_front_bangs and pt[2] > 0.254 and abs(pt[0]) < 0.22 and pt[1] < 1.14:
            # SOP v3.1 snug front bangs at Z in [+0.246..+0.266] (+0.5..2.5cm over FacePlate at +0.241 -> 100% visible, ZERO shadow!)
            pt[2] = 0.254 + (pt[2] - 0.254) * 0.28
        return pt

    part_polys["Hair"] = [([xform_head_pt(p, enforce_skull_wrap=True, tuck_front_bangs=True) for p in pts], uvs) for pts, uvs in part_polys["Hair"]]
    part_polys["HeadAcc"] = [([xform_head_pt(p, enforce_skull_wrap=False, tuck_front_bangs=False, cap_compress=True) for p in pts], uvs) for pts, uvs in part_polys["HeadAcc"]]

    # Transform Left Curled Ponytail smoothly using head transform (preserving exact UVs!)
    pt_xformed_uv = [
        ([xform_head_pt(p, enforce_skull_wrap=False, tuck_front_bangs=False, cap_compress=False) for p in pts], uvs)
        for pts, uvs in ponytail_polys_uv
    ]

    # 3. Compute exact anatomical pivots in RH world space
    def poly_bounds_uv(plist):
        arr = np.array([p for pts, _ in plist for p in pts], dtype=np.float32)
        return arr.min(axis=0), arr.max(axis=0), arr.mean(axis=0), arr

    t_min, t_max, _, _ = poly_bounds_uv(part_polys["Torso"])
    ll_min, ll_max, ll_avg, _ = poly_bounds_uv(part_polys["LegL"])
    lr_min, lr_max, lr_avg, _ = poly_bounds_uv(part_polys["LegR"])

    # Ponytail root pivot inside the red cherries cluster!
    pt_arr = np.array([p for pts, _ in pt_xformed_uv for p in pts], dtype=np.float32)
    top_pt = pt_arr[pt_arr[:, 1] >= float(pt_arr[:, 1].max()) - 0.04]
    twintailL_root = top_pt.mean(axis=0) if len(top_pt) else np.array([0.24, 0.78, -0.14], dtype=np.float32)

    # Waist ribbon pivot right behind the gold ship's helm wheel!
    _, wr_max, _, wr_arr = poly_bounds_uv(part_polys["WaistRibbon"])
    wr_top = wr_arr[wr_arr[:, 1] >= float(wr_max[1]) - 0.025]
    wr_piv = wr_top.mean(axis=0)
    wr_bot = wr_arr[wr_arr[:, 1] <= float(wr_arr[:, 1].min()) + 0.03]
    wr_tip = wr_bot.mean(axis=0) - wr_piv

    pivots = {
        "Torso":       [0.0, float(t_min[1] + 0.04), 0.0],
        "Head":        [0.0, float(head_pivot_y), 0.0],
        "Hair":        [0.0, float(head_pivot_y), 0.0],
        "HeadAcc":     [0.0, float(head_pivot_y), 0.0],
        "FacePlate":   [0.0, float(head_pivot_y), 0.0],
        "ArmL":        [float(armL_cut_ctr[0]), float(armL_cut_ctr[1] + 0.015), float(armL_cut_ctr[2])],
        "ArmR":        [float(armR_cut_ctr[0]), float(armR_cut_ctr[1] + 0.015), float(armR_cut_ctr[2])],
        "LegL":        [float(ll_avg[0]), float(ll_max[1] - 0.01), float(ll_avg[2] * 0.35)],
        "LegR":        [float(lr_avg[0]), float(lr_max[1] - 0.01), float(lr_avg[2] * 0.35)],
        "TwinTailL":   [float(twintailL_root[0]), float(twintailL_root[1]), float(twintailL_root[2])],
        "WaistRibbon": [float(wr_piv[0]), float(wr_piv[1]), float(wr_piv[2])],
    }

    all_y_max = max(float(poly_bounds_uv(part_polys[k])[1][1]) for k in ("Hair", "HeadAcc"))
    manifest = {
        "character": "Hazel",
        "height_meters": round(all_y_max, 4),
        "pivots_obj_rh": {k: [round(x, 5) for x in v] for k, v in pivots.items()},
        "pivots_unity_lh": {k: [round(-v[0], 5), round(v[1], 5), round(v[2], 5)] for k, v in pivots.items()},
        "spring_tips_unity_lh": {
            "WaistRibbon": [round(float(-wr_tip[0]), 5), round(float(wr_tip[1]), 5), round(float(wr_tip[2]), 5)],
        },
        "parts": {},
    }

    # Emit rigid articulated parts + single-bone WaistRibbon
    for part_name in ["Torso", "Hair", "HeadAcc", "ArmL", "ArmR", "LegL", "LegR", "WaistRibbon"]:
        piv = np.array(pivots[part_name], dtype=np.float32)
        obj_file = os.path.join(out_dir, f"Part_{part_name}.obj")
        nv, npoly, ntri = write_uv_part_obj(obj_file, part_polys[part_name], piv)
        manifest["parts"][part_name] = {"file": f"Part_{part_name}.obj", "verts": nv, "polys": npoly, "tris": ntri}

    # Emit UV-Preserving 2-segment Left Curled Spiral Ponytail spring chain (Part_TwinTailL_0.obj + Part_TwinTailL_1.obj)
    # Uses exact Sutherland-Hodgman UV-interpolating plane cut so the delicate pale sage-mint ribbon stays silky smooth!
    y_pt_top, y_pt_bot = float(pt_arr[:, 1].max()), float(pt_arr[:, 1].min())
    y_pt_mid = y_pt_top - 0.48 * (y_pt_top - y_pt_bot)
    seg0_uv, seg1_uv, cut_piv1 = clip_uv_mesh_by_plane_with_caps(
        pt_xformed_uv,
        n_out=[0.0, -1.0, 0.0],
        d_val=-y_pt_mid,
        cap_swatch_idx=1,
        cap_tuck_depth=0.042,
    )
    piv0_rh = np.array(pivots["TwinTailL"], dtype=np.float32)
    piv1_rh = np.array(cut_piv1, dtype=np.float32)
    seg1_pts = np.array([p for pts, _ in seg1_uv for p in pts], dtype=np.float32)
    bot_pts1 = seg1_pts[seg1_pts[:, 1] <= float(seg1_pts[:, 1].min()) + 0.04]
    tip1_rh = (bot_pts1.mean(axis=0) if len(bot_pts1) else seg1_pts.mean(axis=0)) - piv1_rh
    tip0_rh = piv1_rh - piv0_rh

    for seg_idx, (seg_uv, spiv, stip) in enumerate([(seg0_uv, piv0_rh, tip0_rh), (seg1_uv, piv1_rh, tip1_rh)]):
        seg_key = f"TwinTailL_{seg_idx}"
        manifest["pivots_obj_rh"][seg_key] = [round(float(x), 5) for x in spiv]
        manifest["pivots_unity_lh"][seg_key] = [round(float(-spiv[0]), 5), round(float(spiv[1]), 5), round(float(spiv[2]), 5)]
        manifest["spring_tips_unity_lh"][seg_key] = [round(float(-stip[0]), 5), round(float(stip[1]), 5), round(float(stip[2]), 5)]
        obj_file = os.path.join(out_dir, f"Part_{seg_key}.obj")
        nv, npoly, ntri = write_uv_part_obj(obj_file, seg_uv, spiv)
        manifest["parts"][seg_key] = {"file": f"Part_{seg_key}.obj", "verts": nv, "polys": npoly, "tris": ntri}

    # Mount Shared Canonical Head + FacePlate (UV Swatch 0 u=0.03125 -> pure SkinIvory!)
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

    print(f"PROCESSED_HAZEL_V1_OK -> {out_dir}")
    print(f"Quantized Atlas PNG: {os.path.getsize(pal_path)} B | Total Height (incl. peaked cap): {manifest['height_meters']} m")
    print(f"Total parts: {len(manifest['parts'])}, Total tris: {sum(p['tris'] for p in manifest['parts'].values())}")
    for k, info in manifest["parts"].items():
        print(f"  {k:12s}: verts={info['verts']:4d}, tris={info['tris']:4d}, pivot_unity={manifest['pivots_unity_lh'][k]}")


if __name__ == "__main__":
    base = os.path.join(
        os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
        "UnityProject", "Assets", "_Project", "Art", "Models", "Characters", "Hazel"
    )
    parser = argparse.ArgumentParser()
    parser.add_argument("--obj", default=os.path.join(base, "RawBaseline", "Mesh_Hazel_RawTripo.obj"))
    parser.add_argument("--tex", default=os.path.join(base, "RawBaseline", "Tex_Hazel_RawTripo.jpg"))
    parser.add_argument("--out", default=base)
    parser.add_argument("--height", type=float, default=1.28)
    parser.add_argument("--body-scale-y", type=float, default=1.00)
    parser.add_argument("--torso-scale-x", type=float, default=0.98)
    parser.add_argument("--hair-scale-z", type=float, default=1.18)
    parser.add_argument("--canonical-z-off", type=float, default=-0.044)
    args = parser.parse_args()
    process_hazel(
        args.obj, args.tex, args.out,
        total_height=args.height,
        body_scale_y=args.body_scale_y,
        torso_scale_x=args.torso_scale_x,
        hair_scale_z=args.hair_scale_z,
        canonical_z_off=args.canonical_z_off,
    )
