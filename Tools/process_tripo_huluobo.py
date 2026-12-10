#!/usr/bin/env python3
r"""
Tripo Smart Mesh P2 -> Articulated Low-Poly Mascot Pipeline for Huluobo (胡萝卜 · 27期莉蔻 Liko 粉丝蹲坐黑橙小兔).

Strictly follows Chu2uDungeon Monster SOP v1.2, SOP v2.4 (ellipsoidal smooth normal transfer +
16-color pure palette UV + crisp 8-expression FacePlate + 12 FPS motion), and 4-Profile Outline
Architecture (_InternalOutlineMask = 0.25 SoftChromaticActor).

Outputs complete modular seated bunny base + Headphones & Glowsticks attachments under:
  UnityProject/Assets/_Project/Art/Models/Characters/Huluobo/
    Core Seated Bunny Base (height = 0.64m, 100% shared across Standard / Headphones / CarrotBoss):
      - Part_Body.obj       : Compact plump seated torso + tucked canonical paws + striped black-orange bowtie
                              + raised white bunny-head orange-rimmed brooch + stretched hind feet w/ sculpted
                              vivid carrot-orange paw pads (center palm pad + 3 bold toe beans each!)
      - Part_Head.obj       : Independent wide squished-mochi head (0 baked eyes/brows/mouth/whiskers!
                              Silky ellipsoidal smooth normals for clean 4-step Toon shading at 53 px/m!)
      - Part_EarL.obj       : Character's LEFT tall broad upright bunny ear + carrot-orange inner ear (pivoted at ear base)
      - Part_EarR.obj       : Character's RIGHT tall broad upright bunny ear + carrot-orange inner ear (pivoted at ear base)
      - Part_Tail.obj       : Plump faceted charcoal pom-pom bunny tail (pivoted at tail root)
      - Part_FacePlate.obj  : Smooth conformal curved front facial patch (+9.5mm outward, exact 1.48:1 UV aspect)
      - Part_EmotionFX.obj  : Upright billboard quad above ears for 6-frame 12 FPS CheerSparks / MusicNotes FX strips
    Articulated Cheer & Variant Props (watertight faceted low-poly, >= 2.2cm thick for 53 px/m clarity):
      - Part_CheerPawL.obj  : Articulated left cheer paw holding orange concert glowstick (ref huluobo_02!)
      - Part_CheerPawR.obj  : Articulated right cheer paw holding orange concert glowstick (ref huluobo_02!)
      - Part_Headphones.obj : Chunky charcoal & carrot-orange padded over-ear headphones (ref huluobo_08!)
    Manifest:
      - rig_manifest.json   : Exact dimensions & Unity left-handed joint pivots for Chu2uCoreAssetsBuilder.
"""

import argparse
import json
import math
import os
import subprocess
import tempfile
from collections import defaultdict, deque
import numpy as np

# 16-Color Palette Slot Indices (shared with Tools/generate_huluobo_assets.py)
IDX_BODY_MAIN      = 0
IDX_BODY_SHADE     = 1
IDX_BODY_LIGHT     = 2
IDX_EAR_ORANGE     = 3
IDX_EAR_DEEP       = 4
IDX_PAW_ORANGE     = 5
IDX_BOW_BLACK      = 6
IDX_BOW_ORANGE     = 7
IDX_BADGE_WHITE    = 8
IDX_HP_BAND        = 9
IDX_HP_CUP_HI      = 10
IDX_HP_PAD         = 11
IDX_HP_PAD_DEEP    = 12
IDX_GLOW_CORE      = 13
IDX_GLOW_BODY      = 14
IDX_GLOW_GRIP      = 15

FACE_ASPECT_X = 1.48


def load_rgb_image(path):
    """Loads JPG/PNG to RGB numpy array via .NET System.Drawing (zero external PIL dependency)."""
    with tempfile.NamedTemporaryFile(suffix=".bgra", delete=False) as tf:
        raw_path = tf.name
    try:
        ps = (
            "Add-Type -AssemblyName System.Drawing; "
            f"$b = [System.Drawing.Bitmap]::FromFile('{path}'); "
            "$w = $b.Width; $h = $b.Height; "
            "$b32 = New-Object System.Drawing.Bitmap($w, $h, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb); "
            "$g = [System.Drawing.Graphics]::FromImage($b32); $g.DrawImage($b, 0, 0, $w, $h); $g.Dispose(); $b.Dispose(); "
            "$r = New-Object System.Drawing.Rectangle(0, 0, $w, $h); "
            "$d = $b32.LockBits($r, [System.Drawing.Imaging.ImageLockMode]::ReadOnly, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb); "
            "$bytes = New-Object byte[] ($w * $h * 4); "
            "[System.Runtime.InteropServices.Marshal]::Copy($d.Scan0, $bytes, 0, $bytes.Length); "
            "$b32.UnlockBits($d); $b32.Dispose(); "
            f"[System.IO.File]::WriteAllBytes('{raw_path}', $bytes); "
            "Write-Host $w $h"
        )
        res = subprocess.run(["powershell", "-NoProfile", "-Command", ps], capture_output=True, text=True, check=True)
        w, h = [int(x) for x in res.stdout.strip().split()]
        arr = np.fromfile(raw_path, dtype=np.uint8).reshape(h, w, 4)
        return arr[:, :, [2, 1, 0]].copy()
    finally:
        if os.path.exists(raw_path):
            os.remove(raw_path)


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
        c = []
        while q:
            u = q.popleft()
            c.append(u)
            for nb in adj[u]:
                if nb not in vis:
                    vis.add(nb)
                    q.append(nb)
        comps.append(c)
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


