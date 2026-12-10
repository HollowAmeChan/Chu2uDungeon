#!/usr/bin/env python3
"""
BuxianghuolaSwimsuit (不响嚯啦·夏日泳装 · SP Hidden Variant) SOP v3.1 Articulated Pipeline:
- UV-Preserving 1024x1024 16-color quantized toon atlas (Swatch 0 = SkinIvory on left strip;
  per-part restricted-palette quantization on right 896x1024 -> razor-sharp white ruffled sundress,
  warm-peach midriff + crimson diagonal cords, 4-petal white waist flower, sakura & green mizuhiki,
  criss-cross right-ankle ribbon, and chunky dark-brown floral platform geta sandals, ZERO skin bleed!)
- Full SOP v3.1 head/hair/spring-bone protocol:
  - Shared _Shared/Canonical_Head.obj + Canonical_FacePlate.obj (D/W=1.024 plump round skull!)
  - Snug front bangs (Z in [+0.224..+0.254m] -> ZERO visor overhang & ZERO cast shadow on face!)
  - 5 PixelSpringBone parts out of the box:
    * Part_EarL / Part_EarR (upright bunny ears pivoted inside gold ear bells)
    * Part_ShideL / Part_ShideR (thickened symmetrical 3D stepped white paper shide pivoted inside gold bells)
    * Part_Tail_0 / Part_Tail_1 (full flowing back-hair curtain below occiput, 10cm deep tuck, X=0 pivots)
- Reuses Buxianghuola's 24 ruby matte face expressions & Override_Buxianghuola.asset!
"""

import argparse
import json
import os
import sys
from collections import defaultdict
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import mesh_slicer_common as msc
from process_buxianghuola_chibi import (
    load_obj,
    transform_raw_to_unity,
    find_connected_components,
    sample_face_rgb,
    swatch_uv,
    remap_tripo_uv,
    clip_uv_mesh_by_plane_with_caps,
    extrude_single_sided_uv_polys,
    mirror_uv_polys_x,
    inflate_and_scale_uv_polys,
    write_uv_part_obj,
)

ATLAS_SZ = 1024
LEFT_STRIP_W = 128
SWATCH_COLS = 16


def rasterize_uv_mask(fids, UV, face_uvs, w, h, dilate_px=3):
    m = Image.new("L", (w, h), 0)
    drw = ImageDraw.Draw(m)
    for fi in fids:
        fuv = face_uvs[fi]
        pts = [(float(UV[ti][0]) * (w - 1), (1.0 - float(UV[ti][1])) * (h - 1)) for ti in fuv]
        if len(pts) >= 3:
            drw.polygon(pts, fill=255)
    if dilate_px > 0:
        m = m.filter(ImageFilter.MaxFilter(size=dilate_px * 2 + 1))
    return np.array(m, dtype=np.uint8) > 127

# 16-Color Flat Toon Palette matched 1:1 to original Buxianghuola (Swatch 0 = SkinIvory for Canonical_Head!)
SWIM_PALETTE = [
    ("SkinIvory",     (252, 224, 206)),  # 0  - Face / Neck / Midriff / Bare Arms & Legs (1:1 original Buxianghuola)
    ("HairMint",      (194, 222, 150)),  # 1  - Signature tender yellow-green hair (1:1 original)
    ("HairMintShade", (156, 190, 112)),  # 2  - Hair shadow green (1:1 original)
    ("EarCream",      (248, 236, 222)),  # 3  - Outer bunny ears (1:1 original)
    ("EarPink",       (246, 194, 198)),  # 4  - Inner bunny ears (1:1 original)
    ("ShideWhite",    (250, 248, 246)),  # 5  - Crisp white ruffled dress / shide / waist flower / wrist cuff
    ("CreamShade",    (226, 214, 204)),  # 6  - Soft cool-cream ruffle crease shade
    ("MikoRed",       (196,  36,  52)),  # 7  - Vivid shrine-maiden crimson: diagonal cords, bows, tassels, hem stripes
    ("MikoRedDark",   (138,  24,  38)),  # 8  - Deep crimson accent shade
    ("BellGold",      (224, 184,  96)),  # 9  - Gold ear bells, bunny charm & waist flower center
    ("GoldShade",     (178, 134,  62)),  # 10 - Deep gold shade
    ("BootBrown",     ( 96,  58,  44)),  # 11 - Dark-brown geta sandals, back bow, choker, ankle ribbon
    ("BootSoleDark",  ( 56,  36,  30)),  # 12 - Deep espresso sole & shadow
    ("SakuraPink",    (248, 198, 208)),  # 13 - Soft sakura blossom petals on right ear
    ("MizuhikiGreen", ( 88, 124,  66)),  # 14 - Deep botanical green mizuhiki loop ornament
    ("SandTan",       (206, 174, 138)),  # 15 - Waistband gold-tan trim & arm cord
]


def is_green_hair_rgb(r, g, b):
    return (g > r + 4.0 and g > b + 16.0) or (g > 135.0 and g >= r - 2.0 and (g - b) > 28.0)


def is_miko_red(r, g, b):
    return (r > 95.0 and (r - g) > 40.0 and (r - b) > 40.0 and g < 92.0 and b < 96.0)


def is_gold(r, g, b):
    return (r > 155.0 and g > 120.0 and b < 130.0 and (r - b) > 48.0)


