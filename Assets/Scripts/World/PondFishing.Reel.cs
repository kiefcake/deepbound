using Deepbound.Art;
using Deepbound.Player;
using Deepbound.UI;
using UnityEngine;

namespace Deepbound.World
{
    public partial class PondFishing
    {
        private const float MarkerSpeed = 0.8f, MarkerAccel = 6f, TensionRise = 0.55f, TensionEase = 0.5f, ProgressLoss = 0.15f;

        private int reelKind = -1;
        private float marker, markerVelocity, zone, zoneTarget, zoneWidth, progress, tension, nextShift, reelStart;
        private bool waitRelease;

        public bool Reeling => reelKind >= 0;

        private void BeginReel(int kind)
        {
            reelKind = kind;
            reelStart = Time.time;
            marker = 0.3f;
            markerVelocity = 0f;
            zone = 0.5f;
            zoneTarget = 0.5f;
            zoneWidth = Mathf.Lerp(0.36f, 0.2f, Catches[kind].Fight);
            progress = 0f;
            tension = 0f;
            nextShift = Time.time + 0.6f;
            waitRelease = true;
        }

        private void EndReel() => reelKind = -1;

        private void TickReel()
        {
            if (reelKind < 0) return;
            var me = NetworkPlayer.Local;
            if (me == null || Vector3.Distance(me.transform.position, transform.position) > Range + 2.5f) { FinishReel(false); return; }
            bool held = Binds.Held(Bind.Use) && !GameHud.MenuOpen;
            if (waitRelease) { if (!held) waitRelease = false; held = false; }
            var c = Catches[reelKind];
            float dt = Time.deltaTime;

            if (Time.time >= nextShift)
            {
                nextShift = Time.time + Random.Range(0.5f, 1.2f) * (1.25f - c.Fight * 0.5f);
                float half = zoneWidth * 0.5f + 0.04f;
                zoneTarget = Random.Range(half, 1f - half);
                Sfx.Play(Sound.Splash, FloatWorld(RigOf(me.OwnerClientId)), 0.2f + c.Fight * 0.3f, Random.Range(0.8f, 1.2f));
            }
            zone = Mathf.MoveTowards(zone, zoneTarget, (0.3f + c.Fight * 0.55f) * dt);
            markerVelocity = Mathf.MoveTowards(markerVelocity, held ? MarkerSpeed : -MarkerSpeed, MarkerAccel * dt);
            marker = Mathf.Clamp01(marker + markerVelocity * dt);
            if (marker <= 0f || marker >= 1f) markerVelocity = 0f;

            if (Mathf.Abs(marker - zone) <= zoneWidth * 0.5f)
            {
                progress += dt / ReelSeconds(reelKind);
                tension = Mathf.Max(0f, tension - TensionEase * dt);
            }
            else
            {
                progress = Mathf.Max(0f, progress - ProgressLoss * dt);
                tension += (TensionRise + c.Fight * 0.4f) * dt;
            }
            if (progress >= 1f) FinishReel(true);
            else if (tension >= 1f) { Sfx.Play(Sound.Chain, FloatWorld(RigOf(me.OwnerClientId)), 0.6f, 1.6f); FinishReel(false); }
            else if (Time.time - reelStart > ReelLimit - 1f) FinishReel(false);
        }

        private void FinishReel(bool landed)
        {
            reelKind = -1;
            var me = NetworkPlayer.Local;
            if (me != null) ReelRpc(me.NetworkObject, landed);
        }

        private void OnGUI()
        {
            if (NetworkPlayer.Local == null) return;
            bool biting = localBite > 0 && Now >= localBite && Now - localBite <= Window;
            if (reelKind < 0 && !biting) return;
            useGUILayout = false;
            UiSkin.Apply();
            float w = UiScale.W, h = UiScale.H;
            if (biting)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 30f) * 0.12f;
                var style = UiSkin.Derive(UiSkin.Small, new Color(1f, 0.86f, 0.3f), fontSize: Mathf.RoundToInt(64f * pulse), fontStyle: FontStyle.Bold, align: TextAnchor.MiddleCenter, wrap: false, slot: 462);
                UiSkin.ShadowLabel(new Rect(w / 2f - 80f, h / 2f - 150f, 160f, 80f), "!", style, new Color(0f, 0f, 0f, 0.7f), 2f);
                return;
            }
            const float bw = 22f, bh = 220f;
            float x = w / 2f + 190f, y = h / 2f - bh / 2f;
            UiSkin.Rect(new Rect(x - 3f, y - 3f, bw + 6f, bh + 6f), new Color(0f, 0f, 0f, 0.7f));
            UiSkin.Rect(new Rect(x, y, bw, bh), new Color(0.08f, 0.16f, 0.2f, 0.9f));
            float zoneTop = y + bh * (1f - Mathf.Clamp01(zone + zoneWidth * 0.5f)), zoneH = bh * Mathf.Min(zoneWidth, 1f);
            bool inside = Mathf.Abs(marker - zone) <= zoneWidth * 0.5f;
            UiSkin.Rect(new Rect(x, zoneTop, bw, zoneH), inside ? new Color(0.35f, 0.85f, 0.45f, 0.85f) : new Color(0.25f, 0.6f, 0.35f, 0.7f));
            var fishColor = RarityColor(Catches[reelKind].Rarity);
            UiSkin.Rect(new Rect(x + 3f, y + bh * (1f - zone) - 3f, bw - 6f, 6f), fishColor);
            float markerY = y + bh * (1f - marker);
            UiSkin.Rect(new Rect(x - 6f, markerY - 2f, bw + 12f, 4f), tension > 0.7f ? new Color(1f, 0.4f, 0.3f) : new Color(1f, 0.96f, 0.85f));
            UiSkin.Rect(new Rect(x + bw + 8f, y, 5f, bh), new Color(0f, 0f, 0f, 0.7f));
            UiSkin.Rect(new Rect(x + bw + 8f, y + bh * (1f - Mathf.Clamp01(progress)), 5f, bh * Mathf.Clamp01(progress)), new Color(0.75f, 0.88f, 1f));
            UiSkin.Rect(new Rect(x - 13f, y, 5f, bh), new Color(0f, 0f, 0f, 0.7f));
            UiSkin.Rect(new Rect(x - 13f, y + bh * (1f - Mathf.Clamp01(tension)), 5f, bh * Mathf.Clamp01(tension)), new Color(0.95f, 0.3f, 0.25f));
            GUI.Label(new Rect(x - 110f, y + bh + 8f, bw + 220f, 18f), "Hold F to rise. Keep the marker in the green.",
                UiSkin.Derive(UiSkin.Small, new Color(0.9f, 0.92f, 0.95f), align: TextAnchor.MiddleCenter, wrap: false, slot: 461));
        }
    }
}
