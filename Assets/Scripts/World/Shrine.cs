using Deepbound.Art;
using Deepbound.Progression;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public class Shrine : Interactable
    {
        private Renderer sigil;

        private readonly Renderer[] relicGems = new Renderer[2];
        private float nextRelicCheck;
        private float pulse;

        public override float Range => 2.6f;

        private static int Seed => DungeonDirector.Instance != null ? DungeonDirector.Instance.Floor.Value.x : 0;

        public override string Prompt(PlayerProgress who)
        {
            return null;
        }

        protected override void ServerUse(PlayerProgress who) { }

        private void Update()
        {
            if (Time.time >= nextRelicCheck && relicGems[0] != null)
            {
                nextRelicCheck = Time.time + 1f;
                int n = 0;
                if (World.DungeonDirector.InLobby)
                    foreach (var it in Shop.For(NetworkManager.Singleton != null ? NetworkManager.Singleton.LocalClientId : 0, Shop.Vendor.Shrine))
                        if (it.Kind == Shop.ItemKind.Relic && n < 2)
                        {
                            ArtLibrary.SetGlow(relicGems[n], Loot.Relics.GemColor((Loot.Relic)(int)it.Amount) * (1.3f + Mathf.Sin(Time.time * 2f + n) * 0.2f));
                            n++;
                        }
                for (int i = n; i < 2; i++) ArtLibrary.SetGlow(relicGems[i], Color.black);
            }
            pulse = Mathf.MoveTowards(pulse, 0f, Time.deltaTime * 0.6f);
            if (sigil != null) ArtLibrary.SetGlow(sigil, new Color(1f, 0.85f, 0.5f) * (0.9f + 0.3f * Mathf.Sin(Time.time * 1.5f) + pulse * 1.5f));
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            var stone = new Color(0.78f, 0.75f, 0.7f);
            var dark = stone * 0.72f;
            var gilt = PropKit.Brass;
            PropKit.Block(transform, "Step", new Vector3(1.95f, 0.1f, 1.1f), Mat.StoneWall, dark, Vector3.up * 0.05f, default, 0.02f);
            PropKit.Block(transform, "Altar", new Vector3(1.6f, 0.8f, 0.8f), Mat.StoneWall, stone, Vector3.up * 0.5f, default, 0.02f);
            PropKit.Block(transform, "AltarTop", new Vector3(1.78f, 0.1f, 0.94f), Mat.StoneWall, stone * 1.05f, Vector3.up * 0.95f, default, 0.025f);
            foreach (var f in new[] { 0f, 90f, 180f, 270f })
            {
                var q = Quaternion.Euler(0f, f, 0f);
                float half = f % 180f == 0f ? 0.4f : 0.8f, len = f % 180f == 0f ? 1.6f : 0.8f;
                PropKit.Moulding(transform, "Plinth", q * new Vector3(0f, 0.1f, half - 0.06f), q, len + 0.1f, 0.1f, 0.1f, Mat.StoneWall, dark * 1.1f);
                PropKit.Moulding(transform, "Corbel", q * new Vector3(0f, 0.9f, half - 0.05f), q * Quaternion.Euler(0f, 0f, 180f), len + 0.06f, 0.09f, 0.08f, Mat.StoneWall, dark * 1.1f);
            }
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 0.5f;
                PropKit.Put(transform, "Arch", PropKit.Extrude("shrineNiche", PropKit.Segment(0.17f, 90f, 10, 0f), 0.03f), Mat.Dark, PropKit.Soot * 2f, new Vector3(x, 0.68f, 0.4f), new Vector3(0f, 90f, 0f));
                PropKit.Block(transform, "Niche", new Vector3(0.34f, 0.36f, 0.03f), Mat.Dark, PropKit.Soot * 2f, new Vector3(x, 0.5f, 0.4f), default, 0.004f);
                PropKit.Put(transform, "ArchRim", PropKit.Arc(0.17f, 0.2f, -90f, 90f, 0.04f, 12), Mat.StoneWall, stone * 1.08f, new Vector3(x, 0.68f, 0.41f), new Vector3(0f, 90f, 0f));
            }
            foreach (float x in new[] { -0.75f, -0.25f, 0.25f, 0.75f })
            {
                PropKit.Put(transform, "Colonnette", ItemKit.Tube(0.03f, 0.03f, 0.52f, 8), Mat.StoneWall, stone * 1.1f, new Vector3(x, 0.15f, 0.42f));
                PropKit.Block(transform, "Capital", new Vector3(0.09f, 0.05f, 0.06f), Mat.StoneWall, stone * 1.1f, new Vector3(x, 0.69f, 0.42f), default, 0.01f);
            }
            var velvet = new Color(0.5f, 0.1f, 0.12f);
            PropKit.Block(transform, "AltarCloth", new Vector3(1.82f, 0.012f, 0.6f), Mat.Cloth, velvet, new Vector3(0f, 1.006f, 0f), default, 0.004f);
            PropKit.Block(transform, "AltarCloth", new Vector3(0.62f, 0.46f, 0.012f), Mat.Cloth, velvet, new Vector3(0f, 0.78f, 0.476f), default, 0.004f);
            PropKit.Block(transform, "ClothTrim", new Vector3(0.64f, 0.035f, 0.016f), Mat.Gold, gilt, new Vector3(0f, 0.56f, 0.478f), default, 0.004f);
            foreach (float x in new[] { -0.3f, 0.3f }) PropKit.Block(transform, "ClothTrim", new Vector3(0.025f, 0.46f, 0.016f), Mat.Gold, gilt, new Vector3(x, 0.78f, 0.478f), default, 0.004f);
            PropKit.Put(transform, "ClothCross", PropKit.Bevel(new Vector3(0.04f, 0.2f, 0.01f), 0.003f), Mat.Gold, gilt, new Vector3(0f, 0.8f, 0.485f));
            PropKit.Put(transform, "ClothCross", PropKit.Bevel(new Vector3(0.13f, 0.04f, 0.01f), 0.003f), Mat.Gold, gilt, new Vector3(0f, 0.84f, 0.485f));
            for (int i = 0; i < 7; i++) ItemKit.Tassel(transform, "Fringe" + i, new Vector3(-0.27f + i * 0.09f, 0.55f, 0.484f), 0.07f, gilt * 0.9f, gilt);

            PropKit.Block(transform, "Plinth", new Vector3(0.9f, 0.42f, 0.7f), Mat.StoneWall, stone, new Vector3(0f, 0.29f, -1f), default, 0.02f);
            PropKit.Block(transform, "PlinthCap", new Vector3(0.98f, 0.08f, 0.78f), Mat.StoneWall, stone * 1.05f, new Vector3(0f, 0.54f, -1f), default, 0.02f);
            PropKit.Block(transform, "PlinthFoot", new Vector3(0.98f, 0.1f, 0.78f), Mat.StoneWall, dark, new Vector3(0f, 0.05f, -1f), default, 0.02f);
            var saint = stone * 1.08f;
            PropKit.Put(transform, "Saint", ItemKit.Lathe("saintRobe", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.34f, 0f), new Vector2(0.33f, 0.06f), new Vector2(0.27f, 0.5f), new Vector2(0.24f, 0.95f), new Vector2(0.25f, 1.25f), new Vector2(0.27f, 1.42f), new Vector2(0.2f, 1.56f), new Vector2(0.08f, 1.62f), new Vector2(0f, 1.62f),
            }, 12), Mat.StoneWall, saint, new Vector3(0f, 0.58f, -1f), Vector3.zero, new Vector3(1f, 1f, 0.78f));
            for (int i = 0; i < 5; i++)
            {
                float x = (i - 2) * 0.09f;
                PropKit.Put(transform, "Fold", ItemKit.Tube(0.022f, 0.014f, 0.9f, 6), Mat.StoneWall, saint * 0.95f, new Vector3(x, 0.6f, -1f + 0.2f - Mathf.Abs(x) * 0.35f), new Vector3(-3f, 0f, x * 18f));
            }
            PropKit.Put(transform, "Neck", ItemKit.Tube(0.06f, 0.055f, 0.1f, 8), Mat.StoneWall, saint, new Vector3(0f, 2.18f, -1.0f));
            PropKit.Put(transform, "Head", ItemKit.Orb(0.11f, 14, 10), Mat.StoneWall, saint, new Vector3(0f, 2.36f, -0.99f), new Vector3(12f, 0f, 0f), new Vector3(0.9f, 1.08f, 0.96f));
            PropKit.Put(transform, "Hood", ItemKit.Lathe("saintHood", new[] { new Vector2(0.18f, -0.14f), new Vector2(0.16f, 0.02f), new Vector2(0.14f, 0.12f), new Vector2(0.08f, 0.19f), new Vector2(0f, 0.21f) }, 10, true, 250f),
                Mat.StoneWall, saint * 0.97f, new Vector3(0f, 2.33f, -1.01f), new Vector3(14f, 180f - 125f, 0f));
            foreach (float sx in new[] { -1f, 1f })
            {
                PropKit.Bar(transform, "Arm", new Vector3(sx * 0.22f, 1.96f, -1f), new Vector3(sx * 0.12f, 1.72f, -0.82f), 0.09f, Mat.StoneWall, saint * 0.96f);
                PropKit.Bar(transform, "Arm", new Vector3(sx * 0.12f, 1.72f, -0.82f), new Vector3(sx * 0.03f, 1.84f, -0.74f), 0.075f, Mat.StoneWall, saint * 0.96f);
            }
            PropKit.Put(transform, "Hands", ItemKit.Orb(0.055f, 12, 8), Mat.StoneWall, saint, new Vector3(0f, 1.89f, -0.72f), new Vector3(-20f, 0f, 0f), new Vector3(0.75f, 1.35f, 0.6f));
            sigil = MeshKit.Part(MeshKit.Pivot(transform, "HaloMount", new Vector3(0f, 2.5f, -1.12f)), "Halo", ItemKit.Torus(0.3f, 0.018f, 40, 8), Mat.Glow, Vector3.zero, new Vector3(90f, 0f, 0f)).GetComponent<Renderer>();
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f * Mathf.Deg2Rad;
                PropKit.Put(transform, "Ray", PropKit.Bevel(new Vector3(0.016f, i % 2 == 0 ? 0.12f : 0.07f, 0.01f), 0.003f), Mat.Gold, gilt, new Vector3(0f, 2.5f, -1.14f) + new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f) * (0.36f + (i % 2 == 0 ? 0.04f : 0.015f)), new Vector3(0f, 0f, -i * 30f));
            }
            for (int i = 0; i < 5; i++)
            {
                var at = new Vector3(-0.6f + i * 0.3f, 1f, 0.25f - (i % 2) * 0.15f);
                PropKit.Put(transform, "Stick" + i, MeshKit.Lathe("shrineStick", new[] { new Vector2(0f, 0f), new Vector2(0.05f, 0f), new Vector2(0.045f, 0.012f), new Vector2(0.014f, 0.03f), new Vector2(0.012f, 0.07f), new Vector2(0.03f, 0.085f), new Vector2(0.035f, 0.095f), new Vector2(0f, 0.095f) }, 10, false),
                    Mat.Gold, gilt, at);
                var wick = PropKit.Candle(transform, "Candle" + i, at + Vector3.up * 0.095f, 0.1f + (i % 3) * 0.05f, 0.026f, PropKit.Wax, i);
                MeshKit.Part(transform, "Flame" + i, MeshKit.Lathe("candleFlame", new[] { new Vector2(0f, 0f), new Vector2(0.6f, 0.25f), new Vector2(0.55f, 0.6f), new Vector2(0.25f, 1.1f), new Vector2(0f, 1.5f) }, 8, false), Mat.Flame, wick, Vector3.zero, Vector3.one * 0.022f);
            }
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -0.62f : 0.62f;
                PropKit.Block(transform, "Casket" + i, new Vector3(0.22f, 0.12f, 0.15f), Mat.Gold, gilt, new Vector3(x, 1.065f, -0.12f), default, 0.01f);
                PropKit.Put(transform, "CasketLid" + i, PropKit.Extrude("casketRoof", new[] { new Vector2(-0.085f, 0f), new Vector2(0.085f, 0f), new Vector2(0.03f, 0.06f), new Vector2(-0.03f, 0.06f) }, 0.24f), Mat.Gold, gilt * 1.08f, new Vector3(x, 1.125f, -0.12f));
                foreach (float cx in new[] { -0.105f, 0.105f })
                    PropKit.Put(transform, "CasketFinial" + i, ItemKit.Orb(0.016f, 10, 6), Mat.Gold, gilt * 1.15f, new Vector3(x + cx, 1.19f, -0.12f));
                PropKit.Put(transform, "CasketBand" + i, PropKit.Bevel(new Vector3(0.232f, 0.022f, 0.16f), 0.004f), Mat.Gold, gilt * 0.85f, new Vector3(x, 1.03f, -0.12f));
                relicGems[i] = MeshKit.Part(MeshKit.Pivot(transform, "GemMount" + i, new Vector3(x, 1.215f, -0.12f)), "RelicGem" + i, ItemKit.Gem(0.04f, 0.05f, 10), Mat.Glow, Vector3.zero, default, new Vector3(1f, 1.3f, 1f)).GetComponent<Renderer>();
                PropKit.Put(transform, "GemCup" + i, ItemKit.Tube(0.03f, 0.045f, 0.025f, 10), Mat.Gold, gilt, new Vector3(x, 1.182f, -0.12f));
            }
            MeshKit.MergeParts(transform);
            var l = new GameObject("ShrineLight").AddComponent<Light>();
            l.transform.SetParent(transform, false);
            l.transform.localPosition = new Vector3(0f, 1.8f, 0.4f);
            l.type = LightType.Point;
            l.color = new Color(1f, 0.8f, 0.5f);
            l.range = 6f;
            l.intensity = 2f;
        }
    }
}
