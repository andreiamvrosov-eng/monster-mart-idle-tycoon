using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    /// <summary>Быстрый генератор случайных чисел с воспроизводимым результатом (нужен тестам и симуляции экономики).</summary>
    public sealed class Rng
    {
        private ulong _state;

        public Rng(ulong seed)
        {
            _state = seed == 0 ? 0x9E3779B97F4A7C15UL : seed;
        }

        public ulong State
        {
            get { return _state; }
            set { _state = value == 0 ? 0x9E3779B97F4A7C15UL : value; }
        }

        public ulong NextULong()
        {
            unchecked
            {
                _state += 0x9E3779B97F4A7C15UL;
                ulong z = _state;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }

        /// <summary>Число в диапазоне [0; 1).</summary>
        public float NextFloat()
        {
            return (NextULong() >> 40) * (1f / 16777216f);
        }

        public float Range(float min, float max)
        {
            return min + (max - min) * NextFloat();
        }

        /// <summary>Целое в диапазоне [min; max), верхняя граница не входит.</summary>
        public int Range(int min, int max)
        {
            if (max <= min) return min;
            return min + (int)(NextULong() % (ulong)(max - min));
        }

        public bool Chance(float probability)
        {
            return NextFloat() < probability;
        }

        /// <summary>Индекс, выбранный пропорционально весам, или -1, если сумма весов равна нулю.</summary>
        public int WeightedIndex(IList<float> weights)
        {
            float total = 0f;
            for (int i = 0; i < weights.Count; i++) total += Math.Max(0f, weights[i]);
            if (total <= 0f) return -1;
            float roll = NextFloat() * total;
            int last = -1;
            for (int i = 0; i < weights.Count; i++)
            {
                if (weights[i] <= 0f) continue;
                last = i;
                roll -= weights[i];
                if (roll < 0f) return i;
            }
            return last;
        }
    }
}
