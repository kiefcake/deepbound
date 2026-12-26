"""Cloth draped by Blender's solver, so folds fall the way heavy cloth does."""
import hashlib
import math
import tempfile
from pathlib import Path

import bpy
import numpy as np

import forge as k


def drape(**how):
    """Runs `simulate`, or takes the last result for the same settings and code from the temp folder: it is the slow
    step of a build."""
    recipe = repr(sorted(how.items())) + Path(__file__).read_text() + bpy.app.version_string
    kept = Path(tempfile.gettempdir()) / ("deepbound_cloth_%s.npz" % hashlib.sha1(recipe.encode()).hexdigest()[:16])
    tris = how.pop("tris")
    if not kept.exists():
        p, n = simulate(**how)
        np.savez(kept, p=p, n=n)
    grid = np.load(kept)
    return shell(grid["p"], grid["n"], tris)


def simulate(top_y, length, gather, cloth_width, seed, frames=70, nu=56, nv=64, torn=0.07, colliders=()):
    """A cloak hung behind the shoulders. `gather` is the half ellipse (across, back) its top edge is pinned to;
    `cloth_width` metres of cloth are gathered into it, which is what makes the folds. Returns the hung
    grid and its normals."""
    rng = np.random.default_rng(seed)
    u = np.linspace(0, 1, nu + 1)
    a = np.radians(80 + 200 * u)
    edge = np.stack((np.sin(a) * gather[0], np.full(nu + 1, top_y), np.cos(a) * gather[1]), axis=1)
    arc = np.sum(np.linalg.norm(np.diff(edge, axis=0), axis=1))
    spare = max(cloth_width / arc, 1.0)
    pleat = math.sqrt(spare ** 2 - 1) * arc / (2 * math.pi * 9) * 0.8
    verts, faces = [], []
    phase = rng.random(4) * 6
    for i in range(nu + 1):
        out = np.array((edge[i][0] / gather[0], 0, edge[i][2] / gather[1]))
        out /= max(np.linalg.norm(out), 1e-6)
        wave = pleat * (math.sin(u[i] * 9 * 2 * math.pi + phase[0]) + 0.5 * math.sin(u[i] * 5 * 2 * math.pi + phase[1]))
        for j in range(nv + 1):
            t = j / nv
            flare = 0.24 * t
            verts.append(edge[i] + out * (flare + wave * min(1, t * 4)) + np.array((0, -length * t, 0)))
    for i in range(nu):
        for j in range(nv):
            q = i * (nv + 1) + j
            faces.append((q, q + nv + 1, q + nv + 2, q + 1))
    obj = k.to_object(k.Shape(verts, faces), "cloak")
    pins = obj.vertex_groups.new(name="pins")
    pins.add([i * (nv + 1) for i in range(nu + 1)], 1.0, "REPLACE")
    solids = []
    for shape in colliders:
        s = k.to_object(shape, "solid")
        s.modifiers.new("Collision", "COLLISION")
        s.collision.thickness_outer = 0.012
        solids.append(s)
    mod = obj.modifiers.new("Cloth", "CLOTH")
    c = mod.settings
    c.quality = 6
    c.mass = 0.6
    c.tension_stiffness = c.compression_stiffness = 30
    c.bending_stiffness = 0.6
    c.air_damping = 2.0
    c.vertex_group_mass = "pins"
    mod.collision_settings.use_collision = bool(solids)
    mod.collision_settings.use_self_collision = False
    mod.point_cache.frame_start, mod.point_cache.frame_end = 1, frames
    scene = bpy.context.scene
    for fr in range(1, frames + 1):
        scene.frame_set(fr)
    hung = k.from_object(obj)
    for o in [obj] + solids:
        k.discard(o)
    scene.frame_set(1)

    p = hung.v.reshape(nu + 1, nv + 1, 3)
    bite = np.convolve(rng.random(nu + 7), (0.25, 0.5, 0.25), "same")[3:nu + 4] * torn + torn * 0.8 * (rng.random(nu + 1) > 0.86)
    for i in range(nu + 1):
        for j in range(nv + 1):
            t = j / nv
            if t > 0.8:
                p[i, j] = p[i, j] + (0, bite[i] * length * ((t - 0.8) / 0.2) ** 2, 0)
    n = k.grid_normals(p, False)
    if np.sum(n[:, nv // 2] * (p[:, nv // 2] * (1, 0, 1))) < 0:
        n = -n
    return p, n


def shell(p, n, tris, thick=0.012):
    """Splits a hung grid into an outer face, which carries the hem, and a lining. The lining is the same reduced surface
    pushed in, so the two never cross."""
    rows, cols = p.shape[:2]
    faces = [(i * cols + j, (i + 1) * cols + j, (i + 1) * cols + j + 1, i * cols + j + 1) for i in range(rows - 1) for j in range(cols - 1)]
    pts, nor = p.reshape(-1, 3), n.reshape(-1, 3)
    a, b, c = faces[len(faces) // 2][:3]
    if np.dot(np.cross(pts[b] - pts[a], pts[c] - pts[a]), nor[a]) < 0:
        faces = [q[::-1] for q in faces]
    lean = k.reduce(k.Shape(pts, faces, open=True), tris // 2)
    back = lean.v - nor[k.nearest(lean.v, pts)] * thick
    m = len(lean.v)
    used = {(q[i], q[(i + 1) % len(q)]) for q in lean.f for i in range(len(q))}
    hem = [(y, x, x + m, y + m) for x, y in used if (y, x) not in used]
    outside = k.Shape(np.concatenate((lean.v, back)), lean.f + hem, open=True)
    inside = k.Shape(back, [q[::-1] for q in lean.f], open=True)
    return outside, inside