def extract_submesh(V, faces, face_slots, face_indices):
    vmap = {}
    sub_v, sub_f, sub_s = [], [], []
    for fi in face_indices:
        new_fa = []
        for vi in faces[fi]:
            if vi not in vmap:
                vmap[vi] = len(sub_v)
                sub_v.append(V[vi].tolist())
            new_fa.append(vmap[vi])
        sub_f.append(new_fa)
        sub_s.append(face_slots[fi])
    return np.array(sub_v, dtype=np.float32), sub_f, sub_s


def write_palette_obj(out_path, V, faces, face_slots, pivot=(0.0, 0.0, 0.0),
                      crease_deg=50.0, ellipsoid_regions=None):
    """Writes a clean palette-UV OBJ shifted by -pivot with crease-aware smooth or ellipsoidal normals."""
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
    for fi, fa in enumerate(faces):
        fn = fns[fi]
        nis = []
        for vi in fa:
            acc = np.zeros(3, dtype=np.float32)
            for nb_fi in vert_faces[vi]:
                if float(np.dot(fn, fns[nb_fi])) >= cos_thresh:
                    acc += fns[nb_fi]
            nl = float(np.linalg.norm(acc))
            cn = (acc / nl) if nl > 1e-8 else fn

            if ellipsoid_regions:
                p_world = V_arr[vi]
                for reg in ellipsoid_regions:
                    if reg["mask_fn"](p_world, face_slots[fi]):
                        d = (p_world - reg["center"]) * reg["scale_xyz"]
                        dl = float(np.linalg.norm(d))
                        if dl > 1e-6:
                            sn = d / dl
                            blend = reg.get("blend", 0.88)
                            m = cn * (1.0 - blend) + sn * blend
                            ml = float(np.linalg.norm(m))
                            if ml > 1e-6:
                                cn = m / ml
                        break

            nis.append(len(corner_normals))
            corner_normals.append(cn)
        face_norm_indices.append(nis)

    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    with open(out_path, "w", encoding="utf-8", newline="\n") as f:
        f.write(f"# Chu2uDungeon Huluobo Part: {os.path.basename(out_path)}\n")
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


def write_uv_obj(out_path, V, faces, uvs, pivot=(0.0, 0.0, 0.0), smooth_normals=True, outward_sphere=None):
    V_arr = np.asarray(V, dtype=np.float32) - np.asarray(pivot, dtype=np.float32)[None, :]
    fns = compute_face_normals(V_arr, faces)
    vn = np.zeros_like(V_arr)
    if outward_sphere is not None:
        ctr = np.asarray(outward_sphere["center"], dtype=np.float32) - np.asarray(pivot, dtype=np.float32)
        sc = np.asarray(outward_sphere["scale_xyz"], dtype=np.float32)
        for vi in range(len(V_arr)):
            d = (V_arr[vi] - ctr) * sc
            dl = float(np.linalg.norm(d))
            vn[vi] = d / dl if dl > 1e-6 else np.array([0.0, 0.0, 1.0], dtype=np.float32)
    elif smooth_normals:
        for fi, fa in enumerate(faces):
            for vi in fa:
                vn[vi] += fns[fi]
        nl = np.linalg.norm(vn, axis=1, keepdims=True)
        vn = np.where(nl > 1e-8, vn / np.maximum(nl, 1e-8), np.array([0.0, 0.0, 1.0], dtype=np.float32))
    else:
        vn = np.tile(np.array([[0.0, 0.0, 1.0]], dtype=np.float32), (len(V_arr), 1))

    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    with open(out_path, "w", encoding="utf-8", newline="\n") as f:
        f.write(f"# Chu2uDungeon Huluobo UV Part: {os.path.basename(out_path)}\n")
        for x, y, z in V_arr:
            f.write(f"v {x:.6f} {y:.6f} {z:.6f}\n")
        for u, v in uvs:
            f.write(f"vt {u:.6f} {v:.6f}\n")
        for nx, ny, nz in vn:
            f.write(f"vn {nx:.6f} {ny:.6f} {nz:.6f}\n")
        for fa in faces:
            toks = [f"{vi+1}/{vi+1}/{vi+1}" for vi in fa]
            f.write("f " + " ".join(toks) + "\n")


def build_conformal_faceplate(front_pts, half_w, y_bot, y_top, offset_z, nx=12, ny=8):
    """Builds a smooth curved conformal front facial patch hugging Huluobo's wide mochi cheek."""
    mp_v, mp_uv = [], []
    for j in range(ny + 1):
        vf = j / float(ny)
        y = y_bot + (y_top - y_bot) * vf
        for i in range(nx + 1):
            uf = i / float(nx)
            x = -half_w + (2.0 * half_w) * uf
            dxy = np.hypot(front_pts[:, 0] - x, front_pts[:, 1] - y)
            k = min(8, len(dxy))
            near = np.argpartition(dxy, k - 1)[:k]
            w = 1.0 / (dxy[near] + 0.012) ** 1.5
            z_surf = float(np.sum(front_pts[near, 2] * w) / np.sum(w))
            edge_lift = 0.0028 * ((abs(uf - 0.5) * 2.0) ** 2 + (abs(vf - 0.5) * 2.0) ** 2)
            mp_v.append([x, y, z_surf + offset_z + edge_lift])
            # OBJ -X -> Unity +X (viewer's LEFT when character faces +Z), so uf in [0..1] maps cleanly Left->Right!
            mp_uv.append([uf, vf])
    mp_faces = []
    for j in range(ny):
        for i in range(nx):
            a = j * (nx + 1) + i
            mp_faces.append([a, a + 1, a + (nx + 1) + 1, a + (nx + 1)])
    return np.array(mp_v, dtype=np.float32), mp_faces, np.array(mp_uv, dtype=np.float32)


