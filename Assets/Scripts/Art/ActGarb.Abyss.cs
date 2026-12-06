using UnityEngine;
using static Deepbound.Art.Dressing;

namespace Deepbound.Art
{
    public static partial class ActGarb
    {
        private static void Abyss(HumanoidRig rig, CharacterArt.SkeletonKind kind)
        {
            switch (kind)
            {
                case CharacterArt.SkeletonKind.Warrior: SeerWarrior(rig); break;
                case CharacterArt.SkeletonKind.Archer: CyclopsArcher(rig); break;
                case CharacterArt.SkeletonKind.Ghoul: ManyEyedGhoul(rig); break;
                case CharacterArt.SkeletonKind.Brute: CrystalBrute(rig); break;
                case CharacterArt.SkeletonKind.Shieldbearer: RiftShieldbearer(rig); break;
                case CharacterArt.SkeletonKind.Necromancer: HaloNecromancer(rig); break;
            }
        }

        private static void SeerWarrior(HumanoidRig rig)
        {
            Bones(rig, VoidBone);
            BareHead(rig);
            StripKit(rig);
            var hat = Hat(rig);
            for (int i = 0; i < 7; i++)
            {
                float a = i * 360f / 7f, size = i == 0 ? 1.5f : 0.8f + (i % 3) * 0.25f;
                var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                Shard(hat, new Vector3(0f, 0.2f, -0.01f) + dir * 0.1f, new Vector3(dir.z * -12f, 0f, dir.x * 12f), size, i % 2 == 0);
            }
            Wear(hat, Ring(0.11f, 0.014f), Mat.Obsidian, VoidShell, new Vector3(0f, 0.2f, -0.01f));
            Wear(hat, MeshKit.Ball(0.036f, 8, 6), Mat.Leather, VoidSkin, new Vector3(0f, 0.205f, 0.112f), default, new Vector3(1.3f, 1f, 0.6f));
            Glow(hat, MeshKit.Ball(0.026f, 8, 6), VoidFire, new Vector3(0f, 0.205f, 0.128f), default, new Vector3(1.2f, 0.9f, 0.6f));
            Wear(hat, MeshKit.Ball(0.009f, 5, 3), Mat.Dark, Pitch, new Vector3(0f, 0.205f, 0.142f), default, new Vector3(0.6f, 1.6f, 0.6f));

            var t = rig.Torso;
            Tendril(t, new Vector3(-0.1f, 0.6f, -0.14f), new Vector3(-0.5f, 0.8f, -0.6f), Vector3.forward, -18f, 6, 0.55f, 0.035f);
            Tendril(t, new Vector3(0.1f, 0.6f, -0.14f), new Vector3(0.5f, 0.8f, -0.6f), Vector3.forward, 18f, 6, 0.55f, 0.035f);
            Tendril(t, new Vector3(-0.06f, 0.4f, -0.15f), new Vector3(-0.3f, -0.2f, -1f), Vector3.right, 16f, 5, 0.45f, 0.03f);
            Tendril(t, new Vector3(0.07f, 0.35f, -0.15f), new Vector3(0.3f, -0.3f, -1f), Vector3.right, 16f, 5, 0.4f, 0.028f);
            Wear(t, MeshKit.Ball(0.07f, 10, 8), Mat.Leather, VoidSkin, new Vector3(0f, 0.5f, -0.14f), default, new Vector3(1.3f, 1f, 0.7f));

            var grip = Grip(rig);
            if (grip == null) return;
            Rod(grip, new Vector3(0f, -0.14f, 0f), new Vector3(0f, 0.06f, 0f), 0.02f, 0.02f, Mat.Leather, VoidSkin, 6);
            Wear(grip, MeshKit.Box(new Vector3(0.18f, 0.035f, 0.05f)), Mat.Obsidian, VoidShell, new Vector3(0f, 0.07f, 0f), new Vector3(0f, 0f, 8f));
            var y = 0.1f;
            for (int k = 0; k < 5; k++)
            {
                float len = 0.2f - k * 0.015f, w = 0.1f - k * 0.012f, jag = (k % 2 == 0 ? 1f : -1f) * 0.018f;
                Wear(grip, MeshKit.Box(new Vector3(w, len, 0.02f)), Mat.Obsidian, VoidShell, new Vector3(jag, y + len * 0.5f, 0f), new Vector3(0f, 0f, jag * 300f));
                Wear(grip, Cone("garbJag", 0.02f, 0.06f), Mat.Obsidian, VoidShell, new Vector3(jag * 2f + Mathf.Sign(jag) * w * 0.5f, y + len * 0.6f, 0f), new Vector3(0f, 0f, -Mathf.Sign(jag) * 70f));
                y += len * 0.92f;
            }
            Wear(grip, Cone("garbJagTip", 0.04f, 0.16f), Mat.Obsidian, VoidShell, new Vector3(0f, y, 0f));
            Glow(grip, MeshKit.Box(new Vector3(0.012f, y - 0.12f, 0.024f)), VoidFire * 0.8f, new Vector3(0f, (y + 0.12f) * 0.5f, 0f));
        }

