#!/usr/bin/env python3
"""
Tripo Smart Mesh P2 -> Articulated Low-Poly Mascot Pipeline for Chlorophyll (叶绿素 · 绿色忧郁肥鸡).

Follows Chu2uDungeon Monster SOP v1.2, SOP v2.4 (ellipsoidal smooth normals + 16-color pure palette UV
+ matte no-highlight FacePlate + 12 FPS motion), and 4-Profile Outline Architecture (_InternalOutlineMask = 0.25):
  1. Part_Body.obj      : Normalized (+Z forward, Y=0 feet soles, height=0.64m, X centered on feet)
                          plump pear body (1x smooth-subdivided with crisp 3-lobe scalloped cloud belly +
                          ellipsoidal smooth normal transfer) + chunky 3-leaf & bud crown + 3 drooping back
                          tail leaves (lifted cleanly above floor) + 3D diamond beak + 3-toed feet (48 deg crease normals).
                          All baked 3D eyes/brows/eyelids cleanly stripped so FacePlate drives all 8 expressions!
  2. Part_WingL.obj     : Character's own LEFT wing pivoted at upper shoulder socket for 12 FPS droop/sigh/flutter.
  3. Part_WingR.obj     : Character's own RIGHT wing pivoted at mirror shoulder socket.
  4. Part_EmoHair.obj   : Sculpted asymmetric dark emo bangs hugging the upper pear dome (sweeping over left eye,
                          framing right eye clearly) for PF_Mascot_Chlorophyll_EmoDark.
  5. Part_FacePlate.obj : Smooth conformal front facial patch (+8.5mm outward) aligned to Tripo eye/brow/blush bounds.
  6. Part_EmotionFX.obj : Upright billboard quad above crown for the 6-frame 12 FPS Gloom Sigh & Leaf Drift FX.
  7. rig_manifest.json  : Exact dimensions & Unity left-handed attachment pivots for Chu2uCoreAssetsBuilder.
"""

import argparse
import json
import math
import os
from collections import defaultdict, deque
import numpy as np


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
        for k in range(n):
            a, b = fa[k], fa[(k + 1) % n]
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
    v2c = {vi: cid for cid, c in enumerate(comps) for vi in c}
    return comps, v2c


def compute_face_normals(V, faces):
    fns = np.zeros((len(faces), 3), dtype=np.float32)
    for fi, fa in enumerate(faces):
        p0, p1, p2 = V[fa[0]], V[fa[1]], V[fa[2]]
        n = np.cross(p1 - p0, p2 - p0)
        nl = float(np.linalg.norm(n))
        fns[fi] = (n / nl) if nl > 1e-8 else np.array([0.0, 1.0, 0.0], dtype=np.float32)
    return fns


def subdivide_body_catmull(V_sub, faces_sub):
    """
    1-level smooth quad/tri Catmull-Clark-style midpoint subdivision on the pear body mesh,
    with mild outward volume restoration so the chubby silhouette stays 100% plump & smooth.
    """
    pts = [v.copy() for v in V_sub]
    orig_n = len(pts)

    # Compute face centroids
    face_mid = []
    for fa in faces_sub:
        face_mid.append(np.mean([pts[vi] for vi in fa], axis=0))

    # Build edge -> adjacent faces
    edge_faces = defaultdict(list)
    vert_faces = defaultdict(list)
    vert_edges = defaultdict(set)
    for fi, fa in enumerate(faces_sub):
        n = len(fa)
        for k in range(n):
            a, b = fa[k], fa[(k + 1) % n]
            e = (min(a, b), max(a, b))
            edge_faces[e].append(fi)
            vert_faces[a].append(fi)
            vert_edges[a].add(e)

    # Create face point indices
    fp_idx = []
    for fm in face_mid:
        fp_idx.append(len(pts))
        pts.append(fm.copy())

    # Create smooth edge point indices
    ep_idx = {}
    for (a, b), flist in edge_faces.items():
        emid = 0.5 * (pts[a] + pts[b])
        if len(flist) == 2:
            f_avg = 0.5 * (face_mid[flist[0]] + face_mid[flist[1]])
            ep = 0.5 * emid + 0.5 * f_avg
        else:
            ep = emid
        ep_idx[(a, b)] = len(pts)
        pts.append(ep)

    # Update original vertices with Catmull-Clark rule (blended 0.55 toward CC to keep exact volume!)
    new_orig = []
    for vi in range(orig_n):
        flist = vert_faces[vi]
        elist = list(vert_edges[vi])
        n = len(flist)
        if n >= 3 and len(elist) == n:
            F = np.mean([face_mid[fi] for fi in flist], axis=0)
            R = np.mean([0.5 * (pts[a] + pts[b]) for (a, b) in elist], axis=0)
            P = pts[vi]
            P_cc = (F + 2.0 * R + (n - 3.0) * P) / float(n)
            new_orig.append(0.45 * P + 0.55 * P_cc)
        else:
            new_orig.append(pts[vi])
    for vi in range(orig_n):
        pts[vi] = new_orig[vi]

    # Build subdivided quads
    new_faces = []
    for fi, fa in enumerate(faces_sub):
        n = len(fa)
        fc = fp_idx[fi]
        for k in range(n):
            v_cur = fa[k]
            v_nxt = fa[(k + 1) % n]
            v_prv = fa[(k - 1) % n]
            e_nxt = ep_idx[(min(v_cur, v_nxt), max(v_cur, v_nxt))]
            e_prv = ep_idx[(min(v_cur, v_prv), max(v_cur, v_prv))]
            new_faces.append([v_cur, e_nxt, fc, e_prv])

    V_out = np.array(pts, dtype=np.float32)
    # Restore tiny Catmull shrinkage (~1.2%) radially around body centroid so silhouette matches raw 1:1
    ctr = V_out.mean(axis=0)
    V_out = ctr + (V_out - ctr) * 1.012
    return V_out, new_faces


