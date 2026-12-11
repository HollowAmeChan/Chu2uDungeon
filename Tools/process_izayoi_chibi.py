#!/usr/bin/env python3
"""
Tripo Smart Mesh P2 -> Articulated UV-Preserving 16-Color Quantized Chibi Pipeline for Izayoi (十六萤).

SOP v3.1 Architecture:
  1. Preserves Tripo's exact UVs on ornate painted surfaces (Torso kimono V-collar, crimson waist bow,
     short wakizashi, asymmetric white/sage-green furisode sleeves with gold trim, ruffled white apron,
     deep forest-green pleated skirt, chunky lace-up boots, albino raccoon ears, and giant striped tail)
     while pixel-quantizing Tex_Izayoi_RawTripo.jpg STRICTLY to Izayoi's curated 16-color flat toon palette!
  2. Fixes Tripo's lower-apron green skirt bleed/clipping cleanly by remapping the front apron bowl
     strictly to spotless ApronWhite (Swatch 4) and lifting depressed lower-apron vertices slightly forward.
  3. Deepens the upper kimono chest bodice to rich official ForestGreen (matching the pleated skirt)
     and adds a crisp chunky sculpted antique-gold collar bell below the crimson neck bow.
  4. Replaces Tripo's raw skull (cid=9) with _Shared/Canonical_Head.obj + _Shared/Canonical_FacePlate.obj
     (Swatch 0 SkinIvory, spherical normals) with close-fitting bangs (+1.2..2.2cm over FacePlate).
  5. Splits articulated & PixelSpringBone parts:
       - Part_EarL / Part_EarR (albino raccoon round ears, upright spring)
       - Part_TwinTailR_0 / _1 (asymmetric right low side ponytail, 2-seg spring chain)
       - Part_Tail_0 / _1 (giant cream/sage striped raccoon tail, 2-seg spring chain under TorsoPivot)
       - Part_ArmL / Part_ArmR (asymmetric wide furisode sleeves + hanging sleeve tails + chunky ball hands)
       - Part_LegL / Part_LegR (wire-stick legs + white ruffled sock cuffs + chunky dark brown lace-up boots)
"""

import argparse
import json
import math
import os
from collections import defaultdict, deque
import numpy as np
from PIL import Image, ImageDraw
import mesh_slicer_common as msc

