"""Mother Veyle: a tall nun in a winged cornette and a porcelain mask, carrying the mirror her convent lives in."""
import math

import numpy as np

import forge as k
from armour import mount
from cloth import drape
from figure import Figure

HABIT, VEIL, LINEN = "1D1A21", "141217", "CFC8B8"
MASK, BONE, INK = "D9CFBB", "B9AD94", "0E0C10"
GILT, SILVER, GLASS, DARK_GLASS, LIGHT = "A98440", "7E8AA6", "7585AD", "4A546E", "A9BCF5"

rad = np.radians


def make():
    f = Figure("MotherVeyle", {
        "VeilHang": ("Torso", (0, 0.64, -0.07), (0, 0, 0)),
        "Shards": ("Head", (0, 0.5, -0.04), (0, 0, 0)),
        "FaceCrack": ("Head", (0, 0, 0), (0, 0, 0)),
        "HandMirror": ("ArmL", (-0.05, -0.5, 0.2), (0, 0, 0)),
        "BrokenMirror": ("ArmL", (-0.05, -0.5, 0.2), (0, 0, 0)),
        "StaffLight": ("Grip", (0, 0, 0), (0, 0, 0)),
    }, late=("FaceCrack", "BrokenMirror"), early=("HandMirror",))
    head(f)
    cornette(f)
    shards(f)
    torso(f)
    habit(f)
    arms(f)
    mirror(f)
    monstrance(f)
    return f


# ---------------------------------------------------------------- head

def head(f):
    c = k.Clay((-0.11, -0.09, -0.06), (0.11, 0.24, 0.17), 0.0026)
    c.add(c.ball((0, 0.1, 0.022), (0.076, 0.112, 0.088)), 0.001)
    c.add(c.ball((0, 0.018, 0.058), (0.036, 0.034, 0.04)), 0.03)
    c.both(lambda s: c.path([(s * 0.008, 0.125, 0.112), (s * 0.034, 0.138, 0.104), (s * 0.06, 0.122, 0.078)], [0.004, 0.0065, 0.003]), 0.012)
    c.both(lambda s: c.ball((s * 0.031, 0.108, 0.108), (0.02, 0.012, 0.016), (0, s * 22, s * -8)), 0.008, cut=True)
    # Lids lowered in prayer, open by a slit.
    c.both(lambda s: c.ball((s * 0.0305, 0.107, 0.088), (0.0165, 0.0125, 0.0165)), 0.003)
    c.both(lambda s: c.path([(s * 0.0165, 0.1, 0.107), (s * 0.031, 0.0965, 0.108), (s * 0.045, 0.1015, 0.099)], 0.0024), 0.002, cut=True)
    c.add(c.path([(0, 0.128, 0.109), (0, 0.098, 0.121), (0, 0.075, 0.13), (0, 0.066, 0.122)], [0.0045, 0.0055, 0.0075, 0.005]), 0.008)
    c.both(lambda s: c.ball((s * 0.0085, 0.07, 0.117), (0.0055, 0.0045, 0.007)), 0.004)
    c.add(c.path([(-0.017, 0.0395, 0.106), (-0.006, 0.0445, 0.1145), (0, 0.0425, 0.1155), (0.006, 0.0445, 0.1145), (0.017, 0.0395, 0.106)], [0.002, 0.005, 0.0045, 0.005, 0.002]), 0.004)
    c.add(c.path([(-0.013, 0.0335, 0.107), (0, 0.031, 0.1135), (0.013, 0.0335, 0.107)], [0.0025, 0.0055, 0.0025]), 0.004)
    c.cut(c.path([(-0.018, 0.0365, 0.112), (0, 0.0375, 0.1205), (0.018, 0.0365, 0.112)], 0.0013), 0.0015)
    f.add("Head", "Mask", "Marble", MASK, c.skin(1150))
    for s, side in ((1, "R"), (-1, "L")):
        slit = k.smooth([(s * 0.0175, 0.0995, 0.1025), (s * 0.031, 0.096, 0.1058), (s * 0.044, 0.101, 0.0985)], 6)
        f.add("Head", "Eye" + side, "Glow", LIGHT, k.tube(slit, (0.001, 0.0032, 0.001), sides=4), glow=2.2)
        # Black tears that ran and dried on the glaze.
        for x, y, long in ((0.031, 0.093, 0.055), (0.04, 0.095, 0.034)):
            run = k.smooth([(s * x, y, 0.1055 - (x - 0.031) * 0.5), (s * (x + 0.003), y - long * 0.5, 0.098 - (x - 0.031) * 0.7), (s * (x + 0.001), y - long, 0.088 - (x - 0.031) * 0.5)], 6)
            f.add("Head", "Tears", "Dark", INK, k.tube(run, (0.0015, 0.0022, 0.0018, 0.003), sides=4))

    w = k.Clay((-0.2, -0.17, -0.18), (0.2, 0.3, 0.17), 0.0045)
    w.add(w.ball((0, 0.1, -0.012), (0.106, 0.142, 0.122)), 0.001)
    w.add(w.path([(0, 0.0, 0.005), (0, -0.12, 0.0)], [0.075, 0.105]), 0.04)
    for i in range(4):
        y = -0.015 - i * 0.027
        w.add(w.path([(-0.08 - i * 0.008, y + 0.035, 0.02), (-0.045, y - 0.006, 0.082 + i * 0.007), (0, y - 0.02, 0.098 + i * 0.008), (0.045, y - 0.006, 0.082 + i * 0.007), (0.08 + i * 0.008, y + 0.035, 0.02)], [0.004, 0.0075, 0.0085, 0.0075, 0.004]), 0.01)
    w.cut(w.ball((0, 0.09, 0.09), (0.069, 0.086, 0.085)), 0.006)
    w.cut(w.ball((0, 0.09, 0.02), (0.071, 0.108, 0.085)), 0.004)
    f.add("Head", "Wimple", "Cloth", LINEN, w.skin(900), angle=180)


