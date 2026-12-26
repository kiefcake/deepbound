"""The Choirmaster: an organ for a back, a ruff for a halo, and the faces of his choir hung on a chain round his neck. They
sing while his own mouth is sewn shut. In the last phase they fall silent and his jaw tears open."""
import math

import numpy as np

import forge as k
from armour import bar, mount
from figure import Figure

PALLOR, STITCH = "BBAAB2", "1B1418"
LINEN, CASSOCK, SASH = "D8D0D6", "3A2440", "6E1B33"
PIPE, OAK, GILT = "D2CEDA", "3B2720", "B98F48"
MASK, VOID = "D9CDB8", "0C080E"
PAGE, HIDE, WAX = "DACFAF", "4A1A20", "DCD2B4"
SONG = "CC5CFF"

rad = np.radians


def make():
    f = Figure("Choirmaster", {
        "CandleHalo": ("Head", (0, 0.42, 0), (0, 0, 0)),
        "LowFlames": ("CandleHalo", (0, 0, 0), (0, 0, 0)),
        "HighFlames": ("CandleHalo", (0, 0, 0), (0, 0, 0)),
        "JawShut": ("Head", (0, 0, 0), (0, 0, 0)),
        "JawOpen": ("Head", (0, 0, 0), (0, 0, 0)),
        "FacesSing": ("Torso", (0, 0, 0), (0, 0, 0)),
        "FacesHush": ("Torso", (0, 0, 0), (0, 0, 0)),
        "PipeVoices": ("Torso", (0, 0, 0), (0, 0, 0)),
        "ChoirPagesGlow": ("ArmL", (0.02, -0.63, 0.13), (14, 0, 0)),
        "ForkHum": ("Grip", (0, 0, 0), (0, 0, 0)),
    }, late=("HighFlames", "JawOpen", "FacesHush", "PipeVoices", "ChoirPagesGlow", "ForkHum"), early=("LowFlames", "JawShut", "FacesSing"))
    head(f)
    halo(f)
    body(f)
    faces(f)
    organ(f)
    arms(f)
    hymnal(f)
    fork(f)
    return f


# ---------------------------------------------------------------- head

