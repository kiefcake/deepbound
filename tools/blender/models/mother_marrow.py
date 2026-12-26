"""Mother Marrow: a hunched crone who knits shawls from sinew and children from bones."""
import math

import numpy as np

import forge as k
from armour import mount
from figure import Figure

BONE, OLD, TOOTH = "CDBE9E", "94835F", "D8CBA8"
SKIN, HAIR = "9C8B74", "8E877B"
WOOL, ROBE, HOOD = "8A785C", "2B2420", "382D26"
SINEW, WICKER, LINEN = "7E2620", "4A3524", "A8987A"
PIT, LIGHT, RAW = "120D0B", "F2E0B2", "FF6B4D"

rad = np.radians


def make():
    f = Figure("MotherMarrow", {
        "Locks": ("Head", (0, 0, 0), (0, 0, 0)),
        "Hands": ("Head", (0, 0.1, -0.1), (-12, 0, 0)),
        "Shawl": ("Torso", (0, 0, 0), (0, 0, 0)),
        "BoneBasket": ("Torso", (0, 0.1, -0.27), (-14, 0, 0)),
        "Unknit": ("Torso", (0, 0, 0), (0, 0, 0)),
        "NeedleClawsR": ("ArmR", (0, -0.6, 0.02), (0, 0, 0)),
        "NeedleClawsL": ("ArmL", (0, -0.6, 0.02), (0, 0, 0)),
    }, late=("Unknit", "NeedleClawsR", "NeedleClawsL"), early=("Shawl", "BoneBasket"))
    head(f)
    hands(f)
    torso(f)
    shawl(f)
    basket(f)
    cradle(f)
    robe(f)
    arms(f)
    needles(f)
    unknit(f)
    return f


# ---------------------------------------------------------------- head, thrust forward from the hunch

