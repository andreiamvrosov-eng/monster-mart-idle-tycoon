using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    /// <summary>За что игрок добровольно смотрит рекламу.</summary>
    public enum AdOffer { Coins, Crystals, MoneyBoost, ExperienceBoost, FreeDelivery, StaffBoost, OfflineDouble }

    /// <summary>Рекламная сеть. Награда — только после подтверждённого досмотра.</summary>
    public interface IAdsBackend
    {
        bool Ready { get; }
        /// <summary>Показать ролик; true — досмотрен до конца.</summary>
        void Show(Action<bool> done);
    }

    public sealed class NoAds : IAdsBackend
    {
        public bool Ready { get { return false; } }
        public void Show(Action<bool> done) { done(false); }
    }

    /// <summary>Добровольная реклама с наградой. Никогда не показывается сама.</summary>
    public sealed class RewardedAdsManager
    {
        private readonly GameSimulation _game;
        private long _day;
        private readonly Dictionary<AdOffer, int> _today = new Dictionary<AdOffer, int>();
        private long _shown;
        private bool _busy;

        public event Action<AdOffer, List<GrantedReward>> Rewarded;

        public RewardedAdsManager(GameSimulation game)
        {
            _game = game;
            Backend = new NoAds();
        }

        public IAdsBackend Backend { get; set; }

        /// <summary>Награда за просмотр: игрок видит её до начала.</summary>
        public static RewardItem RewardOf(AdOffer offer)
        {
            switch (offer)
            {
                case AdOffer.Coins: return RewardItem.Coins(500, 60);
                case AdOffer.Crystals: return RewardItem.Crystals(5);
                case AdOffer.MoneyBoost: return RewardItem.Boost(RewardKind.MoneyBoost, 300);
                case AdOffer.ExperienceBoost: return RewardItem.Boost(RewardKind.ExperienceBoost, 300);
                case AdOffer.FreeDelivery: return RewardItem.Boost(RewardKind.FreeDelivery, 300);
                default: return RewardItem.Boost(RewardKind.StaffBoost, 300);
            }
        }

        public const int PerDay = 5;

        private void CheckDay()
        {
            if (_game.Clock.Day <= _day) return;
            _day = _game.Clock.Day;
            _today.Clear();
        }

        public int LeftToday(AdOffer offer)
        {
            CheckDay();
            int n;
            return PerDay - (_today.TryGetValue(offer, out n) ? n : 0);
        }

        public bool CanShow(AdOffer offer) { return Backend.Ready && !_busy && LeftToday(offer) > 0; }

        /// <summary>Показать ролик. Для удвоения дохода за отсутствие награду выдаёт вызывающий.</summary>
        public void Show(AdOffer offer, Action<bool> done)
        {
            if (!CanShow(offer))
            {
                if (done != null) done(false);
                return;
            }
            _busy = true;
            bool answered = false;
            Backend.Show(watched =>
            {
                // Сеть может ответить дважды — засчитываем только первый ответ.
                if (answered) return;
                answered = true;
                _busy = false;
                if (watched)
                {
                    CheckDay();
                    int n;
                    _today[offer] = (_today.TryGetValue(offer, out n) ? n : 0) + 1;
                    _shown++;
                    if (offer != AdOffer.OfflineDouble)
                    {
                        List<GrantedReward> given = _game.RewardBox.TryGrant("ad_" + _shown, new[] { RewardOf(offer) });
                        if (given != null && Rewarded != null) Rewarded(offer, given);
                    }
                }
                if (done != null) done(watched);
            });
        }

        public JsonNode Save()
        {
            JsonNode today = JsonNode.Object();
            foreach (KeyValuePair<AdOffer, int> p in _today) today.Set(p.Key.ToString(), p.Value);
            return JsonNode.Object().Set("day", _day).Set("shown", _shown).Set("today", today);
        }

        internal void Load(JsonNode n)
        {
            _day = Math.Max(0L, n["day"].AsLong());
            _shown = Math.Max(0L, n["shown"].AsLong());
            _today.Clear();
            foreach (AdOffer offer in (AdOffer[])Enum.GetValues(typeof(AdOffer)))
            {
                int count = n["today"][offer.ToString()].AsInt();
                if (count > 0) _today[offer] = count;
            }
        }
    }

    /// <summary>Собственные карточки NOVA Games: работают без интернета, до пяти наград в день, не чаще раза в 10 минут.</summary>
    public sealed class HouseAdsManager
    {
        public const int Cards = 5;
        public const int PerDay = 5;
        public const double Pause = 600d;

        private readonly GameSimulation _game;
        private long _day;
        private int _today;
        private double _last;
        private long _total;

        public HouseAdsManager(GameSimulation game)
        {
            _game = game;
        }

        /// <summary>Номер следующей карточки, 0…4.</summary>
        public int NextCard { get { return (int)(_total % Cards); } }

        public static RewardItem RewardOf(int card) { return card == 1 || card == 3 ? RewardItem.Coins(250, 30) : RewardItem.Crystals(3); }

        public int LeftToday { get { return _game.Clock.Day > _day ? PerDay : Math.Max(0, PerDay - _today); } }
        public double SecondsLeft { get { return Math.Max(0d, Math.Min(Pause, _last + Pause - _game.Clock.Now)); } }
        public bool CanShow { get { return LeftToday > 0 && SecondsLeft <= 0d; } }

        /// <summary>Карточка досмотрена: выдать награду.</summary>
        public List<GrantedReward> Finish(int card)
        {
            if (!CanShow) return null;
            if (_game.Clock.Day > _day)
            {
                _day = _game.Clock.Day;
                _today = 0;
            }
            _today++;
            _last = _game.Clock.Now;
            _total++;
            return _game.RewardBox.TryGrant("house_" + _total, new[] { RewardOf(card) });
        }

        public JsonNode Save() { return JsonNode.Object().Set("day", _day).Set("today", _today).Set("last", _last).Set("total", _total); }

        internal void Load(JsonNode n)
        {
            _day = Math.Max(0L, n["day"].AsLong());
            _today = Math.Max(0, n["today"].AsInt());
            _last = Math.Max(0d, n["last"].AsDouble());
            _total = Math.Max(0L, n["total"].AsLong());
        }
    }
}
