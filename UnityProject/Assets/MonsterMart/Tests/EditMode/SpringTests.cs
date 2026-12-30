using System;
using MonsterMart.Core;
using NUnit.Framework;

namespace MonsterMart.Tests
{
    public class SpringTests
    {
        // Настройки, которые использует игра: персонаж, касса, товар на полке.
        private static readonly float[][] Used = { new[] { 190f, 13f }, new[] { 340f, 17f }, new[] { 420f, 24f } };

        [Test]
        public void AnyFrameTime_NeverExplodes()
        {
            foreach (float[] k in Used)
                foreach (float dt in new[] { 1f / 144f, 1f / 60f, 1f / 30f, 0.07f, 0.1f, 0.2f, 0.5f, 3f })
                {
                    var spring = new Spring { Value = 0f, Speed = 2.5f };
                    for (int i = 0; i < 400; i++)
                    {
                        spring.Tick(0f, k[0], k[1], dt);
                        Assert.Less(Math.Abs(spring.Value), 0.25f, "шаг " + dt + ", жёсткость " + k[0]);
                    }
                    if (400 * dt > 3f) Assert.IsTrue(spring.Resting(0f), "не успокоилась при шаге " + dt);
                }
        }

        [Test]
        public void Movement_DoesNotDependOnFrameRate()
        {
            foreach (float[] k in Used)
            {
                Spring slow = new Spring { Speed = 1.5f }, fast = slow;
                for (int i = 0; i < 3; i++) slow.Tick(1f, k[0], k[1], 0.1f);
                for (int i = 0; i < 300; i++) fast.Tick(1f, k[0], k[1], 0.001f);
                Assert.AreEqual(fast.Value, slow.Value, 1e-3f);
                Assert.AreEqual(fast.Speed, slow.Speed, 2e-2f);
            }
        }

        [Test]
        public void Movement_MatchesTinySteps()
        {
            // Проверка формулы: очень мелкие шаги обычного расчёта должны дать то же самое.
            foreach (float[] k in Used)
            {
                var spring = new Spring { Speed = 2f };
                double x = 0, v = 2;
                const double h = 1e-6;
                for (int i = 0; i < 100000; i++) { v += ((1 - x) * k[0] - v * k[1]) * h; x += v * h; }
                for (int i = 0; i < 6; i++) spring.Tick(1f, k[0], k[1], 0.1f / 6f);
                Assert.AreEqual(x, spring.Value, 1e-3);
                Assert.AreEqual(v, spring.Speed, 2e-2);
            }
        }

        [Test]
        public void StrongDamping_ReturnsWithoutOvershoot()
        {
            var spring = new Spring { Value = 1f };
            for (int i = 0; i < 200; i++)
            {
                spring.Tick(0f, 100f, 40f, 0.02f);
                Assert.GreaterOrEqual(spring.Value, -1e-6f);
            }
            Assert.IsTrue(spring.Resting(0f));
        }
    }
}
