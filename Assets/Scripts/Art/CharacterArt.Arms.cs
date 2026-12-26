using System.Collections.Generic;
using Deepbound.Classes;
using UnityEngine;
using A = Deepbound.Art.ArmoryKit;
using I = Deepbound.Art.ItemKit;

namespace Deepbound.Art
{
    public static partial class CharacterArt
    {
        public static int PathOverride = -1;

        private static readonly Color ArmCopper = new Color(0.74f, 0.44f, 0.27f), ArmSilver = new Color(0.78f, 0.8f, 0.85f), ArmGilt = new Color(0.88f, 0.68f, 0.32f),
            ArmLinen = new Color(0.68f, 0.62f, 0.52f), ArmBlood = new Color(0.42f, 0.06f, 0.05f), ArmVelvet = new Color(0.46f, 0.08f, 0.1f),
            HolyGlow = new Color(1f, 0.85f, 0.45f), ShadowGlow = new Color(0.62f, 0.4f, 1f);

        private static int PathOf(Transform t)
        {
            if (PathOverride >= 0) return PathOverride;
            var progress = t.GetComponentInParent<Progression.PlayerProgress>();
            return progress != null && progress.ClassWeaponHeld ? progress.WeaponPath.Value : 0;
        }

        private static Color TrimOf(ClassId cls, Color team) => cls == ClassId.Cleric || cls == ClassId.PlagueDoctor ? A.Brass : Color.Lerp(team, A.Brass, 0.5f);

        private static Transform Scaled(Transform parent, string name, float scale, Vector3 at = default, Vector3 euler = default)
        {
            var t = MeshKit.Pivot(parent, name, at, euler);
            t.localScale = Vector3.one * scale;
            return t;
        }

        private static Dictionary<Renderer, Renderer> FinishViewModel(Transform root, params Transform[] hands)
        {
            var map = new Dictionary<Renderer, Renderer>();
            foreach (var hand in hands)
                foreach (var kv in MeshKit.MergeParts(hand)) map[kv.Key] = kv.Value;
            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return map;
        }

        private static Renderer Remap(Dictionary<Renderer, Renderer> map, Renderer r) => r != null && map.TryGetValue(r, out var merged) ? merged : r;

        private static Vector3[] Helix(float y0, float y1, float radius, float turns, float phase, int n)
        {
            var pts = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (n - 1f), a = phase + t * turns * Mathf.PI * 2f;
                pts[i] = new Vector3(Mathf.Cos(a) * radius, Mathf.Lerp(y0, y1, t), Mathf.Sin(a) * radius);
            }
            return pts;
        }

        private static Vector3[] Join(Vector3[] a, Vector3[] b)
        {
            var pts = new Vector3[a.Length + b.Length - 1];
            a.CopyTo(pts, 0);
            for (int i = 1; i < b.Length; i++) pts[a.Length + i - 1] = b[i];
            return pts;
        }

        private static void FinishArms(HumanoidRig rig)
        {
            A.BakeWeapons(rig.transform);
            WeaponPulse.Attach(rig);
        }

        private static Vector3 Sphere(int i, int n)
        {
            float phi = Mathf.Acos(1f - 2f * (i + 0.5f) / n), th = i * 2.39996f;
            return new Vector3(Mathf.Sin(phi) * Mathf.Cos(th), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(th));
        }

        private static Hold KnightSword(Transform grip, float scale, int path, float yaw = 0f)
        {
            var r = Scaled(grip, "Sword", scale, default, new Vector3(0f, yaw, 0f));
            var steel = A.BrightSteel * 0.95f;
            var fit = path == 2 ? A.DarkIron * 1.6f : A.Brass;
            if (path == 1)
            {
                A.Wrap(r, "Grip", -0.24f, 0.08f, 0.021f, A.Hide, A.Cord);
                A.Band(r, "GripRing", -0.08f, 0.0225f, 0.012f, fit);
                A.Pommel(r, "Pommel", -0.275f, 0.036f, fit);
                A.Guard(r, "Guard", 0.1f, 0.4f, 0.019f, fit, 18f);
                A.Put(r, "Blade", A.Blade(1.22f, 0.043f, 0.0068f, 0.62f, 0.15f, 0.7f), Mat.Steel, steel, new Vector3(0f, 0.115f, 0f));
                A.Put(r, "Ricasso", A.Block(new Vector3(0.094f, 0.12f, 0.019f)), Mat.Leather, A.Hide * 0.85f, new Vector3(0f, 0.2f, 0f));
                for (int i = 0; i < 3; i++)
                    A.Put(r, "RicassoCord" + i, A.Block(new Vector3(0.098f, 0.008f, 0.022f)), Mat.Leather, A.Cord, new Vector3(0f, 0.155f + i * 0.045f, 0f), new Vector3(0f, 0f, i % 2 == 0 ? 6f : -6f));
                foreach (float s in new[] { -1f, 1f })
                    A.Put(r, "Lug", A.Sweep("greatLug", A.Curve(new Vector3(s * 0.034f, 0.275f, 0f), new Vector3(s * 0.08f, 0.27f, 0f), new Vector3(s * 0.096f, 0.305f, 0f), 7), 0.009f, 0.0018f, 6, 0.7f, true), Mat.Steel, steel, Vector3.zero);
                return new Hold(1.335f, 0.5f, 0.3f, 1.1f, 0.03f);
            }
            A.Wrap(r, "Grip", -0.085f, 0.085f, 0.0195f, A.Hide, A.Cord);
            if (path == 2) A.Pommel(r, "Pommel", -0.115f, 0.032f, fit, true);
            else
            {
                A.Put(r, "Pommel", A.Turn("wheelPommel", new[]
                {
                    new Vector2(0.001f, -0.012f), new Vector2(0.026f, -0.012f), new Vector2(0.036f, -0.009f), new Vector2(0.04f, -0.004f),
                    new Vector2(0.04f, 0.004f), new Vector2(0.036f, 0.009f), new Vector2(0.026f, 0.012f), new Vector2(0.001f, 0.012f),
                }, 16), Mat.Gold, fit, new Vector3(0f, -0.12f, 0f), new Vector3(90f, 0f, 0f));
                foreach (float z in new[] { -0.012f, 0.012f })
                    A.Put(r, "PommelBoss", I.Orb(0.015f, 8, 6), Mat.Gold, fit * 1.12f, new Vector3(0f, -0.12f, z), Vector3.zero, new Vector3(1f, 1f, 0.45f));
                A.Put(r, "Peen", I.Orb(0.009f, 6, 4), Mat.Steel, steel, new Vector3(0f, -0.162f, 0f));
            }
            A.Guard(r, "Guard", 0.1f, 0.25f, 0.015f, fit, path == 3 ? 0f : 10f);
            if (path == 3) A.Put(r, "SideRing", I.Torus(0.028f, 0.0045f, 12, 4), Mat.Gold, fit, new Vector3(0f, 0.105f, 0.03f));
            A.Put(r, "Blade", A.Blade(0.8f, 0.029f, 0.0056f, 0.55f, 0.2f, 0.74f), Mat.Steel, steel, new Vector3(0f, 0.115f, 0f));
            foreach (float z in new[] { -1f, 1f })
                A.Put(r, "Maker", A.Block(new Vector3(0.011f, 0.011f, 0.002f)), Mat.Gold, A.Brass, new Vector3(0f, 0.18f, z * 0.0046f), new Vector3(0f, 0f, 45f));
            return new Hold(0.915f, 0.36f, 0.16f, 0.8f, 0.02f);
        }

        private static Vector2[] Mirrored(List<Vector2> right)
        {
            for (int i = right.Count - 2; i >= 1; i--) right.Add(new Vector2(-right[i].x, right[i].y));
            return right.ToArray();
        }

        private static Vector2[] HeaterOutline()
        {
            const float w = 0.26f, top = 0.32f, bottom = -0.42f;
            var pts = new List<Vector2>();
            for (int i = 0; i <= 3; i++)
            {
                float x = w * i / 3f;
                pts.Add(new Vector2(x, top + 0.02f * (1f - x * x / (w * w))));
            }
            var ctrl = new Vector2(w, -0.14f);
            for (int i = 1; i <= 9; i++)
            {
                float t = i / 9f;
                pts.Add(Vector2.Lerp(Vector2.Lerp(new Vector2(w, top), ctrl, t), Vector2.Lerp(ctrl, new Vector2(0f, bottom), t), t));
            }
            return Mirrored(pts);
        }

        private static Vector2[] TowerOutline()
        {
            const float w = 0.27f, top = 0.5f, bottom = -0.55f;
            var pts = new List<Vector2>();
            for (int i = 0; i <= 4; i++)
            {
                float x = w * i / 4f;
                pts.Add(new Vector2(x, top + 0.08f * (1f - x * x / (w * w))));
            }
            pts.Add(new Vector2(w, 0.2f));
            pts.Add(new Vector2(w, -0.1f));
            pts.Add(new Vector2(w, -0.4f));
            pts.Add(new Vector2(w * 0.94f, bottom + 0.06f));
            pts.Add(new Vector2(w * 0.76f, bottom + 0.012f));
            pts.Add(new Vector2(w * 0.4f, bottom));
            pts.Add(new Vector2(0f, bottom));
            return Mirrored(pts);
        }

