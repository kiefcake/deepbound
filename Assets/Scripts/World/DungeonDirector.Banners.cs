using Deepbound.Enemies;
using UnityEngine;

namespace Deepbound.World
{
    public partial class DungeonDirector
    {
        public Breakable ServerSpawnWarBanner(Vector3 at, StandardBearerBrain bearer)
        {
            if (!IsServer || breakablePrefab == null) return null;
            var obj = Instantiate(breakablePrefab, at, Quaternion.identity);
            var banner = obj.GetComponent<Breakable>();
            banner.Type.Value = Breakable.Kind.WarBanner;
            banner.BannerBearer = bearer;
            obj.Spawn(destroyWithScene: true);
            return banner;
        }
    }
}