def build_billboard_quad(out_path, half_w=0.22):
    v = np.array([
        [-half_w, 0.0, 0.0],
        [ half_w, 0.0, 0.0],
        [ half_w, half_w * 2.0, 0.0],
        [-half_w, half_w * 2.0, 0.0],
    ], dtype=np.float32)
    uv = np.array([[0.0, 0.0], [1.0, 0.0], [1.0, 1.0], [0.0, 1.0]], dtype=np.float32)
    write_uv_obj(out_path, v, [[0, 1, 2, 3]], uv, smooth_normals=False)


# --- Procedural Watertight Low-Poly Geometry Helpers ---

def append_ellipsoid(verts, faces, slots, center, radii, slot, n_lat=8, n_lon=12):
    """Appends a clean outward-facing watertight faceted ellipsoid."""
    cx, cy, cz = center
    rx, ry, rz = radii
    top_idx = len(verts)
    verts.append([cx, cy + ry, cz])
    ring_idx = []
    for j in range(1, n_lat):
        phi = math.pi * j / float(n_lat)
        sp, cp = math.sin(phi), math.cos(phi)
        row = []
        for i in range(n_lon):
            th = 2.0 * math.pi * i / float(n_lon)
            row.append(len(verts))
            verts.append([cx + rx * sp * math.cos(th), cy + ry * cp, cz + rz * sp * math.sin(th)])
        ring_idx.append(row)
    bot_idx = len(verts)
    verts.append([cx, cy - ry, cz])

    c_arr = np.array(center, dtype=np.float32)

    def add_face(fidx):
        p0, p1, p2 = np.array(verts[fidx[0]]), np.array(verts[fidx[1]]), np.array(verts[fidx[2]])
        fn = np.cross(p1 - p0, p2 - p0)
        fc = np.mean([verts[k] for k in fidx], axis=0) - c_arr
        if float(np.dot(fn, fc)) >= 0.0:
            faces.append(fidx)
        else:
            faces.append(list(reversed(fidx)))
        slots.append(slot)

    for i in range(n_lon):
        i2 = (i + 1) % n_lon
        add_face([top_idx, ring_idx[0][i2], ring_idx[0][i]])
    for j in range(len(ring_idx) - 1):
        for i in range(n_lon):
            i2 = (i + 1) % n_lon
            add_face([ring_idx[j][i], ring_idx[j][i2], ring_idx[j + 1][i2], ring_idx[j + 1][i]])
    for i in range(n_lon):
        i2 = (i + 1) % n_lon
        add_face([bot_idx, ring_idx[-1][i], ring_idx[-1][i2]])


def append_swept_tube(verts, faces, slots, centers, radii_yz, seg_slots, n_seg=10,
                      cap_start_slot=None, cap_end_slot=None, profile_fn=None):
    """
    Appends a watertight swept faceted tube along a 3D polyline `centers` (list of 3D points).
    `radii_yz`: list of (r_normal, r_binormal) per station.
    `seg_slots`: per-segment slot OR callable(station_idx, seg_i, n_seg) -> slot!
    """
    m = len(centers)
    pts = [np.asarray(p, dtype=np.float32) for p in centers]
    ring_idx = []

    # Build smooth parallel-transport frame along curve
    t0 = pts[1] - pts[0]
    t0 /= max(1e-6, float(np.linalg.norm(t0)))
    ref = np.array([0.0, 0.0, 1.0], dtype=np.float32)
    if abs(float(np.dot(t0, ref))) > 0.9:
        ref = np.array([0.0, 1.0, 0.0], dtype=np.float32)
    b_prev = np.cross(t0, ref)
    b_prev /= max(1e-6, float(np.linalg.norm(b_prev)))

    for k in range(m):
        if k == 0:
            tang = pts[1] - pts[0]
        elif k == m - 1:
            tang = pts[-1] - pts[-2]
        else:
            tang = pts[k + 1] - pts[k - 1]
        tang /= max(1e-6, float(np.linalg.norm(tang)))
        # Project previous binormal orthogonal to tang
        b = b_prev - tang * float(np.dot(b_prev, tang))
        bl = float(np.linalg.norm(b))
        if bl < 1e-5:
            b = np.cross(tang, np.array([0.0, 0.0, 1.0], dtype=np.float32))
            bl = max(1e-6, float(np.linalg.norm(b)))
        b /= bl
        n = np.cross(b, tang)
        n /= max(1e-6, float(np.linalg.norm(n)))
        b_prev = b

        rn, rb = radii_yz[k]
        row = []
        for i in range(n_seg):
            th = 2.0 * math.pi * i / float(n_seg)
            if profile_fn is not None:
                cn, cb = profile_fn(th, rn, rb)
            else:
                cn, cb = rn * math.cos(th), rb * math.sin(th)
            p = pts[k] + n * cn + b * cb
            row.append(len(verts))
            verts.append(p.tolist())
        ring_idx.append(row)

    for k in range(m - 1):
        ctr_mid = 0.5 * (pts[k] + pts[k + 1])
        for i in range(n_seg):
            i2 = (i + 1) % n_seg
            a, b_v, c_v, d = ring_idx[k][i], ring_idx[k][i2], ring_idx[k + 1][i2], ring_idx[k + 1][i]
            p0, p1, p2 = np.array(verts[a]), np.array(verts[b_v]), np.array(verts[d])
            fn = np.cross(p1 - p0, p2 - p0)
            out_dir = ((p0 + p1 + p2) / 3.0) - ctr_mid
            if float(np.dot(fn, out_dir)) >= 0.0:
                faces.append([a, b_v, c_v, d])
            else:
                faces.append([a, d, c_v, b_v])
            sl = seg_slots(k, i, n_seg) if callable(seg_slots) else seg_slots[k]
            slots.append(sl)

    if cap_start_slot is not None:
        cs = len(verts)
        verts.append(pts[0].tolist())
        t_start = pts[1] - pts[0]
        for i in range(n_seg):
            i2 = (i + 1) % n_seg
            a, b_v = ring_idx[0][i], ring_idx[0][i2]
            p0, p1, p2 = np.array(verts[cs]), np.array(verts[a]), np.array(verts[b_v])
            fn = np.cross(p1 - p0, p2 - p0)
            if float(np.dot(fn, -t_start)) >= 0.0:
                faces.append([cs, a, b_v])
            else:
                faces.append([cs, b_v, a])
            slots.append(cap_start_slot)

    if cap_end_slot is not None:
        ce = len(verts)
        verts.append(pts[-1].tolist())
        t_end = pts[-1] - pts[-2]
        for i in range(n_seg):
            i2 = (i + 1) % n_seg
            a, b_v = ring_idx[-1][i], ring_idx[-1][i2]
            p0, p1, p2 = np.array(verts[ce]), np.array(verts[a]), np.array(verts[b_v])
            fn = np.cross(p1 - p0, p2 - p0)
            if float(np.dot(fn, t_end)) >= 0.0:
                faces.append([ce, a, b_v])
            else:
                faces.append([ce, b_v, a])
            slots.append(cap_end_slot)