def head(f):
    c = k.Clay((-0.12, -0.12, -0.14), (0.12, 0.29, 0.15), 0.0028)
    c.add(c.ball((0, 0.17, -0.014), (0.079, 0.098, 0.096)), 0.001)
    c.add(c.ball((0, 0.1, 0.03), (0.054, 0.06, 0.06)), 0.03)
    c.both(lambda s: c.ball((s * 0.051, 0.1, 0.062), (0.018, 0.011, 0.028), (0, s * 38, s * 18)), 0.014)
    c.both(lambda s: c.path([(s * 0.006, 0.139, 0.105), (s * 0.036, 0.15, 0.1), (s * 0.066, 0.15, 0.062)], [0.009, 0.0125, 0.008]), 0.01)
    c.both(lambda s: c.ball((s * 0.033, 0.126, 0.104), (0.023, 0.018, 0.034)), 0.008, cut=True)
    c.both(lambda s: c.ball((s * 0.073, 0.07, 0.05), (0.02, 0.036, 0.04)), 0.018, cut=True)
    c.add(c.path([(0, 0.142, 0.098), (0, 0.112, 0.117), (0, 0.087, 0.134), (0, 0.077, 0.118)], [0.006, 0.0075, 0.009, 0.006]), 0.008)
    c.both(lambda s: c.ball((s * 0.081, 0.11, -0.012), (0.011, 0.03, 0.017), (0, s * 20, 0)), 0.004)
    c.add(c.rod((0, -0.12, -0.03), (0, 0.06, -0.022), 0.036), 0.02)
    c.both(lambda s: c.rod((s * 0.044, 0.05, -0.02), (s * 0.012, -0.12, 0.006), 0.009), 0.01)
    f.add("Head", "Face", "Skin", PALLOR, c.skin(1000))
    for s, side in ((1, "R"), (-1, "L")):
        f.add("Head", "Socket", "Dark", VOID, k.orb(0.02, 0.0155, 0.012, 8, 5).move(s * 0.033, 0.126, 0.074))
        f.add("Head", "Eye" + side, "Glow", SONG, k.orb(0.0115, 0.0055, 0.005, 7, 5).turn(0, 0, s * 12).move(s * 0.033, 0.124, 0.085), glow=2.0)
    f.add("Head", "Circlet", "Gold", GILT, k.tube(k.ring(0.08, 0.096, 0.187, 20, z=-0.014), 0.006, 0.01, 5, closed=True))

    j = k.Clay((-0.085, -0.055, -0.03), (0.085, 0.12, 0.14), 0.0026)
    j.both(lambda s: j.path([(s * 0.06, 0.088, 0.0), (s * 0.053, 0.032, 0.026), (s * 0.026, 0.002, 0.072), (0, -0.002, 0.084)], [0.012, 0.014, 0.013, 0.014]), 0.02)
    j.add(j.ball((0, 0.05, 0.05), (0.046, 0.048, 0.05)), 0.02)
    j.add(j.path([(-0.026, 0.05, 0.088), (0, 0.054, 0.101), (0.026, 0.05, 0.088)], 0.006), 0.006)
    j.add(j.path([(-0.024, 0.038, 0.088), (0, 0.037, 0.1), (0.024, 0.038, 0.088)], 0.0065), 0.006)
    f.add("JawShut", "JawShut", "Skin", PALLOR, j.skin(420))
    stitches = [k.tube([(x - 0.003, 0.028, 0.1025 - abs(x) * 0.42), (x, 0.045, 0.1105 - abs(x) * 0.42), (x + 0.003, 0.062, 0.1025 - abs(x) * 0.42)], 0.0028, sides=4) for x in np.linspace(-0.03, 0.03, 7)]
    f.add("JawShut", "Stitches", "Dark", STITCH, *stitches, k.tube([(-0.034, 0.044, 0.094), (0, 0.045, 0.108), (0.034, 0.044, 0.094)], 0.0022, sides=4))

    # Torn open: the chin hangs at his collar and the cheeks are only cords.
    j = k.Clay((-0.09, -0.16, -0.03), (0.09, 0.12, 0.16), 0.003)
    j.both(lambda s: j.path([(s * 0.06, 0.092, 0.0), (s * 0.06, 0.0, 0.026), (s * 0.034, -0.083, 0.07), (0, -0.098, 0.084)], [0.012, 0.014, 0.014, 0.016]), 0.012)
    j.add(j.path([(-0.034, 0.072, 0.082), (0, 0.08, 0.1), (0.034, 0.072, 0.082)], 0.009), 0.01)
    j.both(lambda s: j.path([(s * 0.04, 0.075, 0.074), (s * 0.052, 0.01, 0.062), (s * 0.044, -0.06, 0.062)], [0.007, 0.0045, 0.007]), 0.006)
    j.both(lambda s: j.path([(s * 0.05, 0.075, 0.056), (s * 0.06, 0.02, 0.044), (s * 0.052, -0.045, 0.046)], [0.006, 0.004, 0.006]), 0.006)
    f.add("JawOpen", "JawTorn", "Skin", PALLOR, j.skin(620))
    f.add("JawOpen", "Maw", "Dark", VOID, k.orb(0.05, 0.09, 0.03, 10, 7).move(0, -0.004, 0.028))
    teeth = [k.horn([(x, 0.07, 0.098 - abs(x) * 0.5), (x, 0.045, 0.098 - abs(x) * 0.5)], 0.0058, 4) for x in np.linspace(-0.028, 0.028, 6)]
    teeth += [k.horn([(x, -0.084, 0.09 - abs(x) * 0.5), (x, -0.058, 0.092 - abs(x) * 0.5)], 0.006, 4) for x in np.linspace(-0.027, 0.027, 6)]
    f.add("JawOpen", "TornTeeth", "Bone", MASK, *teeth)
    f.add("JawOpen", "Throat", "Glow", SONG, k.orb(0.024, 0.05, 0.01, 8, 6).move(0, -0.004, 0.052), glow=1.2)


