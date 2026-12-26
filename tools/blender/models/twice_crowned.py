"""The Twice-Crowned: a dead king strapped to the back of his own throne, half of him still royal, half gone to thorns."""
import math

import numpy as np

import forge as k
from armour import arm, bar, dome, fist, leg, mount
from cloth import drape
from figure import Figure

STEEL, EDGE, GOLD = "4A4550", "6E6872", "BF9440"
THORN = "322E3A"
WINE, LINING, ERMINE = "5E1622", "2C0B12", "DBD4C2"
FLESH, HAIR, TOOTH = "A79C86", "B9B4A8", "CDBF9C"
WOOD, HIDE, BLACK = "47301F", "33231A", "17131A"
FIRE = "FF9E33"

rad = np.radians


def make():
    f = Figure("TwiceCrowned", {
        "TwinCrown": ("Head", (0, 0.205, -0.012), (-5, 0, 0)),
        "TwinHalo": ("TwinCrown", (0, 0.33, 0), (0, 0, 0)),
        "Locks": ("Head", (0, 0, 0), (0, 0, 0)),
        "CloakHang": ("Torso", (0, 0.56, -0.02), (0, 0, 0)),
        "AsOneSeam": ("Torso", (0, 0, 0), (0, 0, 0)),
        "AsOneEye": ("Head", (0, 0, 0), (0, 0, 0)),
        "AsOneArm": ("ArmL", (0, 0, 0), (0, 0, 0)),
    }, halves={"Torso": "TorsoShade", "Hips": "HipsShade", "CloakHang": "CloakShade"},
        late=("AsOneSeam", "AsOneEye", "AsOneArm"))
    head(f)
    crown(f)
    torso(f)
    throne(f)
    mantle(f)
    cloak(f)
    waist(f)
    arms(f)
    legs(f)
    sword(f)
    as_one(f)
    return f


# ---------------------------------------------------------------- head

def head(f):
    c = k.Clay((-0.13, -0.12, -0.14), (0.13, 0.28, 0.16), 0.0028)
    c.add(c.ball((0, 0.165, -0.012), (0.08, 0.088, 0.098)), 0.001)
    c.add(c.ball((0, 0.09, 0.03), (0.058, 0.085, 0.066)), 0.03)
    c.both(lambda s: c.path([(s * 0.06, 0.075, -0.005), (s * 0.05, 0.022, 0.03), (s * 0.026, -0.008, 0.074), (0, -0.012, 0.084)], [0.015, 0.016, 0.014, 0.015]), 0.018)
    c.both(lambda s: c.ball((s * 0.05, 0.096, 0.07), (0.022, 0.012, 0.024), (0, s * 35, s * 14)), 0.016)
    c.both(lambda s: c.path([(s * 0.006, 0.142, 0.108), (s * 0.034, 0.152, 0.104), (s * 0.064, 0.138, 0.066)], [0.009, 0.012, 0.008]), 0.014)
    c.both(lambda s: c.ball((s * 0.033, 0.121, 0.112), (0.021, 0.015, 0.03)), 0.008, cut=True)
    c.both(lambda s: c.ball((s * 0.071, 0.052, 0.062), (0.022, 0.03, 0.036)), 0.018, cut=True)
    c.both(lambda s: c.ball((s * 0.088, 0.145, 0.045), (0.014, 0.028, 0.03)), 0.02, cut=True)
    c.add(c.path([(0, 0.14, 0.106), (0, 0.118, 0.124), (0, 0.098, 0.136), (0, 0.086, 0.13)], [0.007, 0.0085, 0.0105, 0.008]), 0.009)
    c.both(lambda s: c.ball((s * 0.011, 0.088, 0.117), (0.0085, 0.007, 0.011)), 0.006)
    c.both(lambda s: c.path([(s * 0.013, 0.09, 0.118), (s * 0.028, 0.066, 0.106), (s * 0.034, 0.04, 0.092)], [0.004, 0.006, 0.004]), 0.01)
    c.cut(c.ball((0, 0.047, 0.108), (0.027, 0.0105, 0.026)), 0.006)
    c.add(c.path([(-0.026, 0.035, 0.09), (0, 0.031, 0.103), (0.026, 0.035, 0.09)], 0.0055), 0.006)
    c.add(c.ball((0, 0.004, 0.09), (0.018, 0.014, 0.014)), 0.014)
    c.add(c.rod((0, -0.12, -0.02), (0, 0.05, -0.01), 0.044), 0.02)
    c.both(lambda s: c.rod((s * 0.05, 0.05, -0.02), (s * 0.014, -0.12, 0.012), 0.011), 0.012)
    f.add("Head", "Face", "Bone", FLESH, c.skin(1050))

    for s, side in ((1, "R"), (-1, "L")):
        f.add("Head", "Eye" + side, "Glow", FIRE, k.orb(0.009, 0.0065, 0.006, 7, 5).move(s * 0.033, 0.12, 0.098), glow=2.2)
    teeth = [k.orb(0.0042, 0.0075, 0.004, 4, 3).move(x, 0.051, 0.0985 - abs(x) * 0.28) for x in np.linspace(-0.02, 0.02, 6)]
    teeth += [k.orb(0.004, 0.0065, 0.004, 4, 3).move(x, 0.0405, 0.0965 - abs(x) * 0.28) for x in np.linspace(-0.017, 0.017, 5)]
    f.add("Head", "Teeth", "Bone", TOOTH, *teeth)
    f.add("Locks", "Hair", "Cloth", HAIR, *hair(), angle=80, tris=1080)
    f.add("Locks", "BeardRings", "Gold", GOLD, *(k.tube(k.ring(0.016, 0.014, 0, 7), 0.006, sides=4, closed=True).turn(-4).move(s * 0.045, -0.262, 0.151) for s in (1, -1)))


