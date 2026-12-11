#!/usr/bin/env python3
"""
Tripo Smart Mesh P2 -> Articulated UV-Preserving 16-Color Quantized Chibi Pipeline for Kloa (克罗雅 · 27期 · 圣洁恶魔修女).

SOP v3.1 Architecture:
  1. Preserves Tripo's exact UVs on detailed painted surfaces (white mini-dress, ruby cross emblem,
     black waist belt, gold-rimmed heart midriff window, white scalloped upper veil mantle, gold-banded
     curved demon horns, plum bat wings, and chunky Mary-Jane shoes) while pixel-quantizing
     Tex_Kloa_RawTripo.jpg STRICTLY to a curated 16-color flat toon palette (ZERO baked lighting,
     ZERO skin bleed on white dress/gloves/veil, ZERO sub-pixel mud).
  2. True Two-Tone Long Nun Veil:
       - Converts Tripo's single-sided outer dark veil sheet into a solid ~10mm two-sided shell:
         OUTER surface preserves deep lifted charcoal cape + upper white scalloped lace mantle;
         INNER surface maps to crisp pure DressWhite (#F8F6FA) framing her sakura-pink hair & dress!
       - Splits below the occiput into rigid upper hood (Part_HeadAcc) + 2-segment centered
         PixelSpringBone cape (Part_Veil_0 / Part_Veil_1 under HeadPivot, 10cm hood tuck, 7.5cm overlap,
         coupled cleanly with lower inner pink back-hair locks so hair & veil NEVER interpenetrate!).
  3. Bold Anti-53px/m Signature Silhouette Amplifications (per user review):
       - Demon Horns (CID 5/6): symmetrically mirrored, plump 1.14x + 4mm inflation, snug in veil dome.
       - Floating Geometric Halo (CID 11/29 -> Part_Halo): recentered directly over crown (Z ~ 0),
         enlarged BOLDLY (~1.42x XZ, 1.38x Y) + 8mm solid thickening so it reads crisply at 53 px/m!
       - Floating Little Bat Wings (CID 12/13 -> Part_WingL / Part_WingR): symmetrically mirrored,
         enlarged BOLDLY (~1.48x XY, 2.1x Z) + 5mm inflation, repositioned cleanly behind/outside the
         flared veil edges on TorsoPivot for 12 FPS flapping with ZERO veil clipping!
       - Heart-Tipped Demon Tail (CID 25/31 -> Part_Tail_0 / Part_Tail_1): thickened stem (+7.5mm),
         enlarged heart tip (1.38x + 4.5mm), repositioned below veil hem to sweep visibly out to
         character-left on a 2-segment TorsoPivot PixelSpringBone chain!
  4. Mounts _Shared/Canonical_Head.obj + _Shared/Canonical_FacePlate.obj (Swatch 0 SkinIvory,
     spherical normals, snug forehead bangs +1..2cm, character-left chest braid preserved!).
"""

import argparse
import json
import os
from collections import defaultdict, deque
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
import mesh_slicer_common as msc

