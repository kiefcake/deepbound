"""Ossric, the Hollow King: his own tomb effigy, risen. Ivory plate round nothing, a hole through the chest where a cold
flame hangs, and a crown of six swords that leaves his head for the last phase."""
import math

import numpy as np

import forge as k
from armour import arm, fist, leg, mount
from cloth import drape
from figure import Figure

IVORY, PALE = "B9AE96", "DDD2B6"
GOLD = "C4963C"
ROBE, LINING = "2F4468", "141C2B"
VOID, SLATE = "0B0D13", "565B6B"
VELLUM, SEAL = "D6C8A2", "7C1D22"
COLD = "73C7FF"

rad = np.radians
SWORDS = ((0, 6, 1.12), (46, 17, 1.0), (-46, 17, 1.0), (98, 30, 0.86), (-98, 30, 0.86), (180, 10, 1.0))


def make():
    f = Figure("HollowKing", {
        "SwordCrown": ("Head", (0, 0.178, -0.008), (-4, 0, 0)),
        "Beard": ("Head", (0, 0, 0), (0, 0, 0)),
        "TrainHang": ("Hips", (0, 0, 0), (0, 0, 0)),
        "KingHalo": ("Torso", (0, 1.2, 0), (0, 0, 0)),
        "HollowFire": ("Head", (0, 0.17, -0.012), (0, 0, 0)),
        "HollowCracks": ("Torso", (0, 0, 0), (0, 0, 0)),
    }, late=("KingHalo", "HollowFire", "HollowCracks"), early=("SwordCrown",))
    head(f)
    crown(f)
    torso(f)
    robe(f)
    arms(f)
    legs(f)
    sword(f)
    return f


# ---------------------------------------------------------------- head: a carved mask with nothing behind it

def head(f):
    c = k.Clay((-0.13, -0.12, -0.15), (0.13, 0.27, 0.17), 0.0028)
    c.add(c.ball((0, 0.135, -0.012), (0.09, 0.115, 0.106)), 0.001)
    c.add(c.ball((0, 0.06, 0.035), (0.066, 0.085, 0.072)), 0.03)
    c.both(lambda s: c.ball((s * 0.05, 0.09, 0.07), (0.024, 0.016, 0.026), (0, s * 35, s * 10)), 0.018)
    c.both(lambda s: c.path([(s * 0.006, 0.137, 0.112), (s * 0.036, 0.153, 0.104), (s * 0.072, 0.158, 0.066)], [0.009, 0.0125, 0.007]), 0.006)
    c.both(lambda s: c.ball((s * 0.036, 0.121, 0.104), (0.027, 0.019, 0.04), (0, 0, s * 14)), 0.006, cut=True)
    c.add(c.path([(0, 0.148, 0.1), (0, 0.12, 0.119), (0, 0.092, 0.131), (0, 0.083, 0.12)], [0.008, 0.009, 0.0115, 0.008]), 0.008)
    c.both(lambda s: c.ball((s * 0.013, 0.086, 0.112), (0.009, 0.007, 0.01)), 0.006)
    c.add(c.path([(-0.025, 0.054, 0.098), (-0.008, 0.061, 0.109), (0.008, 0.061, 0.109), (0.025, 0.054, 0.098)], [0.004, 0.0065, 0.0065, 0.004]), 0.005)
    c.add(c.path([(-0.02, 0.044, 0.098), (0, 0.041, 0.107), (0.02, 0.044, 0.098)], [0.004, 0.0075, 0.004]), 0.005)
    c.add(c.rod((0, -0.12, -0.02), (0, 0.04, -0.01), 0.045), 0.02)
    c.cut(c.ball((0, 0.21, -0.012), (0.074, 0.12, 0.088)), 0.006)
    # A piece broken out of the left temple shows there is no one inside.
    c.cut(c.ball((-0.072, 0.092, 0.058), (0.034, 0.034, 0.036), (0, 0, 30)), 0.003)
    c.cut(c.path([(-0.085, 0.12, 0.05), (-0.064, 0.07, 0.085), (-0.058, 0.04, 0.09)], [0.016, 0.009, 0.002]), 0.003)
    f.add("Head", "Mask", "Bone", PALE, c.skin(1250))
    f.add("Head", "MaskHollow", "Dark", VOID, k.orb(0.077, 0.1, 0.09, 10, 7).move(0, 0.13, -0.012))
    for s, side in ((1, "R"), (-1, "L")):
        f.add("Head", "Eye" + side, "Glow", COLD, k.orb(0.011, 0.0065, 0.005, 8, 5).turn(0, 0, s * 14).move(s * 0.036, 0.121, 0.079), glow=2.2)

    # The carved beard: ringlets cut in tiers and squared off, as stone kings wear it.
    curls = []
    for x, long, z in ((0, 0.25, 0.104), (0.024, 0.24, 0.1), (-0.024, 0.24, 0.1), (0.047, 0.215, 0.084), (-0.047, 0.215, 0.084)):
        t = np.linspace(0, 1, 13)
        path = np.column_stack((x * (1 - 0.12 * t), 0.034 - long * t, z + 0.045 * t))
        curls.append(k.tube(path, np.where(np.arange(13) % 2, 0.0165, 0.0105), np.where(np.arange(13) % 2, 0.019, 0.0125), 6, up=(0, 0, 1)))
    f.add("Beard", "Beard", "Bone", IVORY, *curls, angle=50)
    f.add("Beard", "BeardBands", "Gold", GOLD, *(k.tube(np.stack((np.sin(a) * w, np.full(14, y), np.cos(a) * 0.026 + z), axis=1), 0.007, sides=4, closed=True)
                                                 for a in (rad(np.arange(14) * 360 / 14),) for w, y, z in ((0.062, -0.075, 0.114), (0.056, -0.155, 0.13))))


