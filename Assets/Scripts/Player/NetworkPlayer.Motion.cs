using Deepbound.Art;
using Deepbound.Classes;
using Deepbound.World;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Player
{
    public partial class NetworkPlayer
    {
        private const float MotionGap = 0.25f, SustainEvery = 0.4f, LowerRamp = 0.12f, LowerHold = 0.35f, LowerFade = 0.25f, LandThreshold = 0.35f;

        private float lastMotionAt = -10f, nextSustainAt, lowerAt = -10f, feelSpeed;
        private RigAction lastMotion;
        private ushort builtItem;
        private bool visualsBuilt;

        private static bool Cosmetic(RigAction a)
        {
            switch (a)
            {
                case RigAction.Slam: case RigAction.Whirl: case RigAction.Release: case RigAction.Reel: case RigAction.Pick: case RigAction.Crank:
                case RigAction.Pull: case RigAction.Pour: case RigAction.Reach: case RigAction.Land: case RigAction.Swap: case RigAction.Revive:
                case RigAction.Dodge: case RigAction.Stomp: case RigAction.Lob: case RigAction.Thrust: case RigAction.Fan: case RigAction.Lash:
                case RigAction.Hurl: case RigAction.Cast: case RigAction.Summon: case RigAction.Point: case RigAction.Recover: case RigAction.Wrench: case RigAction.Charm:
                    return true;
                default:
                    return false;
            }
        }

        private static float RigHit(RigAction a)
        {
            switch (a)
            {
                case RigAction.Slam: return 0.7f;
                case RigAction.Whirl: return 0.72f;
                case RigAction.Release: return 0.2f;
                case RigAction.Lob: return 0.45f;
                case RigAction.Thrust: return 0.3f;
                case RigAction.Fan: return 0.35f;
                default: return 0.5f;
            }
        }

        private bool Throttled(RigAction action)
        {
            if (action == lastMotion && Time.time - lastMotionAt < MotionGap) return false;
            lastMotion = action;
            lastMotionAt = Time.time;
            return true;
        }

        public void Motion(RigAction action, float seconds)
        {
            if (!IsOwner || !Throttled(action)) return;
            gesture?.Play(action, seconds);
            MotionRpc(action, seconds);
        }

        public void Sustain(RigAction action)
        {
            if (!IsOwner) return;
            gesture?.Sustain(action, 0.6f);
            if (Time.time < nextSustainAt) return;
            nextSustainAt = Time.time + SustainEvery;
            MotionRpc(action, 0.6f);
        }

        public void WeaponMotion(WeaponDef def, float windup, float interval)
        {
            if (!IsOwner) return;
            RigAction action;
            float viewMin;
            switch (def.Shape)
            {
                case WeaponShape.Wrap: action = RigAction.Whirl; viewMin = 0.5f; break;
                case WeaponShape.Slam: action = RigAction.Slam; viewMin = 0.5f; break;
                case WeaponShape.Thrust: action = RigAction.Thrust; viewMin = 0.2f; break;
                case WeaponShape.Cleave: action = RigAction.Lash; viewMin = 0.3f; break;
                case WeaponShape.Bolt: action = def.Class == ClassId.Gaoler ? RigAction.Hurl : RigAction.Point; viewMin = 0.4f; break;
                case WeaponShape.Beam: action = RigAction.Cast; viewMin = 0.3f; break;
                case WeaponShape.Motes: action = RigAction.Summon; viewMin = 0.5f; break;
                case WeaponShape.Lob: action = def.Class == ClassId.Flagellant ? RigAction.Whirl : RigAction.Lob; viewMin = def.Class == ClassId.Flagellant ? 0.6f : 0.3f; break;
                case WeaponShape.Fan: action = RigAction.Fan; viewMin = 0.3f; break;
                default: action = RigAction.Release; viewMin = Mathf.Max(0.45f, interval * 0.9f); break;
            }
            if (def.Shape == WeaponShape.Beam && gesture != null && gesture.Active(action)) return;
            gesture?.Play(action, ViewGesture.StrikeSeconds(action, windup, viewMin));
            MotionRpc(action, Mathf.Max(0.4f, windup / RigHit(action)));
        }

        public void Interact(Interactable use)
        {
            RigAction action;
            switch (use)
            {
                case Lever _: action = RigAction.Pull; break;
                case SluiceWheel _: case FateWheel _: action = RigAction.Crank; break;
                case PrisonerCage _: action = RigAction.Pick; break;
                case Chest chest: action = chest.Lock.Value != 0 ? RigAction.Pick : RigAction.Reach; break;
                case Fountain _: case BloodAltar _: action = RigAction.Pour; break;
                case TavernKeep _: case TavernBand _: case TallyStall _: case BlackjackTable _: case PokerDiceTable _: case SlotMachine _:
                case ArmWrestle _: case KnifeBoard _: case CampCat _: case ShaftCat _: case BountyNotice _: case Triptych _:
                case PuzzleRoom _: case PondFishing _:
                    return;
                default: action = RigAction.Reach; break;
            }
            Motion(action, action == RigAction.Pick ? 0.9f : action == RigAction.Crank ? 1f : 0.7f);
        }

        private float mashSide = 1f;

        public void RelicGesture()
        {
            if (IsOwner)
            {
                if (gesture != null && !gesture.Busy) gesture.Play(RigAction.Charm, 0.55f);
            }
            else if (Rig != null && Rig.Current == RigAction.None) Rig.Play(RigAction.Charm, 0.55f);
        }

        public void StruggleMash()
        {
            mashSide = -mashSide;
            swingRollVel += mashSide * 90f;
            swingPitchVel -= 20f;
            punch = 1f;
        }

        public void ViewModelLower() => lowerAt = Time.time;

        private float LowerAmount()
        {
            float since = Time.time - lowerAt;
            if (lowerAt <= vmRaisedAt || since > LowerHold + LowerFade) return 0f;
            return Mathf.Clamp01(since / LowerRamp) * Mathf.Clamp01(1f - (since - LowerHold) / LowerFade);
        }

        private void SwapMotion()
        {
            ushort item = progress.EquippedItem.Value;
            bool changed = visualsBuilt && item != builtItem;
            builtItem = item;
            visualsBuilt = true;
            if (!changed) return;
            if (IsOwner) gesture?.Play(RigAction.Swap, 0.7f);
            else Rig?.Play(RigAction.Swap, 0.7f);
        }

        private void LandMotion()
        {
            if (landDip > LandThreshold) Motion(RigAction.Land, 0.5f);
        }

        private void HandleStoodUp(bool was, bool now)
        {
            if (!was || now) return;
            if (IsOwner) gesture?.Play(RigAction.Land, 0.8f);
            Rig?.Play(RigAction.Recover, 0.9f);
        }

        [Rpc(SendTo.Server)]
        private void MotionRpc(RigAction action, float seconds)
        {
            if (Cosmetic(action)) MotionFxRpc(action, Mathf.Clamp(seconds, 0.1f, 3f));
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void MotionFxRpc(RigAction action, float seconds)
        {
            if (!IsOwner) Rig?.Play(action, seconds);
        }
    }
}