RISE = np.array((0.262, 0.258, 0.243, 0.238, 0.262, 0.312, 0.366, 0.41, 0.438, 0.446, 0.434, 0.405, 0.365))


def cornette(f):
    """The great starched wings."""
    def wing(s):
        def fn(u, v):
            across = 2 * v - 1
            deep = np.interp(u, (0, 0.35, 0.8, 1), (0.155, 0.17, 0.115, 0.04))
            x = 0.0 + 0.46 * u ** 0.92
            y = np.interp(u, np.linspace(0, 1, 13), RISE) + across ** 2 * np.interp(u, (0, 0.2, 0.4, 1), (-0.05, -0.02, 0.05, 0.02))
            z = -0.01 + across * deep - 0.075 * u ** 1.5
            return np.stack((s * x, y, z), axis=-1)
        return fn

    parts, edge = [], []
    for s in (1, -1):
        fn = wing(s)
        parts.append(k.sheet(fn, 12, 8, thick=0.009))
        t = np.linspace(0, 1, 14)
        for v in (0.0, 1.0):
            edge.append(k.tube(fn(t, np.full(14, v)), 0.0065, sides=4))
    f.add("Head", "Cornette", "Cloth", "E2DCCE", *parts, angle=80)
    f.add("Head", "CornetteHem", "Cloth", LINEN, *edge)
    band = lambda u, v: np.stack((np.sin(2 * np.pi * u) * 0.112, 0.165 + 0.055 * v + 0.012 * np.cos(2 * np.pi * u), np.cos(2 * np.pi * u) * 0.126 - 0.012), axis=-1)
    f.add("Head", "Band", "Cloth", HABIT, k.sheet(band, 20, 1, closed=True, thick=0.006))
    f.add("Head", "BandPin", "Gold", GILT, k.tube([(0, 0.176, 0.122), (0, 0.232, 0.122)], 0.0055, sides=4), k.tube([(-0.019, 0.214, 0.122), (0.019, 0.214, 0.122)], 0.0055, sides=4))


def outline(w, h, seed):
    rng = np.random.default_rng(seed)
    o = np.array([(0, -h * 0.5), (w * 0.5, -h * 0.05), (w * 0.34, h * 0.36), (w * 0.02, h * 0.5), (-w * 0.42, h * 0.16)])
    return o * (1 + 0.24 * (rng.random((5, 2)) - 0.5))


def splinter(w, h, seed):
    """A blade of broken glass standing on its point, ground thin toward its edges."""
    return k.extrude(outline(w, h, seed), 0.014, 0.006)


def glint(w, h, seed):
    """The light caught along two broken edges of the same splinter."""
    o = np.column_stack((outline(w, h, seed), np.zeros(5)))
    return k.tube(o[[4, 0, 1]], (0.0012, 0.0034, 0.0012), sides=4)


