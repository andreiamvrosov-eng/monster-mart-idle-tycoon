using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    /// <summary>Продан один товар.</summary>
    public struct SaleInfo
    {
        public CustomerAI Customer;
        public ProductStock Product;
        public BigNumber Income;
        public double Multiplier;
        /// <summary>true — продажу завершило нажатие игрока, false — кассир.</summary>
        public bool Manual;
        public int ItemsLeft;
    }

    /// <summary>Покупатель полностью обслужен.</summary>
    public struct SaleReceipt
    {
        public CustomerAI Customer;
        public BigNumber Total;
        public BigNumber Tip;
        public int Stars;
        public int Items;
        public int BonusCrystals;
    }

    /// <summary>Касса: очередь с закреплёнными местами, сканирование товаров, приём оплаты.</summary>
    public sealed class CheckoutStation
    {
        private readonly GameSimulation _game;
        private readonly List<CustomerAI> _queue = new List<CustomerAI>();
        private float _pause;

        public event Action<CustomerAI> ServiceStarted;
        public event Action<SaleInfo> ItemSold;
        public event Action<SaleReceipt> CustomerServed;
        /// <summary>Нажатие: true — было кого обслуживать.</summary>
        public event Action<bool> Tapped;

        public CheckoutStation(GameSimulation game)
        {
            _game = game;
        }

        public List<CustomerAI> Queue { get { return _queue; } }
        public int QueueCapacity { get { return _game.Building.Layout.Queue.Count; } }
        public bool HasRoom { get { return _queue.Count < QueueCapacity; } }

        /// <summary>Готовность текущего товара, 0…1.</summary>
        public float Progress { get; private set; }
        public int ItemsScanned { get; private set; }

        /// <summary>Покупатель, который уже стоит у кассы и ждёт сканирования.</summary>
        public CustomerAI Current
        {
            get { return _queue.Count > 0 && _queue[0].State == CustomerState.AtCheckout ? _queue[0] : null; }
        }

        public bool TryJoin(CustomerAI customer)
        {
            if (!HasRoom || _queue.Contains(customer)) return false;
            _queue.Add(customer);
            return true;
        }

        public int IndexOf(CustomerAI customer) { return _queue.IndexOf(customer); }

        internal void Leave(CustomerAI customer)
        {
            int index = _queue.IndexOf(customer);
            if (index < 0) return;
            _queue.RemoveAt(index);
            if (index == 0) ResetProgress();
        }

        internal void Arrived(CustomerAI customer)
        {
            ResetProgress();
            _pause = _game.Config.clicker.serveCooldown;
            if (ServiceStarted != null) ServiceStarted(customer);
        }

        private void ResetProgress()
        {
            Progress = 0f;
            ItemsScanned = 0;
        }

        /// <summary>Скорость автоматической работы кассы, товаров в секунду.</summary>
        public float AutoRate
        {
            get
            {
                float rate = _game.Employees.CashierRate;
                return rate <= 0f ? 0f : rate * (float)_game.Upgrades.Effect(UpgradeEffect.CheckoutSpeed) * _game.Combo.SpeedMultiplier;
            }
        }

        public float TapWork
        {
            get
            {
                if (_game.Tutorial.Step == TutorialStep.ServeFirst) return 1f;
                return _game.Config.clicker.tapWork * (float)_game.Upgrades.Effect(UpgradeEffect.TapPower) *
                       _game.Combo.SpeedMultiplier;
            }
        }

        public bool Tap()
        {
            bool success = Current != null;
            if (success)
            {
                _game.Stats.Taps++;
                _game.Combo.RegisterAction();
                AddWork(TapWork, true);
            }

            if (Tapped != null) Tapped(success);
            return success;
        }

        internal void Tick(float dt)
        {
            if (Current == null) return;
            if (_pause > 0f)
            {
                _pause -= dt;
                return;
            }

            float rate = AutoRate;
            if (rate > 0f) AddWork(rate * dt, false);
        }

        private void AddWork(float work, bool manual)
        {
            CustomerAI customer = Current;
            if (customer == null) return;
            if (customer.Def.ability == CustomerAbility.SelfScan) work *= Math.Max(1f, customer.Def.abilityPower);

            while (work > 0f && ItemsScanned < customer.Basket.Count)
            {
                float need = 1f - Progress;
                if (work < need)
                {
                    Progress += work;
                    return;
                }

                work -= need;
                Progress = 0f;
                SellItem(customer, manual);
            }

            if (ItemsScanned >= customer.Basket.Count) Finish(customer);
        }

        private void SellItem(CustomerAI customer, bool manual)
        {
            BasketItem item = customer.Basket[ItemsScanned++];
            double multiplier = _game.Economy.SaleMultiplier(manual);
            BigNumber income = (item.Price * multiplier).Round();

            _game.Wallet.AddCoins(income);
            _game.Economy.RegisterProfit(income - item.Cost);
            _game.Stats.ItemsSold++;
            _game.Stats.TotalEarned += income;
            item.Product.SoldTotal++;
            item.Product.RevenueTotal += income;
            customer.Paid += income;
            _game.Experience.Add(_game.Config.progress.xpSale, "sale");

            if (ItemSold != null)
            {
                ItemSold(new SaleInfo
                {
                    Customer = customer, Product = item.Product, Income = income, Multiplier = multiplier,
                    Manual = manual, ItemsLeft = customer.Basket.Count - ItemsScanned
                });
            }
        }

        private void Finish(CustomerAI customer)
        {
            var receipt = new SaleReceipt
            {
                Customer = customer, Total = customer.Paid, Items = customer.Basket.Count, Stars = customer.Stars
            };

            CustomerFlowConfig cfg = _game.Config.customers;
            if (customer.Satisfaction >= cfg.happyThreshold)
            {
                double tip = cfg.happyTip;
                if (customer.Def.ability == CustomerAbility.SpeedTipper && customer.QueueWait < 10f)
                    tip += customer.Def.abilityPower;
                receipt.Tip = (customer.Paid * tip).Round();
                _game.Wallet.AddCoins(receipt.Tip);
                _game.Economy.RegisterProfit(receipt.Tip);
                _game.Stats.TotalEarned += receipt.Tip;
                _game.Wallet.AddReputation(1);
            }

            if (customer.Def.ability == CustomerAbility.CrystalSpark && _game.Random.Chance(customer.Def.abilityPower))
            {
                receipt.BonusCrystals = 1;
                _game.Wallet.AddCrystals(1);
            }

            _game.Stats.CustomersServed++;
            if (receipt.Total > _game.Stats.BestReceipt) _game.Stats.BestReceipt = receipt.Total;

            _queue.RemoveAt(0);
            ResetProgress();
            customer.OnServed();
            if (CustomerServed != null) CustomerServed(receipt);
        }

        internal void Clear()
        {
            _queue.Clear();
            ResetProgress();
        }
    }
}
