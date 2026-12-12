#!/usr/bin/env python3
"""
Tripo Smart Mesh P2 -> Articulated UV-Preserving 16-Color Quantized Chibi Pipeline
for XiaoKioi (小柚雨 · 万圣猫耳幽灵披风 Q 版变体).

SOP v3.2 Petite Armless Ghost-Cloak Specification:
  1. Compact adorable Q-stature: ~0.92m hood dome (~1.075m incl. cat ears & curly green sprout)
     so she reads unmistakably petite and super-cute next to standard Kioi (~1.25m)!
  2. Strict ARMLESS Cloak Silhouette:
     - ZERO Part_ArmL.obj / Part_ArmR.obj! Round white ghost cloak covers both sides naturally.
     - Full empty sockets declared in rig_manifest.json (`sockets_local_unity_lh`: HandL, HandR)
       so 21 universal clips, held props, KioiLantern (floating cleanly beside right cloak),
       and Free Sandbox are 100% compatible with zero errors!
  3. Enlarged Q-Head + Shared Canonical_Head & Canonical_FacePlate:
     - Scaled cleanly to fit XiaoKioi's wide cat-ear ghost hood opening (`0.416m` W x `0.370m` H)
       with `"hood_no_shadow": true` so hood brim NEVER casts dark shadow over her bean eyes!
     - Preserves peeking Elf Ear tips (Swatch 0 SkinIvory), front ice-blue bangs & long cheek locks,
       iconic black 'X' bangs clip, curly green top sprout, 3 ice-grey-blue hood triangles,
       and 2 bright green hood drawstrings on chest!
  4. Adorable Short White Feet (Part_LegL / Part_LegR) + Short Spring Tail (Part_Tail):
     - Stubby white ghost feet toddle under the cloak hem; pale ice-blue tail pokes out the back
       with lightweight PixelSpringBone bounce!
"""

import argparse
import json
import os
from collections import defaultdict, deque
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