IZAYOI_PALETTE = [
    ("SkinIvory",      (252, 226, 206)),  # 0  MANDATORY Skin (Canonical_Head Swatch 0 + neck/hands/wire-stick legs)
    ("HairLime",       (216, 224, 152)),  # 1  warm creamy yellow-green main hair, bangs & side ponytail
    ("HairLimeShade",  (178, 192, 114)),  # 2  soft olive-chartreuse hair inner/underside depth
    ("EarSage",        (182, 206, 154)),  # 3  pastel celadon-sage outer raccoon ears & raccoon tail green rings
    ("ApronWhite",     (248, 245, 236)),  # 4  crisp creamy-white headband, inner ears, tail cream rings, white sleeve, apron & socks
    ("LaceCream",      (232, 220, 198)),  # 5  warm cream boot laces & subtle fabric crease
    ("ForestGreen",    ( 44,  86,  54)),  # 6  rich deep forest-green pleated skirt, kimono chest bodice & right sleeve inner lining
    ("ForestDark",     ( 28,  58,  38)),  # 7  deep pine pleat groove contrast
    ("SageSleeve",     (118, 154, 102)),  # 8  muted sage-moss green left furisode sleeve & hanging sleeve tail
    ("CrimsonRed",     (194,  34,  52)),  # 9  vivid crimson waist/neck/ponytail/back bows, wakizashi accent & obi cord
    ("CrimsonDark",    (138,  22,  38)),  # 10 deep crimson inner bow fold shadow
    ("AntiqueGold",    (222, 182,  86)),  # 11 antique gold bells, wakizashi square guard, sleeve trim stripes & waist diamond charms
    ("GoldShade",      (172, 132,  54)),  # 12 antique bronze-gold shadow/groove
    ("BootBrown",      (104,  66,  46)),  # 13 chunky warm espresso-brown lace-up boots & wakizashi scabbard
    ("BootSoleDark",   ( 64,  40,  30)),  # 14 chunky dark boot soles & deep lacquer shadow
    ("TrimTealAccent", ( 72, 114,  86)),  # 15 subtle dark-sage kimono accent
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


def sample_uv_rgb(uv_pt, tex):
    th, tw, _ = tex.shape
    u = float(np.clip(uv_pt[0], 0.0, 1.0))
    v = float(np.clip(1.0 - uv_pt[1], 0.0, 1.0))
    return tex[int(v * (th - 1)), int(u * (tw - 1))]


def sample_face_rgb(fi, UV, face_uvs, tex):
    u = float(np.mean([UV[ti][0] for ti in face_uvs[fi]]))
    v = float(np.mean([UV[ti][1] for ti in face_uvs[fi]]))
    return sample_uv_rgb((u, v), tex)


def is_crimson(r, g, b):
    return (r > 110 and g < 85 and b < 85 and (r - g) > 45 and (r - b) > 40)


def is_gold_rgb(r, g, b):
    return (r > 145 and g > 110 and b < 115 and (r - b) > 55 and (g - b) > 25)


def make_faceted_sphere_uv(center, rx, ry, rz, pal_idx, lat=4, lon=8, band_pal=None):
    c = np.array(center, dtype=np.float32)
    su = swatch_uv(pal_idx)
    su_band = swatch_uv(band_pal if band_pal is not None else pal_idx)
    rings = []
    for il in range(1, lat):
        phi = math.pi * il / lat
        y = math.cos(phi) * ry
        rr = math.sin(phi)
        ring = []
        for ig in range(lon):
            th = 2.0 * math.pi * ig / lon
            ring.append(c + np.array([math.cos(th) * rr * rx, y, math.sin(th) * rr * rz], dtype=np.float32))
        rings.append(ring)
    p_top = c + np.array([0.0,  ry, 0.0], dtype=np.float32)
    p_bot = c + np.array([0.0, -ry, 0.0], dtype=np.float32)

    polys = []
    for ig in range(lon):
        jg = (ig + 1) % lon
        tri = [p.copy() for p in msc._orient_face([p_top, rings[0][jg], rings[0][ig]], np.array([0.0, 1.0, 0.0], dtype=np.float32))]
        polys.append((tri, [su.copy()] * 3))
    for ir in range(len(rings) - 1):
        use_u = su_band if (band_pal is not None and ir == (len(rings) - 1) // 2) else su
        for ig in range(lon):
            jg = (ig + 1) % lon
            pts = [rings[ir + 1][jg], rings[ir + 1][ig], rings[ir][ig], rings[ir][jg]]
            out_dir = np.mean(pts, axis=0) - c
            q = [p.copy() for p in msc._orient_face(pts, out_dir)]
            polys.append((q, [use_u.copy()] * 4))
    last = rings[-1]
    for ig in range(lon):
        jg = (ig + 1) % lon
        tri = [p.copy() for p in msc._orient_face([p_bot, last[ig], last[jg]], np.array([0.0, -1.0, 0.0], dtype=np.float32))]
        polys.append((tri, [su.copy()] * 3))
    return polys


def build_sculpted_3d_raccoon_tail():
    """
    Procedurally sculpts Izayoi's signature ULTRA-PLUMP 3D-round S-curved striped raccoon tail
    in right-handed OBJ coordinates (+X = char left / viewer right, +Y = up, -Z = back):
      - Emerges cleanly from her center-back lower waist (0, 0.365, -0.085)
      - Curves boldly BACKWARD (-Z down to -0.355m!) & OUTWARD-LEFT (+X to +0.425m) & UPWARD (+Y to 0.975m)
        so Side view shows a lush dramatic 3D S-curve with ZERO pancake flatness!
      - 5 bold official alternating bands ending in a big creamy-white plush dome tip!
      - Emits 3 nested ball-socket overlapping segments (Tail_0, Tail_1, Tail_2) for 12 FPS anim + PixelSpringBone!
    """
    # Smooth 3D S-curve control knots: (s, x, y, z, radius)
    knots = [
        (0.00, 0.000, 0.365, -0.085, 0.062),  # tucked cleanly into center-back lower waist
        (0.12, 0.045, 0.335, -0.185, 0.098),  # sweeps backward & slightly down out of lower back
        (0.25, 0.135, 0.355, -0.285, 0.145),  # lush outward-back S-bend
        (0.38, 0.238, 0.440, -0.348, 0.182),  # strong -Z depth bulge (rich side-profile volume!)
        (0.52, 0.335, 0.565, -0.355, 0.208),  # super chubby cylindrical mid-belly (~0.42m thick!)
        (0.68, 0.400, 0.710, -0.312, 0.215),  # peak fluffy volume sweeping upward
        (0.82, 0.425, 0.840, -0.245, 0.188),  # graceful forward-inward S-curve near tip
        (0.92, 0.415, 0.930, -0.190, 0.130),  # rounded plush dome taper
        (1.00, 0.398, 0.978, -0.160, 0.006),  # closed dome apex
    ]
    ks = np.array([k[0] for k in knots], dtype=np.float32)
    kp = np.array([[k[1], k[2], k[3]] for k in knots], dtype=np.float32)
    kr = np.array([k[4] for k in knots], dtype=np.float32)

    def eval_curve(s):
        s_c = float(np.clip(s, 0.0, 1.0))
        # Catmull-Rom-like smooth cubic interpolation via piece-wise Hermite on knots
        i = int(np.searchsorted(ks, s_c, side="right")) - 1
        i = max(0, min(len(ks) - 2, i))
        t = (s_c - ks[i]) / max(1e-6, ks[i + 1] - ks[i])
        p0 = kp[max(0, i - 1)]
        p1 = kp[i]
        p2 = kp[i + 1]
        p3 = kp[min(len(ks) - 1, i + 2)]
        t2, t3 = t * t, t * t * t
        pos = 0.5 * (
            (2.0 * p1)
            + (-p0 + p2) * t
            + (2.0 * p0 - 5.0 * p1 + 4.0 * p2 - p3) * t2
            + (-p0 + 3.0 * p1 - 3.0 * p2 + p3) * t3
        )
        r = float(kr[i] * (1.0 - t) + kr[i + 1] * t)
        return pos.astype(np.float32), r

    def eval_tangent(s):
        p_a, _ = eval_curve(max(0.0, s - 0.015))
        p_b, _ = eval_curve(min(1.0, s + 0.015))
        t = p_b - p_a
        tl = float(np.linalg.norm(t))
        return (t / tl).astype(np.float32) if tl > 1e-6 else np.array([0.0, 1.0, 0.0], dtype=np.float32)

    def ring_pal(s):
        # Official alternating bands matching izayoi_official_02_preview_2k.png (ends in big creamy-white dome tip!)
        if s < 0.20:
            return 4  # ApronWhite waist base
        elif s < 0.39:
            return 3  # EarSage lower ring
        elif s < 0.57:
            return 4  # ApronWhite mid ring
        elif s < 0.76:
            return 3  # EarSage upper ring
        else:
            return 4  # ApronWhite big plush dome tip!

    def build_segment(s_start, s_end, joint_start=None, joint_end=None, n_rings=12, sides=12):
        """
        Builds a precision flush-stripe nested ball-and-socket segment (ZERO double-pinch, ZERO Z-fighting!):
          - Between `joint_start` and `joint_end` (the visible band): exact `1.000x` full radius, matching
            adjacent segments flush to 0.000m right at the color-ring boundary (`s = 0.39` & `s = 0.76`)!
          - Behind `joint_start` (`s_start .. joint_start`): tucked cleanly INSIDE parent at `0.91x` collar radius.
          - Past `joint_end` (`joint_end .. s_end`): smooth spherical ball core INSIDE child at `0.93x -> 0.48x`
            so even at max ±14° spring flex, the stretched outer side stays 100% bridged with ZERO gap!
        """
        s_vals = np.linspace(s_start, s_end, n_rings)
        extra = [0.20, 0.39, 0.57, 0.76]
        if joint_start is not None:
            extra.extend([joint_start - 0.004, joint_start])
        if joint_end is not None:
            extra.extend([joint_end, joint_end + 0.004])
        s_list = sorted(set([float(x) for x in s_vals] + [tr for tr in extra if s_start + 0.002 < tr < s_end - 0.002]))

        rings = []
        centers = []
        for sv in s_list:
            c, r = eval_curve(sv)
            t = eval_tangent(sv)
            ref = np.array([0.0, 0.0, 1.0], dtype=np.float32)
            u = np.cross(ref, t)
            if float(np.linalg.norm(u)) < 1e-3:
                u = np.cross(np.array([1.0, 0.0, 0.0], dtype=np.float32), t)
            u = (u / max(1e-6, float(np.linalg.norm(u)))).astype(np.float32)
            v = np.cross(t, u).astype(np.float32)

            scale_r = 1.0
            if joint_start is not None and sv < joint_start - 0.001:
                # Hidden internal collar tucked cleanly inside parent's outer wall (no co-planar Z-fight!)
                u_t = float(np.clip((joint_start - sv) / max(1e-4, joint_start - s_start), 0.0, 1.0))
                scale_r = 0.935 - 0.12 * u_t
            if joint_end is not None and sv > joint_end + 0.001:
                # Smooth spherical internal ball core bridging any bend gap inside child!
                u_t = float(np.clip((sv - joint_end) / max(1e-4, s_end - joint_end), 0.0, 1.0))
                scale_r = min(scale_r, 0.945 * math.sqrt(max(0.24, 1.0 - 0.72 * u_t * u_t)))

            rr = r * scale_r
            ring = []
            for k in range(sides):
                ang = 2.0 * math.pi * k / sides
                pt = c + u * (math.cos(ang) * rr) + v * (math.sin(ang) * rr * 0.96)
                ring.append(pt.astype(np.float32))
            rings.append(ring)
            centers.append(c)

        polys = []
        for ir in range(len(rings) - 1):
            smid = 0.5 * (s_list[ir] + s_list[ir + 1])
            # Color the hidden ball core with the parent's adjacent stripe so bending never flashes wrong color!
            if joint_end is not None and smid > joint_end:
                pal_idx = ring_pal(joint_end - 0.01)
            elif joint_start is not None and smid < joint_start:
                pal_idx = ring_pal(joint_start + 0.01)
            else:
                pal_idx = ring_pal(smid)
            su = swatch_uv(pal_idx)
            r0, r1 = rings[ir], rings[ir + 1]
            c_mid = 0.5 * (centers[ir] + centers[ir + 1])
            for k in range(sides):
                kn = (k + 1) % sides
                pts = [r0[k], r0[kn], r1[kn], r1[k]]
                out_dir = np.mean(pts, axis=0) - c_mid
                q = [p.copy() for p in msc._orient_face(pts, out_dir)]
                polys.append((q, [su.copy()] * 4))

        # Cap start & end cleanly
        t_start = eval_tangent(s_start)
        su_s = swatch_uv(ring_pal(joint_start + 0.01 if joint_start is not None else s_start))
        c_s = centers[0]
        for k in range(sides):
            kn = (k + 1) % sides
            tri = [p.copy() for p in msc._orient_face([c_s, rings[0][kn], rings[0][k]], -t_start)]
            polys.append((tri, [su_s.copy()] * 3))

        t_end = eval_tangent(s_end)
        su_e = swatch_uv(ring_pal(joint_end - 0.01 if joint_end is not None else s_end))
        c_e = centers[-1] + (t_end * 0.015 if joint_end is None else np.zeros(3, dtype=np.float32))
        for k in range(sides):
            kn = (k + 1) % sides
            tri = [p.copy() for p in msc._orient_face([c_e, rings[-1][k], rings[-1][kn]], t_end)]
            polys.append((tri, [su_e.copy()] * 3))

        return polys

    # Align joint pivots right at natural color-ring transitions (s=0.39 & s=0.76) with flush outer rims & hidden ball cores!
    p0, _ = eval_curve(0.00)
    p1, _ = eval_curve(0.39)
    p2, _ = eval_curve(0.76)
    p_tip, _ = eval_curve(1.00)

    return [
        {
            "polys_uv": build_segment(0.00, 0.48, joint_start=None, joint_end=0.39, n_rings=12, sides=12),
            "pivot_rh": p0,
            "tip_rh": (p1 - p0).astype(np.float32),
        },
        {
            "polys_uv": build_segment(0.31, 0.85, joint_start=0.39, joint_end=0.76, n_rings=13, sides=12),
            "pivot_rh": p1,
            "tip_rh": (p2 - p1).astype(np.float32),
        },
        {
            "polys_uv": build_segment(0.68, 1.00, joint_start=0.76, joint_end=None, n_rings=10, sides=12),
            "pivot_rh": p2,
            "tip_rh": (p_tip - p2).astype(np.float32),
        },
    ]


def build_slender_chibi_neck(y_bot=0.575, y_collar=0.618, y_top=0.730, r_bot=0.044, r_mid=0.037, z_ctr=0.006):
    """
    Sculpts KomatsuMidori / Kloa-grade slender chibi cylindrical neck (pure SkinIvory Swatch 0)
    plus Izayoi's official tiny crimson choker collar ribbon right at the neck base!
      - Clean +6.5cm visible neck gap between lowered shoulders (~0.625m) and chin (0.690m)
      - Top extends to y=0.730m inside Canonical_Head base (locks canonical body_h = 0.728m & prevents neck gaps when nodding!)
    """
    skin_uv = swatch_uv(0)
    red_uv = swatch_uv(9)
    gold_uv = swatch_uv(11)
    sides = 12

    # 1. Slender cylindrical chibi neck stalk (y_bot -> y_top)
    neck_levels = [
        (y_bot,    r_bot, r_bot * 0.96),
        (y_collar, r_mid, r_mid * 0.96),
        (0.678,    r_mid, r_mid * 0.96),
        (y_top,    r_mid * 0.96, r_mid * 0.92),
    ]
    rings = []
    centers = []
    for yv, rx, rz in neck_levels:
        c = np.array([0.0, yv, z_ctr], dtype=np.float32)
        ring = []
        for k in range(sides):
            ang = 2.0 * math.pi * k / sides
            ring.append(np.array([math.cos(ang) * rx, yv, z_ctr + math.sin(ang) * rz], dtype=np.float32))
        rings.append(ring)
        centers.append(c)

    polys = []
    for ir in range(len(rings) - 1):
        r0, r1 = rings[ir], rings[ir + 1]
        c_mid = 0.5 * (centers[ir] + centers[ir + 1])
        for k in range(sides):
            kn = (k + 1) % sides
            pts = [r0[k], r0[kn], r1[kn], r1[k]]
            out_dir = np.mean(pts, axis=0) - c_mid
            q = [p.copy() for p in msc._orient_face(pts, out_dir)]
            polys.append((q, [skin_uv.copy()] * 4))
    for k in range(sides):
        kn = (k + 1) % sides
        tri_t = [p.copy() for p in msc._orient_face([centers[-1], rings[-1][k], rings[-1][kn]], np.array([0.0, 1.0, 0.0], dtype=np.float32))]
        polys.append((tri_t, [skin_uv.copy()] * 3))

    # 2. Cute official crimson choker ribbon band right on lower neck (y = 0.630 .. 0.648)
    ch_rings = []
    for yv, rr in ((0.630, r_mid + 0.008), (0.646, r_mid + 0.008)):
        ch_rings.append([np.array([math.cos(2.0 * math.pi * k / sides) * rr, yv, z_ctr + math.sin(2.0 * math.pi * k / sides) * rr * 0.96], dtype=np.float32) for k in range(sides)])
    c_ch = np.array([0.0, 0.638, z_ctr], dtype=np.float32)
    for k in range(sides):
        kn = (k + 1) % sides
        pts = [ch_rings[0][k], ch_rings[0][kn], ch_rings[1][kn], ch_rings[1][k]]
        q = [p.copy() for p in msc._orient_face(pts, np.mean(pts, axis=0) - c_ch)]
        polys.append((q, [red_uv.copy()] * 4))
    # Tiny crimson bow knot bead on front of choker
    polys.extend(make_faceted_sphere_uv((0.0, 0.638, z_ctr + r_mid + 0.011), 0.015, 0.012, 0.010, pal_idx=9, lat=3, lon=6))
    # Gold jingle bell pendant hanging cleanly at kimono V-collar right below choker!
    polys.extend(make_faceted_sphere_uv((0.0, 0.592, 0.104), 0.024, 0.024, 0.022, pal_idx=11, lat=4, lon=8, band_pal=12))
    return polys


def build_upper_furisode_bell(p_shoulder, p_hand, side_sign):
    """
    Sculpts a bold, plump, flared upper kimono furisode sleeve bell sheathing the arm continuously
    from shoulder (`p_shoulder`) down to the wrist cuff right above her clay ball hand (`p_hand`):
      - side_sign = +1 (ArmL, char left / viewer right): SageSleeve outer + AntiqueGold hem stripe + ApronWhite inner lip
      - side_sign = -1 (ArmR, char right / viewer left): ApronWhite outer + AntiqueGold hem stripe + ForestGreen inner lip
    """
    outer_pal = 8 if side_sign > 0 else 4
    gold_pal = 11
    inner_pal = 4 if side_sign > 0 else 7

    axis = (p_hand - p_shoulder).astype(np.float32)
    arm_len = float(np.linalg.norm(axis))
    t_dir = axis / max(1e-5, arm_len)
    ref_z = np.array([0.0, 0.0, 1.0], dtype=np.float32)
    u_dir = np.cross(ref_z, t_dir)
    u_dir = (u_dir / max(1e-5, float(np.linalg.norm(u_dir)))).astype(np.float32)
    # Orient u_dir downward-outward so positive u is the lower furisode belly under the arm!
    if u_dir[1] > 0.0:
        u_dir = -u_dir
    v_dir = np.cross(t_dir, u_dir).astype(np.float32)  # front/back axis (~Z)

    # Ring specs along arm axis fraction s in [-0.08 .. 0.84] (ends cleanly just before chunky hand ball!)
    # (s, r_top, r_bot, r_z, pal_idx)
    ring_specs = [
        (-0.08, 0.048, 0.056, 0.062, outer_pal),  # tucked cleanly into shoulder
        ( 0.16, 0.058, 0.074, 0.074, outer_pal),
        ( 0.44, 0.068, 0.094, 0.088, outer_pal),  # generous flared kimono elbow
        ( 0.66, 0.074, 0.106, 0.098, gold_pal),   # crisp antique-gold kimono cuff stripe!
        ( 0.74, 0.077, 0.110, 0.102, outer_pal),  # cuff rim edge
        ( 0.83, 0.080, 0.114, 0.106, inner_pal),  # open flared furisode mouth lip
        ( 0.72, 0.046, 0.056, 0.054, inner_pal),  # recessed inner lining wall around wrist!
    ]
    sides = 12
    rings = []
    centers = []
    for s, rt, rb, rz, _ in ring_specs:
        c = p_shoulder + t_dir * (s * arm_len)
        ring = []
        for k in range(sides):
            ang = 2.0 * math.pi * k / sides
            cu, sv = math.cos(ang), math.sin(ang)
            # Asymmetric teardrop bell: fuller underside (`cu > 0`) for authentic Japanese furisode drape!
            ru = rb if cu >= 0.0 else rt
            pt = c + u_dir * (cu * ru) + v_dir * (sv * rz)
            ring.append(pt.astype(np.float32))
        rings.append(ring)
        centers.append(c)

    polys = []
    for ir in range(len(rings) - 1):
        pal = ring_specs[ir][4]
        su = swatch_uv(pal)
        r0, r1 = rings[ir], rings[ir + 1]
        c_mid = 0.5 * (centers[ir] + centers[ir + 1])
        is_inner_wall = (ir == len(rings) - 2)
        for k in range(sides):
            kn = (k + 1) % sides
            pts = [r0[k], r0[kn], r1[kn], r1[k]]
            out_dir = (c_mid - np.mean(pts, axis=0)) if is_inner_wall else (np.mean(pts, axis=0) - c_mid)
            q = [p.copy() for p in msc._orient_face(pts, out_dir)]
            polys.append((q, [su.copy()] * 4))

    # Cap tucked shoulder root cleanly
    su_s = swatch_uv(outer_pal)
    for k in range(sides):
        kn = (k + 1) % sides
        tri = [p.copy() for p in msc._orient_face([centers[0], rings[0][kn], rings[0][k]], -t_dir)]
        polys.append((tri, [su_s.copy()] * 3))
    return polys


def build_hanging_furisode_drape(p_shoulder, p_hand, side_sign):
    """
    Sculpts Izayoi's iconic LARGE billowing hanging furisode sleeve pouch (`Part_SleeveL` / `Part_SleeveR`)
    attached DIRECTLY to the underside of her arm (`ArmLPivot` / `ArmRPivot`) for PixelSpringBone cloth physics!
      - Top tucks deeply inside the upper sleeve bell (`y ~ 0.515, z ~ +0.024`) -> ZERO gap during arm swing!
      - Flares boldly outward (`|x|` up to `~0.338m`) and downward (`y` down to `~0.175m`, safely above floor/boots!)
      - Rich 2-tier scalloped kimono silhouette + crisp double AntiqueGold hem stripes + contrasting inner fold!
    """
    outer_pal = 8 if side_sign > 0 else 4
    gold_pal = 11
    lining_pal = 7 if side_sign > 0 else 5  # ForestGreen deep shade on left / LaceCream soft lining on right
    trim_accent_pal = 7 if side_sign < 0 else 7

    # Pivot sits cleanly inside the lower-mid arm sleeve so spring rotation swings naturally like real fabric!
    piv_x = float(0.45 * p_shoulder[0] + 0.55 * p_hand[0])
    piv_y = float(0.42 * p_shoulder[1] + 0.58 * p_hand[1] - 0.012)
    piv_z = float(0.50 * p_shoulder[2] + 0.50 * p_hand[2] - 0.004)
    pivot_rh = np.array([piv_x, piv_y, piv_z], dtype=np.float32)

    # Cross-section ribbons from tucked arm-root (top) down to billowing lower furisode corner (bottom):
    # (x_inner_abs, x_outer_abs, y, z_center, half_z_thick, pal_for_band_below)
    levels = [
        (0.148, 0.246, piv_y + 0.028, piv_z + 0.002, 0.064, outer_pal),  # deeply nested inside upper sleeve bell!
        (0.154, 0.280, piv_y - 0.022, piv_z - 0.006, 0.072, outer_pal),  # wide shoulder-to-elbow sweep
        (0.164, 0.312, piv_y - 0.082, piv_z - 0.015, 0.074, outer_pal),  # bold mid-furisode flare!
        (0.168, 0.328, piv_y - 0.122, piv_z - 0.020, 0.070, gold_pal),   # 1st bold AntiqueGold trim stripe!
        (0.170, 0.334, piv_y - 0.148, piv_z - 0.022, 0.068, outer_pal),  # stepped tier tuck (official art silhouette!)
        (0.166, 0.318, piv_y - 0.188, piv_z - 0.024, 0.060, outer_pal),  # graceful lower furisode wave
        (0.162, 0.338, piv_y - 0.232, piv_z - 0.026, 0.052, gold_pal),   # 2nd bold AntiqueGold lower hem band!
        (0.160, 0.332, piv_y - 0.256, piv_z - 0.026, 0.044, lining_pal), # plush folded furisode lower hem lip!
        (0.168, 0.305, piv_y - 0.276, piv_z - 0.024, 0.024, trim_accent_pal),  # rounded closed cloth bottom hem (clears boots/floor!)
    ]
    sides = 12
    rings = []
    centers = []
    for xi, xo, yv, zc, hz, _ in levels:
        xc = 0.5 * (xi + xo) * side_sign
        rx = 0.5 * (xo - xi)
        c = np.array([xc, yv, zc], dtype=np.float32)
        ring = []
        for k in range(sides):
            ang = 2.0 * math.pi * k / sides
            ca, sa = math.cos(ang), math.sin(ang)
            # Soft squircle-oval cloth cross-section (thick & plump, never sharp razor edge!)
            sq_x = math.copysign(abs(ca) ** 0.78, ca)
            sq_z = math.copysign(abs(sa) ** 0.84, sa)
            # Subtle gentle vertical kimono pleat wave along front/back faces
            pleat = 0.008 * math.sin(ang * 3.0)
            pt = np.array([xc + sq_x * rx, yv, zc + sq_z * hz + pleat], dtype=np.float32)
            ring.append(pt)
        rings.append(ring)
        centers.append(c)

    polys = []
    for ir in range(len(rings) - 1):
        pal = levels[ir][5]
        su = swatch_uv(pal)
        r0, r1 = rings[ir], rings[ir + 1]
        c_mid = 0.5 * (centers[ir] + centers[ir + 1])
        for k in range(sides):
            kn = (k + 1) % sides
            pts = [r0[k], r0[kn], r1[kn], r1[k]]
            out_dir = np.mean(pts, axis=0) - c_mid
            q = [p.copy() for p in msc._orient_face(pts, out_dir)]
            polys.append((q, [su.copy()] * 4))

    # Close top & bottom cleanly
    su_top = swatch_uv(outer_pal)
    su_bot = swatch_uv(lining_pal)
    for k in range(sides):
        kn = (k + 1) % sides
        tri_t = [p.copy() for p in msc._orient_face([centers[0], rings[0][k], rings[0][kn]], np.array([0.0, 1.0, 0.0], dtype=np.float32))]
        polys.append((tri_t, [su_top.copy()] * 3))
        tri_b = [p.copy() for p in msc._orient_face([centers[-1], rings[-1][kn], rings[-1][k]], np.array([0.0, -1.0, 0.0], dtype=np.float32))]
        polys.append((tri_b, [su_bot.copy()] * 3))

    tip_rh = (centers[-1] - pivot_rh).astype(np.float32)
    return {
        "polys_uv": polys,
        "pivot_rh": pivot_rh,
        "tip_rh": tip_rh,
    }


def build_quantized_palette_atlas(tex_pil, V, UV, faces, face_uvs, comp_face_ids, out_path):
    """
    Builds the 1024x1024 FilterMode.Point palette-locked texture:
      - x=[0..63]: pure Swatch 0 SkinIvory (for _Shared/Canonical_Head.obj!)
      - x=[64..127]: 16 pure swatches (4px columns each) for solid/extruded parts & apron override
      - x=[128..1023]: per-island restricted-palette pixel-quantized clean toon atlas!
    """
    atlas = np.zeros((ATLAS_H, ATLAS_W, 3), dtype=np.uint8)
    atlas[:, 0:64, :] = IZAYOI_PALETTE[0][1]
    for idx, (_, rgb) in enumerate(IZAYOI_PALETTE):
        x0 = 64 + idx * 4
        atlas[:, x0:x0 + 4, :] = rgb

    src = np.array(tex_pil.resize((UV_RIGHT_W, ATLAS_H), Image.LANCZOS), dtype=np.float32)
    R, G, B = src[:, :, 0], src[:, :, 1], src[:, :, 2]
    lum = (R + G + B) / 3.0

    def make_uv_mask_from_fids(fid_list, dilate_iters=3):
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

    mask_ears = make_uv_mask_from_fids(comp_face_ids[10] + comp_face_ids[11], dilate_iters=4)
    mask_tail = make_uv_mask_from_fids(comp_face_ids[8], dilate_iters=4)
    mask_legs = make_uv_mask_from_fids(comp_face_ids[3] + comp_face_ids[4], dilate_iters=4)
    mask_wakizashi = make_uv_mask_from_fids(comp_face_ids[12], dilate_iters=3)
    mask_hang_l = make_uv_mask_from_fids(comp_face_ids[6], dilate_iters=3)  # Left sage-green hanging furisode tail
    mask_hang_r = make_uv_mask_from_fids(comp_face_ids[7], dilate_iters=3)  # Right crisp white hanging furisode tail

    # Bare skin strictly restricted to neck (y>0.68, |x|<0.065) and chunky hands (|x|>0.235, y in [0.34..0.52])!
    bare_skin_fids = []
    chest_bodice_fids = []
    for fi in comp_face_ids[0]:
        ctr = V[faces[fi]].mean(axis=0)
        in_neck = (ctr[1] > 0.675 and abs(ctr[0]) < 0.065)
        in_hand = (abs(ctr[0]) > 0.232 and 0.34 <= ctr[1] <= 0.505)
        if in_neck or in_hand:
            bare_skin_fids.append(fi)
        if 0.535 <= ctr[1] <= 0.675 and abs(ctr[0]) < 0.095 and ctr[2] > 0.015:
            chest_bodice_fids.append(fi)
    mask_bare_skin = make_uv_mask_from_fids(bare_skin_fids, dilate_iters=2)
    mask_chest_bodice = make_uv_mask_from_fids(chest_bodice_fids, dilate_iters=1)

    q = np.empty((ATLAS_H, UV_RIGHT_W, 3), dtype=np.uint8)
    pal_rgb = np.array([rgb for _, rgb in IZAYOI_PALETTE], dtype=np.uint8)

    # Default crisp creamy ApronWhite for white sleeve, shoulder frills, collar, and apron!
    q[:, :] = pal_rgb[4]

    # --- General Torso & Sleeves clean toon rules ---
    is_red_hi = (R > 118) & (G < 82) & (B < 86) & ((R - G) > 42)
    is_red_lo = (~is_red_hi) & (R > 82) & (G < 68) & (B < 72) & ((R - G) > 30)
    is_gold   = (~is_red_hi) & (~is_red_lo) & (R > 142) & (G > 100) & (B < 118) & ((R - G) >= 16) & ((R - B) > 52) & (lum < 215)
    is_forest = (~is_red_hi) & (~is_red_lo) & (~is_gold) & (G > R + 6) & (lum < 118)
    is_forest_dark = is_forest & (lum < 62)
    is_sage   = (~is_red_hi) & (~is_red_lo) & (~is_gold) & (~is_forest) & (G >= R - 10) & (G > B + 16) & (lum < 192) & (lum >= 98)
    is_brown  = (~is_red_hi) & (~is_red_lo) & (~is_gold) & (~is_forest) & (~is_sage) & (lum < 110)
    is_skin   = mask_bare_skin & (~is_red_hi) & (~is_red_lo) & (~is_gold) & (~is_forest) & (~is_sage) & (R > 175) & (G > 140) & ((R - B) > 22)

    q[is_brown]       = pal_rgb[13]  # BootBrown
    q[is_sage]        = pal_rgb[8]   # SageSleeve
    q[is_forest]      = pal_rgb[6]   # ForestGreen
    q[is_forest_dark] = pal_rgb[7]   # ForestDark
    q[is_gold]        = pal_rgb[11]  # AntiqueGold
    q[is_red_lo]      = pal_rgb[10]  # CrimsonDark
    q[is_red_hi]      = pal_rgb[9]   # CrimsonRed
    q[is_skin]        = pal_rgb[0]   # SkinIvory (STRICTLY hands & neck only!)

    # Deepen upper chest kimono bodice green pixels from medium sage -> official rich ForestGreen (matching skirt & Candidate B!)
    bodice_green = mask_chest_bodice & (is_sage | is_forest)
    q[bodice_green] = pal_rgb[6]

    # --- Hanging Furisode Sleeve Tails (cid=6 Left Sage-Green, cid=7 Right Crisp White) ---
    hang_l_gold  = mask_hang_l & is_gold
    hang_l_white = mask_hang_l & (~hang_l_gold) & (lum > 196)
    hang_l_sage  = mask_hang_l & (~hang_l_gold) & (~hang_l_white)
    q[hang_l_sage]  = pal_rgb[8]   # SageSleeve
    q[hang_l_white] = pal_rgb[4]   # ApronWhite inner cuff
    q[hang_l_gold]  = pal_rgb[11]  # AntiqueGold trim stripe

    hang_r_gold   = mask_hang_r & is_gold
    hang_r_forest = mask_hang_r & (~hang_r_gold) & (lum < 135)
    hang_r_white  = mask_hang_r & (~hang_r_gold) & (~hang_r_forest)
    q[hang_r_white]  = pal_rgb[4]   # Pure crisp ApronWhite right furisode tail!
    q[hang_r_forest] = pal_rgb[6]   # ForestGreen inner cuff lining
    q[hang_r_gold]   = pal_rgb[11]  # AntiqueGold trim stripe

    # --- Short Chest/Waist Wakizashi (cid=12): crisp white/red hilt + antique gold guard + dark lacquer scabbard ---
    waki_red   = mask_wakizashi & (R > 125) & ((R - G) > 35)
    waki_gold  = mask_wakizashi & (~waki_red) & (R > 130) & (G > 95) & ((R - B) > 40)
    waki_white = mask_wakizashi & (~waki_red) & (~waki_gold) & (lum > 180)
    waki_dark  = mask_wakizashi & (~waki_red) & (~waki_gold) & (~waki_white)
    q[waki_dark]  = pal_rgb[14]  # BootSoleDark lacquer scabbard
    q[waki_white] = pal_rgb[4]   # White hilt diamond wrap
    q[waki_gold]  = pal_rgb[11]  # AntiqueGold fittings
    q[waki_red]   = pal_rgb[9]   # CrimsonRed hilt diamond core

    # --- Albino Raccoon Ears (cid=10, 11): STRICTLY {ApronWhite (4) inner, EarSage (3) outer} ---
    ear_white = mask_ears & (lum > 208) & ((G - R) < 8)
    ear_sage  = mask_ears & (~ear_white)
    q[ear_sage]  = pal_rgb[3]  # EarSage outer rim
    q[ear_white] = pal_rgb[4]  # ApronWhite inner ear

    # --- Giant Striped Raccoon Tail (cid=8): STRICTLY crisp alternating {ApronWhite (4), EarSage (3)} bands! ---
    tail_cream = mask_tail & (lum > 192) & ((R - G) > -4)
    tail_sage  = mask_tail & (~tail_cream)
    q[tail_sage]  = pal_rgb[3]  # EarSage green ring
    q[tail_cream] = pal_rgb[4]  # ApronWhite cream ring

    # --- Legs + Socks + Chunky Lace-Up Boots (cid=3, 4): STRICTLY {ApronWhite, BootBrown, BootSoleDark} ---
    # (Bare wire-stick thighs above sock cuff use solid Swatch 0 SkinIvory!)
    leg_sole = mask_legs & (lum < 58)
    leg_boot = mask_legs & (lum >= 58) & (lum < 142)
    leg_sock = mask_legs & (~leg_sole) & (~leg_boot)
    q[leg_sock] = pal_rgb[4]   # Crisp white ruffled sock cuff!
    q[leg_boot] = pal_rgb[13]  # BootBrown
    q[leg_sole] = pal_rgb[14]  # BootSoleDark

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


def clip_uv_mesh_by_plane_with_caps(polys_uv, n_out, d_val, cap_swatch_idx=4, cap_tuck_depth=0.024):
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


def slice_uv_polys_into_chain(polys_uv, root_pivot_rh, cut_planes, overlap_depth=0.045, cap_swatch_idx=4):
    """Slices a UV-preserving polygon list into a multi-segment PixelSpringBone chain with tucked overlap caps!"""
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
            pa, ua = clip_poly_uv_halfspace(pts, uvs, n_u, d_val, keep_le=True)
            if pa:
                seg_a.append((pa, ua))
            pb, ub = clip_poly_uv_halfspace(pts, uvs, n_u, d_overlap, keep_le=False)
            if pb:
                seg_b.append((pb, ub))
            for p in pts:
                if abs(float(np.dot(p, n_u) - d_val)) < 0.035:
                    cut_pts.append(p)

        next_pivot = np.mean(cut_pts, axis=0).astype(np.float32) if cut_pts else (cur_pivot + n_u * 0.14)
        # Close segment A cut boundary cleanly with cap_swatch_idx if desired, and keep segment B overlapping inside A!
        segs.append({
            "polys_uv": seg_a,
            "pivot_rh": cur_pivot.copy(),
            "tip_rh": (next_pivot - cur_pivot).astype(np.float32),
        })
        cur_pivot = next_pivot
        rem = seg_b

    # Final segment
    if rem:
        all_p = np.array([p for pts, _ in rem for p in pts], dtype=np.float32)
        dists = np.linalg.norm(all_p - cur_pivot[None, :], axis=1)
        far_pts = all_p[dists >= float(dists.max()) - 0.06]
        far_ctr = far_pts.mean(axis=0) if len(far_pts) else all_p.mean(axis=0)
        tip_rh = (far_ctr - cur_pivot).astype(np.float32)
    else:
        tip_rh = np.array([0.0, -0.12, 0.0], dtype=np.float32)

    segs.append({
        "polys_uv": rem,
        "pivot_rh": cur_pivot.copy(),
        "tip_rh": tip_rh,
    })
    return segs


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

    lines = ["# Chu2uDungeon Izayoi UV-Preserving 16-Color Quantized Part\n"]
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


def process_izayoi(
    obj_path,
    tex_path,
    out_dir,
    raw_height=1.250,
    body_scale_y=1.060,
    torso_scale_x=0.835,
    hair_scale_z=1.220,
    canonical_z_off=-0.044,
):
    os.makedirs(out_dir, exist_ok=True)
    V_raw, UV, faces, face_uvs = load_obj(obj_path)
    tex_pil = Image.open(tex_path).convert("RGB")
    tex = np.array(tex_pil)

    V, _ = transform_raw_to_unity(V_raw, raw_height)
    comps, vert_to_comp = find_connected_components(len(V), faces)
    comp_face_ids = defaultdict(list)
    for fi, fa in enumerate(faces):
        comp_face_ids[vert_to_comp[fa[0]]].append(fi)

    # Center strictly on X=0 using symmetric legs (cid=3 Right, cid=4 Left)
    spine_x = 0.5 * (float(V[comps[3], 0].mean()) + float(V[comps[4], 0].mean()))
    V[:, 0] -= spine_x

    # Build 1024x1024 UV-preserving 16-color quantized atlas PNG!
    pal_path = os.path.join(out_dir, "Tex_Izayoi_Palette.png")
    build_quantized_palette_atlas(tex_pil, V, UV, faces, face_uvs, comp_face_ids, pal_path)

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
    white_uv = swatch_uv(4)
    skin_uv = swatch_uv(0)

    # -------------------------------------------------------------------------
    # 1. CID 0 (Torso + Wide Kimono Sleeves + Hands + Skirt + Apron):
    #    FIX APRON GREEN BLEED/CLIP: every front apron face inside the rounded
    #    apron oval (y_apron_bot(x) <= y <= 0.515, |x| <= 0.125, z > 0.145)
    #    is forced cleanly to spotless ApronWhite (Swatch 4) and gently lifted
    #    forward (+0.008m) where the lower apron bowl dipped inward!
    # -------------------------------------------------------------------------
    cid0_cuttable, cid0_torso_only = [], []
    apron_fixed_count = 0
    for fi in comp_face_ids[0]:
        fa = faces[fi]
        fuv = face_uvs[fi]
        pts = [V[vi].copy() for vi in fa]
        ctr = np.mean(pts, axis=0)
        fr, fg, fb = [float(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]

        # Check front ruffled apron region!
        y_apron_bot = 0.324 + 2.45 * (ctr[0] ** 2)
        in_apron_bowl = (
            abs(ctr[0]) <= 0.128
            and y_apron_bot <= ctr[1] <= 0.518
            and ctr[2] > 0.138
            and not is_crimson(fr, fg, fb)
            and not is_gold_rgb(fr, fg, fb)
        )
        if in_apron_bowl:
            # Force spotless crisp ApronWhite & smooth any depressed lower-bowl dip gently outward (+Z)!
            for p in pts:
                if 0.330 <= p[1] <= 0.420 and abs(p[0]) <= 0.115 and p[2] > 0.150:
                    p[2] += 0.014
            uvs = [white_uv.copy() for _ in fa]
            apron_fixed_count += 1
        elif abs(ctr[0]) > 0.242 and 0.345 <= ctr[1] <= 0.505:
            # Chunky rounded clay ball hands -> pure crisp SkinIvory!
            uvs = [skin_uv.copy() for _ in fa]
        else:
            uvs = [remap_tripo_uv(UV[ti]) for ti in fuv]

        if ctr[1] < 0.340 or ctr[1] > 0.650:
            cid0_torso_only.append((pts, uvs))
        else:
            cid0_cuttable.append((pts, uvs))

    print(f"  [ApronFix] Cleaned {apron_fixed_count} front apron faces -> spotless ApronWhite!")

    # Oblique shoulder cut planes separating Torso cleanly from wide asymmetric sleeves (ArmL +X, ArmR -X)!
    n_armL = np.array([ 0.9487, 0.3162, 0.0], dtype=np.float32)
    n_armR = np.array([-0.9487, 0.3162, 0.0], dtype=np.float32)
    d_arm = 0.3180

    torso_tmp, armL_uv, armL_cut_ctr = clip_uv_mesh_by_plane_with_caps(cid0_cuttable, n_armL, d_arm, cap_swatch_idx=8, cap_tuck_depth=0.024)
    torso_uv, armR_uv, armR_cut_ctr = clip_uv_mesh_by_plane_with_caps(torso_tmp, n_armR, d_arm, cap_swatch_idx=4, cap_tuck_depth=0.024)
    part_polys["Torso"].extend(cid0_torso_only)
    part_polys["Torso"].extend(torso_uv)
    part_polys["ArmL"].extend(armL_uv)
    part_polys["ArmR"].extend(armR_uv)

    # -------------------------------------------------------------------------
    # 2. CID 1 (Main Hair + Bangs): warm creamy yellow-green with subtle olive underside!
    # -------------------------------------------------------------------------
    for fi in comp_face_ids[1]:
        fa = faces[fi]
        pts = [V[vi].copy() for vi in fa]
        fr, fg, fb = [float(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
        lum = (fr + fg + fb) / 3.0
        pal = 2 if (lum < 152 or fg < 176) else 1  # HairLimeShade vs HairLime
        su = swatch_uv(pal)
        part_polys["Hair"].append((pts, [su.copy() for _ in pts]))

    # -------------------------------------------------------------------------
    # 3. Remaining Connected Islands (cid = 2..35)
    # -------------------------------------------------------------------------
    for cid, info in island_info.items():
        if cid in (0, 1):
            continue
        ymin, ymax, yc = info["ymin"], info["ymax"], info["yc"]
        xc, zc = info["xc"], info["zc"]
        r, g, b = [float(x) for x in info["rgb"]]
        fids = info["fids"]

        # DROP Raw Tripo Head Skull (cid=9) -> replaced by _Shared/Canonical_Head + Canonical_FacePlate!
        if cid == 9:
            continue

        # Right Low Side Ponytail (cid=2, character's RIGHT = -X -> TwinTailR!)
        if cid == 2:
            for fi in fids:
                pts = [V[vi].copy() for vi in faces[fi]]
                fr, fg, fb = [float(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
                lum = (fr + fg + fb) / 3.0
                pal = 2 if (lum < 152 or fg < 176) else 1
                su = swatch_uv(pal)
                part_polys["TwinTailR"].append((pts, [su.copy() for _ in pts]))
            continue

        # Symmetric Legs + White Socks + Chunky Boots (cid=3 Right, cid=4 Left)
        if cid in (3, 4):
            lkey = "LegR" if xc < 0 else "LegL"
            for fi in fids:
                fa = faces[fi]
                fuv = face_uvs[fi]
                pts = [V[vi].copy() for vi in fa]
                # Ensure leg top tucks neatly inside pleated skirt
                for p in pts:
                    if p[1] > 0.345:
                        p[1] = 0.345
                ctr = np.mean(pts, axis=0)
                if ctr[1] >= 0.215:
                    uvs = [skin_uv.copy() for _ in fa]  # Pure bare wire-stick leg!
                else:
                    uvs = [remap_tripo_uv(UV[ti]) for ti in fuv]  # Crisp white sock cuff + chunky brown boot!
                part_polys[lkey].append((pts, uvs))
            continue

        # White Ruffled Maid Lace Headband (cid=5) -> HeadAcc
        if cid == 5:
            for fi in fids:
                pts = [V[vi].copy() for vi in faces[fi]]
                part_polys["HeadAcc"].append((pts, [white_uv.copy() for _ in pts]))
            continue

        # DROP Tripo's detached flat back-flaps (cid=6 & cid=7 sat behind her back at z=-0.24..-0.05!)
        # Replaced by structurally-attached enlarged upper kimono sleeve bells + spring-rigged hanging furisode drapes (`SleeveL` / `SleeveR`)!
        if cid in (6, 7):
            continue

        # DROP Tripo's flat sideways pancake tail (cid=8) -> replaced by bespoke sculpted 3D S-curved 3-seg raccoon tail!
        if cid == 8:
            continue

        # Symmetric Albino Raccoon Ears (cid=10 Right -> EarR, cid=11 Left -> EarL)
        if cid in (10, 11):
            ekey = "EarR" if xc < 0 else "EarL"
            for fi in fids:
                fa = faces[fi]
                fuv = face_uvs[fi]
                pts = [V[vi].copy() for vi in fa]
                uvs = [remap_tripo_uv(UV[ti]) for ti in fuv]
                part_polys[ekey].append((pts, uvs))
            continue

        # Right Ponytail Gold Bell (cid=14) & Crimson Ponytail Bow (cid=24) -> HeadAcc
        if cid in (14, 24) or ymin >= 0.85:
            pal = 9 if is_crimson(r, g, b) else 11
            su = swatch_uv(pal)
            for fi in fids:
                pts = [V[vi].copy() for vi in faces[fi]]
                part_polys["HeadAcc"].append((pts, [su.copy() for _ in pts]))
            continue

        # Boot Crisscross Laces (cid=16..19, 21..22, 32, 35: ymax <= 0.20) -> LegL / LegR
        if ymax <= 0.20:
            lkey = "LegR" if xc < 0 else "LegL"
            su = swatch_uv(5)  # LaceCream
            for fi in fids:
                pts = [V[vi].copy() for vi in faces[fi]]
                part_polys[lkey].append((pts, [su.copy() for _ in pts]))
            continue

        # Short Wakizashi (cid=12) -> Torso (preserve crisp quantized hilt/scabbard UVs!)
        if cid == 12:
            for fi in fids:
                fa = faces[fi]
                fuv = face_uvs[fi]
                pts = [V[vi].copy() for vi in fa]
                uvs = [remap_tripo_uv(UV[ti]) for ti in fuv]
                part_polys["Torso"].append((pts, uvs))
            continue

        # All remaining waist/back ornaments (crimson front/back bows, wakizashi gold square guard, red waist knot, gold diamond charms, scabbard cap)
        if is_crimson(r, g, b):
            pal = 9
        elif is_gold_rgb(r, g, b):
            pal = 11
        else:
            pal = 14 if (r + g + b) / 3.0 < 120 else 11
        su = swatch_uv(pal)
        for fi in fids:
            pts = [V[vi].copy() for vi in faces[fi]]
            part_polys["Torso"].append((pts, [su.copy() for _ in pts]))

    # =========================================================================
    # SOP v3.1 DOWNSTREAM OVERHEAD PROPORTION ADAPTATION
    #   Target Canonical Box (KomatsuMidori):
    #     hair_top_y = 1.182 [1.13..1.23], chin_y = 0.675 [0.63..0.71],
    #     hair_w = 0.684 [0.63..0.74], body_h = 0.728 [0.67..0.76],
    #     leg_h = 0.362 [0.32..0.40], boot_w = 0.165 [0.14..0.19],
    #     headw_over_bodyw = 1.839 [1.65..2.02]!
    # =========================================================================
    chin_y = 0.690
    head_pivot_y = chin_y

    # 1. Calibrate Torso & Arms vertically to KomatsuMidori / Kloa golden shoulder height (`shoulder_ymax ~ 0.625m`, `arm_y ~ 0.530m`),
    #    creating a clean +6.5cm slender visible neck gap between kimono collar and chin (ZERO hunched shoulders!)
    torso_y_scale = 0.870
    torso_y_offset = 0.036

    def xform_torso_pt(p):
        nx = p[0] * torso_scale_x
        ny = p[1] * torso_y_scale + torso_y_offset
        # Keep raw Tripo high-shoulder ruffles / old neck stub cleanly below collar ceiling (`<= 0.624m`)
        # so our sculpted Komatsu/Kloa-grade slender chibi neck shines cleanly!
        if ny > 0.624:
            ny = 0.624 - (ny - 0.624) * 0.10
        return np.array([nx, ny, p[2]], dtype=np.float32)

    part_polys["Torso"] = [([xform_torso_pt(p) for p in pts], uvs) for pts, uvs in part_polys["Torso"]]
    # Add sculpted slender chibi neck (y=0.575..0.730m) + official crimson choker ribbon + gold collar bell!
    part_polys["Torso"].extend(build_slender_chibi_neck(y_bot=0.575, y_collar=0.618, y_top=0.730))

    arm_sx = 0.96
    for akey, cut_x in (("ArmL", float(armL_cut_ctr[0])), ("ArmR", float(armR_cut_ctr[0]))):
        anchor_x = cut_x * torso_scale_x
        part_polys[akey] = [
            ([np.array([anchor_x + (p[0] - cut_x) * arm_sx, p[1] * torso_y_scale + torso_y_offset, p[2]], dtype=np.float32) for p in pts], uvs)
            for pts, uvs in part_polys[akey]
        ]
    armL_cut_ctr = np.array([armL_cut_ctr[0] * torso_scale_x, armL_cut_ctr[1] * torso_y_scale + torso_y_offset, armL_cut_ctr[2]], dtype=np.float32)
    armR_cut_ctr = np.array([armR_cut_ctr[0] * torso_scale_x, armR_cut_ctr[1] * torso_y_scale + torso_y_offset, armR_cut_ctr[2]], dtype=np.float32)

    leg_sy = 1.075  # 0.330 * 1.075 = 0.355m (right on target 0.362m [0.32..0.40]!)
    leg_sx = 0.965  # 0.172 * 0.965 = 0.166m (right on target boot_w 0.165m [0.14..0.19]!)
    for lkey in ("LegL", "LegR"):
        part_polys[lkey] = [
            ([np.array([p[0] * leg_sx, p[1] * leg_sy, p[2]], dtype=np.float32) for p in pts], uvs)
            for pts, uvs in part_polys[lkey]
        ]

    # Build bespoke sculpted 3D-round S-curved 3-segment raccoon tail anchored cleanly at center-back waist!
    tail_segs = build_sculpted_3d_raccoon_tail()

    # 2. Wrap Hair + HeadAcc + Raccoon Ears + Right Side Ponytail around _Shared/Canonical_Head!
    hair_pts_all = np.array([p for pts, _ in part_polys["Hair"] for p in pts], dtype=np.float32)
    raw_hair_top = float(hair_pts_all[:, 1].max())
    raw_hair_bot = float(hair_pts_all[:, 1].min())
    raw_hair_w = float(hair_pts_all[:, 0].max() - hair_pts_all[:, 0].min())

    target_hair_top = 1.214  # Right inside [1.13..1.23] with chin_y=0.690 (+6.5cm clean slender neck!)
    target_hair_w = 0.706    # Right in middle of [0.63..0.74] -> headw/bodyw ~ 1.79x!
    hx_scale = target_hair_w / max(1e-5, raw_hair_w)
    hy_scale = (target_hair_top - (chin_y - 0.036)) / max(1e-5, raw_hair_top - raw_hair_bot)
    hz_scale = hair_scale_z
    hair_z_shift = -0.022

    head_ctr = np.array([0.0, chin_y + 0.221, 0.004], dtype=np.float32)
    clear_radii = np.array([0.244, 0.242, 0.236], dtype=np.float32)

    def xform_head_pt(p, enforce_skull_wrap=False, tuck_front_bangs=False):
        nx = p[0] * hx_scale
        ny = (chin_y - 0.036) + (p[1] - raw_hair_bot) * hy_scale
        if p[2] > 0.05:
            nz = 0.05 * hz_scale + (p[2] - 0.05) * 0.94 + hair_z_shift
        else:
            nz = p[2] * hz_scale + hair_z_shift
            # Plush round back-of-head occiput dome puff (eliminates flat side profile!)
            back_t = float(np.clip((0.05 - p[2]) / 0.22, 0.0, 1.0))
            nz -= 0.055 * back_t
            ny += 0.012 * back_t * float(np.clip((p[1] - 0.85) / 0.30, 0.0, 1.0))
        pt = np.array([nx, ny, nz], dtype=np.float32)
        if enforce_skull_wrap:
            in_face_window = (abs(pt[0]) < 0.125 and (chin_y - 0.01) <= pt[1] <= (chin_y + 0.205) and pt[2] > 0.165)
            if not in_face_window:
                d = pt - head_ctr
                norm_r = float(np.sqrt((d[0] / clear_radii[0]) ** 2 + (d[1] / clear_radii[1]) ** 2 + (d[2] / clear_radii[2]) ** 2))
                if 0.15 < norm_r < 1.0:
                    pt = head_ctr + d * (1.0 / norm_r)
        if tuck_front_bangs and pt[2] > 0.242 and abs(pt[0]) < 0.23 and pt[1] < 1.15:
            # Close-fitting forehead bangs (+1.0..2.2cm over Canonical_FacePlate -> zero hat-brim shadow!)
            pt[2] = 0.242 + (pt[2] - 0.242) * 0.26
        return pt

    part_polys["Hair"] = [([xform_head_pt(p, enforce_skull_wrap=True, tuck_front_bangs=True) for p in pts], uvs) for pts, uvs in part_polys["Hair"]]
    for acc_key in ("HeadAcc", "EarL", "EarR", "TwinTailR"):
        part_polys[acc_key] = [([xform_head_pt(p, enforce_skull_wrap=False, tuck_front_bangs=False) for p in pts], uvs) for pts, uvs in part_polys[acc_key]]

    # Thicken white maid headband slightly in Z so it reads plump & solid in side profile!
    ha_pts = np.array([p for pts, _ in part_polys["HeadAcc"] for p in pts if p[1] > 1.05], dtype=np.float32)
    if len(ha_pts):
        hb_zc = float(ha_pts[:, 2].mean())
        for pts, _ in part_polys["HeadAcc"]:
            if np.mean([p[1] for p in pts]) > 1.04:
                for p in pts:
                    p[2] = hb_zc + (p[2] - hb_zc) * 1.38

    # 3. Compute exact anatomical pivots in RH world space
    def poly_bounds_uv(plist):
        arr = np.array([p for pts, _ in plist for p in pts], dtype=np.float32)
        return arr.min(axis=0), arr.max(axis=0), arr.mean(axis=0), arr

    t_min, t_max, _, _ = poly_bounds_uv(part_polys["Torso"])
    ll_min, ll_max, ll_avg, _ = poly_bounds_uv(part_polys["LegL"])
    lr_min, lr_max, lr_avg, _ = poly_bounds_uv(part_polys["LegR"])

    # Compute exact hand ball centers for HandLSocket / HandRSocket (right at the chunky clay hands!)
    def find_hand_center(plist, side_sign):
        _, _, _, arr = poly_bounds_uv(plist)
        outer = arr[side_sign * arr[:, 0] >= float((side_sign * arr[:, 0]).max()) - 0.085]
        outer = outer[outer[:, 1] >= 0.34]
        return outer.mean(axis=0) if len(outer) else arr.mean(axis=0)

    handL_world = find_hand_center(part_polys["ArmL"], +1.0)
    handR_world = find_hand_center(part_polys["ArmR"], -1.0)

    # Structurally weld enlarged flared upper kimono furisode bells directly onto ArmL & ArmR
    # AND sculpt large billowing spring-rigged hanging furisode drapes (`SleeveL`, `SleeveR`) beneath each arm!
    p_armL_pre = np.array([float(armL_cut_ctr[0]), float(armL_cut_ctr[1] + 0.015), float(armL_cut_ctr[2])], dtype=np.float32)
    p_armR_pre = np.array([float(armR_cut_ctr[0]), float(armR_cut_ctr[1] + 0.015), float(armR_cut_ctr[2])], dtype=np.float32)
    part_polys["ArmL"].extend(build_upper_furisode_bell(p_armL_pre, handL_world, +1.0))
    part_polys["ArmR"].extend(build_upper_furisode_bell(p_armR_pre, handR_world, -1.0))
    sleeveL_data = build_hanging_furisode_drape(p_armL_pre, handL_world, +1.0)
    sleeveR_data = build_hanging_furisode_drape(p_armR_pre, handR_world, -1.0)
    part_polys["SleeveL"].extend(sleeveL_data["polys_uv"])
    part_polys["SleeveR"].extend(sleeveR_data["polys_uv"])

    # Ear pivots anchored cleanly at inner-bottom ear root inside hair crown!
    def compute_ear_pivot_tip(plist, side_sign):
        _, _, _, arr = poly_bounds_uv(plist)
        ymin, ymax = float(arr[:, 1].min()), float(arr[:, 1].max())
        base_pts = arr[arr[:, 1] <= ymin + 0.040]
        tip_pts = arr[arr[:, 1] >= ymax - 0.045]
        piv = base_pts.mean(axis=0)
        piv[1] -= 0.010
        piv[0] -= side_sign * 0.015
        tip_vec = tip_pts.mean(axis=0) - piv
        return piv, tip_vec

    earL_piv, earL_tip = compute_ear_pivot_tip(part_polys["EarL"], +1.0)
    earR_piv, earR_tip = compute_ear_pivot_tip(part_polys["EarR"], -1.0)

    # Right Side Ponytail root (highest-Y, closest to right temple inside gold bell!)
    _, _, _, ttr_arr = poly_bounds_uv(part_polys["TwinTailR"])
    ttr_top = ttr_arr[ttr_arr[:, 1] >= float(ttr_arr[:, 1].max()) - 0.055]
    ttr_root = ttr_top.mean(axis=0)

    # Giant 3D S-Curved Raccoon Tail root (center-back waist!)
    tail_root = tail_segs[0]["pivot_rh"].copy()

    p_armL = np.array([float(armL_cut_ctr[0]), float(armL_cut_ctr[1] + 0.015), float(armL_cut_ctr[2])], dtype=np.float32)
    p_armR = np.array([float(armR_cut_ctr[0]), float(armR_cut_ctr[1] + 0.015), float(armR_cut_ctr[2])], dtype=np.float32)

    pivots = {
        "Torso":     [0.0, float(t_min[1] + 0.04), 0.0],
        "Head":      [0.0, float(head_pivot_y), 0.0],
        "Hair":      [0.0, float(head_pivot_y), 0.0],
        "HeadAcc":   [0.0, float(head_pivot_y), 0.0],
        "FacePlate": [0.0, float(head_pivot_y), 0.0],
        "EarL":      [float(earL_piv[0]), float(earL_piv[1]), float(earL_piv[2])],
        "EarR":      [float(earR_piv[0]), float(earR_piv[1]), float(earR_piv[2])],
        "TwinTailR": [float(ttr_root[0]), float(ttr_root[1]), float(ttr_root[2])],
        "ArmL":      [float(p_armL[0]), float(p_armL[1]), float(p_armL[2])],
        "ArmR":      [float(p_armR[0]), float(p_armR[1]), float(p_armR[2])],
        "SleeveL":   [float(sleeveL_data["pivot_rh"][0]), float(sleeveL_data["pivot_rh"][1]), float(sleeveL_data["pivot_rh"][2])],
        "SleeveR":   [float(sleeveR_data["pivot_rh"][0]), float(sleeveR_data["pivot_rh"][1]), float(sleeveR_data["pivot_rh"][2])],
        "LegL":      [float(ll_avg[0]), float(ll_max[1] - 0.01), float(ll_avg[2] * 0.35)],
        "LegR":      [float(lr_avg[0]), float(lr_max[1] - 0.01), float(lr_avg[2] * 0.35)],
        "Tail":      [float(tail_root[0]), float(tail_root[1]), float(tail_root[2])],
    }

    handL_local_rh = handL_world - p_armL
    handR_local_rh = handR_world - p_armR

    all_y_max = max(float(poly_bounds_uv(part_polys[k])[1][1]) for k in ("Hair", "HeadAcc", "EarL", "EarR"))
    manifest = {
        "character": "Izayoi",
        "height_meters": round(all_y_max, 4),
        "pivots_obj_rh": {k: [round(x, 5) for x in v] for k, v in pivots.items()},
        "pivots_unity_lh": {k: [round(-v[0], 5), round(v[1], 5), round(v[2], 5)] for k, v in pivots.items()},
        "sockets_local_unity_lh": {
            "HandL": [round(float(-handL_local_rh[0]), 5), round(float(handL_local_rh[1]), 5), round(float(handL_local_rh[2]), 5)],
            "HandR": [round(float(-handR_local_rh[0]), 5), round(float(handR_local_rh[1]), 5), round(float(handR_local_rh[2]), 5)],
        },
        "spring_tips_unity_lh": {
            "EarL": [round(float(-earL_tip[0]), 5), round(float(earL_tip[1]), 5), round(float(earL_tip[2]), 5)],
            "EarR": [round(float(-earR_tip[0]), 5), round(float(earR_tip[1]), 5), round(float(earR_tip[2]), 5)],
            "SleeveL": [round(float(-sleeveL_data["tip_rh"][0]), 5), round(float(sleeveL_data["tip_rh"][1]), 5), round(float(sleeveL_data["tip_rh"][2]), 5)],
            "SleeveR": [round(float(-sleeveR_data["tip_rh"][0]), 5), round(float(sleeveR_data["tip_rh"][1]), 5), round(float(sleeveR_data["tip_rh"][2]), 5)],
        },
        "parts": {},
    }

    # Emit rigid & single-bone articulated parts
    for part_name in ["Torso", "Hair", "HeadAcc", "EarL", "EarR", "ArmL", "ArmR", "SleeveL", "SleeveR", "LegL", "LegR"]:
        piv = np.array(pivots[part_name], dtype=np.float32)
        obj_file = os.path.join(out_dir, f"Part_{part_name}.obj")
        nv, npoly, ntri = write_uv_part_obj(obj_file, part_polys[part_name], piv)
        manifest["parts"][part_name] = {"file": f"Part_{part_name}.obj", "verts": nv, "polys": npoly, "tris": ntri}

    # Emit 2-segment Right Side Ponytail chain (Part_TwinTailR_0.obj + Part_TwinTailR_1.obj)
    y_tt_top, y_tt_bot = float(ttr_arr[:, 1].max()), float(ttr_arr[:, 1].min())
    y_tt_mid = y_tt_top - 0.50 * (y_tt_top - y_tt_bot)
    ttr_segs = slice_uv_polys_into_chain(
        part_polys["TwinTailR"],
        ttr_root,
        [([0.0, -1.0, 0.0], -y_tt_mid)],
        overlap_depth=0.055,
        cap_swatch_idx=1,
    )
    for seg_idx, seg in enumerate(ttr_segs):
        seg_key = f"TwinTailR_{seg_idx}"
        spiv = seg["pivot_rh"]
        stip = seg["tip_rh"]
        manifest["pivots_obj_rh"][seg_key] = [round(float(x), 5) for x in spiv]
        manifest["pivots_unity_lh"][seg_key] = [round(float(-spiv[0]), 5), round(float(spiv[1]), 5), round(float(spiv[2]), 5)]
        manifest["spring_tips_unity_lh"][seg_key] = [round(float(-stip[0]), 5), round(float(stip[1]), 5), round(float(stip[2]), 5)]
        nv, npoly, ntri = write_uv_part_obj(os.path.join(out_dir, f"Part_{seg_key}.obj"), seg["polys_uv"], spiv)
        manifest["parts"][seg_key] = {"file": f"Part_{seg_key}.obj", "verts": nv, "polys": npoly, "tris": ntri}

    # Emit 3-segment Giant Sculpted 3D S-Curved Raccoon Tail chain (Part_Tail_0 / _1 / _2.obj)!
    for seg_idx, seg in enumerate(tail_segs):
        seg_key = f"Tail_{seg_idx}"
        spiv = seg["pivot_rh"]
        stip = seg["tip_rh"]
        manifest["pivots_obj_rh"][seg_key] = [round(float(x), 5) for x in spiv]
        manifest["pivots_unity_lh"][seg_key] = [round(float(-spiv[0]), 5), round(float(spiv[1]), 5), round(float(spiv[2]), 5)]
        manifest["spring_tips_unity_lh"][seg_key] = [round(float(-stip[0]), 5), round(float(stip[1]), 5), round(float(stip[2]), 5)]
        nv, npoly, ntri = write_uv_part_obj(os.path.join(out_dir, f"Part_{seg_key}.obj"), seg["polys_uv"], spiv)
        manifest["parts"][seg_key] = {"file": f"Part_{seg_key}.obj", "verts": nv, "polys": npoly, "tris": ntri}

    # Mount Shared Canonical Head + FacePlate (UV Swatch 0 = SkinIvory!)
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

    print(f"PROCESSED_IZAYOI_V1_OK -> {out_dir}")
    print(f"Quantized Atlas PNG: {os.path.getsize(pal_path)} B | Total Height (incl. headband/ears): {manifest['height_meters']} m")
    print(f"Total parts: {len(manifest['parts'])}, Total tris: {sum(p['tris'] for p in manifest['parts'].values())}")
    for k, info in manifest["parts"].items():
        print(f"  {k:12s}: verts={info['verts']:4d}, tris={info['tris']:4d}, pivot_unity={manifest['pivots_unity_lh'][k]}")


if __name__ == "__main__":
    base = os.path.join(
        os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
        "UnityProject", "Assets", "_Project", "Art", "Models", "Characters", "Izayoi"
    )
    parser = argparse.ArgumentParser()
    parser.add_argument("--obj", default=os.path.join(base, "RawBaseline", "Mesh_Izayoi_RawTripo.obj"))
    parser.add_argument("--tex", default=os.path.join(base, "RawBaseline", "Tex_Izayoi_RawTripo.jpg"))
    parser.add_argument("--out", default=base)
    parser.add_argument("--raw-height", type=float, default=1.250)
    parser.add_argument("--body-scale-y", type=float, default=1.060)
    parser.add_argument("--torso-scale-x", type=float, default=0.835)
    parser.add_argument("--hair-scale-z", type=float, default=1.220)
    parser.add_argument("--canonical-z-off", type=float, default=-0.044)
    args = parser.parse_args()
    process_izayoi(
        args.obj, args.tex, args.out,
        raw_height=args.raw_height,
        body_scale_y=args.body_scale_y,
        torso_scale_x=args.torso_scale_x,
        hair_scale_z=args.hair_scale_z,
        canonical_z_off=args.canonical_z_off,
    )