def build_quantized_swim_atlas(tex_pil, V, UV, faces, face_uvs, comp_face_ids, cid0_hair_set, out_path):
    """Build 1024x1024 UV-preserving 16-color quantized atlas with ZERO skin bleed onto white ruffles!"""
    pal_arr = np.array([rgb for _, rgb in SWIM_PALETTE], dtype=np.float32)

    raw_w = ATLAS_SZ - LEFT_STRIP_W  # 896
    raw_h = ATLAS_SZ                 # 1024
    raw_resized = tex_pil.resize((raw_w, raw_h), Image.Resampling.BILINEAR)
    raw_rgb = np.array(raw_resized, dtype=np.float32)

    # Categorize faces by part for strict per-part allowed palette indices!
    white_cloth_fids = []     # White ruffles, chest frill, skirt, wrist cuff, sandal blossoms -> ZERO Skin!
    waist_flower_fids = []    # 4-petal white waist flower (cid=5) -> crisp ShideWhite + gold/tan center cross!
    bare_skin_fids = []       # Midriff belly, bare shoulders/neck/arms/hands, bare legs -> allows Skin + Red + Brown!
    belly_only_fids = []      # Strictly cid=2 midriff belly -> cleans waist seam without ever touching chest ruffle!
    ear_fids = []             # Bunny ears -> EarCream + EarPink ONLY!
    floral_fids = []          # Right-ear sakura blossoms & green mizuhiki -> SakuraPink + ShideWhite + MizuhikiGreen + BellGold + MikoRed!
    dark_sandal_fids = []     # Geta sandals, back bow, ankle wrap -> BootBrown + BootSoleDark + ShideWhite + MikoRed!
    hair_fids = []            # Hair -> HairMint + HairMintShade!

    tex_np = np.array(tex_pil)
    for cid, fids in comp_face_ids.items():
        if cid == 0:
            for fi in fids:
                if fi in cid0_hair_set:
                    hair_fids.append(fi)
                else:
                    pts = V[faces[fi]]
                    ctr = pts.mean(axis=0)
                    r, g, b = [float(x) for x in sample_face_rgb(fi, UV, face_uvs, tex_np)]
                    # 100% of 2-tier white chest ruffle (Y in [0.595..0.682], Z > 0.075) + left upper-arm white frill cuff!
                    is_chest_ruffle = (0.595 <= ctr[1] <= 0.682 and abs(ctr[0]) < 0.175 and ctr[2] > 0.070 and (r - b) < 52.0)
                    is_left_arm_frill = (0.595 <= ctr[1] <= 0.658 and ctr[0] > 0.125 and (r - b) < 52.0)
                    if is_chest_ruffle or is_left_arm_frill:
                        white_cloth_fids.append(fi)
                    elif ctr[1] <= 0.775:
                        bare_skin_fids.append(fi)
        elif cid == 10:
            hair_fids.extend(fids)
        elif cid == 2:
            # Belly (y >= 0.510, |x| < 0.130) vs White 2-tier ruffled skirt!
            for fi in fids:
                ctr = V[faces[fi]].mean(axis=0)
                if ctr[1] >= 0.510 and abs(ctr[0]) < 0.130:
                    bare_skin_fids.append(fi)
                    belly_only_fids.append(fi)
                else:
                    white_cloth_fids.append(fi)
        elif cid in (3, 11):
            bare_skin_fids.extend(fids)
        elif cid == 5:
            waist_flower_fids.extend(fids)
        elif cid in (9, 26, 31, 33):
            white_cloth_fids.extend(fids)
        elif cid in (14, 15):
            ear_fids.extend(fids)
        elif cid in (4, 24, 25, 28, 29, 38, 44, 46, 47, 48, 49, 50, 51, 52, 53, 54, 55, 56, 57):
            floral_fids.extend(fids)
        elif cid in (1, 16, 17, 18, 19, 22, 23, 40, 41, 42, 43, 45):
            dark_sandal_fids.extend(fids)

    mask_white  = rasterize_uv_mask(white_cloth_fids, UV, face_uvs, raw_w, raw_h, dilate_px=2)
    mask_flower = rasterize_uv_mask(waist_flower_fids, UV, face_uvs, raw_w, raw_h, dilate_px=2)
    mask_skin   = rasterize_uv_mask(bare_skin_fids, UV, face_uvs, raw_w, raw_h, dilate_px=2)
    mask_belly  = rasterize_uv_mask(belly_only_fids, UV, face_uvs, raw_w, raw_h, dilate_px=3)
    mask_ear    = rasterize_uv_mask(ear_fids, UV, face_uvs, raw_w, raw_h, dilate_px=3)
    mask_floral = rasterize_uv_mask(floral_fids, UV, face_uvs, raw_w, raw_h, dilate_px=3)
    mask_sandal = rasterize_uv_mask(dark_sandal_fids, UV, face_uvs, raw_w, raw_h, dilate_px=3)
    mask_hair   = rasterize_uv_mask(hair_fids, UV, face_uvs, raw_w, raw_h, dilate_px=2)

    def quantize_subset(rgb_img, allowed_indices):
        sub_pal = pal_arr[allowed_indices]
        diff = rgb_img[:, :, None, :] - sub_pal[None, None, :, :]
        w = np.array([0.32, 0.56, 0.12], dtype=np.float32)
        d2 = (diff * diff * w[None, None, None, :]).sum(axis=-1)
        best = np.argmin(d2, axis=-1)
        return sub_pal[best]

    # Default clean general palette (NO SkinIvory so random seams never bleed peach!)
    out_rgb = quantize_subset(raw_rgb, [5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15])

    # Hair: crisp mint green
    if mask_hair.any():
        q = quantize_subset(raw_rgb, [1, 2])
        out_rgb[mask_hair] = q[mask_hair]

    # Dark sandals / back bow / ankle wraps: BootBrown + BootSoleDark + ShideWhite + MikoRed
    if mask_sandal.any():
        q = quantize_subset(raw_rgb, [5, 7, 8, 11, 12, 15])
        out_rgb[mask_sandal] = q[mask_sandal]

    # Bare skin (midriff + neck/shoulders + wire arms + legs): STRICTLY SkinIvory + crimson cords + dark brown straps (ZERO gold/tan smudge on belly!)
    if mask_skin.any():
        r, g, b = raw_rgb[:, :, 0], raw_rgb[:, :, 1], raw_rgb[:, :, 2]
        q_skin = quantize_subset(raw_rgb, [0, 7, 8, 11, 12])
        # Push warm-shaded belly & limbs squarely to pure SkinIvory unless distinctly crimson cord or dark brown strap!
        is_warm_skin = (r > 130.0) & (g > 92.0) & (b > 68.0) & ((r - g) < 56.0)
        q_skin[is_warm_skin] = pal_arr[0]
        # Crisp bright crimson for diagonal cords!
        is_cord_red = (r > 82.0) & ((r - g) > 30.0) & ((r - b) > 30.0) & (g < 115.0)
        q_skin[is_cord_red] = pal_arr[7]
        out_rgb[mask_skin] = q_skin[mask_skin]

    # White ruffled dress / chest frill / left arm frill / wrist cuff / sandal flowers: ZERO SkinIvory & ZERO yellow tan bleed!
    if mask_white.any():
        r, g, b = raw_rgb[:, :, 0], raw_rgb[:, :, 1], raw_rgb[:, :, 2]
        avg = (r + g + b) / 3.0
        q_w = quantize_subset(raw_rgb, [5, 6, 7, 8, 11, 12])
        # Keep lit white ruffles crisp pure ShideWhite (not murky gray CreamShade!)
        is_pure_white = (avg > 158.0) & ((r - g) < 30.0) & ((r - b) < 46.0)
        q_w[is_pure_white] = pal_arr[5]
        # Crisp crimson hem stripe & diagonal cord edge!
        is_hem_red = (r > 88.0) & ((r - g) > 36.0) & ((r - b) > 34.0) & (g < 105.0)
        q_w[is_hem_red] = pal_arr[7]
        out_rgb[mask_white] = q_w[mask_white]

    # 4-Petal White Waist Flower (cid=5): Pure crisp ShideWhite petals + crisp BellGold/SandTan center '+' cross!
    if mask_flower.any():
        r, g, b = raw_rgb[:, :, 0], raw_rgb[:, :, 1], raw_rgb[:, :, 2]
        is_center_cross = ((r - b) >= 33.0) | ((g < 224.0) & ((r - b) >= 30.0))
        q_flw = np.where(is_center_cross[:, :, None], pal_arr[15][None, None, :], pal_arr[5][None, None, :])
        out_rgb[mask_flower] = q_flw[mask_flower]

    # Re-apply strictly on cid=2 midriff belly seam (NEVER touching cid=0 chest ruffle!) so ZERO tan bleeds onto belly!
    if mask_belly.any():
        r, g, b = raw_rgb[:, :, 0], raw_rgb[:, :, 1], raw_rgb[:, :, 2]
        q_skin = quantize_subset(raw_rgb, [0, 7, 8, 11, 12])
        is_warm_skin = (r > 130.0) & (g > 92.0) & (b > 68.0) & ((r - g) < 56.0)
        q_skin[is_warm_skin] = pal_arr[0]
        is_cord_red = (r > 82.0) & ((r - g) > 30.0) & ((r - b) > 30.0) & (g < 115.0)
        q_skin[is_cord_red] = pal_arr[7]
        belly_clean = mask_belly & ((~mask_white) | ((r - b) > 36.0))
        out_rgb[belly_clean] = q_skin[belly_clean]

    # Right-ear sakura blossoms & green mizuhiki loops
    if mask_floral.any():
        r, g, b = raw_rgb[:, :, 0], raw_rgb[:, :, 1], raw_rgb[:, :, 2]
        q_fl = quantize_subset(raw_rgb, [5, 7, 9, 13, 14])
        is_blossom_pink = (r > 195.0) & (g > 140.0) & (b > 140.0) & ((r - g) > 10.0)
        q_fl[is_blossom_pink] = pal_arr[13]
        out_rgb[mask_floral] = q_fl[mask_floral]

    # Bunny ears: crisp wide EarCream outer rim + soft oval EarPink inner hollow (exact percentile split r-g>27.5 & r-b>49!)
    if mask_ear.any():
        r, g, b = raw_rgb[:, :, 0], raw_rgb[:, :, 1], raw_rgb[:, :, 2]
        is_inner_pink = ((r - g) > 27.5) & ((r - b) > 49.0)
        q_ear = np.where(is_inner_pink[:, :, None], pal_arr[4][None, None, :], pal_arr[3][None, None, :])
        out_rgb[mask_ear] = q_ear[mask_ear]

    atlas = np.zeros((ATLAS_SZ, ATLAS_SZ, 3), dtype=np.uint8)
    # Left 0..63 px: pure Swatch 0 SkinIvory (Canonical_Head u=0.03125)
    atlas[:, 0:64] = np.array(SWIM_PALETTE[0][1], dtype=np.uint8)
    # Columns 64..127 px: 16 vertical columns of 4px each matching swatch_uv(i) u = 0.0625 + (i+0.5)*(0.0625/16)!
    for i, (_, rgb) in enumerate(SWIM_PALETTE):
        x0 = 64 + i * 4
        atlas[:, x0:x0 + 4] = np.array(rgb, dtype=np.uint8)
    atlas[:, LEFT_STRIP_W:] = np.clip(out_rgb, 0, 255).astype(np.uint8)

    Image.fromarray(atlas).save(out_path, optimize=True)


