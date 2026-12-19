using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public class KennelGate : MonoBehaviour
    {
        public const float Height = 2.3f, OpenDegrees = 100f, Swing = 160f;

        private int group;
        private Transform leaf;
        private BoxCollider block;
        private SideShrine lever;
        private float angle, openTarget, nextSearch;

        public static KennelGate Build(Transform parent, Vector3 hinge, Vector3 along, Vector3 inward, float length, int group)
        {
            var go = new GameObject("KennelGate");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(hinge, Quaternion.LookRotation(along));
            var gate = go.AddComponent<KennelGate>();
            gate.group = group;
            gate.openTarget = Vector3.Dot(Vector3.Cross(Vector3.up, along), inward) > 0f ? OpenDegrees : -OpenDegrees;
            gate.leaf = MeshKit.Pivot(go.transform, "Leaf", Vector3.zero);
            for (float u = 0.1f; u < length; u += 0.4f)
                MeshKit.Part(gate.leaf, "Bar", MeshKit.Box(new Vector3(0.07f, Height, 0.07f)), Mat.Steel, new Vector3(0f, Height / 2f, u));
            foreach (float y in new[] { 0.2f, Height - 0.15f, Height / 2f })
                MeshKit.Part(gate.leaf, "Rail", MeshKit.Box(new Vector3(0.1f, 0.1f, length)), Mat.Steel, new Vector3(0f, y, length / 2f));
            MeshKit.Part(gate.leaf, "Lock", MeshKit.Box(new Vector3(0.2f, 0.25f, 0.2f)), Mat.Gold, new Vector3(0f, Height / 2f, length - 0.15f));
            MeshKit.MergeParts(gate.leaf);
            gate.block = go.AddComponent<BoxCollider>();
            gate.block.size = new Vector3(0.3f, Height, length);
            gate.block.center = new Vector3(0f, Height / 2f, length / 2f);
            return gate;
        }

        private void Update()
        {
            if (lever == null && Time.time >= nextSearch)
            {
                nextSearch = Time.time + 0.5f;
                foreach (var s in SideShrine.All)
                    if (s != null && s.Type.Value == SideShrine.Kind.Lever && s.Group.Value == group) { lever = s; break; }
            }
            bool open = lever != null && lever.Spent.Value;
            angle = Mathf.MoveTowards(angle, open ? openTarget : 0f, Swing * Time.deltaTime);
            leaf.localRotation = Quaternion.Euler(0f, angle, 0f);
            block.enabled = !open;
        }
    }
}
