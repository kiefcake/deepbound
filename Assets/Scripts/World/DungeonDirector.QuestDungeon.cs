using System.Collections.Generic;
using System.Linq;
using Deepbound.Combat;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace Deepbound.World
{
    public partial class DungeonDirector
    {
        [SerializeField] private NetworkObject questCargoPrefab;

        private readonly Dictionary<ulong, FolkId> marks = new Dictionary<ulong, FolkId>();

        public static string MarkName(FolkId who) => who switch
        {
            FolkId.Silas => "Gilt-Tooth Morrow",
            FolkId.Hobb => "The Ironeater",
            FolkId.Aldric => "The Unshriven",
            FolkId.Vey => "The Moth-Mother",
            FolkId.Corwin => "The Highwayman",
            FolkId.Brann => "Corporal Vane, Deserter",
            FolkId.Ysolde => "The Glyph-Eater",
            _ => "The Cellar King",
        };

        private static string MarkInSentence(FolkId who) => MarkName(who).StartsWith("The ") ? "the " + MarkName(who).Substring(4) : MarkName(who);

        private static string MarkKind(FolkId who) => who switch
        {
            FolkId.Silas => "skeleton",
            FolkId.Hobb => "brute",
            FolkId.Aldric => "necromancer",
            FolkId.Vey => "wraith",
            FolkId.Corwin => "archer",
            FolkId.Brann => "shieldbearer",
            FolkId.Ysolde => "hexer",
            _ => "ghoul",
        };

        public void ServerCargoDelivered(QuestCargo cargo)
        {
            CargoSafeRpc(cargo.transform.position);
            Fulfil(Contract.Cargo, cargo.Who);
            cargo.NetworkObject.Despawn();
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void CargoSafeRpc(Vector3 at)
        {
            Art.Sfx.Play(Art.Sound.Relic, at + Vector3.up, 0.7f, 1.1f);
            Art.Vfx.Ring(at + Vector3.up * 0.05f, 1.2f, new Color(1f, 0.85f, 0.45f), 0.5f);
        }

        // Where the map points for each open quest: the object itself once it has left its room, or the room the quest waits in.
        public static IEnumerable<Vector3> QuestPlaces(DungeonLayout layout)
        {
            var d = Instance;
            if (d == null || InLobby) yield break;
            foreach (var q in d.Quests)
            {
                if (q.Status != ContractStatus.Active || q.Room < 0 || q.Room >= layout.Rooms.Count) continue;
                var cargo = q.Contract == Contract.Cargo ? QuestCargo.Of(q.Who) : null;
                yield return cargo != null && !layout.Rooms[q.Room].Contains(cargo.transform.position) ? cargo.transform.position : layout.Rooms[q.Room].Center;
            }
        }

        private void QuestSettleOnAscent()
        {
            for (int i = 0; i < Quests.Count; i++)
            {
                var q = Quests[i];
                if (q.Status != ContractStatus.Active) continue;
                q.State = (byte)ContractStatus.Lapsed;
                Quests[i] = q;
            }
            for (int i = Carryable.All.Count - 1; i >= 0; i--)
                if (Carryable.All[i] is QuestCargo c && c.IsSpawned) c.NetworkObject.Despawn();
        }

        private List<DungeonLayout.Room> FarRooms(DungeonLayout layout)
        {
            var start = layout.Rooms.Find(r => r.Kind == RoomKind.Start);
            var list = layout.Rooms.FindAll(r => (r.Kind == RoomKind.Side || r.Kind == RoomKind.Combat) && !IsAmbushRoom(r) && r.Feature != RoomFeature.Vault);
            var from = start != null ? start.Center : Vector3.zero;
            list.Sort((a, b) => (b.Center - from).sqrMagnitude.CompareTo((a.Center - from).sqrMagnitude));
            return list;
        }

        private static Vector3 OnNav(Vector3 p) => NavMesh.SamplePosition(p, out var hit, 4f, NavMesh.AllAreas) ? hit.position : p;

        private void SpawnQuestObjects()
        {
            marks.Clear();
            var layout = Layout;
            if (layout == null) return;
            var rooms = FarRooms(layout);
            if (rooms.Count == 0) return;
            var fights = rooms.FindAll(r => r.Kind == RoomKind.Combat);
            var rng = new System.Random(layout.Seed ^ 0x51ed);
            int placed = 0;
            for (int i = 0; i < Quests.Count; i++)
            {
                var q = Quests[i];
                if (q.Status != ContractStatus.Active) continue;
                var pool = q.Contract == Contract.Mark && fights.Count > 0 ? fights : rooms;
                var room = pool[Mathf.Min(placed++, pool.Count - 1)];
                if (q.Contract == Contract.Cargo) ServerPlaceCargo(q.Who, room, rng);
                else if (!ServerPlaceMark(q.Who, room)) continue;
                q.Room = (short)layout.Rooms.IndexOf(room);
                Quests[i] = q;
            }
        }

        private void ServerPlaceCargo(FolkId who, DungeonLayout.Room room, System.Random rng)
        {
            var at = OnNav(room.Kind == RoomKind.Side ? room.Center + new Vector3(0.6f, 0f, 0.6f) : WallSpot(room, rng));
            var obj = Instantiate(questCargoPrefab, at, Quaternion.Euler(0f, rng.Next(360), 0f));
            obj.GetComponent<QuestCargo>().Giver.Value = (byte)who;
            obj.Spawn(destroyWithScene: true);
        }

        private bool ServerPlaceMark(FolkId who, DungeonLayout.Room room)
        {
            var brain = ServerDebugSpawn(MarkKind(who), OnNav(room.Center), true, calm: true);
            if (brain == null) return false;
            brain.ServerMakeChampion();
            brain.Title.Value = MarkName(who);
            if (seating) Occupancy.Resettle(brain, room);
            var h = brain.GetComponent<Health>();
            h.ServerSetMax(h.Max.Value * 1.3f, refill: true);
            marks[brain.NetworkObjectId] = who;
            return true;
        }

        private void QuestMarkKilled(Health target)
        {
            if (!marks.TryGetValue(target.NetworkObjectId, out var who)) return;
            marks.Remove(target.NetworkObjectId);
            Fulfil(Contract.Mark, who);
        }

        public System.Collections.IEnumerator ServerDebugQuestDungeon(System.Action<bool, string> done)
        {
            // The floor may already hold a quest of the same giver, and a second hammer would be taken for this one.
            QuestSettleOnAscent();
            Quests.Clear();
            yield return null;
            uint done0 = QuestsDone.Value;
            foreach (var (kind, who) in new[] { (Contract.Cargo, FolkId.Hobb), (Contract.Mark, FolkId.Brann), (Contract.Cargo, FolkId.Aldric) })
                Quests.Add(new QuestSlot { Kind = (byte)kind, Giver = (byte)who, State = (byte)ContractStatus.Active, Room = QuestSlot.NoRoom });
            SpawnQuestObjects();
            yield return null;
            var hammer = QuestCargo.Of(FolkId.Hobb);
            var mark = NetworkManager.SpawnManager.SpawnedObjects.Values.FirstOrDefault(o => marks.TryGetValue(o.NetworkObjectId, out var who) && who == FolkId.Brann);
            var places = new List<Vector3>(QuestPlaces(Layout));
            bool placed = hammer != null && QuestCargo.Of(FolkId.Aldric) != null && mark != null && places.Count == 3;
            string why = "cargo " + (hammer != null) + ", mark " + (mark != null) + ", on the map " + places.Count + "/3";
            bool delivered = false, killed = false, free = false;
            if (placed)
            {
                hammer.ServerDrop(Layout.BossRoom.Center);
                yield return null;
                yield return null;
                delivered = Quests[0].Status == ContractStatus.Fulfilled && QuestCargo.Of(FolkId.Hobb) == null;
                var health = mark.GetComponent<Health>();
                for (int strike = 0; strike < 4 && Quests[1].Status == ContractStatus.Active; strike++)
                {
                    if (health != null && health.IsAlive) health.ServerDamage(1e6f, health.transform.position);
                    yield return new WaitForSeconds(0.8f);
                }
                killed = Quests[1].Status == ContractStatus.Fulfilled;
                int favour = Favour(FolkId.Aldric);
                QuestSettleOnAscent();
                yield return null;
                free = Quests[2].Status == ContractStatus.Lapsed && Favour(FolkId.Aldric) == favour && QuestCargo.Of(FolkId.Aldric) == null;
            }
            Quests.Clear();
            QuestsDone.Value = done0;
            done(delivered && killed && free, why + ", delivered in the arena " + delivered + ", mark killed " + killed + (killed || !placed ? "" : " (" + (mark == null ? "gone" : mark.name + " alive " + mark.GetComponent<Health>().IsAlive) + ", still marked " + marks.ContainsValue(FolkId.Brann) + ")") + ", unfinished costs nothing " + free);
        }
    }
}
