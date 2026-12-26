"""The Gravewarden: a walking crypt. A gabled helm for a roof, headstones on his back, and the crypt's own door on his
arm. When he throws the door away the vault in his chest stands open and the stones are broken."""
import math

import numpy as np

import forge as k
from armour import arm, bar, dome, fist, leg
from figure import Figure

IRON, DARK_IRON, RUST = "6F7279", "4A464C", "6E4A32"
STONE, MOSS = "8D8A7C", "5E6B46"
WOOD, BRONZE = "5A3E28", "A07C42"
SHROUD, ROT = "AA9E80", "544B3A"
BONE, VOID = "CFC19C", "0C0B0C"
EMBER, SOUL = "FF8A2E", "7FE0B8"

rad = np.radians


def make():
    f = Figure("Gravewarden", {
        "ShieldMount": ("ArmL", (-0.06, -0.4, 0.12), (0, -90, 0)),
        "Headstones": ("Torso", (0, 0, 0), (0, 0, 0)),
        "BrokenStones": ("Torso", (0, 0, 0), (0, 0, 0)),
        "SoulLanterns": ("Torso", (0, 0, 0), (0, 0, 0)),
        "VaultShut": ("Torso", (0, 0, 0), (0, 0, 0)),
        "VaultOpen": ("Torso", (0, 0, 0), (0, 0, 0)),
        "MaceHead": ("Grip", (0, 0, 0), (0, 0, 0)),
        "GraveFlail": ("Grip", (0, 0, 0), (0, 0, 0)),
    }, late=("BrokenStones", "VaultOpen", "GraveFlail"), early=("ShieldMount", "Headstones", "VaultShut", "MaceHead"))
    helm(f)
    torso(f)
    stones(f)
    hips(f)
    limbs(f)
    door(f, "ShieldMount")
    weapon(f)
    return f


# ---------------------------------------------------------------- the helm: a chapel front

def helm(f):
    front = [(-0.098, -0.09), (0.098, -0.09), (0.122, 0.1), (0, 0.32), (-0.122, 0.1)]
    house = k.extrude(front, 0.25, 0.014).move(0, 0, -0.005)
    # The jaw end narrows, so he looks down his nose instead of being a plain box.
    iron = [house.map(lambda v: v * np.stack((1 - 0.12 * np.clip((0.02 - v[:, 1]) / 0.07, 0, 1), np.ones(len(v)), 1 + 0.12 * np.clip((0.12 - v[:, 1]) / 0.17, 0, 1) * (v[:, 2] > 0)), axis=1))]
    f.add("Head", "Helm", "Steel", "5F5A58", *iron, angle=30)

    roof, ridge = [], []
    for s in (1, -1):
        for row in range(3):
            t0, t1 = row / 3 - 0.02, (row + 1) / 3 + 0.05
            a, b = np.array((s * 0.005, 0.342)), np.array((s * 0.146, 0.082))
            p, q = a + (b - a) * t0, a + (b - a) * t1
            n = np.array((s * 0.88, 0.48)) * (0.004 + 0.006 * 1)
            roof.append(k.sheet(lambda u, v, p=p, q=q, n=n: np.stack((p[0] + (q[0] - p[0]) * v + n[0] * (0.3 + v), p[1] + (q[1] - p[1]) * v + n[1] * (0.3 + v) - 0.004 * np.abs(np.sin(u * 5 * np.pi)) * v, -0.155 + 0.31 * u), axis=-1), 10, 1, thick=0.011))
    f.add("Head", "Roof", "Steel", DARK_IRON, *roof, angle=25)
    ridge.append(bar([(0, 0.35, -0.16), (0, 0.35, 0.16)], 0.011, 0.014, 4, up=(0, 1, 0)))
    ridge += [k.tube([(0, 0.34, 0.15), (0, 0.46, 0.15)], (0.012, 0.007), sides=5), k.tube([(-0.036, 0.415, 0.15), (0.036, 0.415, 0.15)], 0.008, sides=5)]
    # Pinnacles on the corners, as on a tomb.
    for s in (1, -1):
        for z in (0.125, -0.13):
            ridge += [bar([(s * 0.128, -0.02, z), (s * 0.136, 0.13, z)], 0.017, 0.017, 4), k.horn([(s * 0.136, 0.13, z), (s * 0.139, 0.2, z), (s * 0.142, 0.29, z)], 0.025, 4)]
    # The west window: a pointed arch round the visor slits.
    arch = lambda w, h, y: k.smooth([(w, y, 0), (w, y + h * 0.5, 0), (w * 0.62, y + h * 0.82, 0), (0, y + h, 0), (-w * 0.62, y + h * 0.82, 0), (-w, y + h * 0.5, 0), (-w, y, 0)], 15)
    ridge.append(k.tube(arch(0.084, 0.27, -0.03) + (0, 0, 0.133), 0.0085, 0.01, 4, up=(0, 0, 1)))
    ridge.append(bar([(0, -0.09, 0.148), (0, 0.06, 0.142), (0, 0.24, 0.133)], 0.011, 0.014, 4, up=(0, 0, 1)))
    f.add("Head", "HelmTrim", "Steel", RUST, *ridge)
    slot = [k.extrude([(-0.033, -0.015), (0.033, -0.015), (0.033, 0.009), (0.005, 0.017), (-0.033, 0.009)], 0.012).turn(0, 0, s * 13).move(s * 0.044, 0.105, 0.128) for s in (1, -1)]
    slot += [k.extrude([(-0.0055, -0.03), (0.0055, -0.03), (0.0055, 0.024), (0, 0.032), (-0.0055, 0.024)], 0.008).move(s * x, 0.02, 0.1375) for s in (1, -1) for x in (0.02, 0.04, 0.06)]
    f.add("Head", "Slit", "Dark", VOID, *slot)
    for s, side in ((1, "R"), (-1, "L")):
        f.add("Head", "Eye" + side, "Glow", EMBER, k.orb(0.019, 0.0075, 0.005, 8, 5).turn(0, 0, s * 13).move(s * 0.044, 0.103, 0.135), glow=2.0)