def lock(points, width, depth, twist=0.0, n=7):
    p = k.smooth(points, n)
    t = np.linspace(0, 1, n)
    w = width * np.interp(t, (0, 0.25, 0.7, 1), (0.7, 1, 0.75, 0.05))
    out = p - np.array((0, p[:, 1].mean(), -0.02))
    return k.tube(p, w, w * depth / width, 4, up=(out[0][2] * 0.3 - out[0][0] * twist, 0.2, 1) if abs(out[0][0]) < 0.03 else (1, 0.2, 0.1))


def hair():
    rng = np.random.default_rng(11)
    out = []
    for i, a in enumerate(np.linspace(62, 298, 15)):
        s, c = math.sin(rad(a)), math.cos(rad(a))
        fall = 0.36 + 0.07 * rng.random() - (0.1 if abs(a - 180) > 95 else 0)
        wave = 0.014 * (rng.random() - 0.5)
        out.append(lock([(s * 0.074, 0.215, c * 0.09 - 0.012), (s * 0.092, 0.13, c * 0.104 - 0.016), (s * 0.1 + wave, 0.02, c * 0.1 - 0.024),
                         (s * 0.112 - wave, 0.2 - fall * 0.8, c * 0.09 - 0.02), (s * 0.12, 0.2 - fall, c * 0.1 - 0.01)], 0.021, 0.012))
    # A forked beard, one plait for each king, bound in gold.
    for s in (1, -1):
        out.append(lock([(s * 0.014, 0.012, 0.094), (s * 0.022, -0.06, 0.128), (s * 0.034, -0.15, 0.142), (s * 0.044, -0.25, 0.15), (s * 0.04, -0.31, 0.156)], 0.023, 0.019, n=10))
        out.append(lock([(s * 0.036, 0.016, 0.076), (s * 0.044, -0.05, 0.1), (s * 0.05, -0.12, 0.116), (s * 0.042, -0.17, 0.128)], 0.017, 0.012))
        out.append(lock([(s * 0.004, 0.004, 0.1), (s * 0.012, -0.07, 0.138), (s * 0.046, -0.17, 0.156), (s * 0.05, -0.27, 0.157), (s * 0.055, -0.33, 0.152)], 0.011, 0.01, n=8))
        out.append(lock([(s * 0.026, 0.006, 0.09), (s * 0.04, -0.08, 0.126), (s * 0.03, -0.18, 0.152), (s * 0.038, -0.27, 0.16), (s * 0.028, -0.34, 0.158)], 0.012, 0.01, n=8))
        out.append(lock([(s * 0.004, 0.068, 0.112), (s * 0.026, 0.06, 0.112), (s * 0.042, 0.028, 0.098), (s * 0.047, -0.03, 0.09)], 0.0075, 0.006, n=8))
    out.append(lock([(0, 0.006, 0.096), (0, -0.05, 0.118), (0, -0.12, 0.13)], 0.015, 0.012, n=6))
    return out


