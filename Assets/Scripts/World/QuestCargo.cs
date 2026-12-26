using Deepbound.Art;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public class QuestCargo : Carryable
    {
        public readonly NetworkVariable<byte> Giver = new NetworkVariable<byte>();

        public FolkId Who => (FolkId)Giver.Value;
        private Light lamp;
        private Transform beacon;

        public static QuestCargo Of(FolkId who)
        {
            foreach (var c in All) if (c is QuestCargo q && q.Who == who) return q;
            return null;
        }

        public static string NameOf(FolkId who) => who switch
        {
            FolkId.Hobb => "Hobb's father's hammer",
            FolkId.Silas => "a dead merchant's strongbox",
            FolkId.Marta => "a cask of Deepcellar Black",
            FolkId.Vey => "a bolt of deep silk",
            FolkId.Corwin => "Corwin's coach lamp",
            FolkId.Aldric => "Saint Ossa's reliquary",
            FolkId.Brann => "the squad's standard",
            _ => "a singing stone",
        };

        public static string TitleOf(FolkId who) => who switch
        {
            FolkId.Hobb => "The Father's Hammer",
            FolkId.Silas => "The Dead Man's Strongbox",
            FolkId.Marta => "The Last Deepcellar Black",
            FolkId.Vey => "The Deep Silk",
            FolkId.Corwin => "The Coach Lamp",
            FolkId.Aldric => "The Bones of Saint Ossa",
            FolkId.Brann => "The Lost Standard",
            _ => "The Singing Stone",
        };

        public override string ItemName => NameOf(Who);
        public override float CarrySpeed => Who switch
        {
            FolkId.Hobb => 0.55f, FolkId.Silas => 0.62f, FolkId.Marta => 0.62f, FolkId.Ysolde => 0.68f, FolkId.Aldric => 0.75f, FolkId.Vey => 0.85f, FolkId.Brann => 0.85f, _ => 0.95f,
        };
        public override Color MarkerColor => new Color(0.95f, 0.8f, 0.45f);
        protected override Vector3 HoldOffset => Who switch
        {
            FolkId.Corwin => new Vector3(-0.42f, 0.85f, 0.7f),
            FolkId.Hobb => new Vector3(-0.35f, 0.8f, 0.55f),
            FolkId.Brann => new Vector3(-0.5f, 0.85f, 0.55f),
            _ => new Vector3(0f, 0.95f, 0.5f),
        };
        protected override CarryKind Carry => Who == FolkId.Corwin || Who == FolkId.Hobb || Who == FolkId.Brann ? CarryKind.Hand : CarryKind.Shoulder;
        protected override Vector3 GripAt => Vector3.up * (Who switch { FolkId.Corwin => 0.66f, FolkId.Hobb => 0.78f, _ => 1.05f });

        protected override bool DeliversAtWaystone => false;
        protected override string CarryText => "Pick up " + ItemName + "  (" + UI.Dialogue.NameOf(Who) + "'s quest)";
        public override string CarryingLine => "Carry " + ItemName + " into the guardian's arena  (" + UI.Binds.Live(UI.Bind.Use) + " sets it down)";

        protected override void ServerDelivered(NetworkObject carrier, DungeonLayout layout) { }

        protected override void VisualTick(bool carried)
        {
            if (beacon != null) beacon.gameObject.SetActive(!carried);
            if (lamp != null) lamp.intensity = 2f + Mathf.Sin(Time.time * 9f) * 0.15f;
        }

        protected override void BuildVisual()
        {
            visual = MeshKit.Pivot(transform, "Cargo", Vector3.zero);
            CampKit.QuestGood(visual, Who);
            if (Who == FolkId.Corwin)
            {
                lamp = new GameObject("CoachLampLight").AddComponent<Light>();
                lamp.transform.SetParent(visual, false);
                lamp.transform.localPosition = new Vector3(0f, 0.3f, 0f);
                lamp.type = LightType.Point;
                lamp.color = new Color(1f, 0.74f, 0.42f);
                lamp.range = 9f;
                lamp.shadows = LightShadows.None;
            }
            beacon = PropKit.Glow(visual, "Beacon", MeshKit.Cylinder(0.02f, 0.06f, 3.2f, 6), new Color(1f, 0.8f, 0.45f) * 0.45f, new Vector3(0f, 0.5f, 0f)).transform;
        }

        protected override void Update()
        {
            base.Update();
            if (!IsServer || !IsSpawned) return;
            var arena = DungeonDirector.Layout?.BossRoom;
            if (arena != null && arena.Contains(transform.position, 0.5f)) DungeonDirector.Instance.ServerCargoDelivered(this);
        }
    }
}
