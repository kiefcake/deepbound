"""The Lantern Fisher: a drowned fisherman grown into an anglerfish, still in his oilskins, a ship's lantern for a lure."""
import math

import numpy as np

import forge as k
from figure import Figure

SKIN, BELLY, FIN = "4E5F57", "737C69", "2C4340"
OIL, OILDARK, WOOL = "64502A", "3A2D19", "262C2E"
IRON, RUST, WOOD, ROPE, NET = "4B4A4C", "7A4B2E", "5A4430", "8B7650", "6B6A55"
TOOTH, SHELL, PIT = "D6CDAE", "A39C8A", "0C1214"
LURE, EYE = "8CF2E0", "C8F5E8"

rad = np.radians


def make():
    f = Figure("LanternFisher", {
        "Stalk": ("Head", (0, 0.2, 0.06), (0, 0, 0)),
        "LanternHang": ("Stalk", (0, 0.5, 0.74), (0, 0, 0)),
        "Spots": ("Torso", (0, 0, 0), (0, 0, 0)),
        "FaceSpots": ("Head", (0, 0, 0), (0, 0, 0)),
    }, late=("Spots", "FaceSpots"))
    head(f)
    stalk(f)
    torso(f)
    coat(f)
    net(f)
    arms(f)
    legs(f)
    gaff(f)
    spots(f)
    return f


# ---------------------------------------------------------------- head

UPPER = np.array([(-0.185, -0.015, 0.06), (-0.16, 0.015, 0.19), (-0.085, 0.03, 0.275), (0, 0.035, 0.3), (0.085, 0.03, 0.275), (0.16, 0.015, 0.19), (0.185, -0.015, 0.06)])
LOWER = np.array([(-0.2, -0.05, 0.04), (-0.185, -0.15, 0.2), (-0.1, -0.185, 0.325), (0, -0.19, 0.36), (0.1, -0.185, 0.325), (0.185, -0.15, 0.2), (0.2, -0.05, 0.04)])


