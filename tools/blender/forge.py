"""Modelling toolkit for the Blender-built characters.

Shapes are authored in Unity's axes (x right, y up, z forward, metres), local to the rig pivot they hang on, and
turned into Blender's axes only when they become Blender objects. See docs/systems/models.md, "Blender models".
"""
import math

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector

UV_PER_METRE = 0.5
TO_BLENDER = Matrix(((-1, 0, 0), (0, 0, -1), (0, 1, 0)))


class Shape:
    """A surface: vertices in pivot space and polygons. Closed ones are turned outward by Blender; an `open` one keeps
    its own winding, outward being the right-hand normal of the coordinates as written."""

    def __init__(self, verts, faces, detail=None, open=False):
        self.v = np.asarray(verts, dtype=float).reshape(-1, 3)
        self.f = [tuple(f) for f in faces]
        self.detail = detail
        self.open = open

    def copy(self):
        return Shape(self.v.copy(), list(self.f), self.detail.copy() if self.detail else None, self.open)

    def map(self, fn):
        out = self.copy()
        out.v = np.asarray(fn(out.v), dtype=float)
        if out.detail:
            out.detail = out.detail.map(fn)
        return out

    def move(self, x=0.0, y=0.0, z=0.0):
        return self.map(lambda v: v + np.array((x, y, z)))

    def scale(self, x, y=None, z=None):
        s = np.array((x, x if y is None else y, x if z is None else z))
        return self.map(lambda v: v * s)

    def turn(self, x=0.0, y=0.0, z=0.0):
        m = unity_euler(x, y, z)
        return self.map(lambda v: v @ m.T)

    def mirror(self):
        out = self.map(lambda v: v * np.array((-1, 1, 1)))
        out.f = [tuple(reversed(f)) for f in out.f]
        if out.detail:
            out.detail.f = [tuple(reversed(f)) for f in out.detail.f]
        return out

    def __add__(self, other):
        return join([self, other])


def join(shapes):
    verts, faces, n = [], [], 0
    for s in shapes:
        verts.append(s.v)
        faces += [tuple(i + n for i in f) for f in s.f]
        n += len(s.v)
    return Shape(np.concatenate(verts), faces, open=shapes[0].open)


def unity_euler(x, y, z):
    """Rotation matrix of Unity's Quaternion.Euler: z, then x, then y."""
    x, y, z = (math.radians(a) for a in (x, y, z))
    cx, sx, cy, sy, cz, sz = math.cos(x), math.sin(x), math.cos(y), math.sin(y), math.cos(z), math.sin(z)
    rx = np.array(((1, 0, 0), (0, cx, -sx), (0, sx, cx)))
    ry = np.array(((cy, 0, sy), (0, 1, 0), (-sy, 0, cy)))
    rz = np.array(((cz, -sz, 0), (sz, cz, 0), (0, 0, 1)))
    return ry @ rx @ rz


# ---------------------------------------------------------------- curves

def smooth(points, n):
    """Catmull-Rom through the points, resampled to n points of equal arc length."""
    p = np.asarray(points, dtype=float)
    if len(p) < 3:
        dense = p[0] + (p[-1] - p[0]) * np.linspace(0, 1, 200)[:, None]
    else:
        q = np.concatenate(([2 * p[0] - p[1]], p, [2 * p[-1] - p[-2]]))
        seg = []
        for i in range(1, len(q) - 2):
            t = np.linspace(0, 1, 40, endpoint=i == len(q) - 3)[:, None]
            a, b, c, d = q[i - 1], q[i], q[i + 1], q[i + 2]
            seg.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t ** 2 + (3 * b - a - 3 * c + d) * t ** 3))
        dense = np.concatenate(seg)
    s = np.concatenate(([0], np.cumsum(np.linalg.norm(np.diff(dense, axis=0), axis=1))))
    at = np.linspace(0, s[-1], n)
    return np.stack([np.interp(at, s, dense[:, k]) for k in range(dense.shape[1])], axis=1)


def ring(rx, rz, y=0.0, n=32, start=0.0, sweep=360.0, z=0.0):
    a = np.radians(start + sweep * np.arange(n) / (n if sweep >= 360 else n - 1))
    return np.stack((np.sin(a) * rx, np.full(n, y), np.cos(a) * rz + z), axis=1)


