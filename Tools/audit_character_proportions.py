#!/usr/bin/env python3
"""
Chu2uDungeon Canonical Chibi Proportion Auditor (SOP v3.2).
Compares any processed character's 3D parts (Part_*.obj + rig_manifest.json) against
the locked Komatsu Midori Final Canonical Target Box (13 metrics including Net Neck Clearance),
reporting PASS / WARN / FAIL and exact recommended correction factors.
"""

import argparse
import json
import os
import sys
import numpy as np

# Locked Golden Canonical Metrics from Final Calibrated KomatsuMidori
CANONICAL = {
    "hair_top_y":      (1.182, 1.13, 1.23, "m",  "Canonical Hair Top (excluding tall hats/antennae)"),
    "chin_y":          (0.675, 0.63, 0.71, "m",  "Chin / Neck Base Y"),
    "head_w":          (0.433, 0.39, 0.48, "m",  "Head Skull Width"),
    "head_h":          (0.441, 0.40, 0.49, "m",  "Head Skull Height"),
    "head_d":          (0.443, 0.39, 0.49, "m",  "Head Skull Depth (front-back)"),
    "head_d_over_w":   (1.023, 0.90, 1.12, "x",  "Head Plumpness (Depth / Width)"),
    "hair_w":          (0.684, 0.63, 0.74, "m",  "Hair Outer Width"),
    "hair_w_over_h":   (1.219, 1.05, 1.32, "x",  "Hair Aspect (Width / Height)"),
    "headw_over_bodyw":(1.839, 1.65, 2.02, "x",  "Chibi Big-Head Ratio (Hair W / Torso W)"),
    "body_h":             (0.728, 0.67, 0.76, "m",  "Body Height (Ground to Torso/Neck-Plug Top)"),
    "net_neck_clearance": (0.053, 0.030, 0.075, "m", "Visible Net Neck Clearance (Chin Y - Outer Shoulder Top)"),
    "leg_h":              (0.362, 0.32, 0.40, "m",  "Leg + Boot Height"),
    "boot_w":             (0.165, 0.14, 0.19, "m",  "Single Boot Width"),
}


def load_obj_verts(path):
    vs = []
    with open(path, "r", encoding="utf-8", errors="ignore") as f:
        for line in f:
            if line.startswith("v "):
                vs.append([float(x) for x in line.split()[1:4]])
    return np.array(vs, dtype=np.float32) if vs else np.zeros((0, 3), dtype=np.float32)