def head(f):
    c = k.Clay((-0.29, -0.33, -0.27), (0.29, 0.29, 0.44), 0.006)
    c.add(c.ball((0, 0.06, 0.0), (0.185, 0.155, 0.21)), 0.001)
    c.add(c.ball((0, 0.075, 0.15), (0.135, 0.075, 0.14)), 0.06)
    c.add(c.ball((0, -0.12, -0.02), (0.17, 0.13, 0.17)), 0.06)
    c.add(c.path(UPPER, [0.036, 0.034, 0.03, 0.032, 0.03, 0.034, 0.036]), 0.04)
    c.add(c.path(LOWER, [0.05, 0.044, 0.038, 0.042, 0.038, 0.044, 0.05]), 0.035)
    c.add(c.ball((0, -0.2, 0.14), (0.15, 0.075, 0.18)), 0.05)
    c.cut(c.ball((0, -0.062, 0.24), (0.148, 0.082, 0.22)), 0.02)
    # Heavy bone over small eyes, gill slits, and the dimpled hide of a deep fish.
    c.both(lambda s: c.path([(s * 0.035, 0.118, 0.262), (s * 0.105, 0.156, 0.2), (s * 0.165, 0.165, 0.12), (s * 0.19, 0.12, 0.03)], [0.012, 0.024, 0.026, 0.012]), 0.022)
    c.both(lambda s: c.ball((s * 0.135, 0.106, 0.185), 0.034), 0.01, cut=True)
    c.both(lambda s: c.path([(s * 0.12, 0.06, 0.2), (s * 0.19, 0.045, 0.1)], [0.014, 0.018]), 0.02)
    for i in range(3):
        c.both(lambda s: c.path([(s * 0.2, 0.05 - i * 0.012, -0.06 - i * 0.042), (s * 0.235, -0.05, -0.045 - i * 0.045), (s * 0.19, -0.14, -0.03 - i * 0.04)], [0.004, 0.01, 0.004]), 0.008, cut=True)
    c.both(lambda s: c.ball((s * 0.03, 0.105, 0.285), (0.012, 0.009, 0.02)), 0.006, cut=True)
    c.add(c.path([(0, 0.2, 0.16), (0, 0.235, 0.05), (0, 0.2, -0.1)], [0.012, 0.03, 0.02]), 0.04)
    # Warts and old scars break up the hide.
    warts = np.random.default_rng(31)
    for i in range(34):
        a, h = warts.random() * 2 * math.pi, warts.random()
        d = np.array((math.sin(a) * math.sqrt(1 - (0.9 * h) ** 2), 0.9 * h, math.cos(a) * math.sqrt(1 - (0.9 * h) ** 2)))
        c.add(c.ball(np.array((0, 0.06, 0)) + d * (0.184, 0.156, 0.212), 0.008 + 0.011 * warts.random()), 0.012)
    c.cut(c.path([(-0.1, 0.19, 0.12), (-0.06, 0.15, 0.225), (-0.075, 0.07, 0.275)], [0.003, 0.0075, 0.004]), 0.008)
    f.add("Head", "Face", "Skin", SKIN, c.skin(1700))
    crust = [(0.1, 0.205, -0.03, 0.03), (0.135, 0.175, -0.06, 0.022), (0.07, 0.215, -0.085, 0.024), (-0.13, 0.18, -0.02, 0.026), (-0.17, -0.2, 0.17, 0.022), (-0.15, -0.225, 0.12, 0.017), (0.19, -0.16, 0.16, 0.021)]
    f.add("Head", "Barnacles", "Bone", SHELL, *(barnacle((x, y, z), (x, y - 0.02, z - 0.02 if y > 0 else z - 0.05), r) for x, y, z, r in crust), angle=50)
    f.add("Head", "Throat", "Dark", PIT, k.orb(0.15, 0.08, 0.13, 12, 6).move(0, -0.062, 0.1))
    f.add("Head", "Tongue", "Skin", "4C262B", k.tube(k.smooth([(0, -0.12, 0.08), (0.01, -0.1, 0.2), (-0.012, -0.112, 0.3)], 6), (0.05, 0.045, 0.012), (0.02, 0.018, 0.006), 8, up=(0, 1, 0)))

    rng = np.random.default_rng(14)
    teeth = []
    low, high = k.smooth(LOWER, 60), k.smooth(UPPER, 60)
    for i, t in enumerate(np.linspace(0.13, 0.87, 13)):
        p = low[int(t * 59)]
        long = (0.075 if i % 2 else 0.15) * (0.85 + 0.3 * rng.random())
        out = p * (0.35, 0, 0.12)
        teeth.append(k.horn(k.smooth([p + (0, 0.018, 0), p + out * 0.25 + (0, long * 0.6, 0), p + out * -0.1 + (0, long, -0.03)], 5), 0.0125, 5, 0.8))
    for i, t in enumerate(np.linspace(0.16, 0.84, 12)):
        p = high[int(t * 59)]
        long = (0.055 if i % 2 else 0.115) * (0.85 + 0.3 * rng.random())
        teeth.append(k.horn(k.smooth([p + (0, -0.012, 0.004), p + (p[0] * 0.05, -long * 0.6, 0.008), p + (0, -long, -0.022)], 5), 0.011, 5, 0.8))
    f.add("Head", "Teeth", "Bone", TOOTH, *teeth, angle=60)
    for s, side in ((1, "R"), (-1, "L")):
        f.add("Head", "Eye" + side, "Glow", EYE, k.orb(0.0125, 0.0125, 0.0125, 8, 6).move(s * 0.13, 0.104, 0.166), glow=1.8)
    barbels = []
    for i, x in enumerate((-0.11, -0.05, 0.02, 0.085)):
        top = np.array((x, -0.245, 0.27 - abs(x) * 0.5))
        barbels.append(k.horn(k.smooth([top + (0, 0.02, 0), top + (0.01, -0.07, 0.02), top + (-0.01, -0.14 - 0.03 * (i % 2), 0.0)], 6), 0.0125, 5, blunt=0.15))
    f.add("Head", "Barbels", "Skin", BELLY, *barbels)
    for s in (1, -1):
        rays, web = fan([(s * 0.18, 0.09 - 0.045 * i, -0.11) for i in range(5)], [(s * (0.17 - 0.008 * i), 0.17 - 0.085 * i, -0.17) for i in range(5)])
        f.add("Head", "CheekRays", "Skin", SKIN, rays)
        f.add("Head", "CheekWeb", "Skin", FIN, web)


