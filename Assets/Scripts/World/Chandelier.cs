using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Enemies;
using Deepbound.Player;
using Deepbound.Progression;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public class Chandelier : Interactable
    {
        public const float Radius = 2.6f, FallSeconds = 0.75f, HangHeight = 4.6f;
        public readonly NetworkVariable<Vector3> HangAt = new NetworkVariable<Vector3>();
        public readonly NetworkVariable<bool> Fallen = new NetworkVariable<bool>();

        private Transform wheel, rope, chain;
        private Light glow;
        private float fallStart = -1f;
        private bool built;
        public override float Range => 2.2f;

        public override string Prompt(PlayerProgress who) => Fallen.Value || fallStart >= 0f ? null : "Cut the chandelier's rope  -  it drops on whatever stands under it";

        protected override void ServerUse(PlayerProgress who)
        {
            if (Fallen.Value) return;
            Fallen.Value = true;
            DropRpc();
            StartCoroutine(Crash(who.NetworkObjectId));
        }

        public void ServerDebugDrop(ulong by) { if (!Fallen.Value) { Fallen.Value = true; DropRpc(); StartCoroutine(Crash(by)); } }

        private System.Collections.IEnumerator Crash(ulong by)
        {
            yield return new WaitForSeconds(FallSeconds);
            var at = HangAt.Value;
            float tier = DungeonDirector.Tier(DungeonDirector.Layout != null ? DungeonDirector.Layout.Depth : 0);
            int crushed = 0;
            foreach (var h in Health.All.ToArray())
            {
                if (h == null || !h.IsAlive) continue;
                var d = h.transform.position - at;
                if (Mathf.Abs(d.y) > 2.5f || new Vector2(d.x, d.z).magnitude > Radius + 0.3f) continue;
                if (h.Team == Team.Enemies)
                {
                    var boss = h.GetComponent<BossBrain>();
                    float dmg = boss != null ? h.Max.Value * 0.06f : Mathf.Max(h.Max.Value * 0.7f, 50f + 18f * tier);
                    h.Tag("Chandelier").ServerDamage(dmg, at + Vector3.up * 3f, by);
                    if (boss != null) boss.ServerAddStagger(0.3f);
                    else if (h.TryGetComponent<ICrowdControl>(out var cc)) cc.ServerStun(2.5f);
                    crushed++;
                }
                else if (h.Team == Team.Players)
                    h.Tag("Chandelier").ServerDamage(h.Max.Value * 0.35f + h.Defense * Health.DefenseWeight, at + Vector3.up * 3f);
            }
            OilSlick.ServerIgniteAt(at, by, Radius * 0.5f);
            LandRpc(crushed);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void DropRpc()
        {
            fallStart = Time.time;
            Telegraph.Show(HangAt.Value, Radius, FallSeconds, null, new Color(1f, 0.75f, 0.35f));
            Sfx.Play(Sound.Chain, transform.position + Vector3.up, 1f, 1.2f);
            Sfx.Play(Sound.Creak, HangAt.Value + Vector3.up * HangHeight, 1f, 0.7f);
            if (rope != null) rope.gameObject.SetActive(false);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void LandRpc(int crushed)
        {
            var at = HangAt.Value;
            Sfx.Play(Sound.Slam, at, 1f, 0.8f);
            Sfx.Play(Sound.Shatter, at, 0.9f, 0.9f);
            Vfx.Ring(at + Vector3.up * 0.05f, Radius, new Color(1f, 0.8f, 0.5f), 0.5f);
            Vfx.Smoke(at + Vector3.up * 0.3f, 6, Radius * 0.6f, 2f);
            Vfx.Embers(at + Vector3.up * 0.4f, 22, new Color(1f, 0.7f, 0.3f), 6f, 0.06f, 0.9f);
            var local = NetworkPlayer.Local;
            if (local != null && Vector3.Distance(local.transform.position, at) < 18f) local.AddShake(0.5f);
            if (crushed > 0) UI.GameHud.ShowCombo(at + Vector3.up * 1.6f, crushed > 1 ? "CRUSHED x" + crushed : "CRUSHED", new Color(1f, 0.8f, 0.45f));
            if (glow != null) glow.intensity = 0.6f;
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            HangAt.OnValueChanged += (_, __) => Build();
            Fallen.OnValueChanged += (_, on) => { if (on && fallStart < 0f) fallStart = Time.time - FallSeconds; };
            Build();
            if (Fallen.Value) fallStart = Time.time - FallSeconds;
        }

        private void Build()
        {
            if (built || HangAt.Value == Vector3.zero) return;
            built = true;

            var iron = PropKit.DarkIron;
            var hemp = new Color(0.6f, 0.5f, 0.32f);
            PropKit.Block(transform, "Cleat", new Vector3(0.1f, 0.34f, 0.03f), Mat.Steel, iron, new Vector3(0f, 1.2f, 0f), default, 0.008f);
            foreach (float y in new[] { 1.06f, 1.34f }) PropKit.RivetAt(transform, "CleatRivet", new Vector3(0f, y, 0.016f), Vector3.forward, 0.016f, iron * 1.2f);
            foreach (float s in new[] { -1f, 1f })
                PropKit.Put(transform, "CleatHorn", ItemKit.Thorn(0.028f, 0.2f), Mat.Steel, iron * 1.1f, new Vector3(0f, 1.2f, 0.05f), new Vector3(s > 0f ? 10f : 170f, 0f, 0f));
            PropKit.Put(transform, "CleatPost", ItemKit.Tube(0.03f, 0.03f, 0.07f, 8), Mat.Steel, iron, new Vector3(0f, 1.2f, 0.01f), new Vector3(90f, 0f, 0f));
            for (int k = 0; k < 3; k++)
                PropKit.Put(transform, "Coil", ItemKit.Torus(0.075f - k * 0.006f, 0.016f, 14, 4), Mat.Cloth, hemp * (0.92f + 0.05f * k), new Vector3(0f, 1.0f - k * 0.03f, 0.07f), new Vector3(90f, 0f, k * 30f));
            MeshKit.MergeParts(transform);

            var top = HangAt.Value + Vector3.up * HangHeight;
            wheel = new GameObject("ChandelierWheel").transform;
            wheel.SetParent(transform, true);
            wheel.position = top;
            PropKit.Put(wheel, "Ring", ItemKit.Torus(1.02f, 0.045f, 40, 6), Mat.Steel, iron, Vector3.zero);
            PropKit.Put(wheel, "Ring", ItemKit.Torus(0.94f, 0.022f, 32, 4), Mat.Steel, iron * 1.15f, Vector3.down * 0.07f);
            PropKit.Put(wheel, "Ring", ItemKit.Torus(0.42f, 0.03f, 20, 5), Mat.Steel, iron, Vector3.down * 0.04f);
            PropKit.Put(wheel, "Hub", MeshKit.Lathe("chandHub", new[]
            {
                new Vector2(0f, 0.42f), new Vector2(0.05f, 0.42f), new Vector2(0.06f, 0.3f), new Vector2(0.14f, 0.18f), new Vector2(0.17f, 0.04f), new Vector2(0.12f, -0.06f),
                new Vector2(0.07f, -0.12f), new Vector2(0.1f, -0.2f), new Vector2(0.06f, -0.3f), new Vector2(0.03f, -0.42f), new Vector2(0.05f, -0.48f), new Vector2(0f, -0.54f),
            }, 12, false), Mat.Steel, iron * 1.1f, Vector3.zero);
            for (int i = 0; i < 8; i++)
            {
                var dir = Quaternion.Euler(0f, i * 45f + 22.5f, 0f);
                PropKit.Put(wheel, "Spoke", PropKit.Bevel(new Vector3(0.04f, 0.04f, 0.86f), 0.01f), Mat.Steel, iron, dir * new Vector3(0f, 0f, 0.58f));
                PropKit.Put(wheel, "Scroll", PropKit.Scroll(0.02f, 0.07f, 1.1f, 0.026f, 0.026f, true), Mat.Steel, iron * 1.1f, dir * new Vector3(0.013f, -0.02f, 0.5f), (dir * Quaternion.Euler(0f, -90f, 0f)).eulerAngles);
            }
            for (int i = 0; i < 8; i++)
            {
                var dir = Quaternion.Euler(0f, i * 45f, 0f);
                var at = dir * new Vector3(0f, 0.045f, 1.02f);
                PropKit.Put(wheel, "Pan", MeshKit.Lathe("chandPan", new[] { new Vector2(0f, -0.03f), new Vector2(0.03f, -0.035f), new Vector2(0.075f, 0f), new Vector2(0.085f, 0.02f), new Vector2(0.07f, 0.015f), new Vector2(0f, 0.005f) }, 12, false),
                    Mat.Steel, iron * 1.2f, at);
                var wick = PropKit.Candle(wheel, "Candle", at + Vector3.up * 0.012f, 0.16f + (i % 3) * 0.04f, 0.032f, PropKit.Wax, i);
                PropKit.Glow(wheel, "Flame", MeshKit.Lathe("candleFlame", new[] { new Vector2(0f, 0f), new Vector2(0.6f, 0.25f), new Vector2(0.55f, 0.6f), new Vector2(0.25f, 1.1f), new Vector2(0f, 1.5f) }, 8, false),
                    new Color(1f, 0.65f, 0.3f) * 1.8f, wick, Vector3.zero, Vector3.one * 0.03f);
            }
            for (int i = 0; i < 4; i++)
            {
                var foot = Quaternion.Euler(0f, i * 90f + 22.5f, 0f) * new Vector3(0f, 0.04f, 0.98f);
                PropKit.Links(wheel, "Hanger", foot, Vector3.up * 1.15f, 0.085f, iron);
            }
            PropKit.Put(wheel, "Crown", ItemKit.Torus(0.08f, 0.02f, 16, 6), Mat.Steel, iron * 1.2f, Vector3.up * 1.2f, new Vector3(90f, 0f, 0f));
            chain = MeshKit.Pivot(wheel, "Chain", Vector3.zero);
            PropKit.Links(chain, "Link", Vector3.up * 1.28f, Vector3.up * 6f, 0.11f, iron);
            MeshKit.MergeParts(wheel);
            glow = new GameObject("ChandelierLight").AddComponent<Light>();
            glow.transform.SetParent(wheel, false);
            glow.transform.localPosition = Vector3.down * 0.3f;
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.7f, 0.4f);
            glow.range = 9f;
            glow.intensity = 2f;
            glow.shadows = LightShadows.None;

            var from = top + Vector3.up * 0.1f;
            var to = transform.position + Vector3.up * 1.2f;
            rope = MeshKit.Pivot(transform, "Rope", Vector3.zero);
            PropKit.Put(rope, "Strand", ItemKit.Tube(0.019f, 0.019f, 1f, 6), Mat.Cloth, hemp, new Vector3(0f, 0f, -0.5f), new Vector3(90f, 0f, 0f));
            rope.position = (from + to) / 2f;
            rope.rotation = Quaternion.LookRotation(to - from);
            rope.localScale = new Vector3(1f, 1f, Vector3.Distance(from, to));
            if (Fallen.Value) rope.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (wheel == null || fallStart < 0f) return;
            float t = Mathf.Clamp01((Time.time - fallStart) / FallSeconds);
            var top = HangAt.Value + Vector3.up * HangHeight;
            var floor = HangAt.Value + Vector3.up * 0.1f;
            wheel.position = Vector3.Lerp(top, floor, t * t);
            wheel.rotation = Quaternion.Euler(t >= 1f ? 9f : 0f, t * 25f, t >= 1f ? -6f : 0f);
            if (chain != null && t >= 1f) chain.gameObject.SetActive(false);
        }
    }
}
