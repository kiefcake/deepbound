using UnityEngine;

namespace Deepbound.Art
{
    // The floor bosses modelled in Blender. Their sources are tools/blender/models.
    public static class BossArt
    {
        public const string TwinCrown = "TwinCrown", TwinHalo = "TwinHalo", HandMirror = "HandMirror", ShieldMount = "ShieldMount", CandleHalo = "CandleHalo";

        public static void TwiceCrowned(HumanoidRig rig)
        {
            BlenderKit.Dress(rig, "TwiceCrowned");
            rig.Torso.Find("CloakHang").gameObject.AddComponent<CloakSway>();
            ShowSeam(rig, false);
            rig.GlowColor = new Color(1f, 0.62f, 0.2f);
            BlenderKit.LightWeakPoint(rig, rig.GlowColor);
            rig.StrideLength = 1.8f;
        }

        public static void MotherMarrow(HumanoidRig rig, Color light)
        {
            BlenderKit.Dress(rig, "MotherMarrow");
            Unknit(rig, false);
            rig.Rest = new HumanoidRig.Stance { Torso = new Vector3(7f, 0f, 0f), Head = new Vector3(4f, 0f, -5f), ArmL = new Vector3(-14f, 0f, -6f) };
            rig.GlowColor = light;
            BlenderKit.LightWeakPoint(rig, light);
            LightStaff(rig, 2.5f);
        }

        // Her shawl and basket come apart into the threads of the last phase, and the bones under them show.
        public static void Unknit(HumanoidRig rig, bool on)
        {
            foreach (var part in new[] { "Shawl", "BoneBasket" }) rig.Torso.Find(part).gameObject.SetActive(!on);
            rig.Torso.Find("Unknit").gameObject.SetActive(on);
            rig.ArmL.Find("NeedleClawsL").gameObject.SetActive(on);
            rig.ArmR.Find("NeedleClawsR").gameObject.SetActive(on);
        }

        // Returns the lantern: the reel line starts at it and its light goes out in the last phase.
        public static Renderer LanternFisher(HumanoidRig rig)
        {
            BlenderKit.Dress(rig, "LanternFisher");
            LightSpots(rig, false);
            rig.Rest = new HumanoidRig.Stance { Torso = new Vector3(9f, 0f, 0f), Head = new Vector3(-6f, 0f, 5f), ArmL = new Vector3(-10f, 0f, -12f), ArmR = new Vector3(0f, 0f, 7f) };
            rig.GlowColor = new Color(0.62f, 0.95f, 0.85f);
            return rig.Head.Find("Stalk/LanternHang/Lantern").GetComponent<Renderer>();
        }

        public static void LightSpots(HumanoidRig rig, bool on)
        {
            rig.Torso.Find("Spots").gameObject.SetActive(on);
            rig.Head.Find("FaceSpots").gameObject.SetActive(on);
        }

        public static void MotherVeyle(HumanoidRig rig)
        {
            BlenderKit.Dress(rig, "MotherVeyle");
            rig.Torso.Find("VeilHang").gameObject.AddComponent<CloakSway>();
            rig.Head.Find("Shards").gameObject.AddComponent<Spin>().DegreesPerSecond = 30f;
            BreakMirror(rig, false);
            rig.GlowColor = new Color(0.77f, 0.82f, 1f);
            BlenderKit.LightWeakPoint(rig, rig.GlowColor);
            LightStaff(rig, 2.5f);
        }

        public static void BreakMirror(HumanoidRig rig, bool on)
        {
            rig.ArmL.Find(HandMirror).gameObject.SetActive(!on);
            rig.ArmL.Find("BrokenMirror").gameObject.SetActive(on);
            rig.Head.Find("FaceCrack").gameObject.SetActive(on);
            rig.Head.Find("Shards").localScale = Vector3.one * (on ? 1.6f : 1f);
        }

        public static void HollowKing(HumanoidRig rig)
        {
            BlenderKit.Dress(rig, "HollowKing");
            rig.Hips.Find("TrainHang").gameObject.AddComponent<CloakSway>();
            rig.Torso.Find("KingHalo").gameObject.AddComponent<Spin>();
            TakeCrown(rig, false);
            rig.GlowColor = new Color(0.4f, 0.75f, 1f);
            BlenderKit.LightWeakPoint(rig, rig.GlowColor);
            // His fire lights his own crown and shoulders from the front: the throne stands in the dark end of the arena.
            // It hangs as far from the crown as from the shoulders: nearer the crown it burns the blades white.
            AddLight(rig.Torso, "HollowLight", new Vector3(0f, 0.7f, 0.7f), new Color(0.6f, 0.82f, 1f), 6f, 2.7f);
        }

