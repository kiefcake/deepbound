using Deepbound.Player;
using UnityEngine;

namespace Deepbound.UI
{
    public partial class AfflictionOverlay
    {
        private static Texture2D shards;
        private float sunderK, confuseK, burnK, bleedK, drenchK, scorchK, rotK;
        private float nextDrop;
        private int shownSunder;
        private float sunderHitAt = -10f;

        private float HellLevel => sunderK + confuseK + burnK + bleedK + drenchK + scorchK + rotK;

        private void TickHell(bool on, PlayerDebuffs deb, float dt)
        {
            int stacks = on ? deb.Sunder : 0;
            if (stacks > shownSunder) sunderHitAt = Time.time;
            shownSunder = stacks;
            Approach(ref sunderK, stacks > 0, dt, 4f, 1.2f);
            Approach(ref confuseK, on && deb.Bewildered, dt, 4f, 1.6f);
            Approach(ref burnK, on && World.DungeonDirector.LocalInLava, dt, 6f, 1.4f);
            Approach(ref bleedK, on && deb.Bleeding, dt, 4f, 1.2f);
            Approach(ref drenchK, on && deb.Drenched, dt, 3f, 0.8f);
            Approach(ref scorchK, on && deb.Scorched, dt, 5f, 1.4f);
            Approach(ref rotK, on && deb.Rotting, dt, 2.5f, 1f);
            if ((bleedK > 0.3f || drenchK > 0.3f) && Time.time >= nextDrop) Drip();
        }

        private void DrawHell(float t, float calm)
        {
            float w = UiScale.W, h = UiScale.H;
            if (burnK > 0f) DrawBurning(burnK, t, calm, w, h);
            if (scorchK > 0f && burnK < scorchK) DrawBurning(scorchK * 0.55f, t, calm, w, h);
            if (bleedK > 0f) DrawBleeding(bleedK, t, calm, w, h);
            if (drenchK > 0f) DrawDrenched(drenchK, t, calm, w, h);
            if (rotK > 0f) Corners(smoke, h * 0.5f, rotK, new Color(PlayerDebuffs.RotColor.r, PlayerDebuffs.RotColor.g, PlayerDebuffs.RotColor.b, 0.45f * calm), -t * 0.4f, 1.2f);
            if (sunderK > 0f)
            {
                if (shards == null) shards = PaintShards();
                float hit = Mathf.Clamp01(1f - (t - sunderHitAt) / 0.5f);
                float reach = h * (0.32f + 0.08f * shownSunder) * (1f + 0.08f * hit);
                var c = PlayerDebuffs.SunderColor;
                Corners(shards, reach, sunderK, new Color(1f, 1f, 1f, (0.75f + 0.25f * hit) * calm), 0f, 0f);
                Corners(shards, reach, sunderK, new Color(c.r, c.g, c.b, (0.18f + 0.12f * Mathf.Sin(t * 5f) + 0.4f * hit) * calm), 0f, 0f);
            }
            if (confuseK > 0f) DrawConfusion(confuseK, t, calm, w, h);
        }

        private void DrawBurning(float k, float t, float calm, float w, float h)
        {
            const int rows = 12;
            for (int i = 0; i < rows; i++)
            {
                float f = i / (float)rows;
                float flicker = 0.85f + 0.15f * Mathf.Sin(t * 9f + i * 1.7f);
                GUI.color = new Color(1f, 0.38f + 0.2f * f, 0.08f, 0.42f * (1f - f) * (1f - f) * k * calm * flicker);
                GUI.DrawTexture(new Rect(0, h * (1f - 0.4f * (f + 1f / rows)), w, h * 0.4f / rows + 1f), Texture2D.whiteTexture);
            }
            Corners(smoke, h * 0.55f, k, new Color(1f, 0.45f, 0.1f, 0.45f * calm), t * 2f, 2f);
            if (Time.time >= nextSpark)
            {
                nextSpark = Time.time + 0.03f;
                sparks.Add(new Spark { P = new Vector2(Random.Range(0f, w), h + 4f), V = new Vector2(Random.Range(-25f, 25f), -Random.Range(h * 0.3f, h * 0.6f)), Born = Time.time, Life = Random.Range(0.5f, 1.1f), Size = h * Random.Range(0.005f, 0.012f), C = new Color(1f, Random.Range(0.35f, 0.7f), 0.15f) });
            }
        }