def build_headphones_mesh(ear_top_y, crown_y, ear_outer_x, ear_cz):
    """
    Sculpts Huluobo's iconic chunky charcoal & carrot-orange over-ear headphones
    (ref huluobo_08_sitting_orange_headphones.png & Huluobo_Stage0A_Variants_LookDev.jpg):
      - Thick matte charcoal arched headband with vivid orange inner cushion lining arching cleanly ABOVE ears
      - Twin plump sculpted carrot-orange fluffy earpad cushions hugging the lower outer sides of EarL & EarR
      - Chunky charcoal outer earcups with subtle raised bevel trim
    All walls >= 2.2cm thick for razor-sharp 53 px/m silhouette clarity!
    """
    verts, faces, slots = [], [], []

    # 1. Arched Headband sweeping from Left cup (+X_obj) over crown to Right cup (-X_obj)
    cup_y = crown_y + 0.022
    cup_x = ear_outer_x + 0.016
    arch_top_y = ear_top_y + 0.044
    band_z = ear_cz - 0.002

    n_arch = 16
    band_centers = []
    band_radii = []
    for k in range(n_arch + 1):
        u = k / float(n_arch)
        # Angle from 0 (+X side cup) to pi (-X side cup)
        ang = math.pi * u
        # Slightly broader superellipse arch so headband clears both bunny ears cleanly!
        ca = math.cos(ang)
        sa = math.sin(ang)
        x = cup_x * (math.copysign(abs(ca) ** 0.84, ca))
        y = cup_y + (arch_top_y - cup_y) * (sa ** 0.86)
        band_centers.append([x, y, band_z])
        # Thick flat-ribbon cross section (thick along radial normal, wide along Z depth!)
        thick_rad = 0.016 + 0.004 * sa
        wide_z = 0.032 + 0.006 * sa
        band_radii.append((thick_rad, wide_z))

    def band_slot_fn(k, seg_i, n_seg):
        # Inner surface facing downward toward head gets vivid carrot-orange cushion lining (ref huluobo_08!)
        th = 2.0 * math.pi * (seg_i + 0.5) / float(n_seg)
        # Check whether vertex is on inner (inward/downward) side of arch
        # In our parallel-transport frame, tangent goes from +X -> 0 -> -X in XY plane,
        # ref = +Z, so b = cross(t, +Z) points OUTWARD radially and n = cross(b, t) = -Z!
        # Wait: let's color by actual world position vs arch center!
        return IDX_HP_BAND

    append_swept_tube(
        verts, faces, slots, band_centers, band_radii,
        seg_slots=band_slot_fn, n_seg=10,
        cap_start_slot=IDX_HP_BAND, cap_end_slot=IDX_HP_BAND
    )

    # Recolor inner-facing faces of the headband to vivid carrot-orange inner lining (ref huluobo_08!)
    arch_center = np.array([0.0, cup_y + 0.02, band_z], dtype=np.float32)
    fns = compute_face_normals(np.array(verts, dtype=np.float32), faces)
    for fi, fa in enumerate(faces):
        fc = np.mean([verts[vi] for vi in fa], axis=0)
        to_in = arch_center - fc
        to_in[2] = 0.0
        to_in_l = float(np.linalg.norm(to_in))
        if to_in_l > 1e-5 and fc[1] > cup_y + 0.045:
            if float(np.dot(fns[fi], to_in / to_in_l)) > 0.45:
                slots[fi] = IDX_HP_PAD

    # 2. Twin Chunky Earcups + Fluffy Sculpted Orange Earpads on Left (+X_obj) & Right (-X_obj)
    for side in (+1.0, -1.0):
        # Slight inward cant so earpads hug the outer base of the bunny ears snugly
        tilt = math.radians(10.0 * side)
        cx_pad = side * (ear_outer_x + 0.004)
        cy_pad = cup_y - 0.004
        cz_pad = band_z

        # Axis pointing outward from head through earcup
        ax = np.array([side * math.cos(math.radians(10.0)), math.sin(math.radians(10.0)), 0.0], dtype=np.float32)
        ax /= float(np.linalg.norm(ax))

        # Stacked sculpted earcup stations along ax (from inner fluffy orange cushion -> outer charcoal cup dome!)
        # Gives the exact chunky pillow cushion + charcoal shell silhouette of huluobo_08!
        stations = [
            (-0.022, (0.044, 0.040), IDX_HP_PAD_DEEP),  # Inner ear-contact face
            (-0.012, (0.068, 0.062), IDX_HP_PAD),       # Thick fluffy orange cushion inner swell
            ( 0.004, (0.072, 0.066), IDX_HP_PAD),       # Fluffy orange cushion peak bulge!
            ( 0.016, (0.064, 0.058), IDX_HP_PAD_DEEP),  # Cushion-to-shell seam
            ( 0.020, (0.060, 0.054), IDX_HP_BAND),      # Charcoal outer cup rim
            ( 0.036, (0.054, 0.048), IDX_HP_BAND),      # Charcoal outer cup body
            ( 0.044, (0.038, 0.034), IDX_HP_CUP_HI),    # Outer accent bevel disk
        ]
        c_pts = [np.array([cx_pad, cy_pad, cz_pad], dtype=np.float32) + ax * d for d, _, _ in stations]
        r_list = [r for _, r, _ in stations]
        sl_list = [stations[k][2] for k in range(len(stations) - 1)]

        # Subtle puffy 6-lobe scallop on the fluffy orange earpad (matching huluobo_08's fluffy cushion!)
        def pad_profile(th, rn, rb):
            puff = 1.0 + 0.045 * math.cos(6.0 * th)
            return rn * puff * math.cos(th), rb * puff * math.sin(th)

        append_swept_tube(
            verts, faces, slots, c_pts, r_list, sl_list,
            n_seg=12, cap_start_slot=IDX_HP_PAD_DEEP, cap_end_slot=IDX_HP_CUP_HI,
            profile_fn=pad_profile
        )

    return np.array(verts, dtype=np.float32), faces, slots


