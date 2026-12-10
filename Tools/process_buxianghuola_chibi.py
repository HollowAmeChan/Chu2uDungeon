#!/usr/bin/env python3
"""
Tripo Smart Mesh P2 -> Articulated UV-Preserving 16-Color Quantized Chibi Pipeline for Buxianghuola (不响嚯啦 · SP Hidden).

v3 Architecture (SOP v3.0 + Ornate Costume UV-Quantized Extension):
  1. Preserves Tripo's exact UVs on ornate painted surfaces (Torso V-collar/bunny emblem/apron/skirt,
     flared Japanese sleeves & crimson inner lining, ruffled socks/boots, and bunny ears!) while
     pixel-quantizing Tex_Buxianghuola_RawTripo.jpg STRICTLY to our curated 16-color flat toon palette
     with per-part restricted sub-palettes (ZERO baked lighting, ZERO JPG mud, ZERO polygon bloat,
     and ZERO coarse-quad stair-stepping!).
  2. Packs Tex_Buxianghuola_Palette.png (1024x1024, FilterMode.Point):
       - u in [0.0000 .. 0.0625]: pure Swatch 0 SkinIvory (Canonical_Head UV u=0.03125 works automatically!)
       - u in [0.0625 .. 0.1250]: 16 solid pure swatches for rigid/extruded/capped parts (Hair, Shide, Bows, Caps)
       - u in [0.1250 .. 1.0000]: per-part restricted-palette quantized crisp toon atlas (u' = 0.125 + u * 0.875)
  3. Removes the 3-face dark-brown smudge on the lower-left white apron (remaps cleanly to solid ShideWhite).
  4. Full cozy cheek-wrapping hair: raises chin_y to 0.695m (opens V-collar & gold bunny emblem cleanly),
     keeps full-length cheek locks extending down to jawline + preserves the asymmetrical collarbone lock!
  5. Bold symmetrical crimson ear bows (1.48x scale + 15mm inflation) & plump gold bells (1.18x) to counter
     53 px/m internal outline darkening.
  6. Deep 7.5cm tucked back-hair curtain (Part_Tail_0..1) engineered for HeadPivot low-cone gentle spring drape!
"""

import argparse
import json
import os
from collections import defaultdict, deque
import numpy as np
from PIL import Image, ImageDraw
import mesh_slicer_common as msc

BUXIANGHUOLA_PALETTE = [
    ("SkinIvory",      (252, 224, 206)),  # 0  MANDATORY Skin (Canonical_Head Swatch 0 + neck/shoulders/hands/legs)
    ("HairMint",       (194, 222, 150)),  # 1  fresh light mint-green main hair & back flowing hair strands
    ("HairMintShade",  (156, 190, 112)),  # 2  celadon-green inner/underside hair strand depth
    ("EarCream",       (248, 236, 222)),  # 3  warm cream-white upright tall bunny ears
    ("EarPink",        (246, 194, 198)),  # 4  soft peach-blush inner bunny ears
    ("ShideWhite",     (250, 248, 246)),  # 5  crisp white paper shide, flared sleeves, maid apron, frills, socks
    ("LaceCream",      (236, 224, 204)),  # 6  warm cream boot bows & crisscross shoelaces
    ("MikoRed",        (196,  36,  52)),  # 7  vivid shrine-maiden crimson: ear/sleeve bows, collar/skirt trim, mizuhiki knot, tassels
    ("MikoRedDark",    (138,  24,  38)),  # 8  deep crimson inner shadow lining
    ("BellGold",       (224, 184,  96)),  # 9  warm shrine-bell gold: ear bells, chest bunny emblem, ribbon/boot bells
    ("GoldShade",      (178, 134,  62)),  # 10 antique bronze-gold shadow/detail
    ("DressBrown",     ( 82,  52,  42)),  # 11 rich espresso-chocolate brown: pleated skirt, V-collar, waist bow, ribbons
    ("DressBrownDark", ( 56,  36,  30)),  # 12 deep dark roast brown: cuff/collar dark contrast
    ("BootBrown",      ( 96,  58,  44)),  # 13 chunky warm dark-brown platform boots
    ("BootSoleDark",   ( 64,  40,  32)),  # 14 chunky platform boot soles
    ("RibGreenAccent", (124, 174, 108)),  # 15 subtle sage-green piping/accent
]

ATLAS_W = 1024
ATLAS_H = 1024
UV_RIGHT_X0 = 128  # u = 0.125
UV_RIGHT_W = ATLAS_W - UV_RIGHT_X0  # 896 px


def swatch_uv(idx):
    """UV inside the left solid swatch strip (u in [0.0625 .. 0.125], or u=0.03125 for Swatch 0 Skin)."""
    if idx == 0:
        return np.array([0.03125, 0.50], dtype=np.float32)
    u = 0.0625 + (idx + 0.5) * (0.0625 / 16.0)
    return np.array([u, 0.50], dtype=np.float32)


def remap_tripo_uv(uv):
    """Maps original Tripo UV [0..1]x[0..1] into the right quantized atlas panel [0.125..1.0]x[0..1]."""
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


def is_miko_red(r, g, b):
    return (r > 92 and g < 88 and b < 92 and (r - g) > 38 and (r - b) > 34)


