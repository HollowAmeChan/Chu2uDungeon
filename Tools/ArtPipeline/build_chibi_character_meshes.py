"""Build the original Chu2u and Cosmic Cat chibis, atlases, and review board.

Run with Python 3.10+, NumPy and Pillow. The geometry uses metres, Y up and
+Z forward. Every surface is authored here from profiles and curves.
"""

from __future__ import annotations

import argparse
from collections import Counter, defaultdict
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path
from math import cos, pi, sin, radians

import numpy as np
from PIL import Image, ImageChops, ImageColor, ImageDraw, ImageFilter, ImageFont

from cluster_stipple_pixelizer import cluster_stipple_pixelize


ROOT = Path(__file__).resolve().parents[2]
OUTPUT = ROOT / 'UnityProject/Assets/_Project/Art/Models/Characters'
PREVIEW = (Path.home() / '.gemini/antigravity/brain'
           / 'b4967ebc-ccec-427a-81dc-cbcf1d3a6ad4/chibi_models_v2_preview.png')
SIZE = 256
TAU = 2 * pi
FACE = (5, 5, 250, 119)
HAIR = (5, 127, 250, 177)
JACKET = (5, 185, 61, 215)
SKIRT = (69, 185, 125, 215)
SLEEVE = (133, 185, 189, 215)
BOOT = (197, 185, 250, 215)
SKIN = (5, 223, 32, 250)
LOCK = (40, 223, 67, 250)
SOCK = (75, 223, 107, 250)
LIME = (115, 223, 143, 250)
GOLD = (151, 223, 179, 250)
DARK = (187, 223, 214, 250)
MINT = (222, 223, 250, 250)
CAT = (5, 5, 250, 250)

CAT_PALETTES = {
    'Green': ('#267d76', '#62ce97', '#bff4ad', '#f1ffe6', '#245f62'),
    'Blue': ('#376ea9', '#62c4ed', '#b6ebff', '#effdff', '#284e88'),
    'Purple': ('#704496', '#b283e2', '#e2b9fa', '#fcf0ff', '#53407e'),
    'Red': ('#ae4269', '#ec7796', '#ffb8bd', '#fff0ec', '#843d60'),
    'Yellow': ('#b48137', '#eac357', '#ffeba6', '#fffbd7', '#795b40'),
}


def atlas_uv(rect, u, v):
    left, top, right, bottom = rect
    return ((left + .5 + u * (right - left)) / SIZE,
            1 - (top + .5 + v * (bottom - top)) / SIZE)


def unit(vector):
    return vector / np.maximum(np.linalg.norm(vector, axis=-1, keepdims=True), 1e-15)


class Mesh:
    def __init__(self, name):
        self.name = name
        self.vertices = []
        self.faces = []
        self.uvs = []
        self.parts = []

    def surface(self, group, part, layers, count, rect, rows=None, mirror=False):
        """Join ordered rings (bottom to top), with one shared vertex at each pole."""
        first_face = len(self.faces)
        indexes = []
        for ring in layers:
            indexes.append(list(range(len(self.vertices), len(self.vertices) + len(ring))))
            self.vertices.extend(ring)
        if rows is None:
            rows = np.linspace(1, 0, len(layers))

        def triangle(indices, uvs):
            self.faces.append(indices)
            self.uvs.append([atlas_uv(rect, 1 - u if mirror else u, v) for u, v in uvs])

        for lower, upper, v0, v1 in zip(indexes, indexes[1:], rows, rows[1:]):
            for i in range(count):
                j = (i + 1) % count
                u0, u1 = i / count, (i + 1) / count
                um = (u0 + u1) / 2
                if len(lower) == 1:
                    triangle((lower[0], upper[j], upper[i]), ((um, v0), (u1, v1), (u0, v1)))
                elif len(upper) == 1:
                    triangle((lower[i], lower[j], upper[0]), ((u0, v0), (u1, v0), (um, v1)))
                else:
                    triangle((lower[i], lower[j], upper[i]), ((u0, v0), (u1, v0), (u0, v1)))
                    triangle((lower[j], upper[j], upper[i]), ((u1, v0), (u1, v1), (u0, v1)))
        self.parts.append((group, part, first_face, len(self.faces)))

    def finish(self, height, budget):
        self.vertices = np.asarray(self.vertices, dtype=np.float64)
        self.faces = np.asarray(self.faces, dtype=np.int32)
        self.uvs = np.asarray(self.uvs, dtype=np.float64)
        self.vertices[:, 1] -= self.vertices[:, 1].min()
        self.vertices *= height / self.vertices[:, 1].max()
        self.vertices = self.vertices.round(8)
        triangles = self.vertices[self.faces]
        area = np.cross(triangles[:, 1] - triangles[:, 0], triangles[:, 2] - triangles[:, 0])
        if not budget[0] <= len(self.faces) <= budget[1]:
            raise ValueError(f'{self.name}: {len(self.faces)} triangles outside {budget}')
        if min(np.linalg.norm(area, axis=1)) < 1e-9 or np.any((self.uvs < 0) | (self.uvs > 1)):
            raise ValueError(f'{self.name}: degenerate triangle or UV outside the atlas')
        uv_ab = self.uvs[:, 1] - self.uvs[:, 0]
        uv_ac = self.uvs[:, 2] - self.uvs[:, 0]
        if np.any(abs(uv_ab[:, 0] * uv_ac[:, 1] - uv_ab[:, 1] * uv_ac[:, 0]) < 1e-10):
            raise ValueError(f'{self.name}: degenerate UV triangle')
        for _, part, start, end in self.parts:
            edges = Counter((int(a), int(b)) for face in self.faces[start:end]
                            for a, b in zip(face, np.roll(face, -1)))
            if any(n != 1 or edges[b, a] != 1 for (a, b), n in edges.items()):
                raise ValueError(f'{part}: open edge, inconsistent winding or non-manifold edge')
            volume = np.einsum('ij,ij->', triangles[start:end, 0], area[start:end]) / 6
            if volume <= 0:
                raise ValueError(f'{part}: inward normals')

        # Angle-weighted smoothing with a crease threshold keeps soles and star bevels legible.
        normals = unit(area)
        incident = defaultdict(list)
        for corner in range(3):
            a = unit(triangles[:, (corner + 1) % 3] - triangles[:, corner])
            b = unit(triangles[:, (corner + 2) % 3] - triangles[:, corner])
            angles = np.arccos(np.clip(np.einsum('ij,ij->i', a, b), -1, 1))
            for fi, vi in enumerate(self.faces[:, corner]):
                incident[vi].append((normals[fi], angles[fi]))
        self.normals = np.empty(triangles.shape)
        for fi, face in enumerate(self.faces):
            for corner, vi in enumerate(face):
                self.normals[fi, corner] = unit(sum(n * weight for n, weight in incident[vi]
                                                      if n @ normals[fi] > .35))
        print(f'{self.name}: {len(self.vertices)} vertices, {len(self.faces)} triangles, '
              f'Y={self.vertices[:, 1].min():.2f} to {self.vertices[:, 1].max():.2f} m')

    def export(self, folder, materials):
        lines = ['# Original procedural mesh | metres | Y up | +Z forward',
                 f'mtllib {self.name}.mtl', f'o {self.name}']
        lines.extend('v %.8f %.8f %.8f' % tuple(p) for p in self.vertices)
        # Deduplicate texture coordinates and normals independently, including across seams.
        corner_data = []
        for keyword, values in (('vt', self.uvs), ('vn', self.normals)):
            flat = values.reshape(-1, values.shape[-1]).round(8)
            unique, indices = np.unique(flat, axis=0, return_inverse=True)
            lines.extend(keyword + ' ' + ' '.join(f'{v:.8f}' for v in row) for row in unique)
            corner_data.append(indices.reshape(-1, 3) + 1)
        lines.append(f'usemtl {next(iter(materials))}')
        lines.append('s 1')
        for group, part, start, end in self.parts:
            lines.append(f'g {group} {part}')
            for fi in range(start, end):
                corners = zip(self.faces[fi] + 1, corner_data[0][fi], corner_data[1][fi])
                lines.append('f ' + ' '.join(f'{v}/{t}/{n}' for v, t, n in corners))
        write_text(folder / f'{self.name}.obj', '\n'.join(lines) + '\n')
        mtl = ''.join(f'newmtl {name}\nKa 0.24 0.24 0.24\nKd 1 1 1\n'
                      f'Ks 0.1 0.1 0.1\nNs 32\nd 1\nillum 2\nmap_Kd {texture}.png\n\n'
                      for name, texture in materials.items())
        write_text(folder / f'{self.name}.mtl', mtl)


