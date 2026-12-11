using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Enemies
{
    public partial class WardenBrain : BossBrain
    {
        [SerializeField] private int act;
        public int Act => act;

        private static readonly string[] Names = { "Marrowgut, the Bone Colossus", "The Drowned Knight", "Sir Aldous Vane", "The Choirmaster", "Gorr, the Rot Below" };
        private static readonly string[] WardenTitles = { "Warden of the Upper Crypts", "Warden of the Flooded Stair", "The King's Shield", "Warden of the Nave", "Warden of the Last Stair" };
        private static readonly string[] PromotedEpithets = { "", "", "The King's Shield, Who Never Knelt", "Master of the Black Choir", "Warden of the Last Stair, Who Ate the Dead" };
        private static readonly string[] Words =
        {
            "Bones... to the... pile...",
            "The water is... warm... at last...",
            "The King... will need... another shield...",
            "The hymn... goes on... without me...",
            "Below me... it is... still... singing...",
        };

        public override string DisplayName => Names[Mathf.Clamp(act, 0, 4)];
        public override string Epithet => Promoted ? PromotedEpithets[act] : WardenTitles[Mathf.Clamp(act, 0, 4)];
        public override string LastWords => Words[Mathf.Clamp(act, 0, 4)];
        public override Progression.Deeds.Deed Deed => act == 2 ? Progression.Deeds.Deed.AldousVane : act == 3 ? Progression.Deeds.Deed.Choirmaster : Progression.Deeds.Deed.Warden;
        public bool Promoted => act >= 2;
        public int SecondMoves { get; private set; }

        private bool fury;
        private bool forceSecond;
        private float nextSpecial;
        private float FuryPace => fury ? 0.6f : 1f;
        private bool Second => forceSecond || (health != null && health.Fraction < 0.5f);
        private const float StunCap = 0.8f;

        public override string Hint => act switch { 0 => MarrowHint, 1 => DrownedHint, 2 => AldousHint, 3 => ChoirHint, _ => GorrHint };
        protected override float VisualScale => act switch { 0 => MarrowScale, 1 => DrownedScale, 2 => AldousScale, 3 => ChoirScale, _ => GorrScale };
        protected override float[] PhaseGates => act switch { 0 => MarrowGates, 1 => DrownedGates, 2 => AldousGates, 3 => ChoirGates, _ => GorrGates };
        protected override float ShockwaveCooldown => act switch { 0 => MarrowShockwaveCooldown, 1 => DrownedShockwaveCooldown, 2 => AldousShockwaveCooldown, 3 => ChoirShockwaveCooldown, _ => GorrShockwaveCooldown };
        protected override Color ShockwaveColor => act switch { 0 => MarrowShockwaveColor, 1 => DrownedShockwaveColor, 2 => AldousShockwaveColor, 3 => ChoirShockwaveColor, _ => GorrShockwaveColor };
        protected override ProjectileKind? QuickKind => act switch { 0 => MarrowQuickKind, 1 => DrownedQuickKind, 2 => AldousQuickKind, 3 => ChoirQuickKind, _ => GorrQuickKind };
        protected override bool Hunts => act switch { 0 => MarrowHunts, 1 => DrownedHunts, 2 => AldousHunts, 3 => ChoirHunts, _ => GorrHunts };
        protected override bool Crushes => act switch { 0 => MarrowCrushes, 1 => DrownedCrushes, 2 => AldousCrushes, 3 => ChoirCrushes, _ => GorrCrushes };
        protected override bool Pulls => act switch { 0 => MarrowPulls, 1 => DrownedPulls, 2 => AldousPulls, 3 => ChoirPulls, _ => GorrPulls };
        protected override bool Dooms => act switch { 0 => MarrowDooms, 1 => DrownedDooms, 2 => AldousDooms, 3 => ChoirDooms, _ => GorrDooms };
        protected override bool LanceFans => act switch { 0 => MarrowLanceFans, 1 => DrownedLanceFans, 2 => AldousLanceFans, 3 => ChoirLanceFans, _ => GorrLanceFans };
        protected override bool AutoDash => act switch { 0 => MarrowAutoDash, 1 => DrownedAutoDash, 2 => AldousAutoDash, 3 => ChoirAutoDash, _ => GorrAutoDash };
        protected override float FuryAfter => act switch { 0 => MarrowFuryAfter, 1 => DrownedFuryAfter, 2 => AldousFuryAfter, 3 => ChoirFuryAfter, _ => GorrFuryAfter };
        protected override float HugLimit => act switch { 0 => MarrowHugLimit, 1 => DrownedHugLimit, 2 => AldousHugLimit, 3 => ChoirHugLimit, _ => GorrHugLimit };
        protected override bool WeakPointStartsOpen => act switch { 0 => MarrowWeakPointStartsOpen, 1 => DrownedWeakPointStartsOpen, 2 => AldousWeakPointStartsOpen, 3 => ChoirWeakPointStartsOpen, _ => GorrWeakPointStartsOpen };
        protected override DashStyle Dash => act switch { 0 => MarrowDash, 1 => DrownedDash, 2 => AldousDash, 3 => ChoirDash, _ => GorrDash };

        protected override bool ChooseSpecialAttack(float distanceToTarget) => act switch
        {
            0 => MarrowSpecial(distanceToTarget),
            1 => DrownedSpecial(distanceToTarget),
            2 => AldousSpecial(distanceToTarget),
            3 => ChoirSpecial(distanceToTarget),
            _ => GorrSpecial(distanceToTarget),
        };

        public bool ServerDebugSecond()
        {
            forceSecond = true;
            return act switch { 0 => MarrowDebugSecond(), 1 => DrownedDebugSecond(), 2 => AldousDebugSecond(), 3 => ChoirDebugSecond(), _ => GorrDebugSecond() };
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            switch (act)
            {
                case 0: MarrowSpawn(); break;
                case 1: DrownedSpawn(); break;
                case 2: AldousSpawn(); break;
                case 3: ChoirSpawn(); break;
                default: GorrSpawn(); break;
            }
        }

        protected override void DressRig(HumanoidRig rig)
        {
            if (rig.Torso == null || rig.Head == null) return;
            switch (act)
            {
                case 0: MarrowDress(rig); break;
                case 1: DrownedDress(rig); break;
                case 2: AldousDress(rig); break;
                case 3: ChoirDress(rig); break;
                default: GorrDress(rig); break;
            }
        }

        protected override void ApplyForm(HumanoidRig rig, byte form)
        {
            switch (act)
            {
                case 0: MarrowApplyForm(rig, form); break;
                case 1: DrownedApplyForm(rig, form); break;
                case 2: AldousApplyForm(rig, form); break;
                case 3: ChoirApplyForm(rig, form); break;
                default: GorrApplyForm(rig, form); break;
            }
        }

        protected override void BuildKit(byte form)
        {
            switch (act)
            {
                case 0: MarrowBuildKit(form); break;
                case 1: DrownedBuildKit(form); break;
                case 2: AldousBuildKit(form); break;
                case 3: ChoirBuildKit(form); break;
                default: GorrBuildKit(form); break;
            }
        }

        protected override void OnPhaseGate(int index)
        {
            switch (act)
            {
                case 0: MarrowPhaseGate(index); break;
                case 1: DrownedPhaseGate(index); break;
                case 2: AldousPhaseGate(index); break;
                case 3: ChoirPhaseGate(index); break;
                default: GorrPhaseGate(index); break;
            }
        }

        protected override void BeginAttack()
        {
            switch (act)
            {
                case 0: MarrowBeginAttack(); break;
                case 1: DrownedBeginAttack(); break;
                case 2: AldousBeginAttack(); break;
                case 3: ChoirBeginAttack(); break;
                default: GorrBeginAttack(); break;
            }
        }

        protected override void Update()
        {
            if (HeldByStun()) return;
            if (IsServer && !IsDead && act switch { 0 => MarrowUpdate(), 1 => DrownedUpdate(), 2 => AldousUpdate(), 3 => ChoirUpdate(), _ => GorrUpdate() }) return;
            base.Update();
        }

        public override void ServerStun(float seconds)
        {
            switch (act)
            {
                case 0: MarrowStun(seconds); break;
                case 1: DrownedStun(seconds); break;
                case 2: AldousStun(seconds); break;
                case 3: ChoirStun(seconds); break;
                default: GorrStun(seconds); break;
            }
        }

        protected override void OnBroken()
        {
            switch (act)
            {
                case 0: MarrowBroken(); break;
                case 1: DrownedBroken(); break;
                case 2: AldousBroken(); break;
                case 3: ChoirBroken(); break;
                default: GorrBroken(); break;
            }
        }

        private static Renderer Tinted(GameObject g, Color c)
        {
            var r = g.GetComponent<Renderer>();
            ArtLibrary.Tint(r, c);
            return r;
        }

        private void WardenSwing()
        {
            windup = fury ? 0.6f : health.Fraction < 0.5f ? 0.75f : 0.9f;
            attackArc = 150f;
            base.BeginAttack();
        }

        private void EnterFury()
        {
            fury = true;
            ServerEnrage(9999f);
            nextSpecial = Time.time + 1.5f;
        }

        private void FuryTransition(string taunt) => Transition("Fury", taunt, 1.5f, () => { Summon(1 + scaledPlayers, 4f, 0.8f); EnterFury(); });

        private void KnockFromBody(Health victim)
        {
            var away = victim.transform.position - transform.position;
            away.y = 0f;
            KnockPlayer(victim, away.normalized * 11f + Vector3.up * 5f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void HintFeedRpc(string words) => UI.GameHud.Feed(words, new Color(1f, 0.82f, 0.5f));

        [Rpc(SendTo.ClientsAndHost)]
        private void TintedKeyedCircleRpc(Vector3 at, float radius, float seconds, Color tint) { Telegraph.Show(at, radius, seconds, this, tint); Gather(seconds, 1f); }

        public const float VolleyTell = 0.95f, VolleySpread = 9f, VolleyLaneWidth = 1.1f;
        private float volleyAt = -1f, volleySpeed, volleyRange;
        private ProjectileKind volleyKind;
        private bool volleyCurse;
        private Vector3 volleyOrigin;
        private readonly List<Vector3> volleyLanes = new List<Vector3>();

        private bool HoldForVolley()
        {
            if (volleyAt <= 0f) return false;
            agent.isStopped = true;
            if (Time.time >= volleyAt) ReleaseVolley();
            return true;
        }

        private void BeginVolley(ProjectileKind kind, int count, float speed, float range, bool curse)
        {
            if (target == null) return;
            float tell = Tell(VolleyTell);
            volleyKind = kind; volleySpeed = speed; volleyRange = range; volleyCurse = curse;
            var flat = target.transform.position - transform.position;
            flat.y = 0f;
            if (flat.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(flat);
            volleyOrigin = transform.position + Vector3.up * 2.4f + transform.forward * 0.8f;
            var at = AimDir(volleyOrigin, speed);
            volleyLanes.Clear();
            var ground = new Vector3(volleyOrigin.x, transform.position.y + 0.05f, volleyOrigin.z);
            for (int i = 0; i < count; i++)
            {
                var dir = Quaternion.AngleAxis((i - (count - 1) / 2f) * VolleySpread, Vector3.up) * at;
                volleyLanes.Add(dir);
                var lane = new Vector3(dir.x, 0f, dir.z).normalized;
                FreeLineTelegraphRpc(ground, lane, Mathf.Min(range * 1.6f, LanceReach(ground, lane)), VolleyLaneWidth, tell);
            }
            volleyAt = Time.time + tell;
            busyUntil = volleyAt + 0.9f;
            PlayActionRpc(RigAction.Hurl, tell + 0.3f);
            GatherRpc(tell, 0.7f);
        }

        private void ReleaseVolley()
        {
            volleyAt = -1f;
            Volley(volleyKind, volleySpeed, volleyRange);
            if (volleyCurse && target != null && target.TryGetComponent<PlayerDebuffs>(out var deb)) deb.ServerCurse(8f, NetworkObjectId);
        }

        private void Volley(ProjectileKind kind, float speed, float range)
        {
            var origin = volleyOrigin;
            PlayActionRpc(RigAction.Hurl, 0.6f);
            busyUntil = Time.time + 0.9f;
            foreach (var dir in volleyLanes)
            {
                if (kind == ProjectileKind.Spit)
                    Arrows.ServerFire(origin, dir, damage * 0.5f, Team.Players, NetworkObjectId, speed, hit =>
                    {
                        hit.ServerDamage(damage * 0.5f, transform.position, NetworkObjectId);
                        if (hit.TryGetComponent<PlayerDebuffs>(out var d)) d.ServerPoison(4f, 3f + 1.5f * scaledDepth);
                    }, false, range * 1.6f);
                else
                    Arrows.ServerFire(origin, dir, damage * 0.6f, Team.Players, NetworkObjectId, speed, null, false, range * 1.6f);
                VolleyFxRpc(origin, dir, (byte)kind, speed, range * 1.6f);
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void VolleyFxRpc(Vector3 origin, Vector3 dir, byte kind, float speed, float range) =>
            Arrows.SpawnVisual(origin, dir, (ProjectileKind)kind, speed, range);
    }
}
