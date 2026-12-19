using Deepbound.Art;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.Enemies
{
    public partial class EnemyBrain
    {
        public const float RestChance = 0.3f, RiseSeconds = 0.8f, RestSightHalfAngle = 40f, RestNotice = 1.6f, RestSenseRadius = 1.8f, RestHold = 3600f;
        public const float SitBow = 24f, PrayBow = 30f, FeedBow = 38f, FeedGnaw = 9f;

        public readonly NetworkVariable<RestPose> Resting = new NetworkVariable<RestPose>();

        public int Rises { get; private set; }

        private static readonly Vector3 RibTurn = (Quaternion.Euler(90f, 0f, 0f) * Quaternion.Euler(0f, 70f, 0f)).eulerAngles;

        private bool restShown;
        private Transform carcass;

        public bool IsResting => Resting.Value != RestPose.None;

        public RestPose RestFor => visualKind switch
        {
            CharacterArt.SkeletonKind.Warrior or CharacterArt.SkeletonKind.Archer or CharacterArt.SkeletonKind.Shieldbearer
                or CharacterArt.SkeletonKind.Brute or CharacterArt.SkeletonKind.Plaguebearer or CharacterArt.SkeletonKind.FrostWight => RestPose.Sit,
            CharacterArt.SkeletonKind.Necromancer or CharacterArt.SkeletonKind.ChoirAcolyte or CharacterArt.SkeletonKind.Hexer
                or CharacterArt.SkeletonKind.Cantor or CharacterArt.SkeletonKind.RimeMagus or CharacterArt.SkeletonKind.WitheringHag => RestPose.Kneel,
            CharacterArt.SkeletonKind.Ghoul => RestPose.Feed,
            _ => RestPose.None,
        };

        public bool ServerRest(Vector3 face, RestPose forced = RestPose.None)
        {
            var pose = forced != RestPose.None ? forced : RestFor;
            if (!IsServer || IsDead || pose == RestPose.None || IsBoss || Elite.Value || IsChampion || OnPatrol || !Searcher) return false;
            face.y = 0f;
            if (face.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(face);
            if (agent.isOnNavMesh) agent.ResetPath();
            Resting.Value = pose;
            return true;
        }

        private bool ShouldRise => target != null || called != null || Investigating || Lured || Time.time - health.LastHurtTime < 1f;

        private void Rise()
        {
            bool woken = Resting.Value == RestPose.Sleep;
            Resting.Value = RestPose.None;
            if (woken) PlayActionRpc(RigAction.Alarm, RiseSeconds);
            busyUntil = Mathf.Max(busyUntil, Time.time + RiseSeconds);
            Rises++;
        }

        private float RestSight => Resting.Value == RestPose.Sleep ? -1f : IsResting ? RestSightHalfAngle : SightHalfAngle;

        private float RestSense => IsResting ? RestSenseRadius : SenseRadius;

        private void TickRestVisual()
        {
            var pose = IsDead ? RestPose.None : Resting.Value;
            if (pose != RestPose.None)
            {
                var e = pose == RestPose.Sit ? Emote.Sit : pose == RestPose.Sleep ? Emote.Sleep : Emote.Kneel;
                if (Rig.EmoteNow != e || !Rig.Emoting) Rig.PlayEmote(e, RestHold);
                Rig.GlancePitch = pose == RestPose.Sit ? SitBow : pose == RestPose.Kneel ? PrayBow : pose == RestPose.Sleep ? 0f : FeedBow;
                Rig.HeadBob = pose == RestPose.Feed ? FeedGnaw : 0f;
                if (pose == RestPose.Feed && carcass == null) carcass = BuildCarcass();
                restShown = true;
                return;
            }
            if (!restShown) return;
            restShown = false;
            Rig.EndEmote();
            Rig.GlancePitch = 0f;
            Rig.HeadBob = 0f;
            if (carcass != null)
            {
                var level = World.DungeonDirector.Instance != null ? World.DungeonDirector.Instance.LevelRoot : null;
                carcass.SetParent(level, true);
                carcass = null;
            }
        }

        private Transform BuildCarcass()
        {
            var root = new GameObject("Carcass").transform;
            root.SetParent(transform, false);
            root.localPosition = new Vector3(0f, 0.02f, 0.55f);
            var rng = new System.Random((int)(NetworkObjectId * 7919UL % 100000UL));
            for (int i = 0; i < 6; i++)
            {
                float a = (float)rng.NextDouble() * 360f;
                var p = Quaternion.Euler(0f, a, 0f) * Vector3.forward * (float)rng.NextDouble() * 0.35f + Vector3.up * 0.03f;
                MeshKit.Part(root, "Bone" + i, MeshKit.Box(new Vector3(0.05f, 0.05f, 0.28f + (float)rng.NextDouble() * 0.2f)), Mat.Bone, p,
                    new Vector3(0f, (float)rng.NextDouble() * 180f, (float)rng.NextDouble() * 20f));
            }
            for (int i = 0; i < 4; i++)
                MeshKit.Part(root, "Rib" + i, MeshKit.Lathe("carcassRib" + i, new[] { new Vector2(0.13f + i * 0.012f, 0f), new Vector2(0.145f + i * 0.012f, 0.016f), new Vector2(0.13f + i * 0.012f, 0.032f) }, 8, true, 220f),
                    Mat.Bone, new Vector3(0f, 0.1f, -0.12f + i * 0.07f), RibTurn);
            MeshKit.Part(root, "Spine", MeshKit.Box(new Vector3(0.05f, 0.05f, 0.42f)), Mat.Bone, new Vector3(0f, 0.03f, -0.02f), Vector3.zero);
            MeshKit.Part(root, "Skull", MeshKit.Ball(0.1f, 8, 6), Mat.Bone, new Vector3(0.05f, 0.08f, 0.3f), new Vector3(-20f, 40f, 75f));
            var gore = MeshKit.Part(root, "Gore", MeshKit.Box(new Vector3(0.34f, 0.025f, 0.46f)), Mat.Cloth, new Vector3(0f, 0.005f, 0f), new Vector3(0f, 12f, 0f));
            ArtLibrary.Tint(gore.GetComponent<Renderer>(), new Color(0.28f, 0.06f, 0.05f));
            for (int i = 0; i < 3; i++)
            {
                var scrap = MeshKit.Part(root, "Scrap" + i, MeshKit.Box(new Vector3(0.09f, 0.04f, 0.12f)), Mat.Leather, new Vector3(-0.12f + i * 0.12f, 0.06f, -0.08f + i * 0.09f), new Vector3(0f, i * 50f, 15f));
                ArtLibrary.Tint(scrap.GetComponent<Renderer>(), new Color(0.45f, 0.12f, 0.1f));
            }
            return root;
        }
    }
}