def shards(f):
    glass, lit = [], []
    for i in range(9):
        size = (0.075, 0.24 if i % 3 == 0 else 0.15, i)
        place = lambda s, i=i: s.turn(0, 0, 9 - 5 * (i % 4)).move(0, 0.02 * (i % 2), 0.31).turn(0, i * 40, 0)
        glass.append(place(splinter(*size)))
        lit.append(place(glint(*size)))
    f.add("Shards", "Shard", "Steel", GLASS, *glass, angle=15)
    f.add("Shards", "ShardEdge", "Glow", LIGHT, *lit, glow=0.7)


# ---------------------------------------------------------------- body

def torso(f):
    def bodice(u, v):
        a = 2 * np.pi * u
        r = np.interp(v, (0, 0.12, 0.5, 0.8, 0.93, 1), (0.128, 0.13, 0.17, 0.186, 0.13, 0.085))
        bust = 0.022 * np.exp(-((v - 0.62) / 0.16) ** 2) * np.clip(np.cos(a), 0, 1) ** 2
        fold = 0.0045 * np.sin(a * 12)
        return np.stack((np.sin(a) * (r * 1.06 + fold), 0.62 * v, np.cos(a) * (r * 0.76 + bust + fold)), axis=-1)

    f.add("Torso", "Bodice", "Cloth", HABIT, k.sheet(bodice, 24, 7, closed=True, thick=0), angle=180)

    def bib(u, v):
        a = 2 * np.pi * u
        r = np.interp(v, (0, 0.3, 1), (0.1, 0.165, 0.255)) * (1 - 0.32 * v * np.clip(-np.cos(a) + 0.2, 0, 1))
        y = np.interp(v, (0, 0.3, 1), (0.63, 0.612, 0.5)) - 0.12 * np.clip(np.cos(a), 0, 1) ** 2 * v ** 1.5
        pleat = 0.004 * np.sin(a * 24) * v
        return np.stack((np.sin(a) * (r + pleat), y, np.cos(a) * (r * 0.78 + pleat) + 0.004), axis=-1)

    f.add("Torso", "Bib", "Cloth", LINEN, k.sheet(bib, 36, 4, closed=True, thick=0.01, inside=(0, 0.3, 0)), angle=80)
    u = np.linspace(0, 1, 36, endpoint=False)
    f.add("Torso", "BibHem", "Gold", GILT, k.tube(bib(u, np.ones(36)) * (1.008, 1, 1.008), 0.0055, sides=3, closed=True))
    # A looking-glass worn where the cross should be.
    f.add("Torso", "Reliquary", "Gold", GILT, k.tube(np.stack((np.sin(rad(np.arange(0, 360, 36))) * 0.034, np.cos(rad(np.arange(0, 360, 36))) * 0.043, np.zeros(10)), axis=1), 0.0085, sides=5, closed=True).turn(-12).move(0, 0.375, 0.226),
          *(k.horn([d * 0.04, d * (0.085 if i % 2 == 0 else 0.062)], 0.0075, 4).turn(-12).move(0, 0.375, 0.226) for i, d in enumerate(np.array((math.sin(a), math.cos(a), 0)) for a in rad(np.arange(0, 360, 45)))))
    f.add("Torso", "ReliquaryGlass", "Steel", DARK_GLASS, k.gem(0.028, 0.037, 0.012, 10).turn(-12).move(0, 0.375, 0.224), angle=15)
    f.add("Torso", "GemMount", "Gold", GILT, *mount((0, 0.44, 0.228), [(0, 0.418, 0.214), (0.022, 0.45, 0.18), (-0.022, 0.45, 0.18)]))
    outside, inside = drape(top_y=0.0, length=1.38, gather=(0.2, 0.13), cloth_width=1.35, tris=1000, seed=23, torn=0.05)
    f.add("VeilHang", "Veil", "Cloth", VEIL, outside, angle=180)
    f.add("VeilHang", "VeilLining", "Cloth", "2A2630", inside, angle=180)

    def crown(u, v):
        a = rad(75 + 210 * u)
        r = np.interp(v, (0, 0.5, 1), (0.112, 0.135, 0.205))
        y = np.interp(v, (0, 0.5, 1), (0.885, 0.76, 0.635))
        return np.stack((np.sin(a) * r, y + 0 * a, np.cos(a) * r * np.interp(v, (0, 1), (1.05, 0.7)) - np.interp(v, (0, 1), (0.02, 0.07))), axis=-1)

    f.add("Torso", "VeilNape", "Cloth", VEIL, k.sheet(crown, 14, 4, thick=0.01), angle=180)


