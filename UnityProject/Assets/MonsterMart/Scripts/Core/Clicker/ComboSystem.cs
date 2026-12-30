using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    /// <summary>
    /// Комбо и режим TURBO. Каждое успешное нажатие на кассу — действие: оно продолжает серию и заряжает TURBO,
    /// 100 действий включают его. Без нажатий серия не сгорает целиком, а спадает на ступень ниже; заряд TURBO
    /// утекает медленно. Пока у кассы никого нет, таймер серии идёт медленнее: пустая очередь не должна сразу
    /// отнимать накопленное.
    /// </summary>
    public sealed class ComboSystem
    {
        private readonly GameSimulation _game;
        private float _window;
        private float _sinceAction;

        public event Action<int> ActionRegistered;
        /// <summary>Достигнута новая ступень: номер ступени и множитель.</summary>
        public event Action<int, double> StepReached;
        /// <summary>Серия спала на ступень: сколько действий осталось (0 — комбо закончилось).</summary>
        public event Action<int> ComboDropped;
        public event Action TurboStarted;
        public event Action TurboEnded;

        public ComboSystem(GameSimulation game)
        {
            _game = game;
        }

        private ClickerConfig Config { get { return _game.Config.clicker; } }

        public int Actions { get; private set; }
        /// <summary>Заряд TURBO, от 0 до turboActions.</summary>
        public float Charge { get; private set; }
        public float Charge01 { get { return Math.Max(0f, Math.Min(1f, Charge / Math.Max(1, Config.turboActions))); } }
        public float TurboLeft { get; private set; }
        public float TurboLength { get; private set; }
        public bool TurboActive { get { return TurboLeft > 0f; } }

        /// <summary>Доля времени, оставшегося до спада серии на ступень.</summary>
        public float Window01 { get { return Actions == 0 ? 0f : Math.Max(0f, Math.Min(1f, _window / Config.comboWindow)); } }

        public double TurboProfit { get { return TurboActive ? Config.turboProfit : 1d; } }
        public float SpeedMultiplier { get { return TurboActive ? Config.turboSpeed : 1f; } }

        /// <summary>Номер достигнутой ступени комбо (0 — комбо нет).</summary>
        public int StepIndex
        {
            get
            {
                List<ComboStep> steps = Config.comboSteps;
                if (TurboActive) return steps.Count;
                int index = 0;
                for (int i = 0; i < steps.Count; i++)
                    if (Actions >= steps[i].actions) index = i + 1;
                return index;
            }
        }

        /// <summary>Денежный множитель для товаров, проданных нажатием.</summary>
        public double Multiplier
        {
            get
            {
                int step = StepIndex;
                if (step == 0) return 1d;
                double raw = Config.comboSteps[step - 1].multiplier;
                return 1d + (raw - 1d) * _game.Upgrades.Effect(UpgradeEffect.ComboBonus);
            }
        }

        /// <summary>Сколько действий нужно для следующей ступени; 0 — достигнута последняя.</summary>
        public int NextGoal
        {
            get
            {
                List<ComboStep> steps = Config.comboSteps;
                for (int i = 0; i < steps.Count; i++)
                    if (Actions < steps[i].actions) return steps[i].actions;
                return 0;
            }
        }

        public void RegisterAction()
        {
            _window = Config.comboWindow;
            _sinceAction = 0f;
            if (TurboActive)
            {
                if (ActionRegistered != null) ActionRegistered(Actions);
                return;
            }

            int before = StepIndex;
            Actions++;
            Charge += 1f;
            if (Actions > _game.Stats.BestCombo) _game.Stats.BestCombo = Actions;
            _game.Stats.Best(Metric.BestCombo, Actions);
            if (ActionRegistered != null) ActionRegistered(Actions);
            if (Charge >= Config.turboActions)
            {
                StartTurbo();
                return;
            }

            int after = StepIndex;
            if (after <= before) return;
            _game.Stats.Count(Metric.ComboSteps, after - before);
            if (StepReached != null) StepReached(after, Multiplier);
        }

        /// <summary>Подарить заряд TURBO. Полный заряд включает режим сразу.</summary>
        internal void AddCharge(float amount)
        {
            if (TurboActive || amount <= 0f) return;
            Charge = Math.Min(Config.turboActions, Charge + amount);
            _sinceAction = 0f;
            if (Charge >= Config.turboActions) StartTurbo();
        }

        public void StartTurbo()
        {
            TurboLength = (float)_game.Upgrades.Effect(UpgradeEffect.TurboDuration);
            TurboLeft = TurboLength;
            Actions = 0;
            Charge = 0f;
            _sinceAction = 0f;
            _game.Stats.TurboCount++;
            _game.Stats.Count(Metric.Turbo, 1);
            if (TurboStarted != null) TurboStarted();
        }

        public void Tick(float dt, bool hasWork)
        {
            if (TurboActive)
            {
                TurboLeft -= dt;
                if (TurboLeft <= 0f)
                {
                    TurboLeft = 0f;
                    Actions = 0;
                    if (TurboEnded != null) TurboEnded();
                }
                return;
            }

            _sinceAction += dt;
            if (_sinceAction > Config.comboWindow && Charge > 0f) Charge = Math.Max(0f, Charge - Config.turboDecay * dt);

            if (Actions == 0) return;
            _window -= hasWork ? dt : dt * Config.comboIdleDrain;
            if (_window > 0f) return;
            DropStep();
        }

        /// <summary>37 действий → 30 → 20 → 10 → 5 → 0.</summary>
        private void DropStep()
        {
            int lower = 0;
            List<ComboStep> steps = Config.comboSteps;
            for (int i = 0; i < steps.Count; i++)
                if (steps[i].actions < Actions) lower = steps[i].actions;
            Actions = lower;
            _window = lower > 0 ? Config.comboWindow : 0f;
            if (ComboDropped != null) ComboDropped(Actions);
        }
    }
}