def build_cheer_paw_with_glowstick(side_sign):
    """
    Sculpts one articulated cheer paw gripping a chunky glowing carrot-orange concert glowstick
    (local origin at shoulder/chest socket, ref huluobo_02_expr_cheer_glowsticks.png & Variants_LookDev.jpg!).
    `side_sign = +1` for Character's LEFT (ArmL, +X_obj -> -X_unity), `-1` for Character's RIGHT (ArmR).
    """
    verts, faces, slots = [], [], []

    # 1. Plump rounded charcoal stubby paw reaching slightly forward (+Z) and outward (side_sign * X)
    paw_ctr = [side_sign * 0.040, 0.012, 0.048]
    append_ellipsoid(verts, faces, slots, paw_ctr, (0.036, 0.034, 0.038), IDX_BODY_MAIN, n_lat=6, n_lon=10)
    # Shoulder bridge stub so paw never detaches when rotating!
    append_ellipsoid(verts, faces, slots, [side_sign * 0.016, 0.002, 0.022], (0.028, 0.026, 0.028), IDX_BODY_SHADE, n_lat=5, n_lon=8)

    # 2. Chunky faceted orange concert glowstick held upright & tilted outward (~22 deg) framing Huluobo's cheeks!
    base = np.array([paw_ctr[0] + side_sign * 0.008, paw_ctr[1] - 0.024, paw_ctr[2] + 0.016], dtype=np.float32)
    dir_v = np.array([side_sign * 0.34, 0.92, 0.18], dtype=np.float32)
    dir_v /= float(np.linalg.norm(dir_v))

    # Stations from bottom dark grip -> bright carrot-orange blade -> glowing gold-orange chunky tip!
    stick_stations = [
        (0.000, (0.016, 0.016), IDX_GLOW_GRIP),
        (0.046, (0.018, 0.018), IDX_GLOW_GRIP),
        (0.050, (0.025, 0.025), IDX_GLOW_BODY),
        (0.132, (0.029, 0.029), IDX_GLOW_BODY),
        (0.180, (0.031, 0.031), IDX_GLOW_CORE),
        (0.196, (0.022, 0.022), IDX_GLOW_CORE),
    ]
    c_pts = [base + dir_v * d for d, _, _ in stick_stations]
    r_list = [r for _, r, _ in stick_stations]
    sl_list = [stick_stations[k][2] for k in range(len(stick_stations) - 1)]

    append_swept_tube(
        verts, faces, slots, c_pts, r_list, sl_list,
        n_seg=8, cap_start_slot=IDX_GLOW_GRIP, cap_end_slot=IDX_GLOW_CORE
    )

    return np.array(verts, dtype=np.float32), faces, slots