def habit(f):
    rng = np.random.default_rng(19)
    hem = rng.random(30)

    def skirt(u, v):
        a = 2 * np.pi * u
        r = np.interp(v, (0, 0.1, 0.45, 0.8, 1), (0.128, 0.158, 0.205, 0.27, 0.35))
        fold = (np.sin(a * 12 + 1.1 * np.sin(a * 3)) * 0.024 + np.sin(a * 5 + 1) * 0.012) * v ** 0.7
        train = 0.2 * np.clip(-np.cos(a), 0, 1) ** 2 * v ** 4
        torn = 0.03 * np.interp(u, np.linspace(0, 1, 30), hem) * (v > 0.99)
        return np.stack((np.sin(a) * (r + fold), 0.02 - 0.93 * v + torn, np.cos(a) * (r + fold) * 0.9 - train), axis=-1)

    f.add("Hips", "Habit", "Cloth", HABIT, k.sheet(skirt, 60, 7, closed=True, thick=0.01, inside=(0, -0.4, 0)), angle=100)

    def panel(front):
        def fn(u, v):
            x = (2 * u - 1) * np.interp(v, (0, 1), (0.075, 0.105))
            z = np.interp(v, (0, 0.3, 0.55, 1), (0.158, 0.143, 0.2, 0.312)) + 0.02 * np.sin(v * 9 + u * 2) * v - 1.6 * x ** 2
            y = 0.33 - 1.08 * v + 0.02 * np.abs(np.sin(u * 9)) * (v > 0.99)
            return np.stack((x, y, z), axis=-1)
        return fn

    fn = panel(True)
    f.add("Hips", "Scapular", "Cloth", "34303B", k.sheet(fn, 5, 9, thick=0.01, inside=(0, -0.2, -1)), angle=100)
    v = np.linspace(0, 1, 14)
    trim = [k.tube(fn(np.full(14, u), v) + (0, 0, 0.004), 0.0055, sides=4) for u in (0.03, 0.97)]
    # Embroidery: a lancet window at the hem, a pane broken out of it.
    face = lambda u, w: fn(np.atleast_1d(np.array(u, float)), np.atleast_1d(np.array(w, float))) + (0, 0, 0.005)
    arch = [(0.2, 0.95), (0.2, 0.78), (0.32, 0.705), (0.5, 0.66), (0.68, 0.705), (0.8, 0.78), (0.8, 0.95)]
    trim.append(k.tube(face(*np.array(arch).T), 0.005, sides=4))
    trim.append(k.tube(face([0.5, 0.5], [0.66, 0.95]), 0.0045, sides=4))
    trim.append(k.tube(face([0.2, 0.5, 0.8], [0.84, 0.8, 0.84]), 0.0045, sides=4))
    f.add("Hips", "ScapularGilt", "Gold", GILT, *trim)
    f.add("Hips", "Belt", "Leather", "6A5038", k.tube(k.ring(0.142, 0.118, 0.045, 18), 0.0135, 0.009, sides=5, closed=True))
    beads = []
    for i in range(17):
        t = i / 16
        at = np.array((0.125 + 0.03 * math.sin(t * math.pi), 0.04 - 0.4 * math.sin(t * math.pi * 0.5) ** 1.2, 0.09 + 0.12 * t))
        beads.append(k.orb(0.0135 if i % 4 else 0.019, n=6, m=4).move(*at))
    f.add("Hips", "Rosary", "Bone", BONE, *beads)
    f.add("Hips", "RosaryGlass", "Steel", SILVER, splinter(0.05, 0.13, 77).move(0.125, -0.45, 0.222))


# ---------------------------------------------------------------- arms (modelled for the right side)