def spread(values, n):
    """A short list of radii stretched over n samples."""
    values = np.atleast_1d(np.asarray(values, dtype=float))
    return np.interp(np.linspace(0, 1, n), np.linspace(0, 1, len(values)), values) if len(values) > 1 else np.full(n, values[0])


# ---------------------------------------------------------------- surfaces

def tube(path, rx, ry=None, sides=8, closed=False, up=None, section=None):
    """A swept solid. rx lies across the path, ry along `up`; section(angle) scales the radius for ribbed shapes."""
    p = np.asarray(path, dtype=float)
    n = len(p)
    rx = spread(rx, n)
    ry = rx if ry is None else spread(ry, n)
    if closed:
        d = np.roll(p, -1, axis=0) - np.roll(p, 1, axis=0)
    else:
        d = np.gradient(p, axis=0)
    d /= np.maximum(np.linalg.norm(d, axis=1, keepdims=True), 1e-9)
    side = np.zeros_like(p)
    ref = np.array(up if up is not None else ((0, 1, 0) if abs(d[0][1]) < 0.9 else (1, 0, 0)), dtype=float)
    for i in range(n):
        if up is not None or i == 0:
            s = np.cross(ref, d[i])
            if np.linalg.norm(s) < 1e-3:
                s = side[i - 1] if i else np.cross((0.3, 0.2, 1), d[i])
        else:
            s = side[i - 1] - d[i] * np.dot(side[i - 1], d[i])
        side[i] = s / np.linalg.norm(s)
    nor = np.cross(d, side)
    a = np.linspace(0, 2 * math.pi, sides, endpoint=False)
    k = np.array([section(x) if section else 1.0 for x in a])
    v = (p[:, None] + side[:, None] * (np.cos(a) * k)[None, :, None] * rx[:, None, None]
         + nor[:, None] * (np.sin(a) * k)[None, :, None] * ry[:, None, None]).reshape(-1, 3)
    f = []
    for i in range(n if closed else n - 1):
        j = (i + 1) % n
        for s in range(sides):
            t = (s + 1) % sides
            f.append((i * sides + s, i * sides + t, j * sides + t, j * sides + s))
    if not closed:
        f += [tuple(range(sides))[::-1], tuple((n - 1) * sides + s for s in range(sides))]
    return Shape(v, f)


def ribbon(path, width, thick, across, n=16):
    """A flat strap along the path. `across(t)` is the direction its width runs in."""
    p = smooth(path, n)
    t = np.linspace(0, 1, n)
    w = spread(width, n)[:, None] * np.array([np.array(across(x), float) / np.linalg.norm(across(x)) for x in t])
    d = np.gradient(p, axis=0)
    out = np.cross(d, w)
    out *= thick / 2 / np.linalg.norm(out, axis=1, keepdims=True)
    v = np.stack((p - w - out, p + w - out, p + w + out, p - w + out), axis=1).reshape(-1, 3)
    f = [(i * 4 + s, i * 4 + (s + 1) % 4, i * 4 + 4 + (s + 1) % 4, i * 4 + 4 + s) for i in range(n - 1) for s in range(4)]
    return Shape(v, f + [(3, 2, 1, 0), tuple(4 * n - 4 + s for s in range(4))])


def horn(path, r, sides=8, squash=1.0, up=None, blunt=0.06):
    """A tube that tapers to a point."""
    n = len(path)
    t = np.linspace(0, 1, n)
    k = r * np.maximum((1 - t) ** 0.75, blunt)
    return tube(path, k, k * squash, sides, up=up)


def lathe(profile, n=24, squash=1.0, start=0.0, sweep=360.0, ripple=None):
    """Revolves (radius, y) points around y. A full sweep whose ends sit on the axis is closed."""
    prof = np.asarray(profile, dtype=float)
    return sheet(lambda u, v: _lathe_point(prof, u, v, squash, start, sweep, ripple), n, len(prof) - 1, closed=sweep >= 360, thick=0)