        private static void KnightShield(Transform mount, Color team, float scale, int path)
        {
            var r = Scaled(mount, "Shield", scale);
            bool tower = path == 3;
            var o = tower ? TowerOutline() : HeaterOutline();
            var c = A.Centroid(o);
            float bow = tower ? 0.07f : 0.035f;
            const float th = 0.016f;
            string k = tower ? "tower" : "heater";
            var fit = path == 2 ? A.DarkIron * 1.7f : A.Brass;
            A.Put(r, "ShieldBoard", A.Plate(k, o, bow, th), Mat.Wood, A.DarkWood * 1.5f, Vector3.zero);
            var face = A.Shrink(o, 0.9f);
            float fz = th + 0.19f * bow + 0.004f, fb = bow * 0.81f;
            A.Put(r, "ShieldFace", A.Plate(k + "Face", face, fb, 0.004f), Mat.Cloth, team, new Vector3(0f, 0f, fz));
            Vector3 On(Vector2 p, float lift) => new Vector3(p.x, p.y, fz + 0.004f + A.PlateDepth(face, p, fb) + lift);
            Vector3[] Line(Vector2 a, Vector2 b, float lift)
            {
                var pts = new Vector3[11];
                for (int i = 0; i < pts.Length; i++) pts[i] = On(Vector2.Lerp(a, b, i / 10f), lift);
                return pts;
            }
            var loop = new Vector3[o.Length + 1];
            for (int i = 0; i < loop.Length; i++) loop[i] = o[i % o.Length];
            A.Put(r, "Rim", A.Sweep(k + "Rim", loop, 0.02f, 0.02f, 8, 0.7f), Mat.Steel, path == 2 ? A.DarkIron * 1.4f : A.Iron, Vector3.zero);
            for (int i = 0; i < o.Length; i += tower ? 7 : 3) A.Put(r, "Stud" + i, I.Orb(0.0075f, 5, 3), Mat.Gold, fit, On(c + (o[i] - c) * 0.84f, 0f));

            float back = -th + bow;
            foreach (float y in new[] { c.y + 0.1f, c.y - 0.1f })
            {
                A.Put(r, "Enarme", A.Block(new Vector3(0.2f, 0.034f, 0.008f)), Mat.Leather, A.Hide, new Vector3(c.x, y, back - 0.012f));
                foreach (float x in new[] { -0.1f, 0.1f }) A.Put(r, "EnarmeRivet", I.Orb(0.006f, 6, 4), Mat.Gold, fit, new Vector3(c.x + x, y, back - 0.016f));
            }
            A.Put(r, "Pad", A.Block(new Vector3(0.11f, 0.12f, 0.018f)), Mat.Cloth, A.Hide * 0.7f, new Vector3(c.x, c.y, back - 0.004f));

            switch (path)
            {
                case 2:
                {
                    foreach (float s in new[] { -1f, 1f })
                    {
                        var a = new Vector2(s * 0.19f, 0.25f);
                        var b = new Vector2(-s * 0.13f, -0.24f);
                        A.Put(r, "Band", A.Sweep("shieldBand", Line(a, b, 0.002f), 0.0045f, 0.0045f, 4, 5f, true), Mat.Steel, A.DarkIron * 1.5f, Vector3.zero);
                        for (int i = 1; i < 6; i += 2) A.Put(r, "BandStud", I.Orb(0.0065f, 5, 3), Mat.Steel, A.Iron * 1.2f, On(Vector2.Lerp(a, b, i / 6f), 0.004f));
                    }
                    var boss = On(c, -0.002f);
                    A.Put(r, "Boss", A.Turn("shieldBoss", new[] { new Vector2(0.075f, 0f), new Vector2(0.072f, 0.012f), new Vector2(0.058f, 0.03f), new Vector2(0.032f, 0.044f), new Vector2(0.001f, 0.048f) }, 16), Mat.Steel, A.Iron * 1.15f, boss, new Vector3(90f, 0f, 0f));
                    A.Put(r, "BossRing", I.Torus(0.075f, 0.006f, 24, 5), Mat.Steel, A.DarkIron * 1.6f, boss, new Vector3(90f, 0f, 0f));
                    A.Studs(r, "BossRivet", boss + Vector3.forward * 0.006f, Vector3.forward, 0.066f, 8, 0.006f, A.Iron * 1.3f);
                    A.Put(r, "Spike", A.Spike(0.024f, 0.16f, 8), Mat.Steel, A.BrightSteel * 0.9f, boss + Vector3.forward * 0.04f, new Vector3(90f, 0f, 0f));
                    for (int i = 1; i < o.Length; i += 3)
                    {
                        var d = (o[i] - c).normalized;
                        A.Put(r, "RimSpike" + i, A.Spike(0.011f, 0.075f, 8), Mat.Steel, A.BrightSteel * 0.85f, new Vector3(o[i].x + d.x * 0.012f, o[i].y + d.y * 0.012f, 0f), Toward(new Vector3(d.x, d.y, 0.3f)));
                    }
                    break;
                }
                case 3:
                {
                    A.Put(r, "Ridge", A.Sweep("towerRidge", Line(new Vector2(0f, 0.5f), new Vector2(0f, -0.47f), 0f), 0.012f, 0.012f, 8), Mat.Steel, A.Iron * 1.1f, Vector3.zero);
                    foreach (float y in new[] { 0.32f, -0.05f, -0.38f })
                    {
                        var a = new Vector2(-0.235f, y);
                        var b = new Vector2(0.235f, y);
                        A.Put(r, "Band", A.Sweep("towerBand", Line(a, b, 0.002f), 0.005f, 0.005f, 4, 4f, true), Mat.Steel, A.DarkIron * 1.5f, Vector3.zero);
                        for (int i = 0; i <= 6; i += 2) A.Put(r, "BandStud", I.Orb(0.0065f, 5, 3), Mat.Gold, A.Brass, On(Vector2.Lerp(a, b, i / 6f), 0.006f));
                    }
                    var med = On(new Vector2(0f, 0.14f), 0.004f);
                    A.Put(r, "Medallion", A.Turn("towerMedal", new[] { new Vector2(0.001f, 0f), new Vector2(0.06f, 0f), new Vector2(0.064f, 0.006f), new Vector2(0.058f, 0.014f), new Vector2(0.02f, 0.02f), new Vector2(0.001f, 0.024f) }, 12), Mat.Gold, A.Brass, med, new Vector3(90f, 0f, 0f));
                    var medal = MeshKit.Pivot(r, "MedalLine", med + Vector3.forward * 0.013f, new Vector3(90f, 0f, 0f));
                    A.Put(medal, "Line", I.Torus(0.045f, 0.0028f, 24, 4), Mat.Gold, A.Brass * 1.15f, Vector3.zero);
                    for (int i = 0; i < 8; i++) A.Put(medal, "MedalStud" + i, I.Orb(0.0039f, 5, 3), Mat.Gold, A.Brass * 1.3f, Quaternion.Euler(0f, i * 45f, 0f) * new Vector3(0.045f, 0f, 0f));
                    A.Put(r, "MedalBoss", I.Cabochon(0.018f, 0.012f), Mat.Gold, A.Brass * 1.2f, med + Vector3.forward * 0.018f, new Vector3(90f, 0f, 0f));
                    break;
                }
                default:
                {
                    A.Put(r, "CrossV", A.Sweep("shieldCrossV", Line(new Vector2(0f, 0.27f), new Vector2(0f, -0.3f), 0.002f), 0.0045f, 0.0045f, 4, 6.5f, true), Mat.Gold, A.Brass, Vector3.zero);
                    A.Put(r, "CrossH", A.Sweep("shieldCrossH", Line(new Vector2(-0.2f, 0.1f), new Vector2(0.2f, 0.1f), 0.002f), 0.0045f, 0.0045f, 4, 6.5f, true), Mat.Gold, A.Brass, Vector3.zero);
                    foreach (var end in new[] { new Vector2(0f, 0.27f), new Vector2(0f, -0.3f), new Vector2(-0.2f, 0.1f), new Vector2(0.2f, 0.1f) })
                        A.Put(r, "CrossFoot", I.Orb(0.016f, 8, 6), Mat.Gold, A.Brass * 1.1f, On(end, 0.001f), Vector3.zero, new Vector3(1f, 1f, 0.4f));
                    A.Put(r, "CrossHeart", I.Cabochon(0.022f, 0.012f), Mat.Gold, A.Brass * 1.15f, On(new Vector2(0f, 0.1f), 0.003f), new Vector3(90f, 0f, 0f));
                    break;
                }
            }
        }

        private static Color MageGlow(int path) => path switch
        {
            1 => new Color(1f, 0.5f, 0.15f),
            2 => new Color(0.7f, 0.82f, 1f),
            3 => new Color(0.4f, 1f, 0.85f),
            _ => new Color(0.45f, 0.65f, 1f),
        };