def arms(f):
    def sleeve(u, v):
        a = 2 * np.pi * u
        r = np.interp(v, (0, 0.12, 0.4, 1), (0.02, 0.058, 0.066, 0.13))
        fold = (np.sin(a * 6 + 3 * v) * 0.01 + np.sin(a * 3) * 0.006) * v
        hang = 0.2 * np.clip(-np.cos(a), 0, 1) ** 2 * np.clip(v - 0.4, 0, 1) / 0.6
        return np.stack((np.sin(a) * (r + fold), 0.02 - 0.45 * v - hang, np.cos(a) * (r + fold) - 0.03 * v), axis=-1)

    f.both("Arm", "Sleeve", "Cloth", HABIT, k.sheet(sleeve, 22, 6, closed=True, thick=0.009), angle=100)
    u = np.linspace(0, 1, 22, endpoint=False)
    f.both("Arm", "SleeveHem", "Cloth", LINEN, k.tube(sleeve(u, np.full(22, 1.0)), 0.009, sides=4, closed=True))
    under = k.lathe([(0.03, -0.26), (0.043, -0.3), (0.036, -0.45), (0.031, -0.545), (0.037, -0.552), (0.02, -0.55)], 9)
    f.both("Arm", "Undersleeve", "Cloth", LINEN, under)
    for side in ("R", "L"):
        c = k.Clay((-0.06, -0.72, -0.07), (0.07, -0.52, 0.09), 0.0038)
        c.add(c.path([(0, -0.53, 0), (0.004, -0.575, 0)], [0.021, 0.026]), 0.001)
        c.add(c.ball((0.012, -0.598, 0), (0.017, 0.032, 0.038)), 0.014)
        for i in range(4):
            z = 0.031 - i * 0.021
            a = rad(np.array((65, 110, 170, 230, 290)))
            c.add(c.path(np.stack((np.sin(a) * 0.03, -0.614 + np.cos(a) * 0.03, np.full(5, z)), axis=1), [0.009, 0.01, 0.0085, 0.008, 0.005]), 0.004)
        c.add(c.path([(-0.002, -0.572, 0.026), (-0.028, -0.594, 0.043), (-0.03, -0.628, 0.032)], [0.011, 0.009, 0.006]), 0.008)
        s = c.skin(420)
        f.add("Arm" + side, "Hand", "Skin", BONE, s if side == "R" else s.mirror())


# ---------------------------------------------------------------- the mirror