def head(f):
    c = k.Clay((-0.13, -0.13, -0.12), (0.13, 0.25, 0.22), 0.0028)
    c.add(c.ball((0, 0.12, 0.035), (0.082, 0.085, 0.096)), 0.001)
    c.add(c.ball((0, 0.045, 0.085), (0.055, 0.075, 0.062)), 0.03)
    c.both(lambda s: c.path([(s * 0.06, 0.04, 0.045), (s * 0.046, -0.022, 0.08), (s * 0.02, -0.05, 0.128), (0, -0.054, 0.138)], [0.014, 0.014, 0.012, 0.014]), 0.016)
    c.both(lambda s: c.ball((s * 0.052, 0.052, 0.118), (0.021, 0.012, 0.024), (0, s * 35, s * -10)), 0.014)
    c.both(lambda s: c.path([(s * 0.004, 0.112, 0.146), (s * 0.035, 0.124, 0.142), (s * 0.07, 0.092, 0.104)], [0.008, 0.011, 0.007]), 0.012)
    c.both(lambda s: c.ball((s * 0.035, 0.083, 0.146), (0.0245, 0.0235, 0.034)), 0.007, cut=True)
    c.both(lambda s: c.ball((s * 0.07, 0.008, 0.108), (0.021, 0.03, 0.034)), 0.016, cut=True)
    # A nose worn down to a hooked stub, and a mouth sewn shut from cheek to cheek.
    c.add(c.path([(0, 0.098, 0.15), (0, 0.072, 0.172), (0, 0.046, 0.186), (0, 0.032, 0.174)], [0.007, 0.0085, 0.0095, 0.006]), 0.008)
    c.both(lambda s: c.path([(s * 0.014, 0.038, 0.16), (s * 0.032, 0.012, 0.146), (s * 0.038, -0.016, 0.13)], [0.004, 0.0055, 0.004]), 0.01)
    lip = [(-0.043, 0.004, 0.118), (-0.022, -0.006, 0.147), (0, -0.009, 0.155), (0.022, -0.006, 0.147), (0.043, 0.004, 0.118)]
    c.add(c.path(np.array(lip) + (0, 0.0075, -0.002), 0.0055), 0.007)
    c.add(c.path(np.array(lip) - (0, 0.0075, 0.003), 0.0055), 0.007)
    c.cut(c.path(np.array(lip) + (0, 0, 0.004), 0.0035), 0.003)
    c.add(c.rod((0, -0.13, -0.03), (0, 0.02, 0.03), 0.04), 0.02)
    c.both(lambda s: c.rod((s * 0.05, 0.02, 0.03), (s * 0.016, -0.12, 0.02), 0.01), 0.012)
    f.add("Head", "Face", "Bone", SKIN, c.skin(1000))
    f.add("Head", "Pits", "Dark", PIT, *(k.orb(0.021, 0.0205, 0.012, 9, 5).move(s * 0.035, 0.083, 0.121) for s in (1, -1)))
    f.add("Head", "Eyes", "Glow", LIGHT, *(k.orb(0.0085, 0.0085, 0.006, 7, 5).move(s * 0.034, 0.081, 0.134) for s in (1, -1)), glow=2.0)
    mouth = k.smooth(lip, 8)
    sewn = [k.tube([(p[0] + d, p[1] + 0.017, p[2] + 0.0045), (p[0], p[1], p[2] + 0.0115), (p[0] - d, p[1] - 0.018, p[2] + 0.0025)], 0.0026, sides=4) for i, p in enumerate(mouth) for d in ((0.004 if i % 2 else -0.004),)]
    f.add("Head", "Stitches", "Cloth", SINEW, *sewn)

    h = k.Clay((-0.22, -0.18, -0.26), (0.22, 0.34, 0.24), 0.005)
    h.add(h.ball((0, 0.1, 0.012), (0.132, 0.16, 0.185)), 0.001)
    h.add(h.path([(0, 0.17, -0.05), (0, 0.2, -0.13), (0, 0.185, -0.2)], [0.085, 0.05, 0.016]), 0.05)
    h.add(h.ball((0, -0.09, -0.02), (0.165, 0.09, 0.15)), 0.05)
    h.add(h.path([(-0.105, -0.05, 0.1), (-0.122, 0.09, 0.13), (-0.075, 0.215, 0.125), (0, 0.256, 0.128), (0.075, 0.215, 0.125), (0.122, 0.09, 0.13), (0.105, -0.05, 0.1)], [0.014, 0.016, 0.015, 0.018, 0.015, 0.016, 0.014]), 0.03)
    for y, z, r in ((0.02, -0.12, 0.011), (0.09, -0.15, 0.01), (-0.05, -0.1, 0.012)):
        h.both(lambda s: h.path([(s * 0.13, y + 0.1, z + 0.14), (s * 0.115, y + 0.03, z + 0.05), (s * 0.03, y - 0.03, z - 0.02)], [0.004, r, 0.004]), 0.02)
    h.cut(h.ball((0, 0.08, 0.05), (0.106, 0.142, 0.135)), 0.012)
    h.cut(h.ball((0, 0.05, 0.235), (0.1, 0.17, 0.13)), 0.014)
    h.cut(h.rod((0, -0.25, 0), (0, 0.0, 0.03), 0.098), 0.012)
    f.add("Head", "Hood", "Cloth", HOOD, h.skin(900), angle=180)

    rng = np.random.default_rng(6)
    strands = []
    for s in (1, -1):
        for i in range(4):
            a = 0.082 - i * 0.012
            drop = 0.42 + 0.16 * rng.random() - i * 0.05
            sway = 0.03 * (rng.random() - 0.5)
            strands.append(lock([(s * a, 0.14 - i * 0.008, 0.11 + i * 0.008), (s * (a + 0.008) + sway * 0.4, 0.03, 0.15 + i * 0.005), (s * (a + 0.012) - sway * 0.5, -0.06, 0.22), (s * (a + 0.026) + sway, -0.17, 0.318), (s * (a + 0.012) - sway, 0.08 - drop, 0.352)], 0.0085 - i * 0.001, 0.006))
    f.add("Locks", "Hair", "Cloth", HAIR, *strands, angle=80)
    beads = [knuckle(0.02).turn(8, 30 * s, 6 * s).move(s * 0.104, -0.2, 0.33) for s in (1, -1)]
    f.add("Locks", "HairBones", "Bone", BONE, *beads)


def lock(points, width, depth, n=8):
    p = k.smooth(points, n)
    w = width * np.interp(np.linspace(0, 1, n), (0, 0.3, 0.75, 1), (0.8, 1, 0.7, 0.05))
    return k.tube(p, w, w * depth / width, 4, up=(0.3, 0, 1))


def knuckle(r):
    """A small finger bone, strung lengthways."""
    return k.tube([(0, -r * 1.5, 0), (0, -r, 0), (0, 0, 0), (0, r, 0), (0, r * 1.5, 0)], (r * 0.5, r * 0.75, r * 0.4, r * 0.7, r * 0.4), sides=5)