def crown(f):
    band = lambda u, v: np.stack((np.sin(2 * np.pi * u) * (0.099 + 0.012 * v), v * 0.052, np.cos(2 * np.pi * u) * (0.117 + 0.012 * v)), axis=-1)
    gold = [k.sheet(band, 24, 1, closed=True, thick=0.006)]
    gold += [k.tube(k.ring(rx, rz, y, 24), 0.0055, sides=5, closed=True) for rx, rz, y in ((0.1, 0.118, 0.0), (0.112, 0.13, 0.054))]
    tine = [(0, 0), (0.017, 0), (0.013, 0.03), (0.025, 0.056), (0.021, 0.086), (0.009, 0.074), (0.008, 0.12), (0, 0.19), (-0.008, 0.12), (-0.009, 0.074), (-0.021, 0.086), (-0.025, 0.056), (-0.013, 0.03), (-0.017, 0)]
    lit = []
    for i in range(10):
        a, tall = i * 36, i % 2 == 0
        size = (1.25 if i == 0 else 1.0) if tall else 0.52
        leaf = k.extrude(np.array(tine[::-1]) * size, 0.009, 0.0025 if tall else 0)
        lean = lambda v: np.stack((v[:, 0], v[:, 1], v[:, 2] + 0.9 * v[:, 1] ** 2 - 0.02 * v[:, 1]), axis=1)
        at = k.unity_euler(0, a, 0) @ np.array((0, 0, 1.0))
        gold.append(leaf.map(lean).turn(0, a, 0).move(at[0] * 0.112, 0.05, at[2] * 0.13))
        if tall:
            tip = lean(np.array([[0, 0.19 * size, 0]]))[0]
            tip = k.unity_euler(0, a, 0) @ tip
            lit.append(k.orb(0.0085, 0.011, 0.0085, 5, 3).move(at[0] * 0.112 + tip[0], 0.05 + tip[1], at[2] * 0.13 + tip[2]))
        else:
            gold.append(k.orb(0.009, n=6, m=3).move(at[0] * 0.114, 0.026, at[2] * 0.132))
    f.add("TwinCrown", "Crown", "Gold", "D9AC4C", *gold, tris=950)
    f.add("Head", "GemMount", "Gold", "D9AC4C", *mount((0, 0.212, 0.146), [(0, 0.158, 0.09), (0.024, 0.166, 0.084), (-0.024, 0.166, 0.084)]))
    f.add("TwinCrown", "CrownFire", "Glow", "FFD159", *lit, glow=2.0)
    motes = [k.gem(0.009, 0.022 if i % 2 else 0.014, 0.008, 4).move(0, 0, 0.235).turn(0, i * 36, 0) for i in range(10)]
    f.add("TwinHalo", "HaloSparks", "Glow", "FFD159", *motes, glow=1.6)


# ---------------------------------------------------------------- torso

BODY = np.array([(0.02, 0.158, 0.116), (0.1, 0.148, 0.112), (0.2, 0.166, 0.128), (0.32, 0.205, 0.156), (0.42, 0.215, 0.16), (0.5, 0.198, 0.142), (0.56, 0.15, 0.11), (0.6, 0.09, 0.085)])


def body(a, y, lift=0.0):
    """A point on the breastplate at angle a (0 = front) and height y."""
    rx, rz = np.interp(y, BODY[:, 0], BODY[:, 1]) + lift, np.interp(y, BODY[:, 0], BODY[:, 2]) + lift
    x, z = np.sin(a) * rx, np.cos(a) * rz
    front = np.clip(np.cos(a), 0, 1)
    keel = 0.026 * np.exp(-(x / 0.035) ** 2) * np.interp(y, (0.0, 0.14, 0.3, 0.5, 0.56), (0.6, 1.0, 0.8, 0.25, 0.0))
    chest = 0.012 * np.exp(-((np.abs(x) - 0.085) / 0.05) ** 2 - ((y - 0.4) / 0.07) ** 2)
    return np.stack((x, y + 0 * x, z + front * (keel + chest)), axis=-1)


def torso(f):
    steel = [k.sheet(lambda u, v: body(2 * np.pi * u, 0.02 + 0.56 * v), 24, 7, closed=True, thick=0)]
    top = lambda a: 0.17 + 0.17 * np.exp(-(a / rad(26)) ** 2) + 0.018 * np.cos(a * 9)
    span = rad(112)
    flute = lambda a, v: 0.0035 * np.cos(a * 13) * v
    steel.append(k.sheet(lambda u, v: body((2 * u - 1) * span, 0.015 + (top((2 * u - 1) * span) - 0.015) * v, 0.011 + flute((2 * u - 1) * span, v)), 26, 3, thick=0.009, inside=(0, 0.2, 0)))
    f.add("Torso", "Cuirass", "Steel", STEEL, *steel)
    a = np.linspace(-span, span, 22)
    gold = [k.tube(body(a, top(a), 0.012), 0.0055, sides=4)]
    arm = rad(np.linspace(0, 360, 22, endpoint=False))
    gold.append(k.tube(body(arm, 0.02 + 0 * arm, 0.012), 0.008, sides=5, closed=True))

    neck = [k.lathe([(0.134, 0.566), (0.112, 0.608), (0.106, 0.673), (0.096, 0.665)], 18, 0.92), k.lathe([(0.17, 0.53), (0.146, 0.575), (0.112, 0.606)], 18, 0.86)]
    f.add("Torso", "Gorget", "Steel", EDGE, *neck)
    gold.append(k.tube(k.ring(0.106, 0.098, 0.673, 18), 0.005, sides=4, closed=True))
    gold.append(k.tube(k.ring(0.169, 0.146, 0.53, 18), 0.005, sides=4, closed=True))

    # The livery collar: roses of office, ending in a pendant with the two kings' heads under one crown.
    drop = rad(np.linspace(-78, 78, 13))
    at = body(drop, 0.5 - 0.13 * np.cos(drop * 1.15) ** 2, 0.014)
    for i, p in enumerate(at):
        out = p * (1, 0, 1)
        gold.append(k.studs([p], [out], 0.0165 if i % 2 == 0 else 0.0105, 5, 3, 0.45))
    gold.append(k.tube(at, 0.0045, sides=3))
    plate = k.extrude([(0, 0.05), (0.02, 0.034), (0.04, 0.036), (0.034, 0), (0.022, -0.03), (0, -0.052), (-0.022, -0.03), (-0.034, 0), (-0.04, 0.036), (-0.02, 0.034)], 0.012, 0.004)
    hang = body(np.array(0.0), np.array(0.31), 0.02)
    gold.append(plate.turn(-6).move(*hang))
    f.add("Torso", "Gilding", "Gold", GOLD, *gold, tris=760)
    for s in (1, -1):
        f.add("Torso", "PendantEyes", "Glow", FIRE, k.orb(0.0065, 0.0085, 0.005, 6, 4).move(hang[0] + s * 0.012, hang[1] - 0.002, hang[2] + 0.007), glow=1.6)


