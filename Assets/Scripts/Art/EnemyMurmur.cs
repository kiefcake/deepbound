using UnityEngine;

namespace Deepbound.Art
{
    public class EnemyMurmur : MonoBehaviour
    {
        public const float Earshot = 20f;

        private Enemies.EnemyBrain brain;
        private float nextAt;
        private static float globalNext;
        private Sound sound = Sound.Rattle;
        private float pitch = 0.85f, volume = 0.28f, height = 1.2f;

        public void Init(Enemies.EnemyBrain owner)
        {
            brain = owner;
            nextAt = Time.time + Random.Range(3f, 12f);
            switch (owner.GetType().Name)
            {
                case "WraithBrain": sound = Sound.Shade; pitch = 1f; volume = 0.35f; height = 1.6f; break;
                case "ChoirAcolyteBrain": sound = Sound.Revive; pitch = 0.42f; volume = 0.22f; height = 1.6f; break;
                case "AbyssEyeBrain": sound = Sound.Whisper; pitch = 0.6f; volume = 0.3f; height = 1.8f; break;
                case "GhoulBrain": sound = Sound.Whisper; pitch = 0.5f; volume = 0.3f; height = 1f; break;
                case "BruteBrain": sound = Sound.Step; pitch = 0.45f; volume = 0.45f; height = 0.3f; break;
                case "NecromancerBrain": case "HexerBrain": sound = Sound.Whisper; pitch = 0.8f; volume = 0.25f; height = 1.6f; break;
                case "CantorBrain": sound = Sound.Toll; pitch = 1.9f; volume = 0.12f; height = 1.6f; break;
                case "BellringerBrain": sound = Sound.Toll; pitch = 1.1f; volume = 0.14f; height = 2f; break;
                case "RimeMagusBrain": sound = Sound.Frost; pitch = 0.6f; volume = 0.12f; height = 1.6f; break;
                case "ImpBrain": sound = Sound.Whisper; pitch = 2f; volume = 0.18f; height = 1.1f; break;
                case "FiendBrain": sound = Sound.Growl; pitch = 0.8f; volume = 0.22f; height = 1.2f; break;
                case "SundererBrain": sound = Sound.Growl; pitch = 0.5f; volume = 0.25f; height = 2.2f; break;
                case "TormentorBrain": sound = Sound.Whisper; pitch = 0.6f; volume = 0.22f; height = 1.8f; break;
                case "LurkerBrain": sound = Sound.Whisper; pitch = 0.4f; volume = 0.22f; height = 2.5f; break;
                case "SirenHuskBrain": sound = Sound.Whisper; pitch = 1.6f; volume = 0.25f; height = 1.6f; break;
                case "LanternwightBrain": sound = Sound.Whisper; pitch = 0.9f; volume = 0.2f; height = 1.5f; break;
                case "StalkerBrain": sound = Sound.Rattle; volume = 0f; break;
                case "ChainWardenBrain": sound = Sound.Chain; pitch = 0.6f; volume = 0.3f; height = 1.6f; break;
                case "AbyssalSplitterBrain": sound = Sound.Slime; pitch = 0.45f; volume = 0.25f; height = 1f; break;
                case "SlimeBrain": sound = Sound.Slime; pitch = 0.55f; volume = 0.25f; height = 0.6f; break;
                case "InkLampreyBrain": sound = Sound.Slime; pitch = 0.7f; volume = 0.2f; height = 1.5f; break;
                case "WitheringHagBrain": sound = Sound.Whisper; pitch = 1.3f; volume = 0.25f; height = 1.4f; break;
                case "BonePiperBrain": sound = Sound.Pipe; pitch = 0.6f; volume = 0.2f; height = 1.3f; break;
                case "PlaguebearerBrain": sound = Sound.Slime; pitch = 0.8f; volume = 0.35f; height = 1f; break;
                case "MournerBrain": case "GargoyleBrain": case "MimicBrain": sound = Sound.Rattle; volume = 0f; break;
                default: sound = Sound.Rattle; pitch = 0.85f; volume = 0.28f; height = 1.2f; break;
            }
        }

        private void Update()
        {
            if (brain == null || volume <= 0f || Time.time < nextAt) return;
            nextAt = Time.time + Random.Range(6f, 14f);
            if (brain.IsDead) return;
            var cam = ViewCamera.Current;
            if (cam == null || Vector3.Distance(cam.transform.position, transform.position) > Earshot) return;

            if (Time.time < globalNext) return;
            globalNext = Time.time + 0.7f;
            Sfx.Play(sound, transform.position + Vector3.up * height, volume, pitch * Random.Range(0.92f, 1.08f));
        }
    }
}