def profile(mesh, group, name, rings, count, rect, rows=None, shape=None, mirror=False):
    layers = []
    for k, (y, cx, cz, rx, rz) in enumerate(rings):
        if rx == 0 and rz == 0:
            layers.append([(cx, y, cz)])
            continue
        ring = []
        for i in range(count):
            angle = TAU * (i / count - .5)
            x, z = rx * sin(angle), rz * cos(angle)
            ring.append(shape(k, angle, cx, y, cz, x, z) if shape else (cx + x, y, cz + z))
        layers.append(ring)
    mesh.surface(group, name, layers, count, rect, rows, mirror)


def ellipsoid(mesh, group, name, center, radius, rect, sides=10, bands=4):
    x, y, z = center
    rx, ry, rz = radius
    rings = [(y - ry, x, z, 0, 0)]
    for i in range(1, bands):
        a = pi * i / bands
        rings.append((y - ry * cos(a), x, z, rx * sin(a), rz * sin(a)))
    rings.append((y + ry, x, z, 0, 0))
    profile(mesh, group, name, rings, sides, rect)


def sweep(mesh, group, name, path, rect, sides=8, mirror=False):
    """Sweep elliptical rings along a 3D path with pointed, closed ends."""
    centers = np.asarray([point[:3] for point in path])
    layers = []
    for i, (center, (_, _, _, width, depth)) in enumerate(zip(centers, path)):
        if width == 0:
            layers.append([center])
            continue
        axis = unit(centers[min(i + 1, len(path) - 1)] - centers[max(i - 1, 0)])
        guide = np.array((0., 0., 1.)) if abs(axis[2]) < .93 else np.array((1., 0., 0.))
        across = unit(np.cross(axis, guide))
        forward = np.cross(across, axis)
        angles = [TAU * (j / sides - .5) for j in range(sides)]
        layers.append([center + across * sin(a) * width + forward * cos(a) * depth for a in angles])
    mesh.surface(group, name, layers, sides, rect, mirror=mirror)


