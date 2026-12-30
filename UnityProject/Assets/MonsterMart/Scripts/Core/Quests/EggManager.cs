using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    /// <summary>Двадцать пасхалок. Условия проверяются по ходу игры, награда выдаётся один раз. Прав администратора они не дают.</summary>
    public sealed class EggManager
    {
        private readonly GameSimulation _game;
        private int _byteTaps;
        private int _storageTaps;
        private int _dragonsInRow;
        private float _check;

        /// <summary>Пасхалка найдена.</summary>
        public event Action<EggDefinition, List<GrantedReward>> Found;

        public EggManager(GameSimulation game)
        {
            _game = game;
        }

        public bool IsFound(EggDefinition e) { return _game.Rewards.Contains("egg_" + e.id); }

        public int FoundCount
        {
            get
            {
                int n = 0;
                foreach (EggDefinition e in _game.Database.eggs) if (IsFound(e)) n++;
                return n;
            }
        }

        public bool Trigger(string id)
        {
            foreach (EggDefinition e in _game.Database.eggs)
            {
                if (e.id != id || IsFound(e)) continue;
                List<GrantedReward> rewards = _game.RewardBox.TryGrant("egg_" + id, e.rewards);
                if (rewards == null) return false;
                _game.Stats.Count(Metric.Eggs, 1);
                if (Found != null) Found(e, rewards);
                return true;
            }
            return false;
        }

        internal void Subscribe()
        {
            _game.Checkouts.CustomerServed += r =>
            {
                _dragonsInRow = r.Customer.Def.id.IndexOf("dragon", StringComparison.Ordinal) >= 0 ? _dragonsInRow + 1 : 0;
                if (_dragonsInRow >= 3) Trigger("three_dragons");
            };
        }

        // ---------- то, что игрок делает руками ----------

        /// <summary>Нажатия на Байта за эту игру.</summary>
        public int ByteTaps { get { return _byteTaps; } }

        public void TapByte()
        {
            _byteTaps++;
            if (_byteTaps == 10) Trigger("byte_shades");
            if (_byteTaps == 25) Trigger("byte_dance");
            if (_byteTaps == 50) Trigger("byte_enough");
        }

        /// <summary>Байта удерживали нажатым пять секунд — секретный режим.</summary>
        public void HoldByte() { Trigger("byte_mode"); }

        public void TapStorage()
        {
            _storageTaps++;
            if (_storageTaps == 15) Trigger("storage_room");
        }

        public void FindSpaceCat() { Trigger("space_cat"); }
        public void PressHiddenButton() { Trigger("hidden_button"); }

        // ---------- то, что проверяется само ----------

        internal void Tick(float dt)
        {
            _check -= dt;
            if (_check > 0f || _game.Tutorial.IsActive) return;
            _check = 2f;
            if (_game.Stats.ProductSold("batteries") >= 1000) Trigger("battery_robot");
            if (_game.Stats.ItemsSold >= 404) Trigger("sold_404");
            if (_game.Stats.ProductSold("ghost_ice_cream") > 0 && _game.Stats.ProductSold("frozen_lightning") > 0 && _game.Stats.ProductSold("ice_pizza") > 0)
                Trigger("ice_king");
            if (_game.Collections.MetCount >= _game.Database.customers.Count) Trigger("all_customers");
            CheckShelves();
            CheckLooks();
            if (_game.Upgrades.Level("signboard") >= 10 && _game.Upgrades.Level("lighting") >= 10 && _game.Upgrades.Level("decor") >= 10) Trigger("ten_signs");
            if (Placed("byte_statue") && Placed("crystals") && Placed("plant")) Trigger("decor_combo");
            if (FoundCount >= _game.Database.eggs.Count - 1) Trigger("nova_dimension");
        }

        private bool Placed(string id)
        {
            foreach (PlacedDecor p in _game.Decor.Placed) if (p.Def.id == id) return true;
            return false;
        }

        private void CheckShelves()
        {
            ProductStock same = null;
            int count = 0, neon = 0;
            bool single = true;
            foreach (ShelfState s in _game.Building.Shelves)
            {
                if (!s.Built || s.Product == null) continue;
                count++;
                if (same == null) same = s.Product;
                else if (same != s.Product) single = false;
                if (s.VisualTier >= 2) neon++;
            }
            if (count >= 3 && single)
            {
                Trigger("one_product");
                if (same.Def.id == "batteries") Trigger("battery_store");
            }
            // Три неоновые полки в одном зале открывают секретный отдел.
            if (neon >= 3) Trigger("secret_department");
        }

        private void CheckLooks()
        {
            CosmeticsManager c = _game.Cosmetics;
            if (c.Selected(CosmeticKind.Checkout).id == "checkout_golden" && c.Selected(CosmeticKind.Furniture).id == "shelves_golden") Trigger("golden_store");
            string shelf = c.Selected(CosmeticKind.Furniture).id;
            if (c.Selected(CosmeticKind.Checkout).id == "checkout_violet" && (shelf == "shelves_neon" || shelf == "shelves_void")) Trigger("violet_store");
        }

        public JsonNode Save() { return JsonNode.Object().Set("byte", _byteTaps).Set("storage", _storageTaps); }

        internal void Load(JsonNode n)
        {
            _byteTaps = Math.Max(0, n["byte"].AsInt());
            _storageTaps = Math.Max(0, n["storage"].AsInt());
        }
    }
}
