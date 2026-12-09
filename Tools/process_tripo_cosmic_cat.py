#!/usr/bin/env python3
"""
Reusable Tripo Smart Mesh P2 -> Solid-Jelly Mascot / Monster Pipeline for Chu2uDungeon (Cosmic Cat).

Takes a Tripo Smart Mesh P2 OBJ + Color.jpg generated from a high-contrast sculptural 3-view sheet and outputs:
  1. Part_Body.obj       : Normalized (+Z forward, Y=0 ground, height=0.64m) watertight low-poly cat-eared jelly dome
                           + UFO saucer lip + 8-lobe scalloped skirt, with mouth dimple smoothly healed & crease-aware smooth normals!
  2. Part_Eyes.obj       : Symmetrical convex almond alien eye lenses cleanly extracted via albedo/symmetry & lifted +4mm for zero Z-fighting!
  3. Part_MouthPlate.obj : Conformal curved expression patch centered between the eyes, mapped [0..1] to 4x2 mouth atlas (^ / - / w / o ...)!
  4. Part_SignalWave.obj : Crisp quad perched above the cat's crown for the 6-frame 12 FPS pixel-art radio-wave broadcast animation!
  5. rig_manifest.json   : Exact dimensions & Unity LH attachment anchors for Chu2uCoreAssetsBuilder.
"""

import argparse
import json
import os
from collections import defaultdict
import numpy as np
from PIL import Image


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


def compute_face_normals(V, faces):
    fns = np.zeros((len(faces), 3), dtype=np.float32)
    for fi, fa in enumerate(faces):
        p0, p1, p2 = V[fa[0]], V[fa[1]], V[fa[2]]
        n = np.cross(p1 - p0, p2 - p0)
        nl = float(np.linalg.norm(n))
        fns[fi] = (n / nl) if nl > 1e-8 else np.array([0.0, 1.0, 0.0], dtype=np.float32)
    return fns


def write_obj_crease_normals(out_path, V, faces, uvs=None, crease_deg=52.0):
    """Writes clean OBJ with crease-aware smooth normals (silky jelly dome + crisp UFO rim & skirt creases!)."""
    fns = compute_face_normals(V, faces)
    cos_thresh = float(np.cos(np.radians(crease_deg)))

    vert_faces = defaultdict(list)
    for fi, fa in enumerate(faces):
        for vi in fa:
            vert_faces[vi].append(fi)

    # Compute per-corner smooth normals averaging neighboring faces within crease angle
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
            nis.append(len(corner_normals))
            corner_normals.append(cn)
        face_norm_indices.append(nis)

    with open(out_path, "w", encoding="utf-8", newline="\n") as f:
        f.write(f"# Chu2uDungeon Solid-Jelly Mascot Part: {os.path.basename(out_path)}\n")
        for x, y, z in V:
            f.write(f"v {x:.6f} {y:.6f} {z:.6f}\n")
        if uvs is not None:
            for u, v in uvs:
                f.write(f"vt {u:.6f} {v:.6f}\n")
        else:
            f.write("vt 0.500000 0.500000\n")
        for nx, ny, nz in corner_normals:
            f.write(f"vn {nx:.6f} {ny:.6f} {nz:.6f}\n")
        for fi, fa in enumerate(faces):
            nis = face_norm_indices[fi]
            if uvs is not None:
                toks = [f"{vi+1}/{vi+1}/{nis[k]+1}" for k, vi in enumerate(fa)]
            else:
                toks = [f"{vi+1}/1/{nis[k]+1}" for k, vi in enumerate(fa)]
            f.write("f " + " ".join(toks) + "\n")


