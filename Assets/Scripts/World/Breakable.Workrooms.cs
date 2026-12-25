using System.Collections;
using Deepbound.Art;
using Deepbound.Combat;
using Unity.Netcode;
using UnityEngine;

namespace Deepbound.World
{
    public partial class Breakable
    {
        public const float GibbetCeiling = 5.5f, GibbetCageHeight = 1f, GibbetGravity = 20f, GibbetBase = 2f, GibbetStep = 0.6f, GibbetRadius = 1.4f, GibbetSettle = 0.8f;
        public const byte PrisonerFlag = 0x10;

        public readonly NetworkVariable<byte> Cage = new NetworkVariable<byte>();

        public int WorkGroup { get; set; }
        public int CageContent { get; set; }

        private Transform cage, chain, gibbetHang, bowlSurface, pestle;
        private float nextFizz, stirSpeed, stirAngle;
        private bool caged;

        public static float GibbetBottom(int index) => GibbetBase + GibbetStep * index;

        public static float GibbetFall(int index) => Mathf.Sqrt(2f * GibbetBottom(index) / GibbetGravity);

        private int CageIndex => Cage.Value & 0x0f;

        private void SetUpGibbet()
        {
            if (!TryGetComponent<CapsuleCollider>(out var cap)) return;
            float bottom = GibbetBottom(CageIndex);
            cap.radius = 0.5f;
            cap.height = GibbetCeiling - bottom;
            cap.center = new Vector3(0f, (GibbetCeiling + bottom) / 2f, 0f);
            health.InvalidateBody();
        }

        private void SetUpBowl()
        {
            if (!TryGetComponent<CapsuleCollider>(out var cap)) return;
            cap.radius = 0.8f;
            cap.height = 1.3f;
            cap.center = new Vector3(0f, 0.65f, 0f);
            health.InvalidateBody();
        }

        private bool ServerBreakWorkroom()
        {
            switch (Type.Value)
            {
                case Kind.GibbetChain:
                    StartCoroutine(ServerCageFall());
                    return true;
                case Kind.AlchemyBowl:
                    DungeonDirector.Instance?.ServerAlchemyBoil(WorkGroup);
                    return true;
                case Kind.WardBell:
                    DungeonDirector.Instance?.ServerRingWard(WorkGroup);
                    return true;
            }
            return false;
        }

        private IEnumerator ServerCageFall()
        {
            float fall = GibbetFall(CageIndex);
            CageDropRpc(fall);
            yield return new WaitForSeconds(fall);
            DungeonDirector.Instance?.ServerGibbetLand(CageContent, transform.position);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void CageDropRpc(float fall)
        {
            Sfx.Play(Sound.Chain, transform.position + Vector3.up * GibbetBottom(CageIndex), 1f, 0.8f);
            Telegraph.Show(transform.position, GibbetRadius, fall, null);
            StartCoroutine(CageFallRoutine(fall));
        }

        private IEnumerator CageFallRoutine(float fall)
        {
            if (chain != null) chain.gameObject.SetActive(false);
            if (cage == null) yield break;
            caged = false;
            gibbetHang.localRotation = Quaternion.identity;
            float from = GibbetBottom(CageIndex), t0 = Time.time;
            while (Time.time - t0 < fall)
            {
                float k = (Time.time - t0) / fall;
                cage.localPosition = new Vector3(0f, from * (1f - k * k) - GibbetCeiling, 0f);
                yield return null;
            }
            cage.localPosition = Vector3.down * GibbetCeiling;
            if (TryGetComponent<CapsuleCollider>(out var cap)) cap.enabled = false;
            var at = transform.position + Vector3.up * 0.5f;
            Sfx.Play(Sound.Slam, at, 1f, 0.8f);
            Sfx.Play(Sound.Shatter, at, 0.5f, 1.2f);
            Vfx.Smoke(at, 4, 1f, 1.6f);
            Vfx.Embers(at, 12, new Color(0.8f, 0.75f, 0.65f), 4f, 0.05f, 0.6f);
            var local = Player.NetworkPlayer.Local;
            if (local != null && Vector3.Distance(local.transform.position, at) < 12f) local.AddShake(0.35f);
            for (float t = 0f; t < GibbetSettle; t += Time.deltaTime)
            {
                float decay = Mathf.Exp(-t * 4.5f);
                cage.localPosition = new Vector3(0f, -GibbetCeiling + 0.16f * decay * Mathf.Abs(Mathf.Sin(t * 14f)), 0f);
                cage.localRotation = Quaternion.Euler(0f, 0f, 4f + 7f * decay * Mathf.Cos(t * 11f));
                yield return null;
            }
            cage.localPosition = Vector3.down * GibbetCeiling;
            cage.localRotation = Quaternion.Euler(0f, 0f, 4f);
        }

        private void TickGibbet()
        {
            if (!caged || gibbetHang == null) return;
            float t = Time.time + CageIndex * 1.3f + transform.position.x;
            gibbetHang.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.1f) * 2.4f, Mathf.Sin(t * 0.37f) * 7f, Mathf.Sin(t * 0.83f + 1.7f) * 2.4f);
        }

