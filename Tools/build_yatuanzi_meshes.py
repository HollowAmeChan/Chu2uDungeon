#!/usr/bin/env python3
r"""
Procedural Precision Low-Poly 3D Mesh Builder for Yatuanzi (雅团子 · 27期克罗雅 Kloa 粉丝浮空恶魔球).

Strictly follows Chu2uDungeon Monster SOP v1.2, SOP v2.4 (ellipsoidal smooth normal transfer +
16-color pure palette UV + conformal FacePlate + 12 FPS motion), and 4-Profile Outline
Architecture (_InternalOutlineMask = 0.25 SoftChromaticActor).

Coordinate Convention:
  - Built in Right-Handed OBJ space (+Z forward, +Y up, +X char-left / viewer-right).
  - Unity OBJ import negates X (x_unity = -x_obj) and reverses winding automatically so outward normals stay outward.
  - OrbRoot sits at Y = 0.50m above floor inside Visuals (sphere radius ~0.21m -> orb bottom floats at Y = 0.29m,
    within the 0.25~0.35m hover band, while ContactShadow stays anchored on floor Y = 0.012m!).

Outputs under UnityProject/Assets/_Project/Art/Models/Characters/Yatuanzi/:
  - Part_Body.obj      : Plump quad-sphere orb (exact analytical ellipsoidal smooth normals) +
                         pair of sculpted spiral ribbed ram-demon horns with antique gold stripe bands!
  - Part_Halo.obj      : Detached floating Gothic sculpted wavy-crested ring + true hollow lancet-spade
                         front emblem + detached lower faceted gold-cored floating diamond (pivoted at halo center!)
  - Part_WingL.obj     : Character's LEFT 3-fingered scalloped bat wing (thick bone ribs + beveled membrane, pivoted at root)
  - Part_WingR.obj     : Character's RIGHT mirrored bat wing (pivoted at mirror root)
  - Part_Tail.obj      : Swept S-curve demon tail + plump beveled 3D heart tip + dark cuff + gold loop & faceted crimson ruby diamond!
  - Part_FacePlate.obj : Exact analytical spherical-conformal front facial patch (+8.5mm outward, 1.42:1 UV aspect)
  - Part_EmotionFX.obj : Upright billboard quad above halo for 6-frame 12 FPS pixel FX strips
  - rig_manifest.json  : Exact dimensions, hover base height & Unity LH joint pivots
"""

import json
import math
import os
from collections import defaultdict
import numpy as np

OUT_DIR = r"d:\Unity_ProjectGame\Chu2uDungeon\UnityProject\Assets\_Project\Art\Models\Characters\Yatuanzi"
AUDIT_PREVIEW_PATH = r"C:\Users\hhh12\.gemini\antigravity\brain\0d5a64b8-bfba-4c41-b97a-cedf634a8848\scratch\Preview_Yatuanzi_3DMesh_Audit.png"

# 16-Color Palette Slot Indices (shared 1:1 with Tools/generate_yatuanzi_assets.py)
IDX_BODY_MAIN       = 0
IDX_BODY_SHADE      = 1
IDX_WING_MEMBRANE   = 2
IDX_WING_MEM_SHADE  = 3
IDX_WING_BONE       = 4
IDX_HORN_DARK       = 5
IDX_HORN_SHADE      = 6
IDX_HORN_GOLD       = 7
IDX_HALO_DARK       = 8
IDX_HALO_HI         = 9
IDX_HALO_GOLD       = 10
IDX_TAIL_MAIN       = 11
IDX_TAIL_HEART      = 12
IDX_TAIL_CUFF       = 13
IDX_CHAIN_GOLD      = 14
IDX_RUBY_GEM        = 15

# Orb radii (plump cute ball: slightly wider horizontally, subtly soft vertically like official art!)
ORB_RX = 0.216
ORB_RY = 0.204
ORB_RZ = 0.208
HOVER_CENTER_Y = 0.500  # Orb bottom sits at 0.500 - 0.204 = 0.296m (~0.25..0.35m floating height!)


def to_unity_lh(p):
    return [round(-float(p[0]), 5), round(float(p[1]), 5), round(float(p[2]), 5)]


def compute_face_normals(V, faces):
    fns = np.zeros((len(faces), 3), dtype=np.float32)
    for fi, fa in enumerate(faces):
        p0, p1, p2 = V[fa[0]], V[fa[1]], V[fa[2]]
        n = np.cross(p1 - p0, p2 - p0)
        nl = float(np.linalg.norm(n))
        fns[fi] = (n / nl) if nl > 1e-8 else np.array([0.0, 1.0, 0.0], dtype=np.float32)
    return fns


def write_palette_obj(out_path, V, faces, face_slots, pivot=(0.0, 0.0, 0.0),
                      crease_deg=44.0, smooth_ellipsoid_mask=None):
    V_arr = np.asarray(V, dtype=np.float32)
    piv = np.asarray(pivot, dtype=np.float32)
    V_local = V_arr - piv[None, :]
    fns = compute_face_normals(V_local, faces)
    cos_thresh = float(np.cos(np.radians(crease_deg)))

    vert_faces = defaultdict(list)
    for fi, fa in enumerate(faces):
        for vi in fa:
            vert_faces[vi].append(fi)

    corner_normals = []
    face_norm_indices = []
    inv_r = np.array([1.0 / (ORB_RX * ORB_RX), 1.0 / (ORB_RY * ORB_RY), 1.0 / (ORB_RZ * ORB_RZ)], dtype=np.float32)

    for fi, fa in enumerate(faces):
        fn = fns[fi]
        nis = []
        use_ellip = (smooth_ellipsoid_mask is not None and smooth_ellipsoid_mask[fi])
        for vi in fa:
            if use_ellip:
                # Exact analytical normal of ellipsoid (x/rx)^2 + (y/ry)^2 + (z/rz)^2 = 1
                n = V_arr[vi] * inv_r
                nl = float(np.linalg.norm(n))
                cn = (n / nl) if nl > 1e-8 else fn
            else:
                acc = np.zeros(3, dtype=np.float32)
                for nb_fi in vert_faces[vi]:
                    if smooth_ellipsoid_mask is not None and smooth_ellipsoid_mask[nb_fi]:
                        continue
                    if float(np.dot(fn, fns[nb_fi])) >= cos_thresh:
                        acc += fns[nb_fi]
                nl = float(np.linalg.norm(acc))
                cn = (acc / nl) if nl > 1e-8 else fn
            nis.append(len(corner_normals))
            corner_normals.append(cn)
        face_norm_indices.append(nis)

    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    with open(out_path, "w", encoding="utf-8", newline="\n") as f:
        f.write(f"# Chu2uDungeon Yatuanzi Part: {os.path.basename(out_path)}\n")
        for x, y, z in V_local:
            f.write(f"v {x:.6f} {y:.6f} {z:.6f}\n")
        for s in range(16):
            u = (s + 0.5) / 16.0
            f.write(f"vt {u:.6f} 0.500000\n")
        for nx, ny, nz in corner_normals:
            f.write(f"vn {nx:.6f} {ny:.6f} {nz:.6f}\n")
        for fi, fa in enumerate(faces):
            vt_idx = int(face_slots[fi]) + 1
            nis = face_norm_indices[fi]
            toks = [f"{vi+1}/{vt_idx}/{nis[k]+1}" for k, vi in enumerate(fa)]
            f.write("f " + " ".join(toks) + "\n")


def write_uv_obj(out_path, V, faces, uvs, pivot=(0.0, 0.0, 0.0), outward_ellipsoid=False):
    V_arr = np.asarray(V, dtype=np.float32) - np.asarray(pivot, dtype=np.float32)[None, :]
    fns = compute_face_normals(V_arr, faces)
    vn = np.zeros_like(V_arr)
    if outward_ellipsoid:
        inv_r = np.array([1.0 / (ORB_RX * ORB_RX), 1.0 / (ORB_RY * ORB_RY), 1.0 / (ORB_RZ * ORB_RZ)], dtype=np.float32)
        for vi in range(len(V_arr)):
            n = V_arr[vi] * inv_r
            nl = float(np.linalg.norm(n))
            vn[vi] = (n / nl) if nl > 1e-6 else np.array([0.0, 0.0, 1.0], dtype=np.float32)
    else:
        for fi, fa in enumerate(faces):
            for vi in fa:
                vn[vi] += fns[fi]
        nl = np.linalg.norm(vn, axis=1, keepdims=True)
        vn = np.where(nl > 1e-8, vn / np.maximum(nl, 1e-8), np.array([0.0, 0.0, 1.0], dtype=np.float32))

    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    with open(out_path, "w", encoding="utf-8", newline="\n") as f:
        f.write(f"# Chu2uDungeon Yatuanzi UV Part: {os.path.basename(out_path)}\n")
        for x, y, z in V_arr:
            f.write(f"v {x:.6f} {y:.6f} {z:.6f}\n")
        for u, v in uvs:
            f.write(f"vt {u:.6f} {v:.6f}\n")
        for nx, ny, nz in vn:
            f.write(f"vn {nx:.6f} {ny:.6f} {nz:.6f}\n")
        for fa in faces:
            toks = [f"{vi+1}/{vi+1}/{vi+1}" for vi in fa]
            f.write("f " + " ".join(toks) + "\n")