def make_chu2u():
    mesh = Mesh('Mesh_Chu2u_Chibi')
    face, hair, outfit = 'HeadFace', 'HairAndAntennas', 'OutfitAndLimbs'
    head = [(.559, 0, .039, 0, 0), (.590, 0, .040, .103, .123),
            (.626, 0, .037, .174, .173), (.676, 0, .029, .225, .205),
            (.728, 0, .023, .257, .222), (.785, 0, .014, .267, .232),
            (.843, 0, .010, .260, .226), (.898, 0, .000, .222, .197),
            (.948, 0, -.009, .156, .149),
            (.994, 0, -.014, 0, 0)]
    face_height = head[-1][0] - head[0][0]
    profile(mesh, face, 'Face', head, 22, FACE, [(head[-1][0] - r[0]) / face_height for r in head])
    for s, side in [(-1, 'L'), (1, 'R')]:
        ellipsoid(mesh, face, f'Ear_{side}', (s * .244, .721, .034), (.039, .052, .039), SKIN, 8, 3)

    def hair_ring(fraction, inset=0):
        ring = []
        for i in range(26):
            a = TAU * (i / 26 - .5)
            front = min(1, max(0, (cos(a) - .16) / .49))
            # The rim drops at the temples and nape, with short cuts along the fringe.
            tip = radians(5.6) * cos(a * 13 + .75) * front * fraction ** 3
            polar = fraction * (radians(124 - 51 * front) + tip)
            y = .784 + (.257 - inset) * cos(polar)
            x = (.297 - inset) * sin(polar) * sin(a)
            z = -.020 + (.278 - inset) * sin(polar) * cos(a)
            ring.append((x, y, z))
        return ring

    layers = [[(0, .762, -.025)], hair_ring(1, .045)]
    layers.extend(hair_ring(t) for t in [1, .90, .69, .45, .20])
    layers.append([(0, 1.041, -.020)])
    mesh.surface(hair, 'CrownAndFringe', layers, 26, HAIR,
                 [1, .99, .965, .85, .64, .41, .17, 0])

    for s, side in [(-1, 'L'), (1, 'R')]:
        sweep(mesh, hair, f'TempleLock_{side}', [
            (s * .241, .605 if s < 0 else .625, .126, 0, 0),
            (s * .261, .649, .124, .029, .023), (s * .270, .711, .123, .047, .050),
            (s * .248, .790, .145, .056, .070), (s * .218, .857, .141, .051, .071),
            (s * .175, .931, .098, 0, 0)], LOCK, mirror=s < 0)
        sweep(mesh, hair, f'NapeLock_{side}', [
            (s * .155, .629, -.149, 0, 0), (s * .191, .668, -.195, .044, .030),
            (s * .194, .745, -.216, .060, .045), (s * .159, .837, -.211, .058, .051),
            (s * .127, .914, -.163, 0, 0)], LOCK, sides=7, mirror=s < 0)

    sweep(mesh, hair, 'CurvedAhoge', [(-.067, .981, .069, 0, 0),
          (-.057, 1.019, .065, .024, .015), (-.034, 1.062, .071, .026, .015),
          (.004, 1.086, .088, .021, .012), (.047, 1.086, .103, .014, .008),
          (.070, 1.068, .113, 0, 0)], LOCK)
    sweep(mesh, hair, 'StarAntenna', [(-.129, .978, -.003, 0, 0),
          (-.146, 1.016, -.004, .013, .012), (-.171, 1.064, .003, .012, .011),
          (-.206, 1.097, .015, .011, .010), (-.238, 1.115, .024, .010, .009),
          (-.251, 1.126, .028, 0, 0)], DARK, sides=6)
    sweep(mesh, hair, 'BeaconAntenna', [(.129, .979, -.016, 0, 0),
          (.147, 1.018, -.018, .014, .012), (.169, 1.057, -.014, .012, .010),
          (.205, 1.079, -.002, .011, .010), (.241, 1.082, .007, .011, .010),
          (.252, 1.095, .011, 0, 0)], LIME, sides=6)
    star_layers = [[(-.252, 1.123, .003)]]
    for factor, z in [(.77, .005), (1, .019), (.79, .039)]:
        ring = []
        for i in range(10):
            a = TAU * i / 10 - .13
            radius = (.059 if i % 2 == 0 else .029) * factor
            ring.append((-.252 - radius * sin(a), 1.123 + radius * cos(a), z))
        star_layers.append(ring)
    star_layers.append([(-.252, 1.123, .046)])
    mesh.surface(hair, 'BevelledFivePointStar', star_layers, 10, GOLD)
    ellipsoid(mesh, hair, 'LimeBeacon', (.255, 1.104, .012), (.046, .047, .043), MINT, 10, 4)

    # A three-lobed pin face and a tiny stem sit proud of the right fringe.
    sweep(mesh, hair, 'HairpinStem', [(.157, .868, .211, 0, 0),
          (.160, .880, .221, .009, .008), (.157, .900, .225, .009, .008),
          (.148, .920, .225, 0, 0)], GOLD, sides=6)
    ellipsoid(mesh, hair, 'HairpinCenter', (.151, .922, .225), (.025, .030, .012), MINT, 8, 3)
    for x, y, z, side in [(.125, .908, .232, 'L'), (.177, .913, .211, 'R')]:
        ellipsoid(mesh, hair, f'HairpinCloud_{side}', (x, y, z), (.024, .018, .011), LIME, 6, 3)

    profile(mesh, outfit, 'ShouldersAndNeck', [(.451, 0, 0, 0, 0),
            (.512, 0, 0, .149, .083), (.539, 0, .003, .107, .062),
            (.552, 0, .009, .073, .057), (.603, 0, .012, .057, .046),
            (.617, 0, .012, 0, 0)], 10, SKIN)
    profile(mesh, outfit, 'CroppedTechJacket', [(.352, 0, 0, 0, 0), (.362, 0, .001, .093, .070),
            (.377, 0, .002, .127, .087), (.409, 0, .004, .123, .096),
            (.468, 0, .006, .146, .101), (.500, 0, .005, .153, .091),
            (.515, 0, .006, .133, .080), (.521, 0, .004, 0, 0)], 12, JACKET,
            [1, .99, .90, .69, .33, .14, .045, 0])
    profile(mesh, outfit, 'Choker', [(.544, 0, .007, 0, 0), (.546, 0, .008, .076, .059),
            (.568, 0, .010, .076, .059), (.572, 0, .010, 0, 0)], 10, DARK)
    ellipsoid(mesh, outfit, 'Bell', (0, .533, .088), (.022, .025, .017), GOLD, 8, 3)
    ellipsoid(mesh, outfit, 'BellSlit', (0, .525, .104), (.011, .004, .0025), DARK, 5, 2)

    def pleats(k, angle, cx, y, cz, x, z):
        fold = (1, .91, .97)[round((angle / TAU + .5) * 24) % 3]
        amp = [0, .78, 1, .82, 0, 0][k]
        return cx + x * (1 - (1 - fold) * amp), y, cz + z * (1 - (1 - fold) * amp)

    profile(mesh, outfit, 'PleatedSkirt', [(.276, 0, -.003, 0, 0), (.273, 0, -.004, .173, .110),
            (.283, 0, -.004, .179, .115), (.313, 0, -.004, .161, .102),
            (.385, 0, .003, .112, .079),
            (.390, 0, .003, 0, 0)], 24, SKIRT, [1, .98, .88, .67, .02, 0], pleats)

    for s, side in [(-1, 'L'), (1, 'R')]:
        ellipsoid(mesh, outfit, f'BareShoulder_{side}', (s * .155, .505, -.003),
                  (.041, .041, .056), SKIN, 8, 3)
        sweep(mesh, outfit, f'SleeveAndCuff_{side}', [(s * .266, .310, .035, 0, 0),
              (s * .253, .319, .034, .052, .057), (s * .244, .344, .024, .066, .064),
              (s * .216, .407, .000, .069, .072), (s * .184, .469, -.008, .060, .064),
              (s * .175, .489, -.008, .048, .053), (s * .162, .500, -.006, 0, 0)],
              SLEEVE, sides=8, mirror=s > 0)
        ellipsoid(mesh, outfit, f'Hand_{side}', (s * .268, .302, .040), (.036, .041, .033), SKIN, 8, 3)
        ellipsoid(mesh, outfit, f'Thumb_{side}', (s * .244, .309, .061), (.017, .021, .015), SKIN, 6, 2)
        ellipsoid(mesh, outfit, f'Thigh_{side}', (s * .086, .255, .001), (.055, .078, .055), SKIN, 8, 3)
        profile(mesh, outfit, f'Sock_{side}', [(.070, s * .094, .005, 0, 0),
                (.089, s * .094, .005, .050, .046), (.140, s * .091, .000, .053, .050),
                (.199, s * .089, .000, .060, .057), (.228, s * .088, .002, .059, .057),
                (.235, s * .088, .002, 0, 0)], 8, SOCK, [1, .99, .67, .29, .01, 0], mirror=s < 0)

        def boot_shape(k, a, cx, y, cz, x, z):
            # Flatten the toe and heel curves slightly to read as rubber soles.
            p = .73
            return (cx + np.sign(x) * abs(x) ** p * max(.07, abs(x)) ** (1 - p),
                    y, cz + np.sign(z) * abs(z) ** p * max(.09, abs(z)) ** (1 - p))

        profile(mesh, outfit, f'PlatformBoot_{side}', [(0, s * .099, .032, 0, 0),
                (0, s * .099, .036, .062, .100), (.013, s * .099, .039, .077, .110),
                (.036, s * .099, .039, .078, .110), (.060, s * .098, .030, .073, .099),
                (.085, s * .095, .012, .065, .071), (.112, s * .094, .003, .060, .058),
                (.121, s * .094, .002, 0, 0)], 10, BOOT,
                [1, .99, .89, .68, .51, .30, .02, 0], boot_shape, mirror=s < 0)

    mesh.finish(1.18, (1200, 2600))
    return mesh


