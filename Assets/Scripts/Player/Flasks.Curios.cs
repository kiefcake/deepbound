using System.Collections;
using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Enemies;
using Deepbound.Loot;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace Deepbound.Player
{
    public partial class Flasks
    {
        public readonly NetworkVariable<byte> CurioSlot = new NetworkVariable<byte>();
        public readonly NetworkVariable<byte> CurioCharges = new NetworkVariable<byte>();
        public readonly NetworkVariable<byte> Keys = new NetworkVariable<byte>();
        public readonly NetworkVariable<double> LanternUntil = new NetworkVariable<double>();

        public Curio CurioHeld => (Curio)CurioSlot.Value;
        public bool LanternLit => Now < LanternUntil.Value;
        public bool HasKey(KeyKind k) => k != KeyKind.None && (Keys.Value & Curios.Bit(k)) != 0;

        private static readonly Color RefusedColor = new Color(0.8f, 0.7f, 0.5f), Threat = new Color(1f, 0.35f, 0.3f);
        private float curioReadyAt, nextReveal;
        private Light lanternLight;
        private GameObject lanternProp;
        private readonly Dictionary<Transform, GameObject> revealed = new Dictionary<Transform, GameObject>();

        public bool ServerGiveCurio(Curio c)
        {
            if (!IsServer || c == Curio.None || CurioSlot.Value != 0) return false;
            CurioSlot.Value = (byte)c;
            CurioCharges.Value = (byte)Curios.Charges(c);
            CurioAddedRpc((byte)c);
            return true;
        }

        [Rpc(SendTo.Owner)]
        private void CurioAddedRpc(byte c)
        {
            var curio = (Curio)c;
            UI.GameHud.Pickup("curio", Curios.Charges(curio), " " + Curios.Name(curio) + "  (" + UI.Binds.Live(UI.Bind.Curio) + ")", Curios.Color(curio), Curios.Describe(curio));
            Sfx.Play2D(Sound.Relic, 0.6f);
        }

        public bool ServerGiveKey(KeyKind k)
        {
            if (!IsServer || k == KeyKind.None || HasKey(k)) return false;
            Keys.Value |= Curios.Bit(k);
            return true;
        }

        public bool ServerTakeKey(KeyKind k)
        {
            if (!IsServer || !HasKey(k)) return false;
            Keys.Value &= (byte)~Curios.Bit(k);
            return true;
        }

        public void ServerClearKeys() => Keys.Value = 0;

        private void ServerResetCurios()
        {
            CurioSlot.Value = 0;
            CurioCharges.Value = 0;
            Keys.Value = 0;
            LanternUntil.Value = 0;
        }

        private bool TickCurioInput()
        {
            if (!UI.Binds.Down(UI.Bind.Curio) || Time.time < curioReadyAt) return false;
            curioReadyAt = Time.time + 0.6f;
            if (CurioSlot.Value == 0) UI.GameHud.Feed("No curio in hand (" + UI.Binds.Live(UI.Bind.Curio) + "): curios lie in locked coffers", RefusedColor);
            else if (World.DungeonDirector.InLobby) UI.GameHud.Feed("Save it for the dungeon", RefusedColor);
            else UseCurioRpc(CurioAim());
            return true;
        }

        private Vector3 CurioAim()
        {
            var origin = player.AimOrigin;
            var dir = player.AimForward;
            if (Physics.Raycast(origin, dir, out var hit, Curios.ThrowRange, ~0, QueryTriggerInteraction.Ignore)) return hit.point;
            return Physics.Raycast(origin + dir * Curios.ThrowRange, Vector3.down, out var down, 30f, ~0, QueryTriggerInteraction.Ignore) ? down.point : origin + dir * Curios.ThrowRange;
        }

        [Rpc(SendTo.Server)]
        private void UseCurioRpc(Vector3 aim) => ServerUseCurio(aim);

        public bool ServerUseCurio(Vector3 aim)
        {
            var c = CurioHeld;
            if (!IsServer || c == Curio.None || CurioCharges.Value == 0 || life.Downed.Value || InStasis) return false;
            switch (c)
            {
                case Curio.GraveLantern:
                    bool wasLit = LanternLit;
                    LanternUntil.Value = Now + Curios.LanternSeconds;
                    if (!wasLit) StartCoroutine(ServerLantern());
                    break;
                case Curio.SaintsFinger:
                    var fallen = NearestFallen();
                    if (fallen == null) { CurioRefusedRpc(0); return false; }
                    fallen.ServerRevive(Curios.FingerHealth);
                    FingerFxRpc(fallen.NetworkObjectId);
                    break;
                case Curio.TallymansCoin:
                    var dd = World.DungeonDirector.Instance;
                    if (dd == null || !dd.ServerPayTallyman(Curios.CoinSeconds)) { CurioRefusedRpc(1); return false; }
                    break;
                default:
                    var from = transform.position + Vector3.up * 1.5f;
                    if (Vector3.Distance(aim, from) > Curios.ThrowRange + 2f) aim = from + (aim - from).normalized * Curios.ThrowRange;
                    if (Physics.Raycast(aim + Vector3.up * 0.5f, Vector3.down, out var ground, 6f, ~0, QueryTriggerInteraction.Ignore)) aim = ground.point;
                    CurioThrowFxRpc((byte)c, from, aim);
                    StartCoroutine(c == Curio.DrownedBell ? ServerBell(aim) : ServerWasps(aim));
                    break;
            }
            Progression.RunLog.Note("curio", Curios.Name(c), this);
            CurioCharges.Value--;
            if (CurioCharges.Value == 0) CurioSlot.Value = 0;
            CurioUsedRpc((byte)c);
            return true;
        }

        private PlayerLife NearestFallen()
        {
            PlayerLife best = null;
            float bestDistance = Curios.FingerRange;
            foreach (var p in PlayerLife.All)
            {
                if (p == null || p == life || !p.Downed.Value) continue;
                float d = Vector3.Distance(p.transform.position, transform.position);
                if (d <= bestDistance) { bestDistance = d; best = p; }
            }
            return best;
        }

        private IEnumerator ServerLantern()
        {
            while (LanternLit && !life.Downed.Value)
            {
                foreach (var t in World.SpikeTrap.All)
                    if (t != null && t.Hidden.Value && Vector3.Distance(t.transform.position, transform.position) <= Curios.LanternRadius) t.Hidden.Value = false;
                yield return new WaitForSeconds(0.5f);
            }
        }

        private IEnumerator ServerBell(Vector3 at)
        {
            yield return new WaitForSeconds(Curios.Flight);
            float until = Time.time + Curios.BellSeconds;
            while (Time.time < until)
            {
                foreach (var e in EnemyBrain.All)
                    if (e != null && !e.IsDead && Vector3.Distance(e.transform.position, at) <= Curios.BellRadius) e.ServerLure(at, until - Time.time + 0.3f);
                yield return new WaitForSeconds(1f);
            }
        }

        private IEnumerator ServerWasps(Vector3 at)
        {
            yield return new WaitForSeconds(Curios.Flight);
            var stung = new List<(EnemyBrain brain, Health health)>();
            foreach (var e in EnemyBrain.All)
                if (e != null && !e.IsDead && !(e is BossBrain) && Vector3.Distance(e.transform.position, at) <= Curios.WaspRadius && e.TryGetComponent<Health>(out var h))
                    stung.Add((e, h));
            var ids = new ulong[stung.Count];
            for (int i = 0; i < stung.Count; i++) ids[i] = stung[i].brain.NetworkObjectId;
            WaspFxRpc(at, ids);
            foreach (var s in stung) s.brain.ServerDropKey();
            float att = progress.AttackMultiplier, until = Time.time + Curios.WaspSeconds;
            while (Time.time < until)
            {
                foreach (var s in stung)
                {
                    if (s.brain == null || s.brain.IsDead) continue;
                    Flee(s.brain, at);
                    s.health.Tag("Grave wasps").ServerDamage(Curios.WaspSting * 0.5f * att, s.brain.transform.position + Vector3.up, NetworkObjectId);
                }
                yield return new WaitForSeconds(0.5f);
            }
        }

        private static void Flee(EnemyBrain e, Vector3 from)
        {
            var away = e.transform.position - from;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
            var to = e.transform.position + away.normalized * Curios.WaspFlee;
            if (NavMesh.SamplePosition(to, out var hit, 4f, NavMesh.AllAreas)) to = hit.position;
            e.ServerLure(to, 0.8f);
        }

        [Rpc(SendTo.Owner)]
        private void CurioRefusedRpc(byte reason) =>
            UI.GameHud.Feed(reason == 0 ? "No fallen ally within " + Curios.FingerRange.ToString("F0") + " m" : "The Tallyman keeps no count here", RefusedColor);

        [Rpc(SendTo.ClientsAndHost)]
        private void CurioUsedRpc(byte c)
        {
            var curio = (Curio)c;
            var color = Curios.Color(curio);
            var chest = transform.position + Vector3.up * 1.4f;
            UI.GameHud.Feed(name + " uses the " + Curios.Name(curio), color);
            switch (curio)
            {
                case Curio.GraveLantern:
                    Sfx.Play(Sound.Fire, chest, 0.6f, 0.6f);
                    Sfx.Play(Sound.Whisper, chest, 0.4f, 1.4f);
                    player.Act(RigAction.Cast, 0.5f);
                    break;
                case Curio.TallymansCoin:
                    StartCoroutine(CoinFlipFx(chest + Vector3.up * 0.3f, color));
                    player.Act(RigAction.Cast, 0.6f);
                    break;
                case Curio.SaintsFinger:
                    player.Act(RigAction.Cast, 0.7f);
                    break;
            }
        }

        private IEnumerator CoinFlipFx(Vector3 at, Color color)
        {
            var coin = new GameObject("TallyCoin").transform;
            coin.position = at;
            CharacterArt.BuildCurio(coin, Curio.TallymansCoin, 1.4f);
            Sfx.Play(Sound.Coins, at, 0.9f, 0.7f);
            const float rise = 0.9f;
            for (float t = 0f; t < rise; t += Time.deltaTime)
            {
                float k = t / rise;
                coin.position = at + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.9f;
                coin.rotation = Quaternion.Euler(k * 1440f, 0f, 0f);
                yield return null;
            }
            Sfx.Play(Sound.Toll, at, 0.5f, 0.55f);
            Vfx.Embers(at, 20, color, 2.5f, 0.05f, 1.2f);
            Vfx.Flash(at, color, 2f, 4f, 0.3f);
            Destroy(coin.gameObject);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void FingerFxRpc(ulong targetId)
        {
            if (NetworkManager == null || !NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(targetId, out var target)) return;
            var gold = Curios.Color(Curio.SaintsFinger);
            var from = transform.position + Vector3.up * 1.6f;
            var to = target.transform.position + Vector3.up * 0.8f;
            AbilityFx.Streak(from, to, gold, 0.8f, 0.7f);
            Vfx.Flash(to, gold, 4f, 6f, 0.5f);
            Vfx.Embers(to, 30, gold, 3f, 0.06f, 1.4f);
            Vfx.Ring(target.transform.position, 1.6f, gold, 0.7f);
            Sfx.Play(Sound.Revive, to, 1f, 1.15f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void CurioThrowFxRpc(byte c, Vector3 from, Vector3 to)
        {
            player.Act(RigAction.Lob, 0.4f);
            Sfx.Play(Sound.Swing, from, 0.6f, 1.2f);
            StartCoroutine(CurioFlightFx((Curio)c, from, to));
        }

        private IEnumerator CurioFlightFx(Curio c, Vector3 from, Vector3 to)
        {
            var item = new GameObject(Curios.Short(c)).transform;
            CharacterArt.BuildCurio(item, c, 1.3f);
            float arc = 1.2f + Vector3.Distance(from, to) * 0.12f;
            for (float t = 0f; t < Curios.Flight; t += Time.deltaTime)
            {
                float k = t / Curios.Flight;
                item.position = Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * arc;
                item.rotation = Quaternion.Euler(k * 540f, k * 200f, 0f);
                yield return null;
            }
            if (c == Curio.GraveWasps)
            {
                Destroy(item.gameObject);
                yield break;
            }
            item.position = to + Vector3.up * 0.12f;
            var color = Curios.Color(c);
            for (float t = 0f, nextToll = 0f; t < Curios.BellSeconds; t += Time.deltaTime)
            {
                item.rotation = Quaternion.Euler(Mathf.Sin(t * 9f) * 28f * (1f - t / Curios.BellSeconds * 0.6f), 0f, 0f);
                if (t >= nextToll)
                {
                    nextToll += 1f;
                    Sfx.Play(Sound.Toll, to, 0.85f, 0.7f);
                    Vfx.Ring(to, Curios.BellRadius * 0.35f, color, 0.9f);
                    Vfx.Ring(to, Curios.BellRadius, new Color(color.r, color.g, color.b, 0.5f), 1.2f);
                }
                yield return null;
            }
            Vfx.Embers(to, 10, color, 1.5f, 0.05f, 0.8f);
            Destroy(item.gameObject);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void WaspFxRpc(Vector3 at, ulong[] stung)
        {
            var amber = Curios.Color(Curio.GraveWasps);
            Sfx.Play(Sound.Shatter, at, 0.8f, 1.3f);
            Sfx.Play(Sound.Whisper, at, 0.7f, 2.4f);
            Vfx.HitImpact(at + Vector3.up * 0.2f, Vector3.up, 0.8f, amber, Mat.Earthen);
            Vfx.Embers(at + Vector3.up * 0.4f, 40, amber, 4f, 0.04f, 1f);
            foreach (var id in stung)
                if (NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(id, out var obj)) StartCoroutine(SwarmFx(obj.transform, amber));
        }

        private IEnumerator SwarmFx(Transform foe, Color amber)
        {
            float until = Time.time + Curios.WaspSeconds, nextBuzz = 0f;
            while (Time.time < until && foe != null)
            {
                Vfx.Embers(foe.position + Vector3.up * 1.4f, 4, amber, 2.5f, 0.035f, 0.35f);
                if (Time.time >= nextBuzz)
                {
                    nextBuzz = Time.time + 1.2f;
                    Sfx.Play(Sound.Whisper, foe.position + Vector3.up, 0.35f, 2.6f);
                }
                yield return new WaitForSeconds(0.12f);
            }
        }

        private void LateUpdate()
        {
            bool lit = LanternLit && life != null && !life.Downed.Value;
            if (lit != (lanternLight != null))
            {
                if (lit) LightLantern();
                else DouseLantern();
            }
            if (!lit || Time.time < nextReveal) return;
            nextReveal = Time.time + 0.5f;
            RevealAround();
        }

        public override void OnDestroy()
        {
            DouseLantern();
            base.OnDestroy();
        }

        private void LightLantern()
        {
            var glow = Curios.Color(Curio.GraveLantern);
            var holder = new GameObject("GraveLantern").transform;
            holder.SetParent(transform, false);
            holder.localPosition = new Vector3(0.32f, 1.25f, 0.3f);
            lanternLight = holder.gameObject.AddComponent<Light>();
            lanternLight.type = LightType.Point;
            lanternLight.color = glow;
            lanternLight.range = Curios.LanternRadius * 0.8f;
            lanternLight.intensity = 2.2f;
            lanternLight.shadows = LightShadows.None;
            if (!IsOwner) CharacterArt.BuildCurio(holder, Curio.GraveLantern, 1.6f);
            lanternProp = holder.gameObject;
        }

        private void DouseLantern()
        {
            if (lanternProp != null) Destroy(lanternProp);
            lanternLight = null;
            foreach (var mark in revealed.Values) if (mark != null) Destroy(mark);
            revealed.Clear();
        }

        private void RevealAround()
        {
            var at = transform.position;
            bool Near(Transform t) => t != null && Vector3.Distance(t.position, at) <= Curios.LanternRadius;
            var pale = Curios.Color(Curio.GraveLantern);
            foreach (var e in EnemyBrain.All)
                if (e != null && !e.IsDead && e.Disguised && Near(e.transform)) Mark(e.transform, Vector3.up * 1.3f, Threat);
            foreach (var i in World.Interactable.All)
                if (i is World.Chest c && c.Mimic.Value && !c.Opened.Value && Near(c.transform)) Mark(c.transform, Vector3.up * 1.1f, Threat);
            foreach (var w in FindObjectsByType<World.CrackedWall>(FindObjectsSortMode.None))
                if (Near(w.transform) && w.TryGetComponent<Health>(out var h) && h.IsAlive) Mark(w.transform, Vector3.up * 1.4f, pale);
        }

        private void Mark(Transform target, Vector3 offset, Color color)
        {
            if (revealed.ContainsKey(target)) return;
            var mark = new GameObject("LanternMark");
            mark.transform.SetParent(target, false);
            mark.transform.localPosition = offset;
            SpriteGlow.Attach(mark.transform, "flare_01", Vector3.zero, 1.1f, color, 40f, 0.35f);
            Sfx.Play(Sound.Whisper, target.position + offset, 0.3f, 1.6f);
            revealed[target] = mark;
        }
    }
}