def add_oriented_face(V, faces, slots, quad_or_tri, expected_out_dir, slot):
    p0 = np.asarray(V[quad_or_tri[0]], dtype=np.float32)
    p1 = np.asarray(V[quad_or_tri[1]], dtype=np.float32)
    p2 = np.asarray(V[quad_or_tri[2]], dtype=np.float32)
    fn = np.cross(p1 - p0, p2 - p0)
    if float(np.dot(fn, expected_out_dir)) >= 0.0:
        faces.append(list(quad_or_tri))
    else:
        faces.append(list(reversed(quad_or_tri)))
    slots.append(slot)


def compute_parallel_transport_frames(pts):
    """Computes smooth, twist-free Frenet/Bishop frames (T, N, B) along a 3D polyline."""
    n = len(pts)
    pts_a = np.asarray(pts, dtype=np.float32)
    Ts = []
    for i in range(n):
        if i == 0:
            t = pts_a[1] - pts_a[0]
        elif i == n - 1:
            t = pts_a[-1] - pts_a[-2]
        else:
            t = pts_a[i + 1] - pts_a[i - 1]
        tl = float(np.linalg.norm(t))
        Ts.append(t / max(1e-7, tl))

    # Pick initial normal perpendicular to T[0]
    ref = np.array([0.0, 0.0, 1.0], dtype=np.float32)
    if abs(float(np.dot(Ts[0], ref))) > 0.85:
        ref = np.array([0.0, 1.0, 0.0], dtype=np.float32)
    N0 = ref - Ts[0] * float(np.dot(ref, Ts[0]))
    N0 /= max(1e-7, float(np.linalg.norm(N0)))
    Ns = [N0]
    Bs = [np.cross(Ts[0], N0)]

    for i in range(1, n):
        t_prev, t_cur = Ts[i - 1], Ts[i]
        v = np.cross(t_prev, t_cur)
        s = float(np.linalg.norm(v))
        c = float(np.clip(np.dot(t_prev, t_cur), -1.0, 1.0))
        if s < 1e-6:
            N_cur = Ns[-1].copy()
        else:
            axis = v / s
            ang = math.atan2(s, c)
            # Rodrigues rotation of Ns[-1] around axis by ang
            n_prev = Ns[-1]
            N_cur = (
                n_prev * math.cos(ang)
                + np.cross(axis, n_prev) * math.sin(ang)
                + axis * float(np.dot(axis, n_prev)) * (1.0 - math.cos(ang))
            )
        # Re-orthogonalize
        N_cur = N_cur - t_cur * float(np.dot(N_cur, t_cur))
        N_cur /= max(1e-7, float(np.linalg.norm(N_cur)))
        B_cur = np.cross(t_cur, N_cur)
        B_cur /= max(1e-7, float(np.linalg.norm(B_cur)))
        Ns.append(N_cur)
        Bs.append(B_cur)
    return Ts, Ns, Bs


def append_swept_tube(V, faces, slots, spine_pts, radii_n, radii_b, n_seg=10,
                      ring_slots=None, cap_start_slot=None, cap_end_slot=None,
                      closed_loop=False, cross_section_fn=None):
    """Sweeps a closed watertight low-poly tube along a 3D spine with optional custom cross-section."""
    pts = np.asarray(spine_pts, dtype=np.float32)
    m = len(pts)
    Ts, Ns, Bs = compute_parallel_transport_frames(pts)

    ring_indices = []
    for j in range(m):
        rn = radii_n[j] if isinstance(radii_n, (list, np.ndarray)) else radii_n
        rb = radii_b[j] if isinstance(radii_b, (list, np.ndarray)) else radii_b
        row = []
        for i in range(n_seg):
            th = (2.0 * math.pi * i) / float(n_seg)
            if cross_section_fn is not None:
                cn, cb = cross_section_fn(j, i, th, rn, rb)
            else:
                cn, cb = rn * math.cos(th), rb * math.sin(th)
            p = pts[j] + Ns[j] * cn + Bs[j] * cb
            row.append(len(V))
            V.append(p.tolist())
        ring_indices.append(row)

    seg_count = m if closed_loop else (m - 1)
    for j in range(seg_count):
        j2 = (j + 1) % m
        c_mid = 0.5 * (pts[j] + pts[j2])
        for i in range(n_seg):
            i2 = (i + 1) % n_seg
            a, b = ring_indices[j][i], ring_indices[j][i2]
            c, d = ring_indices[j2][i2], ring_indices[j2][i]
            f_ctr = 0.25 * (np.array(V[a]) + np.array(V[b]) + np.array(V[c]) + np.array(V[d]))
            out_dir = f_ctr - c_mid
            if callable(ring_slots):
                sl = ring_slots(j, i, f_ctr, out_dir)
            elif isinstance(ring_slots, (list, tuple)):
                sl = ring_slots[j % len(ring_slots)]
            else:
                sl = int(ring_slots) if ring_slots is not None else 0
            add_oriented_face(V, faces, slots, [a, b, c, d], out_dir, sl)

    if not closed_loop and cap_start_slot is not None:
        cs = len(V)
        V.append(pts[0].tolist())
        for i in range(n_seg):
            i2 = (i + 1) % n_seg
            add_oriented_face(V, faces, slots, [cs, ring_indices[0][i2], ring_indices[0][i]], -Ts[0], cap_start_slot)

    if not closed_loop and cap_end_slot is not None:
        ce = len(V)
        V.append(pts[-1].tolist())
        for i in range(n_seg):
            i2 = (i + 1) % n_seg
            add_oriented_face(V, faces, slots, [ce, ring_indices[-1][i], ring_indices[-1][i2]], Ts[-1], cap_end_slot)


def build_quad_sphere_orb(subdiv=6):
    """
    Builds a crisp, pole-pinch-free low-poly quad-sphere (6 faces x subdiv x subdiv)
    matching Yatuanzi_Stage0A_ClayLowPoly_LookDev.jpg cleanly!
    """
    V = []
    vmap = {}
    faces = []

    def get_vert(cx, cy, cz):
        key = (round(cx, 5), round(cy, 5), round(cz, 5))
        if key not in vmap:
            # Spherified cube mapping (more uniform quad areas than raw normalization!)
            x2, y2, z2 = cx * cx, cy * cy, cz * cz
            sx = cx * math.sqrt(max(0.0, 1.0 - y2 * 0.5 - z2 * 0.5 + (y2 * z2) / 3.0))
            sy = cy * math.sqrt(max(0.0, 1.0 - z2 * 0.5 - x2 * 0.5 + (z2 * x2) / 3.0))
            sz = cz * math.sqrt(max(0.0, 1.0 - x2 * 0.5 - y2 * 0.5 + (x2 * y2) / 3.0))
            vmap[key] = len(V)
            V.append([sx * ORB_RX, sy * ORB_RY, sz * ORB_RZ])
        return vmap[key]

    cube_faces = [
        # (origin_axis, u_axis, v_axis)
        (np.array([ 1, 0, 0]), np.array([ 0, 0,-1]), np.array([ 0, 1, 0])),
        (np.array([-1, 0, 0]), np.array([ 0, 0, 1]), np.array([ 0, 1, 0])),
        (np.array([ 0, 1, 0]), np.array([ 1, 0, 0]), np.array([ 0, 0,-1])),
        (np.array([ 0,-1, 0]), np.array([ 1, 0, 0]), np.array([ 0, 0, 1])),
        (np.array([ 0, 0, 1]), np.array([ 1, 0, 0]), np.array([ 0, 1, 0])),
        (np.array([ 0, 0,-1]), np.array([-1, 0, 0]), np.array([ 0, 1, 0])),
    ]

    slots = []
    for n_ax, u_ax, v_ax in cube_faces:
        grid = []
        for j in range(subdiv + 1):
            vf = -1.0 + 2.0 * (j / float(subdiv))
            row = []
            for i in range(subdiv + 1):
                uf = -1.0 + 2.0 * (i / float(subdiv))
                p = n_ax + u_ax * uf + v_ax * vf
                row.append(get_vert(float(p[0]), float(p[1]), float(p[2])))
            grid.append(row)
        for j in range(subdiv):
            for i in range(subdiv):
                a, b = grid[j][i], grid[j][i + 1]
                c, d = grid[j + 1][i + 1], grid[j + 1][i]
                f_ctr = 0.25 * (np.array(V[a]) + np.array(V[b]) + np.array(V[c]) + np.array(V[d]))
                add_oriented_face(V, faces, slots, [a, b, c, d], f_ctr, IDX_BODY_MAIN)

    return V, faces, slots


