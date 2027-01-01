using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>
    /// Где у здания вывеска, лампы и свет, куда смотрит камера и насколько отодвинут город.
    /// Всё это зависит от размера магазина и пересчитывается вместе с планировкой.
    /// </summary>
    public sealed class ShopPlan
    {
        public struct LampSpot
        {
            public Vector3 Position;
            public int Yaw;
        }

        public readonly ShopLayout Layout;
        public readonly float Width, Depth, Right, Back, Front;
        public readonly float Upper;
        public readonly Vector3 Sign;
        public readonly List<LampSpot> Lamps = new List<LampSpot>();
        public readonly Vector3 LightA, LightB;
        public readonly float LightRadius;
        public readonly Vector2 Home;
        public readonly float HomeWidth, MaxWidth;
        public readonly Vector2 ClampMin, ClampMax;
        /// <summary>Насколько дальние дома отодвинуты от мест, рассчитанных на гараж.</summary>
        public readonly Vector3 CityShift;
        public readonly float FogStart, FogEnd;
        /// <summary>Место VIP-зоны: площадка перед магазином, в стороне от входа и дороги.</summary>
        public readonly Vector3 Lounge;
        public ShopPlan(ShopLayout layout)
        {
            Layout = layout;
            Width = layout.Width;
            Depth = layout.Depth;
            FloorRect all = layout.Bounds;
            Right = all.X1;
            Back = all.Z1;
            Front = all.Z0;
            bool two = Back > Depth + 0.1f, annex = Right > Width + 0.1f;
            Upper = two ? ShopLayout.FloorHeight : 0f;
            Sign = new Vector3(Width * 0.5f, Upper + RoomBuilder.WallHeight, Back);

            if (Width < 7.5f)
            {
                Lamps.Add(new LampSpot { Position = new Vector3(1.55f, 2.56f, 7f) });
                Lamps.Add(new LampSpot { Position = new Vector3(5.05f, 2.56f, 7f) });
                Lamps.Add(new LampSpot { Position = new Vector3(7f, 2.56f, 4.85f), Yaw = 90 });
                Lamps.Add(new LampSpot { Position = new Vector3(7f, 2.56f, 1.75f), Yaw = 90 });
            }
            else
            {
                int n = Mathf.Max(2, Mathf.RoundToInt(Width / 3.6f));
                for (int i = 0; i < n; i++) Lamps.Add(new LampSpot { Position = new Vector3(Width * (i + 0.5f) / n, Upper + 2.62f, Back) });
                n = Mathf.Max(2, Mathf.RoundToInt(Depth / 3.8f));
                for (int i = 0; i < n; i++) Lamps.Add(new LampSpot { Position = new Vector3(Right, 2.62f, Depth * (i + 0.5f) / n), Yaw = 90 });
                if (two) Lamps.Add(new LampSpot { Position = new Vector3(Width, Upper + 2.62f, (Depth + Back) * 0.5f), Yaw = 90 });
                if (annex) for (int i = 0; i < 2; i++) Lamps.Add(new LampSpot { Position = new Vector3(Width + 2f + i * 4f, 2.62f, Depth) });
            }

            float size = (Width + Depth) / 14f;
            LightA = new Vector3(Width * 0.43f, 2.25f + (size - 1f) * 0.5f, Depth * 0.80f);
            LightB = new Vector3(Width * 0.81f, 2.25f + (size - 1f) * 0.5f, Depth * 0.44f);
            LightRadius = 5.6f * Mathf.Lerp(1f, size, 0.9f);

            float wide = (Width + Depth) * 0.7214f;
            HomeWidth = Mathf.Min(wide, 14.2f);
            // Большой магазин целиком не помещается: дома камера видит вход, кассы и ближние полки.
            float k = wide > HomeWidth ? HomeWidth / wide : 1f;
            Home = new Vector2(Width * 0.4786f * Mathf.Lerp(1f, k, 0.35f), Depth * 0.4786f * Mathf.Lerp(1f, k, 0.15f));
            MaxWidth = Mathf.Max(15f, (Right + Back - Front) * 0.72f + 1.5f);
            ClampMin = new Vector2(-2.5f, Mathf.Min(-2.5f, Front + 2f));
            ClampMax = new Vector2(Right + 1.5f, Back + 1.5f);
            CityShift = new Vector3(Right - 7f, 0f, Back - 7f);
            // Перед магазином; за спуском в подвал — ближе к улице, чтобы зона была видна и без движения камеры.
            Lounge = new Vector3(Front < -1f ? 2.3f : Mathf.Clamp(Width * 0.62f, 3.9f, Width - 1.9f), -0.02f, Front - 2.1f);
            float span = Mathf.Max(0f, Right - 7f + Back - 7f + Mathf.Max(0f, -Front) * 0.6f);
            FogStart = 9f + span * 0.62f;
            FogEnd = 19f + span * 0.72f;
        }

        public Vector2 FogCentre { get { return new Vector2(Right * 0.5f, (Back + Front) * 0.5f); } }

        /// <summary>Точка пола с учётом лестниц и этажей.</summary>
        public Vector3 Ground(Vec2 p, float above = 0f) { return new Vector3(p.x, Layout.HeightAt(p) + above, p.z); }
    }
}
