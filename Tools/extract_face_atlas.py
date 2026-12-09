#!/usr/bin/env python3
"""
Reusable 4x2 Expression Sheet -> Transparent RGBA Pixel FacePlate Atlas Extractor for Chu2uDungeon.
Takes ANY flat-skin-background 4x2 chibi expression sheet PNG (e.g. AI-generated or hand-drawn),
chroma-keys out the uniform skin backdrop cleanly (preserving soft rosy cheek blush alpha!),
and exports a crisp 256x128 (64x64 per expression) RGBA atlas ready for Chu2u/PixelFacePlate.shader!
"""

import argparse
import os
import numpy as np
from PIL import Image


def extract_face_atlas(src_path, out_path, cell_size=64, bg_tol=26.0, soft_tol=52.0):
    img = Image.open(src_path).convert("RGBA")
    w, h = img.size
    cw, ch = w / 4.0, h / 2.0

    # Sample border pixels across cells to estimate exact skin background RGB automatically
    arr_full = np.array(img, dtype=np.float32)
    border_samples = np.concatenate([
        arr_full[2, :, :3], arr_full[-3, :, :3],
        arr_full[:, 2, :3], arr_full[:, -3, :3],
    ], axis=0)
    bg_rgb = np.median(border_samples, axis=0)

    out = Image.new("RGBA", (cell_size * 4, cell_size * 2), (0, 0, 0, 0))
    for idx in range(8):
        cx, cy = idx % 4, idx // 4
        x0, y0 = int(round(cx * cw)), int(round(cy * ch))
        x1, y1 = int(round((cx + 1) * cw)), int(round((cy + 1) * ch))
        crop = img.crop((x0, y0, x1, y1)).resize((cell_size, cell_size), Image.LANCZOS)
        ca = np.array(crop, dtype=np.float32)
        dist = np.linalg.norm(ca[:, :, :3] - bg_rgb[None, None, :], axis=2)

        # Preserve translucent blush smoothly while making pure skin 100% transparent and ink 100% opaque
        alpha = np.clip((dist - bg_tol) / max(1.0, soft_tol - bg_tol), 0.0, 1.0) * 255.0
        alpha = np.where(alpha < 28, 0, np.where(alpha > 215, 255, alpha))
        # Clear 1px outer border to guarantee zero atlas seam bleed
        alpha[0, :] = alpha[-1, :] = alpha[:, 0] = alpha[:, -1] = 0
        ca[:, :, 3] = alpha
        out.paste(Image.fromarray(ca.astype(np.uint8)), (cx * cell_size, cy * cell_size))

    os.makedirs(os.path.dirname(os.path.abspath(out_path)), exist_ok=True)
    out.save(out_path, "PNG", optimize=True)
    print(f"EXTRACTED_ATLAS_OK -> {out_path} ({os.path.getsize(out_path)} bytes, bg_rgb={bg_rgb.round(1).tolist()})")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--src", required=True)
    parser.add_argument("--out", required=True)
    parser.add_argument("--cell-size", type=int, default=64)
    args = parser.parse_args()
    extract_face_atlas(args.src, args.out, args.cell_size)
