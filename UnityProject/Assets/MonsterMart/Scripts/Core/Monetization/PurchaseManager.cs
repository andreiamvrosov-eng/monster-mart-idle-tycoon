using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    public enum PurchaseResult { Success, Cancelled, Failed, NoInternet, NotReady, AlreadyOwned }

    /// <summary>Кассовый аппарат магазина приложений: Google Play или проверочный.</summary>
    public interface IStoreBackend
    {
        /// <summary>Магазин подключён и готов продавать.</summary>
        bool Ready { get; }
        /// <summary>Проверочные покупки без денег.</summary>
        bool IsTest { get; }
        /// <summary>Настоящая цена от магазина приложений или null.</summary>
        string PriceOf(string productId);
        /// <summary>Начать покупку. Ответ: результат и уникальный номер операции.</summary>
        void Buy(string productId, Action<PurchaseResult, string> done);
        /// <summary>Восстановить прежние покупки: для каждой вызывается обработчик с её именем и номером операции.</summary>
        void Restore(Action<string, string> owned, Action<PurchaseResult> done);
    }

    /// <summary>Покупки ещё не подключены владельцем: игра честно говорит об этом и ничего не списывает.</summary>
    public sealed class NoStore : IStoreBackend
    {
        public bool Ready { get { return false; } }
        public bool IsTest { get { return false; } }
        public string PriceOf(string productId) { return null; }
        public void Buy(string productId, Action<PurchaseResult, string> done) { done(PurchaseResult.NotReady, null); }
        public void Restore(Action<string, string> owned, Action<PurchaseResult> done) { done(PurchaseResult.NotReady); }
    }

    /// <summary>Покупки и постоянные права. Одна операция магазина выдаётся ровно один раз.</summary>
    public sealed class PurchaseManager
    {
        private readonly GameSimulation _game;
        private readonly HashSet<string> _owned = new HashSet<string>(StringComparer.Ordinal);
        private bool _busy;

        public event Action<StoreItemDefinition, List<GrantedReward>> Bought;
        public event Action<StoreItemDefinition, PurchaseResult> Failed;

        public PurchaseManager(GameSimulation game)
        {
            _game = game;
            Backend = new NoStore();
        }

        public IStoreBackend Backend { get; set; }
        public bool Busy { get { return _busy; } }

        public bool Owns(StoreItemDefinition item)
        {
            if (!item.permanent) return false;
            if (_owned.Contains(item.id)) return true;
            // Набор считается купленным, если все его права и вещи уже есть по отдельности.
            foreach (string right in item.rights) if (!Has(right)) return false;
            foreach (RewardItem r in item.rewards) if (r.kind == RewardKind.Cosmetic && !_game.Cosmetics.Owns(r.id)) return false;
            return item.rights.Length > 0 || item.rewards.Count > 0;
        }

        public int OwnedCount { get { return _owned.Count; } }

        /// <summary>Есть ли постоянное право: vip, double_money, double_xp.</summary>
        public bool Has(string right)
        {
            foreach (StoreItemDefinition s in _game.Database.store)
                if (_owned.Contains(s.id) && Array.IndexOf(s.rights, right) >= 0) return true;
            return false;
        }

        /// <summary>Часть набора уже принадлежит игроку — перед покупкой об этом нужно предупредить.</summary>
        public bool PartlyOwned(StoreItemDefinition item)
        {
            if (Owns(item)) return false;
            foreach (string right in item.rights) if (Has(right)) return true;
            foreach (RewardItem r in item.rewards) if (r.kind == RewardKind.Cosmetic && _game.Cosmetics.Owns(r.id)) return true;
            return false;
        }

        public void Buy(StoreItemDefinition item)
        {
            if (_busy) return;
            if (Owns(item))
            {
                if (Failed != null) Failed(item, PurchaseResult.AlreadyOwned);
                return;
            }
            if (Backend.Ready && !Backend.IsTest && !_game.Network.IsOnline)
            {
                if (Failed != null) Failed(item, PurchaseResult.NoInternet);
                return;
            }
            _busy = true;
            Backend.Buy(item.id, (result, operation) =>
            {
                _busy = false;
                if (result == PurchaseResult.Success) Deliver(item, operation);
                else if (Failed != null) Failed(item, result);
            });
        }

        /// <summary>Выдать покупку. Повторный ответ магазина с тем же номером операции ничего не добавит.</summary>
        internal void Deliver(StoreItemDefinition item, string operation)
        {
            if (string.IsNullOrEmpty(operation) || !_game.Rewards.TryRegister("purchase_" + operation)) return;
            if (item.permanent) _owned.Add(item.id);
            ApplyRights();
            var given = new List<GrantedReward>();
            foreach (RewardItem r in item.rewards)
            {
                if (r.kind == RewardKind.Crystals)
                {
                    // Купленные кристаллы хранятся отдельно от бесплатных.
                    _game.Wallet.AddCrystals((long)r.amount, true);
                    given.Add(new GrantedReward { Kind = r.kind, Amount = BigNumber.FromDouble(r.amount), Id = "" });
                }
                else given.AddRange(_game.RewardBox.GrantAll(new[] { r }, "purchase"));
            }
            if (Bought != null) Bought(item, given);
        }

        public void Restore(Action<PurchaseResult> done)
        {
            Backend.Restore((id, operation) =>
            {
                StoreItemDefinition item = _game.Database.StoreItem(id);
                if (item != null && item.permanent) Deliver(item, operation);
            }, done);
        }

        /// <summary>
        /// VIP x1.5, Double Money x2, Double XP x2. Каждый бонус записан под своим именем, поэтому дважды не применится:
        /// VIP вместе с Double Money дают x3.
        /// </summary>
        private void ApplyRights()
        {
            _game.Multipliers.Set(BonusKind.Money, "vip", Has("vip") ? 1.5d : 1d);
            _game.Multipliers.Set(BonusKind.Experience, "vip", Has("vip") ? 1.5d : 1d);
            _game.Multipliers.Set(BonusKind.Money, "double_money", Has("double_money") ? 2d : 1d);
            _game.Multipliers.Set(BonusKind.Experience, "double_xp", Has("double_xp") ? 2d : 1d);
        }

        public JsonNode Save()
        {
            JsonNode a = JsonNode.Array();
            foreach (StoreItemDefinition s in _game.Database.store) if (_owned.Contains(s.id)) a.Add(JsonNode.Of(s.id));
            return a;
        }

        internal void Load(JsonNode n)
        {
            _owned.Clear();
            foreach (JsonNode id in n.Items) if (_game.Database.StoreItem(id.AsString()) != null) _owned.Add(id.AsString());
            ApplyRights();
        }
    }

    /// <summary>Наборы оформления за кристаллы. Состав известен заранее, случайных сундуков нет.</summary>
    public sealed class LimitedShopManager
    {
        private readonly GameSimulation _game;

        public event Action<PackDefinition, List<GrantedReward>> Bought;

        public LimitedShopManager(GameSimulation game)
        {
            _game = game;
        }

        /// <summary>Сезонный набор продаётся только в свой сезон, но через год возвращается.</summary>
        public bool IsAvailable(PackDefinition p) { return p.season.Length == 0 || (_game.Seasons.Current != null && _game.Seasons.Current.id == p.season); }

        public bool Owns(PackDefinition p)
        {
            foreach (RewardItem r in p.rewards) if (r.kind == RewardKind.Cosmetic && !_game.Cosmetics.Owns(r.id)) return false;
            return true;
        }

        /// <summary>Сколько вещей из набора уже есть.</summary>
        public int OwnedParts(PackDefinition p)
        {
            int n = 0;
            foreach (RewardItem r in p.rewards) if (r.kind == RewardKind.Cosmetic && _game.Cosmetics.Owns(r.id)) n++;
            return n;
        }

        public BuyResult Buy(PackDefinition p)
        {
            if (Owns(p)) return BuyResult.AlreadyDone;
            if (!IsAvailable(p)) return BuyResult.NeedShopLevel;
            if (!_game.Wallet.TrySpendCrystals(p.crystals)) return BuyResult.NoMoney;
            List<GrantedReward> given = _game.RewardBox.GrantAll(p.rewards, "pack");
            if (Bought != null) Bought(p, given);
            return BuyResult.Ok;
        }
    }
}