        private void DrawConfusion(float k, float t, float calm, float w, float h)
        {
            var c = PlayerDebuffs.ConfuseColor;
            var violet = new Color(0.7f, 0.45f, 1f);
            GUI.color = new Color(c.r, c.g, c.b, 0.07f * k * calm * (0.6f + 0.4f * Mathf.Sin(t * 2.3f)));
            GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
            var centre = new Vector2(w * 0.5f, h * 0.5f);
            for (int ring = 0; ring < 2; ring++)
            {
                float dir = ring == 0 ? 1f : -1f, rx = w * (0.44f - 0.06f * ring), ry = h * (0.42f - 0.06f * ring);
                int count = 9 + ring * 4;
                for (int i = 0; i < count; i++)
                {
                    float a = dir * t * (0.9f + 0.3f * ring) + i * Mathf.PI * 2f / count;
                    var p = centre + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
                    float s = h * (0.03f + 0.012f * Mathf.Sin(t * 3f + i)) * Ease(k);
                    var col = ring == 0 ? c : violet;
                    GUI.color = new Color(col.r, col.g, col.b, 0.55f * k * calm);
                    var keep = GUI.matrix;
                    UiScale.Rotate(dir * t * 200f + i * 40f, p);
                    GUI.DrawTexture(new Rect(p.x - s, p.y - s, s * 2f, s * 2f), smoke);
                    GUI.DrawTexture(new Rect(p.x - s * 0.4f, p.y - s * 0.4f, s * 0.8f, s * 0.8f), star);
                    GUI.matrix = keep;
                }
            }
        }

        private void Drip()
        {
            float h = UiScale.H, w = UiScale.W;
            bool blood = bleedK >= drenchK;
            nextDrop = Time.time + (blood ? 0.12f : 0.05f);
            float x = blood ? (Random.value < 0.5f ? Random.Range(0f, w * 0.2f) : w - Random.Range(0f, w * 0.2f)) : Random.Range(0f, w);
            var c = blood ? PlayerDebuffs.BleedColor : PlayerDebuffs.DrenchColor;
            sparks.Add(new Spark { P = new Vector2(x, -4f), V = new Vector2(0f, h * Random.Range(0.25f, 0.5f)), Born = Time.time, Life = Random.Range(0.8f, 1.6f), Size = h * Random.Range(0.004f, 0.009f), C = c });
        }

        private void DrawBleeding(float k, float t, float calm, float w, float h)
        {
            float beat = Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 2.6f)), 6f);
            var c = PlayerDebuffs.BleedColor;
            Corners(veins, h * (0.42f + 0.06f * beat), k, new Color(c.r, c.g, c.b, (0.45f + 0.35f * beat) * calm), 0f, 0f);
            GUI.color = new Color(c.r, c.g, c.b, 0.08f * k * beat * calm);
            GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
        }

        private void DrawDrenched(float k, float t, float calm, float w, float h)
        {
            const int rows = 10;
            var c = PlayerDebuffs.DrenchColor;
            for (int i = 0; i < rows; i++)
            {
                float f = i / (float)rows;
                GUI.color = new Color(c.r, c.g, c.b, 0.3f * (1f - f) * (1f - f) * k * calm * (0.85f + 0.15f * Mathf.Sin(t * 1.7f + i)));
                GUI.DrawTexture(new Rect(0, h * 0.28f * f, w, h * 0.28f / rows + 1f), Texture2D.whiteTexture);
            }
        }

        private static Texture2D PaintShards()
        {
            var cv = new Canvas(Size);
            var rng = new System.Random(4421);
            float R() => (float)rng.NextDouble();
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float d = Mathf.Sqrt(x * x + y * y) / Size;
                    float plate = Mathf.Clamp01((0.62f - d) * 5f);
                    float n = Fbm(x / 22f, y / 22f, 3);
                    float shade = 0.22f + 0.22f * n + 0.12f * Mathf.Sin((x + y) * 0.05f);
                    cv.Px[y * Size + x] = new Color(shade, shade * 0.95f, shade * 0.92f, plate * 0.92f);
                }
            var glow = new Color(1f, 0.45f, 0.12f, 0.5f);
            var hot = new Color(1f, 0.85f, 0.5f, 1f);
            for (int k = 0; k < 7; k++)
            {
                var at = new Vector2(R() * Size * 0.35f, R() * Size * 0.35f);
                float angle = Mathf.Deg2Rad * (R() * 90f);
                for (int seg = 0; seg < 6; seg++)
                {
                    angle += (R() - 0.5f) * 1.1f;
                    var next = at + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (18f + R() * 30f);
                    cv.Stroke(at, next, 4.5f, glow);
                    cv.Stroke(at, next, 1.4f, hot);
                    at = next;
                }
            }
            return cv.Bake();
        }
    }
}