def is_cloud_belly_point(p):
    """
    Exact 3-lobe scalloped cloud belly on the lower front of the plump pear body
    (matching chlorophyll_official_01_front_neutral.jpg) + subtle lower rear wrap
    (matching chlorophyll_official_03_back.jpg).
    """
    x, y, z = float(p[0]), float(p[1]), float(p[2])
    # Front scalloped 3-lobe cloud wave (center bump highest, two puffy side bumps)
    if z > -0.02:
        # Three overlapping cloud lobes along the upper arch
        lobe_c = ((x / 0.105) ** 2 + ((y - 0.140) / 0.105) ** 2) <= 1.0
        lobe_l = (((x - 0.105) / 0.088) ** 2 + ((y - 0.118) / 0.082) ** 2) <= 1.0
        lobe_r = (((x + 0.105) / 0.088) ** 2 + ((y - 0.118) / 0.082) ** 2) <= 1.0
        # Smooth lower belly fill underneath the cloud lobes (front lower hemisphere)
        low_fill = (y < 0.115) and ((x / 0.215) ** 2 + ((y - 0.085) / 0.085) ** 2 <= 1.15)
        if (lobe_c or lobe_l or lobe_r or low_fill) and y < 0.245:
            return True
    # Lower back soft cream curve (matches official_03_back.jpg peeking under wings & beside tail leaves)
    if z <= -0.02:
        back_arch = 0.095 + 0.042 * min(1.0, (abs(x) / 0.20) ** 1.6)
        if y < back_arch:
            return True
    return False


def write_palette_obj_hybrid(out_path, verts, faces, face_pal_idx, smooth_ellipsoid_flags, ellip_center, crease_deg=48.0):
    """
    Exports a single OBJ with 16-color palette UVs and hybrid normals:
      - Faces flagged smooth_ellipsoid_flags[fi]=True get silky ellipsoidal smooth normals (zero pear facet smudges!)
      - Remaining sculpted faces (leaves, beak, feet) get crisp crease-aware smooth normals!
    """
    V = np.array(verts, dtype=np.float32)
    fns = compute_face_normals(V, faces)
    cos_thresh = float(np.cos(np.radians(crease_deg)))

    # Vertex -> non-ellipsoid neighbor faces for crease calculation
    vert_faces = defaultdict(list)
    for fi, fa in enumerate(faces):
        if not smooth_ellipsoid_flags[fi]:
            for vi in fa:
                vert_faces[vi].append(fi)

    corner_normals = []
    face_norm_indices = []
    cx, cy, cz = ellip_center

    for fi, fa in enumerate(faces):
        fn = fns[fi]
        nis = []
        if smooth_ellipsoid_flags[fi]:
            for vi in fa:
                dx = V[vi, 0] - cx
                dy = (V[vi, 1] - cy) * 0.82
                dz = V[vi, 2] - cz
                n = np.array([dx, dy, dz], dtype=np.float32)
                nl = float(np.linalg.norm(n))
                cn = (n / nl) if nl > 1e-8 else fn
                nis.append(len(corner_normals))
                corner_normals.append(cn)
        else:
            for vi in fa:
                acc = np.zeros(3, dtype=np.float32)
                for nb_fi in vert_faces[vi]:
                    if float(np.dot(fn, fns[nb_fi])) >= cos_thresh:
                        acc += fns[nb_fi]
                nl = float(np.linalg.norm(acc))
                cn = (acc / nl) if nl > 1e-8 else fn
                nis.append(len(corner_normals))
                corner_normals.append(cn)
        face_norm_indices.append(nis)

    with open(out_path, "w", encoding="utf-8", newline="\n") as f:
        f.write(f"# Chu2uDungeon Chlorophyll Palette Part: {os.path.basename(out_path)}\n")
        for x, y, z in V:
            f.write(f"v {x:.6f} {y:.6f} {z:.6f}\n")
        for idx in range(16):
            u = (idx + 0.5) / 16.0
            f.write(f"vt {u:.6f} 0.500000\n")
        for nx, ny, nz in corner_normals:
            f.write(f"vn {nx:.6f} {ny:.6f} {nz:.6f}\n")
        for fi, fa in enumerate(faces):
            ti = int(face_pal_idx[fi]) + 1
            nis = face_norm_indices[fi]
            toks = [f"{vi+1}/{ti}/{nis[k]+1}" for k, vi in enumerate(fa)]
            f.write("f " + " ".join(toks) + "\n")


