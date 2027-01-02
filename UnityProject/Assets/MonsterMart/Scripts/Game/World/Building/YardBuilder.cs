using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>
    /// Двор и пейзаж вокруг магазина. Собирается под размер здания и мир одной сеткой, поэтому рисуется
    /// за два-три вызова, сколько бы домов, деревьев или кристаллов ни стояло вокруг.
    /// </summary>
    public static class YardBuilder
    {
        private const float Low = -0.14f, High = -0.026f;

        private static bool InPit(ShopPlan plan, float x0, float z0, float x1, float z1)
        {
            return plan.Front < -0.1f && x1 > -0.1f && x0 < plan.Width + 0.1f && z1 > plan.Front - 0.1f && z0 < -0.5f;
        }

        public static GameObject BuildYard(ShopPlan plan, int world, Transform parent)
        {
            YardStyle style = WorldLook.YardOf(world);
            var root = new GameObject("Yard");
            root.transform.SetParent(parent, false);
            var kit = new MeshKit();
            Surface floor = Surface.Floor(0f, 0f, 0f);
            var random = new System.Random(17 + world);

            // Земля до самого тумана, с вырезом под подвал.
            float x0 = -34f, x1 = plan.Right + 34f, z0 = plan.Front - 32f, z1 = plan.Back + 34f;
            kit.Paint(style.Ground, 0.15f);
            if (plan.Front < -0.1f)
            {
                float w = plan.Width, f = plan.Front;
                kit.Grid(floor, x0, z0, x1 - x0, f - z0, Low, 7f);
                kit.Grid(floor, x0, 0f, x1 - x0, z1, Low, 7f);
                kit.Grid(floor, x0, f, -x0, -f, Low, 7f);
                kit.Grid(floor, w, f, x1 - w, -f, Low, 7f);
            }
            else kit.Grid(floor, x0, z0, x1 - x0, z1 - z0, Low, 7f);

            Forecourt(kit, floor, plan, style, random);
            Lawn(kit, plan, style);
            kit.Spawn("Ground", root.transform, MeshKind.Lit);
            return root;
        }

        private static void Forecourt(MeshKit kit, Surface floor, ShopPlan plan, YardStyle style, System.Random random)
        {
            float far = plan.Front - 10.4f, right = plan.Right + 1.6f;
            if (style.Pattern == "stones")
            {
                // Утоптанная дорожка из отдельных камней: вдоль входа плотнее, дальше реже.
                for (float z = -0.75f; z > far; z -= 0.92f)
                    for (float x = 0.2f; x < right; x += 0.98f)
                    {
                        if (InPit(plan, x - 0.5f, z - 0.5f, x + 0.5f, z + 0.5f)) continue;
                        float fade = Mathf.InverseLerp(-1f, far, z);
                        if (random.NextDouble() < fade * 0.75f) continue;
                        float r = 0.30f + (float)random.NextDouble() * 0.16f, px = x + (float)(random.NextDouble() - 0.5) * 0.3f, pz = z + (float)(random.NextDouble() - 0.5) * 0.26f;
                        kit.Paint(Color.Lerp(style.A, style.B, (float)random.NextDouble()), style.Gloss);
                        kit.Shape(floor, px, pz, MeshKit.Circle(7, r, 0.8f + (float)random.NextDouble() * 0.3f), -0.10f);
                    }
                return;
            }
            float size = style.Pattern == "plates" ? 1.98f : 0.98f, step = size + 0.02f + (style.Glow > 0f ? 0.03f : 0f);
            if (style.Glow > 0f || style.Grout != style.Ground)
            {
                kit.Paint(style.Grout, 0.2f, style.Glow);
                float w = right - 0.02f;
                if (plan.Front < -0.1f)
                {
                    kit.Grid(floor, 0.02f, far, w, plan.Front - far, -0.050f, 4f);
                    if (right > plan.Width) kit.Grid(floor, plan.Width + 0.1f, plan.Front, right - plan.Width - 0.1f, -plan.Front - 0.1f, -0.050f, 4f);
                }
                else kit.Grid(floor, 0.02f, far, w, -far - 0.1f, -0.050f, 4f);
            }
            int row = 0;
            for (float z = -0.12f - size; z > far; z -= step, row++)
            {
                int column = 0;
                for (float x = 0.03f; x < right; x += step, column++)
                {
                    float tone = 0.96f + (float)random.NextDouble() * 0.08f, bevel = style.Pattern == "plates" ? 0.035f : 0.016f;
                    Color c = (row + column) % 2 == 0 ? style.A : style.B;
                    kit.Paint(new Color(c.r * tone, c.g * tone, c.b * tone), style.Gloss);
                    if (!InPit(plan, x, z, x + size, z + size)) { Plate(kit, floor, x, z, x + size, z + size, bevel); continue; }
                    // Плитку у подвала обрезаем по его краю, иначе вдоль него остаётся голая полоса.
                    float front = plan.Front - 0.12f, side = plan.Width + 0.12f;
                    Plate(kit, floor, x, z, x + size, Mathf.Min(z + size, front), bevel);
                    Plate(kit, floor, Mathf.Max(x, side), Mathf.Max(z, front + 0.02f), x + size, z + size, bevel);
                }
            }
        }

        private static void Plate(MeshKit kit, Surface floor, float x0, float z0, float x1, float z1, float bevel)
        {
            if (x1 - x0 > 0.1f && z1 - z0 > 0.1f) kit.Tile(floor, (x0 + x1) * 0.5f, (z0 + z1) * 0.5f, x1 - x0, z1 - z0, -0.05f, High, bevel);
        }

        private static void Lawn(MeshKit kit, ShopPlan plan, YardStyle style)
        {
            // До самого горизонта: иначе за деревьями и домами виден край другой земли.
            const float far = 26f;
            kit.Paint(style.Lawn, 0.1f);
            kit.Box(new Vector3((plan.Right + far) * 0.5f, -0.09f, plan.Back + 0.3f + far * 0.5f), new Vector3(plan.Right + far, 0.10f, far), 0.03f, 2.4f);
            kit.Box(new Vector3(plan.Right + 0.35f + far * 0.5f, -0.09f, plan.Back * 0.5f - 0.35f), new Vector3(far, 0.10f, plan.Back + 1.3f), 0.03f, 2.4f);
            // Уголок между верхним залом и правым крылом: без него там виден голый тёмный квадрат.
            float w = plan.Right - plan.Width, d = plan.Back - plan.Depth;
            if (w > 0.1f && d > 0.1f) kit.Box(new Vector3(plan.Width + w * 0.5f + 0.2f, -0.09f, plan.Depth + d * 0.5f + 0.2f), new Vector3(w + 0.4f, 0.10f, d + 0.4f), 0.03f, 2.4f);
        }

        /// <summary>Дома, деревья, скалы за стенами магазина и через дорогу.</summary>
        public static GameObject BuildScenery(ShopPlan plan, string world, int seed, Transform parent)
        {
            var big = new List<ModelAsset>();
            foreach (string name in WorldLook.BigOf(world)) if (ModelLibrary.Exists(name)) big.Add(ModelLibrary.Get(name));
            var small = new List<ModelAsset>();
            foreach (string name in WorldLook.SmallOf(world)) if (ModelLibrary.Exists(name)) small.Add(ModelLibrary.Get(name));
            var root = new GameObject("Scenery");
            root.transform.SetParent(parent, false);
            if (big.Count == 0) return root;

            var spots = new List<Vector4>();
            var random = new System.Random(seed);
            // Ближний ряд за стенами, дальний ряд выше него и ряд через дорогу.
            Row(spots, random, new Vector2(1.4f, plan.Back + 4.4f), new Vector2(plan.Right + 4.8f, plan.Back + 4.4f), 3.35f, 0.62f);
            Row(spots, random, new Vector2(plan.Right + 4.6f, plan.Back + 0.4f), new Vector2(plan.Right + 4.6f, -1.2f), 3.35f, 0.62f);
            Row(spots, random, new Vector2(2.8f, plan.Back + 8.8f), new Vector2(plan.Right + 9.4f, plan.Back + 8.8f), 3.9f, 0.92f);
            Row(spots, random, new Vector2(plan.Right + 8.9f, plan.Back + 4.6f), new Vector2(plan.Right + 8.9f, 0f), 3.9f, 0.92f);
            Row(spots, random, new Vector2(-14f, 3.2f), new Vector2(-14f, plan.Back + 9f), 4.4f, 0.60f);

            var lit = new MeshKit();
            var glow = new MeshKit();
            int last = -1;
            for (int i = 0; i < spots.Count; i++)
            {
                Vector4 s = spots[i];
                int pick = random.Next(big.Count);
                if (pick == last) pick = (pick + 1) % big.Count;
                last = pick;
                var at = new Vector3(s.x, -0.05f, s.y);
                float scale = s.z * (0.9f + (float)random.NextDouble() * 0.22f), tone = 0.92f + (float)random.NextDouble() * 0.16f;
                var size = new Vector3(scale, scale, scale);
                var tint = new Color(tone, tone, tone, 1f);
                float yaw = s.w;
                lit.Append(big[pick], MeshKind.Lit, at, yaw, size, tint);
                glow.Append(big[pick], MeshKind.Glow, at, yaw, size, Color.white);
            }
            if (small.Count > 0)
            {
                for (float x = 0.8f; x < plan.Right + 2f; x += 1.7f + (float)random.NextDouble() * 1.9f) Small(lit, glow, small, random, x, plan.Back + 1.35f + (float)random.NextDouble() * 0.6f);
                for (float z = 0.4f; z < plan.Back; z += 1.9f + (float)random.NextDouble() * 2f) Small(lit, glow, small, random, plan.Right + 1.45f + (float)random.NextDouble() * 0.6f, z);
            }
            if (lit.Count > 0) lit.Spawn("Lit", root.transform, MeshKind.Lit);
            if (glow.Count > 0) glow.Spawn("Glow", root.transform, MeshKind.Glow);
            return root;
        }

        private static void Row(List<Vector4> spots, System.Random random, Vector2 from, Vector2 to, float step, float scale)
        {
            float length = (to - from).magnitude;
            int n = Mathf.Max(1, Mathf.RoundToInt(length / step));
            for (int i = 0; i <= n; i++)
            {
                Vector2 p = Vector2.Lerp(from, to, i / (float)n);
                spots.Add(new Vector4(p.x + (float)(random.NextDouble() - 0.5) * 0.4f, p.y + (float)(random.NextDouble() - 0.5) * 0.4f, scale, 0f));
            }
        }

        private static void Small(MeshKit lit, MeshKit glow, List<ModelAsset> small, System.Random random, float x, float z)
        {
            ModelAsset model = small[random.Next(small.Count)];
            float scale = 0.75f + (float)random.NextDouble() * 0.5f, yaw = (float)random.NextDouble() * 360f;
            var at = new Vector3(x, -0.05f, z);
            lit.Append(model, MeshKind.Lit, at, yaw, Vector3.one * scale, Color.white);
            glow.Append(model, MeshKind.Glow, at, yaw, Vector3.one * scale, Color.white);
        }
    }
}