KLOA_PALETTE = [
    ("SkinIvory",        (252, 224, 212)),  # 0  MANDATORY Skin (Canonical_Head Swatch 0 + neck/shoulders/heart belly/wire limbs)
    ("HairSakura",       (244, 162, 186)),  # 1  soft luminous sakura-pink hair, bangs, cheek locks, left-chest braid
    ("HairSakuraShade",  (212, 126, 154)),  # 2  deeper rose-pink underside/inner hair strand depth
    ("DressWhite",       (248, 246, 250)),  # 3  pure crisp matte white dress, opera gloves, ball hands, inner veil lining & lace
    ("DressCoolShade",   (224, 220, 232)),  # 4  subtle cool-white fold/scallop shadow accent
    ("VeilCharcoal",     ( 58,  50,  64)),  # 5  lifted readable deep charcoal-plum outer veil, horns, halo, belt, tail
    ("VeilCharcoalDeep", ( 40,  34,  46)),  # 6  deeper charcoal shadow/sole/choker contrast
    ("HornHighlight",    ( 82,  72,  88)),  # 7  sculpted ridge highlight on chunky curved demon horns & halo
    ("MetalGold",        (228, 192, 112)),  # 8  warm antique liturgical gold: horn bands, heart rim, cross, buckles, cuff trim
    ("MetalGoldShade",   (184, 144,  74)),  # 9  deeper bronze-gold detail
    ("RubyCrimson",      (212,  46,  68)),  # 10 vivid chest cross ruby gem & drop jewel
    ("WingPlum",         (118,  66, 112)),  # 11 lifted readable dark plum-magenta bat-wing membrane
    ("WingPlumDark",     ( 66,  38,  68)),  # 12 dark plum-charcoal bat-wing frame & ribs
    ("BraidTieDark",     ( 52,  42,  56)),  # 13 dark hair-tie band on left-chest pink braid
    ("LaceTrimGrey",     (194, 188, 204)),  # 14 subtle lace eyelet detail on white scalloped veil mantle
    ("ShoeCharcoal",     ( 52,  45,  58)),  # 15 chunky matte charcoal-black Mary-Jane doll shoes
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


def build_quantized_palette_atlas(tex_pil, V, UV, faces, face_uvs, comp_face_ids, out_path):
    """
    1024x1024 FilterMode.Point palette-locked texture:
      - x=[0..63]: pure SkinIvory Swatch 0 (Canonical_Head!)
      - x=[64..127]: 16 pure solid swatches
      - x=[128..1023]: per-island restricted-palette clean toon atlas (ZERO skin bleed on white dress/gloves/veil!)
    """
    atlas = np.zeros((ATLAS_H, ATLAS_W, 3), dtype=np.uint8)
    atlas[:, 0:64, :] = KLOA_PALETTE[0][1]
    for idx, (_, rgb) in enumerate(KLOA_PALETTE):
        x0 = 64 + idx * 4
        atlas[:, x0:x0 + 4, :] = rgb

    src_pil = tex_pil.resize((UV_RIGHT_W, ATLAS_H), Image.LANCZOS).filter(ImageFilter.MedianFilter(3))
    src = np.array(src_pil, dtype=np.float32)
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

    mask_veil  = make_uv_mask_from_fids(comp_face_ids[0] + comp_face_ids[16], dilate_iters=4)
    mask_horns = make_uv_mask_from_fids(comp_face_ids[5] + comp_face_ids[6], dilate_iters=4)
    mask_wings = make_uv_mask_from_fids(comp_face_ids[12] + comp_face_ids[13], dilate_iters=4)
    mask_legs  = make_uv_mask_from_fids(comp_face_ids[2] + comp_face_ids[3], dilate_iters=4)
    mask_gloves = make_uv_mask_from_fids(comp_face_ids[26] + comp_face_ids[27], dilate_iters=3)
    mask_chest_cross = make_uv_mask_from_fids(comp_face_ids[18] + comp_face_ids[19] + comp_face_ids[28], dilate_iters=3)

    # STRICT bare-skin UV mask on Torso (CID 1):
    # ONLY neck/upper chest collar opening, bare shoulders/upper-arm sticks, and heart-window midriff skin!
    bare_skin_fids = []
    for fi in comp_face_ids[1]:
        ctr = V[faces[fi]].mean(axis=0)
        in_neck_shoulder = (ctr[1] > 0.625) or (ctr[1] > 0.555 and abs(ctr[0]) > 0.088)
        in_heart_belly = (0.390 <= ctr[1] <= 0.508 and abs(ctr[0]) <= 0.072 and ctr[2] > 0.095)
        if in_neck_shoulder or in_heart_belly:
            bare_skin_fids.append(fi)
    mask_bare_skin = make_uv_mask_from_fids(bare_skin_fids, dilate_iters=1)

    pal_rgb = np.array([rgb for _, rgb in KLOA_PALETTE], dtype=np.uint8)
    q = np.empty((ATLAS_H, UV_RIGHT_W, 3), dtype=np.uint8)
    q[:, :] = pal_rgb[3]  # Crisp DressWhite default!

    # --- 1. Torso & Dress + Belt + Ruby Cross + Gold Heart Rim + Bare Skin ---
    is_ruby = (R > 110) & (G < 76) & (B < 86) & ((R - G) > 36)
    is_gold = (~is_ruby) & (R > 125) & (G > 95) & (B < 130) & ((R - B) > 26) & ((G - B) > 10) & (lum < 215)
    is_skin = mask_bare_skin & (~is_ruby) & (~is_gold) & (R > 188) & (G > 145) & (B > 115) & ((R - B) > 16) & (lum < 236)
    is_dark = (~is_ruby) & (~is_gold) & (~is_skin) & (lum < 118)
    is_cool_shade = (~is_ruby) & (~is_gold) & (~is_skin) & (~is_dark) & (lum < 192)

    q[is_cool_shade] = pal_rgb[4]   # DressCoolShade
    q[is_dark]       = pal_rgb[5]   # VeilCharcoal (belt, choker, shoulder straps, glove cuff band)
    q[is_skin]       = pal_rgb[0]   # SkinIvory (STRICTLY neck, shoulders, heart belly!)
    q[is_gold]       = pal_rgb[8]   # MetalGold
    q[is_ruby]       = pal_rgb[10]  # RubyCrimson

    # Crisp pure-white opera gloves (CID 26/27): ONLY DressWhite, VeilCharcoal cuff, MetalGold trim!
    glv_gold = mask_gloves & (R > 120) & (G > 92) & (B < 126) & ((R - B) > 22)
    glv_dark = mask_gloves & (~glv_gold) & (lum < 122)
    glv_white = mask_gloves & (~glv_gold) & (~glv_dark)
    q[glv_white] = pal_rgb[3]
    q[glv_dark]  = pal_rgb[5]
    q[glv_gold]  = pal_rgb[8]

    # Chest Ruby Cross (CID 18/19/28): sharpen vivid ruby center + gold frame + dark cross!
    cc_ruby = mask_chest_cross & (R > 92) & ((R - G) > 22) & (B < 100)
    cc_gold = mask_chest_cross & (~cc_ruby) & (lum >= 92)
    cc_dark = mask_chest_cross & (~cc_ruby) & (~cc_gold)
    q[cc_dark] = pal_rgb[5]
    q[cc_gold] = pal_rgb[8]
    q[cc_ruby] = pal_rgb[10]

    # --- 2. Outer Nun Veil (CID 0 + CID 16): STRICTLY {DressWhite, LaceTrimGrey, VeilCharcoal, VeilCharcoalDeep} ---
    veil_white = mask_veil & (lum >= 188)
    veil_lace  = mask_veil & (lum >= 130) & (lum < 188)
    veil_dark  = mask_veil & (lum >= 44) & (lum < 130)
    veil_deep  = mask_veil & (lum < 44)
    q[veil_white] = pal_rgb[3]
    q[veil_lace]  = pal_rgb[14]
    q[veil_dark]  = pal_rgb[5]
    q[veil_deep]  = pal_rgb[5]  # Keep outer veil uniformly lifted VeilCharcoal so 4-band Toon never turns dead black!

    # --- 3. Curved Demon Horns (CID 5/6): STRICTLY {VeilCharcoal, HornHighlight, MetalGold} ---
    horn_gold = mask_horns & (R > 108) & (G > 82) & ((R - B) > 18) & (lum > 82)
    horn_hi   = mask_horns & (~horn_gold) & (lum > 72)
    horn_dark = mask_horns & (~horn_gold) & (~horn_hi)
    q[horn_dark] = pal_rgb[5]
    q[horn_hi]   = pal_rgb[7]
    q[horn_gold] = pal_rgb[8]

    # --- 4. Floating Plum Bat Wings (CID 12/13): STRICTLY {WingPlum, WingPlumDark} ---
    wing_mem = mask_wings & (lum > 56) & ((R + B) > 2.05 * G)
    wing_rib = mask_wings & (~wing_mem)
    q[wing_rib] = pal_rgb[12]  # WingPlumDark frame/ribs
    q[wing_mem] = pal_rgb[11]  # WingPlum readable plum-magenta membrane!

    # --- 5. Chunky Mary-Jane Shoes (CID 2/3): STRICTLY {SkinIvory instep, ShoeCharcoal, VeilCharcoalDeep, MetalGold} ---
    shoe_gold = mask_legs & (R > 128) & (G > 96) & (B < 118) & ((R - B) > 30) & (lum < 195)
    shoe_skin = mask_legs & (~shoe_gold) & (R > 175) & (G > 140) & (B > 118)
    shoe_sole = mask_legs & (~shoe_gold) & (~shoe_skin) & (lum < 42)
    shoe_body = mask_legs & (~shoe_gold) & (~shoe_skin) & (~shoe_sole)
    q[shoe_body] = pal_rgb[15]
    q[shoe_sole] = pal_rgb[6]
    q[shoe_skin] = pal_rgb[0]
    q[shoe_gold] = pal_rgb[8]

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


def clip_uv_mesh_by_plane_with_caps(polys_uv, n_out, d_val, cap_swatch_idx=0, cap_tuck_depth=0.018):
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

    ring_specs = [(0.000, 1.00), (cap_tuck_depth * 0.45, 0.88), (cap_tuck_depth * 0.85, 0.62)]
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


def shell_two_tone_veil(polys_uv, inner_thickness=0.015, inner_swatch_idx=3, rim_swatch_idx=5):
    """
    Converts Tripo's single-sided outer veil cape into a clean, artifact-free TWO-TONE 3D shell:
      - Outer layer keeps clean quantized UV (pure DressWhite scalloped upper mantle + pure VeilCharcoal outer cape)
      - Inner layer offsets strictly INWARD/FORWARD away from outer back faces, and lifts slightly at the bottom hem
        so ZERO inner white faces can ever poke through the back dark charcoal cape!
      - Boundary hem edges get closed cleanly with matching white/charcoal rim quads!
    """
    vmap = {}
    verts = []
    f_vidx = []
    f_uvs = []
    f_is_mantle = []
    for pts, uvs, is_mantle in polys_uv:
        idxs = []
        for p in pts:
            key = (round(float(p[0]), 5), round(float(p[1]), 5), round(float(p[2]), 5))
            if key not in vmap:
                vmap[key] = len(verts)
                verts.append(p.copy())
            idxs.append(vmap[key])
        if len(set(idxs)) >= 3:
            f_vidx.append(idxs)
            f_uvs.append(uvs)
            f_is_mantle.append(is_mantle)

    V_loc = np.array(verts, dtype=np.float32)
    edge_cnt = defaultdict(int)
    directed_edges = []

    for fa, is_m in zip(f_vidx, f_is_mantle):
        m = len(fa)
        for i in range(m):
            a, b = fa[i], fa[(i + 1) % m]
            edge_cnt[(min(a, b), max(a, b))] += 1
            directed_edges.append((a, b, is_m))

    # Offset inner shell strictly INWARD & FORWARD (+Z on back!) + lift slightly at bottom hem (y<0.30)
    # so V_in is GUARANTEED strictly inside/in-front-of V_loc with ZERO back poke-through!
    V_in = V_loc.copy()
    for vi in range(len(V_loc)):
        p = V_loc[vi]
        thick = inner_thickness
        if p[1] < 0.32:
            t_hem = float(np.clip((0.32 - p[1]) / 0.12, 0.0, 1.0))
            thick = inner_thickness * (1.0 - 0.35 * t_hem)
        if p[2] < -0.02 and p[1] < 1.02:
            in_vec = np.array([-p[0] * 0.45, 0.0, 1.0], dtype=np.float32)
        else:
            in_vec = np.array([-p[0], 0.0, 0.10 - p[2]], dtype=np.float32)
            if p[1] > 1.02:
                in_vec[1] = -(p[1] - 1.02) * 1.10
        nl = float(np.linalg.norm(in_vec))
        if nl > 1e-6:
            V_in[vi] = p + (in_vec / nl) * thick
        if p[1] < 0.36:
            # Lift inner hem +1.6cm & pull forward +1.2cm so inner white layer NEVER peeks out back/bottom charcoal hem!
            t_b = float(np.clip((0.36 - p[1]) / 0.14, 0.0, 1.0))
            V_in[vi, 1] += 0.016 * t_b
            V_in[vi, 2] += 0.014 * t_b

    white_uv = swatch_uv(inner_swatch_idx)
    rim_uv = swatch_uv(rim_swatch_idx)
    out_polys = []

    for fa, uvs, is_m in zip(f_vidx, f_uvs, f_is_mantle):
        outer_pts = [V_loc[vi].copy() for vi in fa]
        out_polys.append((outer_pts, [u.copy() for u in uvs], is_m))
        # Only generate white inner lining on the main cape/hood (white scalloped mantle already drapes over the cape!)
        if not is_m:
            inner_pts = [V_in[vi].copy() for vi in reversed(fa)]
            # Safety guarantee: inner face centroid on back half must sit strictly +1.0cm in front of outer face!
            out_z = float(np.mean([p[2] for p in outer_pts]))
            in_z = float(np.mean([p[2] for p in inner_pts]))
            if out_z < -0.08 and in_z < out_z + 0.010:
                dz = (out_z + 0.012) - in_z
                for p in inner_pts:
                    p[2] += dz
            out_polys.append((inner_pts, [white_uv.copy() for _ in inner_pts], False))

    # Close open boundary hem/front edges cleanly on main cape only
    for a, b, is_m in directed_edges:
        if (not is_m) and edge_cnt[(min(a, b), max(a, b))] == 1:
            q = [V_loc[a].copy(), V_loc[b].copy(), V_in[b].copy(), V_in[a].copy()]
            out_polys.append((q, [rim_uv.copy()] * 4, False))

    return out_polys


def inflate_and_scale_uv_polys(polys_uv, center, scale_xyz, inflate_dist=0.005, translate=(0.0, 0.0, 0.0)):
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
    V_loc = center + (V_loc - center) * np.array(scale_xyz, dtype=np.float32) + np.array(translate, dtype=np.float32)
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
    return [([V_loc[vi].copy() for vi in fa], [u.copy() for u in uvs]) for fa, uvs in zip(faces_idx, faces_uv)]


def mirror_uv_polys_x(polys_uv):
    out = []
    for pts, uvs in polys_uv:
        m_pts = [np.array([-p[0], p[1], p[2]], dtype=np.float32) for p in reversed(pts)]
        m_uvs = [u.copy() for u in reversed(uvs)]
        out.append((m_pts, m_uvs))
    return out


def slice_uv_polys_into_y_chain(polys_uv, root_pivot_rh, cut_ys, overlap_depth=0.075):
    """
    Slices a list of (pts, uvs) polygons vertically at cut_ys (descending Y values)
    preserving EXACT UVs (e.g., charcoal outer veil + pure white inner veil + pink inner hair!)
    with generous segment overlap so swaying never reveals a crack!
    """
    n_segs = len(cut_ys) + 1
    seg_lists = [[] for _ in range(n_segs)]
    n_dn = np.array([0.0, -1.0, 0.0], dtype=np.float32)

    for s_idx in range(n_segs):
        y_hi = cut_ys[s_idx - 1] + overlap_depth * 0.60 if s_idx > 0 else 1e9
        y_lo = cut_ys[s_idx] - overlap_depth * 0.40 if s_idx < len(cut_ys) else -1e9
        for pts, uvs in polys_uv:
            cur_p, cur_u = pts, uvs
            if y_hi < 1e8:
                # keep y <= y_hi  <=>  dot(p, [0, +1, 0]) <= y_hi
                cur_p, cur_u = clip_poly_uv_halfspace(cur_p, cur_u, np.array([0.0, 1.0, 0.0], dtype=np.float32), y_hi, keep_le=True)
            if cur_p and y_lo > -1e8:
                # keep y >= y_lo  <=>  dot(p, [0, -1, 0]) <= -y_lo
                cur_p, cur_u = clip_poly_uv_halfspace(cur_p, cur_u, n_dn, -y_lo, keep_le=True)
            if cur_p:
                seg_lists[s_idx].append((cur_p, cur_u))

    pivots = []
    tips = []
    for s_idx in range(n_segs):
        arr = np.array([p for pts, _ in seg_lists[s_idx] for p in pts], dtype=np.float32)
        if s_idx == 0:
            piv = root_pivot_rh.copy()
        else:
            y_cut = cut_ys[s_idx - 1]
            band = arr[np.abs(arr[:, 1] - y_cut) <= 0.04]
            if len(band) == 0:
                band = arr
            piv = np.array([0.0, float(y_cut), float(band[:, 2].mean())], dtype=np.float32)
        pivots.append(piv)

    for s_idx in range(n_segs):
        if s_idx < n_segs - 1:
            tips.append(pivots[s_idx + 1] - pivots[s_idx])
        else:
            arr = np.array([p for pts, _ in seg_lists[s_idx] for p in pts], dtype=np.float32)
            bot = arr[arr[:, 1] <= float(arr[:, 1].min()) + 0.06]
            bctr = bot.mean(axis=0) if len(bot) else arr.mean(axis=0)
            tips.append(np.array([0.0, float(bctr[1] - pivots[s_idx][1]), float(bctr[2] - pivots[s_idx][2])], dtype=np.float32))

    return seg_lists, pivots, tips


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

    lines = ["# Chu2uDungeon Kloa SOP v3.1 UV-Preserving 16-Color Quantized Part\n"]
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


def process_kloa(
    obj_path,
    tex_path,
    out_dir,
    total_height=1.380,
    body_scale_y=0.960,
    torso_y_shift=-0.022,
    torso_scale_x=1.16,
    hair_scale_z=1.14,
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

    # Center strictly on X = 0 using legs (CID 2, 3)
    spine_x = 0.5 * (float(V[comps[2], 0].mean()) + float(V[comps[3], 0].mean()))
    V[:, 0] -= spine_x

    # Build 1024x1024 quantized toon palette atlas
    pal_path = os.path.join(out_dir, "Tex_Kloa_Palette.png")
    build_quantized_palette_atlas(tex_pil, V, UV, faces, face_uvs, comp_face_ids, pal_path)

    part_polys = defaultdict(list)
    veil_raw_polys = []
    back_hair_raw_polys = []
    horns_l_raw = []
    halo_raw = []
    wing_l_raw = []
    tail_stem_raw = []
    tail_heart_raw = []

    # -------------------------------------------------------------------------
    # 1. CID 1 (Torso white mini-dress + bare upper-arm sticks) -> slice shoulders cleanly!
    #    Clean stray Tripo smudges:
    #      - Bare upper-arm sticks above black-gold cuff -> pure SkinIvory Swatch 0 (0 black/yellow arm smudges!)
    #      - White skirt below black waist belt (outside heart midriff window) -> pure DressWhite Swatch 3 (0 stray dark hip triangles!)
    # -------------------------------------------------------------------------
    cid1_cuttable, cid1_torso_only = [], []
    skin_uv_clean = swatch_uv(0)
    white_uv_clean = swatch_uv(3)
    for fi in comp_face_ids[1]:
        fa = faces[fi]
        fuv = face_uvs[fi]
        pts = [V[vi].copy() for vi in fa]
        ctr = np.mean(pts, axis=0)
        in_heart_window = (0.390 <= ctr[1] <= 0.506 and abs(ctr[0]) <= 0.072 and ctr[2] > 0.095)
        if ctr[1] < 0.492 and not in_heart_window:
            # Pure spotless matte DressWhite mini-skirt below belt (ZERO dark hip smudges!)
            uvs = [white_uv_clean.copy() for _ in fa]
        elif ctr[1] > 0.556 and abs(ctr[0]) > 0.112:
            # Pure spotless SkinIvory bare wire-stick upper arms above black-gold glove cuffs!
            uvs = [skin_uv_clean.copy() for _ in fa]
        else:
            uvs = [remap_tripo_uv(UV[ti]) for ti in fuv]

        if 0.520 <= ctr[1] <= 0.655 and abs(ctr[0]) >= 0.080:
            cid1_cuttable.append((pts, uvs))
        else:
            cid1_torso_only.append((pts, uvs))

    # Plane slicing upper bare arms cleanly right outside bare shoulder line (|x|~0.114 at y~0.60)
    n_armL = np.array([0.9487, 0.3162, 0.0], dtype=np.float32)
    n_armR = np.array([-0.9487, 0.3162, 0.0], dtype=np.float32)
    d_arm = 0.3000

    torso_tmp, armL_upper, armL_cut_ctr = clip_uv_mesh_by_plane_with_caps(cid1_cuttable, n_armL, d_arm, cap_swatch_idx=0, cap_tuck_depth=0.016)
    torso_uv, armR_upper, armR_cut_ctr = clip_uv_mesh_by_plane_with_caps(torso_tmp, n_armR, d_arm, cap_swatch_idx=0, cap_tuck_depth=0.016)
    part_polys["Torso"].extend(cid1_torso_only)
    part_polys["Torso"].extend(torso_uv)
    part_polys["ArmL"].extend(armL_upper)
    part_polys["ArmR"].extend(armR_upper)

    # Opera gloves + oversized round ball hands (CID 26 Right x<0, CID 27 Left x>0):
    # Keep cuff band crisp black/gold from UV, force clean lower white glove & round ball hand pure DressWhite!
    for cid, akey in ((26, "ArmR"), (27, "ArmL")):
        for fi in comp_face_ids[cid]:
            fa = faces[fi]
            pts = [V[vi].copy() for vi in fa]
            ctr = np.mean(pts, axis=0)
            if ctr[1] < 0.505:
                uvs = [white_uv_clean.copy() for _ in fa]
            else:
                uvs = [remap_tripo_uv(UV[ti]) for ti in face_uvs[fi]]
            part_polys[akey].append((pts, uvs))

    # Torso embossed details: gold heart belly frame (4), ruby cross (18,19,28), gold rosettes (21,23,41,43), belt buckles (33..38,45,46)
    torso_detail_cids = {4, 18, 19, 21, 23, 28, 33, 34, 35, 36, 37, 38, 41, 43, 45, 46}
    for cid in torso_detail_cids:
        for fi in comp_face_ids[cid]:
            fa = faces[fi]
            pts = [V[vi].copy() for vi in fa]
            if cid in (4, 21, 23, 41, 43):
                su = swatch_uv(8)  # Crisp pure MetalGold!
                uvs = [su.copy() for _ in fa]
            elif cid in (33, 37):
                su = swatch_uv(5)  # Charcoal belt center buckle
                uvs = [su.copy() for _ in fa]
            elif cid in (34, 35, 36, 38):
                su = swatch_uv(8)  # Gold belt eyelets
                uvs = [su.copy() for _ in fa]
            elif cid in (45, 46):
                su = swatch_uv(3)  # Crisp DressWhite
                uvs = [su.copy() for _ in fa]
            else:
                uvs = [remap_tripo_uv(UV[ti]) for ti in face_uvs[fi]]  # Preserves vivid ruby + gold cross!
            part_polys["Torso"].append((pts, uvs))

    # -------------------------------------------------------------------------
    # 2. Legs + Chunky Mary-Jane Shoes (CID 2 Right, CID 3 Left) + Shoe Gold Buttons (CID 20, 22)
    # -------------------------------------------------------------------------
    skin_uv = swatch_uv(0)
    gold_uv = swatch_uv(8)
    for cid, lkey in ((2, "LegR"), (3, "LegL")):
        for fi in comp_face_ids[cid]:
            fa = faces[fi]
            pts = [V[vi].copy() for vi in fa]
            ctr = np.mean(pts, axis=0)
            if ctr[1] >= 0.162:
                uvs = [skin_uv.copy() for _ in fa]
            else:
                uvs = [remap_tripo_uv(UV[ti]) for ti in face_uvs[fi]]
            part_polys[lkey].append((pts, uvs))
    for cid, lkey in ((20, "LegR"), (22, "LegL")):
        for fi in comp_face_ids[cid]:
            pts = [V[vi].copy() for vi in faces[fi]]
            part_polys[lkey].append((pts, [gold_uv.copy() for _ in pts]))

    # -------------------------------------------------------------------------
    # 3. Sakura-Pink Hair: Front Bangs + Cheek Locks + Left-Chest Braid -> Part_Hair (_StencilRef=4)
    #    Inner Long Back Hair (CID 7, 15) -> Split at occiput so lower hanging strands couple with Veil_0/1!
    # -------------------------------------------------------------------------
    hair_main_uv = swatch_uv(1)
    hair_shade_uv = swatch_uv(2)
    tie_uv = swatch_uv(13)

    # Front bangs (14), cheek locks (9, 10), upper-left fill (32), and character-left chest braid (8, 17, 24)
    # Tag each polygon with its source cid so we can sculpt bangs (14), cheek locks (9,10), and braid (8,17,24) cleanly!
    hair_tagged = []
    for cid in (8, 9, 10, 14, 17, 24, 32):
        for fi in comp_face_ids[cid]:
            fa = faces[fi]
            pts = [V[vi].copy() for vi in fa]
            if cid == 24:
                su = tie_uv
            else:
                fr, fg, fb = [float(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
                su = hair_shade_uv if (fg < 138 or (fr + fg + fb) / 3.0 < 166) else hair_main_uv
            hair_tagged.append((cid, pts, [su.copy() for _ in pts]))

    # Long inner sakura-pink back/side hair locks (CID 7 Right, CID 15 Left)
    for cid in (7, 15):
        for fi in comp_face_ids[cid]:
            fa = faces[fi]
            pts = [V[vi].copy() for vi in fa]
            fr, fg, fb = [float(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
            su = hair_shade_uv if (fg < 136 or (fr + fg + fb) / 3.0 < 164) else hair_main_uv
            back_hair_raw_polys.append((pts, [su.copy() for _ in pts]))

    # -------------------------------------------------------------------------
    # 4. Long Two-Tone Nun Veil (CID 0) + Forehead Scalloped Lace Trim (CID 16)
    #    Separate outer WHITE SCALLOPED MANTLE (is_mantle=True) vs DARK CHARCOAL VEIL HOOD/CAPE (is_mantle=False):
    #      - Pure uniform VeilCharcoal Swatch 5 on ALL dark outer veil faces (0 purple/red crown smudges!)
    #      - Crisp pure DressWhite / LaceTrimGrey on upper white scalloped mantle (0 dark back slashes!)
    # -------------------------------------------------------------------------
    dark_veil_uv = swatch_uv(5)
    mantle_white_uv = swatch_uv(3)
    for fi in comp_face_ids[0]:
        fa = faces[fi]
        pts = [V[vi].copy() for vi in fa]
        ctr = np.mean(pts, axis=0)
        fr, fg, fb = [float(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
        lum = (fr + fg + fb) / 3.0
        is_mantle = (ctr[1] >= 0.725 and lum > 136.0)
        if is_mantle:
            # Pure spotless matte DressWhite on scalloped back/side mantle (eliminates ALL stray dark UV dots!)
            uvs = [mantle_white_uv.copy() for _ in fa]
        else:
            uvs = [dark_veil_uv.copy() for _ in fa]
        veil_raw_polys.append((pts, uvs, is_mantle))

    # Convert single-sided outer veil into spotless TWO-TONE 3D shell (Black outer + Pure White inner!)
    veil_shelled = shell_two_tone_veil(veil_raw_polys, inner_thickness=0.015, inner_swatch_idx=3, rim_swatch_idx=5)

    # Forehead white scalloped lace trim (CID 16 -> crisp pure DressWhite on upper hood!)
    white_uv = swatch_uv(3)
    forehead_lace_raw = [([V[vi].copy() for vi in faces[fi]], [white_uv.copy() for _ in faces[fi]]) for fi in comp_face_ids[16]]

    # -------------------------------------------------------------------------
    # 5. Curved Gold-Banded Demon Horns (CID 6 mirrored symmetrically to CID 5!)
    # -------------------------------------------------------------------------
    for fi in comp_face_ids[6]:
        fa = faces[fi]
        pts = [V[vi].copy() for vi in fa]
        uvs = [remap_tripo_uv(UV[ti]) for ti in face_uvs[fi]]
        horns_l_raw.append((pts, uvs))

    # -------------------------------------------------------------------------
    # 6. Floating Black Geometric Halo (CID 11 ring + CID 29 central diamond)
    # -------------------------------------------------------------------------
    halo_uv = swatch_uv(5)
    halo_hi_uv = swatch_uv(7)
    for cid in (11, 29):
        for fi in comp_face_ids[cid]:
            pts = [V[vi].copy() for vi in faces[fi]]
            su = halo_hi_uv if cid == 29 else halo_uv
            halo_raw.append((pts, [su.copy() for _ in pts]))

    # -------------------------------------------------------------------------
    # 7. Floating Dark Plum-Purple Bat Wings (CID 13 mirrored symmetrically!)
    # -------------------------------------------------------------------------
    for fi in comp_face_ids[13]:
        fa = faces[fi]
        pts = [V[vi].copy() for vi in fa]
        uvs = [remap_tripo_uv(UV[ti]) for ti in face_uvs[fi]]
        wing_l_raw.append((pts, uvs))

    # -------------------------------------------------------------------------
    # 8. Heart-Tipped Demon Tail (CID 25 stem + CID 31 heart tip)
    # -------------------------------------------------------------------------
    tail_uv = swatch_uv(5)
    for fi in comp_face_ids[25]:
        pts = [V[vi].copy() for vi in faces[fi]]
        tail_stem_raw.append((pts, [tail_uv.copy() for _ in pts]))
    for fi in comp_face_ids[31]:
        pts = [V[vi].copy() for vi in faces[fi]]
        tail_heart_raw.append((pts, [tail_uv.copy() for _ in pts]))

    # =========================================================================
    # SOP v3.1 DOWNSTREAM CANONICAL OVERHEAD ADAPTATION & PROPORTION CALIBRATION
    # =========================================================================
    chin_y = 0.695  # Matches Buxianghuola (inside [0.63..0.71]) -> cleanly reveals slender bare neck + choker + ruby cross!
    head_pivot_y = chin_y

    # 1. Lower Body slightly (body_scale_y=0.960, torso_y_shift=-0.022) so shoulders sit ~0.59m, choker ~0.625m,
    #    revealing a crisp ~5cm slender bare chibi neck up into chin_y=0.695m (just like KomatsuMidori)!
    body_z_shift = -0.048
    leg_sy = 1.075   # leg_h = 0.347m (band [0.32..0.40])
    leg_sx = 1.075   # boot_w = 0.162m (band [0.14..0.19])

    def xform_torso_pt(p):
        nx = p[0] * torso_scale_x
        ny = p[1] * body_scale_y + torso_y_shift
        nz = p[2] + body_z_shift
        # Slenderize & extend raw neck cylinder (p[1] > 0.678) cleanly up into Canonical_Head base (Y=0.726m)!
        if p[1] > 0.676 and abs(p[0]) < 0.072:
            t_nk = float(np.clip((p[1] - 0.676) / (0.721 - 0.676), 0.0, 1.0))
            nx = p[0] * (torso_scale_x * (1.0 - t_nk) + 0.62 * t_nk)
            ny = (0.676 * body_scale_y + torso_y_shift) + t_nk * (0.726 - (0.676 * body_scale_y + torso_y_shift))
            nz = (p[2] + body_z_shift) * (1.0 - 0.35 * t_nk) + 0.004 * t_nk
        return np.array([nx, ny, nz], dtype=np.float32)

    part_polys["Torso"] = [([xform_torso_pt(p) for p in pts], uvs) for pts, uvs in part_polys["Torso"]]

    arm_sx = 1.04
    for akey, cut_x in (("ArmL", float(armL_cut_ctr[0])), ("ArmR", float(armR_cut_ctr[0]))):
        anchor_x = cut_x * torso_scale_x
        part_polys[akey] = [
            ([np.array([anchor_x + (p[0] - cut_x) * arm_sx, p[1] * body_scale_y + torso_y_shift, p[2] + body_z_shift], dtype=np.float32) for p in pts], uvs)
            for pts, uvs in part_polys[akey]
        ]
    armL_cut_ctr = np.array([armL_cut_ctr[0] * torso_scale_x, armL_cut_ctr[1] * body_scale_y + torso_y_shift, armL_cut_ctr[2] + body_z_shift], dtype=np.float32)
    armR_cut_ctr = np.array([armR_cut_ctr[0] * torso_scale_x, armR_cut_ctr[1] * body_scale_y + torso_y_shift, armR_cut_ctr[2] + body_z_shift], dtype=np.float32)

    for lkey in ("LegL", "LegR"):
        part_polys[lkey] = [
            ([np.array([p[0] * leg_sx, p[1] * leg_sy, p[2] + body_z_shift], dtype=np.float32) for p in pts], uvs)
            for pts, uvs in part_polys[lkey]
        ]

    # 2. Compact & Snug Hair Framing around _Shared/Canonical_Head:
    #    - Lower hair crown slightly (target_hair_top=1.158m) and compact outer width (hair_w ~ 0.65m)
    #    - Pull side cheek locks (CID 9, 10) snugly INWARD right up to outer eye corners (|X| ~ 0.165m) so eyes fill face!
    #    - Widen & lower center bangs (CID 14) + inner side-bangs to close the bare forehead M-notches cleanly!
    target_hair_top = 1.158   # Compact cute hair crown (band [1.13..1.23])!
    hx_scale = 1.265          # Compact hair_w ~ 0.646m -> headw_over_bodyw ~ 1.85x (dead-on canonical!)
    hy_scale = (target_hair_top - chin_y) / (1.123 - 0.711)  # ~1.124x (snugger vertical head volume!)
    hz_scale = hair_scale_z
    raw_head_zc = 0.061
    head_z_shift = -raw_head_zc * hz_scale + 0.004

    head_ctr = np.array([0.0, chin_y + 0.221, 0.004], dtype=np.float32)
    clear_radii = np.array([0.228, 0.232, 0.226], dtype=np.float32)

    def xform_head_pt(p, cid=0, enforce_skull_wrap=False, tuck_front_bangs=False, is_braid=False):
        nx = p[0] * hx_scale
        ny = chin_y + (p[1] - 0.711) * hy_scale
        if ny < 0.592:
            ny = 0.592 + (ny - 0.592) * 0.16
        if p[2] > 0.12:
            nz = 0.12 * hz_scale + (p[2] - 0.12) * 0.96 + head_z_shift
        else:
            nz = p[2] * hz_scale + head_z_shift
            back_t = float(np.clip((0.12 - p[2]) / 0.22, 0.0, 1.0))
            nz -= 0.038 * back_t
        pt = np.array([nx, ny, nz], dtype=np.float32)

        if is_braid:
            # Lower braid slightly with lowered chest and pull cleanly onto front-left collarbone!
            pt[0] = pt[0] * 0.78 - 0.012
            pt[1] = max(0.578, pt[1] - 0.020)
            pt[2] += 0.042
            return pt

        # --- Center Bangs (CID 14): widen & lower across forehead while tucking top cleanly UNDER black veil arch! ---
        if cid == 14:
            pt[0] *= 1.42
            pt[1] -= 0.026
            pt[2] = max(pt[2] + 0.042, 0.244)
            if pt[2] > 0.254:
                pt[2] = 0.254 + (pt[2] - 0.254) * 0.16
            # Above Y=0.995 (entering under forehead white scalloped lace & black hood!), tuck Z cleanly BACK inside hood!
            if pt[1] > 0.995:
                t_top = float(np.clip((pt[1] - 0.995) / 0.105, 0.0, 1.0))
                pt[2] -= 0.058 * t_top
                pt[1] = min(pt[1], 1.068)
            return pt

        # --- Side Bangs & Cheek-Framing Locks (CID 9 Right x<0, CID 10 Left x>0):
        #     Pull front-facing cheek & temple locks snugly INWARD to frame outer eye corners & close M-gaps,
        #     tuck top crown edge cleanly UNDER the black veil arch, AND clamp outer lateral side-hair cleanly
        #     inside the veil side-flap tunnel (|X| <= 0.264) so ZERO black veil slices clip the pink side hair! ---
        if cid in (9, 10) and p[2] > 0.02:
            sgn = 1.0 if cid == 10 else -1.0
            if p[2] > 0.125:
                front_t = float(np.clip((p[2] - 0.125) / 0.10, 0.0, 1.0))
                inner_t = float(np.clip((0.24 - abs(p[0])) / 0.14, 0.25, 1.0))
                pt[0] -= sgn * (0.046 * front_t * inner_t)
                if p[1] > 0.86:
                    pt[1] -= 0.028 * front_t
                else:
                    pt[1] -= 0.018 * front_t
                z_floor = 0.236 if abs(pt[0]) < 0.195 else 0.205
                pt[2] = max(pt[2] + 0.030 * front_t, z_floor * front_t + pt[2] * (1.0 - front_t))
                if pt[2] > 0.252:
                    pt[2] = 0.252 + (pt[2] - 0.252) * 0.18
                if pt[1] > 0.995:
                    t_top = float(np.clip((pt[1] - 0.995) / 0.105, 0.0, 1.0))
                    pt[2] -= 0.056 * t_top
                    pt[1] = min(pt[1], 1.080)
            # Clean lateral veil-tunnel clearance: keep ALL visible cheek/temple pink hair (Y in 0.72..1.04) inside |X| <= 0.248!
            if 0.72 <= pt[1] <= 1.04 and abs(pt[0]) > 0.242:
                pt[0] = sgn * (0.242 + (abs(pt[0]) - 0.242) * 0.16)
            return pt

        if enforce_skull_wrap:
            in_front_face = (abs(pt[0]) < 0.205 and pt[2] > 0.155)
            if not in_front_face:
                d = pt - head_ctr
                norm_r = float(np.sqrt((d[0] / clear_radii[0]) ** 2 + (d[1] / clear_radii[1]) ** 2 + (d[2] / clear_radii[2]) ** 2))
                if 0.15 < norm_r < 1.0:
                    pt = head_ctr + d * (1.0 / norm_r)

        if tuck_front_bangs and pt[2] > 0.246 and abs(pt[0]) < 0.23 and pt[1] < 1.14:
            pt[2] = 0.246 + (pt[2] - 0.246) * 0.22
        return pt

    for cid, pts, uvs in hair_tagged:
        ctr = np.mean(pts, axis=0)
        is_braid = (cid in (17, 24)) or (cid == 8 and ctr[1] < 0.72 and ctr[2] > 0.05)
        part_polys["Hair"].append(([xform_head_pt(p, cid=cid, enforce_skull_wrap=(not is_braid), tuck_front_bangs=(not is_braid), is_braid=is_braid) for p in pts], uvs))

    # 3. Transform Long Two-Tone Nun Veil (veil_shelled) + Forehead Lace (CID 16) + Inner Long Back Hair (CID 7, 15)!
    #    Compact hood snugly down onto lowered 1.158m hair crown so white scalloped brow sits right over bangs!
    veil_cut_y_raw = 0.790
    veil_cut_y_world = chin_y + (veil_cut_y_raw - 0.711) * hy_scale

    veil_clear_radii = np.array([0.258, 0.252, 0.254], dtype=np.float32)

    def xform_veil_pt(p, is_mantle=False):
        if p[1] >= veil_cut_y_raw:
            nx = p[0] * 1.185
            ny = chin_y + (p[1] - 0.711) * (hy_scale * 0.965) - 0.012
            nz = p[2] * hz_scale + head_z_shift
            if p[2] < 0.10:
                back_t = float(np.clip((0.10 - p[2]) / 0.26, 0.0, 1.0))
                nz -= 0.044 * back_t
            pt = np.array([nx, ny, nz], dtype=np.float32)
            in_front_open = (abs(pt[0]) < 0.205 and pt[1] < 1.04 and pt[2] > 0.10)
            if not in_front_open:
                d = pt - head_ctr
                norm_r = float(np.sqrt((d[0] / veil_clear_radii[0]) ** 2 + (d[1] / veil_clear_radii[1]) ** 2 + (d[2] / veil_clear_radii[2]) ** 2))
                if 0.15 < norm_r < 1.0:
                    pt = head_ctr + d * (1.0 / norm_r)
            # Keep front black veil brow arch cleanly proud (+1.4cm) over tucked forehead bangs (0 pink poke-through!)
            if (not is_mantle) and pt[2] > 0.14 and pt[1] > 0.98 and abs(pt[0]) < 0.23:
                pt[2] += 0.014
            # Open side cheek veil-flap tunnel smoothly outward (+2.4cm in |X|) so black veil flaps frame cleanly
            # OUTSIDE pink side hair with ZERO cutting/clipping notches!
            if (not is_mantle) and 0.72 <= pt[1] <= 1.00 and abs(pt[0]) >= 0.185 and pt[2] > 0.01:
                side_t = float(np.clip(1.0 - abs(pt[1] - 0.86) / 0.16, 0.0, 1.0))
                pt[0] += float(np.sign(pt[0])) * (0.026 * side_t)
            if pt[2] > 0.270 and abs(pt[0]) < 0.25:
                pt[2] = 0.270 + (pt[2] - 0.270) * 0.24
            # Lift white scalloped outer mantle +1.6cm outward away from underlying dark cape -> ZERO dark slashes on white mantle!
            if is_mantle:
                rad = np.array([pt[0], 0.0, pt[2] - 0.02], dtype=np.float32)
                rl = float(np.linalg.norm(rad))
                if rl > 1e-5:
                    pt += (rad / rl) * 0.016
            return pt
        else:
            t_dn = float(np.clip((veil_cut_y_raw - p[1]) / max(1e-5, veil_cut_y_raw - 0.215), 0.0, 1.0))
            sx_local = 1.185 * (1.0 - t_dn) + 0.88 * t_dn
            nx = p[0] * sx_local
            ny = (veil_cut_y_world - 0.012) - (veil_cut_y_raw - p[1]) * (body_scale_y * 1.02)
            nz = p[2] * hz_scale + head_z_shift - 0.044 - 0.022 * t_dn
            if abs(nx) < 0.22 and ny < 0.68 and nz > -0.135:
                nz = -0.135 - 0.02 * t_dn
            return np.array([nx, max(0.165, ny), nz], dtype=np.float32)

    veil_xformed = [([xform_veil_pt(p, is_mantle=is_m) for p in pts], uvs, is_m) for pts, uvs, is_m in veil_shelled]

    # Forehead white scalloped lace (CID 16): smooth arch flush along underside of black veil brow (0 pointy corners!)
    for pts, uvs in forehead_lace_raw:
        xpts = []
        for p in pts:
            pt = xform_veil_pt(p, is_mantle=False)
            pt[1] += 0.011
            pt[2] = min(pt[2] + 0.006, 0.272)
            xpts.append(pt)
        part_polys["HeadAcc"].append((xpts, uvs))

    # Inner long pink back hair (CID 7, 15): stay strictly INSIDE veil tunnel on front-side (Z>0.03 -> |X|<=0.250)
    # while gently filling inside the wider lower/back veil cavity (Z<=0.03) -> spotless zero-clip + 12/12 canonical hair_w!
    back_hair_xformed = []
    for pts, uvs in back_hair_raw_polys:
        xpts = []
        for p in pts:
            pt = xform_veil_pt(p, is_mantle=False)
            if pt[2] > 0.03 and 0.72 <= pt[1] <= 1.04:
                pt[0] *= 0.86
                if abs(pt[0]) > 0.248:
                    pt[0] = float(np.sign(pt[0])) * (0.248 + (abs(pt[0]) - 0.248) * 0.16)
            elif pt[1] >= 0.78 and pt[2] <= -0.01:
                # Upper back hair tucked completely inside wide |X|=0.38m white mantle dome -> preserves 12/12 hair_w with 0 poke!
                pt[0] = float(np.clip(pt[0] * 1.32, -0.334, 0.334))
            else:
                # Lower hanging inner back hair strictly tucked inside dark veil cape (0 pink poke-through!)
                pt[0] *= 0.86
            pt[2] += 0.034
            if pt[1] < 0.30:
                pt[1] = 0.30 + (pt[1] - 0.30) * 0.5
            xpts.append(pt)
        back_hair_xformed.append((xpts, uvs))

    # Split veil_xformed & back_hair_xformed at veil_cut_y_world:
    #   - White scalloped outer mantle (is_m=True) stays 100% intact on rigid Part_HeadAcc!
    #   - Dark lower veil cape + inner white lining below veil_cut_y_world (+9.5cm deeply tucked collar pushed +3.2cm forward!)
    #     -> dynamic 2-segment Veil_0 / Veil_1 chain with ZERO slashes poking through white mantle!
    veil_dynamic_pool = []
    n_up = np.array([0.0, 1.0, 0.0], dtype=np.float32)
    n_dn = np.array([0.0, -1.0, 0.0], dtype=np.float32)
    veil_tuck_top = veil_cut_y_world + 0.088

    for pts, uvs, is_m in veil_xformed:
        if is_m:
            part_polys["HeadAcc"].append((pts, uvs))
            continue
        p_hi, u_hi = clip_poly_uv_halfspace(pts, uvs, n_dn, -veil_cut_y_world, keep_le=True)
        if p_hi:
            # Push dark hood faces inside white-mantle back band slightly forward (+1.2cm) so ZERO dark corners poke through white mantle!
            adj_hi = []
            for p in p_hi:
                q = p.copy()
                if q[2] < -0.10 and q[1] < 1.08:
                    q[0] *= 0.97
                    q[2] += 0.014
                adj_hi.append(q)
            part_polys["HeadAcc"].append((adj_hi, u_hi))
        p_lo, u_lo = clip_poly_uv_halfspace(pts, uvs, n_up, veil_tuck_top, keep_le=True)
        if p_lo:
            adj_p = []
            for p in p_lo:
                q = p.copy()
                if q[1] > veil_cut_y_world:
                    t = float(np.clip((q[1] - veil_cut_y_world) / 0.088, 0.0, 1.0))
                    q[0] *= (1.0 - 0.065 * t)
                    q[2] += 0.032 * t  # Deeply tucked 3.2cm inside white mantle -> ZERO dark slashes on back!
                adj_p.append(q)
            veil_dynamic_pool.append((adj_p, u_lo))

    for pts, uvs in back_hair_xformed:
        p_hi, u_hi = clip_poly_uv_halfspace(pts, uvs, n_dn, -veil_cut_y_world, keep_le=True)
        if p_hi:
            part_polys["Hair"].append((p_hi, u_hi))
        p_lo, u_lo = clip_poly_uv_halfspace(pts, uvs, n_up, veil_tuck_top, keep_le=True)
        if p_lo:
            veil_dynamic_pool.append((p_lo, u_lo))

    # 4. Demon Horns (CID 6 mirrored symmetrically -> Part_HeadAcc):
    #    Enlarged boldly for strong 53 px/m expressiveness (rising proudly above veil dome with thick gold bands)!
    horn_l_xformed = [([xform_veil_pt(p) for p in pts], uvs) for pts, uvs in horns_l_raw]
    h_pts_arr = np.array([p for pts, _ in horn_l_xformed for p in pts], dtype=np.float32)
    horn_l_ctr = h_pts_arr.mean(axis=0)
    horn_l_bold = inflate_and_scale_uv_polys(
        horn_l_xformed, horn_l_ctr, (1.20, 1.26, 1.15), inflate_dist=0.0050, translate=(+0.004, +0.022, -0.004)
    )
    horn_r_bold = mirror_uv_polys_x(horn_l_bold)
    part_polys["HeadAcc"].extend(horn_l_bold)
    part_polys["HeadAcc"].extend(horn_r_bold)

    # 5. Floating Geometric Black Halo (CID 11 + CID 29 -> Part_Halo, Mizuki-style PixelFloatingFollowNode!):
    #    Mathematically level ring pitch to EXACT 0-deg horizontal, enlarge boldly for 53 px/m, and RAISE HIGH
    #    so even the lowest diamond point clears the enlarged horns & veil crown by a clean +5.5cm floating air gap!
    halo_xformed = [([xform_veil_pt(p) for p in pts], uvs) for pts, uvs in halo_raw]
    halo_arr = np.array([p for pts, _ in halo_xformed for p in pts], dtype=np.float32)
    halo_ctr = halo_arr.mean(axis=0)
    slope_yz = float(np.polyfit(halo_arr[:, 2] - halo_ctr[2], halo_arr[:, 1] - halo_ctr[1], 1)[0])
    pitch_fix = -float(np.arctan(slope_yz))
    cp_h, sp_h = float(np.cos(pitch_fix)), float(np.sin(pitch_fix))
    halo_leveled = []
    for pts, uvs in halo_xformed:
        npts = []
        for p in pts:
            r = p - halo_ctr
            ny = r[1] * cp_h + r[2] * sp_h
            nz = -r[1] * sp_h + r[2] * cp_h
            npts.append(np.array([halo_ctr[0] + r[0], halo_ctr[1] + ny, halo_ctr[2] + nz], dtype=np.float32))
        halo_leveled.append((npts, uvs))

    horn_top_y = max(float(p[1]) for pts, _ in horn_l_bold for p in pts)
    veil_top_y = max(float(p[1]) for pts, _ in part_polys["HeadAcc"] for p in pts)
    halo_scaled_origin = inflate_and_scale_uv_polys(
        halo_leveled, halo_ctr, (1.20, 1.24, 1.20), inflate_dist=0.0085, translate=(0.0, 0.0, 0.0)
    )
    hs_arr = np.array([p for pts, _ in halo_scaled_origin for p in pts], dtype=np.float32)
    hs_min_y = float(hs_arr[:, 1].min())
    hs_ctr_xz = hs_arr.mean(axis=0)
    target_halo_min_y = max(horn_top_y, veil_top_y) + 0.022
    halo_shift = np.array([
        0.0 - hs_ctr_xz[0],
        target_halo_min_y - hs_min_y,
        -0.015 - hs_ctr_xz[2],
    ], dtype=np.float32)
    halo_enlarged = [([p + halo_shift for p in pts], uvs) for pts, uvs in halo_scaled_origin]
    part_polys["Halo"].extend(halo_enlarged)

    # 5B. Floating Golden Sacred-Demon Back Halo (Part_BackHalo -> Profile 0.50 Luminous Rim + Gold Gradient!):
    #     Thickened boldly (ring width ~6.4cm = ~3.5px at 53 px/m!) so the outer 1px Profile-0.50 luminous white-gold
    #     contour highlight frames a rich warm amber -> sunlit gold -> luminous pearl-gold gradient core with ZERO black outline!
    back_halo_ctr = np.array([0.0, 1.065, -0.460], dtype=np.float32)

    def back_halo_uv(pt):
        # V: vertical height from bottom of halo (0=warm amber gold) to top crown & spear tips (1=luminous champagne-pearl!)
        # U: radial distance outward (0=inner edge -> 1=outer spear tips, adding radiant tip glow!)
        dy = float(pt[1] - back_halo_ctr[1])
        dx = float(pt[0] - back_halo_ctr[0])
        r = float(np.hypot(dx, dy))
        u = float(np.clip(r / 0.58, 0.0, 1.0))
        v = float(np.clip((dy + 0.39) / 0.86, 0.0, 1.0))
        return np.array([u, v], dtype=np.float32)

    def emit_prism_bar(p0, p1, half_w, half_d, taper_end=1.0, out_list=None):
        d = p1 - p0
        L = float(np.linalg.norm(d))
        if L < 1e-5:
            return
        u_ax = d / L
        z_ax = np.array([0.0, 0.0, 1.0], dtype=np.float32)
        v_ax = np.cross(z_ax, u_ax)
        vl = float(np.linalg.norm(v_ax))
        v_ax = (v_ax / vl) if vl > 1e-5 else np.array([1.0, 0.0, 0.0], dtype=np.float32)
        r0 = [p0 + v_ax * half_w, p0 + z_ax * half_d, p0 - v_ax * half_w, p0 - z_ax * half_d]
        w1, d1 = half_w * taper_end, half_d * taper_end
        r1 = [p1 + v_ax * w1, p1 + z_ax * d1, p1 - v_ax * w1, p1 - z_ax * d1]
        for k in range(4):
            nk = (k + 1) % 4
            quad = [r0[k].copy(), r1[k].copy(), r1[nk].copy(), r0[nk].copy()]
            out_list.append((quad, [back_halo_uv(q) for q in quad]))
        cap0 = [r0[0].copy(), r0[3].copy(), r0[2].copy(), r0[1].copy()]
        out_list.append((cap0, [back_halo_uv(q) for q in cap0]))
        if taper_end > 0.05:
            cap1 = [r1[0].copy(), r1[1].copy(), r1[2].copy(), r1[3].copy()]
            out_list.append((cap1, [back_halo_uv(q) for q in cap1]))

    back_halo_polys = []
    # Main CHUNKY golden halo ring (24-segment diamond torus, R=0.352m, radial width 6.4cm -> 3.5px rich gold core + bright rim!)
    R_ring = 0.352
    n_seg = 24
    r_rad, r_z = 0.032, 0.022
    ring_loops = []
    for i in range(n_seg):
        ang = 2.0 * np.pi * (i / float(n_seg))
        ca, sa = float(np.cos(ang)), float(np.sin(ang))
        rad_dir = np.array([sa, ca, 0.0], dtype=np.float32)
        base = back_halo_ctr + rad_dir * R_ring
        ring_loops.append([
            base + rad_dir * r_rad,
            base + np.array([0.0, 0.0, r_z], dtype=np.float32),
            base - rad_dir * r_rad,
            base + np.array([0.0, 0.0, -r_z], dtype=np.float32),
        ])
    for i in range(n_seg):
        ni = (i + 1) % n_seg
        a_lp, b_lp = ring_loops[i], ring_loops[ni]
        for k in range(4):
            nk = (k + 1) % 4
            quad = [a_lp[k].copy(), b_lp[k].copy(), b_lp[nk].copy(), a_lp[nk].copy()]
            back_halo_polys.append((quad, [back_halo_uv(q) for q in quad]))

    # Bold crossed upper-diagonal sacred-demon spears (+44 deg & -44 deg) + horizontal side crosses (+-90 deg)
    for deg, r_in, r_out, hw, cb_r, cb_span in [
        (+44.0, 0.245, 0.585, 0.026, 0.460, 0.115),
        (-44.0, 0.245, 0.585, 0.026, 0.460, 0.115),
        (+90.0, 0.285, 0.515, 0.023, 0.430, 0.078),
        (-90.0, 0.285, 0.515, 0.023, 0.430, 0.078),
    ]:
        ar = np.radians(deg)
        rad = np.array([float(np.sin(ar)), float(np.cos(ar)), 0.0], dtype=np.float32)
        tan = np.array([float(np.cos(ar)), float(-np.sin(ar)), 0.0], dtype=np.float32)
        p_in = back_halo_ctr + rad * r_in
        p_mid = back_halo_ctr + rad * (r_out - 0.090)
        p_tip = back_halo_ctr + rad * r_out
        emit_prism_bar(p_in, p_mid, hw, 0.019, taper_end=0.92, out_list=back_halo_polys)
        emit_prism_bar(p_mid, p_tip, hw * 0.92, 0.018, taper_end=0.08, out_list=back_halo_polys)
        cb_c = back_halo_ctr + rad * cb_r
        emit_prism_bar(cb_c, cb_c + tan * cb_span, hw * 0.78, 0.016, taper_end=0.14, out_list=back_halo_polys)
        emit_prism_bar(cb_c, cb_c - tan * cb_span, hw * 0.78, 0.016, taper_end=0.14, out_list=back_halo_polys)

    # Bold alternating sunburst thorns around the outer rim
    for deg, r_out, hw in [
        (0.0, 0.465, 0.021),
        (+22.0, 0.450, 0.018), (-22.0, 0.450, 0.018),
        (+67.0, 0.458, 0.019), (-67.0, 0.458, 0.019),
        (+116.0, 0.445, 0.018), (-116.0, 0.445, 0.018),
        (+145.0, 0.435, 0.018), (-145.0, 0.435, 0.018),
    ]:
        ar = np.radians(deg)
        rad = np.array([float(np.sin(ar)), float(np.cos(ar)), 0.0], dtype=np.float32)
        emit_prism_bar(back_halo_ctr + rad * (R_ring - 0.010), back_halo_ctr + rad * r_out, hw, 0.015, taper_end=0.08, out_list=back_halo_polys)

    part_polys["BackHalo"] = back_halo_polys

    # Save dedicated luminous warm-amber -> sunlit-gold -> champagne-pearl gradient texture for Part_BackHalo!
    gh, gw = 128, 128
    grad_img = np.zeros((gh, gw, 3), dtype=np.uint8)
    stops = [
        (0.00, np.array([224.0, 128.0,  36.0])),  # Bottom arc: rich warm liturgical amber-gold
        (0.38, np.array([248.0, 186.0,  58.0])),  # Lower-mid: vivid honey gold
        (0.72, np.array([255.0, 226.0, 118.0])),  # Upper arc: radiant sunlit champagne gold
        (1.00, np.array([255.0, 248.0, 206.0])),  # Crown & top spear tips: luminous pearl-gold highlight
    ]
    for py in range(gh):
        v_coord = 1.0 - (py / float(gh - 1))  # PNG top row = UV v=1.0
        for px in range(gw):
            u_coord = px / float(gw - 1)
            # Combine vertical gradient with radial tip luminescence so outer spear tips glow brightest!
            t = float(np.clip(v_coord * 0.78 + max(0.0, u_coord - 0.55) * 0.55, 0.0, 1.0))
            col = stops[-1][1]
            for si in range(len(stops) - 1):
                t0, c0 = stops[si]
                t1, c1 = stops[si + 1]
                if t <= t1:
                    f = (t - t0) / max(1e-5, t1 - t0)
                    col = c0 * (1.0 - f) + c1 * f
                    break
            grad_img[py, px] = np.clip(np.round(col), 0, 255).astype(np.uint8)
    Image.fromarray(grad_img, mode="RGB").save(os.path.join(out_dir, "Tex_Kloa_BackHalo_Grad.png"))

    # 6. Floating Plum-Purple Bat Wings (CID 13 mirrored -> Part_WingL / Part_WingR on TorsoPivot!):
    #    ENLARGE BOLDLY (1.42x XY, 2.35x Z + 6mm inflation) & REPOSITION cleanly BEHIND & OUTSIDE the flared veil (|X|=0.35, Y=0.635, Z=-0.325)!
    wing_l_base = [([xform_torso_pt(p) for p in pts], uvs) for pts, uvs in wing_l_raw]
    w_arr = np.array([p for pts, _ in wing_l_base for p in pts], dtype=np.float32)
    w_root_pts = w_arr[w_arr[:, 0] <= float(w_arr[:, 0].min()) + 0.04]
    w_root_orig = w_root_pts.mean(axis=0)
    w_root_target = np.array([0.345, 0.595, -0.315], dtype=np.float32)
    wing_l_bold = inflate_and_scale_uv_polys(
        wing_l_base, w_root_orig, (1.42, 1.44, 2.35), inflate_dist=0.0060, translate=tuple(w_root_target - w_root_orig)
    )
    ang_sweep = np.radians(24.0)
    ang_up = np.radians(12.0)
    ca, sa = float(np.cos(ang_sweep)), float(np.sin(ang_sweep))
    cu, su = float(np.cos(ang_up)), float(np.sin(ang_up))
    wing_l_swept = []
    for pts, uvs in wing_l_bold:
        npts = []
        for p in pts:
            r = p - w_root_target
            rx = r[0] * cu - r[1] * su
            ry = r[0] * su + r[1] * cu
            nx = rx * ca + r[2] * sa
            nz = -rx * sa + r[2] * ca
            npts.append(np.array([w_root_target[0] + nx, w_root_target[1] + ry, w_root_target[2] + nz], dtype=np.float32))
        wing_l_swept.append((npts, uvs))
    wing_r_swept = mirror_uv_polys_x(wing_l_swept)
    part_polys["WingL"].extend(wing_l_swept)
    part_polys["WingR"].extend(wing_r_swept)

    # 7. Heart-Tipped Demon Tail (CID 25 stem + CID 31 heart tip -> 2-segment Part_Tail_0 / Part_Tail_1 on TorsoPivot!):
    #    Thicken stem (+7.5mm), enlarge heart tip (1.42x + 5mm), sweep cleanly out & lifted clear of floor and veil hem!
    stem_x = [([xform_torso_pt(p) for p in pts], uvs) for pts, uvs in tail_stem_raw]
    heart_x = [([xform_torso_pt(p) for p in pts], uvs) for pts, uvs in tail_heart_raw]
    s_arr = np.array([p for pts, _ in stem_x for p in pts], dtype=np.float32)
    h_arr = np.array([p for pts, _ in heart_x for p in pts], dtype=np.float32)

    root_pts = s_arr[s_arr[:, 1] >= float(s_arr[:, 1].max()) - 0.045]
    tail_root_orig = root_pts.mean(axis=0)
    tail_root_target = np.array([0.025, 0.405, -0.095], dtype=np.float32)
    tail_delta = tail_root_target - tail_root_orig

    # Sweep tail wider (+X 1.32x) and lifted so the bold heart tip stands 100% outside the veil hem in Front/3/4/Back!
    stem_scaled = inflate_and_scale_uv_polys(
        stem_x, tail_root_orig, (1.32, 0.80, 1.25), inflate_dist=0.0075, translate=tuple(tail_delta)
    )
    h_ctr_orig = h_arr.mean(axis=0)
    h_ctr_moved = tail_root_target + (h_ctr_orig - tail_root_orig) * np.array([1.32, 0.80, 1.25], dtype=np.float32)
    heart_moved = [([tail_root_target + (p - tail_root_orig) * np.array([1.32, 0.80, 1.25], dtype=np.float32) for p in pts], uvs) for pts, uvs in heart_x]
    heart_bold = inflate_and_scale_uv_polys(heart_moved, h_ctr_moved, (1.42, 1.42, 1.48), inflate_dist=0.0050)

    tail_combined = stem_scaled + heart_bold

    # =========================================================================
    # COMPUTE ANATOMICAL PIVOTS & SLICE DYNAMIC CHAINS (VEIL + TAIL)
    # =========================================================================
    def poly_bounds_uv(plist):
        arr = np.array([p for pts, _ in plist for p in pts], dtype=np.float32)
        return arr.min(axis=0), arr.max(axis=0), arr.mean(axis=0), arr

    t_min, t_max, _, _ = poly_bounds_uv(part_polys["Torso"])
    ll_min, ll_max, ll_avg, _ = poly_bounds_uv(part_polys["LegL"])
    lr_min, lr_max, lr_avg, _ = poly_bounds_uv(part_polys["LegR"])
    halo_min, halo_max, halo_avg, _ = poly_bounds_uv(part_polys["Halo"])

    # Veil 2-segment centered chain (Part_Veil_0, Part_Veil_1) under HeadPivot!
    v_arr = np.array([p for pts, _ in veil_dynamic_pool for p in pts], dtype=np.float32)
    v_top_band = v_arr[v_arr[:, 1] >= veil_cut_y_world - 0.03]
    veil_root = np.array([0.0, veil_cut_y_world + 0.025, float(v_top_band[:, 2].mean()) if len(v_top_band) else -0.17], dtype=np.float32)
    v_y_mid = 0.50 * (veil_cut_y_world + float(v_arr[:, 1].min()))
    veil_segs, veil_pivs, veil_tips = slice_uv_polys_into_y_chain(veil_dynamic_pool, veil_root, [v_y_mid], overlap_depth=0.075)

    # Tail 2-segment chain (Part_Tail_0, Part_Tail_1) under TorsoPivot (cut along outward +X sweep)!
    t_arr = np.array([p for pts, _ in tail_combined for p in pts], dtype=np.float32)
    tail_x_mid = 0.52 * (float(tail_root_target[0]) + float(t_arr[:, 0].max()))
    n_x_pos = np.array([1.0, 0.0, 0.0], dtype=np.float32)
    n_x_neg = np.array([-1.0, 0.0, 0.0], dtype=np.float32)
    tail_seg0, tail_seg1 = [], []
    for pts, uvs in tail_combined:
        p0, u0 = clip_poly_uv_halfspace(pts, uvs, n_x_pos, tail_x_mid + 0.022, keep_le=True)
        if p0:
            tail_seg0.append((p0, u0))
        p1, u1 = clip_poly_uv_halfspace(pts, uvs, n_x_neg, -(tail_x_mid - 0.022), keep_le=True)
        if p1:
            tail_seg1.append((p1, u1))

    t1_arr = np.array([p for pts, _ in tail_seg1 for p in pts], dtype=np.float32)
    t1_near = t1_arr[t1_arr[:, 0] <= float(t1_arr[:, 0].min()) + 0.045]
    tail_piv1 = t1_near.mean(axis=0) if len(t1_near) else np.array([tail_x_mid, 0.28, -0.16], dtype=np.float32)
    t1_far = t1_arr[t1_arr[:, 0] >= float(t1_arr[:, 0].max()) - 0.05]
    tail_tip1 = (t1_far.mean(axis=0) if len(t1_far) else t1_arr.mean(axis=0)) - tail_piv1

    # Wing tips (outward from wing roots!)
    wl_arr = np.array([p for pts, _ in part_polys["WingL"] for p in pts], dtype=np.float32)
    wl_tip = wl_arr[wl_arr[:, 0] >= float(wl_arr[:, 0].max()) - 0.05].mean(axis=0) - w_root_target
    wr_root = np.array([-w_root_target[0], w_root_target[1], w_root_target[2]], dtype=np.float32)
    wr_tip = np.array([-wl_tip[0], wl_tip[1], wl_tip[2]], dtype=np.float32)

    pivots = {
        "Torso":     [0.0, float(t_min[1] + 0.04), 0.0],
        "Head":      [0.0, float(head_pivot_y), 0.0],
        "Hair":      [0.0, float(head_pivot_y), 0.0],
        "HeadAcc":   [0.0, float(head_pivot_y), 0.0],
        "Halo":      [0.0, float(halo_avg[1]), float(halo_avg[2])],
        "BackHalo":  [float(back_halo_ctr[0]), float(back_halo_ctr[1]), float(back_halo_ctr[2])],
        "FacePlate": [0.0, float(head_pivot_y), 0.0],
        "ArmL":      [float(armL_cut_ctr[0]), float(armL_cut_ctr[1] + 0.012), float(armL_cut_ctr[2])],
        "ArmR":      [float(armR_cut_ctr[0]), float(armR_cut_ctr[1] + 0.012), float(armR_cut_ctr[2])],
        "LegL":      [float(ll_avg[0]), float(ll_max[1] - 0.01), float(ll_avg[2] * 0.35)],
        "LegR":      [float(lr_avg[0]), float(lr_max[1] - 0.01), float(lr_avg[2] * 0.35)],
        "WingL":     [float(w_root_target[0]), float(w_root_target[1]), float(w_root_target[2])],
        "WingR":     [float(wr_root[0]), float(wr_root[1]), float(wr_root[2])],
        "Veil_0":    [float(veil_pivs[0][0]), float(veil_pivs[0][1]), float(veil_pivs[0][2])],
        "Veil_1":    [float(veil_pivs[1][0]), float(veil_pivs[1][1]), float(veil_pivs[1][2])],
        "Tail":      [float(tail_root_target[0]), float(tail_root_target[1]), float(tail_root_target[2])],
        "Tail_0":    [float(tail_root_target[0]), float(tail_root_target[1]), float(tail_root_target[2])],
        "Tail_1":    [float(tail_piv1[0]), float(tail_piv1[1]), float(tail_piv1[2])],
    }

    manifest = {
        "character": "Kloa",
        "height_meters": round(float(halo_max[1]), 4),
        "floating_halo": True,
        "pivots_obj_rh": {k: [round(x, 5) for x in v] for k, v in pivots.items()},
        "pivots_unity_lh": {k: [round(-v[0], 5), round(v[1], 5), round(v[2], 5)] for k, v in pivots.items()},
        "spring_tips_unity_lh": {
            "Veil_0": [round(float(-veil_tips[0][0]), 5), round(float(veil_tips[0][1]), 5), round(float(veil_tips[0][2]), 5)],
            "Veil_1": [round(float(-veil_tips[1][0]), 5), round(float(veil_tips[1][1]), 5), round(float(veil_tips[1][2]), 5)],
            "Tail_0": [round(float(-(tail_piv1[0] - tail_root_target[0])), 5), round(float(tail_piv1[1] - tail_root_target[1]), 5), round(float(tail_piv1[2] - tail_root_target[2]), 5)],
            "Tail_1": [round(float(-tail_tip1[0]), 5), round(float(tail_tip1[1]), 5), round(float(tail_tip1[2]), 5)],
            "WingL":  [round(float(-wl_tip[0]), 5), round(float(wl_tip[1]), 5), round(float(wl_tip[2]), 5)],
            "WingR":  [round(float(-wr_tip[0]), 5), round(float(wr_tip[1]), 5), round(float(wr_tip[2]), 5)],
        },
        "parts": {},
    }

    for part_name in ["Torso", "Hair", "HeadAcc", "Halo", "BackHalo", "ArmL", "ArmR", "LegL", "LegR", "WingL", "WingR"]:
        piv = np.array(pivots[part_name], dtype=np.float32)
        obj_file = os.path.join(out_dir, f"Part_{part_name}.obj")
        nv, npoly, ntri = write_uv_part_obj(obj_file, part_polys[part_name], piv)
        manifest["parts"][part_name] = {"file": f"Part_{part_name}.obj", "verts": nv, "polys": npoly, "tris": ntri}

    for seg_idx, seg_polys in enumerate(veil_segs):
        key = f"Veil_{seg_idx}"
        piv = np.array(pivots[key], dtype=np.float32)
        obj_file = os.path.join(out_dir, f"Part_{key}.obj")
        nv, npoly, ntri = write_uv_part_obj(obj_file, seg_polys, piv)
        manifest["parts"][key] = {"file": f"Part_{key}.obj", "verts": nv, "polys": npoly, "tris": ntri}

    for seg_idx, seg_polys in enumerate((tail_seg0, tail_seg1)):
        key = f"Tail_{seg_idx}"
        piv = np.array(pivots[key], dtype=np.float32)
        obj_file = os.path.join(out_dir, f"Part_{key}.obj")
        nv, npoly, ntri = write_uv_part_obj(obj_file, seg_polys, piv)
        manifest["parts"][key] = {"file": f"Part_{key}.obj", "verts": nv, "polys": npoly, "tris": ntri}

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

    print(f"PROCESSED_KLOA_SOP_V31_OK -> {out_dir}")
    print(f"Quantized Atlas PNG: {os.path.getsize(pal_path)} B | Total Height (incl. Halo): {manifest['height_meters']} m")
    print(f"Total parts: {len(manifest['parts'])}, Total tris: {sum(p['tris'] for p in manifest['parts'].values())}")
    for k, info in manifest["parts"].items():
        print(f"  {k:12s}: verts={info['verts']:4d}, tris={info['tris']:4d}, pivot_unity={manifest['pivots_unity_lh'][k]}")


if __name__ == "__main__":
    base = os.path.join(
        os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
        "UnityProject", "Assets", "_Project", "Art", "Models", "Characters", "Kloa"
    )
    parser = argparse.ArgumentParser()
    parser.add_argument("--obj", default=os.path.join(base, "RawBaseline", "Mesh_Kloa_RawTripo.obj"))
    parser.add_argument("--tex", default=os.path.join(base, "RawBaseline", "Tex_Kloa_RawTripo.jpg"))
    parser.add_argument("--out", default=base)
    args = parser.parse_args()
    process_kloa(args.obj, args.tex, args.out)