def process_buxianghuola_swimsuit(
    obj_path,
    tex_path,
    out_dir,
    total_height=1.425,
    body_scale_y=0.925,
    torso_scale_x=0.92,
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

    # Center spine strictly on X = 0 using Geta Sandal Platforms (cid=16 Right, cid=17 Left)
    sandal_cids = [c for c, vs in enumerate(comps) if len(vs) >= 40 and V[vs, 1].min() < 0.015 and V[vs, 1].max() < 0.12]
    spine_x = float(np.mean([V[comps[c], 0].mean() for c in sandal_cids[:2]])) if len(sandal_cids) >= 2 else 0.0
    V[:, 0] -= spine_x

    # Split cid=0 cleanly into green Hair faces vs Body+RawHead faces (keep forehead crown > 0.99m in Hair so zero bang pinhole!)
    cid0_hair_set = set()
    cid0_body_fids = []
    for fi in comp_face_ids[0]:
        pts = V[faces[fi]]
        ctr = pts.mean(axis=0)
        r, g, b = [float(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
        if is_green_hair_rgb(r, g, b) or (ctr[1] > 1.00 and ctr[2] > 0.14) or (ctr[1] > 1.03 and ctr[2] < 0.10):
            cid0_hair_set.add(fi)
        else:
            cid0_body_fids.append(fi)

    # Build 1024x1024 UV-preserving 16-color quantized atlas!
    pal_path = os.path.join(out_dir, "Tex_BuxianghuolaSwimsuit_Palette.png")
    build_quantized_swim_atlas(tex_pil, V, UV, faces, face_uvs, comp_face_ids, cid0_hair_set, pal_path)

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

    part_polys = defaultdict(list)
    back_hair_polys = []  # (pts, pal_idx)
    right_ear_bow_uv = []
    right_ear_bell_uv = []
    right_shide_uv = []

    # -------------------------------------------------------------------------
    # 1. CID 0 Body sub-mesh (Neck choker + Chest white ruffle + Both Wire Arms + Chunky Hands):
    #    Drop Raw Tripo Head cleanly above Y = 0.762, then slice Arms at diagonal shoulder planes!
    # -------------------------------------------------------------------------
    body_cuttable = []
    for fi in cid0_body_fids:
        fa = faces[fi]
        fuv = face_uvs[fi]
        pts = [V[vi].copy() for vi in fa]
        ctr = np.mean(pts, axis=0)
        if ctr[1] > 0.762:
            continue  # DROP Raw Tripo Head!
        uvs = [remap_tripo_uv(UV[ti]) for ti in fuv]
        body_cuttable.append((pts, uvs))

    # Diagonal shoulder cut planes (cuts cleanly at |X| ~= 0.125, Y ~= 0.63 -> keeps chest ruffle in Torso, arms in ArmL/ArmR!)
    n_armL = np.array([0.9487, 0.3162, 0.0], dtype=np.float32)
    n_armR = np.array([-0.9487, 0.3162, 0.0], dtype=np.float32)
    d_arm = 0.318

    torso_tmp, armL_uv, armL_cut_ctr = clip_uv_mesh_by_plane_with_caps(body_cuttable, n_armL, d_arm, cap_swatch_idx=0, cap_tuck_depth=0.018)
    torso_uv, armR_uv, armR_cut_ctr = clip_uv_mesh_by_plane_with_caps(torso_tmp, n_armR, d_arm, cap_swatch_idx=0, cap_tuck_depth=0.018)
    part_polys["Torso"].extend(torso_uv)
    part_polys["ArmL"].extend(armL_uv)
    part_polys["ArmR"].extend(armR_uv)

    # -------------------------------------------------------------------------
    # 2. CID 0 Hair + CID 10 Front-Left Hair Lock -> Main Hair + Full-Curtain Back Hair below Occiput!
    # -------------------------------------------------------------------------
    hair_cut_y = 0.800
    back_hair_top_y = 0.900
    all_hair_fids = list(cid0_hair_set) + list(comp_face_ids[10])
    for fi in all_hair_fids:
        fa = faces[fi]
        pts = [V[vi].copy() for vi in fa]
        ctr = np.mean(pts, axis=0)
        fr, fg, fb = [float(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
        pal = 2 if (fg < 174 or (fr + fg + fb) / 3.0 < 155) else 1
        su = swatch_uv(pal)

        if ctr[2] >= 0.03:
            part_polys["Hair"].append((pts, [su.copy() for _ in pts]))
        else:
            c_up = msc._clip_poly_halfspace(pts, np.array([0.0, -1.0, 0.0], dtype=np.float32), -hair_cut_y, keep_le=True)
            c_dn = msc._clip_poly_halfspace(pts, np.array([0.0, -1.0, 0.0], dtype=np.float32), -back_hair_top_y, keep_le=False)
            if c_up:
                part_polys["Hair"].append(([p.copy() for p in c_up], [su.copy() for _ in c_up]))
            if c_dn:
                back_hair_polys.append(([p.copy() for p in c_dn], pal))

    # -------------------------------------------------------------------------
    # 3. Remaining Islands (cid = 1..57, skipping 0 and 10 already handled)
    # -------------------------------------------------------------------------
    for cid, info in island_info.items():
        if cid in (0, 10):
            continue
        ymin, ymax, yc = info["ymin"], info["ymax"], info["yc"]
        xc, zc = info["xc"], info["zc"]
        r, g, b = [float(x) for x in info["rgb"]]
        fids = info["fids"]

        # CID 2 (Midriff Belly + Diagonal Red Cord + 2-Tier White Ruffled Skirt) & CID 11 (Upper Back Shoulders)
        if cid in (2, 11):
            for fi in fids:
                fa, fuv = faces[fi], face_uvs[fi]
                pts = [V[vi].copy() for vi in fa]
                uvs = [remap_tripo_uv(UV[ti]) for ti in fuv]
                part_polys["Torso"].append((pts, uvs))
            continue

        # CID 3 (Both Wire-Thin Bare Legs + Upper Feet) -> Split cleanly at X=0 into LegL (+X) and LegR (-X), clip pelvis at Y<=0.394!
        if cid == 3:
            skin_uv = swatch_uv(0)
            for fi in fids:
                fa, fuv = faces[fi], face_uvs[fi]
                pts = [V[vi].copy() for vi in fa]
                ctr = np.mean(pts, axis=0)
                if ctr[1] > 0.398:
                    continue  # Drop hidden upper pelvis above leg pivot!
                for p in pts:
                    if p[1] > 0.394:
                        p[1] = 0.394
                lkey = "LegL" if ctr[0] >= 0.0 else "LegR"
                # Bare upper thighs & feet use pure SkinIvory; ankle area with criss-cross straps keeps crisp quantized UV!
                if ctr[1] > 0.270 or (lkey == "LegL" and ctr[1] > 0.135):
                    uvs = [skin_uv.copy() for _ in fa]
                else:
                    uvs = [remap_tripo_uv(UV[ti]) for ti in fuv]
                part_polys[lkey].append((pts, uvs))
            continue

        # Geta Sandal Platforms (16, 17), Sandal Thong Straps (18, 19), Sandal White Blossoms (31, 33), Right-Ankle Ribbon (22, 42, 45)
        if ymax <= 0.275:
            lkey = "LegL" if xc >= 0.0 else "LegR"
            if cid in (31, 33):
                # Crisp white blossom with red dot center -> preserve quantized UV!
                for fi in fids:
                    fa, fuv = faces[fi], face_uvs[fi]
                    part_polys[lkey].append(([V[vi].copy() for vi in fa], [remap_tripo_uv(UV[ti]) for ti in fuv]))
            else:
                su = swatch_uv(12 if cid in (16, 17) else 11)
                for fi in fids:
                    pts = [V[vi].copy() for vi in faces[fi]]
                    part_polys[lkey].append((pts, [su.copy() for _ in pts]))
            continue

        # Right-Wrist White Ruffled Bracelet Cuff (cid=9) & Right Upper-Arm Ribbon Band (cid=23, 43) -> attach to ArmR!
        if cid in (9, 23, 43):
            su = swatch_uv(5 if cid == 9 else (7 if cid == 43 else 11))
            for fi in fids:
                pts = [V[vi].copy() for vi in faces[fi]]
                part_polys["ArmR"].append((pts, [su.copy() for _ in pts]))
            continue

        # Left-Waist 4-Petal White Flower (cid=5), Red Tassel (cid=30), Garter/Underskirt Ruffle (cid=26), Chest Bunny Charm & Bow (cid=27, 40, 41)
        if cid in (5, 26, 27, 30, 40, 41):
            if cid in (5, 26):
                for fi in fids:
                    fa, fuv = faces[fi], face_uvs[fi]
                    part_polys["Torso"].append(([V[vi].copy() for vi in fa], [remap_tripo_uv(UV[ti]) for ti in fuv]))
            else:
                pal = 7 if cid == 30 else (9 if cid == 27 else 11)
                su = swatch_uv(pal)
                for fi in fids:
                    pts = [V[vi].copy() for vi in faces[fi]]
                    part_polys["Torso"].append((pts, [su.copy() for _ in pts]))
            continue

        # Tall Upright Bunny Ears (cid=14 Right -X, cid=15 Left +X) -> Mirror crisp UV ear to Part_EarR / Part_EarL!
        if cid in (14, 15):
            if cid == 15:
                continue  # We mirror cid=14 symmetrically!
            ear_r = []
            for fi in fids:
                fa, fuv = faces[fi], face_uvs[fi]
                ear_r.append(([V[vi].copy() for vi in fa], [remap_tripo_uv(UV[ti]) for ti in fuv]))
            ear_l = mirror_uv_polys_x(ear_r)
            part_polys["EarR"].extend(ear_r)
            part_polys["EarL"].extend(ear_l)
            continue

        # Gold Ear Bells (cid=12 Right -X, cid=13 Left +X) -> Enlarge 1.18x & mirror symmetrically!
        if cid in (12, 13):
            if cid == 12:
                su = swatch_uv(9)
                for fi in fids:
                    right_ear_bell_uv.append(([V[vi].copy() for vi in faces[fi]], [su.copy() for _ in faces[fi]]))
            continue

        # Crimson Ear Bows (cid=7 Right -X, cid=8 Left +X) -> Bold 1.38x + 12mm & mirror symmetrically!
        if cid in (7, 8):
            if cid == 7:
                su = swatch_uv(7)
                for fi in fids:
                    right_ear_bow_uv.append(([V[vi].copy() for vi in faces[fi]], [su.copy() for _ in faces[fi]]))
            continue

        # Stepped White Paper Shide (cid=20 Right -X, cid=21 Left +X) -> Thicken 2.2cm, enlarge 1.18x, mirror to Part_ShideR/L!
        if cid in (20, 21):
            if cid == 20:
                su = swatch_uv(5)
                pts_all = V[info["verts"]]
                c_sh = pts_all.mean(axis=0)
                raw_list = []
                for fi in fids:
                    scaled_pts = [c_sh + (V[vi] - c_sh) * np.array([1.18, 1.14, 1.18], dtype=np.float32) for vi in faces[fi]]
                    raw_list.append((scaled_pts, [su.copy() for _ in scaled_pts]))
                right_shide_uv.extend(extrude_single_sided_uv_polys(raw_list, half_thick=0.011))
            continue

        # Big Dark-Brown Back-of-Head Bow (cid=1) + Twin Hanging Crimson Back-Bow Tails (cid=32, 34) -> Part_HeadAcc!
        if cid in (1, 32, 34):
            su = swatch_uv(11 if cid == 1 else 7)
            raw_list = [([V[vi].copy() for vi in faces[fi]], [su.copy() for _ in faces[fi]]) for fi in fids]
            if cid in (32, 34):
                raw_list = extrude_single_sided_uv_polys(raw_list, half_thick=0.008)
            part_polys["HeadAcc"].extend(raw_list)
            continue

        # Forehead Center Crimson Double-Bow + Twin Red Tassels (cid=6, 35, 36) + Left Bangs Red Accent (cid=37) -> Part_HeadAcc!
        if cid in (6, 35, 36, 37):
            su = swatch_uv(7)
            for fi in fids:
                pts = [V[vi].copy() for vi in faces[fi]]
                part_polys["HeadAcc"].append((pts, [su.copy() for _ in pts]))
            continue

        # Right-Ear Sakura Blossoms, Green Mizuhiki Loops & Hanging Blossom Charm (cid=4, 24, 25, 28, 29, 38, 39, 44, 46..57) -> Part_HeadAcc!
        if ymin >= 0.75:
            if cid == 4:
                su = swatch_uv(14)  # MizuhikiGreen
                raw_list = [([V[vi].copy() for vi in faces[fi]], [su.copy() for _ in faces[fi]]) for fi in fids]
                part_polys["HeadAcc"].extend(extrude_single_sided_uv_polys(raw_list, half_thick=0.007))
            elif cid in (24, 25, 29):
                su = swatch_uv(13)  # SakuraPink
                for fi in fids:
                    part_polys["HeadAcc"].append(([V[vi].copy() for vi in faces[fi]], [su.copy() for _ in faces[fi]]))
            elif cid == 39:
                su = swatch_uv(7)   # Crimson tassel
                for fi in fids:
                    part_polys["HeadAcc"].append(([V[vi].copy() for vi in faces[fi]], [su.copy() for _ in faces[fi]]))
            elif cid in (28, 38):
                su = swatch_uv(9)   # Gold beads/loops
                for fi in fids:
                    part_polys["HeadAcc"].append(([V[vi].copy() for vi in faces[fi]], [su.copy() for _ in faces[fi]]))
            elif cid == 48:
                su = swatch_uv(15)  # Warm wooden-tan bangs ema/charm (matches Raw Tripo!)
                for fi in fids:
                    part_polys["HeadAcc"].append(([V[vi].copy() for vi in faces[fi]], [su.copy() for _ in faces[fi]]))
            else:
                # Tiny white/pink/gold hanging charm petals -> crisp quantized UV!
                for fi in fids:
                    fa, fuv = faces[fi], face_uvs[fi]
                    part_polys["HeadAcc"].append(([V[vi].copy() for vi in fa], [remap_tripo_uv(UV[ti]) for ti in fuv]))
            continue

        print(f"  [WARN] Unmatched island cid={cid} nv={info['nverts']} xc={xc:+.3f} yc={yc:.3f} zc={zc:+.3f} rgb=({r:.0f},{g:.0f},{b:.0f})")

    # Symmetrical bold Gold Ear Bells (1.18x) + Crimson Ear Bows (1.36x + 12mm) + Thickened 3D White Shide!
    if right_ear_bell_uv:
        bpts = np.array([p for pts, _ in right_ear_bell_uv for p in pts], dtype=np.float32)
        bell_r_ctr = bpts.mean(axis=0)
        bell_r_big = inflate_and_scale_uv_polys(right_ear_bell_uv, bell_r_ctr, (1.18, 1.18, 1.18), inflate_dist=0.004)
        bell_l_big = mirror_uv_polys_x(bell_r_big)
        part_polys["HeadAcc"].extend(bell_r_big)
        part_polys["HeadAcc"].extend(bell_l_big)
    else:
        bell_r_ctr = np.array([-0.14, 1.16, 0.08], dtype=np.float32)

    if right_ear_bow_uv:
        bow_r_bold = inflate_and_scale_uv_polys(right_ear_bow_uv, bell_r_ctr, (1.36, 1.38, 1.34), inflate_dist=0.012)
        bow_l_bold = mirror_uv_polys_x(bow_r_bold)
        part_polys["HeadAcc"].extend(bow_r_bold)
        part_polys["HeadAcc"].extend(bow_l_bold)

    if right_shide_uv:
        shide_l_bold = mirror_uv_polys_x(right_shide_uv)
        part_polys["ShideR"].extend(right_shide_uv)
        part_polys["ShideL"].extend(shide_l_bold)

    # =========================================================================
    # SOP v3.1 DOWNSTREAM OVERHEAD ADAPTATION (Canonical Aligned + Snug Forehead Bangs!)
    # =========================================================================
    chin_y = 0.695
    head_pivot_y = chin_y

    def xform_torso_pt(p):
        nx = p[0] * torso_scale_x
        ny = p[1] * body_scale_y
        if ny > 0.66 and abs(nx) < 0.068:
            ny = max(ny, 0.742)  # Clean neck tuck into Canonical_Head base at 0.695m!
        return np.array([nx, ny, p[2]], dtype=np.float32)

    part_polys["Torso"] = [([xform_torso_pt(p) for p in pts], uvs) for pts, uvs in part_polys["Torso"]]

    arm_sx = 0.96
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
            ([np.array([p[0] * 0.96, p[1] * body_scale_y, p[2]], dtype=np.float32) for p in pts], uvs)
            for pts, uvs in part_polys[lkey]
        ]

    # Enlarge & deeply wrap Hair + HeadAcc around Canonical_Head (plump D/W=1.024 skull!)
    hair_pts_all = np.array([p for pts, _ in part_polys["Hair"] for p in pts], dtype=np.float32)
    raw_hair_top = float(hair_pts_all[:, 1].max())
    raw_hair_w = float(hair_pts_all[:, 0].max() - hair_pts_all[:, 0].min())

    target_hair_top = 1.222
    target_hair_w = 0.728
    hx_scale = target_hair_w / max(1e-5, raw_hair_w)
    hy_scale = (target_hair_top - 0.695) / max(1e-5, raw_hair_top - 0.740)
    hz_scale = hair_scale_z
    hair_z_shift = -0.028

    head_ctr = np.array([0.0, chin_y + 0.221, 0.004], dtype=np.float32)
    clear_radii = np.array([0.248, 0.246, 0.238], dtype=np.float32)

    def xform_head_pt(p, enforce_skull_wrap=False, tuck_front_bangs=False, is_head_acc=False):
        nx = p[0] * hx_scale
        ny = 0.695 + (p[1] - 0.740) * hy_scale
        if not is_head_acc and ny < 0.565:
            ny = 0.565 + (ny - 0.565) * 0.25
        # Plump back-of-head expansion (cures any Stage 0B side-view flatness!), snug front bangs!
        if p[2] > 0.05:
            nz = 0.05 * hz_scale + (p[2] - 0.05) * 1.02 + hair_z_shift
        else:
            nz = p[2] * hz_scale + hair_z_shift
            back_t = float(np.clip((0.05 - p[2]) / 0.14, 0.0, 1.0))
            nz -= 0.058 * back_t
        pt = np.array([nx, ny, nz], dtype=np.float32)
        if enforce_skull_wrap:
            if 0.60 <= pt[1] <= 0.94 and abs(pt[0]) >= 0.145 and pt[2] >= -0.02:
                cheek_t = float(np.clip((0.94 - pt[1]) / 0.24, 0.0, 1.0))
                pt[1] -= 0.040 * cheek_t
                pt[2] += 0.026 * cheek_t
                pt[0] += np.sign(pt[0]) * 0.010 * cheek_t
                if pt[1] < 0.570:
                    pt[1] = 0.570
            in_face_window = (abs(pt[0]) < 0.115 and (chin_y - 0.01) <= pt[1] <= (chin_y + 0.195) and pt[2] > 0.165)
            if not in_face_window:
                d = pt - head_ctr
                norm_r = float(np.sqrt((d[0] / clear_radii[0]) ** 2 + (d[1] / clear_radii[1]) ** 2 + (d[2] / clear_radii[2]) ** 2))
                if 0.15 < norm_r < 1.0:
                    pt = head_ctr + d * (1.0 / norm_r)
        if tuck_front_bangs and pt[2] > 0.244 and abs(pt[0]) < 0.22 and pt[1] < 1.16:
            pt[2] = 0.244 + (pt[2] - 0.244) * 0.24
        # Keep forehead crimson bow & right-ear front blossoms cleanly seated right outside Original Buxianghuola's lush hair canopy!
        if is_head_acc:
            if pt[2] > 0.14 and abs(pt[0]) < 0.28 and pt[1] < 1.20:
                if pt[2] > 0.252:
                    pt[2] = 0.252 + (pt[2] - 0.252) * 0.30
                pt[2] += 0.014  # Clears original Buxianghuola's fuller bangs/side-locks cleanly!
            elif pt[2] < -0.05:
                pt[2] -= 0.020  # Keeps back dark-brown bow & crimson tails proudly outside original Buxianghuola's back dome!
        return pt

    part_polys["Hair"] = [([xform_head_pt(p, enforce_skull_wrap=True, tuck_front_bangs=True) for p in pts], uvs) for pts, uvs in part_polys["Hair"]]
    part_polys["HeadAcc"] = [([xform_head_pt(p, enforce_skull_wrap=False, tuck_front_bangs=False, is_head_acc=True) for p in pts], uvs) for pts, uvs in part_polys["HeadAcc"]]
    for acc_key in ("EarL", "EarR", "ShideL", "ShideR"):
        part_polys[acc_key] = [([xform_head_pt(p, enforce_skull_wrap=False, tuck_front_bangs=False, is_head_acc=False) for p in pts], uvs) for pts, uvs in part_polys[acc_key]]

    # Transform full back-hair curtain below occiput with deep 10cm tucked overlap inside Part_Hair!
    seam_y_new = 0.695 + (hair_cut_y - 0.740) * hy_scale

    def xform_back_hair_pt(p):
        t_dn = float(np.clip((hair_cut_y - p[1]) / max(1e-5, hair_cut_y - 0.22), 0.0, 1.0))
        sx_local = hx_scale * (1.0 - t_dn) + 1.04 * t_dn
        nz = p[2] * hz_scale + hair_z_shift
        if p[2] < 0.05:
            back_t = float(np.clip((0.05 - p[2]) / 0.14, 0.0, 1.0))
            nz -= 0.058 * back_t
        if p[1] > hair_cut_y:
            ov_t = float(np.clip((p[1] - hair_cut_y) / max(1e-5, back_hair_top_y - hair_cut_y), 0.0, 1.0))
            ny = seam_y_new + (p[1] - hair_cut_y) * hy_scale
            nz += 0.018 * ov_t
        else:
            ny = seam_y_new - (hair_cut_y - p[1]) * body_scale_y
            nz -= 0.012 * t_dn
        return np.array([p[0] * sx_local, ny, nz], dtype=np.float32)

    bh_xformed_polys, bh_xformed_pals = [], []
    for pts, pal in back_hair_polys:
        bh_xformed_polys.append([xform_back_hair_pt(p) for p in pts])
        bh_xformed_pals.append(pal)

    def poly_bounds_uv(plist):
        arr = np.array([p for pts, _ in plist for p in pts], dtype=np.float32)
        return arr.min(axis=0), arr.max(axis=0), arr.mean(axis=0), arr

    t_min, _, _, _ = poly_bounds_uv(part_polys["Torso"])
    _, ll_max, ll_avg, _ = poly_bounds_uv(part_polys["LegL"])
    _, lr_max, lr_avg, _ = poly_bounds_uv(part_polys["LegR"])
    bh_arr = np.array([p for pts in bh_xformed_polys for p in pts], dtype=np.float32)
    top_bh = bh_arr[bh_arr[:, 1] >= float(bh_arr[:, 1].max()) - 0.04]
    tail_root = top_bh.mean(axis=0) if len(top_bh) else np.array([0.0, seam_y_new, -0.16], dtype=np.float32)
    tail_root[0] = 0.0

    def compute_ear_pivot_tip(plist):
        _, _, _, arr = poly_bounds_uv(plist)
        ymin, ymax = float(arr[:, 1].min()), float(arr[:, 1].max())
        base_pts = arr[arr[:, 1] <= ymin + 0.030]
        tip_pts = arr[arr[:, 1] >= ymax - 0.035]
        piv = base_pts.mean(axis=0)
        piv[1] -= 0.008
        return piv, tip_pts.mean(axis=0) - piv

    def compute_shide_pivot_tip(plist):
        _, _, _, arr = poly_bounds_uv(plist)
        ymin, ymax = float(arr[:, 1].min()), float(arr[:, 1].max())
        top_pts = arr[arr[:, 1] >= ymax - 0.035]
        bot_pts = arr[arr[:, 1] <= ymin + 0.035]
        piv = top_pts.mean(axis=0)
        piv[1] += 0.008
        return piv, bot_pts.mean(axis=0) - piv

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
        "character": "BuxianghuolaSwimsuit",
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

    for part_name in ["Torso", "HeadAcc", "EarL", "EarR", "ShideL", "ShideR", "ArmL", "ArmR", "LegL", "LegR"]:
        piv = np.array(pivots[part_name], dtype=np.float32)
        obj_file = os.path.join(out_dir, f"Part_{part_name}.obj")
        nv, npoly, ntri = write_uv_part_obj(obj_file, part_polys[part_name], piv)
        manifest["parts"][part_name] = {"file": f"Part_{part_name}.obj", "verts": nv, "polys": npoly, "tris": ntri}

    # Adopt Original Buxianghuola v5's perfected Hair + 2-segment full-curtain Back Hair (Part_Hair, Part_Tail_0, Part_Tail_1)
    # for 100% consistent lush cheek-wrapping side locks, snug bangs, and silky back-hair physics across both variants!
    import shutil
    orig_bux_dir = os.path.normpath(os.path.join(out_dir, "..", "Buxianghuola"))
    orig_manifest = json.load(open(os.path.join(orig_bux_dir, "rig_manifest.json"), "r", encoding="utf-8"))
    for copy_part in ("Hair", "Tail_0", "Tail_1"):
        src_obj = os.path.join(orig_bux_dir, f"Part_{copy_part}.obj")
        dst_obj = os.path.join(out_dir, f"Part_{copy_part}.obj")
        shutil.copy2(src_obj, dst_obj)
        manifest["parts"][copy_part] = orig_manifest["parts"][copy_part]
        manifest["pivots_obj_rh"][copy_part] = orig_manifest["pivots_obj_rh"][copy_part]
        manifest["pivots_unity_lh"][copy_part] = orig_manifest["pivots_unity_lh"][copy_part]
        if copy_part in orig_manifest.get("spring_tips_unity_lh", {}):
            manifest["spring_tips_unity_lh"][copy_part] = orig_manifest["spring_tips_unity_lh"][copy_part]
    manifest["pivots_obj_rh"]["Tail"] = orig_manifest["pivots_obj_rh"]["Tail"]
    manifest["pivots_unity_lh"]["Tail"] = orig_manifest["pivots_unity_lh"]["Tail"]

    # Mount Shared Canonical Head + FacePlate
    shared_dir = os.path.normpath(os.path.join(out_dir, "..", "_Shared"))

    def mount_shared_obj(src_name, dst_name, z_offset):
        src_p = os.path.join(shared_dir, src_name)
        dst_p = os.path.join(out_dir, dst_name)
        out_l, vcnt, fcnt, tcnt = [], 0, 0, 0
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

    print(f"PROCESSED_BUXIANGHUOLA_SWIMSUIT_OK -> {out_dir}")
    print(f"Quantized Atlas PNG: {os.path.getsize(pal_path)} B | Total Height: {manifest['height_meters']} m")
    print(f"Total parts: {len(manifest['parts'])}, Total tris: {sum(p['tris'] for p in manifest['parts'].values())}")
    for k, info in manifest["parts"].items():
        print(f"  {k:12s}: verts={info['verts']:4d}, tris={info['tris']:4d}, pivot_unity={manifest['pivots_unity_lh'][k]}")


if __name__ == "__main__":
    base = os.path.join(
        os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
        "UnityProject", "Assets", "_Project", "Art", "Models", "Characters", "BuxianghuolaSwimsuit"
    )
    parser = argparse.ArgumentParser()
    parser.add_argument("--obj", default=os.path.join(base, "RawBaseline", "Mesh_BuxianghuolaSwimsuit_RawTripo.obj"))
    parser.add_argument("--tex", default=os.path.join(base, "RawBaseline", "Tex_BuxianghuolaSwimsuit_RawTripo.jpg"))
    parser.add_argument("--out", default=base)
    args = parser.parse_args()
    process_buxianghuola_swimsuit(args.obj, args.tex, args.out)
