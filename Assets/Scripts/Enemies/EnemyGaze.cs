using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Enemies
{
    public enum GazeMode : byte { Ahead = 0, Watch = 1, Point = 2 }

    public enum RestPose : byte { None = 0, Sit = 1, Kneel = 2, Feed = 3, Sleep = 4 }

    public struct EnemyGaze : INetworkSerializeByMemcpy, System.IEquatable<EnemyGaze>
    {
        public ulong On;
        public Vector3 At;
        public sbyte Yaw;
        public GazeMode Mode;

        public const float YawStep = 2f;

        public float YawDegrees => Yaw * YawStep;

        public bool Equals(EnemyGaze o) => Mode == o.Mode && On == o.On && Yaw == o.Yaw && (At - o.At).sqrMagnitude < 0.09f;
    }
}
