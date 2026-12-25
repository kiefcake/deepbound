using System.Collections.Generic;
using Deepbound.Classes;
using UnityEngine;
using A = Deepbound.Art.ArmoryKit;
using I = Deepbound.Art.ItemKit;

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

        private static readonly HashSet<string> ArmParts = new HashSet<string> { "Forearm", "Fist", "Sleeve", "Cuff", "CuffTrim", "Palm", "Gauntlet", "Bracer" };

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
            var doomed = new List<GameObject>();
            foreach (var t in prop.GetComponentsInChildren<Transform>(true))
                if (t != prop && ArmParts.Contains(t.name)) doomed.Add(t.gameObject);
            foreach (var go in doomed) if (go != null) Object.DestroyImmediate(go);
            vm.ShowCharges(1f);
            prop.name = "Heirloom";
            prop.SetParent(grip, false);
            prop.localPosition = Vector3.zero;
            prop.localRotation = cls == ClassId.Ranger ? Quaternion.Euler(-90f, 0f, 0f) : Quaternion.identity;
            if (vm.Pendulum != null) vm.Pendulum.rotation = arm.rotation;
            Object.Destroy(bench.gameObject);
            MeshKit.MergeParts(prop);
            foreach (var r in prop.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return prop;
        }

        private static void HeirloomArm(Transform hand, HandStyle style, Color sleeve, Color trim, float haft, float yaw = 180f)
        {
            A.Forearm(hand, style, sleeve, trim);
            A.Fist(hand, style, haft, yaw);
        }

        public static ViewModel BuildOrreryViewModel(Transform camera, Color teamColor)
        {
            var root = MeshKit.Pivot(camera, "ViewModel", Vector3.zero);
            var robe = Color.Lerp(teamColor, new Color(0.13f, 0.1f, 0.18f), 0.78f);
            robe.a = 1f;
            var glow = Heirlooms.Glow(ClassId.Mage);
            var gilt = A.Brass * 1.1f;

            var staffHand = MeshKit.Pivot(root, "StaffHand", new Vector3(0.36f, -0.4f, 0.62f), new Vector3(16f, -8f, -12f));
            HeirloomArm(staffHand, HandStyle.Robe, robe, teamColor, 0.021f);
            A.Put(staffHand, "Shaft", I.Lathe("orreryShaft", new[] { new Vector2(0.016f, -0.92f), new Vector2(0.022f, -0.88f), new Vector2(0.019f, -0.25f), new Vector2(0.023f, 0.16f), new Vector2(0.017f, 0.33f), new Vector2(0.025f, 0.39f) }, 10), Mat.Wood, new Color(0.2f, 0.13f, 0.11f), Vector3.zero);
            var helix = new Vector3[49];
            for (int i = 0; i < helix.Length; i++)
            {
                float t = i / 48f, a = t * 5f * Mathf.PI * 2f;
                float y = Mathf.Lerp(-0.34f, 0.34f, t);
                float rad = Mathf.Lerp(0.021f, 0.02f, t) + 0.002f;
                helix[i] = new Vector3(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad);
            }
            A.Put(staffHand, "Spiral", A.Sweep("orrerySpiral", helix, 0.0032f, 0.0032f, 6), Mat.Gold, gilt, Vector3.zero);
            A.Band(staffHand, "Collar", -0.1f, 0.021f, 0.016f, gilt);
            A.Band(staffHand, "Collar2", 0.2f, 0.022f, 0.014f, gilt);
            A.Put(staffHand, "Ferrule", I.Lathe("orreryFoot", new[] { new Vector2(0.018f, 0f), new Vector2(0.02f, 0.02f), new Vector2(0.012f, 0.06f), new Vector2(0.002f, 0.08f) }, 10), Mat.Gold, gilt, new Vector3(0f, -0.92f, 0f), new Vector3(180f, 0f, 0f));
            A.Put(staffHand, "Cup", I.Lathe("orreryCup", new[] { new Vector2(0.014f, 0f), new Vector2(0.03f, 0.018f), new Vector2(0.046f, 0.04f), new Vector2(0.052f, 0.062f), new Vector2(0.044f, 0.075f), new Vector2(0.036f, 0.07f) }, 12), Mat.Gold, gilt, new Vector3(0f, 0.38f, 0f));
            for (int i = 0; i < 4; i++)
            {
                var arm = MeshKit.Pivot(staffHand, "Bracket" + i, new Vector3(0f, 0.44f, 0f), new Vector3(0f, i * 90f + 45f, 0f));
                A.Put(arm, "Arm", A.Sweep("orreryBracket", A.Curve(new Vector3(0.044f, 0f, 0f), new Vector3(0.08f, 0.04f, 0f), new Vector3(0.072f, 0.09f, 0f), 7), 0.0038f, 0.0028f, 6), Mat.Gold, gilt, Vector3.zero);
            }

            var crown = new Vector3(0f, 0.53f, 0f);
            var sun = MeshKit.Part(staffHand, "Sun", I.Orb(0.034f, 20, 14), Mat.Glow, crown);
            ArtLibrary.SetGlow(sun.GetComponent<Renderer>(), A.Hot(glow, 1.4f));
            A.Put(staffHand, "Corona", I.Torus(0.04f, 0.0025f, 32, 6), Mat.Gold, gilt * 1.15f, crown, new Vector3(90f, 0f, 0f));

            var armillary = MeshKit.Pivot(staffHand, "Armillary", crown);
            armillary.gameObject.AddComponent<Spin>().DegreesPerSecond = -40f;
            foreach (var tilt in new[] { new Vector3(62f, 0f, 0f), new Vector3(62f, 120f, 0f), new Vector3(62f, 240f, 0f) })
            {
                var t = MeshKit.Pivot(armillary, "Meridian", Vector3.zero, tilt);
                A.Put(t, "Band", I.Torus(0.072f, 0.0042f, 40, 6), Mat.Gold, gilt, Vector3.zero);
                for (int s = 0; s < 4; s++)
                {
                    float a = s * Mathf.PI * 0.5f;
                    A.Put(t, "Stud", I.Orb(0.0055f, 10, 6), Mat.Gold, gilt * 1.2f, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.072f);
                }
            }
            A.Put(armillary, "Ecliptic", I.Torus(0.084f, 0.003f, 40, 6), Mat.Gold, gilt * 0.9f, Vector3.zero, new Vector3(23f, 0f, 0f));

            var orbit = MeshKit.Pivot(staffHand, "Orbit", crown);
            orbit.gameObject.AddComponent<Spin>().DegreesPerSecond = 120f;
            A.Put(orbit, "Track", I.Torus(0.115f, 0.0035f, 48, 6), Mat.Gold, gilt, Vector3.zero);
            var embers = new Renderer[Heirlooms.OrreryEmbers];
            for (int i = 0; i < embers.Length; i++)
            {
                var at = Quaternion.Euler(0f, i * 360f / embers.Length, 0f) * Vector3.forward * 0.115f;
                var cradle = MeshKit.Pivot(orbit, "Cradle" + i, at, new Vector3(0f, i * 360f / embers.Length, 0f));
                A.Put(cradle, "Cup", I.Torus(0.021f, 0.0028f, 20, 6), Mat.Gold, gilt, Vector3.down * 0.012f);
                for (int c = 0; c < 3; c++)
                {
                    var dir = Quaternion.Euler(0f, c * 120f, 0f) * Vector3.forward;
                    A.Put(cradle, "Claw" + c, I.Thorn(0.0035f, 0.03f), Mat.Gold, gilt, dir * 0.02f + Vector3.down * 0.012f, Toward(dir * 0.3f + Vector3.up));
                }
                var ember = MeshKit.Part(cradle, "Ember" + i, I.Orb(0.022f, 16, 12), Mat.Glow, Vector3.zero);
                embers[i] = ember.GetComponent<Renderer>();
                ArtLibrary.SetGlow(embers[i], A.Hot(glow, 1.5f));
            }

            var castHand = MeshKit.Pivot(root, "CastHand", new Vector3(-0.38f, -0.37f, 0.58f), new Vector3(-30f, 24f, 12f));
            A.Forearm(castHand, HandStyle.Robe, robe, teamColor);
            A.Palm(MeshKit.Pivot(castHand, "Open", new Vector3(0f, -0.07f, 0f)), HandStyle.Robe);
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
            var eyeGlow = Heirlooms.Glow(ClassId.Ranger);

            var gripHand = MeshKit.Pivot(root, "GripHand", new Vector3(0.24f, -0.3f, 0.46f), new Vector3(2f, -4f, 0f));
            A.Forearm(gripHand, HandStyle.Glove, leather, teamColor);
            A.Put(gripHand, "PistolGrip", I.Tube(0.019f, 0.022f, 0.1f, 10), Mat.Bone, darkBone, new Vector3(0f, -0.05f, 0.01f), new Vector3(-10f, 0f, 0f));
            A.Fist(gripHand, HandStyle.Glove, 0.02f, 180f, -0.01f);

            var spine = A.Curve(new Vector3(0f, 0.035f, -0.14f), new Vector3(0f, 0.055f, 0.15f), new Vector3(0f, 0.045f, 0.44f), 12);
            A.Put(gripHand, "Stock", A.Sweep("wyrmSpine", spine, 0.034f, 0.024f, 10, 0.8f), Mat.Bone, bone, Vector3.zero);
            for (int i = 0; i < 9; i++)
            {
                var at = spine[1 + i];
                A.Put(gripHand, "Vertebra" + i, I.Orb(0.03f - i * 0.0012f, 14, 10), Mat.Bone, i % 2 == 0 ? bone : darkBone, at, Vector3.zero, new Vector3(1.15f, 0.9f, 0.55f));
                A.Put(gripHand, "Spine" + i, I.Thorn(0.009f, 0.04f - i * 0.002f), Mat.Bone, darkBone, at + Vector3.up * 0.022f, new Vector3(-28f, 0f, 0f));
            }
            A.Put(gripHand, "Butt", I.Lathe("wyrmPelvis", new[] { new Vector2(0.001f, -0.05f), new Vector2(0.04f, -0.045f), new Vector2(0.05f, 0f), new Vector2(0.03f, 0.04f), new Vector2(0.001f, 0.05f) }, 10), Mat.Bone, darkBone, new Vector3(0f, 0.025f, -0.15f), new Vector3(90f, 0f, 0f), new Vector3(1f, 1f, 1.3f));

            var head = new Vector3(0f, 0.045f, 0.45f);
            A.Put(gripHand, "Skull", I.Lathe("wyrmSnout", new[] { new Vector2(0.012f, 0f), new Vector2(0.04f, 0.02f), new Vector2(0.046f, 0.05f), new Vector2(0.04f, 0.09f), new Vector2(0.024f, 0.125f), new Vector2(0.008f, 0.145f), new Vector2(0.001f, 0.148f) }, 12), Mat.Bone, bone, head, new Vector3(90f, 0f, 0f), new Vector3(1.2f, 1f, 0.75f));
            A.Put(gripHand, "Jaw", I.Lathe("wyrmJaw", new[] { new Vector2(0.01f, 0f), new Vector2(0.03f, 0.03f), new Vector2(0.026f, 0.08f), new Vector2(0.006f, 0.12f) }, 10), Mat.Bone, darkBone, head + new Vector3(0f, -0.03f, 0.005f), new Vector3(96f, 0f, 0f), new Vector3(1.1f, 1f, 0.45f));
            for (int i = 0; i < 6; i++)
            {
                float s = i % 2 == 0 ? -1f : 1f;
                A.Put(gripHand, "Fang" + i, I.Thorn(0.0045f, 0.022f), Mat.Bone, bone * 1.05f, head + new Vector3(s * 0.028f, -0.018f, 0.04f + (i / 2) * 0.025f), new Vector3(180f, 0f, 0f));
            }
            foreach (float s in new[] { -1f, 1f })
            {
                var eye = MeshKit.Part(gripHand, "Eye", I.Orb(0.011f, 12, 8), Mat.Glow, head + new Vector3(s * 0.04f, 0.02f, 0.05f));
                ArtLibrary.SetGlow(eye.GetComponent<Renderer>(), A.Hot(eyeGlow, 1.5f));
                A.Put(gripHand, "Socket", I.Torus(0.014f, 0.004f, 16, 6), Mat.Bone, darkBone, head + new Vector3(s * 0.042f, 0.02f, 0.05f), new Vector3(0f, 0f, s * 90f));
                var horn = A.Curve(head + new Vector3(s * 0.035f, 0.04f, 0.02f), head + new Vector3(s * 0.06f, 0.09f, -0.04f), head + new Vector3(s * 0.05f, 0.08f, -0.11f), 9);
                A.Put(gripHand, "Horn", A.Sweep("wyrmHorn" + s, horn, 0.011f, 0.0015f, 8), Mat.Bone, darkBone, Vector3.zero);

                var limb = A.Curve(head + new Vector3(s * 0.03f, -0.005f, 0.0f), head + new Vector3(s * 0.17f, -0.005f, -0.01f), head + new Vector3(s * 0.29f, -0.005f, -0.08f), 12);
                A.Put(gripHand, "Limb", A.Sweep("wyrmLimb" + s, limb, 0.012f, 0.006f, 8, 1.6f, false, 90f), Mat.Bone, bone, Vector3.zero);
                for (int k = 0; k < 4; k++)
                    A.Put(gripHand, "Rib" + k, I.Orb(0.013f - k * 0.0015f, 12, 8), Mat.Bone, k % 2 == 0 ? darkBone : bone, limb[2 + k * 3], Vector3.zero, new Vector3(1f, 1.3f, 1f));
                A.Put(gripHand, "LimbTip", I.Thorn(0.007f, 0.03f), Mat.Bone, darkBone, limb[limb.Length - 1], Toward(limb[limb.Length - 1] - limb[limb.Length - 2]));
                A.Rod(gripHand, "Cord", limb[limb.Length - 1], new Vector3(0f, 0.04f, 0.3f), 0.0017f, 0.0017f, Mat.Cloth, new Color(0.32f, 0.3f, 0.26f));
            }

            var drumAt = new Vector3(0f, 0.115f, 0.15f);
            A.Put(gripHand, "Drum", I.Tube(0.055f, 0.055f, 0.075f, 12), Mat.Steel, A.Iron * 1.1f, drumAt + new Vector3(-0.0375f, 0f, 0f), new Vector3(0f, 0f, -90f));
            foreach (float x in new[] { -0.037f, 0.037f })
            {
                A.Put(gripHand, "DrumRim", I.Torus(0.055f, 0.005f, 36, 6), Mat.Gold, A.Brass, drumAt + new Vector3(x, 0f, 0f), new Vector3(0f, 0f, 90f));
                I.Rivets(gripHand, "DrumRivet", drumAt + new Vector3(x, 0f, 0f), Vector3.right, 0.045f, 6, 0.0045f, A.Brass);
            }
            A.Put(gripHand, "DrumCap", I.Tube(0.026f, 0.026f, 0.084f, 10), Mat.Gold, A.Brass, drumAt + new Vector3(-0.042f, 0f, 0f), new Vector3(0f, 0f, -90f));
            var bolts = new Renderer[Heirlooms.RepeaterMagazine];
            for (int i = 0; i < bolts.Length; i++)
            {
                float a = i * 360f / bolts.Length;
                var outward = Quaternion.Euler(a, 0f, 0f) * Vector3.up;
                var bolt = MeshKit.Part(gripHand, "Bolt" + i, I.Lathe("repeaterBolt", new[] { new Vector2(0.006f, 0f), new Vector2(0.006f, 0.036f), new Vector2(0.01f, 0.04f), new Vector2(0.001f, 0.058f) }, 8), Mat.Cloth, drumAt + outward * 0.06f, new Vector3(a, 0f, 0f));
                bolts[i] = bolt.GetComponent<Renderer>();
                ArtLibrary.Tint(bolts[i], i == bolts.Length - 1 ? eyeGlow : teamColor);
            }

            var crank = MeshKit.Pivot(gripHand, "Crank", drumAt + new Vector3(0.045f, 0f, 0f), new Vector3(0f, 0f, -90f));
            A.Put(crank, "Hub", I.Orb(0.012f, 12, 8), Mat.Gold, A.Brass, Vector3.zero);
            A.Put(crank, "Arm", I.Slab(new Vector3(0.012f, 0.01f, 0.07f)), Mat.Steel, A.Iron, new Vector3(0f, 0.01f, 0.03f));
            A.Put(crank, "Knob", I.Tube(0.011f, 0.011f, 0.032f, 10), Mat.Wood, A.DarkWood * 1.5f, new Vector3(0f, 0.012f, 0.065f));

            var braceHand = MeshKit.Pivot(root, "BraceHand", new Vector3(0.14f, -0.34f, 0.72f), new Vector3(-6f, 20f, -70f));
            A.Forearm(braceHand, HandStyle.Glove, leather, teamColor);
            A.Fist(braceHand, HandStyle.Glove, 0.03f, 90f);

            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var vm = new ViewModel { Root = root, SwordPivot = gripHand, ShieldPivot = braceHand, Charges = bolts, Orbit = crank };
            vm.ShowCharges(1f);
            return vm;
        }

        public static readonly Color FangVenom = new Color(0.55f, 1f, 0.6f);

        public static void BuildFang(Transform parent, float scale)
        {
            var blackSteel = new Color(0.52f, 0.54f, 0.6f);
            var centre = new Vector3(0f, 0.15f, 0f) * scale;
            var arc = new Vector3[14];
            var edge = new Vector3[14];
            for (int i = 0; i < arc.Length; i++)
            {
                float t = i / 13f, a = Mathf.Lerp(-95f, 175f, t) * Mathf.Deg2Rad;
                arc[i] = centre + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.12f * scale;
                edge[i] = centre + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (0.12f + Mathf.Lerp(0.02f, 0.006f, t)) * scale;
            }
            A.Put(parent, "Crescent", A.Sweep("fangCrescent" + scale, arc, 0.024f * scale, 0.004f * scale, 8, 0.24f, true, 90f), Mat.Steel, blackSteel, Vector3.zero);
            A.Glow(parent, "Venom", A.Sweep("fangVenom" + scale, edge, 0.0028f * scale, 0.0012f * scale, 6), A.Hot(FangVenom, 1.5f), Vector3.zero);
            for (int i = 2; i < 12; i += 3)
                A.Put(parent, "Serration" + i, I.Thorn(0.006f * scale, 0.02f * scale), Mat.Steel, blackSteel * 1.1f, arc[i] - (arc[i] - centre).normalized * 0.016f * scale, Toward(centre - arc[i]));
            A.Put(parent, "Hook", I.Thorn(0.012f * scale, 0.06f * scale), Mat.Steel, blackSteel, centre + new Vector3(-0.12f, 0.02f, 0f) * scale, new Vector3(0f, 0f, -150f));
            A.Put(parent, "Collar", I.Torus(0.02f * scale, 0.005f * scale, 18, 6), Mat.Gold, A.Brass, new Vector3(0f, 0.035f, 0f) * scale);
            A.Wrap(parent, "Wrap", -0.06f * scale, 0.035f * scale, 0.017f * scale, new Color(0.16f, 0.12f, 0.12f), new Color(0.32f, 0.5f, 0.34f), 20f);
            A.Put(parent, "Ring", I.Torus(0.026f * scale, 0.006f * scale, 22, 6), Mat.Bone, A.Bone, new Vector3(0f, -0.075f, 0f) * scale, new Vector3(90f, 0f, 0f));
        }

        private static void BuildParry(Transform grip, float scale)
        {
            A.Wrap(grip, "Grip", -0.06f * scale, 0.05f * scale, 0.015f * scale, new Color(0.14f, 0.11f, 0.1f), new Color(0.4f, 0.36f, 0.32f), 20f);
            A.Pommel(grip, "Pommel", -0.075f * scale, 0.02f * scale, A.Brass);
            A.Guard(grip, "Guard", 0.058f * scale, 0.16f * scale, 0.008f * scale, A.Brass, 22f);
            A.Put(grip, "Blade", A.Blade(0.3f * scale, 0.02f * scale, 0.0045f * scale, 0.6f, 0.28f, 0.7f), Mat.Steel, A.BrightSteel, new Vector3(0f, 0.07f * scale, 0f));
        }

        public static ViewModel BuildFangViewModel(Transform camera, Color teamColor)
        {
            var root = MeshKit.Pivot(camera, "ViewModel", Vector3.zero);
            var leather = new Color(0.32f, 0.27f, 0.24f);

            var right = MeshKit.Pivot(root, "RightHand", new Vector3(0.3f, -0.36f, 0.62f), new Vector3(-10f, -10f, -15f));
            A.Forearm(right, HandStyle.Glove, leather, teamColor);
            var fangGrip = MeshKit.Pivot(right, "Grip", new Vector3(0f, 0.01f, 0.02f), new Vector3(-10f, 0f, 0f));
            A.Fist(fangGrip, HandStyle.Glove, 0.023f, 180f, -0.015f);
            var fang = MeshKit.Pivot(fangGrip, "Fang", new Vector3(-0.02f, -0.02f, 0f), new Vector3(0f, -15f, 0f));
            BuildFang(fang, 1.35f);
            MeshKit.Pivot(fangGrip, "TipMark", new Vector3(0f, 0.3f, 0f));
            MeshKit.Pivot(fangGrip, "EdgeMark", new Vector3(0f, 0.15f, 0f));

            var left = MeshKit.Pivot(root, "LeftHand", new Vector3(-0.3f, -0.36f, 0.5f), new Vector3(-25f, 10f, 15f));
            A.Forearm(left, HandStyle.Glove, leather, teamColor);
            var grip = MeshKit.Pivot(left, "Grip", new Vector3(0f, 0.01f, 0.02f), new Vector3(-10f, 0f, 0f));
            A.Fist(grip, HandStyle.Glove, 0.015f, 0f);
            BuildParry(grip, 0.85f);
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
            var trim = Color.Lerp(teamColor, A.Brass, 0.5f);

            var main = MeshKit.Pivot(root, "MaulHand", new Vector3(0.4f, -0.56f, 0.62f), new Vector3(-30f, -14f, 10f));
            A.Forearm(main, HandStyle.Plate, teamColor * 0.8f, trim);
            var haft = MeshKit.Pivot(main, "Haft", new Vector3(0f, 0.02f, 0.02f), new Vector3(42f, 0f, -22f));
            A.Fist(haft, HandStyle.Plate, 0.025f, 180f);
            A.Put(haft, "Shaft", I.Lathe("maulHaft", new[] { new Vector2(0.026f, -0.34f), new Vector2(0.022f, -0.1f), new Vector2(0.024f, 0.45f), new Vector2(0.03f, 0.62f) }, 10), Mat.Wood, A.Ash * 0.8f, Vector3.zero);
            A.Wrap(haft, "Grip", -0.31f, -0.08f, 0.025f, A.Hide, A.Cord);
            A.Band(haft, "Strap", 0.22f, 0.026f, 0.03f, A.Brass, 6);
            A.Pommel(haft, "Pommel", -0.36f, 0.038f, A.Brass);
            foreach (float s in new[] { -1f, 1f }) A.Put(haft, "Langet", I.Slab(new Vector3(0.006f, 0.2f, 0.018f)), Mat.Steel, A.Iron, new Vector3(s * 0.028f, 0.52f, 0f));

            var head = MeshKit.Pivot(haft, "Head", new Vector3(0f, 0.66f, 0f), new Vector3(0f, 0f, 90f));
            head.localScale = Vector3.one * 0.8f;
            A.Put(head, "Yoke", I.Slab(new Vector3(0.09f, 0.3f, 0.09f)), Mat.Steel, A.Iron, Vector3.zero);
            foreach (float y in new[] { -0.1f, 0.1f })
                I.Rivets(head, "YokeRivet", new Vector3(0f, y, 0f), Vector3.up, 0.047f, 4, 0.006f, A.Brass, 0.78f);
            A.Put(head, "Bell", I.Lathe("graveBellHq", new[] { new Vector2(0.001f, 0.17f), new Vector2(0.05f, 0.162f), new Vector2(0.072f, 0.12f), new Vector2(0.08f, 0.05f), new Vector2(0.09f, -0.02f), new Vector2(0.11f, -0.07f), new Vector2(0.122f, -0.095f), new Vector2(0.112f, -0.1f), new Vector2(0.09f, -0.07f), new Vector2(0.001f, 0.0f) }, 14), Mat.Gold, BellBronze, new Vector3(0f, -0.02f, 0f));
            foreach (float y in new[] { 0.02f, 0.09f }) A.Put(head, "BellBand", I.Torus(y > 0.05f ? 0.074f : 0.086f, 0.0045f, 36, 6), Mat.Gold, BellBronze * 1.25f, new Vector3(0f, y - 0.02f, 0f));
            var lip = MeshKit.Part(head, "Lip", I.Torus(0.117f, 0.007f, 48, 8), Mat.Glow, new Vector3(0f, -0.115f, 0f));
            ArtLibrary.SetGlow(lip.GetComponent<Renderer>(), A.Hot(GraveToll, 1.4f));
            A.Put(head, "Clapper", I.Orb(0.032f, 16, 12), Mat.Steel, A.DarkIron * 1.4f, new Vector3(0f, -0.085f, 0f));
            A.Put(head, "Face", I.Lathe("maulFace", new[] { new Vector2(0.06f, 0f), new Vector2(0.07f, 0.01f), new Vector2(0.075f, 0.07f), new Vector2(0.07f, 0.085f), new Vector2(0.056f, 0.09f), new Vector2(0.001f, 0.092f) }, 12), Mat.Steel, new Color(0.5f, 0.5f, 0.55f), new Vector3(0f, 0.155f, 0f));
            A.Put(head, "FaceRim", I.Torus(0.072f, 0.006f, 36, 6), Mat.Gold, A.Brass, new Vector3(0f, 0.16f, 0f));
            I.Rivets(head, "FaceRivet", new Vector3(0f, 0.2f, 0f), Vector3.up, 0.076f, 8, 0.0055f, A.Brass);
            MeshKit.Pivot(haft, "TipMark", new Vector3(0f, 0.8f, 0f));
            MeshKit.Pivot(haft, "EdgeMark", new Vector3(0f, 0.55f, 0f));

            var off = MeshKit.Pivot(root, "BraceHand", new Vector3(0.16f, -0.56f, 0.52f), new Vector3(-30f, 6f, -20f));
            A.Forearm(off, HandStyle.Plate, teamColor * 0.8f, trim);
            A.Fist(MeshKit.Pivot(off, "Clench", new Vector3(0f, 0.02f, 0.02f), new Vector3(42f, 0f, -22f)), HandStyle.Plate, 0.006f);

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
            A.Forearm(hand, HandStyle.Robe, white, brass);
            var chain = MeshKit.Pivot(hand, "Chain", new Vector3(0f, 0.02f, 0.04f));
            chain.localRotation = Quaternion.Inverse(Quaternion.Euler(handEuler));
            A.Fist(MeshKit.Pivot(hand, "Hold", new Vector3(0f, 0.02f, 0.04f), Quaternion.Inverse(Quaternion.Euler(handEuler)).eulerAngles), HandStyle.Robe, 0.008f, 180f, -0.01f);

            A.Put(chain, "TopRing", I.Torus(0.016f, 0.004f, 20, 6), Mat.Gold, brass, new Vector3(0f, 0.005f, 0f), new Vector3(90f, 0f, 0f));
            I.Chain(chain, "Link", new Vector3(0f, -0.01f, 0f), new Vector3(0f, -0.2f, 0f), 0.022f, brass);
            var body = MeshKit.Pivot(chain, "Censer", new Vector3(0f, -0.3f, 0f));
            body.localScale = Vector3.one * 0.72f;
            A.Put(body, "Crown", I.Torus(0.012f, 0.003f, 16, 6), Mat.Gold, brass, Vector3.up * 0.145f, new Vector3(90f, 0f, 0f));
            foreach (float a in new[] { 0f, 120f, 240f })
            {
                var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                I.Chain(body, "Strand", Vector3.up * 0.14f, dir * 0.064f + Vector3.up * 0.01f, 0.014f, brass);
            }
            A.Put(body, "Bowl", I.Lathe("censerBowlHq", new[] { new Vector2(0.001f, -0.075f), new Vector2(0.03f, -0.07f), new Vector2(0.056f, -0.05f), new Vector2(0.068f, -0.02f), new Vector2(0.07f, 0f), new Vector2(0.066f, 0.012f) }, 14), Mat.Gold, brass, Vector3.zero);
            A.Put(body, "Belt", I.Torus(0.07f, 0.005f, 40, 6), Mat.Gold, brass * 1.15f, Vector3.zero);
            for (int i = 0; i < 8; i++)
            {
                var dir = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward;
                A.Put(body, "Boss" + i, I.Orb(0.007f, 10, 6), Mat.Gold, brass * 1.2f, dir * 0.06f + Vector3.down * 0.035f);
            }
            A.Put(body, "Foot", I.Lathe("censerFoot", new[] { new Vector2(0.02f, 0f), new Vector2(0.032f, -0.012f), new Vector2(0.034f, -0.02f), new Vector2(0.001f, -0.022f) }, 12), Mat.Gold, brass, new Vector3(0f, -0.075f, 0f));
            A.Put(body, "Lid", I.Lathe("censerLidHq", new[] { new Vector2(0.066f, 0.014f), new Vector2(0.06f, 0.04f), new Vector2(0.04f, 0.066f), new Vector2(0.03f, 0.075f), new Vector2(0.014f, 0.09f), new Vector2(0.001f, 0.094f) }, 14), Mat.Gold, brass * 0.85f, Vector3.zero);
            var coals = MeshKit.Part(body, "Coals", I.Orb(0.058f, 18, 10), Mat.Glow, new Vector3(0f, 0.012f, 0f), Vector3.zero, new Vector3(1f, 0.35f, 1f));
            ArtLibrary.SetGlow(coals.GetComponent<Renderer>(), A.Hot(CenserSmoke, 1.3f));
            for (int i = 0; i < 6; i++)
            {
                var dir = Quaternion.Euler(0f, i * 60f + 30f, 0f) * Vector3.forward;
                A.Glow(body, "Vent" + i, I.Gem(0.009f, 0.03f, 6), A.Hot(CenserSmoke, 1.4f), dir * 0.054f + Vector3.up * 0.042f, Quaternion.LookRotation(dir).eulerAngles + new Vector3(55f, 0f, 0f));
            }
            A.Put(body, "CrossUpright", I.Slab(new Vector3(0.008f, 0.04f, 0.008f)), Mat.Gold, brass * 1.2f, new Vector3(0f, 0.115f, 0f));
            A.Put(body, "CrossBar", I.Slab(new Vector3(0.026f, 0.008f, 0.008f)), Mat.Gold, brass * 1.2f, new Vector3(0f, 0.122f, 0f));
            SpriteGlow.Attach(body, "smoke_04", new Vector3(0f, 0.14f, 0f), 0.16f, new Color(0.9f, 0.85f, 0.75f, 0.45f), 40f, 0.2f);

            var castHand = MeshKit.Pivot(root, "CastHand", new Vector3(-0.38f, -0.37f, 0.58f), new Vector3(-30f, 24f, 12f));
            A.Forearm(castHand, HandStyle.Robe, white, brass);
            A.Palm(MeshKit.Pivot(castHand, "Open", new Vector3(0f, -0.07f, 0f)), HandStyle.Robe);
            var glow = PalmFlame(castHand, new Color(1f, 0.85f, 0.45f), out var palmLight);

            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return new ViewModel { Root = root, SwordPivot = hand, ShieldPivot = castHand, SpellGlow = glow, SpellLight = palmLight, Pendulum = chain };
        }

        public static readonly Color ThornRed = new Color(0.9f, 0.16f, 0.12f);

        public static ViewModel BuildThornwhipViewModel(Transform camera, Color teamColor)
        {
            var root = MeshKit.Pivot(camera, "ViewModel", Vector3.zero);
            var lashColor = new Color(0.32f, 0.12f, 0.1f);
            var thornColor = new Color(0.75f, 0.68f, 0.55f);

            var right = MeshKit.Pivot(root, "WhipHand", new Vector3(0.36f, -0.42f, 0.6f), new Vector3(-24f, -10f, 16f));
            A.Forearm(right, HandStyle.Bare, PaleSkin, PaleSkin);
            var grip = MeshKit.Pivot(right, "Grip", new Vector3(0f, 0.02f, 0.02f), new Vector3(-10f, 0f, 0f));
            A.Fist(grip, HandStyle.Bare, 0.022f, 180f, 0.03f);
            A.Put(grip, "Handle", I.Lathe("whipHandleHq", new[] { new Vector2(0.03f, -0.1f), new Vector2(0.024f, -0.07f), new Vector2(0.02f, 0.13f), new Vector2(0.027f, 0.165f), new Vector2(0.014f, 0.2f) }, 10), Mat.Bone, new Color(0.82f, 0.76f, 0.64f), Vector3.zero);
            for (int i = 0; i < 4; i++)
                A.Put(grip, "Bind" + i, I.Torus(0.022f, 0.004f, 20, 6), Mat.Leather, new Color(0.3f, 0.08f, 0.06f), new Vector3(0f, -0.04f + i * 0.05f, 0f), new Vector3(i % 2 == 0 ? 10f : -10f, 0f, 0f));
            A.Put(grip, "Knob", I.Orb(0.028f, 16, 10), Mat.Bone, new Color(0.7f, 0.64f, 0.52f), new Vector3(0f, -0.105f, 0f), Vector3.zero, new Vector3(1f, 0.8f, 1f));
            var coil = MeshKit.Pivot(grip, "Coil", new Vector3(0.02f, 0.17f, 0.03f), new Vector3(18f, 0f, -24f));
            coil.localScale = Vector3.one * 0.62f;
            for (int c = 0; c < 3; c++)
            {
                float rr = 0.075f - c * 0.006f;
                A.Put(coil, "Loop" + c, I.Torus(rr, 0.009f, 36, 8), Mat.Leather, lashColor * (1f + c * 0.08f), new Vector3(0f, 0.07f, c * 0.016f), new Vector3(90f, c * 21f, 0f));
                for (int t = 0; t < 9; t++)
                {
                    float a = (t * 40f + c * 23f) * Mathf.Deg2Rad;
                    var at = new Vector3(Mathf.Cos(a) * rr, 0.07f + Mathf.Sin(a) * rr, c * 0.016f);
                    A.Put(coil, "Thorn", I.Thorn(0.0065f, 0.02f), Mat.Bone, thornColor, at, new Vector3(0f, 0f, a * Mathf.Rad2Deg - 90f));
                }
            }
            var tail = MeshKit.Pivot(coil, "Tail", new Vector3(0.07f, 0.02f, 0.03f));
            var lash = A.Curve(Vector3.zero, new Vector3(0.03f, -0.14f, 0.05f), new Vector3(0.05f, -0.25f, 0.2f), 12);
            A.Put(tail, "Lash", A.Sweep("thornLash", lash, 0.008f, 0.004f, 7), Mat.Leather, lashColor, Vector3.zero);
            for (int i = 2; i < 11; i += 2)
                A.Put(tail, "LashThorn" + i, I.Thorn(0.004f, 0.016f), Mat.Bone, thornColor, lash[i], new Vector3(0f, 0f, i * 40f));
            A.Put(tail, "Barb", I.Thorn(0.014f, 0.05f), Mat.Steel, new Color(0.45f, 0.42f, 0.4f), lash[lash.Length - 1], Toward(lash[lash.Length - 1] - lash[lash.Length - 2]));
            A.Glow(tail, "Blood", I.Orb(0.008f, 10, 8), A.Hot(ThornRed, 1.3f), lash[lash.Length - 1] + new Vector3(0f, -0.012f, 0.01f), Vector3.zero, new Vector3(1f, 1.6f, 1f));
            var tip = MeshKit.Pivot(grip, "TipMark", new Vector3(0f, 0.32f, 0f));
            var edge = MeshKit.Pivot(grip, "EdgeMark", new Vector3(0f, 0.18f, 0f));

            var left = MeshKit.Pivot(root, "ScourgeHand", new Vector3(-0.42f, -0.48f, 0.62f), new Vector3(-30f, 20f, 8f));
            A.Forearm(left, HandStyle.Bare, PaleSkin, PaleSkin);
            var sc = MeshKit.Pivot(left, "Scourge", new Vector3(0f, 0.02f, 0.04f), new Vector3(-150f, 0f, 0f));
            A.Fist(sc, HandStyle.Bare, 0.016f, 0f);
            A.Wrap(sc, "Grip", -0.06f, 0.08f, 0.016f, new Color(0.3f, 0.12f, 0.1f), new Color(0.5f, 0.2f, 0.15f));
            A.Pommel(sc, "Pommel", 0.09f, 0.02f, A.DarkIron * 1.5f);
            for (int i = 0; i < 5; i++)
            {
                var dir = Quaternion.Euler(0f, i * 72f, 0f) * Vector3.forward;
                var cord = A.Curve(new Vector3(0f, -0.065f, 0f), new Vector3(0f, -0.16f, 0f) + dir * 0.03f, new Vector3(0f, -0.27f, 0f) + dir * 0.06f, 8);
                A.Put(sc, "Cord" + i, A.Sweep("scourgeCord" + i, cord, 0.005f, 0.004f, 6), Mat.Leather, lashColor, Vector3.zero);
                A.Put(sc, "Lead" + i, I.Orb(0.011f, 12, 8), Mat.Steel, A.DarkIron * 1.6f, cord[cord.Length - 1]);
            }
            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return new ViewModel { Root = root, SwordPivot = right, ShieldPivot = left, TipR = tip, EdgeR = edge };
        }

        public static ViewModel BuildBellowsViewModel(Transform camera, Color teamColor)
        {
            var root = MeshKit.Pivot(camera, "ViewModel", Vector3.zero);
            var coat = new Color(0.16f, 0.14f, 0.12f);
            var brass = new Color(0.72f, 0.55f, 0.3f);
            var oak = new Color(0.34f, 0.22f, 0.14f);

            var hand = MeshKit.Pivot(root, "BellowsHand", new Vector3(0.3f, -0.36f, 0.56f), new Vector3(4f, -6f, 0f));
            A.Forearm(hand, HandStyle.Glove, coat, brass);
            var body = MeshKit.Pivot(hand, "Bellows", new Vector3(0f, 0.05f, 0.12f));
            A.Fist(MeshKit.Pivot(body, "Hold", new Vector3(0f, -0.07f, -0.12f), new Vector3(90f, 0f, 0f)), HandStyle.Glove, 0.011f, 180f);
            foreach (float y in new[] { -0.045f, 0.045f })
            {
                A.Put(body, "Board", I.Lathe("bellowsBoardHq", new[] { new Vector2(0.001f, -0.008f), new Vector2(0.088f, -0.008f), new Vector2(0.092f, 0f), new Vector2(0.088f, 0.008f), new Vector2(0.001f, 0.008f) }, 12), Mat.Wood, oak, new Vector3(0f, y, 0f), new Vector3(0f, 60f, 0f), new Vector3(1f, 1f, 1.5f));
                A.Put(body, "Inlay", I.Torus(0.05f, 0.003f, 32, 6), Mat.Gold, brass, new Vector3(0f, y * 1.2f, 0f), Vector3.zero, new Vector3(1f, 1f, 1.4f));
                A.Put(body, "Boss", I.Cabochon(0.018f, 0.008f), Mat.Gold, brass, new Vector3(0f, y > 0f ? y + 0.008f : y - 0.008f, 0f), new Vector3(y > 0f ? 0f : 180f, 0f, 0f));
                A.Put(body, "Handle", I.Slab(new Vector3(0.024f, 0.012f, 0.1f)), Mat.Wood, oak * 0.9f, new Vector3(0f, y * 1.55f, -0.11f), new Vector3(y > 0f ? -14f : 14f, 0f, 0f));
            }
            for (int i = 0; i < 5; i++)
                A.Put(body, "Pleat" + i, I.Torus(0.084f, 0.007f, 36, 6), Mat.Leather, new Color(0.22f, 0.16f, 0.12f) * (i % 2 == 0 ? 1f : 0.85f), new Vector3(0f, -0.032f + i * 0.016f, 0f), Vector3.zero, new Vector3(1f, 1f, 1.45f));
            A.Put(body, "Beak", I.Lathe("bellowsBeakHq", new[] { new Vector2(0.03f, 0f), new Vector2(0.024f, 0.06f), new Vector2(0.016f, 0.16f), new Vector2(0.009f, 0.24f), new Vector2(0.006f, 0.27f), new Vector2(0.001f, 0.272f) }, 10), Mat.Gold, brass, new Vector3(0f, 0f, 0.1f), new Vector3(90f, 0f, 0f));
            foreach (float z in new[] { 0.105f, 0.2f }) A.Put(body, "Collar", I.Torus(z < 0.15f ? 0.03f : 0.019f, 0.004f, 22, 6), Mat.Gold, brass * 1.15f, new Vector3(0f, 0f, z), new Vector3(90f, 0f, 0f));
            var vent = MeshKit.Part(body, "Nostril", I.Orb(0.008f, 10, 6), Mat.Glow, new Vector3(0f, 0f, 0.36f));
            ArtLibrary.SetGlow(vent.GetComponent<Renderer>(), A.Hot(PlagueGreen, 1.3f));

            var jar = MeshKit.Pivot(body, "Reservoir", new Vector3(0f, 0.11f, -0.01f));
            A.Put(jar, "Base", I.Lathe("bellowsJarBase", new[] { new Vector2(0.03f, 0f), new Vector2(0.046f, 0.004f), new Vector2(0.046f, 0.012f), new Vector2(0.036f, 0.014f) }, 12), Mat.Gold, brass, new Vector3(0f, -0.056f, 0f));
            for (int i = 0; i < 4; i++)
            {
                var dir = Quaternion.Euler(0f, i * 90f + 45f, 0f) * Vector3.forward;
                A.Put(jar, "Cage" + i, A.Sweep("bellowsCage", A.Curve(dir * 0.044f + Vector3.down * 0.045f, dir * 0.052f, dir * 0.04f + Vector3.up * 0.055f, 7), 0.0028f, 0.0028f, 6), Mat.Gold, brass, Vector3.zero);
            }
            A.Put(jar, "Cap", I.Lathe("bellowsJarCap", new[] { new Vector2(0.04f, 0f), new Vector2(0.036f, 0.008f), new Vector2(0.018f, 0.014f), new Vector2(0.016f, 0.026f), new Vector2(0.001f, 0.028f) }, 12), Mat.Gold, brass, new Vector3(0f, 0.052f, 0f));
            A.Put(jar, "Band", I.Torus(0.043f, 0.0035f, 32, 6), Mat.Gold, brass * 1.1f, new Vector3(0f, 0.012f, 0f));
            var levels = new Renderer[5];
            for (int i = 0; i < levels.Length; i++)
            {
                float y = -0.036f + i * 0.016f;
                float r = Mathf.Lerp(0.034f, 0.04f, Mathf.Sin((i + 0.5f) / levels.Length * Mathf.PI));
                var level = MeshKit.Part(jar, "Level" + i, I.Tube(r, r, 0.014f, 12), Mat.Glow, new Vector3(0f, y - 0.007f, 0f));
                levels[i] = level.GetComponent<Renderer>();
                ArtLibrary.SetGlow(levels[i], PlagueGreen * (1f + 0.12f * i));
            }
            A.Rod(jar, "Neck", new Vector3(0f, -0.05f, 0.01f), new Vector3(0f, -0.09f, 0.05f), 0.007f, 0.007f, Mat.Gold, brass);

            var vialHand = MeshKit.Pivot(root, "VialHand", new Vector3(-0.38f, -0.39f, 0.58f), new Vector3(-30f, 24f, 12f));
            A.Forearm(vialHand, HandStyle.Glove, coat, brass);
            A.Fist(vialHand, HandStyle.Glove, 0.03f, 0f, 0.035f);
            var flask = MeshKit.Pivot(vialHand, "Flask", new Vector3(0.005f, 0.06f, 0.05f));
            var glass = MeshKit.Part(flask, "Glass", I.Lathe("pdFlaskHq", new[] { new Vector2(0.001f, 0f), new Vector2(0.03f, 0.004f), new Vector2(0.042f, 0.018f), new Vector2(0.045f, 0.045f), new Vector2(0.03f, 0.07f), new Vector2(0.014f, 0.082f), new Vector2(0.014f, 0.11f), new Vector2(0.001f, 0.112f) }, 12), Mat.Glow, Vector3.zero);
            ArtLibrary.SetGlow(glass.GetComponent<Renderer>(), A.Hot(PlagueGreen, 1.05f));
            A.Put(flask, "Cork", I.Tube(0.015f, 0.017f, 0.025f, 10), Mat.Wood, new Color(0.6f, 0.45f, 0.3f), new Vector3(0f, 0.108f, 0f));
            A.Put(flask, "NeckBand", I.Torus(0.016f, 0.003f, 18, 6), Mat.Gold, brass, new Vector3(0f, 0.09f, 0f));

            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var vm = new ViewModel { Root = root, SwordPivot = hand, ShieldPivot = vialHand, SpellGlow = glass.GetComponent<Renderer>(), Charges = levels };
            vm.ShowCharges(1f);
            return vm;
        }
    }
}