def _lathe_point(prof, u, v, squash, start, sweep, ripple):
    k = np.linspace(0, 1, len(prof))
    r, y = np.interp(v, k, prof[:, 0]), np.interp(v, k, prof[:, 1])
    a = np.radians(start + u * sweep)
    if ripple is not None:
        r = r * ripple(a, v)
    return np.stack((np.sin(a) * r, y, np.cos(a) * r * squash), axis=-1)


def sheet(fn, nu, nv, closed=False, thick=0.008, taper=None, inside=None):
    """A curved plate or cloth: fn(u, v) -> points for arrays in 0..1. `thick` gives it a back and edges; 0 leaves it
    single, for shapes that close on themselves. `taper(u, v)` scales the thickness. `inside` is a point behind the
    plate: with it the back face is left out, for plates whose back can never be seen."""
    cols = nu if closed else nu + 1
    rows = nv + 1
    u = np.arange(cols) / nu
    v = np.linspace(0, 1, rows)
    uu, vv = np.meshgrid(u, v, indexing="ij")
    p = np.asarray(fn(uu, vv), dtype=float)
    idx = lambda i, j: (i % cols) * rows + j
    f = [(idx(i, j), idx(i + 1, j), idx(i + 1, j + 1), idx(i, j + 1)) for i in range(cols if closed else cols - 1) for j in range(rows - 1)]
    pts = p.reshape(-1, 3)
    if thick == 0:
        return Shape(pts, f)
    n = grid_normals(p, closed)
    if inside is not None and np.sum(n * (p - np.array(inside, float))) < 0:
        n, f = -n, [q[::-1] for q in f]
        turned = True
    else:
        turned = False
    k = thick * (taper(uu, vv)[..., None] if taper else 1.0)
    back = (p - n * k).reshape(-1, 3)
    m = len(pts)
    g = f + ([tuple(i + m for i in reversed(q)) for q in f] if inside is None else [])
    wall = len(g)
    for i in range(cols if closed else cols - 1):
        for j, flip in ((0, True), (rows - 1, False)):
            a, b = idx(i, j), idx(i + 1, j)
            g.append((a, a + m, b + m, b) if flip else (a, b, b + m, a + m))
    if not closed:
        for j in range(rows - 1):
            for i, flip in ((0, False), (cols - 1, True)):
                a, b = idx(i, j), idx(i, j + 1)
                g.append((a, a + m, b + m, b) if flip else (a, b, b + m, a + m))
    if turned:
        g[wall:] = [q[::-1] for q in g[wall:]]
    return Shape(np.concatenate((pts, back)), g, open=inside is not None)


def grid_normals(p, closed):
    if closed:
        du = np.roll(p, -1, axis=0) - np.roll(p, 1, axis=0)
    else:
        du = np.gradient(p, axis=0)
    dv = np.gradient(p, axis=1)
    n = np.cross(du, dv)
    return n / np.maximum(np.linalg.norm(n, axis=-1, keepdims=True), 1e-12)


def orb(rx, ry=None, rz=None, n=12, m=8):
    ry, rz = rx if ry is None else ry, rx if rz is None else rz
    v = [(0, -ry, 0)]
    for j in range(1, m):
        t = math.pi * j / m
        v += [(math.sin(2 * math.pi * i / n) * math.sin(t) * rx, -math.cos(t) * ry, math.cos(2 * math.pi * i / n) * math.sin(t) * rz) for i in range(n)]
    v.append((0, ry, 0))
    f = [(0, 1 + (i + 1) % n, 1 + i) for i in range(n)]
    for j in range(m - 2):
        a, b = 1 + j * n, 1 + (j + 1) * n
        f += [(a + i, a + (i + 1) % n, b + (i + 1) % n, b + i) for i in range(n)]
    a, top = 1 + (m - 2) * n, len(v) - 1
    f += [(a + i, a + (i + 1) % n, top) for i in range(n)]
    return Shape(v, f)


