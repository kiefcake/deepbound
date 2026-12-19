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
        private Transform plateTop;
        private Renderer[] plateGlyphs;
        private Renderer cofferLock;
        private float nextVaultScan, nextTrickle = -1f;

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
            var to = transform.position + push.normalized * VaultShove;
            if (!director.VaultCanSlide(Group.Value, to)) { RefuseRpc(who.OwnerClientId, "It will not slide that way"); return; }
            Slide.Value = to;
            RoomFxRpc(16, who.name);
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
            if (vaultPlates.Count >= 2 || Time.time < nextVaultScan) return;
            nextVaultScan = Time.time + 0.5f;
            vaultPlates.Clear();
            foreach (var s in All)
                if (s != null && s.Type.Value == Kind.VaultPlate && s.Group.Value == Group.Value) vaultPlates.Add(s);
        }

        private bool Weighed(SideShrine plate)
        {
            var at = plate.transform.position;
            foreach (var p in PlayerLife.All)
            {
                if (p == null || !p.Targetable) continue;
                if (OnVaultPlate(at, p.transform.position, VaultPlateRadius)) return true;
            }
            foreach (var s in All)
                if (s != null && s.Type.Value == Kind.VaultBrazier && s.Group.Value == Group.Value && OnVaultPlate(at, s.Slide.Value, VaultPlateRadius * 0.8f)) return true;
            return false;
        }

        public static bool OnVaultPlate(Vector3 plate, Vector3 at, float radius)
        {
            var d = at - plate;
            if (Mathf.Abs(d.y) > 1.4f) return false;
            d.y = 0f;
            return d.sqrMagnitude <= radius * radius;
        }

        private bool PlayerNear(float range)
        {
            foreach (var p in PlayerLife.All)
                if (p != null && p.Targetable && (p.transform.position - transform.position).sqrMagnitude <= range * range) return true;
            return false;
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
            if (nextTrickle < 0f && (a || b || PlayerNear(VaultNear))) nextTrickle = Time.time + VaultFirstTrickle;
            if (nextTrickle >= 0f && Time.time >= nextTrickle)
            {
                nextTrickle = Time.time + VaultTrickleEvery;
                director?.ServerVaultTrickle(Group.Value);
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
                    MeshKit.Part(vis, "Ring", MeshKit.Cylinder(1.4f, 1.34f, 0.08f, 20), Mat.StoneWall, Vector3.zero);
                    plateTop = MeshKit.Pivot(vis, "Top", new Vector3(0f, 0.02f, 0f));
                    MeshKit.Part(plateTop, "Face", MeshKit.Cylinder(1.12f, 1.1f, 0.1f, 20), Mat.Marble, new Vector3(0f, 0.06f, 0f));
                    plateGlyphs = new Renderer[9];
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * 45f;
                        var g = MeshKit.Part(plateTop, "Glyph", MeshKit.Box(new Vector3(0.12f, 0.02f, 0.3f)), Mat.Glow, Quaternion.Euler(0f, a, 0f) * Vector3.forward * 0.8f + Vector3.up * 0.165f, new Vector3(0f, a, 0f));
                        g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        plateGlyphs[i] = g.GetComponent<Renderer>();
                    }
                    var seal = MeshKit.Part(plateTop, "Seal", MeshKit.Cylinder(0.3f, 0.3f, 0.02f, 12), Mat.Glow, new Vector3(0f, 0.165f, 0f));
                    seal.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    plateGlyphs[8] = seal.GetComponent<Renderer>();
                    foreach (var r in plateGlyphs) ArtLibrary.SetGlow(r, VaultGold * 0.3f);
                    break;
                }
                case Kind.VaultBrazier:
                {
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i * 120f * Mathf.Deg2Rad;
                        MeshKit.Part(vis, "Leg", MeshKit.Box(new Vector3(0.12f, 0.7f, 0.12f)), Mat.Steel, new Vector3(Mathf.Sin(a) * 0.42f, 0.35f, Mathf.Cos(a) * 0.42f), new Vector3(Mathf.Cos(a) * 12f, 0f, -Mathf.Sin(a) * 12f));
                    }
                    MeshKit.Part(vis, "Bowl", MeshKit.Lathe("vaultBrazier", new[] { new Vector2(0f, 0.65f), new Vector2(0.3f, 0.7f), new Vector2(0.62f, 1.0f), new Vector2(0.7f, 1.2f), new Vector2(0.62f, 1.2f) }, 12), Mat.Dark, Vector3.zero);
                    MeshKit.Part(vis, "Rim", MeshKit.Cylinder(0.72f, 0.72f, 0.06f, 12), Mat.Steel, new Vector3(0f, 1.16f, 0f));
                    foreach (float s in new[] { -1f, 1f })
                        MeshKit.Part(vis, "Handle", MeshKit.Box(new Vector3(0.3f, 0.07f, 0.07f)), Mat.Steel, new Vector3(s * 0.84f, 1.1f, 0f));
                    var coals = MeshKit.Part(vis, "Coals", MeshKit.Cylinder(0.56f, 0.5f, 0.05f, 12), Mat.Glow, new Vector3(0f, 1.1f, 0f));
                    ArtLibrary.SetGlow(coals.GetComponent<Renderer>(), new Color(1f, 0.4f, 0.1f) * 0.9f);
                    glow = AddLight(new Color(1f, 0.55f, 0.2f), 5f, 1.5f);
                    break;
                }
                case Kind.VaultCoffer:
                {
                    MeshKit.Part(vis, "Slab", MeshKit.Cylinder(1.5f, 1.45f, 0.12f, 14), Mat.StoneWall, Vector3.zero);
                    MeshKit.Part(vis, "Plinth", MeshKit.Box(new Vector3(1.7f, 0.25f, 1.1f)), Mat.StoneWall, new Vector3(0f, 0.24f, 0f));
                    MeshKit.Part(vis, "Body", MeshKit.Box(new Vector3(1.3f, 0.6f, 0.8f)), Mat.Wood, new Vector3(0f, 0.65f, 0f));
                    MeshKit.Part(vis, "Lid", MeshKit.Box(new Vector3(1.36f, 0.16f, 0.86f)), Mat.Steel, new Vector3(0f, 1.03f, 0f));
                    foreach (float x in new[] { -0.45f, 0.45f })
                        MeshKit.Part(vis, "Band", MeshKit.Box(new Vector3(0.1f, 0.84f, 0.88f)), Mat.Steel, new Vector3(x, 0.7f, 0f));
                    foreach (float side in new[] { -1f, 1f })
                        MeshKit.Part(vis, "Chain", MeshKit.Box(new Vector3(0.05f, 0.05f, 1.05f)), Mat.Steel, new Vector3(side * 0.25f, 1.14f, 0f), new Vector3(0f, side * 25f, 0f));
                    var lockGlow = MeshKit.Part(vis, "Lock", MeshKit.Box(new Vector3(0.2f, 0.22f, 0.04f)), Mat.Glow, new Vector3(0f, 0.8f, 0.42f));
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