def write_uv_obj_smooth(out_path, verts, faces, uvs):
    V = np.array(verts, dtype=np.float32)
    fns = compute_face_normals(V, faces)
    vn = np.zeros_like(V)
    for fi, fa in enumerate(faces):
        for vi in fa:
            vn[vi] += fns[fi]
    vnl = np.linalg.norm(vn, axis=1, keepdims=True)
    vn = np.where(vnl > 1e-8, vn / np.maximum(vnl, 1e-8), np.array([0.0, 0.0, 1.0], dtype=np.float32))
    with open(out_path, "w", encoding="utf-8", newline="\n") as f:
        f.write(f"# Chu2uDungeon Chlorophyll UV Part: {os.path.basename(out_path)}\n")
        for x, y, z in V:
            f.write(f"v {x:.6f} {y:.6f} {z:.6f}\n")
        for u, v in uvs:
            f.write(f"vt {u:.6f} {v:.6f}\n")
        for nx, ny, nz in vn:
            f.write(f"vn {nx:.6f} {ny:.6f} {nz:.6f}\n")
        for fa in faces:
            toks = [f"{vi+1}/{vi+1}/{vi+1}" for vi in fa]
            f.write("f " + " ".join(toks) + "\n")


def build_emo_hair_shell(body_V):
    """
    Sculpts a crisp, solid low-poly asymmetric emo bangs shell (Part_EmoHair.obj) hugging
    Chlorophyll's exact upper pear dome (matching chlorophyll_fan_02_emo_dark_chicken.png &
    viridis_fanart_03_hold_emo_chicken.png):
      - Parted under crown leaves (so all 3 crown leaves & bud protrude cleanly above!)
      - Long sweeping emo fringe covering character's LEFT eye (+X in OBJ -> viewer's RIGHT in Unity)
      - Shorter side-swept lock framing character's RIGHT eye (-X in OBJ -> viewer's LEFT in Unity) so right eye shows cleanly!
    """
    # Center of upper dome for spherical ray sampling
    ctr = np.array([0.0, 0.305, 0.012], dtype=np.float32)
    rel = body_V - ctr[None, :]
    b_theta = np.arctan2(rel[:, 0], rel[:, 2])  # 0=front, +pi/2=char-left, -pi/2=char-right, +-pi=back
    b_r_xz = np.hypot(rel[:, 0], rel[:, 2])
    b_phi = np.arctan2(rel[:, 1], b_r_xz)       # elevation: +pi/2=crown apex
    b_rad = np.linalg.norm(rel, axis=1)

    def sample_dome_radius(theta, phi):
        dth = np.arctan2(np.sin(b_theta - theta), np.cos(b_theta - theta))
        dph = b_phi - phi
        dist = np.hypot(dth * max(0.25, math.cos(phi)), dph)
        k = min(8, len(dist))
        idx = np.argpartition(dist, k - 1)[:k]
        w = 1.0 / (dist[idx] + 0.04)
        return float(np.sum(b_rad[idx] * w) / np.sum(w))

    def bottom_phi_for_theta(th_deg):
        """
        Defines the exact sculpted jagged/sweeping emo fringe hemline in elevation angle (degrees):
          th_deg = 0 is dead front center; +32 deg is char-left eye (COVERED!); -32 deg is char-right eye (EXPOSED!).
        """
        # Wrap to [-180, 180]
        a = ((th_deg + 180.0) % 360.0) - 180.0
        if -12.0 <= a <= 82.0:
            # Long thick emo bang sweeping down over character's LEFT eye (viewer's RIGHT)!
            # Deepest tip around a=+34 deg (covers eye y~0.35 down to cheek y~0.255 -> phi ~ -10 deg!)
            t = (a - 34.0) / 48.0
            base = -8.0 + 26.0 * (t * t)
            # Subtle spiky emo hair lock notch near a=+16 and +58
            spike = -5.5 * math.exp(-((a - 24.0) / 10.0) ** 2) - 4.0 * math.exp(-((a - 54.0) / 11.0) ** 2)
            # Sharp inverted-V center part opening right at a=-10 deg!
            part = 28.0 * math.exp(-((a + 12.0) / 10.0) ** 2)
            return base + spike + part
        elif -85.0 <= a < -12.0:
            # Shorter side-swept arch framing character's RIGHT eye (viewer's LEFT, a ~ -32 deg)!
            # Arch rises cleanly ABOVE right eye (phi ~ +30 deg => y ~ 0.415m) then drops along right cheek temple (a ~ -72 deg)!
            eye_arch = 31.0 * math.exp(-((a + 32.0) / 22.0) ** 2)
            temple_drop = -6.0 * math.exp(-((a + 70.0) / 18.0) ** 2)
            return 8.0 + eye_arch + temple_drop
        else:
            # Neat emo bob tapering smoothly around the back upper crown (stays well above wings & tail!)
            back_t = (abs(a) - 82.0) / 98.0  # 0 at side, 1 at back center
            return 14.0 + 18.0 * (back_t ** 0.85)

    n_th = 32
    n_ph = 7
    top_phi_deg = 84.0  # apex cap tucked cleanly under crown leaf stem

    outer_grid = []
    inner_grid = []
    for j in range(n_ph):
        vf = j / float(n_ph - 1)  # 0 = top crown, 1 = bottom fringe hem
        row_o = []
        row_i = []
        for i in range(n_th):
            th_deg = -180.0 + (360.0 * i) / float(n_th)
            th = math.radians(th_deg)
            bot_deg = bottom_phi_for_theta(th_deg)
            phi_deg = top_phi_deg + (bot_deg - top_phi_deg) * vf
            phi = math.radians(phi_deg)
            r_surf = sample_dome_radius(th, phi)

            # Thick chunky hair mass (+17mm outer at mid-bangs, tapering to +9mm at hem tips; inner sits +1mm inside/flush)
            thick_out = 0.011 + 0.009 * math.sin(vf * math.pi * 0.82)
            # Give extra lush volume over the covered left emo bang!
            if 5.0 <= th_deg <= 75.0:
                thick_out += 0.004 * math.sin(vf * math.pi * 0.9)
            r_out = r_surf + thick_out
            r_in = r_surf - 0.002  # tucked 2mm inside pear shell so ZERO air-gap from any angle!

            dx = math.cos(phi) * math.sin(th)
            dy = math.sin(phi)
            dz = math.cos(phi) * math.cos(th)
            d = np.array([dx, dy, dz], dtype=np.float32)
            row_o.append(ctr + d * r_out)
            row_i.append(ctr + d * r_in)
        outer_grid.append(row_o)
        inner_grid.append(row_i)

    verts = []
    faces = []
    pals = []

    # Add crown apex vertex
    apex_r = sample_dome_radius(0.0, math.radians(89.0)) + 0.011
    apex_idx = len(verts)
    verts.append((ctr + np.array([0.0, apex_r, 0.0], dtype=np.float32)).tolist())

    # Outer ring vertices
    o_idx = []
    for j in range(n_ph):
        row = []
        for i in range(n_th):
            row.append(len(verts))
            verts.append(outer_grid[j][i].tolist())
        o_idx.append(row)

    # Inner hem ring vertices (for watertight thick bottom rim!)
    i_hem = []
    for i in range(n_th):
        i_hem.append(len(verts))
        verts.append(inner_grid[n_ph - 1][i].tolist())

    # Top cap triangles (CCW looking from outside)
    for i in range(n_th):
        inxt = (i + 1) % n_th
        faces.append([apex_idx, o_idx[0][inxt], o_idx[0][i]])
        pals.append(12)

    # Outer shell quads
    for j in range(n_ph - 1):
        for i in range(n_th):
            inxt = (i + 1) % n_th
            a = o_idx[j][i]
            b = o_idx[j][inxt]
            c = o_idx[j + 1][inxt]
            d = o_idx[j + 1][i]
            # Verify outward normal: cross(b-a, d-a) -> check dot with radial direction
            p0, p1, p2 = np.array(verts[a]), np.array(verts[b]), np.array(verts[d])
            fn = np.cross(p1 - p0, p2 - p0)
            rad = (p0 + p1 + p2) / 3.0 - ctr
            if float(np.dot(fn, rad)) >= 0.0:
                faces.append([a, b, c, d])
            else:
                faces.append([a, d, c, b])
            # Subtle cool slate-blue rim highlight band on outer side temples (matches fan_02!)
            th_deg = -180.0 + (360.0 * (i + 0.5)) / float(n_th)
            is_hi = (j in (1, 2)) and (58.0 <= abs(th_deg) <= 105.0)
            pals.append(13 if is_hi else 12)

    # Bottom rim quads closing outer hem to inner hem cleanly
    for i in range(n_th):
        inxt = (i + 1) % n_th
        a = o_idx[n_ph - 1][i]
        b = o_idx[n_ph - 1][inxt]
        c = i_hem[inxt]
        d = i_hem[i]
        faces.append([a, b, c, d])
        pals.append(12)

    return verts, faces, pals