# ---------------------------------------------------------------- the trunk: a vault with a door in it

ARCH = [(0.082, 0.17), (0.082, 0.36), (0.055, 0.42), (0.0, 0.46)]


def torso(f):
    c = k.Clay((-0.32, -0.05, -0.27), (0.32, 0.68, 0.29), 0.007)
    c.add(c.ball((0, 0.39, -0.01), (0.265, 0.235, 0.205)), 0.001)
    c.add(c.ball((0, 0.14, 0.012), (0.225, 0.2, 0.185)), 0.06)
    c.both(lambda s: c.ball((s * 0.17, 0.5, -0.03), (0.12, 0.1, 0.13)), 0.04)
    c.add(c.path([(0, 0.55, -0.02), (0, 0.63, -0.01)], [0.13, 0.105]), 0.03)
    niche = np.minimum(c.path([(0, 0.21, 0.1), (0, 0.36, 0.1)], 0.088), c.rod((0, 0.36, 0.1), (0, 0.43, 0.1), 0.075, 0.03))
    depth = np.maximum(niche, 0.06 - c.z)
    column = np.minimum(np.maximum(np.abs(c.x) - 0.082, np.abs(c.y - 0.285) - 0.115), np.hypot(c.x / 1.15, c.y - 0.385) - 0.071)
    c.cut(np.maximum(np.minimum(depth, column), 0.055 - c.z), 0.006)
    f.add("Torso", "Cuirass", "Steel", IRON, c.skin(1500))
    f.add("Torso", "VaultDark", "Dark", VOID, k.extrude([(0.09, 0.16), (0.09, 0.38), (0, 0.47), (-0.09, 0.38), (-0.09, 0.16)], 0.004).move(0, 0, 0.062))

    outline = k.smooth([(x, y, 0) for x, y in ARCH] + [(-x, y, 0) for x, y in ARCH[::-1][1:]], 21) * (1.17, 1, 1)
    trim = [k.tube([c.front(x, y + 0.012, 0.002) for x, y, _ in outline], 0.013, sides=5)]
    trim.append(bar([(-0.125, 0.152, 0.205), (0.125, 0.152, 0.205)], 0.018, 0.02, 4, up=(0, 0, 1)))
    trim += [k.tube(k.ring(0.152, 0.142, 0.585, 18, z=-0.008), 0.02, 0.018, 6, closed=True)]
    for y, r in ((0.03, 0.222), (0.1, 0.236)):
        trim.append(k.tube(k.ring(r, r * 0.84, y, 22, z=0.012), 0.011, 0.018, 4, closed=True))
    # Tracery over the lit window in his back, which is his weak point.
    rose = lambda a, r, z: (np.sin(rad(a)) * r, 0.45 + np.cos(rad(a)) * r, z)
    trim += [k.tube([rose(a, 0.108, -0.212) for a in range(0, 360, 20)], 0.014, sides=6, closed=True), k.tube([rose(a, 0.036, -0.256) for a in range(0, 360, 36)], 0.007, sides=5, closed=True)]
    trim += [k.tube([rose(a, 0.104, -0.222), rose(a, 0.076, -0.246), rose(a, 0.036, -0.257)], 0.0065, sides=5) for a in range(0, 360, 45)]
    f.add("Torso", "Bands", "Steel", RUST, *trim)
    pts = [c.front(s * x, y, 0) for s in (1, -1) for x, y in ((0.13, 0.2), (0.135, 0.28), (0.135, 0.36), (0.115, 0.43), (0.075, 0.485))]
    f.add("Torso", "Rivets", "Steel", DARK_IRON, k.studs(pts, [(p[0], 0, 0.2) for p in pts], 0.011, 5, 3))

    def leaf(s, turn, out):
        shape = [(0, 0.17), (0.08, 0.17), (0.08, 0.36), (0.053, 0.415), (0, 0.45)]
        place = lambda q: q.move(-0.08, 0, 0).turn(0, turn, 0).move(0.08, 0, out)
        iron = [place(k.extrude(shape, 0.014, 0.003))]
        rust = [place(bar([(0.004, y, 0.009), (0.076, y, 0.009)], 0.0085, 0.004, 4)) for y in (0.21, 0.35)]
        rust.append(place(k.tube(k.ring(0.013, 0.013, 0, 8), 0.0035, sides=4, closed=True).turn(90, 0, 0).move(0.02, 0.275, 0.014)))
        flip = (lambda q: q) if s > 0 else (lambda q: q.mirror())
        return [flip(q) for q in iron], [flip(q) for q in rust]

    for pivot, turn, out in (("VaultShut", 0, 0.18), ("VaultOpen", 148, 0.212)):
        for s in (1, -1):
            iron, rust = leaf(s, turn, out)
            f.add(pivot, "VaultDoor", "Steel", DARK_IRON, *iron)
            f.add(pivot, "VaultStraps", "Steel", RUST, *rust)
    # Behind the doors: the skulls he guards, and the fire that keeps them.
    skulls = []
    for x, y, yaw, size in ((-0.036, 0.215, 14, 1.0), (0.04, 0.21, -18, 0.95), (0.0, 0.285, 4, 1.12)):
        q = k.Clay((-0.045, -0.05, -0.045), (0.045, 0.045, 0.05), 0.003)
        q.add(q.ball((0, 0.006, -0.004), (0.032, 0.033, 0.036)), 0.001)
        q.add(q.ball((0, -0.022, 0.013), (0.019, 0.018, 0.019)), 0.012)
        q.both(lambda s: q.ball((s * 0.0135, 0.0, 0.031), (0.0115, 0.011, 0.02)), 0.003, cut=True)
        q.cut(q.ball((0, -0.014, 0.034), (0.0045, 0.006, 0.01)), 0.002)
        skulls.append(q.skin(260).scale(size * 1.08).turn(4, yaw, 0).move(x, y, 0.105))
    f.add("VaultOpen", "VaultSkulls", "Bone", BONE, *skulls)
    fire = [k.horn(k.smooth([(x, 0.17, 0.09), (x + b, 0.17 + h * 0.4, 0.085), (x - b, 0.17 + h, 0.085)], 6), r, 5) for x, h, b, r in ((0, 0.27, 0.014, 0.02), (-0.052, 0.21, -0.01, 0.016), (0.055, 0.2, 0.012, 0.016), (0.026, 0.24, 0.008, 0.013))]
    f.add("VaultOpen", "VaultFire", "Glow", EMBER, *fire, glow=1.1)


