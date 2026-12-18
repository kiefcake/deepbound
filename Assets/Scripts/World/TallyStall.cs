using System.Collections.Generic;
using Deepbound.Art;
using Deepbound.Player;
using Deepbound.Progression;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public class TallyStall : Interactable
    {
        public const float CounterTop = 1.05f, Spacing = 0.62f;
        private static readonly Color Coat = new Color(0.13f, 0.15f, 0.13f), Linen = new Color(0.5f, 0.44f, 0.34f), Green = new Color(0.45f, 1f, 0.55f);

        public static TallyStall Instance { get; private set; }

        private readonly List<int> goods = new List<int>();
        private readonly List<Transform> displays = new List<Transform>();

        public override float Range => 2.6f;

        public IReadOnlyList<int> Goods => goods;

        public static int Price(int trinket) => Cosmetics.Trinkets[trinket].Gold;

        private void Awake()
        {
            for (int i = 1; i < Cosmetics.Trinkets.Length; i++)
                if (Cosmetics.Trinkets[i].Merch) goods.Add(i);
        }

        public Vector3 DisplayPoint(int slot) => transform.TransformPoint(new Vector3((slot - (goods.Count - 1) * 0.5f) * Spacing, CounterTop + 0.12f, -0.35f));

        public int Aimed()
        {
            var cam = ViewCamera.Current;
            if (cam == null || goods.Count == 0) return goods.Count > 0 ? goods[0] : 0;
            int best = 0;
            float bestAngle = float.MaxValue;
            for (int s = 0; s < goods.Count; s++)
            {
                float a = Vector3.Angle(cam.transform.forward, DisplayPoint(s) - cam.transform.position);
                if (a < bestAngle) { bestAngle = a; best = s; }
            }
            return goods[best];
        }

        public override string Prompt(PlayerProgress who)
        {
            if (!DungeonDirector.InLobby || goods.Count == 0) return null;
            int t = Aimed();
            var item = Cosmetics.Trinkets[t];
            if (Cosmetics.Owns(Cosmetics.Kind.Trinket, t))
                return NetworkPlayer.Local != null && NetworkPlayer.Local.TrinketCos.Value == t ? item.Name + "  -  wearing" : "Wear the " + item.Name;
            return "Buy the " + item.Name + "  -  " + item.Gold + " gold" + (who != null && who.Gold.Value < item.Gold ? "  (you have " + who.Gold.Value + ")" : "");
        }

        protected override void ServerUse(PlayerProgress who) { }

        public override void LocalUse(NetworkObject user)
        {
            int t = Aimed();
            if (t <= 0) return;
            if (Cosmetics.Owns(Cosmetics.Kind.Trinket, t)) WearLocal(t);
            else BuyRpc(user, t);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void BuyRpc(NetworkObjectReference user, int trinket)
        {
            if (!user.TryGet(out var obj) || !obj.TryGetComponent<PlayerProgress>(out var who)) return;
            ServerBuy(who, trinket);
        }

        public bool ServerBuy(PlayerProgress who, int trinket)
        {
            if (!goods.Contains(trinket) || Vector3.Distance(who.transform.position, transform.position) > Range + 1f) return false;
            if (!who.ServerSpendGold(Price(trinket))) { DeniedRpc(RpcTarget.Single(who.OwnerClientId, RpcTargetUse.Temp)); return false; }
            SoldRpc(who.NetworkObject, trinket);
            return true;
        }

        [Rpc(SendTo.SpecifiedInParams)]
        private void DeniedRpc(RpcParams p = default) => UI.GameHud.Feed("Not enough gold", new Color(0.9f, 0.6f, 0.5f));

        [Rpc(SendTo.ClientsAndHost)]
        private void SoldRpc(NetworkObjectReference buyer, int trinket)
        {
            if (!buyer.TryGet(out var obj)) return;
            int slot = goods.IndexOf(trinket);
            var at = slot >= 0 ? DisplayPoint(slot) : transform.position + Vector3.up * CounterTop;
            Sfx.Play(Sound.Purchase, at, 0.8f, 0.9f);
            Sfx.Play(Sound.Coins, at, 0.6f, 1.1f);
            Vfx.Embers(at, 10, Green, 1.6f, 0.03f, 0.6f);
            if (NetworkManager == null || obj.OwnerClientId != NetworkManager.LocalClientId) return;
            Cosmetics.Grant(Cosmetics.Kind.Trinket, trinket);
            WearLocal(trinket);
            UI.GameHud.Feed("Bought the " + Cosmetics.Trinkets[trinket].Name, new Color(0.6f, 1f, 0.7f));
        }

        private static void WearLocal(int trinket)
        {
            var me = NetworkPlayer.Local;
            if (me == null || !Cosmetics.Wear(Cosmetics.Kind.Trinket, trinket)) return;
            me.CosmeticSlot(Cosmetics.Kind.Trinket).Value = (byte)trinket;
            Sfx.Play2D(Sound.Purchase, 0.5f);
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            Instance = this;
            BuildGoods();
            BuildEffigy();
        }

        public override void OnNetworkDespawn()
        {
            if (Instance == this) Instance = null;
            base.OnNetworkDespawn();
        }

        private void BuildGoods()
        {
            for (int s = 0; s < goods.Count; s++)
            {
                var local = transform.InverseTransformPoint(DisplayPoint(s));
                var foot = local - Vector3.up * 0.12f;
                MeshKit.Part(transform, "Stand", MeshKit.Cylinder(0.11f, 0.13f, 0.03f, 10), Mat.Wood, foot);
                MeshKit.Part(transform, "StandRod", MeshKit.Cylinder(0.012f, 0.012f, 0.55f, 5), Mat.Steel, foot);
                MeshKit.Part(transform, "StandArm", MeshKit.Box(new Vector3(0.18f, 0.014f, 0.014f)), Mat.Steel, foot + Vector3.up * 0.55f);
                var slotKind = TrinketArt.SlotOf(goods[s]);
                var (scale, height, drop) = slotKind == TrinketArt.Slot.Back ? (1f, -0.12f, 0f) : slotKind == TrinketArt.Slot.Chest ? (1.8f, 0.56f, -0.2f) : (3.2f, 0.56f, 0f);
                var show = MeshKit.Pivot(transform, "Display", foot + Vector3.up * height);
                show.localScale = Vector3.one * scale;
                TrinketArt.Build(MeshKit.Pivot(show, "Mount", new Vector3(0f, drop, 0f)), goods[s]);
                displays.Add(show);
                var tag = MeshKit.Part(transform, "PriceTag", MeshKit.Box(new Vector3(0.12f, 0.07f, 0.005f)), Mat.Cloth, foot + new Vector3(0.12f, 0.06f, 0.14f), new Vector3(-30f, 0f, 0f));
                ArtLibrary.Tint(tag.GetComponent<Renderer>(), new Color(0.85f, 0.79f, 0.62f));
            }
        }

        private void BuildEffigy()
        {
            var e = MeshKit.Pivot(transform, "Effigy", new Vector3(1.45f, 0f, -0.55f), new Vector3(0f, -20f, 0f));
            MeshKit.Part(e, "Post", MeshKit.Cylinder(0.04f, 0.035f, 1.5f, 6), Mat.Wood, Vector3.zero);
            MeshKit.Part(e, "Foot", MeshKit.Cylinder(0.22f, 0.25f, 0.06f, 8), Mat.Wood, Vector3.zero);
            var coat = MeshKit.Part(e, "Coat", MeshKit.Lathe("effigyCoat", new[]
            {
                new Vector2(0.3f, 0f), new Vector2(0.26f, 0.3f), new Vector2(0.2f, 0.75f), new Vector2(0.17f, 0.95f), new Vector2(0f, 0.97f),
            }, 10), Mat.Cloth, new Vector3(0f, 0.55f, 0f));
            ArtLibrary.Tint(coat.GetComponent<Renderer>(), Coat);
            var sash = MeshKit.Part(e, "Sash", MeshKit.Cylinder(0.215f, 0.21f, 0.07f, 10), Mat.Cloth, new Vector3(0f, 1.15f, 0f));
            ArtLibrary.Tint(sash.GetComponent<Renderer>(), new Color(0.32f, 0.08f, 0.08f));
            MeshKit.Part(e, "Arms", MeshKit.Box(new Vector3(0.75f, 0.07f, 0.07f)), Mat.Wood, new Vector3(0f, 1.38f, 0f));
            MeshKit.Part(e, "Skull", MeshKit.Ball(0.13f, 10, 8), Mat.Bone, new Vector3(0f, 1.67f, 0f), default, new Vector3(0.9f, 1.1f, 0.95f));
            foreach (float s in new[] { -1f, 1f })
            {
                MeshKit.Part(e, "Socket", MeshKit.Ball(0.032f, 6, 4), Mat.Dark, new Vector3(s * 0.045f, 1.69f, 0.1f));
                var eye = MeshKit.Part(e, "Eye", MeshKit.Ball(0.012f, 5, 3), Mat.Glow, new Vector3(s * 0.045f, 1.69f, 0.12f));
                ArtLibrary.SetGlow(eye.GetComponent<Renderer>(), Green * 1.6f);
            }
            var turban = MeshKit.Part(e, "Turban", MeshKit.Lathe("effigyTurban", new[]
            {
                new Vector2(0.13f, 0f), new Vector2(0.16f, 0.05f), new Vector2(0.165f, 0.11f), new Vector2(0.13f, 0.17f), new Vector2(0.05f, 0.21f), new Vector2(0f, 0.215f),
            }, 12), Mat.Cloth, new Vector3(0f, 1.72f, -0.01f));
            ArtLibrary.Tint(turban.GetComponent<Renderer>(), Linen);
            MeshKit.Part(e, "Jewel", MeshKit.Ball(0.022f, 6, 4), Mat.Gold, new Vector3(0f, 1.8f, 0.16f));
            var beard = MeshKit.Part(e, "Beard", MeshKit.Cylinder(0.075f, 0.01f, 0.28f, 7), Mat.Cloth, new Vector3(0f, 1.6f, 0.07f), new Vector3(170f, 0f, 0f), new Vector3(1f, 1f, 0.6f));
            ArtLibrary.Tint(beard.GetComponent<Renderer>(), new Color(0.6f, 0.58f, 0.52f));
            var lamp = MeshKit.Pivot(e, "Lantern", new Vector3(0.36f, 1.36f, 0f));
            MeshKit.Part(lamp, "Chain", MeshKit.Box(new Vector3(0.01f, 0.16f, 0.01f)), Mat.Steel, new Vector3(0f, -0.08f, 0f));
            MeshKit.Part(lamp, "Cap", MeshKit.Cylinder(0.07f, 0.02f, 0.05f, 6), Mat.Steel, new Vector3(0f, -0.2f, 0f));
            var glass = MeshKit.Part(lamp, "Glass", MeshKit.Cylinder(0.05f, 0.05f, 0.14f, 6), Mat.Glow, new Vector3(0f, -0.34f, 0f));
            ArtLibrary.SetGlow(glass.GetComponent<Renderer>(), Green * 1.3f);
            glass.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            MeshKit.Part(lamp, "Base", MeshKit.Cylinder(0.07f, 0.07f, 0.03f, 6), Mat.Steel, new Vector3(0f, -0.37f, 0f));
            var light = new GameObject("TallyLight").AddComponent<Light>();
            light.transform.SetParent(lamp, false);
            light.transform.localPosition = new Vector3(0f, -0.27f, 0f);
            light.type = LightType.Point;
            light.color = Green;
            light.range = 3.5f;
            light.intensity = 0.9f;
            light.shadows = LightShadows.None;
            MeshKit.MergeParts(e);
        }

        private void Update()
        {
            float t = Time.time;
            for (int i = 0; i < displays.Count; i++)
                if (displays[i] != null) displays[i].localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 0.6f + i * 1.7f) * 35f, 0f);
        }
    }
}
