using System;
using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>
    /// Отклик на события магазина, миры, задания, награды, покупки и связь: сообщения, окна наград, реплики Байта.
    /// Окна открываются сами, только когда игрок ничем не занят, и по одному.
    /// </summary>
    public sealed class EventFeedback
    {
        private const float WindowPause = 0.9f;

        private readonly GameManager _game;
        private readonly GameSimulation _sim;
        private readonly UIManager _ui;
        private readonly ShopView _world;
        private readonly Queue<Func<bool>> _windows = new Queue<Func<bool>>();
        private float _wait = 1.2f, _achievements, _stars, _dirt, _gift = 4f;
        private string _season;
        private bool _toldOffline, _toldGift;

        public EventFeedback(GameManager game)
        {
            _game = game;
            _sim = game.Sim;
            _ui = game.Ui;
            _world = game.World;

            _sim.Events.Started += OnStarted;
            _sim.Events.Ended += OnEnded;
            _sim.Events.PickupGone += OnPickup;
            _sim.Events.CargoDropped += OnCargo;
            _sim.Events.GiantPaid += OnGiantPaid;
            _sim.Events.Teased += OnTeased;
            _sim.Street.BusComing += OnBus;
            _sim.Street.Tipped += OnTip;
            _world.Street.StopTouched += OnStop;
            _sim.Customers.Absorbed += OnAbsorbed;
            _sim.Worlds.Travelled += OnTravelled;
            _sim.Worlds.Completed += OnWorldCompleted;
            _sim.Quests.Completed += OnQuest;
            _sim.Quests.Claimed += OnQuestClaimed;
            _sim.Achievements.Unlocked += OnAchievement;
            _sim.Collections.StarEarned += OnStar;
            _sim.Collections.SetCompleted += OnSet;
            _sim.Eggs.Found += OnEgg;
            _sim.Checkouts.StationBuilt += OnStation;
            _sim.Checkouts.StationBroken += OnBroken;
            _sim.Checkouts.StationRepaired += OnRepaired;
            _sim.Litter.Dropped += OnLitter;
            _sim.Inventory.Returned += OnReturned;
            _sim.Seasons.Changed += OnSeason;
            _sim.Network.Changed += OnNetwork;
            _sim.Prestige.Performed += OnPrestige;
            _sim.Ads.Rewarded += (offer, list) => _ui.Reward.Show("advert", L.Get("ui.look.prize"), L.Get("ui.house.thanks"), "", UiTheme.Gold, list, false);
            _sim.LimitedShop.Bought += OnPack;
            _sim.Purchases.Bought += OnBought;
            _sim.Purchases.Failed += OnPurchaseFailed;
            _season = _sim.Seasons.Current != null ? _sim.Seasons.Current.id : null;
        }

        private ByteAssistant Byte { get { return _world.Byte; } }
        private ShopPlan Plan { get { return _world.Plan; } }
        private bool Quiet { get { return _sim.Tutorial.IsActive || _game.InIntro; } }

        /// <summary>Открыть окно, когда игрок освободится. Обработчик возвращает, открылось ли оно.</summary>
        public void Later(Func<bool> open) { _windows.Enqueue(open); }

        /// <summary>Показать доход за отсутствие: при запуске и после возвращения в игру.</summary>
        public void OnReturn()
        {
            if (_sim.Offline.Pending == null) return;
            _wait = Mathf.Max(_wait, 0.5f);
            Later(() => _sim.Offline.Pending != null && _ui.Offline.Open());
        }

        public void Tick(float dt)
        {
            _achievements -= dt;
            _stars -= dt;
            _dirt -= dt;
            TickWindows(dt);
            TickGift(dt);
            if (Free && _windows.Count == 0 && _sim.Events.TeaserReady && _sim.Street.Phase == BusPhase.Away) _sim.Events.StartTeaser();
        }

        /// <summary>Игрок смотрит на магазин: ни окон, ни разделов, ни обучения.</summary>
        private bool Free { get { return !Quiet && !_ui.ModalOpen && !_ui.Busy && _ui.Opened == SheetKind.None && _sim.Events.Giant == null; } }
        private void TickWindows(float dt)
        {
            if (!Free)
            {
                _wait = WindowPause;
                return;
            }
            _wait -= dt;
            if (_wait > 0f) return;
            while (_windows.Count > 0)
                if (_windows.Dequeue()()) { _wait = WindowPause; return; }
        }

        /// <summary>Один раз за игру Байт напоминает о подарке, когда связь подтвердила, что он готов.</summary>
        private void TickGift(float dt)
        {
            if (_toldGift || Quiet || !_sim.Daily.CanClaim) return;
            _gift -= dt;
            if (_gift > 0f || _ui.ModalOpen || _ui.Busy || Byte.Talking) return;
            _toldGift = Byte.Say(L.Get("byte.gift"), ByteMood.Love, 4f, 1);
            if (!_toldGift) _gift = 5f;
        }

        private void Say(string key, ByteMood mood, float seconds, float delay)
        {
            Tween.After(_game, delay, () => Byte.Say(L.Get(key), mood, seconds, 1));
        }

        // События магазина ----------------------------------------------------------------

        private void OnStarted(ShopEvent e)
        {
            if (_game.InIntro) return;
            string text = e.Goal > 0 && e.Id == EventManager.Zombies ? L.Get(e.Def.DescriptionKey, e.Goal) : L.Get(e.Def.DescriptionKey);
            GiantVisit giant = _sim.Events.Giant;
            string name = e.Id == EventManager.GiantId && giant != null ? L.Get(e.Def.NameKey) + ": " + L.Get(giant.Guest.NameKey) : L.Get(e.Def.NameKey);
            _ui.Toasts.Show(Art.Event(e.Id), name, text, UiTheme.Parse(e.Def.color), 4.2f);
            AudioManager.Play("event_" + e.Id, 0.9f);
            _game.Audio.SetMood(TempoOf(e.Id));
            Haptics.Heavy();
            Say("byte.event." + e.Id, MoodOf(e.Id), 4.4f, e.Id == EventManager.GiantId ? 2.4f : 1.1f);
            _game.MarkDirty();
        }

        private static float TempoOf(string id)
        {
            switch (id)
            {
                case EventManager.Gravity: return 0.93f;
                case EventManager.Reverse: return 0.87f;
                case EventManager.BlackHole: return 0.84f;
                case EventManager.GoldenMinute:
                case EventManager.Festival: return 1.06f;
                default: return 1f;
            }
        }

        private static ByteMood MoodOf(string id)
        {
            switch (id)
            {
                case EventManager.GoldenMinute: return ByteMood.Rich;
                case EventManager.GiantId:
                case EventManager.DragonDay:
                case EventManager.BlackHole: return ByteMood.Scared;
                case EventManager.Gravity:
                case EventManager.Reverse:
                case EventManager.GiantsShop:
                case EventManager.GoldenGuest: return ByteMood.Surprise;
                case EventManager.PortalId:
                case EventManager.Riot: return ByteMood.Suspicious;
                case EventManager.Festival:
                case EventManager.SpaceDelivery: return ByteMood.Laugh;
                default: return ByteMood.Joy;
            }
        }

        private void OnEnded(ShopEvent e)
        {
            _game.Audio.SetMood(1f);
            if (_game.InIntro || e.Id == EventManager.GiantId) return;
            string won = "";
            if (e.Coins.IsPositive) won = "<coin>\u00A0+" + L.Num(e.Coins);
            if (e.Crystals > 0) won += (won.Length > 0 ? "   " : "") + "<crystal>\u00A0+" + e.Crystals;
            _ui.Toasts.Show(Art.Event(e.Id), L.Get(e.Id == EventManager.Riot && e.Succeeded ? "ui.wires.done" : e.Succeeded ? "ui.events.won" : "ui.events.over"), won, e.Succeeded ? UiTheme.Gold : UiTheme.Violet, 3.2f);
            AudioManager.Play(e.Succeeded ? "reward" : "turbo_end", 0.8f);
            if (e.Coins.IsPositive && !_ui.PhotoMode) _ui.Flight.Launch("coin", new Vector2(Screen.width * 0.5f, Screen.height * 0.72f), _ui.Hud.CoinTarget, e.Succeeded ? 10 : 5, 62f, _ui.Hud.PulseCoins);
            _game.MarkDirty();
        }

        private void OnPickup(Pickup p, bool caught)
        {
            if (!caught) return;
            Vector3 at = WorldMath.At(p.Position, 1f);
            if (p.Kind == PickupKind.Crystal) _ui.Flight.Launch("crystal", _game.Camera.ToScreen(at), _ui.Hud.CrystalTarget, 1, 76f, _ui.Hud.PulseCrystals);
            else
            {
                _ui.Floats.Money(at, p.Coins, 2d);
                _ui.Flight.Launch("coin", _game.Camera.ToScreen(at), _ui.Hud.CoinTarget, 3, 62f, _ui.Hud.PulseCoins);
            }
        }

        private void OnCargo(int units)
        {
            if (units <= 0) return;
            _ui.Toasts.Show("saucer", L.Get("ui.events.cargo", units), "", UiTheme.Teal, 3f);
            _ui.Floats.Show(_world.Storage.Top + Vector3.up * 0.4f, "+" + units, UiTheme.White, UiTheme.Teal, 70f, 1.6f, true);
        }

        private void OnGiantPaid(GiantVisit visit)
        {
            _ui.Floats.Announce(_ui.WorldLayer.Size * 0.5f + Vector2.up * 120f, "+" + L.Num(visit.Payment) + "$", UiTheme.Hex(0xFFFBE0), UiTheme.Hex(0xFF8A00), 150f, 2.6f);
            AudioManager.Play("reward");
            Haptics.Heavy();
            _ui.Flight.Launch("coin", new Vector2(Screen.width * 0.5f, Screen.height * 0.55f), _ui.Hud.CoinTarget, 22, 74f, _ui.Hud.PulseCoins);
            if (!visit.Finale) Say("byte.giant_paid", ByteMood.Rich, 3.6f, 2.2f);
            _game.MarkDirty();
        }

        /// <summary>Первая встреча с великаном: он только заглядывает в магазин и обещает вернуться.</summary>
        private void OnTeased(bool started)
        {
            if (started)
            {
                _ui.Toasts.Show(Art.Event(EventManager.GiantId), L.Get("ui.giant.peek"), "", UiTheme.Violet, 4f);
                AudioManager.Play("event_" + EventManager.GiantId, 0.9f);
                Haptics.Heavy();
                Say("byte.giant.peek", ByteMood.Scared, 3.8f, 2.6f);
                return;
            }
            Byte.Say(L.Get("byte.giant.promise", _sim.Database.Event(EventManager.GiantId).requiredShopLevel), ByteMood.Surprise, 5f, 1);
            _game.MarkDirty();
        }

        // Улица ---------------------------------------------------------------------------

        private void OnBus(int guests)
        {
            _ui.Toasts.Show("bus", L.Get("ui.bus.coming"), L.Get("ui.bus.guests", guests), UiTheme.Teal, 3.4f);
            AudioManager.Play("horn_bus", 0.75f);
            if (_sim.Stats.Value(Metric.Buses) <= 1d) Say("byte.bus", ByteMood.Joy, 4f, 1.6f);
        }

        private void OnTip(Vec2 at)
        {
            FxSystem.Coins(WorldMath.At(at, 0.5f), 3);
            AudioManager.Play("coin", 0.55f, 1.15f);
        }

        /// <summary>Знак остановки отвечает, когда приедет автобус.</summary>
        private void OnStop()
        {
            _ui.Toasts.Hint("clock", _sim.Street.Phase == BusPhase.Away ? L.Get("ui.bus.next", NumberFormatter.Time(_sim.Street.NextBusIn)) : L.Get("ui.bus.here"));
        }

        private void OnAbsorbed(CustomerAI guest, ShelfState shelf, int units, BigNumber paid)
        {
            ShelfController view = _world.ControllerOf(shelf);
            if (view != null && paid.IsPositive) _ui.Floats.Money(view.BadgePoint, paid, 3d);
        }

        // Миры ------------------------------------------------------------------------------

        private void OnTravelled(WorldDefinition world, bool first)
        {
            if (first && world.number > 1) Say("byte.world." + world.number, ByteMood.Surprise, 4.6f, 1.8f);
            _game.MarkDirty();
        }

        private void OnWorldCompleted(WorldDefinition world, int crystals)
        {
            var list = new List<GrantedReward> { new GrantedReward { Kind = RewardKind.Crystals, Amount = BigNumber.FromDouble(crystals), Id = "" } };
            string bonus = NumberFormatter.Percent(_sim.Config.worlds.completedProfit);
            Later(() =>
            {
                _ui.Reward.Show(Art.World(world.number), L.Get("ui.worlds.finished"), L.Get(world.NameKey), L.Get("ui.worlds.finished_text", bonus), UiTheme.Parse(world.color), list, true);
                return true;
            });
            _game.MarkDirty();
        }

        private void OnPrestige(long cores)
        {
            Say("byte.intro", ByteMood.Proud, 3.6f, 2.4f);
            _game.MarkDirty();
        }

        // Задания, достижения, коллекция, секреты -------------------------------------------

        private void OnQuest(ActiveQuest quest)
        {
            if (_game.InIntro) return;
            _ui.Toasts.Show("quests", L.Get("ui.quests.done"), L.Get(quest.TextKey, L.Num(quest.Target)), UiTheme.Green, 3f);
            AudioManager.Play("quest", 0.8f);
        }

        private void OnQuestClaimed(ActiveQuest quest) { _game.MarkDirty(); }

        private void OnAchievement(AchievementDefinition a)
        {
            // В начале игры достижения сыплются одно за другим: показываем не чаще раза в двенадцать секунд.
            if (Quiet || _achievements > 0f) return;
            _achievements = 12f;
            _ui.Toasts.Show("trophy", L.Get("ui.achievements.unlocked"), L.Get(a.NameKey) + "  <crystal>\u00A0+" + a.crystals, UiTheme.Gold, 2.8f);
            AudioManager.Play("quest", 0.7f, 1.12f);
        }

        private void OnStar(CustomerDefinition guest, int stars, int crystals)
        {
            // Первая звезда — это знакомство, о нём уже есть отдельное сообщение.
            if (Quiet || stars <= 1 || _stars > 0f) return;
            _stars = 8f;
            _ui.Toasts.Show("customer_" + guest.id, L.Get("ui.collection.star"), L.Get(guest.NameKey) + "  <star>\u00A0" + stars + "  <crystal>\u00A0+" + crystals, UiTheme.Gold, 3f);
            AudioManager.Play("star", 0.8f);
        }

        private void OnSet(Rarity rarity)
        {
            _ui.Toasts.Show("album", L.Get("ui.collection.set_done"), Art.NameOf(rarity) + ". " + L.Get("ui.collection.set_bonus", NumberFormatter.Percent(_sim.Config.collections.setProfit)), Art.Of(rarity), 5f);
            AudioManager.Play("levelup", 0.9f);
        }

        private void OnEgg(EggDefinition egg, List<GrantedReward> list)
        {
            AudioManager.Play("secret", 0.9f);
            Later(() =>
            {
                _ui.Reward.Show(Art.Egg(egg), L.Get("ui.egg.title"), L.Get(egg.NameKey), "", Art.Of(Rarity.Secret), list, true);
                return true;
            });
            _game.MarkDirty();
        }

        // Кассы, мусор, склад -----------------------------------------------------------------

        private void OnStation(CheckoutStation station)
        {
            AudioManager.Play("build", 0.9f);
            Haptics.Heavy();
            _game.Camera.Shake(0.03f);
            Byte.Say(L.Get("byte.new_checkout"), ByteMood.Joy, 3.4f, 1);
            _game.MarkDirty();
        }

        private void OnBroken(CheckoutStation station)
        {
            AudioManager.Play("break", 0.9f);
            // Если в команде есть мастер, он справится сам: отвлекать игрока незачем.
            if (_sim.Employees.HasRole(EmployeeRole.Mechanic)) return;
            _ui.Toasts.Show("wrench", L.Get("ui.checkout.broken"), L.Get("ui.checkout.broken_text"), UiTheme.Red, 3.4f);
            Haptics.Medium();
            Byte.Say(L.Get("byte.broken"), ByteMood.Scared, 3.6f, 1);
        }

        private void OnRepaired(CheckoutStation station, bool byPlayer)
        {
            AudioManager.Play("repair", byPlayer ? 1f : 0.5f);
            if (!byPlayer) return;
            _ui.Floats.Show(_world.ControllerOf(station).BadgePoint, L.Get("ui.checkout.repaired"), UiTheme.White, UiTheme.Green, 50f, 1.6f, true);
            Byte.Say(L.Get("byte.repaired"), ByteMood.Proud, 2.8f, 0);
        }

        private void OnLitter(Litter litter)
        {
            if (_dirt > 0f || Quiet || _sim.Litter.All.Count < 3 || _sim.Employees.HasRole(EmployeeRole.Cleaner)) return;
            _dirt = 150f;
            Byte.Say(L.Get("byte.dirty"), ByteMood.Annoyed, 4f, 0);
        }

        private void OnReturned(ProductStock product, int units, BigNumber refund)
        {
            _ui.Toasts.Show("product_" + product.Def.id, L.Get("ui.product.returned", units), "<coin>\u00A0+" + L.Num(refund), UiTheme.Teal, 2.6f);
        }

        // Сезон и связь -----------------------------------------------------------------------

        private void OnSeason(SeasonDefinition season)
        {
            bool first = _season == null;
            _season = season != null ? season.id : null;
            if (first || season == null || _game.InIntro) return;
            _ui.Toasts.Show(Art.Season(season.id), L.Get("ui.season.new"), L.Get("season." + season.id), UiTheme.Parse(season.color), 5f);
        }

        private void OnNetwork(ConnectionState state)
        {
            if (state == ConnectionState.Online) { _toldOffline = false; return; }
            if (state != ConnectionState.Offline || _toldOffline || Quiet) return;
            _toldOffline = true;
            Byte.Say(L.Get("byte.net_offline"), ByteMood.Neutral, 4.6f, 1);
        }

        // Покупки -----------------------------------------------------------------------------

        private void OnPack(PackDefinition pack, List<GrantedReward> list)
        {
            _ui.Reward.Show("chest", L.Get("ui.store.set"), L.Get(pack.NameKey), L.Get("ui.purchase.thanks"), UiTheme.Parse(pack.color), list, true);
            _game.MarkDirty();
        }

        private void OnBought(StoreItemDefinition item, List<GrantedReward> list)
        {
            _ui.Reward.Show(Art.Store(item.id), L.Get("ui.store.purchase"), L.Get(item.NameKey), L.Get("ui.purchase.thanks"), UiTheme.Gold, list, true);
            _game.SaveNow();
        }

        private void OnPurchaseFailed(StoreItemDefinition item, PurchaseResult result)
        {
            string key;
            switch (result)
            {
                case PurchaseResult.Cancelled: key = "ui.purchase.cancelled"; break;
                case PurchaseResult.NoInternet: key = "ui.purchase.no_internet"; break;
                case PurchaseResult.AlreadyOwned: key = "ui.purchase.already"; break;
                case PurchaseResult.NotReady: key = "ui.store.soon_text"; break;
                default: key = "ui.purchase.failed"; break;
            }
            _ui.Toasts.Show(result == PurchaseResult.NoInternet ? "wifi_off" : Art.Store(item.id), L.Get(item.NameKey), L.Get(key), UiTheme.Violet, 4f);
        }
    }
}
