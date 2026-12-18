using Deepbound.Art;
using Deepbound.Loot;
using UnityEngine;

namespace Deepbound.World
{
    public partial class SideShrine
    {
        public const int HoardBase = 12, HoardPerTier = 6, HoardPiles = 5;
        public const float HoardPerGift = 2f;

        public int Hoard => HoardBase + HoardPerTier * Tier + Mathf.RoundToInt(Coins.Value * BeggarPrice * HoardPerGift);
        public int BeggarsBlown { get; private set; }
        public int HoardDropped { get; private set; }

        public static void ServerBlast(Vector3 at, float radius)
        {
            for (int i = All.Count - 1; i >= 0; i--)
            {
                var s = All[i];
                if (s == null || !s.IsServer || s.Type.Value != Kind.Beggar || s.Spent.Value) continue;
                if (Vector3.Distance(s.transform.position, at) <= radius + 0.6f) s.ServerBlowUp();
            }
        }

        private void ServerBlowUp()
        {
            int hoard = Hoard;
            Spent.Value = true;
            BeggarsBlown++;
            var d = DungeonDirector.Instance;
            int each = Mathf.Max(1, hoard / HoardPiles);
            for (int i = 0; i < HoardPiles; i++)
            {
                var spot = transform.position + Quaternion.Euler(0f, i * 360f / HoardPiles + Random.Range(-20f, 20f), 0f) * Vector3.forward * Random.Range(0.9f, 1.8f) + Vector3.up * 0.4f;
                if (d != null && d.ServerDropLootGet(spot, LootKind.Gold, each, fixedSum: true) != null) HoardDropped += each;
            }
            HoardFxRpc(hoard);
        }

        [Unity.Netcode.Rpc(Unity.Netcode.SendTo.ClientsAndHost)]
        private void HoardFxRpc(int hoard)
        {
            var at = transform.position + Vector3.up * 0.7f;
            Sfx.Play(Sound.Coins, at, 1f, 0.7f);
            Sfx.Play(Sound.Coins, at, 0.8f, 1.2f);
            Vfx.Embers(at, 30, new Color(1f, 0.82f, 0.35f), 7f, 0.05f, 0.9f);
            Vfx.Flash(at, new Color(1f, 0.75f, 0.35f), 5f, 6f, 0.4f);
            FxSprite.Scorch(transform.position, 1.1f);
            UI.GameHud.ShowCombo(at + Vector3.up * 0.6f, hoard + " gold hoarded", new Color(1f, 0.85f, 0.45f));
        }