# ---------------------------------------------------------------- the two dead hands that hold her head

def finger(root, direction, length, r, curl):
    """Three phalanges with swollen joints and a nail, curling forward over the hood."""
    d = np.array(direction, float)
    d /= np.linalg.norm(d)
    fwd = np.array((0, 0, 1.0))
    p, at = [], np.array(root, float)
    radii = []
    for i, share in enumerate((0.42, 0.31, 0.27)):
        step = d * length * share
        end = i == 2
        p += [at, at + step * 0.12, at + step * 0.5, at + step * 0.88]
        w = r * (1 - 0.16 * i)
        radii += [w * 0.85, w, w * 0.6, w * (0.55 if end else 0.92)]
        at = at + step
        d = d + fwd * curl * (0.6 + 0.5 * i)
        d /= np.linalg.norm(d)
    return k.tube(np.array(p + [at]), radii + [r * 0.1], sides=5)


def hands(f):
    out, old = [], []
    for s in (1, -1):
        palm = np.array((s * 0.075, 0.0, -0.045))
        for i, (ang, long) in enumerate(((10, 0.36), (27, 0.4), (44, 0.37), (62, 0.29))):
            t = rad(ang) * s
            d = np.array((math.sin(t), math.cos(t), -0.16))
            base = palm + d * 0.1
            old.append(k.tube([palm + d * 0.01 + (0, 0, 0.004 * i), palm + d * 0.055, base], (0.014, 0.0095, 0.0155), sides=5))
            out.append(finger(base, d, long, 0.0215, 0.24))
        t = rad(100) * s
        d = np.array((math.sin(t), math.cos(t), 0.25))
        out.append(finger(palm + d * 0.045, d, 0.21, 0.0215, 0.45))
        old.append(k.tube([palm, palm + d * 0.05], (0.014, 0.017), sides=5))
        old.append(k.orb(0.034, 0.026, 0.018, 7, 5).move(*palm))
        old.append(k.tube([palm, palm + (-s * 0.012, -0.1, 0.012), palm + (-s * 0.018, -0.24, 0.02)], (0.022, 0.014, 0.018), sides=6))
        old.append(k.tube([palm + (s * 0.014, 0, 0), palm + (s * 0.012, -0.1, 0.0), palm + (0, -0.24, 0.0)], (0.014, 0.01, 0.014), sides=5))
        for y in (-0.045, -0.06, -0.075):
            f.add("Hands", "Binding", "Cloth", SINEW, k.tube(k.ring(0.029, 0.026, y, 7) + (palm[0] - s * 0.002, 0, palm[2] + 0.004), 0.0065, sides=4, closed=True).turn(0, 0, s * 4))
    f.add("Hands", "Fingers", "Bone", BONE, *out, angle=60, tris=1000)
    f.add("Hands", "Palms", "Bone", OLD, *old, angle=60)


# ---------------------------------------------------------------- torso and shawl

def torso(f):
    def bodice(u, v):
        a, y = 2 * np.pi * u, 0.0 + 0.6 * v
        r = np.interp(v, (0, 0.3, 0.7, 0.92, 1), (0.158, 0.17, 0.2, 0.15, 0.09))
        fold = 0.006 * np.sin(a * 9 + 2 * v)
        hump = 0.075 * np.exp(-((v - 0.72) / 0.22) ** 2) * np.clip(-np.cos(a), 0, 1)
        return np.stack((np.sin(a) * (r + fold), y, np.cos(a) * (r * 0.78 + fold + hump)), axis=-1)

    f.add("Torso", "Bodice", "Cloth", ROBE, k.sheet(bodice, 24, 7, closed=True, thick=0), angle=180)
    cord = [k.tube(k.ring(0.168, 0.134, y, 18), 0.0085, sides=5, closed=True) for y in (0.03, 0.048)]
    for x, long in ((0.05, 0.42), (0.075, 0.34)):
        cord.append(k.tube(k.smooth([(x, 0.03, 0.137), (x + 0.012, -0.12, 0.222), (x, -long, 0.305)], 7), 0.0075, sides=5))
    f.add("Hips", "Girdle", "Cloth", SINEW, *cord, tris=300)
    hung = [knuckle(0.026).turn(-18, 20, 0).move(0.05, -0.43, 0.314), knuckle(0.026).turn(-18, -30, 0).move(0.075, -0.35, 0.294), knuckle(0.02).turn(-20, 60, 0).move(0.057, -0.2, 0.25)]
    f.add("Hips", "GirdleBones", "Bone", BONE, *hung)


