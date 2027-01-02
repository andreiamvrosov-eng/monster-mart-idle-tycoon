using System;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Описание выброса частиц.</summary>
    public struct Burst
    {
        public FxSprite sprite;
        public int count;
        public float speed, up, spread, gravity, drag, life, size, sizeEnd, spin;
        public Color32 color, colorEnd;
        public bool glow, important;
        /// <summary>Случайный разброс начальной точки.</summary>
        public float radius;
        /// <summary>Вращение вокруг начальной точки, градусов в секунду, и скорость притяжения к ней.</summary>
        public float swirl, pull;
        /// <summary>Насколько сплющен разброс по высоте: 0 — шар, 0.25 — диск.</summary>
        public float flat;
    }

    /// <summary>
    /// Частицы мира: одна общая сетка, фиксированный запас, без создания объектов во время игры.
    /// Количество уменьшается на слабых телефонах и при выключенных эффектах.
    /// </summary>
    public sealed class FxSystem
    {
        private const int Capacity = 420;

        private struct Particle
        {
            public Vector3 position, velocity, centre;
            public float swirl, pull, gravity, drag, age, life, size, sizeEnd, angle, spin;
            public Color32 color, colorEnd;
            public int sprite, frames;
            public bool glow;
        }

        private static FxSystem _instance;

        private readonly Particle[] _items = new Particle[Capacity];
        private int _count;
        private readonly Mesh _mesh;
        private readonly GameObject _object;
        private readonly Vector3[] _vertices = new Vector3[Capacity * 4];
        private readonly Color32[] _colors = new Color32[Capacity * 4];
        private readonly Vector4[] _uv = new Vector4[Capacity * 4];
        private readonly int[] _triangles = new int[Capacity * 6];

        public FxSystem(Transform parent)
        {
            _instance = this;
            _object = new GameObject("Particles");
            _object.transform.SetParent(parent, false);
            _mesh = new Mesh { name = "Particles" };
            _mesh.MarkDynamic();
            for (int i = 0; i < Capacity; i++)
            {
                int v = i * 4, t = i * 6;
                _triangles[t] = v; _triangles[t + 1] = v + 1; _triangles[t + 2] = v + 2;
                _triangles[t + 3] = v; _triangles[t + 4] = v + 2; _triangles[t + 5] = v + 3;
            }
            _object.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var r = _object.AddComponent<MeshRenderer>();
            r.sharedMaterial = Atlas("Shaders/MMParticle");
            ModelInstance.Setup(r);
        }

        private static Texture2D _atlas;

        /// <summary>Материал с атласом эффектов.</summary>
        public static Material Atlas(string shader)
        {
            Material m = Materials.Create(shader);
            if (_atlas == null)
            {
                _atlas = Resources.Load<Texture2D>("Textures/World/fx");
                _atlas.wrapMode = TextureWrapMode.Clamp;
            }
            m.SetTexture(Materials.MainTex, _atlas);
            return m;
        }

        /// <summary>Прямоугольник картинки в атласе.</summary>
        public static Rect Cell(int index)
        {
            const float S = 1f / 8f, E = 0.5f / 1024f;
            return new Rect(index % 8 * S + E, 1f - (index / 8 + 1) * S + E, S - 2f * E, S - 2f * E);
        }

        public static void Emit(Vector3 at, Burst b)
        {
            if (_instance != null) _instance.Add(at, b);
        }

        private void Add(Vector3 at, Burst b)
        {
            float scale = PerformanceManager.Instance.EffectScale;
            int n = b.count;
            if (!b.important)
            {
                float want = b.count * scale;
                n = (int)want;
                if (UnityEngine.Random.value < want - n) n++;
            }
            for (int i = 0; i < n; i++)
            {
                if (_count >= Capacity)
                {
                    if (!b.important) return;
                    _count--;
                }
                Vector3 dir = UnityEngine.Random.onUnitSphere;
                dir.y = Mathf.Abs(dir.y);
                float jitter = UnityEngine.Random.Range(0.7f, 1.3f);
                Vector3 offset = b.radius > 0f ? UnityEngine.Random.insideUnitSphere * b.radius : Vector3.zero;
                if (b.flat > 0f) offset.y *= b.flat;
                int frames = b.sprite == FxSprite.Coin ? 8 : b.sprite == FxSprite.Crystal ? 4 : 1;
                float angle = b.spin == 0f && b.sprite != FxSprite.Puff ? 0f : UnityEngine.Random.Range(0f, 360f);
                _items[_count++] = new Particle
                {
                    position = at + offset, velocity = new Vector3(dir.x * b.spread, 0f, dir.z * b.spread) + dir * (b.speed * jitter) + Vector3.up * (b.up * jitter),
                    gravity = b.gravity, drag = b.drag, life = b.life * UnityEngine.Random.Range(0.8f, 1.2f), size = b.size * UnityEngine.Random.Range(0.85f, 1.15f),
                    sizeEnd = b.sizeEnd, angle = angle, spin = b.spin * UnityEngine.Random.Range(-1f, 1f),
                    color = b.color, colorEnd = b.colorEnd, sprite = (int)b.sprite, frames = frames, glow = b.glow, centre = at, swirl = b.swirl, pull = b.pull
                };
            }
        }

        public void Clear() { _count = 0; }

        public void Tick(float dt, Transform camera)
        {
            for (int i = 0; i < _count;)
            {
                Particle p = _items[i];
                p.age += dt;
                if (p.age >= p.life)
                {
                    _items[i] = _items[--_count];
                    continue;
                }
                p.velocity.y -= p.gravity * dt;
                if (p.drag > 0f) p.velocity *= Mathf.Max(0f, 1f - p.drag * dt);
                p.position += p.velocity * dt;
                if (p.swirl != 0f || p.pull != 0f)
                {
                    Vector3 arm = p.position - p.centre;
                    float turn = p.swirl * Mathf.Deg2Rad * dt, cos = Mathf.Cos(turn), sin = Mathf.Sin(turn), length = arm.magnitude;
                    float k = length > 0.001f ? Mathf.Max(0f, length - p.pull * dt) / length : 1f;
                    p.position = p.centre + new Vector3(arm.x * cos + arm.z * sin, arm.y, arm.z * cos - arm.x * sin) * k;
                }
                if (p.gravity > 0f && p.position.y < 0.04f && p.velocity.y < 0f)
                {
                    p.position.y = 0.04f;
                    p.velocity = new Vector3(p.velocity.x * 0.6f, -p.velocity.y * 0.42f, p.velocity.z * 0.6f);
                }
                p.angle += p.spin * dt;
                _items[i++] = p;
            }
            if (_count == 0)
            {
                if (_object.activeSelf) _object.SetActive(false);
                return;
            }
            if (!_object.activeSelf) _object.SetActive(true);
            Vector3 right = camera.right, up = camera.up;
            for (int i = 0; i < _count; i++)
            {
                Particle p = _items[i];
                float k = p.age / p.life, size = Mathf.Lerp(p.size, p.sizeEnd, k) * 0.5f;
                float a = p.angle * Mathf.Deg2Rad, c = Mathf.Cos(a) * size, s = Mathf.Sin(a) * size;
                Vector3 x = right * c + up * s, y = up * c - right * s;
                int v = i * 4;
                _vertices[v] = p.position - x - y;
                _vertices[v + 1] = p.position - x + y;
                _vertices[v + 2] = p.position + x + y;
                _vertices[v + 3] = p.position + x - y;
                Color32 color = Color32.Lerp(p.color, p.colorEnd, k);
                _colors[v] = _colors[v + 1] = _colors[v + 2] = _colors[v + 3] = color;
                int frame = p.sprite + (p.frames > 1 ? (int)(p.age * 14f + i * 3) % p.frames : 0);
                Rect uv = Cell(frame);
                float glow = p.glow ? 1f : 0f;
                _uv[v] = new Vector4(uv.xMin, uv.yMin, glow, 0f);
                _uv[v + 1] = new Vector4(uv.xMin, uv.yMax, glow, 0f);
                _uv[v + 2] = new Vector4(uv.xMax, uv.yMax, glow, 0f);
                _uv[v + 3] = new Vector4(uv.xMax, uv.yMin, glow, 0f);
            }
            _mesh.Clear();
            _mesh.SetVertices(_vertices, 0, _count * 4);
            _mesh.SetColors(_colors, 0, _count * 4);
            _mesh.SetUVs(0, _uv, 0, _count * 4);
            _mesh.SetTriangles(_triangles, 0, _count * 6, 0, false);
            _mesh.bounds = new Bounds(new Vector3(3.5f, 2f, 3.5f), new Vector3(60f, 30f, 60f));
        }

        // Готовые эффекты -------------------------------------------------------

        private static readonly Color32 White = new Color32(255, 255, 255, 255), WhiteOut = new Color32(255, 255, 255, 0);

        private static Color32 Out(Color32 c) { c.a = 0; return c; }

        public static void Coins(Vector3 at, int count)
        {
            Emit(at, new Burst { sprite = FxSprite.Coin, count = count, speed = 0.8f, up = 2.6f, spread = 0.7f, gravity = 8.5f, life = 0.9f, size = 0.20f, sizeEnd = 0.14f, color = White, colorEnd = White });
            Emit(at, new Burst { sprite = FxSprite.Spark, count = count / 2 + 1, speed = 0.7f, up = 0.9f, life = 0.45f, size = 0.34f, sizeEnd = 0.02f, spin = 120f, color = new Color32(255, 226, 120, 255), colorEnd = new Color32(255, 180, 40, 0), glow = true });
        }

        public static void Crystals(Vector3 at, int count)
        {
            Emit(at, new Burst { sprite = FxSprite.Crystal, count = count, speed = 0.7f, up = 2.7f, spread = 0.5f, gravity = 7f, life = 1f, size = 0.26f, sizeEnd = 0.16f, color = White, colorEnd = White, important = true });
            Emit(at, new Burst { sprite = FxSprite.Spark, count = 6, speed = 0.9f, up = 0.8f, life = 0.6f, size = 0.42f, sizeEnd = 0.02f, spin = 90f, color = new Color32(214, 160, 255, 255), colorEnd = new Color32(160, 90, 255, 0), glow = true });
        }

        public static void Sparkle(Vector3 at, Color32 color, int count, float radius)
        {
            Emit(at, new Burst { sprite = FxSprite.Spark, count = count, speed = 0.35f, up = 0.5f, life = 0.6f, size = 0.34f, sizeEnd = 0.02f, spin = 100f, radius = radius, color = color, colorEnd = Out(color), glow = true });
        }

        public static void Dust(Vector3 at, int count, float radius)
        {
            Emit(at, new Burst { sprite = FxSprite.Puff, count = count, speed = 0.9f, up = 0.25f, spread = 0.6f, drag = 3f, life = 0.7f, size = 0.32f, sizeEnd = 0.75f, spin = 40f, radius = radius, color = new Color32(214, 200, 245, 150), colorEnd = new Color32(190, 170, 235, 0) });
        }

        public static void Rebuild(Vector3 at, float radius)
        {
            Dust(at, 12, radius * 0.7f);
            Sparkle(at + Vector3.up * 0.6f, new Color32(255, 230, 140, 255), 12, radius);
            Emit(at + Vector3.up * 0.5f, new Burst { sprite = FxSprite.Star, count = 8, speed = 1.9f, up = 1.5f, gravity = 4f, life = 0.8f, size = 0.22f, sizeEnd = 0.05f, spin = 260f, color = new Color32(255, 212, 71, 255), colorEnd = new Color32(255, 150, 40, 255) });
        }

        public static void Confetti(Vector3 at, int count)
        {
            Color32[] colors = ConfettiColors;
            for (int i = 0; i < colors.Length; i++)
                Emit(at, new Burst { sprite = FxSprite.Confetti, count = Mathf.Max(1, count / colors.Length), speed = 2.2f, up = 3.2f, spread = 1.4f, gravity = 4.2f, drag = 0.9f, life = 1.7f, size = 0.15f, sizeEnd = 0.11f, spin = 540f, color = colors[i], colorEnd = colors[i] });
        }

        private static readonly Color32[] ConfettiColors = { new Color32(139, 92, 246, 255), new Color32(115, 255, 87, 255), new Color32(255, 212, 71, 255), new Color32(56, 189, 248, 255), new Color32(255, 66, 103, 255) };

        public static void Emote(Vector3 at, FxSprite sprite, int count = 1)
        {
            Emit(at, new Burst { sprite = sprite, count = count, up = 0.9f, speed = count > 1 ? 0.5f : 0f, drag = 1.6f, life = 1.1f, size = 0.36f, sizeEnd = 0.30f, color = White, colorEnd = WhiteOut, important = true });
        }

        public static void Wave(Vector3 at, Color32 color, float size)
        {
            Emit(at, new Burst { sprite = FxSprite.Ring, count = 1, life = 0.5f, size = size * 0.2f, sizeEnd = size, color = color, colorEnd = Out(color), glow = true, important = true });
        }

        /// <summary>Золотые искры, поднимающиеся от пола во время TURBO.</summary>
        public static void GoldDust(Vector3 at)
        {
            Emit(at, new Burst { sprite = FxSprite.Spark, count = 1, up = 1.5f, drag = 0.4f, life = 1.5f, size = 0.55f, sizeEnd = 0.02f, spin = 140f, color = new Color32(255, 226, 120, 255), colorEnd = new Color32(255, 170, 40, 0), glow = true });
        }

        /// <summary>Монета падает сверху и подскакивает на полу.</summary>
        public static void CoinRain(Vector3 at)
        {
            Emit(at, new Burst { sprite = FxSprite.Coin, count = 1, speed = 0.2f, spread = 0.2f, gravity = 8f, life = 1.5f, size = 0.24f, sizeEnd = 0.18f, color = White, colorEnd = White });
        }

        /// <summary>Плата великана: огромные монеты сыплются из руки, подпрыгивают и раскатываются. Видна и на слабом телефоне.</summary>
        public static void GiantCoins(Vector3 at, int count)
        {
            Emit(at, new Burst { sprite = FxSprite.Coin, count = count, speed = 0.9f, spread = 1.5f, gravity = 9f, life = 1.7f, size = 0.56f, sizeEnd = 0.44f, radius = 0.6f, color = White, colorEnd = White, important = true });
        }
        /// <summary>Клубок цветного тумана у пола.</summary>
        public static void Mist(Vector3 at, Color32 color)
        {
            Emit(at, new Burst { sprite = FxSprite.Puff, count = 1, speed = 0.12f, up = 0.12f, drag = 0.4f, life = 3.2f, size = 0.9f, sizeEnd = 1.8f, color = color, colorEnd = new Color32(color.r, color.g, color.b, 0) });
        }

        /// <summary>Искра летит из одной точки в другую.</summary>
        public static void Pull(Vector3 from, Vector3 to, Color32 color, float seconds)
        {
            Vector3 v = (to - from) / Mathf.Max(0.05f, seconds);
            if (_instance == null || _instance._count >= Capacity) return;
            _instance._items[_instance._count++] = new Particle
            {
                position = from, velocity = v, life = seconds, size = 0.16f, sizeEnd = 0.03f, color = color, colorEnd = color, sprite = (int)FxSprite.Spark, frames = 1, glow = true
            };
        }

        public static void Tap(Vector3 at)
        {
            Emit(at, new Burst { sprite = FxSprite.Spark, count = 3, speed = 1.1f, up = 0.4f, life = 0.28f, size = 0.26f, sizeEnd = 0.02f, spin = 90f, color = new Color32(160, 255, 140, 255), colorEnd = new Color32(80, 255, 90, 0), glow = true });
        }
    }

    /// <summary>Мягкие тени и круги на полу одной сеткой.</summary>
    public sealed class GroundMarks
    {
        private const int Capacity = 160;
        private readonly Mesh _mesh;
        private readonly GameObject _object;
        private readonly Vector3[] _vertices = new Vector3[Capacity * 4];
        private readonly Color32[] _colors = new Color32[Capacity * 4];
        private readonly Vector4[] _uv = new Vector4[Capacity * 4];
        private readonly int[] _triangles = new int[Capacity * 6];
        private int _count;

        public GroundMarks(Transform parent)
        {
            _object = new GameObject("GroundMarks");
            _object.transform.SetParent(parent, false);
            _mesh = new Mesh { name = "GroundMarks" };
            _mesh.MarkDynamic();
            for (int i = 0; i < Capacity; i++)
            {
                int v = i * 4, t = i * 6;
                _triangles[t] = v; _triangles[t + 1] = v + 1; _triangles[t + 2] = v + 2;
                _triangles[t + 3] = v; _triangles[t + 4] = v + 2; _triangles[t + 5] = v + 3;
            }
            _object.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var r = _object.AddComponent<MeshRenderer>();
            r.sharedMaterial = FxSystem.Atlas("Shaders/MMDecal");
            r.sharedMaterial.renderQueue = 2905;
            ModelInstance.Setup(r);
        }

        /// <summary>Настройка «Тени»: метки и подсветка остаются, исчезают только тени.</summary>
        public bool ShadowsOn = true;

        public void Begin() { _count = 0; }

        /// <summary>Тень под предметом: height — высота над полом, floor — высота самого пола.</summary>
        public void Shadow(Vector3 position, float radius, float height, float floor = 0f)
        {
            if (!ShadowsOn) return;
            // Чем выше предмет над полом, тем шире и бледнее тень.
            float k = 1f / (1f + Mathf.Max(0f, height) * 1.4f);
            Add(new Vector3(position.x, floor + 0.012f, position.z), radius * (1.25f - 0.25f * k), 0f, (int)FxSprite.Blob, new Color32(22, 10, 48, (byte)(150f * k)));
        }

        public void Mark(Vector3 position, float radius, float angle, FxSprite sprite, Color32 color)
        {
            Add(position, radius, angle, (int)sprite, color);
        }

        private void Add(Vector3 p, float radius, float angle, int sprite, Color32 color)
        {
            if (_count >= Capacity) return;
            float a = angle * Mathf.Deg2Rad, c = Mathf.Cos(a) * radius, s = Mathf.Sin(a) * radius;
            int v = _count * 4;
            _vertices[v] = new Vector3(p.x - c + s, p.y, p.z - s - c);
            _vertices[v + 1] = new Vector3(p.x - c - s, p.y, p.z - s + c);
            _vertices[v + 2] = new Vector3(p.x + c - s, p.y, p.z + s + c);
            _vertices[v + 3] = new Vector3(p.x + c + s, p.y, p.z + s - c);
            _colors[v] = _colors[v + 1] = _colors[v + 2] = _colors[v + 3] = color;
            Rect uv = FxSystem.Cell(sprite);
            _uv[v] = new Vector4(uv.xMin, uv.yMin, 0f, 0f);
            _uv[v + 1] = new Vector4(uv.xMin, uv.yMax, 0f, 0f);
            _uv[v + 2] = new Vector4(uv.xMax, uv.yMax, 0f, 0f);
            _uv[v + 3] = new Vector4(uv.xMax, uv.yMin, 0f, 0f);
            _count++;
        }

        public void End()
        {
            _mesh.Clear();
            if (_count == 0) return;
            _mesh.SetVertices(_vertices, 0, _count * 4);
            _mesh.SetColors(_colors, 0, _count * 4);
            _mesh.SetUVs(0, _uv, 0, _count * 4);
            _mesh.SetTriangles(_triangles, 0, _count * 6, 0, false);
            _mesh.bounds = new Bounds(new Vector3(8f, 0f, 6f), new Vector3(80f, 6f, 80f));
        }
    }
}
