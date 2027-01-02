using System;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>
    /// Отклик на события ядра: всплывающая прибыль, звуки, вибрация, монеты к счётчику,
    /// сообщения и реплики Байта. Состояние игры отсюда не меняется.
    /// </summary>
    public sealed class GameFeedback
    {
        private readonly GameManager _game;
        private readonly GameSimulation _sim;
        private readonly UIManager _ui;
        private readonly ShopView _world;
        private float _coinPitch = 1f, _sinceSale, _angryLine, _richLine = 30f, _sinceFlight, _bellLine, _sinceLucky = 10f;
        public GameFeedback(GameManager game)
        {
            _game = game;
            _sim = game.Sim;
            _ui = game.Ui;
            _world = game.World;
            _sim.Checkouts.Tapped += OnTap;
            _sim.Checkouts.Rang += OnBell;
            _sim.Checkouts.ItemSold += OnItemSold;
            _sim.Checkouts.CustomerServed += OnServed;
            _sim.Combo.StepReached += OnCombo;
            _sim.Combo.TurboStarted += OnTurbo;
            _sim.Combo.TurboEnded += OnTurboEnded;
            _sim.Experience.LevelUp += OnLevelUp;
            _sim.Building.ShopLevelChanged += OnShopLevel;
            _sim.Building.ShelfUpgraded += OnShelfUpgraded;
            _sim.Building.ShelfBuilt += s => OnBuilt();
            _sim.Upgrades.Purchased += OnUpgrade;
            _sim.Inventory.Ordered += OnOrdered;
            _sim.Inventory.Delivered += OnDelivered;
            _sim.Employees.Hired += OnHired;
            _sim.Customers.Discovered += OnDiscovered;
            _sim.Customers.Reacted += OnReaction;
            _sim.FloorCoins.Collected += OnFloorCoin;
        }

        private ByteAssistant Byte { get { return _world.Byte; } }

        /// <summary>Открыть окно, когда игрок освободится.</summary>
        public Action<Func<bool>> Later;

        public void Tick(float dt)
        {
            _sinceSale += dt;
            _sinceFlight += dt;
            _angryLine -= dt;
            _richLine -= dt;
            _bellLine -= dt;
            _sinceLucky += dt;
            if (_sinceSale > 1.6f) _coinPitch = 1f;
        }

        // Касса ---------------------------------------------------------------------------

        private void OnTap(CheckoutStation station, bool success)
        {
            _ui.Hud.PulseScan();
            if (!success) return;
            Haptics.Light();
            AudioManager.Play("tap", 0.55f, 1f + Mathf.Min(0.35f, _sim.Combo.Actions * 0.008f));
            FxSystem.Tap(_world.ControllerOf(station).ScanPoint + Vector3.up * 0.1f);
        }

        /// <summary>Касса свободна: игрок звонит в колокольчик, и гости на улице прибавляют шаг.</summary>
        private void OnBell(CheckoutStation station)
        {
            AudioManager.PlayRare("bell", 0.16f, 0.75f, UnityEngine.Random.Range(0.97f, 1.04f));
            Haptics.Light();
            _ui.Hud.RingBell();
            Vector3 at = _world.ControllerOf(station).RegisterPoint + Vector3.up * 0.3f;
            FxSystem.Wave(at, new Color32(255, 222, 110, 255), 1.9f);
            int answered = 0;
            foreach (CustomerAI guest in _sim.Customers.Active)
            {
                if (guest.State != CustomerState.Approaching || answered >= 3) continue;
                CustomerView view = _world.ViewOf(guest);
                if (view == null) continue;
                answered++;
                FxSystem.Emote(view.Head + Vector3.up * 0.15f, FxSprite.Alert);
            }
            if (_bellLine > 0f || _sim.Tutorial.IsActive) return;
            _bellLine = 90f;
            Byte.Say(L.Get("byte.bell." + UnityEngine.Random.Range(1, 4)), ByteMood.Joy, 3.2f, 0);
        }

        /// <summary>Счастливая продажа: товар, который игрок пробил сам, принёс в десять раз больше.</summary>
        private void OnLucky(SaleInfo sale, Vector3 at)
        {
            _sinceLucky = 0f;
            string times = NumberFormatter.Multiplier(_sim.Config.clicker.luckyProfit);
            Vector2 screen = _ui.WorldLayer.Size;
            _ui.Floats.Announce(new Vector2(screen.x * 0.5f, screen.y * 0.69f), L.Get("ui.lucky", times), UiTheme.Hex(0xFFFBE0), UiTheme.Hex(0xFF8A00), 128f, 1.9f);
            _ui.Floats.Show(at + Vector3.up * 0.85f, "+" + L.Num(sale.Income) + "$", UiTheme.Hex(0xFFFBE0), UiTheme.GoldDark, 104f, 1.9f, true);
            AudioManager.Play("lucky", 0.95f);
            Haptics.Heavy();
            _game.Camera.Shake(0.05f);
            FxSystem.Confetti(at, 60);
            FxSystem.Coins(at, 20);
            FxSystem.Wave(at, new Color32(255, 212, 71, 255), 5f);
            _world.CelebrateSign();
            if (!_ui.PhotoMode) _ui.Flight.Launch("coin", _game.Camera.ToScreen(at), _ui.Hud.CoinTarget, 14, 70f, _ui.Hud.PulseCoins);
            if (_sim.Stats.Value(Metric.Lucky) <= 1d) Tween.After(_game, 1.7f, () => Byte.Say(L.Get("byte.lucky", times), ByteMood.Rich, 4.6f, 1));
        }

        private void OnItemSold(SaleInfo sale)
        {
            _sinceSale = 0f;
            _coinPitch = Mathf.Min(1.5f, _coinPitch + 0.045f);
            Vector3 at = _world.ControllerOf(sale.Station).RegisterPoint + Vector3.up * 0.25f;
            if (sale.Lucky) { OnLucky(sale, at); return; }
            _ui.Floats.Money(at, sale.Income, sale.Multiplier);
            AudioManager.PlayVaried("scan", sale.Manual ? 0.5f : 0.3f, 0.03f);
            AudioManager.Play("coin", sale.Manual ? 0.6f : 0.35f, _coinPitch);
            SaleFx.Sold(at, _sim.Cosmetics.Selected(CosmeticKind.SaleEffect), sale.Manual ? Mathf.Min(9, 3 + (int)sale.Multiplier) : 2);
            // Быстрая касса не должна засыпать экран монетами.
            if (_sinceFlight < 0.12f || _ui.PhotoMode) return;
            _sinceFlight = 0f;
            int coins = sale.Manual ? Mathf.Min(5, 1 + (int)sale.Multiplier) : 1;
            _ui.Flight.Launch("coin", _game.Camera.ToScreen(at), _ui.Hud.CoinTarget, coins, 62f, _ui.Hud.PulseCoins);
        }

        private void OnServed(SaleReceipt receipt)
        {
            AudioManager.PlayVaried("register", 0.55f, 0.04f);
            Vector3 at = _world.ControllerOf(receipt.Station).RegisterPoint + Vector3.up * 0.75f;
            if (receipt.Tip.IsPositive)
            {
                string tip = L.Get("ui.tip", L.Num(receipt.Tip));
                // После счастливой продажи чаевые ждут, пока растает большая надпись.
                Tween.After(_game, _sinceLucky < 1f ? 1.7f : 0f, () => _ui.Floats.Show(at + Vector3.down * 0.5f, tip, UiTheme.Hex(0xFFF7D6), UiTheme.GoldDark, 40f, 1.2f, false));
            }
            SaleFx.Served(at, _sim.Cosmetics.Selected(CosmeticKind.SaleEffect));
            if (receipt.BonusCrystals > 0) GiveCrystals(at, receipt.BonusCrystals);
            CustomerView view = _world.ViewOf(receipt.Customer);
            if (view != null && receipt.Stars >= 5)
            {
                FxSystem.Emote(view.Head + Vector3.up * 0.15f, FxSprite.GoldStar, 3);
                AudioManager.PlayRare("star", 0.5f, 0.4f);
            }
            if (_sim.Tutorial.IsActive || _richLine > 0f || receipt.Total < _sim.Stats.BestReceipt || _sim.Stats.CustomersServed < 8) return;
            _richLine = 60f;
            Byte.Say(L.Get("byte.rich_customer"), ByteMood.Rich, 3.2f, 0);
        }

        private void GiveCrystals(Vector3 from, int count)
        {
            FxSystem.Crystals(from, Mathf.Min(6, 1 + count));
            AudioManager.Play("crystal", 0.8f);
            _ui.Flight.Launch("crystal", _game.Camera.ToScreen(from), _ui.Hud.CrystalTarget, Mathf.Min(5, count), 70f, _ui.Hud.PulseCrystals);
        }

        private void OnFloorCoin(FloorCoin coin, bool byPlayer)
        {
            Vector3 at = WorldMath.At(coin.Position, 0.35f);
            _ui.Floats.Money(at, coin.Amount, 1d);
            FxSystem.Coins(at, 4);
            AudioManager.Play("coin", 0.7f, 1.2f);
            _ui.Flight.Launch("coin", _game.Camera.ToScreen(at), _ui.Hud.CoinTarget, 1, 62f, _ui.Hud.PulseCoins);
        }

        // Комбо и TURBO -------------------------------------------------------------------

        private void OnCombo(int step, double multiplier)
        {
            bool strong = step >= 3;
            _ui.Floats.Announce(_ui.Hud.ComboPoint, L.Get("ui.combo_step", NumberFormatter.Multiplier(multiplier)), strong ? UiTheme.Hex(0xFFF7D6) : UiTheme.White, strong ? UiTheme.GoldDark : UiTheme.Neon, 76f + step * 6f, 1.15f);
            AudioManager.Play("combo", 0.8f, 0.9f + step * 0.08f);
            FxSystem.Wave(_world.Checkout.Position + Vector3.up * 0.9f, strong ? new Color32(255, 212, 71, 255) : new Color32(168, 85, 247, 255), 2.4f + step * 0.3f);
            FxSystem.Sparkle(_world.Checkout.ScanPoint, new Color32(255, 226, 120, 255), 6 + step * 3, 0.6f);
            _game.Camera.Shake(0.012f + step * 0.006f);
            Haptics.Medium();
        }

        private void OnTurbo()
        {
            Vector3 at = _world.Checkout.Position + Vector3.up * 1.9f;
            _ui.Floats.Announce(_ui.WorldLayer.Size * 0.5f, "TURBO!", UiTheme.Hex(0xFFFBE0), UiTheme.Hex(0xFF8A00), 170f, 1.9f);
            AudioManager.Play("turbo_start");
            _game.Audio.SetTempo(1.12f);
            _game.Camera.Shake(0.05f);
            Haptics.Heavy();
            FxSystem.Wave(at, new Color32(255, 212, 71, 255), 6f);
            FxSystem.Confetti(at, 50);
            FxSystem.Coins(at, 14);
            Byte.Feel(ByteMood.Turbo, _sim.Combo.TurboLeft);
            // Реплика — после большой надписи, чтобы облачко её не закрывало.
            Tween.After(_game, 1.7f, () => { if (_sim.Combo.TurboActive) Byte.Say(L.Get("byte.turbo"), ByteMood.Turbo, 3f, 1); });
            _world.CelebrateSign();
        }

        private void OnTurboEnded()
        {
            AudioManager.Play("turbo_end", 0.8f);
            _game.Audio.SetTempo(1f);
        }

        // Прогресс -------------------------------------------------------------------------

        private void OnLevelUp(LevelReward reward)
        {
            string gift = reward.Coins.IsPositive ? "<coin> +" + L.Num(reward.Coins) + (reward.Crystals > 0 ? "   <crystal> +" + reward.Crystals : "") : "";
            Vector3 at = Byte.Visible ? Byte.Position + Vector3.up * 0.3f : new Vector3(_world.Plan.Home.x, 1.5f, _world.Plan.Home.y);
            FxSystem.Confetti(at, 30);
            Haptics.Medium();
            if (reward.NewRank != null && !_sim.Tutorial.IsActive)
            {
                // Окно не должно закрывать великана или открытую панель: оно дождётся спокойной минуты.
                Later(() => { _ui.LevelUp.ShowRank(reward.NewRank, reward); return true; });
                return;
            }
            AudioManager.Play("levelup", 0.75f);
            _ui.Toasts.Show("star", L.Get("ui.level_up", reward.Level), gift, UiTheme.Gold, 2.6f);
            if (_sim.Tutorial.IsActive || _richLine > 0f) return;
            _richLine = 45f;
            Byte.Say(L.Get("byte.level_up"), ByteMood.Rich, 3f, 0);
        }

        private void OnShopLevel(int level)
        {
            _ui.CloseSheet();
            _game.Camera.GoHome();
            _game.Camera.Shake(0.06f);
            AudioManager.Play("build");
            Haptics.Heavy();
            _world.CelebrateSign();
            Byte.Say(L.Get("byte.expanded"), ByteMood.Proud, 3.4f, 1);
            Tween.After(_game, 1.5f, () => _ui.LevelUp.ShowShop(level));
            _game.MarkDirty();
        }

        private void OnShelfUpgraded(ShelfState shelf, int before)
        {
            AudioManager.Play("upgrade", 0.8f, 1f + Mathf.Min(0.3f, shelf.Level * 0.004f));
            Haptics.Medium();
            if (shelf.TierAt(shelf.Level) > shelf.TierAt(before) && shelf.VisualTier == shelf.TierAt(shelf.Level)) NewLook(_world.ControllerOf(shelf).BadgePoint);
            _game.MarkDirty();
        }

        private void OnUpgrade(UpgradeDefinition def, int before)
        {
            AudioManager.Play("upgrade", 0.8f);
            Haptics.Medium();
            if (def.TierAt(_sim.Upgrades.Level(def.id)) > def.TierAt(before)) NewLook(def.id == "storage" ? _world.Storage.Top : def.id == "checkout" ? _world.Checkout.Position + Vector3.up * 1.7f : _world.Plan.Sign + Vector3.back * 0.5f);
            _game.MarkDirty();
        }

        private void NewLook(Vector3 at)
        {
            _ui.Floats.Show(at, L.Get("ui.new_look_now"), UiTheme.White, UiTheme.Gold, 56f, 1.7f, true);
            AudioManager.Play("build", 0.7f);
            _game.Camera.Shake(0.02f);
        }

        private void OnBuilt()
        {
            AudioManager.Play("build", 0.9f);
            Haptics.Heavy();
            _game.Camera.Shake(0.03f);
            Byte.Say(L.Get("byte.new_shelf"), ByteMood.Joy, 3f, 1);
            _game.MarkDirty();
        }

        private void OnHired(EmployeeState e)
        {
            AudioManager.Play("reward", 0.9f);
            Haptics.Heavy();
            _ui.CloseSheet();
            bool cashier = e.Def.role == EmployeeRole.Cashier;
            string about = cashier ? L.Get("ui.staff.hired") : L.Get("ui.role." + e.Def.role.ToString().ToLowerInvariant()) + ". " + L.Get("ui.staff.joined");
            _ui.Toasts.Show("employee_" + e.Def.id, L.Get(e.Def.NameKey), about, UiTheme.Gold, 3.4f);
            if (!_sim.Tutorial.IsActive) Byte.Say(L.Get(cashier ? "byte.hired" : "byte.team." + UnityEngine.Random.Range(1, 4)), ByteMood.Joy, 3.4f, 1);
            _game.MarkDirty();
        }

        // Товары и покупатели --------------------------------------------------------------

        private void OnOrdered(DeliveryOrder order)
        {
            _game.MarkDirty();
            if (order.Emergency) Byte.Say(L.Get("byte.emergency"), ByteMood.Suspicious, 4f, 1);
        }

        private void OnDelivered(DeliveryOrder order)
        {
            _ui.Floats.Show(_world.Storage.Top + Vector3.up * 0.3f, "+" + order.Units, UiTheme.White, UiTheme.Teal, 50f, 1.1f, false);
        }

        private void OnDiscovered(CustomerDefinition def, int crystals)
        {
            // Первый зомби — часть сценки обучения, отдельное сообщение только отвлечёт.
            if (_sim.Tutorial.IsActive && _sim.Stats.CustomersServed == 0) return;
            AudioManager.Play("reward", 0.6f);
            _ui.Toasts.Show("customer_" + def.id, L.Get("ui.new_guest_toast", L.Get(def.NameKey)), L.Get(def.AbilityKey, L.Num(def.AbilityValue)) + (crystals > 0 ? "  <crystal>\u00A0+" + crystals : ""), UiTheme.Teal, 3.6f);
            if (crystals > 0) _ui.Hud.PulseCrystals();
        }

        private void OnReaction(CustomerAI customer, CustomerReaction reaction)
        {
            if (reaction != CustomerReaction.Angry || _angryLine > 0f || _sim.Tutorial.IsActive) return;
            _angryLine = 40f;
            Byte.Say(L.Get("byte.angry"), ByteMood.Scared, 3.4f, 1);
        }
    }
}