CAT_RINGS = [(.025, 0, 0), (.022, .145, 0), (.035, .276, .036),
             (.061, .329, .040), (.100, .350, .029), (.150, .350, .012),
             (.214, .344, .004), (.284, .330, 0), (.351, .300, 0),
             (.406, .258, 0), (.448, .211, 0), (.480, .162, 0),
             (.502, .107, 0), (.515, 0, 0)]


def cat_ear_lift(x, y, z):
    reach = np.hypot((abs(x) - .179) / .107, (z - .004) / .103)
    return .199 * max(0, 1 - reach) ** 1.26 * min(1, max(0, (y - .345) / .082))


def make_cosmic_cat():
    mesh = Mesh('Mesh_CosmicCat_Chibi')

    def silhouette(k, a, cx, y, cz, x, z):
        radius, lobe = CAT_RINGS[k][1:]
        wave = .5 + .5 * cos(8 * a + pi)
        factor = 1 + lobe / radius * (wave - .42)
        x, z = x * factor, z * factor
        dip = [0, .006, .026, .054, .042, .009, .004][k] if k < 7 else 0
        return x, y - dip * wave + cat_ear_lift(x, y, z), z

    rows = [1, .991, .955, .908, .844, .759, .647, .511, .379, .272,
            .181, .112, .066, .019]
    profile(mesh, 'CosmicCat', 'JellyDomeEarsAndEightLobes',
            [(y, 0, 0, r, r * .92) for y, r, _ in CAT_RINGS], 48, CAT, rows, silhouette)
    mesh.finish(.62, (700, 1400))
    return mesh


def rgb(color):
    return np.array(ImageColor.getrgb(color) if isinstance(color, str) else color, dtype=float)


def blend(a, b, t):
    t = np.asarray(t)[..., None]
    return rgb(a) * (1 - t) + rgb(b) * t


def glow(x, y, cx, cy, sx, sy):
    return np.exp(-((x - cx) / sx) ** 2 - ((y - cy) / sy) ** 2)


class Paint:
    def __init__(self, width, height, color):
        self.image = Image.new('RGB', (width, height), color)
        self.mask = Image.new('L', self.image.size)
        self.width, self.height = self.image.size
        self.y, self.x = np.mgrid[:height, :width]

    def field(self, colors):
        self.image = Image.fromarray(np.clip(np.broadcast_to(colors, (*self.x.shape, 3)), 0, 255).astype('uint8'))

    def mark(self, method, points, color, lock=False, **kwargs):
        getattr(ImageDraw.Draw(self.image), method)(points, fill=color, **kwargs)
        if lock:
            getattr(ImageDraw.Draw(self.mask), method)(points, fill=255, **kwargs)

    def atlas_patch(self, rect, patch):
        x0, y0, x1, y1 = rect
        width, height = x1 - x0 + 1, y1 - y0 + 1
        if patch.image.size != (width, height):
            raise ValueError(f'Patch {rect} has the wrong dimensions')
        # Extrude three pixels to keep filtered sampling within the intended island.
        pixels = np.pad(np.asarray(patch.image), ((3, 3), (3, 3), (0, 0)), mode='edge')
        self.image.paste(Image.fromarray(pixels), (x0 - 3, y0 - 3))
        self.mask.paste(patch.mask, (x0, y0))


