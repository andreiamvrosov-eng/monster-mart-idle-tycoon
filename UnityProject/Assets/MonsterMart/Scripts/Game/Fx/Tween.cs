using System;
using System.Collections.Generic;
using UnityEngine;

namespace MonsterMart.Game
{
    public enum Ease { Linear, OutCubic, InCubic, InOut, OutBack, OutElastic, OutBounce }

    /// <summary>
    /// Простые анимации значений. Новая анимация с тем же владельцем и каналом заменяет прежнюю,
    /// поэтому повторные нажатия не накапливают движения.
    /// </summary>
    public sealed class Tween
    {
        private static readonly List<Tween> Active = new List<Tween>(64);
        private static readonly Stack<Tween> Free = new Stack<Tween>(64);
        private static int _lastDelayed = -1;

        private UnityEngine.Object _owner;
        private int _channel;
        private float _time, _length, _delay;
        private Ease _ease;
        private Action<float> _step;
        private Action _then;
        private bool _dead;

        /// <summary>Запускает анимацию: step получает 0..1 с учётом сглаживания.</summary>
        public static Tween Run(UnityEngine.Object owner, int channel, float length, Ease ease, Action<float> step)
        {
            Kill(owner, channel);
            Tween t = Free.Count > 0 ? Free.Pop() : new Tween();
            t._owner = owner;
            t._channel = channel;
            t._time = 0f;
            t._length = Mathf.Max(0.0001f, length);
            t._delay = 0f;
            t._ease = ease;
            t._step = step;
            t._then = null;
            t._dead = false;
            Active.Add(t);
            return t;
        }

        /// <summary>Действие через заданное время.</summary>
        public static Tween After(UnityEngine.Object owner, float seconds, Action action)
        {
            // Каждому отложенному действию — свой канал, чтобы они не отменяли друг друга.
            Tween t = Run(owner, --_lastDelayed, seconds, Ease.Linear, null);
            t._then = action;
            return t;
        }

        public Tween Delay(float seconds)
        {
            _delay = seconds;
            if (_step != null) _step(Evaluate(_ease, 0f));
            return this;
        }

        public Tween Then(Action action) { _then = action; return this; }

        public static void Kill(UnityEngine.Object owner, int channel)
        {
            for (int i = 0; i < Active.Count; i++)
                if (!Active[i]._dead && Active[i]._channel == channel && ReferenceEquals(Active[i]._owner, owner)) Active[i]._dead = true;
        }

        public static void Clear()
        {
            Active.Clear();
            Free.Clear();
        }

        public static void Tick(float dt)
        {
            int count = Active.Count;
            for (int i = 0; i < count; i++)
            {
                Tween t = Active[i];
                if (t._dead) continue;
                if (t._owner == null) { t._dead = true; continue; }
                if (t._delay > 0f) { t._delay -= dt; continue; }
                t._time += dt;
                float k = Mathf.Min(1f, t._time / t._length);
                if (t._step != null) t._step(Evaluate(t._ease, k));
                if (k < 1f) continue;
                t._dead = true;
                if (t._then != null) t._then();
            }
            for (int i = Active.Count - 1; i >= 0; i--)
            {
                Tween t = Active[i];
                if (!t._dead) continue;
                Active.RemoveAt(i);
                t._owner = null;
                t._step = null;
                t._then = null;
                if (Free.Count < 64) Free.Push(t);
            }
        }

        public static float Evaluate(Ease ease, float t)
        {
            switch (ease)
            {
                case Ease.OutCubic: t = 1f - t; return 1f - t * t * t;
                case Ease.InCubic: return t * t * t;
                case Ease.InOut: return t * t * (3f - 2f * t);
                case Ease.OutBack: { float u = t - 1f; return 1f + u * u * (2.2f * u + 1.2f); }
                case Ease.OutElastic: return t <= 0f ? 0f : t >= 1f ? 1f : 1f + Mathf.Pow(2f, -9f * t) * Mathf.Sin((t * 9f - 0.75f) * 2.0944f);
                case Ease.OutBounce:
                    if (t < 0.3636f) return 7.5625f * t * t;
                    if (t < 0.7272f) { t -= 0.5454f; return 7.5625f * t * t + 0.75f; }
                    if (t < 0.9090f) { t -= 0.8181f; return 7.5625f * t * t + 0.9375f; }
                    t -= 0.9545f;
                    return 7.5625f * t * t + 0.984375f;
                default: return t;
            }
        }

        // Частые случаи ---------------------------------------------------------

        public static Tween Scale(Transform target, float from, float to, float length, Ease ease)
        {
            return Run(target, 1, length, ease, k => target.localScale = Vector3.one * Mathf.LerpUnclamped(from, to, k));
        }

        /// <summary>Короткий «пружинящий» акцент.</summary>
        public static Tween Punch(Transform target, float amount, float length)
        {
            return Run(target, 1, length, Ease.Linear, k => target.localScale = Vector3.one * (1f + amount * Mathf.Sin(k * Mathf.PI * 3f) * (1f - k) * (1f - k)));
        }

        public static Tween Slide(RectTransform target, Vector2 from, Vector2 to, float length, Ease ease)
        {
            return Run(target, 2, length, ease, k => target.anchoredPosition = Vector2.LerpUnclamped(from, to, k));
        }

        public static Tween Fade(CanvasGroup target, float to, float length)
        {
            float from = target.alpha;
            return Run(target, 3, length, Ease.InOut, k => target.alpha = Mathf.Lerp(from, to, k));
        }
    }
}
