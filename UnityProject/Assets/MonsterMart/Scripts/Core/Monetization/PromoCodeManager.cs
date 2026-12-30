using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace MonsterMart.Core
{
    public enum PromoResult { Success, AlreadyUsed, NotFound, NoInternet }

    /// <summary>Сервер промокодов владельца. Пока он не подключён, действуют коды, встроенные в игру.</summary>
    public interface IPromoServer
    {
        /// <summary>Проверить код. Ответ: результат и награды.</summary>
        void Check(string code, Action<PromoResult, List<RewardItem>> done);
    }

    /// <summary>
    /// Промокоды. Встроенные коды хранятся только в виде отпечатков SHA-256, а не открытым текстом.
    /// Каждый код действует один раз; пробелы и регистр букв не важны.
    /// </summary>
    public sealed class PromoCodeManager
    {
        private sealed class BuiltIn
        {
            public string Hash;
            public RewardItem[] Rewards;
        }

        private static readonly BuiltIn[] Codes =
        {
            new BuiltIn
            {
                Hash = "3543b26a10a3475541fa874642cf67b76d1311f3014e236af1b2e93935f0a4c7", Rewards = new[] { RewardItem.Coins(5000, 0), RewardItem.Crystals(50), RewardItem.Look("sticker_nova") }
            },
            new BuiltIn
            {
                Hash = "eb06dd8ad537b6970211f6ae3c65c5eb337cd807a96a406b984bfd5cbceb8d02", Rewards = new[] { RewardItem.Coins(10000, 0), RewardItem.Crystals(100), RewardItem.Look("checkout_golden") }
            }
        };

        private readonly GameSimulation _game;

        public PromoCodeManager(GameSimulation game)
        {
            _game = game;
        }

        public IPromoServer Server { get; set; }

        /// <summary>Убирает пробелы и приводит буквы к заглавным.</summary>
        public static string Normalize(string code)
        {
            if (code == null) return "";
            var sb = new StringBuilder(code.Length);
            foreach (char c in code) if (!char.IsWhiteSpace(c)) sb.Append(char.ToUpperInvariant(c));
            return sb.ToString();
        }

        public static string HashOf(string code)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes("monster-mart:" + Normalize(code)));
                var sb = new StringBuilder(64);
                foreach (byte b in bytes) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        public void Activate(string code, Action<PromoResult, List<GrantedReward>> done)
        {
            string normalized = Normalize(code);
            if (normalized.Length == 0 || normalized.Length > 40)
            {
                done(PromoResult.NotFound, null);
                return;
            }
            string hash = HashOf(normalized);
            foreach (BuiltIn b in Codes)
            {
                if (b.Hash != hash) continue;
                Finish(hash, b.Rewards, done);
                return;
            }
            if (Server == null)
            {
                done(PromoResult.NotFound, null);
                return;
            }
            if (!_game.Network.IsOnline)
            {
                done(PromoResult.NoInternet, null);
                return;
            }
            Server.Check(normalized, (result, rewards) =>
            {
                if (result == PromoResult.Success && rewards != null) Finish(hash, rewards, done);
                else done(result, null);
            });
        }

        private void Finish(string hash, IList<RewardItem> rewards, Action<PromoResult, List<GrantedReward>> done)
        {
            List<GrantedReward> given = _game.RewardBox.TryGrant("promo_" + hash.Substring(0, 16), rewards);
            done(given == null ? PromoResult.AlreadyUsed : PromoResult.Success, given);
        }
    }
}
