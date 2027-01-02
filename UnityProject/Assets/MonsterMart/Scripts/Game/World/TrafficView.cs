using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>
    /// Движение на дороге у магазина: мимо проезжают машины монстров, а автобус привозит покупателей.
    /// Улица односторонняя, все едут к зрителю — так видно морды машин. Машина каждого вида есть только в одном экземпляре
    /// и ездит по кругу, поэтому во время игры ничего не создаётся заново.
    /// </summary>
    public sealed class TrafficView
    {
        private const float Road = -0.1f, NearLane = -5.25f, FarLane = -9.3f, Start = 27f, Finish = -23f;
        private const float StopZ = -1.1f, BusFrom = 21f;

        private static readonly string[] City = { "car_taxi", "car_slime", "car_van", "car_coffin", "car_cart", "car_snail" };
        private static readonly string[] Ice = { "car_van", "car_slime", "car_cart", "car_ufo", "car_taxi" };
        private static readonly string[] Sea = { "car_fish", "car_snail", "car_cart", "car_slime" };
        private static readonly string[] Cosmos = { "car_ufo", "car_cart", "car_taxi", "car_van" };

        private readonly GameSimulation _game;
        private readonly GameSettings _settings;
        private readonly ObjectPoolManager _pool;
        private readonly Transform _root;
        private readonly Dictionary<string, Vehicle> _garage = new Dictionary<string, Vehicle>();
        private readonly List<Vehicle> _cars = new List<Vehicle>();
        private readonly List<CharacterRig> _riders = new List<CharacterRig>();
        private string[] _kinds = City;
        private Vehicle _bus;
        private Transform[] _seats;
        private float _next = 1.2f, _cheer;
        private int _last = -1, _left;

        public TrafficView(GameSimulation game, GameSettings settings, ObjectPoolManager pool, Transform root)
        {
            _game = game;
            _settings = settings;
            _pool = pool;
            _root = root;
        }

        /// <summary>Автобус на дороге: идёт к остановке, стоит или отъезжает.</summary>
        public bool BusHere { get { return _bus != null && _bus.Active; } }
        public Vector3 BusTop { get { return new Vector3(NearLane, 2.2f, BusHere ? _bus.Z : StopZ); } }

        /// <summary>У каждого мира свои машины.</summary>
        public void Fit(string world)
        {
            _kinds = world == "ice_planet" ? Ice : world == "underwater" ? Sea : world == "space_station" || world == "crystal_galaxy" || world == "infinity" ? Cosmos : City;
            for (int i = _cars.Count - 1; i >= 0; i--) Park(i);
            _next = 1.5f;
            _last = -1;
        }

        private int Limit { get { return _settings.Quality == GraphicsQuality.High ? 3 : _settings.Quality == GraphicsQuality.Medium ? 2 : 1; } }

        private Vehicle Take(string name)
        {
            Vehicle v;
            if (!_garage.TryGetValue(name, out v)) _garage[name] = v = new Vehicle(name, _root, _pool);
            return v;
        }

        // ---------- обычные машины ----------

        private void LaunchAny()
        {
            int k = Random.Range(0, _kinds.Length - 1);
            if (k >= _last && _last >= 0) k++;
            // Ближняя полоса лучше видна, поэтому едут чаще по ней. Стоящий автобус многие объезжают.
            bool near = Random.value < (BusHere ? 0.35f : 0.72f);
            for (int i = 0; i < _cars.Count; i++) if (_cars[i].Cruise < 2f) near = !_cars[i].Near;
            if (Launch(_kinds[k], near)) _last = k;
        }

        /// <summary>Выпустить машину на дорогу. false — она уже едет или место занято.</summary>
        public bool Launch(string name, bool near)
        {
            Vehicle v = Take(name);
            if (v.Active) return false;
            for (int i = 0; i < _cars.Count; i++) if (_cars[i].Near == near && _cars[i].Z > Start - 6f) return false;
            v.Near = near;
            v.Z = Start;
            v.Speed = v.Cruise;
            v.Show(true);
            _cars.Add(v);
            return true;
        }
        private void Park(int index)
        {
            _cars[index].Show(false);
            _cars.RemoveAt(index);
        }

        /// <summary>Свободное место перед машиной в её полосе.</summary>
        private float Gap(Vehicle v)
        {
            float gap = 100f;
            for (int i = 0; i < _cars.Count; i++)
            {
                Vehicle o = _cars[i];
                if (o != v && o.Near == v.Near && o.Z < v.Z) gap = Mathf.Min(gap, v.Z - o.Z - (v.Length + o.Length) * 0.5f);
            }
            if (v.Near && BusHere && _bus.Z < v.Z) gap = Mathf.Min(gap, v.Z - _bus.Z - (v.Length + _bus.Length) * 0.5f);
            return gap;
        }

        // ---------- автобус ----------

        private void PrepareBus()
        {
            if (_bus == null)
            {
                _bus = new Vehicle("car_bus", _root, null);
                _seats = new Transform[10];
                Transform body = _bus.Prop.Model.Bone("body");
                for (int i = 0; i < _seats.Length; i++)
                {
                    _seats[i] = new GameObject("Seat" + i).transform;
                    _seats[i].SetParent(body, false);
                    _seats[i].position = _bus.Prop.Model.Socket("seat" + i);
                    _seats[i].rotation = body.rotation;
                }
            }
            ClearRiders();
            _left = 0;
            IList<CustomerDefinition> guests = _game.Street.Riders;
            for (int i = 0; i < guests.Count && i < _seats.Length; i++)
            {
                CharacterRig rig = _pool.TakeCharacter(CharacterModels.Of(guests[i]), _seats[i]);
                rig.Transform.localPosition = Vector3.zero;
                rig.Transform.localScale = Vector3.one * 0.74f;
                rig.FaceDirection(0f, 1f, true);
                _riders.Add(rig);
            }
            _bus.Near = true;
            _bus.Show(true);
        }

        private void ClearRiders()
        {
            for (int i = _left; i < _riders.Count; i++) _pool.Return(_riders[i]);
            _riders.Clear();
            _left = 0;
        }

        /// <summary>Пассажир спрыгивает к своей новой роли — покупателю магазина.</summary>
        public void StepOut(CustomerView view)
        {
            if (_left >= _riders.Count) return;
            CharacterRig rig = _riders[_left];
            Vector3 from = rig.Transform.position;
            _pool.Return(rig);
            _left++;
            _bus.Bump(1.6f);
            _cheer = 1.2f;
            if (view != null) view.LeapFrom(from);
            AudioManager.PlayVaried("pop", 0.55f, 0.15f);
        }

        private void TickBus(float dt)
        {
            StreetManager street = _game.Street;
            if (street.Phase == BusPhase.Away)
            {
                if (!BusHere) return;
                ClearRiders();
                _bus.Show(false);
                return;
            }
            if (!BusHere) PrepareBus();
            StreetConfig cfg = _game.Config.street;
            float z = StopZ;
            if (street.Phase == BusPhase.Coming)
            {
                float k = 1f - Mathf.Clamp01(street.PhaseTime / cfg.busArrive);
                z = StopZ + (BusFrom - StopZ) * k * k;
            }
            else if (street.Phase == BusPhase.Leaving)
            {
                float k = Mathf.Clamp01(street.PhaseTime / cfg.busLeave);
                z = StopZ - (StopZ - Finish) * k * k;
            }
            _bus.Speed = dt > 0f ? Mathf.Clamp((_bus.Z - z) / dt, 0f, 12f) : 0f;
            _bus.Z = z;
            _bus.X = NearLane;
            _bus.Tick(dt);
            _cheer = Mathf.Max(0f, _cheer - dt);
            bool stop = street.Phase == BusPhase.Unloading;
            for (int i = _left; i < _riders.Count; i++)
            {
                CharacterRig rig = _riders[i];
                // Сиденья справа ближе к магазину: пассажиры смотрят на него и радуются.
                rig.Pose = stop || _cheer > 0f ? Pose.Cheer : i % 3 == 0 ? Pose.Wave : Pose.Idle;
                rig.Look = new Vector2(stop ? -50f : Mathf.Sin(Time.time * 0.9f + i) * 25f, 0f);
                rig.Tick(dt);
            }
        }

        // ---------- каждый кадр ----------

        public void Tick(float dt)
        {
            TickBus(dt);
            _next -= dt;
            if (_next <= 0f)
            {
                _next = Random.Range(2.4f, 6f);
                if (_cars.Count < Limit) LaunchAny();
            }
            for (int i = _cars.Count - 1; i >= 0; i--)
            {
                Vehicle v = _cars[i];
                float want = v.Cruise * Mathf.Clamp01((Gap(v) - 0.8f) / 3f);
                v.Speed = Mathf.MoveTowards(v.Speed, want, dt * (want < v.Speed ? 9f : 2.6f));
                v.Z -= v.Speed * dt;
                v.X = v.Near ? NearLane : FarLane;
                v.Tick(dt);
                if (v.Z < Finish) Park(i);
            }
        }

        /// <summary>Касание машины: она сигналит и подпрыгивает, а водитель может бросить монетку.</summary>
        public bool Touch(Ray ray)
        {
            Vehicle hit = null;
            float near = float.MaxValue;
            for (int i = 0; i <= _cars.Count; i++)
            {
                Vehicle v = i < _cars.Count ? _cars[i] : BusHere ? _bus : null;
                if (v == null) continue;
                float d = WorldMath.Hit(ray, new Vector3(v.X, 0.85f, v.Z), new Vector3(1.05f, 0.95f, v.Length * 0.5f));
                if (d < 0f || d >= near) continue;
                near = d;
                hit = v;
            }
            if (hit == null) return false;
            hit.Honk();
            if (hit == _bus) _cheer = 1.6f;
            _game.Street.Honk(hit.Z);
            return true;
        }

        /// <summary>Одна машина: модель, кости, водитель и мелкие движения.</summary>
        private sealed class Vehicle
        {
            public readonly Prop Prop;
            public readonly float Length, Cruise;
            public bool Active, Near;
            public float X, Z, Speed;

            private readonly string _name;
            private readonly CharacterRig _driver;
            private readonly Transform _body, _extra, _wheelF, _wheelB, _lidR, _lidL, _tail, _wingR, _wingL, _stalkR, _stalkL, _finR, _finL, _lamp;
            private readonly Vector3 _bodyRest;
            private readonly float _radius;
            private readonly bool _hovers;
            private float _time, _roll, _blink, _blinkAt, _pitch, _before, _puff, _wave;
            private Spring _hop;

            public Vehicle(string name, Transform root, ObjectPoolManager pool)
            {
                _name = name;
                Prop = new Prop(name, root, new Vector3(0f, Road, Start), 180);
                Prop.Show(name);
                string driver = null;
                Length = 3.2f;
                Cruise = 4.4f;
                _radius = 0.32f;
                switch (name)
                {
                    case "car_taxi": Cruise = 4.7f; break;
                    case "car_van": Cruise = 4f; Length = 3.4f; break;
                    case "car_coffin": Cruise = 3.7f; driver = "skeleton"; break;
                    case "car_slime": Cruise = 5.4f; driver = "slime"; break;
                    case "car_cart": Cruise = 6f; Length = 3.6f; driver = "goblin"; _radius = 0.17f; break;
                    case "car_snail": Cruise = 1.25f; Length = 3.4f; break;
                    case "car_ufo": Cruise = 4.9f; driver = "little_alien"; _hovers = true; break;
                    case "car_fish": Cruise = 3.3f; Length = 3.5f; _hovers = true; break;
                    case "car_bus": Length = 5.4f; _radius = 0.36f; break;
                }
                ModelInstance m = Prop.Model;
                _body = m.Bone("body"); _extra = m.Bone("extra"); _wheelF = m.Bone("wheelF"); _wheelB = m.Bone("wheelB");
                _lidR = m.Bone("lidR"); _lidL = m.Bone("lidL"); _tail = m.Bone("tail"); _wingR = m.Bone("wingR"); _wingL = m.Bone("wingL");
                _stalkR = m.Bone("stalkR"); _stalkL = m.Bone("stalkL"); _finR = m.Bone("finR"); _finL = m.Bone("finL"); _lamp = m.Bone("lamp");
                _bodyRest = m.RestPosition("body");
                _time = Random.value * 10f;
                _blinkAt = Random.Range(0.5f, 3f);
                if (driver != null && pool != null)
                {
                    Vector3 seat = m.Socket("seat");
                    _driver = pool.TakeCharacter(driver, _body);
                    _driver.Transform.position = seat;
                    _driver.Transform.localScale = Vector3.one * 0.78f;
                    _driver.FaceDirection(0f, 1f, true);
                }
                Show(false);
            }

            public void Show(bool on)
            {
                Active = on;
                Prop.Holder.gameObject.SetActive(on);
                _before = Speed;
                _hop.Reset(0f);
            }

            public void Bump(float power) { _hop.Speed += power; }

            public void Honk()
            {
                _hop.Speed += 3.2f;
                _wave = 1.4f;
                bool bus = _name == "car_bus";
                AudioManager.Play(bus ? "horn_bus" : _name == "car_snail" || _name == "car_cart" || _name == "car_fish" ? "horn_toy" : "horn", 0.75f, Random.Range(0.94f, 1.08f));
                FxSystem.Emote(new Vector3(X, bus ? 2.6f : 2.1f, Z - 0.6f), FxSprite.Note, 3);
                Haptics.Light();
            }

            private static void Rot(Transform t, float x, float y, float z) { if (t != null) t.localRotation = Quaternion.Euler(x, y, z); }

            public void Tick(float dt)
            {
                _time += dt;
                Prop.Place(new Vector3(X, Road, Z), 180);
                float go = Mathf.Clamp01(Speed / 3f);
                // Перед торможением кузов клюёт носом, при разгоне — приседает назад.
                float push = dt > 0f ? Mathf.Clamp((_before - Speed) / dt, -6f, 9f) : 0f;
                _before = Speed;
                _pitch = Mathf.Lerp(_pitch, push * 0.75f, 1f - Mathf.Exp(-dt * 8f));
                _hop.Tick(0f, 150f, 9f, dt);
                float jump = Mathf.Max(0f, _hop.Value), squash = Mathf.Clamp(_hop.Value, -0.08f, 0.08f);
                float shake = Mathf.Abs(Mathf.Sin(_time * 9f)) * 0.018f * go + Mathf.Sin(_time * 23f) * 0.003f;
                if (_hovers) shake = Mathf.Sin(_time * 2.1f) * 0.07f + 0.03f;
                bool snail = _stalkR != null;
                _body.localPosition = _bodyRest + Vector3.up * (jump + shake);
                _body.localRotation = Quaternion.Euler(_pitch, _finR != null ? Mathf.Sin(_time * 4.2f) * 4f * (0.3f + go) : 0f, Mathf.Sin(_time * 3.1f) * (_hovers ? 2.5f : 0.7f) * go);
                float crawl = snail ? Mathf.Sin(_time * 3.4f) * 0.055f * Mathf.Clamp01(Speed) : 0f;
                _body.localScale = new Vector3(1f - squash * 0.5f, 1f + squash - crawl * 0.7f, 1f + crawl - squash * 0.5f);

                _roll = (_roll + Speed * dt / _radius * Mathf.Rad2Deg) % 360f;
                Rot(_wheelF, _roll, 0f, 0f);
                Rot(_wheelB, _roll, 0f, 0f);
                _blinkAt -= dt;
                if (_blinkAt <= 0f) { _blink = 0.18f; _blinkAt = Random.Range(1.4f, 4f); }
                _blink = Mathf.Max(0f, _blink - dt);
                float close = _blink > 0f ? Mathf.Sin(_blink / 0.18f * Mathf.PI) * 74f : 0f;
                Rot(_lidR, close, 0f, 0f);
                Rot(_lidL, close, 0f, 0f);
                Rot(_tail, 0f, Mathf.Sin(_time * 3f) * 16f, 0f);
                float flap = Mathf.Sin(_time * (5f + go * 9f)) * (10f + go * 12f);
                Rot(_wingR, 0f, 0f, flap);
                Rot(_wingL, 0f, 0f, -flap);
                Rot(_finR, 0f, Mathf.Sin(_time * 6f) * 20f, 0f);
                Rot(_finL, 0f, -Mathf.Sin(_time * 6f) * 20f, 0f);
                Rot(_lamp, Mathf.Sin(_time * 2.3f) * 9f, 0f, Mathf.Sin(_time * 1.7f) * 9f);
                Rot(_stalkR, Mathf.Sin(_time * 1.9f) * 9f, 0f, Mathf.Sin(_time * 1.3f) * 9f);
                Rot(_stalkL, Mathf.Sin(_time * 1.6f + 1f) * 9f, 0f, Mathf.Sin(_time * 1.5f + 2f) * 9f);
                if (_extra != null)
                {
                    if (_name == "car_cart") _extra.localScale = new Vector3(1f, 1f, 0.55f + 0.5f * go + Mathf.Sin(_time * 41f) * 0.12f);
                    else if (_name == "car_fish") Rot(_extra, 0f, 0f, _time * (200f + 500f * go) % 360f);
                    else if (!snail) Rot(_extra, -_pitch * 1.5f + Mathf.Sin(_time * 7f) * 1.5f * go, 0f, Mathf.Sin(_time * 5f) * 2f * go + _hop.Value * 40f);
                }
                _wave = Mathf.Max(0f, _wave - dt);
                if (_driver != null)
                {
                    _driver.Pose = _wave > 0f ? Pose.Wave : Pose.Idle;
                    _driver.Look = new Vector2(Mathf.Sin(_time * 0.7f) * 30f, 0f);
                    _driver.Tick(dt);
                }
                _puff -= dt;
                if (_puff > 0f || Speed < 0.6f && _name != "car_bus") return;
                _puff = 0.26f;
                Smoke("puff0");
                if (_name == "car_bus" || _name == "car_slime") Smoke("puff1");
            }

            private void Smoke(string socket)
            {
                if (_name == "car_ufo" || _name == "car_cart") return;
                FxSystem.Emit(Prop.Model.Socket(socket), new Burst
                {
                    sprite = FxSprite.Puff, count = 1, speed = 0.15f, up = 0.45f, drag = 1.5f, life = 0.8f, size = 0.14f, sizeEnd = 0.42f, spin = 40f,
                    color = new Color32(232, 224, 255, 130), colorEnd = new Color32(200, 184, 240, 0)
                });
            }
        }
    }
}