def append_demon_horns(V, faces, slots):
    """
    Sculpts Kloa/Yatuanzi's iconic pair of snug, chunky curled ram-demon horns (ref yatuanzi_01, 02 & LookDev):
      - Emerge cleanly from upper-left & upper-right temples of the orb (~10 o'clock & 2 o'clock)
      - Hug the upper sphere contour snugly, arching below the floating halo and curling neatly back & forward
        well ABOVE the bat wings (clean silhouette separation!)
      - Sculpted ribbed segments + crisp narrow antique champagne-gold ridge stripes!
    """
    n_steps = 22
    for sign_x in (+1.0, -1.0):
        # Explicit smooth cubic-interpolated control spine hugging the upper-temple of the orb (R ~ 0.21m)
        # Matches yatuanzi_01_black_canonical_smug.png & Yatuanzi_Stage0A_ClayLowPoly_LookDev.jpg 1:1!
        ctrl = np.array([
            [0.092, 0.145,  0.018],  # 0: deeply rooted inside upper crown-temple
            [0.148, 0.205,  0.012],  # 1: thick upward-outward arch
            [0.206, 0.214, -0.020],  # 2: outer upper crest (stays cleanly below Halo!)
            [0.236, 0.172, -0.056],  # 3: wraps snug around upper-back temple
            [0.232, 0.118, -0.030],  # 4: lower temple curl (cleanly ABOVE wings!)
            [0.220, 0.102,  0.022],  # 5: curls forward along cheek temple
            [0.242, 0.112,  0.056],  # 6: cute sharp demon tip flaring slightly out-forward!
        ], dtype=np.float32)

        # Evaluate Catmull-Rom spline along ctrl points for silky curvature
        def catmull_rom(pts, t_global):
            seg_f = t_global * (len(pts) - 1)
            idx = min(len(pts) - 2, int(math.floor(seg_f)))
            u = seg_f - idx
            p0 = pts[max(0, idx - 1)]
            p1 = pts[idx]
            p2 = pts[idx + 1]
            p3 = pts[min(len(pts) - 1, idx + 2)]
            u2, u3 = u * u, u * u * u
            return 0.5 * (
                (2.0 * p1)
                + (-p0 + p2) * u
                + (2.0 * p0 - 5.0 * p1 + 4.0 * p2 - p3) * u2
                + (-p0 + 3.0 * p1 - 3.0 * p2 + p3) * u3
            )

        spine = []
        r_n = []
        r_b = []
        for k in range(n_steps):
            t = k / float(n_steps - 1)
            pt = catmull_rom(ctrl, t)
            spine.append([sign_x * float(pt[0]), float(pt[1]), float(pt[2])])

            # Plump ram-horn taper from chunky base (0.056m) to cute pointed tip (0.005m)
            base_r = 0.056 * ((1.0 - 0.88 * t) ** 0.72)
            # Bold sculpted ram-horn ridges (6 rings along horn length!)
            rib = 1.0 + 0.13 * math.sin(t * 6.5 * 2.0 * math.pi)
            r_val = max(0.0055, base_r * rib)
            r_n.append(r_val * 1.08)
            r_b.append(r_val * 0.94)

        # Crisp narrow champagne-gold bands on 3 distinct ridge crests (matches LookDev!)
        gold_rings = {5, 10, 15}
        def horn_slot(j, i, f_ctr, out_dir):
            if j in gold_rings:
                return IDX_HORN_GOLD
            if out_dir[1] < -0.35:
                return IDX_HORN_SHADE
            return IDX_HORN_DARK

        append_swept_tube(
            V, faces, slots, spine, r_n, r_b, n_seg=10,
            ring_slots=horn_slot,
            cap_start_slot=IDX_HORN_DARK,
            cap_end_slot=IDX_HORN_DARK,
            closed_loop=False,
        )