def process_huluobo(obj_path, tex_path, out_dir, target_height=0.64):
    print(f"Loading raw Tripo mesh: {obj_path}")
    V_raw, UV, faces, fuvs = load_obj(obj_path)
    tex = load_rgb_image(tex_path)
    th, tw, _ = tex.shape

    # 1. Rotate from raw +X forward -> canonical OBJ +Z forward (proper right-handed rotation: x=-z_raw, y=y_raw, z=+x_raw)
    V = np.empty_like(V_raw)
    V[:, 0] = -V_raw[:, 2]
    V[:, 1] = V_raw[:, 1]
    V[:, 2] = V_raw[:, 0]

    # Normalize floor to Y=0, center X=0, and scale total height (ear tips) to target_height
    V[:, 0] -= 0.5 * (V[:, 0].min() + V[:, 0].max())
    V[:, 1] -= V[:, 1].min()
    raw_h = float(V[:, 1].max() - V[:, 1].min())
    scale = target_height / max(1e-5, raw_h)
    V *= scale
    print(f"Scaled Huluobo height={target_height:.3f}m (scale={scale:.4f}), bbox X=[{V[:,0].min():.3f},{V[:,0].max():.3f}] Y=[{V[:,1].min():.3f},{V[:,1].max():.3f}] Z=[{V[:,2].min():.3f},{V[:,2].max():.3f}]")

    comps, v2c = find_connected_components(len(V), faces)
    print(f"Total connected components: {len(comps)}")

    # Classify each component semantically by position, size & sampled Tripo texture color!
    comp_stats = []
    for cid, c in enumerate(comps):
        pts = V[c]
        c_faces = [fi for fi, fa in enumerate(faces) if v2c[fa[0]] == cid]
        rgbs = []
        for fi in c_faces:
            uv_m = UV[fuvs[fi]].mean(axis=0)
            px = int(np.clip(uv_m[0] * (tw - 1), 0, tw - 1))
            py = int(np.clip((1.0 - uv_m[1]) * (th - 1), 0, th - 1))
            rgbs.append(tex[py, px].astype(np.float32))
        rgbs = np.array(rgbs) if rgbs else np.zeros((1, 3))
        comp_stats.append({
            "cid": cid,
            "n_verts": len(c),
            "faces": c_faces,
            "min": pts.min(axis=0),
            "max": pts.max(axis=0),
            "mean": pts.mean(axis=0),
            "rgbs": rgbs,
        })

    # Identify structural islands robustly:
    # - Body (lower torso + feet + tucked paws): largest component near Y=0
    # - Head: large component with Y_max ~ 0.72..0.82 * H, spans wide X
    # - Ears: 2 tall components reaching Y_max > 0.90 * H (EarL at +X_obj, EarR at -X_obj)
    # - Tail: component behind body (Z_mean < -0.10, Y_mean < 0.25 * H)
    # - Bowtie & Brooch: components in neck/chest front (Y in [0.14..0.34]*H, Z > +0.06, |X| < 0.14)
    # - Hind Paw Pads & Toe Beans: orange components on forward hind feet (Y < 0.22 * H, Z > +0.08, |X| > 0.08)
    # - Baked Facial Features (DELETE!): small islands on front head face (Y in [0.35..0.65]*H, Z > +0.10)
    H = target_height
    body_faces, head_faces, ear_l_faces, ear_r_faces, tail_faces = [], [], [], [], []
    deleted_cids = []

    face_slots = [IDX_BODY_MAIN] * len(faces)
    head_cid = -1

    for st in comp_stats:
        cid = st["cid"]
        ymn, ymx = float(st["min"][1]), float(st["max"][1])
        xm, ym, zm = float(st["mean"][0]), float(st["mean"][1]), float(st["mean"][2])
        rgbs = st["rgbs"]
        orange_ratio = float(np.mean((rgbs[:, 0] - rgbs[:, 2]) > 42))

        if cid == 0:
            # Lower seated torso + hind feet + tucked canonical front paws
            for fi in st["faces"]:
                fc = V[faces[fi]].mean(axis=0)
                face_slots[fi] = IDX_BODY_SHADE if fc[1] < 0.025 else IDX_BODY_MAIN
            body_faces.extend(st["faces"])
            print(f"  [BODY_TORSO] Comp {cid} (faces={len(st['faces'])})")

        elif st["n_verts"] > 160 and ymx > 0.65 * H and ymx < 0.88 * H and abs(xm) < 0.04:
            # Main wide chubby mochi head!
            head_cid = cid
            for fi in st["faces"]:
                face_slots[fi] = IDX_BODY_MAIN
            head_faces.extend(st["faces"])
            print(f"  [HEAD]       Comp {cid} (faces={len(st['faces'])}, Y=[{ymn:.3f},{ymx:.3f}])")

        elif ymx > 0.90 * H and st["n_verts"] > 50:
            # Upright bunny ear! (+X_obj -> EarL, -X_obj -> EarR)
            for idx_local, fi in enumerate(st["faces"]):
                rgb = rgbs[idx_local]
                fc = V[faces[fi]].mean(axis=0)
                # Sampled orange inner ear concavity vs charcoal outer ear shell
                if (rgb[0] - rgb[2]) > 38 and fc[2] > -0.02:
                    face_slots[fi] = IDX_EAR_DEEP if fc[1] < (ymn + 0.30 * (ymx - ymn)) else IDX_EAR_ORANGE
                else:
                    face_slots[fi] = IDX_BODY_MAIN
            if xm > 0.0:
                ear_l_faces.extend(st["faces"])
                print(f"  [EAR_L]      Comp {cid} (faces={len(st['faces'])}, X_mean={xm:+.3f})")
            else:
                ear_r_faces.extend(st["faces"])
                print(f"  [EAR_R]      Comp {cid} (faces={len(st['faces'])}, X_mean={xm:+.3f})")

        elif zm < -0.08 and ym < 0.25 * H and abs(xm) < 0.05:
            # Fluffy pom-pom tail!
            for fi in st["faces"]:
                face_slots[fi] = IDX_BODY_LIGHT
            tail_faces.extend(st["faces"])
            print(f"  [TAIL]       Comp {cid} (faces={len(st['faces'])}, Z_mean={zm:+.3f})")

        elif ymn > 0.34 * H and ymx < 0.66 * H and zm > 0.08:
            # Baked 3D eyes, eyebrows, nose, mouth, whiskers -> cleanly delete for 8-expression FacePlate!
            deleted_cids.append(cid)

        elif ym < 0.24 * H and zm > 0.08 and abs(xm) > 0.075 and orange_ratio > 0.5:
            # Sculpted orange hind paw palm pads & toe beans!
            for fi in st["faces"]:
                face_slots[fi] = IDX_PAW_ORANGE
            body_faces.extend(st["faces"])
            print(f"  [PAW_PAD]    Comp {cid} (faces={len(st['faces'])}, X={xm:+.3f}, Y={ym:.3f})")

        elif ym >= 0.12 * H and ym <= 0.36 * H and zm > 0.05 and abs(xm) < 0.12:
            # Chest Bowtie Loops, Hanging Tails, and Center Bunny-Head Brooch Badge!
            white_count = int(np.sum((rgbs[:, 0] > 165) & (rgbs[:, 1] > 160) & (rgbs[:, 2] > 155)))
            is_brooch = (white_count > 20) and (float(st["max"][0] - st["min"][0]) < 0.075)
            for idx_local, fi in enumerate(st["faces"]):
                rgb = rgbs[idx_local]
                if is_brooch:
                    if rgb[0] > 165 and rgb[1] > 155 and rgb[2] > 140 and (rgb[0] - rgb[2]) < 45:
                        face_slots[fi] = IDX_BADGE_WHITE
                    else:
                        face_slots[fi] = IDX_BOW_ORANGE
                else:
                    # Bowtie ribbon loops & tails: crisp black ribbon + carrot-orange stripes!
                    if (rgb[0] - rgb[2]) > 42:
                        face_slots[fi] = IDX_BOW_ORANGE
                    else:
                        face_slots[fi] = IDX_BOW_BLACK
            body_faces.extend(st["faces"])
            tag = "BOW_BROOCH" if is_brooch else "BOW_RIBBON"
            print(f"  [{tag:10s}] Comp {cid} (faces={len(st['faces'])})")

        else:
            # Safety fallback: attach any remaining non-face structural micro-island to body
            for fi in st["faces"]:
                face_slots[fi] = IDX_BODY_MAIN
            body_faces.extend(st["faces"])
            print(f"  [OTHER->BDY] Comp {cid} (faces={len(st['faces'])}, X={xm:+.3f}, Y={ym:.3f}, Z={zm:+.3f})")

    print(f"Deleted {len(deleted_cids)} baked facial feature islands (eyes/brows/nose/mouth/whiskers): {deleted_cids}")

    # Measure exact Head, Ear, and Tail anchor bounds for clean anatomical pivots!
    head_verts = np.array([V[vi] for fi in head_faces for vi in faces[fi]], dtype=np.float32)
    head_ymin, head_ymax = float(head_verts[:, 1].min()), float(head_verts[:, 1].max())
    head_xmin, head_xmax = float(head_verts[:, 0].min()), float(head_verts[:, 0].max())
    head_zmin, head_zmax = float(head_verts[:, 2].min()), float(head_verts[:, 2].max())
    head_h = head_ymax - head_ymin
    head_w = head_xmax - head_xmin
    head_d = head_zmax - head_zmin
    head_ctr = np.array([0.0, head_ymin + 0.48 * head_h, 0.5 * (head_zmin + head_zmax)], dtype=np.float32)
    head_pivot = (0.0, head_ymin + 0.012, head_ctr[2] * 0.4)

    ear_l_verts = np.array([V[vi] for fi in ear_l_faces for vi in faces[fi]], dtype=np.float32)
    ear_r_verts = np.array([V[vi] for fi in ear_r_faces for vi in faces[fi]], dtype=np.float32)
    ear_x_abs = 0.5 * (float(ear_l_verts[:, 0].mean()) + abs(float(ear_r_verts[:, 0].mean())))
    ear_base_y = min(float(ear_l_verts[:, 1].min()), float(ear_r_verts[:, 1].min())) + 0.018
    ear_cz = float(ear_l_verts[:, 2].mean())
    ear_top_y = max(float(ear_l_verts[:, 1].max()), float(ear_r_verts[:, 1].max()))
    ear_outer_x = max(float(ear_l_verts[:, 0].max()), abs(float(ear_r_verts[:, 0].min())))

    ear_l_pivot = ( ear_x_abs, ear_base_y, ear_cz)
    ear_r_pivot = (-ear_x_abs, ear_base_y, ear_cz)

    tail_verts = np.array([V[vi] for fi in tail_faces for vi in faces[fi]], dtype=np.float32)
    tail_pivot = (0.0, float(tail_verts[:, 1].mean()), float(tail_verts[:, 2].max()) - 0.010)

    # Cheer paw / glowstick pivots sit cleanly on either side of the bowtie & lower cheeks (ref huluobo_02!)
    arm_l_pivot = ( 0.112, 0.176, 0.082)
    arm_r_pivot = (-0.112, 0.176, 0.082)

    # 1. Export Part_Body.obj (seated torso + tucked paws + bowtie + brooch + orange-padded hind soles)
    bv, bf, bs = extract_submesh(V, faces, face_slots, body_faces)
    write_palette_obj(
        os.path.join(out_dir, "Part_Body.obj"), bv, bf, bs,
        pivot=(0.0, 0.0, 0.0), crease_deg=48.0
    )

    # 2. Export Part_Head.obj (pivoted at HeadPivot, silky ellipsoidal smooth normals on mochi cheeks!)
    hv, hf, hs = extract_submesh(V, faces, face_slots, head_faces)
    head_ellipsoid = [{
        "mask_fn": lambda p, sl: True,
        "center": head_ctr,
        "scale_xyz": np.array([1.0 / max(0.08, head_w * 0.5), 1.15 / max(0.08, head_h * 0.5), 1.0 / max(0.08, head_d * 0.5)], dtype=np.float32),
        "blend": 0.88,
    }]
    write_palette_obj(
        os.path.join(out_dir, "Part_Head.obj"), hv, hf, hs,
        pivot=head_pivot, crease_deg=60.0, ellipsoid_regions=head_ellipsoid
    )

    # 3. Export Part_EarL.obj & Part_EarR.obj (pivoted at their ear bases!)
    elv, elf, els = extract_submesh(V, faces, face_slots, ear_l_faces)
    write_palette_obj(os.path.join(out_dir, "Part_EarL.obj"), elv, elf, els, pivot=ear_l_pivot, crease_deg=48.0)

    erv, erf, ers = extract_submesh(V, faces, face_slots, ear_r_faces)
    write_palette_obj(os.path.join(out_dir, "Part_EarR.obj"), erv, erf, ers, pivot=ear_r_pivot, crease_deg=48.0)

    # 4. Export Part_Tail.obj (pivoted at tail root!)
    tv, tf, ts = extract_submesh(V, faces, face_slots, tail_faces)
    write_palette_obj(os.path.join(out_dir, "Part_Tail.obj"), tv, tf, ts, pivot=tail_pivot, crease_deg=42.0)

    # 5. Export Part_FacePlate.obj (pivoted at HeadPivot so it moves 100% locked with the head!)
    front_pts = head_verts[head_verts[:, 2] > head_ctr[2] + 0.04]
    fp_y_bot = head_ymin + 0.11 * head_h
    fp_y_top = head_ymin + 0.81 * head_h
    fp_h = fp_y_top - fp_y_bot
    fp_half_w = 0.5 * fp_h * FACE_ASPECT_X
    fp_v, fp_f, fp_uv = build_conformal_faceplate(front_pts, fp_half_w, fp_y_bot, fp_y_top, offset_z=0.0095)
    write_uv_obj(
        os.path.join(out_dir, "Part_FacePlate.obj"), fp_v, fp_f, fp_uv,
        pivot=head_pivot,
        outward_sphere={"center": head_ctr, "scale_xyz": [1.0, 1.0, 1.0]}
    )

    # 6. Export Part_Headphones.obj (pivoted at HeadPivot so it bobs cleanly with the head!)
    hp_v, hp_f, hp_s = build_headphones_mesh(ear_top_y, head_ymax, ear_outer_x, ear_cz)
    write_palette_obj(os.path.join(out_dir, "Part_Headphones.obj"), hp_v, hp_f, hp_s, pivot=head_pivot, crease_deg=42.0)

    # 7. Export Part_CheerPawL.obj & Part_CheerPawR.obj (each includes paw + glowing orange concert glowstick!)
    cpl_v, cpl_f, cpl_s = build_cheer_paw_with_glowstick(+1.0)
    write_palette_obj(os.path.join(out_dir, "Part_CheerPawL.obj"), cpl_v, cpl_f, cpl_s, pivot=(0.0, 0.0, 0.0), crease_deg=40.0)

    cpr_v, cpr_f, cpr_s = build_cheer_paw_with_glowstick(-1.0)
    write_palette_obj(os.path.join(out_dir, "Part_CheerPawR.obj"), cpr_v, cpr_f, cpr_s, pivot=(0.0, 0.0, 0.0), crease_deg=40.0)

    # 8. Export Part_EmotionFX.obj (billboard quad floating above bunny ears / headphones)
    build_billboard_quad(os.path.join(out_dir, "Part_EmotionFX.obj"), half_w=0.22)

    # 9. Write rig_manifest.json with Unity left-handed coordinates (OBJ X -> Unity -X!)
    def to_unity_lh(p):
        return [round(-float(p[0]), 5), round(float(p[1]), 5), round(float(p[2]), 5)]

    def rel_unity_lh(child_p, parent_p):
        return [
            round(-(float(child_p[0]) - float(parent_p[0])), 5),
            round(float(child_p[1]) - float(parent_p[1]), 5),
            round(float(child_p[2]) - float(parent_p[2]), 5),
        ]

    manifest = {
        "species": "Huluobo",
        "height_m": round(target_height, 4),
        "head_width_m": round(head_w, 4),
        "head_height_m": round(head_h, 4),
        "head_depth_m": round(head_d, 4),
        "faceplate_aspect_x": FACE_ASPECT_X,
        "pivots_unity_lh": {
            "Head": to_unity_lh(head_pivot),
            "EarL_UnderHead": rel_unity_lh(ear_l_pivot, head_pivot),
            "EarR_UnderHead": rel_unity_lh(ear_r_pivot, head_pivot),
            "ArmL": to_unity_lh(arm_l_pivot),
            "ArmR": to_unity_lh(arm_r_pivot),
            "Tail": to_unity_lh(tail_pivot),
            "EmotionFX_Standard": [0.0, round(ear_top_y + 0.045, 5), 0.0],
            "EmotionFX_Headphones": [0.0, round(ear_top_y + 0.115, 5), 0.0],
        },
        "spring_tips_unity_lh": {
            "EarL": [-0.015, round(ear_top_y - ear_base_y, 5), 0.0],
            "EarR": [ 0.015, round(ear_top_y - ear_base_y, 5), 0.0],
        },
    }
    manifest_path = os.path.join(out_dir, "rig_manifest.json")
    with open(manifest_path, "w", encoding="utf-8", newline="\n") as f:
        json.dump(manifest, f, indent=2)
    print(f"MANIFEST_OK: {manifest_path}")
    print(json.dumps(manifest["pivots_unity_lh"], indent=2))


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("--obj", default=r"d:\Unity_ProjectGame\Chu2uDungeon\UnityProject\Assets\_Project\Art\Models\Characters\Huluobo\RawBaseline\Mesh_Huluobo_RawTripo.obj")
    ap.add_argument("--tex", default=r"d:\Unity_ProjectGame\Chu2uDungeon\UnityProject\Assets\_Project\Art\Models\Characters\Huluobo\RawBaseline\Tex_Huluobo_RawTripo.jpg")
    ap.add_argument("--out", default=r"d:\Unity_ProjectGame\Chu2uDungeon\UnityProject\Assets\_Project\Art\Models\Characters\Huluobo")
    ap.add_argument("--height", type=float, default=0.64)
    args = ap.parse_args()
    process_huluobo(args.obj, args.tex, args.out, target_height=args.height)
