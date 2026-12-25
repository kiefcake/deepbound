using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Player;
using Deepbound.Progression;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public partial class SideShrine
    {
        public const float VaultPlateRadius = 1.25f, VaultHold = 2.5f, VaultShove = 2.2f, VaultTrickleEvery = 7f, VaultFirstTrickle = 2.5f, VaultNear = 8f;

        private static readonly Color VaultGold = new Color(1f, 0.82f, 0.4f), VaultDim = new Color(0.3f, 0.24f, 0.12f);

        public readonly NetworkVariable<float> VaultHeld = new NetworkVariable<float>();
        public readonly NetworkVariable<Vector3> Slide = new NetworkVariable<Vector3>();

        private readonly List<SideShrine> vaultPlates = new List<SideShrine>();
        private SideShrine vaultBrazier;
        private Transform plateTop;
        private Renderer[] plateGlyphs;
        private Renderer cofferLock;
        private float nextVaultScan, nextTrickle = -1f;
        private bool plateDown;

        public bool Pressed => Coins.Value > 0;

        private string VaultPrompt()
        {
            switch (Type.Value)
            {
                case Kind.VaultBrazier: return "Shove the iron brazier  (heavy enough to hold a plate down)";
                case Kind.VaultCoffer: return "Sealed: hold both end plates at once";
            }
            return null;
        }

        private void ServerVaultUse(PlayerProgress who)
        {
            var director = DungeonDirector.Instance;
            if (Type.Value != Kind.VaultBrazier || director == null) return;
            var push = transform.position - who.transform.position;
            push.y = 0f;
            if (push.sqrMagnitude < 0.01f) push = who.transform.forward;
            var to = SeatOnPlate(transform.position + push.normalized * VaultShove);
            if (!director.VaultCanSlide(Group.Value, to)) { RefuseRpc(who.OwnerClientId, "It will not slide that way"); return; }
            Slide.Value = to;
            RoomFxRpc(16, who.name);
        }

        private Vector3 SeatOnPlate(Vector3 to)
        {
            foreach (var s in All)
            {
                if (s == null || s.Type.Value != Kind.VaultPlate || s.Group.Value != Group.Value) continue;
                var seat = s.transform.position;
                if (OnVaultPlate(seat, to, VaultPlateRadius * 0.8f)) return new Vector3(seat.x, to.y, seat.z);
            }
            return to;
        }

        private void VaultFx(byte what, string who, Vector3 at)
        {
            switch (what)
            {
                case 15:
                    Sfx.Play(Sound.Relic, at, 1f, 0.8f);
                    Sfx.Play(Sound.Chain, at, 1f, 0.6f);
                    Vfx.Ring(at + Vector3.up * 0.05f, 3.5f, VaultGold, 0.8f);
                    UI.GameHud.Feed("Both plates hold: the coffer opens", VaultGold);
                    break;
                case 16:
                    Sfx.Play(Sound.Slam, at, 0.7f, 0.5f);
                    Vfx.Smoke(at, 2, 0.5f, 1f);
                    break;
            }
        }

        private void ResolvePlates()
        {
            if ((vaultPlates.Count >= 2 && vaultBrazier != null) || Time.time < nextVaultScan) return;
            nextVaultScan = Time.time + 0.5f;
            vaultPlates.Clear();
            foreach (var s in All)
            {
                if (s == null || s.Group.Value != Group.Value) continue;
                if (s.Type.Value == Kind.VaultPlate) vaultPlates.Add(s);
                else if (s.Type.Value == Kind.VaultBrazier) vaultBrazier = s;
            }
        }

        private bool Weighed(SideShrine plate)
        {
            var at = plate.transform.position;
            foreach (var p in PlayerLife.All)
            {
                if (p == null || !p.Targetable) continue;
                if (OnVaultPlate(at, p.transform.position, VaultPlateRadius)) return true;
            }
            return vaultBrazier != null && OnVaultPlate(at, vaultBrazier.Slide.Value, VaultPlateRadius * 0.8f);
        }

        public static bool OnVaultPlate(Vector3 plate, Vector3 at, float radius)
        {
            var d = at - plate;
            if (Mathf.Abs(d.y) > 1.4f) return false;
            d.y = 0f;
            return d.sqrMagnitude <= radius * radius;
        }

        private void ServerVaultTick()
        {
            ResolvePlates();
            if (vaultPlates.Count < 2) return;
            bool a = Weighed(vaultPlates[0]), b = Weighed(vaultPlates[1]);
            SetPressed(vaultPlates[0], a);
            SetPressed(vaultPlates[1], b);
            float held = a && b ? VaultHeld.Value + Time.deltaTime : Mathf.Max(0f, VaultHeld.Value - Time.deltaTime * 2f);
            held = Mathf.Min(VaultHold, held);
            if (!Mathf.Approximately(held, VaultHeld.Value)) VaultHeld.Value = held;
            var director = DungeonDirector.Instance;
            bool watched = director != null && director.VaultOccupied(Group.Value, transform.position, VaultNear);
            if (nextTrickle < 0f && watched) nextTrickle = Time.time + VaultFirstTrickle;
            if (nextTrickle >= 0f && Time.time >= nextTrickle)
            {
                nextTrickle = Time.time + VaultTrickleEvery;
                if (watched) director.ServerVaultTrickle(Group.Value);
            }
            if (held < VaultHold) return;
            Spent.Value = true;
            foreach (var plate in vaultPlates) SetPressed(plate, true);
            RoomFxRpc(15, "");
            director?.ServerVaultOpen(Group.Value);
        }

        private static void SetPressed(SideShrine plate, bool on)
        {
            byte v = (byte)(on ? 1 : 0);
            if (plate.Coins.Value != v) plate.Coins.Value = v;
        }

        private void VaultUpdate()
        {
            switch (Type.Value)
            {
                case Kind.VaultBrazier:
                    if (IsServer && Slide.Value == Vector3.zero) Slide.Value = transform.position;
                    if (Slide.Value != Vector3.zero) transform.position = Vector3.Lerp(transform.position, Slide.Value, Time.deltaTime * 7f);
                    break;
                case Kind.VaultPlate:
                    if (plateDown != Pressed)
                    {
                        plateDown = Pressed;
                        if (plateDown) Sfx.Play(Sound.Slam, transform.position, 0.35f, 1.4f);
                        else Sfx.Play(Sound.Creak, transform.position, 0.4f, 1.3f);
                    }
                    if (plateTop != null)
                    {
                        plateTop.localPosition = Vector3.Lerp(plateTop.localPosition, new Vector3(0f, Pressed ? -0.05f : 0.02f, 0f), Time.deltaTime * 10f);
                        float k = Pressed ? 1.6f + 0.3f * Mathf.Sin(Time.time * 4f) : 0.3f;
                        foreach (var r in plateGlyphs) if (r != null) ArtLibrary.SetGlow(r, VaultGold * k);
                    }
                    break;
                case Kind.VaultCoffer:
                    if (IsServer && !Spent.Value) ServerVaultTick();
                    if (cofferLock != null && !Spent.Value) ArtLibrary.SetGlow(cofferLock, VaultGold * (0.5f + 2.5f * VaultHeld.Value / VaultHold));
                    break;
            }
        }

        private void BuildVaultVisual()
        {
            switch (Type.Value)
            {
                case Kind.VaultPlate:
                {
                    var ring = MeshKit.Pivot(vis, "RingArt", Vector3.zero);
                    var stone = new Color(0.62f, 0.6f, 0.58f);
                    for (int i = 0; i < 12; i++)
                    {
                        var q = Quaternion.Euler(0f, i * 30f, 0f);
                        PropKit.Put(ring, "Ring", PropKit.Arc(1.14f, 1.42f, -14.4f, 14.4f, 0.08f, 3), Mat.StoneWall, stone * (i % 2 == 0 ? 1f : 0.88f), Vector3.up * 0.04f, (q * Quaternion.Euler(0f, 0f, 90f)).eulerAngles);
                    }
                    PropKit.Put(ring, "Inlay", ItemKit.Torus(1.16f, 0.018f, 48, 4), Mat.Gold, VaultGold * 0.6f, Vector3.up * 0.08f);
                    MeshKit.MergeParts(ring);
                    plateTop = MeshKit.Pivot(vis, "Top", new Vector3(0f, 0.02f, 0f));
                    PropKit.Put(plateTop, "Face", ItemKit.Tube(1.12f, 1.1f, 0.1f, 20), Mat.Marble, Color.white, new Vector3(0f, 0.01f, 0f));
                    PropKit.Put(plateTop, "Bezel", ItemKit.Torus(1.1f, 0.03f, 48, 5), Mat.Gold, VaultGold * 0.7f, new Vector3(0f, 0.11f, 0f));
                    PropKit.Put(plateTop, "InnerRing", ItemKit.Torus(0.42f, 0.02f, 32, 5), Mat.Gold, VaultGold * 0.7f, new Vector3(0f, 0.115f, 0f));
                    for (int i = 0; i < 8; i++)
                        PropKit.Put(plateTop, "Spoke", PropKit.Bevel(new Vector3(0.025f, 0.012f, 0.6f), 0.004f), Mat.Gold, VaultGold * 0.55f, Quaternion.Euler(0f, i * 45f + 22.5f, 0f) * Vector3.forward * 0.76f + Vector3.up * 0.115f, new Vector3(0f, i * 45f + 22.5f, 0f));
                    MeshKit.MergeParts(plateTop);
                    plateGlyphs = new Renderer[9];
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * 45f;
                        var g = MeshKit.Part(plateTop, "Glyph", PropKit.Bevel(new Vector3(0.12f, 0.02f, 0.3f), 0.008f), Mat.Glow, Quaternion.Euler(0f, a, 0f) * Vector3.forward * 0.8f + Vector3.up * 0.115f, new Vector3(0f, a, 0f));
                        g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        plateGlyphs[i] = g.GetComponent<Renderer>();
                    }
                    var seal = MeshKit.Part(plateTop, "Seal", ItemKit.Tube(0.3f, 0.28f, 0.02f, 12), Mat.Glow, new Vector3(0f, 0.11f, 0f));
                    seal.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    plateGlyphs[8] = seal.GetComponent<Renderer>();
                    foreach (var r in plateGlyphs) ArtLibrary.SetGlow(r, VaultGold * 0.3f);
                    break;
                }
                case Kind.VaultBrazier:
                {
                    var bowl = MeshKit.Pivot(vis, "BowlArt", Vector3.zero);
                    PropKit.Brazier(bowl, 0.7f, 0.72f, 0.5f, 3, PropKit.Iron, Mat.Steel, 5);
                    foreach (float s in new[] { -1f, 1f })
                    {
                        PropKit.Put(bowl, "Handle", ItemKit.Torus(0.11f, 0.018f, 14, 5, 200f), Mat.Steel, PropKit.Iron * 1.2f, new Vector3(s * 0.74f, 1.08f, 0f), new Vector3(0f, s > 0f ? 0f : 180f, s * 90f));
                        PropKit.Put(bowl, "Boss", ItemKit.Orb(0.04f, 10, 6), Mat.Gold, VaultGold * 0.6f, new Vector3(s * 0.7f, 1.06f, 0f));
                    }
                    PropKit.Coals(bowl, Vector3.up * 1.12f, 0.54f, 14, 9);
                    MeshKit.MergeParts(bowl);
                    var coals = MeshKit.Part(vis, "Coals", MeshKit.Cylinder(0.56f, 0.5f, 0.05f, 12), Mat.Glow, new Vector3(0f, 1.1f, 0f));
                    ArtLibrary.SetGlow(coals.GetComponent<Renderer>(), new Color(1f, 0.4f, 0.1f) * 0.9f);
                    glow = AddLight(new Color(1f, 0.55f, 0.2f), 5f, 1.5f);
                    break;
                }
                case Kind.VaultCoffer:
                {
                    var art = MeshKit.Pivot(vis, "CofferArt", Vector3.zero);
                    var stone = new Color(0.6f, 0.58f, 0.56f);
                    PropKit.Put(art, "Slab", ItemKit.Tube(1.5f, 1.45f, 0.12f, 14), Mat.StoneWall, stone * 0.9f, Vector3.zero);
                    PropKit.Put(art, "SlabInlay", ItemKit.Torus(1.3f, 0.02f, 48, 4), Mat.Gold, VaultGold * 0.5f, Vector3.up * 0.12f);
                    PropKit.Block(art, "Plinth", new Vector3(1.7f, 0.22f, 1.1f), Mat.StoneWall, stone, new Vector3(0f, 0.23f, 0f), default, 0.03f);
                    foreach (var (rot, at, len) in new[] { (Quaternion.identity, new Vector3(0f, 0.32f, 0.55f), 1.7f), (Quaternion.Euler(0f, 180f, 0f), new Vector3(0f, 0.32f, -0.55f), 1.7f), (Quaternion.Euler(0f, 90f, 0f), new Vector3(0.85f, 0.32f, 0f), 1.1f), (Quaternion.Euler(0f, -90f, 0f), new Vector3(-0.85f, 0.32f, 0f), 1.1f) })
                        PropKit.Moulding(art, "PlinthCap", at, rot, len + 0.06f, 0.05f, 0.06f, Mat.StoneWall, stone * 1.08f);
                    var bodySize = new Vector3(1.3f, 0.6f, 0.8f);
                    var bodyAt = new Vector3(0f, 0.65f, 0f);
                    PropKit.PlankWalls(art, bodyAt, bodySize, 3, PropKit.DarkOak, 13, 0.03f);
                    PropKit.CornerGuards(art, bodyAt, bodySize, 0.09f, PropKit.DarkIron, 2);
                    foreach (float x in new[] { -0.45f, 0.45f })
                    {
                        PropKit.Strap(art, "Band", new Vector3(x, 0.36f, 0.415f), new Vector3(x, 0.95f, 0.415f), Vector3.forward, 0.1f, 0.012f, PropKit.DarkIron, 3);
                        PropKit.Strap(art, "Band", new Vector3(x, 0.36f, -0.415f), new Vector3(x, 0.95f, -0.415f), Vector3.back, 0.1f, 0.012f, PropKit.DarkIron, 3);
                    }
                    foreach (float s in new[] { -1f, 1f })
                        PropKit.RingPull(art, "Handle", new Vector3(s * 0.665f, 0.72f, 0f), Vector3.right * s, 0.08f, PropKit.DarkIron);
                    var lid = MeshKit.Pivot(art, "LidArt", new Vector3(0f, 0.95f, 0f));
                    PropKit.ArchLid(lid, 1.36f, 0.86f, 0.06f, 0.16f, PropKit.DarkOak, PropKit.DarkIron, new[] { -0.45f, 0.45f }, 6, 21, Mat.Steel);
                    PropKit.Put(art, "Hasp", PropKit.Bevel(new Vector3(0.12f, 0.2f, 0.02f), 0.005f), Mat.Gold, VaultGold * 0.6f, new Vector3(0f, 0.96f, 0.44f));
                    foreach (float side in new[] { -1f, 1f })
                        PropKit.Links(art, "Chain", new Vector3(side * 0.66f, 0.42f, side * 0.42f), new Vector3(-side * 0.1f, 1.2f, side * 0.1f), 0.055f, PropKit.DarkIron * 1.3f);
                    PropKit.Put(art, "LockBody", ItemKit.Lathe("vaultLockBody", new[] { new Vector2(0f, -0.12f), new Vector2(0.1f, -0.11f), new Vector2(0.12f, -0.04f), new Vector2(0.12f, 0.06f), new Vector2(0.1f, 0.1f), new Vector2(0f, 0.1f) }, 10), Mat.Steel, PropKit.DarkIron * 1.4f, new Vector3(0f, 0.8f, 0.45f), new Vector3(90f, 0f, 0f), new Vector3(1f, 0.4f, 1f));
                    PropKit.Put(art, "Shackle", ItemKit.Torus(0.08f, 0.018f, 14, 5, 200f), Mat.Steel, PropKit.DarkIron * 1.4f, new Vector3(0f, 0.92f, 0.46f), new Vector3(0f, 0f, 0f) + new Vector3(90f, 0f, 0f));
                    MeshKit.MergeParts(art);
                    var lockGlow = MeshKit.Part(vis, "Lock", PropKit.Extrude("vaultKeyhole", new[] { new Vector2(0f, 0.05f), new Vector2(0.035f, 0.02f), new Vector2(0.015f, -0.06f), new Vector2(-0.015f, -0.06f), new Vector2(-0.035f, 0.02f) }, 0.012f), Mat.Glow, new Vector3(0f, 0.8f, 0.5f), new Vector3(0f, 90f, 0f));
                    lockGlow.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    cofferLock = lockGlow.GetComponent<Renderer>();
                    ArtLibrary.SetGlow(cofferLock, VaultGold * 0.5f);
                    glow = AddLight(VaultGold, 6f, 1.6f);
                    if (Spent.Value) vis.gameObject.SetActive(false);
                    break;
                }
            }
        }
    }
}