def build_gothic_halo():
    """
    Sculpts Yatuanzi's iconic Gothic Floating Demon Halo (Part_Halo.obj, pivoted at halo center!):
      1. Sculpted gothic elliptical crown-ring with beveled hexagonal cross-section & pointed dark-flame crests
      2. True 3D HOLLOW Gothic Lancet-Spade front emblem (with genuine through-hole cutout + beveled outer frame!)
      3. Detached lower floating faceted diamond charm with bright champagne-gold inner core (front & back!)
    Designed to survive 53 px/m with >= 2.2cm solid cross-sections and clean gothic facets!
    """
    V, faces, slots = [], [], []

    # Gentle tilt (-2 deg) + tall gothic crest so 34-deg overhead camera sees BOTH open ring & proud diamond spire!
    tilt_x = math.radians(-2.0)
    ct, st = math.cos(tilt_x), math.sin(tilt_x)

    def tilt_pt(x, y, z):
        return [x, y * ct - z * st, y * st + z * ct]

    # --- 1. Sculpted Wavy/Crested Gothic Ring ---
    n_ring = 28
    rx, rz = 0.132, 0.094
    ring_spine = []
    r_vert = []
    r_horiz = []
    for k in range(n_ring):
        th = (2.0 * math.pi * k) / float(n_ring)
        # th = 0 is +Z front center, th = pi/2 is +X left, th = pi is -Z back
        x = rx * math.sin(th)
        z = rz * math.cos(th)
        # Subtle gothic flame crown wave: crests near front (+Z), front-sides (+-55 deg), and back-sides (+-130 deg)
        crest_side = math.exp(-((abs(math.degrees(th)) - 58.0) / 16.0) ** 2) + math.exp(-((abs(math.degrees(th) - 360.0) - 58.0) / 16.0) ** 2)
        ang_sym = abs(((th + math.pi) % (2.0 * math.pi)) - math.pi)  # 0 at front, pi at back
        crest_f_side = math.exp(-((math.degrees(ang_sym) - 52.0) / 14.0) ** 2)
        crest_b_side = math.exp(-((math.degrees(ang_sym) - 128.0) / 16.0) ** 2)
        crest_front  = math.exp(-(math.degrees(ang_sym) / 22.0) ** 2)

        y = 0.008 * crest_f_side + 0.006 * crest_b_side - 0.005 * crest_front
        ring_spine.append(tilt_pt(x, y, z))

        # Thick diamond-hex cross-section (>= 2.2cm!) with gothic barbs at crests
        rv = 0.0135 + 0.0115 * crest_f_side + 0.0075 * crest_b_side + 0.005 * crest_front
        rh = 0.0130 + 0.0065 * crest_f_side + 0.0040 * crest_b_side + 0.004 * crest_front
        r_vert.append(rv)
        r_horiz.append(rh)

    # Custom diamond-beveled 6-vertex cross-section (sharp upper gothic crest + flat-beveled sides)
    def gothic_ring_section(j, i, th_sec, rn, rb):
        # 6 points around cross-section: top sharp ridge, upper-out, lower-out, bottom ridge, lower-in, upper-in
        # Note: in parallel transport around closed horizontal loop, align vertical vs radial using world Y!
        pts_6 = [
            ( 0.00,  1.28),   # 0: top crest ridge
            ( 1.00,  0.32),   # 1: outer upper bevel
            ( 0.92, -0.42),   # 2: outer lower bevel
            ( 0.00, -1.05),   # 3: bottom ridge
            (-0.92, -0.42),   # 4: inner lower bevel
            (-1.00,  0.32),   # 5: inner upper bevel
        ]
        u, v = pts_6[i % 6]
        return u * rb, v * rn

    # Build ring directly with exact radial + vertical basis (guarantees zero twist on closed loop!)
    ring_idx = []
    for j in range(n_ring):
        th = (2.0 * math.pi * j) / float(n_ring)
        rad_dir = np.array([math.sin(th), 0.0, math.cos(th)], dtype=np.float32)
        rad_dir = np.array(tilt_pt(rad_dir[0], rad_dir[1], rad_dir[2]), dtype=np.float32)
        rad_dir /= max(1e-6, float(np.linalg.norm(rad_dir)))
        up_dir = np.array(tilt_pt(0.0, 1.0, 0.0), dtype=np.float32)
        ctr = np.array(ring_spine[j], dtype=np.float32)
        row = []
        for i in range(6):
            u, v = gothic_ring_section(j, i, 0.0, r_vert[j], r_horiz[j])
            p = ctr + rad_dir * u + up_dir * v
            row.append(len(V))
            V.append(p.tolist())
        ring_idx.append(row)

    for j in range(n_ring):
        j2 = (j + 1) % n_ring
        c_mid = 0.5 * (np.array(ring_spine[j]) + np.array(ring_spine[j2]))
        for i in range(6):
            i2 = (i + 1) % 6
            a, b = ring_idx[j][i], ring_idx[j][i2]
            c, d = ring_idx[j2][i2], ring_idx[j2][i]
            f_ctr = 0.25 * (np.array(V[a]) + np.array(V[b]) + np.array(V[c]) + np.array(V[d]))
            # Upper bevel faces (i in 0, 5) catch subtle slate highlight!
            sl = IDX_HALO_HI if i in (0, 5) else IDX_HALO_DARK
            add_oriented_face(V, faces, slots, [a, b, c, d], f_ctr - c_mid, sl)

    # --- 2. Front Upright True-Hollow Gothic Lancet-Spade Emblem (◈) ---
    # Sits proudly at front center (+Z = rz) with a genuine hollow diamond cutout window!
    ez = rz + 0.002
    # 8-point outer Gothic lancet-flame silhouette (sleek tall curved gothic diamond arch clearing ring from 34-deg cam!)
    outer_2d = [
        ( 0.000,  0.108),  # 0: proud tall gothic spire
        ( 0.027,  0.052),  # 1: slender concave upper gothic arch
        ( 0.054,  0.006),  # 2: gothic shoulder flare
        ( 0.028, -0.014),  # 3: sharp lower tuck
        ( 0.000, -0.026),  # 4: bottom point above floating diamond
        (-0.028, -0.014),  # 5: lower-left tuck
        (-0.054,  0.006),  # 6: left shoulder flare
        (-0.027,  0.052),  # 7: slender concave upper-left arch
    ]
    # Matching 8-point inner hollow cutout window (crisp gothic lancet diamond opening!)
    inner_2d = [
        ( 0.000,  0.066),  # 0: inner pointed top
        ( 0.013,  0.032),  # 1
        ( 0.023,  0.008),  # 2
        ( 0.012, -0.003),  # 3
        ( 0.000, -0.009),  # 4: inner bottom
        (-0.012, -0.003),  # 5
        (-0.023,  0.008),  # 6
        (-0.013,  0.032),  # 7
    ]
    # Build 4 loops (front-outer, front-inner, back-outer, back-inner) with beveled 3D thickness (2.4cm!)
    z_fo = ez + 0.011
    z_fi = ez + 0.015  # subtle raised inner ridge bevel catches crisp Toon highlight!
    z_bo = ez - 0.011
    z_bi = ez - 0.015

    fo_idx, fi_idx, bo_idx, bi_idx = [], [], [], []
    for (ox, oy), (ix, iy) in zip(outer_2d, inner_2d):
        fo_idx.append(len(V)); V.append(tilt_pt(ox, oy, z_fo))
        fi_idx.append(len(V)); V.append(tilt_pt(ix, iy, z_fi))
        bo_idx.append(len(V)); V.append(tilt_pt(ox, oy, z_bo))
        bi_idx.append(len(V)); V.append(tilt_pt(ix, iy, z_bi))

    m_e = len(outer_2d)
    fwd = np.array(tilt_pt(0.0, 0.0, 1.0), dtype=np.float32)
    for k in range(m_e):
        k2 = (k + 1) % m_e
        # Front beveled face (outer -> inner)
        sl_front = IDX_HALO_HI if k in (0, 7, 1, 6) else IDX_HALO_DARK
        add_oriented_face(V, faces, slots, [fo_idx[k], fo_idx[k2], fi_idx[k2], fi_idx[k]], fwd, sl_front)
        # Back beveled face
        add_oriented_face(V, faces, slots, [bo_idx[k2], bo_idx[k], bi_idx[k], bi_idx[k2]], -fwd, IDX_HALO_DARK)
        # Outer rim wall
        mid_o = 0.5 * (np.array(V[fo_idx[k]]) + np.array(V[fo_idx[k2]]))
        out_o = mid_o - np.array(tilt_pt(0.0, 0.015, ez))
        add_oriented_face(V, faces, slots, [fo_idx[k], bo_idx[k], bo_idx[k2], fo_idx[k2]], out_o, IDX_HALO_DARK)
        # Inner hollow hole wall (faces inward toward hole center!)
        mid_i = 0.5 * (np.array(V[fi_idx[k]]) + np.array(V[fi_idx[k2]]))
        in_i = np.array(tilt_pt(0.0, 0.014, ez)) - mid_i
        add_oriented_face(V, faces, slots, [fi_idx[k], fi_idx[k2], bi_idx[k2], bi_idx[k]], in_i, IDX_HALO_HI)

    # --- 3. Detached Lower Floating Faceted Diamond Charm (♦ with Champagne-Gold Inner Facet!) ---
    # Hovers cleanly below the bottom spire of the gothic emblem (ref yatuanzi_01 & LookDev!)
    dc = np.array(tilt_pt(0.0, -0.056, ez + 0.006), dtype=np.float32)
    append_faceted_diamond(
        V, faces, slots, center=dc,
        rx=0.020, ry=0.029, rz=0.013,
        outer_slot=IDX_HALO_DARK, core_slot=IDX_HALO_GOLD, tilt_x=tilt_x
    )

    return V, faces, slots


def append_faceted_diamond(V, faces, slots, center, rx, ry, rz, outer_slot, core_slot, tilt_x=0.0, core_scale=0.62):
    """Appends a crisp faceted 3D bipyramid diamond with a slightly proud inner contrasting gem core!"""
    ct, st = math.cos(tilt_x), math.sin(tilt_x)
    c = np.asarray(center, dtype=np.float32)

    def loc(x, y, z):
        return (c + np.array([x, y * ct - z * st, y * st + z * ct], dtype=np.float32)).tolist()

    # Outer dark/gold diamond frame
    ring_o = [
        len(V) + 0,  # top
        len(V) + 1,  # right
        len(V) + 2,  # bottom
        len(V) + 3,  # left
    ]
    V.append(loc(0.0,  ry, 0.0))
    V.append(loc( rx, 0.0, 0.0))
    V.append(loc(0.0, -ry, 0.0))
    V.append(loc(-rx, 0.0, 0.0))
    f_apex = len(V); V.append(loc(0.0, 0.0,  rz))
    b_apex = len(V); V.append(loc(0.0, 0.0, -rz))

    for k in range(4):
        k2 = (k + 1) % 4
        f_ctr = (np.array(V[f_apex]) + np.array(V[ring_o[k]]) + np.array(V[ring_o[k2]])) / 3.0
        add_oriented_face(V, faces, slots, [f_apex, ring_o[k], ring_o[k2]], f_ctr - c, outer_slot)
        b_ctr = (np.array(V[b_apex]) + np.array(V[ring_o[k2]]) + np.array(V[ring_o[k]])) / 3.0
        add_oriented_face(V, faces, slots, [b_apex, ring_o[k2], ring_o[k]], b_ctr - c, outer_slot)

    # Slightly proud inner gem core (front & back faceted mini-diamond -> crisp two-tone at 53 px/m!)
    s_in = core_scale
    ring_i = [len(V) + 0, len(V) + 1, len(V) + 2, len(V) + 3]
    V.append(loc(0.0,        ry * s_in, 0.0))
    V.append(loc( rx * s_in, 0.0,       0.0))
    V.append(loc(0.0,       -ry * s_in, 0.0))
    V.append(loc(-rx * s_in, 0.0,       0.0))
    fi_apex = len(V); V.append(loc(0.0, 0.0,  rz * 1.24))
    bi_apex = len(V); V.append(loc(0.0, 0.0, -rz * 1.24))

    for k in range(4):
        k2 = (k + 1) % 4
        f_ctr = (np.array(V[fi_apex]) + np.array(V[ring_i[k]]) + np.array(V[ring_i[k2]])) / 3.0
        add_oriented_face(V, faces, slots, [fi_apex, ring_i[k], ring_i[k2]], f_ctr - c, core_slot)
        b_ctr = (np.array(V[bi_apex]) + np.array(V[ring_i[k2]]) + np.array(V[ring_i[k]])) / 3.0
        add_oriented_face(V, faces, slots, [bi_apex, ring_i[k2], ring_i[k]], b_ctr - c, core_slot)