def gem(rx, ry, rz, n=8):
    """A faceted stone facing +z."""
    rows = [(1.0, 0.0), (0.72, 0.55), (0.45, 0.75)]
    v = [(0, 0, -rz * 0.4)]
    for k, z in rows:
        v += [(math.sin(2 * math.pi * i / n) * rx * k, math.cos(2 * math.pi * i / n) * ry * k, z * rz) for i in range(n)]
    f = [(0, 1 + i, 1 + (i + 1) % n) for i in range(n)]
    for j in range(2):
        a, b = 1 + j * n, 1 + (j + 1) * n
        f += [(a + i, b + i, b + (i + 1) % n, a + (i + 1) % n) for i in range(n)]
    f.append(tuple(1 + 2 * n + i for i in range(n)))
    return Shape(v, f)


def extrude(outline, depth, bevel=0.0):
    """A bevelled plate in the xy plane, facing +z and -z."""
    o = np.asarray(outline, dtype=float)
    n = len(o)
    if bevel > 0:
        a, b = o - np.roll(o, 1, axis=0), np.roll(o, -1, axis=0) - o
        a /= np.linalg.norm(a, axis=1, keepdims=True)
        b /= np.linalg.norm(b, axis=1, keepdims=True)
        area = 0.5 * np.sum(o[:, 0] * np.roll(o[:, 1], -1) - np.roll(o[:, 0], -1) * o[:, 1])
        inward = np.stack((-(a + b)[:, 1], (a + b)[:, 0]), axis=1) * np.sign(area)
        inward /= np.maximum(np.linalg.norm(inward, axis=1, keepdims=True), 1e-6)
        small = o + inward * bevel
        loops = [(small, -depth / 2), (o, -depth / 2 + bevel), (o, depth / 2 - bevel), (small, depth / 2)]
    else:
        loops = [(o, -depth / 2), (o, depth / 2)]
    v = np.concatenate([np.column_stack((q, np.full(n, z))) for q, z in loops])
    f = [tuple(range(n))[::-1], tuple((len(loops) - 1) * n + i for i in range(n))]
    for k in range(len(loops) - 1):
        f += [(k * n + i, k * n + (i + 1) % n, (k + 1) * n + (i + 1) % n, (k + 1) * n + i) for i in range(n)]
    return Shape(v, f)


def studs(points, normals, r, n=6, m=3, flat=0.6):
    out = []
    for p, d in zip(np.asarray(points, float), np.asarray(normals, float)):
        d = d / np.linalg.norm(d)
        s = np.cross((0, 1, 0) if abs(d[1]) < 0.9 else (1, 0, 0), d)
        s /= np.linalg.norm(s)
        basis = np.stack((s, d, np.cross(s, d)), axis=1)
        o = orb(r, r * flat, r, n, m)
        out.append(o.map(lambda v: v @ basis.T + p))
    return join(out)


# ---------------------------------------------------------------- sculpting with distance fields

