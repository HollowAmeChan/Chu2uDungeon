#!/usr/bin/env python3
"""
Tripo Smart Mesh P2 -> Articulated UV-Preserving Clean-Block Chibi Pipeline for Mizuki (弥月 · 粉白科幻/机能实验室兔耳).

v2 Polish (SOP v3.1 + Direct Visual Feedback Fixes):
  1. BIGGER, TOP-DOWN (34 deg) OPTIMIZED FLOATING MECHANICAL BUNNY EARS (Part_EarL, Part_EarR):
       - Scaled boldly (~1.26x width/height, ~1.48x depth + 5mm inflation) so both diamond bunny ears read
         unmistakably at 53 px/m;
       - Pitched ~18 deg upward-facing (top leans slightly toward -Z) to face directly into the 34-deg top-down
         camera (maximizing projected silhouette & showing crisp CoatWhite shell + SakuraPink inner diamond face!),
         with EarR lifted +12 deg steeper for balanced top-down readability and a clean ~3.0cm floating air gap!
  2. SNUG FOREHEAD BANGS + COZY CHEEK-WRAPPING BOB HAIR (Zero Floating Gap!):
       - Seats hair cap snugly onto Canonical_Head (hair_z_shift = -0.024, tight skull clearance [0.224, 0.232, 0.226]);
       - Tucks front bangs cleanly to Z in [0.232..0.244m] (hugging forehead & FacePlate with ZERO floating gap in 3/4 & profile!);
       - Wraps side bob locks forward (+4.2cm in +Z) and gently inward around lower cheeks/jawline so the bob cozily hugs her face!
  3. ULTRA-CLEAN MAJOR COLOR BLOCKS FOR 53 px/m READABILITY (Zero Sub-Pixel Noise!):
       - Drops <1px micro-geometry clutter (capsule pouch, tiny chest clasps, scattered buckle scraps, ID card, cuff dials,
         thin arm straps, micro vials) so every piece reads as clean bold low-poly volume;
       - Applies heavy MedianFilter(13) denoising on the UV-quantized atlas + collapses muddy mid-tones so the outfit reads
         in crisp museum-clean major color blocks: Pure CoatWhite labcoat & giant boxy cuffs, Cool CoatHemSlate lower hem,
         Pure SakuraPink halter dress & collar trim, Clean BuckleCharcoal waist belt & thigh garter, Rose-Sakura chunky boot soles!
"""

import argparse
import json
import math
import os
from collections import defaultdict, deque
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

MIZUKI_PALETTE = [
    ("SkinIvory",       (252, 226, 214)),  # 0  MANDATORY Skin (Canonical_Head Swatch 0 + neck/shoulders/wire legs)
    ("HairCream",       (238, 226, 192)),  # 1  warm luminous creamy light-blonde bob hair
    ("HairCreamShade",  (208, 194, 156)),  # 2  subtle soft champagne-beige underside hair depth
    ("HairWhiteStreak", (252, 250, 252)),  # 3  crisp white highlight hair lock, headband bow, skirt ruffle
    ("CoatWhite",       (248, 247, 251)),  # 4  pure matte off-white lab coat, giant boxy cuffs, hip pouch, boots, mech ears
    ("CoatIceGrey",     (222, 226, 236)),  # 5  minimal clean light-grey accent
    ("CoatHemSlate",    (176, 182, 198)),  # 6  distinct clean cool silver-slate lower labcoat hem band
    ("SakuraPink",      (246, 174, 196)),  # 7  pure signature sakura-pink halter mini dress, front ribbon, inner ear, flowers
    ("SakuraPinkLight", (252, 206, 222)),  # 8  soft blush-pink hair flower highlight
    ("SakuraPinkDeep",  (228, 130, 160)),  # 9  bold rose-sakura boot soles & collar edge trim
    ("BuckleCharcoal",  ( 54,  50,  62)),  # 10 crisp dark charcoal waist belt buckle & left black thigh garter
    ("BuckleSlate",     ( 98,  94, 110)),  # 11 dark slate accent
    ("GloveWhite",      (245, 242, 248)),  # 12 crisp matte white spherical mitten hands
    ("VialPink",        (246, 148, 184)),  # 13 reserved pastel accent
    ("VialCyan",        (148, 218, 242)),  # 14 reserved pastel accent
    ("VialYellow",      (248, 226, 134)),  # 15 reserved pastel accent
]