def halo(f):
    """A choir's candle hoop, hung over him by nothing."""
    iron = [k.tube(k.ring(0.32, 0.32, -0.055, 28), 0.012, 0.018, 4, closed=True), k.tube(k.ring(0.2, 0.2, -0.055, 20), 0.007, sides=4, closed=True)]
    wax, low, high = [], [], []
    for i in range(7):
        a = rad(i * 360 / 7)
        s, c = math.sin(a), math.cos(a)
        long = 0.1 + 0.035 * ((i * 3) % 4) / 3
        iron += [k.tube([(s * 0.2, -0.055, c * 0.2), (s * 0.32, -0.055, c * 0.32)], 0.006, sides=4), k.lathe([(0.0, -0.05), (0.034, -0.044), (0.038, -0.03), (0.0, -0.036)], 8).move(s * 0.32, 0, c * 0.32)]
        wax.append(k.lathe([(0.0, -0.04), (0.027, -0.038), (0.022, -0.01), (0.021, long - 0.04), (0.015, long - 0.03), (0.0, long - 0.034)], 7, ripple=lambda b, v: 1 + 0.14 * np.sin(b * 3 + i) * (1 - v)).move(s * 0.32, 0, c * 0.32))
        for size, out in ((1.0, low), (2.1, high)):
            top = long - 0.032
            out.append(k.horn(k.smooth([(0, top, 0), (0.005 * size, top + 0.02 * size, 0), (0, top + 0.052 * size, 0)], 5), 0.0125 * size ** 0.6, 5).move(s * 0.32, 0, c * 0.32))
    f.add("CandleHalo", "CandleHoop", "Gold", GILT, *iron)
    f.add("CandleHalo", "Candle", "Bone", WAX, *wax, angle=60)
    f.add("LowFlames", "CandleFlame", "Glow", "D98CFF", *low, glow=1.5)
    f.add("HighFlames", "CandleFlameHigh", "Glow", "D98CFF", *high, glow=1.5)


# ---------------------------------------------------------------- cassock, surplice, ruff

