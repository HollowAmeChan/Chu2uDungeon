"""
Zero-Bayer Structure-Preserving Cluster-Stipple Pixelizer
=========================================================
Chu2uDungeon Solo-Dev Consistent Pixel-Art Texture Pipeline

Art Direction Rules Enforced:
  1. ZERO ordered Bayer 4x4 / checkerboard dithering.
  2. Strict structure preservation: architectural seams, trims, frames, bevels,
     and prop silhouettes are extracted/masked and kept crisp (never diffused).
  3. Stronger cel two-tone / three-tone clustering ("二分多一点") via edge-preserving
     tonal flattening + contrast S-curve before color assignment.
  4. Richer hue-shifted light & shadow ("色彩明暗丰富一点"): warm luminous highlights,
     vivid midtones, cool deep shadows (never muddy gray-black).
  5. Organic small pixel-block pointillist cluster diffusion ("小块像素块点彩扩散")
     strictly inside texture interiors using tileable 2x1 / 1x2 / 2x2 / 3px L-dabs,
     plus controlled pigment flecks and 1px orphan despeckling.

Usage (CLI):
    python Tools/ArtPipeline/cluster_stipple_pixelizer.py input.png output.png --size 64 --seed 42
"""

from __future__ import annotations

import argparse
import math
import os
import random
from typing import Iterable, List, Optional, Sequence, Tuple

from PIL import Image

RGB = Tuple[int, int, int]
RGBA = Tuple[int, int, int, int]


def hex_rgb(hex_str: str) -> RGB:
    h = hex_str.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16))


def clamp_byte(v: float) -> int:
    return 0 if v < 0.0 else (255 if v > 255.0 else int(round(v)))


def lerp_rgb(a: RGB, b: RGB, t: float) -> RGB:
    t = 0.0 if t < 0.0 else (1.0 if t > 1.0 else t)
    return (
        clamp_byte(a[0] + (b[0] - a[0]) * t),
        clamp_byte(a[1] + (b[1] - a[1]) * t),
        clamp_byte(a[2] + (b[2] - a[2]) * t),
    )


def luma(c: RGB) -> float:
    return (0.299 * c[0] + 0.587 * c[1] + 0.114 * c[2]) / 255.0


def perceptual_dist_sq(a: RGB, b: RGB) -> float:
    """Redmean-weighted perceptual RGB + chroma/hue penalty (prevents cross-hue bleed between stone & moss)."""
    rm = 0.5 * (a[0] + b[0])
    dr = a[0] - b[0]
    dg = a[1] - b[1]
    db = a[2] - b[2]
    wr = 2.0 + rm / 256.0
    wg = 4.0
    wb = 2.0 + (255.0 - rm) / 256.0
    base = wr * dr * dr + wg * dg * dg + wb * db * db
    # Extra opponent-chroma term (R-G, G-B) so neutral stone never grabs saturated green/yellow moss stops
    d_rg = (a[0] - a[1]) - (b[0] - b[1])
    d_gb = (a[1] - a[2]) - (b[1] - b[2])
    return base + 0.85 * (d_rg * d_rg + d_gb * d_gb)


def build_hue_shifted_ramp(
    shadow_hex: str,
    mid_hex: str,
    highlight_hex: str,
    deep_shadow_hex: Optional[str] = None,
    rim_hex: Optional[str] = None,
) -> List[RGB]:
    """Builds a rich 5-stop artistic hue-shifted material ramp."""
    sh = hex_rgb(shadow_hex)
    md = hex_rgb(mid_hex)
    hi = hex_rgb(highlight_hex)
    deep = hex_rgb(deep_shadow_hex) if deep_shadow_hex else lerp_rgb(sh, (18, 16, 36), 0.42)
    rim = hex_rgb(rim_hex) if rim_hex else lerp_rgb(hi, (255, 248, 224), 0.34)
    return [deep, sh, md, hi, rim]