def knit(profile, start, sweep, ribs, depth, dip, squash=0.86):
    """Chunky cable knitting: rounded ribs that lean one way and back again, longest where `dip` says."""
    prof = np.array(profile, float)

    def fn(u, v):
        a = rad(start + sweep * u)
        r, y = np.interp(v, np.linspace(0, 1, len(prof)), prof[:, 0]), np.interp(v, np.linspace(0, 1, len(prof)), prof[:, 1])
        twist = 0.5 * np.sin(v * np.pi * 3)
        rib = np.abs(np.sin((u * ribs + twist * 0.5) * np.pi))
        r = r + depth * rib * np.clip(v * 4, 0.3, 1) + 0.03 * np.exp(-((np.cos(a) + 1) / 0.5) ** 2) * (1 - v)
        return np.stack((np.sin(a) * r * (1 + 0.16 * np.sin(v * np.pi * 0.8)), y - dip(a) * v ** 2, np.cos(a) * r * squash), axis=-1)
    return fn


def parted(p):
    near = np.exp(-(p[..., 0] ** 2 + (p[..., 1] - 0.44) ** 2) / 0.06 ** 2) * (p[..., 2] > 0)
    return p - near[..., None] * (0, 0, 0.055)


def shawl(f):
    over = knit([(0.11, 0.645), (0.17, 0.61), (0.25, 0.54), (0.292, 0.43), (0.318, 0.31)], 0, 360, 18, 0.034, lambda a: 0.075 * np.cos(a * 2) + 0.035 * np.cos(a * 9))
    # The knit parts round the gem that finger bones hold out from her breast.
    whole = over
    over = lambda u, v: parted(whole(u, v))
    under = knit([(0.24, 0.44), (0.296, 0.28), (0.345, 0.15)], 0, 360, 18, 0.034, lambda a: 0.08 * np.cos(a * 2 + 0.3) + 0.04 * np.sin(a * 9))
    f.add("Shawl", "Knit", "Cloth", WOOL, k.sheet(over, 72, 6, closed=True, thick=0.014, inside=(0, 0.3, 0)), angle=50)
    f.add("Shawl", "KnitUnder", "Cloth", "66563F", k.sheet(under, 72, 2, closed=True, thick=0.014, inside=(0, 0.2, 0)), angle=50)
    u = np.linspace(0, 1, 72, endpoint=False)
    f.add("Shawl", "RedRow", "Cloth", SINEW, *(k.tube(over(u, np.full(72, v)) * (1.01, 1, 1.01), 0.008, sides=3, closed=True) for v in (0.97, 0.78)), tris=560)
    rng = np.random.default_rng(8)
    fringe, bones = [], []
    for i in range(22):
        top = under(np.array([(i + 0.5) / 22]), np.array([0.98]))[0]
        out = top * (1, 0, 1) / np.linalg.norm(top * (1, 0, 1))
        long = 0.09 + 0.12 * rng.random()
        end = top + (0, -long, 0) + out * 0.02
        fringe.append(k.tube([top, (top + end) / 2 + out * 0.016, end], (0.0085, 0.0065, 0.0035), sides=4))
        if i % 2 == 0:
            bones.append(knuckle(0.017 + 0.007 * rng.random()).turn(0, 50 * i, 8).move(*(end - (0, 0.012, 0))))
    f.add("Shawl", "Fringe", "Cloth", "66563F", *fringe)
    f.add("Shawl", "FringeBones", "Bone", BONE, *bones)
    # The bone pin that holds it closed.
    f.add("Shawl", "Pin", "Bone", BONE, k.tube([(-0.1, 0.56, 0.262), (0, 0.54, 0.285), (0.12, 0.51, 0.272)], (0.012, 0.01, 0.0015), sides=6), k.orb(0.022, n=8, m=5).move(-0.108, 0.562, 0.26))


# ---------------------------------------------------------------- the basket on her back

def femur(long, r, tris=150):
    c = k.Clay((-r * 5, -r * 3.5, -r * 3.5), (r * 5, long + r * 4, r * 3.5), max(r * 0.3, long / 90))
    c.add(c.path([(0, 0, 0), (r * 0.3, long * 0.5, r * 0.3), (0, long, 0)], [r * 1.2, r * 0.85, r * 1.2]), 0.001)
    c.both(lambda s: c.ball((s * r * 1.1, long + r * 0.8, 0), r * 1.55), r)
    c.both(lambda s: c.ball((s * r * 1.0, -r * 0.6, 0), r * 1.35), r)
    return c.skin(tris)