def body(f):
    def shirt(u, v):
        a = 2 * np.pi * u
        r = np.interp(v, (0, 0.2, 0.6, 0.85, 0.95, 1), (0.142, 0.146, 0.172, 0.19, 0.14, 0.085))
        fold = 0.007 * np.sin(a * 15) * np.interp(v, (0, 0.7, 1), (1, 0.7, 0))
        return np.stack((np.sin(a) * (r * 1.06 + fold), -0.02 + 0.65 * v, np.cos(a) * (r * 0.8 + fold)), axis=-1)

    f.add("Torso", "Surplice", "Cloth", LINEN, k.sheet(shirt, 45, 6, closed=True, thick=0), angle=180)

    def flare(low, high, r0, r1, folds, deep, torn=0.0, seed=1):
        hem = np.random.default_rng(seed).random(28)

        def fn(u, v):
            a = 2 * np.pi * u
            r = r0 + (r1 - r0) * v ** 0.85
            fold = deep * v ** 0.7 * (np.sin(a * folds + 0.8 * np.sin(a * 3)) + 0.4 * np.sin(a * 5 + 1))
            y = high + (low - high) * v + torn * np.interp(u, np.linspace(0, 1, 28), hem) * (v > 0.99)
            return np.stack((np.sin(a) * (r + fold), y, np.cos(a) * (r + fold) * 0.86), axis=-1)
        return fn

    over, under = flare(-0.36, 0.03, 0.155, 0.285, 14, 0.02, 0.05, 3), flare(-0.915, -0.02, 0.148, 0.345, 11, 0.022, 0.03, 8)
    f.add("Hips", "SurpliceSkirt", "Cloth", LINEN, k.sheet(over, 56, 4, closed=True, thick=0.01), angle=120)
    f.add("Hips", "Cassock", "Cloth", CASSOCK, k.sheet(under, 52, 7, closed=True, thick=0.01, inside=(0, -0.5, 0)), angle=120)
    u = np.linspace(0, 1, 52, endpoint=False)
    f.add("Hips", "CassockHem", "Cloth", SASH, k.tube(under(u, np.full(52, 0.94)) * (1.012, 1, 1.012), 0.006, 0.026, 4, closed=True, up=(0, 1, 0)))
    f.add("Hips", "Sash", "Cloth", SASH, k.tube(k.ring(0.166, 0.136, 0.02, 20), 0.012, 0.03, 5, closed=True, up=(0, 1, 0)),
          k.ribbon([(0.08, 0.01, 0.135), (0.105, -0.14, 0.2), (0.09, -0.3, 0.245), (0.11, -0.52, 0.262)], (0.032, 0.042), 0.008, lambda t: (1, 0, -0.35), 8),
          k.ribbon([(0.1, 0.01, 0.125), (0.15, -0.13, 0.182), (0.155, -0.28, 0.215), (0.17, -0.42, 0.228)], (0.03, 0.038), 0.008, lambda t: (1, 0, -0.6), 7), angle=80)

    # The ruff, two layers of goffered linen.
    layers = []
    for y, r1, lift in ((0.6, 0.275, 0.0), (0.632, 0.235, 0.012)):
        def goffer(u, v, y=y, r1=r1, lift=lift):
            a = 2 * np.pi * u
            r = 0.082 + (r1 - 0.082) * v
            wave = np.sin(a * 18) * 0.021 * v ** 0.7
            return np.stack((np.sin(a) * r, y + wave - 0.03 * np.clip(np.cos(a), 0, 1) * v + lift, np.cos(a) * r * 0.95), axis=-1)
        layers.append(k.sheet(goffer, 72, 2, closed=True, thick=0.006))
    f.add("Torso", "Ruff", "Cloth", "E6E0E2", *layers, angle=50)


# ---------------------------------------------------------------- the choir's faces

def mask(sing):
    c = k.Clay((-0.055, -0.075, -0.03), (0.055, 0.07, 0.055), 0.003)
    c.add(c.ball((0, 0.004, -0.004), (0.043, 0.057, 0.034)), 0.001)
    c.add(c.path([(0, 0.02, 0.028), (0, 0.0, 0.036)], [0.004, 0.0065]), 0.006)
    if sing:
        c.both(lambda s: c.ball((s * 0.0175, 0.018, 0.03), (0.0125, 0.0085, 0.02), (0, 0, s * -18)), 0.003, cut=True)
        c.cut(c.ball((0, -0.026, 0.03), (0.0135, 0.0185, 0.024)), 0.003)
    else:
        c.both(lambda s: c.path([(s * 0.007, 0.018, 0.031), (s * 0.018, 0.012, 0.031), (s * 0.029, 0.017, 0.024)], 0.0035), 0.002, cut=True)
        c.cut(c.path([(-0.013, -0.031, 0.026), (0, -0.026, 0.031), (0.013, -0.031, 0.026)], 0.003), 0.002)
    c.cut(c.ball((0, 0, -0.045), (0.06, 0.08, 0.03)), 0.003)
    return c.skin(230)