# ---------------------------------------------------------------- the crown of swords

def small_sword(whole):
    """One of the six, guard at y = 0. Set in the crown it has no handle."""
    y = np.array((0.0, 0.05, 0.27, 0.35, 0.41))
    blade = [k.tube(np.column_stack((0 * y, y, 0 * y)), (0.027, 0.036, 0.032, 0.021, 0.0008), (0.0075, 0.0075, 0.0065, 0.005, 0.0006), 4, up=(0, 0, 1))]
    gold = [k.tube(k.smooth([(-0.062, 0.018, 0), (-0.03, 0.001, 0), (0.03, 0.001, 0), (0.062, 0.018, 0)], 7), (0.0065, 0.009, 0.0065), sides=5), k.orb(0.017, 0.016, 0.013, 6, 4).move(0, 0.004, 0)]
    if whole:
        gold += [k.tube([(0, -0.09, 0), (0, 0, 0)], 0.0085, sides=5), k.orb(0.016, 0.016, 0.013, 6, 4).move(0, -0.098, 0)]
    return blade, gold


def crown(f):
    band = lambda u, v: np.stack((np.sin(2 * np.pi * u) * (0.098 + 0.008 * v), v * 0.05, np.cos(2 * np.pi * u) * (0.114 + 0.008 * v)), axis=-1)
    gold = [k.sheet(band, 22, 1, closed=True, thick=0.007), *(k.tube(k.ring(rx, rz, y, 22), 0.006, sides=4, closed=True) for rx, rz, y in ((0.099, 0.115, 0), (0.108, 0.124, 0.051)))]
    ivory = []
    for a, lean, size in SWORDS:
        at = k.unity_euler(0, a, 0) @ np.array((0, 0, 1.0))
        # Blades stand broadside to the front, so the crown fans out like a sunburst.
        face = lambda s: s if a in (0, 180) else s.turn(0, a * 0.28, 0)
        lift = lambda s: s.scale(size).turn(0, 0, -math.copysign(lean, a) if a not in (0, 180) else 0).turn(-lean if a == 180 else 0, 0, 0).move(at[0] * 0.108, 0.052, at[2] * 0.124)
        blade, hilt = small_sword(False)
        ivory += [lift(face(s)) for s in blade]
        gold += [lift(face(s)) for s in hilt]
    f.add("SwordCrown", "Crown", "Gold", "D3A548", *gold)
    f.add("SwordCrown", "CrownBlades", "Bone", "E2DAC4", *ivory, angle=20)
    # On the brow, not the crown: the gem stays when the crown leaves him.
    f.add("Head", "GemMount", "Gold", "D3A548", *mount((0, 0.212, 0.146), [(0, 0.158, 0.082), (0.024, 0.166, 0.076), (-0.024, 0.166, 0.076)]))

    blades, hilts, edges = [], [], []
    for i in range(6):
        place = lambda s: s.turn(62, 0, 0).move(0, 0.03, 0.4).turn(0, i * 60, 0)
        blade, hilt = small_sword(True)
        blades += [place(s.scale(1.25)) for s in blade]
        hilts += [place(s.scale(1.25)) for s in hilt]
        edges.append(place(k.tube([(0, 0.05, 0), (0, 0.24, 0), (0, 0.42, 0)], (0.004, 0.004, 0.001), (0.0105, 0.0095, 0.002), 4, up=(0, 0, 1))))
    f.add("KingHalo", "HaloBlades", "Bone", "EFE7D0", *blades, angle=20)
    f.add("KingHalo", "HaloHilts", "Gold", "D3A548", *hilts, k.tube(k.ring(0.32, 0.32, 0.0, 30), 0.011, sides=4, closed=True))
    f.add("KingHalo", "HaloEdges", "Glow", COLD, *edges, glow=1.0)

    tongues = []
    rng = np.random.default_rng(4)
    for i in range(6):
        a, tall = i * 60 + 20 * rng.random(), 0.13 + 0.09 * rng.random() + (0.1 if i == 0 else 0)
        s, c, r = math.sin(rad(a)), math.cos(rad(a)), 0.0 if i == 0 else 0.045
        tongues.append(k.horn(k.smooth([(s * r * 0.8, -0.04, c * r * 0.8), (s * r * 1.25, tall * 0.35, c * r * 1.25), (s * r * 0.5 + 0.02 * c, tall * 0.7, c * r * 0.5), (s * r - 0.01, tall, c * r - 0.02)], 7), 0.03 if i == 0 else 0.021, 5))
    f.add("HollowFire", "HeadFlame", "Glow", COLD, *tongues, glow=0.9)


