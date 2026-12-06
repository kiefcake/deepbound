using UnityEngine;

namespace Deepbound.EditorTools
{
    public static partial class ArtBaker
    {
        private static float Sq(float x) => x * x;

        private static float Ellipse(float x, float y, float cx, float cy, float rx, float ry) => Mathf.Sqrt(Sq((x - cx) / rx) + Sq((y - cy) / ry));

        private static float Dome(float d) => Mathf.Sqrt(Mathf.Clamp01(1f - d * d));

        private static Color TufaRock(float u, float v)
        {
            float bed = Fbm(u, v, 2f, 6f, 3, 132);
            float layer = Mathf.Sin((v * 9f + bed * 1.6f) * Mathf.PI * 2f) * 0.5f + 0.5f;
            float wu = u + (Fbm(u, v, 3f, 3f, 3, 131) - 0.5f) * 0.04f;
            int cx = Mathf.FloorToInt(wu * 5f), cy = Mathf.FloorToInt(v * 8f);
            float dirSign = Hash(Mod(cx, 5), Mod(cy, 8), 133) < 0.5f ? 1f : -1f;
            float tool = Mathf.Abs(Mathf.Sin((u * 24f + dirSign * v * 16f) * Mathf.PI));
            float patch = Mathf.Clamp01(Fbm(u, v, 5f, 8f, 2, 134) * 2f - 0.6f);
            float groove = (1f - Mathf.SmoothStep(0f, 1f, tool / 0.22f)) * patch;
            Voronoi(u * 30f, v * 30f, 30, out float pd, out float _, out float pid);
            float pore = pid > 0.55f ? Mathf.Clamp01(1f - pd * 4.5f) : 0f;
            float cavity = TufaCavity(u, v);
            float grain = Fbm(u, v, 32f, 32f, 3, 136);
            float tone = 0.4f + layer * 0.07f + grain * 0.08f - groove * 0.05f;
            var rock = new Color(tone * 1.08f, tone * 0.95f, tone * 0.76f);
            rock = Color.Lerp(rock, new Color(0.3f, 0.27f, 0.22f), Mathf.Clamp01(bed - 0.5f) * 0.8f);
            rock *= (1f - pore * 0.55f) * (1f - cavity * 0.45f);
            float soot = Mathf.Clamp01((Fbm(u, v, 3f, 2f, 3, 137) - 0.55f) * 2.5f);
            rock = Color.Lerp(rock, new Color(0.11f, 0.1f, 0.09f), soot * 0.45f);
            rock.a = 0.55f + layer * 0.12f + grain * 0.2f - groove * 0.25f - pore * 0.4f - cavity * 0.35f;
            return rock;
        }

        private static float TufaCavity(float u, float v) => Mathf.Clamp01((Fbm(u, v, 4f, 4f, 4, 135) - 0.62f) * 4f);

        private static float TufaGloss(float u, float v) => 0.06f + TufaCavity(u, v) * 0.25f;

        private static Color CharnelBones(float u, float v) => v >= 0.62f && v < 0.78f ? SkullRow(u, (v - 0.62f) / 0.16f) : BoneEnds(u, v);

        private static float CharnelGloss(float u, float v) => 0.1f + Fbm(u, v, 12f, 12f, 2, 148) * 0.12f;