        private void TickBowl()
        {
            if (bowlSurface == null) return;
            var mix = Color.black;
            int poured = 0;
            foreach (var vat in SideShrine.All)
            {
                if (vat == null || vat.Type.Value != SideShrine.Kind.Vat || vat.Group.Value != Cage.Value || vat.Coins.Value == 0) continue;
                mix += SideShrine.VatColor(vat.Choice.Value);
                poured++;
            }
            ArtLibrary.SetGlow(bowlSurface.GetComponent<Renderer>(), poured == 0 ? new Color(0.08f, 0.07f, 0.06f) : mix / poured * 0.9f);
            stirSpeed = Mathf.MoveTowards(stirSpeed, poured == 0 ? 0f : 140f + 40f * poured, Time.deltaTime * 120f);
            if (pestle != null && stirSpeed > 0.5f)
            {
                stirAngle += stirSpeed * Time.deltaTime;
                pestle.localPosition = new Vector3(Mathf.Cos(stirAngle * Mathf.Deg2Rad) * 0.18f, 1.4f, Mathf.Sin(stirAngle * Mathf.Deg2Rad) * 0.18f);
                pestle.localRotation = Quaternion.Euler(Mathf.Sin(stirAngle * Mathf.Deg2Rad) * 14f, 0f, -Mathf.Cos(stirAngle * Mathf.Deg2Rad) * 14f);
                float ripple = 1f + 0.04f * Mathf.Sin(stirAngle * Mathf.Deg2Rad * 3f);
                bowlSurface.localScale = new Vector3(ripple, 1f, 1f / ripple);
            }
            if (poured == 0 || Time.time < nextFizz) return;
            nextFizz = Time.time + Random.Range(0.3f, 0.7f);
            Vfx.Embers(bowlSurface.position, 2, mix / poured, 1.6f, 0.03f, 0.6f);
        }

