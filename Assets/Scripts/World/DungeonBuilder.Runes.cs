using Deepbound.Art;
using UnityEngine;

namespace Deepbound.World
{
    public static partial class DungeonBuilder
    {
        public const float RuneGlow = 0.55f, RunePanelHeight = 2.45f, RunePanelSpacing = 5.5f, RuneWellMargin = 0.7f;
        private static readonly Color RuneHue = new Color(0.45f, 0.78f, 1f);

        public static int UnderRuneRooms { get; private set; }

        private static void Glyph(Vector3 at, Vector3 normal, Vector3 tangent, float size, Color body, Color heat, System.Random rng)
        {
            var up = Vector3.Cross(tangent, normal).normalized;
            if (up.y < 0f) up = -up;
            float w = Mathf.Max(0.035f, size * 0.13f), thin = w * 0.85f;
            GlowLine(at - up * (size * 0.5f), at + up * (size * 0.5f), w, normal, body, heat);
            switch (rng.Next(6))
            {
                case 0:
                    GlowLine(at + up * (size * 0.5f), at + tangent * (size * 0.35f) + up * (size * 0.15f), thin, normal, body, heat);
                    break;
                case 1:
                    GlowLine(at - tangent * (size * 0.3f), at + tangent * (size * 0.3f) + up * (size * 0.25f), thin, normal, body, heat);
                    break;
                case 2:
                    GlowLine(at + up * (size * 0.2f), at + tangent * (size * 0.3f) + up * (size * 0.45f), thin, normal, body, heat);
                    GlowLine(at + up * (size * 0.2f), at - tangent * (size * 0.3f) + up * (size * 0.45f), thin, normal, body, heat);
                    break;
                case 3:
                    GlowLine(at - (tangent + up) * (size * 0.3f), at + (tangent + up) * (size * 0.3f), thin, normal, body, heat);
                    break;
                case 4:
                    GlowLine(at - up * (size * 0.5f), at + tangent * (size * 0.3f) - up * (size * 0.2f), thin, normal, body, heat);
                    GlowLine(at, at - tangent * (size * 0.3f) + up * (size * 0.15f), thin, normal, body, heat);
                    break;
                default:
                    GlowLine(at + up * (size * 0.1f) - tangent * (size * 0.3f), at + up * (size * 0.1f) + tangent * (size * 0.3f), thin, normal, body, heat);
                    GlowLine(at - up * (size * 0.25f) - tangent * (size * 0.2f), at - up * (size * 0.25f) + tangent * (size * 0.2f), thin, normal, body, heat);
                    break;
            }
        }

        private static void UnderRunes(DungeonLayout.Room room, System.Random rng)
        {
            var hue = Color.Lerp(theme.TorchColor, RuneHue, 0.65f);
            Color body = hue * 0.6f, heat = hue * RuneGlow;
            var floor = room.Center + Vector3.up * 0.012f;
            if (room.Feature == RoomFeature.Undervault) WellBand(floor, body, heat, rng);
            else RuneCircle(floor, Mathf.Min(room.Size.x, room.Size.y) * 0.26f, body, heat, rng);
            WallRunes(room, body, heat, rng);
            UnderRuneRooms++;
        }