        private static void CyclopsArcher(HumanoidRig rig)
        {
            Bones(rig, VoidBone);
            BareHead(rig);
            StripKit(rig);
            var t = rig.Torso;
            Recolour(t, new Color(0.16f, 0.11f, 0.22f), "Mantle");
            var h = rig.Head;
            Wear(h, MeshKit.Box(new Vector3(0.17f, 0.06f, 0.03f)), Mat.Bone, VoidBone, new Vector3(0f, 0.128f, 0.112f));
            Wear(h, MeshKit.Ball(0.058f, 10, 8), Mat.Dark, Pitch, new Vector3(0f, 0.145f, 0.11f), default, new Vector3(1f, 1f, 0.6f));
            Wear(h, Ring(0.058f, 0.012f), Mat.Bone, VoidBone * 0.85f, new Vector3(0f, 0.145f, 0.122f), new Vector3(90f, 0f, 0f));
            Eyes(rig, new Vector3(-0.004f, 0.145f, 0.13f), new Vector3(0.004f, 0.145f, 0.13f), 2.8f);
            var hat = Hat(rig);
            var spines = new[] { new Vector3(0f, 0.3f, -0.03f), new Vector3(0f, 0.28f, -0.09f), new Vector3(0f, 0.24f, -0.14f), new Vector3(0f, 0.17f, -0.17f) };
            for (int k = 0; k < spines.Length; k++)
                Wear(hat, SpineMesh, Mat.Obsidian, VoidShell, spines[k], new Vector3(-40f - k * 20f, 0f, 0f), Vector3.one * (1.5f - k * 0.2f));

            for (int i = 0; i < 5; i++)
                Shard(t, new Vector3(0.1f + (i % 3) * 0.03f, 0.5f + (i / 3) * 0.05f, -0.2f + (i % 2) * 0.02f), new Vector3(-20f + i * 6f, 0f, 22f + (i - 2) * 6f), 1.2f + (i % 2) * 0.4f, i % 2 == 0);
            Strap(t, new Vector3(-0.17f, 0.58f, 0.12f), new Vector3(0.16f, 0.06f, 0.16f), 0.035f, 0.012f, Mat.Leather, VoidSkin);

            var bow = Bow(rig);
            if (bow == null) return;
            const float radius = 0.52f, step = 13f;
            Vector3 Along(float deg) => new Vector3(Mathf.Sin(deg * 0.11f) * 0.02f, Mathf.Sin(deg * Mathf.Deg2Rad) * radius, -(1f - Mathf.Cos(deg * Mathf.Deg2Rad)) * radius);
            for (int i = -4; i < 4; i++)
            {
                float a = i * step, b = (i + 1) * step, rad = 0.028f - Mathf.Abs(i + 0.5f) * 0.004f;
                Rod(bow, Along(a), Along(b), rad, rad * 0.9f, Mat.Leather, VoidSkin, 6);
                Wear(bow, MeshKit.Ball(rad * 1.3f, 6, 4), Mat.Leather, VoidSkin * 1.15f, Along(a));
            }
            foreach (float s in Sides)
            {
                var end = Along(s * 4f * step);
                var curl = end + new Vector3(0f, s * 0.05f, 0.06f);
                Rod(bow, end, curl, 0.014f, 0.006f, Mat.Leather, VoidSkin, 5);
                Glow(bow, MeshKit.Ball(0.014f, 6, 4), VoidFire, curl);
            }
            Glow(bow, MeshKit.Ball(0.03f, 8, 6), VoidFire, new Vector3(0f, 0f, 0.03f), default, new Vector3(1f, 1f, 0.6f));
            var top = Along(4f * step);
            Glow(bow, MeshKit.Box(new Vector3(0.005f, top.y * 2f, 0.005f)), VoidFire * 0.6f, new Vector3(0f, 0f, top.z));
        }

