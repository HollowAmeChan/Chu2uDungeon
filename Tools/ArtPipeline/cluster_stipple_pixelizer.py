"""
V2 zero-Bayer cluster-stipple pixelizer for Chu2uDungeon.

Protects structure lines and their shoulders, grades fine hue ramps, and paints
connected dabs in adjacent palette colors. Optional wrapping includes the
noise field, structural halo, stamps, and despeckling.

Usage (CLI):
    python Tools/ArtPipeline/cluster_stipple_pixelizer.py input.png output.png --size 64 --seed 42
"""

from __future__ import annotations

import argparse
import math
import os
import random
from typing import List, Optional, Sequence, Tuple

from PIL import Image

RGB = Tuple[int, int, int]
NEIGHBORS = ((1, 0), (-1, 0), (0, 1), (0, -1))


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


def build_rich_hue_ramp(stops_hex: Sequence[str], subdivisions: int = 2) -> List[RGB]:
    """Subdivide each hand-picked hue interval, retaining its endpoints once."""
    if subdivisions < 1 or not stops_hex:
        raise ValueError("Provide at least one ramp stop and one subdivision.")
    stops = [hex_rgb(stop) for stop in stops_hex]
    ramp = [
        lerp_rgb(start, end, step / subdivisions)
        for start, end in zip(stops, stops[1:])
        for step in range(subdivisions)
    ]
    return list(dict.fromkeys([*ramp, stops[-1]]))


CLUSTER_STAMPS_ISOTROPIC: Tuple[Tuple[Tuple[int, int], ...], ...] = (
    ((0, 0), (1, 0)),                     # 2x1 horizontal dab
    ((0, 0), (0, 1)),                     # 1x2 vertical dab
    ((0, 0), (1, 0), (0, 1)),             # 3px L-triad (TL)
    ((0, 0), (1, 0), (1, 1)),             # 3px L-triad (TR)
    ((0, 0), (0, 1), (1, 1)),             # 3px L-triad (BL)
    ((0, 0), (-1, 1), (0, 1)),            # 3px L-triad (BR)
    ((0, 0), (1, 0), (0, 1), (1, 1)),     # 2x2 solid paint block
    ((0, 0), (1, 0), (2, 0), (1, 1)),     # 4px organic T-dab
)
CLUSTER_WEIGHTS_ISOTROPIC = (7, 7, 3, 3, 3, 3, 1, 1)

CLUSTER_STAMPS_HORIZONTAL: Tuple[Tuple[Tuple[int, int], ...], ...] = (
    ((0, 0), (1, 0)),                     # 2x1 horizontal grain
    ((0, 0), (1, 0), (2, 0)),             # 3x1 horizontal brush streak
    ((0, 0), (1, 0), (0, 1)),             # 3px stepped wood/strata dab
    ((0, 0), (0, 1)),                     # short vertical grain
    ((0, 0), (1, 0), (1, 1)),             # 3px stepped dab
    ((0, 0), (1, 0), (0, 1), (1, 1)),     # 2x2 block
)
CLUSTER_WEIGHTS_HORIZONTAL = (12, 4, 4, 2, 4, 1)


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
    structure_halo: int = 1,
) -> List[List[bool]]:
    """Detect Scharr edges, merge authored protection, and dilate both masks."""
    if structure_halo < 0:
        raise ValueError("Structure halo must be non-negative.")
    w, h = img_rgb.size
    px = img_rgb.load()
    lum = [[luma(px[x, y][:3]) for x in range(w)] for y in range(h)]
    mask = [[False] * w for _ in range(h)]
    alpha = img_rgb.getchannel("A").load() if "A" in img_rgb.getbands() else None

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
            if alpha is not None:
                if alpha[x, y] == 0:
                    continue
                if any(
                    alpha[(x + dx) % w, (y + dy) % h] == 0
                    for dx, dy in NEIGHBORS
                    if tileable or (0 <= x + dx < w and 0 <= y + dy < h)
                ):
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
    if structure_halo == 0:
        return mask

    dilated = [row[:] for row in mask]
    for y, row in enumerate(mask):
        for x, is_structure in enumerate(row):
            if not is_structure:
                continue
            for ny in range(y - structure_halo, y + structure_halo + 1):
                for nx in range(x - structure_halo, x + structure_halo + 1):
                    if tileable or (0 <= nx < w and 0 <= ny < h):
                        dilated[ny % h][nx % w] = True
    return dilated


