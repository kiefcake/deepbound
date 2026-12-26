using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Deepbound.Art
{
    // Puts a figure exported by tools/blender on a humanoid skeleton's HumanoidRig. Its FBX holds the meshes, each named
    // Part__Material__Colour[_Glow]__Pivot; the JSON beside it lists the pivots it adds to the rig's own.
    public static class BlenderKit
    {
        private const string Folder = "Blender/";

        private sealed class Part
        {
            public string Name, Material, Pivot;
            public Color Colour;
            public float Glow;
            public Mesh Mesh;
        }

        [System.Serializable]
        private sealed class Hook
        {
            public string Name, Parent;
            public Vector3 Position, Euler;
        }

        [System.Serializable]
        private sealed class HookList
        {
            public Hook[] Hooks;
        }

        private sealed class Figure
        {
            public Hook[] Hooks;
            public readonly List<Part> Parts = new List<Part>();
        }

        private static readonly Dictionary<string, Figure> Figures = new Dictionary<string, Figure>();

        // Replaces everything the rig wears but its weak point: the hit zone stays where the skeleton had it, and the
        // figure is modelled with a setting that reaches it. Glow parts on the rig's own bones become its GlowRenderers; those on pivots
        // the figure adds (a crown, a crack that opens in a later phase) keep the colour they were modelled with.
        public static void Dress(HumanoidRig rig, string figure)
        {
            var model = Load(figure);
            if (model == null) return;
            var pivots = Bones(rig);
            Strip(pivots);
            rig.Rest = new HumanoidRig.Stance();
            var own = new HashSet<string>(pivots.Keys);
            foreach (var hook in model.Hooks)
                pivots[hook.Name] = MeshKit.Pivot(pivots[hook.Parent], hook.Name, hook.Position, hook.Euler);
            var glow = new List<Renderer>();
            foreach (var part in model.Parts)
            {
                var r = Put(part, pivots[part.Pivot]);
                if (part.Material == Mat.Glow && own.Contains(part.Pivot)) glow.Add(r);
            }
            rig.GlowRenderers = glow.ToArray();
        }

        // Gives the weak point the light of the figure round it instead of the skeleton's.
        public static void LightWeakPoint(HumanoidRig rig, Color light) => rig.GetComponentInChildren<WeakPoint>(true).Glow = light;

        // Stands a figure that is a prop, not a body, on a parent of its own.
        public static void Place(Transform parent, string figure)
        {
            var model = Load(figure);
            if (model == null) return;
            foreach (var part in model.Parts) Put(part, parent);
        }

        private static Renderer Put(Part part, Transform pivot)
        {
            var r = MeshKit.Part(pivot, part.Name, part.Mesh, part.Material, Vector3.zero).GetComponent<Renderer>();
            if (part.Material == Mat.Glow)
            {
                ArtLibrary.SetGlow(r, part.Colour * part.Glow);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            else ArtLibrary.Tint(r, part.Colour);
            return r;
        }

        // Some skeleton kinds bend an elbow or lower the hips; the figures are modelled on the plain rest pose.
        private static Dictionary<string, Transform> Bones(HumanoidRig rig)
        {
            var bones = new Dictionary<string, Transform>();
            void Bone(string name, Transform bone, Transform parent, Vector3 at, float pitch = 0f)
            {
                bone.SetParent(parent, false);
                bone.localPosition = at;
                bone.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                bones[name] = bone;
            }
            var grip = System.Array.Find(rig.ArmR.GetComponentsInChildren<Transform>(true), t => t.name == "Grip");
            Bone("Hips", rig.Hips, rig.Hips.parent, new Vector3(0f, 0.92f, 0f));
            Bone("Torso", rig.Torso, rig.Hips, Vector3.zero);
            Bone("Head", rig.Head, rig.Torso, new Vector3(0f, 0.66f, 0f));
            Bone("ArmL", rig.ArmL, rig.Torso, new Vector3(-0.21f, 0.58f, 0f));
            Bone("ArmR", rig.ArmR, rig.Torso, new Vector3(0.21f, 0.58f, 0f));
            Bone("LegL", rig.LegL, rig.Hips, new Vector3(-0.1f, -0.04f, 0f));
            Bone("LegR", rig.LegR, rig.Hips, new Vector3(0.1f, -0.04f, 0f));
            Bone("Grip", grip, rig.ArmR, new Vector3(0f, -0.6f, 0f), 80f);
            return bones;
        }

        private static void Strip(Dictionary<string, Transform> bones)
        {
            var kept = new HashSet<Transform>(bones.Values);
            var worn = new List<GameObject>();
            foreach (var bone in kept)
                foreach (Transform child in bone)
                    if (!kept.Contains(child) && !child.TryGetComponent<WeakPoint>(out _)) worn.Add(child.gameObject);
            foreach (var g in worn) Object.DestroyImmediate(g);
        }

        private static Figure Load(string name)
        {
            if (Figures.TryGetValue(name, out var figure)) return figure;
            var prefab = Resources.Load<GameObject>(Folder + name);
            var hooks = Resources.Load<TextAsset>(Folder + name);
            if (prefab == null || hooks == null) Debug.LogError("[BlenderKit] Missing model '" + name + "'. Run python tools/blender/build.py.");
            else
            {
                figure = new Figure { Hooks = JsonUtility.FromJson<HookList>(hooks.text).Hooks };
                foreach (var filter in prefab.GetComponentsInChildren<MeshFilter>(true)) figure.Parts.Add(PartOf(filter.name, filter.sharedMesh));
            }
            Figures[name] = figure;
            return figure;
        }

        private static Part PartOf(string name, Mesh mesh)
        {
            var words = name.Split(new[] { "__" }, System.StringSplitOptions.None);
            var colour = words[2].Split('_');
            ColorUtility.TryParseHtmlString("#" + colour[0], out var tint);
            return new Part
            {
                Name = words[0], Material = words[1], Pivot = words[3], Mesh = mesh, Colour = tint,
                Glow = colour.Length > 1 ? float.Parse(colour[1], CultureInfo.InvariantCulture) : 1f,
            };
        }
    }
}