def build_quantized_palette_atlas(tex_pil, V, UV, faces, face_uvs, comp_face_ids, out_path):
    """
    Builds the 1024x1024 FilterMode.Point palette-locked texture:
      - Left strip x=[0..63]: pure Swatch 0 SkinIvory (for _Shared/Canonical_Head.obj!)
      - Left strip x=[64..127]: 16 pure swatches (4px columns each) for solid/extruded parts
      - Right panel x=[128..1023]: per-island restricted-palette pixel-quantized clean toon atlas!
        STRICTLY prevents SkinIvory from ever bleeding onto white flared sleeves, apron, or socks!
    """
    atlas = np.zeros((ATLAS_H, ATLAS_W, 3), dtype=np.uint8)
    atlas[:, 0:64, :] = BUXIANGHUOLA_PALETTE[0][1]
    for idx, (_, rgb) in enumerate(BUXIANGHUOLA_PALETTE):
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

    mask_ear = make_uv_mask_from_fids(comp_face_ids[6] + comp_face_ids[7], dilate_iters=4)
    mask_leg = make_uv_mask_from_fids(comp_face_ids[2] + comp_face_ids[3], dilate_iters=4)

    # STRICT bare-skin UV mask: ONLY neck V-opening (y>0.64, |x|<0.085) & bare upper shoulders (y>0.615, |x| in 0.145..0.235)!
    # ZERO white sleeves, ZERO sleeve cuffs, ZERO apron, ZERO ruffled socks can EVER pick up SkinIvory!
    bare_skin_fids = []
    for fi in comp_face_ids[1]:
        ctr = V[faces[fi]].mean(axis=0)
        in_neck = (ctr[1] > 0.640 and abs(ctr[0]) < 0.085 and ctr[2] > 0.030)
        in_shoulder = (ctr[1] > 0.615 and 0.145 <= abs(ctr[0]) <= 0.235 and ctr[2] > -0.025)
        if in_neck or in_shoulder:
            bare_skin_fids.append(fi)
    mask_bare_skin = make_uv_mask_from_fids(bare_skin_fids, dilate_iters=1)

    q = np.empty((ATLAS_H, UV_RIGHT_W, 3), dtype=np.uint8)
    pal_rgb = np.array([rgb for _, rgb in BUXIANGHUOLA_PALETTE], dtype=np.uint8)

    # Pure crisp ShideWhite default for ALL white sleeves, apron, shoulder frills, and skirt ruffle!
    q[:, :] = pal_rgb[5]

    # --- Torso & Flared Sleeves clean toon rules (ZERO skin bleed on cloth!) ---
    is_red_hi = (R > 118) & (G < 86) & (B < 92) & ((R - G) > 38)
    is_red_lo = (~is_red_hi) & (R > 82) & (G < 72) & (B < 76) & ((R - G) > 28) & ((R - B) > 24)
    is_gold   = (~is_red_hi) & (~is_red_lo) & (R > 138) & (G > 96) & (B < 118) & ((R - B) > 38) & ((G - B) > 16) & (lum < 210)
    is_skin   = mask_bare_skin & (~is_red_hi) & (~is_red_lo) & (~is_gold) & (R > 188) & (G > 140) & (B > 105) & ((R - B) > 30) & ((R - G) < 56) & (lum < 224)
    is_brown  = (~is_red_hi) & (~is_red_lo) & (~is_gold) & (~is_skin) & (lum < 126)

    q[is_brown]  = pal_rgb[11]  # DressBrown
    q[is_skin]   = pal_rgb[0]   # SkinIvory (STRICTLY neck & bare shoulders only!)
    q[is_gold]   = pal_rgb[9]   # BellGold
    q[is_red_lo] = pal_rgb[8]   # MikoRedDark
    q[is_red_hi] = pal_rgb[7]   # MikoRed

    # --- Bunny Ears UV island: STRICTLY {EarCream (3), EarPink (4)} ---
    ear_pink = mask_ear & ((R - G) > 9.5) & (R > 190) & (G < 224)
    ear_cream = mask_ear & (~ear_pink)
    q[ear_cream] = pal_rgb[3]  # EarCream
    q[ear_pink]  = pal_rgb[4]  # EarPink

    # --- Socks + Chunky Boots UV island: STRICTLY {ShideWhite (5), BootBrown (13), BootSoleDark (14)} -> ZERO skin bleed on socks/shoes! ---
    # (Bare legs above y=0.258 already use solid Swatch 0 SkinIvory!)
    leg_boot_dark = mask_leg & (lum < 56)
    leg_boot      = mask_leg & (lum >= 56) & (lum < 128)
    leg_sock      = mask_leg & (~leg_boot_dark) & (~leg_boot)
    q[leg_sock]      = pal_rgb[5]   # Pure crisp ShideWhite ruffled ankle socks & boot cuff edge!
    q[leg_boot]      = pal_rgb[13]  # BootBrown
    q[leg_boot_dark] = pal_rgb[14]  # BootSoleDark

    atlas[:, UV_RIGHT_X0:, :] = q
    Image.fromarray(atlas).save(out_path, "PNG", optimize=True)
    return atlas


def clip_poly_uv_halfspace(pts, uvs, n, d, keep_le=True):
    """Sutherland-Hodgman polygon clipper that simultaneously interpolates both XYZ and UV!"""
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
    # Deduplicate consecutive identical verts
    cp, cu = [], []
    for p, u in zip(out_p, out_u):
        if not cp or np.linalg.norm(p - cp[-1]) > 1e-6:
            cp.append(p)
            cu.append(u)
    if len(cp) >= 2 and np.linalg.norm(cp[0] - cp[-1]) <= 1e-6:
        cp.pop()
        cu.pop()
    return (cp, cu) if len(cp) >= 3 else ([], [])


