using System.Collections.Generic;
using UnityEngine;

namespace Deepbound.Art
{
    public class WornRack : MonoBehaviour
    {
        public struct Piece
        {
            public WornItems.Kind Kind;
            public WornItems.Slot Slot;
            public bool Mythic;
            public Bounds Rest;
        }

        public WornHull Hull;
        public WornTemplate Harness;
        public HumanoidRig Rig;
        public Transform Torso, Belt, Back;
        public Matrix4x4 BeltRest, BackRest;
        public readonly List<Piece> Pieces = new List<Piece>();
        public readonly List<Transform> Frames = new List<Transform>();
        public readonly WornLoadout Worn = new WornLoadout();
        public UnityEngine.Rendering.ShadowCastingMode Shadows;
        public bool Dressed;

        public void Capture(HumanoidRig rig)
        {
            Rig = rig;
            Torso = rig.Torso;
            Hull = WornHull.Measure(rig);
            Belt = Hull.BeltOnHips ? rig.Hips : rig.Torso;
            var cloak = rig.Torso.Find("CloakHang");
            Back = cloak != null ? cloak : rig.Torso;
            BeltRest = Belt.worldToLocalMatrix * Torso.localToWorldMatrix;
            BackRest = Back.worldToLocalMatrix * Torso.localToWorldMatrix;
        }

        public Transform Frame(WornItems.Bone bone)
        {
            var parent = bone == WornItems.Bone.Belt ? Belt : bone == WornItems.Bone.Back ? Back : Torso;
            var rest = bone == WornItems.Bone.Belt ? BeltRest : bone == WornItems.Bone.Back ? BackRest : Matrix4x4.identity;
            string name = "Worn" + bone;
            foreach (var f in Frames) if (f != null && f.parent == parent && f.name == name) return f;
            var frame = MeshKit.Pivot(parent, name, rest.GetColumn(3));
            frame.localRotation = rest.rotation;
            Frames.Add(frame);
            return frame;
        }

        private void OnDestroy() => Harness?.Release();

        public void Clear()
        {
            foreach (var f in Frames)
                if (f != null)
                {
                    f.gameObject.SetActive(false);
                    Destroy(f.gameObject);
                }
            Frames.Clear();
            Pieces.Clear();
        }
    }
}