# ---------------------------------------------------------------- the empty cuirass

HOLE = (0.0, 0.375)


def torso(f):
    c = k.Clay((-0.26, -0.03, -0.2), (0.26, 0.66, 0.22), 0.0055)
    c.add(c.ball((0, 0.43, -0.004), (0.205, 0.175, 0.15)), 0.001)
    c.add(c.ball((0, 0.2, 0), (0.138, 0.2, 0.108)), 0.05)
    c.add(c.ball((0, 0.02, 0), (0.158, 0.05, 0.122)), 0.03)
    c.both(lambda s: c.ball((s * 0.085, 0.45, 0.085), (0.09, 0.08, 0.06)), 0.03)
    c.add(c.path([(0, 0.55, -0.01), (0, 0.64, -0.012)], [0.09, 0.066]), 0.04)
    for y in (0.13, 0.18, 0.23):
        c.cut(c.path([(-0.13, y + 0.02, 0.07), (0, y - 0.012, 0.118), (0.13, y + 0.02, 0.07)], 0.006), 0.008)
    c.cut(c.rod((*HOLE, -0.3), (*HOLE, 0.3), 0.096), 0.01)
    f.add("Torso", "Cuirass", "Bone", IVORY, c.skin(1700))
    f.add("Torso", "HollowWall", "Dark", VOID, k.lathe([(0.0915, -0.1), (0.0885, 0.0), (0.0915, 0.1)], 18).turn(90, 0, 0).move(*HOLE, 0))

    # Broken plate bent outward round the hole.
    rng = np.random.default_rng(6)
    shards, trim = [], []
    for i in range(11):
        a = rad(i * 360 / 11 + 9 * rng.random())
        d = np.array((math.sin(a), math.cos(a), 0))
        base = c.front(HOLE[0] + d[0] * 0.112, HOLE[1] + d[1] * 0.112)
        long = 0.035 + 0.045 * rng.random()
        shards.append(k.horn([base - (0, 0, 0.012), base + d * long * 0.35 + (0, 0, long * 0.6), base + d * long * 0.8 + (0, 0, long)], 0.02, 4, 0.45, up=(0, 0, 1)))
    f.add("Torso", "TornEdge", "Bone", PALE, *shards, angle=20)
    a = rad(np.arange(0, 360, 18))
    trim.append(k.tube([c.front(HOLE[0] + math.sin(x) * 0.108, HOLE[1] + math.cos(x) * 0.108, 0.002) for x in a], 0.0085, sides=5, closed=True))
    for s in (1, -1):
        trim.append(k.tube(k.smooth([c.front(s * x, y, 0.003) for x, y in ((0.03, 0.592), (0.09, 0.57), (0.15, 0.52), (0.16, 0.44), (0.13, 0.34), (0.1, 0.25), (0.045, 0.21), (0.0, 0.2))], 18), 0.0065, sides=4))
    trim.append(k.lathe([(0.075, 0.625), (0.083, 0.632), (0.083, 0.648), (0.073, 0.652)], 16, 0.95))
    f.add("Torso", "Gilding", "Gold", GOLD, *trim)

    flame = [k.horn(k.smooth([(0, -0.055, 0), (0.012, -0.01, 0), (-0.008, 0.035, 0), (0.004, 0.085, 0)], 8), 0.03, 7, 0.7),
             k.horn(k.smooth([(0.014, -0.05, 0.004), (0.034, -0.01, 0.004), (0.02, 0.04, 0)], 6), 0.017, 5),
             k.horn(k.smooth([(-0.014, -0.05, 0.004), (-0.036, -0.018, 0.004), (-0.026, 0.022, 0)], 6), 0.017, 5)]
    f.add("Torso", "Hollow", "Glow", COLD, *(s.move(*HOLE, 0.02) for s in flame), glow=1.3)

    cracks = []
    for ang, long in ((24, 0.07), (62, 0.07), (148, 0.06), (172, 0.14), (196, 0.13), (216, 0.055), (300, 0.065), (338, 0.08)):
        d, n = np.array((math.sin(rad(ang)), math.cos(rad(ang)))), np.array((math.cos(rad(ang)), -math.sin(rad(ang))))
        pts = [np.array(HOLE) + d * (0.112 + long * t) + n * 0.018 * z for t, z in ((0, 0), (0.3, 0.8), (0.55, -0.5), (0.8, 0.6), (1, 0))]
        cracks.append(k.horn([c.front(*p, 0.0015) for p in pts], 0.008, 4))
    f.add("HollowCracks", "Cracks", "Glow", COLD, *cracks, glow=1.1)