# ---------------------------------------------------------------- headstones and lanterns

def headstone(broken, seed):
    """A round-headed stone, foot at y = 0, facing +z."""
    a = rad(np.linspace(0, 180, 11))
    top = [(math.cos(x) * 0.115, 0.27 + math.sin(x) * 0.115) for x in a]
    outline = [(-0.105, 0), (0.105, 0)] + top
    if broken:
        outline = [(-0.105, 0), (0.105, 0), (0.115, 0.2), (0.07, 0.172), (0.045, 0.21), (0.0, 0.155), (-0.03, 0.17), (-0.07, 0.11), (-0.113, 0.13)] if seed else \
                  [(-0.105, 0), (0.105, 0), (0.113, 0.1), (0.06, 0.15), (0.03, 0.13), (-0.01, 0.23), (-0.05, 0.215), (-0.08, 0.28), (-0.115, 0.265)]
    stone = [k.extrude(outline, 0.055, 0.012)]
    if not broken:
        stone += [k.tube(np.array([(math.cos(x) * 0.088, 0.27 + math.sin(x) * 0.088, 0.028) for x in a]), 0.0075, sides=4)]
        stone += [bar([(0, 0.15, 0.029), (0, 0.33, 0.029)], 0.012, 0.008), bar([(-0.045, 0.28, 0.029), (0.045, 0.28, 0.029)], 0.012, 0.008)]
    return stone


