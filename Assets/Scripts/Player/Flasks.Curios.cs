using System.Collections;
using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Enemies;
using Deepbound.Loot;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Deepbound.Player
{
    public partial class Flasks
    {
        public readonly NetworkVariable<byte> CurioSlot = new NetworkVariable<byte>();
        public readonly NetworkVariable<byte> CurioCharges = new NetworkVariable<byte>();
        public readonly NetworkVariable<byte> Keys = new NetworkVariable<byte>();
        public readonly NetworkVariable<double> LanternUntil = new NetworkVariable<double>();
        public readonly NetworkVariable<double> MirrorUntil = new NetworkVariable<double>();

        public Curio CurioHeld => (Curio)CurioSlot.Value;
        public bool LanternLit => Now < LanternUntil.Value;
        public bool MirrorRaised => Now < MirrorUntil.Value;
        public bool HasKey(KeyKind k) => k != KeyKind.None && (Keys.Value & Curios.Bit(k)) != 0;

        private static readonly Color RefusedColor = new Color(0.8f, 0.7f, 0.5f), Threat = new Color(1f, 0.35f, 0.3f);
        private float curioReadyAt, nextReveal;
        private Light lanternLight;
        private GameObject lanternProp;
        private readonly Dictionary<Transform, GameObject> revealed = new Dictionary<Transform, GameObject>();

        private static readonly Vector3 MirrorViewAt = new Vector3(-0.17f, -0.12f, 0.4f), MirrorHeldAt = new Vector3(-0.3f, 1.4f, 0.35f);
        private static readonly Color MirrorTint = new Color(0.84f, 0.88f, 0.94f), MirrorDark = new Color(0.02f, 0.02f, 0.03f);
        private const float MirrorViewScale = 0.5f, MirrorHeldScale = 1.2f, MirrorRise = 0.18f, MirrorFlash = 0.3f;
        private const int MirrorWidth = 96, MirrorHeight = 128;
        private Transform mirrorProp;
        private Camera mirrorCam;
        private RenderTexture mirrorRt;
        private Material mirrorMat;
        private bool mirrorInView;
        private float mirrorUpAt, mirrorFlashUntil;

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
            if (TryGetComponent<Progression.PlayerProgress>(out var magpie) && magpie.ServerMagpieSpare(true)) return true;
            Keys.Value &= (byte)~Curios.Bit(k);
            return true;
        }

        public void ServerClearKeys() => Keys.Value = 0;

        public void ServerResetCurios()
        {
            CurioSlot.Value = 0;
            CurioCharges.Value = 0;
            Keys.Value = 0;
            LanternUntil.Value = 0;
            MirrorUntil.Value = 0;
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
                case Curio.MirrorShard:
                    MirrorUntil.Value = Now + Curios.MirrorSeconds;
                    break;
                case Curio.ChalkOfPassage:
                    if (!ServerDrawDoor(aim)) { CurioRefusedRpc(2); return false; }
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
            if (!(TryGetComponent<Progression.PlayerProgress>(out var magpie) && magpie.ServerMagpieSpare(false))) CurioCharges.Value--;
            if (CurioCharges.Value == 0) CurioSlot.Value = 0;
            CurioUsedRpc((byte)c);
            return true;
        }

        public bool ServerReflect(Vector3 from, Vector3 incoming, float damage, ulong shooter)
        {
            if (!IsServer || !MirrorRaised || life.Downed.Value) return false;
            var dir = -incoming;
            if (NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(shooter, out var source) && source.TryGetComponent<Health>(out var sender) && sender.IsAlive && sender.Team == Team.Enemies)
                dir = sender.Center - from;
            dir = dir.sqrMagnitude > 0.01f ? dir.normalized : transform.forward;
            float speed = Mathf.Max(incoming.magnitude, Curios.MirrorSpeed);
            Arrows.ServerFire(from, dir, Mathf.Max(damage, Curios.MirrorFloor) * Curios.MirrorReflect, Team.Enemies, NetworkObjectId, speed, null, false, Curios.MirrorRange);
            MirrorFxRpc(from, dir, speed);
            return true;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void MirrorFxRpc(Vector3 from, Vector3 dir, float speed)
        {
            var silver = Curios.Color(Curio.MirrorShard);
            Arrows.SpawnVisual(from, dir, ProjectileKind.Glint, speed, Curios.MirrorRange);
            Sfx.Play(Sound.Block, from, 0.9f, 1.7f);
            Sfx.Play(Sound.Shatter, from, 0.3f, 2.3f);
            Vfx.Flash(from, silver, 2.5f, 4f, 0.2f);
            Vfx.Embers(from, 12, silver, 3f, 0.03f, 0.5f);
            mirrorFlashUntil = Time.time + MirrorFlash;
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
        private void CurioRefusedRpc(byte reason) => UI.GameHud.Feed(reason switch
        {
            0 => "No fallen ally within " + Curios.FingerRange.ToString("F0") + " m",
            1 => "The Tallyman keeps no count here",
            _ => "Draw it on a bare wall within reach",
        }, RefusedColor);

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
                case Curio.MirrorShard:
                    Sfx.Play(Sound.Unsheathe, chest, 0.55f, 1.7f);
                    Sfx.Play(Sound.Whisper, chest, 0.3f, 2f);
                    player.Act(RigAction.Cast, 0.4f);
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
            bool raised = MirrorRaised && life != null && !life.Downed.Value;
            if (raised != (mirrorProp != null))
            {
                if (raised) RaiseMirror();
                else LowerMirror();
            }
            if (raised) PoseMirror();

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
            LowerMirror();
            ClearChalkDoors();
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

        private void RaiseMirror()
        {
            LowerMirror();
            mirrorUpAt = Time.time;
            mirrorProp = new GameObject("MirrorShard").transform;
            var hands = IsOwner && player != null ? player.ViewModelRoot : null;
            mirrorInView = hands != null;
            mirrorProp.SetParent(mirrorInView ? hands : transform, false);
            if (IsOwner && !mirrorInView) return;
            CharacterArt.BuildCurio(mirrorProp, Curio.MirrorShard, mirrorInView ? MirrorViewScale : MirrorHeldScale);
            if (mirrorInView)
            {
                foreach (var t in mirrorProp.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = NetworkPlayer.ViewModelLayerIndex;
                foreach (var r in mirrorProp.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
                if (player.Camera != null) ShowBehind(player.Camera);
            }
            else SpriteGlow.Attach(mirrorProp, "star_06", new Vector3(0f, 0.1f, 0f), 0.4f, Curios.Color(Curio.MirrorShard), 90f, 0.5f);
            PoseMirror();
        }

        private void ShowBehind(Camera eye)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            Renderer glass = null;
            foreach (var r in mirrorProp.GetComponentsInChildren<Renderer>()) if (r.name == "Glass") glass = r;
            var cards = ArtLibrary.Get("Cards");
            if (glass == null || cards == null) return;
            mirrorRt = new RenderTexture(MirrorWidth, MirrorHeight, 16) { name = "ShardRT", filterMode = FilterMode.Point };
            mirrorMat = new Material(cards) { name = "ShardGlass", mainTexture = mirrorRt };
            if (mirrorMat.HasProperty("_BaseMap")) mirrorMat.SetTexture("_BaseMap", mirrorRt);
            if (mirrorMat.HasProperty("_BaseColor")) mirrorMat.SetColor("_BaseColor", MirrorTint);
            glass.sharedMaterial = mirrorMat;

            mirrorCam = new GameObject("ShardCamera").AddComponent<Camera>();
            mirrorCam.transform.SetParent(eye.transform, false);
            mirrorCam.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            mirrorCam.fieldOfView = 70f;
            mirrorCam.nearClipPlane = 0.3f;
            mirrorCam.farClipPlane = 40f;
            mirrorCam.cullingMask = ~(1 << NetworkPlayer.ViewModelLayerIndex);
            mirrorCam.clearFlags = CameraClearFlags.SolidColor;
            mirrorCam.backgroundColor = MirrorDark;
            mirrorCam.depth = -10f;
            mirrorCam.targetTexture = mirrorRt;
            var data = mirrorCam.GetUniversalAdditionalCameraData();
            data.renderShadows = false;
            data.renderPostProcessing = false;
            data.antialiasing = AntialiasingMode.None;
            data.requiresDepthTexture = false;
            data.requiresColorTexture = false;
        }

        private void PoseMirror()
        {
            if (mirrorProp == null) return;
            float up = Mathf.SmoothStep(0f, 1f, (Time.time - mirrorUpAt) / MirrorRise);
            float down = Mathf.SmoothStep(0f, 1f, 1f - (float)(MirrorUntil.Value - Now) / MirrorRise);
            float lift = up * (1f - down);
            float flash = Mathf.Clamp01((mirrorFlashUntil - Time.time) / MirrorFlash);
            if (mirrorInView)
            {
                mirrorProp.localPosition = MirrorViewAt + Vector3.up * ((lift - 1f) * 0.25f + Mathf.Sin(Time.time * 2.2f) * 0.004f);
                mirrorProp.localRotation = Quaternion.Euler(-14f + 10f * flash, 160f, 10f);
            }
            else
            {
                mirrorProp.localPosition = MirrorHeldAt + Vector3.up * ((lift - 1f) * 0.5f);
                mirrorProp.localRotation = Quaternion.Euler(-15f, 140f, 8f);
            }
            mirrorProp.localScale = Vector3.one * (1f + 0.15f * flash);
        }

        private void LowerMirror()
        {
            if (mirrorProp != null) Destroy(mirrorProp.gameObject);
            mirrorProp = null;
            if (mirrorCam != null) Destroy(mirrorCam.gameObject);
            mirrorCam = null;
            if (mirrorRt != null)
            {
                mirrorRt.Release();
                Destroy(mirrorRt);
                mirrorRt = null;
            }
            if (mirrorMat != null) Destroy(mirrorMat);
            mirrorMat = null;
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
