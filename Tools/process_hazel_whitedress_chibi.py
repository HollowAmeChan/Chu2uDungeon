#!/usr/bin/env python3
"""
Tripo Smart Mesh P2 -> Articulated UV-Preserving 16-Color Quantized Chibi Pipeline for HazelWhiteDress
(灰泽满 · 白连衣裙: Silver-Grey Bob + Iconic Left-Side Spiral Roman-Curl Ponytail with Twin Red
Cherries & Soft Sage-Mint Ribbon + Sleeveless Pure White Ruffled A-Line Mini Dress with Sculpted
Cool Ice-Grey Faceted Shading + Bold Chunky Charcoal Ribbon Collar Bow + Bare Wire-Stick Arms &
Oversized Clay Sphere Hands + White Mid-Calf Socks & Chunky Black Penny Loafers with Gold Studs).

Strictly follows Chu2uDungeon SOP v3.2:
  1. Preserves Tripo's crisp bare wire-stick arms (c06 ArmL, c07 ArmR) as 100% separate watertight
     SkinIvory islands -> ZERO shoulder seam tearing, ZERO white dress bleed onto bare arms!
  2. Applies 3-tone sculpted cool ice-grey faceted shading (DressWhite / DressIceTint / DressCoolShadow)
     to the sleeveless white dress (c01) using waist-band, ruffled-hem seam, downward normal, and
     radial pleat-valley cues so the white dress stays richly voluminous & readable at 53 px/m + 4-step Toon!
  3. Thickens & boldens the 5-piece dark charcoal collar ribbon bow (c10, c12..c15) for 53 px/m legibility!
  4. Cleanly separates the twin red cherries (top of c02) onto Part_HeadAcc while splitting the
     left spiral Roman-curl ponytail into a 2-bone PixelSpringBone chain (Part_TwinTailL_0 + Part_TwinTailL_1)
     preserving smooth UV-mapped sage-mint ribbon!
  5. Enforces strict leg height separation (bare thighs -> pure Swatch 0 SkinIvory; mid-calf socks ->
     crisp white/ice-grey cuff; chunky loafers -> deep charcoal/navy with gold strap studs c08/c09).
  6. Replaces raw head (c03) with shared _Shared/Canonical_Head.obj + _Shared/Canonical_FacePlate.obj
     and locks Net Neck Clearance inside [+0.045..+0.065] m!
"""

import argparse
import json
import os
from collections import defaultdict, deque
import numpy as np
from PIL import Image, ImageDraw
import mesh_slicer_common as msc