# ---------------------------------------------------------------- belt, decrees and robe

def robe(f):
    ivory, gold = [], [k.tube(k.ring(0.166, 0.132, 0.012, 22), 0.013, 0.02, 5, closed=True)]
    # A skirt of long effigy plates, open in front.
    for ang in (-76, -36, 36, 76):
        def plate(u, v):
            w = np.interp(v, (0, 0.7, 1), (0.05, 0.066, 0.006))
            x = (2 * u - 1) * w
            return np.stack((x, -0.25 * v, 0.055 * v - 2.6 * x ** 2 + 0.008 * np.exp(-(x / 0.01) ** 2)), axis=-1)
        place = lambda s: s.turn(0, ang, 0).move(math.sin(rad(ang)) * 0.168, 0.0, math.cos(rad(ang)) * 0.134)
        ivory.append(place(k.sheet(plate, 6, 5, thick=0.008)))
        v = np.linspace(0.03, 1, 6)
        gold.append(place(k.tube(np.concatenate((plate(np.zeros(6), v), plate(np.ones(6), v)[::-1][1:])), 0.0055, sides=4)))
    f.add("Hips", "Plates", "Bone", IVORY, *ivory, tris=340)
    gold.append(k.extrude([(0, 0.05), (0.036, 0.022), (0.036, -0.022), (0, -0.05), (-0.036, -0.022), (-0.036, 0.022)], 0.016, 0.005).move(0, 0.01, 0.142))
    f.add("Hips", "Belt", "Gold", GOLD, *gold, tris=560)

    # His decrees: sealed strips of vellum hung from the belt.
    strips, seals = [], []
    for x, long, bend in ((-0.085, 0.42, 0.02), (-0.03, 0.56, -0.015), (0.032, 0.48, 0.02), (0.084, 0.36, -0.02)):
        z = 0.15 - 2.4 * x ** 2
        path = [(x, -0.02, z), (x + bend, -0.02 - long * 0.35, z + 0.03), (x - bend, -0.02 - long * 0.7, z + 0.03), (x + bend * 0.5, -0.02 - long, z + 0.055)]
        strips.append(k.ribbon(path, 0.0215, 0.005, lambda t, b=bend: (1, b * 4 * math.sin(t * 5), 0.25 * math.sin(t * 6)), 8))
        seals.append(k.orb(0.02, 0.02, 0.009, 8, 4).move(x + bend * 0.45, -0.02 - long * 0.93, z + 0.06))
    f.add("Hips", "Decrees", "Cloth", VELLUM, *strips, angle=80)
    f.add("Hips", "Seals", "Cloth", SEAL, *seals, angle=80)

    def side(u, v):
        a = rad(40 + 75 * u)
        r = np.interp(v, (0, 0.3, 1), (0.15, 0.195, 0.3))
        fold = (np.sin(a * 13) * 0.02 + np.sin(a * 5) * 0.012) * v
        return np.stack((np.sin(a) * (r + fold), -0.01 - 0.8 * v, np.cos(a) * (r + fold) * 0.88), axis=-1)

    robe = k.sheet(side, 18, 6, thick=0.01)
    u = np.linspace(0, 1, 19)
    hem = k.tube(side(u, np.full(19, 0.97)), 0.0125, 0.02, 4, up=(0, 1, 0))
    f.add("Hips", "Robe", "Cloth", ROBE, robe, robe.mirror(), angle=90)
    f.add("Hips", "RobeHem", "Gold", GOLD, hem, hem.mirror())
    outside, inside = drape(top_y=0.0, length=0.9, gather=(0.2, 0.17), cloth_width=1.7, tris=1200, seed=31, torn=0.03)
    f.add("TrainHang", "Train", "Cloth", ROBE, outside, angle=180)
    f.add("TrainHang", "TrainLining", "Cloth", LINING, inside, angle=180)