def build_bat_wing(sign_x):
    """
    Sculpts a chunky, watertight, beveled 3-fingered scalloped bat wing (Part_WingL for +1, Part_WingR for -1).
    Built in local pivot space where (0, 0, 0) is the inner wing shoulder embedded into the orb wall!
    """
    V, faces, slots = [], [], []

    # Key anatomical landmarks in local wing space (u = outward span along sign_x * X, y = vertical, z = slight backward camber)
    # 0: Root top-inner, 1: Upper elbow/thumb peak, 2: Outer primary wingtip,
    # 3: Scallop valley 2 (between outer & mid finger), 4: Mid finger tip,
    # 5: Scallop valley 1 (between mid & inner finger), 6: Inner finger tip, 7: Root bottom-inner
    def wp(u, y, z=0.0):
        # Gentle natural backward wing sweep (-Z as u increases) + playful slight upward lift (+0.12*u)!
        return np.array([sign_x * u, y + 0.14 * max(0.0, u), z - 0.22 * u], dtype=np.float32)

    p_root_t = wp(-0.022,  0.018, 0.002)
    p_root_b = wp(-0.022, -0.024, 0.000)
    p_elbow  = wp( 0.068,  0.072, 0.008)
    p_tip_0  = wp( 0.172, -0.068,-0.006)  # outer primary bat wingtip
    p_val_1  = wp( 0.128, -0.028, 0.002)  # outer scallop notch
    p_tip_1  = wp( 0.104, -0.066, 0.004)  # middle finger point
    p_val_2  = wp( 0.066, -0.028, 0.004)  # mid scallop notch
    p_tip_2  = wp( 0.044, -0.048, 0.004)  # inner finger point
    p_val_3  = wp( 0.018, -0.026, 0.002)  # inner scallop tuck near root

    # --- 1. Solid Beveled Wing Membrane (thick 1.6cm 3D slab so zero thin-plane clipping!) ---
    # 3 fan-scalloped membrane lobes radiating from elbow joint (p_elbow) + root bridge
    mem_outline = [p_root_t, p_elbow, p_tip_0, p_val_1, p_tip_1, p_val_2, p_tip_2, p_val_3, p_root_b]
    p_hub = wp(0.056, 0.042, 0.005)  # internal upper-mid fan hub right beneath elbow

    # Thickness half-extents along local wing normal (approx +-Z)
    thick_f = np.array([0.0, 0.0,  0.0085], dtype=np.float32)
    thick_b = np.array([0.0, 0.0, -0.0085], dtype=np.float32)

    f_hub = len(V); V.append((p_hub + thick_f * 1.15).tolist())
    b_hub = len(V); V.append((p_hub + thick_b * 1.15).tolist())
    f_rim = []
    b_rim = []
    for p in mem_outline:
        f_rim.append(len(V)); V.append((p + thick_f).tolist())
        b_rim.append(len(V)); V.append((p + thick_b).tolist())

    m = len(mem_outline)
    fwd = np.array([0.0, 0.0, 1.0], dtype=np.float32)
    for k in range(m):
        k2 = (k + 1) % m
        add_oriented_face(V, faces, slots, [f_hub, f_rim[k], f_rim[k2]], fwd, IDX_WING_MEMBRANE)
        add_oriented_face(V, faces, slots, [b_hub, b_rim[k2], b_rim[k]], -fwd, IDX_WING_MEM_SHADE)
        # Beveled perimeter edge wall
        edge_mid = 0.5 * (mem_outline[k] + mem_outline[k2])
        out_e = edge_mid - p_hub
        add_oriented_face(V, faces, slots, [f_rim[k], b_rim[k], b_rim[k2], f_rim[k2]], out_e, IDX_WING_BONE)

    # --- 2. Chunky Sculpted Bat Wing Bone Skeleton (Leading Arch + Thumb Claw + 2 Finger Ribs!) ---
    # Leading edge bone: root -> elbow -> outer tip (thicker ~2.4cm so outer wing silhouette is super crisp!)
    lead_pts = [
        p_root_t,
        0.5 * (p_root_t + p_elbow) + np.array([0.0, 0.010, 0.003], dtype=np.float32),
        p_elbow,
        0.5 * (p_elbow + p_tip_0) + np.array([sign_x * 0.012, 0.022, 0.000], dtype=np.float32),
        p_tip_0,
    ]
    append_swept_tube(
        V, faces, slots, lead_pts,
        radii_n=[0.014, 0.014, 0.015, 0.012, 0.007],
        radii_b=[0.014, 0.014, 0.015, 0.012, 0.007],
        n_seg=6, ring_slots=IDX_WING_BONE,
        cap_start_slot=IDX_WING_BONE, cap_end_slot=IDX_WING_BONE
    )
    # Cute tiny pointed bat thumb spike right at the elbow apex!
    thumb_pts = [p_elbow, p_elbow + np.array([sign_x * 0.004, 0.028, 0.006], dtype=np.float32)]
    append_swept_tube(
        V, faces, slots, thumb_pts,
        radii_n=[0.010, 0.003], radii_b=[0.010, 0.003],
        n_seg=5, ring_slots=IDX_WING_BONE,
        cap_start_slot=IDX_WING_BONE, cap_end_slot=IDX_WING_BONE
    )
    # Two radiating finger ribs from elbow down to middle & inner tips!
    for tip_p in (p_tip_1, p_tip_2):
        mid_p = 0.5 * (p_elbow + tip_p) + np.array([0.0, 0.005, 0.003], dtype=np.float32)
        append_swept_tube(
            V, faces, slots, [p_elbow, mid_p, tip_p],
            radii_n=[0.010, 0.009, 0.006], radii_b=[0.010, 0.009, 0.006],
            n_seg=5, ring_slots=IDX_WING_BONE,
            cap_start_slot=IDX_WING_BONE, cap_end_slot=IDX_WING_BONE
        )

    return V, faces, slots


