"""The Gravewarden's door where it lands: on its side against the stones it tore up, filling the block of cover that
World/Breakable.Masonry gives it (2.6 wide, 1.5 high, 1.8 deep). In metres, not on a rig."""
import numpy as np

import forge as k
import gravewarden
from figure import Figure

STONE, DARK = gravewarden.STONE, "68655A"


def slab(size, at, turn, seed):
    """A broken paving stone: a bevelled block with its corners knocked about."""
    rng = np.random.default_rng(seed)
    w, h, d = size
    outline = np.array([(-1, -0.8), (-0.7, -1), (0.75, -1), (1, -0.7), (1, 0.6), (0.8, 1), (-0.5, 1), (-1, 0.72)]) + 0.16 * (rng.random((8, 2)) - 0.5)
    return k.extrude(outline * (w / 2, h / 2), d, 0.03).turn(*turn).move(*at)


def make():
    f = Figure("GraveDoor", {"Prop": (None, (0, 0, 0), (0, 0, 0))})
    gravewarden.door(f, "Prop", lambda s: s.scale(2.25).turn(0, 0, 90).turn(-22, 0, 0).move(-0.02, 0.78, 0.36))
    stones = [slab((1.15, 1.2, 0.34), (-0.62, 0.5, 0.02), (-20, 6, 5), 1), slab((1.1, 1.05, 0.36), (0.55, 0.48, -0.02), (-18, -8, -7), 2),
              slab((0.8, 1.0, 0.36), (-0.1, 0.42, -0.55), (-24, 16, 12), 3)]
    chips = [slab((0.55, 0.4, 0.5), (-0.95, 0.17, -0.55), (12, 30, 6), 4), slab((0.6, 0.36, 0.5), (0.9, 0.15, -0.58), (-8, -24, 4), 5), slab((0.42, 0.26, 0.36), (1.05, 0.1, 0.5), (6, 40, 0), 6),
             slab((0.5, 0.24, 0.34), (-1.0, 0.09, 0.56), (0, -30, 8), 7), slab((0.3, 0.2, 0.3), (0.3, 0.08, 0.78), (10, 12, 0), 8)]
    f.add("Prop", "TornStone", "Bone", STONE, *stones, angle=30)
    f.add("Prop", "TornChips", "Bone", DARK, *chips, angle=30)
    return f