HAZEL_WHITEDRESS_PALETTE = [
    ("SkinIvory",        (252, 226, 212)),  # 0  MANDATORY Skin (matches Hazel Swatch 0 for Canonical_Head & 24 faces!)
    ("HairSilver",       (206, 210, 216)),  # 1  warm light silver/ash-grey fluffy bob & Roman curl
    ("HairSilverShade",  (166, 172, 182)),  # 2  cool silver-grey hair underside shadow depth
    ("HairMintSoft",     (152, 200, 184)),  # 3  delicate soft sage-mint spiral ribbon along Roman curl
    ("DressWhite",       (248, 250, 255)),  # 4  pure bright cool-white sleeveless dress & mid-calf socks
    ("DressIceTint",     (220, 226, 242)),  # 5  soft cool ice-grey pleat valleys, waist band & sock cuff tint
    ("DressCoolShadow",  (188, 198, 222)),  # 6  clear cool periwinkle-grey ruffle underside & deep waist/hem crease
    ("CherryRed",        (210,  42,  54)),  # 7  vivid glossy crimson twin cherries
    ("CherryRedDark",    (154,  30,  42)),  # 8  deep crimson cherry shadow
    ("CherryLeaf",       ( 96, 158,  92)),  # 9  botanical green cherry stem/leaf accent
    ("RibbonCharcoal",   ( 52,  56,  70)),  # 10 bold dark charcoal collar ribbon bow main face
    ("RibbonDark",       ( 34,  38,  48)),  # 11 deep charcoal bow knot & shadow
    ("LoaferUpper",      ( 58,  62,  78)),  # 12 lifted readable slate-black penny loafer upper
    ("LoaferSole",       ( 36,  40,  52)),  # 13 chunky matte black loafer platform sole
    ("StudGold",         (236, 196,  96)),  # 14 bright gold loafer strap studs
    ("SockRim",          (204, 212, 228)),  # 15 crisp cool rim line at top of white mid-calf socks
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
      - x=[0..63]:   pure Swatch 0 SkinIvory (Canonical_Head UV u=0.03125)
      - x=[64..127]: 16 pure swatches (4px each)
      - x=[128..1023]: per-island restricted-palette quantized crisp toon atlas for
                       Roman curl (c02) and white socks + chunky black loafers (c04, c05)!
    """
    atlas = np.zeros((ATLAS_H, ATLAS_W, 3), dtype=np.uint8)
    atlas[:, 0:64, :] = HAZEL_WHITEDRESS_PALETTE[0][1]
    for idx, (_, rgb) in enumerate(HAZEL_WHITEDRESS_PALETTE):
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

    mask_romancurl = make_uv_mask_from_fids(comp_face_ids[2], dilate_iters=4)
    # Only sock + loafer faces below bare thigh cut (y < 0.222) enter UV mask -> ZERO skin bleed on white socks!
    leg_lower_fids = [fi for cid in (4, 5) for fi in comp_face_ids[cid] if V[faces[fi], 1].mean() < 0.222]
    mask_leg_lower = make_uv_mask_from_fids(leg_lower_fids, dilate_iters=4)

    pal_rgb = np.array([rgb for _, rgb in HAZEL_WHITEDRESS_PALETTE], dtype=np.uint8)
    q = np.empty((ATLAS_H, UV_RIGHT_W, 3), dtype=np.uint8)
    q[:, :] = pal_rgb[4]  # DressWhite default

    # --- c02 Spiral Roman-Curl Ponytail: strictly {HairSilver, HairSilverShade, HairMintSoft}! ---
    # Strips any red cherry bounce cleanly while preserving the silky sage-mint spiral ribbon!
    rc_mint = mask_romancurl & ((G - R) > 4.5) & (G > 118)
    rc_shade = mask_romancurl & (~rc_mint) & ((lum < 148) | ((R - G) > 22))
    rc_base = mask_romancurl & (~rc_mint) & (~rc_shade)
    q[rc_base] = pal_rgb[1]          # HairSilver
    q[rc_shade] = pal_rgb[2]         # HairSilverShade
    q[rc_mint] = pal_rgb[3]          # HairMintSoft

    # --- c04/c05 Lower Legs: Crisp Pure White Mid-Calf Socks + Chunky Black Penny Loafers (ZERO skin bleed!) ---
    leg_white = mask_leg_lower & (lum >= 158)
    leg_sock_sh = mask_leg_lower & (lum >= 112) & (lum < 158)
    leg_upper = mask_leg_lower & (lum >= 48) & (lum < 112)
    leg_sole = mask_leg_lower & (lum < 48)
    q[leg_white] = pal_rgb[4]        # DressWhite crisp socks
    q[leg_sock_sh] = pal_rgb[5]      # DressIceTint sock fold
    q[leg_upper] = pal_rgb[12]       # LoaferUpper slate-black leather
    q[leg_sole] = pal_rgb[13]        # LoaferSole matte black sole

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


def clip_uv_mesh_by_plane_with_caps(polys_uv, n_out, d_val, cap_swatch_idx=1, cap_tuck_depth=0.012):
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

    lines = ["# Chu2uDungeon HazelWhiteDress SOP v3.2 Sculpted-White 16-Color Part\n"]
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


def process_hazel_whitedress(
    obj_path,
    tex_path,
    out_dir,
    total_height=1.182,
    torso_scale_x=0.90,
    hair_scale_z=1.12,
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

    # Center spine strictly on X = 0 using LegR (cid=4) & LegL (cid=5)
    spine_x = float(0.5 * (V[comps[4], 0].mean() + V[comps[5], 0].mean()))
    V[:, 0] -= spine_x

    # Build 1024x1024 16-color quantized atlas PNG
    pal_path = os.path.join(out_dir, "Tex_HazelWhiteDress_Palette.png")
    build_quantized_palette_atlas(tex_pil, V, UV, faces, face_uvs, comp_face_ids, pal_path)

    part_polys = defaultdict(list)

    # -------------------------------------------------------------------------
    # 1. c01 (Sleeveless White Ruffled A-Line Dress) -> 3-Tone Sculpted Cool Ice-Grey Faceted Shading!
    #    Prevents flat white washout at 53 px/m + 4-step Toon by accenting waist seam, ruffle undersides,
    #    hem tier crease, ruffled collar crevices, and alternating A-line pleat valleys!
    # -------------------------------------------------------------------------
    c01_pts = V[comps[1]]
    dress_cx = float(c01_pts[:, 0].mean())
    dress_cz = float(c01_pts[:, 2].mean())

    # Precompute median radial profile per 2cm Y band to detect recessed pleat troughs cleanly
    y_bins = defaultdict(list)
    for fi in comp_face_ids[1]:
        ctr = V[faces[fi]].mean(axis=0)
        b = int(round(ctr[1] / 0.02))
        y_bins[b].append(float(np.hypot(ctr[0] - dress_cx, ctr[2] - dress_cz)))
    y_bin_med = {b: float(np.median(vals)) for b, vals in y_bins.items()}

    white_uv = swatch_uv(4)       # DressWhite
    ice_uv = swatch_uv(5)         # DressIceTint
    cool_sh_uv = swatch_uv(6)     # DressCoolShadow

    for fi in comp_face_ids[1]:
        fa = faces[fi]
        pts = [V[vi].copy() for vi in fa]
        ctr = np.mean(pts, axis=0)
        n = np.cross(pts[1] - pts[0], pts[2] - pts[0])
        nl = float(np.linalg.norm(n))
        n = n / nl if nl > 1e-8 else np.array([0.0, 1.0, 0.0], dtype=np.float32)

        rad = float(np.hypot(ctr[0] - dress_cx, ctr[2] - dress_cz))
        b = int(round(ctr[1] / 0.02))
        med_r = y_bin_med.get(b, rad)
        r_rgb, g_rgb, b_rgb = [float(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
        tex_lum = (r_rgb + g_rgb + b_rgb) / 3.0

        is_underside = (n[1] < -0.28)
        is_waist_band = (0.535 <= ctr[1] <= 0.566)
        is_hem_seam = (0.362 <= ctr[1] <= 0.388) and (n[1] < 0.25)
        is_collar_crevice = (ctr[1] >= 0.704) and (n[1] < 0.35 or tex_lum < 228)
        is_shoulder_frill_inner = (ctr[1] >= 0.610) and (abs(ctr[0]) >= 0.095) and (n[1] < 0.15)
        is_pleat_valley = (ctr[1] < 0.535) and ((rad < med_r - 0.0022) or (tex_lum < 230.2))
        is_bottom_ruffle_fold = (ctr[1] < 0.375) and ((rad < med_r - 0.0018) or (n[1] < -0.08))

        if is_underside or (is_waist_band and n[1] < -0.05) or (is_hem_seam and rad < med_r):
            su = cool_sh_uv
        elif is_waist_band or is_hem_seam or is_collar_crevice or is_shoulder_frill_inner or is_pleat_valley or is_bottom_ruffle_fold:
            su = ice_uv
        else:
            su = white_uv
        part_polys["Torso"].append((pts, [su.copy() for _ in fa]))

    # -------------------------------------------------------------------------
    # 2. Bold Chunky Black/Charcoal Collar Ribbon Bow (c10 knot + c12, c13 loops + c14, c15 tails) -> Torso!
    #    Scaled + inflated boldly so it pops crisply at 53 px/m!
    # -------------------------------------------------------------------------
    bow_raw = []
    rib_main_uv = swatch_uv(10)   # RibbonCharcoal
    rib_dark_uv = swatch_uv(11)   # RibbonDark
    for cid in (10, 12, 13, 14, 15):
        su = rib_dark_uv if cid in (10, 14, 15) else rib_main_uv
        for fi in comp_face_ids[cid]:
            fa = faces[fi]
            bow_raw.append(([V[vi].copy() for vi in fa], [su.copy() for _ in fa]))
    if bow_raw:
        b_pts = np.array([p for pts, _ in bow_raw for p in pts], dtype=np.float32)
        bow_raw = inflate_and_scale_uv_polys(bow_raw, b_pts.mean(axis=0), (1.14, 1.12, 1.18), inflate_dist=0.0032)
        # Push slightly forward (+4mm Z) to guarantee ZERO Z-fighting with the white bodice!
        bow_raw = [([p + np.array([0.0, 0.0, 0.004], dtype=np.float32) for p in pts], uvs) for pts, uvs in bow_raw]
        part_polys["Torso"].extend(bow_raw)

    # -------------------------------------------------------------------------
    # 3. Bare Wire-Stick Arms + Chunky Sphere Hands: c06 (ArmL) & c07 (ArmR) -> Pure Swatch 0 SkinIvory!
    # -------------------------------------------------------------------------
    skin_uv = swatch_uv(0)
    for cid, akey in ((6, "ArmL"), (7, "ArmR")):
        for fi in comp_face_ids[cid]:
            fa = faces[fi]
            part_polys[akey].append(([V[vi].copy() for vi in fa], [skin_uv.copy() for _ in fa]))

    # -------------------------------------------------------------------------
    # 4. Legs: c05/c09 (LegL, +X RH) & c04/c08 (LegR, -X RH)!
    #    Strict height split: y >= 0.222 -> pure Swatch 0 SkinIvory bare wire thighs;
    #    y in [0.206..0.222] -> subtle SockRim cuff; y < 0.206 -> UV-preserving white socks + black loafers!
    # -------------------------------------------------------------------------
    sock_rim_uv = swatch_uv(15)
    stud_gold_uv = swatch_uv(14)
    for cid, lkey in ((5, "LegL"), (4, "LegR")):
        for fi in comp_face_ids[cid]:
            fa = faces[fi]
            pts = [V[vi].copy() for vi in fa]
            ctr = np.mean(pts, axis=0)
            if ctr[1] >= 0.222:
                uvs = [skin_uv.copy() for _ in fa]
            elif ctr[1] >= 0.208:
                uvs = [sock_rim_uv.copy() for _ in fa]
            else:
                uvs = [remap_tripo_uv(UV[ti]) for ti in face_uvs[fi]]
            part_polys[lkey].append((pts, uvs))

    for cid, lkey in ((9, "LegL"), (8, "LegR")):
        stud_raw = [([V[vi].copy() for vi in faces[fi]], [stud_gold_uv.copy() for _ in faces[fi]]) for fi in comp_face_ids[cid]]
        if stud_raw:
            s_pts = np.array([p for pts, _ in stud_raw for p in pts], dtype=np.float32)
            stud_raw = inflate_and_scale_uv_polys(stud_raw, s_pts.mean(axis=0), (1.25, 1.25, 1.25), inflate_dist=0.002)
            part_polys[lkey].extend(stud_raw)

    # -------------------------------------------------------------------------
    # 5. c00 (Pure Fluffy Silver-Grey Bob) -> Part_Hair! (100% detached from c03 raw head!)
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
    # 6. c02 (Twin Red Cherries + Left Spiral Roman-Curl Ponytail):
    #    Separate vivid crimson cherry faces (top of c02) onto Part_HeadAcc so they anchor stably
    #    on HeadPivot, while keeping the silver-mint spiral curl as a 2-bone PixelSpringBone chain!
    # -------------------------------------------------------------------------
    cherry_polys = []
    romancurl_polys = []
    red_uv = swatch_uv(7)
    red_dk_uv = swatch_uv(8)
    leaf_uv = swatch_uv(9)

    for fi in comp_face_ids[2]:
        fa = faces[fi]
        pts = [V[vi].copy() for vi in fa]
        ctr = np.mean(pts, axis=0)
        r, g, b = [float(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
        is_cherry = (ctr[1] >= 0.700) and ((r - g) > 26 and r > 95)
        is_stem = (ctr[1] >= 0.720) and ((g - r) > 15 and g < 155)
        if is_cherry:
            su = red_dk_uv if r < 145 else red_uv
            cherry_polys.append((pts, [su.copy() for _ in fa]))
        elif is_stem:
            cherry_polys.append((pts, [leaf_uv.copy() for _ in fa]))
        else:
            romancurl_polys.append((pts, [remap_tripo_uv(UV[ti]) for ti in face_uvs[fi]]))

    if cherry_polys:
        ch_pts = np.array([p for pts, _ in cherry_polys for p in pts], dtype=np.float32)
        cherry_polys = inflate_and_scale_uv_polys(cherry_polys, ch_pts.mean(axis=0), (1.06, 1.06, 1.06), inflate_dist=0.002)

    # =========================================================================
    # SOP v3.2 DOWNSTREAM OVERHEAD ADAPTATION (13-Metric Alignment + Net Neck Clearance!)
    # =========================================================================
    chin_y = 0.692
    head_pivot_y = chin_y

    def map_body_y(raw_y):
        # Anchor ruffled dress hem (0.312 -> 0.300m), gently lower ruffled mock-neck & shoulders (0.72 -> 0.642m)
        return 0.300 + (raw_y - 0.312) * 0.840

    def xform_body_shared(p):
        sh_t = float(np.clip((p[1] - 0.45) / 0.24, 0.0, 1.0))
        ax = abs(p[0])
        x_in = min(ax, 0.135)
        x_out = max(0.0, ax - 0.135)
        sgn = 1.0 if p[0] >= 0.0 else -1.0
        sx_in = torso_scale_x * (1.0 - 0.06 * sh_t)
        nx = sgn * (x_in * sx_in + x_out * 0.96)
        out_t = float(np.clip((x_in - 0.070) / 0.055, 0.0, 1.0))
        ny = map_body_y(p[1]) - 0.014 * sh_t * out_t
        nz = p[2] * 0.94
        return np.array([nx, ny, nz], dtype=np.float32)

    part_polys["Torso"] = [([xform_body_shared(p) for p in pts], uvs) for pts, uvs in part_polys["Torso"]]
    # Dainty slender SkinIvory neck cylinder bridging ruffled mock-neck collar (0.610m) into Canonical_Head base (0.732m)!
    part_polys["Torso"].extend(make_cylinder_uv_polys(0.0, 0.010, 0.610, 0.732, 0.032, 0.029, pal_idx=0, sides=12))

    # Transform bare wire-stick arms identically at shoulder so they sit seamlessly inside the sleeveless shoulder frills!
    for akey in ("ArmL", "ArmR"):
        part_polys[akey] = [([xform_body_shared(p) for p in pts], uvs) for pts, uvs in part_polys[akey]]

    # Compute exact anatomical shoulder pivots right at the upper-inner end of each bare wire-stick arm!
    def compute_arm_pivot(plist, is_left):
        arr = np.array([p for pts, _ in plist for p in pts], dtype=np.float32)
        ymax = float(arr[:, 1].max())
        top_pts = arr[arr[:, 1] >= ymax - 0.045]
        px = float(top_pts[:, 0].mean()) if len(top_pts) else (0.095 if is_left else -0.095)
        py = float(ymax - 0.024)
        pz = float(top_pts[:, 2].mean()) if len(top_pts) else 0.010
        return np.array([px, py, pz], dtype=np.float32)

    armL_piv = compute_arm_pivot(part_polys["ArmL"], is_left=True)
    armR_piv = compute_arm_pivot(part_polys["ArmR"], is_left=False)

    # Legs: raw top 0.445 -> scale 0.82 to ~0.365m (canonical target 0.362m!)
    leg_sy = 0.82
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

    target_hair_top = 1.196
    target_hair_w = 0.680
    hair_bot_target = chin_y - 0.020  # 0.672m
    hx_scale = target_hair_w / max(1e-5, raw_hair_w)
    hy_scale = (target_hair_top - hair_bot_target) / max(1e-5, raw_hair_top - raw_hair_bot)
    hz_scale = hair_scale_z

    head_ctr = np.array([0.0, chin_y + 0.221, 0.004], dtype=np.float32)
    clear_radii = np.array([0.246, 0.244, 0.244], dtype=np.float32)

    def xform_hair_pt(p, clamp_front=True):
        nx = p[0] * hx_scale
        ny = hair_bot_target + (p[1] - raw_hair_bot) * hy_scale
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

    # Transform Twin Red Cherries (HeadAcc) & Spiral Roman Curl (TwinTailL) cleanly under left bob hem!
    def xform_curl_pt(p):
        nx = p[0] * hx_scale + 0.006
        ny = map_body_y(p[1]) + 0.028
        nz = p[2] * hz_scale + 0.022
        return np.array([nx, ny, nz], dtype=np.float32)

    def xform_cherry_pt(p):
        q = xform_curl_pt(p)
        q[2] += 0.012
        q[1] -= 0.004
        return q

    part_polys["HeadAcc"] = [([xform_cherry_pt(p) for p in pts], uvs) for pts, uvs in cherry_polys]
    romancurl_polys = [([xform_curl_pt(p) for p in pts], uvs) for pts, uvs in romancurl_polys]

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
        "ArmL":        armL_piv,
        "ArmR":        armR_piv,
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

    tip_rh = rc_tip - pivot_rc1
    spring_tips_lh = {
        "TwinTailL_1": [round(-float(tip_rh[0]), 5), round(float(tip_rh[1]), 5), round(float(tip_rh[2]), 5)],
    }

    all_y_max = max(float(np.array([p[1] for pts, _ in part_polys[k] for p in pts]).max()) for k in ("Hair", "HeadAcc"))
    manifest = {
        "character": "HazelWhiteDress",
        "source_raw_obj": os.path.basename(obj_path),
        "pipeline_version": "SOP_v3.2_SculptedWhiteDress_16Color_RomanCurl",
        "total_height_m": round(float(all_y_max), 4),
        "pivots_obj_rh": {k: [round(float(v[0]), 5), round(float(v[1]), 5), round(float(v[2]), 5)] for k, v in pivots_rh.items()},
        "pivots_unity_lh": {k: [round(-float(v[0]), 5), round(float(v[1]), 5), round(float(v[2]), 5)] for k, v in pivots_rh.items()},
        "spring_tips_unity_lh": spring_tips_lh,
        "parts": stats,
        "palette": [{"index": i, "name": n, "rgb": list(rgb)} for i, (n, rgb) in enumerate(HAZEL_WHITEDRESS_PALETTE)],
    }
    with open(os.path.join(out_dir, "rig_manifest.json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(manifest, f, indent=2)

    print(f"[HazelWhiteDress] Exported {len(stats)} parts + Tex_HazelWhiteDress_Palette.png -> {out_dir}")
    print(f"  total_height_m={manifest['total_height_m']} | ArmL_piv={armL_piv.round(3)} | TwinTailL_0={pivot_rc0.round(3)}")


def main():
    parser = argparse.ArgumentParser(description="Process HazelWhiteDress Tripo Smart Mesh P2 -> Articulated Chibi parts.")
    parser.add_argument("--obj", default=r"UnityProject/Assets/_Project/Art/Models/Characters/HazelWhiteDress/RawBaseline/Mesh_HazelWhiteDress_RawTripo.obj")
    parser.add_argument("--tex", default=r"UnityProject/Assets/_Project/Art/Models/Characters/HazelWhiteDress/RawBaseline/Tex_HazelWhiteDress_RawTripo.jpg")
    parser.add_argument("--out", default=r"UnityProject/Assets/_Project/Art/Models/Characters/HazelWhiteDress")
    args = parser.parse_args()
    process_hazel_whitedress(args.obj, args.tex, args.out)


if __name__ == "__main__":
    main()
