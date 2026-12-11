#!/usr/bin/env python3
"""
Tripo Smart Mesh P2 -> Articulated UV-Preserving 16-Color Quantized Chibi Pipeline for HazelChef
(灰泽满 · 厨娘服: Silver-Grey Bob + White Red/Mint-Ruffled Chef Headscarf + Iconic Left-Side
Spiral Roman-Curl Ponytail with Twin Red Cherries & Soft Sage-Mint Ribbon + White Ruffled Pinafore
Chef Apron with 3 Gold Diamond Buttons & Mint Lvdong Bunny Badge + Back Waist Bow + Blue-Grey Plaid
Pleated Skirt + Dark Knee-High Socks & Chunky Black Loafers).

Strictly follows Chu2uDungeon SOP v3.2:
  1. Preserves Tripo's exact UVs on ornate painted islands (c01 torso/apron/plaid skirt/sleeves,
     c02 white chef headscarf with crimson wavy trim & mint-green scalloped ruffle, c04 left spiral
     Roman-curl ponytail, c10/c13 Lvdong bunny badge + cream/cherry, c14 striped necktie, c05/c06 boots)
     strictly quantized to a curated 16-color flat toon palette (ZERO skin bleed on cloth/apron/headscarf!).
  2. Packs Tex_HazelChef_Palette.png (1024x1024, FilterMode.Point):
       - u in [0.0000 .. 0.0625]: pure Swatch 0 SkinIvory (identical to Hazel / HazelSchool for shared 24 faces!)
       - u in [0.0625 .. 0.1250]: 16 solid pure swatches for rigid/sculpted/capped parts
       - u in [0.1250 .. 1.0000]: per-region restricted-palette pixel-quantized crisp toon atlas
  3. Discards Tripo raw inner head (c03) & brows (c23, c24) and mounts shared
     _Shared/Canonical_Head.obj + _Shared/Canonical_FacePlate.obj (Spherical Normal Transfer).
  4. Splits left spiral Roman-curl ponytail (c04) into a 2-bone PixelSpringBone chain
     (Part_TwinTailL_0.obj + Part_TwinTailL_1.obj) anchored cleanly behind twin red cherries (c08, c09).
  5. Uses single C0-continuous xform_body_shared() for Torso, ArmL, ArmR -> 0.000mm shoulder seam continuity,
     with Net Neck Clearance locked right in [+0.045..+0.065] m!
"""

import argparse
import json
import os
from collections import defaultdict, deque
import numpy as np
from PIL import Image, ImageDraw
import mesh_slicer_common as msc