        private static void MageStaff(Transform at, float scale, int path, float below, float above)
        {
            var r = Scaled(at, "Staff", scale);
            var wood = path == 1 ? new Color(0.13f, 0.09f, 0.08f) : path == 3 ? new Color(0.62f, 0.56f, 0.47f) : new Color(0.3f, 0.2f, 0.14f);
            var fit = path == 2 ? ArmCopper : path == 3 ? ArmSilver : A.Brass;
            var glow = MageGlow(path);
            float len = below + above;
            float[] fr = { 0f, 0.04f, 0.2f, 0.24f, 0.28f, 0.5f, 0.55f, 0.6f, 0.8f, 0.86f, 0.9f, 1f };
            float[] rad = { 0.016f, 0.019f, 0.018f, 0.023f, 0.018f, 0.019f, 0.024f, 0.019f, 0.018f, 0.022f, 0.019f, 0.021f };
            var prof = new Vector2[fr.Length];
            for (int i = 0; i < fr.Length; i++) prof[i] = new Vector2(rad[i], -below + fr[i] * len);
            A.Put(r, "Shaft", A.Turn("mageShaft" + below.ToString("F2") + above.ToString("F2"), prof, 7), Mat.Wood, wood, Vector3.zero);
            A.Wrap(r, "Grip", -0.09f, 0.11f, 0.021f, path == 3 ? new Color(0.5f, 0.52f, 0.56f) : A.Hide, A.Cord);
            A.Put(r, "Ferrule", A.Turn("mageFoot", new[] { new Vector2(0.019f, 0f), new Vector2(0.021f, 0.02f), new Vector2(0.013f, 0.05f), new Vector2(0.002f, 0.07f) }, 10), Mat.Gold, fit, new Vector3(0f, -below + 0.01f, 0f), new Vector3(180f, 0f, 0f));
            A.Band(r, "Collar", above - 0.01f, 0.023f, 0.022f, fit, 4);
            float h = above + 0.01f;
            switch (path)
            {
                case 1:
                {
                    A.Band(r, "Hoop", above - 0.2f, 0.021f, 0.014f, A.DarkIron * 1.5f, 4);
                    A.Band(r, "Hoop2", above - 0.36f, 0.021f, 0.014f, A.DarkIron * 1.5f, 4);
                    A.Put(r, "Bowl", A.Turn("infernoBowl", new[] { new Vector2(0.02f, 0f), new Vector2(0.045f, 0.02f), new Vector2(0.058f, 0.05f), new Vector2(0.062f, 0.065f), new Vector2(0.054f, 0.068f), new Vector2(0.044f, 0.05f), new Vector2(0.001f, 0.035f) }, 10), Mat.Steel, A.DarkIron * 1.3f, new Vector3(0f, h, 0f));
                    for (int i = 0; i < 6; i++)
                    {
                        var b = MeshKit.Pivot(r, "Rib" + i, new Vector3(0f, h + 0.06f, 0f), new Vector3(0f, i * 60f, 0f));
                        A.Put(b, "Bar", A.Sweep("infernoRib", A.Curve(new Vector3(0.058f, 0f, 0f), new Vector3(0.088f, 0.08f, 0f), new Vector3(0.012f, 0.17f, 0f), 8), 0.0045f, 0.003f, 5), Mat.Steel, A.DarkIron * 1.5f, Vector3.zero);
                        A.Put(b, "Knot", I.Orb(0.0065f, 6, 4), Mat.Steel, A.DarkIron * 1.7f, new Vector3(0.07f, 0.075f, 0f));
                    }
                    A.Put(r, "Crown", I.Orb(0.014f, 8, 6), Mat.Steel, A.DarkIron * 1.5f, new Vector3(0f, h + 0.235f, 0f));
                    A.Put(r, "Finial", A.Spike(0.008f, 0.05f), Mat.Steel, A.DarkIron * 1.6f, new Vector3(0f, h + 0.245f, 0f));
                    A.Glow(r, "Coal", I.Orb(0.04f, 14, 10), A.Hot(glow, 0.9f), new Vector3(0f, h + 0.08f, 0f), Vector3.zero, new Vector3(1f, 0.8f, 1f));
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i * 72f * Mathf.Deg2Rad;
                        var d = new Vector3(Mathf.Cos(a), 0.9f, Mathf.Sin(a));
                        A.Glow(r, "Cinder" + i, I.Gem(0.014f, 0.045f, 5), A.Hot(new Color(1f, 0.72f, 0.3f), 1.2f), new Vector3(Mathf.Cos(a) * 0.03f, h + 0.085f, Mathf.Sin(a) * 0.03f), Toward(d));
                    }
                    var tongue = A.Turn("infernoTongue", new[] { new Vector2(0.001f, 0f), new Vector2(0.026f, 0.022f), new Vector2(0.022f, 0.055f), new Vector2(0.01f, 0.095f), new Vector2(0.001f, 0.12f) }, 8);
                    A.Glow(r, "Tongue", tongue, A.Hot(new Color(1f, 0.78f, 0.35f), 1.45f), new Vector3(0f, h + 0.09f, 0f));
                    foreach (float s in new[] { -1f, 1f }) A.Glow(r, "Lick", tongue, A.Hot(glow, 1.1f), new Vector3(s * 0.018f, h + 0.08f, 0.006f * s), new Vector3(0f, 0f, -s * 22f), Vector3.one * 0.6f);
                    return;
                }
                case 2:
                {
                    A.Put(r, "Coil", A.Sweep("stormCoil", Helix(above - 0.32f, above - 0.03f, 0.022f, 7f, 0f, 70), 0.0028f, 0.0028f, 6), Mat.Gold, fit, Vector3.zero);
                    A.Put(r, "Hub", A.Turn("stormHub", new[] { new Vector2(0.024f, 0f), new Vector2(0.034f, 0.02f), new Vector2(0.03f, 0.04f), new Vector2(0.016f, 0.05f) }, 12), Mat.Gold, fit, new Vector3(0f, h, 0f));
                    var centre = new Vector3(0f, h + 0.14f, 0f);
                    A.Lantern(r, "Orb", I.Orb(0.03f, 12, 8), I.Orb(0.03f, 8, 6), glow, centre, default, 0.42f);
                    foreach (var tilt in new[] { new Vector3(90f, 0f, 0f), new Vector3(90f, 90f, 0f) }) A.Put(r, "Cage", I.Torus(0.034f, 0.0024f, 14, 4), Mat.Gold, fit, centre, tilt);
                    var tine = A.Curve(new Vector3(0.02f, 0.03f, 0f), new Vector3(0.075f, 0.12f, 0f), new Vector3(0.04f, 0.28f, 0f), 9);
                    for (int i = 0; i < 3; i++)
                    {
                        var rot = Quaternion.Euler(0f, i * 120f + 30f, 0f);
                        var b = MeshKit.Pivot(r, "Tine" + i, new Vector3(0f, h, 0f), rot.eulerAngles);
                        A.Put(b, "Rod", A.Sweep("stormTine", tine, 0.007f, 0.0016f, 7, 1f, true), Mat.Steel, A.Iron * 1.2f, Vector3.zero);
                        A.Glow(b, "Spark", I.Orb(0.007f, 6, 4), A.Hot(glow, 1.4f), tine[8]);
                        A.Put(b, "Wind", I.Torus(0.009f, 0.0022f, 8, 4), Mat.Gold, fit, tine[3], Toward(tine[4] - tine[2]));
                        A.Rod(r, "Spoke" + i, centre + rot * new Vector3(0.034f, 0f, 0f), new Vector3(0f, h, 0f) + rot * tine[4], 0.0018f, 0.0018f, Mat.Gold, fit);
                    }
                    A.Put(r, "Rod", A.Spike(0.008f, 0.33f), Mat.Steel, A.BrightSteel * 0.85f, new Vector3(0f, h + 0.04f, 0f));
                    return;
                }
                case 3:
                {
                    A.Put(r, "Neck", A.Turn("wardNeck", new[] { new Vector2(0.022f, 0f), new Vector2(0.016f, 0.03f), new Vector2(0.02f, 0.05f), new Vector2(0.012f, 0.072f) }, 12), Mat.Gold, fit, new Vector3(0f, h, 0f));
                    var centre = new Vector3(0f, h + 0.15f, 0f);
                    A.Put(r, "Hoop", I.Torus(0.075f, 0.006f, 24, 5), Mat.Gold, fit, centre, new Vector3(90f, 0f, 0f));
                    A.Put(r, "HoopInner", I.Torus(0.064f, 0.0028f, 24, 4), Mat.Gold, fit * 1.1f, centre, new Vector3(90f, 0f, 0f));
                    A.Lantern(r, "Crystal", I.Gem(0.026f, 0.11f, 6), I.Gem(0.026f, 0.11f, 6), glow, centre, default, 0.5f);
                    A.Rod(r, "SpokeTop", centre + Vector3.up * 0.035f, centre + Vector3.up * 0.064f, 0.002f, 0.002f, Mat.Gold, fit);
                    for (int i = 0; i < 4; i++)
                    {
                        float a = (45f + i * 90f) * Mathf.Deg2Rad;
                        var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                        A.Glow(r, "Shard" + i, I.Gem(0.012f, 0.055f, 5), A.Hot(glow, 1.05f), centre + d * 0.082f, Toward(d));
                        A.Put(r, "Clasp" + i, I.Torus(0.009f, 0.0025f, 8, 4), Mat.Gold, fit, centre + d * 0.075f, Toward(d));
                    }
                    for (int i = 0; i < 4; i++)
                    {
                        float a = i * 90f * Mathf.Deg2Rad;
                        A.Put(r, "Bead" + i, I.Orb(0.0075f, 6, 4), Mat.Gold, fit * 1.15f, centre + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.075f);
                    }
                    return;
                }
                default:
                {
                    var limb = A.Curve(new Vector3(0.008f, 0f, 0f), new Vector3(0.075f, 0.07f, 0f), new Vector3(0.022f, 0.19f, 0f), 9);
                    for (int i = 0; i < 3; i++)
                    {
                        var b = MeshKit.Pivot(r, "Branch" + i, new Vector3(0f, h - 0.02f, 0f), new Vector3(0f, i * 120f, 0f));
                        A.Put(b, "Limb", A.Sweep("mageBranch", limb, 0.014f, 0.0035f, 7), Mat.Wood, wood, Vector3.zero);
                        A.Put(b, "Twig", A.Sweep("mageTwig", A.Curve(limb[3], new Vector3(0.09f, 0.08f, 0.01f), new Vector3(0.1f, 0.115f, 0.015f), 5), 0.005f, 0.0012f, 6), Mat.Wood, wood, Vector3.zero);
                    }
                    A.Lantern(r, "Crystal", I.Gem(0.03f, 0.13f, 7), I.Gem(0.03f, 0.13f, 7), glow, new Vector3(0f, h + 0.1f, 0f), default, 0.5f);
                    A.Put(r, "Wire", A.Sweep("mageWire", Helix(h + 0.05f, h + 0.12f, 0.026f, 2.5f, 0f, 30), 0.0016f, 0.0016f, 5), Mat.Gold, fit, Vector3.zero);
                    return;
                }
            }
        }

        private static void ClericSceptre(Transform at, float scale, int path, float below, float above)
        {
            var r = Scaled(at, "Sceptre", scale);
            var gilt = ArmGilt;
            A.Put(r, "Shaft", I.Tube(0.015f, 0.013f, below + above, 6), Mat.Gold, gilt * 0.88f, new Vector3(0f, -below, 0f));
            A.Wrap(r, "Grip", -0.08f, 0.1f, 0.018f, ArmVelvet, gilt);
            var knop = A.Turn("sceptreKnop", new[] { new Vector2(0.014f, 0f), new Vector2(0.027f, 0.012f), new Vector2(0.03f, 0.02f), new Vector2(0.027f, 0.028f), new Vector2(0.014f, 0.04f) }, 12);
            A.Put(r, "Knop", knop, Mat.Gold, gilt, new Vector3(0f, 0.105f, 0f));
            A.Put(r, "KnopLow", knop, Mat.Gold, gilt, new Vector3(0f, -0.12f, 0f), Vector3.zero, Vector3.one * 0.85f);
            A.Put(r, "Foot", A.Turn("sceptreFoot", new[] { new Vector2(0.015f, 0f), new Vector2(0.02f, 0.012f), new Vector2(0.012f, 0.04f), new Vector2(0.002f, 0.055f) }, 10), Mat.Gold, gilt, new Vector3(0f, -below, 0f), new Vector3(180f, 0f, 0f));
            A.Put(r, "Neck", knop, Mat.Gold, gilt, new Vector3(0f, above - 0.02f, 0f), Vector3.zero, new Vector3(1.1f, 1f, 1.1f));
            float h = above + 0.02f;
            switch (path)
            {
                case 1:
                {
                    var y = h + 0.065f;
                    A.Put(r, "Socket", I.Tube(0.02f, 0.024f, 0.04f, 6), Mat.Gold, gilt, new Vector3(0f, h, 0f));
                    A.Put(r, "Head", A.Turn("zealotHead", new[] { new Vector2(0.001f, -0.07f), new Vector2(0.03f, -0.07f), new Vector2(0.035f, -0.062f), new Vector2(0.035f, -0.022f), new Vector2(0.029f, -0.013f), new Vector2(0.029f, 0.013f), new Vector2(0.035f, 0.022f), new Vector2(0.035f, 0.062f), new Vector2(0.03f, 0.07f), new Vector2(0.001f, 0.07f) }, 8), Mat.Gold, gilt, new Vector3(0f, y, 0f), new Vector3(0f, 0f, 90f));
                    foreach (float s in new[] { -1f, 1f })
                    {
                        A.Put(r, "Band", I.Torus(0.036f, 0.0045f, 15, 4), Mat.Gold, gilt * 1.12f, new Vector3(s * 0.042f, y, 0f), new Vector3(0f, 0f, 90f));
                        A.Put(r, "Face", I.Torus(0.024f, 0.004f, 10, 4), Mat.Gold, gilt * 1.15f, new Vector3(s * 0.071f, y, 0f), new Vector3(0f, 0f, 90f));
                    }
                    A.Glow(r, "Stamp", I.Cabochon(0.022f, 0.008f), A.Hot(HolyGlow, 1.2f), new Vector3(0.07f, y, 0f), new Vector3(0f, 0f, -90f));
                    A.Glow(r, "StampBack", I.Cabochon(0.022f, 0.008f), A.Hot(HolyGlow, 1.2f), new Vector3(-0.07f, y, 0f), new Vector3(0f, 0f, 90f));
                    A.Put(r, "Spike", A.Spike(0.014f, 0.08f, 8), Mat.Gold, gilt * 1.1f, new Vector3(0f, y + 0.032f, 0f));
                    foreach (float s in new[] { -1f, 1f }) A.Put(r, "Langet", A.Block(new Vector3(0.006f, 0.09f, 0.014f)), Mat.Gold, gilt, new Vector3(s * 0.016f, h - 0.03f, 0f));
                    return;
                }
                case 2:
                {
                    var straight = A.Curve(new Vector3(0f, above, 0f), new Vector3(0f, h + 0.05f, 0f), new Vector3(0f, h + 0.1f, 0f), 4);
                    var curl = new Vector3[14];
                    var hub = new Vector3(0.048f, h + 0.1f, 0f);
                    for (int i = 0; i < curl.Length; i++)
                    {
                        float a = Mathf.Lerp(180f, -70f, i / 13f) * Mathf.Deg2Rad;
                        float rad = Mathf.Lerp(0.048f, 0.03f, i / 13f);
                        curl[i] = hub + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * rad;
                    }
                    var crook = Join(straight, curl);
                    A.Put(r, "Crook", A.Sweep("shepherdCrook", crook, 0.013f, 0.008f, 10), Mat.Gold, gilt, Vector3.zero);
                    var end = crook[crook.Length - 1];
                    A.Put(r, "Knob", I.Orb(0.012f, 8, 6), Mat.Gold, gilt * 1.12f, end);
                    for (int i = 3; i <= 10; i += 2)
                    {
                        var p = curl[i];
                        var d = (p - hub).normalized;
                        A.Put(r, "Crocket" + i, A.Spike(0.007f, 0.03f), Mat.Gold, gilt * 1.08f, p + d * 0.008f, Toward(d + Vector3.up * 0.4f));
                    }
                    var hang = end + new Vector3(0f, -0.012f, 0f);
                    A.ChainAlong(r, "Chain", new[] { hang, hang + new Vector3(0f, -0.045f, 0f) }, 0.016f, gilt);
                    var lamp = hang + new Vector3(0f, -0.085f, 0f);
                    A.Put(r, "LampCap", A.Turn("shepLampCap", new[] { new Vector2(0.001f, 0.026f), new Vector2(0.014f, 0.018f), new Vector2(0.024f, 0.004f), new Vector2(0.022f, 0f) }, 10), Mat.Gold, gilt, lamp + Vector3.up * 0.025f);
                    A.Put(r, "LampBase", A.Turn("shepLampBase", new[] { new Vector2(0.022f, 0f), new Vector2(0.024f, -0.006f), new Vector2(0.012f, -0.016f), new Vector2(0.001f, -0.02f) }, 10), Mat.Gold, gilt, lamp - Vector3.up * 0.022f);
                    for (int i = 0; i < 4; i++)
                    {
                        float a = (i * 90f + 45f) * Mathf.Deg2Rad;
                        A.Put(r, "LampBar" + i, A.Block(new Vector3(0.004f, 0.048f, 0.004f)), Mat.Gold, gilt, lamp + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.02f);
                    }
                    A.Glow(r, "LampFlame", A.Turn("shepFlame", new[] { new Vector2(0.001f, -0.016f), new Vector2(0.012f, -0.006f), new Vector2(0.01f, 0.008f), new Vector2(0.001f, 0.022f) }, 10), A.Hot(HolyGlow, 1.45f), lamp);
                    A.Glass(r, "LampGlass", A.Turn("shepLampGlass", new[] { new Vector2(0.001f, -0.022f), new Vector2(0.019f, -0.018f), new Vector2(0.021f, 0f), new Vector2(0.019f, 0.02f), new Vector2(0.001f, 0.025f) }, 10), HolyGlow, lamp);
                    return;
                }
                case 3:
                {
                    var y = h + 0.012f;
                    A.Put(r, "Plinth", A.Turn("reliqPlinth", new[] { new Vector2(0.016f, 0f), new Vector2(0.05f, 0.006f), new Vector2(0.052f, 0.014f), new Vector2(0.046f, 0.018f) }, 4), Mat.Gold, gilt, new Vector3(0f, h, 0f), new Vector3(0f, 45f, 0f));
                    A.Put(r, "House", A.Block(new Vector3(0.066f, 0.082f, 0.066f)), Mat.Gold, gilt * 0.92f, new Vector3(0f, y + 0.047f, 0f));
                    for (int i = 0; i < 4; i++)
                    {
                        var rot = Quaternion.Euler(0f, i * 90f, 0f);
                        A.Glow(r, "Window" + i, A.Block(new Vector3(0.026f, 0.046f, 0.003f)), A.Hot(HolyGlow, 1.05f), new Vector3(0f, y + 0.045f, 0f) + rot * new Vector3(0f, 0f, 0.0335f), rot.eulerAngles);
                        A.Put(r, "Mullion" + i, A.Block(new Vector3(0.004f, 0.05f, 0.005f)), Mat.Gold, gilt * 1.1f, new Vector3(0f, y + 0.045f, 0f) + rot * new Vector3(0f, 0f, 0.035f), rot.eulerAngles);
                        A.Put(r, "Arch" + i, I.Torus(0.013f, 0.0025f, 8, 4, 180f), Mat.Gold, gilt * 1.1f, new Vector3(0f, y + 0.068f, 0f) + rot * new Vector3(0f, 0f, 0.035f), (rot * Quaternion.Euler(0f, 90f, 90f)).eulerAngles);
                        var corner = rot * new Vector3(0.035f, 0f, 0.035f);
                        A.Put(r, "Pinnacle" + i, A.Spike(0.008f, 0.055f), Mat.Gold, gilt * 1.1f, new Vector3(corner.x, y + 0.088f, corner.z));
                        A.Put(r, "Buttress" + i, A.Block(new Vector3(0.01f, 0.08f, 0.01f)), Mat.Gold, gilt, new Vector3(corner.x, y + 0.047f, corner.z));
                    }
                    A.Put(r, "Roof", A.Turn("reliqRoof", new[] { new Vector2(0.056f, 0f), new Vector2(0.001f, 0.075f) }, 4), Mat.Gold, gilt * 1.05f, new Vector3(0f, y + 0.088f, 0f), new Vector3(0f, 45f, 0f));
                    A.Put(r, "Finial", I.Orb(0.009f, 6, 4), Mat.Gold, gilt * 1.15f, new Vector3(0f, y + 0.168f, 0f));
                    A.Put(r, "FinialV", A.Block(new Vector3(0.006f, 0.04f, 0.006f)), Mat.Gold, gilt * 1.15f, new Vector3(0f, y + 0.19f, 0f));
                    A.Put(r, "FinialH", A.Block(new Vector3(0.024f, 0.006f, 0.006f)), Mat.Gold, gilt * 1.15f, new Vector3(0f, y + 0.198f, 0f));
                    return;
                }
                default:
                {
                    var s = new Vector3(0f, h + 0.1f, 0f);
                    A.Put(r, "Stem", I.Tube(0.012f, 0.01f, 0.04f, 6), Mat.Gold, gilt, new Vector3(0f, h, 0f));
                    A.Put(r, "Ring", I.Torus(0.06f, 0.0065f, 24, 5), Mat.Gold, gilt * 1.1f, s, new Vector3(90f, 0f, 0f));
                    A.Put(r, "RingInner", I.Torus(0.047f, 0.003f, 20, 4), Mat.Gold, gilt, s, new Vector3(90f, 0f, 0f));
                    A.Glow(r, "SunDisc", A.Turn("sunLens", new[] { new Vector2(0.001f, -0.011f), new Vector2(0.04f, -0.007f), new Vector2(0.045f, 0f), new Vector2(0.04f, 0.007f), new Vector2(0.001f, 0.011f) }, 16), A.Hot(HolyGlow, 0.7f), s, new Vector3(90f, 0f, 0f));
                    foreach (float side in new[] { 1f, -1f }) A.Glow(r, "Host", I.Cabochon(0.021f, 0.006f), A.Hot(HolyGlow, 1.5f), s + Vector3.forward * (0.0105f * side), new Vector3(90f * side, 0f, 0f));
                    var wave = new Vector3[9];
                    for (int i = 0; i < wave.Length; i++)
                    {
                        float t = i / 8f;
                        wave[i] = new Vector3(Mathf.Sin(t * Mathf.PI * 3f) * 0.006f, 0.066f + t * 0.055f, 0f);
                    }
                    for (int i = 0; i < 16; i++)
                    {
                        var ray = MeshKit.Pivot(r, "Ray" + i, s, new Vector3(0f, 0f, i * 22.5f));
                        if (i % 2 == 0) A.Put(ray, "Spire", A.Spike(0.0075f, 0.075f), Mat.Gold, gilt * 1.08f, new Vector3(0f, 0.064f, 0f));
                        else A.Put(ray, "Flare", A.Sweep("sunFlare", wave, 0.0045f, 0.001f, 6, 0.5f, true), Mat.Gold, gilt, Vector3.zero);
                    }
                    A.Put(r, "FinialV", A.Block(new Vector3(0.008f, 0.05f, 0.008f)), Mat.Gold, gilt * 1.12f, s + new Vector3(0f, 0.16f, 0f));
                    A.Put(r, "FinialH", A.Block(new Vector3(0.032f, 0.008f, 0.008f)), Mat.Gold, gilt * 1.12f, s + new Vector3(0f, 0.165f, 0f));
                    return;
                }
            }
        }

        private static Hold RogueDagger(Transform grip, float scale, int path, float yaw = 0f)
        {
            var r = Scaled(grip, "Dagger", scale, default, new Vector3(0f, yaw, 0f));
            var steel = path == 1 ? new Color(0.25f, 0.25f, 0.28f) : path == 3 ? new Color(0.32f, 0.3f, 0.36f) : A.BrightSteel * 0.92f;
            var fit = path == 2 ? A.Brass : A.DarkIron * 1.5f;
            A.Wrap(r, "Grip", -0.05f, 0.055f, 0.0145f, path == 3 ? new Color(0.12f, 0.1f, 0.12f) : A.Hide * 0.8f, path == 1 ? ArmBlood : A.Cord * 0.8f);
            A.Pommel(r, "Pommel", -0.068f, 0.019f, fit, path == 1);
            switch (path)
            {
                case 1:
                {
                    A.Put(r, "Guard", A.Turn("assassinGuard", new[] { new Vector2(0.014f, 0f), new Vector2(0.028f, 0.004f), new Vector2(0.03f, 0.009f), new Vector2(0.018f, 0.013f) }, 14), Mat.Steel, fit, new Vector3(0f, 0.055f, 0f));
                    const float len = 0.27f, w = 0.017f, curve = 0.12f;
                    A.Put(r, "Blade", A.Blade(len, w, 0.0045f, 0.45f, 0.3f, 0.72f, curve), Mat.Steel, steel, new Vector3(0f, 0.068f, 0f));
                    for (int i = 0; i < 5; i++)
                    {
                        float y = 0.03f + i * 0.03f, yu = y / len;
                        float x = curve * yu * yu * len - w * Mathf.Lerp(1f, 0.72f, Mathf.Clamp01(y / (len * 0.7f)));
                        A.Put(r, "Tooth" + i, A.Spike(0.0045f, 0.014f), Mat.Steel, steel * 1.15f, new Vector3(x + 0.001f, 0.068f + y, 0f), Toward(new Vector3(-1f, 0.7f, 0f)));
                    }
                    A.Tassel(r, "Tassel", new Vector3(0f, -0.09f, 0f), 0.07f, ArmBlood, fit);
                    return new Hold(0.338f, 0.12f, 0.08f, 0.28f, 0.012f);
                }
                case 2:
                {
                    A.Guard(r, "Guard", 0.06f, 0.17f, 0.009f, fit, 0f);
                    A.Put(r, "Knuckle", A.Sweep("duelBow", A.Curve(new Vector3(0.06f, 0.062f, 0f), new Vector3(0.078f, -0.01f, 0f), new Vector3(0.014f, -0.06f, 0f), 9), 0.0042f, 0.0035f, 7), Mat.Gold, fit, Vector3.zero);
                    A.Put(r, "Blade", A.Blade(0.3f, 0.026f, 0.005f, 0.35f, 0.45f, 0.28f), Mat.Steel, steel, new Vector3(0f, 0.07f, 0f));
                    for (int i = 0; i < 4; i++)
                        A.Put(r, "Breaker" + i, A.Block(new Vector3(0.008f, 0.006f, 0.0062f)), Mat.Dark, Color.white, new Vector3(-0.022f + i * 0.0006f, 0.095f + i * 0.018f, 0f));
                    A.Put(r, "Shell", A.Turn("duelShell", new[] { new Vector2(0.012f, 0f), new Vector2(0.03f, -0.006f), new Vector2(0.034f, -0.012f) }, 14, true, 180f), Mat.Gold, fit, new Vector3(0f, 0.058f, 0f), new Vector3(0f, -90f, 0f));
                    return new Hold(0.37f, 0.12f, 0.08f, 0.3f, 0.014f);
                }
                case 3:
                {
                    A.Guard(r, "Guard", 0.058f, 0.09f, 0.008f, fit, 25f);
                    A.Put(r, "Blade", A.Blade(0.28f, 0.019f, 0.0045f, 0.5f, 0.25f, 0.68f), Mat.Steel, steel, new Vector3(0f, 0.066f, 0f));
                    foreach (float z in new[] { -1f, 1f }) A.Glow(r, "Runnel", A.Block(new Vector3(0.0032f, 0.12f, 0.0012f)), A.Hot(ShadowGlow, 1.2f), new Vector3(0f, 0.145f, z * 0.0026f));
                    for (int i = 0; i < 3; i++)
                        A.Put(r, "Binding" + i, A.Block(new Vector3(0.042f, 0.008f, 0.011f)), Mat.Cloth, new Color(0.16f, 0.13f, 0.17f), new Vector3(0f, 0.076f + i * 0.011f, 0f), new Vector3(0f, 0f, i % 2 == 0 ? 8f : -8f));
                    foreach (float s in new[] { -1f, 1f })
                    {
                        var ribbon = new Vector3[8];
                        for (int i = 0; i < ribbon.Length; i++)
                        {
                            float t = i / 7f;
                            ribbon[i] = new Vector3(s * (0.004f + t * 0.016f) + Mathf.Sin(t * 7f) * 0.006f, -0.085f - t * 0.11f, Mathf.Cos(t * 5f) * 0.006f * s);
                        }
                        A.Put(r, "Ribbon", A.Sweep("shadeRibbon", ribbon, 0.0016f, 0.0012f, 4, 4f, true), Mat.Cloth, new Color(0.22f, 0.15f, 0.26f), Vector3.zero);
                    }
                    return new Hold(0.346f, 0.12f, 0.08f, 0.28f, 0.012f);
                }
                default:
                {
                    A.Guard(r, "Guard", 0.058f, 0.11f, 0.0085f, fit, 18f);
                    A.Put(r, "Blade", A.Blade(0.28f, 0.0185f, 0.0045f, 0.5f, 0.26f, 0.7f), Mat.Steel, steel, new Vector3(0f, 0.066f, 0f));
                    A.Put(r, "Ring", I.Torus(0.012f, 0.0028f, 8, 4), Mat.Steel, fit, new Vector3(0f, 0.058f, 0.016f));
                    return new Hold(0.346f, 0.12f, 0.08f, 0.28f, 0.012f);
                }
            }
        }

        private static void RangerBow(Transform at, float scale, int path, float half, float depth, float sign, bool strung, out Transform tipTop, out Transform tipBottom)
        {
            var r = Scaled(at, "Bow", scale);
            var wood = path switch { 1 => new Color(0.24f, 0.17f, 0.12f), 3 => A.Bone * 0.92f, _ => new Color(0.55f, 0.36f, 0.2f) };
            string mat = path == 3 ? Mat.Bone : Mat.Wood;
            var tips = new Vector3[2];
            var limbs = new Vector3[2][];
            for (int l = 0; l < 2; l++)
            {
                float s = l == 0 ? 1f : -1f;
                var pts = new Vector3[13];
                for (int i = 0; i < pts.Length; i++)
                {
                    float t = i / 12f, y = 0.06f + t * (half - 0.06f);
                    float z = depth * t * t;
                    if (path == 1 && t > 0.78f) z -= (t - 0.78f) * (t - 0.78f) * depth * 7f;
                    else if (t > 0.88f) z -= (t - 0.88f) * (t - 0.88f) * depth * 3f;
                    pts[i] = new Vector3(0f, y * s, z * sign);
                }
                A.Put(r, "Limb" + l, A.Sweep("bowLimb" + path, pts, path == 2 ? 0.012f : 0.011f, 0.0055f, 8, 1.8f), mat, wood, Vector3.zero);
                tips[l] = pts[12];
                limbs[l] = pts;
                var tangent = (pts[12] - pts[11]).normalized;
                A.Put(r, "Horn" + l, A.Spike(path == 1 ? 0.0085f : 0.007f, path == 1 ? 0.04f : 0.028f), Mat.Bone, path == 2 ? A.DarkIron * 1.4f : A.Bone, pts[11], Toward(tangent));
                switch (path)
                {
                    case 2:
                        foreach (int i in new[] { 3, 6, 9 }) A.Put(r, "Strap" + l + i, I.Torus(0.0125f, 0.0032f, 8, 4), Mat.Steel, A.DarkIron * 1.5f, pts[i], Toward(pts[i + 1] - pts[i - 1]), new Vector3(1.6f, 1f, 1f));
                        break;
                    case 3:
                        foreach (int i in new[] { 2, 4, 6, 8, 10 }) A.Put(r, "Vertebra" + l + i, I.Orb(0.013f, 6, 4), Mat.Bone, A.Bone * 0.85f, pts[i], Toward(pts[i + 1] - pts[i - 1]), new Vector3(1.4f, 0.55f, 1.1f));
                        A.Put(r, "Tine" + l, A.Spike(0.005f, 0.045f), Mat.Bone, A.Bone * 0.9f, pts[10], Toward(new Vector3(0f, s * 0.6f, sign)));
                        break;
                    default:
                        foreach (int i in new[] { 2, 3 }) A.Put(r, "Whip" + l + i, I.Torus(0.012f, 0.0024f, 8, 4), Mat.Leather, A.Cord, pts[i], Toward(pts[i + 1] - pts[i - 1]), new Vector3(1.6f, 1f, 1f));
                        break;
                }
            }
            A.Put(r, "Riser", A.Turn("bowRiser", new[] { new Vector2(0.012f, -0.085f), new Vector2(0.017f, -0.062f), new Vector2(0.019f, 0f), new Vector2(0.017f, 0.062f), new Vector2(0.012f, 0.085f) }, 10), mat, wood * 0.8f, Vector3.zero, Vector3.zero, new Vector3(1.1f, 1f, 1.3f));
            A.Wrap(r, "Grip", -0.05f, 0.05f, 0.0205f, A.Hide, A.Cord);
            A.Put(r, "Shelf", A.Block(new Vector3(0.012f, 0.008f, 0.02f)), Mat.Leather, A.Hide * 1.2f, new Vector3(0.017f, 0.058f, 0f));
            switch (path)
            {
                case 1:
                    for (int i = 0; i < 3; i++) A.Put(r, "Comb" + i, I.Torus(0.005f, 0.0016f, 8, 4), Mat.Gold, A.Brass, new Vector3(0.022f, 0.068f, (i - 1) * 0.009f), new Vector3(0f, 0f, 90f));
                    A.Band(r, "GripRing", 0.056f, 0.021f, 0.008f, A.Brass);
                    A.Band(r, "GripRing2", -0.056f, 0.021f, 0.008f, A.Brass);
                    break;
                case 2:
                {
                    A.Put(r, "Plate", A.Block(new Vector3(0.03f, 0.15f, 0.006f)), Mat.Steel, A.DarkIron * 1.4f, new Vector3(0f, 0f, 0.026f * sign));
                    A.Studs(r, "PlateRivet", new Vector3(0f, 0f, 0.03f * sign), Vector3.forward, 0.05f, 4, 0.0045f, A.Brass, 0.78f);
                    var horn = A.Curve(new Vector3(-0.022f, -0.08f, -0.01f * sign), new Vector3(-0.05f, -0.12f, 0f), new Vector3(-0.04f, -0.2f, 0.02f * sign), 8);
                    A.Put(r, "PowderHorn", A.Sweep("powderHorn", horn, 0.017f, 0.006f, 10), Mat.Bone, new Color(0.62f, 0.5f, 0.36f), Vector3.zero);
                    A.Put(r, "HornCap", I.Tube(0.018f, 0.018f, 0.01f, 6), Mat.Gold, A.Brass, horn[0], Toward(horn[0] - horn[1]));
                    A.Put(r, "HornTip", I.Orb(0.007f, 6, 4), Mat.Gold, A.Brass, horn[7]);
                    break;
                }
                case 3:
                {
                    for (int i = 0; i < 3; i++)
                    {
                        var at2 = new Vector3(-0.022f, -0.07f - i * 0.004f, (i - 1) * 0.012f);
                        A.Put(r, "Feather" + i, A.Block(new Vector3(0.004f, 0.07f, 0.016f)), Mat.Cloth, i == 1 ? new Color(0.25f, 0.24f, 0.22f) : new Color(0.62f, 0.58f, 0.5f), at2 + Vector3.down * 0.04f, new Vector3((i - 1) * 12f, 0f, 8f));
                    }
                    A.Put(r, "Talisman", I.Orb(0.008f, 6, 4), Mat.Bone, A.Bone, new Vector3(-0.022f, -0.068f, 0f));
                    break;
                }
            }
            tipTop = MeshKit.Pivot(r, "TipTop", tips[0]);
            tipBottom = MeshKit.Pivot(r, "TipBottom", tips[1]);
            A.Put(tipTop, "Nock", I.Orb(0.0065f, 6, 4), Mat.Bone, A.Bone, Vector3.zero);
            A.Put(tipBottom, "Nock", I.Orb(0.0065f, 6, 4), Mat.Bone, A.Bone, Vector3.zero);
            if (strung) A.Rod(r, "String", tips[1], tips[0], 0.0022f, 0.0022f, Mat.Bone, new Color(0.85f, 0.82f, 0.72f));
        }

        private static void RangerArrows(Transform at, int path, Color team)
        {
            if (path == 1)
                for (int i = -1; i <= 1; i++) RangerArrow(MeshKit.Pivot(at, "Arrow" + (i + 1), Vector3.zero, new Vector3(0f, i * 7f, 0f)), path, team);
            else RangerArrow(at, path, team);
        }

        private static void RangerArrow(Transform at, int path, Color team)
        {
            A.Put(at, "Shaft", MeshKit.Cylinder(0.0052f, 0.0052f, 0.5f, 6), Mat.Wood, new Color(0.62f, 0.5f, 0.34f), Vector3.zero, new Vector3(90f, 0f, 0f));
            A.Put(at, "Nock", MeshKit.Cylinder(0.0062f, 0.0058f, 0.016f, 6), Mat.Bone, A.Bone, Vector3.zero, new Vector3(90f, 0f, 0f));
            for (int f = 0; f < 3; f++)
            {
                var vane = MeshKit.Pivot(at, "Vane" + f, Vector3.zero, new Vector3(0f, 0f, f * 120f));
                A.Put(vane, "Fletch", A.Block(new Vector3(0.0014f, 0.016f, 0.07f)), Mat.Cloth, f == 0 ? team : new Color(0.85f, 0.82f, 0.75f), new Vector3(0f, 0.012f, 0.06f), new Vector3(-6f, 0f, 0f));
            }
            A.Put(at, "Binding", MeshKit.Cylinder(0.0064f, 0.0064f, 0.012f, 6), Mat.Leather, A.Cord, new Vector3(0f, 0f, 0.1f), new Vector3(90f, 0f, 0f));
            var head = new Vector3(0f, 0f, 0.5f);
            switch (path)
            {
                case 2:
                    A.Put(at, "Pot", I.Orb(0.022f, 12, 8), Mat.Steel, A.DarkIron * 1.2f, head + Vector3.forward * 0.018f);
                    A.Put(at, "PotBand", I.Torus(0.0222f, 0.0028f, 9, 4), Mat.Gold, A.Brass, head + Vector3.forward * 0.018f, new Vector3(90f, 0f, 0f));
                    A.Put(at, "Fuse", A.Sweep("bombFuse", A.Curve(head + new Vector3(0f, 0.018f, 0.02f), head + new Vector3(0.012f, 0.034f, 0.024f), head + new Vector3(0.01f, 0.042f, 0.012f), 6), 0.0022f, 0.0018f, 5), Mat.Leather, A.Cord, Vector3.zero);
                    A.Glow(at, "Ember", I.Orb(0.0042f, 6, 4), A.Hot(new Color(1f, 0.55f, 0.2f), 1.4f), head + new Vector3(0.01f, 0.043f, 0.011f));
                    A.Put(at, "Point", A.Spike(0.007f, 0.03f), Mat.Steel, A.Iron * 1.2f, head + Vector3.forward * 0.036f, new Vector3(90f, 0f, 0f));
                    break;
                case 3:
                    A.Put(at, "Head", A.Blade(0.05f, 0.011f, 0.003f, 0f, 0.55f, 0.9f), Mat.Bone, A.Bone * 0.95f, head, new Vector3(90f, 0f, 0f));
                    A.Put(at, "Lash", MeshKit.Cylinder(0.0068f, 0.0068f, 0.01f, 6), Mat.Leather, A.Cord, head - Vector3.forward * 0.004f, new Vector3(90f, 0f, 0f));
                    break;
                case 1:
                    A.Put(at, "Head", A.Blade(0.045f, 0.013f, 0.0018f, 0f, 0.7f, 1f), Mat.Steel, A.BrightSteel * 0.9f, head, new Vector3(90f, 0f, 0f));
                    break;
                default:
                    A.Put(at, "Socket", MeshKit.Cylinder(0.0066f, 0.0056f, 0.016f, 6), Mat.Steel, A.Iron, head - Vector3.forward * 0.012f, new Vector3(90f, 0f, 0f));
                    A.Put(at, "Head", MeshKit.Lathe("bodkin", new[] { new Vector2(0.006f, 0f), new Vector2(0.0068f, 0.012f), new Vector2(0f, 0.05f) }, 4), Mat.Steel, A.BrightSteel * 0.85f, head, new Vector3(90f, 45f, 0f));
                    break;
            }
        }

        private static Transform FlagellantFlail(Transform grip, float scale, int path)
        {
            var r = Scaled(grip, "Flail", scale);
            A.Put(r, "Haft", I.Tube(0.019f, 0.017f, 0.42f, 6), Mat.Wood, A.Ash * 0.9f, new Vector3(0f, -0.1f, 0f));
            A.Wrap(r, "Grip", -0.09f, 0.1f, 0.0205f, ArmLinen, ArmLinen * 0.82f, 26f);
            foreach (float y in new[] { 0.03f, -0.05f }) A.Put(r, "Stain", I.Torus(0.021f, 0.0045f, 9, 4), Mat.Cloth, ArmBlood, new Vector3(0f, y, 0f), new Vector3(12f, 0f, -8f));
            A.Pommel(r, "Pommel", -0.12f, 0.024f, A.DarkIron * 1.4f);
            A.Put(r, "Cap", A.Turn("flagCap", new[] { new Vector2(0.02f, 0f), new Vector2(0.024f, 0.02f), new Vector2(0.02f, 0.042f), new Vector2(0.01f, 0.05f) }, 12), Mat.Steel, A.DarkIron * 1.5f, new Vector3(0f, 0.31f, 0f));
            A.Put(r, "Eye", I.Torus(0.013f, 0.0045f, 8, 4), Mat.Steel, A.Iron, new Vector3(0f, 0.372f, 0f), new Vector3(0f, 0f, 90f));
            if (path != 1)
            {
                for (int i = 0; i < 10; i++)
                {
                    float a = i / 10f * Mathf.PI * 2f;
                    A.Put(r, "Bead" + i, I.Orb(0.0075f, 5, 3), Mat.Wood, new Color(0.3f, 0.2f, 0.13f), new Vector3(Mathf.Cos(a) * 0.026f, 0.2f + Mathf.Sin(a) * 0.012f, Mathf.Sin(a) * 0.026f));
                }
                A.Put(r, "Rood", A.Block(new Vector3(0.006f, 0.03f, 0.004f)), Mat.Wood, new Color(0.3f, 0.2f, 0.13f), new Vector3(0.03f, 0.17f, 0f));
                A.Put(r, "RoodArm", A.Block(new Vector3(0.018f, 0.006f, 0.004f)), Mat.Wood, new Color(0.3f, 0.2f, 0.13f), new Vector3(0.03f, 0.176f, 0f));
            }
            var eye = new Vector3(0f, 0.385f, 0f);
            switch (path)
            {
                case 1:
                {
                    A.ChainAlong(r, "Link", new[] { eye, new Vector3(0f, 0.58f, 0f) }, 0.038f, A.DarkIron * 1.5f);
                    var tip = MeshKit.Pivot(r, "TipMark", new Vector3(0f, 0.64f, 0f));
                    A.Put(tip, "CageEye", I.Torus(0.014f, 0.0045f, 8, 4), Mat.Steel, A.DarkIron * 1.4f, new Vector3(0f, -0.07f, 0f), new Vector3(0f, 90f, 90f));
                    foreach (float yaw in new[] { 0f, 60f, 120f }) A.Put(tip, "Meridian", I.Torus(0.066f, 0.0055f, 24, 4), Mat.Steel, A.DarkIron * 1.4f, Vector3.zero, new Vector3(90f, yaw, 0f));
                    A.Put(tip, "Equator", I.Torus(0.066f, 0.0055f, 24, 4), Mat.Steel, A.DarkIron * 1.4f, Vector3.zero);
                    A.Glow(tip, "Coal", I.Orb(0.044f, 14, 10), A.Hot(new Color(1f, 0.45f, 0.12f), 1f), Vector3.zero);
                    var tongue = A.Turn("fanaticTongue", new[] { new Vector2(0.001f, 0f), new Vector2(0.02f, 0.018f), new Vector2(0.016f, 0.045f), new Vector2(0.001f, 0.08f) }, 8);
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i * 120f * Mathf.Deg2Rad;
                        A.Glow(tip, "Tongue" + i, tongue, A.Hot(new Color(1f, 0.7f, 0.3f), 1.4f), new Vector3(Mathf.Cos(a) * 0.022f, 0.03f, Mathf.Sin(a) * 0.022f), new Vector3(Mathf.Sin(a) * 14f, 0f, -Mathf.Cos(a) * 14f));
                    }
                    foreach (var d in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
                        A.Put(tip, "Spike", A.Spike(0.012f, 0.05f, 8), Mat.Steel, A.Iron * 1.1f, d * 0.064f, Toward(d));
                    return tip;
                }
                case 2:
                {
                    A.Put(r, "Spreader", I.Torus(0.02f, 0.005f, 8, 4), Mat.Steel, A.Iron, eye + Vector3.up * 0.012f);
                    var tip = MeshKit.Pivot(r, "TipMark", new Vector3(0f, 0.58f, 0f));
                    for (int i = 0; i < 3; i++)
                    {
                        float a = (i * 120f + 90f) * Mathf.Deg2Rad;
                        var from = eye + Vector3.up * 0.012f + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.02f;
                        var to = new Vector3(Mathf.Cos(a) * 0.075f, 0.55f + (i == 0 ? 0.03f : 0f), Mathf.Sin(a) * 0.075f);
                        A.ChainAlong(r, "Link" + i, new[] { from, to }, 0.026f, A.Iron * 0.95f);
                        A.Put(r, "Weight" + i, I.Orb(0.032f, 12, 8), Mat.Steel, new Color(0.38f, 0.38f, 0.4f), to + (to - from).normalized * 0.03f);
                        for (int k = 0; k < 6; k++)
                        {
                            var d = Sphere(k, 6);
                            A.Put(r, "Barb" + i + k, A.Spike(0.008f, 0.032f), Mat.Steel, A.Iron * 1.15f, to + (to - from).normalized * 0.03f + d * 0.03f, Toward(d));
                        }
                    }
                    return tip;
                }
                case 3:
                {
                    A.ChainAlong(r, "Link", new[] { eye, new Vector3(0f, 0.6f, 0f) }, 0.032f, A.DarkIron * 1.5f);
                    var tip = MeshKit.Pivot(r, "TipMark", new Vector3(0f, 0.68f, 0f));
                    A.Put(r, "Bell", A.Turn("scarBell", new[] { new Vector2(0.001f, 0f), new Vector2(0.022f, 0.004f), new Vector2(0.032f, 0.025f), new Vector2(0.036f, 0.06f), new Vector2(0.048f, 0.095f), new Vector2(0.06f, 0.112f), new Vector2(0.058f, 0.12f), new Vector2(0.03f, 0.116f), new Vector2(0.001f, 0.11f) }, 16), Mat.Steel, A.DarkIron * 1.3f, new Vector3(0f, 0.6f, 0f));
                    A.Put(r, "BellLip", I.Torus(0.059f, 0.006f, 24, 5), Mat.Steel, ArmBlood * 1.6f, new Vector3(0f, 0.714f, 0f));
                    A.Put(r, "Crown", I.Torus(0.012f, 0.004f, 8, 4), Mat.Steel, A.Iron, new Vector3(0f, 0.598f, 0f), new Vector3(0f, 0f, 90f));
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * 45f * Mathf.Deg2Rad;
                        var d = new Vector3(Mathf.Cos(a), 0.55f, Mathf.Sin(a));
                        A.Put(r, "Barb" + i, A.Spike(0.009f, 0.045f), Mat.Steel, A.Iron * 1.15f, new Vector3(Mathf.Cos(a) * 0.058f, 0.712f, Mathf.Sin(a) * 0.058f), Toward(d));
                    }
                    for (int i = 0; i < 4; i++) A.Put(r, "Rib" + i, A.Block(new Vector3(0.006f, 0.08f, 0.006f)), Mat.Steel, A.Iron, new Vector3(Mathf.Cos(i * Mathf.PI * 0.5f) * 0.04f, 0.66f, Mathf.Sin(i * Mathf.PI * 0.5f) * 0.04f), new Vector3(Mathf.Sin(i * Mathf.PI * 0.5f) * 14f, 0f, -Mathf.Cos(i * Mathf.PI * 0.5f) * 14f));
                    return tip;
                }
                default:
                {
                    A.ChainAlong(r, "Link", new[] { eye, new Vector3(0f, 0.57f, 0f) }, 0.032f, A.Iron * 0.9f);
                    var tip = MeshKit.Pivot(r, "TipMark", new Vector3(0f, 0.63f, 0f));
                    A.Put(tip, "Ball", I.Orb(0.058f, 14, 10), Mat.Wood, new Color(0.4f, 0.28f, 0.18f), Vector3.zero);
                    A.Put(tip, "BallEye", I.Torus(0.012f, 0.0045f, 8, 4), Mat.Steel, A.DarkIron * 1.4f, new Vector3(0f, -0.06f, 0f), new Vector3(0f, 90f, 90f));
                    A.Put(tip, "Strap", I.Torus(0.059f, 0.005f, 24, 4), Mat.Steel, A.DarkIron * 1.4f, Vector3.zero);
                    A.Put(tip, "Strap2", I.Torus(0.059f, 0.005f, 24, 4), Mat.Steel, A.DarkIron * 1.4f, Vector3.zero, new Vector3(90f, 0f, 0f));
                    var nail = MeshKit.Cylinder(0.0034f, 0.0008f, 0.05f, 6);
                    var head = I.Orb(0.0065f, 5, 3);
                    for (int i = 0; i < 14; i++)
                    {
                        var d = Sphere(i, 14);
                        if (d.y < -0.8f) continue;
                        A.Put(tip, "Nail" + i, nail, Mat.Steel, i % 3 == 0 ? new Color(0.45f, 0.3f, 0.2f) : A.Iron, d * 0.05f, Toward(d));
                        A.Put(tip, "NailHead" + i, head, Mat.Steel, A.DarkIron * 1.5f, d * 0.056f, Toward(d), new Vector3(1f, 0.4f, 1f));
                    }
                    return tip;
                }
            }
        }

        private static void FlagellantScourge(Transform grip, float scale, int path)
        {
            var r = Scaled(grip, "Lashes", scale);
            A.Wrap(r, "Handle", -0.065f, 0.075f, 0.016f, A.Hide * 0.8f, A.Cord * 0.7f);
            A.Pommel(r, "Knob", 0.092f, 0.018f, A.DarkIron * 1.4f);
            A.Band(r, "Ferrule", -0.068f, 0.018f, 0.014f, A.DarkIron * 1.4f);
            for (int i = 0; i < 5; i++)
            {
                var cord = MeshKit.Pivot(r, "Cord" + i, new Vector3(0f, -0.075f, 0f), new Vector3(0f, i * 72f, 0f));
                var lash = new Vector3[9];
                for (int k = 0; k < lash.Length; k++)
                {
                    float t = k / 8f;
                    lash[k] = new Vector3(0.004f + t * 0.03f + Mathf.Sin(t * 6f + i) * 0.006f, -t * 0.3f, Mathf.Cos(t * 5f + i) * 0.005f);
                }
                A.Put(cord, "Lash", A.Sweep("scourgeLash", lash, 0.0045f, 0.003f, 6), Mat.Leather, A.Hide * 0.9f, Vector3.zero);
                A.Put(cord, "Knot", I.Orb(0.0075f, 5, 3), Mat.Leather, A.Hide * 0.75f, lash[3]);
                A.Put(cord, "Knot2", I.Orb(0.0072f, 5, 3), Mat.Leather, A.Hide * 0.75f, lash[6]);
                A.Put(cord, "Lead", I.Orb(0.011f, 6, 4), Mat.Steel, new Color(0.38f, 0.38f, 0.4f), lash[8]);
                if (path == 2) A.Put(cord, "Thorn", A.Spike(0.005f, 0.022f), Mat.Steel, A.Iron * 1.1f, lash[8] + Vector3.down * 0.008f, new Vector3(180f, 0f, 0f));
            }
        }

        private static void PlagueCane(Transform at, float scale, int path, float len)
        {
            var r = Scaled(at, "Cane", scale);
            var ebony = new Color(0.1f, 0.08f, 0.07f);
            var fit = path == 2 ? ArmGilt : ArmSilver;
            A.Put(r, "Shaft", I.Tube(0.0115f, 0.014f, len, 6), Mat.Wood, ebony, new Vector3(0f, -len, 0f));
            A.Put(r, "Ferrule", A.Turn("caneFerrule", new[] { new Vector2(0.0122f, 0f), new Vector2(0.013f, 0.03f), new Vector2(0.01f, 0.05f), new Vector2(0.002f, 0.056f) }, 10), Mat.Gold, fit, new Vector3(0f, -len + 0.02f, 0f), new Vector3(180f, 0f, 0f));
            A.Band(r, "Collar", -0.006f, 0.0155f, 0.014f, fit, 4);
            A.Band(r, "Collar2", -0.17f, 0.0145f, 0.008f, fit);
            switch (path)
            {
                case 1:
                {
                    var sick = new Color(0.4f, 0.85f, 0.2f);
                    A.Put(r, "Cup", A.Turn("pestCup", new[] { new Vector2(0.012f, 0f), new Vector2(0.022f, 0.01f), new Vector2(0.026f, 0.016f) }, 12), Mat.Gold, fit, new Vector3(0f, 0.002f, 0f));
                    A.Lantern(r, "Bulb", I.Orb(0.03f, 12, 8), I.Orb(0.03f, 8, 6), sick, new Vector3(0f, 0.045f, 0f), default, 0.45f);
                    for (int i = 0; i < 4; i++) A.Put(r, "Cage" + i, I.Torus(0.032f, 0.0025f, 13, 4), Mat.Gold, fit, new Vector3(0f, 0.045f, 0f), new Vector3(90f, i * 45f, 0f));
                    A.Put(r, "Cap", A.Turn("pestCap", new[] { new Vector2(0.014f, 0f), new Vector2(0.012f, 0.01f), new Vector2(0.004f, 0.018f), new Vector2(0.001f, 0.022f) }, 10), Mat.Gold, fit, new Vector3(0f, 0.074f, 0f));
                    var rot = new Color(0.45f, 0.48f, 0.34f);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 2.3f, y = -0.08f - i * 0.06f;
                        A.Put(r, "Growth" + i, I.Orb(0.0065f + (i % 3) * 0.002f, 6, 4), Mat.Leather, rot, new Vector3(Mathf.Cos(a) * 0.013f, y, Mathf.Sin(a) * 0.013f), Vector3.zero, new Vector3(1f, 0.7f, 1f));
                    }
                    break;
                }
                case 2:
                {
                    for (int s = 0; s < 2; s++)
                    {
                        var coil = Helix(-0.26f, -0.03f, 0.017f, 2.5f, s * Mathf.PI, 40);
                        A.Put(r, "Serpent" + s, A.Sweep("caduceus" + s, coil, 0.0035f, 0.0058f, 5), Mat.Gold, fit * (s == 0 ? 1f : 0.9f), Vector3.zero);
                        var headAt = coil[coil.Length - 1];
                        A.Put(r, "SerpentHead" + s, I.Orb(0.0085f, 6, 4), Mat.Gold, fit, headAt + new Vector3(0f, 0.004f, 0f), Toward(-headAt), new Vector3(0.8f, 1.5f, 0.7f));
                    }
                    A.Put(r, "Knob", I.Orb(0.021f, 12, 8), Mat.Gold, fit * 1.1f, new Vector3(0f, 0.03f, 0f));
                    foreach (float s in new[] { -1f, 1f })
                        for (int f = 0; f < 4; f++)
                            A.Put(r, "Pinion", A.Block(new Vector3(0.045f - f * 0.006f, 0.009f, 0.003f)), Mat.Gold, fit * (1f - f * 0.05f), new Vector3(s * (0.036f - f * 0.003f), 0.034f + f * 0.008f, 0f), new Vector3(0f, 0f, s * (18f + f * 14f)));
                    break;
                }
                case 3:
                {
                    var amber = new Color(1f, 0.7f, 0.28f);
                    A.Glass(r, "Reservoir", I.Tube(0.0145f, 0.0145f, 0.06f, 6), amber, new Vector3(0f, 0.004f, 0f));
                    A.Glow(r, "ReservoirFill", I.Tube(0.012f, 0.012f, 0.042f, 6), A.Hot(amber, 0.85f), new Vector3(0f, 0.006f, 0f));
                    A.Glow(r, "ReservoirCore", I.Orb(0.0075f, 6, 4), A.Hot(amber, 1.5f), new Vector3(0f, 0.052f, 0f));
                    for (int i = 0; i < 4; i++)
                    {
                        float a = (i * 90f + 45f) * Mathf.Deg2Rad;
                        A.Put(r, "Bar" + i, A.Block(new Vector3(0.004f, 0.064f, 0.004f)), Mat.Gold, fit, new Vector3(Mathf.Cos(a) * 0.0155f, 0.036f, Mathf.Sin(a) * 0.0155f));
                    }
                    A.Put(r, "Dome", A.Turn("mithDome", new[] { new Vector2(0.019f, 0f), new Vector2(0.018f, 0.008f), new Vector2(0.012f, 0.018f), new Vector2(0.001f, 0.022f) }, 14), Mat.Gold, fit, new Vector3(0f, 0.066f, 0f));
                    A.Put(r, "Finial", I.Orb(0.006f, 6, 4), Mat.Gold, fit * 1.1f, new Vector3(0f, 0.09f, 0f));
                    A.Band(r, "Seat", 0.004f, 0.018f, 0.008f, fit);
                    break;
                }
                default:
                {
                    A.Put(r, "Skull", I.Orb(0.03f, 12, 8), Mat.Bone, A.Bone, new Vector3(0f, 0.036f, -0.004f), Vector3.zero, new Vector3(1f, 0.92f, 1.2f));
                    A.Put(r, "Beak", A.Sweep("crowBeak", A.Curve(new Vector3(0f, 0.032f, 0.02f), new Vector3(0f, 0.032f, 0.06f), new Vector3(0f, 0.008f, 0.095f), 8), 0.015f, 0.0012f, 8, 0.75f), Mat.Bone, A.Bone * 0.95f, Vector3.zero);
                    foreach (float x in new[] { -0.016f, 0.016f })
                    {
                        A.Put(r, "Socket", I.Orb(0.0095f, 6, 4), Mat.Dark, Color.white, new Vector3(x, 0.044f, 0.02f));
                        A.Glow(r, "Eye", I.Orb(0.0042f, 6, 4), A.Hot(PlagueGreen, 0.9f), new Vector3(x, 0.044f, 0.024f));
                    }
                    A.Put(r, "Crest", A.Block(new Vector3(0.006f, 0.012f, 0.04f)), Mat.Bone, A.Bone * 0.9f, new Vector3(0f, 0.066f, -0.004f));
                    break;
                }
            }
        }

        private static Renderer PlagueVial(Transform at, float scale, int path)
        {
            var r = Scaled(at, "Vial", scale);
            var glass = new Color(0.72f, 0.82f, 0.78f);
            var cork = new Color(0.55f, 0.4f, 0.26f);
            switch (path)
            {
                case 1:
                {
                    var liquid = new Color(0.42f, 0.85f, 0.18f);
                    var body = A.Glow(Scaled(r, "Fill", 0.62f, new Vector3(0f, 0.036f, 0f), default), "Liquid", I.Orb(0.036f, 12, 8), A.Hot(liquid, 0.95f), Vector3.zero, default, Vector3.one * 1.42f);
                    A.Glass(r, "Glass", I.Orb(0.036f, 12, 8), liquid, new Vector3(0f, 0.036f, 0f), default);
                    A.Glow(r, "Bulb", I.Orb(0.022f, 12, 8), A.Hot(liquid, 0.95f), new Vector3(0f, 0.085f, 0f), default, Vector3.one * 0.88f);
                    A.Glass(r, "BulbGlass", I.Orb(0.022f, 12, 8), liquid, new Vector3(0f, 0.085f, 0f));
                    for (int i = 0; i < 6; i++)
                    {
                        var d = Sphere(i, 7);
                        A.Put(r, "Nub" + i, A.Spike(0.005f, 0.016f), Mat.Steel, glass, new Vector3(0f, 0.036f, 0f) + d * 0.034f, Toward(d));
                    }
                    A.Put(r, "Neck", I.Tube(0.009f, 0.008f, 0.03f, 6), Mat.Steel, glass, new Vector3(0f, 0.1f, 0f));
                    A.Put(r, "Cork", I.Tube(0.0085f, 0.0095f, 0.018f, 6), Mat.Wood, cork, new Vector3(0f, 0.126f, 0f));
                    A.Put(r, "Seal", I.Orb(0.011f, 8, 6), Mat.Bone, A.Bone, new Vector3(0f, 0.146f, 0f), Vector3.zero, new Vector3(1f, 0.8f, 1f));
                    return body.GetComponent<Renderer>();
                }
                case 2:
                {
                    var liquid = new Color(1f, 0.55f, 0.6f);
                    var body = A.Glow(Scaled(r, "Fill", 0.62f, new Vector3(0f, 0.003f, 0f), new Vector3(0f, 45f, 0f)), "Liquid", A.Turn("physBottle", new[] { new Vector2(0.001f, 0f), new Vector2(0.03f, 0f), new Vector2(0.03f, 0.07f), new Vector2(0.016f, 0.084f), new Vector2(0.01f, 0.088f) }, 4), A.Hot(liquid, 0.95f), Vector3.zero, default, Vector3.one * 1.42f);
                    A.Glass(r, "Glass", A.Turn("physBottle", new[] { new Vector2(0.001f, 0f), new Vector2(0.03f, 0f), new Vector2(0.03f, 0.07f), new Vector2(0.016f, 0.084f), new Vector2(0.01f, 0.088f) }, 4), liquid, Vector3.zero, new Vector3(0f, 45f, 0f));
                    A.Put(r, "Label", A.Block(new Vector3(0.036f, 0.032f, 0.002f)), Mat.Cloth, new Color(0.86f, 0.82f, 0.7f), new Vector3(0f, 0.036f, 0.0215f));
                    A.Put(r, "LabelCross", A.Block(new Vector3(0.006f, 0.02f, 0.002f)), Mat.Cloth, ArmBlood * 1.6f, new Vector3(0f, 0.036f, 0.0228f));
                    A.Put(r, "LabelCrossH", A.Block(new Vector3(0.02f, 0.006f, 0.002f)), Mat.Cloth, ArmBlood * 1.6f, new Vector3(0f, 0.036f, 0.0228f));
                    A.Put(r, "Neck", I.Tube(0.01f, 0.009f, 0.02f, 6), Mat.Steel, glass, new Vector3(0f, 0.086f, 0f));
                    A.Put(r, "Stopper", A.Turn("physStopper", new[] { new Vector2(0.009f, 0f), new Vector2(0.011f, 0.006f), new Vector2(0.014f, 0.016f), new Vector2(0.006f, 0.026f), new Vector2(0.001f, 0.028f) }, 10), Mat.Steel, glass * 1.05f, new Vector3(0f, 0.104f, 0f));
                    return body.GetComponent<Renderer>();
                }
                case 3:
                {
                    var liquid = new Color(1f, 0.72f, 0.3f);
                    var body = A.Glow(Scaled(r, "Fill", 0.62f, new Vector3(0f, 0.003f, 0f), default), "Liquid", A.Turn("mithJar", new[] { new Vector2(0.001f, 0f), new Vector2(0.032f, 0.002f), new Vector2(0.037f, 0.03f), new Vector2(0.034f, 0.058f), new Vector2(0.025f, 0.064f) }, 14), A.Hot(liquid, 0.95f), Vector3.zero, default, Vector3.one * 1.42f);
                    A.Glass(r, "Glass", A.Turn("mithJar", new[] { new Vector2(0.001f, 0f), new Vector2(0.032f, 0.002f), new Vector2(0.037f, 0.03f), new Vector2(0.034f, 0.058f), new Vector2(0.025f, 0.064f) }, 14), liquid, Vector3.zero, default);
                    A.Put(r, "Lid", A.Turn("mithLid", new[] { new Vector2(0.028f, 0f), new Vector2(0.029f, 0.008f), new Vector2(0.02f, 0.016f), new Vector2(0.006f, 0.02f), new Vector2(0.001f, 0.024f) }, 14), Mat.Gold, ArmSilver, new Vector3(0f, 0.062f, 0f));
                    A.Put(r, "Knob", I.Orb(0.006f, 6, 4), Mat.Gold, ArmSilver, new Vector3(0f, 0.088f, 0f));
                    foreach (float yaw in new[] { 0f, 90f }) A.Put(r, "Clasp", I.Torus(0.038f, 0.0022f, 16, 4), Mat.Gold, ArmSilver * 0.9f, new Vector3(0f, 0.04f, 0f), new Vector3(90f, yaw, 0f), new Vector3(1f, 1f, 1.15f));
                    A.Put(r, "Girdle", I.Torus(0.0375f, 0.0028f, 16, 4), Mat.Gold, ArmSilver, new Vector3(0f, 0.03f, 0f));
                    return body.GetComponent<Renderer>();
                }
                default:
                {
                    var body = A.Glow(Scaled(r, "Fill", 0.62f, new Vector3(0f, 0.003f, 0f), default), "Liquid", A.Turn("vialRound", new[] { new Vector2(0.001f, 0f), new Vector2(0.03f, 0.006f), new Vector2(0.042f, 0.03f), new Vector2(0.04f, 0.055f), new Vector2(0.02f, 0.075f), new Vector2(0.012f, 0.08f) }, 14), A.Hot(PlagueGreen, 0.95f), Vector3.zero, default, Vector3.one * 1.42f);
                    A.Glass(r, "Glass", A.Turn("vialRound", new[] { new Vector2(0.001f, 0f), new Vector2(0.03f, 0.006f), new Vector2(0.042f, 0.03f), new Vector2(0.04f, 0.055f), new Vector2(0.02f, 0.075f), new Vector2(0.012f, 0.08f) }, 14), PlagueGreen, Vector3.zero, default);
                    A.Put(r, "Neck", I.Tube(0.012f, 0.011f, 0.035f, 6), Mat.Steel, glass, new Vector3(0f, 0.078f, 0f));
                    A.Put(r, "Lip", I.Torus(0.012f, 0.003f, 8, 4), Mat.Steel, glass, new Vector3(0f, 0.112f, 0f));
                    A.Put(r, "Cork", I.Tube(0.0095f, 0.011f, 0.02f, 6), Mat.Wood, cork, new Vector3(0f, 0.108f, 0f));
                    A.Put(r, "Wax", I.Orb(0.0125f, 8, 6), Mat.Cloth, ArmBlood * 1.5f, new Vector3(0f, 0.13f, 0f), Vector3.zero, new Vector3(1f, 0.5f, 1f));
                    A.Put(r, "Twine", I.Torus(0.0122f, 0.0018f, 8, 4), Mat.Leather, A.Cord, new Vector3(0f, 0.09f, 0f));
                    A.Put(r, "Tag", A.Block(new Vector3(0.016f, 0.022f, 0.002f)), Mat.Cloth, new Color(0.8f, 0.74f, 0.6f), new Vector3(0.016f, 0.07f, 0.004f), new Vector3(0f, 0f, -20f));
                    return body.GetComponent<Renderer>();
                }
            }
        }

        private static Hold GaolerChain(Transform grip, float scale, int path)
        {
            var r = Scaled(grip, "Chain", scale);
            var iron = A.Iron * 0.95f;
            A.Wrap(r, "Handle", -0.1f, 0.09f, 0.022f, GaolerHide, A.Cord * 0.8f);
            A.Pommel(r, "Pommel", -0.125f, 0.028f, A.DarkIron * 1.5f);
            A.Band(r, "Ferrule", 0.1f, 0.024f, 0.022f, A.DarkIron * 1.5f, 4);
            var eye = new Vector3(0f, 0.128f, 0f);
            A.Put(r, "Eye", I.Torus(0.016f, 0.005f, 8, 4), Mat.Steel, iron, eye, new Vector3(0f, 0f, 90f));
            const float rad = 0.09f;
            var coil = A.Loop(new Vector3(rad, eye.y + 0.01f, 0f), Vector3.right, Vector3.up, rad, 180f, 630f, 32, 0.03f);
            coil[0] = eye + Vector3.up * 0.01f;
            A.ChainAlong(r, "Coil", coil, 0.044f, iron);
            var lead = coil[coil.Length - 1];
            var top = new Vector3(0f, 0.3f, 0.017f);
            A.ChainAlong(r, "Lead", new[] { lead, top }, 0.034f, iron);
            switch (path)
            {
                case 2:
                {
                    var centre = top + Vector3.up * 0.07f;
                    A.Put(r, "Collar", I.Torus(0.055f, 0.009f, 23, 5), Mat.Steel, A.DarkIron * 1.4f, centre, new Vector3(90f, 0f, 0f));
                    A.Put(r, "Hinge", I.Tube(0.012f, 0.012f, 0.028f, 6), Mat.Steel, iron, centre + new Vector3(-0.055f, 0f, -0.014f), new Vector3(90f, 0f, 0f));
                    A.Put(r, "Hasp", A.Block(new Vector3(0.024f, 0.03f, 0.022f)), Mat.Steel, iron, centre + new Vector3(0.058f, 0f, 0f));
                    A.Put(r, "Ring", I.Torus(0.012f, 0.004f, 8, 4), Mat.Steel, iron, centre + new Vector3(0f, -0.066f, 0f), new Vector3(0f, 0f, 90f));
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * 45f * Mathf.Deg2Rad;
                        var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                        A.Put(r, "Spike" + i, A.Spike(0.0055f, 0.024f), Mat.Steel, A.BrightSteel * 0.85f, centre + d * 0.048f, Toward(-d));
                    }
                    return new Hold(0.43f, 0.22f, 0.12f, 0.3f, 0.02f);
                }
                case 3:
                {
                    var centre = top + Vector3.up * 0.06f;
                    A.Put(r, "LockLink", I.Torus(0.013f, 0.0045f, 8, 4), Mat.Steel, iron, top, new Vector3(0f, 0f, 90f));
                    var body = new List<Vector2> { new Vector2(0f, 0.03f), new Vector2(0.042f, 0.03f) };
                    for (int i = 1; i <= 8; i++)
                    {
                        float a = -i / 8f * Mathf.PI * 0.5f;
                        body.Add(new Vector2(Mathf.Cos(a) * 0.042f, Mathf.Sin(a) * 0.042f));
                    }
                    var padlock = MeshKit.Pivot(r, "Padlock", centre, new Vector3(0f, 0f, 180f));
                    var o = Mirrored(body);
                    A.Put(padlock, "Body", A.Plate("padlock", o, 0.008f, 0.012f), Mat.Steel, A.DarkIron * 1.5f, Vector3.zero);
                    A.Put(padlock, "Shackle", A.Sweep("padShackle", Join(new[] { new Vector3(-0.026f, 0.02f, 0f), new Vector3(-0.026f, 0.04f, 0f) }, A.Loop(new Vector3(0f, 0.04f, 0f), Vector3.right, Vector3.up, 0.026f, 180f, 0f, 11)), 0.0065f, 0.0065f, 8), Mat.Steel, iron * 1.1f, Vector3.zero);
                    A.Put(padlock, "Leg", MeshKit.Cylinder(0.0065f, 0.0065f, 0.02f, 6), Mat.Steel, iron * 1.1f, new Vector3(0.026f, 0.02f, 0f));
                    A.Put(padlock, "Keyhole", I.Orb(0.006f, 6, 4), Mat.Dark, Color.white, new Vector3(0f, -0.002f, 0.021f), Vector3.zero, new Vector3(1f, 1f, 0.4f));
                    A.Put(padlock, "KeySlot", A.Block(new Vector3(0.004f, 0.012f, 0.002f)), Mat.Dark, Color.white, new Vector3(0f, -0.01f, 0.0215f));
                    A.Put(padlock, "Escutcheon", I.Torus(0.0085f, 0.002f, 8, 4), Mat.Gold, A.Brass, new Vector3(0f, -0.004f, 0.021f), new Vector3(90f, 0f, 0f));
                    A.Studs(padlock, "Rivet", new Vector3(0f, -0.004f, 0.021f), Vector3.forward, 0.03f, 4, 0.004f, A.Brass, 0.78f);
                    return new Hold(0.43f, 0.22f, 0.12f, 0.3f, 0.02f);
                }
                default:
                {
                    var shank = A.Curve(top, top + new Vector3(0f, 0.05f, 0f), top + new Vector3(0f, 0.09f, 0f), 4);
                    var bend = A.Loop(top + new Vector3(0.032f, 0.09f, 0f), Vector3.right, Vector3.up, 0.032f, 180f, -20f, 10);
                    var hook = Join(shank, bend);
                    A.Put(r, "Hook", A.Sweep("gaolHook", hook, 0.011f, 0.0045f, 9), Mat.Steel, A.Iron * 1.1f, Vector3.zero);
                    var end = hook[hook.Length - 1];
                    A.Put(r, "Barb", A.Spike(0.0075f, 0.035f), Mat.Steel, A.BrightSteel * 0.85f, end, Toward(new Vector3(-0.6f, 0.8f, 0f)));
                    A.Put(r, "ShankEye", I.Torus(0.013f, 0.0045f, 8, 4), Mat.Steel, iron, top, new Vector3(0f, 0f, 90f));
                    if (path == 1)
                        foreach (float x in new[] { -0.05f, 0.05f })
                        {
                            var hang = new Vector3(rad + x, eye.y + 0.01f - rad + 0.004f, 0.017f);
                            var cuff = hang + new Vector3(0f, -0.07f, 0f);
                            A.ChainAlong(r, "Tether", new[] { hang, cuff + Vector3.up * 0.035f }, 0.022f, iron);
                            A.Put(r, "Manacle", I.Torus(0.032f, 0.0075f, 13, 5, 300f), Mat.Steel, A.DarkIron * 1.5f, cuff, new Vector3(90f, 0f, 120f));
                            A.Put(r, "Lock", A.Block(new Vector3(0.02f, 0.022f, 0.02f)), Mat.Steel, iron, cuff + new Vector3(0f, -0.032f, 0f));
                            A.Put(r, "Pin", I.Orb(0.007f, 6, 4), Mat.Steel, iron * 1.2f, cuff + new Vector3(0f, 0.032f, 0f));
                        }
                    return new Hold(0.41f, 0.22f, 0.12f, 0.3f, 0.02f);
                }
            }
        }

        private static void GaolerKeys(Transform at, float scale, int path, int keys = 5)
        {
            var r = Scaled(at, "KeyRing", scale);
            A.Put(r, "Ring", I.Torus(0.06f, 0.0055f, 20, 4), Mat.Steel, A.Iron, Vector3.zero, new Vector3(90f, 0f, 0f));
            int n = path == 3 ? keys + 2 : keys;
            for (int i = 0; i < n; i++)
            {
                float a = -90f + (i - (n - 1) * 0.5f) * 17f;
                var pos = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad), 0f) * 0.06f;
                bool big = path == 3 && i == n / 2;
                var key = Scaled(r, "Key" + i, big ? 1.6f : 1f, pos, new Vector3(0f, 0f, a + 90f));
                var metal = i % 2 == 0 ? A.Brass : A.Iron * 1.1f;
                A.Put(key, "Bow", I.Torus(0.013f, 0.0035f, 8, 3), Mat.Gold, metal, new Vector3(0f, -0.008f, 0f), new Vector3(90f, 0f, 0f));
                A.Put(key, "Collar", MeshKit.Cylinder(0.005f, 0.005f, 0.006f, 6), Mat.Gold, metal, new Vector3(0f, -0.027f, 0f));
                A.Put(key, "Shank", MeshKit.Cylinder(0.0034f, 0.0034f, 0.075f, 6), Mat.Gold, metal, new Vector3(0f, -0.021f, 0f), new Vector3(180f, 0f, 0f));
                A.Put(key, "Bit", A.Block(new Vector3(0.016f, 0.02f, 0.004f)), Mat.Gold, metal, new Vector3(0.009f, -0.084f, 0f));
                A.Put(key, "Ward", A.Block(new Vector3(0.006f, 0.005f, 0.0045f)), Mat.Gold, metal * 0.9f, new Vector3(0.019f, -0.079f, 0f));
            }
            if (path == 3) A.Put(r, "Tag", A.Block(new Vector3(0.022f, 0.034f, 0.005f)), Mat.Wood, A.Ash, new Vector3(0.05f, -0.07f, 0.004f), new Vector3(0f, 0f, 30f));
        }
    }
}
