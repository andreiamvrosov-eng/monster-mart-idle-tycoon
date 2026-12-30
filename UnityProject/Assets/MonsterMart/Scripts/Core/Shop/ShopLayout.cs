using System.Collections.Generic;

namespace MonsterMart.Core
{
    /// <summary>Место под полку: где стоит, куда повёрнута лицом и откуда покупатели берут товар.</summary>
    public sealed class ShelfPlace
    {
        public Vec2 Center;
        public Vec2 Facing;
        public float Width = 2f;
        public float Depth = 0.7f;
        public Vec2[] Spots;
    }

    /// <summary>
    /// Планировка магазина. Пол занимает прямоугольник [0; Width] × [0; Depth]; стены стоят на дальних
    /// сторонах (x = Width и z = Depth), вход — на ближней левой стороне (x = 0).
    /// </summary>
    public sealed class ShopLayout
    {
        public float Width = 7f;
        public float Depth = 7f;

        public float DoorFrom = 2f;
        public float DoorTo = 3.2f;

        public Vec2 CounterCenter = new Vec2(4.7f, 1f);
        public float CounterWidth = 2.4f;
        public float CounterDepth = 0.8f;
        public Vec2 CashierPosition = new Vec2(6.4f, 1f);

        public Vec2 StorageCenter = new Vec2(6.25f, 6.25f);
        public float StorageSize = 1.3f;

        public readonly List<ShelfPlace> Shelves = new List<ShelfPlace>();
        public readonly List<Vec2> Queue = new List<Vec2>();
        public readonly List<Vec2> SpawnPoints = new List<Vec2>();

        public float DoorCenter { get { return (DoorFrom + DoorTo) * 0.5f; } }
        public Vec2 DoorOutside { get { return new Vec2(-0.9f, DoorCenter); } }
        public Vec2 EntryInside { get { return new Vec2(1f, DoorCenter + 0.25f); } }
        public Vec2 ExitInside { get { return new Vec2(1f, DoorCenter - 0.3f); } }

        public static ShopLayout CreateGarage()
        {
            var l = new ShopLayout();
            l.Shelves.Add(new ShelfPlace
            {
                Center = new Vec2(4.1f, 6.5f), Facing = new Vec2(0f, -1f),
                Spots = new[] { new Vec2(3.6f, 5.6f), new Vec2(4.6f, 5.6f) }
            });
            l.Shelves.Add(new ShelfPlace
            {
                Center = new Vec2(1.6f, 6.5f), Facing = new Vec2(0f, -1f),
                Spots = new[] { new Vec2(2.1f, 5.6f), new Vec2(1.1f, 5.6f) }
            });
            l.Shelves.Add(new ShelfPlace
            {
                Center = new Vec2(6.5f, 3.6f), Facing = new Vec2(-1f, 0f),
                Spots = new[] { new Vec2(5.6f, 4.1f), new Vec2(5.6f, 3.1f) }
            });

            for (int i = 0; i < 5; i++) l.Queue.Add(new Vec2(4.1f, 1.95f + 0.7f * i));
            l.Queue.Add(new Vec2(3.4f, 4.9f));

            l.SpawnPoints.Add(new Vec2(-1.4f, 13.5f));
            l.SpawnPoints.Add(new Vec2(-1.4f, -9.5f));
            return l;
        }
    }
}