def stones(f):
    """Their backs lean on an iron yoke behind the shoulders, where a raised arm passes in front of them."""
    seat = lambda s, side: s.scale(1.12).turn(-10, side * 16, -side * 17).move(side * 0.225, 0.56, -0.17)
    for side in (1, -1):
        f.add("Headstones", "Headstone", "Bone", STONE, *(seat(s, side) for s in headstone(False, 0)), angle=30)
        f.add("BrokenStones", "HeadstoneStump", "Bone", STONE, *(seat(s, side) for s in headstone(True, side > 0)), angle=30)
        cracks = [k.horn([(x, 0.02, 0.031), (x + 0.014, 0.05, 0.031), (x - 0.006, 0.085, 0.031), (x + 0.008, 0.115, 0.03)], 0.007, 4) for x in (-0.05, 0.03)]
        f.add("BrokenStones", "StoneEmbers", "Glow", EMBER, *(seat(s, side) for s in cracks), glow=1.0)
        moss = [k.orb(0.034, 0.012, 0.012, 7, 4).move(x, y, 0.028) for x, y in ((-0.075, 0.03), (-0.035, 0.018), (0.06, 0.022))]
        f.add("Torso", "Moss", "Cloth", MOSS, *(seat(s, side) for s in moss), angle=80)
    yoke = [k.tube(k.smooth([(-0.33, 0.62, -0.15), (-0.16, 0.56, -0.225), (0, 0.54, -0.235), (0.16, 0.56, -0.225), (0.33, 0.62, -0.15)], 13), 0.02, sides=6)]
    soul, glass = [], []
    for s in (1, -1):
        hook = k.smooth([(s * 0.33, 0.62, -0.15), (s * 0.42, 0.7, -0.12), (s * 0.47, 0.68, -0.08), (s * 0.475, 0.63, -0.07)], 9)
        yoke.append(k.tube(hook, np.linspace(0.016, 0.008, 9), sides=5))
        at = (s * 0.475, 0.5, -0.07)
        cage = [k.lathe([(0.0, 0.125), (0.012, 0.11), (0.05, 0.075), (0.052, 0.066), (0.0, 0.066)], 6), k.lathe([(0.0, -0.05), (0.042, -0.05), (0.046, -0.036), (0.0, -0.036)], 6)]
        cage += [k.tube([(math.sin(rad(a)) * 0.041, -0.04, math.cos(rad(a)) * 0.041), (math.sin(rad(a)) * 0.047, 0.07, math.cos(rad(a)) * 0.047)], 0.0045, sides=4) for a in range(0, 360, 60)]
        glass += [q.move(*at) for q in cage]
        soul.append(k.horn(k.smooth([(0, -0.036, 0), (0.007, 0.0, 0), (-0.006, 0.03, 0), (0, 0.058, 0)], 6), 0.021, 6).move(*at))
    f.add("Torso", "Yoke", "Steel", DARK_IRON, *yoke)
    f.add("SoulLanterns", "LanternCage", "Steel", BRONZE, *glass, angle=25)
    f.add("SoulLanterns", "SoulFlame", "Glow", SOUL, *soul, glow=1.4)