# ---------------------------------------------------------------- the throne's back

def throne(f):
    lean = lambda s: s.turn(-7).move(0, 0.12, -0.215)
    wood, gold = [], []
    for s in (1, -1):
        high = 0.98 if s > 0 else 0.8
        wood.append(bar([(s * 0.262, 0, 0), (s * 0.262, high, 0)], 0.026, 0.026, 8))
        for y in (0.3, 0.62):
            gold.append(bar([(s * 0.262, y - 0.012, 0), (s * 0.262, y + 0.012, 0)], 0.033, 0.033, 8))
        if s > 0:
            gold.append(bar([(0.262, high - 0.01, 0), (0.262, high + 0.02, 0)], 0.038, 0.038, 8))
            wood.append(bar([(0.262, high + 0.02, 0), (0.262, high + 0.16, 0)], (0.024, 0.003), (0.024, 0.003)))
            for h in (0.05, 0.095):
                for a in range(4):
                    turn = k.unity_euler(0, a * 90, 0)
                    q = turn @ np.array((0, 0, 0.024 * (1 - h / 0.16) + 0.004))
                    gold.append(k.orb(0.008, 0.007, 0.008, 5, 3).move(0.262 + q[0], high + 0.02 + h, q[2]))
            gold.append(k.orb(0.013, 0.017, 0.013, 7, 5).move(0.262, high + 0.185, 0))
        else:
            wood += [k.horn([(-0.262 + dx, high - 0.02, dz), (-0.262 + dx * 1.3, high + h, dz * 1.3)], 0.017, 4, blunt=0.02) for dx, dz, h in ((-0.01, 0.009, 0.1), (0.012, -0.006, 0.055), (0.004, 0.014, 0.03))]
    half = [(0.25, 0.5), (0.262, 0.68), (0.245, 0.82), (0.175, 0.93), (0.07, 1.02), (0.012, 1.15)]
    arch = k.smooth([(x, y, 0) for x, y in half], 16)
    left = arch * (-1, 1, 1)
    wood.append(bar(arch, np.linspace(0.03, 0.017, 16), 0.022, 8, up=(0, 0, 1)))
    wood.append(bar(left[:12], np.linspace(0.03, 0.02, 12), 0.022, 8, up=(0, 0, 1)))
    gold.append(k.tube(arch * (1.13, 1.015, 1) + (0, 0, 0.012), 0.007, sides=4))
    for i in (4, 7, 10, 13):
        p = arch[i]
        gold.append(k.horn(k.smooth([(p[0] * 1.08, p[1] + 0.008, 0), (p[0] * 1.08 + 0.026, p[1] + 0.03, 0), (p[0] * 1.08 + 0.03, p[1] + 0.055, 0)], 5), 0.011, 5))
    gold.append(k.orb(0.02, 0.026, 0.016, 8, 5).move(0, 1.165, 0))
    wood.append(bar([(-0.262, 0.46, 0), (0.262, 0.46, 0)], 0.022, 0.018, 8, up=(0, 0, 1)))
    wood.append(bar([(-0.262, 0.06, 0), (0.262, 0.06, 0)], 0.026, 0.018, 8, up=(0, 0, 1)))
    for s in (1, -1):
        foil = k.smooth([(s * 0.012, 0.48, 0), (s * 0.012, 0.68, 0), (s * 0.07, 0.8, 0), (s * 0.16, 0.9, 0)], 8)
        wood.append(bar(foil, 0.011, 0.012))
    f.add("Torso", "Throne", "Wood", WOOD, *(lean(s) for s in wood))
    f.add("Torso", "ThroneGilt", "Gold", GOLD, *(lean(s) for s in gold))
    quilt = lambda u, v: np.stack(((2 * u - 1) * 0.245, 0.07 + 0.38 * v, 0.004 + 0.02 * np.sqrt(np.abs(np.sin(u * 3 * np.pi) * np.sin(v * 2 * np.pi)))), axis=-1)
    f.add("Torso", "ThronePad", "Cloth", WINE, lean(k.sheet(quilt, 9, 6, thick=0.01, inside=(0, 0.26, -1))), angle=70)
    boards = [bar([(x, 0.07, -0.012), (x, 0.45, -0.012)], 0.0385, 0.011, 4, up=(0, 0, 1)) for x in (-0.196, -0.118, -0.039, 0.039, 0.118, 0.196)]
    f.add("Torso", "Throne", "Wood", WOOD, *(lean(b) for b in boards))
    crest = [k.extrude([(-0.07, 0), (0.07, 0), (0.085, 0.085), (0.045, 0.045), (0, 0.105), (-0.045, 0.045), (-0.085, 0.085)], 0.014, 0.004).move(0, 0.27, -0.028),
             k.extrude([(-0.07, 0), (0.07, 0), (0.085, 0.085), (0.045, 0.045), (0, 0.105), (-0.045, 0.045), (-0.085, 0.085)][::-1], 0.014, 0.004).scale(1, -1, 1).move(0, 0.25, -0.028)]
    f.add("Torso", "ThroneGilt", "Gold", GOLD, *(lean(c) for c in crest), tris=520)
    # The belts that bind him to it.
    straps = []
    for s in (1, -1):
        a, y = np.array((s * 0.45, s * 0.62, s * 0.95, s * 1.5, s * 2.1)), np.array((0.5, 0.42, 0.33, 0.27, 0.26))
        path = np.concatenate(([(s * 0.17, 0.62, -0.19), (s * 0.13, 0.66, -0.06), (s * 0.105, 0.6, 0.08)], body(a, y, 0.016), [(s * 0.2, 0.28, -0.2)]))
        straps.append(k.tube(k.smooth(path, 15), 0.017, 0.006, 4))
    f.add("Torso", "Straps", "Leather", HIDE, *straps)