def faces(f):
    chain, spots = [], []
    for x, y, z in ((-0.165, 0.455, 0.115), (-0.1, 0.335, 0.165), (0.0, 0.265, 0.18), (0.1, 0.335, 0.165), (0.165, 0.455, 0.115)):
        spots.append((x, y, z))
    line = k.smooth([(-0.15, 0.58, 0.05)] + [(x * 1.02, y + 0.06, z + 0.002) for x, y, z in spots] + [(0.15, 0.58, 0.05)], 27)
    for i, p in enumerate(line[1:-1]):
        chain.append(k.orb(0.0105 if i % 2 else 0.007, n=5, m=3).move(*p))
    f.add("Torso", "FaceChain", "Gold", GILT, *chain, k.tube(line, 0.0035, sides=3))
    # A cross hung from the ruff that leans on the middle face; the weak point's gem sits in it.
    cross = k.extrude([(0.012, -0.075), (0.012, -0.012), (0.05, -0.012), (0.05, 0.012), (0.012, 0.012), (0.012, 0.05), (-0.012, 0.05), (-0.012, 0.012), (-0.05, 0.012), (-0.05, -0.012), (-0.012, -0.012), (-0.012, -0.075)], 0.012, 0.002)
    f.add("Torso", "Cross", "Gold", GILT, cross.move(0, 0.44, 0.205), *mount((0, 0.44, 0.228), []), *(k.tube(k.smooth([(s * 0.075, 0.59, 0.15), (s * 0.05, 0.53, 0.195), (0, 0.487, 0.208)], 6), 0.004, sides=4) for s in (1, -1)))
    for pivot, sing in (("FacesSing", True), ("FacesHush", False)):
        shape = mask(sing)
        hung = [shape.scale(1.4 if i != 2 else 1.65).turn(-4 if sing else 14, math.degrees(math.atan2(x, z)) * 0.8, (0, 6, 0, -6, 0)[i]).move(x, y, z) for i, (x, y, z) in enumerate(spots)]
        f.add(pivot, "ChoirFace", "Bone", MASK, *hung)
        if sing:
            f.add(pivot, "FaceSong", "Glow", SONG, *(k.orb(0.009, 0.013, 0.003, 6, 4).move(0, -0.027, 0.016).scale(1.4 if i != 2 else 1.65).turn(-4, math.degrees(math.atan2(x, z)) * 0.8, (0, 6, 0, -6, 0)[i]).move(x, y, z) for i, (x, y, z) in enumerate(spots)), glow=1.1)


# ---------------------------------------------------------------- the organ

def organ(f):
    pipes, dark, gilt, voices = [], [], [], []
    for i in range(4):
        for s in (1, -1):
            x, top, r = 0.075 + i * 0.092, 0.82 + i * 0.165 + (0.05 if s > 0 else 0), 0.036 + i * 0.0035
            # The pipes splay outward like wings; their mouths stand above the shoulders.
            place = lambda q: q.turn(-5, 0, -s * (2 + 5 * i)).move(s * x, 0.06, -0.225 - 0.012 * (i % 2))
            tall = top - 0.06
            mouth = 0.52 + 0.045 * i
            pipes.append(place(k.lathe([(0.012, 0.0), (r, 0.13), (r, mouth), (r * 0.82, mouth + 0.012), (r, mouth + 0.05), (r, tall), (r * 0.82, tall), (r * 0.82, tall - 0.03)], 9)))
            dark.append(place(k.extrude([(-r * 0.62, 0), (r * 0.62, 0), (r * 0.45, 0.034), (0, 0.045), (-r * 0.45, 0.034)], 0.004).move(0, mouth + 0.004, r * 0.97)))
            dark.append(place(k.lathe([(0.0, tall - 0.02), (r * 0.84, tall - 0.02)], 9)))
            gilt.append(place(k.tube(k.ring(r * 1.02, r * 1.02, tall, 9), 0.006, sides=4, closed=True)))
            voices.append(place(k.horn(k.smooth([(0, tall - 0.02, 0), (0.012, tall + 0.05, 0), (-0.01, tall + 0.11 + 0.02 * i, 0)], 6), r * 0.62, 5)))
            voices.append(place(k.orb(r * 0.5, 0.012, 0.004, 6, 3).move(0, mouth + 0.018, r + 0.002)))
    f.add("Torso", "Pipes", "Steel", PIPE, *pipes, angle=50)
    f.add("Torso", "PipeMouths", "Dark", VOID, *dark)
    case = [bar([(-0.33, 0.28, -0.19), (0, 0.22, -0.18), (0.33, 0.28, -0.19)], 0.03, 0.016, 4, up=(0, 0, 1)), bar([(-0.24, 0.1, -0.185), (0.24, 0.1, -0.185)], 0.028, 0.02, 4, up=(0, 0, 1)), k.extrude([(-0.2, 0.05), (0.2, 0.05), (0.3, 0.3), (-0.3, 0.3)], 0.03, 0.006).move(0, 0, -0.29)]
    f.add("Torso", "OrganCase", "Wood", OAK, *case)
    gilt.append(k.tube(k.smooth([(-0.42, 0.52, -0.21), (-0.2, 0.5, -0.17), (0, 0.44, -0.165), (0.2, 0.5, -0.17), (0.42, 0.52, -0.21)], 13), 0.011, 0.02, 4, up=(0, 1, 0)))
    f.add("Torso", "OrganGilt", "Gold", GILT, *gilt)
    f.add("PipeVoices", "PipeVoice", "Glow", SONG, *voices, glow=0.9)