# ---------------------------------------------------------------- arms and legs

def tier(reach, drop, high, lip):
    """One flared shoulder plate round a leaning axis, cut back on the side of the neck."""
    prof = np.array([(0.035, high), (reach * 0.55, high * 0.82), (reach * 0.85, high * 0.42), (reach, 0.0), (reach * 1.09, lip)])

    def fn(u, v):
        a = 2 * np.pi * u
        t = np.linspace(0, 1, len(prof))
        r = np.interp(v, t, prof[:, 0]) * (1 - 0.46 * np.clip(-np.sin(a), 0, 1) ** 1.5) * (1 + 0.03 * np.cos(8 * a) * v)
        return np.stack((np.sin(a) * r, drop + np.interp(v, t, prof[:, 1]), np.cos(a) * r * 0.92), axis=-1)
    return fn


def arms(f):
    lean = lambda s: s.turn(0, 0, -30).move(0.012, 0.03, 0)
    plates, gold = [], []
    for fn in (tier(0.25, -0.1, 0.09, 0.03), tier(0.205, -0.02, 0.085, 0.026), tier(0.15, 0.06, 0.075, 0.022)):
        plates.append(lean(k.sheet(fn, 24, 4, closed=True, thick=0.009)))
        u = np.linspace(0, 1, 24, endpoint=False)
        gold.append(lean(k.tube(fn(u, np.ones(24)), 0.0075, sides=4, closed=True)))
    gold.append(lean(k.lathe([(0.0, 0.215), (0.012, 0.185), (0.032, 0.16), (0.04, 0.13), (0.022, 0.12)], 8)))
    f.both("Arm", "Pauldron", "Bone", PALE, *plates, tris=900)
    f.both("Arm", "PauldronGilt", "Gold", GOLD, *gold)
    f.both("Arm", "ArmPlate", "Steel", SLATE, *arm(), *fist(), tris=760)
    f.both("Arm", "ArmGilt", "Gold", GOLD, *(k.tube(k.ring(r, r * 0.94, y, 12), 0.005, sides=4, closed=True) for r, y in ((0.067, -0.593), (0.066, -0.42), (0.07, -0.2))))