def small_skull(size, tris):
    c = k.Clay((-1.1, -1.35, -1.2), (1.1, 1.15, 1.3), 0.05)
    c.add(c.ball((0, 0.12, -0.1), (0.82, 0.8, 0.95)), 0.01)
    c.add(c.ball((0, -0.5, 0.42), (0.5, 0.48, 0.42)), 0.25)
    c.both(lambda s: c.ball((s * 0.34, -0.12, 0.88), (0.25, 0.24, 0.3)), 0.06, cut=True)
    c.cut(c.ball((0, -0.42, 0.95), (0.11, 0.15, 0.25)), 0.05)
    c.cut(c.path([(-0.3, -0.72, 0.72), (0, -0.74, 0.86), (0.3, -0.72, 0.72)], 0.045), 0.03)
    return c.skin(tris).scale(size)


def basket(f):
    radius = lambda v: np.interp(v, (0, 0.18, 0.55, 0.88, 1), (0.13, 0.2, 0.255, 0.225, 0.24))
    tall = 0.52
    weave = lambda u, v: np.stack((np.sin(2 * np.pi * u) * (radius(v) - 0.012), v * tall, np.cos(2 * np.pi * u) * (radius(v) - 0.012) * 0.8), axis=-1)
    f.add("BoneBasket", "Wicker", "Wood", WICKER, k.sheet(weave, 18, 6, closed=True, thick=0), k.sheet(lambda u, v: np.stack((np.sin(2 * np.pi * u) * v * 0.22, 0.45 + 0 * v, np.cos(2 * np.pi * u) * v * 0.176), axis=-1), 12, 1, closed=True, thick=0), angle=180)
    staves, hoops = [], []
    v = np.linspace(0, 1.06, 8)
    for i in range(14):
        a = 2 * np.pi * i / 14
        r = radius(np.minimum(v, 1)) + 0.006
        p = np.stack((np.sin(a) * r, v * tall, np.cos(a) * r * 0.8), axis=1)
        staves.append(k.tube(p, (0.013, 0.009, 0.009, 0.009, 0.009, 0.009, 0.012, 0.017), sides=4))
    for j, h in enumerate((0.12, 0.38, 0.64, 0.88)):
        a = np.linspace(0, 2 * np.pi, 28, endpoint=False)
        r = radius(h) + 0.007 + 0.011 * np.cos(a * 7 + np.pi * j)
        hoops.append(k.tube(np.stack((np.sin(a) * r, h * tall + 0 * a, np.cos(a) * r * 0.8), axis=1), 0.015, sides=3, closed=True))
    a = np.linspace(0, 2 * np.pi, 24, endpoint=False)
    hoops.append(k.tube(np.stack((np.sin(a) * 0.246, np.full(24, tall), np.cos(a) * 0.197), axis=1), 0.017, sides=5, closed=True))
    f.add("BoneBasket", "BasketBone", "Bone", OLD, *staves, angle=70, tris=640)
    f.add("BoneBasket", "BasketRib", "Wood", "6A4E34", *hoops, angle=70, tris=720)
    long = femur(0.5, 0.022, 120)
    short = femur(0.36, 0.019, 100)
    stack = [(long, -26, 0.13, -0.02, -12, 40), (short, -8, 0.08, 0.07, 6, 80), (long, 10, -0.03, -0.09, -20, 10), (long, 30, -0.14, -0.02, -6, -50), (short, 18, -0.08, 0.08, 12, 20), (short, -34, 0.16, 0.05, 4, 0)]
    f.add("BoneBasket", "LongBones", "Bone", BONE, *(b.turn(0, spin, 0).turn(lean, 0, roll).move(x, 0.4, z) for b, roll, x, z, lean, spin in stack))
    rib = lambda s: k.tube(k.smooth([(s * 0.03, 0.42, -0.12), (s * 0.1, 0.68, -0.17), (s * 0.22, 0.8, -0.12), (s * 0.3, 0.74, -0.03)], 8), np.linspace(0.016, 0.006, 8), np.linspace(0.009, 0.005, 8), 5)
    f.add("BoneBasket", "LooseRibs", "Bone", OLD, rib(1), rib(-1).move(0.02, -0.05, 0.03), rib(1).move(-0.03, -0.1, 0.05))
    skull = small_skull(0.07, 200)
    f.add("BoneBasket", "Skulls", "Bone", BONE, skull.turn(-18, 160, 10).move(-0.03, 0.54, -0.13), skull.turn(-8, 215, -16).move(-0.15, 0.51, -0.05), skull.turn(-10, 118, 12).move(0.13, 0.51, -0.06))
    straps = [k.ribbon([(s * 0.15, 0.55, -0.27), (s * 0.16, 0.638, -0.1), (s * 0.17, 0.62, 0.06), (s * 0.19, 0.5, 0.22), (s * 0.215, 0.33, 0.265)], 0.02, 0.012, lambda t, s=s: (1, -0.3 * s, 0.3 * s), 10) for s in (1, -1)]
    f.add("Shawl", "Straps", "Leather", WICKER, *straps)