        private static void RuneCircle(Vector3 centre, float radius, Color body, Color heat, System.Random rng)
        {
            soft.Add(MeshKit.Cylinder(radius + 0.18f, radius + 0.18f, 0.01f, 40), Tinted(Mat.Dark, new Color(0.08f, 0.08f, 0.09f)), Matrix4x4.Translate(centre + Vector3.down * 0.01f));
            GlowRing(centre, Vector3.up, Vector3.right, radius, 0.07f, 40, body, heat);
            GlowRing(centre, Vector3.up, Vector3.right, radius * 0.78f, 0.05f, 32, body, heat);
            GlowRing(centre, Vector3.up, Vector3.right, radius * 0.3f, 0.045f, 16, body, heat);
            const int glyphs = 10;
            for (int i = 0; i < glyphs; i++)
            {
                float a = i * Mathf.PI * 2f / glyphs;
                var radial = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Glyph(centre + radial * (radius * 0.89f), Vector3.up, new Vector3(-radial.z, 0f, radial.x), radius * 0.14f, body, heat, rng);
            }
            for (int i = 0; i < 4; i++)
            {
                float a = (i + 0.5f) * Mathf.PI * 0.5f;
                var radial = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                GlowLine(centre + radial * (radius * 0.3f), centre + radial * (radius * 0.78f), 0.045f, Vector3.up, body, heat);
            }
            Glyph(centre, Vector3.up, Vector3.right, radius * 0.3f, body, heat, rng);
        }

        private static void WellBand(Vector3 centre, Color body, Color heat, System.Random rng)
        {
            float hx = DungeonLayout.WellHalfX + DungeonLayout.StairWall + RuneWellMargin, hz = DungeonLayout.WellHalfZ + DungeonLayout.StairWall + RuneWellMargin;
            var corners = new[] { new Vector3(-hx, 0f, -hz), new Vector3(hx, 0f, -hz), new Vector3(hx, 0f, hz), new Vector3(-hx, 0f, hz) };
            for (int i = 0; i < 4; i++)
            {
                var a = centre + corners[i];
                var b = centre + corners[(i + 1) % 4];
                GlowLine(a, b, 0.06f, Vector3.up, body, heat);
                var along = (b - a).normalized;
                var outward = Vector3.Cross(along, Vector3.down);
                GlowLine(a + outward * 0.9f, b + outward * 0.9f, 0.04f, Vector3.up, body, heat);
                float length = Vector3.Distance(a, b);
                for (float t = 1.2f; t < length - 0.8f; t += 1.6f)
                    Glyph(a + along * t + outward * 0.45f, Vector3.up, along, 0.5f, body, heat, rng);
            }
        }

        private static void WallRunes(DungeonLayout.Room room, Color body, Color heat, System.Random rng)
        {
            var slab = Tinted(Mat.Dark, new Color(0.1f, 0.1f, 0.11f));
            for (int side = 0; side < 4; side++)
            {
                var d = DungeonLayout.Dir[side];
                bool alongX = side == 0 || side == 2;
                float half = (alongX ? room.Size.y : room.Size.x) / 2f, length = alongX ? room.Size.x : room.Size.y;
                var outward = new Vector3(d.x, 0f, d.y);
                var tangent = alongX ? Vector3.right : Vector3.forward;
                var hole = room.HoleOn(side);
                int panels = Mathf.Max(1, Mathf.FloorToInt((length - 4f) / RunePanelSpacing));
                for (int k = 0; k < panels; k++)
                {
                    float t = (k - (panels - 1) * 0.5f) * RunePanelSpacing;
                    if (room.Doors[side] && Mathf.Abs(t) < DungeonLayout.CorridorWidth / 2f + 1.8f) continue;
                    if (hole != null && Mathf.Abs(t - hole.Along) < WallHole.Width / 2f + 1f) continue;
                    var face = room.Center + outward * (half - 0.03f) + tangent * t + Vector3.up * RunePanelHeight;
                    soft.AddBox(face + outward * 0.01f, alongX ? new Vector3(1.1f, 1.5f, 0.04f) : new Vector3(0.04f, 1.5f, 1.1f), slab);
                    GlowRing(face - outward * 0.02f, -outward, tangent, 0.46f, 0.035f, 18, body, heat);
                    Glyph(face - outward * 0.02f, -outward, tangent, 0.5f, body, heat, rng);
                    GlowLine(face - outward * 0.02f + Vector3.down * 0.62f - tangent * 0.35f, face - outward * 0.02f + Vector3.down * 0.62f + tangent * 0.35f, 0.035f, -outward, body, heat);
                }
            }
        }
    }
}
