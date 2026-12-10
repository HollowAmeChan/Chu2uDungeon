#!/usr/bin/env python3
"""
Tripo Smart Mesh P2 -> Articulated Palette-UV Chibi Pipeline for Diudiu (丢丢不丢丢 · SP Hidden Character).

Strictly follows Chu2uDungeon SOP v3.0:
  - Input: Natural-proportion high-craft Clay-LowPoly Tripo Smart Mesh P2 RawBaseline OBJ + JPG
  - Downstream Engine Overhead Adaptation:
      1. Spine-centered (+Z forward, Y=0 ground, Hair Top = 1.18m)
      2. Swaps raw head with shared _Shared/Canonical_Head.obj + _Shared/Canonical_FacePlate.obj
         (Spherical Normal Transfer, Swatch 0 SkinIvory, wide flat cheek slope, generous 34-deg mouth room)
      3. Preserves & cleanly positions Tripo's sculpted chunky 3D Big Teardrop Glasses (c02 + c13, 5 o'clock
         left-rim teardrop drip) right in front of Canonical_FacePlate with 100% open lenses!
      4. Splits low fluffy twin-tails (TwinTailL_0..1, TwinTailR_0..1) and thickened purple USB-plug
         mouse tail (Tail_0..1) into multi-segment PixelSpringBone chains with zero-gap ball collars!
      5. Curated 16-color pure palette PNG (Tex_Diudiu_Palette.png, FilterMode.Point) + rig_manifest.json.
"""

import argparse
import json
import math
import os
import struct
import zlib
from collections import defaultdict, deque
import numpy as np
from PIL import Image
import mesh_slicer_common as msc

DIUDIU_PALETTE = [
    ("SkinIvory",     (250, 224, 210)),  # 0  MANDATORY Skin (Canonical_Head UV Swatch 0 + arms/hands/legs/neck)
    ("HairNavy",      ( 76,  78, 138)),  # 1  fluffy twilight navy-indigo hair, twin-tails & outer mouse ears
    ("HairLavUnder",  (142, 130, 210)),  # 2  soft periwinkle-lavender inner hair underside highlights
    ("EarPink",       (246, 194, 206)),  # 3  blush-pink inner mouse ears
    ("EarLavFluff",   (188, 174, 234)),  # 4  fuzzy pale-lavender inner ear base tufts
    ("SproutMint",    (102, 212, 176)),  # 5  cute mint-green 2-leaf top sprout
    ("ClipCoral",     (242, 118, 146)),  # 6  twin diagonal coral-pink bangs barrettes
    ("RibbonPink",    (232, 138, 168)),  # 7  dusty-rose pink twin-tail bows & ribbon tails
    ("GlassesBrown",  ( 64,  40,  40)),  # 8  chunky sculpted dark warm espresso-brown teardrop glasses
    ("BlouseWhite",   (246, 246, 250)),  # 9  crisp white short-sleeve sailor blouse, collar stripes & ankle socks
    ("CollarNavy",    ( 58,  64,  98)),  # 10 deep slate-navy sailor V-collar & back flap
    ("TieCoral",      (230, 108,  70)),  # 11 warm coral-orange sailor necktie tab
    ("ShortsNavy",    ( 66,  70,  98)),  # 12 dark navy pleated culotte shorts
    ("MetalSilver",   (194, 200, 216)),  # 13 silver USB connector tip & twin waistband buttons
    ("ShoeBrown",     (108,  68,  56)),  # 14 oversized chunky warm dark-brown school loafers
    ("TailPurple",    (132, 120, 208)),  # 15 periwinkle-purple mouse tail cord & USB plug housing
]