class Clay:
    """Builds a sculpted form by blending primitives in a distance field, then skins it."""

    def __init__(self, low, high, step):
        self.low, self.step = np.array(low, float), step
        size = np.ceil((np.array(high, float) - self.low) / step).astype(int) + 1
        self.axes = [self.low[k] + step * np.arange(size[k]) for k in range(3)]
        self.x, self.y, self.z = np.meshgrid(*self.axes, indexing="ij")
        self.d = np.full(self.x.shape, 1.0)

    def ball(self, at, r, turn=None):
        """Distance to an ellipsoid of radii r."""
        r = np.broadcast_to(np.asarray(r, float), 3)
        q = [self.x - at[0], self.y - at[1], self.z - at[2]]
        if turn is not None:
            m = unity_euler(*turn).T
            q = [sum(m[i][k] * q[k] for k in range(3)) for i in range(3)]
        k0 = np.sqrt(sum((q[i] / r[i]) ** 2 for i in range(3)))
        k1 = np.sqrt(sum((q[i] / r[i] ** 2) ** 2 for i in range(3)))
        return k0 * (k0 - 1) / np.maximum(k1, 1e-9)

    def rod(self, a, b, ra, rb=None):
        a, b = np.array(a, float), np.array(b, float)
        rb = ra if rb is None else rb
        ab = b - a
        t = ((self.x - a[0]) * ab[0] + (self.y - a[1]) * ab[1] + (self.z - a[2]) * ab[2]) / max(np.dot(ab, ab), 1e-12)
        t = np.clip(t, 0, 1)
        return np.sqrt((self.x - a[0] - ab[0] * t) ** 2 + (self.y - a[1] - ab[1] * t) ** 2 + (self.z - a[2] - ab[2] * t) ** 2) - (ra + (rb - ra) * t)

    def path(self, points, radii):
        pts = np.asarray(points, float)
        r = spread(radii, len(pts))
        d = None
        for i in range(len(pts) - 1):
            s = self.rod(pts[i], pts[i + 1], r[i], r[i + 1])
            d = s if d is None else np.minimum(d, s)
        return d

    def add(self, d, k=0.01):
        h = np.clip(0.5 + 0.5 * (self.d - d) / k, 0, 1)
        self.d = self.d * (1 - h) + d * h - k * h * (1 - h)
        return self

    def cut(self, d, k=0.01):
        h = np.clip(0.5 - 0.5 * (self.d + d) / k, 0, 1)
        self.d = self.d * (1 - h) - d * h + k * h * (1 - h)
        return self

    def both(self, fn, k=0.01, cut=False):
        """fn(side) for the right (+1) and left (-1) of the face."""
        for s in (1, -1):
            (self.cut if cut else self.add)(fn(s), k)
        return self

    def front(self, x, y, lift=0.0):
        """The point of the surface seen from the front at x, y, raised by `lift`: where to lay trim or cracks."""
        i, j = (int(round((c - self.low[k]) / self.step)) for k, c in enumerate((x, y)))
        solid = np.nonzero(self.d[i, j] < 0)[0]
        return np.array((x, y, self.axes[2][solid[-1]] + self.step / 2 + lift))

    def skin(self, tris):
        """The surface reduced to `tris` triangles, keeping the full surface to take its shading from."""
        import openvdb
        grid = openvdb.FloatGrid(1.0)
        grid.copyFromArray(np.minimum(self.d, 1.0) / self.step)
        pts, quads = grid.convertToQuads(isovalue=0.0)
        full = Shape(np.asarray(pts) * self.step + self.low, np.asarray(quads).tolist())
        low = reduce(full, tris)
        low.detail = full
        return low


# ---------------------------------------------------------------- Blender operations on shapes

def to_object(shape, name="work"):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([TO_BLENDER @ Vector(p) for p in shape.v], [], [f[::-1] for f in shape.f])
    mesh.validate()
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=1e-6)
    if not shape.open:
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    return obj


def from_object(obj):
    dep = bpy.context.evaluated_depsgraph_get()
    mesh = obj.evaluated_get(dep).to_mesh()
    back = TO_BLENDER.inverted()
    out = Shape([back @ v.co for v in mesh.vertices], [tuple(p.vertices)[::-1] for p in mesh.polygons])
    obj.evaluated_get(dep).to_mesh_clear()
    return out


def discard(obj):
    mesh = obj.data
    bpy.data.objects.remove(obj)
    bpy.data.meshes.remove(mesh)


def modify(shape, kind, **settings):
    obj = to_object(shape)
    mod = obj.modifiers.new(kind, kind)
    for k, v in settings.items():
        setattr(mod, k, v)
    out = from_object(obj)
    discard(obj)
    out.detail, out.open = shape.detail, shape.open
    return out


def triangles(shape):
    return sum(len(f) - 2 for f in shape.f)


def reduce(shape, tris):
    have = triangles(shape)
    if have <= tris:
        return shape
    return modify(shape, "DECIMATE", ratio=tris / have, use_collapse_triangulate=True)


def refine(shape, levels=1):
    return modify(shape, "SUBSURF", levels=levels, render_levels=levels)


def bevel(shape, width, segments=1, angle=35):
    return modify(shape, "BEVEL", width=width, segments=segments, limit_method="ANGLE", angle_limit=math.radians(angle))


def nearest(points, cloud):
    """Index of the closest point of `cloud` for each of `points`."""
    from mathutils.kdtree import KDTree
    tree = KDTree(len(cloud))
    for i, p in enumerate(cloud):
        tree.insert(p, i)
    tree.balance()
    return np.array([tree.find(p)[1] for p in points])