        private static void ManyEyedGhoul(HumanoidRig rig)
        {
            Skin(rig, new Color(0.5f, 0.46f, 0.58f), new Color(0.22f, 0.18f, 0.3f), new Color(0.16f, 0.12f, 0.22f));
            BareHead(rig);
            var h = rig.Head;
            var jaw = h.Find("JawHinge");
            if (jaw != null)
            {
                Wear(jaw, MeshKit.Box(new Vector3(0.012f, 0.05f, 0.13f)), Mat.Dark, Pitch, new Vector3(0f, -0.04f, 0.06f));
                foreach (float x in Sides)
                {
                    var root = new Vector3(x * 0.07f, -0.04f, 0.06f);
                    var mid = root + new Vector3(x * 0.1f, -0.1f, 0.1f);
                    var tip = mid + new Vector3(-x * 0.06f, -0.05f, 0.12f);
                    Rod(jaw, root, mid, 0.03f, 0.022f, Mat.Bone, new Color(0.62f, 0.58f, 0.7f), 5);
                    Rod(jaw, mid, tip, 0.022f, 0.006f, Mat.Bone, new Color(0.62f, 0.58f, 0.7f), 5);
                    for (int k = 0; k < 3; k++)
                        Wear(jaw, Cone("garbFang", 0.008f, 0.03f), Mat.Bone, Linen, Vector3.Lerp(root, mid, k / 3f) + new Vector3(-x * 0.012f, 0.01f, 0f), new Vector3(0f, 0f, x * 90f));
                }
            }
            var hat = Hat(rig);
            var eyes = new[] { new Vector3(0.07f, 0.22f, 0.09f), new Vector3(-0.065f, 0.24f, 0.08f), new Vector3(0f, 0.27f, 0.05f), new Vector3(0.11f, 0.16f, 0.07f), new Vector3(-0.11f, 0.17f, 0.08f), new Vector3(0.05f, 0.28f, -0.04f), new Vector3(-0.03f, 0.2f, 0.12f), new Vector3(0.09f, 0.08f, 0.1f), new Vector3(-0.09f, 0.09f, 0.1f) };
            for (int i = 0; i < eyes.Length; i++)
            {
                float size = 0.022f + (i % 3) * 0.008f;
                Wear(hat, MeshKit.Ball(size * 1.4f, 6, 4), Mat.Leather, VoidSkin, eyes[i], default, new Vector3(1f, 1f, 0.6f));
                Glow(hat, MeshKit.Ball(size, 6, 4), VoidFire, eyes[i] + eyes[i].normalized * size * 0.6f);
            }

            var t = rig.Torso;
            Strip(t, "SpineKnob");
            for (int k = 0; k < 7; k++)
            {
                float y = 0.66f - k * 0.08f;
                Wear(t, SpineMesh, Mat.Obsidian, VoidShell, new Vector3(0f, y, -0.24f + k * 0.012f), new Vector3(-55f + k * 4f, 0f, 0f), Vector3.one * (2.8f - Mathf.Abs(k - 2) * 0.35f));
            }
            foreach (float side in Sides)
                for (int k = 0; k < 3; k++)
                {
                    var at = new Vector3(side * (0.14f + k * 0.03f), 0.6f - k * 0.04f, -0.08f - k * 0.03f);
                    Wear(t, MeshKit.Ball(0.022f, 6, 4), Mat.Leather, VoidSkin, at, default, new Vector3(1f, 1f, 0.6f));
                    Glow(t, MeshKit.Ball(0.014f, 6, 4), VoidFire, at + new Vector3(side * 0.008f, 0.008f, -0.01f));
                }
            foreach (float side in Sides)
                for (int k = 0; k < 3; k++)
                    Wear(t, SpineMesh, Mat.Obsidian, VoidShell, new Vector3(side * (0.13f + k * 0.04f), 0.64f - k * 0.02f, -0.04f), new Vector3(-10f, 0f, -side * (20f + k * 18f)), Vector3.one * (2.2f - k * 0.4f));
            Tendril(t, new Vector3(0f, 0.3f, 0.14f), new Vector3(0.2f, -1f, 0.4f), Vector3.right, -12f, 4, 0.3f, 0.02f);
        }

