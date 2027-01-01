using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    /// <summary>
    /// Ежедневный подарок. Доступен ровно через 24 часа после предыдущего и только по времени сервера:
    /// перевод часов телефона ничего не ускоряет, а пропущенный день ничего не сбрасывает.
    /// </summary>
    public sealed class DailyRewardManager
    {
        private readonly GameSimulation _game;
        private double _lastClaim;

        public event Action<RewardStep, List<GrantedReward>> Claimed;

        public DailyRewardManager(GameSimulation game)
        {
            _game = game;
            Next = 1;
        }

        /// <summary>Номер следующего подарка в цикле, 1…30.</summary>
        public int Next { get; private set; }
        /// <summary>Сколько полных циклов уже пройдено.</summary>
        public int Cycle { get; private set; }

        public RewardStep NextStep { get { return _game.Database.dailyCalendar[Next - 1]; } }
        /// <summary>Подарок можно проверить только с интернетом: нужно время сервера.</summary>
        public bool NeedsInternet { get { return !_game.Clock.HasServerTime; } }
        public double SecondsLeft { get { return NeedsInternet ? 0d : Math.Max(0d, _lastClaim + GameClock.SecondsPerDay - _game.Clock.ServerNow); } }
        /// <summary>Сколько осталось по часам телефона: только для напоминания, подарок по ним не выдаётся.</summary>
        public double SecondsToNext { get { return _lastClaim <= 0d ? 0d : Math.Max(0d, _lastClaim + GameClock.SecondsPerDay - _game.Clock.Now); } }
        public bool CanClaim { get { return !NeedsInternet && (_lastClaim <= 0d || SecondsLeft <= 0d); } }

        public List<GrantedReward> Claim()
        {
            if (!CanClaim) return null;
            RewardStep step = NextStep;
            List<GrantedReward> result = _game.RewardBox.TryGrant("daily_" + Cycle + "_" + step.number, step.rewards);
            if (result == null) return null;
            _lastClaim = _game.Clock.ServerNow;
            _game.Stats.Count(Metric.DailyGifts, 1);
            Next++;
            if (Next > _game.Database.dailyCalendar.Count)
            {
                Next = 1;
                Cycle++;
            }
            if (Claimed != null) Claimed(step, result);
            return result;
        }

        public JsonNode Save()
        {
            return JsonNode.Object().Set("last", _lastClaim).Set("next", Next).Set("cycle", Cycle);
        }

        internal void Load(JsonNode n)
        {
            _lastClaim = Math.Max(0d, n["last"].AsDouble());
            Next = Math.Max(1, Math.Min(_game.Database.dailyCalendar.Count, n["next"].AsInt(1)));
            Cycle = Math.Max(0, n["cycle"].AsInt());
        }
    }
}