def process_chlorophyll(raw_obj, out_dir, target_height=0.64):
    os.makedirs(out_dir, exist_ok=True)
    V_raw, UV, faces, face_uvs = load_obj(raw_obj)

    # Rotate +90 deg around Y (same as CosmicCat/Sumire): Front = +Z, Up = +Y, Char-Left = +X (OBJ RH)
    V = np.empty_like(V_raw, dtype=np.float32)
    V[:, 0] = -V_raw[:, 2]
    V[:, 1] =  V_raw[:, 1]
    V[:, 2] =  V_raw[:, 0]

    comps, v2c = find_connected_components(len(V), faces)
    c_faces = defaultdict(list)
    for fi, fa in enumerate(faces):
        c_faces[v2c[fa[0]]].append(fi)

    # Identify semantic islands cleanly by geometry & size!
    # Normalize raw temp height 0..1 for robust classification
    raw_ymin, raw_ymax = float(V[:, 1].min()), float(V[:, 1].max())
    raw_h = max(1e-5, raw_ymax - raw_ymin)

    body_cid = 0  # Largest component is always plump pear body
    feet_cids = []
    wing_l_cid = None
    wing_r_cid = None
    beak_cid = None
    crown_cids = []
    tail_cids = []
    drop_face_cids = []

    for cid, vs in enumerate(comps):
        if cid == body_cid:
            continue
        pts = V[vs]
        ymin_n = (float(pts[:, 1].min()) - raw_ymin) / raw_h
        ymax_n = (float(pts[:, 1].max()) - raw_ymin) / raw_h
        yc_n   = (float(pts[:, 1].mean()) - raw_ymin) / raw_h
        xc_n   = float(pts[:, 0].mean()) / raw_h
        zc_n   = float(pts[:, 2].mean()) / raw_h

        if ymax_n < 0.16 and zc_n > -0.10 and len(vs) > 100:
            feet_cids.append(cid)
        elif zc_n < -0.20 and yc_n < 0.35:
            tail_cids.append(cid)
        elif ymax_n > 0.78:
            crown_cids.append(cid)
        elif abs(xc_n) > 0.28 and 0.18 < yc_n < 0.56:
            if xc_n > 0:
                wing_l_cid = cid
            else:
                wing_r_cid = cid
        elif zc_n > 0.28 and abs(xc_n) < 0.08 and 0.36 < yc_n < 0.60:
            beak_cid = cid
        elif zc_n > 0.18 and 0.48 < yc_n < 0.78:
            # Baked 3D eyes, eyelids, eyebrows -> strip cleanly!
            drop_face_cids.append(cid)
        else:
            crown_cids.append(cid)

    assert len(feet_cids) == 2, f"Expected 2 feet islands, got {feet_cids}"
    assert wing_l_cid is not None and wing_r_cid is not None, f"Missing wings: L={wing_l_cid}, R={wing_r_cid}"
    assert beak_cid is not None, "Missing beak island"
    assert len(crown_cids) >= 3, f"Expected crown leaf islands, got {crown_cids}"
    assert len(tail_cids) >= 3, f"Expected tail leaf islands, got {tail_cids}"

    # Scale so (crown top - feet soles) == target_height (0.64m)!
    feet_ymin = min(float(V[comps[c], 1].min()) for c in feet_cids)
    crown_ymax = max(float(V[comps[c], 1].max()) for c in crown_cids)
    scale = target_height / max(1e-5, crown_ymax - feet_ymin)
    V *= scale
    V[:, 1] -= feet_ymin * scale

    # Center X symmetrically on feet/body, center Z on body core
    x_sym = 0.5 * (float(V[comps[feet_cids[0]], 0].mean()) + float(V[comps[feet_cids[1]], 0].mean()))
    z_ctr = 0.5 * (float(V[comps[body_cid], 2].min()) + float(V[comps[body_cid], 2].max()))
    V[:, 0] -= x_sym
    V[:, 2] -= z_ctr

    # Record baked eye & brow bounds BEFORE dropping them so FacePlate aligns 1:1!
    eye_brow_pts = np.vstack([V[comps[c]] for c in drop_face_cids]) if drop_face_cids else None
    beak_pts = V[comps[beak_cid]]
    beak_mid_y = 0.5 * (float(beak_pts[:, 1].min()) + float(beak_pts[:, 1].max()))

    # Gently lift lowest tail leaf vertices if any dip below Y = 0.028m (prevents floor clipping on 0.89x squash!)
    tail_all_v = sorted({vi for c in tail_cids for vi in comps[c]})
    tail_root = np.array([
        0.0,
        float(V[tail_all_v, 1].max()) - 0.015,
        float(V[tail_all_v, 2].max()) - 0.008,
    ], dtype=np.float32)
    tail_ymin = float(V[tail_all_v, 1].min())
    if tail_ymin < 0.028:
        # Rotate tail leaves gently backward-upward around X at tail_root by 14 deg + small lift
        ang = math.radians(-14.0)
        ca, sa = math.cos(ang), math.sin(ang)
        for vi in tail_all_v:
            dy = V[vi, 1] - tail_root[1]
            dz = V[vi, 2] - tail_root[2]
            V[vi, 1] = tail_root[1] + dy * ca - dz * sa
            V[vi, 2] = tail_root[2] + dy * sa + dz * ca
        new_ymin = float(V[tail_all_v, 1].min())
        if new_ymin < 0.028:
            lift = 0.028 - new_ymin
            for vi in tail_all_v:
                V[vi, 1] += lift

    # 1. Subdivide plump body C00 (1x smooth Catmull-Clark) for silky silhouette & razor-sharp 3-lobe cloud belly!
    c00_old_to_new = {vi: idx for idx, vi in enumerate(comps[body_cid])}
    c00_V = V[comps[body_cid]].copy()
    c00_F = [[c00_old_to_new[vi] for vi in faces[fi]] for fi in c_faces[body_cid]]
    body_V_sub, body_F_sub = subdivide_body_catmull(c00_V, c00_F)

    # Assemble Part_Body (body_V_sub + feet + crown leaves + tail leaves + beak)
    part_verts = [v.tolist() for v in body_V_sub]
    part_faces = []
    part_pals = []
    part_ellip = []

    for fa in body_F_sub:
        fc = body_V_sub[fa].mean(axis=0)
        part_faces.append(fa)
        part_ellip.append(True)
        if is_cloud_belly_point(fc):
            part_pals.append(3 if fc[1] < 0.062 else 2)
        else:
            part_pals.append(0)

    # Sort crown leaves by Ymax so top/mid/low/bud get distinct harmonic green palette swatches!
    crown_sorted = sorted(crown_cids, key=lambda c: float(V[comps[c], 1].max()), reverse=True)
    # Identify tiny sprout bud (leftmost / smallest Xmax)
    bud_cid = min(crown_cids, key=lambda c: float(V[comps[c], 0].max()))
    crown_leaf_order = [c for c in crown_sorted if c != bud_cid]

    # Sort tail leaves so center leaf gets LeafBright (4) and two side leaves get LeafMid (5)
    tail_center_cid = min(tail_cids, key=lambda c: abs(float(V[comps[c], 0].mean())))

    def append_island(cid, pal_fn):
        base = len(part_verts)
        omap = {}
        for vi in comps[cid]:
            omap[vi] = len(part_verts)
            part_verts.append(V[vi].tolist())
        for fi in c_faces[cid]:
            fa = faces[fi]
            new_fa = [omap[vi] for vi in fa]
            pts = V[fa]
            fc = pts.mean(axis=0)
            fn = np.cross(pts[1] - pts[0], pts[2] - pts[0])
            nl = float(np.linalg.norm(fn))
            fn = (fn / nl) if nl > 1e-8 else np.array([0.0, 1.0, 0.0], dtype=np.float32)
            part_faces.append(new_fa)
            part_pals.append(pal_fn(fc, fn))
            part_ellip.append(False)

    # Feet
    for fc_id in feet_cids:
        append_island(fc_id, lambda fc, fn: 11 if fn[1] < -0.35 else 10)
    # Crown bud & 3 stacked leaves
    append_island(bud_cid, lambda fc, fn: 6)
    for rank, cid in enumerate(crown_leaf_order):
        swatch = 4 if rank == 0 else (5 if rank == 1 else 7)
        append_island(cid, lambda fc, fn, s=swatch: s)
    # Tail 3 leaves
    for cid in tail_cids:
        swatch = 4 if cid == tail_center_cid else 5
        append_island(cid, lambda fc, fn, s=swatch: s)
    # 3D Diamond Beak (upper/lower two-tone tan!)
    append_island(beak_cid, lambda fc, fn: 8 if fc[1] >= beak_mid_y - 0.004 else 9)

    ellip_center = (
        0.0,
        float(0.5 * (body_V_sub[:, 1].min() + body_V_sub[:, 1].max())),
        float(0.5 * (body_V_sub[:, 2].min() + body_V_sub[:, 2].max())),
    )
    write_palette_obj_hybrid(
        os.path.join(out_dir, "Part_Body.obj"),
        part_verts,
        part_faces,
        part_pals,
        part_ellip,
        ellip_center=ellip_center,
        crease_deg=48.0,
    )

    # 2. Export Part_WingL.obj & Part_WingR.obj centered on clean symmetric shoulder pivots!
    wl_pts = V[comps[wing_l_cid]]
    wr_pts = V[comps[wing_r_cid]]
    # Shoulder socket sits at inner-upper edge of wing where it meets body
    px_abs = 0.5 * (abs(float(wl_pts[:, 0].min())) + abs(float(wr_pts[:, 0].max()))) + 0.018
    py_sh  = 0.5 * (float(wl_pts[:, 1].max()) + float(wr_pts[:, 1].max())) - 0.042
    pz_sh  = 0.5 * (float(wl_pts[:, 2].mean()) + float(wr_pts[:, 2].mean()))

    piv_wl = np.array([+px_abs, py_sh, pz_sh], dtype=np.float32)
    piv_wr = np.array([-px_abs, py_sh, pz_sh], dtype=np.float32)

    def export_wing(cid, pivot, out_name):
        omap = {}
        wv = []
        wf = []
        wp = []
        we = []
        for vi in comps[cid]:
            omap[vi] = len(wv)
            wv.append((V[vi] - pivot).tolist())
        for fi in c_faces[cid]:
            fa = faces[fi]
            wf.append([omap[vi] for vi in fa])
            # Slight inner-facing wing shade for crisp separation at 53 px/m
            pts = V[fa]
            fn = np.cross(pts[1] - pts[0], pts[2] - pts[0])
            inward = (fn[0] < -0.25) if pivot[0] > 0 else (fn[0] > 0.25)
            wp.append(1 if inward else 0)
            we.append(False)
        write_palette_obj_hybrid(
            os.path.join(out_dir, out_name),
            wv, wf, wp, we, ellip_center=(0.0, 0.0, 0.0), crease_deg=54.0,
        )
        return len(wv), sum(len(f) - 2 for f in wf)

    wl_v_cnt, wl_tri_cnt = export_wing(wing_l_cid, piv_wl, "Part_WingL.obj")
    wr_v_cnt, wr_tri_cnt = export_wing(wing_r_cid, piv_wr, "Part_WingR.obj")

    # 3. Build & export Part_EmoHair.obj (sculpted asymmetric dark emo bangs for EmoDark variant!)
    eh_v, eh_f, eh_p = build_emo_hair_shell(body_V_sub)
    write_palette_obj_hybrid(
        os.path.join(out_dir, "Part_EmoHair.obj"),
        eh_v, eh_f, eh_p, [False] * len(eh_f), ellip_center=ellip_center, crease_deg=40.0,
    )

    # 4. Build smooth conformal Part_FacePlate.obj hugging front cheek above/around beak!
    front_pts = body_V_sub[(body_V_sub[:, 2] > 0.05) & (body_V_sub[:, 1] > 0.20)]
    half_w = 0.188
    y_bot, y_top = 0.270, 0.488
    nx, ny = 12, 8
    fp_v, fp_uv = [], []
    ec = np.array(ellip_center, dtype=np.float32)
    for j in range(ny + 1):
        vf = j / float(ny)
        y = y_bot + (y_top - y_bot) * vf
        for i in range(nx + 1):
            uf = i / float(nx)
            x = -half_w + (2.0 * half_w) * uf
            dxy = np.hypot(front_pts[:, 0] - x, front_pts[:, 1] - y)
            k = min(6, len(dxy))
            near = np.argpartition(dxy, k - 1)[:k]
            w = 1.0 / (dxy[near] + 0.010)
            z_surf = float(np.sum(front_pts[near, 2] * w) / np.sum(w))
            p = np.array([x, y, z_surf], dtype=np.float32)
            # Push outward along smooth ellipsoidal surface normal by +0.0085m (zero Z-fighting with body, stays behind EmoHair!)
            n = p - ec
            n[1] *= 0.82
            nl = float(np.linalg.norm(n))
            n = (n / nl) if nl > 1e-8 else np.array([0.0, 0.0, 1.0], dtype=np.float32)
            p_out = p + n * 0.0085
            fp_v.append(p_out.tolist())
            fp_uv.append([uf, vf])
    fp_faces = []
    for j in range(ny):
        for i in range(nx):
            a = j * (nx + 1) + i
            fp_faces.append([a, a + 1, a + (nx + 1) + 1, a + (nx + 1)])
    write_uv_obj_smooth(os.path.join(out_dir, "Part_FacePlate.obj"), fp_v, fp_faces, fp_uv)

    # 5. Build upright Part_EmotionFX.obj quad perched above crown for 6-frame 12 FPS Gloom Sigh & Leaf Drift!
    fx_half = 0.24
    fx_v = [
        [-fx_half, 0.0,          0.0],
        [ fx_half, 0.0,          0.0],
        [ fx_half, fx_half * 2,  0.0],
        [-fx_half, fx_half * 2,  0.0],
    ]
    fx_uv = [[0.0, 0.0], [1.0, 0.0], [1.0, 1.0], [0.0, 1.0]]
    write_uv_obj_smooth(os.path.join(out_dir, "Part_EmotionFX.obj"), fx_v, [[0, 1, 2, 3]], fx_uv)

    # Compute final dimensions & write rig_manifest.json (with Unity LH pivots where x_unity = -x_obj!)
    all_body = np.array(part_verts, dtype=np.float32)
    H = float(all_body[:, 1].max() - all_body[:, 1].min())
    W = float(V[:, 0].max() - V[:, 0].min())
    D = float(all_body[:, 2].max() - all_body[:, 2].min())

    def to_unity_lh(p):
        return [round(float(-p[0]), 5), round(float(p[1]), 5), round(float(p[2]), 5)]

    manifest = {
        "creature": "Chlorophyll",
        "height_meters": round(H, 4),
        "width_meters": round(W, 4),
        "depth_meters": round(D, 4),
        "beak_center_y": round(beak_mid_y, 4),
        "faceplate_bounds_obj": {"half_w": half_w, "y_bot": y_bot, "y_top": y_top},
        "baked_eyebrow_bounds_obj": {
            "x_min": round(float(eye_brow_pts[:, 0].min()), 4),
            "x_max": round(float(eye_brow_pts[:, 0].max()), 4),
            "y_min": round(float(eye_brow_pts[:, 1].min()), 4),
            "y_max": round(float(eye_brow_pts[:, 1].max()), 4),
        } if eye_brow_pts is not None else {},
        "pivots_unity_lh": {
            "WingL": to_unity_lh(piv_wl),
            "WingR": to_unity_lh(piv_wr),
            "EmotionFX": [0.0, round(H * 0.94, 4), 0.0],
        },
        "parts": {
            "Body": {"file": "Part_Body.obj", "verts": len(part_verts), "tris": sum(len(f) - 2 for f in part_faces)},
            "WingL": {"file": "Part_WingL.obj", "verts": wl_v_cnt, "tris": wl_tri_cnt},
            "WingR": {"file": "Part_WingR.obj", "verts": wr_v_cnt, "tris": wr_tri_cnt},
            "EmoHair": {"file": "Part_EmoHair.obj", "verts": len(eh_v), "tris": sum(len(f) - 2 for f in eh_f)},
            "FacePlate": {"file": "Part_FacePlate.obj", "verts": len(fp_v), "tris": len(fp_faces) * 2},
            "EmotionFX": {"file": "Part_EmotionFX.obj", "verts": 4, "tris": 2},
        },
    }
    with open(os.path.join(out_dir, "rig_manifest.json"), "w", encoding="utf-8") as mf:
        json.dump(manifest, mf, indent=2)

    print(f"CHLOROPHYLL_PROCESSED_OK -> {out_dir}")
    print(f"Size: W={W:.3f}m H={H:.3f}m D={D:.3f}m | Body tris={manifest['parts']['Body']['tris']} | EmoHair tris={manifest['parts']['EmoHair']['tris']}")
    print("Unity LH Pivots:", manifest["pivots_unity_lh"])
    print("Baked Eye/Brow bounds:", manifest["baked_eyebrow_bounds_obj"])


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--obj", default=r"UnityProject/Assets/_Project/Art/Models/Characters/Chlorophyll/RawBaseline/Mesh_Chlorophyll_RawTripo.obj")
    parser.add_argument("--out", default=r"UnityProject/Assets/_Project/Art/Models/Characters/Chlorophyll")
    parser.add_argument("--height", type=float, default=0.64)
    args = parser.parse_args()
    process_chlorophyll(args.obj, args.out, args.height)