def legs(f):
    f.both("Leg", "LegPlate", "Steel", SLATE, *leg(), tris=640)
    f.both("Leg", "LegGilt", "Gold", GOLD, *(k.tube(k.ring(r, r, y, 12), 0.005, sides=4, closed=True) for r, y in ((0.064, -0.468), (0.053, -0.832))))


# ---------------------------------------------------------------- the sword of state

def sword(f):
    y = np.array((0.05, 0.16, 0.9, 1.08, 1.22))
    f.add("Grip", "Blade", "Bone", "C9C4B4", k.tube(np.column_stack((0 * y, y, 0 * y)), (0.046, 0.056, 0.05, 0.036, 0.001), (0.0125, 0.0125, 0.01, 0.007, 0.0008), 4, up=(0, 0, 1)), angle=20)
    f.add("Grip", "SwordRune", "Glow", COLD, k.tube([(0, 0.12, 0), (0, 0.55, 0), (0, 0.98, 0)], (0.006, 0.006, 0.001), (0.0145, 0.0135, 0.004), 4, up=(0, 0, 1)), glow=1.6)
    gold = [k.tube(k.smooth([(-0.2, 0.1, 0), (-0.14, 0.05, 0), (0, 0.04, 0), (0.14, 0.05, 0), (0.2, 0.1, 0)], 11), (0.009, 0.014, 0.019, 0.014, 0.009), sides=6), k.orb(0.05, 0.036, 0.024, 10, 6).move(0, 0.05, 0),
            k.tube(k.ring(0.032, 0.032, 0, 10), 0.012, sides=5, closed=True).turn(90, 0, 0).move(0, -0.305, 0)]
    for s in (1, -1):
        gold.append(k.orb(0.017, 0.021, 0.017, 7, 5).move(s * 0.203, 0.108, 0))
        gold.append(k.horn(k.smooth([(s * 0.07, 0.05, 0), (s * 0.085, 0.1, 0), (s * 0.064, 0.15, 0)], 6), 0.011, 5))
    f.add("Grip", "SwordHilt", "Gold", GOLD, *gold)
    f.add("Grip", "SwordHandle", "Leather", "2A3448", k.tube(np.stack((np.zeros(13), np.linspace(-0.27, 0.03, 13), np.zeros(13)), axis=1), [0.0165 if i % 2 else 0.0195 for i in range(13)], sides=7), tris=140)