# ---------------------------------------------------------------- arms, book and fork

def arms(f):
    def sleeve(u, v):
        a = 2 * np.pi * u
        r = np.interp(v, (0, 0.12, 0.4, 1), (0.02, 0.062, 0.076, 0.15))
        fold = (np.sin(a * 8 + 2 * v) * 0.011 + np.sin(a * 3) * 0.005) * v
        hang = 0.15 * np.clip(-np.cos(a), 0, 1) ** 2 * np.clip(v - 0.4, 0, 1) / 0.6
        return np.stack((np.sin(a) * (r * 0.86 + fold), 0.025 - 0.38 * v - hang, np.cos(a) * (r + fold) - 0.03 * v), axis=-1)

    f.both("Arm", "Sleeve", "Cloth", LINEN, k.sheet(sleeve, 28, 6, closed=True, thick=0.009), angle=100)
    f.both("Arm", "Undersleeve", "Cloth", CASSOCK, k.lathe([(0.03, -0.24), (0.047, -0.3), (0.041, -0.45), (0.038, -0.54), (0.045, -0.555), (0.02, -0.55)], 10))
    f.both("Arm", "Cuff", "Cloth", SASH, k.tube(k.ring(0.044, 0.044, -0.545, 10), 0.0085, 0.016, 4, closed=True, up=(0, 1, 0)))
    for side in ("R", "L"):
        c = k.Clay((-0.07, -0.76, -0.07), (0.075, -0.52, 0.11), 0.0038)
        c.add(c.path([(0, -0.53, 0), (0.004, -0.575, 0)], [0.022, 0.026]), 0.001)
        c.add(c.ball((0.012, -0.598, 0), (0.017, 0.034, 0.038)), 0.014)
        for i in range(4):
            z = 0.031 - i * 0.021
            if side == "R":
                a = rad(np.array((65, 110, 170, 230, 290)))
                pts = np.stack((np.sin(a) * 0.03, -0.614 + np.cos(a) * 0.03, np.full(5, z)), axis=1)
            else:
                # The left hand lies open under the book.
                pts = [(0.01, -0.62, z), (0.004, -0.645, z + 0.03), (0.0, -0.652, z + 0.075), (0.0, -0.648, z + 0.1)]
            c.add(c.path(pts, [0.0095, 0.01, 0.0085, 0.006]), 0.004)
        c.add(c.path([(-0.002, -0.572, 0.026), (-0.028, -0.594, 0.043), (-0.03, -0.628, 0.032)], [0.011, 0.009, 0.006]), 0.008)
        s = c.skin(440)
        f.add("Arm" + side, "Hand", "Skin", PALLOR, s if side == "R" else s.mirror())


