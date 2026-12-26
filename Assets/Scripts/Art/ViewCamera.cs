using UnityEngine;

namespace Deepbound.Art
{
    public static class ViewCamera
    {
        // Set only by the camp tour, so folk and distance effects answer to its camera instead of the parked player's.
        public static Camera Override { get; set; }

        public static Camera Current
        {
            get
            {
                if (Override != null) return Override;
                var local = Player.NetworkPlayer.Local;
                if (local != null && local.Camera != null && local.Camera.enabled) return local.Camera;
                return Camera.main;
            }
        }
    }
}