def lancet(w, h, n=14):
    """A pointed gothic arch, anticlockwise from the lower right."""
    rise = h * 0.42
    side = [(w * math.cos(t * math.pi / 2) ** 0.8, h / 2 - rise + rise * math.sin(t * math.pi / 2) ** 1.15) for t in np.linspace(0, 1, n // 2 + 1)]
    right = [(w, -h / 2)] + side
    return np.array(right + [(-x, y) for x, y in right[::-1][1:]])


def frame(broken):
    line = lancet(0.225, 0.98)
    if broken:
        line = line[:-6]
    p = np.column_stack((line, np.zeros(len(line))))
    p = k.smooth(p, 34) if broken else np.concatenate((k.smooth(p, 34), [(-0.13, -0.51, 0), (0, -0.53, 0), (0.13, -0.51, 0)]))
    gilt = [k.tube(p, 0.024, 0.02, 6, closed=not broken, up=(0, 0, 1)), k.tube(p * (0.88, 0.95, 1) + (0, 0, 0.014), 0.0085, sides=4, closed=not broken, up=(0, 0, 1))]
    for i in range(3, 32, 4):
        d = p[i] * (1, 0.45, 0)
        d = d / np.linalg.norm(d)
        up = np.array((0, 1, 0)) if p[i][1] < 0.25 else np.array((-d[1], d[0], 0)) * np.sign(-p[i][0] or 1)
        gilt.append(k.horn(k.smooth([p[i], p[i] + d * 0.034 + up * 0.012, p[i] + d * 0.038 + up * 0.045, p[i] + d * 0.02 + up * 0.058], 6), 0.0135, 4))
    if not broken:
        gilt += [k.horn([(0, 0.48, 0), (0, 0.6, 0.0), (0, 0.68, 0)], 0.022, 5), k.orb(0.021, 0.021, 0.021, 7, 5).move(0, 0.545, 0),
                 k.tube([(-0.034, 0.6, 0), (0.034, 0.6, 0)], 0.0085, sides=4)]
        for s in (1, -1):
            gilt.append(k.tube(k.smooth([(s * 0.225, -0.44, 0), (s * 0.27, -0.5, 0), (s * 0.25, -0.57, 0), (s * 0.2, -0.55, 0), (s * 0.215, -0.515, 0)], 9), np.linspace(0.019, 0.009, 9), sides=5))
    return gilt


def bow(x, y):
    """The glass is convex, as old mirrors were, so light grades across it instead of filling it flat."""
    return 0.034 * (1 - (x / 0.21) ** 2) * (1 - (y / 0.5) ** 2)


def mirror(f):
    f.add("HandMirror", "MirrorFrame", "Gold", GILT, *frame(False), angle=60)
    f.add("HandMirror", "MirrorBack", "Wood", "4A3626", k.extrude(lancet(0.215, 1.0), 0.014).move(0, -0.025, -0.014))
    # The glass, with a sister pressing against it from the other side.
    c = k.Clay((-0.21, -0.48, -0.04), (0.21, 0.48, 0.15), 0.0052)
    c.z = c.z - np.maximum(bow(c.x, c.y), 0)
    c.add(np.abs(c.z - 0.002) - 0.006, 0.001)
    c.add(c.ball((0, 0.165, 0.0), (0.068, 0.092, 0.075)), 0.045)
    c.add(c.ball((0, 0.09, 0.022), (0.036, 0.042, 0.04)), 0.02)
    c.both(lambda s: c.ball((s * 0.027, 0.182, 0.074), (0.0185, 0.015, 0.022)), 0.008, cut=True)
    c.add(c.path([(0, 0.2, 0.062), (0, 0.15, 0.084)], [0.006, 0.01]), 0.012)
    c.cut(c.ball((0, 0.108, 0.07), (0.0185, 0.031, 0.035)), 0.01)
    c.both(lambda s: c.ball((s * 0.105, 0.0, 0.004), (0.036, 0.043, 0.022)), 0.022)
    for i in range(4):
        def digit(s, i=i):
            a = rad(-24 + 15 * i) * s
            root = np.array((s * 0.105, 0.012, 0.012))
            d = np.array((math.sin(a), math.cos(a), 0))
            return c.path([root + d * 0.03, root + d * 0.068 + (0, 0, 0.008), root + d * (0.1 if i in (1, 2) else 0.088)], [0.0115, 0.011, 0.0095])
        c.both(digit, 0.01)
    c.both(lambda s: c.path([(s * 0.085, -0.012, 0.012), (s * 0.05, 0.012, 0.018), (s * 0.04, 0.034, 0.012)], [0.012, 0.0115, 0.0085]), 0.01)
    c.both(lambda s: c.path([(s * 0.108, -0.04, 0.0), (s * 0.118, -0.2, -0.006)], [0.026, 0.02]), 0.04)
    outline = lancet(0.208, 0.94)
    inside = np.full(c.x.shape, -1.0)
    for a, b in zip(outline, np.roll(outline, -1, axis=0)):
        n = np.array((b[1] - a[1], a[0] - b[0]))
        n = n / max(np.linalg.norm(n), 1e-9)
        inside = np.maximum(inside, (c.x - a[0]) * n[0] + (c.y - a[1]) * n[1])
    c.d = np.maximum(np.maximum(c.d, inside), -0.006 - c.z)
    f.add("HandMirror", "MirrorGlass", "Steel", DARK_GLASS, c.skin(1100))
    lines = (((0.04, -0.13), (0.1, -0.24), (0.16, -0.29)), ((0.04, -0.13), (-0.03, -0.27), (-0.04, -0.4)), ((0.04, -0.13), (-0.08, -0.15), (-0.165, -0.24)),
             ((0.1, -0.24), (0.09, -0.34), (0.13, -0.43)), ((0.055, 0.29), (0.03, 0.35), (0.05, 0.4)), ((0.055, 0.29), (0.12, 0.27), (0.16, 0.16)))
    cracks = []
    for a, b, c in np.array(lines):
        line = [a, (a + b) / 2, b, (b + c) / 2, c]
        cracks.append(k.tube([(x, y, 0.0115 + bow(x, y)) for x, y in line], (0.0036, 0.0032, 0.0026, 0.0018, 0.001), sides=3))
    f.add("HandMirror", "MirrorCracks", "Glow", LIGHT, *cracks, glow=0.7)

    f.add("BrokenMirror", "BrokenFrame", "Gold", GILT, *frame(True), angle=60)
    left = [((0.12, 0.26, 40 + i), lambda s, x=x, y=y, r=r: s.turn(0, 0, r).move(x, y, 0)) for i, (x, y, r) in enumerate(((0.15, -0.36, 60), (0.17, -0.12, 75), (0.15, 0.12, 105), (0.06, 0.34, 170)))]
    f.add("BrokenMirror", "BrokenGlass", "Steel", GLASS, *(place(splinter(*size)) for size, place in left), angle=15)
    f.add("BrokenMirror", "BrokenEdge", "Glow", LIGHT, *(place(glint(*size)) for size, place in left), glow=0.7)
    # The mask gives way from the left eye outward.
    skin = lambda x, y: (x, y, 0.022 + 0.091 * math.sqrt(max(0.05, 1 - (x / 0.078) ** 2 - ((y - 0.1) / 0.115) ** 2)))
    face = [k.tube([skin(*p) for p in line], (0.0035, 0.0028, 0.0012), sides=4) for line in
            (((-0.03, 0.12), (-0.012, 0.15), (0.012, 0.185)), ((-0.03, 0.12), (-0.05, 0.155), (-0.046, 0.18)), ((-0.034, 0.09), (-0.03, 0.06), (-0.012, 0.03), (-0.016, 0.01)),
             ((-0.03, 0.06), (-0.052, 0.05), (-0.06, 0.07)), ((-0.012, 0.15), (0.02, 0.15), (0.045, 0.165)))]
    f.add("FaceCrack", "Crack", "Glow", LIGHT, *face, glow=1.2)


# ---------------------------------------------------------------- the monstrance staff

def monstrance(f):
    f.add("Grip", "Staff", "Wood", "3A2B22", k.tube([(0, -0.72, 0), (0, 0.0, 0), (0, 0.66, 0)], (0.016, 0.0185, 0.0155), sides=7))
    gold = [k.lathe([(0, -0.78), (0.018, -0.76), (0.024, -0.72), (0.018, -0.7)], 7), k.lathe([(0.018, 0.6), (0.03, 0.615), (0.022, 0.64), (0.034, 0.665), (0.02, 0.695), (0.012, 0.72)], 8),
            k.lathe([(0.018, 0.14), (0.026, 0.15), (0.018, 0.165)], 7), k.lathe([(0.018, -0.17), (0.026, -0.16), (0.018, -0.145)], 7)]
    centre = np.array((0, 0.86, 0))
    a = rad(np.linspace(0, 360, 16, endpoint=False))
    gold.append(k.tube(np.stack((np.sin(a) * 0.112, 0.86 + np.cos(a) * 0.112, 0 * a), axis=1), 0.0145, 0.012, sides=5, closed=True, up=(0, 0, 1)))
    glass = []
    for i in range(13):
        t = rad(-150 + i * 25)
        d = np.array((math.sin(t), math.cos(t), 0))
        long = 0.17 if i % 2 == 0 else 0.1
        gold_ray = k.horn([centre + d * 0.115, centre + d * (0.115 + long * 0.55), centre + d * (0.115 + long)], 0.0145 if i % 2 == 0 else 0.0115, 4, 0.6)
        if i % 4 == 2:
            glass.append(splinter(0.05, 0.19, 60 + i).turn(0, 0, -math.degrees(t)).move(*(centre + d * 0.2)))
        else:
            gold.append(gold_ray)
    # Upright when the staff is levelled.
    f.add("Grip", "StaffSun", "Gold", GILT, *(s.turn(0, 90, 0) for s in gold))
    f.add("Grip", "StaffShards", "Steel", GLASS, *(s.turn(0, 90, 0) for s in glass))
    sides = [(lambda s, side=side: s.turn(0, side, 0).move(*centre)) for side in (90, -90)]
    f.add("Grip", "StaffGlass", "Steel", DARK_GLASS, *(place(k.gem(0.098, 0.098, 0.03, 12)) for place in sides), angle=15)
    # On its own pivot: a glow part on Grip takes the rig's glow colour, which burns a face this large out to white.
    star = [k.horn([(0, 0, 0.026), (math.sin(t) * n * 0.6, math.cos(t) * n * 0.6, 0.024), (math.sin(t) * n, math.cos(t) * n, 0.014)], 0.0075, 4) for t, n in ((rad(45 * i), 0.082 if i % 2 == 0 else 0.045) for i in range(8))]
    f.add("StaffLight", "StaffStar", "Glow", LIGHT, *(place(s) for place in sides for s in star), glow=0.7)
