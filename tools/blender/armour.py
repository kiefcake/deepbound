"""Metalwork the figures share: square bars, domed plates, limbs, closed gauntlets and the settings of weak points."""
import numpy as np

import forge as k

rad = np.radians


def bar(points, w, d, sides=4, up=(0, 0, 1), closed=False):
    """A square bar: sides=4 tubes stand on a corner, so widen by root two and turn the section by an eighth."""
    p = np.asarray(points, float)
    dirs = np.roll(p, -1, axis=0) - np.roll(p, 1, axis=0) if closed else np.gradient(p, axis=0)
    dirs /= np.linalg.norm(dirs, axis=1, keepdims=True)
    side = np.cross(np.array(up, float), dirs)
    side /= np.linalg.norm(side, axis=1, keepdims=True)
    nor = np.cross(dirs, side)
    c = 0.28
    sec = [(1, c), (c, 1), (-c, 1), (-1, c), (-1, -c), (-c, -1), (c, -1), (1, -c)] if sides == 8 else [(1, 1), (-1, 1), (-1, -1), (1, -1)]
    n, m = len(p), len(sec)
    w, d = k.spread(w, n), k.spread(d, n)
    v = [p[i] + side[i] * a * w[i] + nor[i] * b * d[i] for i in range(n) for a, b in sec]
    faces = [(i * m + j, i * m + (j + 1) % m, ((i + 1) % n) * m + (j + 1) % m, ((i + 1) % n) * m + j) for i in range(n if closed else n - 1) for j in range(m)]
    if not closed:
        faces += [tuple(range(m))[::-1], tuple((n - 1) * m + j for j in range(m))]
    return k.Shape(v, faces)


def dome(r, lat0, lat1, lon0, lon1, nu, nv, thick=0.007, ridge=0.0, inside=None):
    def fn(u, v):
        lat, lon = rad(lat1 + (lat0 - lat1) * v), rad(lon0 + (lon1 - lon0) * u)
        k_ = 1 + ridge * np.exp(-((lon - rad((lon0 + lon1) / 2)) / 0.13) ** 2) + 0.03 * v ** 4
        return np.stack((np.sin(lon) * np.cos(lat) * r[0] * k_, np.sin(lat) * r[1], np.cos(lon) * np.cos(lat) * r[2] * k_), axis=-1)
    return k.sheet(fn, nu, nv, thick=thick, inside=inside), fn


def fist():
    out = [k.orb(0.034, 0.03, 0.044, 10, 6).move(0.012, -0.605, 0)]
    for i in range(4):
        z = 0.036 - i * 0.0235
        a = rad(np.linspace(70, 300, 5))
        out.append(k.tube(np.stack((np.sin(a) * 0.031 + 0.002, -0.612 + np.cos(a) * 0.031, np.full(5, z)), axis=1), (0.0125, 0.0135, 0.0125, 0.0115, 0.009), sides=5))
    out.append(k.tube(k.smooth([(0.0, -0.585, 0.042), (-0.028, -0.598, 0.05), (-0.034, -0.625, 0.04)], 5), (0.013, 0.013, 0.009), sides=6))
    return out


def arm():
    """A plated right arm without its shoulder and hand."""
    upper = k.lathe([(0.03, -0.32), (0.056, -0.315), (0.062, -0.24), (0.068, -0.16), (0.066, -0.08), (0.03, -0.06)], 12, 0.95)
    elbow = k.orb(0.056, 0.05, 0.056, 10, 6).map(lambda v: v + np.stack((0 * v[:, 0], 0 * v[:, 0], -0.022 * np.clip(-v[:, 2] / 0.056, 0, 1) ** 2), axis=1)).move(0, -0.338, -0.004)
    fan = k.extrude([(0, -0.052), (0.03, -0.04), (0.05, -0.008), (0.062, 0.03), (0.034, 0.024), (0.022, 0.056), (0, 0.034), (-0.022, 0.056), (-0.034, 0.024), (-0.062, 0.03), (-0.05, -0.008), (-0.03, -0.04)][::-1], 0.007, 0.002).turn(0, 90, 0).move(0.057, -0.338, -0.004)
    fore = k.lathe([(0.03, -0.355), (0.05, -0.36), (0.062, -0.42), (0.06, -0.47), (0.05, -0.53), (0.046, -0.56), (0.066, -0.592), (0.062, -0.594), (0.036, -0.56)], 12, 0.94,
                   ripple=lambda a, v: 1 + 0.12 * np.exp(-((a - np.pi * 0.5) / 0.22) ** 2))
    return [upper, elbow, fan, fore]