XIAOKIOI_PALETTE = [
    ("SkinIvory",        (252, 226, 214)),  # 0  MANDATORY Skin (Canonical_Head Swatch 0 + peeking elf ear tips + neck)
    ("CloakWhite",       (248, 249, 253)),  # 1  pure crisp snowy-white cat-ear ghost cloak, hood & stubby feet
    ("CloakCoolShade",   (224, 228, 238)),  # 2  clean cool-white inner hood/cloak fold shade
    ("CloakDeepShade",   (194, 200, 214)),  # 3  subtle interior hood shadow crease
    ("HoodTriBlue",      (184, 204, 224)),  # 4  signature 3 ice-grey-blue ghost triangles on hood brow
    ("HoodTriShade",     (154, 176, 200)),  # 5  deeper ice-blue triangle bevel
    ("HairIceBlue",      (204, 224, 238)),  # 6  pastel ice-blue bangs, long twin cheek locks & short back tail
    ("HairIceShade",     (168, 192, 214)),  # 7  cool mid-tone hair fold & lower lock shade
    ("HairLavender",     (180, 174, 218)),  # 8  subtle lavender tint on lower hair lock tips
    ("SproutGreen",      (118, 186,  92)),  # 9  vivid fresh leaf-green curly top sprout & hood drawstrings
    ("SproutGreenDark",  ( 84, 144,  66)),  # 10 deeper green sprout/drawstring underside
    ("SproutGreenLight", (156, 216, 120)),  # 11 bright green sprout highlight
    ("ClipCharcoal",     ( 68,  68,  84)),  # 12 lifted slate-charcoal for iconic 'X' bangs hairpin
    ("FootTint",         (236, 238, 246)),  # 13 soft pale ghost foot shading
    ("TailIce",          (192, 212, 230)),  # 14 cute pale ice-blue stubby back tail
    ("TailIceShade",     (156, 178, 202)),  # 15 soft tail underside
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


def clip_poly_uv_plane(pts, uvs, normal, d, keep_ge=True):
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
            t = float(np.clip(vi / denom if abs(denom) > 1e-8 else 0.5, 0.0, 1.0))
            out_p.append(pts[i] + t * (pts[j] - pts[i]))
            out_u.append(uvs[i] + t * (uvs[j] - uvs[i]))
    return out_p, out_u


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

    lines = ["# Chu2uDungeon XiaoKioi SOP v3.2 Petite Armless Ghost-Cloak Part\n"]
    for x, y, z in verts:
        lines.append(f"v {x:.6f} {y:.6f} {z:.6f}\n")
    for u, v in uvs:
        lines.append(f"vt {u:.6f} {v:.6f}\n")

    V_arr = np.array(verts, dtype=np.float32) if verts else np.zeros((0, 3), dtype=np.float32)
    vn_count, tris = 0, 0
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
    1024x1024 FilterMode.Point 16-color palette-locked atlas for XiaoKioi:
      - x=[0..63]: pure SkinIvory Swatch 0 (Canonical_Head!)
      - x=[64..127]: 16 pure solid swatches
      - x=[128..1023]: per-island clean quantization preserving the 3 ice-blue hood triangles
        on snowy white ghost cloak with ZERO skin/grey mud!
    """
    atlas = np.zeros((ATLAS_H, ATLAS_W, 3), dtype=np.uint8)
    atlas[:, 0:64, :] = XIAOKIOI_PALETTE[0][1]
    for idx, (_, rgb) in enumerate(XIAOKIOI_PALETTE):
        x0 = 64 + idx * 4
        atlas[:, x0:x0 + 4, :] = rgb

    src_pil = tex_pil.resize((UV_RIGHT_W, ATLAS_H), Image.LANCZOS).filter(ImageFilter.MedianFilter(3))
    src = np.array(src_pil, dtype=np.float32)
    R, G, B = src[:, :, 0], src[:, :, 1], src[:, :, 2]
    lum = (R + G + B) / 3.0
    blueness = B - R
    pal_rgb = np.array([rgb for _, rgb in XIAOKIOI_PALETTE], dtype=np.float32)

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

    def quantize_subset(region_mask, allowed_indices, out_img):
        if not np.any(region_mask):
            return
        pix = src[region_mask]
        sub_pal = pal_rgb[allowed_indices]
        diff = pix[:, None, :] - sub_pal[None, :, :]
        d2 = np.sum(diff * diff, axis=2)
        best = np.argmin(d2, axis=1)
        out_img[region_mask] = sub_pal[best].astype(np.uint8)

    # Identify hood forehead triangle faces (front-upper hood y in [0.76..0.94], z > 0.08)
    hood_tri_fids = []
    cloak_body_fids = []
    for fi in comp_face_ids[0]:
        fc = V[faces[fi]].mean(axis=0)
        if 0.74 <= fc[1] <= 0.96 and fc[2] > 0.05 and abs(fc[0]) < 0.24:
            hood_tri_fids.append(fi)
        else:
            cloak_body_fids.append(fi)

    mask_cloak = make_uv_mask(cloak_body_fids, dilate_iters=4)
    mask_hood_brow = make_uv_mask(hood_tri_fids, dilate_iters=3)
    mask_hair = make_uv_mask(comp_face_ids[2] + comp_face_ids[3] + comp_face_ids[5] + comp_face_ids[10] + comp_face_ids[13] + comp_face_ids[14], dilate_iters=2)

    out_right = np.full((ATLAS_H, UV_RIGHT_W, 3), XIAOKIOI_PALETTE[1][1], dtype=np.uint8)

    # Cloak & hood exterior: ultra-crisp snowy white (ZERO green seam bleed from sprout/drawstrings!)
    quantize_subset(mask_cloak, [1, 2], out_right)
    bright_cloak = mask_cloak & (lum > 180)
    out_right[bright_cloak] = XIAOKIOI_PALETTE[1][1]

    # Hood brow area: crisp white + distinct ice-grey-blue 3 triangles!
    quantize_subset(mask_hood_brow, [1, 4, 5], out_right)
    is_tri = mask_hood_brow & ((blueness > 6.0) | (lum < 216.0))
    out_right[is_tri] = XIAOKIOI_PALETTE[4][1]
    out_right[mask_hood_brow & (~is_tri)] = XIAOKIOI_PALETTE[1][1]

    # Hair locks & bangs: pastel ice-blue -> cool shade (sprout & drawstrings use solid Swatch 9 directly!)
    quantize_subset(mask_hair, [6, 7], out_right)

    atlas[:, UV_RIGHT_X0:, :] = out_right
    Image.fromarray(atlas, "RGB").save(out_path)


def process_xiaokioi(
    obj_path,
    tex_path,
    out_dir,
    total_height=1.075,
):
    os.makedirs(out_dir, exist_ok=True)
    V_raw, UV, faces, face_uvs = load_obj(obj_path)
    tex_pil = Image.open(tex_path).convert("RGB")

    V, _ = transform_raw_to_unity(V_raw, total_height)
    comps, vert_to_comp = find_connected_components(len(V), faces)
    comp_face_ids = defaultdict(list)
    for fi, fa in enumerate(faces):
        comp_face_ids[vert_to_comp[fa[0]]].append(fi)

    # Center strictly on X=0 & Z=0 using the two adorable white stubby feet (CID 6 & 7)
    feet_pts = np.vstack([V[comps[6]], V[comps[7]]])
    spine_x = float(feet_pts[:, 0].mean())
    spine_z = float(feet_pts[:, 2].mean())
    V[:, 0] -= spine_x
    V[:, 2] -= spine_z

    pal_path = os.path.join(out_dir, "Tex_XiaoKioi_Palette.png")
    build_quantized_palette_atlas(tex_pil, V, UV, faces, face_uvs, comp_face_ids, pal_path)

    part_polys = defaultdict(list)

    skin_uv = swatch_uv(0)
    white_uv = swatch_uv(1)
    foot_uv = swatch_uv(13)
    hair_uv = swatch_uv(6)
    green_uv = swatch_uv(9)
    clip_uv = swatch_uv(12)
    tail_uv = swatch_uv(14)

    # =========================================================================
    # 1. CID 0: White Cat-Ear Ghost Cloak -> Split cleanly at collar crease!
    #    - Lower cloak body (y <= 0.430) -> Part_Torso (armless round ghost cape!)
    #    - Upper cat-ear hood (y >= 0.375) -> Part_HeadAcc (5.5cm generous collar overlap -> moves with HeadPivot!)
    # =========================================================================
    n_up = np.array([0.0, 1.0, 0.0], dtype=np.float32)
    for fi in comp_face_ids[0]:
        fa = faces[fi]
        fuv = face_uvs[fi]
        pts = [V[vi].copy() for vi in fa]
        uvs = [remap_tripo_uv(UV[ti]) for ti in fuv]
        ys = [p[1] for p in pts]
        if min(ys) <= 0.430:
            tp, tu = clip_poly_uv_plane(pts, uvs, n_up, 0.430, keep_ge=False)
            if len(tp) >= 3:
                part_polys["Torso"].append((tp, tu))
        if max(ys) >= 0.375:
            hp, hu = clip_poly_uv_plane(pts, uvs, n_up, 0.375, keep_ge=True)
            if len(hp) >= 3:
                part_polys["HeadAcc"].append((hp, hu))

    # =========================================================================
    # 2. CID 1: Raw Head + Peeking Elf Ears -> Keep Elf Ear Tips on Part_Hair!
    #    (Central face/skull replaced by scaled Canonical_Head + Canonical_FacePlate!)
    # =========================================================================
    for fi in comp_face_ids[1]:
        fa = faces[fi]
        pts = [V[vi].copy() for vi in fa]
        fc = np.mean(pts, axis=0)
        if abs(fc[0]) > 0.215 and 0.47 <= fc[1] <= 0.62:
            part_polys["Hair"].append((pts, [skin_uv.copy() for _ in fa]))

    # =========================================================================
    # 3. Remaining CIDs (2..N-1)
    # =========================================================================
    for cid in range(2, len(comps)):
        fids = comp_face_ids[cid]
        if not fids:
            continue
        pts_c = V[comps[cid]]
        xc = float(pts_c[:, 0].mean())

        # CID 2, 3: Long front ice-blue twin cheek hair locks -> Part_Hair (wrap cleanly OUTSIDE scaled Q-head!)
        if cid in (2, 3):
            for fi in fids:
                fa = faces[fi]
                pts = [V[vi].copy() for vi in fa]
                out_pts = []
                for p in pts:
                    q = p.copy()
                    # Keep cheek hair locks proud in front of recessed Canonical_Head (z_front ~ 0.165)
                    if q[1] > 0.44 and q[2] > 0.08 and abs(q[0]) < 0.21:
                        q[2] = max(q[2], 0.182)
                    out_pts.append(q)
                part_polys["Hair"].append((out_pts, [remap_tripo_uv(UV[ti]) for ti in face_uvs[fi]]))

        # CID 4: Cute pale ice-blue stubby tail sticking out back -> Part_Tail (lightweight PixelSpringBone!)
        elif cid == 4:
            for fi in fids:
                fa = faces[fi]
                part_polys["Tail"].append(([V[vi].copy() for vi in fa], [tail_uv.copy() for _ in fa]))

        # CID 5, 10, 13, 14: FULL fluffy front bangs -> PRESERVE 100% ORIGINAL LENGTH (DO NOT LIFT!),
        # keep cleanly +1.4..2.8cm AHEAD of recessed FacePlate (z ~ 0.166) so iconic V-bangs hang right between her eyes!
        elif cid in (5, 10, 13, 14):
            for fi in fids:
                fa = faces[fi]
                pts = [V[vi].copy() for vi in fa]
                out_pts = []
                for p in pts:
                    q = p.copy()
                    # Pull front bangs cleanly forward relative to recessed head (never eaten by Canonical_Head!)
                    if q[2] > 0.09 and q[1] > 0.50:
                        q[2] = float(np.clip(q[2] + 0.012, 0.184, 0.236))
                    out_pts.append(q)
                part_polys["Hair"].append((out_pts, [hair_uv.copy() for _ in fa]))

        # CID 6 (x < 0 LegR), CID 7 (x > 0 LegL): Adorable short white stubby feet (gently plumped Z depth 1.22x!)
        elif cid in (6, 7):
            lkey = "LegL" if xc > 0.0 else "LegR"
            for fi in fids:
                fa = faces[fi]
                pts = [np.array([V[vi][0], V[vi][1], V[vi][2] * 1.22], dtype=np.float32) for vi in fa]
                yc_f = float(np.mean([p[1] for p in pts]))
                uv_c = foot_uv if yc_f < 0.045 else white_uv
                part_polys[lkey].append((pts, [uv_c.copy() for _ in fa]))

        # CID 8, 9: Curly green top sprout -> Part_HeadAcc (bright SproutGreen!)
        elif cid in (8, 9):
            for fi in fids:
                fa = faces[fi]
                part_polys["HeadAcc"].append(([V[vi].copy() for vi in fa], [green_uv.copy() for _ in fa]))

        # CID 11, 12: Iconic black 'X' bangs hairpin -> Part_HeadAcc (flush right on outer right bang!)
        elif cid in (11, 12):
            for fi in fids:
                fa = faces[fi]
                pts = [V[vi].copy() + np.array([0.0, 0.0, 0.018], dtype=np.float32) for vi in fa]
                part_polys["HeadAcc"].append((pts, [clip_uv.copy() for _ in fa]))

        # CID 15, 16: Tiny baked brow bars on raw Tripo face -> discard (FacePlate renders all expressions!)
        elif cid in (15, 16):
            continue

        # CID 17, 18: Two bright green hood drawstrings on chest -> Part_Torso!
        elif cid in (17, 18):
            for fi in fids:
                fa = faces[fi]
                part_polys["Torso"].append(([V[vi].copy() for vi in fa], [green_uv.copy() for _ in fa]))

        else:
            for fi in fids:
                part_polys["Torso"].append(([V[vi].copy() for vi in faces[fi]], [white_uv.copy() for _ in faces[fi]]))

    # =========================================================================
    # 4. COMPUTE PIVOTS & FULL COMPATIBILITY SOCKETS (ARMLESS!)
    # =========================================================================
    head_pivot_y = 0.405
    ll_arr = np.array([p for pts, _ in part_polys["LegL"] for p in pts], dtype=np.float32)
    lr_arr = np.array([p for pts, _ in part_polys["LegR"] for p in pts], dtype=np.float32)
    tail_arr = np.array([p for pts, _ in part_polys["Tail"] for p in pts], dtype=np.float32)

    # Tail root at cloak exit (closest point to spine x=0, z=-0.08)
    tail_root_mask = (tail_arr[:, 0] <= float(tail_arr[:, 0].min()) + 0.08)
    tail_piv = tail_arr[tail_root_mask].mean(axis=0) if np.any(tail_root_mask) else np.array([0.05, 0.11, -0.10], dtype=np.float32)
    tail_tip_mask = (tail_arr[:, 0] >= float(tail_arr[:, 0].max()) - 0.06)
    tail_tip = (tail_arr[tail_tip_mask].mean(axis=0) - tail_piv) if np.any(tail_tip_mask) else np.array([0.26, 0.08, -0.12], dtype=np.float32)

    pivots = {
        "Torso":     [0.0, 0.240, 0.0],
        "Head":      [0.0, float(head_pivot_y), 0.0],
        "Hair":      [0.0, float(head_pivot_y), 0.0],
        "HeadAcc":   [0.0, float(head_pivot_y), 0.0],
        "FacePlate": [0.0, float(head_pivot_y), 0.0],
        # Empty virtual shoulder pivots right at outer cloak edges -> NO ArmL/ArmR mesh, FULL socket compatibility!
        "ArmL":      [0.240, 0.295, 0.040],
        "ArmR":      [-0.240, 0.295, 0.040],
        "LegL":      [float(ll_arr[:, 0].mean()), float(ll_arr[:, 1].max() - 0.015), float(ll_arr[:, 2].mean() * 0.4)],
        "LegR":      [float(lr_arr[:, 0].mean()), float(lr_arr[:, 1].max() - 0.015), float(lr_arr[:, 2].mean() * 0.4)],
        "Tail":      [float(tail_piv[0]), float(tail_piv[1]), float(tail_piv[2])],
    }

    manifest = {
        "character": "XiaoKioi",
        "height_meters": round(float(total_height), 4),
        "armless_cloak": True,
        "hood_no_shadow": True,
        "pivots_obj_rh": {k: [round(x, 5) for x in v] for k, v in pivots.items()},
        "pivots_unity_lh": {k: [round(-v[0], 5), round(v[1], 5), round(v[2], 5)] for k, v in pivots.items()},
        "spring_tips_unity_lh": {
            "Tail": [round(float(-tail_tip[0]), 5), round(float(tail_tip[1]), 5), round(float(tail_tip[2]), 5)],
        },
        # Floating hand sockets cleanly outside cloak sides so KioiLantern & held props hover naturally without clipping cloak!
        "sockets_local_unity_lh": {
            "HandL": [-0.135, -0.010, 0.045],
            "HandR": [0.135, -0.010, 0.045],
        },
        "parts": {},
    }

    # Write ONLY Torso, Hair, HeadAcc, LegL, LegR, Tail (STRICTLY NO Part_ArmL.obj or Part_ArmR.obj!)
    for part_name in ["Torso", "Hair", "HeadAcc", "LegL", "LegR", "Tail"]:
        piv = np.array(pivots[part_name], dtype=np.float32)
        nv, npoly, ntri = write_uv_part_obj(os.path.join(out_dir, f"Part_{part_name}.obj"), part_polys[part_name], piv)
        manifest["parts"][part_name] = {"file": f"Part_{part_name}.obj", "verts": nv, "polys": npoly, "tris": ntri}

    # Mount Shared Canonical_Head & Canonical_FacePlate scaled snugly to XiaoKioi's chubby Q-head inside the ghost hood!
    shared_dir = os.path.normpath(os.path.join(out_dir, "..", "_Shared"))

    def mount_scaled_shared(src_name, dst_name, sx, sy, sz, z_off, y_off=0.0):
        src_p = os.path.join(shared_dir, src_name)
        dst_p = os.path.join(out_dir, dst_name)
        out_l = []
        vcnt, fcnt, tcnt = 0, 0, 0
        with open(src_p, "r", encoding="utf-8") as sf:
            for line in sf:
                if line.startswith("v "):
                    ps = line.split()
                    x = float(ps[1]) * sx
                    y = float(ps[2]) * sy + y_off
                    z = float(ps[3]) * sz + z_off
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

    # Recessed Q-skull sits cleanly BEHIND XiaoKioi's fluffy front bangs (z_front ~ 0.161 -> bangs at 0.184..0.236 stay 100% intact!)
    manifest["parts"]["Head"] = mount_scaled_shared("Canonical_Head.obj", "Part_Head.obj", sx=0.94, sy=0.83, sz=0.78, z_off=-0.012, y_off=0.002)
    # Taller vertically-amplified FacePlate compensates for 34-deg top-down foreshortening so vertical bean eyes read EXTRA TALL & CUTE!
    manifest["parts"]["FacePlate"] = mount_scaled_shared("Canonical_FacePlate.obj", "Part_FacePlate.obj", sx=0.95, sy=0.96, sz=0.79, z_off=-0.010, y_off=-0.020)

    with open(os.path.join(out_dir, "rig_manifest.json"), "w", encoding="utf-8") as mf:
        json.dump(manifest, mf, indent=2)

    print(f"PROCESSED_XIAOKIOI_SOP_V32_OK -> {out_dir}")
    print(f"Palette: {os.path.getsize(pal_path)} B | Height (incl. cat ears): {manifest['height_meters']} m | Armless: True")
    print(f"Total parts: {len(manifest['parts'])}, Total tris: {sum(p['tris'] for p in manifest['parts'].values())}")
    for k, info in manifest["parts"].items():
        print(f"  {k:12s}: verts={info['verts']:4d}, tris={info['tris']:4d}, pivot_lh={manifest['pivots_unity_lh'][k]}")


if __name__ == "__main__":
    base = os.path.join(
        os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
        "UnityProject", "Assets", "_Project", "Art", "Models", "Characters", "XiaoKioi"
    )
    parser = argparse.ArgumentParser()
    parser.add_argument("--obj", default=os.path.join(base, "RawBaseline", "Mesh_XiaoKioi_RawTripo.obj"))
    parser.add_argument("--tex", default=os.path.join(base, "RawBaseline", "Tex_XiaoKioi_RawTripo.jpg"))
    parser.add_argument("--out", default=base)
    args = parser.parse_args()
    process_xiaokioi(args.obj, args.tex, args.out)
