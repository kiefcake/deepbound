using System.Collections.Generic;
using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static class PropTemplates
    {
        private static Transform holder;
        private static readonly Dictionary<string, GameObject> made = new Dictionary<string, GameObject>();

        public static GameObject Place(string key, System.Func<Transform, GameObject> build, Transform parent, Vector3 position, Quaternion rotation)
        {
            // Floors remap stone materials per act while they build, so a template is only valid for the remap it was built under.
            key += "|" + ArtLibrary.Get(Mat.StoneWall).name + "|" + ArtLibrary.Get(Mat.Flagstone).name;
            if (!made.TryGetValue(key, out var template) || template == null)
            {
                if (holder == null)
                {
                    var h = new GameObject("PropTemplates");
                    h.SetActive(false);
                    Object.DontDestroyOnLoad(h);
                    holder = h.transform;
                }
                made[key] = template = build(holder);
            }
            var copy = Object.Instantiate(template, parent);
            copy.name = template.name;
            copy.transform.SetPositionAndRotation(position, rotation);
            // The template owns the merged meshes; a copy that kept MergedMesh would destroy them for every other copy.
            foreach (var owner in copy.GetComponentsInChildren<MergedMesh>(true))
            {
                owner.Mesh = null;
                Object.Destroy(owner);
            }
            return copy;
        }
    }
}
