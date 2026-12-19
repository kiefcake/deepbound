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
            float bottom = GibbetBottom(CageIndex), top = bottom + GibbetCageHeight;
            caged = true;
            gibbetHang = MeshKit.Pivot(transform, "GibbetHang", Vector3.up * GibbetCeiling);
            chain = MeshKit.Pivot(gibbetHang, "GibbetChain", Vector3.down * GibbetCeiling);
            for (float y = top; y < GibbetCeiling; y += 0.22f)
                ArtLibrary.Tint(MeshKit.Part(chain, "Link", MeshKit.Box(y % 0.44f < 0.22f ? new Vector3(0.05f, 0.2f, 0.12f) : new Vector3(0.12f, 0.2f, 0.05f)), Mat.Steel, new Vector3(0f, y + 0.1f, 0f)).GetComponent<Renderer>(), iron);
            cage = MeshKit.Pivot(gibbetHang, "GibbetCage", new Vector3(0f, bottom - GibbetCeiling, 0f));
            MeshKit.Part(cage, "Floor", MeshKit.Box(new Vector3(0.95f, 0.08f, 0.95f)), Mat.Steel, new Vector3(0f, 0.04f, 0f));
            MeshKit.Part(cage, "Roof", MeshKit.Box(new Vector3(0.95f, 0.08f, 0.95f)), Mat.Steel, new Vector3(0f, GibbetCageHeight - 0.04f, 0f));
            MeshKit.Part(cage, "Crown", MeshKit.Cylinder(0.3f, 0.06f, 0.2f, 8), Mat.Steel, new Vector3(0f, GibbetCageHeight + 0.1f, 0f));
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f * Mathf.Deg2Rad;
                MeshKit.Part(cage, "Bar", MeshKit.Box(new Vector3(0.05f, GibbetCageHeight, 0.05f)), Mat.Steel, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.44f + Vector3.up * GibbetCageHeight / 2f);
            }
            MeshKit.Part(cage, "Band", MeshKit.Cylinder(0.5f, 0.5f, 0.06f, 8), Mat.Steel, new Vector3(0f, GibbetCageHeight / 2f, 0f));
            if ((Cage.Value & PrisonerFlag) != 0)
            {
                var rag = MeshKit.Part(cage, "Prisoner", MeshKit.Cylinder(0.3f, 0.18f, 0.55f, 8), Mat.Cloth, new Vector3(0f, 0.36f, 0f));
                ArtLibrary.Tint(rag.GetComponent<Renderer>(), new Color(0.45f, 0.4f, 0.32f));
                MeshKit.Part(cage, "Head", MeshKit.Ball(0.14f, 6, 4), Mat.Bone, new Vector3(0f, 0.78f, 0f));
            }
            else
            {
                MeshKit.Part(cage, "Chest", MeshKit.Box(new Vector3(0.55f, 0.32f, 0.4f)), Mat.Wood, new Vector3(0f, 0.24f, 0f));
                MeshKit.Part(cage, "ChestBand", MeshKit.Box(new Vector3(0.58f, 0.06f, 0.43f)), Mat.Gold, new Vector3(0f, 0.3f, 0f));
            }
            MeshKit.MergeParts(chain);
        }

        private void BuildBowl()
        {
            MeshKit.Part(transform, "Pedestal", MeshKit.Cylinder(0.5f, 0.3f, 0.8f, 10), Mat.StoneWall, new Vector3(0f, 0.4f, 0f));
            MeshKit.Part(transform, "Bowl", MeshKit.Cylinder(0.75f, 0.45f, 0.4f, 12), Mat.Steel, new Vector3(0f, 1.0f, 0f));
            MeshKit.Part(transform, "Rim", MeshKit.Cylinder(0.8f, 0.8f, 0.06f, 12), Mat.Gold, new Vector3(0f, 1.2f, 0f));
            bowlSurface = MeshKit.Part(transform, "Mixture", MeshKit.Cylinder(0.68f, 0.68f, 0.03f, 12), Mat.Glow, new Vector3(0f, 1.16f, 0f)).transform;
            pestle = MeshKit.Part(transform, "Pestle", MeshKit.Cylinder(0.05f, 0.09f, 0.7f, 6), Mat.Bone, new Vector3(0.3f, 1.4f, 0f), new Vector3(0f, 0f, -25f)).transform;
        }
    }
}
