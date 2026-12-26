using System.Collections.Generic;
using Deepbound.Art;
using UnityEngine;

namespace Deepbound.Networking
{
    public partial class SmokeTest
    {
        // A modelled boss replaces what its skeleton wears, but the lights and the weak point must stay: same bone, place
        // and size, in both forms, after the parts are merged as they are at spawn.
        private void CheckBossModels()
        {
            var bosses = new (string name, CharacterArt.SkeletonKind kind, System.Action<HumanoidRig> dress, System.Action<HumanoidRig> last)[]
            {
                ("HollowKing", CharacterArt.SkeletonKind.King, BossArt.HollowKing, r => BossArt.TakeCrown(r, true)),
                ("Gravewarden", CharacterArt.SkeletonKind.Gravewarden, BossArt.Gravewarden, r => BossArt.OpenVault(r, true)),
                ("Choirmaster", CharacterArt.SkeletonKind.Hexer, BossArt.Choirmaster, r => BossArt.SingAlone(r, true)),
                ("TwiceCrowned", CharacterArt.SkeletonKind.King, BossArt.TwiceCrowned, r => BossArt.JoinAsOne(r, Color.grey)),
                ("MotherMarrow", CharacterArt.SkeletonKind.WitheringHag, r => BossArt.MotherMarrow(r, Color.white), r => BossArt.Unknit(r, true)),
                ("LanternFisher", CharacterArt.SkeletonKind.FrostWight, r => BossArt.LanternFisher(r), r => BossArt.LightSpots(r, true)),
                ("MotherVeyle", CharacterArt.SkeletonKind.ChoirAcolyte, BossArt.MotherVeyle, r => BossArt.BreakMirror(r, true)),
            };
            var faults = new List<string>();
            int points = 0;
            var stand = new GameObject("BossModels").transform;
            foreach (var (name, kind, dress, last) in bosses)
            {
                var plain = CharacterArt.BuildSkeleton(new GameObject(name + "Plain").transform, kind);
                plain.transform.parent.SetParent(stand, false);
                var was = plain.GetComponentInChildren<WeakPoint>(true);
                var rig = CharacterArt.BuildSkeleton(new GameObject(name).transform, kind);
                rig.transform.parent.SetParent(stand, false);
                dress(rig);
                MeshKit.MergeRig(rig);
                if (rig.GetComponentsInChildren<Light>(true).Length < plain.GetComponentsInChildren<Light>(true).Length) faults.Add(name + " lost its light");
                foreach (var form in new[] { "first", "last" })
                {
                    if (form == "last") last(rig);
                    var now = rig.GetComponentInChildren<WeakPoint>();
                    if (was == null && now == null) continue;
                    if (now == null) faults.Add(name + " has no weak point in its " + form + " form");
                    else if (was == null || now.transform.parent.name != was.transform.parent.name || now.transform.localPosition != was.transform.localPosition || !Mathf.Approximately(now.WorldRadius, was.WorldRadius))
                        faults.Add(name + " moved its weak point in its " + form + " form");
                    else points++;
                }
            }
            Destroy(stand.gameObject);
            if (points == 0) faults.Add("no weak point found on any boss");
            Log("boss models", points + " weak points kept over two forms" + (faults.Count == 0 ? "" : "; " + string.Join("; ", faults)), faults.Count == 0);
        }
    }
}