def write_png_rgb(out_path, arr):
    h, w, c = arr.shape
    assert c == 3
    raw_rows = b"".join(b"\x00" + arr[y].tobytes() for y in range(h))
    compressed = zlib.compress(raw_rows, 9)

    def chunk(ctype, data):
        return struct.pack(">I", len(data)) + ctype + data + struct.pack(">I", zlib.crc32(ctype + data) & 0xFFFFFFFF)

    ihdr = struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0)
    with open(out_path, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n")
        f.write(chunk(b"IHDR", ihdr))
        f.write(chunk(b"IDAT", compressed))
        f.write(chunk(b"IEND", b""))


def write_palette_png(out_path):
    arr = np.zeros((16, 16, 3), dtype=np.uint8)
    for idx, (_, rgb) in enumerate(DIUDIU_PALETTE):
        arr[:, idx, :] = rgb
    write_png_rgb(out_path, arr)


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
    """+90 deg Y rotation from Tripo raw (+X front, +Y up, +Z right) to right-handed OBJ (+Z front, +Y up, +X left)."""
    ymin = float(V_raw[:, 1].min())
    ymax = float(V_raw[:, 1].max())
    scale = target_total_height / max(1e-5, ymax - ymin)
    V = np.empty_like(V_raw, dtype=np.float32)
    V[:, 0] = -V_raw[:, 2] * scale
    V[:, 1] = (V_raw[:, 1] - ymin) * scale
    V[:, 2] =  V_raw[:, 0] * scale
    return V, scale


def sample_face_rgb(fi, UV, face_uvs, tex):
    th, tw, _ = tex.shape
    u = float(np.mean([UV[ti][0] for ti in face_uvs[fi]]))
    v = 1.0 - float(np.mean([UV[ti][1] for ti in face_uvs[fi]]))
    return tex[int(np.clip(v * (th - 1), 0, th - 1)), int(np.clip(u * (tw - 1), 0, tw - 1))]


def write_part_obj(out_path, verts, faces, face_pal_indices, flat_normals=True):
    lines = ["# Chu2uDungeon Diudiu Articulated Chibi Part\n"]
    for x, y, z in verts:
        lines.append(f"v {x:.6f} {y:.6f} {z:.6f}\n")
    for idx in range(len(DIUDIU_PALETTE)):
        u = (idx + 0.5) / 16.0
        lines.append(f"vt {u:.6f} 0.500000\n")

    V_arr = np.array(verts, dtype=np.float32) if verts else np.zeros((0, 3), dtype=np.float32)
    vn_count = 0
    for fi, fa in enumerate(faces):
        if len(fa) < 3:
            continue
        p0, p1, p2 = V_arr[fa[0]], V_arr[fa[1]], V_arr[fa[2]]
        n = np.cross(p1 - p0, p2 - p0)
        nl = float(np.linalg.norm(n))
        n = n / nl if nl > 1e-8 else np.array([0.0, 1.0, 0.0], dtype=np.float32)
        vn_count += 1
        lines.append(f"vn {n[0]:.6f} {n[1]:.6f} {n[2]:.6f}\n")
        ti = int(face_pal_indices[fi]) + 1
        f_toks = [f"{vi + 1}/{ti}/{vn_count}" for vi in fa]
        lines.append("f " + " ".join(f_toks) + "\n")

    with open(out_path, "w", encoding="utf-8", newline="\n") as f:
        f.writelines(lines)


def append_sailor_collar_stripes(local_verts, local_faces, plist, piv, torso_world_pts):
    """Adds subtle crisp white double sailor collar stripes on back collar flap so 53 px/m back silhouette pops!"""
    z_back = float(torso_world_pts[:, 2].min())
    y_top = 0.625
    y_bot = 0.535
    x_half = 0.088
    for dy in (0.012, 0.030):
        y0 = y_bot + dy
        y1 = y0 + 0.0085
        z0 = z_back - 0.006
        z1 = z_back - 0.001
        pts = [
            [-x_half, y0, z0], [x_half, y0, z0], [x_half, y1, z0], [-x_half, y1, z0],
            [-x_half, y0, z1], [x_half, y0, z1], [x_half, y1, z1], [-x_half, y1, z1],
        ]
        base = len(local_verts)
        for p in pts:
            local_verts.append((np.array(p, dtype=np.float32) - piv).tolist())
        # Back face + bottom/top/sides
        local_faces.append([base + 1, base + 0, base + 3, base + 2])
        plist.append(9)  # BlouseWhite
        local_faces.append([base + 3, base + 2, base + 6, base + 7])
        plist.append(9)


def process_diudiu(obj_path, tex_path, out_dir, total_height=1.265, head_lift_y=0.008, hair_scale_x=1.11, hair_scale_y=0.985):
    os.makedirs(out_dir, exist_ok=True)
    V_raw, UV, faces, face_uvs = load_obj(obj_path)
    tex = np.array(Image.open(tex_path).convert("RGB"))

    V, _ = transform_raw_to_unity(V_raw, total_height)
    comps, vert_to_comp = find_connected_components(len(V), faces)

    comp_face_ids = defaultdict(list)
    for fi, fa in enumerate(faces):
        comp_face_ids[vert_to_comp[fa[0]]].append(fi)

    # Center anatomical spine strictly on X = 0 using the two symmetric wire-stick legs (Y in [0.18..0.38], nv=30..55)!
    leg_stick_cids = []
    for cid, vs in enumerate(comps):
        pts = V[vs]
        if 20 <= len(vs) <= 60 and 0.16 <= pts[:, 1].min() <= 0.25 and 0.30 <= pts[:, 1].max() <= 0.42:
            leg_stick_cids.append(cid)
    if len(leg_stick_cids) >= 2:
        spine_x = float(np.mean([V[comps[c], 0].mean() for c in leg_stick_cids[:2]]))
    else:
        spine_x = float(V[comps[1], 0].mean())
    V[:, 0] -= spine_x

    # Inspect every connected island to map cleanly to semantic parts!
    island_info = {}
    for cid, vs in enumerate(comps):
        pts = V[vs]
        fids = comp_face_ids[cid]
        cols = [sample_face_rgb(fi, UV, face_uvs, tex) for fi in fids[::max(1, len(fids) // 50)]]
        med_rgb = np.median(cols, axis=0) if cols else np.array([128, 128, 128])
        island_info[cid] = {
            "verts": vs,
            "fids": fids,
            "ymin": float(pts[:, 1].min()),
            "ymax": float(pts[:, 1].max()),
            "yc": float(pts[:, 1].mean()),
            "xmin": float(pts[:, 0].min()),
            "xmax": float(pts[:, 0].max()),
            "xc": float(pts[:, 0].mean()),
            "zmin": float(pts[:, 2].min()),
            "zmax": float(pts[:, 2].max()),
            "zc": float(pts[:, 2].mean()),
            "rgb": med_rgb,
            "nverts": len(vs),
        }

    # Semantic classification of every face into parts + 16-color palette index!
    part_faces = defaultdict(list)
    part_face_pals = defaultdict(list)
    dropped_cids = set()
    glasses_cids = []
    tail_cids = []
    clip_cids = []

    for cid, info in island_info.items():
        ymin, ymax, yc = info["ymin"], info["ymax"], info["yc"]
        xc, zc = info["xc"], info["zc"]
        r, g, b = [float(x) for x in info["rgb"]]
        n = info["nverts"]
        fids = info["fids"]

        # 1. DROP raw Tripo head (c04), raw mouth (c14), raw oval brow (c16), raw side human ears (c28/c29)
        #    -> replaced cleanly with _Shared/Canonical_Head.obj + _Shared/Canonical_FacePlate.obj!
        if cid == 4:
            dropped_cids.add(cid)
            continue
        if n <= 60 and 0.72 <= ymin and ymax <= 1.02 and zc > 0.14 and not (r < 80 and g < 55 and b < 55) and not (r > 165 and r > g + 45):
            # Raw mouth (c14) or raw oval brow (c16) on front face (never drop coral-pink bangs barrettes c23/c24!)
            if abs(xc) < 0.12:
                dropped_cids.add(cid)
                continue
        if n <= 35 and 0.74 <= ymin and ymax <= 0.89 and abs(xc) > 0.14 and abs(zc) < 0.06 and r > 180:
            # Raw side human ears (c28, c29)
            dropped_cids.add(cid)
            continue

        # 2. MAIN HAIR + LOW TWIN-TAILS (c00)
        if cid == 0:
            for fi in fids:
                fa = faces[fi]
                ctr = V[fa].mean(axis=0)
                fr, fg, fb = [float(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
                # Lavender inner-strand highlights vs deep twilight navy hair
                is_lav = (fr > 92 and fb > 125 and fr > fg + 6)
                pal = 2 if is_lav else 1
                # Split low fluffy twin-tails sitting behind the pink bows (Y < 0.665, Z < -0.025, |X| > 0.105)!
                if ctr[1] < 0.665 and ctr[2] < -0.025 and abs(ctr[0]) > 0.105:
                    tkey = "TwinTailL" if ctr[0] > 0 else "TwinTailR"
                    part_faces[tkey].append(fa)
                    part_face_pals[tkey].append(pal)
                else:
                    part_faces["Hair"].append(fa)
                    part_face_pals["Hair"].append(pal)
            continue

        # 3. TORSO (c01): white sailor blouse, navy collar + stripes, dark navy shorts, skin neck
        if cid == 1:
            for fi in fids:
                fa = faces[fi]
                ctr = V[fa].mean(axis=0)
                fr, fg, fb = [float(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
                lum = (fr + fg + fb) / 3.0
                if ctr[1] < 0.465:
                    pal = 12  # ShortsNavy
                elif ctr[1] > 0.635 and abs(ctr[0]) < 0.068 and fr > 165 and (fr - fb) > 16:
                    pal = 0   # SkinIvory neck
                elif lum < 120:
                    pal = 10  # CollarNavy
                else:
                    pal = 9   # BlouseWhite
                part_faces["Torso"].append(fa)
                part_face_pals["Torso"].append(pal)
            continue

        # 4. CORAL-ORANGE NECKTIE (c33, c34) & TINY SILVER SHORTS BUTTONS (c30, c31) -> Torso
        if 0.43 <= ymin and ymax <= 0.64 and zc > 0.08 and abs(xc) < 0.12 and n <= 35:
            pal = 11 if (r > 150 and r - b > 60) else 13  # TieCoral vs MetalSilver buttons
            for fi in fids:
                part_faces["Torso"].append(faces[fi])
                part_face_pals["Torso"].append(pal)
            continue

        # 5. BIG TEARDROP GLASSES (c02 main frames + c13 5-o'clock teardrop drip!) -> Glasses (mounted in HeadAcc!)
        if (cid == 2) or (0.70 <= ymin and ymax <= 0.80 and zc > 0.16 and r < 85 and g < 55 and b < 55):
            glasses_cids.append(cid)
            for fi in fids:
                part_faces["Glasses"].append(faces[fi])
                part_face_pals["Glasses"].append(8)  # GlassesBrown
            continue

        # 6. MOUSE EARS (c07, c08), LAVENDER EAR TUFTS (c09, c10), MINT SPROUT (c15), PINK CLIPS (c23, c24), PINK BOWS (c17, c18, c21, c22) -> HeadAcc
        if ymin >= 1.03:
            if g > r + 25 and g > 110:
                # Mint 2-leaf sprout!
                for fi in fids:
                    part_faces["HeadAcc"].append(faces[fi])
                    part_face_pals["HeadAcc"].append(5)  # SproutMint
            elif r > 130 and b > 160:
                # Lavender inner ear tufts!
                for fi in fids:
                    part_faces["HeadAcc"].append(faces[fi])
                    part_face_pals["HeadAcc"].append(4)  # EarLavFluff
            else:
                # Big round mouse ears (navy outer + blush-pink inner ear!)
                for fi in fids:
                    fr, fg, fb = [float(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
                    is_pink = (fr > 135 and fr > fb - 12 and fr > fg + 8)
                    part_faces["HeadAcc"].append(faces[fi])
                    part_face_pals["HeadAcc"].append(3 if is_pink else 1)  # EarPink vs HairNavy
            continue

        if 0.80 <= ymin and ymax <= 0.98 and zc > 0.12 and r > 165 and r > g + 45:
            # Twin diagonal coral-pink bangs barrettes (c23, c24)
            clip_cids.append(cid)
            for fi in fids:
                part_faces["HeadAcc"].append(faces[fi])
                part_face_pals["HeadAcc"].append(6)  # ClipCoral
            continue

        if 0.46 <= ymin and ymax <= 0.78 and zc < -0.10 and r > 165 and r > g + 35:
            # Dusty-rose pink twin-tail bows & ribbon tails (c17, c18, c21, c22)
            for fi in fids:
                part_faces["HeadAcc"].append(faces[fi])
                part_face_pals["HeadAcc"].append(7)  # RibbonPink
            continue

        # 7. PURPLE USB-PLUG MOUSE TAIL (c03 cord + c32 plug body + c25 silver metal tip!)
        if zc < -0.04 and ymax < 0.55 and (xc > -0.05) and ((b > r and b > 110) or (abs(r - g) < 18 and abs(g - b) < 18 and r > 110 and xc > 0.28)):
            tail_cids.append(cid)
            is_silver_tip = (abs(r - g) < 20 and abs(g - b) < 20 and r > 115 and xc > 0.30)
            pal = 13 if is_silver_tip else 15  # MetalSilver vs TailPurple
            for fi in fids:
                part_faces["Tail"].append(faces[fi])
                part_face_pals["Tail"].append(pal)
            continue

        # 8. WIRE-STICK ARMS + CHUNKY ROUND HANDS (c11, c12)
        if 0.33 <= ymin and ymax <= 0.62 and abs(xc) > 0.14 and r > 180:
            akey = "ArmL" if xc > 0 else "ArmR"
            for fi in fids:
                part_faces[akey].append(faces[fi])
                part_face_pals[akey].append(0)  # SkinIvory
            continue

        # 9. WIRE-STICK LEGS (c19, c20) + WHITE ANKLE SOCKS & CHUNKY BROWN LOAFERS (c05, c06, c26, c27)
        if ymax <= 0.38:
            lkey = "LegL" if xc > 0 else "LegR"
            if ymin >= 0.16:
                for fi in fids:
                    part_faces[lkey].append(faces[fi])
                    part_face_pals[lkey].append(0)  # SkinIvory stick leg
            else:
                for fi in fids:
                    fa = faces[fi]
                    ctr = V[fa].mean(axis=0)
                    fr, fg, fb = [float(x) for x in sample_face_rgb(fi, UV, face_uvs, tex)]
                    is_sock = (ctr[1] >= 0.112 and (fr + fg + fb) / 3.0 > 145)
                    part_faces[lkey].append(fa)
                    part_face_pals[lkey].append(9 if is_sock else 14)  # BlouseWhite sock vs ShoeBrown loafer
            continue

        # Fallback: attach any tiny leftover piece to closest logical part
        print(f"  [WARN] Fallback island cid={cid} nv={n} xc={xc:+.3f} yc={yc:+.3f} zc={zc:+.3f} rgb=({r:.0f},{g:.0f},{b:.0f})")
        for fi in fids:
            part_faces["Torso"].append(faces[fi])
            part_face_pals["Torso"].append(12)

    # =========================================================================
    # SOP v3.0 DOWNSTREAM ENGINE OVERHEAD ADAPTATION:
    #   - Lift head/hair/accessories slightly for crisp visible neck under 34-deg camera
    #   - Gentle Y stretch (1.03x) on hair dome to wrap cleanly over Canonical_Head (H=0.441m)
    #   - Align Big Teardrop Glasses cleanly in front of Canonical_FacePlate (+1.6cm clearance!)
    #   - Slightly thicken & lift purple USB mouse tail so cord & plug read boldly at 53 px/m!
    # =========================================================================
    chin_y = 0.678  # Locked to Komatsu golden Chin Y = 0.675m!
    head_pivot_y = chin_y

    # Shift Hair + HeadAcc + TwinTails slightly upward (+head_lift_y) and widen fluffy hair dome cleanly around Canonical_Head!
    head_group_vs = sorted({
        vi for p in ("Hair", "HeadAcc", "TwinTailL", "TwinTailR")
        for fa in part_faces[p] for vi in fa
    })
    for vi in head_group_vs:
        V[vi, 0] *= hair_scale_x
        V[vi, 1] = chin_y + head_lift_y + (V[vi, 1] - chin_y) * hair_scale_y

    # Lift & protrude BOTH twin diagonal coral-pink bangs barrettes (c23 + c24) cleanly above the big round glasses rim
    # so BOTH parallel diagonal pink hairpins pop unmistakably at 53 px/m (matching Stage 0A LookDev)!
    clip_vs = sorted({vi for cid in clip_cids for vi in comps[cid]})
    if clip_vs:
        c_pts = V[clip_vs]
        c_ctr = c_pts.mean(axis=0)
        for vi in clip_vs:
            V[vi] = c_ctr + (V[vi] - c_ctr) * np.array([1.08, 1.10, 1.08], dtype=np.float32)
            V[vi, 0] -= 0.012  # gently outward along bangs curve (viewer's left)
            V[vi, 1] += 0.036  # cleanly above upper-outer rim of Big Teardrop Glasses!
            V[vi, 2] += 0.016  # cleanly proud of navy bangs without floating in side profile!

    # Extend neck inside Torso cleanly upward into Canonical_Head base (zero collar gap!)
    torso_vs = sorted({vi for fa in part_faces["Torso"] for vi in fa})
    for vi in torso_vs:
        if V[vi, 1] > 0.65 and abs(V[vi, 0]) < 0.065:
            V[vi, 1] += head_lift_y + 0.014

    # Position sculpted Big Teardrop Glasses cleanly right in front of Canonical_FacePlate!
    # Canonical_FacePlate mounted with z_offset = -0.056 -> Z_front = +0.226m, Y_eyes = [chin + 0.085 .. chin + 0.215] = [0.763 .. 0.893]
    canonical_z_off = -0.056
    glasses_vs = sorted({vi for fa in part_faces["Glasses"] for vi in fa})
    if glasses_vs:
        g_pts = V[glasses_vs]
        gx_mid = float(0.5 * (g_pts[:, 0].min() + g_pts[:, 0].max()))
        gy_mid = float(0.5 * (g_pts[:, 1].min() + g_pts[:, 1].max()))
        gz_front = float(g_pts[:, 2].max())
        target_gy = chin_y + 0.148  # Centered squarely around Canonical_FacePlate eye band!
        target_gz_front = (0.282 + canonical_z_off) + 0.018  # +1.8cm cleanly in front of FacePlate!
        for vi in glasses_vs:
            # Subtle 1.03x frame width/height boost so big round lenses frame eyes with zero rim overlap!
            rx = (V[vi, 0] - gx_mid) * 1.03
            ry = (V[vi, 1] - gy_mid) * 1.04
            rz = V[vi, 2] - gz_front
            V[vi, 0] = rx
            V[vi, 1] = target_gy + ry
            V[vi, 2] = target_gz_front + rz

        # Merge positioned Glasses into HeadAcc so it inherits M_Diudiu_Palette (_StencilRef=0 -> ALWAYS crisp over eyes!)
        part_faces["HeadAcc"].extend(part_faces["Glasses"])
        part_face_pals["HeadAcc"].extend(part_face_pals["Glasses"])

    # Slightly thicken & lift the purple USB-plug mouse tail so cord stays bold 2px at 53 px/m and clears the floor!
    tail_vs = sorted({vi for fa in part_faces["Tail"] for vi in fa})
    if tail_vs:
        t_pts = V[tail_vs]
        tail_sorted = sorted(t_pts, key=lambda p: (abs(p[0]) - p[2] - p[1] * 0.5))
        t_root_init = np.mean(tail_sorted[:4], axis=0)
        # Gently lift outer USB tip (+0.075m) so it hovers stylishly well above shoe level & floor collision plane!
        for vi in tail_vs:
            rel = V[vi] - t_root_init
            t_out = np.clip(rel[0] / 0.36, 0.0, 1.0)
            rel[1] += 0.075 * (t_out ** 1.15)
            V[vi] = t_root_init + rel
        # Smooth radial normal thickening (+0.0055m on cord)
        t_vn = defaultdict(lambda: np.zeros(3, dtype=np.float32))
        for fa in part_faces["Tail"]:
            p0, p1, p2 = V[fa[0]], V[fa[1]], V[fa[2]]
            n = np.cross(p1 - p0, p2 - p0)
            nl = float(np.linalg.norm(n))
            if nl > 1e-8:
                n /= nl
                for vi in fa:
                    t_vn[vi] += n
        for vi in tail_vs:
            n = t_vn[vi]
            nl = float(np.linalg.norm(n))
            if nl > 1e-8:
                dist_r = float(np.linalg.norm(V[vi] - t_root_init))
                thick = 0.0055 * min(1.0, dist_r / 0.05)
                V[vi] += (n / nl) * thick

    # Compute exact anatomical pivots!
    def bounds_of(part_name):
        vset = sorted({vi for fa in part_faces[part_name] for vi in fa})
        pts = V[vset]
        return pts.min(axis=0), pts.max(axis=0), pts.mean(axis=0), pts

    t_min, t_max, _, torso_pts_final = bounds_of("Torso")
    al_min, al_max, _, _ = bounds_of("ArmL")
    ar_min, ar_max, _, _ = bounds_of("ArmR")
    ll_min, ll_max, ll_avg, _ = bounds_of("LegL")
    lr_min, lr_max, lr_avg, _ = bounds_of("LegR")
    _, _, _, tail_pts_final = bounds_of("Tail")

    tail_sorted_f = sorted(tail_pts_final, key=lambda p: (abs(p[0]) - p[2] - p[1] * 0.5))
    tail_root = np.mean(tail_sorted_f[:4], axis=0)

    twintail_roots = {}
    for tt_name in ("TwinTailL", "TwinTailR"):
        tt_vs = sorted({vi for fa in part_faces[tt_name] for vi in fa})
        pts = V[tt_vs]
        ymax_tt = float(pts[:, 1].max())
        top_pts = pts[pts[:, 1] >= ymax_tt - 0.035]
        twintail_roots[tt_name] = top_pts.mean(axis=0) if len(top_pts) else pts.mean(axis=0)

    pivots = {
        "Torso":     [0.0, float(t_min[1] + 0.04), 0.0],
        "Head":      [0.0, float(head_pivot_y), 0.0],
        "Hair":      [0.0, float(head_pivot_y), 0.0],
        "HeadAcc":   [0.0, float(head_pivot_y), 0.0],
        "FacePlate": [0.0, float(head_pivot_y), 0.0],
        "TwinTailL": [float(x) for x in twintail_roots["TwinTailL"]],
        "TwinTailR": [float(x) for x in twintail_roots["TwinTailR"]],
        "ArmL":      [float(al_min[0] + 0.01), float(al_max[1] - 0.015), float(0.5 * (al_min[2] + al_max[2]))],
        "ArmR":      [float(ar_max[0] - 0.01), float(ar_max[1] - 0.015), float(0.5 * (ar_min[2] + ar_max[2]))],
        "LegL":      [float(ll_avg[0]), float(ll_max[1] - 0.01), float(ll_avg[2] * 0.35)],
        "LegR":      [float(lr_avg[0]), float(lr_max[1] - 0.01), float(lr_avg[2] * 0.35)],
        "Tail":      [float(tail_root[0]), float(tail_root[1]), float(tail_root[2])],
    }

    manifest = {
        "character": "Diudiu",
        "height_meters": round(float(V[:, 1].max() - V[:, 1].min()), 4),
        "pivots_obj_rh": {k: [round(x, 5) for x in v] for k, v in pivots.items()},
        "pivots_unity_lh": {k: [round(-v[0], 5), round(v[1], 5), round(v[2], 5)] for k, v in pivots.items()},
        "spring_tips_unity_lh": {},
        "parts": {},
    }

    # Emit rigid articulated parts
    for part_name in ["Torso", "Hair", "HeadAcc", "ArmL", "ArmR", "LegL", "LegR"]:
        flist = part_faces[part_name]
        plist = list(part_face_pals[part_name])
        old_to_new = {}
        local_verts = []
        local_faces = []
        piv = np.array(pivots[part_name], dtype=np.float32)
        for fa in flist:
            new_fa = []
            for vi in fa:
                if vi not in old_to_new:
                    old_to_new[vi] = len(local_verts)
                    local_verts.append((V[vi] - piv).tolist())
                new_fa.append(old_to_new[vi])
            local_faces.append(new_fa)

        if part_name == "Torso":
            append_sailor_collar_stripes(local_verts, local_faces, plist, piv, torso_pts_final)

        obj_file = os.path.join(out_dir, f"Part_{part_name}.obj")
        write_part_obj(obj_file, local_verts, local_faces, face_pal_indices=plist, flat_normals=True)
        manifest["parts"][part_name] = {
            "file": f"Part_{part_name}.obj",
            "verts": len(local_verts),
            "polys": len(local_faces),
            "tris": sum(len(fa) - 2 for fa in local_faces),
        }

    # Emit multi-segment PixelSpringBone chains for low twin-tails (2-seg each) & USB mouse tail (2-seg)!
    def emit_chained_part(base_name, flist, plist, root_piv, cut_planes, overlap=0.036):
        segs = msc.slice_part_into_chain(V, flist, plist, root_piv, cut_planes, overlap_depth=overlap)
        for seg_idx, seg in enumerate(segs):
            seg_key = f"{base_name}_{seg_idx}"
            piv_rh = [round(float(x), 5) for x in seg["pivot_rh"]]
            piv_lh = [round(float(-seg["pivot_rh"][0]), 5), round(float(seg["pivot_rh"][1]), 5), round(float(seg["pivot_rh"][2]), 5)]
            manifest["pivots_obj_rh"][seg_key] = piv_rh
            manifest["pivots_unity_lh"][seg_key] = piv_lh
            tip_rh = seg["tip_rh"]
            manifest["spring_tips_unity_lh"][seg_key] = [round(float(-tip_rh[0]), 5), round(float(tip_rh[1]), 5), round(float(tip_rh[2]), 5)]

            obj_file = os.path.join(out_dir, f"Part_{seg_key}.obj")
            write_part_obj(obj_file, seg["verts"], seg["faces"], face_pal_indices=seg["pals"], flat_normals=True)
            manifest["parts"][seg_key] = {
                "file": f"Part_{seg_key}.obj",
                "verts": len(seg["verts"]),
                "polys": len(seg["faces"]),
                "tris": sum(len(fa) - 2 for fa in seg["faces"]),
            }

    for tt_name in ("TwinTailL", "TwinTailR"):
        tt_flist = part_faces[tt_name]
        tt_plist = list(part_face_pals[tt_name])
        tt_vs = sorted({vi for fa in tt_flist for vi in fa})
        tt_pts = V[tt_vs]
        y_top, y_bot = float(tt_pts[:, 1].max()), float(tt_pts[:, 1].min())
        y_mid = y_top - 0.50 * (y_top - y_bot)
        emit_chained_part(tt_name, tt_flist, tt_plist, np.array(pivots[tt_name], dtype=np.float32), [([0.0, -1.0, 0.0], -y_mid)], overlap=0.036)

    tail_root_arr = np.array(pivots["Tail"], dtype=np.float32)
    tail_cut_x = float(tail_root_arr[0] + 0.145)
    emit_chained_part("Tail", part_faces["Tail"], list(part_face_pals["Tail"]), tail_root_arr, [([1.0, 0.0, 0.0], tail_cut_x)], overlap=0.026)

    # Mount SOP v3.0 Shared Canonical Head + FacePlate (UV Swatch 0 = SkinIvory, spherical normals!)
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

    pal_path = os.path.join(out_dir, "Tex_Diudiu_Palette.png")
    write_palette_png(pal_path)

    manifest_path = os.path.join(out_dir, "rig_manifest.json")
    with open(manifest_path, "w", encoding="utf-8") as mf:
        json.dump(manifest, mf, indent=2)

    print(f"PROCESSED_DIUDIU_OK -> {out_dir}")
    print(f"Palette PNG: {os.path.getsize(pal_path)} B | Total Height (incl. ears/sprout): {manifest['height_meters']} m")
    print(f"Total parts: {len(manifest['parts'])}, Total tris: {sum(p['tris'] for p in manifest['parts'].values())}")
    for k, info in manifest["parts"].items():
        print(f"  {k:12s}: verts={info['verts']:4d}, tris={info['tris']:4d}, pivot_unity={manifest['pivots_unity_lh'][k]}")


if __name__ == "__main__":
    base = os.path.join(
        os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
        "UnityProject", "Assets", "_Project", "Art", "Models", "Characters", "Diudiu"
    )
    parser = argparse.ArgumentParser()
    parser.add_argument("--obj", default=os.path.join(base, "RawBaseline", "Mesh_Diudiu_RawTripo.obj"))
    parser.add_argument("--tex", default=os.path.join(base, "RawBaseline", "Tex_Diudiu_RawTripo.jpg"))
    parser.add_argument("--out", default=base)
    parser.add_argument("--height", type=float, default=1.265)
    parser.add_argument("--head-lift", type=float, default=0.008)
    parser.add_argument("--hair-scale-x", type=float, default=1.11)
    parser.add_argument("--hair-scale-y", type=float, default=0.985)
    args = parser.parse_args()
    process_diudiu(args.obj, args.tex, args.out, args.height, args.head_lift, args.hair_scale_x, args.hair_scale_y)
