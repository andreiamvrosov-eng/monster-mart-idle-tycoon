using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>
    /// Изометрическая камера: сдвиг пальцем с инерцией, масштаб двумя пальцами, возврат к центру,
    /// плавные наезды для вступления и смещение, когда снизу открыта панель.
    /// </summary>
    public sealed class CameraController
    {
        private const float Yaw = 45f, Pitch = 40f, Distance = 40f;
        private const float MinWidth = 4.6f;
        private Vector2 Home = new Vector2(3.35f, 3.35f), _min = new Vector2(-2.5f, -2.5f), _max = new Vector2(8.5f, 8.5f);
        private float _homeWidth = 10.1f, _maxWidth = 15f;
        public readonly Camera Camera;
        public readonly Transform Transform;
        private readonly GameSettings _settings;

        private Vector2 _focus = new Vector2(3.35f, 3.35f), _velocity, _goalFocus = new Vector2(3.35f, 3.35f);
        private float _size, _goalSize, _cover, _goalCover;
        private bool _flying, _dragging;
        private float _flyTime, _flyLength, _fromSize;
        private Vector2 _fromFocus;
        private float _shake, _shakeTime;

        public CameraController(Transform parent, GameSettings settings)
        {
            _settings = settings;
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            Transform = go.transform;
            Transform.SetParent(parent, false);
            Camera = go.AddComponent<Camera>();
            Camera.orthographic = true;
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.backgroundColor = new Color32(0x17, 0x10, 0x27, 255);
            Camera.nearClipPlane = 1f;
            Camera.farClipPlane = 110f;
            Camera.allowHDR = false;
            Camera.useOcclusionCulling = false;
            go.AddComponent<AudioListener>();
            Transform.rotation = Quaternion.Euler(Pitch, Yaw, 0f);
            _size = _goalSize = HomeSize;
            Place();
        }

        /// <summary>Камера заметно ушла от магазина: пора показать кнопку возврата.</summary>
        public bool IsAway { get { return (_goalFocus - Home).magnitude > 1.6f || Mathf.Abs(_goalSize / HomeSize - 1f) > 0.32f; } }

        private static float Aspect { get { return Screen.width / (float)Mathf.Max(1, Screen.height); } }

        /// <summary>Половина высоты кадра, при которой виден весь магазин.</summary>
        private float HomeSize { get { return Mathf.Max(_homeWidth / Aspect * 0.5f, 7.4f * _homeWidth / 10.1f); } }

        /// <summary>Размер магазина изменился: другие «дом», пределы сдвига и отдаление.</summary>
        public void Fit(ShopPlan plan, bool move)
        {
            Home = plan.Home;
            _homeWidth = plan.HomeWidth;
            _maxWidth = plan.MaxWidth;
            _min = plan.ClampMin;
            _max = plan.ClampMax;
            if (move) GoHome();
            else Jump(Home, _homeWidth);
            if (!move) { _size = _goalSize = HomeSize; Place(); }
        }

        public float HomeWidth { get { return _homeWidth; } }
        private static float SizeOfWidth(float width) { return width / Aspect * 0.5f; }

        /// <summary>Доля экрана, закрытая снизу панелью.</summary>
        public void SetCover(float fraction) { _goalCover = fraction; }

        public void GoHome()
        {
            Fly(Home, HomeSize, 0.55f);
        }

        public void Fly(Vector2 focus, float size, float seconds)
        {
            _flying = true;
            _flyTime = 0f;
            _flyLength = seconds;
            _fromFocus = _focus;
            _fromSize = _size;
            _goalFocus = focus;
            _goalSize = size;
            _velocity = Vector2.zero;
        }

        public void FlyWidth(Vector2 focus, float width, float seconds) { Fly(focus, SizeOfWidth(width), seconds); }

        /// <summary>
        /// Плавно показать сразу все точки. top, bottom и side — доли экрана, занятые счётчиками, кнопками и полями:
        /// точки окажутся в свободной середине на любом экране.
        /// </summary>
        public void Frame(Vector3[] points, float top, float bottom, float side, float seconds)
        {
            Quaternion rotation = Quaternion.Euler(Pitch, Yaw, 0f);
            Vector3 up = rotation * Vector3.up, right = rotation * Vector3.right;
            float u0 = float.MaxValue, u1 = float.MinValue, v0 = float.MaxValue, v1 = float.MinValue;
            for (int i = 0; i < points.Length; i++)
            {
                float u = Vector3.Dot(points[i], right), v = Vector3.Dot(points[i], up);
                u0 = Mathf.Min(u0, u);
                u1 = Mathf.Max(u1, u);
                v0 = Mathf.Min(v0, v);
                v1 = Mathf.Max(v1, v);
            }
            float size = Mathf.Max((v1 - v0) * 0.5f / (1f - top - bottom), (u1 - u0) * 0.5f / (1f - 2f * side) / Aspect);
            float centreU = (u0 + u1) * 0.5f, centreV = (v0 + v1) * 0.5f - (bottom - top) * size;
            // Точка на высоте 0,75 м, которая окажется в середине экрана.
            float sum = (centreV - 0.75f * up.y) / up.x, difference = centreU / right.x;
            Fly(new Vector2((sum + difference) * 0.5f, (sum - difference) * 0.5f), size, seconds);
        }

        public void Jump(Vector2 focus, float width)
        {
            _flying = false;
            _focus = _goalFocus = focus;
            _size = _goalSize = SizeOfWidth(width);
            _velocity = Vector2.zero;
            Place();
        }

        /// <summary>Показать точку магазина, не меняя масштаб: например, полку, которую улучшают.</summary>
        public void LookAt(Vec2 point)
        {
            // В маленьком магазине хватает лёгкого наклона, в большом надо подъехать к самому месту.
            float k = Mathf.Lerp(0.35f, 0.85f, Mathf.InverseLerp(10.1f, 14f, _homeWidth));
            Fly(Vector2.Lerp(Home, new Vector2(point.x, point.z), k), Mathf.Min(_goalSize, HomeSize), 0.45f);
        }

        public void BeginDrag()
        {
            _dragging = true;
            _flying = false;
            _velocity = Vector2.zero;
        }

        /// <summary>Сдвиг в пикселях экрана.</summary>
        public void Drag(Vector2 pixels, float dt)
        {
            float unit = _size * 2f / Screen.height;
            const float A = Yaw * Mathf.Deg2Rad;
            float x = pixels.x * unit, y = pixels.y * unit / Mathf.Sin(Pitch * Mathf.Deg2Rad);
            var move = new Vector2(-(Mathf.Cos(A) * x + Mathf.Sin(A) * y), -(-Mathf.Sin(A) * x + Mathf.Cos(A) * y));
            _goalFocus += move;
            _focus += move;
            Clamp();
            if (dt > 0f) _velocity = Vector2.Lerp(_velocity, move / dt, 0.45f);
        }

        public void EndDrag() { _dragging = false; }

        /// <summary>Масштаб щипком: точка между пальцами остаётся на месте.</summary>
        public void Zoom(float factor, Vector2 centre)
        {
            _flying = false;
            float before = _size;
            _goalSize = Mathf.Clamp(_goalSize * factor, SizeOfWidth(MinWidth), Mathf.Max(SizeOfWidth(_maxWidth), HomeSize * 1.25f));
            _size = _goalSize;
            Vector2 offset = centre - new Vector2(Screen.width, Screen.height) * 0.5f;
            float k = before > 0f ? _size / before : 1f;
            Drag(-offset * (1f / k - 1f), 0f);
        }

        public void Shake(float amount)
        {
            if (!_settings.CameraShake || _settings.ReducedEffects) return;
            _shake = Mathf.Max(_shake, amount);
        }

        private void Clamp()
        {
            _goalFocus.x = Mathf.Clamp(_goalFocus.x, _min.x, _max.x);
            _goalFocus.y = Mathf.Clamp(_goalFocus.y, _min.y, _max.y);
            _focus.x = Mathf.Clamp(_focus.x, _min.x, _max.x);
            _focus.y = Mathf.Clamp(_focus.y, _min.y, _max.y);
        }

        public void Tick(float dt)
        {
            if (_flying)
            {
                _flyTime += dt;
                float k = Tween.Evaluate(Ease.InOut, Mathf.Min(1f, _flyTime / _flyLength));
                _focus = Vector2.Lerp(_fromFocus, _goalFocus, k);
                _size = Mathf.Lerp(_fromSize, _goalSize, k);
                if (_flyTime >= _flyLength) _flying = false;
            }
            else if (!_dragging && _velocity.sqrMagnitude > 0.0001f)
            {
                _goalFocus += _velocity * dt;
                _focus = _goalFocus;
                _velocity *= Mathf.Exp(-dt * 6f);
                Clamp();
            }
            _cover = Mathf.Lerp(_cover, _goalCover, 1f - Mathf.Exp(-dt * 10f));
            _shake = Mathf.MoveTowards(_shake, 0f, dt * 0.55f);
            _shakeTime += dt;
            Place();
        }

        private void Place()
        {
            Quaternion rotation = Quaternion.Euler(Pitch, Yaw, 0f);
            Vector3 up = rotation * Vector3.up, right = rotation * Vector3.right;
            // Магазин держится в середине свободной части экрана: сверху счётчики, снизу кнопки или панель.
            float shift = _size * (_cover > 0.01f ? _cover * 0.92f : 0f);
            var centre = new Vector3(_focus.x, 0.75f, _focus.y);
            Vector3 position = centre - up * shift - rotation * Vector3.forward * Distance;
            if (_shake > 0f)
                position += right * (Mathf.Sin(_shakeTime * 71f) * _shake) + up * (Mathf.Sin(_shakeTime * 57f + 1f) * _shake);
            Transform.SetPositionAndRotation(position, rotation);
            Camera.orthographicSize = _size * (1f - _cover * 0.12f);
        }

        public Vector2 ToScreen(Vector3 world) { return Camera.WorldToScreenPoint(world); }

        /// <summary>Точка пола под пальцем.</summary>
        public Vector3 ToGround(Vector2 screen, float height = 0f)
        {
            Ray ray = Camera.ScreenPointToRay(screen);
            float t = (height - ray.origin.y) / ray.direction.y;
            return ray.origin + ray.direction * t;
        }
    }
}
