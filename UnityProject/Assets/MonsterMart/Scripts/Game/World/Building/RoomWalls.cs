using System.Collections.Generic;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Стены: рисунок отделки, колонны, окна, картины, часы и флажки.</summary>
    public sealed partial class RoomBuilder
    {
        /// <summary>Стена целиком: тело, карниз, плинтус, рисунок и украшения.</summary>
        private void FullWall(Surface s, float length, float height, bool main)
        {
            Vector3 inside = s.Normal * -1f;
            Vector3 size = Abs(s.Right) * (length + Thick) + Vector3.up * height + Abs(inside) * Thick;
            _kit.Paint(Dim(_style.WallA, 0.85f), 0.2f);
            _kit.Box(s.Origin + s.Right * (length * 0.5f) + Vector3.up * (height * 0.5f) + inside * (Thick * 0.5f + 0.012f), size, 0.01f, 1.2f);
            WallFace(s, length, height);
            _kit.Paint(_style.Cap, 0.35f, _style.CapGlow);
            Vector3 cap = Abs(s.Right) * (length + 0.34f) + Vector3.up * 0.07f + Abs(inside) * 0.30f;
            _kit.Box(s.Origin + s.Right * (length * 0.5f) + Vector3.up * (height + 0.025f) + inside * 0.08f, cap, 0.02f, 0.8f);
            if (_style.CapGlow > 0.3f)
            {
                _glow.Color = _style.Cap;
                _glow.Halo = 0.16f * _style.CapGlow;
                _glow.Tube(s.At(0f, height + 0.05f, 0f), s.At(length, height + 0.05f, 0f), 0.16f, 8);
            }
            Decorate(s, length, height, main);
        }

        private static Vector3 Abs(Vector3 v) { return new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z)); }

        /// <summary>Отделка поверхности. Низкие стены (меньше двух метров) получают только нижнюю часть рисунка.</summary>
        private void WallFace(Surface s, float length, float height, bool full = true)
        {
            if (length < 0.05f) return;
            bool tall = height > 2f;
            switch (_style.Wall)
            {
                case "brick": Bricks(s, length, height, tall); break;
                case "stripes": Stripes(s, length, height, tall); break;
                case "arches": Arches(s, length, height, tall); break;
                case "stone": Stones(s, length, height); break;
                case "logs": Logs(s, length, height); break;
                case "tech": Tech(s, length, height); break;
                case "circuit": Circuit(s, length, height, tall); break;
                case "scales": Scales(s, length, height); break;
                case "facets": Facets(s, length, height); break;
                case "stars": Stars(s, length, height, tall); break;
                default: Panels(s, length, height, tall); break;
            }
            _kit.Paint(_style.Trim, 0.4f);
            _kit.Tile(s, length * 0.5f, 0.07f, length, 0.14f, 0f, 0.05f, 0.014f);
        }

        private void Rail(Surface s, float length, float y, float h = 0.08f, float depth = 0.05f)
        {
            _kit.Paint(_style.Trim, 0.5f);
            _kit.Tile(s, length * 0.5f, y, length, h, 0f, depth, 0.014f);
        }

        private void Panels(Surface s, float length, float height, bool tall)
        {
            _kit.Paint(_style.WallA, _style.WallGloss);
            _kit.Grid(s, 0f, 0f, length, height, 0f, 0.5f);
            int n = Mathf.Max(1, Mathf.RoundToInt(length / 1.02f));
            float step = length / n, low = tall ? 1.12f : height - 0.36f, middle = tall ? 0.74f : 0.16f + low * 0.5f + 0.04f;
            for (int i = 0; i < n; i++)
            {
                float x = (i + 0.5f) * step;
                _kit.Paint(Jitter(tall ? _style.Low : _style.WallB, 0.02f), 0.55f);
                _kit.Tile(s, x, middle, step - 0.08f, low, 0f, 0.035f, 0.03f);
                _kit.Paint(Mix(tall ? _style.Low : _style.WallB, _style.Trim, 0.18f), 0.55f);
                _kit.Tile(s, x, middle, step - 0.30f, low - 0.22f, 0.035f, 0.050f, 0.02f);
                if (!tall) continue;
                float top = height - 1.52f - 0.12f;
                _kit.Paint(Jitter((i & 1) == 0 ? _style.WallB : Mix(_style.WallB, _style.WallA, 0.25f), 0.015f), 0.5f);
                _kit.Tile(s, x, 1.46f + top * 0.5f, step - 0.08f, top, 0f, 0.028f, 0.03f);
            }
            if (!tall) return;
            if (_style.Neon > 0.8f) Neon(s.At(0f, 1.38f, 0.02f), s.At(length, 1.38f, 0.02f), _style.Neon, 0.018f, 0.14f);
            else Rail(s, length, 1.38f);
            if (_style.Neon > 0.8f) Neon(s.At(0f, 0.16f, 0.055f), s.At(length, 0.16f, 0.055f), _style.Neon, 0.016f, 0.12f, true);
        }

        private void Stripes(Surface s, float length, float height, bool tall)
        {
            float rail = tall ? 1.03f : height;
            _kit.Paint(Dim(_style.Low, 0.8f), 0.3f);
            _kit.Grid(s, 0f, 0f, length, rail, 0f, 0.5f);
            int boards = Mathf.Max(1, Mathf.RoundToInt(length / 0.345f));
            for (int i = 0; i < boards; i++)
            {
                _kit.Paint(Jitter(_style.Low, 0.03f), 0.4f);
                _kit.Tile(s, (i + 0.5f) * length / boards, rail * 0.5f + 0.04f, length / boards - 0.012f, rail - 0.10f, 0f, 0.026f, 0.014f);
            }
            if (!tall) return;
            int stripes = Mathf.Max(2, Mathf.RoundToInt(length / 0.27f));
            for (int i = 0; i < stripes; i++)
            {
                _kit.Paint((i & 1) == 0 ? _style.WallA : _style.WallB, 0.22f);
                _kit.Grid(s, i * length / stripes, rail, length / stripes, height - rail, 0.003f, 0.5f);
            }
            Rail(s, length, rail);
            if (_style.Neon > 0f) Neon(s.At(0f, rail + 0.07f, 0.045f), s.At(length, rail + 0.07f, 0.045f), _style.Neon);
        }

        private void Arches(Surface s, float length, float height, bool tall)
        {
            _kit.Paint(_style.WallA, _style.WallGloss);
            _kit.Grid(s, 0f, 0f, length, height, 0f, 0.5f);
            int n = Mathf.Max(1, Mathf.RoundToInt(length / 1.42f));
            float step = length / n, w = Mathf.Min(1.02f, step - 0.32f), r = w * 0.5f, straight = tall ? 1.72f : height - r - 0.30f;
            const int Round = 12;
            for (int i = 0; i < n; i++)
            {
                float x = (i + 0.5f) * step;
                var outline = new Vector2[Round + 3];
                outline[0] = new Vector2(-r, -straight * 0.5f);
                outline[1] = new Vector2(r, -straight * 0.5f);
                for (int k = 0; k <= Round; k++)
                {
                    float a = k * Mathf.PI / Round;
                    outline[k + 2] = new Vector2(Mathf.Cos(a) * r, straight * 0.5f + Mathf.Sin(a) * r);
                }
                float y = 0.20f + straight * 0.5f;
                _kit.Paint(_style.WallB, 0.45f);
                _kit.Shape(s, x, y, outline, 0.012f);
                var path = new Vector3[outline.Length];
                for (int k = 0; k < path.Length; k++) path[k] = s.At(x + outline[k].x, y + outline[k].y, 0.018f);
                Color line = AccentAt(path[Round / 2], (i & 1) == 1);
                _kit.Paint(line, 0.6f, _style.Neon);
                _kit.Tube(path, 0.020f, 6, true);
                if (_style.Neon <= 0f) continue;
                _glow.Color = line;
                _glow.Halo = 0.26f * Mathf.Min(1f, _style.Neon);
                _glow.Tube(path, 0.10f, 7, true);
            }
            if (tall) Neon(s.At(0f, height - 0.18f, 0.03f), s.At(length, height - 0.18f, 0.03f), Mathf.Max(0.5f, _style.Neon));
        }

        private void Bricks(Surface s, float length, float height, bool tall)
        {
            _kit.Paint(Dim(Mix(_style.Low, _style.WallA, 0.35f), 0.72f), 0.1f);
            _kit.Grid(s, 0f, 0f, length, height, 0f, 0.5f);
            const float W = 0.50f, H = 0.205f;
            int rows = Mathf.Max(1, Mathf.RoundToInt((height - 0.14f) / H));
            float h = (height - 0.14f) / rows;
            for (int j = 0; j < rows; j++)
            {
                float y = 0.14f + (j + 0.5f) * h, x = (j & 1) == 0 ? 0f : -W * 0.5f;
                bool low = !tall || y < 1.02f;
                while (x < length - 0.01f)
                {
                    float a = Mathf.Max(0f, x), b = Mathf.Min(length, x + W);
                    x += W;
                    if (b - a < 0.06f) continue;
                    Color c = low ? Mix(_style.Low, _style.WallB, Next(0f, 0.12f)) : Mix(_style.WallA, _style.WallB, Next());
                    _kit.Paint(Jitter(c, 0.05f), 0.25f);
                    _kit.Tile(s, (a + b) * 0.5f, y, b - a - 0.018f, h - 0.018f, 0f, 0.024f + Next(0f, 0.006f), 0.014f);
                }
            }
            if (!tall) return;
            Rail(s, length, 1.02f, 0.07f, 0.055f);
            if (_style.Neon > 0f) Neon(s.At(0f, 1.09f, 0.05f), s.At(length, 1.09f, 0.05f), _style.Neon);
        }

        private void Stones(Surface s, float length, float height)
        {
            _kit.Paint(Dim(_style.WallB, 0.55f), 0.1f);
            _kit.Grid(s, 0f, 0f, length, height, 0f, 0.5f);
            int rows = Mathf.Max(1, Mathf.RoundToInt((height - 0.12f) / 0.36f));
            float h = (height - 0.12f) / rows;
            for (int j = 0; j < rows; j++)
            {
                float x = -Next(0f, 0.4f);
                while (x < length - 0.01f)
                {
                    float w = Next(0.42f, 0.92f), a = Mathf.Max(0f, x), b = x + w;
                    if (length - b < 0.25f) b = length;
                    x = b;
                    if (b - a < 0.08f) continue;
                    _kit.Paint(Jitter(j < 2 && height > 2f ? _style.Low : Mix(_style.WallA, _style.WallB, Next()), 0.07f), 0.3f);
                    _kit.Tile(s, (a + b) * 0.5f, 0.12f + (j + 0.5f) * h, b - a - 0.025f, h - 0.025f, 0f, 0.045f + Next(0f, 0.025f), 0.035f);
                }
            }
            if (_style.Neon <= 0f || height < 2f) return;
            // Светящиеся жилы руды между камнями.
            for (float x = 0.8f; x < length - 0.5f; x += Next(1.6f, 2.6f))
            {
                Color c = AccentAt(s.At(x, 1f, 0f), Next() < 0.35f);
                float y = Next(1.7f, 2.6f);
                for (int k = 0; k < 3; k++)
                {
                    Vector3 p = s.At(x + Next(-0.16f, 0.16f), y + Next(-0.12f, 0.12f), 0.07f);
                    _kit.Paint(c, 0.9f, _style.Neon);
                    _kit.Ball(p, Next(0.035f, 0.075f), 6);
                }
                _glow.Color = c;
                _glow.Halo = 0.30f;
                _glow.Ball(s.At(x, y, 0.07f), 0.34f, 10);
            }
        }

        private void Logs(Surface s, float length, float height)
        {
            _kit.Paint(Dim(_style.WallB, 0.5f), 0.1f);
            _kit.Grid(s, 0f, 0f, length, height, 0f, 0.5f);
            int rows = Mathf.Max(1, Mathf.RoundToInt((height - 0.08f) / 0.34f));
            float h = (height - 0.08f) / rows, r = h * 0.52f;
            for (int j = 0; j < rows; j++)
            {
                float y = 0.08f + (j + 0.5f) * h, x = -Next(0f, 1.2f);
                while (x < length - 0.02f)
                {
                    float a = Mathf.Max(0f, x), b = x + Next(1.8f, 3.2f);
                    if (length - b < 0.5f) b = length;
                    x = b;
                    _kit.Paint(Jitter(Mix(_style.WallA, _style.WallB, Next()), 0.06f), 0.25f);
                    HalfLog(s, a + 0.01f, b - 0.01f, y, r);
                    if (Next() < 0.5f)
                    {
                        // Мох на брёвнах.
                        float at = Next(a, Mathf.Max(a, b - 0.6f));
                        _kit.Paint(Jitter(_style.Low, 0.12f), 0.1f);
                        _kit.Tile(s, at + 0.3f, y + r * 0.55f, Next(0.25f, 0.6f), r * 0.5f, r * 0.62f, r * 0.94f, r * 0.2f);
                    }
                }
            }
            if (height < 2f) return;
            for (float x = 0.7f; x < length - 0.4f; x += Next(1.5f, 2.4f)) Mushroom(s, x, Next(1.75f, 2.7f), r);
        }

        private void HalfLog(Surface s, float a, float b, float y, float r)
        {
            const int Sides = 6;
            int parts = Mathf.Max(1, Mathf.CeilToInt((b - a) / 0.9f)), start = _kit.Count;
            for (int i = 0; i <= parts; i++)
                for (int k = 0; k <= Sides; k++)
                {
                    float t = -Mathf.PI * 0.5f + Mathf.PI * k / Sides;
                    Vector3 n = s.Up * Mathf.Sin(t) + s.Normal * Mathf.Cos(t);
                    _kit.Add(s.At(Mathf.Lerp(a, b, i / (float)parts), y + Mathf.Sin(t) * r, Mathf.Cos(t) * r), n);
                }
            for (int i = 0; i < parts; i++)
                for (int k = 0; k < Sides; k++)
                {
                    int p = start + i * (Sides + 1) + k, q = p + Sides + 1;
                    _kit.Join(p, q, q + 1);
                    _kit.Join(p, q + 1, p + 1);
                }
        }

        /// <summary>Светящийся гриб на стене.</summary>
        private void Mushroom(Surface s, float x, float y, float depth)
        {
            Color c = AccentAt(s.At(x, y, 0f), Next() < 0.3f);
            for (int k = 0; k < 3; k++)
            {
                float size = 0.10f - k * 0.022f, ox = x + (k - 1) * 0.14f, oy = y + (k == 1 ? 0.06f : 0f);
                _kit.Paint(c, 0.6f, 0.9f);
                _kit.Lathe(s.At(ox, oy, depth + size * 0.4f), new[] { new Vector2(0f, -0.005f), new Vector2(size, 0f), new Vector2(size * 0.92f, size * 0.35f), new Vector2(size * 0.5f, size * 0.72f), new Vector2(0f, size * 0.85f) }, 9);
            }
            _glow.Color = c;
            _glow.Halo = 0.32f;
            _glow.Ball(s.At(x, y, depth + 0.05f), 0.30f, 10);
        }

        private void Tech(Surface s, float length, float height)
        {
            _kit.Paint(Dim(_style.WallB, 0.7f), 0.4f);
            _kit.Grid(s, 0f, 0f, length, height, 0f, 0.5f);
            int rows = Mathf.Max(1, Mathf.RoundToInt(height / 0.98f));
            float h = height / rows;
            for (int j = 0; j < rows; j++)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt(length / 1.5f));
                float w = length / n, shift = (j & 1) == 0 ? 0f : -w * 0.5f;
                for (int i = 0; i <= n; i++)
                {
                    float a = Mathf.Max(0f, i * w + shift), b = Mathf.Min(length, (i + 1) * w + shift);
                    if (b - a < 0.1f) continue;
                    float x = (a + b) * 0.5f, y = (j + 0.5f) * h;
                    _kit.Paint(Jitter((i + j) % 3 == 0 ? _style.WallB : _style.WallA, 0.012f), 0.8f);
                    _kit.Tile(s, x, y, b - a - 0.05f, h - 0.07f, 0f, 0.045f, 0.035f);
                    if (b - a > 0.8f && Next() < 0.45f)
                    {
                        _kit.Paint(_style.Low, 0.7f);
                        _kit.Tile(s, x, y, (b - a) * 0.5f, h * 0.34f, 0.045f, 0.058f, 0.012f);
                        for (int k = 0; k < 3; k++)
                        {
                            _kit.Paint(AccentAt(s.At(x, y, 0f), k == 1), 0.5f, 1.2f);
                            _kit.Tile(s, x - (b - a) * 0.15f + k * 0.10f, y, 0.055f, 0.05f, 0.058f, 0.066f, 0.006f);
                        }
                    }
                }
                if (j > 0) Neon(s.At(0f, j * h, 0.02f), s.At(length, j * h, 0.02f), _style.Neon, 0.014f, 0.10f, (j & 1) == 0);
            }
        }

        private void Circuit(Surface s, float length, float height, bool tall)
        {
            _kit.Paint(_style.WallA, 0.5f);
            _kit.Grid(s, 0f, 0f, length, height, 0f, 0.5f);
            int n = Mathf.Max(1, Mathf.RoundToInt(length / 1.6f)), rows = tall ? 2 : 1;
            float w = length / n, h = (height - 0.16f) / rows;
            for (int i = 0; i < n; i++)
                for (int j = 0; j < rows; j++)
                {
                    _kit.Paint(Jitter(Mix(_style.WallA, _style.WallB, (i + j) % 2 == 0 ? 1f : 0.55f), 0.03f), 0.7f);
                    _kit.Tile(s, (i + 0.5f) * w, 0.16f + (j + 0.5f) * h, w - 0.06f, h - 0.06f, 0f, 0.03f, 0.025f);
                }
            float power = Mathf.Max(0.8f, _style.Neon);
            for (float x = 0.45f; x < length - 0.3f; x += Next(0.75f, 1.15f))
            {
                float bend = Next(0.7f, height * 0.6f), top = Mathf.Min(height - 0.3f, bend + Next(0.5f, 1.2f)), side = Next() < 0.5f ? -1f : 1f, run = Next(0.16f, 0.36f);
                float end = Mathf.Clamp(x + side * run, 0.1f, length - 0.1f);
                run = Mathf.Abs(end - x);
                var path = new List<Vector3> { s.At(x, 0.18f, 0.034f), s.At(x, bend, 0.034f), s.At(end, bend + run, 0.034f), s.At(end, Mathf.Max(bend + run + 0.05f, top), 0.034f) };
                Color c = AccentAt(path[2], Next() < 0.4f);
                _kit.Paint(Mix(c, Color.white, 0.1f), 0.4f, power);
                _kit.Tube(path, 0.011f, 5);
                _kit.Ball(path[3], 0.032f, 7);
                _glow.Color = c;
                _glow.Halo = 0.22f;
                _glow.Tube(path, 0.075f, 6);
                _glow.Halo = 0.4f;
                _glow.Ball(path[3], 0.13f, 8);
            }
            if (tall) Neon(s.At(0f, 0.16f, 0.055f), s.At(length, 0.16f, 0.055f), power, 0.016f, 0.12f, true);
        }

        private void Scales(Surface s, float length, float height)
        {
            _kit.Paint(Dim(_style.Low, 0.8f), 0.3f);
            _kit.Grid(s, 0f, 0f, length, height, 0f, 0.5f);
            const float R = 0.27f;
            int rows = Mathf.CeilToInt((height - 0.1f) / 0.27f), n = Mathf.Max(1, Mathf.RoundToInt(length / 0.46f));
            float w = length / n;
            for (int j = 0; j < rows; j++)
            {
                // Нижние ряды под верхними: каждая чешуйка сверху утоплена, снизу выступает.
                float y = 0.16f + (j + 0.5f) * (height - 0.12f) / rows;
                for (int i = 0; i <= n; i++)
                {
                    float x = (i + ((j & 1) == 0 ? 0.5f : 0f)) * w;
                    if (x > length + 0.01f) continue;
                    Color c = Jitter(Mix(_style.WallA, _style.WallB, (i * 7 + j * 3) % 5 * 0.25f), 0.06f);
                    ScaleTile(s, x, y, R, length, height, c);
                }
            }
            if (_style.Neon > 0f && height > 2f)
            {
                Rail(s, length, 1.12f, 0.09f, 0.10f);
                Neon(s.At(0f, 1.19f, 0.10f), s.At(length, 1.19f, 0.10f), _style.Neon);
            }
        }

        private void ScaleTile(Surface s, float x, float y, float r, float length, float height, Color color)
        {
            const int Points = 12;
            Vector3 tilt = (s.Normal + s.Up * -0.18f).normalized;
            _kit.Paint(Dim(color, 1.12f), 0.65f);
            int center = _kit.Add(s.At(Mathf.Clamp(x, 0f, length), Mathf.Min(y, height), 0.034f), tilt);
            _kit.Paint(Dim(color, 0.86f), 0.65f);
            for (int i = 0; i < Points; i++)
            {
                float a = i * Mathf.PI * 2f / Points, px = Mathf.Clamp(x + Mathf.Cos(a) * r, 0f, length), py = Mathf.Clamp(y + Mathf.Sin(a) * r * 1.12f, 0.02f, height);
                _kit.Add(s.At(px, py, 0.034f - Mathf.Sin(a) * 0.028f), (tilt + s.Right * Mathf.Cos(a) * 0.35f + s.Up * Mathf.Sin(a) * 0.25f).normalized);
            }
            for (int i = 0; i < Points; i++) _kit.Join(center, center + 1 + i, center + 1 + (i + 1) % Points);
        }

        private void Facets(Surface s, float length, float height)
        {
            _kit.Paint(_style.WallA, 0.8f);
            _kit.Grid(s, 0f, 0f, length, height, 0f, 0.5f);
            int n = Mathf.Max(1, Mathf.RoundToInt(length / 0.72f)), rows = Mathf.Max(1, Mathf.RoundToInt((height - 0.14f) / 0.72f));
            float w = length / n, h = (height - 0.14f) / rows;
            for (int i = 0; i < n; i++)
                for (int j = 0; j < rows; j++)
                {
                    Vector2 a = new Vector2(i * w, 0.14f + j * h), b = a + new Vector2(w, 0f), c = a + new Vector2(w, h), d = a + new Vector2(0f, h);
                    Vector2 m = a + new Vector2(w * Next(0.35f, 0.65f), h * Next(0.35f, 0.65f));
                    float raise = Next(0.05f, 0.13f);
                    Vector2[] ring = { a, b, c, d };
                    for (int k = 0; k < 4; k++)
                    {
                        Vector3 p = s.At(ring[k].x, ring[k].y, 0.004f), q = s.At(ring[(k + 1) % 4].x, ring[(k + 1) % 4].y, 0.004f), t = s.At(m.x, m.y, raise);
                        Vector3 normal = Vector3.Cross(q - p, t - p).normalized;
                        if (Vector3.Dot(normal, s.Normal) < 0f) normal = -normal;
                        _kit.Paint(Jitter(Mix(_style.WallA, _style.WallB, Next()), 0.10f), 1f, Next() < 0.12f ? 0.35f : 0.04f);
                        int v = _kit.Add(p, normal);
                        _kit.Add(q, normal);
                        _kit.Add(t, normal);
                        _kit.Join(v, v + 1, v + 2);
                    }
                }
            if (_style.Neon > 0f && height > 2f) Neon(s.At(0f, height - 0.1f, 0.06f), s.At(length, height - 0.1f, 0.06f), _style.Neon);
        }

        private void Stars(Surface s, float length, float height, bool tall)
        {
            _kit.Paint(_style.WallA, 0.4f);
            _kit.Grid(s, 0f, 0f, length, height, 0f, 0.5f);
            int n = Mathf.Max(1, Mathf.RoundToInt(length / 1.02f));
            float low = tall ? 1f : height - 0.3f;
            for (int i = 0; i < n; i++)
            {
                _kit.Paint(Jitter(_style.WallB, 0.03f), 0.5f);
                _kit.Tile(s, (i + 0.5f) * length / n, 0.18f + low * 0.5f - 0.02f, length / n - 0.08f, low - 0.08f, 0f, 0.03f, 0.03f);
            }
            if (!tall) return;
            for (int i = 0; i < length * 5f; i++)
            {
                float size = Next(0.02f, 0.075f), x = Next(0.1f, length - 0.1f), y = Next(1.3f, height - 0.12f);
                _kit.Paint(Mix(_style.Accent2, Color.white, Next()), 0.4f, Next(0.6f, 1.4f));
                _kit.Shape(s, x, y, MeshKit.Star(size > 0.05f ? 5 : 4, size, 0.45f, Next(0f, 1f)), 0.006f);
            }
            for (float x = 1.4f; x < length - 0.6f; x += 3.4f)
            {
                _kit.Paint(new Color(1f, 0.93f, 0.66f), 0.4f, 0.9f);
                _kit.Shape(s, x, 2.45f, MeshKit.Circle(18, 0.17f), 0.008f);
                _kit.Paint(_style.WallA, 0.4f);
                _kit.Shape(s, x + 0.08f, 2.50f, MeshKit.Circle(18, 0.15f), 0.010f);
            }
            if (_style.Neon > 0f) Neon(s.At(0f, 1.18f, 0.03f), s.At(length, 1.18f, 0.03f), _style.Neon);
            else Rail(s, length, 1.18f);
        }

        // ---------- украшения ----------

        private void Decorate(Surface s, float length, float height, bool main)
        {
            if (_style.Columns)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt(length / 3.6f));
                for (int i = 0; i <= n; i++) Pilaster(s, Mathf.Clamp(length * i / n, 0.16f, length - 0.16f), height);
            }
            // На главной стене середина занята вывеской, поэтому украшения идут ниже карниза.
            float step = _style.Columns ? length / Mathf.Max(1, Mathf.RoundToInt(length / 3.6f)) * 0.5f : 1.75f;
            int slots = Mathf.Max(1, Mathf.FloorToInt(length / step)), kind = main ? 0 : 2;
            for (int i = 0; i < slots; i++)
            {
                float x = _style.Columns ? step * (i + 0.5f) : length * (i + 0.5f) / slots;
                switch (kind++ % 5)
                {
                    case 0:
                    case 3:
                        if (_style.Windows) Window(s, x, 2.12f, 0.92f, 0.78f);
                        break;
                    case 1:
                    case 4:
                        if (_style.Posters) Poster(s, x, 2.12f, i + (main ? 0 : 3));
                        break;
                    default:
                        if (main || length > 9f) Clock(s, x, 2.2f);
                        else if (_style.Posters) Poster(s, x, 2.12f, i + 5);
                        break;
                }
            }
            if (_style.Flags) Pennants(s, length, height);
        }

        private void Pilaster(Surface s, float x, float height)
        {
            _kit.Paint(Mix(_style.WallB, Color.white, 0.22f), 0.55f);
            _kit.Tile(s, x, height * 0.5f, 0.26f, height, 0f, 0.10f, 0.03f);
            _kit.Paint(_style.Trim, 0.75f);
            _kit.Tile(s, x, 0.14f, 0.36f, 0.28f, 0f, 0.14f, 0.03f);
            _kit.Tile(s, x, height - 0.12f, 0.36f, 0.20f, 0f, 0.15f, 0.03f);
            _kit.Tile(s, x, height - 0.28f, 0.30f, 0.06f, 0f, 0.12f, 0.015f);
            if (_style.Neon <= 0f) return;
            Neon(s.At(x, 0.36f, 0.10f), s.At(x, height - 0.4f, 0.10f), _style.Neon * 0.9f, 0.013f, 0.08f, true);
        }

        private void Window(Surface s, float x, float y, float w, float h)
        {
            Color frame = Mix(_style.Trim, Color.white, 0.18f);
            float glow = 0.62f;
            if (_style.RoundWindows)
            {
                float r = Mathf.Min(w, h) * 0.52f;
                _kit.Paint(_style.Glass, 0.95f, glow);
                _kit.Shape(s, x, y, MeshKit.Circle(22, r), 0.066f);
                _kit.Paint(Mix(_style.Glass, Color.white, 0.7f), 0.95f, glow + 0.25f);
                _kit.Shape(s, x - r * 0.35f, y + r * 0.38f, MeshKit.Circle(12, r * 0.18f, 0.7f), 0.070f);
                var ring = new Vector3[24];
                for (int i = 0; i < ring.Length; i++) ring[i] = s.At(x + Mathf.Cos(i * Mathf.PI / 12f) * (r + 0.02f), y + Mathf.Sin(i * Mathf.PI / 12f) * (r + 0.02f), 0.06f);
                _kit.Paint(frame, 0.85f);
                _kit.Tube(ring, 0.055f, 7, true);
                for (int i = 0; i < 6; i++) _kit.Ball(s.At(x + Mathf.Cos(i * Mathf.PI / 3f + 0.3f) * (r + 0.02f), y + Mathf.Sin(i * Mathf.PI / 3f + 0.3f) * (r + 0.02f), 0.112f), 0.018f, 6);
            }
            else
            {
                _kit.Paint(frame, 0.45f);
                _kit.Tile(s, x, y, w + 0.16f, h + 0.16f, 0f, 0.085f, 0.025f);
                _kit.Paint(_style.Glass, 0.95f, glow);
                _kit.Tile(s, x, y, w, h, 0.085f, 0.088f, 0.001f);
                _kit.Paint(Mix(_style.Glass, Color.white, 0.65f), 0.95f, glow + 0.2f);
                _kit.Shape(s, x, y, new[] { new Vector2(-w * 0.40f, h * 0.06f), new Vector2(-w * 0.40f, h * 0.24f), new Vector2(-w * 0.16f, h * 0.42f), new Vector2(-w * 0.02f, h * 0.42f) }, 0.090f);
                _kit.Paint(frame, 0.45f);
                _kit.Tile(s, x, y, 0.045f, h, 0.085f, 0.115f, 0.010f);
                _kit.Tile(s, x, y, w, 0.045f, 0.085f, 0.115f, 0.010f);
                _kit.Tile(s, x, y - h * 0.5f - 0.10f, w + 0.28f, 0.06f, 0f, 0.17f, 0.018f);
            }
            _glow.Color = _style.Glass;
            _glow.Pool(s, x, y, Mathf.Max(w, h) * 0.95f, 0.13f, 0.16f);
        }

        private static readonly Color[] Papers =
        {
            new Color32(0xFF, 0xF3, 0xD6, 255), new Color32(0x2B, 0x1B, 0x52, 255), new Color32(0xD9, 0xF7, 0xFF, 255), new Color32(0xFF, 0xDD, 0xEC, 255), new Color32(0x1E, 0x13, 0x38, 255), new Color32(0xE4, 0xFF, 0xD9, 255)
        };

        /// <summary>Картина с одной из эмблем: звезда, монстр, молния, сердце, корона, планета.</summary>
        private void Poster(Surface s, float x, float y, int number)
        {
            int kind = ((number % 6) + 6) % 6;
            Color paper = Papers[kind];
            bool dark = paper.r + paper.g + paper.b < 1.2f;
            _kit.Paint(dark ? _style.Trim : Mix(_style.Trim, _style.Accent, 0.3f), 0.7f);
            _kit.Tile(s, x, y, 0.70f, 0.86f, 0f, 0.045f, 0.018f);
            _kit.Paint(paper, 0.25f, dark ? 0f : 0.05f);
            _kit.Tile(s, x, y, 0.60f, 0.76f, 0.045f, 0.047f, 0.001f);
            const float D = 0.050f;
            switch (kind)
            {
                case 0:
                    _kit.Paint(new Color32(0xFF, 0xB0, 0x20, 255), 0.6f, 0.15f);
                    _kit.Shape(s, x, y + 0.04f, MeshKit.Star(5, 0.21f, 0.5f), D);
                    break;
                case 1:
                    _kit.Paint(new Color32(0x73, 0xFF, 0x57, 255), 0.5f, 0.25f);
                    _kit.Shape(s, x, y + 0.02f, MeshKit.Circle(18, 0.20f, 0.95f), D);
                    foreach (float side in new[] { -1f, 1f })
                    {
                        _kit.Paint(Color.white, 0.5f, 0.2f);
                        _kit.Shape(s, x + side * 0.07f, y + 0.06f, MeshKit.Circle(12, 0.055f), D + 0.002f);
                        _kit.Paint(new Color32(0x1B, 0x10, 0x30, 255), 0.5f);
                        _kit.Shape(s, x + side * 0.06f, y + 0.055f, MeshKit.Circle(10, 0.026f), D + 0.004f);
                    }
                    _kit.Paint(new Color32(0x1B, 0x10, 0x30, 255), 0.5f);
                    _kit.Shape(s, x, y - 0.075f, MeshKit.Circle(12, 0.075f, 0.42f), D + 0.002f);
                    break;
                case 2:
                    _kit.Paint(new Color32(0x38, 0xBD, 0xF8, 255), 0.5f, 0.1f);
                    _kit.Shape(s, x, y + 0.02f, MeshKit.Circle(18, 0.16f), D);
                    _kit.Paint(new Color32(0xA8, 0x55, 0xF7, 255), 0.5f, 0.1f);
                    _kit.Shape(s, x, y + 0.02f, MeshKit.Circle(18, 0.27f, 0.22f), D + 0.002f);
                    _kit.Paint(new Color32(0x7D, 0xD8, 0xFF, 255), 0.5f, 0.1f);
                    _kit.Shape(s, x, y + 0.075f, MeshKit.Circle(14, 0.125f, 0.62f), D + 0.004f);
                    break;
                case 3:
                    _kit.Paint(new Color32(0xFF, 0x42, 0x67, 255), 0.5f, 0.1f);
                    var heart = new Vector2[20];
                    for (int i = 0; i < heart.Length; i++)
                    {
                        float a = i * Mathf.PI * 2f / heart.Length, q = Mathf.Sin(a);
                        heart[i] = new Vector2(q * q * q * 0.20f, (13f * Mathf.Cos(a) - 5f * Mathf.Cos(2f * a) - 2f * Mathf.Cos(3f * a) - Mathf.Cos(4f * a)) / 16f * 0.19f);
                    }
                    _kit.Shape(s, x, y + 0.03f, heart, D);
                    break;
                case 4:
                    _kit.Paint(new Color32(0xFF, 0xD4, 0x47, 255), 0.5f, 0.6f);
                    _kit.Quad(s.At(x + 0.06f, y + 0.26f, D), s.At(x - 0.13f, y - 0.03f, D), s.At(x, y - 0.03f, D), s.At(x + 0.10f, y + 0.06f, D), s.Normal);
                    _kit.Quad(s.At(x + 0.13f, y + 0.06f, D), s.At(x - 0.02f, y + 0.06f, D), s.At(x - 0.08f, y - 0.05f, D), s.At(x - 0.06f, y - 0.25f, D), s.Normal);
                    break;
                default:
                    _kit.Paint(new Color32(0x8B, 0x5C, 0xF6, 255), 0.5f, 0.1f);
                    foreach (float side in new[] { -0.15f, 0f, 0.15f }) _kit.Quad(s.At(x + side - 0.075f, y - 0.04f, D), s.At(x + side + 0.075f, y - 0.04f, D), s.At(x + side, y + 0.18f, D), s.At(x + side, y + 0.18f, D), s.Normal);
                    _kit.Tile(s, x, y - 0.08f, 0.30f, 0.09f, D - 0.002f, D + 0.002f, 0.004f);
                    break;
            }
        }

        private void Clock(Surface s, float x, float y)
        {
            var rim = new Vector3[20];
            for (int i = 0; i < rim.Length; i++) rim[i] = s.At(x + Mathf.Cos(i * Mathf.PI / 10f) * 0.235f, y + Mathf.Sin(i * Mathf.PI / 10f) * 0.235f, 0.04f);
            _kit.Paint(_style.Trim, 0.8f);
            _kit.Tube(rim, 0.038f, 7, true);
            _kit.Paint(new Color(1f, 0.97f, 0.92f), 0.4f, 0.12f);
            _kit.Shape(s, x, y, MeshKit.Circle(20, 0.225f), 0.045f);
            _kit.Paint(new Color32(0x1E, 0x13, 0x38, 255), 0.4f);
            for (int i = 0; i < 12; i++) Hand(s, x, y, i * 30f, i % 3 == 0 ? 0.13f : 0.15f, 0.185f, 0.012f, 0.048f);
            Hand(s, x, y, 32f, -0.02f, 0.105f, 0.020f, 0.052f);
            _kit.Paint(new Color32(0xFF, 0x42, 0x67, 255), 0.4f);
            Hand(s, x, y, -95f, -0.03f, 0.155f, 0.013f, 0.056f);
        }

        private void Hand(Surface s, float x, float y, float angle, float from, float to, float width, float depth)
        {
            float a = angle * Mathf.Deg2Rad;
            Vector2 d = new Vector2(Mathf.Sin(a), Mathf.Cos(a)), o = new Vector2(d.y, -d.x) * (width * 0.5f), p = d * from, q = d * to;
            _kit.Quad(s.At(x + p.x - o.x, y + p.y - o.y, depth), s.At(x + p.x + o.x, y + p.y + o.y, depth), s.At(x + q.x + o.x, y + q.y + o.y, depth), s.At(x + q.x - o.x, y + q.y - o.y, depth), s.Normal);
        }

        /// <summary>Гирлянда флажков под карнизом.</summary>
        private void Pennants(Surface s, float length, float height)
        {
            Color[] colors = { _style.Accent, _style.Accent2, UiTheme.Green, UiTheme.Teal, UiTheme.Neon };
            int spans = Mathf.Max(1, Mathf.RoundToInt(length / 2.6f)), flag = 0;
            for (int k = 0; k < spans; k++)
            {
                float a = length * k / spans, b = length * (k + 1) / spans;
                var rope = new Vector3[9];
                for (int i = 0; i < rope.Length; i++)
                {
                    float t = i / 8f;
                    rope[i] = s.At(Mathf.Lerp(a, b, t), height - 0.12f - 0.26f * 4f * t * (1f - t), 0.10f);
                }
                _kit.Paint(Color.white, 0.2f);
                _kit.Tube(rope, 0.009f, 5);
                int n = Mathf.Max(3, Mathf.RoundToInt((b - a) / 0.27f));
                for (int i = 0; i < n; i++)
                {
                    float t = (i + 0.5f) / n, x = Mathf.Lerp(a, b, t), y = height - 0.12f - 0.26f * 4f * t * (1f - t);
                    _kit.Paint(colors[flag++ % colors.Length], 0.25f, 0.05f);
                    _kit.Shape(s, x, y - 0.07f, new[] { new Vector2(-0.085f, 0.07f), new Vector2(0f, -0.13f), new Vector2(0.085f, 0.07f) }, 0.105f);
                }
            }
        }
    }
}