# ---------------------------------------------------------------- cloth

def mantle(f):
    """Half an ermine mantle: rows of fur over the right shoulder and round the nape, bare on the thorned side."""
    a0, a1 = rad(34), rad(222)

    def fn(u, v):
        a = a0 + (a1 - a0) * u
        reach = np.interp(np.degrees(a), (34, 60, 95, 140, 180, 222), (0.45, 0.85, 1.0, 0.8, 0.5, 0.25))
        r = 0.112 + np.interp(v, (0, 0.3, 0.65, 1), (0.0, 0.085, 0.175, 0.232)) * reach
        y = np.interp(v, (0, 0.3, 0.65, 1), (0.672, 0.688, 0.61, 0.485)) + 0.05 * (1 - reach) * v
        return np.stack((np.sin(a) * r, y, np.cos(a) * r * 0.92 + 0.004), axis=-1)

    rng = np.random.default_rng(3)
    fur, dark = [k.sheet(fn, 14, 4, thick=0.012)], []
    for row, (v0, count) in enumerate(((0.12, 7), (0.4, 10), (0.68, 12), (0.93, 13))):
        for i in range(count):
            u = np.clip((i + 0.5 + 0.35 * (rng.random() - 0.5)) / count, 0.01, 0.99)
            line = fn(np.full(3, u), np.array((v0 - 0.1, v0, min(v0 + 0.16, 1.0))))
            side = fn(np.array((u - 0.02, u + 0.02)), np.full(2, v0))
            across = (side[1] - side[0]) / np.linalg.norm(side[1] - side[0])
            down = (line[2] - line[0]) / np.linalg.norm(line[2] - line[0])
            out = np.cross(across, down)
            if out @ (line[1] * (1, 0, 1)) < 0:
                out = -out
            long = 0.07 + 0.025 * rng.random() + (0.02 if row == 3 else 0)
            flick = across * 0.02 * (rng.random() - 0.5)
            path = [line[0] + out * 0.002, line[1] + out * 0.017 + flick * 0.4, line[1] + down * long * 0.55 + out * 0.017 + flick, line[1] + down * long + out * 0.004 + flick * 2]
            black = row in (1, 2) and i % 4 == 1 + row % 2
            (dark if black else fur).append(k.tube(path, (0.012, 0.023, 0.017, 0.001), (0.004, 0.012, 0.009, 0.001), 5, up=out))
    f.add("Torso", "Ermine", "Cloth", ERMINE, *fur, angle=80, tris=950)
    f.add("Torso", "ErmineTails", "Cloth", BLACK, *dark, angle=80)


