using System;

namespace MonsterMart.Core
{
    /// <summary>Точка на полу магазина: X — вправо-вверх по экрану, Z — влево-вверх (оси мира Unity X и Z).</summary>
    [Serializable]
    public struct Vec2 : IEquatable<Vec2>
    {
        public float x;
        public float z;

        public Vec2(float x, float z)
        {
            this.x = x;
            this.z = z;
        }

        public static readonly Vec2 Zero = new Vec2(0f, 0f);

        public float Length { get { return (float)Math.Sqrt(x * x + z * z); } }
        public float LengthSquared { get { return x * x + z * z; } }

        public Vec2 Normalized
        {
            get
            {
                float len = Length;
                return len < 1e-6f ? Zero : new Vec2(x / len, z / len);
            }
        }

        public static Vec2 operator +(Vec2 a, Vec2 b) { return new Vec2(a.x + b.x, a.z + b.z); }
        public static Vec2 operator -(Vec2 a, Vec2 b) { return new Vec2(a.x - b.x, a.z - b.z); }
        public static Vec2 operator *(Vec2 a, float k) { return new Vec2(a.x * k, a.z * k); }

        public static float Distance(Vec2 a, Vec2 b) { return (a - b).Length; }
        public static float Dot(Vec2 a, Vec2 b) { return a.x * b.x + a.z * b.z; }
        public static Vec2 Lerp(Vec2 a, Vec2 b, float t) { return a + (b - a) * t; }

        public bool Equals(Vec2 other) { return x == other.x && z == other.z; }
        public override bool Equals(object obj) { return obj is Vec2 && Equals((Vec2)obj); }
        public override int GetHashCode() { unchecked { return (x.GetHashCode() * 397) ^ z.GetHashCode(); } }
        public override string ToString() { return "(" + x.ToString("0.00") + "; " + z.ToString("0.00") + ")"; }
    }
}
