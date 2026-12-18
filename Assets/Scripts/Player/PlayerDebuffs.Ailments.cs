using Deepbound.Art;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Player
{
    public enum Ailment : byte { None, Bleeding, Drenched, Scorched, Rotting, Frostbitten, Cursed, Dazed, Sundered, Confused }

    public partial class PlayerDebuffs
    {
        public readonly NetworkVariable<double> BleedUntil = new NetworkVariable<double>();
        public readonly NetworkVariable<double> DrenchUntil = new NetworkVariable<double>();
        public readonly NetworkVariable<double> ScorchUntil = new NetworkVariable<double>();
        public readonly NetworkVariable<byte> ScorchStacks = new NetworkVariable<byte>();
        public readonly NetworkVariable<double> RotUntil = new NetworkVariable<double>();

        public const float BleedShare = 0.015f, BleedStep = 0.35f, DrenchedSpeed = 0.82f, DrenchedFrost = 2f;
        public const float ScorchShare = 0.008f, RotHeal = 0.4f, AilmentTick = 0.5f;
        public const int ScorchMax = 3;
        public static readonly Color BleedColor = new Color(0.75f, 0.06f, 0.05f), DrenchColor = new Color(0.35f, 0.6f, 0.95f),
            ScorchColor = new Color(1f, 0.45f, 0.1f), RotColor = new Color(0.45f, 0.5f, 0.18f);

        public bool Bleeding => Now < BleedUntil.Value;
        public bool Drenched => Now < DrenchUntil.Value;
        public int Scorch => Now < ScorchUntil.Value ? ScorchStacks.Value : 0;
        public bool Scorched => Scorch > 0;
        public bool Rotting => Now < RotUntil.Value;
        public bool AnyAilment => Bleeding || Drenched || Scorched || Rotting;

        public int BleedTicks { get; private set; }
        public int ScorchTicks { get; private set; }

        private float nextAilmentTick;
        private Vector3 bleedFrom;

        public bool ServerAfflict(Ailment kind, float seconds)
        {
            if (!IsServer || kind == Ailment.None || seconds <= 0f || life.Downed.Value || Warded) return false;
            switch (kind)
            {
                case Ailment.Frostbitten: ServerFrostbite(seconds); return true;
                case Ailment.Cursed: ServerCurse(seconds, ulong.MaxValue); return true;
                case Ailment.Dazed: return ServerDaze(seconds);
                case Ailment.Sundered: return ServerSunder();
                case Ailment.Confused: return ServerConfuse(seconds);
            }
            if (Unshakable) return false;
            double until = Now + seconds;
            switch (kind)
            {
                case Ailment.Bleeding:
                    if (!Bleeding) bleedFrom = transform.position;
                    BleedUntil.Value = System.Math.Max(BleedUntil.Value, until);
                    break;
                case Ailment.Drenched:
                    DrenchUntil.Value = System.Math.Max(DrenchUntil.Value, until);
                    break;
                case Ailment.Scorched:
                    ScorchStacks.Value = (byte)Mathf.Min(ScorchMax, Scorch + 1);
                    ScorchUntil.Value = until;
                    break;
                case Ailment.Rotting:
                    RotUntil.Value = System.Math.Max(RotUntil.Value, until);
                    break;
            }
            AilingRpc((byte)kind);
            return true;
        }

        private void ClearAilments()
        {
            BleedUntil.Value = 0;
            DrenchUntil.Value = 0;
            ScorchUntil.Value = 0;
            ScorchStacks.Value = 0;
            RotUntil.Value = 0;
        }

        private void TickAilments()
        {
            if (!AnyAilment || Time.time < nextAilmentTick || life.Downed.Value) return;
            nextAilmentTick = Time.time + AilmentTick;
            if (Bleeding)
            {
                var moved = transform.position - bleedFrom;
                moved.y = 0f;
                bleedFrom = transform.position;
                if (moved.magnitude >= BleedStep)
                {
                    BleedTicks++;
                    health.Tag("Bleeding").Ticking().ServerDamage(health.Max.Value * BleedShare, transform.position);
                }
            }
            if (Scorched)
            {
                if (World.DungeonDirector.InWater(transform.position))
                {
                    ScorchUntil.Value = 0;
                    ScorchStacks.Value = 0;
                    QuenchedRpc();
                }
                else
                {
                    ScorchTicks++;
                    health.Tag("Scorched").Ticking().ServerDamage(health.Max.Value * ScorchShare * Scorch, transform.position);
                }
            }
        }

        private void AilmentWisps()
        {
            var feet = transform.position;
            if (Bleeding) Vfx.Speck(feet + Vector3.up * Random.Range(0.6f, 1.2f) + Random.insideUnitSphere * 0.2f, BleedColor);
            if (Drenched)
            {
                Vfx.Speck(feet + Vector3.up * Random.Range(1.2f, 1.9f) + Random.insideUnitSphere * 0.25f, DrenchColor);
                Vfx.Speck(feet + Vector3.up * Random.Range(0.4f, 1.2f) + Random.insideUnitSphere * 0.25f, DrenchColor);
            }
            if (Scorched)
                for (int i = 0; i < Scorch; i++) Vfx.Mote(feet, ScorchColor);
            if (Rotting)
                for (int i = 0; i < 3; i++)
                {
                    float a = Time.time * 7f + i * 2.094f;
                    Vfx.Speck(feet + new Vector3(Mathf.Cos(a) * 0.45f, 1.5f + Mathf.Sin(a * 1.7f) * 0.25f, Mathf.Sin(a) * 0.45f), RotColor);
                }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void AilingRpc(byte kind)
        {
            var at = transform.position + Vector3.up * 1.4f;
            switch ((Ailment)kind)
            {
                case Ailment.Bleeding:
                    Vfx.Embers(at, 10, BleedColor, 2.5f, 0.05f, 0.6f);
                    Sfx.Play(Sound.Hurt, at, 0.6f, 0.8f);
                    break;
                case Ailment.Drenched:
                    Vfx.Embers(at + Vector3.up * 0.5f, 12, DrenchColor, 2f, 0.05f, 0.7f);
                    Sfx.Play(Sound.Splash, at, 0.8f, 0.9f);
                    break;
                case Ailment.Scorched:
                    Vfx.Embers(at - Vector3.up * 0.6f, 14, ScorchColor, 3f, 0.06f, 0.6f);
                    Sfx.Play(Sound.Fire, at, 0.8f, 1.1f);
                    break;
                default:
                    Vfx.Embers(at, 10, RotColor, 1.5f, 0.06f, 1f);
                    Sfx.Play(Sound.Slime, at, 0.7f, 0.8f);
                    break;
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void QuenchedRpc()
        {
            Vfx.Smoke(transform.position + Vector3.up * 0.8f, 4, 0.4f, 1f);
            Sfx.Play(Sound.Splash, transform.position, 0.7f, 1.3f);
        }
    }
}