HAZEL_CHEF_PALETTE = [
    ("SkinIvory",        (252, 226, 212)),  # 0  MANDATORY Skin (matches Hazel Swatch 0 for Canonical_Head & 24 faces!)
    ("HairSilver",       (206, 210, 216)),  # 1  warm light silver/ash-grey fluffy bob & Roman curl
    ("HairSilverShade",  (166, 172, 182)),  # 2  cool silver-grey hair underside shadow depth
    ("HairMintSoft",     (152, 200, 184)),  # 3  delicate soft sage-mint spiral ribbon along Roman curl
    ("ApronWhite",       (248, 250, 254)),  # 4  crisp white chef headscarf, ruffled apron, sleeves & back bow
    ("ApronShade",       (214, 220, 234)),  # 5  cool ice-grey apron ruffle & headscarf fold shadow
    ("HeadscarfMint",    (140, 218, 178)),  # 6  fresh pastel mint-green headscarf scalloped border & Lvdong body
    ("HeadscarfMintDk",  ( 96, 176, 140)),  # 7  deeper mint shadow on headscarf ruffles & Lvdong outline crease
    ("CherryRed",        (210,  42,  54)),  # 8  vivid crimson red twin cherries, headscarf wavy stripe & Lvdong cherry
    ("CherryRedDark",    (154,  30,  42)),  # 9  deep crimson shadow on cherries
    ("ButtonGold",       (236, 194,  92)),  # 10 bright antique gold for 3 chest diamond buttons
    ("VestDark",         ( 76,  80,  94)),  # 11 cool slate-charcoal knit vest peeking at collar & back
    ("SkirtPlaidDark",   ( 52,  66,  98)),  # 12 rich slate-navy plaid skirt base & necktie base
    ("SkirtPlaidMid",    ( 92, 114, 152)),  # 13 medium steel-blue plaid bands & necktie stripes
    ("SkirtPlaidLight",  (148, 170, 204)),  # 14 crisp pale ice-blue plaid intersections (pops at 53 px/m!)
    ("LoaferCharcoal",   ( 44,  48,  60)),  # 15 chunky dark charcoal knee-high socks & penny loafers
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


def dilate_bool(mask, iters=1):
    arr = mask.astype(np.uint8)
    for _ in range(iters):
        p = np.pad(arr, 1, mode="edge")
        arr = np.maximum.reduce([
            p[:-2, :-2], p[:-2, 1:-1], p[:-2, 2:],
            p[1:-1, :-2], p[1:-1, 1:-1], p[1:-1, 2:],
            p[2:, :-2], p[2:, 1:-1], p[2:, 2:],
        ])
    return arr > 0


def build_quantized_palette_atlas(tex_pil, V, UV, faces, face_uvs, comp_face_ids, out_path):
    """
    Builds the 1024x1024 FilterMode.Point palette-locked texture:
      - x=[0..63]:   pure Swatch 0 SkinIvory (Canonical_Head UV u=0.03125)
      - x=[64..127]: 16 pure swatches (4px each)
      - x=[128..1023]: per-island restricted-palette pixel-quantized clean toon atlas!
    """
    atlas = np.zeros((ATLAS_H, ATLAS_W, 3), dtype=np.uint8)
    atlas[:, 0:64, :] = HAZEL_CHEF_PALETTE[0][1]
    for idx, (_, rgb) in enumerate(HAZEL_CHEF_PALETTE):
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

    # c01 sub-regions: neck (bare skin), wrist sticks, plaid skirt lower region
    neck_fids, wrist_fids, skirt_fids = [], [], []
    for fi in comp_face_ids[1]:
        ctr = V[faces[fi]].mean(axis=0)
        if ctr[1] > 0.695 and abs(ctr[0]) < 0.055:
            neck_fids.append(fi)
        if abs(ctr[0]) > 0.215 and ctr[1] < 0.515:
            wrist_fids.append(fi)
        if ctr[1] < 0.520:
            skirt_fids.append(fi)

    mask_bare_skin = make_uv_mask_from_fids(neck_fids + wrist_fids, dilate_iters=1)
    mask_skirt_zone = make_uv_mask_from_fids(skirt_fids, dilate_iters=3)
    mask_headscarf = make_uv_mask_from_fids(comp_face_ids[2], dilate_iters=4)
    mask_romancurl = make_uv_mask_from_fids(comp_face_ids[4], dilate_iters=4)
    mask_lvdong = make_uv_mask_from_fids(comp_face_ids[10] + comp_face_ids[13], dilate_iters=3)
    mask_tie = make_uv_mask_from_fids(comp_face_ids[14], dilate_iters=3)
    mask_boots = make_uv_mask_from_fids(
        comp_face_ids[5] + comp_face_ids[6] + comp_face_ids[17] + comp_face_ids[18] + comp_face_ids[19] + comp_face_ids[20],
        dilate_iters=4,
    )

    pal_rgb = np.array([rgb for _, rgb in HAZEL_CHEF_PALETTE], dtype=np.uint8)
    q = np.empty((ATLAS_H, UV_RIGHT_W, 3), dtype=np.uint8)

    # --- Default (c01 White Ruffled Apron + White Sleeves + Dark Vest + Plaid Skirt): ---
    q[:, :] = pal_rgb[4]  # ApronWhite default

    is_bare_skin = mask_bare_skin & (R > 165) & ((R - B) > 20) & ((R - G) > 8)
    # Blue-grey plaid skirt strictly in lower zone (and blue-shifted dark pixels)
    is_plaid = mask_skirt_zone & (~is_bare_skin) & (lum < 158) & ((B - R) > 4.0)
    is_plaid_light = is_plaid & (lum >= 102)
    is_plaid_mid = is_plaid & (lum >= 70) & (lum < 102)
    is_plaid_dark = is_plaid & (lum < 70)

    # Dark vest back & upper V-collar edge
    is_vest_dark = (~is_bare_skin) & (~is_plaid) & (lum < 118)
    # Apron/sleeve white vs crisp cool shade for pleats/ruffles
    is_apron_shade = (~is_bare_skin) & (~is_plaid) & (~is_vest_dark) & (lum < 194)
    is_apron_white = (~is_bare_skin) & (~is_plaid) & (~is_vest_dark) & (lum >= 194)

    q[is_apron_white] = pal_rgb[4]   # ApronWhite
    q[is_apron_shade] = pal_rgb[5]   # ApronShade
    q[is_vest_dark] = pal_rgb[11]    # VestDark
    q[is_plaid_dark] = pal_rgb[12]   # SkirtPlaidDark
    q[is_plaid_mid] = pal_rgb[13]    # SkirtPlaidMid
    q[is_plaid_light] = pal_rgb[14]  # SkirtPlaidLight
    q[is_bare_skin] = pal_rgb[0]     # SkinIvory (neck & tiny wrist gaps only!)

    # --- c02 White Chef Headscarf with Crimson Wavy Stripe + Mint-Green Scalloped Edge ---
    hs_red_raw = mask_headscarf & ((R - G) > 20) & ((R - B) > 16) & (R > 115)
    # Gently dilate 1px inside headscarf mask so the iconic crimson wavy trim stays bold & continuous at 53 px/m!
    hs_red = mask_headscarf & dilate_bool(hs_red_raw, iters=1)
    hs_mint = mask_headscarf & (~hs_red) & ((G - R) > 6.5) & (G > 125)
    hs_mint_dk = hs_mint & (lum < 168)
    hs_mint_hi = hs_mint & (lum >= 168)
    hs_white_sh = mask_headscarf & (~hs_red) & (~hs_mint) & (lum < 192)
    hs_white_hi = mask_headscarf & (~hs_red) & (~hs_mint) & (lum >= 192)
    q[hs_white_hi] = pal_rgb[4]      # ApronWhite
    q[hs_white_sh] = pal_rgb[5]      # ApronShade
    q[hs_mint_hi] = pal_rgb[6]       # HeadscarfMint
    q[hs_mint_dk] = pal_rgb[7]       # HeadscarfMintDk
    q[hs_red] = pal_rgb[8]           # CherryRed (crisp crimson wavy trim!)

    # --- c04 Iconic Left-Side Spiral Roman-Curl Ponytail: {HairSilver, HairSilverShade, HairMintSoft} ONLY! ---
    rc_mint = mask_romancurl & ((G - R) > 4.5) & (G > 118)
    rc_shade = mask_romancurl & (~rc_mint) & (lum < 150)
    rc_base = mask_romancurl & (~rc_mint) & (lum >= 150)
    q[rc_base] = pal_rgb[1]          # HairSilver
    q[rc_shade] = pal_rgb[2]         # HairSilverShade
    q[rc_mint] = pal_rgb[3]          # HairMintSoft

    # --- c10 + c13 Cute Mint Lvdong Bunny Badge + Cream + Red Cherry on Right Front Apron ---
    lv_red = mask_lvdong & ((R - G) > 25) & (R > 115)
    lv_eye = mask_lvdong & (~lv_red) & (lum < 105)
    lv_cream = mask_lvdong & (~lv_red) & (~lv_eye) & (lum > 208) & ((G - R) < 10)
    lv_mint_dk = mask_lvdong & (~lv_red) & (~lv_eye) & (~lv_cream) & (lum < 160)
    lv_mint_hi = mask_lvdong & (~lv_red) & (~lv_eye) & (~lv_cream) & (lum >= 160)
    q[lv_mint_hi] = pal_rgb[6]       # HeadscarfMint (bright emerald-mint Lvdong body!)
    q[lv_mint_dk] = pal_rgb[7]       # HeadscarfMintDk
    q[lv_cream] = pal_rgb[4]         # ApronWhite cream dollop
    q[lv_eye] = pal_rgb[15]          # LoaferCharcoal tiny cute eyes
    q[lv_red] = pal_rgb[8]           # CherryRed tiny cherry on top!

    # --- c14 Blue-Grey Diagonal Striped Necktie ---
    tie_stripe = mask_tie & (lum >= 92)
    tie_base = mask_tie & (lum < 92)
    q[tie_base] = pal_rgb[12]        # SkirtPlaidDark
    q[tie_stripe] = pal_rgb[13]      # SkirtPlaidMid

    # --- c05/c06/c17..c20 Dark Charcoal Knee-High Socks & Chunky Black Penny Loafers ---
    boot_hi = mask_boots & (lum >= 60)
    boot_lo = mask_boots & (lum < 60)
    q[boot_lo] = pal_rgb[15]         # LoaferCharcoal
    q[boot_hi] = pal_rgb[11]         # VestDark subtle cuff/vamp lift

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


def clip_uv_mesh_by_plane_with_caps(polys_uv, n_out, d_val, cap_swatch_idx=4, cap_tuck_depth=0.022):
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
        (0.0, 1.00),
        (cap_tuck_depth * 0.42, 0.91),
        (cap_tuck_depth * 0.82, 0.68),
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


def inflate_and_scale_uv_polys(polys_uv, center, scale_xyz, inflate_dist=0.0):
    s = np.array(scale_xyz, dtype=np.float32)
    c = np.array(center, dtype=np.float32)
    out = [([c + (p - c) * s for p in pts], [u.copy() for u in uvs]) for pts, uvs in polys_uv]
    if inflate_dist <= 1e-6:
        return out
    v_map, V_loc = {}, []
    faces_idx, faces_uv = [], []
    for pts, uvs in out:
        idxs = []
        for p in pts:
            k = (round(float(p[0]), 5), round(float(p[1]), 5), round(float(p[2]), 5))
            if k not in v_map:
                v_map[k] = len(V_loc)
                V_loc.append(p.copy())
            idxs.append(v_map[k])
        faces_idx.append(idxs)
        faces_uv.append(uvs)
    V_loc = np.array(V_loc, dtype=np.float32)
    vn = np.zeros_like(V_loc)
    for fa in faces_idx:
        if len(fa) < 3:
            continue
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

    lines = ["# Chu2uDungeon HazelChef SOP v3.2 UV-Preserving 16-Color Quantized Part\n"]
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


def process_hazel_chef(
    obj_path,
    tex_path,
    out_dir,
    total_height=1.24,
    torso_scale_x=0.98,
    hair_scale_z=1.10,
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

    # Center spine strictly on X = 0 using LegR (cid=5) & LegL (cid=6)
    spine_x = float(0.5 * (V[comps[5], 0].mean() + V[comps[6], 0].mean()))
    V[:, 0] -= spine_x

    # Build 1024x1024 16-color quantized atlas PNG
    pal_path = os.path.join(out_dir, "Tex_HazelChef_Palette.png")
    build_quantized_palette_atlas(tex_pil, V, UV, faces, face_uvs, comp_face_ids, pal_path)

    part_polys = defaultdict(list)

    # -------------------------------------------------------------------------
    # 1. c01 (Torso + White Ruffled Apron + Plaid Skirt + Sleeves) -> Clean Shoulder Slice!
    # -------------------------------------------------------------------------
    c01_cuttable, c01_torso_only = [], []
    for fi in comp_face_ids[1]:
        fa = faces[fi]
        fuv = face_uvs[fi]
        pts = [V[vi].copy() for vi in fa]
        ctr = np.mean(pts, axis=0)
        uvs = [remap_tripo_uv(UV[ti]) for ti in fuv]
        # Keep skirt (<0.435), apron shoulder frills & collar (>0.610), and center torso (|x|<0.095) intact!
        if ctr[1] < 0.435 or ctr[1] > 0.610 or abs(ctr[0]) < 0.095:
            c01_torso_only.append((pts, uvs))
        else:
            c01_cuttable.append((pts, uvs))

    n_armL = np.array([0.9285, 0.3714, 0.0], dtype=np.float32)
    n_armR = np.array([-0.9285, 0.3714, 0.0], dtype=np.float32)
    d_arm = 0.3240

    torso_tmp, armL_uv, armL_cut_ctr = clip_uv_mesh_by_plane_with_caps(c01_cuttable, n_armL, d_arm, cap_swatch_idx=4, cap_tuck_depth=0.022)
    torso_uv, armR_uv, armR_cut_ctr = clip_uv_mesh_by_plane_with_caps(torso_tmp, n_armR, d_arm, cap_swatch_idx=4, cap_tuck_depth=0.022)

    part_polys["Torso"].extend(c01_torso_only)
    part_polys["Torso"].extend(torso_uv)
    part_polys["ArmL"].extend(armL_uv)
    part_polys["ArmR"].extend(armR_uv)

    # -------------------------------------------------------------------------
    # 2. Back Waist Apron Bow (c07 loops + c21, c22 tails) -> Torso!
    # -------------------------------------------------------------------------
    white_uv = swatch_uv(4)
    shade_uv = swatch_uv(5)
    for cid in (7, 21, 22):
        for fi in comp_face_ids[cid]:
            fa = faces[fi]
            pts = [V[vi].copy() for vi in fa]
            r, g, b = [float(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
            su = shade_uv if (r + g + b) / 3.0 < 185 else white_uv
            part_polys["Torso"].append((pts, [su.copy() for _ in fa]))

    # -------------------------------------------------------------------------
    # 3. Striped Necktie (c14) + Mint Lvdong Bunny Badge (c10, c13) + 3 Gold Diamond Buttons (c25, c26, c27) -> Torso!
    # -------------------------------------------------------------------------
    for fi in comp_face_ids[14]:
        fa = faces[fi]
        part_polys["Torso"].append(([V[vi].copy() for vi in fa], [remap_tripo_uv(UV[ti]) for ti in face_uvs[fi]]))

    lvdong_raw = []
    for cid in (10, 13):
        for fi in comp_face_ids[cid]:
            fa = faces[fi]
            lvdong_raw.append(([V[vi].copy() for vi in fa], [remap_tripo_uv(UV[ti]) for ti in face_uvs[fi]]))
    if lvdong_raw:
        lv_pts = np.array([p for pts, _ in lvdong_raw for p in pts], dtype=np.float32)
        lvdong_raw = inflate_and_scale_uv_polys(lvdong_raw, lv_pts.mean(axis=0), (1.08, 1.08, 1.08), inflate_dist=0.0025)
        part_polys["Torso"].extend(lvdong_raw)

    gold_uv = swatch_uv(10)
    for cid in (25, 26, 27):
        btn_raw = [([V[vi].copy() for vi in faces[fi]], [gold_uv.copy() for _ in faces[fi]]) for fi in comp_face_ids[cid]]
        if btn_raw:
            b_pts = np.array([p for pts, _ in btn_raw for p in pts], dtype=np.float32)
            btn_raw = inflate_and_scale_uv_polys(btn_raw, b_pts.mean(axis=0), (1.18, 1.18, 1.22), inflate_dist=0.003)
            part_polys["Torso"].extend(btn_raw)

    # -------------------------------------------------------------------------
    # 4. Sphere Hands: c11 (ArmR) & c12 (ArmL) -> Pure Swatch 0 SkinIvory!
    # -------------------------------------------------------------------------
    skin_uv = swatch_uv(0)
    for cid, akey in ((11, "ArmR"), (12, "ArmL")):
        for fi in comp_face_ids[cid]:
            fa = faces[fi]
            part_polys[akey].append(([V[vi].copy() for vi in fa], [skin_uv.copy() for _ in fa]))

    # -------------------------------------------------------------------------
    # 5. Legs: c06/c18/c20/c16 (LegL, +X RH) & c05/c17/c19/c15 (LegR, -X RH)!
    # -------------------------------------------------------------------------
    for cid, lkey in ((6, "LegL"), (18, "LegL"), (20, "LegL"), (5, "LegR"), (17, "LegR"), (19, "LegR")):
        for fi in comp_face_ids[cid]:
            fa = faces[fi]
            part_polys[lkey].append(([V[vi].copy() for vi in fa], [remap_tripo_uv(UV[ti]) for ti in face_uvs[fi]]))
    for cid, lkey in ((16, "LegL"), (15, "LegR")):
        for fi in comp_face_ids[cid]:
            fa = faces[fi]
            part_polys[lkey].append(([V[vi].copy() for vi in fa], [skin_uv.copy() for _ in fa]))

    # -------------------------------------------------------------------------
    # 6. c00 (Pure Fluffy Silver-Grey Bob) -> Part_Hair! (100% detached from c03 raw head!)
    # -------------------------------------------------------------------------
    for fi in comp_face_ids[0]:
        fa = faces[fi]
        pts = [V[vi].copy() for vi in fa]
        r, g, b = [float(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
        lum = (r + g + b) / 3.0
        pal = 2 if lum < 145 else 1
        su = swatch_uv(pal)
        part_polys["Hair"].append((pts, [su.copy() for _ in fa]))

    # -------------------------------------------------------------------------
    # 7. c02 (White Red/Mint-Ruffled Chef Headscarf) -> Part_HeadAcc (UV-preserving quantized!)
    #    c08, c09 (Twin Glossy Red Cherries) -> Part_HeadAcc (solid CherryRed!)
    # -------------------------------------------------------------------------
    headscarf_polys = []
    for fi in comp_face_ids[2]:
        fa = faces[fi]
        headscarf_polys.append(([V[vi].copy() for vi in fa], [remap_tripo_uv(UV[ti]) for ti in face_uvs[fi]]))

    cherry_polys = []
    red_uv = swatch_uv(8)
    red_dk_uv = swatch_uv(9)
    for cid in (8, 9):
        raw_ch = []
        for fi in comp_face_ids[cid]:
            fa = faces[fi]
            pts = [V[vi].copy() for vi in fa]
            r, g, b = [float(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
            su = red_dk_uv if r < 145 else red_uv
            raw_ch.append((pts, [su.copy() for _ in fa]))
        if raw_ch:
            c_pts = np.array([p for pts, _ in raw_ch for p in pts], dtype=np.float32)
            raw_ch = inflate_and_scale_uv_polys(raw_ch, c_pts.mean(axis=0), (1.06, 1.06, 1.06), inflate_dist=0.002)
            cherry_polys.extend(raw_ch)

    # -------------------------------------------------------------------------
    # 8. c04 (Iconic Left-Side Spiral Roman-Curl Ponytail) -> 2-Bone PixelSpringBone Chain!
    # -------------------------------------------------------------------------
    romancurl_polys = []
    for fi in comp_face_ids[4]:
        fa = faces[fi]
        romancurl_polys.append(([V[vi].copy() for vi in fa], [remap_tripo_uv(UV[ti]) for ti in face_uvs[fi]]))

    # =========================================================================
    # SOP v3.2 DOWNSTREAM OVERHEAD ADAPTATION (13-Metric Alignment + Net Neck Clearance!)
    # =========================================================================
    chin_y = 0.692
    head_pivot_y = chin_y

    def map_body_y(raw_y):
        # Anchor plaid skirt hem (0.305 -> 0.300m), gently lower shoulder frills/collar (0.70 -> 0.632m) -> net neck ~0.060m!
        return 0.300 + (raw_y - 0.305) * 0.840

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

    def xform_torso_pt(p):
        pt = xform_body_shared(p)
        if p[1] > 0.695 and abs(p[0]) < 0.068:
            t_nk = float(np.clip((p[1] - 0.695) / 0.055, 0.0, 1.0))
            pt[0] *= (1.0 - 0.42 * t_nk)
            pt[1] = min(pt[1], 0.655)
        return pt

    part_polys["Torso"] = [([xform_torso_pt(p) for p in pts], uvs) for pts, uvs in part_polys["Torso"]]
    # Dainty slender SkinIvory neck cylinder bridging collar (0.605m) cleanly into Canonical_Head base (0.732m)!
    part_polys["Torso"].extend(make_cylinder_uv_polys(0.0, 0.010, 0.605, 0.732, 0.032, 0.029, pal_idx=0, sides=12))

    for akey in ("ArmL", "ArmR"):
        part_polys[akey] = [([xform_body_shared(p) for p in pts], uvs) for pts, uvs in part_polys[akey]]

    armL_cut_ctr = xform_body_shared(armL_cut_ctr)
    armR_cut_ctr = xform_body_shared(armR_cut_ctr)

    # Legs: raw top 0.403 -> scale 0.90 to ~0.363m (canonical target 0.362m!)
    leg_sy = 0.90
    for lkey in ("LegL", "LegR"):
        part_polys[lkey] = [
            ([np.array([p[0] * 1.00, p[1] * leg_sy, p[2] * 0.96], dtype=np.float32) for p in pts], uvs)
            for pts, uvs in part_polys[lkey]
        ]

    # Wrap Fluffy Silver-Grey Bob Hair snugly around Canonical_Head (Z in [-0.218..+0.226], FacePlate at +0.241)
    hair_pts_all = np.array([p for pts, _ in part_polys["Hair"] for p in pts], dtype=np.float32)
    raw_hair_top = float(hair_pts_all[:, 1].max())
    raw_hair_bot = float(hair_pts_all[:, 1].min())
    raw_hair_w = float(hair_pts_all[:, 0].max() - hair_pts_all[:, 0].min())

    target_hair_top = 1.194
    target_hair_w = 0.680
    hair_bot_target = chin_y - 0.020  # 0.672m
    hx_scale = target_hair_w / max(1e-5, raw_hair_w)
    hy_scale = (target_hair_top - hair_bot_target) / max(1e-5, raw_hair_top - raw_hair_bot)
    hz_scale = hair_scale_z

    head_ctr = np.array([0.0, chin_y + 0.221, 0.004], dtype=np.float32)
    clear_radii = np.array([0.246, 0.244, 0.244], dtype=np.float32)

    def xform_hair_pt(p, clamp_front=True, cap_compress=False):
        nx = p[0] * hx_scale
        ny = hair_bot_target + (p[1] - raw_hair_bot) * hy_scale
        if cap_compress and ny > 1.215:
            ny = 1.215 + (ny - 1.215) * 0.72
        nz = p[2] * hz_scale
        if clamp_front:
            q = np.array([nx, ny, nz], dtype=np.float32)
            rel = (q - head_ctr) / clear_radii
            d = float(np.linalg.norm(rel))
            if 1e-5 < d < 1.0:
                q = head_ctr + (rel / d) * clear_radii
                nx, ny, nz = float(q[0]), float(q[1]), float(q[2])
            if nz > 0.254 and abs(nx) < 0.195 and ny < chin_y + 0.365:
                nz = 0.254 + (nz - 0.254) * 0.28
        return np.array([nx, ny, nz], dtype=np.float32)

    part_polys["Hair"] = [([xform_hair_pt(p, clamp_front=True) for p in pts], uvs) for pts, uvs in part_polys["Hair"]]
    # Transform Chef Headscarf cleanly over the scaled bob hair with +1.2cm crown clearance (ZERO hair poking through!)
    def xform_headscarf_pt(p):
        q = xform_hair_pt(p, clamp_front=False, cap_compress=True)
        d = q - head_ctr
        dn = float(np.linalg.norm(d))
        if dn > 1e-5:
            q = q + (d / dn) * 0.012
        q[1] += 0.012
        return q

    headscarf_xformed = [
        ([xform_headscarf_pt(p) for p in pts], uvs)
        for pts, uvs in headscarf_polys
    ]

    # Transform Twin Red Cherries & Spiral Roman Curl in lockstep with lowered left shoulder!
    def xform_cherry_pt(p):
        nx = p[0] * hx_scale + 0.006
        ny = map_body_y(p[1]) + 0.022
        nz = p[2] * hz_scale + 0.030
        return np.array([nx, ny, nz], dtype=np.float32)

    def xform_romancurl_pt(p):
        nx = p[0] * hx_scale + 0.006
        ny = map_body_y(p[1]) + 0.018
        nz = p[2] * hz_scale + 0.024
        return np.array([nx, ny, nz], dtype=np.float32)

    part_polys["HeadAcc"] = headscarf_xformed + [([xform_cherry_pt(p) for p in pts], uvs) for pts, uvs in cherry_polys]
    romancurl_polys = [([xform_romancurl_pt(p) for p in pts], uvs) for pts, uvs in romancurl_polys]

    # Split Spiral Roman Curl cleanly into 2-Bone Spring Chain (TwinTailL_0 upper + TwinTailL_1 lower)
    rc_pts = np.array([p for pts, _ in romancurl_polys for p in pts], dtype=np.float32)
    rc_ymin = float(rc_pts[:, 1].min())
    rc_ymax = float(rc_pts[:, 1].max())
    rc_ymid = float(rc_ymin + (rc_ymax - rc_ymin) * 0.48)

    rc_top_pts = rc_pts[rc_pts[:, 1] >= (rc_ymax - 0.045)]
    pivot_rc0 = np.array([
        float(rc_top_pts[:, 0].mean()),
        float(rc_ymax - 0.016),
        float(rc_top_pts[:, 2].mean()),
    ], dtype=np.float32)

    rc_upper, rc_lower, rc_mid_ctr = clip_uv_mesh_by_plane_with_caps(
        romancurl_polys,
        n_out=[0.0, -1.0, 0.0],
        d_val=-rc_ymid,
        cap_swatch_idx=1,
        cap_tuck_depth=0.012,
    )
    pivot_rc1 = rc_mid_ctr.copy()
    rc_bot_pts = rc_pts[rc_pts[:, 1] <= (rc_ymin + 0.045)]
    rc_tip = np.array([
        float(rc_bot_pts[:, 0].mean()),
        float(rc_ymin),
        float(rc_bot_pts[:, 2].mean()),
    ], dtype=np.float32)

    part_polys["TwinTailL_0"] = rc_upper
    part_polys["TwinTailL_1"] = rc_lower

    # =========================================================================
    # COMPUTE CANONICAL RIG PIVOTS (RH OBJ) & EXPORT ALL PARTS
    # =========================================================================
    torso_pts = np.array([p for pts, _ in part_polys["Torso"] for p in pts], dtype=np.float32)
    legL_pts = np.array([p for pts, _ in part_polys["LegL"] for p in pts], dtype=np.float32)
    legR_pts = np.array([p for pts, _ in part_polys["LegR"] for p in pts], dtype=np.float32)

    pivots_rh = {
        "Torso":       np.array([0.0, float(torso_pts[:, 1].min()) + 0.032, 0.0], dtype=np.float32),
        "Head":        np.array([0.0, head_pivot_y, 0.0], dtype=np.float32),
        "Hair":        np.array([0.0, head_pivot_y, 0.0], dtype=np.float32),
        "HeadAcc":     np.array([0.0, head_pivot_y, 0.0], dtype=np.float32),
        "TwinTailL_0": pivot_rc0,
        "TwinTailL_1": pivot_rc1,
        "ArmL":        armL_cut_ctr.copy(),
        "ArmR":        armR_cut_ctr.copy(),
        "LegL":        np.array([float(legL_pts[:, 0].mean()), float(legL_pts[:, 1].max()) - 0.010, float(legL_pts[:, 2].mean())], dtype=np.float32),
        "LegR":        np.array([float(legR_pts[:, 0].mean()), float(legR_pts[:, 1].max()) - 0.010, float(legR_pts[:, 2].mean())], dtype=np.float32),
    }

    part_order = ["Torso", "Hair", "HeadAcc", "TwinTailL_0", "TwinTailL_1", "ArmL", "ArmR", "LegL", "LegR"]
    stats = {}
    for name in part_order:
        out_obj = os.path.join(out_dir, f"Part_{name}.obj")
        nv, nf, nt = write_uv_part_obj(out_obj, part_polys[name], pivots_rh[name])
        piv = pivots_rh[name]
        stats[name] = {
            "verts": nv,
            "faces": nf,
            "tris": nt,
            "pivot_unity": [round(-float(piv[0]), 5), round(float(piv[1]), 5), round(float(piv[2]), 5)],
        }

    # Mount shared _Shared/Canonical_Head.obj + _Shared/Canonical_FacePlate.obj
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
        return vcnt, fcnt, tcnt

    hv, hf, ht = mount_shared_obj("Canonical_Head.obj", "Part_Head.obj", canonical_z_off)
    fv, ff, ft = mount_shared_obj("Canonical_FacePlate.obj", "Part_FacePlate.obj", canonical_z_off)
    pivots_rh["FacePlate"] = pivots_rh["Head"].copy()
    stats["Head"] = {"verts": hv, "faces": hf, "tris": ht, "pivot_unity": [0.0, round(float(head_pivot_y), 5), 0.0]}
    stats["FacePlate"] = {"verts": fv, "faces": ff, "tris": ft, "pivot_unity": [0.0, round(float(head_pivot_y), 5), 0.0]}

    # Spring tip for TwinTailL_1 in Unity LH local space
    tip_rh = rc_tip - pivot_rc1
    spring_tips_lh = {
        "TwinTailL_1": [round(-float(tip_rh[0]), 5), round(float(tip_rh[1]), 5), round(float(tip_rh[2]), 5)],
    }

    all_y_max = max(float(np.array([p[1] for pts, _ in part_polys[k] for p in pts]).max()) for k in ("Hair", "HeadAcc"))
    manifest = {
        "character": "HazelChef",
        "source_raw_obj": os.path.basename(obj_path),
        "pipeline_version": "SOP_v3.2_UVPreserving_16Color_ChefApron_Headscarf_RomanCurl",
        "total_height_m": round(float(all_y_max), 4),
        "pivots_obj_rh": {k: [round(float(v[0]), 5), round(float(v[1]), 5), round(float(v[2]), 5)] for k, v in pivots_rh.items()},
        "pivots_unity_lh": {k: [round(-float(v[0]), 5), round(float(v[1]), 5), round(float(v[2]), 5)] for k, v in pivots_rh.items()},
        "spring_tips_unity_lh": spring_tips_lh,
        "parts": stats,
        "palette": [{"index": i, "name": n, "rgb": list(rgb)} for i, (n, rgb) in enumerate(HAZEL_CHEF_PALETTE)],
    }
    with open(os.path.join(out_dir, "rig_manifest.json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(manifest, f, indent=2)

    print(f"[HazelChef] Exported {len(stats)} parts + Tex_HazelChef_Palette.png -> {out_dir}")
    print(f"  total_height_m={manifest['total_height_m']} | ArmL_piv={pivots_rh['ArmL'].round(3)} | TwinTailL_0={pivot_rc0.round(3)}")


def main():
    parser = argparse.ArgumentParser(description="Process HazelChef Tripo Smart Mesh P2 -> Articulated Chibi parts.")
    parser.add_argument("--obj", default=r"UnityProject/Assets/_Project/Art/Models/Characters/HazelChef/RawBaseline/Mesh_HazelChef_RawTripo.obj")
    parser.add_argument("--tex", default=r"UnityProject/Assets/_Project/Art/Models/Characters/HazelChef/RawBaseline/Tex_HazelChef_RawTripo.jpg")
    parser.add_argument("--out", default=r"UnityProject/Assets/_Project/Art/Models/Characters/HazelChef")
    args = parser.parse_args()
    process_hazel_chef(args.obj, args.tex, args.out)


if __name__ == "__main__":
    main()