def clip_uv_mesh_by_plane_with_caps(polys_uv, n_out, d_val, cap_swatch_idx=5, cap_tuck_depth=0.024):
    """
    Splits a list of (pts, uvs) polygons by dot(p, n_out) == d_val while preserving exact UVs on both sides,
    closing inner side with a flat cap and outer side with a tucked rounded shoulder dome!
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


def extrude_single_sided_uv_polys(polys_uv, half_thick=0.005):
    out = []
    for pts, uvs in polys_uv:
        if len(pts) < 3:
            continue
        n = np.cross(pts[1] - pts[0], pts[2] - pts[0])
        nl = float(np.linalg.norm(n))
        if nl < 1e-8:
            continue
        n = (n / nl).astype(np.float32)
        front = [p + n * half_thick for p in pts]
        back = [p - n * half_thick for p in pts]
        out.append((front, [u.copy() for u in uvs]))
        out.append((list(reversed(back)), list(reversed([u.copy() for u in uvs]))))
        m = len(pts)
        for i in range(m):
            j = (i + 1) % m
            sq = [front[i].copy(), back[i].copy(), back[j].copy(), front[j].copy()]
            edge_out = np.cross(front[j] - front[i], n)
            sq = [p.copy() for p in msc._orient_face(sq, edge_out)]
            out.append((sq, [uvs[i].copy(), uvs[i].copy(), uvs[j].copy(), uvs[j].copy()]))
    return out


def inflate_and_scale_uv_polys(polys_uv, center, scale_xyz, inflate_dist=0.014):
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


def write_uv_part_obj(out_path, polys_uv, pivot_rh):
    """Writes an articulated part OBJ preserving exact per-corner UVs + crisp faceted hard normals."""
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

    lines = ["# Chu2uDungeon Buxianghuola UV-Preserving 16-Color Quantized Part\n"]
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


def process_buxianghuola(
    obj_path,
    tex_path,
    out_dir,
    total_height=1.425,
    body_scale_y=0.925,
    torso_scale_x=0.89,
    hair_scale_z=1.24,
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

    # Center spine strictly on X = 0 using LegR (cid=2) and LegL (cid=3)
    leg_cids = [c for c, vs in enumerate(comps) if len(vs) >= 120 and V[vs, 1].min() < 0.02 and V[vs, 1].max() < 0.55]
    spine_x = float(np.mean([V[comps[c], 0].mean() for c in leg_cids[:2]])) if len(leg_cids) >= 2 else float(V[comps[1], 0].mean())
    V[:, 0] -= spine_x

    # Build the 1024x1024 16-color quantized atlas PNG right now!
    pal_path = os.path.join(out_dir, "Tex_Buxianghuola_Palette.png")
    build_quantized_palette_atlas(tex_pil, V, UV, faces, face_uvs, comp_face_ids, pal_path)

    # Gather per-island summary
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

    # Every part stores list of (pts_list, uvs_list) in RH world space!
    part_polys = defaultdict(list)
    back_hair_polys = []  # (pts, pal_idx) for clean msc slicing
    right_ear_bow_uv = []
    right_ear_bell_uv = []
    right_shide_uv = []

    # -------------------------------------------------------------------------
    # 1. CID 1 (Torso + Wide Japanese Flared Sleeves): PRESERVE EXACT ORIGINAL TRIPO UVs!
    #    Fix the physical dark-brown skirt intersection poking through the lower-left white apron (fi=1362)
    #    and clean the projected dark-brown bow smudge on apron faces (fi=76, 232, 233, 234, 1603 -> pure ShideWhite)!
    # -------------------------------------------------------------------------
    cid1_cuttable, cid1_torso_only = [], []
    white_uv = swatch_uv(5)
    apron_clean_fids = {76, 232, 233, 234, 1603}
    for fi in comp_face_ids[1]:
        fa = faces[fi]
        fuv = face_uvs[fi]
        pts = [V[vi].copy() for vi in fa]
        # Push the intersecting dark-brown skirt corner (fi=1362) cleanly -2.2cm behind the white apron!
        if fi == 1362:
            for p in pts:
                if p[0] > -0.135 and p[1] > 0.375 and p[2] > 0.185:
                    p[2] -= 0.024
        ctr = np.mean(pts, axis=0)
        if fi in apron_clean_fids:
            uvs = [white_uv.copy() for _ in fa]
        else:
            uvs = [remap_tripo_uv(UV[ti]) for ti in fuv]

        if ctr[1] < 0.375 or ctr[1] > 0.675:
            cid1_torso_only.append((pts, uvs))
        else:
            cid1_cuttable.append((pts, uvs))

    n_armL = np.array([0.9487, 0.3162, 0.0], dtype=np.float32)
    n_armR = np.array([-0.9487, 0.3162, 0.0], dtype=np.float32)
    d_arm = 0.3500

    torso_tmp, armL_uv, armL_cut_ctr = clip_uv_mesh_by_plane_with_caps(cid1_cuttable, n_armL, d_arm, cap_swatch_idx=5, cap_tuck_depth=0.024)
    torso_uv, armR_uv, armR_cut_ctr = clip_uv_mesh_by_plane_with_caps(torso_tmp, n_armR, d_arm, cap_swatch_idx=5, cap_tuck_depth=0.024)
    part_polys["Torso"].extend(cid1_torso_only)
    part_polys["Torso"].extend(torso_uv)
    part_polys["ArmL"].extend(armL_uv)
    part_polys["ArmR"].extend(armR_uv)

    # -------------------------------------------------------------------------
    # 2. CID 0 (Main Hair + Full Flowing Back Hair Curtain below Occiput):
    #    - KEEP FULL-LENGTH FRONT CHEEK & COLLARBONE HAIR LOCKS (Z >= 0.03, ZERO CHOPPING!)
    #    - Split back hair right below the back-of-skull dome (hair_cut_y=0.800, back_hair_top_y=0.900 -> 10cm deep tuck!)
    #      so the ENTIRE flowing back-hair curtain below the back of the head sways smoothly as a 2-bone chain!
    # -------------------------------------------------------------------------
    hair_cut_y = 0.800
    back_hair_top_y = 0.900
    for fi in comp_face_ids[0]:
        fa = faces[fi]
        pts = [V[vi].copy() for vi in fa]
        ctr = np.mean(pts, axis=0)
        fr, fg, fb = [float(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
        pal = 2 if (fg < 174 or (fr + fg + fb) / 3.0 < 155) else 1  # HairMintShade vs HairMint
        su = swatch_uv(pal)

        if ctr[2] >= 0.03:
            # KEEP 100% of front cheek locks AND the signature long front-left collarbone lock!
            part_polys["Hair"].append((pts, [su.copy() for _ in pts]))
        else:
            c_up = msc._clip_poly_halfspace(pts, np.array([0.0, -1.0, 0.0], dtype=np.float32), -hair_cut_y, keep_le=True)
            c_dn = msc._clip_poly_halfspace(pts, np.array([0.0, -1.0, 0.0], dtype=np.float32), -back_hair_top_y, keep_le=False)
            if c_up:
                part_polys["Hair"].append(([p.copy() for p in c_up], [su.copy() for _ in c_up]))
            if c_dn:
                back_hair_polys.append(([p.copy() for p in c_dn], pal))

    # -------------------------------------------------------------------------
    # 3. Remaining Islands (cid = 2..N-1)
    # -------------------------------------------------------------------------
    for cid, info in island_info.items():
        if cid in (0, 1):
            continue
        ymin, ymax, yc = info["ymin"], info["ymax"], info["yc"]
        xc, zc = info["xc"], info["zc"]
        r, g, b = [float(x) for x in info["rgb"]]
        n = info["nverts"]
        fids = info["fids"]

        # DROP Raw Tripo Head (cid=4)
        if cid == 4:
            continue

        # Legs + Socks + Chunky Boots (cid=2 Right, cid=3 Left): PRESERVE EXACT CLEAN QUANTIZED UVs!
        if cid in (2, 3):
            lkey = "LegL" if xc > 0 else "LegR"
            skin_uv = swatch_uv(0)
            for fi in fids:
                fa = faces[fi]
                fuv = face_uvs[fi]
                pts = [V[vi].copy() for vi in fa]
                for p in pts:
                    if p[1] > 0.394:
                        p[1] = 0.394
                ctr = np.mean(pts, axis=0)
                if ctr[1] >= 0.258:
                    uvs = [skin_uv.copy() for _ in fa]  # Pure clean bare skin wire-stick leg!
                else:
                    uvs = [remap_tripo_uv(UV[ti]) for ti in fuv]  # Crisp white ruffled sock & chunky boot!
                part_polys[lkey].append((pts, uvs))
            continue

        # Chunky round SkinIvory hands (cid=10, 11) & Red sleeve bow (cid=12)
        if 0.36 <= ymin and ymax <= 0.62 and abs(xc) > 0.20:
            akey = "ArmL" if xc > 0 else "ArmR"
            su = swatch_uv(7 if is_miko_red(r, g, b) else 0)
            for fi in fids:
                pts = [V[vi].copy() for vi in faces[fi]]
                part_polys[akey].append((pts, [su.copy() for _ in pts]))
            continue

        # Boot gold bells & boot cream bows / crisscross shoelaces
        if ymax <= 0.24:
            lkey = "LegL" if xc > 0 else "LegR"
            is_gold = (r > 165 and g > 130 and b < 130 and (r - b) > 55)
            su = swatch_uv(9 if is_gold else 6)
            for fi in fids:
                pts = [V[vi].copy() for vi in faces[fi]]
                part_polys[lkey].append((pts, [su.copy() for _ in pts]))
            continue

        # Waist asymmetrical bow, red mizuhiki knot, gold toggles, 3D hanging ribbons, gold bells & red tassels
        if ymax <= 0.72 and zc > 0.08:
            if is_miko_red(r, g, b):
                pal = 7
            elif r > 140 and g > 105 and b < 105 and (r - b) > 45:
                pal = 9
            else:
                pal = 11
            su = swatch_uv(pal)
            raw_list = [([V[vi].copy() for vi in faces[fi]], [su.copy() for _ in faces[fi]]) for fi in fids]
            if n <= 16 and len(fids) <= 8 and pal == 11:
                raw_list = extrude_single_sided_uv_polys(raw_list, half_thick=0.005)
            part_polys["Torso"].extend(raw_list)
            continue

        # Tall upright bunny ears (cid=6 mirrored to +X, PRESERVING CLEAN QUANTIZED UV!), ear bells & red ear bows!
        if ymin >= 1.04:
            if is_miko_red(r, g, b):
                if xc < 0:
                    su = swatch_uv(7)
                    for fi in fids:
                        pts = [V[vi].copy() for vi in faces[fi]]
                        right_ear_bow_uv.append((pts, [su.copy() for _ in pts]))
                continue
            elif r > 165 and g > 130 and b < 130 and (r - b) > 55:
                if xc < 0:
                    su = swatch_uv(9)
                    for fi in fids:
                        pts = [V[vi].copy() for vi in faces[fi]]
                        right_ear_bell_uv.append((pts, [su.copy() for _ in pts]))
                continue
            else:
                # Mirror right bunny ear (cid=6) with its EXACT crisp quantized UV map (clean smooth EarCream + EarPink)!
                if xc > 0:
                    continue
                ear_r = []
                for fi in fids:
                    fa = faces[fi]
                    fuv = face_uvs[fi]
                    pts = [V[vi].copy() for vi in fa]
                    uvs = [remap_tripo_uv(UV[ti]) for ti in fuv]
                    ear_r.append((pts, uvs))
                ear_l = mirror_uv_polys_x(ear_r)
                part_polys["EarR"].extend(ear_r)
                part_polys["EarL"].extend(ear_l)
                continue

        # Stepped white paper shide / 御币 -> enlarge each diamond 1.32x so steps connect cleanly, thicken 2.2cm, and mirror symmetrically!
        if ymin >= 0.72 and abs(xc) > 0.15 and (r + g + b) / 3.0 > 200:
            if xc < 0:
                su = swatch_uv(5)
                pts_all = V[info["verts"]]
                c_dia = pts_all.mean(axis=0)
                raw_list = []
                for fi in fids:
                    scaled_pts = [c_dia + (V[vi] - c_dia) * np.array([1.34, 1.32, 1.25], dtype=np.float32) for vi in faces[fi]]
                    raw_list.append((scaled_pts, [su.copy() for _ in scaled_pts]))
                right_shide_uv.extend(extrude_single_sided_uv_polys(raw_list, half_thick=0.011))
            continue

        print(f"  [WARN] Unmatched island cid={cid} nv={n} xc={xc:+.3f} yc={yc:.3f} zc={zc:+.3f} rgb=({r:.0f},{g:.0f},{b:.0f})")

    # Bold symmetrical gold ear bells (1.18x) + chunky thickened crimson ear bows (1.48x + 15mm!) for crisp 53 px/m readability!
    if right_ear_bell_uv:
        bpts = np.array([p for pts, _ in right_ear_bell_uv for p in pts], dtype=np.float32)
        bell_r_ctr = bpts.mean(axis=0)
        bell_r_big = inflate_and_scale_uv_polys(right_ear_bell_uv, bell_r_ctr, (1.18, 1.18, 1.18), inflate_dist=0.004)
        bell_l_big = mirror_uv_polys_x(bell_r_big)
        part_polys["HeadAcc"].extend(bell_r_big)
        part_polys["HeadAcc"].extend(bell_l_big)
    else:
        bell_r_ctr = np.array([-0.16, 1.15, 0.10], dtype=np.float32)

    if right_ear_bow_uv:
        bow_r_bold = inflate_and_scale_uv_polys(right_ear_bow_uv, bell_r_ctr, (1.48, 1.50, 1.44), inflate_dist=0.015)
        bow_l_bold = mirror_uv_polys_x(bow_r_bold)
        part_polys["HeadAcc"].extend(bow_r_bold)
        part_polys["HeadAcc"].extend(bow_l_bold)

    if right_shide_uv:
        shide_l_bold = mirror_uv_polys_x(right_shide_uv)
        part_polys["ShideR"].extend(right_shide_uv)
        part_polys["ShideL"].extend(shide_l_bold)

    # =========================================================================
    # SOP v3.0 DOWNSTREAM OVERHEAD ADAPTATION (v3: Open V-Collar + Full Cheek-Hugging Hair Wrap!)
    # =========================================================================
    chin_y = 0.695  # Slightly higher inside [0.63..0.71] -> frees kimono V-collar & gold bunny chest emblem completely!
    head_pivot_y = chin_y

    # 1. Scale lower body gently (body_scale_y=0.925, torso_scale_x=0.92 -> zero pinched shoulders/chest!)
    def xform_torso_pt(p):
        nx = p[0] * torso_scale_x
        ny = p[1] * body_scale_y
        if ny > 0.68 and abs(nx) < 0.065:
            ny = max(ny, 0.742)  # Clean neck tuck into Canonical_Head base at 0.695m!
        return np.array([nx, ny, p[2]], dtype=np.float32)

    part_polys["Torso"] = [([xform_torso_pt(p) for p in pts], uvs) for pts, uvs in part_polys["Torso"]]

    arm_sx = 0.95
    for akey, cut_x in (("ArmL", float(armL_cut_ctr[0])), ("ArmR", float(armR_cut_ctr[0]))):
        anchor_x = cut_x * torso_scale_x
        part_polys[akey] = [
            ([np.array([anchor_x + (p[0] - cut_x) * arm_sx, p[1] * body_scale_y, p[2]], dtype=np.float32) for p in pts], uvs)
            for pts, uvs in part_polys[akey]
        ]

    armL_cut_ctr = np.array([armL_cut_ctr[0] * torso_scale_x, armL_cut_ctr[1] * body_scale_y, armL_cut_ctr[2]], dtype=np.float32)
    armR_cut_ctr = np.array([armR_cut_ctr[0] * torso_scale_x, armR_cut_ctr[1] * body_scale_y, armR_cut_ctr[2]], dtype=np.float32)

    for lkey in ("LegL", "LegR"):
        part_polys[lkey] = [
            ([np.array([p[0] * 0.95, p[1] * body_scale_y, p[2]], dtype=np.float32) for p in pts], uvs)
            for pts, uvs in part_polys[lkey]
        ]

    # 2. Enlarge & deeply wrap Hair + HeadAcc around Canonical_Head (Y in [0.695..1.136], Z in [-0.218..+0.226])!
    hair_pts_all = np.array([p for pts, _ in part_polys["Hair"] for p in pts], dtype=np.float32)
    raw_hair_top = float(hair_pts_all[:, 1].max())
    raw_hair_w = float(hair_pts_all[:, 0].max() - hair_pts_all[:, 0].min())

    target_hair_top = 1.224  # Inside [1.13..1.23], gives lush canopy over chin_y=0.695!
    target_hair_w = 0.732    # Inside [0.63..0.74], full cozy helmet wrap!
    hx_scale = target_hair_w / max(1e-5, raw_hair_w)
    # Map hair crown (raw_hair_top -> 1.224) and chin-hair band (0.75 -> 0.695) smoothly!
    hy_scale = (target_hair_top - 0.695) / max(1e-5, raw_hair_top - 0.740)
    hz_scale = hair_scale_z
    hair_z_shift = -0.028

    head_ctr = np.array([0.0, chin_y + 0.221, 0.004], dtype=np.float32)
    clear_radii = np.array([0.248, 0.246, 0.238], dtype=np.float32)

    def xform_head_pt(p, enforce_skull_wrap=False, tuck_front_bangs=False):
        nx = p[0] * hx_scale
        ny = 0.695 + (p[1] - 0.740) * hy_scale
        # Keep bottom of long front-left collarbone hair lock gracefully above Y=0.56 so hair_w_over_h stays >= 1.09!
        if ny < 0.565:
            ny = 0.565 + (ny - 0.565) * 0.25
        # Keep generous back-of-head wrap (p[2] <= 0.05) while preventing front bangs from jutting forward!
        if p[2] > 0.05:
            nz = 0.05 * hz_scale + (p[2] - 0.05) * 1.02 + hair_z_shift
        else:
            nz = p[2] * hz_scale + hair_z_shift
            back_t = float(np.clip((0.05 - p[2]) / 0.16, 0.0, 1.0))
            nz -= 0.050 * back_t
        pt = np.array([nx, ny, nz], dtype=np.float32)
        if enforce_skull_wrap:
            # Pull cheek-framing side locks smoothly down & forward to tightly hug both sides of Canonical_Head jawline!
            if 0.60 <= pt[1] <= 0.94 and abs(pt[0]) >= 0.145 and pt[2] >= -0.02:
                cheek_t = float(np.clip((0.94 - pt[1]) / 0.24, 0.0, 1.0))
                pt[1] -= 0.042 * cheek_t  # Extends side-hair coverage all the way past jawline!
                pt[2] += 0.028 * cheek_t  # Wraps cleanly around front-side cheek curve without floating!
                pt[0] += np.sign(pt[0]) * 0.012 * cheek_t
                if pt[1] < 0.570:
                    pt[1] = 0.570
            # Skull clearance shell (keeps bangs cleanly outside Canonical_FacePlate at Z=+0.238 while hugging forehead!)
            in_face_window = (abs(pt[0]) < 0.115 and (chin_y - 0.01) <= pt[1] <= (chin_y + 0.195) and pt[2] > 0.165)
            if not in_face_window:
                d = pt - head_ctr
                norm_r = float(np.sqrt((d[0] / clear_radii[0]) ** 2 + (d[1] / clear_radii[1]) ** 2 + (d[2] / clear_radii[2]) ** 2))
                if 0.15 < norm_r < 1.0:
                    pt = head_ctr + d * (1.0 / norm_r)
        if tuck_front_bangs and pt[2] > 0.244 and abs(pt[0]) < 0.22 and pt[1] < 1.16:
            # Seat front bangs snugly at Z in [0.238..0.258] (just 1-2cm over faceplate -> zero floating & zero face shadow!)
            pt[2] = 0.244 + (pt[2] - 0.244) * 0.24
        return pt

    part_polys["Hair"] = [([xform_head_pt(p, enforce_skull_wrap=True, tuck_front_bangs=True) for p in pts], uvs) for pts, uvs in part_polys["Hair"]]
    for acc_key in ("HeadAcc", "EarL", "EarR", "ShideL", "ShideR"):
        part_polys[acc_key] = [([xform_head_pt(p, enforce_skull_wrap=False, tuck_front_bangs=False) for p in pts], uvs) for pts, uvs in part_polys[acc_key]]

    # Transform full back-hair curtain below back-of-skull with deep 10cm tucked overlap inside Part_Hair!
    seam_y_new = 0.695 + (hair_cut_y - 0.740) * hy_scale

    def xform_back_hair_pt(p):
        t_dn = float(np.clip((hair_cut_y - p[1]) / max(1e-5, hair_cut_y - 0.22), 0.0, 1.0))
        sx_local = hx_scale * (1.0 - t_dn) + 1.04 * t_dn
        nz = p[2] * hz_scale + hair_z_shift
        if p[2] < 0.05:
            back_t = float(np.clip((0.05 - p[2]) / 0.16, 0.0, 1.0))
            nz -= 0.050 * back_t
        if p[1] > hair_cut_y:
            ov_t = float(np.clip((p[1] - hair_cut_y) / max(1e-5, back_hair_top_y - hair_cut_y), 0.0, 1.0))
            ny = seam_y_new + (p[1] - hair_cut_y) * hy_scale
            nz += 0.018 * ov_t  # Tucked safely inside Part_Hair skull dome -> zero gap even at 18 deg sway!
        else:
            ny = seam_y_new - (hair_cut_y - p[1]) * body_scale_y
            nz -= 0.012 * t_dn
        return np.array([p[0] * sx_local, ny, nz], dtype=np.float32)

    bh_xformed_polys = []
    bh_xformed_pals = []
    for pts, pal in back_hair_polys:
        bh_xformed_polys.append([xform_back_hair_pt(p) for p in pts])
        bh_xformed_pals.append(pal)

    # 3. Compute exact anatomical pivots in RH world space
    def poly_bounds_uv(plist):
        arr = np.array([p for pts, _ in plist for p in pts], dtype=np.float32)
        return arr.min(axis=0), arr.max(axis=0), arr.mean(axis=0), arr

    t_min, t_max, _, _ = poly_bounds_uv(part_polys["Torso"])
    ll_min, ll_max, ll_avg, _ = poly_bounds_uv(part_polys["LegL"])
    lr_min, lr_max, lr_avg, _ = poly_bounds_uv(part_polys["LegR"])
    bh_arr = np.array([p for pts in bh_xformed_polys for p in pts], dtype=np.float32)
    top_bh = bh_arr[bh_arr[:, 1] >= float(bh_arr[:, 1].max()) - 0.04]
    tail_root = top_bh.mean(axis=0) if len(top_bh) else np.array([0.0, seam_y_new, -0.14], dtype=np.float32)
    tail_root[0] = 0.0

    # Compute exact spring pivots & tips for Bunny Ears (base inside gold bell -> tip UP) and Shide (top inside gold bell -> tip DOWN)!
    def compute_ear_pivot_tip(plist):
        _, _, _, arr = poly_bounds_uv(plist)
        ymin, ymax = float(arr[:, 1].min()), float(arr[:, 1].max())
        base_pts = arr[arr[:, 1] <= ymin + 0.030]
        tip_pts = arr[arr[:, 1] >= ymax - 0.035]
        piv = base_pts.mean(axis=0)
        piv[1] -= 0.008  # Anchor snugly inside gold bell / crown!
        tip_vec = tip_pts.mean(axis=0) - piv
        return piv, tip_vec

    def compute_shide_pivot_tip(plist):
        _, _, _, arr = poly_bounds_uv(plist)
        ymin, ymax = float(arr[:, 1].min()), float(arr[:, 1].max())
        top_pts = arr[arr[:, 1] >= ymax - 0.035]
        bot_pts = arr[arr[:, 1] <= ymin + 0.035]
        piv = top_pts.mean(axis=0)
        piv[1] += 0.008  # Anchor snugly inside gold bell!
        tip_vec = bot_pts.mean(axis=0) - piv
        return piv, tip_vec

    earL_piv, earL_tip = compute_ear_pivot_tip(part_polys["EarL"])
    earR_piv, earR_tip = compute_ear_pivot_tip(part_polys["EarR"])
    shideL_piv, shideL_tip = compute_shide_pivot_tip(part_polys["ShideL"])
    shideR_piv, shideR_tip = compute_shide_pivot_tip(part_polys["ShideR"])

    pivots = {
        "Torso":     [0.0, float(t_min[1] + 0.04), 0.0],
        "Head":      [0.0, float(head_pivot_y), 0.0],
        "Hair":      [0.0, float(head_pivot_y), 0.0],
        "HeadAcc":   [0.0, float(head_pivot_y), 0.0],
        "FacePlate": [0.0, float(head_pivot_y), 0.0],
        "EarL":      [float(earL_piv[0]), float(earL_piv[1]), float(earL_piv[2])],
        "EarR":      [float(earR_piv[0]), float(earR_piv[1]), float(earR_piv[2])],
        "ShideL":    [float(shideL_piv[0]), float(shideL_piv[1]), float(shideL_piv[2])],
        "ShideR":    [float(shideR_piv[0]), float(shideR_piv[1]), float(shideR_piv[2])],
        "ArmL":      [float(armL_cut_ctr[0]), float(armL_cut_ctr[1] + 0.015), float(armL_cut_ctr[2])],
        "ArmR":      [float(armR_cut_ctr[0]), float(armR_cut_ctr[1] + 0.015), float(armR_cut_ctr[2])],
        "LegL":      [float(ll_avg[0]), float(ll_max[1] - 0.01), float(ll_avg[2] * 0.35)],
        "LegR":      [float(lr_avg[0]), float(lr_max[1] - 0.01), float(lr_avg[2] * 0.35)],
        "Tail":      [float(tail_root[0]), float(tail_root[1]), float(tail_root[2])],
    }

    all_y_max = max(float(poly_bounds_uv(part_polys[k])[1][1]) for k in ("Hair", "HeadAcc", "EarL", "EarR"))
    manifest = {
        "character": "Buxianghuola",
        "height_meters": round(all_y_max, 4),
        "pivots_obj_rh": {k: [round(x, 5) for x in v] for k, v in pivots.items()},
        "pivots_unity_lh": {k: [round(-v[0], 5), round(v[1], 5), round(v[2], 5)] for k, v in pivots.items()},
        "spring_tips_unity_lh": {
            "EarL":   [round(float(-earL_tip[0]), 5), round(float(earL_tip[1]), 5), round(float(earL_tip[2]), 5)],
            "EarR":   [round(float(-earR_tip[0]), 5), round(float(earR_tip[1]), 5), round(float(earR_tip[2]), 5)],
            "ShideL": [round(float(-shideL_tip[0]), 5), round(float(shideL_tip[1]), 5), round(float(shideL_tip[2]), 5)],
            "ShideR": [round(float(-shideR_tip[0]), 5), round(float(shideR_tip[1]), 5), round(float(shideR_tip[2]), 5)],
        },
        "parts": {},
    }

    # Emit rigid & single-bone spring articulated parts (UV-preserving!)
    for part_name in ["Torso", "Hair", "HeadAcc", "EarL", "EarR", "ShideL", "ShideR", "ArmL", "ArmR", "LegL", "LegR"]:
        piv = np.array(pivots[part_name], dtype=np.float32)
        obj_file = os.path.join(out_dir, f"Part_{part_name}.obj")
        nv, npoly, ntri = write_uv_part_obj(obj_file, part_polys[part_name], piv)
        manifest["parts"][part_name] = {"file": f"Part_{part_name}.obj", "verts": nv, "polys": npoly, "tris": ntri}

    # Emit 2-segment full-curtain HeadPivot back-hair chain (Part_Tail_0.obj + Part_Tail_1.obj)
    bh_vmap = {}
    bh_verts, bh_faces = [], []
    for pts in bh_xformed_polys:
        idxs = []
        for p in pts:
            key = (round(float(p[0]), 5), round(float(p[1]), 5), round(float(p[2]), 5))
            if key not in bh_vmap:
                bh_vmap[key] = len(bh_verts)
                bh_verts.append(p.tolist())
            idxs.append(bh_vmap[key])
        if len(set(idxs)) >= 3:
            bh_faces.append(idxs)
    bh_V = np.array(bh_verts, dtype=np.float32)
    y_bh_top, y_bh_bot = float(bh_V[:, 1].max()), float(bh_V[:, 1].min())
    y_bh_mid = y_bh_top - 0.50 * (y_bh_top - y_bh_bot)
    segs = msc.slice_part_into_chain(
        bh_V, bh_faces, bh_xformed_pals[:len(bh_faces)],
        np.array(pivots["Tail"], dtype=np.float32),
        [([0.0, -1.0, 0.0], -y_bh_mid)],
        overlap_depth=0.075,
    )
    for seg_idx, seg in enumerate(segs):
        seg_key = f"Tail_{seg_idx}"
        orig_piv = np.array(seg["pivot_rh"], dtype=np.float32).copy()
        lv_world = np.array(seg["verts"], dtype=np.float32) + orig_piv
        # Center back-hair pivots strictly on X=0 for symmetrical curtain sway!
        new_piv = np.array([0.0, float(orig_piv[1]), float(orig_piv[2])], dtype=np.float32)
        seg["pivot_rh"] = new_piv
        piv_rh = [round(float(x), 5) for x in new_piv]
        piv_lh = [round(float(-new_piv[0]), 5), round(float(new_piv[1]), 5), round(float(new_piv[2]), 5)]
        manifest["pivots_obj_rh"][seg_key] = piv_rh
        manifest["pivots_unity_lh"][seg_key] = piv_lh

        seg_uv_polys = []
        if seg_idx == len(segs) - 1:
            # Symmetrical centered tip vector pointing straight down to the lower hem of the back-hair curtain!
            bot_pts = lv_world[lv_world[:, 1] <= float(lv_world[:, 1].min()) + 0.08]
            bot_ctr = bot_pts.mean(axis=0) if len(bot_pts) else lv_world.mean(axis=0)
            tip_rh = np.array([0.0, float(bot_ctr[1] - new_piv[1]), float(bot_ctr[2] - new_piv[2])], dtype=np.float32)
        else:
            tip_rh = seg["tip_rh"]
        manifest["spring_tips_unity_lh"][seg_key] = [round(float(-tip_rh[0]), 5), round(float(tip_rh[1]), 5), round(float(tip_rh[2]), 5)]

        for fa, pal in zip(seg["faces"], seg["pals"]):
            su = swatch_uv(pal)
            seg_uv_polys.append(([lv_world[vi] for vi in fa], [su.copy() for _ in fa]))
        obj_file = os.path.join(out_dir, f"Part_{seg_key}.obj")
        nv, npoly, ntri = write_uv_part_obj(obj_file, seg_uv_polys, new_piv)
        manifest["parts"][seg_key] = {"file": f"Part_{seg_key}.obj", "verts": nv, "polys": npoly, "tris": ntri}

    # Mount Shared Canonical Head + FacePlate (UV Swatch 0 u=0.03125 -> pure SkinIvory on left strip!)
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

    print(f"PROCESSED_BUXIANGHUOLA_V3_OK -> {out_dir}")
    print(f"Quantized Atlas PNG: {os.path.getsize(pal_path)} B | Total Height (incl. bunny ears): {manifest['height_meters']} m")
    print(f"Total parts: {len(manifest['parts'])}, Total tris: {sum(p['tris'] for p in manifest['parts'].values())}")
    for k, info in manifest["parts"].items():
        print(f"  {k:12s}: verts={info['verts']:4d}, tris={info['tris']:4d}, pivot_unity={manifest['pivots_unity_lh'][k]}")


if __name__ == "__main__":
    base = os.path.join(
        os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
        "UnityProject", "Assets", "_Project", "Art", "Models", "Characters", "Buxianghuola"
    )
    parser = argparse.ArgumentParser()
    parser.add_argument("--obj", default=os.path.join(base, "RawBaseline", "Mesh_Buxianghuola_RawTripo.obj"))
    parser.add_argument("--tex", default=os.path.join(base, "RawBaseline", "Tex_Buxianghuola_RawTripo.jpg"))
    parser.add_argument("--out", default=base)
    parser.add_argument("--height", type=float, default=1.425)
    parser.add_argument("--body-scale-y", type=float, default=0.925)
    parser.add_argument("--torso-scale-x", type=float, default=0.89)
    parser.add_argument("--hair-scale-z", type=float, default=1.24)
    parser.add_argument("--canonical-z-off", type=float, default=-0.044)
    args = parser.parse_args()
    process_buxianghuola(
        args.obj, args.tex, args.out,
        total_height=args.height,
        body_scale_y=args.body_scale_y,
        torso_scale_x=args.torso_scale_x,
        hair_scale_z=args.hair_scale_z,
        canonical_z_off=args.canonical_z_off,
    )