# ---------------------------------------------------------------- what she carries at her breast

def cradle(f):
    c = k.Clay((-0.24, -0.16, -0.14), (0.24, 0.17, 0.16), 0.006)
    c.add(c.path([(-0.13, 0.035, 0), (0, -0.02, 0.01), (0.13, -0.03, 0)], [0.066, 0.076, 0.045]), 0.001)
    for i in range(5):
        x = -0.09 + i * 0.052
        c.add(c.path([(x - 0.02, 0.075 - i * 0.012, 0.0), (x + 0.004, 0.03 - i * 0.012, 0.062), (x + 0.026, -0.05 - i * 0.004, 0.05)], [0.007, 0.012, 0.007]), 0.012)
    c.cut(c.ball((-0.155, 0.055, 0.035), (0.05, 0.052, 0.055)), 0.014)
    place = lambda s: s.move(0.015, 0.31, 0.32)
    f.add("Torso", "Swaddle", "Cloth", LINEN, place(c.skin(520)), angle=180)
    f.add("Torso", "BabySkull", "Bone", TOOTH, place(small_skull(0.052, 300).turn(-14, -14, 24).move(-0.142, 0.052, 0.036)))
    m = k.unity_euler(-14, -14, 24)
    f.add("Torso", "BabyEyes", "Glow", LIGHT, *(place(k.orb(0.0062, 0.0062, 0.005, 6, 4).move(*(m @ np.array((s * 0.0177, -0.006, 0.037)) + (-0.142, 0.052, 0.036)))) for s in (1, -1)), glow=1.6)
    sling = [k.ribbon([(-0.12, 0.615, 0.16), (-0.225, 0.47, 0.28), (-0.21, 0.34, 0.345), (-0.09, 0.262, 0.402), (0.07, 0.255, 0.402), (0.2, 0.34, 0.325), (0.24, 0.47, 0.25), (0.14, 0.61, 0.15)], (0.02, 0.026, 0.04, 0.046, 0.04, 0.026, 0.02), 0.01, lambda t: (-math.cos(math.pi * t) * 1.2, math.sin(math.pi * t) + 0.15, 0.1), 20)]
    f.add("Torso", "Sling", "Leather", "4B3626", *sling, angle=80)
    f.add("Torso", "GemClasp", "Bone", TOOTH, *mount((0, 0.44, 0.228), [(0.058, 0.395, 0.145), (-0.058, 0.395, 0.145), (0.052, 0.495, 0.135), (-0.052, 0.495, 0.135)], thick=0.0065))


# ---------------------------------------------------------------- robe