def patch(rect, color='#344054'):
    x0, y0, x1, y1 = rect
    return Paint(x1 - x0 + 1, y1 - y0 + 1, color)


def pixelize(art, seed, colors):
    quantized = art.image.quantize(colors=colors, method=Image.Quantize.MEDIANCUT)
    palette = [sample for _, sample in quantized.convert('RGB').getcolors(maxcolors=256)]
    stock = cluster_stipple_pixelize(art.image, sorted(palette), structure_mask=art.mask,
                                    edge_threshold=.095, cel_contrast=1.11, cel_lock=.12,
                                    stipple_strength=.67, pigment_fleck_ratio=.04,
                                    tileable=False, seed=seed, structure_halo=1)
    # Preserve the exact authored ink colors over the full V2 color treatment.
    return Image.composite(art.image.convert('RGBA'), stock, art.mask)


def paint_face():
    face = patch(FACE)
    x, y = face.x, face.y
    front = .5 + .5 * np.cos(TAU * (x / (face.width - 1) - .5))
    fields = blend('#d995a8', '#ffd8c8', .26 + .74 * front)
    fields = blend(fields, '#fff0df', .94 * glow(x, y, 124, 61, 59, 41))
    cheeks = sum(glow(x, y, cx, 78, 11.5, 5.1) for cx in (95, 151))
    fields = blend(fields, '#f38c9d', .72 * cheeks)
    fields = blend(fields, '#ffc2ac', .78 * glow(x, y, 122, 73, 3.1, 3.3))
    face.field(fields)

    # Construct both eyes in atlas space, mirroring silhouette and lashes independently of light.
    for side, center in [(-1, 103), (1, 142)]:
        def eye_shape(points):
            return [(center + int(side * a), b) for a, b in points]

        face.mark('polygon', eye_shape([(-11, 61), (-10, 54), (-7, 49), (-2, 46), (4, 46),
                   (9, 49), (12, 54), (12, 65), (9, 71), (4, 75), (-3, 75), (-8, 72), (-10, 68)]),
                  '#544568', lock=True)
        face.mark('polygon', eye_shape([(-10, 61), (-8, 54), (-4, 50), (3, 49), (8, 51),
                   (10, 55), (10, 64), (7, 70), (3, 73), (-3, 73), (-7, 70), (-9, 66)]), '#fff8f5')
        iris = Image.new('L', face.image.size)
        iris_x = center - 2 * side
        ImageDraw.Draw(iris).ellipse((iris_x - 8, 49, iris_x + 7, 73), fill=255)
        color = blend('#513876', '#8a73d6', np.clip((y - 48) / 15, 0, 1))
        color = blend(color, '#8cdfff', np.clip((y - 60) / 13, 0, 1))
        color = blend(color, '#d7f1ff', .75 * glow(x, y, iris_x + 2, 70, 6, 4))
        face.image.paste(Image.fromarray(color.astype('uint8')), (0, 0), iris)
        # Release the iris interior for V2 processing after inking the eye silhouette.
        face.mask.paste(0, (0, 0), iris)
        face.mark('ellipse', (iris_x - 4, 51, iris_x + 4, 64), '#493978')
        face.mark('ellipse', (iris_x - 5, 51, iris_x, 56), '#fffffc', lock=True)
        face.mark('rectangle', (iris_x + 4, 62, iris_x + 5, 63), '#f1faff', lock=True)
        face.mark('line', eye_shape([(-11, 56), (-7, 50), (-2, 47), (4, 47),
                                    (9, 50), (12, 54), (15, 51)]), '#3d354e', lock=True, width=2)
        face.mark('line', eye_shape([(11, 56), (15, 55)]), '#684c72', lock=True, width=1)
        face.mark('line', eye_shape([(-8, 43), (-4, 41), (1, 40), (6, 41)]), '#9a7384', lock=True)
        cheek = center + side * 7
        for dx in (-4, 0, 4):
            face.mark('line', [(cheek + dx, 79), (cheek + dx + 1, 77)], '#ee9ba4', lock=True)

    face.mark('line', [(118, 83), (120, 85), (122, 86), (125, 85), (127, 83)], '#98536c', lock=True, width=2)
    face.mark('line', [(121, 87), (124, 87)], '#f499a5', lock=True)
    face.mark('point', [(122, 74)], '#fff3e7', lock=True)
    return face