# Curated organic pixel-art paint cluster stamps (NO 1x1 checkerboard, NO Bayer grid!)
CLUSTER_STAMPS_ISOTROPIC: Tuple[Tuple[Tuple[int, int], ...], ...] = (
    ((0, 0), (1, 0)),                     # 2x1 horizontal dab
    ((0, 0), (0, 1)),                     # 1x2 vertical dab
    ((0, 0), (1, 0), (0, 1)),             # 3px L-triad (TL)
    ((0, 0), (1, 0), (1, 1)),             # 3px L-triad (TR)
    ((0, 0), (0, 1), (1, 1)),             # 3px L-triad (BL)
    ((1, 0), (0, 1), (1, 1)),             # 3px L-triad (BR)
    ((0, 0), (1, 0), (0, 1), (1, 1)),     # 2x2 solid paint block
    ((0, 0), (1, 0), (2, 0), (1, 1)),     # 4px organic T-dab
)

CLUSTER_STAMPS_HORIZONTAL: Tuple[Tuple[Tuple[int, int], ...], ...] = (
    ((0, 0), (1, 0)),                     # 2x1 horizontal grain
    ((0, 0), (1, 0), (2, 0)),             # 3x1 horizontal brush streak
    ((0, 0), (1, 0), (0, 1)),             # 3px stepped wood/strata dab
    ((0, 0), (1, 0), (1, 1), (2, 1)),     # 4px staggered strata dab
    ((0, 0), (1, 0), (0, 1), (1, 1)),     # 2x2 block
)


def _tileable_value_noise(w: int, h: int, freq_x: int, freq_y: int, seed: int) -> List[List[float]]:
    rng = random.Random(seed)
    fx = max(1, freq_x)
    fy = max(1, freq_y)
    grid = [[rng.random() for _ in range(fx)] for _ in range(fy)]
    out = [[0.0] * w for _ in range(h)]
    for y in range(h):
        gy = (y / float(h)) * fy
        y0 = int(math.floor(gy)) % fy
        y1 = (y0 + 1) % fy
        ty = gy - math.floor(gy)
        sy = ty * ty * (3.0 - 2.0 * ty)
        for x in range(w):
            gx = (x / float(w)) * fx
            x0 = int(math.floor(gx)) % fx
            x1 = (x0 + 1) % fx
            tx = gx - math.floor(gx)
            sx = tx * tx * (3.0 - 2.0 * tx)
            v00 = grid[y0][x0]
            v10 = grid[y0][x1]
            v01 = grid[y1][x0]
            v11 = grid[y1][x1]
            top = v00 + (v10 - v00) * sx
            bot = v01 + (v11 - v01) * sx
            out[y][x] = top + (bot - top) * sy
    return out


def extract_structure_mask(
    img_rgb: Image.Image,
    edge_threshold: float = 0.16,
    tileable: bool = True,
    external_mask: Optional[Image.Image] = None,
) -> List[List[bool]]:
    """
    Detects crisp architectural/silhouette edges (seams, mullions, trims, outlines)
    using Scharr perceptual gradient so structural lines stay razor-sharp and are
    NEVER eroded by pointillist texture diffusion.
    """
    w, h = img_rgb.size
    px = img_rgb.load()
    lum = [[luma(px[x, y][:3]) for x in range(w)] for y in range(h)]
    mask = [[False] * w for _ in range(h)]

    ext_px = None
    if external_mask is not None:
        ext_gray = external_mask.convert("L").resize((w, h), Image.Resampling.NEAREST)
        ext_px = ext_gray.load()

    def sample_l(ix: int, iy: int) -> float:
        if tileable:
            return lum[iy % h][ix % w]
        ix = 0 if ix < 0 else (w - 1 if ix >= w else ix)
        iy = 0 if iy < 0 else (h - 1 if iy >= h else iy)
        return lum[iy][ix]

    for y in range(h):
        for x in range(w):
            if ext_px is not None and ext_px[x, y] >= 128:
                mask[y][x] = True
                continue
            gx = (
                -3.0 * sample_l(x - 1, y - 1) + 3.0 * sample_l(x + 1, y - 1)
                - 10.0 * sample_l(x - 1, y) + 10.0 * sample_l(x + 1, y)
                - 3.0 * sample_l(x - 1, y + 1) + 3.0 * sample_l(x + 1, y + 1)
            ) / 16.0
            gy = (
                -3.0 * sample_l(x - 1, y - 1) - 10.0 * sample_l(x, y - 1) - 3.0 * sample_l(x + 1, y - 1)
                + 3.0 * sample_l(x - 1, y + 1) + 10.0 * sample_l(x, y + 1) + 3.0 * sample_l(x + 1, y + 1)
            ) / 16.0
            mag = math.hypot(gx, gy)
            if mag >= edge_threshold:
                mask[y][x] = True
    return mask


