using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>
    /// Улица, двор и пейзаж вокруг магазина. У каждого мира своя дорога и свои окрестности.
    /// Некоторые предметы живые и отзываются на касание.
    /// </summary>
    public sealed class StreetView
    {
        private readonly GameSimulation _game;
        private readonly Transform _root;
        private readonly Prop _plant, _trash, _lamp, _lampFar, _lampBack, _hydrant, _bench, _stop;
        private ModelInstance _road;
        private GameObject _yard, _scenery;
        private string _shown;
        private float _time, _peek, _peekTarget, _peekAt = 6f, _snap, _ring;

        /// <summary>Машины на дороге и автобус.</summary>
        public readonly TrafficView Traffic;
        /// <summary>Игрок коснулся знака остановки: хочет знать, скоро ли автобус.</summary>
        public event System.Action StopTouched;

        public StreetView(GameSimulation game, GameSettings settings, ObjectPoolManager pool, Transform parent)
        {
            _game = game;
            _root = new GameObject("Street").transform;
            _root.SetParent(parent, false);
            _lamp = Place("street_lamp", new Vector3(-2.62f, 0f, 5.6f), 0);
            _lampFar = Place("street_lamp", new Vector3(-2.62f, 0f, -3.6f), 0);
            _lampBack = Place("street_lamp", new Vector3(-2.62f, 0f, 14.8f), 0);
            _bench = Place("bench", new Vector3(-0.55f, 0f, 5.6f), 270);
            _trash = Place("trash", new Vector3(-0.62f, 0f, 7.0f), 0);
            _hydrant = Place("hydrant", new Vector3(-2.55f, 0f, 0.55f), 0);
            _plant = Place("plant", new Vector3(-0.58f, 0f, 1.05f), 0);
            _stop = Place("bus_stop", new Vector3(-2.72f, 0f, -2.5f), 225);
            Traffic = new TrafficView(game, settings, pool, _root);
        }

        private Prop Place(string model, Vector3 at, int yaw)
        {
            var prop = new Prop(model, _root, at, yaw);
            prop.Show(model);
            return prop;
        }

        /// <summary>Подогнать двор и пейзаж под размер здания и мир.</summary>
        public void Fit(ShopPlan plan)
        {
            int world = _game.Worlds.Current;
            string key = plan.Right + "/" + plan.Back + "/" + plan.Front + "/" + world;
            if (key == _shown) return;
            _shown = key;
            string id = _game.Worlds.Definition.id;
            if (_road != null) Object.Destroy(_road.Root);
            if (_yard != null) Object.Destroy(_yard);
            if (_scenery != null) Object.Destroy(_scenery);
            string road = "road_" + id;
            _road = ModelLibrary.Spawn(ModelLibrary.Exists(road) ? road : "road_garage", _root);
            _yard = YardBuilder.BuildYard(plan, world, _root);
            _scenery = YardBuilder.BuildScenery(plan, id, 40 + world, _root);
            bool city = world <= 2;
            _hydrant.Holder.gameObject.SetActive(city);
            _bench.Holder.gameObject.SetActive(world != 7);
            _lampBack.Holder.gameObject.SetActive(plan.Back > 9f);
            Traffic.Fit(id);
        }

        public Vector3 LampLight { get { return _lamp.Model.Socket("light"); } }

        /// <summary>Касание предмета на улице. true — что-то произошло.</summary>
        public bool Touch(Ray ray)
        {
            if (WorldMath.Hit(ray, _plant.Holder.position + Vector3.up * 0.65f, new Vector3(0.45f, 0.7f, 0.45f)) >= 0f)
            {
                _snap = 1f;
                FxSystem.Emote(_plant.Holder.position + Vector3.up * 1.5f, FxSprite.Heart);
                AudioManager.PlayVaried("pop", 0.7f, 0.12f);
                return true;
            }
            if (WorldMath.Hit(ray, _trash.Holder.position + Vector3.up * 0.45f, new Vector3(0.4f, 0.5f, 0.4f)) >= 0f)
            {
                _peekTarget = _peekTarget > 0f ? 0f : 1f;
                _peekAt = 3f;
                AudioManager.PlayVaried("door", 0.4f, 0.1f);
                return true;
            }
            if (WorldMath.Hit(ray, _stop.Holder.position + Vector3.up * 1.3f, new Vector3(0.42f, 1.25f, 0.42f)) >= 0f)
            {
                _ring = 1f;
                AudioManager.PlayVaried("bell", 0.5f, 0.05f);
                if (StopTouched != null) StopTouched();
                return true;
            }
            return Traffic.Touch(ray);
        }

        public void Tick(float dt)
        {
            _time += dt;
            Traffic.Tick(dt);
            _ring = Mathf.Max(0f, _ring - dt * 1.4f);
            Set(_stop, "sign", 0f, Mathf.Sin(_time * 1.1f) * 4f, Mathf.Sin(_time * 1.4f) * 2f + Mathf.Sin(_ring * 30f) * 14f * _ring);
            float a = Mathf.Sin(_time * 1.3f), b = Mathf.Sin(_time * 1.7f + 1f);
            _snap = Mathf.Max(0f, _snap - dt * 1.6f);
            Set(_plant, "s0", a * 5f + Mathf.Sin(_snap * 18f) * 14f * _snap, 0f, b * 5f);
            Set(_plant, "s1", b * 4f, 0f, a * 6f);
            Set(_plant, "s2", a * 4f, 0f, b * 6f);
            Set(_plant, "jaw", 9f + Mathf.Max(0f, Mathf.Sin(_time * 2.1f)) * 12f + Mathf.Abs(Mathf.Sin(_snap * 16f)) * 34f, 0f, 0f);

            // Обитатель мусорного бака время от времени выглядывает.
            _peekAt -= dt;
            if (_peekAt <= 0f)
            {
                _peekTarget = _peekTarget > 0f ? 0f : 1f;
                _peekAt = _peekTarget > 0f ? Random.Range(2f, 4f) : Random.Range(7f, 15f);
            }
            _peek = Mathf.Lerp(_peek, _peekTarget, 1f - Mathf.Exp(-dt * 7f));
            Set(_trash, "lid", -26f * _peek, 0f, 0f);
            Transform eyes = _trash.Model.Bone("eyes");
            eyes.localPosition = _trash.Model.RestPosition("eyes") + new Vector3(0f, -0.16f + 0.16f * _peek, 0f);
            eyes.localRotation = Quaternion.Euler(0f, -135f + Mathf.Sin(_time * 0.8f) * 25f, 0f);
        }

        private static void Set(Prop prop, string bone, float x, float y, float z)
        {
            Transform t = prop.Model.Bone(bone);
            if (t != null) t.localRotation = Quaternion.Euler(x, y, z);
        }
    }
}