def cloak(f):
    """A heavy royal cloak, draped by the cloth solver over the shoulders and the throne's back."""
    outside, inside = drape(top_y=0.0, length=1.4, gather=(0.34, 0.17), cloth_width=1.7, tris=1120, seed=5)
    f.add("CloakHang", "Cloak", "Cloth", WINE, outside, angle=180)
    f.add("CloakHang", "CloakLining", "Cloth", LINING, inside, angle=180)


# ---------------------------------------------------------------- waist and skirts

def waist(f):
    steel, gold = [], []
    for i in range(3):
        y, r = -0.045 - i * 0.052, 0.186 + i * 0.016
        steel.append(k.sheet(lambda u, v, y=y, r=r: np.stack((np.sin(2 * np.pi * u) * (r + 0.018 * v), y + 0.03 - 0.075 * v - 0.012 * np.cos(4 * np.pi * u) * v, np.cos(2 * np.pi * u) * (r + 0.018 * v) * 0.84), axis=-1), 22, 1, closed=True, thick=0.007, inside=(0, y, 0) if i < 2 else None))
    a = np.linspace(0, 2 * np.pi, 22, endpoint=False)
    gold.append(k.tube(np.stack((np.sin(a) * 0.238, -0.194 - 0.012 * np.cos(2 * a) + 0 * a, np.cos(a) * 0.238 * 0.84), axis=1), 0.0055, sides=4, closed=True))
    f.add("Hips", "Belt", "Leather", HIDE, k.sheet(lambda u, v: np.stack((np.sin(2 * np.pi * u) * 0.188, 0.028 - 0.052 * v, np.cos(2 * np.pi * u) * 0.148), axis=-1), 20, 1, closed=True, thick=0.012))
    gold += [k.extrude([(-0.034, -0.03), (0.034, -0.03), (0.042, 0), (0.034, 0.03), (-0.034, 0.03), (-0.042, 0)], 0.014, 0.004).move(0, 0.002, 0.153)]
    tasset = [(0, -0.2), (0.05, -0.165), (0.072, -0.1), (0.074, 0), (0.05, 0.02), (-0.05, 0.02), (-0.074, 0), (-0.072, -0.1), (-0.05, -0.165)]
    for ang in (-62, -24, 24, 62):
        def plate(u, v, ang=ang):
            w = np.interp(v, (0, 0.6, 0.85, 1), (0.066, 0.074, 0.05, 0.004))
            x = (2 * u - 1) * w
            return np.stack((x, -0.2 * v, 0.03 * v - 3.4 * x ** 2 + 0.01 * np.exp(-(x / 0.012) ** 2)), axis=-1)
        place = lambda s, ang=ang: s.turn(-4, ang, 0).move(math.sin(rad(ang)) * 0.236, -0.178, math.cos(rad(ang)) * 0.2)
        steel.append(place(k.sheet(plate, 6, 5, thick=0.008)))
        v = np.linspace(0.05, 1, 6)
        rim = np.concatenate((plate(np.zeros(6), v), plate(np.ones(6), v)[::-1][1:]))
        gold.append(place(k.tube(rim, 0.005, sides=4)))
    f.add("Hips", "Fauld", "Steel", STEEL, *steel, tris=860)
    f.add("Hips", "FauldGilt", "Gold", GOLD, *gold, tris=400)

    rng = np.random.default_rng(9)
    hem = rng.random(40)

    def skirt(u, v):
        a = rad(48 + 264 * u)
        r = np.interp(v, (0, 0.3, 1), (0.19, 0.235, 0.335))
        fold = np.sin(a * 11 + 1.5 * np.sin(a * 3)) * 0.02 * v + np.sin(a * 5 + 2) * 0.014 * v
        torn = np.interp(u, np.linspace(0, 1, 40), hem)
        y = -0.06 - (0.7 + 0.09 * torn * (v > 0.99)) * v
        return np.stack((np.sin(a) * (r + fold), y, np.cos(a) * (r + fold) * 0.9), axis=-1)

    f.add("Hips", "Skirt", "Cloth", LINING, k.reduce(k.sheet(skirt, 60, 8, thick=0.01), 680), angle=80)


# ---------------------------------------------------------------- arms (modelled for the right side)

