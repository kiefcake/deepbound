using System.Collections.Generic;
using Deepbound.Enemies;
using Deepbound.Loot;
using UnityEngine;

namespace Deepbound.World
{
    public partial class DungeonDirector
    {
        public int LockedCoffers { get; private set; }

        private void AssignKeys(DungeonLayout layout)
        {
            LockedCoffers = 0;
            if (TestMode || InPit || Practice.Value || layout.Depth < 0) return;

            var coffers = new List<Chest>();
            foreach (var i in Interactable.All)
            {
                if (!(i is Chest c) || c.Mimic.Value || c.Opened.Value || c.Lock.Value != 0) continue;
                var room = layout.RoomAt(c.transform.position);
                if (room != null && room.Kind != RoomKind.Boss && room.Feature != RoomFeature.Vault) coffers.Add(c);
            }

            var carriers = new List<EnemyBrain>();
            foreach (var e in EnemyBrain.All)
            {
                if (e == null || e.IsDead || e is BossBrain || e is HoarderBrain || e is MimicBrain || e.Disguised || e.CarriedKey.Value != 0) continue;
                if (layout.RoomAt(e.transform.position)?.Kind == RoomKind.Combat) carriers.Add(e);
            }

            foreach (var kind in Curios.KeysFor(layout.Depth))
            {
                if (coffers.Count == 0 || carriers.Count == 0) break;
                var coffer = coffers[Random.Range(0, coffers.Count)];
                coffers.Remove(coffer);
                var carrier = PickCarrier(carriers, coffer.transform.position, kind);
                carriers.Remove(carrier);
                coffer.ServerSetLock(kind);
                carrier.ServerGiveKey(kind);
                LockedCoffers++;
            }
        }

        private static EnemyBrain PickCarrier(List<EnemyBrain> carriers, Vector3 coffer, KeyKind kind)
        {
            int Rank(EnemyBrain e) => e.IsChampion ? 2 : e.Elite.Value ? 1 : 0;
            int want = kind == KeyKind.Bone ? 0 : 1;
            EnemyBrain best = null;
            float bestScore = float.MinValue;
            foreach (var e in carriers)
            {
                float score = Mathf.Min(Rank(e), 2) * 40f * (Rank(e) >= want ? 1f : 0.25f) + Vector3.Distance(e.transform.position, coffer) + Random.Range(0f, 12f);
                if (score > bestScore) { bestScore = score; best = e; }
            }
            return best;
        }

        public Chest ServerDebugChest(Vector3 at, Quaternion rot)
        {
            if (chestPrefab == null) return null;
            var obj = Spawn(chestPrefab, at, rot);
            spawned.Add(obj);
            var chest = obj.GetComponent<Chest>();
            chest.SetLootPrefab(lootPrefab);
            return chest;
        }

        public bool ServerPayTallyman(float seconds)
        {
            if (!IsServer || InLobby || Layout == null || Floor.Value.y < 0) return false;
            double t = NetworkManager.ServerTime.Time - FloorBegan.Value;
            if (TallyStage.Value == 2)
            {
                DismissTally();
                TallyArriveAfter.Value = (float)t + seconds;
                TallyStage.Value = (byte)(seconds > TallyBellLead ? 0 : 1);
            }
            else
            {
                TallyArriveAfter.Value += seconds;
                if (TallyStage.Value == 1 && t < TallyWarnSeconds) TallyStage.Value = 0;
            }
            return true;
        }
    }
}
