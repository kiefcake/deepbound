using Deepbound.Art;
using Deepbound.Progression;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public class BountyNotice : Interactable
    {
        public readonly NetworkVariable<byte> Kind = new NetworkVariable<byte>();
        // The board's face is 0.19 m behind the spot the notice is used from.
        private const float Board = -0.186f;
        private Renderer wax, stamp;
        private bool? hardShown;
        public override float Range => 2.4f;

        public FolkId Giver => (FolkId)Kind.Value;

        public override string Prompt(PlayerProgress who)
        {
            var d = DungeonDirector.Instance;
            if (d == null || !DungeonDirector.InLobby || d.CannotTakeQuest(Giver) != null) return null;
            var q = d.OfferOf(Giver);
            return "Take " + UI.Dialogue.NameOf(Giver) + "'s quest" + (q.Special ? " (SPECIAL)" : "") + ": " + DungeonDirector.QuestTask(q) + "  -  " + DungeonDirector.QuestReward(q);
        }

        protected override void ServerUse(PlayerProgress who) => DungeonDirector.Instance?.ServerTakeQuest(Giver, who.name);

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            var sheet = MeshKit.Pivot(transform, "Sheet", Vector3.forward * Board);
            PropKit.Put(sheet, "Paper", CampKit.NoticeSheet(), Mat.Cloth, new Color(0.86f, 0.8f, 0.64f), Vector3.zero);
            for (int i = 0; i < 5; i++) PropKit.Put(sheet, "Line", CampKit.NoticeLine(0.44f - (i % 2) * 0.1f, 1.82f - i * 0.09f), Mat.Dark, Color.white, Vector3.zero);
            PropKit.Put(sheet, "Pin", PropKit.Rivet(0.025f), Mat.Steel, CampKit.Iron, new Vector3(0f, 1.97f, CampKit.SheetCurl(0f, 1.97f)), new Vector3(90f, 0f, 0f));
            MeshKit.MergeParts(sheet);

            // Outside the merge: both change with the quest.
            var at = new Vector3(0.18f, 1.32f, Board + CampKit.SheetCurl(0.18f, 1.32f));
            var lean = new Vector3(-8f, 0f, 0f);
            wax = PropKit.Put(transform, "Seal", CampKit.WaxSeal(), Mat.Leather, Color.white, at, lean).GetComponent<Renderer>();
            stamp = PropKit.Glow(transform, "Stamp", MeshKit.Lathe("noticeStamp", new[] { new Vector2(0f, 0f), new Vector2(0.03f, 0f), new Vector2(0.026f, 0.005f), new Vector2(0f, 0.007f) }, 4, true), Color.black,
                at + Quaternion.Euler(lean) * Vector3.forward * 0.009f, (Quaternion.Euler(lean) * Quaternion.Euler(90f, 0f, 0f)).eulerAngles);
        }

        private void Update()
        {
            if (stamp == null) return;
            var d = DungeonDirector.Instance;
            bool mine = d != null && d.QuestIndexFrom(Giver) >= 0;
            bool taken = mine || (d != null && d.CannotTakeQuest(Giver) != null);
            bool hard = d != null && DungeonDirector.HardContract(d.OfferOf(Giver).Contract);
            var c = hard ? new Color(0.8f, 0.15f, 0.12f) : new Color(0.85f, 0.6f, 0.2f);
            if (hardShown != hard)
            {
                hardShown = hard;
                ArtLibrary.Tint(wax, c * 0.75f);
            }
            ArtLibrary.SetGlow(stamp, mine ? c * (1.2f + 0.4f * Mathf.Sin(Time.time * 4f)) : taken ? c * 0.15f : c * 0.6f);
        }
    }
}