def _edge_preserving_cel_grade(
    img_rgb: Image.Image,
    structure_mask: List[List[bool]],
    cel_contrast: float = 1.38,
    shadow_cool_shift: float = 0.14,
    highlight_warm_shift: float = 0.12,
    tileable: bool = True,
) -> List[List[RGB]]:
    """
    1) Flattens soft muddy micro-gradients inside non-structural regions via a 3x3
       edge-preserving bilateral filter so cel two-tone planes read boldly.
    2) Applies cel contrast S-curve ("二分多一点") + artistic hue-shifted grading
       (warm luminous highlights + cool deep shadows, "色彩明暗丰富一点").
    """
    w, h = img_rgb.size
    px = img_rgb.load()
    src = [[px[x, y][:3] for x in range(w)] for y in range(h)]
    out: List[List[RGB]] = [[(0, 0, 0)] * w for _ in range(h)]

    def at(ix: int, iy: int) -> RGB:
        if tileable:
            return src[iy % h][ix % w]
        ix = 0 if ix < 0 else (w - 1 if ix >= w else ix)
        iy = 0 if iy < 0 else (h - 1 if iy >= h else iy)
        return src[iy][ix]

    # Step 1: Bilateral edge-preserving smoothing (keeps structural boundaries sharp!)
    for y in range(h):
        for x in range(w):
            c0 = src[y][x]
            if structure_mask[y][x]:
                base = c0
            else:
                sr = sg = sb = sw = 0.0
                for dy in (-1, 0, 1):
                    for dx in (-1, 0, 1):
                        nx = (x + dx) % w if tileable else max(0, min(w - 1, x + dx))
                        ny = (y + dy) % h if tileable else max(0, min(h - 1, y + dy))
                        if structure_mask[ny][nx]:
                            continue
                        cn = at(x + dx, y + dy)
                        dc = (
                            abs(cn[0] - c0[0]) + abs(cn[1] - c0[1]) + abs(cn[2] - c0[2])
                        ) / 765.0
                        wt = math.exp(-((dc / 0.11) ** 2)) * (1.5 if (dx == 0 and dy == 0) else 1.0)
                        sr += cn[0] * wt
                        sg += cn[1] * wt
                        sb += cn[2] * wt
                        sw += wt
                if sw > 0.0:
                    base = (clamp_byte(sr / sw), clamp_byte(sg / sw), clamp_byte(sb / sw))
                else:
                    base = c0

            # Step 2: Cel S-curve contrast + warm-lit / cool-shadow artistic hue shift
            y_lum = luma(base)
            # Push tones away from muddy middle 0.5 toward clean lit/shadow cel bands
            centered = (y_lum - 0.5) * cel_contrast
            pushed = 0.5 + 0.5 * math.tanh(centered * 1.45) / math.tanh(0.725 * cel_contrast)
            gain = (pushed + 0.04) / (y_lum + 0.04)
            r = base[0] * gain
            g = base[1] * gain
            b = base[2] * gain

            # Hue-shift richness: cool indigo/plum depth in shadows, warm sunlit lift in highlights
            if pushed < 0.48:
                st = (0.48 - pushed) / 0.48
                r *= 1.0 - shadow_cool_shift * 0.45 * st
                g *= 1.0 - shadow_cool_shift * 0.28 * st
                b += 26.0 * shadow_cool_shift * st
            elif pushed > 0.55:
                ht = (pushed - 0.55) / 0.45
                r += 24.0 * highlight_warm_shift * ht
                g += 18.0 * highlight_warm_shift * ht
                b *= 1.0 - highlight_warm_shift * 0.25 * ht

            out[y][x] = (clamp_byte(r), clamp_byte(g), clamp_byte(b))
    return out