def process_cosmic_cat(raw_obj, raw_tex, out_dir, target_height=0.64):
    os.makedirs(out_dir, exist_ok=True)
    V_raw, UV, faces, face_uvs = load_obj(raw_obj)
    tex = np.array(Image.open(raw_tex).convert("RGB"))
    th, tw, _ = tex.shape

    # Tripo raw has Front = +X, Up = +Y, Side = +-Z -> +90 deg rigid Y rotation maps Front to +Z!
    ymin, ymax = float(V_raw[:, 1].min()), float(V_raw[:, 1].max())
    scale = target_height / max(1e-5, ymax - ymin)
    V = np.empty_like(V_raw, dtype=np.float32)
    V[:, 0] = -V_raw[:, 2] * scale
    V[:, 1] = (V_raw[:, 1] - ymin) * scale
    V[:, 2] =  V_raw[:, 0] * scale
    # Center X/Z cleanly
    V[:, 0] -= 0.5 * (float(V[:, 0].min()) + float(V[:, 0].max()))
    V[:, 2] -= 0.5 * (float(V[:, 2].min()) + float(V[:, 2].max()))

    H = float(V[:, 1].max() - V[:, 1].min())
    W = float(V[:, 0].max() - V[:, 0].min())
    D = float(V[:, 2].max() - V[:, 2].min())

    # Build vertex & face adjacency
    v_adj = defaultdict(set)
    edge_faces = defaultdict(list)
    for fi, fa in enumerate(faces):
        n = len(fa)
        for k in range(n):
            a, b = fa[k], fa[(k + 1) % n]
            v_adj[a].add(b)
            v_adj[b].add(a)
            e = (min(a, b), max(a, b))
            edge_faces[e].append(fi)
    f_adj = defaultdict(list)
    for flist in edge_faces.values():
        if len(flist) == 2:
            f_adj[flist[0]].append(flist[1])
            f_adj[flist[1]].append(flist[0])

    # 1. Sample albedo per face & identify Mouth Dimple + Giant Almond Eyes!
    face_rgb = np.zeros((len(faces), 3), dtype=np.float32)
    face_center = np.zeros((len(faces), 3), dtype=np.float32)
    for fi, fa in enumerate(faces):
        face_center[fi] = V[fa].mean(axis=0)
        u = np.mean([UV[ti][0] for ti in face_uvs[fi]])
        v = 1.0 - np.mean([UV[ti][1] for ti in face_uvs[fi]])
        face_rgb[fi] = tex[int(np.clip(v * (th - 1), 0, th - 1)), int(np.clip(u * (tw - 1), 0, tw - 1))]

    # Heal tiny baked ^ mouth indentation smoothly (vertices on front cheek around mouth center!)
    mouth_faces = [
        fi for fi in range(len(faces))
        if face_center[fi, 2] > 0.22 and abs(face_center[fi, 0]) < 0.085
        and 0.16 < face_center[fi, 1] < 0.30
        and (face_rgb[fi, 0] < 90 and face_rgb[fi, 1] < 130)
    ]
    mouth_verts = set()
    for fi in mouth_faces:
        for vi in faces[fi]:
            mouth_verts.add(vi)
    # Expand 1 ring so lip crease around dimple heals completely smooth
    ring1 = set(mouth_verts)
    for vi in mouth_verts:
        ring1.update(v_adj[vi])
    # Iterative Laplacian smoothing strictly on mouth patch vertices
    V_healed = V.copy()
    for _ in range(10):
        V_next = V_healed.copy()
        for vi in ring1:
            nbs = list(v_adj[vi])
            if nbs:
                avg = V_healed[nbs].mean(axis=0)
                V_next[vi] = 0.25 * V_healed[vi] + 0.75 * avg
        V_healed = V_next
    V = V_healed

    # 2. Detect Giant Almond Eye faces cleanly (front cheek emerald-jade region!)
    # Forehead median is R~80, G~255; eyes are R<68 (or bright white upper eye rim next to deep emerald!)
    is_eye = np.zeros(len(faces), dtype=bool)
    for fi in range(len(faces)):
        fc = face_center[fi]
        r, g, b = face_rgb[fi]
        in_eye_box = (fc[2] > 0.01) and (0.075 < abs(fc[0]) < 0.37) and (0.20 < fc[1] < 0.51)
        if in_eye_box and (r < 68.0 and g > 140.0):
            is_eye[fi] = True

    # Include thin white-rimmed border faces immediately touching eye interior inside eye box (1-ring dilation + majority smooth!)
    eye_dilated = is_eye.copy()
    for fi in range(len(faces)):
        if is_eye[fi]:
            continue
        fc = face_center[fi]
        r, g, b = face_rgb[fi]
        in_eye_box = (fc[2] > 0.01) and (0.075 < abs(fc[0]) < 0.37) and (0.20 < fc[1] < 0.51)
        if in_eye_box and any(is_eye[nb] for nb in f_adj[fi]):
            # White specular border or edge emerald
            if r > 130.0 or r < 74.0:
                eye_dilated[fi] = True
    is_eye = eye_dilated

    # Fill 1-face holes & prune stray isolated speckles (2 passes)
    for _ in range(2):
        nxt = is_eye.copy()
        for fi in range(len(faces)):
            nbs = f_adj[fi]
            if not nbs:
                continue
            eye_nbs = sum(1 for nb in nbs if is_eye[nb])
            if not is_eye[fi] and eye_nbs >= max(2, len(nbs) - 1):
                nxt[fi] = True
            elif is_eye[fi] and eye_nbs <= 1:
                nxt[fi] = False
        is_eye = nxt

    # Enforce strict bilateral X-symmetry on eye face selection!
    eye_centers = face_center[is_eye]
    if len(eye_centers) > 0:
        sym = is_eye.copy()
        for fi in range(len(faces)):
            if sym[fi]:
                continue
            fc = face_center[fi]
            mirrored = np.array([-fc[0], fc[1], fc[2]], dtype=np.float32)
            dists = np.linalg.norm(eye_centers - mirrored[None, :], axis=1)
            if dists.min() < 0.018:
                sym[fi] = True
        is_eye = sym

    eye_face_ids = [fi for fi in range(len(faces)) if is_eye[fi]]
    print(f"Healed mouth verts: {len(ring1)} | Extracted eye faces: {len(eye_face_ids)} / {len(faces)}")

    # 3. Write watertight Part_Body.obj (ALL faces kept so zero pinholes behind eyes!)
    write_obj_crease_normals(os.path.join(out_dir, "Part_Body.obj"), V, faces, crease_deg=52.0)

    # 4. Write slightly proud convex Part_Eyes.obj (+0.0045m along smooth vertex normal for crisp rim & zero Z-fighting!)
    fns = compute_face_normals(V, faces)
    vn_smooth = np.zeros_like(V)
    for fi, fa in enumerate(faces):
        for vi in fa:
            vn_smooth[vi] += fns[fi]
    vnl = np.linalg.norm(vn_smooth, axis=1, keepdims=True)
    vn_smooth = np.where(vnl > 1e-8, vn_smooth / np.maximum(vnl, 1e-8), np.array([0, 0, 1], dtype=np.float32))

    eye_old_to_new = {}
    eye_verts = []
    eye_faces = []
    for fi in eye_face_ids:
        new_fa = []
        for vi in faces[fi]:
            if vi not in eye_old_to_new:
                eye_old_to_new[vi] = len(eye_verts)
                # Pop eye lens smoothly outward (+0.0045m) so convex gummy almond eyes sit proud & crisp!
                p = V[vi] + vn_smooth[vi] * 0.0045
                eye_verts.append(p.tolist())
            new_fa.append(eye_old_to_new[vi])
        eye_faces.append(new_fa)
    eye_verts_arr = np.array(eye_verts, dtype=np.float32)
    write_obj_crease_normals(os.path.join(out_dir, "Part_Eyes.obj"), eye_verts_arr, eye_faces, crease_deg=75.0)

    # 5. Build Conformal Curved Part_MouthPlate.obj hugging the smooth front cheek between the eyes!
    front_pts = V[(V[:, 2] > 0.16) & (np.abs(V[:, 0]) < 0.18) & (V[:, 1] > 0.14) & (V[:, 1] < 0.38)]
    half_w = 0.112
    y_bot, y_top = 0.195, 0.325
    nx, ny = 6, 4
    mp_v, mp_uv = [], []
    for j in range(ny + 1):
        vf = j / float(ny)
        y = y_bot + (y_top - y_bot) * vf
        for i in range(nx + 1):
            uf = i / float(nx)
            x = -half_w + (2.0 * half_w) * uf
            dxy = np.hypot(front_pts[:, 0] - x, front_pts[:, 1] - y)
            k = min(6, len(dxy))
            near = np.argpartition(dxy, k - 1)[:k]
            w = 1.0 / (dxy[near] + 0.012)
            z_surf = float(np.sum(front_pts[near, 2] * w) / np.sum(w))
            mp_v.append([x, y, z_surf + 0.010])
            mp_uv.append([uf, vf])
    mp_faces = []
    for j in range(ny):
        for i in range(nx):
            a = j * (nx + 1) + i
            mp_faces.append([a, a + 1, a + (nx + 1) + 1, a + (nx + 1)])
    write_obj_crease_normals(
        os.path.join(out_dir, "Part_MouthPlate.obj"),
        np.array(mp_v, dtype=np.float32),
        mp_faces,
        uvs=np.array(mp_uv, dtype=np.float32),
        crease_deg=90.0,
    )

    # 6. Build upright Part_SignalWave.obj quad perched right above the cat's crown (centered at local origin for billboarding!)
    sw_half = 0.32
    sw_v = np.array([
        [-sw_half, 0.0,         0.0],
        [ sw_half, 0.0,         0.0],
        [ sw_half, sw_half * 2, 0.0],
        [-sw_half, sw_half * 2, 0.0],
    ], dtype=np.float32)
    sw_uv = np.array([[0.0, 0.0], [1.0, 0.0], [1.0, 1.0], [0.0, 1.0]], dtype=np.float32)
    sw_faces = [[0, 1, 2, 3]]
    write_obj_crease_normals(os.path.join(out_dir, "Part_SignalWave.obj"), sw_v, sw_faces, uvs=sw_uv, crease_deg=90.0)

    manifest = {
        "creature": "CosmicCat",
        "height_meters": round(H, 4),
        "width_meters": round(W, 4),
        "depth_meters": round(D, 4),
        "signal_wave_anchor_y": round(H * 0.86, 4),
        "parts": {
            "Body": {"file": "Part_Body.obj", "verts": len(V), "tris": sum(len(f) - 2 for f in faces)},
            "Eyes": {"file": "Part_Eyes.obj", "verts": len(eye_verts_arr), "tris": sum(len(f) - 2 for f in eye_faces)},
            "MouthPlate": {"file": "Part_MouthPlate.obj", "verts": len(mp_v), "tris": len(mp_faces) * 2},
            "SignalWave": {"file": "Part_SignalWave.obj", "verts": 4, "tris": 2},
        },
    }
    with open(os.path.join(out_dir, "rig_manifest.json"), "w", encoding="utf-8") as mf:
        json.dump(manifest, mf, indent=2)

    print(f"COSMIC_CAT_PROCESSED_OK -> {out_dir}")
    print(f"Size: W={W:.3f}m H={H:.3f}m D={D:.3f}m | Body tris={manifest['parts']['Body']['tris']} | Eyes tris={manifest['parts']['Eyes']['tris']}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--obj", required=True)
    parser.add_argument("--tex", required=True)
    parser.add_argument("--out", required=True)
    parser.add_argument("--height", type=float, default=0.64)
    args = parser.parse_args()
    process_cosmic_cat(args.obj, args.tex, args.out, args.height)
