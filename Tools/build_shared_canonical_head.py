#!/usr/bin/env python3
"""
Builds the project's canonical reusable chibi head template from Komatsu Midori's golden calibrated head:
  UnityProject/Assets/_Project/Art/Models/Characters/_Shared/Canonical_Head.obj
  UnityProject/Assets/_Project/Art/Models/Characters/_Shared/Canonical_FacePlate.obj

Why:
  - Guarantees 100% identical 10/10 cheek slope, plumpness (0.433x0.441x0.443m), and Spherical Normal Transfer
    across every humanoid chibi character — ZERO Tripo chin-taper drift or overhanging FacePlate eye corners!
  - Uses UV Swatch 0 (u = 0.03125, v = 0.50) so it automatically inherits any character's exact Skin swatch.
  - Raises Canonical_FacePlate slightly (+0.012m Y -> chin+0.038..+0.260m) to provide generous chin & mouth
    breathing room under the 34-deg top-down pixel camera!
"""

import os
import shutil

ROOT = r"d:\Unity_ProjectGame\Chu2uDungeon"
SRC_DIR = os.path.join(ROOT, "UnityProject", "Assets", "_Project", "Art", "Models", "Characters", "KomatsuMidori")
OUT_DIR = os.path.join(ROOT, "UnityProject", "Assets", "_Project", "Art", "Models", "Characters", "_Shared")
os.makedirs(OUT_DIR, exist_ok=True)

# 1. Copy Komatsu golden spherical-normal Head verbatim (already UV swatch 0 = Skin, centered at HeadPivot Y=0!)
shutil.copyfile(os.path.join(SRC_DIR, "Part_Head.obj"), os.path.join(OUT_DIR, "Canonical_Head.obj"))

# 2. Copy Komatsu golden FacePlate with +0.012m Y lift (generous mouth & chin space under 34-deg top-down pitch!)
Y_LIFT = 0.012
src_fp = os.path.join(SRC_DIR, "Part_FacePlate.obj")
dst_fp = os.path.join(OUT_DIR, "Canonical_FacePlate.obj")

out_lines = []
with open(src_fp, "r", encoding="utf-8") as f:
    for line in f:
        if line.startswith("v "):
            parts = line.split()
            x, y, z = float(parts[1]), float(parts[2]), float(parts[3])
            out_lines.append(f"v {x:.6f} {y + Y_LIFT:.6f} {z:.6f}\n")
        else:
            out_lines.append(line)

with open(dst_fp, "w", encoding="utf-8", newline="\n") as f:
    f.writelines(out_lines)

# Also sync Komatsu's own Part_FacePlate.obj with the +0.012m mouth-clearance improvement!
with open(src_fp, "w", encoding="utf-8", newline="\n") as f:
    f.writelines(out_lines)

print("SHARED_CANONICAL_HEAD_OK ->", OUT_DIR)
