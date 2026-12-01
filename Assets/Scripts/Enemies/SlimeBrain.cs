using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Enemies
{
    public class SlimeBrain : EnemyBrain
    {
        public const int Stages = 3, SplitCount = 2;
        public const float PoisonSeconds = 2.5f, PoisonShare = 0.12f, SplashReach = 0.7f, SplashRadius = 1.5f, SplitHop = 4.5f;
        public static readonly Color Ooze = new Color(0.42f, 0.82f, 0.3f);

        private static readonly float[] StageScale = { 1f, 0.68f, 0.46f };
        private static readonly float[] StageHealth = { 1f, 0.45f, 0.2f };
        private static readonly float[] StageDamage = { 1f, 0.7f, 0.45f };
        private static readonly float[] StageSpeed = { 1f, 1.2f, 1.45f };

        public readonly NetworkVariable<byte> Stage = new NetworkVariable<byte>();

        private int shownStage;
        private Transform body;
        private float wobble;

        public float StageSize => StageScale[Mathf.Clamp(Stage.Value, 0, Stages - 1)];
        public bool CanSplit => Stage.Value < Stages - 1;
        public int ScaledPlayers => scaledPlayersBase;

        protected override bool UsesMoveSet => false;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            body = Rig != null ? Rig.Torso : null;
            wobble = Random.Range(0f, 10f);
            Stage.OnValueChanged += (_, now) => ShowStage(now);
            ShowStage(Stage.Value);
        }

        public void ServerSetStage(byte stage)
        {
            if (!IsServer || stage == Stage.Value) return;
            int s = Mathf.Clamp(stage, 0, Stages - 1);
            maxHealth *= StageHealth[s];
            damage *= StageDamage[s];
            moveSpeed *= StageSpeed[s];
            attackRange *= Mathf.Lerp(1f, StageScale[s], 0.6f);
            if (agent != null)
            {
                agent.speed = moveSpeed;
                agent.stoppingDistance = attackRange * 0.75f;
            }
            Stage.Value = (byte)s;
            ShowStage(s);
        }

        private void ShowStage(int stage)
        {
            if (stage == shownStage || Rig == null) return;
            float k = StageScale[Mathf.Clamp(stage, 0, Stages - 1)] / StageScale[shownStage];
            shownStage = stage;
            Rig.transform.localScale *= k;
            var capsule = GetComponent<CapsuleCollider>();
            if (capsule != null)
            {
                capsule.radius *= k;
                capsule.height *= k;
                capsule.center *= k;
            }
            health.CenterHeight *= k;
            health.InvalidateBody();
            if (agent != null)
            {
                agent.radius *= k;
                agent.height *= k;
            }
        }

        protected override void Strike()
        {
            PlayActionRpc(RigAction.Swing, 0.3f);
            float k = StageSize;
            var at = transform.position + strikeDir * (SplashReach * k + 0.4f);
            foreach (var victim in CombatQuery.Circle(at, SplashRadius * Mathf.Lerp(0.6f, 1f, k), Team.Players))
            {
                victim.ServerDamage(damage, transform.position, NetworkObjectId);
                if (Stage.Value == 0 && victim.TryGetComponent<PlayerDebuffs>(out var debuffs)) debuffs.ServerPoison(PoisonSeconds, damage * PoisonShare);
            }
            SplashRpc(at, k);
        }

        protected override void OnDied(Health h)
        {
            if (IsDead) return;
            if (IsServer && CanSplit) World.DungeonDirector.Instance?.ServerSplitSlime(this);
            BurstRpc(transform.position, StageSize);
            base.OnDied(h);
        }

        private void LateUpdate()
        {
            if (body == null || IsDead) return;
            float moving = agent != null && agent.enabled ? Mathf.Clamp01(agent.velocity.magnitude / 2f) : 0f;
            if (!IsServer) moving = 0.6f;
            wobble += Time.deltaTime * (5f + 5f * moving);
            float squash = Recovering ? 0f : Mathf.Sin(wobble) * (0.05f + 0.09f * moving);
            body.localScale = new Vector3(1f - squash * 0.6f, 1f + squash, 1f - squash * 0.6f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SplashRpc(Vector3 at, float k)
        {
            Sfx.Play(Sound.Slime, at, 0.8f, Mathf.Lerp(1.4f, 0.9f, k));
            Splatter(at, k, 6);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void BurstRpc(Vector3 at, float k)
        {
            Sfx.Play(Sound.Slime, at + Vector3.up * 0.5f, 1f, Mathf.Lerp(1.3f, 0.75f, k));
            Splatter(at + Vector3.up * 0.5f * k, k, 12);
        }

        private static void Splatter(Vector3 at, float k, int drops)
        {
            var cam = ViewCamera.Current;
            if (cam == null || (cam.transform.position - at).sqrMagnitude > 30f * 30f) return;
            var mesh = MeshKit.Ball(0.5f, 6, 4);
            for (int i = 0; i < drops; i++)
                Vfx.Spawn(mesh, Mat.Glow, at, Random.insideUnitSphere * 2.2f * k + Vector3.up * (2f + 1.5f * k), 0.6f, 0.14f * k + 0.05f, 0.04f, Ooze * 0.55f, 9f, 0.4f);
            FxSprite.Decal("dirt_02", Vfx.Floor(at + Vector3.up * 0.4f), 0.6f * k + 0.4f, 1.1f * k + 0.6f, 14f, new Color(0.22f, 0.42f, 0.14f, 0.7f));
        }
    }
}