        private static void CrystalBrute(HumanoidRig rig)
        {
            Bones(rig, VoidBone);
            var hat = Hat(rig);
            foreach (float side in Sides) Horn(hat, new Vector3(side * 0.1f, 0.2f, -0.02f), side, 0.055f, 6, 1.4f);
            var t = rig.Torso;
            Glow(t, MeshKit.Ball(0.07f, 10, 8), VoidFire, new Vector3(0f, 0.4f, 0f));
            var back = new[] { (new Vector3(-0.12f, 0.52f, -0.16f), new Vector3(-45f, 0f, 30f), 3.4f), (new Vector3(0.1f, 0.55f, -0.15f), new Vector3(-40f, 0f, -25f), 3f), (new Vector3(0f, 0.45f, -0.16f), new Vector3(-60f, 0f, 0f), 3.8f),
                (new Vector3(-0.08f, 0.32f, -0.15f), new Vector3(-75f, 0f, 30f), 2.2f), (new Vector3(0.12f, 0.3f, -0.14f), new Vector3(-70f, 0f, -40f), 2.6f), (new Vector3(0.02f, 0.64f, -0.12f), new Vector3(-20f, 0f, -10f), 2f),
                (new Vector3(-0.17f, 0.62f, -0.1f), new Vector3(-15f, 0f, 45f), 1.8f), (new Vector3(0.18f, 0.64f, -0.1f), new Vector3(-15f, 0f, -45f), 1.6f) };
            for (int i = 0; i < back.Length; i++) Shard(t, back[i].Item1, back[i].Item2, back[i].Item3, i % 3 == 1);
            foreach (float side in Sides)
            {
                var arm = Arm(rig, side);
                Strip(arm, "Spike0", "Spike1", "Spike2");
                for (int k = 0; k < 3; k++)
                    Shard(arm, new Vector3(side * 0.07f, 0.08f, -0.05f + k * 0.05f), new Vector3(0f, 0f, -side * (30f + k * 12f)), 1.4f - k * 0.2f, k == 1);
            }

            var grip = Grip(rig);
            if (grip == null) return;
            Rod(grip, new Vector3(0f, -0.3f, 0f), new Vector3(0f, 0.72f, 0f), 0.035f, 0.04f, Mat.Obsidian, VoidShell, 6);
            Wear(grip, MeshKit.Ball(0.13f, 8, 6), Mat.Obsidian, VoidShell, new Vector3(0f, 0.84f, 0f), default, new Vector3(1f, 1.3f, 1f));
            for (int i = 0; i < 11; i++)
            {
                float a = i * 137.5f, up = i < 3 ? 15f : 40f + (i % 4) * 18f;
                var dir = Quaternion.Euler(0f, a, 0f) * Quaternion.Euler(up, 0f, 0f) * Vector3.up;
                Shard(grip, new Vector3(0f, 0.86f, 0f) + dir * 0.07f, Quaternion.FromToRotation(Vector3.up, dir).eulerAngles, i < 3 ? 2.4f : 1.4f + (i % 3) * 0.3f, i % 3 == 0);
            }
        }

