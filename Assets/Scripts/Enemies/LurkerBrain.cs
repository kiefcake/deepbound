using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Enemies
{
    public class LurkerBrain : EnemyBrain
    {
        public const float TriggerRadius = 3.2f, DropWarning = 0.9f, DropSeconds = 0.32f, DropRadius = 2f, DropDaze = 1.2f, DropShare = 1.6f, CeilingGap = 0.25f, MaxClimb = 14f, MinClimb = 3f;

        private static readonly Color LurkerSkin = new Color(0.5f, 0.54f, 0.6f), LurkerEyes = new Color(0.95f, 0.85f, 0.25f);

        public readonly NetworkVariable<bool> Hanging = new NetworkVariable<bool>();

        private float dropAt = -1f, fellAt = -1f, ceilingY, floorY, hangHealth;
        private bool dropping;
        private CapsuleCollider body;
        private Vector3 standCenter;

        public override bool Disguised => Hanging.Value;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            body = GetComponent<CapsuleCollider>();
            if (body != null) standCenter = body.center;
            Hanging.OnValueChanged += (_, now) => ShowHanging(now);
            if (IsServer) ServerHang();
            ShowHanging(Hanging.Value);
        }

        protected override void DressRig(HumanoidRig rig)
        {
            rig.GlowColor = LurkerEyes;
            foreach (var r in rig.GetComponentsInChildren<Renderer>())
                if (r.sharedMaterial != null && !ArtLibrary.Is(r.sharedMaterial, Mat.Glow)) ArtLibrary.Tint(r, LurkerSkin);
            rig.RefreshGlow();
        }

        private void ServerHang()
        {
            floorY = transform.position.y;
            if (!Physics.Raycast(transform.position + Vector3.up * 0.5f, Vector3.up, out var hit, MaxClimb, ~0, QueryTriggerInteraction.Ignore))
            {
                Debug.Log("[Lurker] no ceiling above " + transform.position);
                return;
            }
            // Vault ribs and roof beams are dressing; a low lintel or shelf is no ceiling.
            if (hit.point.y - floorY < MinClimb || !(hit.collider.name.StartsWith("Structure") || hit.collider.name.StartsWith("Dressing")))
            {
                Debug.Log("[Lurker] cannot hang at " + transform.position + " under " + hit.collider.name + " of " + hit.collider.transform.root.name + ", " + (hit.point.y - floorY).ToString("F1") + " m up");
                return;
            }
            ceilingY = hit.point.y - CeilingGap;
            agent.enabled = false;
            transform.position = new Vector3(transform.position.x, ceilingY, transform.position.z);
            hangHealth = health.Current.Value;
            Hanging.Value = true;
        }

        private void ShowHanging(bool hanging)
        {
            if (Rig != null) Rig.transform.localRotation = hanging ? Quaternion.Euler(0f, 0f, 180f) : Quaternion.identity;
            if (body != null) body.center = hanging ? new Vector3(standCenter.x, -standCenter.y, standCenter.z) : standCenter;
            health.InvalidateBody();
        }

        protected override void Update()
        {
            if (!IsServer || IsDead || (!Hanging.Value && !dropping))
            {
                if (!Hanging.Value && !dropping) base.Update();
                return;
            }
            if (dropping)
            {
                float t = Mathf.Clamp01((Time.time - fellAt) / DropSeconds);
                var p = transform.position;
                p.y = Mathf.Lerp(ceilingY, floorY, t * t);
                transform.position = p;
                if (t >= 1f) Land();
                return;
            }
            if (dropAt > 0f)
            {
                if (Time.time >= dropAt) Fall();
                return;
            }
            if (health.Current.Value < hangHealth - 0.5f) { BeginDrop(0.15f); return; }
            foreach (var p in PlayerLife.All)
            {
                if (p == null || p.Downed.Value) continue;
                var d = p.transform.position - transform.position;
                if (d.y > 0f || d.y < -MaxClimb) continue;
                if (new Vector2(d.x, d.z).magnitude < TriggerRadius) { BeginDrop(DropWarning * Difficulty.Tell(Depth)); return; }
            }
        }

        private void BeginDrop(float warning)
        {
            dropAt = Time.time + warning;
            WarnRpc(new Vector3(transform.position.x, floorY, transform.position.z), warning);
        }

        private void Fall()
        {
            dropAt = -1f;
            dropping = true;
            fellAt = Time.time;
            Hanging.Value = false;
            PlayActionRpc(RigAction.Slam, DropSeconds + 0.3f);
        }

        private void Land()
        {
            dropping = false;
            var at = new Vector3(transform.position.x, floorY, transform.position.z);
            transform.position = at;
            foreach (var victim in CombatQuery.Circle(at, DropRadius, Team.Players))
            {
                victim.ServerDamage(damage * DropShare, at, NetworkObjectId);
                if (victim.TryGetComponent<PlayerDebuffs>(out var debuffs)) DisableGap.Daze(debuffs, DropDaze);
            }
            agent.enabled = true;
            agent.Warp(at);
            ServerAggroNearest();
            LandRpc(at);
        }

        public override void ServerStun(float seconds)
        {
            if (Hanging.Value || dropping)
            {
                if (Hanging.Value && dropAt < 0f) BeginDrop(0.1f);
                return;
            }
            base.ServerStun(seconds);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void WarnRpc(Vector3 at, float seconds)
        {
            Telegraph.Show(at, DropRadius, seconds, this);
            Sfx.Play(Sound.Growl, transform.position, 0.8f, 1.3f);
            Vfx.Smoke(transform.position, 3, 0.5f, 1.2f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void LandRpc(Vector3 at)
        {
            Sfx.Play(Sound.Slam, at, 0.9f, 1.25f);
            Vfx.Ring(at + Vector3.up * 0.05f, DropRadius, new Color(0.6f, 0.5f, 0.4f), 0.5f);
            Vfx.Smoke(at + Vector3.up * 0.2f, 5, 1.2f, 1.4f);
            var local = NetworkPlayer.Local;
            if (local != null && Vector3.Distance(local.transform.position, at) < 7f) local.ViewModelBlockImpact();
        }
    }
}