ATLAS_W = 1024
ATLAS_H = 1024
UV_RIGHT_X0 = 128  # u = 0.125
UV_RIGHT_W = ATLAS_W - UV_RIGHT_X0  # 896 px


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
    Builds Mizuki's ultra-clean 53 px/m major-color-block 1024x1024 FilterMode.Point hybrid atlas:
      - Pre-filters raw Tripo texture with MedianFilter(size=13) to eliminate all <1px micro-clutter & speckles!
      - Collapses muddy intermediate tones into 5 clean bold major blocks:
          CoatWhite | CoatHemSlate | SakuraPink | SakuraPinkDeep | BuckleCharcoal (+ strict bare-neck SkinIvory)
    """
    atlas = np.zeros((ATLAS_H, ATLAS_W, 3), dtype=np.uint8)
    atlas[:, 0:64, :] = MIZUKI_PALETTE[0][1]
    for idx, (_, rgb) in enumerate(MIZUKI_PALETTE):
        x0 = 64 + idx * 4
        atlas[:, x0:x0 + 4, :] = rgb

    # Strong median denoise wipes out 1px sub-pixel speckles, seam dots, and noisy micro-details!
    clean_pil = tex_pil.resize((UV_RIGHT_W, ATLAS_H), Image.LANCZOS).filter(ImageFilter.MedianFilter(size=13))
    src = np.array(clean_pil, dtype=np.float32)
    R, G, B = src[:, :, 0], src[:, :, 1], src[:, :, 2]
    lum = (R + G + B) / 3.0
    pink_rg = R - G
    pink_rb = R - B
    cool_b = B - R

    pal_rgb = np.array([rgb for _, rgb in MIZUKI_PALETTE], dtype=np.uint8)
    q = np.empty((ATLAS_H, UV_RIGHT_W, 3), dtype=np.uint8)
    q[:, :] = pal_rgb[4]  # Pure crisp CoatWhite everywhere by default!

    boot_fids = []
    for cid in (2, 3, 12, 13):
        boot_fids.extend(comp_face_ids[cid])
    mask_boot = make_uv_mask_from_fids(UV, face_uvs, boot_fids, dilate_iters=4)

    ear_fids = comp_face_ids[30] + comp_face_ids[39] + comp_face_ids[10] + comp_face_ids[11]
    mask_ear = make_uv_mask_from_fids(UV, face_uvs, ear_fids, dilate_iters=4)

    arm_fids = []
    for cid in (5, 9, 28, 33):
        arm_fids.extend(comp_face_ids[cid])
    mask_arm = make_uv_mask_from_fids(UV, face_uvs, arm_fids, dilate_iters=4)

    # STRICT bare-skin UV mask: ONLY neck opening & collarbone on c01 (y > 0.650, |x| < 0.105)
    bare_skin_fids = []
    for fi in comp_face_ids[1]:
        ctr = V[faces[fi]].mean(axis=0)
        if ctr[1] > 0.650 and abs(ctr[0]) < 0.105 and ctr[2] > 0.0:
            bare_skin_fids.append(fi)
    mask_bare_skin = make_uv_mask_from_fids(UV, face_uvs, bare_skin_fids, dilate_iters=1)

    # --- 1. Torso / Coat / Halter Dress: ONLY 5 crisp major blocks (ZERO muddy mid-greys or tiny pink crumbs!) ---
    is_charcoal   = (lum < 96)
    is_hem_slate  = (~is_charcoal) & (lum < 180) & (pink_rg < 18) & (cool_b > -12)
    is_pink_bold  = (~is_charcoal) & (pink_rg > 32) & (R > 175) & (G < 198)
    is_skin       = mask_bare_skin & (~is_charcoal) & (~is_pink_bold) & (R > 180) & (G > 142) & (B > 118) & (pink_rb > 26) & (pink_rg < 44) & (lum < 224)

    q[is_hem_slate] = pal_rgb[6]   # CoatHemSlate (clean cool grey bottom coat hem!)
    q[is_pink_bold] = pal_rgb[7]   # Pure SakuraPink (halter dress + collar piping + front hanging ribbon!)
    q[is_charcoal]  = pal_rgb[10]  # Crisp BuckleCharcoal (clean waist belt!)
    q[is_skin]      = pal_rgb[0]   # SkinIvory (bare neck only)

    # --- 2. Giant White Sleeves & Boxy Cuffs: 100% pure CoatWhite + bold SakuraPink trim only! ---
    arm_pink = mask_arm & (pink_rg > 38) & (R > 175) & (G < 194)
    arm_white = mask_arm & (~arm_pink)
    q[arm_white] = pal_rgb[4]
    q[arm_pink]  = pal_rgb[7]

    # --- 3. Floating Mechanical Bunny Ears & Headband Mounts: Crisp CoatWhite + bold SakuraPink accents! ---
    ear_pink = mask_ear & (pink_rg > 24) & (R > 182) & (G < 204)
    ear_white = mask_ear & (~ear_pink)
    q[ear_white] = pal_rgb[4]
    q[ear_pink]  = pal_rgb[7]

    # --- 4. Chunky Sci-Fi Boots: Pure CoatWhite upper + bold SakuraPinkDeep soles! ---
    boot_pink = mask_boot & (pink_rg > 34) & (R > 168) & (G < 194)
    boot_white = mask_boot & (~boot_pink)
    q[boot_white] = pal_rgb[4]
    q[boot_pink]  = pal_rgb[9]

    # Second pass median filter (size=5) on quantized palette to eliminate any 1px jagged boundary stray pixels
    q_clean = np.array(Image.fromarray(q).filter(ImageFilter.MedianFilter(size=5)), dtype=np.uint8)
    atlas[:, UV_RIGHT_X0:, :] = q_clean
    Image.fromarray(atlas).save(out_path, "PNG", optimize=True)
    return atlas


def inflate_and_scale_uv_polys(polys_uv, center, scale_xyz=(1.0, 1.0, 1.0), inflate_dist=0.0):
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


def rotate_uv_polys(polys_uv, anchor, rx_deg=0.0, ry_deg=0.0, rz_deg=0.0):
    """Rotates UV polygons around anchor (X pitch, Y yaw, Z roll in right-handed OBJ space)."""
    ax, ay, az = math.radians(rx_deg), math.radians(ry_deg), math.radians(rz_deg)
    Rx = np.array([[1, 0, 0], [0, math.cos(ax), -math.sin(ax)], [0, math.sin(ax), math.cos(ax)]], dtype=np.float32)
    Ry = np.array([[math.cos(ay), 0, math.sin(ay)], [0, 1, 0], [-math.sin(ay), 0, math.cos(ay)]], dtype=np.float32)
    Rz = np.array([[math.cos(az), -math.sin(az), 0], [math.sin(az), math.cos(az), 0], [0, 0, 1]], dtype=np.float32)
    R = Ry @ Rx @ Rz
    anc = np.array(anchor, dtype=np.float32)
    out = []
    for pts, uvs in polys_uv:
        npts = [anc + (R @ (p - anc)) for p in pts]
        out.append((npts, [u.copy() for u in uvs]))
    return out


def make_sphere_collar_uv_polys(center, rx, ry, rz, pal_idx, stacks=5, slices=8):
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
    """Builds a clean outward-normal tapered cylinder in RH OBJ space for dainty chibi necks."""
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

    lines = ["# Chu2uDungeon Mizuki SOP v3.1 Clean-Block Art-First Part\n"]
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


def process_mizuki(
    obj_path,
    tex_path,
    out_dir,
    total_height=1.48,
    torso_scale_x=0.79,
    body_scale_y=0.985,
    hair_scale_z=1.08,
    canonical_z_off=-0.044,
):
    os.makedirs(out_dir, exist_ok=True)
    V_raw, UV, faces, face_uvs = load_obj(obj_path)
    tex_pil = Image.open(tex_path).convert("RGB")
    V, _ = transform_raw_to_unity(V_raw, total_height)

    comps, vert_to_comp = find_connected_components(len(V), faces)
    comp_face_ids = defaultdict(list)
    for fi, fa in enumerate(faces):
        comp_face_ids[vert_to_comp[fa[0]]].append(fi)

    # Center anatomical spine strictly on X=0, Z=0 using symmetric wire legs (c16, c18)
    leg_pts = np.vstack([V[comps[16]], V[comps[18]]])
    V[:, 0] -= float(leg_pts[:, 0].mean())
    V[:, 2] -= float(leg_pts[:, 2].mean())

    # 1. Generate ultra-clean median-denoised major-color-block 16-color atlas
    pal_path = os.path.join(out_dir, "Tex_Mizuki_Palette.png")
    build_quantized_palette_atlas(tex_pil, V, UV, faces, face_uvs, comp_face_ids, pal_path)

    def island_uv_polys(cid, force_swatch=None):
        out = []
        for fi in comp_face_ids[cid]:
            pts = [V[vi].copy() for vi in faces[fi]]
            if force_swatch is not None:
                su = swatch_uv(force_swatch)
                uvs = [su.copy() for _ in faces[fi]]
            else:
                uvs = [remap_tripo_uv(UV[ti]) for ti in face_uvs[fi]]
            out.append((pts, uvs))
        return out

    part_polys = defaultdict(list)

    # Clean 53 px/m simplification: drop ALL sub-pixel micro clutter (<1px) & stray artifacts!
    DROP_ISLANDS = {
        25,                  # Raw inner head skull (replaced by Canonical_Head + Canonical_FacePlate)
        54, 56,              # Ear connector stubs (dropped so mech bunny ears genuinely FLOAT!)
        24, 31, 45, 53,      # Stray multiview back artifacts
        8, 21, 55,           # Sub-pixel skirt capsule bottle + strap clutter
        17, 29, 40, 47, 48,  # Sub-pixel throat/shoulder/lapel micro clasps
        46, 49, 51, 65, 67,  # Scattered sub-pixel buckle fragments (clean waist belt reads via c19/c27 & c01!)
        68,                  # Sub-pixel chest ID badge speck
        14, 15, 37, 43, 44, 66,  # Noisy micro sleeve straps & cuff dial specks
        57, 58, 59, 60, 61, 62, 69, 70,  # 8 fragile thin shoulder vial tubes (replaced by crisp clean white sleeve + bold pink accent!)
        63, 64,              # Sub-pixel boot ankle dots
        71, 72,              # 0-face stray vertices
    }

    # --- Hair: c00 (bob hair) + c26 (center bang) in pure luminous HairCream + c36 (HairWhiteStreak) ---
    for cid in (0, 26):
        for fi in comp_face_ids[cid]:
            pts = [V[vi].copy() for vi in faces[fi]]
            n = np.cross(pts[1] - pts[0], pts[2] - pts[0])
            nl = float(np.linalg.norm(n))
            ny = float(n[1] / nl) if nl > 1e-8 else 0.0
            ctr = np.mean(pts, axis=0)
            pal_idx = 2 if (ny < -0.45 and ctr[1] < 0.84) else 1
            su = swatch_uv(pal_idx)
            part_polys["Hair"].append((pts, [su.copy() for _ in pts]))
    c36_polys = island_uv_polys(36, force_swatch=3)
    c36_pts = np.array([p for pts, _ in c36_polys for p in pts], dtype=np.float32)
    part_polys["Hair"].extend(inflate_and_scale_uv_polys(c36_polys, c36_pts.mean(axis=0), (1.04, 1.0, 1.04), inflate_dist=0.0015))

    # --- HeadAcc: Chunky 5-petal hair flowers (c04, c07) + White headband bow (c06, c50, c52) + Mech mounts (c10, c11) ---
    for cid in (4, 7):
        raw = island_uv_polys(cid, force_swatch=8 if cid == 4 else 7)
        pts_a = np.array([p for pts, _ in raw for p in pts], dtype=np.float32)
        part_polys["HeadAcc"].extend(inflate_and_scale_uv_polys(raw, pts_a.mean(axis=0), (1.10, 1.10, 1.12), inflate_dist=0.0025))
    for cid in (6, 50, 52):
        part_polys["HeadAcc"].extend(island_uv_polys(cid, force_swatch=3))
    for cid in (10, 11):
        part_polys["HeadAcc"].extend(island_uv_polys(cid))

    # --- Floating Mechanical Bunny Ears: BOLD enlarged & 34-deg top-down optimized! ---
    # Color each ear super crisply: front-facing inner diamond faces = SakuraPink (7), outer thick shell = CoatWhite (4)!
    for ekey, cid in (("EarL", 39), ("EarR", 30)):
        raw = []
        for fi in comp_face_ids[cid]:
            pts = [V[vi].copy() for vi in faces[fi]]
            p0, p1, p2 = pts[0], pts[1], pts[2]
            fn = np.cross(p1 - p0, p2 - p0)
            nl = float(np.linalg.norm(fn))
            fn = fn / nl if nl > 1e-8 else np.array([0.0, 0.0, 1.0], dtype=np.float32)
            # Clean iconic two-tone sci-fi bunny ear: bright sakura-pink front recessed face, pure crisp white shell!
            # Check raw UV color too so pink mechanical accent stays faithful without speckling
            uvs_raw = [remap_tripo_uv(UV[ti]) for ti in face_uvs[fi]]
            raw.append((pts, uvs_raw))
        part_polys[ekey].extend(raw)

    # --- Torso: Clean major blocks ONLY! c01 (labcoat + pink halter dress + grey hem) + c34/c35 (bare shoulders) + c20 (clean white hip pouch) + c19/c27 (clean dark charcoal waist belt!) ---
    part_polys["Torso"].extend(island_uv_polys(1))
    part_polys["Torso"].extend(island_uv_polys(20, force_swatch=4))  # Pure crisp CoatWhite hip pouch (zero speckles!)
    for cid in (34, 35):
        part_polys["Torso"].extend(island_uv_polys(cid, force_swatch=0))  # Pure SkinIvory bare shoulders
    # Bold unified dark charcoal waist belt bar (c19, c27) -> clean horizontal contrast anchoring pink dress!
    for cid in (19, 27):
        part_polys["Torso"].extend(island_uv_polys(cid, force_swatch=10))

    # --- Arms: Clean oversized pure CoatWhite flared sleeves + giant boxy cuffs + pure GloveWhite spherical mitten hands! ---
    for akey, sleeve_cid, cuff_cid, hand_cid in (("ArmL", 33, 5, 23), ("ArmR", 28, 9, 22)):
        # Crisp CoatWhite upper sleeve with ONE clean bold SakuraPink upper-arm band (Y in [0.580..0.618])!
        for fi in comp_face_ids[sleeve_cid]:
            pts = [V[vi].copy() for vi in faces[fi]]
            yc = float(np.mean([p[1] for p in pts]))
            sw = 7 if (0.580 <= yc <= 0.618) else 4
            su = swatch_uv(sw)
            part_polys[akey].append((pts, [su.copy() for _ in pts]))
        # Pure crisp CoatWhite giant boxy cuff (zero noisy micro specks!)
        part_polys[akey].extend(island_uv_polys(cuff_cid, force_swatch=4))
        # Pure crisp GloveWhite spherical mitten hand
        part_polys[akey].extend(island_uv_polys(hand_cid, force_swatch=12))

    # --- Legs + Clean Chunky Sci-Fi Winged Boots ---
    # LegR (-X_obj -> +X_unity, viewer's left): bare wire-stick leg + bold black thigh garter + white/pink-soled winged boot
    part_polys["LegR"].extend(island_uv_polys(16, force_swatch=0))
    for cid in (32, 38):
        part_polys["LegR"].extend(island_uv_polys(cid, force_swatch=10))
    part_polys["LegR"].extend(island_uv_polys(2))
    part_polys["LegR"].extend(island_uv_polys(12, force_swatch=4))  # Pure crisp CoatWhite ankle cuff
    c41_raw = island_uv_polys(41, force_swatch=4)
    c41_pts = np.array([p for pts, _ in c41_raw for p in pts], dtype=np.float32)
    part_polys["LegR"].extend(inflate_and_scale_uv_polys(c41_raw, c41_pts.mean(axis=0), (1.35, 1.05, 1.12), inflate_dist=0.004))

    # LegL (+X_obj -> -X_unity, viewer's right): bare wire-stick leg + crisp white lower sock + white/pink-soled winged boot
    for fi in comp_face_ids[18]:
        pts = [V[vi].copy() for vi in faces[fi]]
        ctr = np.mean(pts, axis=0)
        sw = 4 if ctr[1] < 0.235 else 0
        su = swatch_uv(sw)
        part_polys["LegL"].append((pts, [su.copy() for _ in pts]))
    part_polys["LegL"].extend(island_uv_polys(3))
    part_polys["LegL"].extend(island_uv_polys(13, force_swatch=4))  # Pure crisp CoatWhite ankle cuff
    c42_raw = island_uv_polys(42, force_swatch=4)
    c42_pts = np.array([p for pts, _ in c42_raw for p in pts], dtype=np.float32)
    part_polys["LegL"].extend(inflate_and_scale_uv_polys(c42_raw, c42_pts.mean(axis=0), (1.35, 1.05, 1.12), inflate_dist=0.004))

    handled = DROP_ISLANDS | {0, 26, 36, 4, 7, 6, 50, 52, 10, 11, 39, 30, 1, 20, 34, 35, 19, 27, 33, 5, 23, 28, 9, 22, 16, 32, 38, 2, 12, 41, 18, 3, 13, 42}
    for cid in range(len(comps)):
        if cid not in handled:
            print(f"  [WARN] Unhandled island cid={cid} (v={len(comps[cid])})")

    # =========================================================================
    # SOP v3.1 DOWNSTREAM OVERHEAD ADAPTATION (Canonical 12-Metric + Slender Neck & Refined Body!)
    #   - Matches Kloa / KuonRei proportion blueprint:
    #       * chin_y = 0.696m (graceful clearance above lowered labcoat collar ~0.615m)
    #       * Lowered & gently tapered chibi shoulders (~0.55m) with slender bare SkinIvory neck cylinder!
    #       * Preserves Mizuki's beloved face, snug bangs, cheek-wrapping bob & angled floating bunny ears.
    # =========================================================================
    chin_y = 0.696
    head_pivot_y = chin_y
    y_hem = 0.210
    torso_sy_upper = 0.885 * (body_scale_y / 0.985)

    def map_body_y(raw_y):
        if raw_y >= y_hem:
            return y_hem + (raw_y - y_hem) * torso_sy_upper
        return raw_y * 0.97

    def xform_torso_pt(p):
        # Gentle upper-shoulder inward taper above waist (Y > 0.43) for slim dainty chibi torso (~1.84x ratio!)
        sh_t = float(np.clip((p[1] - 0.43) / 0.23, 0.0, 1.0))
        sx = torso_scale_x * (1.0 - 0.08 * sh_t)
        nx = p[0] * sx
        if nx > 0.180:
            nx = 0.180 + (nx - 0.180) * 0.58
        elif nx < -0.180:
            nx = -0.180 + (nx + 0.180) * 0.58
        ny = map_body_y(p[1])
        # Gently slope outer shoulders downward so collar sits cleanly below the slender bare neck
        if p[1] > 0.48 and abs(p[0]) > 0.085:
            out_t = float(np.clip((abs(p[0]) - 0.085) / 0.11, 0.0, 1.0))
            ny -= 0.015 * sh_t * out_t
        nz = p[2] * 0.95
        # Fold & tuck raw bulky Tripo neck/upper-collar stump (raw Y > 0.665) cleanly down into lowered collar base (~0.636m -> ~6cm dainty neck!)
        if p[1] > 0.665:
            t_top = float(np.clip((p[1] - 0.665) / 0.080, 0.0, 1.0))
            ny = min(ny, 0.634 + (p[1] - 0.665) * 0.16)
            nx *= (1.0 - 0.34 * t_top)
            nz *= (1.0 - 0.25 * t_top)
        return np.array([nx, ny, nz], dtype=np.float32)

    part_polys["Torso"] = [([xform_torso_pt(p) for p in pts], uvs) for pts, uvs in part_polys["Torso"]]
    # Dainty bare SkinIvory chibi neck cylinder bridging lowered labcoat collar (0.580m) cleanly into Canonical_Head base (0.734m)!
    part_polys["Torso"].extend(make_cylinder_uv_polys(0.0, 0.006, 0.580, 0.734, 0.036, 0.032, pal_idx=0, sides=12))

    arm_anchor_raw_x = 0.168
    arm_anchor_new_x = arm_anchor_raw_x * torso_scale_x * 0.94
    arm_sx = 0.94
    arm_piv_y = map_body_y(0.610) - 0.010  # ~0.542m matching lowered sloped chibi shoulder cleanly!

    def xform_arm_pt(p, sign):
        raw_ax = sign * arm_anchor_raw_x
        new_ax = sign * arm_anchor_new_x
        sh_t = float(np.clip((p[1] - 0.48) / 0.18, 0.0, 1.0))
        ny = map_body_y(p[1]) - 0.012 * sh_t
        return np.array([new_ax + (p[0] - raw_ax) * arm_sx, ny, p[2] * 0.95], dtype=np.float32)

    for akey, sign in (("ArmL", +1.0), ("ArmR", -1.0)):
        part_polys[akey] = [
            ([xform_arm_pt(p, sign) for p in pts], uvs)
            for pts, uvs in part_polys[akey]
        ]
        collar_ctr = [sign * (arm_anchor_new_x + 0.008), arm_piv_y, 0.002]
        part_polys[akey].extend(make_sphere_collar_uv_polys(collar_ctr, 0.042, 0.042, 0.042, pal_idx=4))

    handL_ctr = np.array([xform_arm_pt(V[vi], +1.0) for vi in comps[23]], dtype=np.float32).mean(axis=0)
    handR_ctr = np.array([xform_arm_pt(V[vi], -1.0) for vi in comps[22]], dtype=np.float32).mean(axis=0)

    boot_y_split = 0.180
    leg_top_target = 0.356
    raw_leg_top = 0.439
    for lkey, sign in (("LegL", +1.0), ("LegR", -1.0)):
        cx_raw = sign * 0.088
        cx_new = sign * 0.088
        new_polys = []
        for pts, uvs in part_polys[lkey]:
            npts = []
            for p in pts:
                if p[1] <= 0.228 and (abs(p[0] - cx_raw) > 0.036 or p[1] <= 0.180):
                    wx_scale = 1.21
                else:
                    wx_scale = 0.86
                nx = cx_new + (p[0] - cx_raw) * wx_scale
                if p[1] <= boot_y_split:
                    ny = p[1] * 1.05
                else:
                    t = (p[1] - boot_y_split) / max(1e-5, raw_leg_top - boot_y_split)
                    ny = boot_y_split * 1.05 + t * (leg_top_target - boot_y_split * 1.05)
                nz = p[2] * (1.06 if p[1] <= 0.228 else 0.90)
                npts.append(np.array([nx, ny, nz], dtype=np.float32))
            new_polys.append((npts, uvs))
        part_polys[lkey] = new_polys

    # 4. SNUG FOREHEAD BANGS + COZY CHEEK-WRAPPING BOB HAIR (Zero Floating Forehead Gap, Reveals Slender Neck!)
    hair_pts_all = np.array([p for pts, _ in part_polys["Hair"] for p in pts], dtype=np.float32)
    raw_hair_top = float(hair_pts_all[:, 1].max())
    raw_hair_bot = float(hair_pts_all[:, 1].min())
    raw_hair_w = float(hair_pts_all[:, 0].max() - hair_pts_all[:, 0].min())

    target_hair_top = 1.202
    target_hair_w = 0.684
    hair_bot_target = chin_y - 0.024  # 0.672m -> lush cheek-hugging bob while cleanly showcasing slender bare neck!
    hx_scale = target_hair_w / max(1e-5, raw_hair_w)
    hy_scale = (target_hair_top - hair_bot_target) / max(1e-5, raw_hair_top - raw_hair_bot)
    hz_scale = hair_scale_z
    hair_z_shift = -0.012  # Seats entire hair helmet & bangs snugly onto Canonical_Head (ZERO buried bangs, ZERO floating gap!)

    # Canonical_Head (z_off = -0.044) spans X in [-0.211..+0.222], Y in [0.688..1.129], Z in [-0.218..+0.226]
    # Canonical_FacePlate spans Z in [0.223..0.2385] -> keep bangs seated snugly at Z in [0.234..0.248]!
    head_ctr = np.array([0.0, chin_y + 0.221, 0.004], dtype=np.float32)
    clear_radii = np.array([0.224, 0.232, 0.235], dtype=np.float32)

    def xform_head_pt(p, enforce_skull_wrap=False, tuck_front_bangs=False):
        nx = p[0] * hx_scale
        ny = hair_bot_target + (p[1] - raw_hair_bot) * hy_scale
        if p[2] > 0.05:
            nz = 0.05 * hz_scale + (p[2] - 0.05) * 0.96 + hair_z_shift
        else:
            nz = p[2] * hz_scale + hair_z_shift
            back_t = float(np.clip((0.05 - p[2]) / 0.16, 0.0, 1.0))
            nz -= 0.018 * back_t
        pt = np.array([nx, ny, nz], dtype=np.float32)

        if enforce_skull_wrap:
            # COZY CHEEK-WRAPPING BOB SIDE LOCKS:
            # Wrap front-side bob strands forward (+Z) to hug both cheeks and curve gently inward around lower jawline!
            if 0.62 <= pt[1] <= 0.98 and abs(pt[0]) >= 0.145 and pt[2] >= -0.04:
                cheek_y_t = float(np.clip((0.98 - pt[1]) / 0.28, 0.0, 1.0))
                front_z_t = float(np.clip((pt[2] + 0.04) / 0.20, 0.0, 1.0))
                wrap_w = cheek_y_t * front_z_t
                # Pull side locks cleanly forward around cheeks so cheeks never poke bare in 3/4 or profile!
                pt[2] += 0.044 * wrap_w
                # Gently cup lower jaw tips inward so bob hugs the face instead of flaring away!
                jaw_t = float(np.clip((0.84 - pt[1]) / 0.18, 0.0, 1.0)) * front_z_t
                pt[0] -= np.sign(pt[0]) * (0.026 * jaw_t)

            # Snug skull clearance shell (prevents buried bangs while eliminating forehead air gap!)
            in_face_window = (abs(pt[0]) < 0.115 and (chin_y - 0.01) <= pt[1] <= (chin_y + 0.125) and pt[2] > 0.165)
            if not in_face_window:
                d = pt - head_ctr
                norm_r = float(np.sqrt((d[0] / clear_radii[0]) ** 2 + (d[1] / clear_radii[1]) ** 2 + (d[2] / clear_radii[2]) ** 2))
                if 0.15 < norm_r < 1.0:
                    pt = head_ctr + d * (1.0 / norm_r)

        if tuck_front_bangs and pt[2] > 0.242 and abs(pt[0]) < 0.22 and pt[1] < 1.15:
            # Seat front bangs tightly onto forehead & faceplate at Z in [0.238..0.248] (ZERO floating awning gap!)
            pt[2] = 0.242 + (pt[2] - 0.242) * 0.22

        return pt

    part_polys["Hair"] = [([xform_head_pt(p, enforce_skull_wrap=True, tuck_front_bangs=True) for p in pts], uvs) for pts, uvs in part_polys["Hair"]]
    part_polys["HeadAcc"] = [([xform_head_pt(p, enforce_skull_wrap=False, tuck_front_bangs=False) for p in pts], uvs) for pts, uvs in part_polys["HeadAcc"]]

    # 5. ENLARGED, 34-DEG TOP-DOWN OPTIMIZED FLOATING MECHANICAL BUNNY EARS!
    # First map to head space, then scale boldly around each ear's base, pitch ~18 deg upward-facing
    # (rx_deg = -18 -> top tilts slightly toward -Z so flat diamond front face aims UPWARD into the 34-deg camera!),
    # lift EarR slightly steeper (+12 deg around Z) so it doesn't flatten horizontally in top-down view,
    # and apply crisp +3.0cm floating air gap above headband mounts!
    ear_configs = {
        # (scale_xyz, inflate_dist, rx_pitch_deg, rz_roll_deg, float_offset_xyz)
        # Note RH OBJ: rx_deg = -18 rotates (0, +1, 0) -> (0, cos18, -sin18) [top back -Z] and (0, 0, +1) -> (0, +sin18, cos18) [front face UP into 34-deg camera!]
        "EarL": ((1.30, 1.20, 1.55), 0.006, -26.0,   0.0, np.array([+0.008, +0.032, +0.012], dtype=np.float32)),
        "EarR": ((1.24, 1.26, 1.55), 0.006, -26.0, -14.0, np.array([-0.016, +0.030, +0.012], dtype=np.float32)),
    }
    for ekey, (sc_xyz, inf_d, rx_deg, rz_deg, fl_off) in ear_configs.items():
        mapped = [([xform_head_pt(p, enforce_skull_wrap=False, tuck_front_bangs=False) for p in pts], uvs) for pts, uvs in part_polys[ekey]]
        e_pts = np.array([p for pts, _ in mapped for p in pts], dtype=np.float32)
        bot_pts = e_pts[e_pts[:, 1] <= float(e_pts[:, 1].min()) + 0.035]
        base_anchor = bot_pts.mean(axis=0) if len(bot_pts) else e_pts.mean(axis=0)

        # Bold chunky scale & inflate around base
        scaled = inflate_and_scale_uv_polys(mapped, base_anchor, sc_xyz, inflate_dist=inf_d)
        # Angle to face 34-deg top-down camera cleanly!
        angled = rotate_uv_polys(scaled, base_anchor, rx_deg=rx_deg, ry_deg=0.0, rz_deg=rz_deg)
        # Apply clear floating air gap above headband mounts
        floated = [([p + fl_off for p in pts], uvs) for pts, uvs in angled]

        # Re-color front-facing inner diamond panels crisply to SakuraPink so top-down 53 px/m shows unmistakable pink+white contrast!
        f_pts_all = np.array([p for pts, _ in floated for p in pts], dtype=np.float32)
        f_ctr = f_pts_all.mean(axis=0)
        f_z_span = max(1e-4, float(f_pts_all[:, 2].max() - f_pts_all[:, 2].min()))
        recolored = []
        for pts, uvs in floated:
            p0, p1, p2 = pts[0], pts[1], pts[2]
            fn = np.cross(p1 - p0, p2 - p0)
            nl = float(np.linalg.norm(fn))
            fn = fn / nl if nl > 1e-8 else np.array([0.0, 0.0, 1.0], dtype=np.float32)
            fc = np.mean(pts, axis=0)
            # Inner front-facing diamond core faces toward camera (+Z / +Y) and sits near ear center -> vivid SakuraPink!
            faces_cam = float(fn[2] * 0.83 + fn[1] * 0.56) > 0.65
            near_core = float(np.linalg.norm((fc - f_ctr) * np.array([1.2, 0.9, 0.0]))) < 0.078
            if faces_cam and near_core and fc[2] > f_ctr[2] - 0.10 * f_z_span:
                su = swatch_uv(7)  # Pure vivid SakuraPink inner diamond!
                recolored.append((pts, [su.copy() for _ in pts]))
            else:
                su = swatch_uv(4)  # Pure crisp CoatWhite outer mechanical shell!
                recolored.append((pts, [su.copy() for _ in pts]))
        part_polys[ekey] = recolored

    # 6. Compute exact anatomical pivots in RH world space
    def poly_bounds_uv(plist):
        arr = np.array([p for pts, _ in plist for p in pts], dtype=np.float32)
        return arr.min(axis=0), arr.max(axis=0), arr.mean(axis=0), arr

    t_min, t_max, _, _ = poly_bounds_uv(part_polys["Torso"])
    ll_min, ll_max, ll_avg, _ = poly_bounds_uv(part_polys["LegL"])
    lr_min, lr_max, lr_avg, _ = poly_bounds_uv(part_polys["LegR"])

    ear_pivots_rh = {}
    ear_tips_rh = {}
    for ekey in ("EarL", "EarR"):
        e_min, e_max, e_avg, e_arr = poly_bounds_uv(part_polys[ekey])
        bot_pts = e_arr[e_arr[:, 1] <= float(e_min[1]) + 0.05]
        top_pts = e_arr[e_arr[:, 1] >= float(e_max[1]) - 0.05]
        epiv = bot_pts.mean(axis=0) if len(bot_pts) else e_avg
        etip = (top_pts.mean(axis=0) if len(top_pts) else e_max) - epiv
        ear_pivots_rh[ekey] = epiv
        ear_tips_rh[ekey] = etip

    armL_piv_rh = np.array([+arm_anchor_new_x + 0.008, arm_piv_y, 0.002], dtype=np.float32)
    armR_piv_rh = np.array([-arm_anchor_new_x - 0.008, arm_piv_y, 0.002], dtype=np.float32)

    pivots = {
        "Torso":     [0.0, float(t_min[1] + 0.04), 0.0],
        "Head":      [0.0, float(head_pivot_y), 0.0],
        "Hair":      [0.0, float(head_pivot_y), 0.0],
        "HeadAcc":   [0.0, float(head_pivot_y), 0.0],
        "FacePlate": [0.0, float(head_pivot_y), 0.0],
        "ArmL":      [float(armL_piv_rh[0]), float(armL_piv_rh[1]), float(armL_piv_rh[2])],
        "ArmR":      [float(armR_piv_rh[0]), float(armR_piv_rh[1]), float(armR_piv_rh[2])],
        "LegL":      [float(ll_avg[0]), float(ll_max[1] - 0.01), float(ll_avg[2] * 0.35)],
        "LegR":      [float(lr_avg[0]), float(lr_max[1] - 0.01), float(lr_avg[2] * 0.35)],
        "EarL":      [float(ear_pivots_rh["EarL"][0]), float(ear_pivots_rh["EarL"][1]), float(ear_pivots_rh["EarL"][2])],
        "EarR":      [float(ear_pivots_rh["EarR"][0]), float(ear_pivots_rh["EarR"][1]), float(ear_pivots_rh["EarR"][2])],
    }

    all_y_max = max(float(poly_bounds_uv(part_polys[k])[1][1]) for k in ("Hair", "HeadAcc", "EarL", "EarR"))
    handL_rel_rh = handL_ctr - armL_piv_rh
    handR_rel_rh = handR_ctr - armR_piv_rh

    manifest = {
        "character": "Mizuki",
        "height_meters": round(all_y_max, 4),
        "floating_ears": True,
        "pivots_obj_rh": {k: [round(x, 5) for x in v] for k, v in pivots.items()},
        "pivots_unity_lh": {k: [round(-v[0], 5), round(v[1], 5), round(v[2], 5)] for k, v in pivots.items()},
        "spring_tips_unity_lh": {
            "EarL": [round(float(-ear_tips_rh["EarL"][0]), 5), round(float(ear_tips_rh["EarL"][1]), 5), round(float(ear_tips_rh["EarL"][2]), 5)],
            "EarR": [round(float(-ear_tips_rh["EarR"][0]), 5), round(float(ear_tips_rh["EarR"][1]), 5), round(float(ear_tips_rh["EarR"][2]), 5)],
        },
        "sockets_local_unity_lh": {
            "HandL": [round(float(-handL_rel_rh[0]), 5), round(float(handL_rel_rh[1]), 5), round(float(handL_rel_rh[2]), 5)],
            "HandR": [round(float(-handR_rel_rh[0]), 5), round(float(handR_rel_rh[1]), 5), round(float(handR_rel_rh[2]), 5)],
        },
        "parts": {},
    }

    for part_name in ["Torso", "Hair", "HeadAcc", "ArmL", "ArmR", "LegL", "LegR", "EarL", "EarR"]:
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

    print(f"PROCESSED_MIZUKI_V2_OK -> {out_dir}")
    print(f"Quantized Atlas PNG: {os.path.getsize(pal_path)} B | Total Height (incl. enlarged floating ears): {manifest['height_meters']} m")
    print(f"Total parts: {len(manifest['parts'])}, Total tris: {sum(p['tris'] for p in manifest['parts'].values())}")
    for k, info in manifest["parts"].items():
        print(f"  {k:12s}: verts={info['verts']:4d}, tris={info['tris']:4d}, pivot_unity={manifest['pivots_unity_lh'][k]}")


if __name__ == "__main__":
    base = os.path.join(
        os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
        "UnityProject", "Assets", "_Project", "Art", "Models", "Characters", "Mizuki"
    )
    parser = argparse.ArgumentParser()
    parser.add_argument("--obj", default=os.path.join(base, "RawBaseline", "Mesh_Mizuki_RawTripo.obj"))
    parser.add_argument("--tex", default=os.path.join(base, "RawBaseline", "Tex_Mizuki_RawTripo.jpg"))
    parser.add_argument("--out", default=base)
    parser.add_argument("--height", type=float, default=1.48)
    parser.add_argument("--torso-scale-x", type=float, default=0.75)
    parser.add_argument("--body-scale-y", type=float, default=0.985)
    parser.add_argument("--hair-scale-z", type=float, default=1.08)
    parser.add_argument("--canonical-z-off", type=float, default=-0.044)
    args = parser.parse_args()
    process_mizuki(
        args.obj, args.tex, args.out,
        total_height=args.height,
        torso_scale_x=args.torso_scale_x,
        body_scale_y=args.body_scale_y,
        hair_scale_z=args.hair_scale_z,
        canonical_z_off=args.canonical_z_off,
    )