        private void BuildBeggar(Transform vis)
        {
            var rag = MeshKit.Part(vis, "BeggarRag", MeshKit.Box(new Vector3(1.5f, 0.03f, 1.1f)), Mat.Cloth, new Vector3(0f, 0.015f, 0.05f), new Vector3(0f, 6f, 0f));
            ArtLibrary.Tint(rag.GetComponent<Renderer>(), new Color(0.3f, 0.24f, 0.18f));
            var patch = MeshKit.Part(vis, "BeggarPatch", MeshKit.Box(new Vector3(0.34f, 0.035f, 0.28f)), Mat.Cloth, new Vector3(0.48f, 0.02f, 0.32f), new Vector3(0f, -14f, 0f));
            ArtLibrary.Tint(patch.GetComponent<Renderer>(), new Color(0.42f, 0.2f, 0.16f));

            var cloak = new Color(0.24f, 0.2f, 0.16f);
            var legs = MeshKit.Part(vis, "BeggarLegs", MeshKit.Box(new Vector3(0.62f, 0.16f, 0.34f)), Mat.Cloth, new Vector3(0f, 0.09f, 0.24f));
            ArtLibrary.Tint(legs.GetComponent<Renderer>(), cloak * 0.85f);
            foreach (float x in new[] { -0.2f, 0.2f })
            {
                var foot = MeshKit.Part(vis, "BeggarFoot", MeshKit.Box(new Vector3(0.11f, 0.08f, 0.2f)), Mat.Leather, new Vector3(x, 0.05f, 0.44f), new Vector3(0f, x * 60f, 0f));
                ArtLibrary.Tint(foot.GetComponent<Renderer>(), new Color(0.2f, 0.15f, 0.1f));
            }

            var body = MeshKit.Part(vis, "BeggarBody", MeshKit.Lathe("beggarCloak", new[] { new Vector2(0.4f, 0f), new Vector2(0.38f, 0.22f), new Vector2(0.3f, 0.5f), new Vector2(0.24f, 0.64f), new Vector2(0.16f, 0.72f), new Vector2(0f, 0.74f) }, 10), Mat.Cloth, new Vector3(0f, 0f, -0.04f), new Vector3(16f, 0f, 0f));
            ArtLibrary.Tint(body.GetComponent<Renderer>(), cloak);
            var hump = MeshKit.Part(vis, "BeggarHump", MeshKit.Ball(0.22f, 8, 6), Mat.Cloth, new Vector3(0f, 0.58f, -0.16f), default, new Vector3(1.2f, 0.85f, 1f));
            ArtLibrary.Tint(hump.GetComponent<Renderer>(), cloak * 0.92f);

            var headAt = new Vector3(0f, 0.74f, 0.12f);
            var hood = MeshKit.Part(vis, "BeggarHood", MeshKit.Lathe("beggarHood", new[] { new Vector2(0.17f, 0f), new Vector2(0.18f, 0.1f), new Vector2(0.15f, 0.2f), new Vector2(0.08f, 0.27f), new Vector2(0f, 0.29f) }, 10, true, 290f), Mat.Cloth, headAt + new Vector3(0f, -0.06f, -0.02f), new Vector3(18f, 180f - 145f, 0f));
            ArtLibrary.Tint(hood.GetComponent<Renderer>(), cloak * 1.08f);
            var face = MeshKit.Part(vis, "BeggarFace", MeshKit.Ball(0.11f, 8, 6), Mat.Dark, headAt + new Vector3(0f, 0.02f, 0.02f));
            ArtLibrary.Tint(face.GetComponent<Renderer>(), new Color(0.36f, 0.27f, 0.22f));
            var nose = MeshKit.Part(vis, "BeggarNose", MeshKit.Box(new Vector3(0.035f, 0.06f, 0.05f)), Mat.Dark, headAt + new Vector3(0f, 0.01f, 0.12f), new Vector3(-12f, 0f, 0f));
            ArtLibrary.Tint(nose.GetComponent<Renderer>(), new Color(0.42f, 0.3f, 0.25f));
            foreach (float x in new[] { -0.038f, 0.038f })
            {
                var eye = MeshKit.Part(vis, "BeggarEye", MeshKit.Ball(0.014f, 5, 3), Mat.Glow, headAt + new Vector3(x, 0.045f, 0.1f));
                ArtLibrary.SetGlow(eye.GetComponent<Renderer>(), new Color(1f, 0.8f, 0.45f) * 0.8f);
            }
            var beard = MeshKit.Part(vis, "BeggarBeard", MeshKit.Lathe("beggarBeard", new[] { new Vector2(0f, -0.16f), new Vector2(0.05f, -0.12f), new Vector2(0.09f, -0.04f), new Vector2(0.1f, 0.02f), new Vector2(0f, 0.03f) }, 8), Mat.Cloth, headAt + new Vector3(0f, -0.04f, 0.07f), new Vector3(14f, 0f, 0f));
            ArtLibrary.Tint(beard.GetComponent<Renderer>(), new Color(0.62f, 0.6f, 0.56f));

            foreach (float side in new[] { -1f, 1f })
            {
                var arm = MeshKit.Part(vis, "BeggarArm", MeshKit.Cylinder(0.065f, 0.055f, 0.36f, 6), Mat.Cloth, new Vector3(side * 0.22f, 0.5f, 0.06f), new Vector3(64f, 0f, side * -22f));
                ArtLibrary.Tint(arm.GetComponent<Renderer>(), cloak * 0.95f);
                var hand = MeshKit.Part(vis, "BeggarHand", MeshKit.Ball(0.05f, 6, 4), Mat.Dark, new Vector3(side * 0.12f, 0.26f, 0.42f));
                ArtLibrary.Tint(hand.GetComponent<Renderer>(), new Color(0.4f, 0.3f, 0.24f));
            }

            MeshKit.Part(vis, "BeggarBowl", MeshKit.Lathe("bowl", new[] { new Vector2(0f, 0f), new Vector2(0.14f, 0.02f), new Vector2(0.17f, 0.09f) }, 10, false), Mat.Wood, new Vector3(0f, 0.2f, 0.5f));
            gem = MeshKit.Pivot(vis, "BeggarCoin", new Vector3(0.03f, 0.24f, 0.5f));
            MeshKit.Part(gem, "Coin", MeshKit.Cylinder(0.035f, 0.035f, 0.01f, 10), Mat.Gold, Vector3.zero);

            var staff = MeshKit.Part(vis, "BeggarStaff", MeshKit.Cylinder(0.025f, 0.02f, 1.45f, 6), Mat.Wood, new Vector3(-0.52f, 0f, -0.1f), new Vector3(-8f, 0f, 14f));
            ArtLibrary.Tint(staff.GetComponent<Renderer>(), new Color(0.36f, 0.26f, 0.16f));
            var bundle = MeshKit.Part(vis, "BeggarBundle", MeshKit.Ball(0.2f, 8, 6), Mat.Cloth, new Vector3(0.56f, 0.16f, -0.18f), default, new Vector3(1f, 0.8f, 0.9f));
            ArtLibrary.Tint(bundle.GetComponent<Renderer>(), new Color(0.34f, 0.3f, 0.22f));
            var knot = MeshKit.Part(vis, "BeggarKnot", MeshKit.Ball(0.06f, 6, 4), Mat.Cloth, new Vector3(0.56f, 0.33f, -0.18f));
            ArtLibrary.Tint(knot.GetComponent<Renderer>(), new Color(0.34f, 0.3f, 0.22f));
            var cup = MeshKit.Part(vis, "BeggarCup", MeshKit.Cylinder(0.05f, 0.06f, 0.1f, 8), Mat.Steel, new Vector3(0.4f, 0.03f, 0.48f), new Vector3(0f, 0f, 78f));
            ArtLibrary.Tint(cup.GetComponent<Renderer>(), new Color(0.5f, 0.48f, 0.44f));
        }
    }
}