def paint_chu2u():
    art = Paint(SIZE, SIZE, '#363e54')
    art.atlas_patch(FACE, paint_face())
    hair = patch(HAIR)
    u, v = hair.x / (hair.width - 1), hair.y / (hair.height - 1)
    flow = 13 * u + .26 * np.sin(TAU * (u - .2)) * v + .13 * v
    fibers = .5 + .5 * np.cos(TAU * flow)
    shadow = .38 * v ** 3 + .22 * fibers ** 7 * v + .12 * np.cos(TAU * u) ** 2
    colors = blend('#fbfafb', '#929fbd', shadow)
    colors = blend(colors, '#fffdf6', .65 * glow(u, v, .37, .55, .36, .18))
    colors = blend(colors, '#a1acc4', .26 * v ** 4)
    hair.field(colors)
    art.atlas_patch(HAIR, hair)

    for rect, top, center, bottom in [
        (SKIN, '#f4b7b4', '#ffe2ca', '#efb4aa'), (LOCK, '#f6f4fa', '#f4f6ff', '#a9abcb'),
        (SOCK, '#ffd98c', '#fca764', '#d77154'), (LIME, '#f0ffa2', '#bdea5d', '#72a64a'),
        (GOLD, '#fff0a8', '#ffd971', '#e89f4b'), (DARK, '#50536b', '#333747', '#252839'),
        (MINT, '#f2ffd6', '#c9f986', '#68bd61'),
    ]:
        part = patch(rect)
        u, v = part.x / (part.width - 1), part.y / (part.height - 1)
        colors = blend(top, center, np.minimum(1, v * 2))
        colors = blend(colors, bottom, np.maximum(0, v * 2 - 1))
        if rect == LOCK:
            band = (.5 + .5 * np.cos(TAU * (u * 3 + .22 * v))) ** 5
            colors = blend(colors, '#949ebf', .42 * band * v)
        if rect == SOCK:
            for row, shade in [(3, '#5c554a'), (5, '#e0f67f'), (7, '#fff0a5')]:
                colors[row:row + 2, :] = rgb(shade)
        if rect == MINT:
            colors = blend(colors, '#fcffe5', .86 * glow(u, v, .435, .29, .14, .17))
        part.field(colors)
        art.atlas_patch(rect, part)

    jacket = patch(JACKET)
    u, v = jacket.x / (jacket.width - 1), jacket.y / (jacket.height - 1)
    jacket.field(blend('#282c3c', '#51596d', .70 * glow(u, v, .5, .25, .42, .75)))
    jacket.mark('polygon', [(9, 7), (20, 3), (25, 11), (24, 24), (11, 29), (12, 19)], '#363e54')
    jacket.mark('polygon', [(46, 7), (35, 3), (30, 11), (31, 24), (44, 29), (43, 19)], '#41475b')
    jacket.mark('line', [(0, 6), (14, 6), (22, 8), (33, 8), (41, 6), (56, 6)], '#c8fa79', lock=True, width=2)
    jacket.mark('line', [(0, 24), (56, 24)], '#b2e867', lock=True, width=2)
    jacket.mark('line', [(27, 10), (27, 22)], '#191d2d', lock=True, width=2)
    jacket.mark('line', [(28, 10), (28, 22)], '#9cb7b3', lock=True)
    for x0 in [15, 37]:
        jacket.mark('line', [(x0, 20), (x0 + 3, 15), (x0 + 6, 15)], '#c7f280', lock=True, width=2)
    art.atlas_patch(JACKET, jacket)

    skirt = patch(SKIRT)
    u, v = skirt.x / (skirt.width - 1), skirt.y / (skirt.height - 1)
    fall = .2 + .63 * ((u * 8 + .12) % 1) + .1 * (1 - v)
    skirt.field(blend('#2a2c40', '#555971', fall))
    skirt.mark('line', [(0, 26), (56, 26)], '#afb9aa', lock=True)
    skirt.mark('rectangle', (0, 3, 56, 5), '#282d3b', lock=True)
    art.atlas_patch(SKIRT, skirt)

    sleeve = patch(SLEEVE)
    u, v = sleeve.x / (sleeve.width - 1), sleeve.y / (sleeve.height - 1)
    sleeve.field(blend('#373e53', '#78859c', .67 * glow(u, v, .49, .35, .43, .62)))
    sleeve.mark('polygon', [(18, 6), (36, 8), (39, 14), (31, 20), (22, 17)], '#d1d8e1')
    sleeve.mark('polygon', [(21, 8), (31, 10), (28, 13), (23, 12)], '#f0edf2')
    sleeve.mark('line', [(24, 15), (32, 15), (34, 13)], '#657388', lock=True)
    sleeve.mark('rectangle', (0, 23, 56, 30), '#272d3e')
    sleeve.mark('line', [(0, 25), (56, 25)], '#bff070', lock=True, width=2)
    sleeve.mark('rectangle', (22, 23, 25, 25), '#e2fbaf', lock=True)
    art.atlas_patch(SLEEVE, sleeve)

    boot = patch(BOOT)
    u, v = boot.x / (boot.width - 1), boot.y / (boot.height - 1)
    boot.field(blend('#2d334a', '#656f8a', .74 * glow(u, v, .51, .31, .38, .46)))
    boot.mark('rectangle', (0, 20, 53, 30), '#282d40')
    boot.mark('rectangle', (0, 22, 53, 23), '#768199', lock=True)
    boot.mark('line', [(0, 27), (53, 27)], '#4b5369', lock=True, width=2)
    boot.mark('polygon', [(15, 11), (24, 7), (32, 7), (39, 11), (34, 16), (21, 16)], '#4d5974')
    boot.mark('polygon', [(19, 11), (24, 10), (32, 10), (35, 11), (32, 13), (23, 13)], '#c7e77d', lock=True)
    boot.mark('line', [(23, 16), (32, 16)], '#a3afba', lock=True)
    art.atlas_patch(BOOT, boot)
    return pixelize(art, 242, 126)