def arms(f):
    for side in ("R", "L"):
        grand = side == "L"
        steel, gold = [], []
        r = np.array((0.128, 0.115, 0.13)) * (1.16 if grand else 1.0)
        tilt = lambda s: s.turn(0, 0, -20).move(0.018, 0.012, 0)
        cap, fn = dome(r, -4, 88, -60, 240, 16, 5, ridge=0.05, inside=(0, 0, 0))
        steel.append(tilt(cap))
        u = np.linspace(0, 1, 16)
        gold.append(tilt(k.tube(fn(u, np.ones(16)), 0.0065, sides=4)))
        for i in range(3):
            q = r * (1.02 - 0.05 * i, 0.5, 1.02 - 0.05 * i)
            lame, lf = dome(q, -42, 14, -50, 230, 12, 1, ridge=0.05, inside=(0, 0, 0) if i < 2 else None)
            drop = lambda s, i=i: tilt(s.move(0.008 * (i + 1), -0.03 - 0.036 * i, 0))
            steel.append(drop(lame))
            if i == 2:
                gold.append(drop(k.tube(lf(np.linspace(0, 1, 12), np.ones(12)), 0.005, sides=4)))
        horns = []
        if grand:
            for lon, lat, size in ((90, 52, 0.27), (38, 44, 0.17), (142, 44, 0.19), (90, 12, 0.13)):
                d = np.array((math.sin(rad(lon)) * math.cos(rad(lat)), math.sin(rad(lat)), math.cos(rad(lon)) * math.cos(rad(lat))))
                base = d * r * 0.96
                path = k.smooth([base, base + d * size * 0.45 + (0.01, 0, 0), base + d * size * 0.8 + (-0.02, size * 0.42, 0)], 8)
                horns.append(tilt(k.horn(path, 0.028, 6)))
                horns.append(tilt(k.tube(np.array((base - d * 0.004, base + d * 0.012)), 0.036, sides=8)))
        else:
            gold.append(tilt(k.studs([r * (0.0, 1.0, 0.0) + (0, 0.004, 0)], [(0, 1, 0)], 0.026, 8, 4, 0.7)))

        steel += arm()
        gold.append(k.tube(k.ring(0.066, 0.062, -0.593, 12), 0.0045, sides=4, closed=True))
        gold.append(k.tube(k.ring(0.068, 0.064, -0.2, 12), 0.0045, sides=4, closed=True))
        steel += fist() if side == "R" else claw()
        flip = (lambda s: s) if side == "R" else (lambda s: s.mirror())
        f.add("Arm" + side, "ArmPlate", "Steel", THORN if grand else STEEL, *(flip(s) for s in steel), tris=820)
        if horns:
            f.add("Arm" + side, "Thorns", "Steel", EDGE, *(flip(s) for s in horns), tris=260)
        f.add("Arm" + side, "ArmGilt", "Gold", GOLD, *(flip(s) for s in gold), tris=240)


def claw():
    out = [k.orb(0.03, 0.042, 0.04, 10, 6).move(0, -0.625, 0.002)]
    for i in range(4):
        z = 0.034 - i * 0.022
        long = (0.085, 0.1, 0.096, 0.078)[i]
        p = k.smooth([(0.004, -0.648, z), (0.018, -0.648 - long * 0.45, z * 1.35), (0.004, -0.648 - long * 0.85, z * 1.5), (-0.022, -0.648 - long, z * 1.5)], 6)
        out.append(k.tube(p, (0.0115, 0.0125, 0.0105, 0.0095, 0.007, 0.002), sides=5))
    out.append(k.tube(k.smooth([(-0.006, -0.61, 0.036), (-0.018, -0.645, 0.066), (-0.03, -0.69, 0.07)], 6), (0.013, 0.012, 0.009, 0.002), sides=6))
    return out


# ---------------------------------------------------------------- legs

def legs(f):
    f.both("Leg", "LegPlate", "Steel", STEEL, *leg(), tris=660)
    f.both("Leg", "LegGilt", "Gold", GOLD, k.tube(k.ring(0.063, 0.063, -0.468, 12), 0.0045, sides=4, closed=True), k.tube(k.ring(0.052, 0.052, -0.832, 12), 0.0045, sides=4, closed=True), tris=130)


# ---------------------------------------------------------------- the sword: two blades on one hilt

def blade(x, lean, tip, seed, chipped=False):
    n = 20 if chipped else 13
    y = np.linspace(0.075, tip, n)
    t = np.linspace(0, 1, n)
    cx = x + lean * t ** 3
    w = 0.034 * np.interp(t, (0, 0.1, 0.8, 0.93, 1), (0.85, 1, 0.86, 0.55, 0.02))
    outer = w.copy()
    if chipped:
        rng = np.random.default_rng(seed)
        outer[2:-3] *= 1 - 0.45 * (rng.random(n - 5) > 0.68)
    thick = 0.0085 * np.interp(t, (0, 0.85, 1), (1, 0.7, 0.08))
    s = np.sign(x)
    v, faces = [], []
    for i in range(n):
        v += [(cx[i] + s * outer[i], y[i], 0), (cx[i] + s * outer[i] * 0.2, y[i], thick[i]), (cx[i] - s * w[i] * 0.72, y[i], thick[i] * 0.45), (cx[i] - s * w[i] * 0.72, y[i], -thick[i] * 0.45), (cx[i] + s * outer[i] * 0.2, y[i], -thick[i])]
    for i in range(n - 1):
        faces += [(i * 5 + j, i * 5 + (j + 1) % 5, i * 5 + 5 + (j + 1) % 5, i * 5 + 5 + j) for j in range(5)]
    faces += [tuple(range(5))[::-1], tuple((n - 1) * 5 + j for j in range(5))]
    return k.Shape(v, faces)


