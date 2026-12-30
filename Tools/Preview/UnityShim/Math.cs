// Стенд предпросмотра: минимальная реализация математики UnityEngine.
// Используется только инструментами, в игру не входит.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace UnityEngine
{
    public struct Mathf
    {
        public const float PI = 3.14159274f, Infinity = float.PositiveInfinity, NegativeInfinity = float.NegativeInfinity;
        public const float Deg2Rad = PI / 180f, Rad2Deg = 180f / PI;
        public static readonly float Epsilon = float.Epsilon;
        public static float Sin(float f) => MathF.Sin(f);
        public static float Cos(float f) => MathF.Cos(f);
        public static float Tan(float f) => MathF.Tan(f);
        public static float Asin(float f) => MathF.Asin(f);
        public static float Acos(float f) => MathF.Acos(f);
        public static float Atan(float f) => MathF.Atan(f);
        public static float Atan2(float y, float x) => MathF.Atan2(y, x);
        public static float Sqrt(float f) => MathF.Sqrt(f);
        public static float Abs(float f) => Math.Abs(f);
        public static int Abs(int f) => Math.Abs(f);
        public static float Min(float a, float b) => a < b ? a : b;
        public static int Min(int a, int b) => a < b ? a : b;
        public static float Min(params float[] v) { float m = v.Length == 0 ? 0 : v[0]; foreach (float x in v) if (x < m) m = x; return m; }
        public static float Max(float a, float b) => a > b ? a : b;
        public static int Max(int a, int b) => a > b ? a : b;
        public static float Max(params float[] v) { float m = v.Length == 0 ? 0 : v[0]; foreach (float x in v) if (x > m) m = x; return m; }
        public static float Pow(float f, float p) => MathF.Pow(f, p);
        public static float Exp(float p) => MathF.Exp(p);
        public static float Log(float f) => MathF.Log(f);
        public static float Log(float f, float p) => MathF.Log(f, p);
        public static float Log10(float f) => MathF.Log10(f);
        public static float Ceil(float f) => MathF.Ceiling(f);
        public static float Floor(float f) => MathF.Floor(f);
        public static float Round(float f) => MathF.Round(f);
        public static int CeilToInt(float f) => (int)MathF.Ceiling(f);
        public static int FloorToInt(float f) => (int)MathF.Floor(f);
        public static int RoundToInt(float f) => (int)MathF.Round(f);
        public static float Sign(float f) => f >= 0f ? 1f : -1f;
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
        public static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float LerpUnclamped(float a, float b, float t) => a + (b - a) * t;
        public static float LerpAngle(float a, float b, float t) { float d = Repeat(b - a, 360f); if (d > 180f) d -= 360f; return a + d * Clamp01(t); }
        public static float MoveTowards(float c, float t, float d) => Abs(t - c) <= d ? t : c + Sign(t - c) * d;
        public static float MoveTowardsAngle(float c, float t, float d) { float e = DeltaAngle(c, t); return -d < e && e < d ? t : MoveTowards(c, c + e, d); }
        public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); t = -2f * t * t * t + 3f * t * t; return b * t + a * (1f - t); }
        public static bool Approximately(float a, float b) => Abs(b - a) < Max(1E-06f * Max(Abs(a), Abs(b)), Epsilon * 8f);
        public static float Repeat(float t, float l) => Clamp(t - Floor(t / l) * l, 0f, l);
        public static float PingPong(float t, float l) { t = Repeat(t, l * 2f); return l - Abs(t - l); }
        public static float InverseLerp(float a, float b, float v) => a != b ? Clamp01((v - a) / (b - a)) : 0f;
        public static float DeltaAngle(float a, float b) { float d = Repeat(b - a, 360f); if (d > 180f) d -= 360f; return d; }
        public static float SmoothDamp(float current, float target, ref float vel, float smoothTime) => SmoothDamp(current, target, ref vel, smoothTime, Infinity, Time.deltaTime);
        public static float SmoothDamp(float current, float target, ref float vel, float smoothTime, float maxSpeed) => SmoothDamp(current, target, ref vel, smoothTime, maxSpeed, Time.deltaTime);
        public static float SmoothDamp(float current, float target, ref float vel, float smoothTime, float maxSpeed, float deltaTime)
        {
            smoothTime = Max(0.0001f, smoothTime);
            float omega = 2f / smoothTime, x = omega * deltaTime, exp = 1f / (1f + x + 0.48f * x * x + 0.235f * x * x * x);
            float change = current - target, original = target, maxChange = maxSpeed * smoothTime;
            change = Clamp(change, -maxChange, maxChange);
            target = current - change;
            float temp = (vel + omega * change) * deltaTime;
            vel = (vel - omega * temp) * exp;
            float output = target + (change + temp) * exp;
            if (original - current > 0f == output > original) { output = original; vel = deltaTime > 0f ? (output - original) / deltaTime : 0f; }
            return output;
        }
        public static float PerlinNoise(float x, float y)
        {
            int xi = FloorToInt(x), yi = FloorToInt(y); float xf = x - xi, yf = y - yi;
            float u = xf * xf * xf * (xf * (xf * 6 - 15) + 10), v = yf * yf * yf * (yf * (yf * 6 - 15) + 10);
            float G(int gx, int gy, float dx, float dy)
            {
                unchecked
                {
                    uint h = (uint)(gx * 374761393 + gy * 668265263); h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16;
                    switch (h & 7) { case 0: return dx + dy; case 1: return dx - dy; case 2: return -dx + dy; case 3: return -dx - dy; case 4: return dx; case 5: return -dx; case 6: return dy; default: return -dy; }
                }
            }
            float a = Lerp(G(xi, yi, xf, yf), G(xi + 1, yi, xf - 1, yf), u), b = Lerp(G(xi, yi + 1, xf, yf - 1), G(xi + 1, yi + 1, xf - 1, yf - 1), u);
            return Clamp01(Lerp(a, b, v) * 0.7f + 0.5f);
        }
        public static int NextPowerOfTwo(int v) { int p = 1; while (p < v) p <<= 1; return p; }
        public static int ClosestPowerOfTwo(int v) { int n = NextPowerOfTwo(v), p = n >> 1; return v - p < n - v ? p : n; }
        public static bool IsPowerOfTwo(int v) => (v & (v - 1)) == 0;
    }

    [Serializable]
    public struct Vector2 : IEquatable<Vector2>, IFormattable
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public float this[int i] { get => i == 0 ? x : i == 1 ? y : throw new IndexOutOfRangeException(); set { if (i == 0) x = value; else if (i == 1) y = value; else throw new IndexOutOfRangeException(); } }
        public void Set(float nx, float ny) { x = nx; y = ny; }
        public static Vector2 zero => default;
        public static Vector2 one => new Vector2(1, 1);
        public static Vector2 up => new Vector2(0, 1);
        public static Vector2 down => new Vector2(0, -1);
        public static Vector2 left => new Vector2(-1, 0);
        public static Vector2 right => new Vector2(1, 0);
        public static Vector2 positiveInfinity => new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        public static Vector2 negativeInfinity => new Vector2(float.NegativeInfinity, float.NegativeInfinity);
        public float sqrMagnitude => x * x + y * y;
        public float magnitude => MathF.Sqrt(x * x + y * y);
        public Vector2 normalized { get { float m = magnitude; return m > 1E-05f ? new Vector2(x / m, y / m) : zero; } }
        public void Normalize() { this = normalized; }
        public void Scale(Vector2 s) { x *= s.x; y *= s.y; }
        public static Vector2 Scale(Vector2 a, Vector2 b) => new Vector2(a.x * b.x, a.y * b.y);
        public static float Dot(Vector2 a, Vector2 b) => a.x * b.x + a.y * b.y;
        public static float Distance(Vector2 a, Vector2 b) => (a - b).magnitude;
        public static float SqrMagnitude(Vector2 a) => a.sqrMagnitude;
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) { t = Mathf.Clamp01(t); return new Vector2(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t); }
        public static Vector2 LerpUnclamped(Vector2 a, Vector2 b, float t) => new Vector2(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t);
        public static Vector2 MoveTowards(Vector2 c, Vector2 t, float d) { Vector2 v = t - c; float m = v.magnitude; return m <= d || m == 0f ? t : c + v / m * d; }
        public static Vector2 Min(Vector2 a, Vector2 b) => new Vector2(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y));
        public static Vector2 Max(Vector2 a, Vector2 b) => new Vector2(Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        public static float Angle(Vector2 a, Vector2 b) { float d = MathF.Sqrt(a.sqrMagnitude * b.sqrMagnitude); return d < 1E-15f ? 0f : MathF.Acos(Mathf.Clamp(Dot(a, b) / d, -1f, 1f)) * Mathf.Rad2Deg; }
        public static Vector2 ClampMagnitude(Vector2 v, float max) { float m = v.magnitude; return m > max ? v / m * max : v; }
        public static Vector2 Perpendicular(Vector2 v) => new Vector2(-v.y, v.x);
        public static Vector2 SmoothDamp(Vector2 c, Vector2 t, ref Vector2 v, float s) { float vx = v.x, vy = v.y; var r = new Vector2(Mathf.SmoothDamp(c.x, t.x, ref vx, s), Mathf.SmoothDamp(c.y, t.y, ref vy, s)); v = new Vector2(vx, vy); return r; }
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator *(Vector2 a, Vector2 b) => new Vector2(a.x * b.x, a.y * b.y);
        public static Vector2 operator /(Vector2 a, Vector2 b) => new Vector2(a.x / b.x, a.y / b.y);
        public static Vector2 operator -(Vector2 a) => new Vector2(-a.x, -a.y);
        public static Vector2 operator *(Vector2 a, float d) => new Vector2(a.x * d, a.y * d);
        public static Vector2 operator *(float d, Vector2 a) => new Vector2(a.x * d, a.y * d);
        public static Vector2 operator /(Vector2 a, float d) => new Vector2(a.x / d, a.y / d);
        public static bool operator ==(Vector2 a, Vector2 b) { float dx = a.x - b.x, dy = a.y - b.y; return dx * dx + dy * dy < 9.99999944E-11f; }
        public static bool operator !=(Vector2 a, Vector2 b) => !(a == b);
        public static implicit operator Vector2(Vector3 v) => new Vector2(v.x, v.y);
        public static implicit operator Vector3(Vector2 v) => new Vector3(v.x, v.y, 0f);
        public bool Equals(Vector2 o) => x == o.x && y == o.y;
        public override bool Equals(object o) => o is Vector2 v && Equals(v);
        public override int GetHashCode() => x.GetHashCode() ^ (y.GetHashCode() << 2);
        public override string ToString() => ToString("F2", null);
        public string ToString(string f) => ToString(f, null);
        public string ToString(string f, IFormatProvider p) => "(" + x.ToString(f ?? "F2", CultureInfo.InvariantCulture) + ", " + y.ToString(f ?? "F2", CultureInfo.InvariantCulture) + ")";
    }

    [Serializable]
    public struct Vector2Int : IEquatable<Vector2Int>
    {
        public int x, y;
        public Vector2Int(int x, int y) { this.x = x; this.y = y; }
        public static Vector2Int zero => default;
        public static Vector2Int one => new Vector2Int(1, 1);
        public static implicit operator Vector2(Vector2Int v) => new Vector2(v.x, v.y);
        public static bool operator ==(Vector2Int a, Vector2Int b) => a.x == b.x && a.y == b.y;
        public static bool operator !=(Vector2Int a, Vector2Int b) => !(a == b);
        public bool Equals(Vector2Int o) => this == o;
        public override bool Equals(object o) => o is Vector2Int v && Equals(v);
        public override int GetHashCode() => x ^ (y << 16);
    }

    [Serializable]
    public struct Vector3 : IEquatable<Vector3>, IFormattable
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public Vector3(float x, float y) { this.x = x; this.y = y; z = 0f; }
        public float this[int i] { get => i == 0 ? x : i == 1 ? y : i == 2 ? z : throw new IndexOutOfRangeException(); set { if (i == 0) x = value; else if (i == 1) y = value; else if (i == 2) z = value; else throw new IndexOutOfRangeException(); } }
        public void Set(float nx, float ny, float nz) { x = nx; y = ny; z = nz; }
        public static Vector3 zero => default;
        public static Vector3 one => new Vector3(1, 1, 1);
        public static Vector3 up => new Vector3(0, 1, 0);
        public static Vector3 down => new Vector3(0, -1, 0);
        public static Vector3 left => new Vector3(-1, 0, 0);
        public static Vector3 right => new Vector3(1, 0, 0);
        public static Vector3 forward => new Vector3(0, 0, 1);
        public static Vector3 back => new Vector3(0, 0, -1);
        public float sqrMagnitude => x * x + y * y + z * z;
        public float magnitude => MathF.Sqrt(x * x + y * y + z * z);
        public Vector3 normalized { get { float m = magnitude; return m > 1E-05f ? new Vector3(x / m, y / m, z / m) : zero; } }
        public void Normalize() { this = normalized; }
        public static Vector3 Normalize(Vector3 v) => v.normalized;
        public static float Magnitude(Vector3 v) => v.magnitude;
        public static float SqrMagnitude(Vector3 v) => v.sqrMagnitude;
        public void Scale(Vector3 s) { x *= s.x; y *= s.y; z *= s.z; }
        public static Vector3 Scale(Vector3 a, Vector3 b) => new Vector3(a.x * b.x, a.y * b.y, a.z * b.z);
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        public static float Angle(Vector3 a, Vector3 b) { float d = MathF.Sqrt(a.sqrMagnitude * b.sqrMagnitude); return d < 1E-15f ? 0f : MathF.Acos(Mathf.Clamp(Dot(a, b) / d, -1f, 1f)) * Mathf.Rad2Deg; }
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) { t = Mathf.Clamp01(t); return LerpUnclamped(a, b, t); }
        public static Vector3 LerpUnclamped(Vector3 a, Vector3 b, float t) => new Vector3(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t);
        public static Vector3 MoveTowards(Vector3 c, Vector3 t, float d) { Vector3 v = t - c; float m = v.magnitude; return m <= d || m == 0f ? t : c + v / m * d; }
        public static Vector3 Min(Vector3 a, Vector3 b) => new Vector3(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Min(a.z, b.z));
        public static Vector3 Max(Vector3 a, Vector3 b) => new Vector3(Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y), Mathf.Max(a.z, b.z));
        public static Vector3 ClampMagnitude(Vector3 v, float max) { float m = v.magnitude; return m > max ? v / m * max : v; }
        public static Vector3 Project(Vector3 v, Vector3 n) { float d = Dot(n, n); return d < Mathf.Epsilon ? zero : n * (Dot(v, n) / d); }
        public static Vector3 Reflect(Vector3 d, Vector3 n) => d - 2f * Dot(n, d) * n;
        public static Vector3 SmoothDamp(Vector3 c, Vector3 t, ref Vector3 v, float s) => SmoothDamp(c, t, ref v, s, Mathf.Infinity, Time.deltaTime);
        public static Vector3 SmoothDamp(Vector3 c, Vector3 t, ref Vector3 v, float s, float max, float dt)
        {
            float vx = v.x, vy = v.y, vz = v.z;
            var r = new Vector3(Mathf.SmoothDamp(c.x, t.x, ref vx, s, max, dt), Mathf.SmoothDamp(c.y, t.y, ref vy, s, max, dt), Mathf.SmoothDamp(c.z, t.z, ref vz, s, max, dt));
            v = new Vector3(vx, vy, vz); return r;
        }
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float d) => new Vector3(a.x * d, a.y * d, a.z * d);
        public static Vector3 operator *(float d, Vector3 a) => new Vector3(a.x * d, a.y * d, a.z * d);
        public static Vector3 operator /(Vector3 a, float d) => new Vector3(a.x / d, a.y / d, a.z / d);
        public static bool operator ==(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 9.99999944E-11f;
        public static bool operator !=(Vector3 a, Vector3 b) => !(a == b);
        public bool Equals(Vector3 o) => x == o.x && y == o.y && z == o.z;
        public override bool Equals(object o) => o is Vector3 v && Equals(v);
        public override int GetHashCode() => x.GetHashCode() ^ (y.GetHashCode() << 2) ^ (z.GetHashCode() >> 2);
        public override string ToString() => ToString("F2", null);
        public string ToString(string f) => ToString(f, null);
        public string ToString(string f, IFormatProvider p) => "(" + x.ToString(f ?? "F2", CultureInfo.InvariantCulture) + ", " + y.ToString(f ?? "F2", CultureInfo.InvariantCulture) + ", " + z.ToString(f ?? "F2", CultureInfo.InvariantCulture) + ")";
    }

    [Serializable]
    public struct Vector4 : IEquatable<Vector4>
    {
        public float x, y, z, w;
        public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public Vector4(float x, float y, float z) : this(x, y, z, 0f) { }
        public Vector4(float x, float y) : this(x, y, 0f, 0f) { }
        public float sqrMagnitude => x * x + y * y + z * z + w * w;
        public float magnitude => Mathf.Sqrt(sqrMagnitude);
        public static Vector4 zero => default;
        public static Vector4 one => new Vector4(1, 1, 1, 1);
        public float this[int i] { get => i == 0 ? x : i == 1 ? y : i == 2 ? z : w; set { if (i == 0) x = value; else if (i == 1) y = value; else if (i == 2) z = value; else w = value; } }
        public static Vector4 Lerp(Vector4 a, Vector4 b, float t) { t = Mathf.Clamp01(t); return new Vector4(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t, a.w + (b.w - a.w) * t); }
        public static Vector4 operator +(Vector4 a, Vector4 b) => new Vector4(a.x + b.x, a.y + b.y, a.z + b.z, a.w + b.w);
        public static Vector4 operator -(Vector4 a, Vector4 b) => new Vector4(a.x - b.x, a.y - b.y, a.z - b.z, a.w - b.w);
        public static Vector4 operator *(Vector4 a, float d) => new Vector4(a.x * d, a.y * d, a.z * d, a.w * d);
        public static Vector4 operator /(Vector4 a, float d) => new Vector4(a.x / d, a.y / d, a.z / d, a.w / d);
        public static bool operator ==(Vector4 a, Vector4 b) { Vector4 d = a - b; return d.x * d.x + d.y * d.y + d.z * d.z + d.w * d.w < 9.99999944E-11f; }
        public static bool operator !=(Vector4 a, Vector4 b) => !(a == b);
        public static implicit operator Vector4(Vector3 v) => new Vector4(v.x, v.y, v.z, 0f);
        public static implicit operator Vector3(Vector4 v) => new Vector3(v.x, v.y, v.z);
        public static implicit operator Vector4(Vector2 v) => new Vector4(v.x, v.y, 0f, 0f);
        public static implicit operator Vector2(Vector4 v) => new Vector2(v.x, v.y);
        public bool Equals(Vector4 o) => x == o.x && y == o.y && z == o.z && w == o.w;
        public override bool Equals(object o) => o is Vector4 v && Equals(v);
        public override int GetHashCode() => HashCode.Combine(x, y, z, w);
        public override string ToString() => "(" + x + ", " + y + ", " + z + ", " + w + ")";
    }

    [Serializable]
    public struct Quaternion : IEquatable<Quaternion>
    {
        public float x, y, z, w;
        public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Quaternion identity => new Quaternion(0, 0, 0, 1);
        public static float Dot(Quaternion a, Quaternion b) => a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w;
        public Quaternion normalized { get { float m = MathF.Sqrt(Dot(this, this)); return m < 1e-9f ? identity : new Quaternion(x / m, y / m, z / m, w / m); } }
        public static Quaternion Inverse(Quaternion q) { float d = Dot(q, q); return d < 1e-12f ? identity : new Quaternion(-q.x / d, -q.y / d, -q.z / d, q.w / d); }
        public static Quaternion AngleAxis(float angle, Vector3 axis)
        {
            axis = axis.normalized; float h = angle * Mathf.Deg2Rad * 0.5f, s = MathF.Sin(h);
            return new Quaternion(axis.x * s, axis.y * s, axis.z * s, MathF.Cos(h));
        }
        public static Quaternion Euler(Vector3 e) => Euler(e.x, e.y, e.z);
        public static Quaternion Euler(float x, float y, float z)
        {
            float hx = x * Mathf.Deg2Rad * 0.5f, hy = y * Mathf.Deg2Rad * 0.5f, hz = z * Mathf.Deg2Rad * 0.5f;
            float sx = MathF.Sin(hx), cx = MathF.Cos(hx), sy = MathF.Sin(hy), cy = MathF.Cos(hy), sz = MathF.Sin(hz), cz = MathF.Cos(hz);
            // порядок поворотов Unity: Z, затем X, затем Y
            return new Quaternion(cy * sx * cz + sy * cx * sz, sy * cx * cz - cy * sx * sz, cy * cx * sz - sy * sx * cz, cy * cx * cz + sy * sx * sz);
        }
        public Vector3 eulerAngles
        {
            get
            {
                Quaternion q = normalized;
                float sinx = 2f * (q.w * q.x - q.y * q.z), ex, ey, ez;
                if (MathF.Abs(sinx) > 0.99999f)
                {
                    ex = MathF.CopySign(MathF.PI / 2f, sinx); ey = 2f * MathF.Atan2(q.y, q.w); ez = 0f;
                }
                else
                {
                    ex = MathF.Asin(sinx);
                    ey = MathF.Atan2(2f * (q.x * q.z + q.w * q.y), 1f - 2f * (q.x * q.x + q.y * q.y));
                    ez = MathF.Atan2(2f * (q.x * q.y + q.w * q.z), 1f - 2f * (q.x * q.x + q.z * q.z));
                }
                return new Vector3(Mathf.Repeat(ex * Mathf.Rad2Deg, 360f), Mathf.Repeat(ey * Mathf.Rad2Deg, 360f), Mathf.Repeat(ez * Mathf.Rad2Deg, 360f));
            }
            set { this = Euler(value); }
        }
        public static Quaternion LookRotation(Vector3 f) => LookRotation(f, Vector3.up);
        public static Quaternion LookRotation(Vector3 f, Vector3 up)
        {
            f = f.normalized; if (f == Vector3.zero) return identity;
            Vector3 r = Vector3.Cross(up, f); if (r.sqrMagnitude < 1e-10f) r = Vector3.Cross(MathF.Abs(f.y) > 0.9f ? Vector3.forward : Vector3.up, f);
            r = r.normalized; Vector3 u = Vector3.Cross(f, r);
            return FromBasis(r, u, f);
        }
        internal static Quaternion FromBasis(Vector3 r, Vector3 u, Vector3 f)
        {
            float m00 = r.x, m01 = u.x, m02 = f.x, m10 = r.y, m11 = u.y, m12 = f.y, m20 = r.z, m21 = u.z, m22 = f.z, t = m00 + m11 + m22;
            if (t > 0f) { float s = MathF.Sqrt(t + 1f) * 2f; return new Quaternion((m21 - m12) / s, (m02 - m20) / s, (m10 - m01) / s, 0.25f * s); }
            if (m00 > m11 && m00 > m22) { float s = MathF.Sqrt(1f + m00 - m11 - m22) * 2f; return new Quaternion(0.25f * s, (m01 + m10) / s, (m02 + m20) / s, (m21 - m12) / s); }
            if (m11 > m22) { float s = MathF.Sqrt(1f + m11 - m00 - m22) * 2f; return new Quaternion((m01 + m10) / s, 0.25f * s, (m12 + m21) / s, (m02 - m20) / s); }
            { float s = MathF.Sqrt(1f + m22 - m00 - m11) * 2f; return new Quaternion((m02 + m20) / s, (m12 + m21) / s, 0.25f * s, (m10 - m01) / s); }
        }
        public static Quaternion FromToRotation(Vector3 a, Vector3 b)
        {
            a = a.normalized; b = b.normalized; float d = Vector3.Dot(a, b);
            if (d > 0.999999f) return identity;
            if (d < -0.999999f) { Vector3 ax = Vector3.Cross(Vector3.right, a); if (ax.sqrMagnitude < 1e-6f) ax = Vector3.Cross(Vector3.up, a); return AngleAxis(180f, ax); }
            Vector3 c = Vector3.Cross(a, b); return new Quaternion(c.x, c.y, c.z, 1f + d).normalized;
        }
        public static float Angle(Quaternion a, Quaternion b) { float d = MathF.Min(MathF.Abs(Dot(a, b)), 1f); return d > 0.999999f ? 0f : MathF.Acos(d) * 2f * Mathf.Rad2Deg; }
        public static Quaternion Lerp(Quaternion a, Quaternion b, float t)
        {
            t = Mathf.Clamp01(t); float s = Dot(a, b) < 0f ? -1f : 1f;
            return new Quaternion(a.x + (b.x * s - a.x) * t, a.y + (b.y * s - a.y) * t, a.z + (b.z * s - a.z) * t, a.w + (b.w * s - a.w) * t).normalized;
        }
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t) => SlerpUnclamped(a, b, Mathf.Clamp01(t));
        public static Quaternion SlerpUnclamped(Quaternion a, Quaternion b, float t)
        {
            float d = Dot(a, b); if (d < 0f) { b = new Quaternion(-b.x, -b.y, -b.z, -b.w); d = -d; }
            if (d > 0.9995f) return new Quaternion(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t, a.w + (b.w - a.w) * t).normalized;
            float th = MathF.Acos(d), s = MathF.Sin(th), p = MathF.Sin((1f - t) * th) / s, q = MathF.Sin(t * th) / s;
            return new Quaternion(a.x * p + b.x * q, a.y * p + b.y * q, a.z * p + b.z * q, a.w * p + b.w * q);
        }
        public static Quaternion RotateTowards(Quaternion a, Quaternion b, float max) { float n = Angle(a, b); return n == 0f ? b : SlerpUnclamped(a, b, Mathf.Min(1f, max / n)); }
        public static Quaternion operator *(Quaternion a, Quaternion b) => new Quaternion(
            a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y, a.w * b.y + a.y * b.w + a.z * b.x - a.x * b.z,
            a.w * b.z + a.z * b.w + a.x * b.y - a.y * b.x, a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
        public static Vector3 operator *(Quaternion q, Vector3 p)
        {
            float x = q.x * 2f, y = q.y * 2f, z = q.z * 2f, xx = q.x * x, yy = q.y * y, zz = q.z * z, xy = q.x * y, xz = q.x * z, yz = q.y * z, wx = q.w * x, wy = q.w * y, wz = q.w * z;
            return new Vector3((1f - (yy + zz)) * p.x + (xy - wz) * p.y + (xz + wy) * p.z, (xy + wz) * p.x + (1f - (xx + zz)) * p.y + (yz - wx) * p.z, (xz - wy) * p.x + (yz + wx) * p.y + (1f - (xx + yy)) * p.z);
        }
        public static bool operator ==(Quaternion a, Quaternion b) => Dot(a, b) > 0.999999f;
        public static bool operator !=(Quaternion a, Quaternion b) => !(a == b);
        public bool Equals(Quaternion o) => x == o.x && y == o.y && z == o.z && w == o.w;
        public override bool Equals(object o) => o is Quaternion q && Equals(q);
        public override int GetHashCode() => HashCode.Combine(x, y, z, w);
        public override string ToString() => "(" + x + ", " + y + ", " + z + ", " + w + ")";
    }

    [Serializable]
    public struct Matrix4x4 : IEquatable<Matrix4x4>
    {
        // Хранение по столбцам, как в Unity и OpenGL.
        public float m00, m10, m20, m30, m01, m11, m21, m31, m02, m12, m22, m32, m03, m13, m23, m33;
        public static Matrix4x4 identity { get { Matrix4x4 m = default; m.m00 = m.m11 = m.m22 = m.m33 = 1f; return m; } }
        public static Matrix4x4 zero => default;
        public static Matrix4x4 Translate(Vector3 t) { Matrix4x4 m = identity; m.m03 = t.x; m.m13 = t.y; m.m23 = t.z; return m; }
        public static Matrix4x4 Scale(Vector3 s) { Matrix4x4 m = identity; m.m00 = s.x; m.m11 = s.y; m.m22 = s.z; return m; }
        public static Matrix4x4 Rotate(Quaternion q) => TRS(Vector3.zero, q, Vector3.one);
        public static Matrix4x4 TRS(Vector3 t, Quaternion q, Vector3 s)
        {
            float x = q.x * 2f, y = q.y * 2f, z = q.z * 2f, xx = q.x * x, yy = q.y * y, zz = q.z * z, xy = q.x * y, xz = q.x * z, yz = q.y * z, wx = q.w * x, wy = q.w * y, wz = q.w * z;
            Matrix4x4 m = default;
            m.m00 = (1f - (yy + zz)) * s.x; m.m10 = (xy + wz) * s.x; m.m20 = (xz - wy) * s.x;
            m.m01 = (xy - wz) * s.y; m.m11 = (1f - (xx + zz)) * s.y; m.m21 = (yz + wx) * s.y;
            m.m02 = (xz + wy) * s.z; m.m12 = (yz - wx) * s.z; m.m22 = (1f - (xx + yy)) * s.z;
            m.m03 = t.x; m.m13 = t.y; m.m23 = t.z; m.m33 = 1f;
            return m;
        }
        public static Matrix4x4 Ortho(float l, float r, float b, float t, float n, float f)
        {
            Matrix4x4 m = identity; m.m00 = 2f / (r - l); m.m11 = 2f / (t - b); m.m22 = -2f / (f - n);
            m.m03 = -(r + l) / (r - l); m.m13 = -(t + b) / (t - b); m.m23 = -(f + n) / (f - n); return m;
        }
        public static Matrix4x4 Perspective(float fov, float aspect, float n, float f)
        {
            float c = 1f / MathF.Tan(fov * Mathf.Deg2Rad * 0.5f); Matrix4x4 m = default;
            m.m00 = c / aspect; m.m11 = c; m.m22 = -(f + n) / (f - n); m.m23 = -2f * f * n / (f - n); m.m32 = -1f; return m;
        }
        public static Matrix4x4 operator *(Matrix4x4 a, Matrix4x4 b)
        {
            Matrix4x4 r;
            r.m00 = a.m00 * b.m00 + a.m01 * b.m10 + a.m02 * b.m20 + a.m03 * b.m30; r.m01 = a.m00 * b.m01 + a.m01 * b.m11 + a.m02 * b.m21 + a.m03 * b.m31;
            r.m02 = a.m00 * b.m02 + a.m01 * b.m12 + a.m02 * b.m22 + a.m03 * b.m32; r.m03 = a.m00 * b.m03 + a.m01 * b.m13 + a.m02 * b.m23 + a.m03 * b.m33;
            r.m10 = a.m10 * b.m00 + a.m11 * b.m10 + a.m12 * b.m20 + a.m13 * b.m30; r.m11 = a.m10 * b.m01 + a.m11 * b.m11 + a.m12 * b.m21 + a.m13 * b.m31;
            r.m12 = a.m10 * b.m02 + a.m11 * b.m12 + a.m12 * b.m22 + a.m13 * b.m32; r.m13 = a.m10 * b.m03 + a.m11 * b.m13 + a.m12 * b.m23 + a.m13 * b.m33;
            r.m20 = a.m20 * b.m00 + a.m21 * b.m10 + a.m22 * b.m20 + a.m23 * b.m30; r.m21 = a.m20 * b.m01 + a.m21 * b.m11 + a.m22 * b.m21 + a.m23 * b.m31;
            r.m22 = a.m20 * b.m02 + a.m21 * b.m12 + a.m22 * b.m22 + a.m23 * b.m32; r.m23 = a.m20 * b.m03 + a.m21 * b.m13 + a.m22 * b.m23 + a.m23 * b.m33;
            r.m30 = a.m30 * b.m00 + a.m31 * b.m10 + a.m32 * b.m20 + a.m33 * b.m30; r.m31 = a.m30 * b.m01 + a.m31 * b.m11 + a.m32 * b.m21 + a.m33 * b.m31;
            r.m32 = a.m30 * b.m02 + a.m31 * b.m12 + a.m32 * b.m22 + a.m33 * b.m32; r.m33 = a.m30 * b.m03 + a.m31 * b.m13 + a.m32 * b.m23 + a.m33 * b.m33;
            return r;
        }
        public static Vector4 operator *(Matrix4x4 m, Vector4 v) => new Vector4(
            m.m00 * v.x + m.m01 * v.y + m.m02 * v.z + m.m03 * v.w, m.m10 * v.x + m.m11 * v.y + m.m12 * v.z + m.m13 * v.w,
            m.m20 * v.x + m.m21 * v.y + m.m22 * v.z + m.m23 * v.w, m.m30 * v.x + m.m31 * v.y + m.m32 * v.z + m.m33 * v.w);
        public Vector3 MultiplyPoint3x4(Vector3 p) => new Vector3(m00 * p.x + m01 * p.y + m02 * p.z + m03, m10 * p.x + m11 * p.y + m12 * p.z + m13, m20 * p.x + m21 * p.y + m22 * p.z + m23);
        public Vector3 MultiplyPoint(Vector3 p) { Vector4 v = this * new Vector4(p.x, p.y, p.z, 1f); return new Vector3(v.x / v.w, v.y / v.w, v.z / v.w); }
        public Vector3 MultiplyVector(Vector3 p) => new Vector3(m00 * p.x + m01 * p.y + m02 * p.z, m10 * p.x + m11 * p.y + m12 * p.z, m20 * p.x + m21 * p.y + m22 * p.z);
        public float this[int i]
        {
            get { switch (i) { case 0: return m00; case 1: return m10; case 2: return m20; case 3: return m30; case 4: return m01; case 5: return m11; case 6: return m21; case 7: return m31; case 8: return m02; case 9: return m12; case 10: return m22; case 11: return m32; case 12: return m03; case 13: return m13; case 14: return m23; default: return m33; } }
            set { switch (i) { case 0: m00 = value; break; case 1: m10 = value; break; case 2: m20 = value; break; case 3: m30 = value; break; case 4: m01 = value; break; case 5: m11 = value; break; case 6: m21 = value; break; case 7: m31 = value; break; case 8: m02 = value; break; case 9: m12 = value; break; case 10: m22 = value; break; case 11: m32 = value; break; case 12: m03 = value; break; case 13: m13 = value; break; case 14: m23 = value; break; default: m33 = value; break; } }
        }
        public float this[int row, int col] { get => this[row + col * 4]; set => this[row + col * 4] = value; }
        public Vector4 GetColumn(int i) => new Vector4(this[0, i], this[1, i], this[2, i], this[3, i]);
        public Vector4 GetRow(int i) => new Vector4(this[i, 0], this[i, 1], this[i, 2], this[i, 3]);
        public void SetColumn(int i, Vector4 v) { this[0, i] = v.x; this[1, i] = v.y; this[2, i] = v.z; this[3, i] = v.w; }
        public Matrix4x4 transpose { get { Matrix4x4 r = default; for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) r[i, j] = this[j, i]; return r; } }
        public Matrix4x4 inverse
        {
            get
            {
                Span<float> a = stackalloc float[16], inv = stackalloc float[16]; for (int i = 0; i < 16; i++) a[i] = this[i];
                inv[0] = a[5] * a[10] * a[15] - a[5] * a[11] * a[14] - a[9] * a[6] * a[15] + a[9] * a[7] * a[14] + a[13] * a[6] * a[11] - a[13] * a[7] * a[10];
                inv[4] = -a[4] * a[10] * a[15] + a[4] * a[11] * a[14] + a[8] * a[6] * a[15] - a[8] * a[7] * a[14] - a[12] * a[6] * a[11] + a[12] * a[7] * a[10];
                inv[8] = a[4] * a[9] * a[15] - a[4] * a[11] * a[13] - a[8] * a[5] * a[15] + a[8] * a[7] * a[13] + a[12] * a[5] * a[11] - a[12] * a[7] * a[9];
                inv[12] = -a[4] * a[9] * a[14] + a[4] * a[10] * a[13] + a[8] * a[5] * a[14] - a[8] * a[6] * a[13] - a[12] * a[5] * a[10] + a[12] * a[6] * a[9];
                inv[1] = -a[1] * a[10] * a[15] + a[1] * a[11] * a[14] + a[9] * a[2] * a[15] - a[9] * a[3] * a[14] - a[13] * a[2] * a[11] + a[13] * a[3] * a[10];
                inv[5] = a[0] * a[10] * a[15] - a[0] * a[11] * a[14] - a[8] * a[2] * a[15] + a[8] * a[3] * a[14] + a[12] * a[2] * a[11] - a[12] * a[3] * a[10];
                inv[9] = -a[0] * a[9] * a[15] + a[0] * a[11] * a[13] + a[8] * a[1] * a[15] - a[8] * a[3] * a[13] - a[12] * a[1] * a[11] + a[12] * a[3] * a[9];
                inv[13] = a[0] * a[9] * a[14] - a[0] * a[10] * a[13] - a[8] * a[1] * a[14] + a[8] * a[2] * a[13] + a[12] * a[1] * a[10] - a[12] * a[2] * a[9];
                inv[2] = a[1] * a[6] * a[15] - a[1] * a[7] * a[14] - a[5] * a[2] * a[15] + a[5] * a[3] * a[14] + a[13] * a[2] * a[7] - a[13] * a[3] * a[6];
                inv[6] = -a[0] * a[6] * a[15] + a[0] * a[7] * a[14] + a[4] * a[2] * a[15] - a[4] * a[3] * a[14] - a[12] * a[2] * a[7] + a[12] * a[3] * a[6];
                inv[10] = a[0] * a[5] * a[15] - a[0] * a[7] * a[13] - a[4] * a[1] * a[15] + a[4] * a[3] * a[13] + a[12] * a[1] * a[7] - a[12] * a[3] * a[5];
                inv[14] = -a[0] * a[5] * a[14] + a[0] * a[6] * a[13] + a[4] * a[1] * a[14] - a[4] * a[2] * a[13] - a[12] * a[1] * a[6] + a[12] * a[2] * a[5];
                inv[3] = -a[1] * a[6] * a[11] + a[1] * a[7] * a[10] + a[5] * a[2] * a[11] - a[5] * a[3] * a[10] - a[9] * a[2] * a[7] + a[9] * a[3] * a[6];
                inv[7] = a[0] * a[6] * a[11] - a[0] * a[7] * a[10] - a[4] * a[2] * a[11] + a[4] * a[3] * a[10] + a[8] * a[2] * a[7] - a[8] * a[3] * a[6];
                inv[11] = -a[0] * a[5] * a[11] + a[0] * a[7] * a[9] + a[4] * a[1] * a[11] - a[4] * a[3] * a[9] - a[8] * a[1] * a[7] + a[8] * a[3] * a[5];
                inv[15] = a[0] * a[5] * a[10] - a[0] * a[6] * a[9] - a[4] * a[1] * a[10] + a[4] * a[2] * a[9] + a[8] * a[1] * a[6] - a[8] * a[2] * a[5];
                float det = a[0] * inv[0] + a[1] * inv[4] + a[2] * inv[8] + a[3] * inv[12];
                Matrix4x4 r = default; if (det == 0f) return r; det = 1f / det;
                for (int i = 0; i < 16; i++) r[i] = inv[i] * det; return r;
            }
        }
        public Quaternion rotation => Quaternion.FromBasis(((Vector3)GetColumn(0)).normalized, ((Vector3)GetColumn(1)).normalized, ((Vector3)GetColumn(2)).normalized);
        public Vector3 lossyScale => new Vector3(((Vector3)GetColumn(0)).magnitude, ((Vector3)GetColumn(1)).magnitude, ((Vector3)GetColumn(2)).magnitude);
        public static bool operator ==(Matrix4x4 a, Matrix4x4 b) { for (int i = 0; i < 16; i++) if (a[i] != b[i]) return false; return true; }
        public static bool operator !=(Matrix4x4 a, Matrix4x4 b) => !(a == b);
        public bool Equals(Matrix4x4 o) => this == o;
        public override bool Equals(object o) => o is Matrix4x4 m && this == m;
        public override int GetHashCode() => HashCode.Combine(m00, m11, m22, m03, m13, m23);
    }

    [Serializable]
    public struct Rect : IEquatable<Rect>
    {
        private float m_XMin, m_YMin, m_Width, m_Height;
        public Rect(float x, float y, float w, float h) { m_XMin = x; m_YMin = y; m_Width = w; m_Height = h; }
        public Rect(Vector2 p, Vector2 s) : this(p.x, p.y, s.x, s.y) { }
        public Rect(Rect r) : this(r.x, r.y, r.width, r.height) { }
        public static Rect zero => default;
        public static Rect MinMaxRect(float x0, float y0, float x1, float y1) => new Rect(x0, y0, x1 - x0, y1 - y0);
        public float x { get => m_XMin; set => m_XMin = value; }
        public float y { get => m_YMin; set => m_YMin = value; }
        public float width { get => m_Width; set => m_Width = value; }
        public float height { get => m_Height; set => m_Height = value; }
        public Vector2 position { get => new Vector2(m_XMin, m_YMin); set { m_XMin = value.x; m_YMin = value.y; } }
        public Vector2 size { get => new Vector2(m_Width, m_Height); set { m_Width = value.x; m_Height = value.y; } }
        public Vector2 center { get => new Vector2(m_XMin + m_Width / 2f, m_YMin + m_Height / 2f); set { m_XMin = value.x - m_Width / 2f; m_YMin = value.y - m_Height / 2f; } }
        public Vector2 min { get => new Vector2(xMin, yMin); set { xMin = value.x; yMin = value.y; } }
        public Vector2 max { get => new Vector2(xMax, yMax); set { xMax = value.x; yMax = value.y; } }
        public float xMin { get => m_XMin; set { float m = xMax; m_XMin = value; m_Width = m - m_XMin; } }
        public float yMin { get => m_YMin; set { float m = yMax; m_YMin = value; m_Height = m - m_YMin; } }
        public float xMax { get => m_Width + m_XMin; set => m_Width = value - m_XMin; }
        public float yMax { get => m_Height + m_YMin; set => m_Height = value - m_YMin; }
        public void Set(float x, float y, float w, float h) { this = new Rect(x, y, w, h); }
        public bool Contains(Vector2 p) => p.x >= xMin && p.x < xMax && p.y >= yMin && p.y < yMax;
        public bool Contains(Vector3 p) => Contains((Vector2)p);
        public bool Contains(Vector3 p, bool allowInverse) => Contains((Vector2)p);
        private static Rect Order(Rect r) { if (r.xMin > r.xMax) { float t = r.xMin; r.xMin = r.xMax; r.xMax = t; } if (r.yMin > r.yMax) { float t = r.yMin; r.yMin = r.yMax; r.yMax = t; } return r; }
        public bool Overlaps(Rect o) => o.xMax > xMin && o.xMin < xMax && o.yMax > yMin && o.yMin < yMax;
        public bool Overlaps(Rect o, bool allowInverse) { Rect a = this; if (allowInverse) { a = Order(a); o = Order(o); } return a.Overlaps(o); }
        public static Vector2 PointToNormalized(Rect r, Vector2 p) => new Vector2(Mathf.InverseLerp(r.x, r.xMax, p.x), Mathf.InverseLerp(r.y, r.yMax, p.y));
        public static Vector2 NormalizedToPoint(Rect r, Vector2 p) => new Vector2(Mathf.Lerp(r.x, r.xMax, p.x), Mathf.Lerp(r.y, r.yMax, p.y));
        public static bool operator ==(Rect a, Rect b) => a.x == b.x && a.y == b.y && a.width == b.width && a.height == b.height;
        public static bool operator !=(Rect a, Rect b) => !(a == b);
        public bool Equals(Rect o) => this == o;
        public override bool Equals(object o) => o is Rect r && this == r;
        public override int GetHashCode() => HashCode.Combine(m_XMin, m_YMin, m_Width, m_Height);
        public override string ToString() => "(x:" + x + ", y:" + y + ", width:" + width + ", height:" + height + ")";
    }

    [Serializable]
    public struct RectInt { public int x, y, width, height; public RectInt(int x, int y, int w, int h) { this.x = x; this.y = y; width = w; height = h; } }

    [Serializable]
    public class RectOffset
    {
        public int left, right, top, bottom;
        public RectOffset() { }
        public RectOffset(int left, int right, int top, int bottom) { this.left = left; this.right = right; this.top = top; this.bottom = bottom; }
        public int horizontal => left + right;
        public int vertical => top + bottom;
    }

    [Serializable]
    public struct Bounds : IEquatable<Bounds>
    {
        private Vector3 m_Center, m_Extents;
        public Bounds(Vector3 c, Vector3 s) { m_Center = c; m_Extents = s * 0.5f; }
        public Vector3 center { get => m_Center; set => m_Center = value; }
        public Vector3 extents { get => m_Extents; set => m_Extents = value; }
        public Vector3 size { get => m_Extents * 2f; set => m_Extents = value * 0.5f; }
        public Vector3 min { get => m_Center - m_Extents; set => SetMinMax(value, max); }
        public Vector3 max { get => m_Center + m_Extents; set => SetMinMax(min, value); }
        public void SetMinMax(Vector3 a, Vector3 b) { m_Extents = (b - a) * 0.5f; m_Center = a + m_Extents; }
        public void Encapsulate(Vector3 p) => SetMinMax(Vector3.Min(min, p), Vector3.Max(max, p));
        public void Encapsulate(Bounds b) { Encapsulate(b.min); Encapsulate(b.max); }
        public void Expand(float a) { m_Extents += Vector3.one * (a * 0.5f); }
        public bool Contains(Vector3 p) { Vector3 a = min, b = max; return p.x >= a.x && p.x <= b.x && p.y >= a.y && p.y <= b.y && p.z >= a.z && p.z <= b.z; }
        public bool IntersectRay(Ray r) => IntersectRay(r, out _);
        public bool IntersectRay(Ray r, out float d)
        {
            float t0 = float.NegativeInfinity, t1 = float.PositiveInfinity; Vector3 a = min, b = max; d = 0f;
            for (int i = 0; i < 3; i++)
            {
                float o = r.origin[i], v = r.direction[i];
                if (MathF.Abs(v) < 1e-9f) { if (o < a[i] || o > b[i]) return false; continue; }
                float x = (a[i] - o) / v, y = (b[i] - o) / v; if (x > y) { float t = x; x = y; y = t; }
                t0 = MathF.Max(t0, x); t1 = MathF.Min(t1, y); if (t0 > t1) return false;
            }
            d = t0; return t1 >= 0f;
        }
        public static bool operator ==(Bounds a, Bounds b) => a.m_Center == b.m_Center && a.m_Extents == b.m_Extents;
        public static bool operator !=(Bounds a, Bounds b) => !(a == b);
        public bool Equals(Bounds o) => this == o;
        public override bool Equals(object o) => o is Bounds b && this == b;
        public override int GetHashCode() => m_Center.GetHashCode() ^ (m_Extents.GetHashCode() << 2);
    }

    public struct Ray
    {
        private Vector3 m_Origin, m_Direction;
        public Ray(Vector3 o, Vector3 d) { m_Origin = o; m_Direction = d.normalized; }
        public Vector3 origin { get => m_Origin; set => m_Origin = value; }
        public Vector3 direction { get => m_Direction; set => m_Direction = value.normalized; }
        public Vector3 GetPoint(float d) => m_Origin + m_Direction * d;
    }

    public struct Plane
    {
        private Vector3 m_Normal; private float m_Distance;
        public Plane(Vector3 n, Vector3 p) { m_Normal = n.normalized; m_Distance = -Vector3.Dot(m_Normal, p); }
        public Plane(Vector3 n, float d) { m_Normal = n.normalized; m_Distance = d; }
        public Vector3 normal => m_Normal;
        public float distance => m_Distance;
        public bool Raycast(Ray r, out float enter)
        {
            float v = Vector3.Dot(r.direction, m_Normal), n = -Vector3.Dot(r.origin, m_Normal) - m_Distance;
            if (Mathf.Approximately(v, 0f)) { enter = 0f; return false; }
            enter = n / v; return enter > 0f;
        }
    }

    [Serializable]
    public struct Color : IEquatable<Color>
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public Color(float r, float g, float b) : this(r, g, b, 1f) { }
        public static Color white => new Color(1, 1, 1, 1);
        public static Color black => new Color(0, 0, 0, 1);
        public static Color clear => new Color(0, 0, 0, 0);
        public static Color red => new Color(1, 0, 0, 1);
        public static Color green => new Color(0, 1, 0, 1);
        public static Color blue => new Color(0, 0, 1, 1);
        public static Color yellow => new Color(1, 0.92156863f, 0.015686275f, 1);
        public static Color gray => new Color(.5f, .5f, .5f, 1);
        public static Color grey => gray;
        public static Color cyan => new Color(0, 1, 1, 1);
        public static Color magenta => new Color(1, 0, 1, 1);
        public float grayscale => 0.299f * r + 0.587f * g + 0.114f * b;
        public float maxColorComponent => Mathf.Max(Mathf.Max(r, g), b);
        public Color linear => new Color(MathF.Pow(r, 2.2f), MathF.Pow(g, 2.2f), MathF.Pow(b, 2.2f), a);
        public Color gamma => new Color(MathF.Pow(r, 1 / 2.2f), MathF.Pow(g, 1 / 2.2f), MathF.Pow(b, 1 / 2.2f), a);
        public float this[int i] { get => i == 0 ? r : i == 1 ? g : i == 2 ? b : a; set { if (i == 0) r = value; else if (i == 1) g = value; else if (i == 2) b = value; else a = value; } }
        public static Color Lerp(Color x, Color y, float t) => LerpUnclamped(x, y, Mathf.Clamp01(t));
        public static Color LerpUnclamped(Color x, Color y, float t) => new Color(x.r + (y.r - x.r) * t, x.g + (y.g - x.g) * t, x.b + (y.b - x.b) * t, x.a + (y.a - x.a) * t);
        public static void RGBToHSV(Color c, out float h, out float s, out float v)
        {
            float max = Mathf.Max(c.r, Mathf.Max(c.g, c.b)), min = Mathf.Min(c.r, Mathf.Min(c.g, c.b)), d = max - min; v = max; s = max > 0f ? d / max : 0f;
            if (d <= 0f) { h = 0f; return; }
            h = max == c.r ? (c.g - c.b) / d : max == c.g ? 2f + (c.b - c.r) / d : 4f + (c.r - c.g) / d; h /= 6f; if (h < 0f) h += 1f;
        }
        public static Color HSVToRGB(float h, float s, float v) => HSVToRGB(h, s, v, true);
        public static Color HSVToRGB(float h, float s, float v, bool hdr)
        {
            h = Mathf.Repeat(h, 1f) * 6f; int i = (int)h; float f = h - i, p = v * (1f - s), q = v * (1f - s * f), t = v * (1f - s * (1f - f));
            switch (i % 6) { case 0: return new Color(v, t, p); case 1: return new Color(q, v, p); case 2: return new Color(p, v, t); case 3: return new Color(p, q, v); case 4: return new Color(t, p, v); default: return new Color(v, p, q); }
        }
        public static Color operator +(Color x, Color y) => new Color(x.r + y.r, x.g + y.g, x.b + y.b, x.a + y.a);
        public static Color operator -(Color x, Color y) => new Color(x.r - y.r, x.g - y.g, x.b - y.b, x.a - y.a);
        public static Color operator *(Color x, Color y) => new Color(x.r * y.r, x.g * y.g, x.b * y.b, x.a * y.a);
        public static Color operator *(Color x, float d) => new Color(x.r * d, x.g * d, x.b * d, x.a * d);
        public static Color operator *(float d, Color x) => x * d;
        public static Color operator /(Color x, float d) => new Color(x.r / d, x.g / d, x.b / d, x.a / d);
        public static bool operator ==(Color x, Color y) => (Vector4)x == (Vector4)y;
        public static bool operator !=(Color x, Color y) => !(x == y);
        public static implicit operator Vector4(Color c) => new Vector4(c.r, c.g, c.b, c.a);
        public static implicit operator Color(Vector4 v) => new Color(v.x, v.y, v.z, v.w);
        public bool Equals(Color o) => r == o.r && g == o.g && b == o.b && a == o.a;
        public override bool Equals(object o) => o is Color c && Equals(c);
        public override int GetHashCode() => HashCode.Combine(r, g, b, a);
        public override string ToString() => "RGBA(" + r + ", " + g + ", " + b + ", " + a + ")";
    }

    [Serializable]
    public struct Color32 : IEquatable<Color32>
    {
        public byte r, g, b, a;
        public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        private static byte B(float v) => (byte)MathF.Round(Mathf.Clamp01(v) * 255f);
        public static implicit operator Color32(Color c) => new Color32(B(c.r), B(c.g), B(c.b), B(c.a));
        public static implicit operator Color(Color32 c) => new Color(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f);
        public static Color32 Lerp(Color32 a, Color32 b, float t) { t = Mathf.Clamp01(t); return new Color32((byte)(a.r + (b.r - a.r) * t), (byte)(a.g + (b.g - a.g) * t), (byte)(a.b + (b.b - a.b) * t), (byte)(a.a + (b.a - a.a) * t)); }
        public bool Equals(Color32 o) => r == o.r && g == o.g && b == o.b && a == o.a;
        public override bool Equals(object o) => o is Color32 c && Equals(c);
        public override int GetHashCode() => r | g << 8 | b << 16 | a << 24;
    }

    public static class ColorUtility
    {
        public static bool TryParseHtmlString(string s, out Color c)
        {
            c = Color.white; if (string.IsNullOrEmpty(s) || s[0] != '#') return false;
            string h = s.Substring(1); if (h.Length == 3) h = "" + h[0] + h[0] + h[1] + h[1] + h[2] + h[2];
            if (h.Length == 6) h += "FF"; if (h.Length != 8 || !uint.TryParse(h, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint v)) return false;
            c = new Color32((byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v); return true;
        }
        public static string ToHtmlStringRGB(Color c) { Color32 k = c; return k.r.ToString("X2") + k.g.ToString("X2") + k.b.ToString("X2"); }
        public static string ToHtmlStringRGBA(Color c) { Color32 k = c; return ToHtmlStringRGB(c) + k.a.ToString("X2"); }
    }

    public static class Random
    {
        private static System.Random s_R = new System.Random(12345);
        public static void InitState(int seed) { s_R = new System.Random(seed); }
        public static float value => (float)s_R.NextDouble();
        public static float Range(float a, float b) => a + (b - a) * value;
        public static int Range(int a, int b) => a >= b ? a : s_R.Next(a, b);
        public static Vector2 insideUnitCircle { get { float a = value * Mathf.PI * 2f, r = MathF.Sqrt(value); return new Vector2(MathF.Cos(a) * r, MathF.Sin(a) * r); } }
        public static Vector3 onUnitSphere { get { float z = Range(-1f, 1f), a = value * Mathf.PI * 2f, r = MathF.Sqrt(1f - z * z); return new Vector3(MathF.Cos(a) * r, MathF.Sin(a) * r, z); } }
        public static Vector3 insideUnitSphere => onUnitSphere * MathF.Pow(value, 1f / 3f);
        public static Quaternion rotation => Quaternion.Euler(Range(0f, 360f), Range(0f, 360f), Range(0f, 360f));
    }

    [Serializable]
    public struct Keyframe { public float time, value, inTangent, outTangent; public Keyframe(float t, float v) { time = t; value = v; inTangent = outTangent = 0f; } public Keyframe(float t, float v, float i, float o) { time = t; value = v; inTangent = i; outTangent = o; } }

    [Serializable]
    public class AnimationCurve
    {
        private Keyframe[] m_Keys;
        public AnimationCurve(params Keyframe[] keys) { m_Keys = keys; }
        public Keyframe[] keys { get => m_Keys; set => m_Keys = value; }
        public int length => m_Keys.Length;
        public static AnimationCurve Linear(float t0, float v0, float t1, float v1) { float k = (v1 - v0) / (t1 - t0); return new AnimationCurve(new Keyframe(t0, v0, k, k), new Keyframe(t1, v1, k, k)); }
        public static AnimationCurve EaseInOut(float t0, float v0, float t1, float v1) => new AnimationCurve(new Keyframe(t0, v0), new Keyframe(t1, v1));
        public float Evaluate(float t)
        {
            if (m_Keys.Length == 0) return 0f; if (t <= m_Keys[0].time) return m_Keys[0].value;
            for (int i = 1; i < m_Keys.Length; i++)
            {
                if (t > m_Keys[i].time) continue; Keyframe a = m_Keys[i - 1], b = m_Keys[i]; float d = b.time - a.time, s = (t - a.time) / d, s2 = s * s, s3 = s2 * s;
                return (2 * s3 - 3 * s2 + 1) * a.value + (s3 - 2 * s2 + s) * a.outTangent * d + (-2 * s3 + 3 * s2) * b.value + (s3 - s2) * b.inTangent * d;
            }
            return m_Keys[m_Keys.Length - 1].value;
        }
    }
}