        private static void RiftShieldbearer(HumanoidRig rig)
        {
            Bones(rig, VoidBone);
            BareHead(rig);
            var h = rig.Head;
            Wear(h, MeshKit.Lathe("garbVoidHelm", new[] { new Vector2(0.165f, 0.15f), new Vector2(0.155f, 0.22f), new Vector2(0.1f, 0.28f), new Vector2(0f, 0.3f) }, 10), Mat.Obsidian, VoidShell, Vector3.zero, default, new Vector3(0.95f, 1f, 1.08f));
            foreach (float x in Sides)
                Wear(h, MeshKit.Box(new Vector3(0.04f, 0.14f, 0.12f)), Mat.Obsidian, VoidShell, new Vector3(x * 0.15f, 0.08f, 0.04f), new Vector3(0f, 0f, x * 6f));
            Wear(h, Cone("garbNasal", 0.022f, 0.12f), Mat.Obsidian, VoidShell, new Vector3(0f, 0.16f, 0.16f), new Vector3(180f, 0f, 0f));
            var hat = Hat(rig);
            foreach (float side in Sides) Horn(hat, new Vector3(side * 0.13f, 0.22f, 0f), side, 0.045f, 6, 1f);

            var shield = Shield(rig);
            if (shield != null)
            {
                var slabs = new[] { (new Vector3(-0.12f, 0.12f, 0f), new Vector3(0.36f, 0.86f, 0.07f), 4f), (new Vector3(0.14f, -0.04f, 0.01f), new Vector3(0.32f, 0.92f, 0.08f), -5f), (new Vector3(0f, -0.42f, 0.005f), new Vector3(0.54f, 0.3f, 0.06f), 2f) };
                foreach (var (at, size, tilt) in slabs)
                    Wear(shield, MeshKit.Box(size), Mat.Obsidian, VoidShell, at, new Vector3(0f, 0f, tilt));
                var crack = new[] { new Vector3(-0.1f, 0.5f, 0.05f), new Vector3(0.02f, 0.26f, 0.05f), new Vector3(-0.05f, 0.04f, 0.05f), new Vector3(0.07f, -0.22f, 0.05f), new Vector3(-0.01f, -0.5f, 0.05f) };
                for (int k = 1; k < crack.Length; k++)
                {
                    var d = crack[k] - crack[k - 1];
                    Glow(shield, MeshKit.Box(new Vector3(0.03f, d.magnitude + 0.02f, 0.01f)), VoidFire * 0.9f, (crack[k] + crack[k - 1]) * 0.5f, Quaternion.FromToRotation(Vector3.up, d.normalized).eulerAngles);
                }
                Shard(shield, new Vector3(-0.2f, 0.55f, 0f), new Vector3(0f, 0f, 18f), 2.2f, false);
                Shard(shield, new Vector3(-0.04f, 0.58f, 0.01f), new Vector3(4f, 0f, -4f), 2.8f, true);
                Shard(shield, new Vector3(0.18f, 0.48f, 0f), new Vector3(0f, 0f, -24f), 2f, false);
                foreach (float x in Sides)
                    for (int k = 0; k < 3; k++)
                        Shard(shield, new Vector3(x * 0.3f, 0.3f - k * 0.3f, 0f), new Vector3(0f, 0f, -x * (75f + k * 8f)), 1.3f, false);
            }

            var grip = Grip(rig);
            if (grip == null) return;
            Rod(grip, new Vector3(0f, -0.6f, 0f), new Vector3(0f, 0.72f, 0f), 0.022f, 0.026f, Mat.Obsidian, VoidShell, 6);
            Wear(grip, MeshKit.Lathe("garbVamplate", new[] { new Vector2(0.03f, -0.04f), new Vector2(0.11f, 0.02f), new Vector2(0.03f, 0.08f) }, 8), Mat.Obsidian, VoidShell, new Vector3(0f, 0.1f, 0f));
            Glow(grip, MeshKit.Lathe("garbLance", new[] { new Vector2(0.05f, 0f), new Vector2(0.045f, 0.2f), new Vector2(0.02f, 0.85f), new Vector2(0f, 1f) }, 4), VoidFire * 0.6f, new Vector3(0f, 0.7f, 0f));
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f + 45f;
                Shard(grip, new Vector3(0f, 0.74f + i * 0.08f, 0f) + Quaternion.Euler(0f, a, 0f) * Vector3.forward * 0.045f, new Vector3(0f, a, -30f), 1f, false);
            }
        }