        private static Color BoneEnds(float u, float v)
        {
            const int cols = 22;
            const float rh = 0.62f / 12f;
            int row;
            float ly;
            if (v < 0.62f)
            {
                row = Mathf.FloorToInt(v / rh);
                ly = v / rh - row;
            }
            else
            {
                float w = (v - 0.78f) / rh;
                row = 40 + Mathf.FloorToInt(w);
                ly = w - Mathf.Floor(w);
            }
            float shift = (row % 2) * 0.5f + Hash(row, 7, 141) * 0.3f;
            float x = u * cols - shift;
            int k0 = Mathf.FloorToInt(x);
            float best = 9f, id = 0f;
            bool marrow = false;
            for (int k = k0 - 1; k <= k0 + 1; k++)
            {
                int kk = Mod(k, cols);
                float jx = (Hash(kk, row, 142) - 0.5f) * 0.18f, jy = (Hash(kk, row, 143) - 0.5f) * 0.16f;
                float rx = 0.38f + Hash(kk, row, 144) * 0.1f, ry = 0.36f + Hash(kk, row, 145) * 0.08f;
                float dx = x - (k + 0.5f + jx), dy = ly - 0.5f - jy;
                float kind = Hash(kk, row, 146);
                float d = kind < 0.3f
                    ? Mathf.Min(Ellipse(dx, dy, -rx * 0.42f, 0f, rx * 0.62f, ry * 0.9f), Ellipse(dx, dy, rx * 0.42f, 0f, rx * 0.62f, ry * 0.9f))
                    : Ellipse(dx, dy, 0f, 0f, rx, ry);
                if (d < best)
                {
                    best = d;
                    id = Hash(kk, row, 147);
                    marrow = kind > 0.85f;
                }
            }
            float inside = Mathf.Clamp01((1f - best) / 0.12f);
            float dome = Dome(best);
            float grime = Fbm(u, v, 12f, 12f, 3, 148);
            var bone = new Color(0.66f, 0.6f, 0.47f) * (0.72f + id * 0.3f) * (0.55f + dome * 0.5f) * (1f - grime * 0.35f);
            if (marrow)
            {
                float hole = Mathf.Clamp01((0.42f - best) / 0.08f);
                bone = Color.Lerp(bone, new Color(0.16f, 0.12f, 0.09f), hole);
                dome -= hole * 0.6f;
            }
            var c = Color.Lerp(new Color(0.045f, 0.04f, 0.035f), bone, inside);
            c.a = inside * (0.3f + dome * 0.65f);
            return c;
        }

        private static Color SkullRow(float u, float t)
        {
            const int count = 12;
            const float spacing = 2f / count;
            float x = u * count;
            int k = Mathf.FloorToInt(x);
            int kk = Mod(k, count);
            float tilt = (Hash(kk, 3, 151) - 0.5f) * 0.24f;
            float scale = 0.92f + Hash(kk, 3, 152) * 0.16f;
            float ox = (x - k - 0.5f) * spacing, oy = (t - 0.52f) * 0.32f;
            float px = (ox * Mathf.Cos(tilt) - oy * Mathf.Sin(tilt)) / scale, py = (ox * Mathf.Sin(tilt) + oy * Mathf.Cos(tilt)) / scale;
            float cranium = Ellipse(px, py, 0f, 0.022f, 0.066f, 0.064f);
            float cheek = Ellipse(px, py, 0f, -0.03f, 0.063f, 0.03f);
            float face = Ellipse(px, py, 0f, -0.048f, 0.045f, 0.04f);
            float jaw = Ellipse(px, py, 0f, -0.085f, 0.036f, 0.022f);
            float shape = Mathf.Min(Mathf.Min(cranium, cheek), Mathf.Min(face, jaw));
            float inside = Mathf.Clamp01((1f - shape) / 0.1f);
            float dome = Mathf.Max(Dome(cranium), Mathf.Max(Dome(cheek) * 0.7f, Mathf.Max(Dome(face) * 0.75f, Dome(jaw) * 0.6f)));
            float eye = Mathf.Min(Ellipse(px, py, -0.026f, -0.016f, 0.019f, 0.016f), Ellipse(px, py, 0.026f, -0.016f, 0.019f, 0.016f));
            float socket = Mathf.Clamp01((1f - eye) / 0.25f);
            float nose = Mathf.Clamp01((1f - Ellipse(px, py, 0f, -0.047f, 0.0085f, 0.015f)) / 0.3f);
            bool teethBand = py > -0.074f && py < -0.06f && Mathf.Abs(px) < 0.03f;
            float gapTooth = teethBand && Mathf.Repeat((px + 0.03f) / 0.0075f, 1f) < 0.22f ? 1f : 0f;
            float tone = 0.82f + Hash(kk, 3, 153) * 0.24f;
            float grime = Fbm(u, t * 0.16f + 0.62f, 10f, 10f, 3, 154);
            var bone = new Color(0.7f, 0.64f, 0.5f) * tone * (0.55f + dome * 0.45f) * (1f - grime * 0.3f);
            if (teethBand) bone *= 1.08f;
            var hollow = new Color(0.06f, 0.05f, 0.04f);
            bone = Color.Lerp(bone, hollow, Mathf.Max(socket, Mathf.Max(nose, gapTooth)));
            var c = Color.Lerp(new Color(0.03f, 0.027f, 0.024f), bone, inside);
            c.a = inside * (0.35f + dome * 0.6f) - socket * 0.55f - nose * 0.35f - gapTooth * 0.2f;
            return c;
        }

