# New class ideas (2026-12-10)

Status: the Gaoler (section 1) is built (`Player/GaolerKit.cs`, `docs/systems/player-and-classes.md`). Sections 2 and 3 remain ideas.

The user asked for a brainstorm of a new melee or mid-range class. The roster today: Knight (shield melee), Rogue
(dagger melee), Flagellant (flail melee, self-harm), Mage and Plague Doctor (ranged casters), Ranger (bow), Cleric
(healer). Nobody fights at **4–9 m**, between a sword's reach and a bow's. Every class spends mana.

## 1. The Gaoler (recommended): mid-range control
A prison warden with a hooked iron chain and a ring of keys. Fights at 4–9 m.
- **LMB, Chain Lash**: a sweeping lash in a 7 m arc. Its tip (the last metre) hits harder, so the Gaoler wants to
  hold enemies at the chain's length, not in their face.
- **RMB, Hook** (mana): throw the hook; an enemy hit is dragged to 3 m in front of you (bosses: you are dragged to
  them). Pulls an archer off a ledge or a brute away from the Cleric.
- **Q, Shackle** (mana): chain two enemies together for 6 s. Damage dealt to one is shared with the other, and if
  they pull apart past 8 m both are stunned.
- **E, Gallows** (mana): plant an iron post; every enemy within 5 m is chained to it and cannot leave the circle.
- **Passive, Turnkey**: a chained or hooked enemy takes +20% damage from allies (co-op hook).
- **Ultimate, The Oubliette**: a 6 m pit opens under the target; everything in it falls, is stunned and takes
  heavy damage on landing.
- Look: a leather apron, a jailer's iron mask, keys at the belt; the chain lies in coils on the floor before a throw.
- Why it fits: control and pulls are the one co-op role no one fills; the mid-range gap is real; the hook and the
  shackle are readable from across a room (a visible chain between two enemies).

## 2. The Gravedigger: heavy melee
A sexton with a spade. Slow, wide swings; digs.
- Swings knock enemies prone; a prone enemy takes double damage from the next hit.
- **Unearth** (mana): raise a cairn of earth as cover that blocks projectiles for 8 s.
- **Bury** (mana): a downed elite is buried for 4 s (out of the fight), then bursts out weakened.
- Passive: each kill leaves a grave mound; standing on one restores mana.
- Risk: overlaps the Knight (melee frontliner) and the Flagellant (heavy swings).

## 3. The Censer-bearer: mid-range zone support
A thurible swung on a 5 m chain.
- Swings leave incense clouds; allies in incense deal +10% damage, enemies in it are slowed.
- **Swing wide** (mana): a 360° spin that drags the clouds with you.
- **Holy smoke** (mana): a cloud that hides allies from enemy sight (ties into enemy sight cones).
- Risk: overlaps the Cleric (support) and the Rogue's smoke.

**Recommendation: the Gaoler.** It is the only one of the three with no overlap, it fills the 4–9 m gap, and its
pulls and shackles make co-op plays (hook a target into the Knight's swing, shackle the two brutes together).