def robe(f):
    rng = np.random.default_rng(12)
    hem = rng.random(30)

    def skirt(u, v):
        a = 2 * np.pi * u
        r = np.interp(v, (0, 0.12, 0.5, 1), (0.165, 0.2, 0.27, 0.41))
        fold = (np.sin(a * 10 + 1.4 * np.sin(a * 3)) * 0.03 + np.sin(a * 4 + 1) * 0.02) * v ** 0.8
        train = 0.09 * np.clip(-np.cos(a), 0, 1) * v ** 3
        torn = 0.05 * np.interp(u, np.linspace(0, 1, 30), hem) * (v > 0.99)
        return np.stack((np.sin(a) * (r + fold), 0.02 - 0.925 * v + torn, np.cos(a) * (r + fold) * 0.92 - train), axis=-1)

    f.add("Hips", "Robe", "Cloth", ROBE, k.sheet(skirt, 50, 6, closed=True, thick=0.01, inside=(0, -0.4, 0)), angle=100)

    def apron(u, v):
        a = rad(-46 + 92 * u)
        r = np.interp(v, (0, 0.12, 0.5, 1), (0.176, 0.215, 0.295, 0.4))
        fold = (np.sin(a * 10 + 1.4 * np.sin(a * 3)) * 0.024 + np.sin(a * 4 + 1) * 0.016) * v ** 0.8
        torn = 0.12 * np.interp((u * 1.0), np.linspace(0, 1, 13), hem[:13]) * (v > 0.99)
        return np.stack((np.sin(a) * (r + fold + 0.012), 0.015 - 0.7 * v + torn, np.cos(a) * (r + fold + 0.012) * 0.92), axis=-1)

    f.add("Hips", "Apron", "Cloth", "54422F", k.sheet(apron, 24, 4, thick=0.008, inside=(0, -0.3, 0)), angle=100)
    line = lambda v: apron(np.linspace(0.03, 0.97, 22), np.full(22, v)) * (1.035, 1, 1.04)
    zig = line(0.8) + np.stack((np.zeros(22), 0.018 * np.where(np.arange(22) % 2, 1, -1), np.zeros(22)), axis=1)
    f.add("Hips", "ApronStitch", "Cloth", SINEW, k.tube(zig, 0.0055, sides=3), k.tube(line(0.73), 0.0045, sides=3), k.tube(line(0.87), 0.0045, sides=3), tris=260)


# ---------------------------------------------------------------- arms (modelled for the right side)

def arms(f):
    def sleeve(u, v):
        a = 2 * np.pi * u
        r = np.interp(v, (0, 0.12, 0.45, 1), (0.02, 0.06, 0.078, 0.145))
        fold = (np.sin(a * 6 + 4 * v) * 0.012 + np.sin(a * 3) * 0.008) * v
        hang = 0.13 * np.clip(-np.cos(a), 0, 1) ** 2 * np.clip(v - 0.45, 0, 1) / 0.55
        return np.stack((np.sin(a) * (r + fold), 0.015 - 0.415 * v - hang, np.cos(a) * (r + fold) - 0.012 * v), axis=-1)

    f.both("Arm", "Sleeve", "Cloth", ROBE, k.sheet(sleeve, 22, 6, closed=True, thick=0.009, inside=(0, -0.2, 0)), angle=100)
    u = np.linspace(0, 1, 22, endpoint=False)
    f.both("Arm", "Cuff", "Cloth", SINEW, k.tube(sleeve(u, np.full(22, 0.93)) * (1.03, 1, 1.03), 0.007, sides=4, closed=True))
    bones = [k.tube([(0.012, -0.28, 0), (0.014, -0.4, 0.006), (0.01, -0.5, 0.004), (0.008, -0.555, 0)], (0.021, 0.015, 0.014, 0.021), sides=6),
             k.tube([(-0.014, -0.28, -0.004), (-0.017, -0.41, -0.004), (-0.012, -0.55, 0)], (0.015, 0.011, 0.014), sides=5),
             k.orb(0.026, 0.02, 0.03, 7, 5).move(0, -0.572, 0)]
    for i in range(4):
        z = 0.034 - i * 0.022
        bones.append(k.tube([(0.004, -0.57, z * 0.7), (0.026, -0.6, z)], (0.0085, 0.0115), sides=5))
        a = rad(np.array((62, 105, 170, 225, 290)))
        bones.append(k.tube(np.stack((np.sin(a) * 0.029, -0.614 + np.cos(a) * 0.029, np.full(5, z)), axis=1), (0.0115, 0.0085, 0.011, 0.008, 0.004), sides=5))
    bones.append(k.tube(k.smooth([(-0.008, -0.575, 0.03), (-0.03, -0.594, 0.046), (-0.03, -0.628, 0.036)], 5), (0.01, 0.0085, 0.0105, 0.004), sides=5))
    f.both("Arm", "HandBones", "Bone", BONE, *bones, angle=60, tris=560)


def needle(long, r, back):
    """A knitting needle carved from one thigh bone, its knob left on."""
    shaft = k.tube([(0, y, 0) for y in (-back, -back + 0.06, 0, long * 0.5, long * 0.82, long)], (r * 1.15, r * 0.95, r, r * 0.95, r * 0.8, r * 0.06), sides=8)
    knob = [k.orb(r * 1.9, r * 1.6, r * 1.6, 8, 5).move(s * r * 1.25, -back - r * 0.6, 0) for s in (1, -1)]
    return [shaft] + knob