        private void BuildGibbet()
        {
            var iron = new Color(0.3f, 0.3f, 0.32f);
            float bottom = GibbetBottom(CageIndex), top = bottom + GibbetCageHeight, h = GibbetCageHeight;
            caged = true;
            gibbetHang = MeshKit.Pivot(transform, "GibbetHang", Vector3.up * GibbetCeiling);
            chain = MeshKit.Pivot(gibbetHang, "GibbetChain", Vector3.down * GibbetCeiling);
            PropKit.Links(chain, "Link", new Vector3(0f, top + 0.26f, 0f), new Vector3(0f, GibbetCeiling, 0f), 0.1f, iron);
            MeshKit.MergeParts(chain);
            cage = MeshKit.Pivot(gibbetHang, "GibbetCage", new Vector3(0f, bottom - GibbetCeiling, 0f));
            PropKit.Put(cage, "Floor", ItemKit.Tube(0.48f, 0.48f, 0.06f, 8), Mat.Steel, iron * 0.8f, Vector3.zero);
            foreach (float y in new[] { 0.06f, h * 0.5f, h - 0.04f })
                PropKit.Put(cage, "Hoop", ItemKit.Torus(0.47f, 0.025f, 24, 5), Mat.Steel, iron * 1.1f, Vector3.up * y);
            for (int i = 0; i < 10; i++)
            {
                var q = Quaternion.Euler(0f, i * 36f, 0f);
                PropKit.Put(cage, "Bar", PropKit.Bevel(new Vector3(0.035f, h, 0.035f), 0.008f), Mat.Steel, iron, q * new Vector3(0f, h / 2f, 0.47f), (q * Quaternion.Euler(0f, 45f, 0f)).eulerAngles);
                PropKit.RivetAt(cage, "Rivet", q * new Vector3(0f, h * 0.5f, 0.5f), q * Vector3.forward, 0.014f, iron * 1.3f);
            }
            for (int i = 0; i < 4; i++)
                PropKit.Put(cage, "Rib", ItemKit.Torus(0.47f, 0.022f, 16, 5, 90f), Mat.Steel, iron, new Vector3(0f, h - 0.04f, 0f), new Vector3(0f, i * 45f, 90f), new Vector3(0.6f, 1f, 1f));
            PropKit.Put(cage, "Crown", MeshKit.Lathe("gibbetCrown", new[] { new Vector2(0f, 0f), new Vector2(0.12f, 0f), new Vector2(0.09f, 0.08f), new Vector2(0.05f, 0.18f), new Vector2(0f, 0.2f) }, 10, false), Mat.Steel, iron * 1.2f, Vector3.up * (h + 0.22f));
            PropKit.Put(cage, "Eye", ItemKit.Torus(0.06f, 0.015f, 12, 5), Mat.Steel, iron * 1.2f, Vector3.up * (h + 0.45f), new Vector3(90f, 0f, 0f));
            if ((Cage.Value & PrisonerFlag) != 0)
            {
                var rags = new Color(0.45f, 0.4f, 0.32f);
                var bone = new Color(0.78f, 0.72f, 0.6f);
                PropKit.Put(cage, "Prisoner", MeshKit.Lathe("gibbetRags", new[] { new Vector2(0f, 0f), new Vector2(0.3f, 0f), new Vector2(0.27f, 0.12f), new Vector2(0.22f, 0.34f), new Vector2(0.17f, 0.52f), new Vector2(0.1f, 0.6f), new Vector2(0f, 0.62f) }, 10, true), Mat.Cloth, rags, Vector3.up * 0.04f, Vector3.zero, new Vector3(1f, 1f, 0.8f));
                PropKit.Skull(cage, "Head", new Vector3(0f, 0.74f, 0.04f), new Vector3(28f, 12f, 8f), 0.11f, bone);
                foreach (float s in new[] { -1f, 1f })
                {
                    PropKit.Put(cage, "Arm", PropKit.LongBone(0.42f, 0.018f), Mat.Bone, bone, new Vector3(s * 0.17f, 0.52f, 0.06f), new Vector3(-150f, 0f, s * 20f));
                    PropKit.Put(cage, "Shin", PropKit.LongBone(0.38f, 0.02f), Mat.Bone, bone * 0.9f, new Vector3(s * 0.1f, 0.08f, 0.1f), new Vector3(80f, s * 10f, 0f));
                }
            }
            else
            {
                PropKit.Block(cage, "Chest", new Vector3(0.55f, 0.32f, 0.4f), Mat.Wood, PropKit.Oak, new Vector3(0f, 0.22f, 0f), default, 0.02f);
                foreach (float x in new[] { -0.18f, 0.18f })
                    PropKit.Block(cage, "ChestBand", new Vector3(0.05f, 0.34f, 0.42f), Mat.Gold, PropKit.Brass, new Vector3(x, 0.22f, 0f), default, 0.008f);
                PropKit.LockPlate(cage, "ChestLock", new Vector3(0f, 0.27f, 0.205f), Vector3.forward, Vector3.up, 0.09f, PropKit.Brass);
            }
            MeshKit.MergeParts(cage);
        }

