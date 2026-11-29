using Deepbound.Art;
using Deepbound.World;
using UnityEngine;

namespace Deepbound.Player
{
    public class Waterway : MonoBehaviour
    {
        private NetworkPlayer player;
        private PlayerLife life;
        private FirstPersonMotor motor;
        private int launchedVent = -1, launchedCycle = int.MinValue;

        public void Init(NetworkPlayer p)
        {
            player = p;
            life = p.GetComponent<PlayerLife>();
            motor = p.GetComponent<FirstPersonMotor>();
        }

        private void Update()
        {
            if (player == null || !player.IsOwner || motor == null) return;
            bool free = life != null && !life.Downed.Value && !motor.Pinned && !motor.Frozen;
            var feet = transform.position;
            motor.Drift = free ? DungeonDirector.DriftAt(feet) : Vector3.zero;
            if (!free || !DungeonDirector.FloodedNow) return;

            var vents = DungeonDirector.Layout.Vents;
            for (int i = 0; i < vents.Count; i++)
            {
                var v = vents[i];
                if (DungeonDirector.StateOf(v) != DungeonDirector.VentState.Burst || !DungeonDirector.OnVent(v, feet)) continue;
                int cycle = DungeonDirector.VentCycle(v);
                if (launchedVent == i && launchedCycle == cycle) continue;
                launchedVent = i;
                launchedCycle = cycle;
                motor.AddImpulse(Vector3.up * DungeonDirector.VentLaunch);
                Sfx.Play2D(Sound.Splash, 0.9f);
                break;
            }
        }

        private void OnDisable()
        {
            if (motor != null) motor.Drift = Vector3.zero;
        }
    }
}