        private static float Shards(float u, float v, int n, int seed, float chance, float width)
        {
            float x = u * n, y = v * n;
            int cx = Mathf.FloorToInt(x), cy = Mathf.FloorToInt(y);
            float best = 0f;
            for (int oy = -1; oy <= 1; oy++)
            for (int ox = -1; ox <= 1; ox++)
            {
                int gx = cx + ox, gy = cy + oy;
                int wx = Mod(gx, n), wy = Mod(gy, n);
                if (Hash(wx, wy, seed) > chance) continue;
                float px = gx + 0.2f + Hash(wx, wy, seed + 1) * 0.6f, py = gy + 0.2f + Hash(wx, wy, seed + 2) * 0.6f;
                float ang = Hash(wx, wy, seed + 3) * Mathf.PI;
                float len = 0.35f + Hash(wx, wy, seed + 4) * 0.5f;
                float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
                float dx = x - px, dy = y - py;
                float along = Mathf.Max(0f, Mathf.Abs(dx * ca + dy * sa) - len * 0.5f), across = -dx * sa + dy * ca;
                best = Mathf.Max(best, Mathf.Clamp01(1f - Mathf.Sqrt(along * along + across * across) / width));
            }
            return best;
        }

        private static Color EarthenFloor(float u, float v)
        {
            float soil = Fbm(u, v, 6f, 6f, 5, 161);
            var earth = Color.Lerp(new Color(0.19f, 0.15f, 0.11f), new Color(0.31f, 0.26f, 0.19f), soil);
            Voronoi(u * 6f, v * 6f, 6, out float d1, out float d2, out float id);
            float edge = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.04f, 0.16f, d2 - d1));
            float stone = id > 0.45f ? edge * Mathf.Clamp01((0.55f - d1) * 5f) : 0f;
            float grain = Fbm(u, v, 30f, 30f, 3, 162);
            var flag = new Color(0.36f, 0.33f, 0.29f) * (0.8f + id * 0.35f) * (0.85f + grain * 0.25f);
            float shard = Shards(u, v, 14, 164, 0.22f, 0.12f) * (1f - stone);
            Voronoi(u * 22f, v * 22f, 22, out float bd, out float _, out float bid);
            float pebble = bid > 0.6f && bid < 0.72f ? Mathf.Clamp01(1f - bd * 5f) * (1f - stone) : 0f;
            var c = Color.Lerp(earth, flag, stone);
            c = Color.Lerp(c, new Color(0.62f, 0.56f, 0.44f), shard);
            c = Color.Lerp(c, new Color(0.25f, 0.23f, 0.2f), pebble * 0.7f);
            c *= 1f - EarthWet(u, v) * 0.25f;
            c.a = 0.3f + soil * 0.2f + stone * 0.45f + shard * 0.25f + pebble * 0.25f;
            return c;
        }

        private static float EarthWet(float u, float v) => Mathf.Clamp01((Fbm(u, v, 3f, 3f, 3, 163) - 0.6f) * 3f);

        private static float EarthenGloss(float u, float v) => 0.08f + EarthWet(u, v) * 0.45f;

        private static float RoyalJoint(float u, float v, out float bevel, out float id)
        {
            const int rows = 4, cols = 2;
            float rowF = v * rows;
            int row = Mathf.FloorToInt(rowF);
            float colF = u * cols + (Mod(row, rows) % 2) * 0.5f;
            int col = Mathf.FloorToInt(colF);
            float bx = colF - col, by = rowF - row;
            float edge = Mathf.Min(Mathf.Min(bx, 1f - bx) * 2f, Mathf.Min(by, 1f - by));
            bevel = Mathf.Clamp01(edge / 0.06f);
            id = Hash(Mod(col, cols), Mod(row, rows), 171);
            return 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.012f, 0.03f, edge));
        }

        private static Color RoyalMarble(float u, float v)
        {
            float joint = RoyalJoint(u, v, out float bevel, out float id);
            float warp = Fbm(u, v, 3f, 3f, 4, 172) * 6f;
            float vein = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(Mathf.Sin((u * 3f + v * 5f) * Mathf.PI + warp + id * 6f)) * 14f), 2f);
            float vein2 = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(Mathf.Sin((u * 7f - v * 4f) * Mathf.PI + warp * 1.7f)) * 26f), 2f) * 0.6f;
            float cloud = Fbm(u, v, 5f, 5f, 4, 173);
            var marble = new Color(0.085f, 0.085f, 0.12f) * (0.8f + cloud * 0.5f + id * 0.25f);
            marble = Color.Lerp(marble, new Color(0.5f, 0.48f, 0.58f), Mathf.Clamp01(vein + vein2));
            float chip = Mathf.Clamp01(Fbm(u, v, 10f, 10f, 3, 175) - 0.7f) * 3f * (1f - bevel * 0.7f);
            marble = Color.Lerp(marble, new Color(0.3f, 0.29f, 0.34f), chip * 0.6f);
            var gilt = new Color(0.72f, 0.52f, 0.2f) * (0.75f + Fbm(u, v, 20f, 20f, 2, 174) * 0.45f);
            var c = Color.Lerp(marble * (0.75f + bevel * 0.25f), gilt, joint);
            c.a = (1f - joint) * (0.5f + bevel * 0.4f) + joint * 0.78f - chip * 0.3f;
            return c;
        }

        private static float RoyalGloss(float u, float v)
        {
            float joint = RoyalJoint(u, v, out float bevel, out float _);
            float chip = Mathf.Clamp01(Fbm(u, v, 10f, 10f, 3, 175) - 0.7f) * 3f * (1f - bevel * 0.7f);
            return Mathf.Lerp(0.7f - chip * 0.5f, 0.55f, joint);
        }

        private static float CourtTile(float u, float v, out bool dark, out float id)
        {
            const int n = 3;
            float a = (u + v) * n, b = (u - v) * n;
            int ia = Mathf.FloorToInt(a), ib = Mathf.FloorToInt(b);
            float fa = a - ia, fb = b - ib;
            dark = ((ia + ib) & 1) == 0;
            id = Hash(Mod(ia + ib, 2 * n), Mod(ia - ib, 2 * n), 181);
            float edge = Mathf.Min(Mathf.Min(fa, 1f - fa), Mathf.Min(fb, 1f - fb));
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.01f, 0.04f, edge));
        }

        private static float CourtDust(float u, float v) => Mathf.Clamp01((Fbm(u, v, 3f, 3f, 4, 183) - 0.45f) * 2f);

        private static Color CourtFloor(float u, float v)
        {
            float inTile = CourtTile(u, v, out bool dark, out float id);
            float warp = Fbm(u, v, 4f, 4f, 3, 184) * 5f;
            float vein = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(Mathf.Sin((u * 2f + v * 3f) * Mathf.PI + warp + id * 5f)) * 12f), 2f);
            float cloud = Fbm(u, v, 6f, 6f, 3, 185);
            var tile = dark
                ? Color.Lerp(new Color(0.07f, 0.07f, 0.095f) * (0.8f + cloud * 0.5f), new Color(0.32f, 0.3f, 0.36f), vein * 0.8f)
                : Color.Lerp(new Color(0.6f, 0.58f, 0.6f) * (0.85f + cloud * 0.25f), new Color(0.38f, 0.36f, 0.42f), vein * 0.7f);
            bool broken = id < 0.07f;
            float crack = Mathf.Clamp01(1f - Mathf.Abs(Fbm(u, v, 4f, 4f, 4, 186) - 0.5f) * 60f) * (Fbm(u, v, 3f, 3f, 2, 182) > 0.55f ? 1f : 0f);
            float rubble = Fbm(u, v, 28f, 28f, 3, 187);
            if (broken) tile = new Color(0.12f, 0.11f, 0.11f) * (0.7f + rubble * 0.6f);
            tile *= 1f - crack * 0.6f;
            var grout = new Color(0.1f, 0.09f, 0.09f);
            var c = Color.Lerp(grout, tile, inTile);
            float dust = CourtDust(u, v);
            c = Color.Lerp(c, new Color(0.36f, 0.34f, 0.33f), dust * 0.4f);
            c.a = broken ? 0.2f + rubble * 0.3f : inTile * 0.7f - crack * 0.3f;
            return c;
        }

        private static float CourtGloss(float u, float v)
        {
            float inTile = CourtTile(u, v, out bool _, out float id);
            return id < 0.07f ? 0.05f : (0.15f + inTile * 0.6f) * (1f - CourtDust(u, v) * 0.7f);
        }

        private static float AshlarBlock(float u, float v, out float id, out float by, out float edge)
        {
            const int rows = 4, cols = 3;
            float rowF = v * rows;
            int row = Mathf.FloorToInt(rowF);
            int wr = Mod(row, rows);
            float colF = u * cols + Hash(wr, 1, 191);
            int col = Mathf.FloorToInt(colF);
            float bx = colF - col;
            by = rowF - row;
            edge = Mathf.Min(Mathf.Min(bx, 1f - bx) * 1.333f, Mathf.Min(by, 1f - by));
            id = Hash(Mod(col, cols), wr, 192);
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.015f, 0.05f, edge));
        }

        private static Color AshlarSoot(float u, float v)
        {
            float inBlock = AshlarBlock(u, v, out float id, out float by, out float edge);
            float tool = Fbm(u, v, 48f, 4f, 2, 193);
            float streak = Mathf.Clamp01((Fbm(u, v, 20f, 2f, 3, 194) - 0.45f) * 2.2f);
            float soot = Mathf.Clamp01(Fbm(u, v, 3f, 3f, 4, 195) * 1.3f - 0.25f);
            float topSoot = Mathf.Clamp01((by - 0.55f) * 2.2f);
            float tone = 0.34f + id * 0.1f + tool * 0.05f;
            var stone = new Color(tone, tone * 0.95f, tone * 0.92f);
            stone = Color.Lerp(stone, new Color(0.07f, 0.06f, 0.06f), Mathf.Clamp01(soot * 0.7f + streak * 0.45f + topSoot * 0.25f));
            float chip = Mathf.Clamp01(Fbm(u, v, 9f, 9f, 3, 196) - 0.62f) * 2.5f * (1f - Mathf.Clamp01(edge / 0.15f));
            stone = Color.Lerp(stone, new Color(0.45f, 0.42f, 0.38f), chip * 0.6f);
            var c = Color.Lerp(new Color(0.17f, 0.16f, 0.15f), stone, inBlock);
            c.a = inBlock * (0.65f + tool * 0.1f) - chip * 0.25f;
            return c;
        }

        private static float AshlarGloss(float u, float v) => 0.08f + Mathf.Clamp01((Fbm(u, v, 20f, 2f, 3, 194) - 0.45f) * 2.2f) * 0.25f;

        private static float TombSlab(float u, float v, out float lx, out float ly, out float id, out float edge)
        {
            const int cols = 3, rows = 2;
            float x = u * cols;
            int col = Mathf.FloorToInt(x);
            int wc = Mod(col, cols);
            float y = v * rows + (wc % 2) * 0.5f;
            int row = Mathf.FloorToInt(y);
            float fx = x - col, fy = y - row;
            lx = (fx - 0.5f) * 0.667f;
            ly = (fy - 0.5f) * 1f;
            edge = Mathf.Min(Mathf.Min(fx, 1f - fx) * 0.667f, Mathf.Min(fy, 1f - fy));
            id = Hash(wc, Mod(row, rows), 201);
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.006f, 0.02f, edge));
        }

        private static Color TombSlabs(float u, float v)
        {
            float inSlab = TombSlab(u, v, out float lx, out float ly, out float id, out float edge);
            bool dark = id < 0.45f;
            float grain = Fbm(u, v, 24f, 24f, 3, 202);
            var slab = dark ? new Color(0.14f, 0.13f, 0.14f) * (0.85f + grain * 0.3f) : new Color(0.36f, 0.34f, 0.31f) * (0.85f + grain * 0.3f);
            float wear = Mathf.Clamp01(1f - Mathf.Sqrt(Sq(lx / 0.3f) + Sq(ly / 0.45f)));
            slab *= 1f + wear * 0.12f;
            float groove = Mathf.Abs(edge - 0.045f) < 0.006f ? 1f : 0f;
            float brass = 0f, engrave = 0f;
            float kind = Hash(Mathf.RoundToInt(id * 977f), 5, 203);
            if (kind < 0.35f)
            {
                bool post = Mathf.Abs(lx) < 0.022f && ly > -0.28f && ly < 0.32f;
                bool bar = Mathf.Abs(ly - 0.16f) < 0.022f && Mathf.Abs(lx) < 0.14f;
                brass = post || bar ? 1f : 0f;
            }
            else if (kind < 0.6f)
            {
                float shield = Mathf.Max(Mathf.Abs(lx) / 0.13f, (ly < 0.05f ? Mathf.Sqrt(Sq(lx / 0.13f) + Sq((ly - 0.05f) / 0.2f)) : Mathf.Abs(ly - 0.12f) / 0.07f));
                brass = Mathf.Abs(shield - 1f) < 0.08f ? 1f : 0f;
                engrave = shield < 0.6f && Mathf.Abs(lx + ly * 0.6f) < 0.012f ? 1f : 0f;
            }
            else if (kind < 0.8f)
            {
                float skull = Ellipse(lx, ly, 0f, 0.14f, 0.07f, 0.075f);
                float bones = Mathf.Min(Mathf.Abs(lx - ly + 0.02f), Mathf.Abs(lx + ly - 0.02f));
                engrave = skull < 1f && skull > 0.82f || bones < 0.012f && Mathf.Abs(lx) < 0.14f && ly < 0.1f ? 1f : 0f;
            }
            if (ly < -0.18f && ly > -0.4f && Mathf.Abs(lx) < 0.2f)
            {
                float line = Mathf.Repeat((ly + 0.4f) / 0.05f, 1f);
                float glyph = Hash(Mathf.FloorToInt((lx + 0.2f) / 0.018f), Mathf.FloorToInt((ly + 0.4f) / 0.05f), Mathf.RoundToInt(id * 977f));
                if (line > 0.3f && line < 0.75f && glyph > 0.35f) engrave = Mathf.Max(engrave, 0.8f);
            }
            float crack = Mathf.Clamp01(1f - Mathf.Abs(Fbm(u, v, 5f, 5f, 4, 204) - 0.5f) * 55f) * (id > 0.8f ? 1f : 0f);
            slab = Color.Lerp(slab, new Color(0.05f, 0.045f, 0.045f), Mathf.Max(groove * 0.7f, Mathf.Max(engrave * 0.75f, crack * 0.6f)));
            slab = Color.Lerp(slab, new Color(0.6f, 0.45f, 0.2f) * (0.8f + grain * 0.4f), brass);
            var c = Color.Lerp(new Color(0.06f, 0.055f, 0.05f), slab, inSlab);
            c.a = inSlab * 0.75f - groove * 0.2f - engrave * 0.25f - crack * 0.3f + brass * 0.1f;
            return c;
        }

        private static float TombGloss(float u, float v)
        {
            float inSlab = TombSlab(u, v, out float lx, out float ly, out float _, out float _);
            float wear = Mathf.Clamp01(1f - Mathf.Sqrt(Sq(lx / 0.3f) + Sq(ly / 0.45f)));
            return inSlab * (0.25f + wear * 0.35f);
        }

        private static Color VoidRock(float u, float v)
        {
            float wu = u + (Fbm(u, v, 3f, 3f, 3, 211) - 0.5f) * 0.12f, wv = v + (Fbm(u, v, 3f, 3f, 3, 212) - 0.5f) * 0.12f;
            Voronoi(wu * 5f, wv * 5f, 5, out float d1, out float d2, out float id);
            float seam = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.01f, 0.05f, d2 - d1));
            float hair = Mathf.Clamp01(1f - Mathf.Abs(Fbm(u, v, 6f, 6f, 4, 213) - 0.5f) * 70f) * (id > 0.4f ? 1f : 0f);
            float grain = Fbm(u, v, 28f, 28f, 3, 214);
            Voronoi(u * 40f, v * 40f, 40, out float sd, out float _, out float sid);
            float glint = sid > 0.9f ? Mathf.Clamp01(1f - sd * 6f) : 0f;
            float tone = 0.07f + id * 0.05f + grain * 0.04f;
            var rock = new Color(tone * 0.95f, tone * 0.9f, tone * 1.35f) * (0.7f + Mathf.Clamp01(d2 - d1) * 0.8f);
            rock += new Color(0.25f, 0.2f, 0.35f) * glint;
            var c = Color.Lerp(rock, new Color(0.62f, 0.48f, 0.9f), Mathf.Clamp01(seam * 0.9f + hair * 0.6f));
            c.a = (1f - seam) * (0.5f + Mathf.Clamp01(d2 - d1) * 0.6f + grain * 0.15f) - hair * 0.2f;
            return c;
        }

        private static float VoidGloss(float u, float v)
        {
            Voronoi(u * 40f, v * 40f, 40, out float sd, out float _, out float sid);
            return 0.2f + (sid > 0.9f ? Mathf.Clamp01(1f - sd * 6f) * 0.6f : 0f) + Fbm(u, v, 8f, 8f, 2, 215) * 0.15f;
        }

        private static Color RiftFloor(float u, float v)
        {
            Voronoi(u * 4f, v * 4f, 4, out float d1, out float d2, out float id);
            float gap = d2 - d1;
            float slab = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.03f, 0.09f, gap));
            float rim = Mathf.Clamp01(1f - Mathf.Abs(gap - 0.035f) * 40f);
            float crack = Mathf.Clamp01(1f - Mathf.Abs(Fbm(u, v, 5f, 5f, 4, 221) - 0.5f) * 55f) * (id > 0.5f ? 1f : 0f);
            float grain = Fbm(u, v, 26f, 26f, 3, 222);
            var stone = new Color(0.1f, 0.095f, 0.125f) * (0.75f + id * 0.5f) * (0.85f + grain * 0.3f);
            var c = Color.Lerp(new Color(0.02f, 0.015f, 0.03f), stone, slab);
            c = Color.Lerp(c, new Color(0.58f, 0.42f, 0.88f), Mathf.Clamp01(rim * 0.8f + crack * 0.7f));
            c.a = slab * (0.6f + grain * 0.2f) - crack * 0.25f;
            return c;
        }

        private static float RiftGloss(float u, float v)
        {
            Voronoi(u * 4f, v * 4f, 4, out float d1, out float d2, out float _);
            return Mathf.Lerp(0.05f, 0.45f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.03f, 0.09f, d2 - d1))) - Fbm(u, v, 10f, 10f, 2, 223) * 0.15f;
        }
    }
}