def audit_character(char_dir, shoeless=False):
    mpath = os.path.join(char_dir, "rig_manifest.json")
    if not os.path.exists(mpath):
        return None
    m = json.load(open(mpath, "r", encoding="utf-8"))
    pivs = m["pivots_obj_rh"]
    parts = {}
    for p in ["Head", "Hair", "HeadAcc", "FacePlate", "Torso", "ArmL", "ArmR", "LegL", "LegR", "Tail"]:
        fp = os.path.join(char_dir, f"Part_{p}.obj")
        if os.path.exists(fp):
            v = load_obj_verts(fp)
            if len(v) > 0:
                piv = np.array(pivs.get(p, pivs.get("Torso", [0, 0, 0])), dtype=np.float32)
                parts[p] = v + piv

    if "Head" not in parts or "Hair" not in parts or "Torso" not in parts:
        return None

    head = parts["Head"]
    hair = parts["Hair"]
    torso = parts["Torso"]
    legs = [parts[k] for k in ("LegL", "LegR") if k in parts]
    leg_all = np.vstack(legs) if legs else torso
    body_all = np.vstack([torso, leg_all])
    head_hair = np.vstack([head, hair])

    h_sz = head.max(axis=0) - head.min(axis=0)
    hr_sz = head_hair.max(axis=0) - head_hair.min(axis=0)
    t_sz = torso.max(axis=0) - torso.min(axis=0)
    l_h = float(np.mean([lg[:, 1].max() - lg[:, 1].min() for lg in legs])) if legs else 0.0
    b_w = float(np.mean([lg[:, 0].max() - lg[:, 0].min() for lg in legs])) if legs else 0.0
    # Outer shoulder / collar top excludes the slim central neck plug (radius <= 0.068m or |x| <= 0.055m)
    r_xz = np.sqrt(torso[:, 0] ** 2 + torso[:, 2] ** 2)
    sh_mask = (r_xz > 0.068) & (np.abs(torso[:, 0]) > 0.055)
    outer_sh_top = float(torso[sh_mask, 1].max()) if np.any(sh_mask) else float(torso[:, 1].max())
    chin_y = float(head[:, 1].min())

    metrics = {
        "hair_top_y":         float(hair[:, 1].max()),
        "chin_y":             chin_y,
        "head_w":             float(h_sz[0]),
        "head_h":             float(h_sz[1]),
        "head_d":             float(h_sz[2]),
        "head_d_over_w":      float(h_sz[2] / max(1e-5, h_sz[0])),
        "hair_w":             float(hr_sz[0]),
        "hair_w_over_h":      float(hr_sz[0] / max(1e-5, hr_sz[1])),
        "headw_over_bodyw":   float(hr_sz[0] / max(1e-5, t_sz[0])),
        "body_h":             float(body_all[:, 1].max() - body_all[:, 1].min()),
        "net_neck_clearance": chin_y - outer_sh_top,
        "leg_h":              l_h,
        "boot_w":             b_w,
    }

    name = os.path.basename(char_dir)
    print(f"\n================ PROPORTION AUDIT: {name} ================")
    fails = 0
    for key, (target, lo, hi, unit, desc) in CANONICAL.items():
        if key == "boot_w" and shoeless:
            target, lo, hi, desc = 0.108, 0.095, 0.145, "Single Shoeless Sock Column Width (--shoeless)"
        val = metrics[key]
        ok = lo <= val <= hi
        status = "PASS" if ok else "FAIL"
        if not ok:
            fails += 1
        delta = val - target
        print(f"  [{status}] {key:18s}: {val:6.3f}{unit}  (target {target:.3f}, band [{lo:.2f}..{hi:.2f}], delta {delta:+.3f})  -- {desc}")

    # Compute exact residual correction recommendations to align with Komatsu Canonical Box
    rec_body_y = CANONICAL["body_h"][0] / max(1e-5, metrics["body_h"])
    rec_head_x = CANONICAL["hair_w"][0] / max(1e-5, metrics["hair_w"])
    rec_head_y = CANONICAL["head_h"][0] / max(1e-5, metrics["head_h"])
    rec_head_z = CANONICAL["head_d"][0] / max(1e-5, metrics["head_d"])
    print(f"  VERDICT: {'ALL PASS (Canonical Aligned!)' if fails == 0 else f'{fails} METRIC(S) OUT OF BAND'}")
    if fails > 0:
        print(f"  SUGGESTED RESIDUAL ALIGNMENT (if hot-calibrating existing mesh):")
        print(f"    body/legs Y scale ~ {rec_body_y:.2f}x | hair/head X scale ~ {rec_head_x:.2f}x | head skull Y ~ {rec_head_y:.2f}x | head depth Z ~ {rec_head_z:.2f}x")
    return fails


def main():
    parser = argparse.ArgumentParser(description="Audit character proportions against Komatsu Midori Canonical Box.")
    parser.add_argument("characters", nargs="*", help="Character folder names under Characters/ (default: audit all)")
    parser.add_argument("--root", default=r"UnityProject/Assets/_Project/Art/Models/Characters")
    parser.add_argument("--shoeless", action="store_true", help="Use shoeless tall sock-column width band [0.095..0.145m] instead of chunky boot band")
    args = parser.parse_args()

    targets = args.characters if args.characters else sorted(os.listdir(args.root))
    total_fails = 0
    for c in targets:
        if c.startswith("_"):
            continue
        cdir = os.path.join(args.root, c)
        if os.path.isdir(cdir) and os.path.exists(os.path.join(cdir, "rig_manifest.json")):
            res = audit_character(cdir, shoeless=args.shoeless)
            if res is not None:
                total_fails += res
    sys.exit(0 if total_fails == 0 else 1)


if __name__ == "__main__":
    main()
