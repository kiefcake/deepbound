using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Combat;
using Deepbound.Player;
using Deepbound.UI;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace Deepbound.Enemies
{
    public partial class UnsungBrain
    {
        public const float CrescentEvery = 24f, CrescentFirst = 9f, CrescentTell = 1.9f, CrescentTellMin = 1.5f, CrescentRange = 9f, CrescentHold = 4.2f;
        public const float CrescentRadius = 4.5f, CrescentRadiusMin = 2.5f, CrescentHeight = 2.4f, CrescentArc = 150f, CrescentSpin = 8f, CrescentSlam = 1.9f, CrescentChipEvery = 0.35f;
        public const int CrescentKeys = 4;
        private static readonly Bind[] CrescentBinds = { Bind.MoveForward, Bind.MoveLeft, Bind.MoveBack, Bind.MoveRight };
        private static readonly Color Pale = new Color(0.85f, 0.88f, 1f);

        private sealed class Held { public PlayerLife Who; public byte[] Keys; public int Index; }

        private readonly List<Held> held = new List<Held>();
        private float nextCrescent = -1f, crescentLiftAt = -1f, crescentEndsAt = -1f, nextChip;

        public int CrescentLifts { get; private set; }
        public int CrescentFreed { get; private set; }
        public int CrescentSlams { get; private set; }
        public int CrescentChips { get; private set; }
        public bool CrescentHolding => crescentEndsAt >= 0f;
        public bool IsHeld(ulong player) => held.Exists(h => h.Who != null && h.Who.NetworkObjectId == player);

        protected override bool HoldsGround => Time.time < pairEndsAt + EchoSpacing || eclipseAt >= 0f || crescentLiftAt >= 0f || crescentEndsAt >= 0f || rings.Count > 0 || grasps.Count > 0;

        protected override bool Dooms => crescentLiftAt < 0f && crescentEndsAt < 0f;

        private struct LiftView { public ulong Id; public float Angle; }
        private readonly List<LiftView> lifts = new List<LiftView>();
        private Vector3 liftCentre;
        private float liftRadius, liftStart, liftUntil, nextLiftFx, wrongAt = -10f;
        private byte[] myKeys;
        private int myIndex;

        protected override void OnDied(Health h)
        {
            if (IsServer) ReleaseAll();
            base.OnDied(h);
        }

        private void CrescentSpawn()
        {
            health.DamagedServer += CrescentStruck;
            nextCrescent = Time.time + CrescentFirst;
        }

        private bool CrescentReady => (verse == Verse.Echoes || verse == Verse.Morning) && nextCrescent >= 0f && Time.time >= nextCrescent
            && crescentLiftAt < 0f && crescentEndsAt < 0f && eclipseAt < 0f && Time.time >= pairEndsAt + EchoSpacing && rings.Count == 0;

        private bool TryCrescent()
        {
            if (!CrescentReady || !BodyFree || World.DungeonDirector.TestMode) return false;
            BeginCrescent(Mathf.Max(CrescentTellMin, Tell(CrescentTell)));
            return true;
        }

        public bool ServerDebugCrescent(float tell)
        {
            if (!IsServer || crescentLiftAt >= 0f || crescentEndsAt >= 0f) return false;
            BeginCrescent(Mathf.Max(0.2f, tell));
            return true;
        }

        private void BeginCrescent(float tell)
        {
            nextCrescent = Time.time + CrescentEvery / Cadence;
            crescentLiftAt = Time.time + tell;
            float total = tell + CrescentHold + 0.4f;
            castUntil = Mathf.Max(castUntil, Time.time + total);
            busyUntil = Mathf.Max(busyUntil, castUntil);
            hushUntil = Mathf.Max(hushUntil, Time.time + total + EchoHush);
            pairEndsAt = Mathf.Max(pairEndsAt, Time.time + total);
            nextEcho = Mathf.Max(nextEcho, Time.time + total + 1.5f);
            nextDirge = Mathf.Max(nextDirge, Time.time + total + 1.5f);
            HoldArenaShifts(total + 1f);
            CircleTelegraphRpc(transform.position, CrescentRange, tell, false);
            CrescentTellRpc(transform.position, CrescentRange, tell);
            PlayHeldRpc(RigAction.Channel, tell, 0.4f, CrescentHold);
            Taunt(CrescentLifts == 0 ? "Up. Closer to the light you wanted." : "Rise, little hymns.");
        }

        private void TickCrescent()
        {
            if (crescentLiftAt >= 0f && Time.time >= crescentLiftAt)
            {
                crescentLiftAt = -1f;
                Lift();
            }
            if (crescentEndsAt < 0f) return;
            for (int i = held.Count - 1; i >= 0; i--)
            {
                var h = held[i];
                if (h.Who == null || h.Who.Downed.Value || !h.Who.Health.IsAlive) Release(i, false);
            }
            if (Time.time >= crescentEndsAt)
            {
                for (int i = held.Count - 1; i >= 0; i--) Release(i, true);
                crescentEndsAt = -1f;
                return;
            }
            if (held.Count == 0) crescentEndsAt = -1f;
        }

        private void Lift()
        {
            held.Clear();
            var centre = transform.position;
            var who = new List<PlayerLife>();
            foreach (var p in Standing())
                if (FlatDistance(p.transform.position) <= CrescentRange + 0.3f && !p.Evading) who.Add(p);
            if (who.Count == 0) { CrescentEmptyRpc(centre); return; }
            float facing = YawOf(transform.forward);
            float radius = ClearRadius(centre, facing);
            var ids = new ulong[who.Count];
            var angles = new float[who.Count];
            for (int i = 0; i < who.Count; i++)
            {
                float a = who.Count == 1 ? facing : facing - CrescentArc / 2f + i * CrescentArc / (who.Count - 1);
                var keys = new byte[CrescentKeys];
                for (int k = 0; k < keys.Length; k++) keys[k] = (byte)Random.Range(0, CrescentBinds.Length);
                held.Add(new Held { Who = who[i], Keys = keys, Index = 0 });
                ids[i] = who[i].NetworkObjectId;
                angles[i] = a;
                if (who[i].TryGetComponent<PlayerDebuffs>(out var deb)) deb.ServerRoot(CrescentHold);
                CrescentKeysRpc(keys, RpcTarget.Single(who[i].OwnerClientId, RpcTargetUse.Temp));
            }
            CrescentLifts++;
            crescentEndsAt = Time.time + CrescentHold;
            CrescentLiftRpc(ids, angles, centre, radius, CrescentHold);
            Debug.Log("[Boss] Unsung crescent lifted " + who.Count);
        }

        private float ClearRadius(Vector3 centre, float facing)
        {
            float radius = CrescentRadius;
            float sweep = CrescentArc / 2f + CrescentSpin * CrescentHold;
            for (float a = -sweep; a <= sweep + 0.1f; a += 20f)
            {
                var dir = Quaternion.Euler(0f, facing + a, 0f) * Vector3.forward;
                if (NavMesh.Raycast(centre, centre + dir * CrescentRadius, out var hit, NavMesh.AllAreas)) radius = Mathf.Min(radius, hit.distance - 0.8f);
            }
            return Mathf.Max(CrescentRadiusMin, radius);
        }

        private void Release(int i, bool slam)
        {
            var h = held[i];
            held.RemoveAt(i);
            if (h.Who == null) return;
            if (h.Who.TryGetComponent<PlayerDebuffs>(out var deb) && deb.RootUntil.Value > NetworkManager.ServerTime.Time) deb.RootUntil.Value = NetworkManager.ServerTime.Time;
            if (slam && h.Who.Targetable)
            {
                CrescentSlams++;
                h.Who.Health.Tag(DisplayName + ": crescent").ServerDamage(Hit(CrescentSlam), h.Who.transform.position + Vector3.up, NetworkObjectId);
            }
            else if (!slam) CrescentFreed++;
            CrescentReleaseRpc(h.Who.NetworkObjectId, slam);
        }

        private void ReleaseAll()
        {
            crescentLiftAt = -1f;
            for (int i = held.Count - 1; i >= 0; i--) Release(i, false);
            crescentEndsAt = -1f;
        }

        private void Advance(Held h, bool chip)
        {
            h.Index++;
            if (h.Index >= h.Keys.Length)
            {
                Release(held.IndexOf(h), false);
                return;
            }
            CrescentStepRpc((byte)h.Index, false, chip, RpcTarget.Single(h.Who.OwnerClientId, RpcTargetUse.Temp));
        }

        private void Press(Held h, byte key)
        {
            if (key == h.Keys[h.Index]) { Advance(h, false); return; }
            h.Index = 0;
            CrescentStepRpc(0, true, false, RpcTarget.Single(h.Who.OwnerClientId, RpcTargetUse.Temp));
        }

        public bool ServerDebugSolveCrescent(ulong player)
        {
            var h = held.Find(x => x.Who != null && x.Who.NetworkObjectId == player);
            if (h == null) return false;
            Press(h, (byte)((h.Keys[0] + 1) % CrescentBinds.Length));
            while (held.Contains(h)) Press(h, h.Keys[h.Index]);
            return true;
        }

        private void CrescentStruck(float lost, ulong from)
        {
            if (crescentEndsAt < 0f || held.Count == 0 || lost <= 0f || Time.time < nextChip || IsHeld(from)) return;
            if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(from, out var src) || !src.TryGetComponent<PlayerLife>(out _)) return;
            nextChip = Time.time + CrescentChipEvery;
            CrescentChips++;
            foreach (var h in held.ToArray()) Advance(h, true);
        }

        [Rpc(SendTo.Server)]
        private void CrescentPressRpc(byte key, RpcParams p = default)
        {
            if (key >= CrescentBinds.Length) return;
            var h = held.Find(x => x.Who != null && x.Who.OwnerClientId == p.Receive.SenderClientId);
            if (h != null) Press(h, key);
        }

        private Vector3 LiftSpot(LiftView v) =>
            liftCentre + Quaternion.Euler(0f, v.Angle + (Time.time - liftStart) * CrescentSpin, 0f) * Vector3.forward * liftRadius + Vector3.up * CrescentHeight;

        private void TickCrescentView()
        {
            if (lifts.Count == 0) return;
            var me = NetworkPlayer.Local;
            if (Time.time > liftUntil + 1.5f)
            {
                foreach (var v in lifts) if (me != null && v.Id == me.NetworkObjectId) Drop(me, false);
                lifts.Clear();
                myKeys = null;
                return;
            }
            foreach (var v in lifts)
            {
                if (me == null || v.Id != me.NetworkObjectId) continue;
                if (me.TryGetComponent<FirstPersonMotor>(out var motor)) motor.PinTo(LiftSpot(v));
                if (myKeys == null) continue;
                for (int k = 0; k < CrescentBinds.Length; k++)
                    if (Binds.Down(CrescentBinds[k])) CrescentPressRpc((byte)k);
            }
            if (Time.time < nextLiftFx) return;
            nextLiftFx = Time.time + 0.08f;
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (var v in lifts)
            {
                lo = Mathf.Min(lo, v.Angle);
                hi = Mathf.Max(hi, v.Angle);
                var at = LiftSpot(v);
                Vfx.Speck(at - Vector3.up * 0.2f + Random.insideUnitSphere * 0.3f, Pale * 1.8f);
            }
            lo -= 25f;
            hi += 25f;
            float spin = (Time.time - liftStart) * CrescentSpin;
            var floor = Vfx.Floor(liftCentre) + Vector3.up * 0.08f;
            for (float a = lo; a <= hi; a += 6f)
            {
                float k = Mathf.InverseLerp(lo, hi, a);
                float r = liftRadius + Mathf.Sin(k * Mathf.PI) * 0.6f;
                Vfx.Speck(floor + Quaternion.Euler(0f, a + spin, 0f) * Vector3.forward * r, Pale * 1.5f);
            }
        }

        public const float BotPressEvery = 0.3f;
        private float nextBotPress;

        public void BotPressCrescent()
        {
            var me = NetworkPlayer.Local;
            if (me == null || myKeys == null || myIndex >= myKeys.Length || Time.time < nextBotPress || !lifts.Exists(v => v.Id == me.NetworkObjectId)) return;
            nextBotPress = Time.time + BotPressEvery;
            CrescentPressRpc(myKeys[myIndex]);
        }

        private static void Drop(NetworkPlayer me, bool slam)
        {
            if (!me.TryGetComponent<FirstPersonMotor>(out var motor) || !motor.Pinned) return;
            motor.Unpin(motor.transform.position);
            if (slam) motor.AddImpulse(Vector3.down * 14f);
        }

        private void OnGUI()
        {
            if (myKeys == null || lifts.Count == 0 || Application.isBatchMode) return;
            useGUILayout = false;
            UiSkin.Apply();
            float w = UiScale.W, h = UiScale.H, box = 78f, gap = 14f;
            float total = myKeys.Length * box + (myKeys.Length - 1) * gap;
            float x0 = w * 0.5f - total * 0.5f, y = h * 0.62f;
            bool wrong = Time.time - wrongAt < 0.35f;
            GUI.Label(new Rect(w * 0.5f - 200f, y - 44f, 400f, 34f), "BREAK FREE", UiSkin.Derive(UiSkin.Heading, wrong ? new Color(1f, 0.3f, 0.2f) : Pale, fontSize: 26, align: TextAnchor.MiddleCenter, slot: 9101));
            for (int i = 0; i < myKeys.Length; i++)
            {
                var r = new Rect(x0 + i * (box + gap), y, box, box);
                bool done = i < myIndex, now = i == myIndex;
                var back = wrong ? new Color(0.5f, 0.08f, 0.05f, 0.9f) : done ? new Color(0.2f, 0.32f, 0.2f, 0.85f) : now ? new Color(0.95f, 0.8f, 0.4f, 0.95f) : new Color(0.1f, 0.1f, 0.14f, 0.85f);
                UiSkin.Rect(r, back);
                if (now) UiSkin.Rect(new Rect(r.x - 3f, r.yMax + 4f, r.width + 6f, 4f), new Color(1f, 0.9f, 0.55f));
                var ink = done ? new Color(0.6f, 0.85f, 0.6f, 0.7f) : now ? new Color(0.12f, 0.08f, 0.05f) : new Color(0.85f, 0.85f, 0.9f, 0.8f);
                GUI.Label(r, Binds.Label(CrescentBinds[myKeys[i]]), UiSkin.Derive(UiSkin.Heading, ink, fontSize: now ? 44 : 36, align: TextAnchor.MiddleCenter, slot: 9102));
            }
            float left = Mathf.Clamp01((liftUntil - Time.time) / CrescentHold);
            var bar = new Rect(x0, y + box + 16f, total, 8f);
            UiSkin.Rect(bar, new Color(0.08f, 0.06f, 0.1f, 0.85f));
            UiSkin.Rect(new Rect(bar.x, bar.y, bar.width * left, bar.height), Color.Lerp(new Color(1f, 0.25f, 0.15f), Pale, left));
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void CrescentTellRpc(Vector3 at, float radius, float seconds)
        {
            UI.GameHud.ShowCombo(transform.position + Vector3.up * 5f, "CRESCENT ASCENSION", Pale);
            Sfx.Play(Sound.Toll, at + Vector3.up * 3f, 1f, 0.6f);
            Vfx.Flash(at + Vector3.up * 3f, Pale, 3f, radius + 4f, seconds);
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f;
                Vfx.Embers(at + Quaternion.Euler(0f, a, 0f) * Vector3.forward * radius + Vector3.up * 0.2f, 3, Pale, 1.2f, 0.06f, seconds);
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void CrescentEmptyRpc(Vector3 at)
        {
            Vfx.Ring(at + Vector3.up * 0.05f, CrescentRange, Pale, 0.5f);
            Sfx.Play(Sound.Whisper, at + Vector3.up * 2f, 0.8f, 0.7f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void CrescentLiftRpc(ulong[] ids, float[] angles, Vector3 centre, float radius, float seconds)
        {
            lifts.Clear();
            for (int i = 0; i < ids.Length; i++) lifts.Add(new LiftView { Id = ids[i], Angle = angles[i] });
            liftCentre = centre;
            liftRadius = radius;
            liftStart = Time.time;
            liftUntil = Time.time + seconds;
            Sfx.Play(Sound.Shade, centre + Vector3.up * 2f, 1f, 0.5f);
            foreach (var v in lifts)
            {
                var at = LiftSpot(v);
                Vfx.Embers(at, 16, Pale, 2.5f, 0.06f, 0.8f);
                Vfx.Flash(at, Pale, 2f, 5f, 0.4f);
            }
            var me = NetworkPlayer.Local;
            if (me != null && System.Array.IndexOf(ids, me.NetworkObjectId) >= 0)
            {
                Sfx.Play2D(Sound.Heartbeat, 1f);
                Tips.OfferNow("crescent", "LIFTED: press the keys shown, in order, before the light fails. Allies striking the Unsung loosen its grip.");
            }
        }

        [Rpc(SendTo.SpecifiedInParams)]
        private void CrescentKeysRpc(byte[] keys, RpcParams p)
        {
            myKeys = keys;
            myIndex = 0;
        }

        [Rpc(SendTo.SpecifiedInParams)]
        private void CrescentStepRpc(byte index, bool wrong, bool chip, RpcParams p)
        {
            myIndex = index;
            var me = NetworkPlayer.Local;
            var at = me != null ? me.transform.position : transform.position;
            if (wrong)
            {
                wrongAt = Time.time;
                Sfx.Play2D(Sound.UiError, 0.9f);
                return;
            }
            Sfx.Play2D(chip ? Sound.Chain : Sound.UiClick, 0.8f);
            Vfx.Embers(at + Vector3.up, 6, chip ? Gold : Pale, 1.5f, 0.05f, 0.4f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void CrescentReleaseRpc(ulong id, bool slam)
        {
            int i = lifts.FindIndex(v => v.Id == id);
            var at = i >= 0 ? LiftSpot(lifts[i]) : transform.position;
            if (i >= 0) lifts.RemoveAt(i);
            var me = NetworkPlayer.Local;
            if (me != null && me.NetworkObjectId == id)
            {
                Drop(me, slam);
                myKeys = null;
            }
            if (slam)
            {
                Vfx.Flash(at, Violet, 5f, 6f, 0.4f);
                Vfx.Embers(Vfx.Floor(at) + Vector3.up * 0.3f, 20, Violet, 5f, 0.07f, 0.8f);
                Sfx.Play(Sound.Slam, at, 1f, 0.7f);
            }
            else
            {
                Vfx.Embers(at, 14, Pale, 2f, 0.05f, 0.7f);
                Sfx.Play(Sound.Shatter, at, 0.8f, 1.3f);
            }
        }
    }
}
