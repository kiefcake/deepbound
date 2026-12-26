using System;
using Deepbound.Player;
using Unity.Netcode;

namespace Deepbound.Enemies
{
    // Each disable has its own grace, but none looks at the others: without this a silence can land inside a daze.
    public static class DisableGap
    {
        public const float Seconds = 2f;

        public static bool Silence(PlayerDebuffs who, float seconds) => Free(who, who.SilenceUntil) && who.ServerSilence(seconds);

        public static bool Daze(PlayerDebuffs who, float seconds) => Free(who, who.DazeUntil) && who.ServerDaze(seconds);

        public static bool Confuse(PlayerDebuffs who, float seconds) => Free(who, who.ConfuseUntil) && who.ServerConfuse(seconds);

        public static bool Blind(PlayerDebuffs who, float seconds) => Free(who, who.BlindUntil) && who.ServerBlind(seconds);

        public static bool Root(PlayerDebuffs who, float seconds)
        {
            if (!Free(who, who.RootUntil)) return false;
            who.ServerRoot(seconds);
            return who.Rooted;
        }

        public static bool Free(PlayerDebuffs who, NetworkVariable<double> own = null)
        {
            if (who.Entangled || who.Seized) return false;
            double last = 0;
            foreach (var until in new[] { who.SilenceUntil, who.DazeUntil, who.ConfuseUntil, who.BlindUntil, who.RootUntil })
                if (until != own) last = Math.Max(last, until.Value);
            return last <= 0 || who.NetworkManager.ServerTime.Time >= last + Seconds;
        }
    }
}
