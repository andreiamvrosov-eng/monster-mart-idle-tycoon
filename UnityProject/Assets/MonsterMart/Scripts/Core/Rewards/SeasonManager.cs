using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    /// <summary>
    /// Сезоны идут по календарю и повторяются каждый год, поэтому сезонные вещи возвращаются.
    /// У каждого сезона своя бесплатная дорога наград; всё полученное остаётся навсегда.
    /// </summary>
    public sealed class SeasonManager
    {
        /// <summary>Сколько очков нужно на каждую ступень дороги.</summary>
        public const int PointsPerStep = 60;

        // Сезон каждого месяца, с января по декабрь.
        private static readonly string[] Months =
        {
            "winter", "winter", "dragon", "dragon", "cyber", "ocean", "ocean", "galaxy", "galaxy", "monster_festival", "glitch", "winter"
        };

        private static readonly DateTime Epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        private readonly GameSimulation _game;
        private long _day;
        private string _key = "";

        public event Action<SeasonDefinition> Changed;

        public SeasonManager(GameSimulation game)
        {
            _game = game;
        }

        public SeasonDefinition Current { get; private set; }
        public double Points { get; private set; }
        public int StepsOpen { get { return Current == null ? 0 : Math.Min(Current.road.Count, (int)(Points / PointsPerStep)); } }

        /// <summary>Сколько дней осталось до следующего сезона.</summary>
        public int DaysLeft
        {
            get
            {
                DateTime date = Epoch.AddDays(_day);
                for (int i = 1; i < 120; i++) if (KeyOf(date.AddDays(i)) != _key) return i;
                return 0;
            }
        }

        private static string KeyOf(DateTime date)
        {
            string id = Months[date.Month - 1];
            // Зима начинается в декабре и продолжается в новом году: это один и тот же сезон.
            int year = date.Month == 12 ? date.Year + 1 : date.Year;
            return id + "_" + year;
        }

        internal void Tick()
        {
            long day = _game.Clock.Day;
            // Перевод часов назад сезон не возвращает.
            if (day <= _day && Current != null) return;
            _day = Math.Max(day, _day);
            string key = KeyOf(Epoch.AddDays(_day));
            if (key == _key && Current != null) return;
            bool switched = _key.Length > 0;
            if (key != _key) Points = 0d;
            _key = key;
            Current = Find(key);
            if (switched && Changed != null) Changed(Current);
        }

        private SeasonDefinition Find(string key)
        {
            string id = key.Substring(0, key.LastIndexOf('_'));
            foreach (SeasonDefinition s in _game.Database.seasons) if (s.id == id) return s;
            return null;
        }

        public bool IsGuest(string customerId) { return Current != null && Array.IndexOf(Current.guests, customerId) >= 0; }

        internal void Subscribe()
        {
            _game.Checkouts.CustomerServed += r => { if (!r.Customer.Scripted) Points += IsGuest(r.Customer.Def.id) ? 3d : 1d; };
            _game.Events.Ended += e => Points += e.Succeeded ? 15d : 8d;
            _game.Quests.Claimed += q => Points += 20d;
        }

        private string Key(RewardStep s) { return "season_" + _key + "_" + s.number; }

        public bool IsClaimed(RewardStep s) { return _game.Rewards.Contains(Key(s)); }
        public bool CanClaim(RewardStep s) { return Current != null && s.number <= StepsOpen && !IsClaimed(s); }

        public int Ready
        {
            get
            {
                int n = 0;
                if (Current != null) foreach (RewardStep s in Current.road) if (CanClaim(s)) n++;
                return n;
            }
        }

        public List<GrantedReward> Claim(RewardStep s) { return CanClaim(s) ? _game.RewardBox.TryGrant(Key(s), s.rewards) : null; }

        public JsonNode Save() { return JsonNode.Object().Set("key", _key).Set("points", Points).Set("day", _day); }

        internal void Load(JsonNode n)
        {
            _key = n["key"].AsString("");
            Points = Math.Max(0d, n["points"].AsDouble());
            _day = Math.Max(0L, n["day"].AsLong());
            Current = _key.IndexOf('_') > 0 ? Find(_key) : null;
            Tick();
        }
    }
}
