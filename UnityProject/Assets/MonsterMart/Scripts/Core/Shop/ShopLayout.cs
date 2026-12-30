using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    /// <summary>Повороты мебели на четверть оборота. 0 — лицом к ближней стене (к камере), 1 — к входу.</summary>
    public static class Turns
    {
        public static Vec2 Rotate(Vec2 v, int turn)
        {
            switch (((turn % 4) + 4) % 4)
            {
                case 1: return new Vec2(v.z, -v.x);
                case 2: return new Vec2(-v.x, -v.z);
                case 3: return new Vec2(-v.z, v.x);
                default: return v;
            }
        }

        public static bool Sideways(int turn) { return (turn & 1) == 1; }
    }

    public struct FloorRect
    {
        public float X0, Z0, X1, Z1;

        public FloorRect(float x0, float z0, float x1, float z1)
        {
            X0 = x0;
            Z0 = z0;
            X1 = x1;
            Z1 = z1;
        }

        public static FloorRect Around(Vec2 center, float width, float depth, int turn)
        {
            bool side = Turns.Sideways(turn);
            float hx = (side ? depth : width) * 0.5f, hz = (side ? width : depth) * 0.5f;
            return new FloorRect(center.x - hx, center.z - hz, center.x + hx, center.z + hz);
        }

        public bool Overlaps(FloorRect o, float gap)
        {
            return X0 < o.X1 + gap && o.X0 < X1 + gap && Z0 < o.Z1 + gap && o.Z0 < Z1 + gap;
        }

        public bool Contains(Vec2 p) { return p.x >= X0 && p.x <= X1 && p.z >= Z0 && p.z <= Z1; }
        public bool Inside(FloorRect o, float margin) { return X0 >= o.X0 + margin && Z0 >= o.Z0 + margin && X1 <= o.X1 - margin && Z1 <= o.Z1 - margin; }
        public Vec2 Center { get { return new Vec2((X0 + X1) * 0.5f, (Z0 + Z1) * 0.5f); } }
    }

    /// <summary>Место под полку: где стоит, куда повёрнута лицом и откуда покупатели берут товар.</summary>
    public sealed class ShelfPlace
    {
        public const float Width = 2f;
        public const float Depth = 0.7f;

        public Vec2 Center;
        public int Turn;
        public Vec2 Facing;
        public readonly Vec2[] Spots = new Vec2[2];

        public ShelfPlace(float x, float z, int turn)
        {
            Set(new Vec2(x, z), turn);
        }

        public void Set(Vec2 center, int turn)
        {
            Center = center;
            Turn = ((turn % 4) + 4) % 4;
            Facing = Turns.Rotate(new Vec2(0f, -1f), Turn);
            Vec2 side = Turns.Rotate(new Vec2(1f, 0f), Turn);
            Spots[0] = center + Facing * 0.9f - side * 0.5f;
            Spots[1] = center + Facing * 0.9f + side * 0.5f;
        }

        public FloorRect Body { get { return FloorRect.Around(Center, Width, Depth, Turn); } }
    }

    /// <summary>Касса: прилавок, место кассира и точки очереди.</summary>
    public sealed class CheckoutPlace
    {
        public const float Width = 2.4f;
        public const float Depth = 0.8f;
        public const int QueueLength = 6;

        public Vec2 Center;
        public int Turn;
        public Vec2 Cashier;
        /// <summary>Куда смотрит кассир — к покупателям.</summary>
        public Vec2 Facing;
        public readonly List<Vec2> Queue = new List<Vec2>(QueueLength);

        public CheckoutPlace(float x, float z, int turn)
        {
            Set(new Vec2(x, z), turn);
        }

        public void Set(Vec2 center, int turn)
        {
            Center = center;
            Turn = ((turn % 4) + 4) % 4;
            Facing = Turns.Rotate(new Vec2(0f, 1f), Turn);
            Cashier = center + Turns.Rotate(new Vec2(1.7f, 0f), Turn);
            Queue.Clear();
            for (int i = 0; i < QueueLength - 1; i++) Queue.Add(center + Turns.Rotate(new Vec2(-0.6f, 0.95f + 0.7f * i), Turn));
            Queue.Add(center + Turns.Rotate(new Vec2(-1.3f, 3.9f), Turn));
        }

        /// <summary>Прилавок вместе с местом кассира.</summary>
        public FloorRect Body
        {
            get { return FloorRect.Around(Center + Turns.Rotate(new Vec2(0.45f, 0f), Turn), Width + 0.9f, Depth, Turn); }
        }
    }

    public sealed class StoragePlace
    {
        public const float Size = 1.3f;

        public Vec2 Center;
        public int Turn;

        public StoragePlace(float x, float z)
        {
            Center = new Vec2(x, z);
        }

        /// <summary>Откуда сотрудники берут коробки.</summary>
        public Vec2 Access { get { return Center + Turns.Rotate(new Vec2(-0.95f, -0.95f), Turn); } }
        public FloorRect Body { get { return FloorRect.Around(Center, Size, Size, 0); } }
    }

    /// <summary>Часть здания: главный зал, второй этаж, подвал, павильон.</summary>
    public sealed class ShopZone
    {
        public string Id = "";
        public FloorRect Floor;
        public float Height;
        public int RequiredLevel = 1;
    }

    /// <summary>Проход между залами: арка или лестница. Высота меняется вдоль оси Z от Z0 к Z1.</summary>
    public sealed class ShopLink
    {
        public FloorRect Area;
        public float HeightAtStart;
        public float HeightAtEnd;

        public bool Stairs { get { return Math.Abs(HeightAtStart - HeightAtEnd) > 0.01f; } }
    }

    /// <summary>
    /// Планировка магазина. Главный зал занимает прямоугольник [0; Width] × [0; Depth]; стены стоят на дальних
    /// сторонах, вход — на ближней левой стороне (x = 0). С уровнем магазина зал растёт, затем добавляются
    /// второй этаж (за дальней стеной), подвал (перед ближней) и павильон (справа).
    /// </summary>
    public sealed class ShopLayout
    {
        public const int FloorLevel = 35;
        public const int BasementLevel = 50;
        public const int AnnexLevel = 60;
        public const float FloorHeight = 1.5f;
        public const float BasementHeight = -1.6f;
        private const float StairsFrom = 0.3f;
        private const float StairsTo = 1.5f;

        public float Width = 7f;
        public float Depth = 7f;
        public float DoorFrom = 2f;
        public float DoorTo = 3.2f;
        public StoragePlace Storage;
        public readonly List<ShelfPlace> Shelves = new List<ShelfPlace>();
        public readonly List<CheckoutPlace> Checkouts = new List<CheckoutPlace>();
        public readonly List<ShopZone> Zones = new List<ShopZone>();
        public readonly List<ShopLink> Links = new List<ShopLink>();
        public readonly List<Vec2> SpawnPoints = new List<Vec2>();

        public float DoorCenter { get { return (DoorFrom + DoorTo) * 0.5f; } }
        public Vec2 DoorOutside { get { return new Vec2(-0.9f, DoorCenter); } }
        public Vec2 EntryInside { get { return new Vec2(1f, DoorCenter + 0.25f); } }
        public Vec2 ExitInside { get { return new Vec2(1f, DoorCenter - 0.3f); } }
        /// <summary>Свободное место у входа: мебель сюда ставить нельзя.</summary>
        public FloorRect DoorArea { get { return new FloorRect(0f, DoorFrom - 0.2f, 1.9f, DoorTo + 0.2f); } }

        /// <summary>Номер размера здания. Меняется — значит, здание перестраивается.</summary>
        public static int StageOf(int level)
        {
            int[] steps = { 5, 10, 15, 20, 25, FloorLevel, BasementLevel, AnnexLevel, 75 };
            int stage = 0;
            for (int i = 0; i < steps.Length; i++) if (level >= steps[i]) stage = i + 1;
            return stage;
        }

        /// <summary>Уровни магазина, на которых здание становится больше.</summary>
        public static bool GrowsAt(int level) { return level > 1 && StageOf(level) != StageOf(level - 1); }

        public static ShopLayout Create(int level)
        {
            var l = new ShopLayout();
            int stage = StageOf(level);
            float[] widths = { 7f, 9f, 11f, 14f, 14f, 15f, 15f, 15f, 15f, 16f };
            float[] depths = { 7f, 8f, 10f, 11f, 12f, 12f, 12f, 12f, 12f, 13f };
            float w = l.Width = widths[stage], d = l.Depth = depths[stage];
            bool floor2 = level >= FloorLevel, basement = level >= BasementLevel, annex = level >= AnnexLevel;
            l.Storage = new StoragePlace(w - 0.75f, d - 0.75f);

            l.Zones.Add(new ShopZone { Id = "hall", Floor = new FloorRect(0f, 0f, w, d) });
            if (floor2)
            {
                l.Zones.Add(new ShopZone { Id = "floor2", Floor = new FloorRect(0f, d, w, d + 6f), Height = FloorHeight, RequiredLevel = FloorLevel });
                l.Links.Add(new ShopLink { Area = new FloorRect(StairsFrom, d - 2.6f, StairsTo, d + 0.3f), HeightAtStart = 0f, HeightAtEnd = FloorHeight });
            }
            if (basement)
            {
                l.Zones.Add(new ShopZone { Id = "basement", Floor = new FloorRect(0f, -7.5f, w, -0.6f), Height = BasementHeight, RequiredLevel = BasementLevel });
                l.Links.Add(new ShopLink { Area = new FloorRect(StairsFrom, -3.4f, StairsTo, 0.4f), HeightAtStart = BasementHeight, HeightAtEnd = 0f });
            }
            if (annex)
            {
                l.Zones.Add(new ShopZone { Id = "annex", Floor = new FloorRect(w, 0f, w + 8f, d), RequiredLevel = AnnexLevel });
                l.Links.Add(new ShopLink { Area = new FloorRect(w - 0.4f, 4.6f, w + 0.4f, 7f) });
            }

            PlaceShelves(l, stage, floor2, annex);
            if (floor2) foreach (float x in new[] { 2f, 5f, 8f, 11f }) l.Shelves.Add(new ShelfPlace(x, d + 5.5f, 0));
            if (basement) foreach (float x in new[] { 3.6f, 6.4f, 9.2f, 12f }) l.Shelves.Add(new ShelfPlace(x, -1.1f, 0));
            if (annex)
            {
                foreach (float z in new[] { 3.4f, 6.2f, 9f }) l.Shelves.Add(new ShelfPlace(w + 7.5f, z, 1));
                l.Shelves.Add(new ShelfPlace(w + 3.4f, d - 0.5f, 0));
            }

            l.Checkouts.Add(new CheckoutPlace(4.7f, 1f, 0));
            if (level >= 10) l.Checkouts.Add(new CheckoutPlace(8.05f, 1f, 0));
            if (level >= 20) l.Checkouts.Add(new CheckoutPlace(11.4f, 1f, 0));
            if (annex) l.Checkouts.Add(new CheckoutPlace(w + 3f, 1f, 0));

            float back = floor2 ? d + 6f : d, front = basement ? -7.5f : 0f;
            l.SpawnPoints.Add(new Vec2(-1.4f, Math.Max(13.5f, back + 4.5f)));
            l.SpawnPoints.Add(new Vec2(-1.4f, Math.Min(-9.5f, front - 4f)));
            return l;
        }

        /// <summary>Места полок в главном зале. Порядок важен: по нему полки покупаются.</summary>
        private static void PlaceShelves(ShopLayout l, int stage, bool stairs, bool annex)
        {
            float back = l.Depth - 0.5f, right = l.Width - 0.5f;
            float[] b, r;
            switch (stage)
            {
                case 0: b = new[] { 4.1f, 1.6f }; r = new[] { 3.6f }; break;
                case 1: b = new[] { 4.1f, 1.6f, 6.5f }; r = new[] { 3.3f, 5.4f }; break;
                case 2: b = new[] { 4f, 1.6f, 6.3f, 8.5f }; r = new[] { 3.2f, 5.4f, 7.5f }; break;
                case 3: b = new[] { 4.1f, 1.6f, 6.6f, 9.1f }; r = new[] { 3.3f, 5.7f, 8.1f }; break;
                case 4: b = new[] { 4.1f, 1.6f, 6.6f, 9.1f }; r = new[] { 3.4f, 6f, 8.6f }; break;
                default:
                    b = stairs ? new[] { 5.3f, 3.1f, 7.5f, 9.6f, 11.6f } : new[] { 4.1f, 1.6f, 6.6f, 9.1f, 11.5f };
                    r = annex ? new[] { 3.3f, 8.4f } : new[] { 3.4f, 6f, 8.6f };
                    break;
            }
            l.Shelves.Add(new ShelfPlace(b[0], back, 0));
            l.Shelves.Add(new ShelfPlace(b[1], back, 0));
            l.Shelves.Add(new ShelfPlace(right, r[0], 1));
            if (stage < 1) return;
            l.Shelves.Add(new ShelfPlace(b[2], back, 0));
            l.Shelves.Add(new ShelfPlace(right, r[1], 1));
            if (stage < 2) return;
            l.Shelves.Add(new ShelfPlace(b[3], back, 0));
            float row = stage >= 5 ? 7.4f : 7.1f;
            // Третья полка у правой стены уступает место проходу в павильон и переезжает в середину зала.
            l.Shelves.Add(r.Length > 2 ? new ShelfPlace(right, r[2], 1) : new ShelfPlace(9.3f, row, 0));
            if (stage < 3) return;
            l.Shelves.Add(new ShelfPlace(3.6f, row, 0));
            l.Shelves.Add(new ShelfPlace(6.4f, row, 0));
            if (stage < 4) return;
            l.Shelves.Add(new ShelfPlace(3.6f, row + 0.75f, 2));
            l.Shelves.Add(new ShelfPlace(6.4f, row + 0.75f, 2));
            if (stage < 5) return;
            l.Shelves.Add(new ShelfPlace(b[4], back, 0));
        }

        public ShopZone ZoneAt(Vec2 p)
        {
            for (int i = 0; i < Zones.Count; i++) if (Zones[i].Floor.Contains(p)) return Zones[i];
            return null;
        }

        /// <summary>Высота пола: на лестницах меняется плавно.</summary>
        public float HeightAt(Vec2 p)
        {
            for (int i = 0; i < Links.Count; i++)
            {
                ShopLink link = Links[i];
                if (!link.Stairs || !link.Area.Contains(p)) continue;
                float t = (p.z - link.Area.Z0) / (link.Area.Z1 - link.Area.Z0);
                return link.HeightAtStart + (link.HeightAtEnd - link.HeightAtStart) * t;
            }
            ShopZone zone = ZoneAt(p);
            return zone == null ? 0f : zone.Height;
        }

        /// <summary>Границы всего здания вместе с этажами.</summary>
        public FloorRect Bounds
        {
            get
            {
                FloorRect b = Zones[0].Floor;
                for (int i = 1; i < Zones.Count; i++)
                {
                    FloorRect f = Zones[i].Floor;
                    b = new FloorRect(Math.Min(b.X0, f.X0), Math.Min(b.Z0, f.Z0), Math.Max(b.X1, f.X1), Math.Max(b.Z1, f.Z1));
                }
                return b;
            }
        }
    }
}
