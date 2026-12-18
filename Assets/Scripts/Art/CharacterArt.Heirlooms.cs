using Deepbound.Classes;
using UnityEngine;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        public static Mesh Ring(float radius, float thickness)
        {
            var profile = new Vector2[9];
            for (int i = 0; i < profile.Length; i++)
            {
                float a = i / 8f * Mathf.PI * 2f;
                profile[i] = new Vector2(radius + Mathf.Cos(a) * thickness, Mathf.Sin(a) * thickness);
            }
            return MeshKit.Lathe("ring" + radius.ToString("F3") + "_" + thickness.ToString("F3"), profile, 18, false);
        }

        private static readonly string[] ArmParts = { "Sleeve", "Cuff", "CuffTrim", "Palm", "Finger0", "Finger1", "Finger2", "Finger3", "Gauntlet", "Knuckle0", "Knuckle1", "Knuckle2", "Knuckle3", "Bracer" };

        public static Transform BuildHeirloomProp(ClassId cls, Transform grip, Transform arm, Color teamColor)
        {
            var bench = new GameObject("HeirloomBench").transform;
            var vm = cls switch
            {
                ClassId.Mage => BuildOrreryViewModel(bench, teamColor),
                ClassId.Ranger => BuildRepeaterViewModel(bench, teamColor),
                ClassId.Rogue => BuildFangViewModel(bench, teamColor),
                ClassId.Knight => BuildMaulViewModel(bench, teamColor),
                ClassId.Cleric => BuildCenserViewModel(bench, teamColor),
                ClassId.Flagellant => BuildThornwhipViewModel(bench, teamColor),
                ClassId.PlagueDoctor => BuildBellowsViewModel(bench, teamColor),
                ClassId.Gaoler => BuildGrapnelViewModel(bench, teamColor),
                _ => null,
            };
            if (vm == null)
            {
                Object.Destroy(bench.gameObject);
                return null;
            }
            var prop = vm.SwordPivot;
            foreach (var part in ArmParts)
            {
                var t = prop.Find(part);
                if (t != null) Object.DestroyImmediate(t.gameObject);
            }
            vm.ShowCharges(1f);
            prop.name = "Heirloom";
            prop.SetParent(grip, false);
            prop.localPosition = Vector3.zero;
            prop.localRotation = cls == ClassId.Ranger ? Quaternion.Euler(-90f, 0f, 0f) : Quaternion.identity;
            if (vm.Pendulum != null) vm.Pendulum.rotation = arm.rotation;
            Object.Destroy(bench.gameObject);
            foreach (var r in prop.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return prop;
        }

        public static ViewModel BuildOrreryViewModel(Transform camera, Color teamColor)
        {
            var root = MeshKit.Pivot(camera, "ViewModel", Vector3.zero);
            var robe = Color.Lerp(teamColor, new Color(0.13f, 0.1f, 0.18f), 0.78f);
            robe.a = 1f;
            var glow = Heirlooms.Glow(ClassId.Mage);

            var staffHand = MeshKit.Pivot(root, "StaffHand", new Vector3(0.36f, -0.4f, 0.62f), new Vector3(16f, -8f, -12f));
            CasterArm(staffHand, robe, teamColor, true);

            var shaft = MeshKit.Part(staffHand, "Shaft", MeshKit.Lathe("vmOrreryShaft", new[] { new Vector2(0.022f, -0.9f), new Vector2(0.019f, -0.25f), new Vector2(0.024f, 0.18f), new Vector2(0.017f, 0.34f), new Vector2(0.026f, 0.4f) }, 7), Mat.Wood, Vector3.zero);
            ArtLibrary.Tint(shaft.GetComponent<Renderer>(), new Color(0.2f, 0.13f, 0.11f));
            for (int i = 0; i < 9; i++)
            {
                float a = i * 70f;
                var spiralAt = Quaternion.Euler(0f, a, 0f) * Vector3.forward * 0.022f + Vector3.up * (-0.32f + i * 0.075f);
                MeshKit.Part(staffHand, "Spiral" + i, MeshKit.Box(new Vector3(0.012f, 0.05f, 0.008f)), Mat.Gold, spiralAt, new Vector3(0f, a, 38f));
            }
            MeshKit.Part(staffHand, "Cup", MeshKit.Lathe("vmOrreryCup", new[] { new Vector2(0.014f, 0f), new Vector2(0.042f, 0.035f), new Vector2(0.05f, 0.06f), new Vector2(0.036f, 0.075f) }, 9), Mat.Gold, new Vector3(0f, 0.39f, 0f));

            var crown = new Vector3(0f, 0.53f, 0f);
            var sun = MeshKit.Part(staffHand, "Sun", MeshKit.Ball(0.034f, 10, 8), Mat.Glow, crown);
            ArtLibrary.SetGlow(sun.GetComponent<Renderer>(), glow * 1.5f);

            var armillary = MeshKit.Pivot(staffHand, "Armillary", crown);
            armillary.gameObject.AddComponent<Spin>().DegreesPerSecond = -40f;
            foreach (var tilt in new[] { new Vector3(62f, 0f, 0f), new Vector3(62f, 120f, 0f), new Vector3(62f, 240f, 0f) })
            {
                var t = MeshKit.Pivot(armillary, "Meridian", Vector3.zero, tilt);
                MeshKit.Part(t, "Band", Ring(0.072f, 0.0045f), Mat.Gold, Vector3.zero);
            }

            var orbit = MeshKit.Pivot(staffHand, "Orbit", crown);
            orbit.gameObject.AddComponent<Spin>().DegreesPerSecond = 120f;
            MeshKit.Part(orbit, "Track", Ring(0.115f, 0.004f), Mat.Gold, Vector3.zero);
            var embers = new Renderer[Heirlooms.OrreryEmbers];
            for (int i = 0; i < embers.Length; i++)
            {
                var at = Quaternion.Euler(0f, i * 360f / embers.Length, 0f) * Vector3.forward * 0.115f;
                MeshKit.Part(orbit, "Cage" + i, MeshKit.Ball(0.022f, 8, 6), Mat.Gold, at, Vector3.zero, new Vector3(1f, 1.25f, 1f));
                var ember = MeshKit.Part(orbit, "Ember" + i, MeshKit.Ball(0.026f, 8, 6), Mat.Glow, at);
                embers[i] = ember.GetComponent<Renderer>();
                ArtLibrary.SetGlow(embers[i], glow * 2f);
            }

            var castHand = MeshKit.Pivot(root, "CastHand", new Vector3(-0.38f, -0.37f, 0.58f), new Vector3(-30f, 24f, 12f));
            CasterArm(castHand, robe, teamColor, false);
            var spell = PalmFlame(castHand, glow, out var light);

            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var vm = new ViewModel { Root = root, SwordPivot = staffHand, ShieldPivot = castHand, SpellGlow = spell, SpellLight = light, Charges = embers, Orbit = orbit };
            vm.ShowCharges(0f);
            return vm;
        }

        public static ViewModel BuildRepeaterViewModel(Transform camera, Color teamColor)
        {
            var root = MeshKit.Pivot(camera, "ViewModel", Vector3.zero);
            var leather = new Color(0.42f, 0.32f, 0.22f);
            var bone = new Color(0.86f, 0.82f, 0.7f);
            var darkBone = new Color(0.55f, 0.5f, 0.42f);

            var gripHand = MeshKit.Pivot(root, "GripHand", new Vector3(0.24f, -0.3f, 0.46f), new Vector3(2f, -4f, 0f));
            CasterArm(gripHand, leather, teamColor, true);

            var stock = MeshKit.Part(gripHand, "Stock", MeshKit.Box(new Vector3(0.05f, 0.065f, 0.56f)), Mat.Bone, new Vector3(0f, 0.04f, 0.16f));
            ArtLibrary.Tint(stock.GetComponent<Renderer>(), bone);
            var butt = MeshKit.Part(gripHand, "Butt", MeshKit.Box(new Vector3(0.056f, 0.1f, 0.09f)), Mat.Bone, new Vector3(0f, 0.01f, -0.12f), new Vector3(-12f, 0f, 0f));
            ArtLibrary.Tint(butt.GetComponent<Renderer>(), darkBone);
            for (int i = 0; i < 5; i++)
            {
                var spike = MeshKit.Part(gripHand, "Spine" + i, MeshKit.Lathe("wyrmSpike", new[] { new Vector2(0.016f, 0f), new Vector2(0.009f, 0.03f), new Vector2(0f, 0.055f - i * 0.006f) }, 5), Mat.Bone, new Vector3(0f, 0.07f, -0.06f + i * 0.075f), new Vector3(-24f, 0f, 0f));
                ArtLibrary.Tint(spike.GetComponent<Renderer>(), i % 2 == 0 ? bone : darkBone);
            }

            var head = new Vector3(0f, 0.045f, 0.45f);
            var skull = MeshKit.Part(gripHand, "Skull", MeshKit.Lathe("wyrmSnout", new[] { new Vector2(0.01f, 0f), new Vector2(0.045f, 0.03f), new Vector2(0.04f, 0.09f), new Vector2(0.018f, 0.13f), new Vector2(0f, 0.14f) }, 7), Mat.Bone, head, new Vector3(90f, 0f, 0f), new Vector3(1.2f, 1f, 0.75f));
            ArtLibrary.Tint(skull.GetComponent<Renderer>(), bone);
            var eyeGlow = Heirlooms.Glow(ClassId.Ranger);
            foreach (float s in new[] { -1f, 1f })
            {
                var eye = MeshKit.Part(gripHand, "Eye", MeshKit.Ball(0.011f, 6, 4), Mat.Glow, head + new Vector3(s * 0.04f, 0.02f, 0.05f));
                ArtLibrary.SetGlow(eye.GetComponent<Renderer>(), eyeGlow * 1.8f);
                var horn = MeshKit.Part(gripHand, "Horn", MeshKit.Lathe("wyrmHorn", new[] { new Vector2(0.012f, 0f), new Vector2(0f, 0.09f) }, 5), Mat.Bone, head + new Vector3(s * 0.035f, 0.04f, 0.02f), new Vector3(-50f, 0f, s * -30f));
                ArtLibrary.Tint(horn.GetComponent<Renderer>(), darkBone);

                var limb = MeshKit.Pivot(gripHand, "Limb", head + new Vector3(s * 0.03f, -0.005f, 0.02f), new Vector3(0f, s * 16f, 0f));
                for (int k = 0; k < 4; k++)
                {
                    var rib = MeshKit.Part(limb, "Rib" + k, MeshKit.Box(new Vector3(0.075f, 0.024f - k * 0.003f, 0.028f - k * 0.003f)), Mat.Bone, new Vector3(s * (0.035f + k * 0.07f), 0f, -k * k * 0.006f), new Vector3(0f, s * -k * 7f, 0f));
                    ArtLibrary.Tint(rib.GetComponent<Renderer>(), k % 2 == 0 ? darkBone : bone);
                }
            }
            var cord = MeshKit.Part(gripHand, "Cord", MeshKit.Box(new Vector3(0.58f, 0.004f, 0.004f)), Mat.Bone, head + new Vector3(0f, -0.005f, -0.085f));
            ArtLibrary.Tint(cord.GetComponent<Renderer>(), new Color(0.32f, 0.3f, 0.26f));

            var drumAt = new Vector3(0f, 0.115f, 0.15f);
            MeshKit.Part(gripHand, "Drum", MeshKit.Cylinder(0.055f, 0.055f, 0.075f, 12), Mat.Steel, drumAt, new Vector3(0f, 0f, 90f));
            MeshKit.Part(gripHand, "DrumCap", MeshKit.Cylinder(0.03f, 0.03f, 0.082f, 8), Mat.Gold, drumAt, new Vector3(0f, 0f, 90f));
            var bolts = new Renderer[Heirlooms.RepeaterMagazine];
            for (int i = 0; i < bolts.Length; i++)
            {
                float a = i * 360f / bolts.Length;
                var outward = Quaternion.Euler(a, 0f, 0f) * Vector3.up;
                var bolt = MeshKit.Part(gripHand, "Bolt" + i, MeshKit.Box(new Vector3(0.012f, 0.05f, 0.012f)), Mat.Cloth, drumAt + outward * 0.07f, new Vector3(a, 0f, 0f));
                bolts[i] = bolt.GetComponent<Renderer>();
                ArtLibrary.Tint(bolts[i], i == bolts.Length - 1 ? eyeGlow : teamColor);
            }

            var crank = MeshKit.Pivot(gripHand, "Crank", drumAt + new Vector3(0.045f, 0f, 0f), new Vector3(0f, 0f, -90f));
            MeshKit.Part(crank, "Arm", MeshKit.Box(new Vector3(0.012f, 0.012f, 0.07f)), Mat.Steel, new Vector3(0f, 0.01f, 0.03f));
            MeshKit.Part(crank, "Knob", MeshKit.Cylinder(0.012f, 0.012f, 0.03f, 6), Mat.Wood, new Vector3(0f, 0.03f, 0.065f));

            var braceHand = MeshKit.Pivot(root, "BraceHand", new Vector3(0.14f, -0.34f, 0.72f), new Vector3(-6f, 20f, -70f));
            CasterArm(braceHand, leather, teamColor, true);

            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var vm = new ViewModel { Root = root, SwordPivot = gripHand, ShieldPivot = braceHand, Charges = bolts, Orbit = crank };
            vm.ShowCharges(1f);
            return vm;
        }

        public static readonly Color FangVenom = new Color(0.55f, 1f, 0.6f);

        public static void BuildFang(Transform parent, float scale)
        {
            var blackSteel = new Color(0.52f, 0.54f, 0.6f);
            var center = new Vector3(0f, 0.15f, 0f) * scale;
            const int segments = 11;
            for (int i = 0; i < segments; i++)
            {
                float t = i / (segments - 1f);
                float a = Mathf.Lerp(-95f, 175f, t) * Mathf.Deg2Rad;
                float r = 0.12f * scale;
                var at = center + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * r;
                float width = Mathf.Lerp(0.045f, 0.012f, t * t) * scale;
                var seg = MeshKit.Part(parent, "Crescent" + i, MeshKit.Box(new Vector3(width, 0.04f * scale, 0.008f * scale)), Mat.Steel, at, new Vector3(0f, 0f, a * Mathf.Rad2Deg));
                ArtLibrary.Tint(seg.GetComponent<Renderer>(), blackSteel);
                if (i % 2 == 1)
                {
                    var edge = MeshKit.Part(parent, "Venom" + i, MeshKit.Box(new Vector3(0.006f * scale, 0.042f * scale, 0.01f * scale)), Mat.Glow, at + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * width * 0.55f, new Vector3(0f, 0f, a * Mathf.Rad2Deg));
                    ArtLibrary.SetGlow(edge.GetComponent<Renderer>(), FangVenom * 1.6f);
                }
            }
            var hook = MeshKit.Part(parent, "Hook", MeshKit.Lathe("fangHook", new[] { new Vector2(0.012f, 0f), new Vector2(0f, 0.06f) }, 4), Mat.Steel, center + new Vector3(-0.12f, 0.02f, 0f) * scale, new Vector3(0f, 0f, -150f), Vector3.one * scale);
            ArtLibrary.Tint(hook.GetComponent<Renderer>(), blackSteel);
            var wrap = MeshKit.Part(parent, "Wrap", MeshKit.Cylinder(0.018f * scale, 0.016f * scale, 0.1f * scale, 6), Mat.Leather, new Vector3(0f, -0.01f, 0f) * scale);
            ArtLibrary.Tint(wrap.GetComponent<Renderer>(), new Color(0.16f, 0.12f, 0.12f));
            MeshKit.Part(parent, "Ring", Ring(0.026f * scale, 0.006f * scale), Mat.Bone, new Vector3(0f, -0.075f, 0f) * scale, new Vector3(90f, 0f, 0f));
        }

        public static ViewModel BuildFangViewModel(Transform camera, Color teamColor)
        {
            var root = MeshKit.Pivot(camera, "ViewModel", Vector3.zero);
            var leather = new Color(0.32f, 0.27f, 0.24f);

            var right = MeshKit.Pivot(root, "RightHand", new Vector3(0.3f, -0.36f, 0.62f), new Vector3(-10f, -10f, -15f));
            CasterArm(right, leather, teamColor, true);
            var fangGrip = MeshKit.Pivot(right, "Grip", new Vector3(0f, 0.01f, 0.02f), new Vector3(-10f, 0f, 0f));
            var fang = MeshKit.Pivot(fangGrip, "Fang", new Vector3(-0.02f, -0.02f, 0f), new Vector3(0f, -15f, 0f));
            BuildFang(fang, 1.35f);
            MeshKit.Pivot(fangGrip, "TipMark", new Vector3(0f, 0.3f, 0f));
            MeshKit.Pivot(fangGrip, "EdgeMark", new Vector3(0f, 0.15f, 0f));

            var left = MeshKit.Pivot(root, "LeftHand", new Vector3(-0.3f, -0.36f, 0.5f), new Vector3(-25f, 10f, 15f));
            CasterArm(left, leather, teamColor, true);
            var grip = MeshKit.Pivot(left, "Grip", new Vector3(0f, 0.01f, 0.02f), new Vector3(-10f, 0f, 0f));
            BuildDagger(grip, 0.85f);
            MeshKit.Pivot(grip, "TipMark", new Vector3(0f, 0.38f * 0.85f, 0f));
            MeshKit.Pivot(grip, "EdgeMark", new Vector3(0f, 0.12f * 0.85f, 0f));

            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var vm = new ViewModel { Root = root, SwordPivot = right, ShieldPivot = left, Charges = fang.GetComponentsInChildren<Renderer>(),
                TipR = right.Find("Grip/TipMark"), EdgeR = right.Find("Grip/EdgeMark"), TipL = left.Find("Grip/TipMark"), EdgeL = left.Find("Grip/EdgeMark") };
            vm.ShowCharges(1f);
            return vm;
        }

        public static Transform BuildFangBolt(Vector3 origin, Vector3 direction)
        {
            var root = new GameObject("Fang").transform;
            root.SetPositionAndRotation(origin, Quaternion.LookRotation(direction));
            var spin = MeshKit.Pivot(root, "Spin", Vector3.zero);
            spin.gameObject.AddComponent<Spin>().DegreesPerSecond = -1300f;
            var blade = MeshKit.Pivot(spin, "Blade", new Vector3(0f, 0f, 0f), new Vector3(90f, 0f, 0f));
            BuildFang(MeshKit.Pivot(blade, "Centred", new Vector3(0f, -0.16f, 0f)), 1.3f);
            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            SpriteGlow.Attach(root, "twirl_02", Vector3.zero, 0.5f, new Color(0.5f, 1f, 0.6f, 0.55f), -900f);
            return root;
        }

        public static readonly Color BellBronze = new Color(0.62f, 0.44f, 0.24f), GraveToll = new Color(0.55f, 0.8f, 1f);

        public static ViewModel BuildMaulViewModel(Transform camera, Color teamColor)
        {
            var root = MeshKit.Pivot(camera, "ViewModel", Vector3.zero);

            Transform Gauntlet(string name, Vector3 pos, Vector3 euler)
            {
                var hand = MeshKit.Pivot(root, name, pos, euler);
                MeshKit.Part(hand, "Gauntlet", MeshKit.Ball(0.068f, 8, 6), Mat.Steel, Vector3.zero, Vector3.zero, new Vector3(1f, 0.85f, 1.25f));
                for (int k = 0; k < 4; k++)
                    MeshKit.Part(hand, "Knuckle" + k, MeshKit.Box(new Vector3(0.022f, 0.02f, 0.03f)), Mat.Steel, new Vector3(-0.03f + k * 0.02f, 0.03f, 0.055f), new Vector3(20f, 0f, 0f));
                MeshKit.Part(hand, "Cuff", MeshKit.Cylinder(0.08f, 0.07f, 0.08f, 8), Mat.Steel, new Vector3(0f, -0.03f, -0.07f), new Vector3(-100f, 0f, 0f));
                MeshKit.Part(hand, "Bracer", MeshKit.Cylinder(0.072f, 0.082f, 0.32f, 8), Mat.Steel, new Vector3(0f, -0.06f, -0.14f), new Vector3(-100f, 0f, 0f));
                var sleeve = MeshKit.Part(hand, "Sleeve", MeshKit.Cylinder(0.09f, 0.1f, 0.3f, 8), Mat.Cloth, new Vector3(0f, -0.11f, -0.38f), new Vector3(-100f, 0f, 0f));
                ArtLibrary.Tint(sleeve.GetComponent<Renderer>(), teamColor * 0.8f);
                return hand;
            }

            var main = Gauntlet("MaulHand", new Vector3(0.4f, -0.56f, 0.62f), new Vector3(-30f, -14f, 10f));
            var haft = MeshKit.Pivot(main, "Haft", new Vector3(0f, 0.02f, 0.02f), new Vector3(42f, 0f, -22f));
            var wood = MeshKit.Part(haft, "Shaft", MeshKit.Lathe("maulHaft", new[] { new Vector2(0.026f, -0.34f), new Vector2(0.022f, -0.1f), new Vector2(0.024f, 0.45f), new Vector2(0.03f, 0.62f) }, 8), Mat.Wood, Vector3.zero);
            ArtLibrary.Tint(wood.GetComponent<Renderer>(), new Color(0.24f, 0.17f, 0.13f));
            foreach (float y in new[] { -0.3f, -0.05f, 0.22f })
                MeshKit.Part(haft, "Strap", MeshKit.Cylinder(0.029f, 0.029f, 0.04f, 8), Mat.Leather, new Vector3(0f, y, 0f));
            MeshKit.Part(haft, "Pommel", MeshKit.Ball(0.04f, 8, 6), Mat.Steel, new Vector3(0f, -0.36f, 0f));

            var head = MeshKit.Pivot(haft, "Head", new Vector3(0f, 0.66f, 0f), new Vector3(0f, 0f, 90f));
            head.localScale = Vector3.one * 0.8f;
            MeshKit.Part(head, "Yoke", MeshKit.Box(new Vector3(0.09f, 0.32f, 0.09f)), Mat.Steel, Vector3.zero);
            var bell = MeshKit.Part(head, "Bell", MeshKit.Lathe("graveBell", new[] { new Vector2(0f, 0.17f), new Vector2(0.05f, 0.16f), new Vector2(0.075f, 0.1f), new Vector2(0.085f, 0.02f), new Vector2(0.11f, -0.06f), new Vector2(0.12f, -0.09f) }, 14, false), Mat.Gold, new Vector3(0f, -0.02f, 0f));
            ArtLibrary.Tint(bell.GetComponent<Renderer>(), BellBronze);
            var lip = MeshKit.Part(head, "Lip", Ring(0.117f, 0.008f), Mat.Glow, new Vector3(0f, -0.105f, 0f));
            ArtLibrary.SetGlow(lip.GetComponent<Renderer>(), GraveToll * 1.4f);
            MeshKit.Part(head, "Clapper", MeshKit.Ball(0.035f, 8, 6), Mat.Steel, new Vector3(0f, -0.08f, 0f));
            var face = MeshKit.Part(head, "Face", MeshKit.Cylinder(0.07f, 0.075f, 0.09f, 10), Mat.Steel, new Vector3(0f, 0.2f, 0f));
            ArtLibrary.Tint(face.GetComponent<Renderer>(), new Color(0.5f, 0.5f, 0.55f));
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f;
                MeshKit.Part(head, "Rivet" + i, MeshKit.Ball(0.012f, 6, 4), Mat.Gold, Quaternion.Euler(0f, a, 0f) * Vector3.forward * 0.078f + Vector3.up * 0.06f);
            }
            MeshKit.Pivot(haft, "TipMark", new Vector3(0f, 0.8f, 0f));
            MeshKit.Pivot(haft, "EdgeMark", new Vector3(0f, 0.55f, 0f));

            var off = Gauntlet("BraceHand", new Vector3(0.16f, -0.56f, 0.52f), new Vector3(-30f, 6f, -20f));

            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return new ViewModel { Root = root, SwordPivot = main, ShieldPivot = off, TipR = haft.Find("TipMark"), EdgeR = haft.Find("EdgeMark") };
        }

        public static readonly Color CenserSmoke = new Color(1f, 0.78f, 0.42f);

        public static ViewModel BuildCenserViewModel(Transform camera, Color teamColor)
        {
            var root = MeshKit.Pivot(camera, "ViewModel", Vector3.zero);
            var white = new Color(0.88f, 0.85f, 0.78f);
            var brass = new Color(0.78f, 0.6f, 0.32f);

            var handEuler = new Vector3(-55f, -10f, -10f);
            var hand = MeshKit.Pivot(root, "CenserHand", new Vector3(0.3f, -0.14f, 0.72f), handEuler);
            CasterArm(hand, white, teamColor, true);
            var chain = MeshKit.Pivot(hand, "Chain", new Vector3(0f, 0.02f, 0.04f));
            chain.localRotation = Quaternion.Inverse(Quaternion.Euler(handEuler));

            const int links = 8;
            for (int i = 0; i < links; i++)
                MeshKit.Part(chain, "Link" + i, Ring(0.013f, 0.0035f), Mat.Gold, new Vector3(0f, -0.02f - i * 0.03f, 0f), new Vector3(0f, i % 2 == 0 ? 0f : 90f, 90f));
            var body = MeshKit.Pivot(chain, "Censer", new Vector3(0f, -0.3f, 0f));
            body.localScale = Vector3.one * 0.72f;
            foreach (float a in new[] { 0f, 120f, 240f })
            {
                var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                var strand = MeshKit.Part(body, "Strand", MeshKit.Box(new Vector3(0.004f, 0.11f, 0.004f)), Mat.Gold, dir * 0.03f + Vector3.up * 0.115f, Quaternion.LookRotation(dir).eulerAngles + new Vector3(-16f, 0f, 0f));
                ArtLibrary.Tint(strand.GetComponent<Renderer>(), brass);
            }
            var bowl = MeshKit.Part(body, "Bowl", MeshKit.Lathe("censerBowl", new[] { new Vector2(0f, -0.075f), new Vector2(0.03f, -0.07f), new Vector2(0.062f, -0.035f), new Vector2(0.07f, 0f), new Vector2(0.066f, 0.012f) }, 12, false), Mat.Gold, Vector3.zero);
            ArtLibrary.Tint(bowl.GetComponent<Renderer>(), brass);
            MeshKit.Part(body, "Foot", MeshKit.Cylinder(0.03f, 0.022f, 0.025f, 10), Mat.Gold, new Vector3(0f, -0.085f, 0f));
            var lid = MeshKit.Part(body, "Lid", MeshKit.Lathe("censerLid", new[] { new Vector2(0.066f, 0.02f), new Vector2(0.056f, 0.05f), new Vector2(0.03f, 0.075f), new Vector2(0.012f, 0.085f), new Vector2(0f, 0.088f) }, 12, false), Mat.Gold, Vector3.zero);
            ArtLibrary.Tint(lid.GetComponent<Renderer>(), brass * 0.85f);
            var coals = MeshKit.Part(body, "Coals", MeshKit.Ball(0.058f, 10, 6), Mat.Glow, new Vector3(0f, 0.012f, 0f), Vector3.zero, new Vector3(1f, 0.35f, 1f));
            ArtLibrary.SetGlow(coals.GetComponent<Renderer>(), CenserSmoke * 1.6f);
            for (int i = 0; i < 6; i++)
            {
                var dir = Quaternion.Euler(0f, i * 60f + 30f, 0f) * Vector3.forward;
                var vent = MeshKit.Part(body, "Vent" + i, MeshKit.Box(new Vector3(0.016f, 0.02f, 0.006f)), Mat.Glow, dir * 0.06f + Vector3.up * 0.042f, Quaternion.LookRotation(dir).eulerAngles + new Vector3(-30f, 0f, 0f));
                ArtLibrary.SetGlow(vent.GetComponent<Renderer>(), CenserSmoke * 1.9f);
            }
            MeshKit.Part(body, "CrossUpright", MeshKit.Box(new Vector3(0.008f, 0.04f, 0.008f)), Mat.Gold, new Vector3(0f, 0.105f, 0f));
            MeshKit.Part(body, "CrossBar", MeshKit.Box(new Vector3(0.026f, 0.008f, 0.008f)), Mat.Gold, new Vector3(0f, 0.112f, 0f));
            SpriteGlow.Attach(body, "smoke_04", new Vector3(0f, 0.14f, 0f), 0.16f, new Color(0.9f, 0.85f, 0.75f, 0.45f), 40f, 0.2f);

            var castHand = MeshKit.Pivot(root, "CastHand", new Vector3(-0.38f, -0.37f, 0.58f), new Vector3(-30f, 24f, 12f));
            CasterArm(castHand, white, teamColor, false);
            var glow = PalmFlame(castHand, new Color(1f, 0.85f, 0.45f), out var palmLight);

            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return new ViewModel { Root = root, SwordPivot = hand, ShieldPivot = castHand, SpellGlow = glow, SpellLight = palmLight, Pendulum = chain };
        }

        public static readonly Color ThornRed = new Color(0.9f, 0.16f, 0.12f);

        public static ViewModel BuildThornwhipViewModel(Transform camera, Color teamColor)
        {
            var root = MeshKit.Pivot(camera, "ViewModel", Vector3.zero);
            Transform BareHand(string name, Vector3 pos, Vector3 euler)
            {
                var hand = MeshKit.Pivot(root, name, pos, euler);
                var fist = MeshKit.Part(hand, "Fist", MeshKit.Ball(0.065f, 8, 6), Mat.Marble, Vector3.zero, Vector3.zero, new Vector3(1f, 0.85f, 1.2f));
                ArtLibrary.Tint(fist.GetComponent<Renderer>(), PaleSkin * 0.9f);
                MeshKit.Part(hand, "Wrap", MeshKit.Cylinder(0.07f, 0.065f, 0.12f, 8), Mat.Leather, new Vector3(0f, -0.03f, -0.09f), new Vector3(-100f, 0f, 0f));
                var fore = MeshKit.Part(hand, "Forearm", MeshKit.Cylinder(0.065f, 0.085f, 0.4f, 8), Mat.Marble, new Vector3(0f, -0.08f, -0.32f), new Vector3(-100f, 0f, 0f));
                ArtLibrary.Tint(fore.GetComponent<Renderer>(), PaleSkin);
                return hand;
            }

            var right = BareHand("WhipHand", new Vector3(0.36f, -0.42f, 0.6f), new Vector3(-24f, -10f, 16f));
            var grip = MeshKit.Pivot(right, "Grip", new Vector3(0f, 0.02f, 0.02f), new Vector3(-10f, 0f, 0f));
            var handle = MeshKit.Part(grip, "Handle", MeshKit.Lathe("whipHandle", new[] { new Vector2(0.03f, -0.1f), new Vector2(0.022f, -0.06f), new Vector2(0.02f, 0.14f), new Vector2(0.028f, 0.17f), new Vector2(0.012f, 0.2f) }, 7), Mat.Bone, Vector3.zero);
            ArtLibrary.Tint(handle.GetComponent<Renderer>(), new Color(0.82f, 0.76f, 0.64f));
            for (int i = 0; i < 4; i++)
            {
                var band = MeshKit.Part(grip, "Bind" + i, MeshKit.Cylinder(0.024f, 0.024f, 0.012f, 7), Mat.Leather, new Vector3(0f, -0.04f + i * 0.05f, 0f), new Vector3(0f, 0f, i % 2 == 0 ? 8f : -8f));
                ArtLibrary.Tint(band.GetComponent<Renderer>(), new Color(0.3f, 0.08f, 0.06f));
            }
            var lashColor = new Color(0.32f, 0.12f, 0.1f);
            var coil = MeshKit.Pivot(grip, "Coil", new Vector3(0.02f, 0.17f, 0.03f), new Vector3(18f, 0f, -24f));
            coil.localScale = Vector3.one * 0.62f;
            for (int c = 0; c < 3; c++)
            {
                var loop = MeshKit.Part(coil, "Loop" + c, Ring(0.075f - c * 0.006f, 0.009f), Mat.Leather, new Vector3(0f, 0.07f, c * 0.016f), new Vector3(90f, c * 21f, 0f));
                ArtLibrary.Tint(loop.GetComponent<Renderer>(), lashColor);
                for (int t = 0; t < 7; t++)
                {
                    float a = (t * 51f + c * 23f) * Mathf.Deg2Rad;
                    float r = 0.075f - c * 0.006f;
                    var at = new Vector3(Mathf.Cos(a) * r, 0.07f + Mathf.Sin(a) * r, c * 0.016f);
                    var thorn = MeshKit.Part(coil, "Thorn", MeshKit.Lathe("thorn", new[] { new Vector2(0.006f, 0f), new Vector2(0f, 0.013f) }, 4), Mat.Bone, at, new Vector3(0f, 0f, a * Mathf.Rad2Deg - 90f));
                    ArtLibrary.Tint(thorn.GetComponent<Renderer>(), new Color(0.75f, 0.68f, 0.55f));
                }
            }
            var tail = MeshKit.Pivot(coil, "Tail", new Vector3(0.07f, 0.02f, 0.03f));
            for (int k = 0; k < 5; k++)
            {
                var seg = MeshKit.Part(tail, "Lash" + k, MeshKit.Cylinder(0.008f - k * 0.001f, 0.007f - k * 0.001f, 0.05f, 5), Mat.Leather, new Vector3(0.01f * k, -0.045f * k, 0.008f * k * k), new Vector3(0f, 0f, 12f * k));
                ArtLibrary.Tint(seg.GetComponent<Renderer>(), lashColor);
            }
            var barb = MeshKit.Part(tail, "Barb", MeshKit.Lathe("whipBarb", new[] { new Vector2(0.014f, 0f), new Vector2(0f, 0.05f) }, 4), Mat.Steel, new Vector3(0.05f, -0.25f, 0.2f), new Vector3(180f, 0f, 30f));
            ArtLibrary.Tint(barb.GetComponent<Renderer>(), new Color(0.45f, 0.42f, 0.4f));
            var drop = MeshKit.Part(tail, "Blood", MeshKit.Ball(0.009f, 6, 4), Mat.Glow, new Vector3(0.05f, -0.3f, 0.2f));
            ArtLibrary.SetGlow(drop.GetComponent<Renderer>(), ThornRed * 1.3f);
            var tip = MeshKit.Pivot(grip, "TipMark", new Vector3(0f, 0.32f, 0f));
            var edge = MeshKit.Pivot(grip, "EdgeMark", new Vector3(0f, 0.18f, 0f));

            var left = BareHand("ScourgeHand", new Vector3(-0.42f, -0.48f, 0.62f), new Vector3(-30f, 20f, 8f));
            var sc = MeshKit.Pivot(left, "Scourge", new Vector3(0f, 0.02f, 0.04f), new Vector3(-150f, 0f, 0f));
            BuildScourge(sc, 0.8f);
            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return new ViewModel { Root = root, SwordPivot = right, ShieldPivot = left, TipR = tip, EdgeR = edge };
        }

        public static ViewModel BuildBellowsViewModel(Transform camera, Color teamColor)
        {
            var root = MeshKit.Pivot(camera, "ViewModel", Vector3.zero);
            var coat = new Color(0.16f, 0.14f, 0.12f);
            var brass = new Color(0.72f, 0.55f, 0.3f);

            var hand = MeshKit.Pivot(root, "BellowsHand", new Vector3(0.3f, -0.36f, 0.56f), new Vector3(4f, -6f, 0f));
            CasterArm(hand, coat, teamColor, true);
            var body = MeshKit.Pivot(hand, "Bellows", new Vector3(0f, 0.05f, 0.12f));
            foreach (float y in new[] { -0.045f, 0.045f })
            {
                var board = MeshKit.Part(body, "Board", MeshKit.Lathe("bellowsBoard", new[] { new Vector2(0.09f, -0.008f), new Vector2(0.09f, 0.008f), new Vector2(0f, 0.008f) }, 3), Mat.Wood, new Vector3(0f, y, 0f), new Vector3(0f, 60f, 0f), new Vector3(1f, 1f, 1.5f));
                ArtLibrary.Tint(board.GetComponent<Renderer>(), new Color(0.34f, 0.22f, 0.14f));
            }
            for (int i = 0; i < 4; i++)
            {
                var pleat = MeshKit.Part(body, "Pleat" + i, MeshKit.Lathe("bellowsPleat", new[] { new Vector2(0.082f, -0.01f), new Vector2(0.09f, 0f), new Vector2(0.082f, 0.01f) }, 3, false), Mat.Leather, new Vector3(0f, -0.03f + i * 0.02f, 0f), new Vector3(0f, 60f, 0f), new Vector3(1f, 1f, 1.45f));
                ArtLibrary.Tint(pleat.GetComponent<Renderer>(), new Color(0.22f, 0.16f, 0.12f));
            }
            var beak = MeshKit.Part(body, "Beak", MeshKit.Lathe("bellowsBeak", new[] { new Vector2(0.03f, 0f), new Vector2(0.022f, 0.08f), new Vector2(0.012f, 0.2f), new Vector2(0.006f, 0.26f), new Vector2(0f, 0.27f) }, 8), Mat.Gold, new Vector3(0f, 0f, 0.1f), new Vector3(90f, 0f, 0f));
            ArtLibrary.Tint(beak.GetComponent<Renderer>(), brass);
            MeshKit.Part(body, "Collar", Ring(0.03f, 0.006f), Mat.Gold, new Vector3(0f, 0f, 0.105f), new Vector3(90f, 0f, 0f));
            var vent = MeshKit.Part(body, "Nostril", MeshKit.Ball(0.008f, 6, 4), Mat.Glow, new Vector3(0f, 0f, 0.36f));
            ArtLibrary.SetGlow(vent.GetComponent<Renderer>(), PlagueGreen * 1.3f);
            foreach (float y in new[] { -0.07f, 0.07f })
            {
                var grip = MeshKit.Part(body, "Handle", MeshKit.Box(new Vector3(0.025f, 0.012f, 0.1f)), Mat.Wood, new Vector3(0f, y, -0.11f), new Vector3(y > 0f ? -14f : 14f, 0f, 0f));
                ArtLibrary.Tint(grip.GetComponent<Renderer>(), new Color(0.3f, 0.2f, 0.13f));
            }

            var jar = MeshKit.Pivot(body, "Reservoir", new Vector3(0f, 0.11f, -0.01f));
            MeshKit.Part(jar, "Base", MeshKit.Cylinder(0.03f, 0.044f, 0.012f, 10), Mat.Gold, new Vector3(0f, -0.048f, 0f));
            for (int i = 0; i < 4; i++)
                MeshKit.Part(jar, "Cage" + i, MeshKit.Box(new Vector3(0.005f, 0.1f, 0.005f)), Mat.Gold, Quaternion.Euler(0f, i * 90f + 45f, 0f) * Vector3.forward * 0.045f);
            MeshKit.Part(jar, "Cap", MeshKit.Cylinder(0.018f, 0.016f, 0.02f, 8), Mat.Gold, new Vector3(0f, 0.062f, 0f));
            MeshKit.Part(jar, "Band", Ring(0.043f, 0.004f), Mat.Gold, new Vector3(0f, 0.012f, 0f));
            var levels = new Renderer[5];
            for (int i = 0; i < levels.Length; i++)
            {
                float y = -0.036f + i * 0.016f;
                float r = Mathf.Lerp(0.034f, 0.04f, Mathf.Sin((i + 0.5f) / levels.Length * Mathf.PI));
                var level = MeshKit.Part(jar, "Level" + i, MeshKit.Cylinder(r, r, 0.014f, 12), Mat.Glow, new Vector3(0f, y, 0f));
                levels[i] = level.GetComponent<Renderer>();
                ArtLibrary.SetGlow(levels[i], PlagueGreen * (1f + 0.12f * i));
            }
            MeshKit.Part(jar, "Neck", MeshKit.Cylinder(0.008f, 0.008f, 0.06f, 6), Mat.Gold, new Vector3(0f, -0.06f, 0.02f), new Vector3(40f, 0f, 0f));

            var vialHand = MeshKit.Pivot(root, "VialHand", new Vector3(-0.38f, -0.39f, 0.58f), new Vector3(-30f, 24f, 12f));
            CasterArm(vialHand, coat, teamColor, true);
            var flask = MeshKit.Pivot(vialHand, "Flask", new Vector3(0.005f, 0.06f, 0.05f));
            var glass = MeshKit.Part(flask, "Glass", MeshKit.Lathe("pdFlask", new[] { new Vector2(0f, 0f), new Vector2(0.04f, 0.01f), new Vector2(0.045f, 0.05f), new Vector2(0.014f, 0.08f), new Vector2(0.014f, 0.11f) }, 10), Mat.Glow, Vector3.zero);
            ArtLibrary.SetGlow(glass.GetComponent<Renderer>(), PlagueGreen * 1.05f);
            MeshKit.Part(flask, "Cork", MeshKit.Cylinder(0.016f, 0.016f, 0.025f, 6), Mat.Wood, new Vector3(0f, 0.12f, 0f));

            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var vm = new ViewModel { Root = root, SwordPivot = hand, ShieldPivot = vialHand, SpellGlow = glass.GetComponent<Renderer>(), Charges = levels };
            vm.ShowCharges(1f);
            return vm;
        }
    }
}