BOOK = lambda s: s.turn(14, 0, 0).move(0.02, -0.63, 0.13)


def hymnal(f):
    leaf = lambda s: k.sheet(lambda u, v: np.stack((s * 0.165 * u, 0.012 + 0.03 * np.sin(np.pi * np.clip(u * 0.95 + 0.05, 0, 1)) ** 0.8 + 0.002 * np.sin(u * 40) * 0, 0.12 - 0.24 * v), axis=-1), 7, 1, thick=0.022)
    f.add("ArmL", "Pages", "Bone", PAGE, *(BOOK(leaf(s)) for s in (1, -1)), angle=30)
    f.add("ArmL", "Hymnal", "Leather", HIDE, *(BOOK(k.extrude([(0, -0.13), (0.178, -0.13), (0.178, 0.13), (0, 0.13)], 0.012, 0.003).turn(90, 0, 0).turn(0, 0, 4).scale(s, 1, 1).move(0, -0.008, 0)) for s in (1, -1)))
    lines = [k.tube([(s * 0.03, 0.05, z), (s * 0.085, 0.054, z), (s * 0.14, 0.036, z)], 0.0026, sides=3) for s in (1, -1) for z in np.linspace(-0.08, 0.08, 5)]
    # The notes lift off the page.
    notes = []
    for i, (x, y, z) in enumerate(((0.06, 0.12, 0.04), (-0.07, 0.17, 0.0), (0.02, 0.24, -0.05), (0.11, 0.21, -0.02), (-0.03, 0.31, 0.03), (0.07, 0.35, 0.0))):
        notes += [k.orb(0.017, 0.012, 0.007, 7, 4).turn(0, 0, 20).move(x, y, z), k.tube([(x + 0.014, y + 0.004, z), (x + 0.014, y + 0.066, z)], 0.0028, sides=3), k.horn([(x + 0.014, y + 0.066, z), (x + 0.034, y + 0.048, z), (x + 0.032, y + 0.028, z)], 0.0055, 3)]
    f.add("ChoirPagesGlow", "ChoirPagesGlow", "Glow", SONG, *lines, *notes, glow=1.3)


def fork(f):
    """His baton is a tuning fork as long as a spear."""
    f.add("Grip", "StaffHaft", "Wood", OAK, k.tube([(0, y, 0) for y in np.linspace(-0.62, 0.66, 7)], (0.013, 0.018, 0.019, 0.018, 0.019, 0.018, 0.017), sides=7))
    prong = [k.tube(k.smooth([(0, 0.68, 0), (s * 0.03, 0.71, 0), (s * 0.052, 0.77, 0), (s * 0.052, 0.95, 0), (s * 0.052, 1.2, 0)], 11), 0.0155, 0.0125, 4, up=(0, 0, 1)) for s in (1, -1)]
    f.add("Grip", "StaffFork", "Steel", "B9B4C4", *prong, k.tube([(0, 0.62, 0), (0, 0.7, 0)], (0.02, 0.024), sides=8), angle=25)
    f.add("Grip", "StaffGilt", "Gold", GILT, *(k.tube([(0, y - 0.011, 0), (0, y + 0.011, 0)], 0.026, sides=8) for y in (0.62, 0.42, -0.2, -0.56)), k.horn([(0, -0.6, 0), (0, -0.66, 0), (0, -0.74, 0)], 0.02, 5))
    hum = [k.tube(k.smooth([(-0.036, y, 0), (-0.012, y + 0.014, 0), (0.012, y - 0.014, 0), (0.036, y, 0)], 7), 0.0032, sides=3) for y in np.linspace(0.84, 1.16, 6)]
    f.add("ForkHum", "ForkHum", "Glow", SONG, *hum, glow=1.4)