def build_demon_tail():
    """
    Sculpts Yatuanzi's bottom heart-tipped demon tail + dark cuff + gold chain loop & crimson ruby diamond!
    Built in local TailPivot space where (0, 0, 0) is the lower-rear sphere socket.
    Sweeps toward +X in RH OBJ (= viewer's RIGHT in Unity LH, matching yatuanzi_01 & 02!).
    """
    V, faces, slots = [], [], []

    # Smooth S-curve tail spine starting embedded slightly inside orb (-0.015, +0.020, +0.015)
    # Dips gracefully below orb, sweeps out to viewer-right (+X) and curls slightly up to the heart tip!
    n_pts = 16
    spine = []
    radii = []
    for k in range(n_pts):
        t = k / float(n_pts - 1)
        # Cubic Hermite / S-wave curve
        x = 0.250 * (t ** 1.05) + 0.018 * math.sin(t * math.pi)
        y = 0.020 * (1.0 - t) - 0.128 * math.sin(t * math.pi * 0.88) + 0.045 * (t ** 2.2)
        z = 0.015 * (1.0 - t) - 0.095 * math.sin(t * math.pi * 0.72) + 0.032 * (t ** 1.8)
        spine.append([x, y, z])
        # Thick enough (>= 2.2cm diameter) to survive 53 px/m without breaking!
        radii.append(0.0175 * (1.0 - 0.36 * t))

    append_swept_tube(
        V, faces, slots, spine, radii, radii, n_seg=8,
        ring_slots=IDX_TAIL_MAIN,
        cap_start_slot=IDX_TAIL_MAIN, cap_end_slot=IDX_TAIL_MAIN
    )

    # --- Plump Watertight 3D Heart Tip (♥) at spine[-1] ---
    tip = np.array(spine[-1], dtype=np.float32)
    tang = np.array(spine[-1], dtype=np.float32) - np.array(spine[-2], dtype=np.float32)
    tang /= max(1e-6, float(np.linalg.norm(tang)))
    # Orient heart tip axis along tail tangent, face oriented mostly forward (+Z) so heart silhouette reads from Front & Back!
    fwd_h = np.array([0.0, 0.0, 1.0], dtype=np.float32)
    fwd_h = fwd_h - tang * float(np.dot(fwd_h, tang))
    fwd_h /= max(1e-6, float(np.linalg.norm(fwd_h)))
    side_h = np.cross(fwd_h, tang)
    side_h /= max(1e-6, float(np.linalg.norm(side_h)))

    # Heart silhouette in (along_tang = h_u, across_side = h_v):
    # Base cleft attaches cleanly at h_u = -0.012 (overlapping tail tip), tip points out to h_u = +0.072!
    heart_2d = [
        (-0.008,  0.000),  # 0: inner cleft notch at tail attachment
        (-0.022,  0.022),  # 1: upper lobe back curve
        (-0.004,  0.046),  # 2: upper lobe peak
        ( 0.026,  0.044),  # 3: upper shoulder
        ( 0.056,  0.022),  # 4: tapering toward point
        ( 0.078,  0.000),  # 5: crisp heart tip apex
        ( 0.056, -0.022),  # 6: lower taper
        ( 0.026, -0.044),  # 7: lower shoulder
        (-0.004, -0.046),  # 8: lower lobe peak
        (-0.022, -0.022),  # 9: lower lobe back curve
    ]
    h_ctr_2d = (0.022, 0.000)
    h_thick = 0.022  # plump 4.4cm total thickness!
    h_rim_thick = 0.008

    f_center = len(V); V.append((tip + tang * h_ctr_2d[0] + side_h * h_ctr_2d[1] + fwd_h * h_thick).tolist())
    b_center = len(V); V.append((tip + tang * h_ctr_2d[0] + side_h * h_ctr_2d[1] - fwd_h * h_thick).tolist())
    f_ring, b_ring = [], []
    for hu, hv in heart_2d:
        p = tip + tang * hu + side_h * hv
        f_ring.append(len(V)); V.append((p + fwd_h * h_rim_thick).tolist())
        b_ring.append(len(V)); V.append((p - fwd_h * h_rim_thick).tolist())

    mh = len(heart_2d)
    for k in range(mh):
        k2 = (k + 1) % mh
        add_oriented_face(V, faces, slots, [f_center, f_ring[k], f_ring[k2]], fwd_h, IDX_TAIL_HEART)
        add_oriented_face(V, faces, slots, [b_center, b_ring[k2], b_ring[k]], -fwd_h, IDX_TAIL_HEART)
        mid_e = 0.5 * (np.array(V[f_ring[k]]) + np.array(V[f_ring[k2]]))
        out_e = mid_e - (tip + tang * h_ctr_2d[0])
        add_oriented_face(V, faces, slots, [f_ring[k], b_ring[k], b_ring[k2], f_ring[k2]], out_e, IDX_TAIL_HEART)

    # --- Dark Obsidian Tail Cuff Band (around k=3..5 on tail stem!) ---
    cuff_spine = spine[3:6]
    append_swept_tube(
        V, faces, slots, cuff_spine,
        radii_n=[0.0235, 0.0245, 0.0235], radii_b=[0.0235, 0.0245, 0.0235],
        n_seg=8, ring_slots=IDX_TAIL_CUFF,
        cap_start_slot=IDX_TAIL_CUFF, cap_end_slot=IDX_TAIL_CUFF
    )

    # --- Chunky Gold Chain Loop & Hanging Faceted Crimson Ruby Diamond (♦) ---
    # Dangles gracefully beneath the cuff & tail arch (visible from Front, 3/4, and Back!)
    cuff_mid = np.array(spine[4], dtype=np.float32)
    gem_ctr = cuff_mid + np.array([0.052, -0.064, 0.018], dtype=np.float32)
    # Chunky gold chain strand from cuff -> gem top -> looped gently to tail mid!
    chain_pts = [
        cuff_mid + np.array([0.000, -0.012,  0.012], dtype=np.float32),
        cuff_mid + np.array([0.018, -0.036,  0.018], dtype=np.float32),
        gem_ctr  + np.array([-0.004, 0.026,  0.002], dtype=np.float32),
    ]
    append_swept_tube(
        V, faces, slots, chain_pts,
        radii_n=[0.0065, 0.0060, 0.0065], radii_b=[0.0065, 0.0060, 0.0065],
        n_seg=6, ring_slots=IDX_CHAIN_GOLD,
        cap_start_slot=IDX_CHAIN_GOLD, cap_end_slot=IDX_CHAIN_GOLD
    )
    # Secondary cute gold chain loop draping back toward cuff underside
    loop_pts = [
        cuff_mid + np.array([-0.010, -0.016, 0.004], dtype=np.float32),
        cuff_mid + np.array([ 0.010, -0.048, 0.010], dtype=np.float32),
        cuff_mid + np.array([ 0.036, -0.046, 0.014], dtype=np.float32),
        gem_ctr  + np.array([-0.004,  0.024, 0.002], dtype=np.float32),
    ]
    append_swept_tube(
        V, faces, slots, loop_pts,
        radii_n=[0.0055, 0.0055, 0.0055, 0.0055], radii_b=[0.0055, 0.0055, 0.0055, 0.0055],
        n_seg=6, ring_slots=IDX_CHAIN_GOLD,
        cap_start_slot=IDX_CHAIN_GOLD, cap_end_slot=IDX_CHAIN_GOLD
    )
    # Faceted Gold-Bezel + Vivid Crimson Ruby Diamond Charm (♦)!
    append_faceted_diamond(
        V, faces, slots, center=gem_ctr,
        rx=0.021, ry=0.032, rz=0.014,
        outer_slot=IDX_CHAIN_GOLD, core_slot=IDX_RUBY_GEM, tilt_x=0.0, core_scale=0.74
    )

    return V, faces, slots


def build_conformal_faceplate(half_w=0.168, y_bot=-0.082, y_top=0.146, offset=0.0092, nx=12, ny=8):
    """
    Builds an EXACT mathematical ellipsoidal-conformal FacePlate hugging Part_Body's front hemisphere!
    Lifted +3.8cm along front arc for 34-deg overhead camera sweet-spot centering (no chin foreshortening!).
    Aspect ratio: (2*0.168) / (0.146 - (-0.082)) = 0.336 / 0.228 = 1.474 : 1!
    """
    V, uv = [], []
    inv_r2 = np.array([1.0 / (ORB_RX * ORB_RX), 1.0 / (ORB_RY * ORB_RY), 1.0 / (ORB_RZ * ORB_RZ)], dtype=np.float32)

    for j in range(ny + 1):
        vf = j / float(ny)
        y = y_bot + (y_top - y_bot) * vf
        for i in range(nx + 1):
            uf = i / float(nx)
            x = -half_w + (2.0 * half_w) * uf
            # Project (x, y) cleanly onto front ellipsoid surface (x/rx)^2 + (y/ry)^2 + (z/rz)^2 = 1
            xy_term = (x / ORB_RX) ** 2 + (y / ORB_RY) ** 2
            z_surf = ORB_RZ * math.sqrt(max(0.04, 1.0 - min(0.96, xy_term)))
            p = np.array([x, y, z_surf], dtype=np.float32)
            n = p * inv_r2
            n /= max(1e-7, float(np.linalg.norm(n)))
            # Extra tiny edge lift (+1.5mm at extreme corners) so wide smug eyes never clip low-poly chord!
            edge_lift = 0.0018 * ((abs(uf - 0.5) * 2.0) ** 2 + (abs(vf - 0.5) * 2.0) ** 2)
            p_out = p + n * (offset + edge_lift)
            V.append(p_out.tolist())
            # OBJ -X -> Unity +X (viewer's LEFT when character faces +Z), so uf in [0..1] maps Left->Right!
            uv.append([uf, vf])

    faces = []
    for j in range(ny):
        for i in range(nx):
            a = j * (nx + 1) + i
            faces.append([a, a + 1, a + (nx + 1) + 1, a + (nx + 1)])
    return np.array(V, dtype=np.float32), faces, np.array(uv, dtype=np.float32)