        private static void HaloNecromancer(HumanoidRig rig)
        {
            Bones(rig, VoidBone);
            Robes(rig, new Color(0.12f, 0.08f, 0.2f), new Color(0.1f, 0.07f, 0.16f), new Color(0.06f, 0.04f, 0.09f));
            BareHead(rig);
            var hat = Hat(rig);
            var halo = MeshKit.Pivot(hat, "BrokenHalo", new Vector3(0f, 0.18f, -0.2f), new Vector3(90f, 0f, 0f));
            Glow(halo, MeshKit.Lathe("garbHaloA", new[] { new Vector2(0.22f, -0.01f), new Vector2(0.24f, 0f), new Vector2(0.22f, 0.01f) }, 20, false, 250f), VoidFire * 0.6f, Vector3.zero, new Vector3(0f, 20f, 0f));
            Wear(halo, MeshKit.Lathe("garbHaloB", new[] { new Vector2(0.29f, -0.012f), new Vector2(0.31f, 0f), new Vector2(0.29f, 0.012f) }, 20, false, 200f), Mat.Gold, VoidShell * 2f, Vector3.zero, new Vector3(8f, 170f, 0f));
            for (int i = 0; i < 4; i++)
            {
                float a = (285f + i * 18f) * Mathf.Deg2Rad;
                Glow(halo, MeshKit.Box(new Vector3(0.03f, 0.012f, 0.012f)), VoidFire * 0.5f, new Vector3(Mathf.Sin(a) * (0.24f + i * 0.012f), (i % 2) * 0.03f, Mathf.Cos(a) * (0.24f + i * 0.012f)), new Vector3(0f, a * Mathf.Rad2Deg, i * 30f));
            }
            for (int i = 0; i < 5; i++)
            {
                float a = (i - 2) * 30f;
                var root = new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * 0.09f, 0.24f, -0.02f + Mathf.Cos(a * Mathf.Deg2Rad) * 0.03f);
                var mid = root + new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * 0.07f, 0.12f + (i % 2) * 0.05f, 0.02f);
                var end = mid + new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * 0.03f, 0.07f, 0.05f);
                Rod(hat, root, mid, 0.016f, 0.012f, Mat.Leather, VoidSkin, 5);
                Rod(hat, mid, end, 0.012f, 0.009f, Mat.Leather, VoidSkin, 5);
                Eyeball(hat, end, 0.032f);
            }
            Glow(hat, MeshKit.Ball(0.024f, 6, 4), VoidFire, new Vector3(0f, 0.205f, 0.13f), default, new Vector3(1f, 0.7f, 0.6f));
            foreach (float side in Sides)
            {
                var arm = Arm(rig, side);
                Tendril(arm, new Vector3(0f, -0.4f, 0.02f), new Vector3(side * 0.3f, -1f, 0.2f), Vector3.forward, side * 14f, 4, 0.3f, 0.018f);
            }

            var grip = Grip(rig, "Orb");
            if (grip == null) return;
            Rod(grip, new Vector3(0f, -1.3f, 0f), new Vector3(0f, 0.8f, 0f), 0.026f, 0.022f, Mat.Obsidian, VoidShell, 6);
            for (int i = 0; i < 3; i++)
            {
                var dir = Quaternion.Euler(0f, i * 120f, 0f) * Vector3.forward;
                Rod(grip, new Vector3(0f, 0.78f, 0f), new Vector3(0f, 0.92f, 0f) + dir * 0.11f, 0.016f, 0.012f, Mat.Obsidian, VoidShell, 5);
                Rod(grip, new Vector3(0f, 0.92f, 0f) + dir * 0.11f, new Vector3(0f, 1.08f, 0f) + dir * 0.07f, 0.012f, 0.004f, Mat.Obsidian, VoidShell, 5);
            }
            var eye = MeshKit.Pivot(grip, "FloatingEye", new Vector3(0f, 1f, 0f), new Vector3(-90f, 0f, 0f));
            Eyeball(eye, Vector3.zero, 0.075f);
            var orb = grip.Find("Orb");
            if (orb != null)
            {
                orb.localPosition = new Vector3(0f, 1.06f, 0f);
                orb.localScale = Vector3.one * 0.3f;
            }
        }

        private static void Eyeball(Transform p, Vector3 at, float size)
        {
            Wear(p, MeshKit.Ball(size, 10, 8), Mat.Bone, new Color(0.9f, 0.87f, 0.84f), at);
            Glow(p, MeshKit.Ball(size * 0.5f, 8, 6), VoidFire, at + new Vector3(0f, 0f, size * 0.62f), default, new Vector3(1f, 1f, 0.5f));
            Wear(p, MeshKit.Ball(size * 0.22f, 6, 4), Mat.Dark, Pitch, at + new Vector3(0f, 0f, size * 0.86f), default, new Vector3(0.7f, 1.4f, 0.4f));
        }

        private static void Horn(Transform p, Vector3 at, float side, float radius, int segments, float length)
        {
            var joint = MeshKit.Pivot(p, "GarbHorn", at, new Vector3(-20f, 0f, -side * 55f));
            float seg = 0.075f * length, rad = radius;
            for (int k = 0; k < segments; k++)
            {
                Wear(joint, MeshKit.Cylinder(rad, rad * 0.82f, seg + 0.01f, 6), Mat.Obsidian, VoidShell * (1f + k * 0.06f), Vector3.zero);
                joint = MeshKit.Pivot(joint, "GarbHornJoint", Vector3.up * seg, new Vector3(-8f, 0f, side * 15f));
                rad *= 0.82f;
            }
            Wear(joint, Cone("garbHornTip", rad, 0.06f, 6), Mat.Obsidian, VoidShell, Vector3.zero);
        }
    }
}