def needles(f):
    f.add("Grip", "NeedleStaff", "Bone", BONE, *needle(1.1, 0.021, 0.42), angle=60)
    # The piece she is working on hangs from the needle, still on its stitches.
    wind = np.linspace(0, 1, 37)
    a = wind * 2 * np.pi * 6
    loops = k.tube(np.stack((np.sin(a) * 0.028, 0.16 + 0.3 * wind, np.cos(a) * 0.028), axis=1), 0.0085, sides=4)
    f.add("Grip", "StaffStitches", "Cloth", SINEW, loops)

    def swatch(u, v):
        torn = 0.09 * np.interp(u, np.linspace(0, 1, 7), (0.2, 0.9, 0.3, 0, 0.6, 0.1, 0.8)) * (v > 0.99)
        x = np.abs(np.sin(u * 8 * np.pi)) ** 0.6 * 0.012 + 0.02 * np.sin(v * 5 + u * 4) * v
        return np.stack((x - 0.006, 0.17 + 0.28 * u + 0.03 * v * np.sin(u * 6), -0.018 - (0.3 - torn) * v), axis=-1)

    # The grip's -z is up when the arm hangs, so the work is modelled upward and turned over with the needle.
    f.add("Grip", "StaffWork", "Cloth", WOOL, k.sheet(swatch, 24, 3, thick=0.01).turn(0, 180, 0), angle=100)
    f.add("ArmL", "StaffNeedle", "Bone", BONE, *(s.turn(68, 0, 0).move(0, -0.612, 0.0) for s in needle(0.8, 0.018, 0.3)), angle=60)


# ---------------------------------------------------------------- the last phase: shawl and basket unravelled

def unknit(f):
    """Shown once the shawl is gone: the open cage of her ribs, strung with raw sinew, and claws of needles."""
    ribs = []
    for i in range(6):
        y = 0.53 - i * 0.068
        wide = (0.17, 0.2, 0.215, 0.215, 0.2, 0.175)[i]
        flare = 0.05 + 0.03 * i
        for s in (1, -1):
            p = k.smooth([(s * 0.02, y + 0.03, -0.235), (s * wide * 0.9, y + 0.035, -0.17), (s * (wide + 0.03), y - 0.01, 0.02), (s * (wide + flare * 0.6), y - 0.03, 0.17), (s * (wide * 0.55 + flare), y + 0.0, 0.3)], 9)
            ribs.append(k.tube(p, np.linspace(0.018, 0.006, 9), np.linspace(0.011, 0.005, 9), 5))
    for i in range(9):
        y = 0.6 - i * 0.062
        z = -0.21 - 0.03 * math.sin(i / 8 * math.pi)
        ribs.append(k.orb(0.03, 0.024, 0.026, 7, 4).move(0, y, z))
        ribs.append(k.horn([(0, y, z - 0.01), (0, y + 0.012, z - 0.06), (0, y + 0.035, z - 0.1)], 0.016, 5, 0.6))
    f.add("Unknit", "OpenRibs", "Bone", BONE, *ribs, angle=60)
    rng = np.random.default_rng(2)
    raw = []
    for i in range(12):
        y = 0.5 - 0.034 * i
        s = 1 if i % 2 else -1
        raw.append(k.tube(k.smooth([(s * 0.2, y, 0.12), (0.03 * (rng.random() - 0.5), y - 0.03, 0.19), (-s * 0.205, y - 0.05 * rng.random(), 0.12)], 6), 0.0045, sides=3))
    f.add("Unknit", "RawThread", "Glow", RAW, *raw, glow=1.3)
    trail = []
    for i in range(9):
        a = rad(100 + i * 20)
        top = np.array((math.sin(a) * 0.2, 0.4 - 0.1 * rng.random(), math.cos(a) * 0.2))
        long = 0.4 + 0.35 * rng.random()
        trail.append(k.tube(k.smooth([top, top * (1.5, 1, 1.5) - (0, long * 0.4, 0), top * (1.75, 1, 1.75) + (0.04 * math.sin(i * 2), -long, 0)], 7), (0.0075, 0.0065, 0.003), sides=4))
    f.add("Unknit", "LooseYarn", "Cloth", WOOL, *trail)
    claws = [k.horn(k.smooth([(x, 0.0, 0.01), (x * 1.6, -0.24, 0.05), (x * 1.9, -0.5, 0.0)], 6), 0.015, 5) for x in (-0.05, 0, 0.05)]
    f.both("NeedleClaws", "NeedleClaw", "Bone", TOOTH, *claws, angle=60)
