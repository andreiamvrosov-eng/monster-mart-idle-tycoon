using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Гирлянды фестиваля: провода с лампочками и флажками вдоль стен и над залом.</summary>
    public static class GarlandBuilder
    {
        public static GameObject Build(ShopPlan plan, Transform parent)
        {
            var root = new GameObject("Garland");
            root.transform.SetParent(parent, false);
            var lit = new MeshKit();
            var glow = new MeshKit();
            float w = plan.Width, d = plan.Depth, y = 2.86f;
            int n = Mathf.Max(2, Mathf.RoundToInt(w / 2.4f));
            for (int i = 0; i < n; i++) String(lit, glow, new Vector3(w * i / n, y, d - 0.12f), new Vector3(w * (i + 1) / n, y, d - 0.12f), i);
            n = Mathf.Max(2, Mathf.RoundToInt(d / 2.4f));
            for (int i = 0; i < n; i++) String(lit, glow, new Vector3(w - 0.12f, y, d * i / n), new Vector3(w - 0.12f, y, d * (i + 1) / n), i + 3);
            // Две длинные гирлянды через весь зал.
            String(lit, glow, new Vector3(0.1f, y + 0.5f, d * 0.72f), new Vector3(w * 0.55f, y, d - 0.12f), 1);
            String(lit, glow, new Vector3(w * 0.62f, y, d - 0.12f), new Vector3(w - 0.12f, y, d * 0.55f), 2);
            lit.Spawn("Lit", root.transform, MeshKind.Lit);
            glow.Spawn("Glow", root.transform, MeshKind.Glow);
            return root;
        }

        private static void String(MeshKit lit, MeshKit glow, Vector3 a, Vector3 b, int seed)
        {
            const int Steps = 10;
            float sag = (b - a).magnitude * 0.13f;
            var points = new Vector3[Steps + 1];
            for (int i = 0; i <= Steps; i++)
            {
                float k = i / (float)Steps;
                points[i] = Vector3.Lerp(a, b, k) + Vector3.down * (sag * 4f * k * (1f - k));
            }
            lit.Paint(new Color(0.16f, 0.10f, 0.28f), 0.4f);
            lit.Tube(points, 0.014f, 5);
            for (int i = 1; i < Steps; i++)
            {
                Color c = RoomBuilder.Hue(((i + seed) * 0.19f) % 1f);
                Vector3 p = points[i] + Vector3.down * 0.075f;
                lit.Paint(c, 0.8f, 0.5f);
                lit.Ball(p, 0.052f, 7);
                glow.Paint(c);
                glow.Halo = 0.55f;
                glow.Ball(p, 0.17f, 8);
            }
        }
    }
}