def _edge_preserving_cel_grade(
    img_rgb: Image.Image,
    structure_mask: List[List[bool]],
    cel_contrast: float = 1.22,
    shadow_cool_shift: float = 0.14,
    highlight_warm_shift: float = 0.12,
    tileable: bool = True,
) -> List[List[RGB]]:
    """Soften texture interiors with a bilateral filter before hue grading."""
    w, h = img_rgb.size
    px = img_rgb.load()
    src = [[px[x, y][:3] for x in range(w)] for y in range(h)]
    out: List[List[RGB]] = [[(0, 0, 0)] * w for _ in range(h)]
    curve_scale = 0.5 / math.tanh(0.725 * cel_contrast) if cel_contrast else 0.0

    # Step 1: Bilateral edge-preserving smoothing (keeps structural boundaries sharp!)
    for y in range(h):
        for x in range(w):
            c0 = src[y][x]
            base = c0
            if not structure_mask[y][x]:
                sr = sg = sb = sw = 0.0
                for dy in (-1, 0, 1):
                    for dx in (-1, 0, 1):
                        nx = (x + dx) % w if tileable else max(0, min(w - 1, x + dx))
                        ny = (y + dy) % h if tileable else max(0, min(h - 1, y + dy))
                        if structure_mask[ny][nx]:
                            continue
                        cn = src[ny][nx]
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

            # Step 2: Cel S-curve contrast + warm-lit / cool-shadow artistic hue shift
            y_lum = luma(base)
            # Push tones away from muddy middle 0.5 toward clean lit/shadow cel bands
            centered = (y_lum - 0.5) * cel_contrast
            pushed = 0.5 + curve_scale * math.tanh(centered * 1.45) if cel_contrast else y_lum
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
    cel_contrast: float = 1.22,
    cel_lock: float = 0.24,
    stipple_strength: float = 0.54,
    pigment_fleck_ratio: float = 0.032,
    directional_horizontal: bool = False,
    tileable: bool = True,
    despeckle_orphans: bool = True,
    seed: int = 101,
    structure_halo: int = 1,
) -> Image.Image:
    """Quantize to the given palette and paint soft clusters while preserving alpha."""
    if not palette:
        raise ValueError("Palette must contain at least one RGB color.")
    pal = list(dict.fromkeys(palette))
    pal_luma = [luma(c) for c in pal]
    adjacent = [
        [abs(pl - sl) <= 0.14 and perceptual_dist_sq(p, s) <= 18000
         for s, sl in zip(pal, pal_luma)]
        for p, pl in zip(pal, pal_luma)
    ]

    rgba = src_img.convert("RGBA")
    alpha_small = rgba.getchannel("A")
    if target_size is not None and rgba.size != target_size:
        # Pillow filters RGBA in premultiplied space, avoiding hidden RGB at edges.
        rgba = rgba.resize(target_size, Image.Resampling.LANCZOS)
        alpha_small = alpha_small.resize(target_size, Image.Resampling.NEAREST)
        rgba.putalpha(alpha_small)
    w, h = rgba.size
    a_px = alpha_small.load()

    struct = extract_structure_mask(
        rgba,
        edge_threshold=edge_threshold,
        tileable=tileable,
        external_mask=structure_mask,
        structure_halo=structure_halo,
    )

    graded = _edge_preserving_cel_grade(
        rgba,
        structure_mask=struct,
        cel_contrast=cel_contrast,
        tileable=tileable,
    )

    primary_idx = [[0] * w for _ in range(h)]
    secondary_idx = [[0] * w for _ in range(h)]
    blend_t = [[0.0] * w for _ in range(h)]

    for y in range(h):
        for x in range(w):
            if a_px[x, y] == 0:
                continue
            c = graded[y][x]
            distances = [perceptual_dist_sq(c, pc) for pc in pal]
            best_i = min(range(len(pal)), key=distances.__getitem__)
            primary_idx[y][x] = best_i
            sec_i = min(
                (i for i, allowed in enumerate(adjacent[best_i]) if allowed and i != best_i),
                key=distances.__getitem__,
                default=best_i,
            )
            secondary_idx[y][x] = sec_i
            if sec_i != best_i and distances[best_i] > 0.0:
                d1 = math.sqrt(distances[best_i])
                d2 = math.sqrt(distances[sec_i])
                blend_t[y][x] = d1 / (d1 + d2)

    final_idx = [row[:] for row in primary_idx]
    rng = random.Random(seed)
    if directional_horizontal:
        stamps, weights = CLUSTER_STAMPS_HORIZONTAL, CLUSTER_WEIGHTS_HORIZONTAL
    else:
        stamps, weights = CLUSTER_STAMPS_ISOTROPIC, CLUSTER_WEIGHTS_ISOTROPIC
    macro_field = _tileable_value_noise(w, h, max(4, w // 8), max(4, h // 8), seed + 31)
    micro_field = _tileable_value_noise(w, h, max(8, w // 3), max(8, h // 3), seed + 73)

    # Sample all pixel positions with equal probability, without anchor phases.
    anchors = [(x, y) for y in range(h) for x in range(w)]
    rng.shuffle(anchors)
    claimed = [[False] * w for _ in range(h)]

    for ax, ay in anchors[:(len(anchors) + 3) // 4]:
        alpha = a_px[ax, ay]
        if alpha == 0 or struct[ay][ax] or claimed[ay][ax]:
            continue
        t_here = blend_t[ay][ax]
        primary, chosen = primary_idx[ay][ax], secondary_idx[ay][ax]
        if primary == chosen:
            continue
        if t_here >= cel_lock:
            remapped = min(1.0, (t_here - cel_lock) / max(0.05, 0.50 - cel_lock))
            organic_thresh = 0.55 * macro_field[ay][ax] + 0.45 * micro_field[ay][ax]
            if remapped * stipple_strength <= organic_thresh * 0.88:
                continue
        elif t_here < cel_lock * 0.48 or rng.random() >= pigment_fleck_ratio:
            continue

        stamp = rng.choices(stamps, weights=weights, k=1)[0]
        cluster_cells: List[Tuple[int, int]] = []
        for dx, dy in stamp:
            nx, ny = ax + dx, ay + dy
            if tileable:
                nx, ny = nx % w, ny % h
            elif not (0 <= nx < w and 0 <= ny < h):
                break
            if (
                (nx, ny) in cluster_cells
                or a_px[nx, ny] == 0
                or abs(a_px[nx, ny] - alpha) > 32
                or struct[ny][nx]
                or claimed[ny][nx]
                or not adjacent[primary_idx[ny][nx]][chosen]
                or chosen not in (primary_idx[ny][nx], secondary_idx[ny][nx])
            ):
                break
            cluster_cells.append((nx, ny))
        else:
            # Place the intact stamp and reserve its support from later edits.
            for cx, cy in cluster_cells:
                final_idx[cy][cx] = chosen
                claimed[cy][cx] = True

    if despeckle_orphans:
        for y in range(h):
            for x in range(w):
                if a_px[x, y] == 0 or struct[y][x] or claimed[y][x]:
                    continue
                cur = final_idx[y][x]
                nearby = []
                for dx, dy in NEIGHBORS:
                    nx, ny = x + dx, y + dy
                    if tileable:
                        nx, ny = nx % w, ny % h
                    elif not (0 <= nx < w and 0 <= ny < h):
                        continue
                    if (nx, ny) != (x, y) and a_px[nx, ny] > 0:
                        nearby.append(final_idx[ny][nx])
                if cur not in nearby:
                    allowed = [nb for nb in nearby if adjacent[cur][nb]]
                    if allowed:
                        # An in-place edit gives both pixels a stable same-color neighbor.
                        final_idx[y][x] = max(allowed, key=allowed.count)

    out_img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    opx = out_img.load()
    for y in range(h):
        for x in range(w):
            al = a_px[x, y]
            if al:
                r, g, b = pal[final_idx[y][x]]
                opx[x, y] = (r, g, b, al)
    return out_img


def extract_adaptive_hue_palette(img: Image.Image, n_colors: int = 16) -> List[RGB]:
    """Fallback palette extractor when no manual biome palette is supplied."""
    if not 1 <= n_colors <= 256:
        raise ValueError("Adaptive palette must have 1 to 256 colors.")
    rgba = img.convert("RGBA")
    alpha = rgba.getchannel("A")
    low, high = alpha.getextrema()
    if high == 0:
        return [(0, 0, 0)]
    samples = rgba.convert("RGB")
    if low == 0:
        rgb = samples.tobytes()
        visible = bytearray()
        for i, opacity in enumerate(alpha.getdata()):
            if opacity:
                visible.extend(rgb[3 * i:3 * i + 3])
        samples = Image.frombytes("RGB", (len(visible) // 3, 1), bytes(visible))
    quantized = samples.quantize(colors=n_colors, method=Image.Quantize.MEDIANCUT)
    raw = quantized.getpalette()
    return [tuple(raw[3 * i:3 * i + 3]) for _, i in sorted(quantized.getcolors())]


def main() -> None:
    parser = argparse.ArgumentParser(description="V2 Zero-Bayer Cluster-Stipple Pixelizer")
    parser.add_argument("input", help="Path to high-res painterly input PNG/JPG")
    parser.add_argument("output", help="Path to crisp pixel-art output PNG")
    parser.add_argument("--size", type=int, default=64, help="Target square pixel size (default: 64)")
    parser.add_argument("--mask", type=str, default=None, help="Optional structural edge mask PNG (white=locked)")
    parser.add_argument("--colors", type=int, default=16, help="Adaptive palette count if no palette provided")
    parser.add_argument("--structure-halo", type=int, default=1, help="Protection pixels outside structure edges")
    parser.add_argument("--cel-contrast", type=float, default=1.22, help="Cel contrast boost")
    parser.add_argument("--cel-lock", type=float, default=0.24, help="Flat cel zone lock threshold [0..0.45]")
    parser.add_argument("--stipple", type=float, default=0.54, help="Pointillist cluster diffusion strength")
    parser.add_argument("--fleck", type=float, default=0.032, help="Sparse organic pigment fleck density")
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
        structure_halo=args.structure_halo,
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