def barnacle(at, facing, size):
    d = np.array(facing, float) / np.linalg.norm(facing)
    s = np.cross((0, 1, 0), d)
    s /= np.linalg.norm(s)
    basis = np.stack((s, d, np.cross(s, d)), axis=1)
    cone = k.lathe([(size, -0.012), (size * 0.75, size * 0.8), (size * 0.42, size * 1.15), (size * 0.3, size * 0.6), (0, size * 0.5)], 7)
    return cone.map(lambda v: v @ basis.T + np.array(at))


def fan(roots, spans, r=0.009, scallop=0.72):
    """A fin: a ray from each root along its span, and a web that dips between them."""
    roots, spans = np.array(roots, float), np.array(spans, float)
    rays = k.join([k.horn([a, a + b * 0.55, a + b], r, 4, blunt=0.12) for a, b in zip(roots, spans)])
    n = len(roots)
    verts, faces = [], []
    for i in range(2 * n - 1):
        a, b = roots[i // 2], spans[i // 2]
        if i % 2:
            a, b = (a + roots[i // 2 + 1]) / 2, (b + spans[i // 2 + 1]) / 2 * scallop
        verts += [a, a + b * 0.5, a + b * 0.93]
    m = len(verts)
    for i in range(2 * n - 2):
        for j in range(2):
            faces.append((i * 3 + j, i * 3 + 3 + j, i * 3 + 4 + j, i * 3 + 1 + j))
    thin = np.cross(spans[0], roots[-1] - roots[0])
    thin = thin / np.linalg.norm(thin) * 0.0025
    v = np.concatenate((np.array(verts) + thin, np.array(verts) - thin))
    return rays, k.Shape(v, faces + [tuple(i + m for i in reversed(q)) for q in faces], open=True)


# ---------------------------------------------------------------- the lure

def stalk(f):
    path = k.smooth([(0, -0.03, 0), (0, 0.2, -0.05), (0, 0.5, 0.03), (0, 0.72, 0.27), (0, 0.76, 0.55), (0, 0.68, 0.74)], 26)
    swell = 1 + 0.32 * np.abs(np.sin(np.linspace(0, 1, 26) * np.pi * 8))
    f.add("Stalk", "StalkFlesh", "Skin", SKIN, k.tube(path, np.interp(np.linspace(0, 1, 26), (0, 0.15, 1), (0.045, 0.026, 0.013)) * swell, sides=6), angle=80)
    spines = [k.horn([path[i], path[i] + (0, 0.05, -0.035)], 0.008, 4) for i in (3, 6, 9, 12, 15)]
    f.add("Stalk", "StalkSpines", "Bone", TOOTH, *spines)
    tip = np.array((0, 0.68, 0.74)) - (0, 0.5, 0.74)
    rings = [k.tube(k.ring(0.019, 0.019, 0, 7), 0.0045, sides=4, closed=True).turn(90, 90 * (i % 2), 0).move(0, tip[1] - 0.012 - 0.027 * i, 0) for i in range(3)]
    iron = rings + [
        k.lathe([(0, 0.115), (0.016, 0.112), (0.02, 0.1), (0.036, 0.094), (0.082, 0.07), (0.092, 0.058), (0.086, 0.05), (0, 0.05)], 12),
        k.lathe([(0, -0.082), (0.06, -0.082), (0.09, -0.072), (0.09, -0.058), (0.074, -0.05), (0, -0.05)], 12)]
    for i in range(6):
        a = rad(i * 60 + 30)
        x, z = math.sin(a), math.cos(a)
        iron.append(k.tube([(x * 0.074, -0.056, z * 0.074), (x * 0.088, 0.0, z * 0.088), (x * 0.078, 0.055, z * 0.078)], 0.0065, sides=4))
    iron.append(k.tube(k.ring(0.089, 0.089, 0.0, 12), 0.005, sides=4, closed=True))
    f.add("LanternHang", "Cage", "Steel", RUST, *iron)
    f.add("LanternHang", "Lantern", "Glow", LURE, k.lathe([(0, -0.05), (0.052, -0.046), (0.068, -0.01), (0.062, 0.03), (0.03, 0.05), (0, 0.05)], 10), glow=1.6)
    # The flesh of the lure has grown down through the cap and round the bars.
    grown = [k.horn(k.smooth([(0.01, 0.125, 0.01), (0.05, 0.1, 0.05), (0.075, 0.03, 0.07), (0.05, -0.06, 0.085), (0.075, -0.13, 0.05)], 10), 0.0125, 5, blunt=0.15),
             k.horn(k.smooth([(-0.01, 0.125, 0), (-0.075, 0.085, 0.01), (-0.1, 0.0, -0.02), (-0.07, -0.1, -0.05)], 9), 0.0115, 5, blunt=0.15)]
    f.add("LanternHang", "LureFlesh", "Skin", SKIN, *grown)


# ---------------------------------------------------------------- body

def torso(f):
    c = k.Clay((-0.36, -0.06, -0.48), (0.36, 0.82, 0.28), 0.0085)
    c.add(c.path([(0, 0.0, 0), (0, 0.18, -0.01), (0, 0.4, -0.04)], [0.13, 0.135, 0.17]), 0.001)
    c.add(c.ball((0, 0.44, -0.18), (0.235, 0.27, 0.23), (-22, 0, 0)), 0.09)
    c.both(lambda s: c.ball((s * 0.17, 0.53, -0.02), (0.1, 0.09, 0.1)), 0.06)
    c.add(c.ball((0, 0.16, 0.07), (0.13, 0.12, 0.1)), 0.05)
    for i in range(5):
        y = 0.42 - i * 0.062
        c.both(lambda s: c.path([(s * 0.03, y, 0.15 - i * 0.004), (s * 0.12, y + 0.022, 0.115), (s * 0.19, y + 0.05, 0.02)], [0.007, 0.012, 0.008]), 0.02)
    for i in range(9):
        t = i / 8
        c.add(c.ball((0, 0.74 - 0.66 * t, -0.235 - 0.17 * math.sin(t * math.pi) ** 0.8), (0.032, 0.03, 0.032)), 0.025)
        if 1 < i < 7:
            c.both(lambda s: c.path([(s * 0.03, 0.72 - 0.62 * t, -0.24 - 0.165 * math.sin(t * math.pi)), (s * 0.15, 0.68 - 0.6 * t, -0.2 - 0.14 * math.sin(t * math.pi))], [0.014, 0.006]), 0.03)
    f.add("Torso", "Hide", "Skin", "5F6B5F", c.skin(1100))
    # The sail that split his coat down the back.
    at = [(0, 0.72, -0.24), (0, 0.63, -0.35), (0, 0.5, -0.405), (0, 0.36, -0.4), (0, 0.23, -0.34), (0, 0.13, -0.25)]
    reach = [(0, 0.24, -0.1), (0, 0.27, -0.2), (0, 0.2, -0.3), (0, 0.08, -0.29), (0, -0.02, -0.22), (0, -0.06, -0.13)]
    rays, web = fan(at, reach, 0.014)
    f.add("Torso", "SailRays", "Bone", SHELL, rays)
    f.add("Torso", "SailWeb", "Skin", FIN, web)
    rng = np.random.default_rng(5)
    shells = []
    for x, y, z in ((0.15, 0.62, -0.27), (0.19, 0.54, -0.3), (0.12, 0.52, -0.37), (-0.16, 0.6, -0.28), (-0.2, 0.48, -0.31), (0.2, 0.67, -0.17), (0.215, 0.44, -0.27), (-0.12, 0.67, -0.27), (-0.22, 0.6, -0.17)):
        shells.append(barnacle((x, y, z), (x, y - 0.44, z + 0.18), 0.026 + 0.022 * rng.random()))
    f.add("Torso", "Barnacles", "Bone", SHELL, *shells, angle=50)


def coat(f):
    """Oilskins: stiff, split up the back by the sail, hanging open in front."""
    def shoulders(u, v):
        a = rad(-152 + 304 * u + 0)
        r = np.interp(v, (0, 0.25, 0.6, 1), (0.155, 0.225, 0.262, 0.242))
        y = np.interp(v, (0, 0.25, 0.6, 1), (0.7, 0.655, 0.42, 0.05)) - 0.05 * np.clip(np.cos(a), 0, 1) * (v < 0.5)
        hump = 0.155 * np.clip(-np.cos(a), 0, 1) ** 0.8 * np.interp(v, (0, 0.3, 0.6, 1), (0.6, 1.0, 0.9, 0.0))
        crease = 0.008 * np.sin(a * 11 + v * 5) * v
        return np.stack((np.sin(a) * (r + crease), y, np.cos(a) * (r * 0.84 + crease) - hump), axis=-1)

    def half(s):
        # u 0 at the open front edge, 1 at the split over the spine
        fn = lambda u, v: shoulders(0.5 + s * (0.065 + 0.03 * v + (0.448 - 0.03 * v) * u), v)
        return k.sheet(fn, 13, 6, thick=0.012), fn

    halves = [half(s) for s in (1, -1)]
    f.add("Torso", "Coat", "Cloth", OIL, *(h for h, _ in halves), angle=60)
    v = np.linspace(0, 1, 9)
    f.add("Torso", "CoatEdge", "Cloth", OILDARK, *(k.tube(fn(np.zeros(9), v), 0.012, sides=4) for _, fn in halves), *(k.tube(fn(np.ones(9), v), 0.011, sides=4) for _, fn in halves))

    def collar(u, v):
        a = rad(62 + 236 * u)
        r = 0.165 + 0.085 * v
        rag = 0.03 * np.sin(u * 23) * (v > 0.99)
        return np.stack((np.sin(a) * r * 1.12, 0.665 + 0.13 * v * np.sin(np.pi * np.clip(u, 0.08, 0.92)) + rag, np.cos(a) * r - 0.05 - 0.09 * v), axis=-1)

    f.add("Torso", "Collar", "Cloth", OILDARK, k.sheet(collar, 18, 2, thick=0.012), angle=60)

    rng = np.random.default_rng(16)
    hem = rng.random(24)

    def tails(u, v):
        a = rad(30 + 300 * u)
        r = np.interp(v, (0, 0.3, 1), (0.2, 0.26, 0.36))
        fold = 0.024 * np.sin(a * 9 + 1.2 * np.sin(a * 4)) * v
        torn = 0.13 * np.interp(u, np.linspace(0, 1, 24), hem) * (v > 0.99)
        slit = 0.08 * np.exp(-((u - 0.5) / 0.03) ** 2) * v
        return np.stack((np.sin(a) * (r + fold), 0.06 - 0.74 * v + torn + slit * 2, np.cos(a) * (r + fold) * 0.86), axis=-1)

    f.add("Hips", "CoatTails", "Cloth", OIL, k.sheet(tails, 40, 5, thick=0.012), angle=70)
    f.add("Hips", "Belt", "Cloth", OILDARK, k.sheet(lambda u, v: np.stack((np.sin(2 * np.pi * u) * 0.212, 0.055 - 0.055 * v, np.cos(2 * np.pi * u) * 0.182), axis=-1), 18, 1, closed=True, thick=0.014))
    f.add("Hips", "Buckle", "Steel", RUST, k.tube([(-0.032, 0.05, 0.193), (0.032, 0.05, 0.193), (0.032, 0.0, 0.193), (-0.032, 0.0, 0.193)], 0.0075, sides=4, closed=True))
    # His catch, strung through the gills.
    for x, ang, long in ((-0.125, -36, 0.15), (-0.17, -54, 0.12), (-0.085, -22, 0.125)):
        fish = k.tube([(0, 0.0, 0), (0, -long * 0.18, 0), (0, -long * 0.5, 0), (0, -long * 0.85, 0), (0, -long, 0)], (0.008, 0.017, 0.02, 0.008, 0.005), (0.012, 0.03, 0.04, 0.013, 0.008), 6, up=(0, 0, 1))
        tail = k.extrude([(0, 0.02), (0.035, -0.045), (0, -0.025), (-0.035, -0.045)], 0.006).turn(0, 90, 0).move(0, -long, 0)
        place = lambda s: s.turn(0, ang + 70, 0).move(x * 1.45, -0.05, 0.21 - abs(x) * 0.55)
        f.add("Hips", "Catch", "Steel", "8C9A98", place(fish.scale(1.5)), place(tail.scale(1.5)))
        f.add("Hips", "CatchLine", "Cloth", ROPE, k.tube([(x * 1.3, 0.02, 0.19 - abs(x) * 0.4), (x * 1.45, -0.055, 0.21 - abs(x) * 0.55)], 0.005, sides=4))


def net(f):
    """A net thrown over the left shoulder, corks along its edge."""
    def lay(u, v):
        a = rad(-22 - 150 * u)
        r = np.interp(v, (0, 0.2, 0.5, 1), (0.19, 0.28, 0.335, 0.37))
        y = np.interp(v, (0, 0.2, 0.5, 1), (0.71, 0.675, 0.48, 0.02)) - 0.09 * np.sin(u * np.pi * 2.5) ** 2 * v
        hump = 0.14 * np.clip(-np.cos(a), 0, 1) * np.interp(v, (0, 0.5, 1), (0.7, 1.0, 0.4))
        return np.stack((np.sin(a) * r, y, np.cos(a) * r * 0.88 - hump), axis=-1)

    n, m = 8, 7
    cords = []
    for i in range(-m, n + 1):
        for lean in (1, -1):
            v = np.linspace(0, 1, m + 1)
            u = (i + v * m) / n if lean > 0 else 1 - (i + v * m) / n
            keep = (u >= -1e-6) & (u <= 1 + 1e-6)
            if keep.sum() > 1:
                cords.append(k.tube(lay(u[keep], v[keep]), 0.0062, sides=3))
    rim = np.linspace(0, 1, 15)
    f.add("Torso", "Net", "Cloth", NET, *cords, k.tube(lay(rim, np.ones(15)), 0.009, sides=4))
    corks = [k.orb(0.03, 0.022, 0.022, 7, 5).move(*lay(np.array([x]), np.array([1.0]))[0]) for x in np.linspace(0.06, 0.94, 6)]
    f.add("Torso", "Corks", "Wood", "9A6A42", *corks)


# ---------------------------------------------------------------- arms (modelled for the right side)

def arms(f):
    def sleeve(u, v):
        a = 2 * np.pi * u
        r = np.interp(v, (0, 0.18, 0.6, 1), (0.05, 0.092, 0.09, 0.112)) + 0.007 * np.sin(a * 5 + v * 9) * v
        torn = 0.05 * np.abs(np.sin(a * 2.5 + 0.7)) * (v > 0.99)
        return np.stack((np.sin(a) * r + 0.01, 0.05 - 0.36 * v + torn, np.cos(a) * r), axis=-1)

    f.both("Arm", "Sleeve", "Cloth", OIL, k.sheet(sleeve, 14, 4, closed=True, thick=0.012), angle=70)
    for side in ("R", "L"):
        c = k.Clay((-0.13, -0.79, -0.12), (0.13, -0.2, 0.14), 0.0058)
        c.add(c.path([(0.01, -0.24, 0), (0.014, -0.36, -0.006), (0.01, -0.46, 0.004), (0.004, -0.56, 0)], [0.046, 0.052, 0.045, 0.032]), 0.001)
        c.add(c.ball((0.014, -0.355, -0.035), (0.032, 0.04, 0.032)), 0.02)
        c.add(c.path([(0.025, -0.4, 0.034), (0.02, -0.54, 0.02)], [0.014, 0.008]), 0.02)
        if side == "R":
            c.add(c.ball((0.012, -0.6, 0), (0.028, 0.036, 0.046)), 0.02)
            for i in range(4):
                z = 0.04 - i * 0.027
                a = rad(np.array((70, 130, 200, 290)))
                c.add(c.path(np.stack((np.sin(a) * 0.036, -0.612 + np.cos(a) * 0.036, np.full(4, z)), axis=1), [0.013, 0.015, 0.012, 0.007]), 0.006)
            c.add(c.path([(0, -0.58, 0.04), (-0.034, -0.6, 0.056), (-0.036, -0.64, 0.04)], [0.014, 0.012, 0.006]), 0.01)
        else:
            c.add(c.ball((0.0, -0.6, 0), (0.024, 0.045, 0.045)), 0.02)
            for i in range(4):
                z = 0.036 - i * 0.025
                long = (0.13, 0.15, 0.145, 0.12)[i]
                c.add(c.path([(0.0, -0.625, z), (0.02, -0.63 - long * 0.5, z * 1.8), (-0.012, -0.63 - long, z * 2.3)], [0.013, 0.011, 0.004]), 0.008)
                if i:
                    c.add(c.ball((0.01, -0.665, (z * 1.6 + (z + 0.025) * 1.6) / 2), (0.006, 0.042, 0.022)), 0.008)
            c.add(c.path([(-0.004, -0.59, 0.035), (-0.02, -0.63, 0.082), (-0.03, -0.685, 0.095)], [0.014, 0.011, 0.004]), 0.01)
        flip = (lambda s: s) if side == "R" else (lambda s: s.mirror())
        f.add("Arm" + side, "Forearm", "Skin", SKIN, flip(c.skin(620 if side == "R" else 760)))
        rays, web = fan([(0.03, -0.33 - 0.045 * i, -0.04) for i in range(5)], [(0.05, 0.035 - 0.02 * i, -0.15 + 0.016 * i) for i in range(5)], 0.008)
        f.add("Arm" + side, "ArmRays", "Skin", BELLY, flip(rays))
        f.add("Arm" + side, "ArmWeb", "Skin", FIN, flip(web))
    coil = np.linspace(0, 1, 40)
    a = coil * 2 * np.pi * 5
    wound = np.stack((np.sin(a) * 0.06 + 0.004, -0.42 - 0.11 * coil, np.cos(a) * 0.056), axis=1)
    f.add("ArmL", "ReelLine", "Cloth", ROPE, k.tube(wound, 0.0095, sides=4), k.tube(k.smooth([wound[-1], wound[-1] + (-0.01, -0.12, 0.03), wound[-1] + (0.0, -0.26, 0.02)], 5), 0.007, sides=4))
    f.add("ArmL", "LineHook", "Steel", IRON, hook(0.055, 0.0075).move(*(wound[-1] + (0.0, -0.27, 0.02))))


def hook(size, r):
    """A barbed fish hook hanging from its eye."""
    a = rad(np.linspace(-90, 120, 8))
    bend = np.stack((size - np.cos(a + np.pi / 2 + rad(90)) * 0 - np.sin(a + np.pi) * -size, -size * 2.2 - np.cos(a) * size, 0 * a), axis=1)
    p = np.concatenate(([(0, 0.01, 0), (0, -size, 0)], bend))
    return k.join([k.tube(p, np.concatenate((np.full(len(p) - 2, r), [r * 0.8, r * 0.1])), sides=5),
                   k.horn([p[-3], p[-3] + (-size * 0.55, -size * 0.1, 0)], r * 0.8, 4)])


# ---------------------------------------------------------------- legs

def legs(f):
    def trouser(u, v):
        a = 2 * np.pi * u
        r = np.interp(v, (0, 0.3, 0.75, 1), (0.085, 0.1, 0.082, 0.1)) + 0.008 * np.sin(a * 5 + v * 8)
        torn = 0.05 * np.abs(np.sin(a * 2 + 1)) * (v > 0.99)
        return np.stack((np.sin(a) * r, 0.0 - 0.52 * v + torn, np.cos(a) * r - 0.012 * np.sin(v * np.pi) + 0.02 * np.exp(-((v - 0.8) / 0.12) ** 2)), axis=-1)

    f.both("Leg", "Trousers", "Cloth", WOOL, k.sheet(trouser, 14, 5, closed=True, thick=0.01, inside=(0, -0.3, 0)), angle=80)
    c = k.Clay((-0.16, -0.91, -0.12), (0.16, -0.38, 0.3), 0.007)
    c.add(c.path([(0, -0.42, 0.01), (0, -0.55, -0.012), (0, -0.7, -0.004), (0, -0.82, -0.01)], [0.05, 0.055, 0.036, 0.032]), 0.001)
    c.add(c.ball((0, -0.85, -0.02), (0.036, 0.028, 0.05)), 0.02)
    for x, z in ((-0.085, 0.2), (0, 0.245), (0.09, 0.2)):
        c.add(c.path([(x * 0.25, -0.838, 0.02), (x * 0.7, -0.845, z * 0.6), (x, -0.872, z)], [0.022, 0.015, 0.006]), 0.012)
    for x, z in ((-0.036, 0.13), (0.038, 0.13)):
        c.add(c.ball((x, -0.866, z - 0.02), (0.042, 0.007, 0.075)), 0.008)
    f.both("Leg", "Shin", "Skin", SKIN, c.skin(560))
    f.both("Leg", "Claws", "Bone", TOOTH, *(k.horn([(x, -0.868, z - 0.012), (x * 1.1, -0.862, z + 0.02), (x * 1.18, -0.877, z + 0.05)], 0.0095, 4) for x, z in ((-0.085, 0.2), (0, 0.245), (0.09, 0.2))))


# ---------------------------------------------------------------- the gaff

def gaff(f):
    f.add("Grip", "StaffPole", "Wood", WOOD, k.tube([(0, -0.62, 0), (0, -0.3, 0.004), (0, 0.2, -0.004), (0, 0.78, 0)], (0.021, 0.0225, 0.021, 0.019), sides=7))
    a = rad(np.linspace(0, 205, 10))
    bend = np.stack((0 * a, 0.96 + np.sin(a) * 0.12, -0.12 + np.cos(a) * 0.12), axis=1)
    iron = [k.lathe([(0.02, 0.7), (0.031, 0.705), (0.029, 0.8), (0.021, 0.83), (0.018, 0.83)], 8), k.tube([(0, 0.8, 0), (0, 0.96, 0)], 0.0175, sides=6),
            k.tube(bend, np.interp(np.linspace(0, 1, 10), (0, 0.75, 1), (0.0175, 0.014, 0.001)), sides=6),
            k.horn([(0, 0.92, 0.0), (0, 1.1, 0.03), (0, 1.27, 0.035)], 0.017, 6), k.horn([bend[7], bend[7] + (0, 0.02, 0.055)], 0.01, 4),
            k.lathe([(0, -0.67), (0.012, -0.655), (0.026, -0.63), (0.026, -0.58), (0.02, -0.575)], 8)]
    f.add("Grip", "StaffHook", "Steel", IRON, *iron)
    turns = np.linspace(0, 1, 36)
    wrap = lambda y0, y1, n: k.tube(np.stack((np.sin(turns * 2 * np.pi * n) * 0.024, y0 + (y1 - y0) * turns, np.cos(turns * 2 * np.pi * n) * 0.024), axis=1), 0.0075, sides=4)
    f.add("Grip", "StaffRope", "Cloth", ROPE, wrap(0.56, 0.69, 5))


# ---------------------------------------------------------------- the last phase: the lantern dies and he lights himself

def spots(f):
    lit = []
    for s in (1, -1):
        for i, t in enumerate(np.linspace(0, 1, 6)):
            p = np.array((s * (0.05 + 0.1 * math.sin(t * math.pi)), 0.42 - 0.36 * t, 0.168 - 0.02 * abs(t - 0.4)))
            lit.append(k.orb(0.013 - 0.004 * (i % 2), 0.013, 0.008, 6, 4).move(*p))
    f.add("Spots", "FlankLights", "Glow", LURE, *lit, glow=1.4)
    jaw = k.smooth(LOWER, 24)
    f.add("FaceSpots", "JawLights", "Glow", LURE, *(k.orb(0.0105, n=6, m=4).move(*(jaw[i] * (1.1, 1, 1.03) + (0, -0.022, 0.026))) for i in range(3, 22, 3)), glow=1.4)