# ---------------------------------------------------------------- hips and limbs

def hips(f):
    iron, rust = [], []
    for i in range(3):
        y, r = -0.01 - i * 0.07, 0.222 + i * 0.02
        lame = lambda u, v, y=y, r=r: np.stack((np.sin(2 * np.pi * u) * (r + 0.022 * v), y + 0.03 - 0.09 * v - 0.014 * np.cos(4 * np.pi * u) * v, np.cos(2 * np.pi * u) * (r + 0.022 * v) * 0.84), axis=-1)
        iron.append(k.sheet(lame, 22, 1, closed=True, thick=0.009, inside=(0, y, 0) if i < 2 else None))
        rust.append(k.tube(lame(np.linspace(0, 1, 22, endpoint=False), np.ones(22)), 0.006, sides=4, closed=True))
    f.add("Hips", "Fauld", "Steel", IRON, *iron)
    f.add("Hips", "FauldEdge", "Steel", RUST, *rust)
    # Winding sheets: long rotten strips, not a skirt, so the legs show between them.
    rng = np.random.default_rng(12)
    pale, dark = [], []
    for i in range(11):
        a = i * 360 / 11 + 16
        long, wide = 0.42 + 0.26 * rng.random(), 0.045 + 0.02 * rng.random()
        s, c = math.sin(rad(a)), math.cos(rad(a))
        r0, r1 = 0.235, 0.29 + 0.05 * rng.random()
        side = np.array((c, 0, -s))
        path = [(s * r0, -0.12, c * r0 * 0.84), (s * r1 * 0.95, -0.12 - long * 0.4, c * r1 * 0.8), (s * r1, -0.12 - long * 0.75, c * r1 * 0.84), (s * (r1 + 0.02), -0.12 - long, c * (r1 + 0.02) * 0.84)]
        w = wide * rng.uniform(0.7, 1.1)
        (pale if i % 3 else dark).append(k.ribbon(path, (w, w * 1.05, w * 0.8, w * 0.25), 0.008, lambda t, d=side, q=rng.random() * 6: d + np.array((s, 0, c)) * 0.35 * math.sin(t * 5 + q), 8))
    f.add("Hips", "Shroud", "Cloth", SHROUD, *pale, angle=80)
    f.add("Hips", "ShroudDark", "Cloth", ROT, *dark, angle=80)
    # The keys to every door in the Ossuary.
    keys = [k.tube(k.ring(0.05, 0.05, 0, 14), 0.0065, sides=4, closed=True).turn(80, 0, 0).move(0.12, -0.17, 0.225)]
    for i, (x, long) in enumerate(((0.09, 0.13), (0.12, 0.17), (0.15, 0.14))):
        q = [k.tube([(0, 0, 0), (0, -long, 0)], 0.0065, sides=5), k.tube(k.ring(0.016, 0.016, 0, 8), 0.005, sides=4, closed=True).turn(90, 0, 0).move(0, 0.014, 0),
             bar([(0.002, -long + 0.008, 0), (0.028, -long + 0.008, 0)], 0.007, 0.004), bar([(0.002, -long + 0.034, 0), (0.021, -long + 0.034, 0)], 0.006, 0.004)]
        keys += [s.turn(-6, i * 40 - 40, (i - 1) * 7).move(x, -0.235, 0.232) for s in q]
    f.add("Hips", "Keys", "Gold", BRONZE, *keys)