def paint_cat(color_name):
    shade, mid, bright, pearl, ink = CAT_PALETTES[color_name]
    cat = patch(CAT)
    u, v = cat.x / (cat.width - 1), cat.y / (cat.height - 1)
    # Angular U wraps around the back. V follows the dome, hem and underside.
    hue = np.clip(.97 - .85 * v + .13 * np.cos(TAU * (u - .48)), 0, 1)
    colors = blend(shade, mid, np.minimum(1, hue * 1.7))
    colors = blend(colors, bright, np.maximum(0, hue * 1.45 - .43))
    colors = blend(colors, pearl, .60 * glow(u, v, .405, .235, .15, .21))
    colors = blend(colors, pearl, .24 * glow(u, v, .733, .29, .12, .12))
    skirt = np.clip((v - .665) * 6, 0, 1)
    ribs = .5 + .5 * np.cos(TAU * 8 * u)
    colors = blend(colors, bright, skirt * (.27 + .17 * ribs))
    cell = abs(((u * 16 + .5) % 1) - .5) * 2 + abs(((v - .826) * 10 + .5) % 1 - .5) * 2
    glass = np.clip(1 - cell, 0, 1) * skirt * np.clip((.977 - v) * 17, 0, 1)
    colors = blend(colors, pearl, .89 * glass)
    edge = np.exp(-((cell - .83) / .095) ** 2) * skirt * np.clip((.978 - v) * 21, 0, 1)
    colors = blend(colors, pearl, .34 * edge)
    colors = blend(colors, shade, .38 * np.clip((v - .935) * 15, 0, 1))
    cat.field(colors)

    # Pearl rims with jewel-toned interiors. Rotated ovals follow the dome's sides.
    for side, cx in [(-1, 96), (1, 149)]:
        x, y = cat.x, cat.y
        dx, dy = x - cx, y - 119
        angle = .21 * side
        ex, ey = cos(angle) * dx + sin(angle) * dy, -sin(angle) * dx + cos(angle) * dy
        radius = np.hypot(ex / 11.6, ey / 29)
        water = blend(ink, mid, np.clip((y - 98) / 49, 0, 1) ** 1.5)
        water = blend(water, bright, .57 * glow(x, y, cx - 2, 135, 7, 9))
        mask = Image.fromarray(np.where(radius < 1.05, 255, 0).astype('uint8'))
        cat.image.paste(pearl, (0, 0), mask)
        inside = Image.fromarray(np.where(radius < .78, 255, 0).astype('uint8'))
        cat.image.paste(Image.fromarray(water.astype('uint8')), (0, 0), inside)
        cat.mask.paste(255, (0, 0), ImageChops.subtract(mask, inside))
        cat.mark('ellipse', (cx - 5, 103, cx - 1, 109), '#fffef8', lock=True)
        cat.mark('point', [(cx + 3, 128), (cx + 4, 127)], pearl, lock=True)

    # The small caret and its soft lower reflection stay crisp at 256 pixels.
    cat.mark('line', [(115, 152), (122, 144), (129, 152)], ink, lock=True, width=3)
    cat.mark('line', [(119, 155), (125, 155)], pearl, lock=True)
    for x0, y0 in [(103, 53), (114, 47), (71, 76), (181, 80), (136, 185), (104, 193), (152, 206)]:
        cat.mark('polygon', [(x0, y0 - 3), (x0 + 2, y0), (x0, y0 + 3), (x0 - 2, y0)], pearl, lock=True)
    cat.mark('line', [(93, 61), (97, 57), (100, 56)], pearl, lock=True, width=2)

    art = Paint(SIZE, SIZE, shade)
    art.atlas_patch(CAT, cat)
    return pixelize(art, 813, 108)


def render(mesh, texture, angle, scale, size, elevation):
    """Orthographic, texture-mapped software rasterizer with supersampling and a Z-buffer."""
    aa = 2
    width, height = (dimension * aa for dimension in size)
    yaw, pitch = radians(angle), radians(elevation)
    right = np.array((cos(yaw), 0, -sin(yaw)))
    view = np.array((sin(yaw) * cos(pitch), sin(pitch), cos(yaw) * cos(pitch)))
    up = np.cross(view, right)
    vertices = mesh.vertices
    horizontal, vertical = vertices @ right, vertices @ up
    center_x = (horizontal.min() + horizontal.max()) / 2
    depth = vertices @ view
    scale *= aa
    xy = np.column_stack(((horizontal - center_x) * scale + width / 2,
                          height - 15 * aa - (vertical - vertical.min()) * scale))
    light = unit(-.39 * right + .74 * up + .55 * view)
    fill = unit(.74 * right + .1 * up - .32 * view)
    rgb_texture = np.asarray(texture)[..., :3]
    zbuffer = np.full((height, width), -np.inf)
    canvas = np.zeros((height, width, 4), dtype=np.uint8)

    for fi, face in enumerate(mesh.faces):
        a, b, c = xy[face]
        ac, ab = c - a, b - a
        det = ab[0] * ac[1] - ab[1] * ac[0]
        if det >= -1e-8:
            continue
        x0, y0 = np.maximum(0, np.floor(xy[face].min(axis=0)).astype(int))
        x1, y1 = np.minimum((width, height), np.ceil(xy[face].max(axis=0)).astype(int) + 1)
        if x0 >= x1 or y0 >= y1:
            continue
        row, col = np.ogrid[y0:y1, x0:x1]
        dx, dy = col + .5 - a[0], row + .5 - a[1]
        wb = (dx * ac[1] - dy * ac[0]) / det
        wc = (ab[0] * dy - ab[1] * dx) / det
        wa = 1 - wb - wc
        face_depth = depth[face]
        d = wa * face_depth[0] + wb * face_depth[1] + wc * face_depth[2]
        z = zbuffer[y0:y1, x0:x1]
        take = (wa >= -1e-8) & (wb >= -1e-8) & (wc >= -1e-8) & (d > z)
        if not take.any():
            continue
        z[take] = d[take]
        weights = np.column_stack((wa[take], wb[take], wc[take]))
        uv = weights @ mesh.uvs[fi]
        tx = np.clip((uv[:, 0] * SIZE).astype(int), 0, SIZE - 1)
        ty = np.clip(((1 - uv[:, 1]) * SIZE).astype(int), 0, SIZE - 1)
        albedo = rgb_texture[ty, tx].astype(float)
        normal = unit(weights @ mesh.normals[fi])
        diffuse = np.maximum(0, normal @ light)
        bounce = np.maximum(0, normal @ fill)
        sheen = np.maximum(0, normal @ unit(light + view)) ** 24
        rim = np.maximum(0, 1 - normal @ view) ** 2 * bounce
        shade = .70 + .29 * diffuse + .12 * bounce
        lit = albedo * shade[:, None] + sheen[:, None] * 7 + rim[:, None] * rgb((12, 15, 20))
        tile = canvas[y0:y1, x0:x1]
        tile[take, :3] = np.clip(lit, 0, 255).astype('uint8')
        tile[take, 3] = 255
    return Image.fromarray(canvas).resize(size, Image.Resampling.LANCZOS)


