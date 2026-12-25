using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Loot;
using Deepbound.Player;
using Deepbound.Progression;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public class SpikeTrap : NetworkBehaviour
    {
        public const float Length = 3f, PlateLength = 0.9f, RoomWidth = 3.4f;
        public const float Delay = 0.35f, Damage = 75f, Rearm = 1.4f, ImpaleSeconds = 0.8f, UpSeconds = 0.6f;

        public const float Radius = Length / 2f;

        public const float Reach = Length / 2f + PlateLength;

        public const float MinGap = 3f;

        public static bool ClearOfTraps(Vector3 at, System.Collections.Generic.IList<Vector3> beds, System.Collections.Generic.IList<DungeonLayout.FlameTrap> vents)
        {
            at.y = 0f;
            foreach (var b in beds) { var d = b; d.y = 0f; if (Vector3.Distance(d, at) < Reach * 2f + MinGap) return false; }
            if (vents != null)
                foreach (var v in vents) { var d = v.At; d.y = 0f; if (Vector3.Distance(d, at) < Reach + FlameJet.HalfWidth + MinGap) return false; }
            return true;
        }

        public readonly NetworkVariable<bool> Hidden = new NetworkVariable<bool>();

        public readonly NetworkVariable<float> Width = new NetworkVariable<float>(RoomWidth);

        public readonly NetworkVariable<bool> Jammed = new NetworkVariable<bool>();
        public const float JamSeconds = 2f, GlintRange = 7f;
        private float jamHeld;
        private float nextGlint;

        public static float HiddenChance(int depth) => Mathf.Clamp01(0.14f * (DungeonDirector.Tier(depth) - 0.5f));

        public static readonly System.Collections.Generic.List<SpikeTrap> All = new System.Collections.Generic.List<SpikeTrap>();

        private Transform spikes;
        private Transform[] plates = new Transform[2];
        private float armedAt = -1f, readyAt, upUntil = -1f;
        private float spikeOut, pressed;
        private readonly System.Collections.Generic.HashSet<Health> struck = new System.Collections.Generic.HashSet<Health>();

        public Vector3 PlateCenter(int i) => transform.position + transform.forward * ((i == 0 ? -1f : 1f) * (Length / 2f + PlateLength / 2f));

        private bool Inside(Vector3 p, float along, float halfLen)
        {
            var d = transform.InverseTransformPoint(p);
            return Mathf.Abs(d.y) < 1f && Mathf.Abs(d.x) <= Width.Value / 2f && Mathf.Abs(d.z - along) <= halfLen;
        }

        public bool OnBed(Vector3 p) => Inside(p, 0f, Length / 2f);
        public bool OnPlate(Vector3 p) => Inside(p, -(Length / 2f + PlateLength / 2f), PlateLength / 2f) || Inside(p, Length / 2f + PlateLength / 2f, PlateLength / 2f);

        public override void OnNetworkSpawn()
        {
            if (!All.Contains(this)) All.Add(this);
            BuildVisual();

            Hidden.OnValueChanged += (_, _) => Rebuild();
            Jammed.OnValueChanged += (_, _) => Rebuild();
        }

        private void Rebuild()
        {
            for (int i = transform.childCount - 1; i >= 0; i--) DestroyImmediate(transform.GetChild(i).gameObject);
            BuildVisual();
        }

        public override void OnNetworkDespawn() => All.Remove(this);

        public override void OnDestroy()
        {
            All.Remove(this);
            base.OnDestroy();
        }

        private void Update()
        {
            spikeOut = Mathf.MoveTowards(spikeOut, 0f, Time.deltaTime * 0.9f);
            pressed = Mathf.MoveTowards(pressed, 0f, Time.deltaTime * 1.5f);
            if (spikes != null) spikes.localPosition = new Vector3(0f, Mathf.Lerp(-1.05f, 0.02f, Mathf.Clamp01(spikeOut * 3f)), 0f);
            foreach (var pl in plates) if (pl != null) pl.localPosition = new Vector3(0f, 0.012f - 0.02f * Mathf.Clamp01(pressed * 2f), pl.localPosition.z);

            LocalJam();
            if (!IsServer) return;
            if (Jammed.Value) { armedAt = -1f; return; }

            if (armedAt > 0f && Time.time >= armedAt) Fire();
            if (upUntil > 0f)
            {
                if (Time.time < upUntil) Strike();
                else upUntil = -1f;
                return;
            }
            if (armedAt > 0f || Time.time < readyAt) return;

            foreach (var h in Health.All)
            {
                if (h == null || !h.IsAlive || h.Team == Team.Props) continue;
                if (!OnPlate(h.transform.position)) continue;
                armedAt = Time.time + Delay;
                ArmRpc();
                return;
            }
        }

        private void Fire()
        {
            armedAt = -1f;
            upUntil = Time.time + UpSeconds;
            readyAt = upUntil + Rearm;
            struck.Clear();
            Strike();
            FireRpc();
        }

        private void Strike()
        {
            int depth = Mathf.Max(0, DungeonDirector.Instance != null ? DungeonDirector.Instance.Floor.Value.y : 0);
            foreach (var h in Health.All.ToArray())
            {
                if (h == null || !h.IsAlive || h.Team == Team.Props || struck.Contains(h)) continue;
                if (!OnBed(h.transform.position)) continue;
                struck.Add(h);
                bool player = h.Team == Team.Players;
                h.Unavoidable().ServerDamage(player ? DungeonDirector.TrapBite(h) : Damage * (1f + 0.25f * DungeonDirector.Tier(depth)) * 2f, h.transform.position + Vector3.down, NetworkObjectId);
                if (player && h.IsAlive && h.TryGetComponent<PlayerDebuffs>(out var deb)) deb.ServerRoot(ImpaleSeconds);
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ArmRpc()
        {
            pressed = 1f;
            Sfx.Play(Sound.Creak, transform.position, 0.8f, 1.6f);
            Sfx.Play(Sound.Bash, transform.position, 0.35f, 2.2f);
        }

        private void LocalJam()
        {
            var me = NetworkPlayer.Local;
            if (me == null || Jammed.Value) { jamHeld = 0f; return; }
            var prog = me.GetComponent<PlayerProgress>();
            if (prog == null) return;

            if (Hidden.Value && prog.ClassId.Value == Classes.ClassId.Rogue && Time.time >= nextGlint && (me.transform.position - transform.position).sqrMagnitude < GlintRange * GlintRange)
            {
                nextGlint = Time.time + 1.6f;
                for (int i = 0; i < 2; i++) Vfx.Embers(PlateCenter(i) + Vector3.up * 0.05f, 3, new Color(1f, 0.9f, 0.6f), 0.4f, 0.04f, 0.6f);
            }
            bool onPlate = OnPlate(me.transform.position) && prog.CanDisarm && (!Hidden.Value || prog.ClassId.Value == Classes.ClassId.Rogue || jamHeld > 0f || Seen);
            if (!onPlate || !UI.Binds.Held(UI.Bind.Use) || UI.GameHud.MenuOpen) { jamHeld = 0f; return; }
            jamHeld += Time.deltaTime;
            UI.GameHud.ShowHold("Jamming the plate...", jamHeld / JamSeconds);
            if (jamHeld >= JamSeconds)
            {
                jamHeld = 0f;
                JamRpc(me.NetworkObject);
            }
        }

        private bool Seen => spikeOut > 0f || pressed > 0f || everFired;
        private bool everFired;

        [Rpc(SendTo.Server)]
        private void JamRpc(NetworkObjectReference who)
        {
            if (!who.TryGet(out var obj) || !obj.TryGetComponent<PlayerProgress>(out var p)) return;
            ServerJam(p);
        }

        public bool ServerJam(PlayerProgress by)
        {
            if (Jammed.Value || by == null || !by.CanDisarm) return false;
            if (!OnPlate(by.transform.position) && (by.transform.position - transform.position).sqrMagnitude > 9f) return false;
            if (by.ClassId.Value != Classes.ClassId.Rogue) by.Picks.Value--;
            Jammed.Value = true;
            armedAt = -1f;
            JammedRpc(by.name, by.ClassId.Value == Classes.ClassId.Rogue);
            return true;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void JammedRpc(string who, bool rogue)
        {
            Sfx.Play(Sound.Creak, transform.position, 0.8f, 0.8f);
            Sfx.Play(Sound.Block, transform.position, 0.5f, 1.6f);
            var me = NetworkPlayer.Local;
            if (me != null && (me.transform.position - transform.position).sqrMagnitude < 20f * 20f)
                UI.GameHud.Feed(who + (rogue ? " wedges the plate with a knife blade. The spikes stay down." : " jams the plate with a pick. The spikes stay down."), new Color(0.85f, 0.85f, 0.7f));
        }

        public static string PromptFor(PlayerProgress p)
        {
            if (p == null) return null;
            foreach (var t in All)
            {
                if (t == null || t.Jammed.Value || !t.OnPlate(p.transform.position)) continue;
                if (t.Hidden.Value && p.ClassId.Value != Classes.ClassId.Rogue && !t.Seen) continue;
                return p.CanDisarm ? "Hold F to jam the spike plate" + (p.ClassId.Value == Classes.ClassId.Rogue ? "" : "  (" + p.Picks.Value + " picks)") : "A spike plate  -  Tinker's Picks (Hobb) or a Rogue could jam it";
            }
            return null;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void FireRpc()
        {
            spikeOut = 1f;
            everFired = true;
            Sfx.Play(Sound.Shatter, transform.position + Vector3.up * 0.3f, 0.9f, 0.6f);
            Sfx.Play(Sound.Slam, transform.position, 0.6f, 1.3f);
            Vfx.Embers(transform.position + Vector3.up * 0.2f, 10, new Color(0.45f, 0.4f, 0.35f), 2.5f, 0.06f, 0.8f);
        }

        private void BuildVisual()
        {
            float w = Width.Value;
            bool hidden = Hidden.Value;
            var stone = new Color(0.36f, 0.34f, 0.32f);
            var seam = new Color(0.07f, 0.065f, 0.06f);

            var iron = new Color(0.3f, 0.27f, 0.25f);
            if (hidden) PropKit.Block(transform, "Bed", new Vector3(w, 0.03f, Length), Mat.Flagstone, Color.white, new Vector3(0f, 0.015f, 0f), default, 0.006f);
            else
            {
                PropKit.Block(transform, "Bed", new Vector3(w - 0.12f, 0.026f, Length - 0.12f), Mat.Steel, iron, new Vector3(0f, 0.013f, 0f), default, 0.006f);
                foreach (float sx in new[] { -1f, 1f })
                {
                    PropKit.Block(transform, "Frame", new Vector3(0.08f, 0.034f, Length), Mat.Steel, iron * 0.75f, new Vector3(sx * (w / 2f - 0.04f), 0.017f, 0f), default, 0.01f);
                    PropKit.Block(transform, "Frame", new Vector3(w - 0.16f, 0.034f, 0.08f), Mat.Steel, iron * 0.75f, new Vector3(0f, 0.017f, sx * (Length / 2f - 0.04f)), default, 0.01f);
                    int count = Mathf.Max(3, Mathf.RoundToInt(Length / 0.3f));
                    for (int k = 0; k < count; k++)
                        PropKit.Put(transform, "Rivet", PropKit.Stud(0.018f, 0.012f), Mat.Steel, iron * 1.25f, new Vector3(sx * (w / 2f - 0.04f), 0.034f, Mathf.Lerp(-Length / 2f + 0.06f, Length / 2f - 0.06f, k / (count - 1f))));
                }
            }
            int cols = Mathf.Max(3, Mathf.RoundToInt(w / 0.42f)), rows = Mathf.RoundToInt(Length / 0.42f);
            spikes = MeshKit.Pivot(transform, "Spikes", new Vector3(0f, -1.05f, 0f));
            var spikeMesh = MeshKit.Lathe("bedSpikeForged", new[] { new Vector2(0f, 0f), new Vector2(0.05f, 0f), new Vector2(0.03f, 0.07f), new Vector2(0.028f, 0.55f), new Vector2(0.038f, 0.6f), new Vector2(0f, 1f) }, 4);
            var collar = PropKit.Stud(0.055f, 0.01f, 0.8f);
            for (int x = 0; x < cols; x++)
                for (int z = 0; z < rows; z++)
                {
                    var p = new Vector3((x + 0.5f) / cols * w - w / 2f + ((z % 2) * 0.1f), 0f, (z + 0.5f) / rows * Length - Length / 2f);
                    if (!hidden)
                    {
                        PropKit.Put(transform, "Collar", collar, Mat.Steel, iron * 1.2f, p + Vector3.up * 0.024f, new Vector3(0f, 45f, 0f));
                        PropKit.Put(transform, "Hole", PropKit.Decal, Mat.Dark, seam, p + Vector3.up * 0.0345f, new Vector3(0f, 45f, 0f), new Vector3(0.07f, 1f, 0.07f));
                    }
                    float tall = 0.95f + ((x * 7 + z * 13) % 5) * 0.04f;
                    PropKit.Put(spikes, "Spike", spikeMesh, Mat.Steel, new Color(0.45f, 0.32f, 0.24f) * (0.9f + 0.05f * ((x + z) % 3)), p, new Vector3(((x + z) % 3 - 1) * 4f, 45f, ((x * z) % 3 - 1) * 4f), new Vector3(1f, tall, 1f));
                }
            for (int z = 0; z < rows; z++)
                PropKit.Block(spikes, "Rail", new Vector3(w - 0.1f, 0.05f, 0.08f), Mat.Steel, iron * 0.8f, new Vector3(0f, 0.025f, (z + 0.5f) / rows * Length - Length / 2f), default, 0.01f);

            for (int i = 0; i < 2; i++)
            {
                float along = (i == 0 ? -1f : 1f) * (Length / 2f + PlateLength / 2f);
                plates[i] = MeshKit.Pivot(transform, "Plate" + i, new Vector3(0f, 0.012f, along));
                PropKit.Block(plates[i], "Slab", new Vector3(w - 0.06f, 0.024f, PlateLength - 0.06f), Mat.Flagstone, stone, Vector3.zero, default, 0.008f);
                if (hidden) continue;
                PropKit.Put(plates[i], "Glyph", ItemKit.Torus(0.16f, 0.014f, 24, 4), Mat.Dark, seam, new Vector3(0f, 0.012f, 0f), Vector3.zero, new Vector3(1f, 0.25f, 1f));
                PropKit.Put(plates[i], "Glyph", PropKit.Extrude("plateArrow", new[] { new Vector2(-0.1f, 0f), new Vector2(0.1f, 0f), new Vector2(0f, 0.17f) }, 0.006f), Mat.Dark, seam, new Vector3(0f, 0.012f, -0.07f), new Vector3(0f, 0f, 90f));

                foreach (float s in new[] { -1f, 1f })
                {
                    var a = MeshKit.Part(plates[i], "Seam", MeshKit.Box(new Vector3(w, 0.026f, 0.03f)), Mat.Dark, new Vector3(0f, 0f, s * PlateLength / 2f));
                    var b = MeshKit.Part(plates[i], "Seam", MeshKit.Box(new Vector3(0.03f, 0.026f, PlateLength)), Mat.Dark, new Vector3(s * (w / 2f - 0.015f), 0f, 0f));
                    ArtLibrary.Tint(a.GetComponent<Renderer>(), seam);
                    ArtLibrary.Tint(b.GetComponent<Renderer>(), seam);
                }
            }
            if (Jammed.Value)
                for (int i = 0; i < 2; i++)
                    for (int k = -1; k <= 1; k += 2)
                    {
                        var wedge = MeshKit.Part(plates[i], "Wedge", MeshKit.Box(new Vector3(0.09f, 0.08f, 0.36f)), Mat.Steel, new Vector3(k * (w / 2f - 0.08f), 0.04f, 0f), new Vector3(0f, k * 24f, 0f));
                        ArtLibrary.Tint(wedge.GetComponent<Renderer>(), new Color(0.85f, 0.78f, 0.6f));
                    }
            MeshKit.MergeParts(transform);
        }
    }
}
