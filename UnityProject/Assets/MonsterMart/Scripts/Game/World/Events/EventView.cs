using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>
    /// Как события выглядят в магазине: портал, летающая тарелка, чёрная дыра, дождь кристаллов, невесомость,
    /// гирлянды фестиваля. Свет и цвет воздуха события смешиваются с обычными плавно.
    /// </summary>
    public sealed class EventView
    {
        private sealed class PickupItem { public Pickup Pickup; public ModelInstance Model, Inside; }

        private readonly GameSimulation _game;
        private readonly ObjectPoolManager _pool;
        private readonly Flights _flights;
        private readonly StorageView _storage;
        private readonly Transform _root;
        private readonly List<PickupItem> _pickups = new List<PickupItem>();
        private ModelInstance _portal, _saucer, _hole, _dragon;
        private GameObject _garland;
        private string _garlandKey;
        private float _time, _portalSize, _saucerIn, _holeSize, _dragonTime = 4f, _spark, _festival, _coins, _saucerDrop;
        private Vector3 _saucerPoint;

        public readonly GiantView Giant;

        /// <summary>Насколько событие изменило свет: 0…1.</summary>
        public float Mood { get; private set; }
        public WorldPalette Palette { get; private set; }

        public EventView(GameSimulation game, Transform parent, ObjectPoolManager pool, Flights flights, StorageView storage)
        {
            _game = game;
            _pool = pool;
            _flights = flights;
            _storage = storage;
            _root = new GameObject("Events").transform;
            _root.SetParent(parent, false);
            Giant = new GiantView(game, _root);
            Palette = WorldLook.Of(1);
            game.Events.PickupSpawned += Add;
            game.Events.PickupGone += Gone;
            game.Events.CargoDropped += units => _saucerDrop = 1f;
            foreach (Pickup p in game.Events.Pickups) Add(p);
        }

        // ---------- то, что ловит игрок ----------

        private void Add(Pickup p)
        {
            var item = new PickupItem { Pickup = p };
            if (p.Kind == PickupKind.Crystal) item.Model = _pool.TakeModel("crystal", _root);
            else
            {
                item.Model = _pool.TakeModel("bubble_big", _root);
                if (p.Product != null) item.Inside = _pool.TakeModel(ModelLibrary.ProductModel(p.Product.Def.id), _root);
            }
            _pickups.Add(item);
        }

        private void Gone(Pickup p, bool caught)
        {
            for (int i = 0; i < _pickups.Count; i++)
            {
                if (_pickups[i].Pickup != p) continue;
                Vector3 at = _pickups[i].Model.Transform.position;
                _pool.Return(_pickups[i].Model);
                if (_pickups[i].Inside != null) _pool.Return(_pickups[i].Inside);
                _pickups.RemoveAt(i);
                if (!caught) { FxSystem.Dust(at, 3, 0.15f); return; }
                if (p.Kind == PickupKind.Crystal) { FxSystem.Crystals(at, 3); AudioManager.PlayVaried("crystal", 0.7f, 0.12f); }
                else { FxSystem.Emote(at, FxSprite.Bubble, 5); FxSystem.Coins(at, 4); AudioManager.PlayVaried("pop", 0.9f, 0.12f); }
                Haptics.Light();
                return;
            }
        }

        public bool Touch(Ray ray)
        {
            PickupItem best = null;
            float near = float.MaxValue;
            foreach (PickupItem item in _pickups)
            {
                float d = WorldMath.Hit(ray, item.Model.Transform.position, Vector3.one * (item.Pickup.Kind == PickupKind.Crystal ? 0.42f : 0.55f));
                if (d < 0f || d >= near) continue;
                near = d;
                best = item;
            }
            return best != null && _game.Events.Catch(best.Pickup.Id);
        }

        private void TickPickups(GroundMarks marks)
        {
            ShopLayout layout = _game.Building.Layout;
            foreach (PickupItem item in _pickups)
            {
                Pickup p = item.Pickup;
                float floor = layout.HeightAt(p.Position), blink = p.TimeLeft < 3f ? 0.8f + 0.2f * Mathf.Sin(p.TimeLeft * 14f) : 1f;
                Vector3 at;
                if (p.Kind == PickupKind.Crystal)
                {
                    float fall = Mathf.Max(0f, 1f - p.Age / 0.9f), hop = p.Age > 0.9f ? Mathf.Abs(Mathf.Sin((p.Age - 0.9f) * 7f)) * Mathf.Exp(-(p.Age - 0.9f) * 3f) * 0.5f : 0f;
                    at = WorldMath.At(p.Position, floor + 0.30f + fall * fall * 7f + hop + Mathf.Sin(p.Age * 2.6f) * 0.04f);
                    item.Model.Transform.localRotation = Quaternion.Euler(0f, p.Age * 130f, 0f);
                    item.Model.Transform.localScale = Vector3.one * (0.62f * blink);
                }
                else
                {
                    float grow = Mathf.Min(1f, p.Age * 2.5f);
                    at = WorldMath.At(p.Position, floor + 1.05f + Mathf.Sin(p.Age * 1.4f + p.Id) * 0.28f) + new Vector3(Mathf.Sin(p.Age * 0.9f + p.Id) * 0.3f, 0f, Mathf.Cos(p.Age * 0.7f + p.Id) * 0.3f);
                    float wobble = Mathf.Sin(p.Age * 5f) * 0.04f;
                    item.Model.Transform.localScale = new Vector3(1f + wobble, 1f - wobble, 1f + wobble) * (grow * blink);
                    if (item.Inside != null)
                    {
                        item.Inside.Transform.position = at + Vector3.down * 0.16f;
                        item.Inside.Transform.localRotation = Quaternion.Euler(p.Age * 30f, p.Age * 50f, 0f);
                        item.Inside.Transform.localScale = Vector3.one * (1.1f * grow);
                    }
                }
                item.Model.Transform.position = at;
                marks.Shadow(at, 0.28f, at.y - floor - 0.2f, floor);
            }
        }

        // ---------- большие предметы ----------

        private static ModelInstance Take(ref ModelInstance model, ObjectPoolManager pool, string name, Transform root)
        {
            if (model == null) model = pool.TakeModel(name, root);
            return model;
        }

        private void Drop(ref ModelInstance model)
        {
            if (model == null) return;
            _pool.Return(model);
            model = null;
        }

        private void TickPortal(float dt)
        {
            bool on = _game.Events.Is(EventManager.PortalId);
            _portalSize = Mathf.MoveTowards(_portalSize, on ? 1f : 0f, dt * 1.6f);
            if (_portalSize <= 0f) { Drop(ref _portal); return; }
            Take(ref _portal, _pool, "portal", _root);
            Vec2 p = _game.Events.PortalPoint;
            Vector3 at = WorldMath.At(p, _game.Building.Layout.HeightAt(p));
            float s = Tween.Evaluate(Ease.OutBack, _portalSize);
            _portal.Transform.position = at;
            _portal.Transform.localRotation = Quaternion.Euler(0f, 215f, 0f);
            _portal.Transform.localScale = new Vector3(s, s, s);
            Spin(_portal, "spin", 90f);
            Spin(_portal, "spin2", -60f);
            if (Spark(dt, 0.09f)) FxSystem.Sparkle(at + Vector3.up * 1.1f, new Color32(196, 120, 255, 255), 2, 0.7f);
        }

        private void Spin(ModelInstance model, string bone, float speed)
        {
            Transform t = model.Bone(bone);
            if (t != null) t.localRotation = Quaternion.Euler(0f, 0f, _time * speed);
        }

        private bool Spark(float dt, float every)
        {
            _spark -= dt;
            if (_spark > 0f) return false;
            _spark = every;
            return true;
        }

        private void TickSaucer(float dt, GroundMarks marks)
        {
            ShopEvent e = _game.Events.Get(EventManager.SpaceDelivery);
            _saucerIn = Mathf.MoveTowards(_saucerIn, e != null && e.TimeLeft > 2.2f ? 1f : 0f, dt / 2.2f);
            if (_saucerIn <= 0f && e == null) { Drop(ref _saucer); return; }
            Take(ref _saucer, _pool, "saucer", _root);
            ShopPlan plan = Plan;
            _saucerPoint = new Vector3(plan.Width * 0.5f, 0f, plan.Front - 3.4f);
            float k = 1f - Mathf.Pow(1f - _saucerIn, 3f);
            Vector3 hover = _saucerPoint + Vector3.up * (2.1f + Mathf.Sin(_time * 1.8f) * 0.10f), far = hover + new Vector3(9f, 11f, 5f);
            _saucer.Transform.position = Vector3.Lerp(far, hover, k);
            _saucer.Transform.localRotation = Quaternion.Euler((1f - k) * 22f + Mathf.Sin(_time * 2.3f) * 2f, 0f, Mathf.Cos(_time * 1.9f) * 2.5f);
            Transform ring = _saucer.Bone("spin");
            if (ring != null) ring.localRotation = Quaternion.Euler(0f, _time * 80f, 0f);
            Transform beam = _saucer.Bone("beam");
            if (beam != null)
            {
                float open = _saucerIn >= 1f ? 0.86f + 0.14f * Mathf.Sin(_time * 6f) : 0.001f;
                beam.localScale = new Vector3(open, _saucerIn >= 1f ? 1f : 0.001f, open);
            }
            marks.Shadow(_saucer.Transform.position, 1.5f, _saucer.Transform.position.y * 0.4f);
            _saucerDrop = Mathf.Max(0f, _saucerDrop - dt);
            if (_saucerDrop > 0f && Spark(dt, 0.18f))
            {
                // Коробки из луча по очереди летят на склад.
                Vector3 from = _saucerPoint + Vector3.up * 1.2f;
                _flights.Launch("box", from, _storage.Top, 1.1f, 3.2f, 0.5f, 0.8f, () =>
                {
                    _storage.Bump();
                    AudioManager.PlayRare("box", 0.1f, 0.6f);
                });
                AudioManager.PlayRare("drone", 0.5f, 0.4f);
            }
        }

        private void TickHole(float dt)
        {
            bool on = _game.Events.Is(EventManager.BlackHole);
            _holeSize = Mathf.MoveTowards(_holeSize, on ? 1f : 0f, dt * 0.9f);
            if (_holeSize <= 0f) { Drop(ref _hole); return; }
            Take(ref _hole, _pool, "black_hole", _root);
            ShopPlan plan = Plan;
            Vector3 at = new Vector3(plan.Width * 0.5f, 2.35f + Mathf.Sin(_time * 1.4f) * 0.08f, plan.Depth * 0.55f);
            float s = Tween.Evaluate(Ease.OutBack, _holeSize) * (1f + Mathf.Sin(_time * 3f) * 0.03f);
            _hole.Transform.position = at;
            _hole.Transform.localScale = Vector3.one * s;
            Transform disk = _hole.Bone("spin");
            if (disk != null) disk.localRotation = Quaternion.Euler(24f, 0f, -14f) * Quaternion.Euler(0f, _time * 120f, 0f);
            if (!Spark(dt, 0.05f)) return;
            // Искры со всего зала втягиваются в дыру.
            Vector3 dir = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
            Vector3 from = at + dir * Random.Range(1.6f, 2.8f) + Vector3.up * Random.Range(-1.4f, 0.6f);
            FxSystem.Pull(from, at, new Color32(190, 130, 255, 255), 0.7f);
        }

        private void TickDragon(float dt, GroundMarks marks)
        {
            bool on = _game.Events.Is(EventManager.DragonDay);
            if (!on && _dragon == null) return;
            _dragonTime -= dt;
            const float Pass = 5f;
            if (_dragon == null)
            {
                if (_dragonTime > 0f) return;
                _dragon = _pool.TakeModel("dragon_flying", _root);
                _dragonTime = Pass;
                AudioManager.PlayRare("voice_dragon", 1f, 0.7f);
            }
            float k = 1f - _dragonTime / Pass;
            ShopPlan plan = Plan;
            Vector3 from = new Vector3(-9f, 6.5f, plan.Back + 7f), to = new Vector3(plan.Right + 9f, 7.4f, plan.Front - 6f);
            Vector3 p = Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * -1.4f;
            _dragon.Transform.position = p;
            _dragon.Transform.rotation = Quaternion.LookRotation(to - from) * Quaternion.Euler(0f, 0f, Mathf.Sin(_time * 1.4f) * 8f);
            Transform r = _dragon.Bone("wingR"), l = _dragon.Bone("wingL");
            float beat = Mathf.Sin(_time * 5.5f) * 34f;
            if (r != null) r.localRotation = Quaternion.Euler(0f, 0f, beat);
            if (l != null) l.localRotation = Quaternion.Euler(0f, 0f, -beat);
            if (Spark(dt, 0.05f)) FxSystem.Sparkle(_dragon.Socket("mouth"), new Color32(255, 150, 60, 255), 2, 0.2f);
            marks.Shadow(p, 2.2f, 1.2f);
            if (_dragonTime > 0f) return;
            Drop(ref _dragon);
            _dragonTime = Random.Range(5f, 9f);
        }

        private void TickFestival(float dt)
        {
            bool on = _game.Events.Is(EventManager.Festival);
            _festival = Mathf.MoveTowards(_festival, on ? 1f : 0f, dt);
            if (_festival <= 0f)
            {
                if (_garland != null) { Object.Destroy(_garland); _garland = null; }
                return;
            }
            string key = Plan.Right + "/" + Plan.Back;
            if (_garland == null || key != _garlandKey)
            {
                if (_garland != null) Object.Destroy(_garland);
                _garland = GarlandBuilder.Build(Plan, _root);
                _garlandKey = key;
            }
            _garland.transform.localScale = new Vector3(1f, Mathf.Lerp(1.6f, 1f, Tween.Evaluate(Ease.OutBack, _festival)), 1f);
            _coins -= dt;
            if (_coins > 0f) return;
            _coins = Random.Range(1.2f, 2.4f);
            FxSystem.Confetti(new Vector3(Random.Range(1f, Plan.Width - 1f), 2.6f, Random.Range(1f, Plan.Depth - 1f)), 18);
        }

        private void TickAir(float dt)
        {
            EventManager events = _game.Events;
            ShopPlan plan = Plan;
            if (events.Is(EventManager.GoldenMinute) && Spark(dt, 0.10f))
                FxSystem.CoinRain(new Vector3(Random.Range(0.5f, plan.Width - 0.5f), 4.2f, Random.Range(0.5f, plan.Depth - 0.5f)));
            else if (events.Is(EventManager.Gravity) && Spark(dt, 0.12f))
                FxSystem.GoldDust(new Vector3(Random.Range(0.4f, plan.Width - 0.4f), 0.1f, Random.Range(0.3f, plan.Depth - 0.4f)));
            else if (events.Is(EventManager.Zombies) && Spark(dt, 0.35f))
                FxSystem.Mist(new Vector3(Random.Range(-2.2f, 1.5f), 0.2f, Random.Range(-2f, plan.Depth)), new Color32(110, 220, 90, 90));
            else if (events.Is(EventManager.Reverse) && Spark(dt, 0.3f))
                FxSystem.Sparkle(new Vector3(Random.Range(0.5f, plan.Width), 1.2f, Random.Range(0.5f, plan.Depth)), new Color32(120, 230, 255, 255), 2, 0.5f);
            else if (events.Is(EventManager.Riot) && Spark(dt, 0.8f))
                AudioManager.PlayRare("byte_alert", 2.4f, 0.25f);
        }

        public ShopPlan Plan;

        public void Tick(float dt, GroundMarks marks)
        {
            _time += dt;
            TickPickups(marks);
            TickPortal(dt);
            TickSaucer(dt, marks);
            TickHole(dt);
            TickDragon(dt, marks);
            TickFestival(dt);
            TickAir(dt);
            Giant.Plan = Plan;
            Giant.Tick(dt, marks);
            WorldPalette palette;
            bool any = PaletteNow(out palette);
            if (any) Palette = Mood <= 0.01f ? palette : WorldPalette.Lerp(Palette, palette, 1f - Mathf.Exp(-dt * 3f));
            Mood = Mathf.MoveTowards(Mood, any ? 1f : 0f, dt * 0.9f);
        }

        /// <summary>Свет текущего события. false — событий, меняющих свет, нет.</summary>
        private bool PaletteNow(out WorldPalette p)
        {
            EventManager e = _game.Events;
            p = WorldLook.Of(_game.Worlds.Current);
            float beat = 0.5f + 0.5f * Mathf.Sin(_time * 5f);
            if (e.Is(EventManager.Riot)) return Mix(ref p, new Color(0.95f, 0.30f, 0.34f), 0.25f + 0.35f * beat, 0.92f);
            if (e.Is(EventManager.NightSale)) return Mix(ref p, new Color(0.34f, 0.36f, 0.92f), 0.55f, 0.72f);
            if (e.Is(EventManager.BlackHole)) return Mix(ref p, new Color(0.46f, 0.24f, 0.86f), 0.5f, 0.78f);
            if (e.Is(EventManager.DragonDay)) return Mix(ref p, new Color(1f, 0.46f, 0.26f), 0.38f, 1.02f);
            if (e.Is(EventManager.Zombies)) return Mix(ref p, new Color(0.45f, 0.95f, 0.42f), 0.34f, 0.92f);
            if (e.Is(EventManager.GoldenMinute)) return Mix(ref p, new Color(1.1f, 0.82f, 0.34f), 0.42f, 1.10f);
            if (e.Is(EventManager.Reverse)) return Mix(ref p, new Color(0.30f, 0.95f, 0.98f), 0.40f, 1f);
            if (e.Is(EventManager.Gravity)) return Mix(ref p, new Color(0.40f, 0.80f, 1f), 0.30f, 1f);
            if (e.Is(EventManager.PortalId)) return Mix(ref p, new Color(0.76f, 0.40f, 1f), 0.30f, 0.98f);
            if (e.Is(EventManager.CrystalRain)) return Mix(ref p, new Color(0.88f, 0.62f, 1f), 0.30f, 1.04f);
            if (e.Is(EventManager.Festival)) return Mix(ref p, Color.HSVToRGB(Mathf.Repeat(_time * 0.12f, 1f), 0.45f, 1f), 0.30f, 1.04f);
            if (e.Is(EventManager.SpaceDelivery)) return Mix(ref p, new Color(0.45f, 0.98f, 0.82f), 0.18f, 0.98f);
            return false;
        }

        private static bool Mix(ref WorldPalette p, Color c, float k, float level)
        {
            p.Sky = Color.Lerp(p.Sky, c, k) * level;
            p.Ground = Color.Lerp(p.Ground, c * 0.5f, k) * level;
            p.Key = Color.Lerp(p.Key, c * 0.8f, k) * level;
            p.Rim = Color.Lerp(p.Rim, c, Mathf.Min(1f, k * 1.4f));
            p.Back = Color.Lerp(p.Back, new Color(c.r * 0.16f, c.g * 0.13f, c.b * 0.18f, 1f), k);
            return true;
        }
    }
}