        // The six swords of his crown leave his head and circle over it; the flame in him comes out through the empty skull.
        public static void TakeCrown(HumanoidRig rig, bool on)
        {
            rig.Head.Find("SwordCrown").gameObject.SetActive(!on);
            Show(on, rig.Torso.Find("KingHalo"), rig.Head.Find("HollowFire"), rig.Torso.Find("HollowCracks"));
        }

        public static void Gravewarden(HumanoidRig rig)
        {
            BlenderKit.Dress(rig, "Gravewarden");
            // A lit window under the tracery on his back. The hit radius follows the y scale, so flattening keeps it.
            rig.GetComponentInChildren<WeakPoint>(true).transform.localScale = new Vector3(1f, 1f, 0.35f);
            // Held across his front while he guards, so the door is seen where it stops a blow.
            rig.SetGuardShield(rig.ArmL.Find(ShieldMount), new Vector3(-0.1f, 0.1f, 0.67f), new Vector3(-3f, 8f, 0f));
            OpenVault(rig, false);
            rig.GlowColor = new Color(1f, 0.55f, 0.15f);
            rig.StrideLength = 2.6f;
        }

        // Without his door the vault in his chest stands open, the headstones break and the mace becomes a flail.
        public static void OpenVault(HumanoidRig rig, bool on)
        {
            var grip = rig.ArmR.Find("Grip");
            Show(!on, rig.ArmL.Find(ShieldMount), rig.Torso.Find("Headstones"), rig.Torso.Find("VaultShut"), grip.Find("MaceHead"));
            Show(on, rig.Torso.Find("BrokenStones"), rig.Torso.Find("VaultOpen"), grip.Find("GraveFlail"));
        }

        public static void Choirmaster(HumanoidRig rig)
        {
            BlenderKit.Dress(rig, "Choirmaster");
            rig.Head.Find(CandleHalo).gameObject.AddComponent<Spin>();
            SingAlone(rig, false);
            rig.GlowColor = new Color(0.7f, 0.3f, 1f);
            // Candle gold, since violet is lost against the light of his own staff; and that light is low, or it stains the white surplice.
            BlenderKit.LightWeakPoint(rig, new Color(1f, 0.8f, 0.3f));
            LightStaff(rig, 1.1f);
        }

        // The faces of his choir fall silent, his sewn mouth tears open and the organ on his back sounds.
        public static void SingAlone(HumanoidRig rig, bool on)
        {
            var halo = rig.Head.Find(CandleHalo);
            halo.GetComponent<Spin>().DegreesPerSecond = on ? 75f : 25f;
            Show(!on, rig.Head.Find("JawShut"), rig.Torso.Find("FacesSing"), halo.Find("LowFlames"));
            Show(on, rig.Head.Find("JawOpen"), rig.Torso.Find("FacesHush"), halo.Find("HighFlames"), rig.Torso.Find("PipeVoices"), rig.ArmL.Find("ChoirPagesGlow"), rig.ArmR.Find("Grip/ForkHum"));
        }

        // The casters' skeletons carry a light on the staff that Dress removes; without it they stand in the dark.
        private static void LightStaff(HumanoidRig rig, float intensity) =>
            AddLight(rig.ArmR.Find("Grip"), "StaffLight", new Vector3(0f, 0.97f, 0f), rig.GlowColor, 5f, intensity);

        private static void AddLight(Transform parent, string name, Vector3 at, Color color, float range, float intensity)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.localPosition = at;
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
        }

        private static void Show(bool on, params Transform[] pivots)
        {
            foreach (var pivot in pivots) pivot.gameObject.SetActive(on);
        }

        // The king and his shadow in one body: his left side turns to shadow and the seam between them opens.
        public static void JoinAsOne(HumanoidRig rig, Color shadow)
        {
            foreach (var side in new[] { rig.Torso.Find("TorsoShade"), rig.Hips.Find("HipsShade"), rig.Torso.Find("CloakHang/CloakShade"), rig.ArmL, rig.LegL })
                foreach (var r in side.GetComponentsInChildren<Renderer>(true))
                    if (!ArtLibrary.Is(r.sharedMaterial, Mat.Glow)) ArtLibrary.Tint(r, shadow);
            ShowSeam(rig, true);
        }

        private static void ShowSeam(HumanoidRig rig, bool on)
        {
            rig.Torso.Find("AsOneSeam").gameObject.SetActive(on);
            rig.Head.Find("AsOneEye").gameObject.SetActive(on);
            rig.ArmL.Find("AsOneArm").gameObject.SetActive(on);
        }
    }
}