def leg():
    """A plated right leg down to a long pointed sabaton."""
    def calf(a, v):
        return 1 + 0.16 * np.exp(-((v - 0.35) / 0.22) ** 2) * np.clip(-np.cos(a), 0, 1) + 0.1 * np.exp(-((((a + np.pi) % (2 * np.pi)) - np.pi) / 0.2) ** 2)

    thigh = k.lathe([(0.05, -0.41), (0.066, -0.405), (0.076, -0.3), (0.086, -0.18), (0.088, -0.08), (0.06, -0.03)], 12, 1.0, ripple=lambda a, v: 1 + 0.07 * np.exp(-((((a + np.pi) % (2 * np.pi)) - np.pi) / 0.2) ** 2))
    knee = k.orb(0.056, 0.058, 0.05, 10, 6).map(lambda v: v + np.stack((0 * v[:, 0], 0 * v[:, 0], 0.02 * np.clip(v[:, 2] / 0.05, 0, 1) ** 3), axis=1)).move(0, -0.435, 0.018)
    wing = k.extrude([(0, -0.045), (0.032, -0.028), (0.05, 0.006), (0.04, 0.04), (0.016, 0.03), (0, 0.044), (-0.026, 0.026), (-0.034, -0.012)][::-1], 0.007, 0.002).turn(0, 78, 0).move(0.06, -0.435, 0.012)
    shin = k.lathe([(0.03, -0.462), (0.056, -0.468), (0.06, -0.52), (0.061, -0.6), (0.052, -0.71), (0.043, -0.79), (0.05, -0.832), (0.03, -0.836)], 12, 1.0, ripple=calf)
    foot = []
    for i in range(5):
        t = i / 4
        z, w, h = -0.03 + 0.17 * t, 0.046 - 0.018 * t ** 2, 0.052 - 0.03 * t
        foot.append(k.sheet(lambda u, v, z=z, w=w, h=h: np.stack((np.sin(rad(-90 + 180 * u)) * w * (1 - 0.14 * v), -0.876 + np.cos(rad(-90 + 180 * u)) * h * (1 - 0.2 * v), z - 0.024 + 0.062 * v), axis=-1), 6, 1, thick=0.006, inside=(0, -0.9, z)))
    toe = k.horn(k.smooth([(0, -0.862, 0.12), (0, -0.866, 0.17), (0, -0.856, 0.215)], 5), 0.026, 6, 0.62, up=(0, 1, 0))
    sole = k.orb(0.046, 0.016, 0.115, 10, 4).move(0, -0.866, 0.05)
    heel = k.orb(0.037, 0.045, 0.036, 8, 5).move(0, -0.838, -0.036)
    return [thigh, knee, wing, shin, toe, sole, heel, *foot]


def mount(at, roots, r=0.016, thick=0.0075):
    """The setting of a weak point's gem, which the game puts at `at` facing forward: a bezel and a cup behind it,
    carried by stems from `roots` on the body. The hit zone stays where the skeleton had it, so the setting reaches out."""
    x, y, z = at
    out = [k.tube(np.array([(np.sin(a) * r, np.cos(a) * r, 0) for a in rad(np.arange(0, 360, 36))]) + (x, y, z - 0.002), r * 0.28, sides=5, closed=True),
           k.orb(r * 0.95, r * 0.95, r * 0.8, 10, 5).move(x, y, z - r * 0.85)]
    back = np.array((x, y, z - r * 1.1))
    for root in roots:
        root = np.array(root, float)
        middle = (root + back) / 2 + (0, 0, 0.18 * np.linalg.norm(back - root))
        out.append(k.tube(k.smooth([root, middle, back], 6), (thick * 1.5, thick, thick * 0.85), sides=6))
    return out