def limbs(f):
    thick = lambda s: s.scale(1.26, 1, 1.26)
    cap, fn = dome((0.15, 0.115, 0.15), -14, 88, 0, 360, 18, 4, inside=(0, 0, 0), thick=0.01)
    lames = [dome((0.147 - i * 0.012, 0.06, 0.147 - i * 0.012), -45, 12, 0, 360, 16, 1, thick=0.008)[0].move(0.008 * i, -0.05 - i * 0.045, 0) for i in range(2)]
    tilt = lambda s: s.turn(0, 0, -16).move(0.03, 0.012, 0)
    f.both("Arm", "ArmPlate", "Steel", IRON, *(tilt(s) for s in (cap, *lames)), *(thick(s) for s in arm()), *(thick(s).move(0, 0.0, 0) for s in fist()), tris=980)
    rim = tilt(k.tube(fn(np.linspace(0, 1, 18, endpoint=False), np.ones(18)), 0.009, sides=4, closed=True))
    f.both("Arm", "ArmBands", "Steel", RUST, rim, *(k.tube(k.ring(r, r * 0.94, y, 12), 0.008, sides=4, closed=True) for r, y in ((0.084, -0.593), (0.082, -0.41), (0.086, -0.21))))
    f.both("Leg", "LegPlate", "Steel", IRON, *(s.scale(1.42, 1, 1.3) for s in leg()), tris=720)
    f.both("Leg", "LegBands", "Steel", RUST, *(k.tube(k.ring(r, r, y, 12), 0.008, sides=4, closed=True) for r, y in ((0.087, -0.468), (0.074, -0.832), (0.12, -0.2))))


# ---------------------------------------------------------------- the crypt door

def door(f, pivot, place=lambda s: s):
    """The door he uses for a shield: 0.66 by 1.1, centred, facing +z."""
    w, h = 0.33, 0.55
    top = lambda x: h - 0.2 * (abs(x) / w) ** 1.7
    planks = []
    for i in range(6):
        x0, x1 = -w + i * w / 3 + 0.003, -w + (i + 1) * w / 3 - 0.003
        low = -h + (0.0, 0.02, 0.0, 0.035, 0.012, 0.0)[i]
        planks.append(k.extrude([(x0, low), (x1, low), (x1, top(x1)), ((x0 + x1) / 2, top((x0 + x1) / 2)), (x0, top(x0))], 0.042, 0.006))
    f.add(pivot, "Door", "Wood", WOOD, *(place(s) for s in planks), angle=25)
    edge = np.array([(x, top(x), 0) for x in np.linspace(-w, w, 11)])
    iron = [bar(np.concatenate(([(-w, -h, 0)], edge, [(w, -h, 0)])), 0.018, 0.032, 4, up=(0, 0, 1))]
    for y, reach in ((-0.33, 0.6), (0.17, 0.6)):
        # Strap hinges with split, curled ends.
        iron.append(bar([(-w, y, 0.026), (w * 0.35, y, 0.026)], (0.026, 0.017), 0.007, 4, up=(0, 0, 1)))
        for s in (1, -1):
            iron.append(k.tube(k.smooth([(w * 0.3, y, 0.027), (w * 0.6, y + s * 0.03, 0.027), (w * 0.74, y + s * 0.075, 0.027), (w * 0.58, y + s * 0.095, 0.027)], 8), np.linspace(0.013, 0.007, 8), 0.007, 4, up=(0, 0, 1)))
        iron.append(k.tube([(-w - 0.012, y - 0.045, 0.012), (-w - 0.012, y + 0.045, 0.012)], 0.02, sides=7))
    f.add(pivot, "DoorIron", "Steel", DARK_IRON, *(place(s) for s in iron))
    pts = [(x, y, 0.033) for y in (-0.33, 0.17) for x in (-0.27, -0.18, -0.09, 0.0, 0.09)] + [(s * w * 0.97, y, 0.03) for s in (1, -1) for y in (-0.46, -0.2, -0.08, 0.05, 0.3)]
    f.add(pivot, "DoorNails", "Steel", IRON, place(k.studs(pts, [(0, 0, 1)] * len(pts), 0.0125, 5, 3)))
    # A skull with the knocker ring through its teeth.
    c = k.Clay((-0.1, -0.13, -0.02), (0.1, 0.11, 0.12), 0.005)
    c.add(c.ball((0, 0.025, 0.015), (0.075, 0.075, 0.07)), 0.001)
    c.add(c.ball((0, -0.05, 0.03), (0.044, 0.045, 0.045)), 0.025)
    c.both(lambda s: c.ball((s * 0.055, -0.012, 0.045), (0.022, 0.014, 0.022)), 0.012)
    c.both(lambda s: c.ball((s * 0.031, 0.01, 0.082), (0.022, 0.019, 0.03)), 0.006, cut=True)
    c.cut(c.ball((0, -0.022, 0.086), (0.009, 0.014, 0.02)), 0.004)
    c.cut(c.ball((0, -0.062, 0.08), (0.03, 0.007, 0.02)), 0.004)
    f.add(pivot, "KnockerSkull", "Bone", BONE, place(c.skin(420).move(0, 0.0, 0.022)))
    f.add(pivot, "KnockerRing", "Gold", BRONZE, place(k.tube(k.ring(0.07, 0.07, 0, 16), 0.012, sides=6, closed=True).turn(82, 0, 0).move(0, -0.132, 0.092)))


