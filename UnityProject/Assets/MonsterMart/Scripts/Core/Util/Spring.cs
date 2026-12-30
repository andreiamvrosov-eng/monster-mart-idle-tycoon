using System;

namespace MonsterMart.Core
{
    /// <summary>
    /// Затухающая пружина: от неё предметы и персонажи упруго подпрыгивают. Считается точной формулой,
    /// а не по шагам: пошаговый расчёт на слабом телефоне раскачивается и разрывает модель.
    /// </summary>
    public struct Spring
    {
        public float Value, Speed;

        /// <summary>
        /// stiffness — жёсткость: чем больше, тем быстрее возврат. damping — трение: чем больше, тем меньше
        /// колебаний. Когда трение не меньше 2 × √жёсткости, пружина возвращается без колебаний.
        /// </summary>
        public void Tick(float target, float stiffness, float damping, float dt)
        {
            if (dt <= 0f) return;
            double offset = Value - target, speed = Speed, drag = damping * 0.5, fade = Math.Exp(-drag * dt), push = speed + drag * offset;
            double square = stiffness - drag * drag;
            if (square > 1e-6)
            {
                double w = Math.Sqrt(square), c = Math.Cos(w * dt), s = Math.Sin(w * dt);
                Value = (float)(target + fade * (offset * c + push / w * s));
                Speed = (float)(fade * (speed * c - (drag * speed + stiffness * offset) / w * s));
            }
            else
            {
                Value = (float)(target + fade * (offset + push * dt));
                Speed = (float)(fade * (speed - drag * push * dt));
            }
        }

        /// <summary>Почти остановилась у цели: дальше можно не считать.</summary>
        public bool Resting(float target) { return Math.Abs(Value - target) < 0.002f && Math.Abs(Speed) < 0.02f; }

        public void Reset(float value) { Value = value; Speed = 0f; }
    }
}