def preview_board(chu2u, cat, chu2u_texture, cat_textures):
    board = Image.new('RGB', (1680, 1370), '#171b2a')
    draw = ImageDraw.Draw(board)
    fonts = Path('C:/Windows/Fonts')

    def font(filename, size):
        path = fonts / filename
        return ImageFont.truetype(str(path), size) if path.exists() else ImageFont.load_default(size=size)

    hero, heading, label, small = (font(file, size) for file, size in
                                   [('segoeuib.ttf', 48), ('segoeuib.ttf', 26),
                                    ('segoeuib.ttf', 18), ('segoeui.ttf', 16)])
    draw.rounded_rectangle((42, 42, 52, 125), radius=5, fill='#d9f279')
    draw.text((70, 42), 'Chu2uDungeon', '#f7f7ff', font=hero)
    draw.text((74, 108), 'CHIBI MODEL REVIEW   /   V2 CLUSTER STIPPLE', '#b7bfd7', font=label)
    draw.text((1638, 111), 'Y UP   /   +Z FRONT   /   METRES', '#b7bfd7', font=small, anchor='ra')

    def section(y, title, note):
        draw.text((42, y), title, '#f7f7ff', font=heading)
        draw.text((1638, y + 7), note, '#b7bfd7', font=small, anchor='ra')

    panels = {}

    def panel(x, y, width, height, caption, image=None):
        box = (x, y, x + width, y + height)
        key = width, height
        if key not in panels:
            rows, cols = np.mgrid[:height, :width]
            gradient = glow(cols / width, rows / height, .47, .39, .61, .63)
            fill = blend('#252d43', '#4b586f', gradient)
            panels[key] = Image.fromarray(fill.astype('uint8'))
        draw.rounded_rectangle(box, 18, fill='#2d354b', outline='#505c75', width=1)
        board.paste(panels[key].crop((2, 9, width - 2, height - 39)), (x + 2, y + 9))
        if image is not None:
            area_x = x + (width - image.width) // 2
            area_y = y + height - 54 - image.height
            ground_w = max(32, int(image.width * .33))
            ground = Image.new('L', (image.width, image.height))
            center = image.width // 2
            ImageDraw.Draw(ground).ellipse((center - ground_w // 2, image.height - 24,
                                           center + ground_w // 2, image.height - 7), fill=125)
            board.paste('#131924', (area_x, area_y, area_x + image.width, area_y + image.height),
                        ground.filter(ImageFilter.GaussianBlur(5)))
            board.paste(image, (area_x, area_y), image)
        draw.text((x + width // 2, y + height - 29), caption, '#e8edf8', font=label, anchor='mm')

    section(151, 'Chu2u', f'{len(chu2u.faces):,} triangles   /   1.18 m')
    for i, (angle, label_text) in enumerate([(0, 'Front'), (45, 'Three-quarter'), (90, 'Profile'), (180, 'Back')]):
        art = render(chu2u, chu2u_texture, angle, 324, (382, 424), elevation=3)
        panel(42 + i * 404, 192, 384, 494, label_text, art)

    section(712, 'Cosmic Cat', f'{len(cat.faces):,} triangles   /   0.62 m   /   8 skirt lobes')
    for x, angle, label_text in [(42, 0, 'Front'), (299, 45, 'Three-quarter')]:
        art = render(cat, cat_textures['Green'], angle, 298, (232, 238), elevation=7)
        panel(x, 752, 241, 308, label_text, art)
    for x, (label_text, image) in zip((556, 994), [('Chu2u UV atlas', chu2u_texture),
                                                 ('Cosmic Cat UV atlas / Green', cat_textures['Green'])]):
        panel(x, 752, 422, 308, label_text)
        board.paste(image, (x + 83, 762), image)
    draw.rounded_rectangle((1432, 752, 1638, 1060), 18, fill='#232a3d', outline='#505c75')
    draw.text((1451, 775), 'Texture variants', '#e8edf8', font=label)
    for i, (name, shades) in enumerate(CAT_PALETTES.items()):
        y = 820 + i * 42
        draw.rounded_rectangle((1452, y, 1480, y + 26), 6, fill=shades[1])
        draw.text((1493, y + 3), name, '#d2dbed', font=small)

    for i, (name, texture) in enumerate(cat_textures.items()):
        art = render(cat, texture, -12, 237, (272, 184), elevation=8)
        panel(42 + i * 322, 1081, 308, 249, name, art)
    return board


def write_text(path, text):
    temporary = path.with_suffix(path.suffix + '.tmp')
    temporary.write_text(text, encoding='ascii', newline='\n')
    temporary.replace(path)


def write_png(path, image):
    temporary = path.with_suffix('.png.tmp')
    image.save(temporary, format='PNG', optimize=True)
    temporary.replace(path)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--serial', action='store_true', help='generate the six textures in one process')
    args = parser.parse_args()
    chu2u, cat = make_chu2u(), make_cosmic_cat()
    if args.serial:
        chu2u_texture = paint_chu2u()
        cat_textures = {name: paint_cat(name) for name in CAT_PALETTES}
    else:
        with ProcessPoolExecutor(max_workers=3) as pool:
            chu2u_job = pool.submit(paint_chu2u)
            cat_jobs = {name: pool.submit(paint_cat, name) for name in CAT_PALETTES}
            chu2u_texture = chu2u_job.result()
            cat_textures = {name: job.result() for name, job in cat_jobs.items()}

    OUTPUT.mkdir(parents=True, exist_ok=True)
    PREVIEW.parent.mkdir(parents=True, exist_ok=True)
    chu2u.export(OUTPUT, {'Chu2u_Chibi': 'Tex_Chu2u_Chibi'})
    cat.export(OUTPUT, {name: f'Tex_CosmicCat_{name}' for name in cat_textures})
    write_png(OUTPUT / 'Tex_Chu2u_Chibi.png', chu2u_texture)
    for name, texture in cat_textures.items():
        write_png(OUTPUT / f'Tex_CosmicCat_{name}.png', texture)
    write_png(PREVIEW, preview_board(chu2u, cat, chu2u_texture, cat_textures))
    print(f'Assets: {OUTPUT}\nPreview: {PREVIEW}')


if __name__ == '__main__':
    main()