# ---------------------------------------------------------------- mace and flail

def weapon(f):
    f.add("Grip", "Haft", "Wood", WOOD, k.tube([(0, y, 0) for y in np.linspace(-0.4, 0.48, 5)], (0.024, 0.028, 0.025, 0.027, 0.024), sides=7))
    f.add("Grip", "HaftBands", "Steel", DARK_IRON, *(k.tube([(0, y - 0.012, 0), (0, y + 0.012, 0)], 0.033, sides=8) for y in (-0.3, -0.12, 0.12, 0.45)), k.orb(0.04, 0.034, 0.04, 8, 5).move(0, -0.42, 0))
    # A bell-tower finial for a head: six gabled flanges round a core.
    flange = [(0.02, -0.095), (0.065, -0.07), (0.1, 0.0), (0.074, 0.03), (0.082, 0.06), (0.03, 0.1), (0.02, 0.1)]
    f.add("MaceHead", "Mace", "Steel", IRON, *(k.extrude(flange, 0.02, 0.005).turn(0, i * 60, 0).move(0, 0.56, 0) for i in range(6)), k.lathe([(0.0, 0.45), (0.04, 0.455), (0.05, 0.56), (0.036, 0.66), (0.012, 0.7), (0.0, 0.745)], 8), angle=25)
    f.add("MaceHead", "MaceBands", "Steel", RUST, *(k.tube(k.ring(r, r, y, 12), 0.008, sides=4, closed=True) for r, y in ((0.052, 0.468), (0.056, 0.655))))

    chain = [k.lathe([(0.0, 0.46), (0.036, 0.465), (0.04, 0.5), (0.022, 0.55), (0.0, 0.565)], 8)]
    for i in range(6):
        link = k.tube([(math.sin(rad(a)) * 0.024, math.cos(rad(a)) * 0.046, 0) for a in range(0, 360, 45)], 0.0095, sides=4, closed=True)
        t = i / 5
        chain.append(link.turn(0, i * 90, -14 * t).move(0.09 * t ** 1.6, 0.59 + 0.075 * i, 0))
    f.add("GraveFlail", "Chain", "Steel", DARK_IRON, *chain)
    at = np.array((0.14, 1.12, 0))
    ball = [k.orb(0.135, n=12, m=8).move(*at)]
    spikes, bands = [], []
    for lat, count, start in ((90, 1, 0), (38, 5, 0), (-10, 6, 30), (-52, 4, 10)):
        for i in range(count):
            lon = start + i * 360 / count
            d = np.array((math.sin(rad(lon)) * math.cos(rad(lat)), math.sin(rad(lat)), math.cos(rad(lon)) * math.cos(rad(lat))))
            spikes.append(k.horn([at + d * 0.115, at + d * 0.16, at + d * 0.235], 0.036, 5))
    bands.append(k.tube(k.ring(0.137, 0.137, 0, 16), 0.009, 0.016, 4, closed=True).turn(0, 0, 15).move(*at))
    f.add("GraveFlail", "FlailHead", "Steel", IRON, *ball)
    f.add("GraveFlail", "FlailSpikes", "Steel", RUST, *spikes, *bands, angle=25)
