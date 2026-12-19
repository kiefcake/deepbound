using UnityEngine;

namespace Deepbound.Enemies
{
    public partial class EnemyBrain
    {
        public const float LanternReach = 8f, LanternTaken = 0.75f;

        public bool LanternGuarded => IsServer ? LanternwightBrain.Shelters(transform.position) : (FxFlags.Value & 16) != 0;

        private float LanternModifier(float dealt, Vector3 attackerPosition)
        {
            if (dealt >= BossBrain.KillDamage || IsBoss || !LanternwightBrain.Shelters(transform.position) || LanternwightBrain.Shelters(attackerPosition)) return dealt;
            return dealt * LanternTaken;
        }
    }
}