def sword(f):
    f.add("Grip", "Blade", "Steel", "9A9CA8", blade(0.036, 0.018, 1.46, 1), angle=25)
    f.add("Grip", "BladeDark", "Steel", THORN, blade(-0.036, -0.03, 1.27, 4, chipped=True), angle=25)
    f.add("Grip", "SwordRune", "Glow", FIRE, k.tube([(0, 0.1, 0), (0, 0.5, 0), (0, 0.92, 0)], (0.0055, 0.0065, 0.0015), (0.003, 0.0035, 0.001), 4), glow=1.7)
    gold = [k.tube(k.smooth([(-0.23, 0.13, 0), (-0.17, 0.062, 0), (-0.07, 0.042, 0), (0, 0.05, 0), (0.07, 0.042, 0), (0.17, 0.062, 0), (0.23, 0.13, 0)], 13), (0.007, 0.012, 0.014, 0.018, 0.02, 0.018, 0.014, 0.012, 0.007), sides=6)]
    for s in (1, -1):
        gold.append(k.orb(0.016, 0.02, 0.016, 8, 5).move(s * 0.232, 0.142, 0))
        gold.append(k.horn(k.smooth([(s * 0.11, 0.05, 0), (s * 0.13, 0.1, 0), (s * 0.108, 0.135, 0)], 6), 0.009, 6))
    for y in (0.34, 0.62):
        gold.append(bar([(-0.066, y, 0), (0.066, y, 0)], 0.011, 0.0125, 8, up=(0, 0, 1)))
    gold.append(k.orb(0.046, 0.04, 0.022, 10, 6).move(0, 0.06, 0))
    gold.append(k.lathe([(0, -0.345), (0.014, -0.34), (0.032, -0.318), (0.034, -0.296), (0.02, -0.272), (0.0, -0.268)], 10))
    for i in range(5):
        a = rad(i * 72)
        gold.append(k.horn([(math.sin(a) * 0.026, -0.325, math.cos(a) * 0.026), (math.sin(a) * 0.036, -0.365, math.cos(a) * 0.036)], 0.009, 5))
    f.add("Grip", "SwordHilt", "Gold", GOLD, *gold, tris=520)
    f.add("Grip", "SwordGem", "Glow", FIRE, k.gem(0.015, 0.019, 0.012).move(0, 0.06, 0.018), k.gem(0.015, 0.019, 0.012).turn(0, 180, 0).move(0, 0.06, -0.018), glow=1.5)
    wrap = k.tube(np.stack((np.zeros(15), np.linspace(-0.27, 0.035, 15), np.zeros(15)), axis=1), [0.0165 if i % 2 else 0.0195 for i in range(15)], sides=7)
    f.add("Grip", "SwordHandle", "Leather", HIDE, wrap, tris=140)


# ---------------------------------------------------------------- the last phase: both kings in one body

def as_one(f):
    """The wound where the two halves meet. The game shows it when the king and his shadow join."""
    rng = np.random.default_rng(21)
    y = np.linspace(0.02, 0.6, 15)
    a = 0.16 * (rng.random(15) - 0.5) * np.where(np.arange(15) % 2, 1, -1)
    seam = body(a, y, 0.012)
    cracks = [k.tube(seam, np.interp(y, (0, 0.3, 0.6), (0.004, 0.011, 0.005)), 0.006, 4)]
    for i in (3, 6, 9, 12):
        side = 1 if i % 2 else -1
        cracks.append(k.horn(body(np.array((a[i], a[i] + side * 0.14, a[i] + side * 0.24)), np.array((y[i], y[i] + 0.03, y[i] + 0.022)), 0.012), 0.006, 4))
    f.add("AsOneSeam", "Seam", "Glow", "9966FF", *cracks, glow=1.5)
    veins = []
    for lon, long in ((0.3, 0.2), (1.5, 0.24), (-0.9, 0.17)):
        t = np.linspace(0, 1, 7)
        at = lon + 0.22 * np.array((0, 1, -0.4, 0.8, -0.8, 0.5, 0))
        veins.append(k.tube(np.stack((-np.sin(at) * 0.066, -0.1 - long * t, np.cos(at) * 0.066), axis=1), (0.002, 0.005, 0.005, 0.001), (0.003, 0.004, 0.004, 0.001), 4))
    f.add("AsOneArm", "ArmVeins", "Glow", "9966FF", *veins, glow=1.5)
    f.add("AsOneEye", "ShadeEye", "Glow", "9966FF", k.orb(0.0115, 0.0085, 0.008, 7, 5).move(-0.033, 0.12, 0.0985), glow=2.4)
