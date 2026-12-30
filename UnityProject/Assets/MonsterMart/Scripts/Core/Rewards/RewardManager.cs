using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    /// <summary>Что на самом деле получил игрок: монеты уже посчитаны, повторный облик заменён кристаллами.</summary>
    public struct GrantedReward
    {
        public RewardKind Kind;
        public BigNumber Amount;
        public double Seconds;
        public string Id;
        /// <summary>Такой предмет уже был, вместо него выданы кристаллы.</summary>
        public bool Duplicate;
    }

    /// <summary>Единая выдача наград. Каждая выдача проходит через журнал операций, поэтому повторить её нельзя.</summary>
    public sealed class RewardManager
    {
        private readonly GameSimulation _game;

        public event Action<List<GrantedReward>, string> Granted;

        public RewardManager(GameSimulation game)
        {
            _game = game;
        }

        /// <summary>
        /// Выдать награды под уникальным именем операции. Возвращает null, если эта операция уже выполнена.
        /// </summary>
        public List<GrantedReward> TryGrant(string operationId, IList<RewardItem> rewards)
        {
            if (!_game.Rewards.TryRegister(operationId)) return null;
            return GrantAll(rewards, operationId);
        }

        internal List<GrantedReward> GrantAll(IList<RewardItem> rewards, string source)
        {
            var result = new List<GrantedReward>(rewards.Count);
            for (int i = 0; i < rewards.Count; i++) result.Add(Grant(rewards[i]));
            if (Granted != null) Granted(result, source);
            return result;
        }

        /// <summary>Сколько монет даст награда прямо сейчас.</summary>
        public BigNumber CoinsOf(RewardItem item)
        {
            return _game.Economy.SecondsOfProfit(item.seconds, item.amount);
        }

        private GrantedReward Grant(RewardItem item)
        {
            var g = new GrantedReward { Kind = item.kind, Id = item.id, Seconds = item.seconds, Amount = BigNumber.FromDouble(item.amount) };
            switch (item.kind)
            {
                case RewardKind.Coins:
                    g.Amount = CoinsOf(item);
                    _game.Wallet.AddCoins(g.Amount);
                    break;
                case RewardKind.Crystals: _game.Wallet.AddCrystals((long)item.amount); break;
                case RewardKind.Reputation: _game.Wallet.AddReputation((long)item.amount); break;
                case RewardKind.Experience: _game.Experience.Add(item.amount, "reward"); break;
                case RewardKind.Cores: _game.Wallet.AddPrestigeCores((long)item.amount); break;
                case RewardKind.Guest: _game.Customers.Invite(item.id); break;
                case RewardKind.Cosmetic:
                    if (!_game.Cosmetics.Unlock(item.id)) Compensate(ref g, _game.Database.Cosmetic(item.id).duplicate);
                    break;
                case RewardKind.Decor:
                    if (!_game.Decor.Unlock(item.id)) Compensate(ref g, _game.Database.Decor(item.id).duplicate);
                    break;
                default: _game.Boosts.Add(item.kind, item.seconds); break;
            }
            return g;
        }

        private void Compensate(ref GrantedReward g, int crystals)
        {
            g.Kind = RewardKind.Crystals;
            g.Duplicate = true;
            g.Amount = crystals;
            _game.Wallet.AddCrystals(crystals);
        }
    }
}