def build_billboard_quad(out_path, half_w=0.25):
    v = np.array([
        [-half_w, 0.0, 0.0],
        [ half_w, 0.0, 0.0],
        [ half_w, half_w * 2.0, 0.0],
        [-half_w, half_w * 2.0, 0.0],
    ], dtype=np.float32)
    uv = np.array([[0.0, 0.0], [1.0, 0.0], [1.0, 1.0], [0.0, 1.0]], dtype=np.float32)
    write_uv_obj(out_path, v, [[0, 1, 2, 3]], uv, outward_ellipsoid=False)


def render_audit_sheet(parts_world, palette_rgb):
    """Pure-NumPy Z-buffered flat/toon 6-panel 3D visual audit sheet (Front / 3-4 / Left / Back / Top / Halo Zoom)!"""
    import struct, zlib

    def write_png(path, arr):
        h, w, c = arr.shape
        raw = b"".join(b"\x00" + arr[y].tobytes() for y in range(h))
        comp = zlib.compress(raw, 9)
        def chunk(ct, data):
            return struct.pack(">I", len(data)) + ct + data + struct.pack(">I", zlib.crc32(ct + data) & 0xFFFFFFFF)
        ihdr = struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0)
        os.makedirs(os.path.dirname(path), exist_ok=True)
        with open(path, "wb") as f:
            f.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", ihdr) + chunk(b"IDAT", comp) + chunk(b"IEND", b""))

    # Triangulate all parts into world space
    tris_v0, tris_v1, tris_v2, tris_col = [], [], [], []
    for (V, F, S) in parts_world:
        Va = np.asarray(V, dtype=np.float32)
        for fi, fa in enumerate(F):
            col = np.array(palette_rgb[S[fi]], dtype=np.float32)
            for k in range(1, len(fa) - 1):
                tris_v0.append(Va[fa[0]])
                tris_v1.append(Va[fa[k]])
                tris_v2.append(Va[fa[k + 1]])
                tris_col.append(col)
    v0 = np.array(tris_v0, dtype=np.float32)
    v1 = np.array(tris_v1, dtype=np.float32)
    v2 = np.array(tris_v2, dtype=np.float32)
    cols = np.array(tris_col, dtype=np.float32)
    fns = np.cross(v1 - v0, v2 - v0)
    fnl = np.linalg.norm(fns, axis=1, keepdims=True)
    fns = fns / np.maximum(fnl, 1e-7)

    # Light direction (upper-front-left studio key light)
    light_dir = np.array([-0.42, 0.72, 0.55], dtype=np.float32)
    light_dir /= np.linalg.norm(light_dir)

    def render_view(pw, ph, yaw_deg, pitch_deg, center, ortho_half):
        img = np.full((ph, pw, 3), 52, dtype=np.uint8)
        zbuf = np.full((ph, pw), -1e9, dtype=np.float32)

        # Camera rotation: look from +Z rotated by yaw/pitch
        ry = math.radians(yaw_deg)
        rp = math.radians(pitch_deg)
        cy, sy = math.cos(ry), math.sin(ry)
        cp, sp = math.cos(rp), math.sin(rp)
        # Rotate world around Y by -yaw, then X by -pitch
        R_y = np.array([[ cy, 0, -sy], [0, 1, 0], [ sy, 0, cy]], dtype=np.float32)
        R_x = np.array([[1, 0, 0], [0, cp, -sp], [0, sp, cp]], dtype=np.float32)
        R = R_x @ R_y

        c_arr = np.array(center, dtype=np.float32)
        p0 = (v0 - c_arr) @ R.T
        p1 = (v1 - c_arr) @ R.T
        p2 = (v2 - c_arr) @ R.T
        rn = fns @ R.T
        # In RH OBJ looking from +Z toward -Z, +X is viewer's RIGHT (matches Unity front view of 180-deg rotated actor!)

        scale = min(pw, ph) / (2.0 * ortho_half)
        sx0, sy0 = p0[:, 0] * scale + pw * 0.5, ph * 0.5 - p0[:, 1] * scale
        sx1, sy1 = p1[:, 0] * scale + pw * 0.5, ph * 0.5 - p1[:, 1] * scale
        sx2, sy2 = p2[:, 0] * scale + pw * 0.5, ph * 0.5 - p2[:, 1] * scale

        # Compute 4-step toon lighting in world space
        ndl = np.clip(fns @ light_dir, -1.0, 1.0)
        shade = np.where(ndl > 0.55, 1.12, np.where(ndl > 0.12, 0.96, np.where(ndl > -0.25, 0.74, 0.56)))

        for ti in range(len(v0)):
            # Backface cull in camera view space (+Z toward viewer)
            if rn[ti, 2] < -0.05:
                continue
            x0, y0, z0 = sx0[ti], sy0[ti], p0[ti, 2]
            x1, y1, z1 = sx1[ti], sy1[ti], p1[ti, 2]
            x2, y2, z2 = sx2[ti], sy2[ti], p2[ti, 2]
            minx = max(0, int(math.floor(min(x0, x1, x2))))
            maxx = min(pw - 1, int(math.ceil(max(x0, x1, x2))))
            miny = max(0, int(math.floor(min(y0, y1, y2))))
            maxy = min(ph - 1, int(math.ceil(max(y0, y1, y2))))
            if minx > maxx or miny > maxy:
                continue
            denom = (y1 - y2) * (x0 - x2) + (x2 - x1) * (y0 - y2)
            if abs(denom) < 1e-5:
                continue
            yy, xx = np.mgrid[miny:maxy+1, minx:maxx+1].astype(np.float32)
            xx += 0.5
            yy += 0.5
            w0 = ((y1 - y2) * (xx - x2) + (x2 - x1) * (yy - y2)) / denom
            w1 = ((y2 - y0) * (xx - x2) + (x0 - x2) * (yy - y2)) / denom
            w2 = 1.0 - w0 - w1
            inside = (w0 >= -1e-4) & (w1 >= -1e-4) & (w2 >= -1e-4)
            if not np.any(inside):
                continue
            z_interp = w0 * z0 + w1 * z1 + w2 * z2
            sub_z = zbuf[miny:maxy+1, minx:maxx+1]
            mask = inside & (z_interp > sub_z)
            if np.any(mask):
                sub_z[mask] = z_interp[mask]
                c_rgb = np.clip(cols[ti] * shade[ti], 0, 255).astype(np.uint8)
                img[miny:maxy+1, minx:maxx+1][mask] = c_rgb
        return img

    pw, ph = 360, 360
    panels = [
        render_view(pw, ph,   0.0,  -8.0, (0.0,  0.02, 0.0), 0.45),  # Front (slight top view)
        render_view(pw, ph,  35.0, -18.0, (0.0,  0.02, 0.0), 0.45),  # 3/4 Front-Left Overhead
        render_view(pw, ph,  90.0,  -6.0, (0.0,  0.02, 0.0), 0.45),  # Side Profile
        render_view(pw, ph, 180.0, -12.0, (0.0,  0.02, 0.0), 0.45),  # Back View
        render_view(pw, ph,  22.0, -45.0, (0.0,  0.04, 0.0), 0.45),  # 45-deg Dungeon Camera View
        render_view(pw, ph,  20.0, -16.0, (0.0,  0.30, 0.03), 0.19), # HALO CLOSE-UP ZOOM!
    ]

    board = np.full((ph * 2 + 12, pw * 3 + 16, 3), 30, dtype=np.uint8)
    for idx, p in enumerate(panels):
        r, c = idx // 3, idx % 3
        y0 = 4 + r * (ph + 4)
        x0 = 4 + c * (pw + 4)
        board[y0:y0+ph, x0:x0+pw] = p
    write_png(AUDIT_PREVIEW_PATH, board)
    print("MESH_AUDIT_OK:", AUDIT_PREVIEW_PATH)


