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
        private const float MinWidth = 4.6f, MaxWidth = 15f;
        private static readonly Vector2 Home = new Vector2(3.35f, 3.35f);

        public readonly Camera Camera;
        public readonly Transform Transform;
        private readonly GameSettings _settings;

        private Vector2 _focus = Home, _velocity, _goalFocus = Home;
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
            Camera.backgroundColor = WorldLighting.Background;
            Camera.nearClipPlane = 1f;
            Camera.farClipPlane = 90f;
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
        private static float HomeSize { get { return Mathf.Max(10.1f / Aspect * 0.5f, 7.4f); } }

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
            Fly(Vector2.Lerp(Home, new Vector2(point.x, point.z), 0.35f), Mathf.Min(_goalSize, HomeSize), 0.45f);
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
            _goalSize = Mathf.Clamp(_goalSize * factor, SizeOfWidth(MinWidth), Mathf.Max(SizeOfWidth(MaxWidth), HomeSize * 1.25f));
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
            _goalFocus.x = Mathf.Clamp(_goalFocus.x, -2.5f, 8.5f);
            _goalFocus.y = Mathf.Clamp(_goalFocus.y, -2.5f, 8.5f);
            _focus.x = Mathf.Clamp(_focus.x, -2.5f, 8.5f);
            _focus.y = Mathf.Clamp(_focus.y, -2.5f, 8.5f);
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