        private void BuildBowl()
        {
            var stone = new Color(0.62f, 0.6f, 0.58f);
            var basin = MeshKit.Pivot(transform, "Basin", Vector3.zero);
            PropKit.Block(basin, "Plinth", new Vector3(1f, 0.14f, 1f), Mat.StoneWall, stone * 0.85f, Vector3.up * 0.07f, new Vector3(0f, 22.5f, 0f), 0.03f);
            PropKit.Put(basin, "Pedestal", MeshKit.Lathe("alchemyPedestal", new[] { new Vector2(0f, 0f), new Vector2(0.42f, 0f), new Vector2(0.42f, 0.06f), new Vector2(0.32f, 0.12f), new Vector2(0.24f, 0.2f), new Vector2(0.2f, 0.45f), new Vector2(0.26f, 0.52f), new Vector2(0.24f, 0.58f), new Vector2(0.2f, 0.64f), new Vector2(0.3f, 0.66f), new Vector2(0f, 0.66f) }, 8, false),
                Mat.StoneWall, stone, Vector3.up * 0.14f, new Vector3(0f, 22.5f, 0f));
            PropKit.Put(basin, "Bowl", ItemKit.Lathe("alchemyBowl", new[] { new Vector2(0f, 0f), new Vector2(0.3f, 0f), new Vector2(0.55f, 0.08f), new Vector2(0.72f, 0.24f), new Vector2(0.8f, 0.4f), new Vector2(0.76f, 0.42f), new Vector2(0.68f, 0.32f), new Vector2(0f, 0.3f) }, 14), Mat.Steel, new Color(0.42f, 0.36f, 0.3f), Vector3.up * 0.8f);
            PropKit.Put(basin, "Rim", ItemKit.Torus(0.79f, 0.035f, 32, 6), Mat.Gold, PropKit.Brass, Vector3.up * 1.2f);
            PropKit.Put(basin, "Girdle", ItemKit.Torus(0.66f, 0.022f, 28, 5), Mat.Gold, PropKit.Brass * 0.85f, Vector3.up * 1.03f);
            for (int i = 0; i < 6; i++)
            {
                var q = Quaternion.Euler(0f, i * 60f, 0f);
                PropKit.Put(basin, "Glyph", PropKit.Extrude("alchemyGlyph", new[] { new Vector2(0f, 0.06f), new Vector2(0.05f, -0.04f), new Vector2(-0.05f, -0.04f) }, 0.012f), Mat.Gold, PropKit.Brass * 1.1f, q * new Vector3(0f, 1.11f, 0.77f), (q * Quaternion.Euler(0f, 90f, 0f)).eulerAngles);
            }
            for (int i = 0; i < 3; i++)
            {
                var q = Quaternion.Euler(0f, i * 120f + 30f, 0f);
                PropKit.Put(basin, "Flask", MeshKit.Lathe("alchemyFlask", new[] { new Vector2(0f, 0f), new Vector2(0.07f, 0f), new Vector2(0.09f, 0.06f), new Vector2(0.07f, 0.13f), new Vector2(0.025f, 0.17f), new Vector2(0.025f, 0.24f), new Vector2(0.035f, 0.25f), new Vector2(0f, 0.25f) }, 10, true),
                    Mat.Bone, new Color(0.5f, 0.6f, 0.55f), q * new Vector3(0f, 0.14f, 0.43f));
            }
            MeshKit.MergeParts(basin);
            bowlSurface = MeshKit.Part(transform, "Mixture", PropKit.Puddle(0.7f, 3, 0.02f, 24), Mat.Glow, new Vector3(0f, 1.13f, 0f)).transform;
            pestle = MeshKit.Part(transform, "Pestle", MeshKit.Lathe("alchemyPestle", new[] { new Vector2(0f, -0.35f), new Vector2(0.09f, -0.32f), new Vector2(0.08f, -0.2f), new Vector2(0.045f, -0.05f), new Vector2(0.04f, 0.25f), new Vector2(0.055f, 0.32f), new Vector2(0f, 0.36f) }, 10, true),
                Mat.Bone, new Vector3(0.3f, 1.4f, 0f), new Vector3(0f, 0f, -25f)).transform;
        }
    }
}