def main():
    os.makedirs(OUT_DIR, exist_ok=True)

    # 1. Part_Body: Quad-sphere orb (analytical smooth normals) + chunky curled ribbed horns w/ gold rings
    V_body, F_body, S_body = build_quad_sphere_orb(subdiv=6)
    n_orb_faces = len(F_body)
    append_demon_horns(V_body, F_body, S_body)
    ellip_mask = [fi < n_orb_faces for fi in range(len(F_body))]
    write_palette_obj(
        os.path.join(OUT_DIR, "Part_Body.obj"),
        V_body, F_body, S_body,
        pivot=(0.0, 0.0, 0.0), crease_deg=42.0,
        smooth_ellipsoid_mask=ellip_mask,
    )

    # 2. Part_Halo: Sculpted Gothic Floating Halo (local origin = halo center, cleanly above crown & horns!)
    piv_halo = np.array([0.0, 0.326, 0.008], dtype=np.float32)
    V_halo, F_halo, S_halo = build_gothic_halo()
    write_palette_obj(
        os.path.join(OUT_DIR, "Part_Halo.obj"),
        V_halo, F_halo, S_halo,
        pivot=(0.0, 0.0, 0.0), crease_deg=35.0,
    )

    # 3. Part_WingL (+X in RH OBJ -> -X in Unity LH) & Part_WingR (-X in RH OBJ -> +X in Unity LH)
    piv_wing_l = np.array([ 0.196, -0.012, -0.028], dtype=np.float32)
    piv_wing_r = np.array([-0.196, -0.012, -0.028], dtype=np.float32)
    V_wl, F_wl, S_wl = build_bat_wing(+1.0)
    V_wr, F_wr, S_wr = build_bat_wing(-1.0)
    write_palette_obj(os.path.join(OUT_DIR, "Part_WingL.obj"), V_wl, F_wl, S_wl, pivot=(0.0, 0.0, 0.0), crease_deg=38.0)
    write_palette_obj(os.path.join(OUT_DIR, "Part_WingR.obj"), V_wr, F_wr, S_wr, pivot=(0.0, 0.0, 0.0), crease_deg=38.0)

    # 4. Part_Tail: Swept heart-tipped demon tail + dark cuff + gold loop & crimson ruby diamond!
    piv_tail = np.array([0.0, -0.174, -0.072], dtype=np.float32)
    V_tail, F_tail, S_tail = build_demon_tail()
    write_palette_obj(os.path.join(OUT_DIR, "Part_Tail.obj"), V_tail, F_tail, S_tail, pivot=(0.0, 0.0, 0.0), crease_deg=44.0)

    # 5. Part_FacePlate: Exact analytical ellipsoidal conformal facial patch (+9.2mm outward, 34-deg overhead centered!)
    fp_v, fp_f, fp_uv = build_conformal_faceplate(half_w=0.168, y_bot=-0.082, y_top=0.146, offset=0.0092, nx=12, ny=8)
    write_uv_obj(os.path.join(OUT_DIR, "Part_FacePlate.obj"), fp_v, fp_f, fp_uv, outward_ellipsoid=True)

    # 6. Part_EmotionFX: Upright billboard quad perched above halo
    build_billboard_quad(os.path.join(OUT_DIR, "Part_EmotionFX.obj"), half_w=0.25)

    # Compute exact assembled bounds in OrbRoot space + world floor hover clearance!
    V_halo_w = np.asarray(V_halo, dtype=np.float32) + piv_halo[None, :]
    V_wl_w   = np.asarray(V_wl, dtype=np.float32) + piv_wing_l[None, :]
    V_wr_w   = np.asarray(V_wr, dtype=np.float32) + piv_wing_r[None, :]
    V_tail_w = np.asarray(V_tail, dtype=np.float32) + piv_tail[None, :]
    all_v = np.vstack([np.asarray(V_body, dtype=np.float32), V_halo_w, V_wl_w, V_wr_w, V_tail_w])

    W = float(all_v[:, 0].max() - all_v[:, 0].min())
    H_body_only = float(all_v[:, 1].max() - all_v[:, 1].min())
    D = float(all_v[:, 2].max() - all_v[:, 2].min())
    lowest_y_world = HOVER_CENTER_Y + float(all_v[:, 1].min())
    orb_bottom_world = HOVER_CENTER_Y - ORB_RY
    halo_top_world = HOVER_CENTER_Y + float(V_halo_w[:, 1].max())

    manifest = {
        "creature": "Yatuanzi",
        "affiliated_streamer_id": "Kloa",
        "hover_center_y": round(HOVER_CENTER_Y, 4),
        "orb_bottom_y_world": round(orb_bottom_world, 4),
        "tail_lowest_y_world": round(lowest_y_world, 4),
        "halo_top_y_world": round(halo_top_world, 4),
        "width_meters": round(W, 4),
        "height_span_meters": round(H_body_only, 4),
        "depth_meters": round(D, 4),
        "faceplate_aspect_x": round((2.0 * 0.168) / (0.146 - (-0.082)), 4),
        "pivots_under_orb_root_unity_lh": {
            "Halo":      to_unity_lh(piv_halo),
            "WingL":     to_unity_lh(piv_wing_l),
            "WingR":     to_unity_lh(piv_wing_r),
            "Tail":      to_unity_lh(piv_tail),
            "EmotionFX": [0.0, round(float(V_halo_w[:, 1].max()) + 0.055, 4), 0.0],
        },
        "tail_spring_tip_unity_lh": to_unity_lh(np.array([0.24, -0.09, -0.06], dtype=np.float32)),
        "parts": {
            "Body":      {"file": "Part_Body.obj",      "verts": len(V_body), "tris": sum(len(f) - 2 for f in F_body)},
            "Halo":      {"file": "Part_Halo.obj",      "verts": len(V_halo), "tris": sum(len(f) - 2 for f in F_halo)},
            "WingL":     {"file": "Part_WingL.obj",     "verts": len(V_wl),   "tris": sum(len(f) - 2 for f in F_wl)},
            "WingR":     {"file": "Part_WingR.obj",     "verts": len(V_wr),   "tris": sum(len(f) - 2 for f in F_wr)},
            "Tail":      {"file": "Part_Tail.obj",      "verts": len(V_tail), "tris": sum(len(f) - 2 for f in F_tail)},
            "FacePlate": {"file": "Part_FacePlate.obj", "verts": len(fp_v),   "tris": len(fp_f) * 2},
            "EmotionFX": {"file": "Part_EmotionFX.obj", "verts": 4,           "tris": 2},
        },
    }
    with open(os.path.join(OUT_DIR, "rig_manifest.json"), "w", encoding="utf-8") as mf:
        json.dump(manifest, mf, indent=2)

    total_tris = sum(p["tris"] for p in manifest["parts"].values())
    print(
        f"YATUANZI_MESHES_OK -> {OUT_DIR}\n"
        f"  Wingspan W={W:.3f}m | Depth D={D:.3f}m | OrbBottomY={orb_bottom_world:.3f}m | "
        f"TailLowestY={lowest_y_world:.3f}m | HaloTopY={halo_top_world:.3f}m\n"
        f"  Total Tris={total_tris} (Body={manifest['parts']['Body']['tris']}, Halo={manifest['parts']['Halo']['tris']}, "
        f"WingL/R={manifest['parts']['WingL']['tris']}/{manifest['parts']['WingR']['tris']}, Tail={manifest['parts']['Tail']['tris']})"
    )

    # Render 6-angle 3D audit preview (using Black canonical palette!)
    black_pal = [
        (72, 66, 69),    # 0  BodyMain
        (54, 49, 52),    # 1  BodyShade
        (94, 50, 52),    # 2  WingMembrane
        (72, 38, 40),    # 3  WingMemShade
        (44, 30, 32),    # 4  WingBone
        (38, 34, 36),    # 5  HornDark
        (26, 22, 24),    # 6  HornShade
        (214, 186, 138), # 7  HornGold
        (42, 34, 37),    # 8  HaloDark
        (82, 72, 78),    # 9  HaloHi
        (224, 196, 140), # 10 HaloGold
        (54, 46, 49),    # 11 TailMain
        (46, 36, 39),    # 12 TailHeart
        (28, 22, 24),    # 13 TailCuff
        (214, 182, 118), # 14 ChainGold
        (194, 36, 42),   # 15 RubyGem
    ]
    render_audit_sheet(
        [
            (V_body, F_body, S_body),
            (V_halo_w, F_halo, S_halo),
            (V_wl_w, F_wl, S_wl),
            (V_wr_w, F_wr, S_wr),
            (V_tail_w, F_tail, S_tail),
        ],
        black_pal,
    )


if __name__ == "__main__":
    main()