def cluster_stipple_pixelize(
    src_img: Image.Image,
    palette: Sequence[RGB],
    target_size: Optional[Tuple[int, int]] = None,
    structure_mask: Optional[Image.Image] = None,
    edge_threshold: float = 0.15,
    cel_contrast: float = 1.42,
    cel_lock: float = 0.22,
    stipple_strength: float = 0.85,
    pigment_fleck_ratio: float = 0.06,
    directional_horizontal: bool = False,
    tileable: bool = True,
    despeckle_orphans: bool = True,
    seed: int = 101,
) -> Image.Image:
    """
    Converts a high-res painterly texture into a crisp, zero-Bayer pixel-art texture:
      - Keeps structural silhouettes/seams sharp (zero diffusion across edges)
      - Amplifies cel two-tone separation & warm/cool hue-shifted color richness
      - Diffuses interior texture transitions using organic small pixel-block clusters
        (2x1, 1x2, 2x2, 3px L-dabs) painted like pointillism.
    """
    if not palette:
        raise ValueError("Palette must contain at least one RGB color.")
    pal = list(palette)
    pal_luma = [luma(c) for c in pal]

    rgba = src_img.convert("RGBA")
    if target_size is not None and rgba.size != target_size:
        w, h = target_size
        # Downsample color with LANCZOS for clean tone; alpha preserved crisp
        rgb_small = rgba.convert("RGB").resize((w, h), Image.Resampling.LANCZOS)
        alpha_small = rgba.getchannel("A").resize((w, h), Image.Resampling.NEAREST)
    else:
        w, h = rgba.size
        rgb_small = rgba.convert("RGB")
        alpha_small = rgba.getchannel("A")

    a_px = alpha_small.load()

    # 1. Extract crisp structural edge mask (locked from stipple diffusion)
    struct = extract_structure_mask(
        rgb_small,
        edge_threshold=edge_threshold,
        tileable=tileable,
        external_mask=structure_mask,
    )

    # 2. Edge-preserving cel flattening + hue-shifted warm/cool light-shadow grading
    graded = _edge_preserving_cel_grade(
        rgb_small,
        structure_mask=struct,
        cel_contrast=cel_contrast,
        tileable=tileable,
    )

    # 3. For every pixel find closest (c1) & second-closest (c2) palette index + blend factor t in [0..0.5]
    primary_idx = [[0] * w for _ in range(h)]
    secondary_idx = [[0] * w for _ in range(h)]
    blend_t = [[0.0] * w for _ in range(h)]

    for y in range(h):
        for x in range(w):
            if a_px[x, y] < 128:
                continue
            c = graded[y][x]
            best_i = 0
            best_d = 1e18
            sec_i = 0
            sec_d = 1e18
            for idx, pc in enumerate(pal):
                d = perceptual_dist_sq(c, pc)
                if d < best_d:
                    sec_d, sec_i = best_d, best_i
                    best_d, best_i = d, idx
                elif d < sec_d:
                    sec_d, sec_i = d, idx
            primary_idx[y][x] = best_i
            secondary_idx[y][x] = sec_i
            # Continuous transition ratio t in [0..0.5]: 0 = solidly primary, 0.5 = exact midpoint
            d1 = math.sqrt(best_d)
            d2 = math.sqrt(sec_d)
            denom = d1 + d2
            blend_t[y][x] = (d1 / denom) if denom > 1e-6 else 0.0

    # Start canvas with crisp two-tone primary cel blocks
    final_idx = [row[:] for row in primary_idx]

    # 4. Zero-Bayer Organic Pixel-Block Pointillist Cluster Diffusion (ONLY in non-structural texture zones!)
    rng = random.Random(seed)
    stamps = CLUSTER_STAMPS_HORIZONTAL if directional_horizontal else CLUSTER_STAMPS_ISOTROPIC
    # Smooth toroidal priority field breaks up boundaries into organic painter brushstrokes
    macro_field = _tileable_value_noise(w, h, max(4, w // 8), max(4, h // 8), seed + 31)
    micro_field = _tileable_value_noise(w, h, max(8, w // 3), max(8, h // 3), seed + 73)

    # Build deterministic shuffled visit order of 2x2-strided cluster anchor cells (gives organic masonry-like paint blocks)
    anchors: List[Tuple[int, int]] = []
    for y in range(0, h, 2):
        for x in range(0, w, 2):
            jx = (x + (1 if ((y // 2) % 2 == 1) else 0)) % w if tileable else min(w - 1, x + ((y // 2) % 2))
            jy = y
            anchors.append((jx, jy))
    rng.shuffle(anchors)

    claimed = [[False] * w for _ in range(h)]

    for ax, ay in anchors:
        if a_px[ax, ay] < 128 or struct[ay][ax]:
            continue

        # Determine if this anchor sits in a tonal transition belt (t >= cel_lock)
        t_here = blend_t[ay][ax]
        p_here = primary_idx[ay][ax]
        s_here = secondary_idx[ay][ax]
        if p_here == s_here:
            continue

        # Evaluate organic cluster threshold (NO Bayer grid!)
        # Remap t from [cel_lock .. 0.50] -> [0 .. 1]
        in_transition = t_here >= cel_lock
        trigger_stipple = False
        chosen_color_idx = s_here

        if in_transition:
            remapped = min(1.0, (t_here - cel_lock) / max(0.05, 0.50 - cel_lock))
            organic_thresh = 0.55 * macro_field[ay][ax] + 0.45 * micro_field[ay][ax]
            # Higher stipple_strength lets more paint blocks diffuse organically across the cel border
            if remapped * stipple_strength > organic_thresh * 0.88:
                trigger_stipple = True
        elif pigment_fleck_ratio > 0.0 and t_here >= (cel_lock * 0.48):
            # Controlled painterly pointillist pigment clusters inside broad textures
            # Only flip to an adjacent-luminance palette tone (never harsh jarring jump!)
            l_diff = abs(pal_luma[p_here] - pal_luma[s_here])
            if l_diff <= 0.24 and rng.random() < pigment_fleck_ratio:
                trigger_stipple = True

        if not trigger_stipple:
            continue

        stamp = rng.choice(stamps)
        # Stamp the entire 2-4px pixel-block cluster cleanly (skipping any structural edge or transparent pixel!)
        cluster_cells: List[Tuple[int, int]] = []
        valid_cluster = True
        for dx, dy in stamp:
            nx = (ax + dx) % w if tileable else ax + dx
            ny = (ay + dy) % h if tileable else ay + dy
            if not tileable and (nx < 0 or nx >= w or ny < 0 or ny >= h):
                continue
            if a_px[ny, nx] if False else a_px[nx, ny] < 128:
                continue
            if struct[ny][nx] or claimed[ny][nx]:
                continue
            # Ensure cluster doesn't bleed across completely unrelated material islands
            if perceptual_dist_sq(graded[ny][nx], graded[ay][ax]) > 42000.0:
                valid_cluster = False
                break
            cluster_cells.append((nx, ny))

        if valid_cluster and len(cluster_cells) >= 2:
            for cx, cy in cluster_cells:
                final_idx[cy][cx] = chosen_color_idx
                claimed[cy][cx] = True

    # 5. Optional Orphan 1px Despeckle (strictly inside non-structural zones so zero stray noise remains!)
    if despeckle_orphans:
        cleaned = [row[:] for row in final_idx]
        for y in range(h):
            for x in range(w):
                if a_px[x, y] < 128 or struct[y][x]:
                    continue
                cur = final_idx[y][x]
                same_neighbors = 0
                counts = {}
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    nx = (x + dx) % w if tileable else max(0, min(w - 1, x + dx))
                    ny = (y + dy) % h if tileable else max(0, min(h - 1, y + dy))
                    if a_px[nx, ny] < 128:
                        continue
                    nb = final_idx[ny][nx]
                    if nb == cur:
                        same_neighbors += 1
                    counts[nb] = counts.get(nb, 0) + 1
                if same_neighbors == 0 and counts:
                    # Replace isolated 1px stray speck with dominant orthogonal neighbor
                    cleaned[y][x] = max(counts.items(), key=lambda kv: kv[1])[0]
        final_idx = cleaned

    # Assemble crisp RGBA pixel-art image
    out_img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    opx = out_img.load()
    for y in range(h):
        for x in range(w):
            al = a_px[x, y]
            if al < 128:
                opx[x, y] = (0, 0, 0, 0)
            else:
                r, g, b = pal[final_idx[y][x]]
                opx[x, y] = (r, g, b, 255)
    return out_img


def extract_adaptive_hue_palette(img: Image.Image, n_colors: int = 16) -> List[RGB]:
    """Fallback palette extractor when no manual biome palette is supplied."""
    q = img.convert("RGB").quantize(colors=n_colors, method=Image.Quantize.MEDIANCUT)
    raw = q.getpalette()[: n_colors * 3]
    return [(raw[i], raw[i + 1], raw[i + 2]) for i in range(0, len(raw), 3)]


def main() -> None:
    parser = argparse.ArgumentParser(description="Zero-Bayer Structure-Preserving Cluster-Stipple Pixelizer")
    parser.add_argument("input", help="Path to high-res painterly input PNG/JPG")
    parser.add_argument("output", help="Path to crisp pixel-art output PNG")
    parser.add_argument("--size", type=int, default=64, help="Target square pixel size (default: 64)")
    parser.add_argument("--mask", type=str, default=None, help="Optional structural edge mask PNG (white=locked)")
    parser.add_argument("--colors", type=int, default=16, help="Adaptive palette count if no palette provided")
    parser.add_argument("--cel-contrast", type=float, default=1.42, help="Two-tone cel contrast boost")
    parser.add_argument("--cel-lock", type=float, default=0.22, help="Flat cel zone lock threshold [0..0.45]")
    parser.add_argument("--stipple", type=float, default=0.85, help="Pointillist cluster diffusion strength")
    parser.add_argument("--fleck", type=float, default=0.06, help="Sparse organic pigment fleck density")
    parser.add_argument("--horizontal", action="store_true", help="Favor horizontal wood/strata brush blocks")
    parser.add_argument("--no-tile", action="store_true", help="Disable toroidal wrap (use for non-tiling props)")
    parser.add_argument("--seed", type=int, default=101, help="Deterministic random seed")
    args = parser.parse_args()

    src = Image.open(args.input).convert("RGBA")
    mask_img = Image.open(args.mask) if args.mask else None
    pal = extract_adaptive_hue_palette(src, n_colors=args.colors)
    res = cluster_stipple_pixelize(
        src,
        palette=pal,
        target_size=(args.size, args.size),
        structure_mask=mask_img,
        cel_contrast=args.cel_contrast,
        cel_lock=args.cel_lock,
        stipple_strength=args.stipple,
        pigment_fleck_ratio=args.fleck,
        directional_horizontal=args.horizontal,
        tileable=not args.no_tile,
        seed=args.seed,
    )
    os.makedirs(os.path.dirname(os.path.abspath(args.output)), exist_ok=True)
    res.save(args.output, "PNG")
    print(f"[ClusterStipple] Saved {res.size[0]}x{res.size[1]} crisp pixel texture -> {args.output}")


if __name__ == "__main__":
    main()
