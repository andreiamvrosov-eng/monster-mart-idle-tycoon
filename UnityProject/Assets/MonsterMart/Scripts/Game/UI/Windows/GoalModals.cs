using System;
using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Задания: на сегодня, на неделю и задания мира, которые открывают особого гостя.</summary>
    public sealed class QuestsModal : ListModal
    {
        private const float CardHeight = 194f;
        private readonly GameText _timer;

        public QuestsModal(GameManager game, UiLayer layer)
            : base(game, layer, "Quests", "ui.quests.title", 980f, 1560f, new[] { "ui.quests.daily", "ui.quests.weekly", "ui.quests.world" }, 40f, 0f)
        {
            _timer = Ui.Label("Timer", Head, "", 28f, UiTheme.Muted, TextAnchor.MiddleCenter).Stretch();
            _timer.Shrink = true;
        }

        private QuestPeriod Period { get { return Tab == 0 ? QuestPeriod.Daily : Tab == 1 ? QuestPeriod.Weekly : QuestPeriod.World; } }

        protected override void Fill()
        {
            QuestManager quests = Sim.Quests;
            List<ActiveQuest> list = Tab == 0 ? quests.Daily : Tab == 1 ? quests.Weekly : quests.WorldQuests;
            if (Tab == 2)
            {
                WorldDefinition w = Sim.Worlds.Definition;
                Flow.Note(L.Get("ui.quests.world_about", L.Get(w.NameKey), L.Get(Sim.Database.Customer(w.finale).NameKey)), 29f, UiTheme.Hex(0xE3D7FF), TextAnchor.UpperCenter);
            }
            for (int i = 0; i < list.Count; i++)
            {
                ActiveQuest q = list[i];
                Flow.Add("Quest", CardHeight, root =>
                {
                    RowCard card = new RowCard(root, CardHeight, Art.Count(q.Def.metric), 226f, () => Claim(q)).Long();
                    card.Name.Text = L.Get(q.TextKey, L.Num(q.Target));
                    return () =>
                    {
                        card.Text.Text = "<coin> " + L.Num(Sim.Quests.CoinsOf(q)) + "   <star> " + L.Num(q.Def.xp) + (q.Def.crystals > 0 ? "   <crystal> " + q.Def.crystals : "");
                        card.ShowBar(q.Progress01, L.Num(Math.Floor(q.Progress)) + " / " + L.Num(q.Target));
                        card.SetButton(q.Claimed ? ButtonLook.Done : q.Done ? ButtonLook.Green : ButtonLook.None, "", L.Get("ui.claim"));
                    };
                });
            }
            if (list.Count == 0) Flow.Note(L.Get("ui.quests.none"), 32f, UiTheme.Muted, TextAnchor.UpperCenter);
            if (Tab < 2) Chest(list); else Finale();
        }

        private void Chest(List<ActiveQuest> list)
        {
            QuestPeriod period = Period;
            Flow.Add("Chest", 186f, root =>
            {
                var card = new RowCard(root, 186f, "chest", 226f, () => ClaimChest(period));
                card.Gild();
                card.Name.Text = L.Get(period == QuestPeriod.Daily ? "ui.quests.chest_daily" : "ui.quests.chest_weekly");
                card.Text.Text = "<crystal> " + Sim.Quests.ChestCrystals(period);
                return () =>
                {
                    int done = 0;
                    for (int i = 0; i < list.Count; i++) if (list[i].Claimed) done++;
                    card.ShowBar(list.Count == 0 ? 0f : done / (float)list.Count, done + " / " + list.Count);
                    card.SetButton(Sim.Quests.ChestClaimed(period) ? ButtonLook.Done : Sim.Quests.ChestReady(period) ? ButtonLook.Green : ButtonLook.None, "", L.Get("ui.claim"));
                };
            });
        }

        /// <summary>Последнее испытание мира: великан заглянет в магазин.</summary>
        private void Finale()
        {
            WorldDefinition w = Sim.Worlds.Definition;
            CustomerDefinition giant = Sim.Database.Customer(w.finale);
            Flow.Add("Finale", 230f, root =>
            {
                RowCard card = new RowCard(root, 230f, "customer_" + giant.id, 240f, CallGiant).Long();
                card.Gild();
                card.Name.Text = L.Get("ui.quests.finale", L.Get(giant.NameKey));
                return () =>
                {
                    bool done = Sim.Worlds.IsCompleted(w.number), ready = Sim.Worlds.FinaleReady;
                    card.Icon.Overlay = done || ready ? UiTheme.Clear : UiTheme.Hex(0x160B33, 235);
                    card.Text.Text = L.Get(done ? "ui.quests.finale_done" : ready ? "ui.quests.finale_ready" : "ui.quests.finale_wait",
                        "<crystal> " + Sim.Config.worlds.finaleCrystals, NumberFormatter.Percent(Sim.Config.worlds.completedProfit));
                    card.SetButton(done ? ButtonLook.Done : ready ? ButtonLook.Gold : ButtonLook.Grey, "", L.Get("ui.quests.call"));
                };
            });
        }

        protected override void Refresh()
        {
            _timer.Text = Tab == 2 ? L.Get(Sim.Worlds.Definition.NameKey) : L.Get("ui.quests.refresh", NumberFormatter.Time(Sim.Quests.SecondsLeft(Period)));
        }

        private void Claim(ActiveQuest q)
        {
            if (!Sim.Quests.Claim(q)) return;
            Game.MarkDirty();
            AudioManager.Play("reward");
            Haptics.Medium();
            Vector2 from = Window.TransformPoint(Window.rect.center);
            Game.Ui.Flight.Launch("coin", from, Game.Ui.Hud.CoinTarget, 8, 58f, Game.Ui.Hud.PulseCoins);
            if (q.Def.crystals > 0) Game.Ui.Flight.Launch("crystal", from, Game.Ui.Hud.CrystalTarget, 4, 54f, Game.Ui.Hud.PulseCrystals);
        }

        private void ClaimChest(QuestPeriod period)
        {
            if (!Sim.Quests.ClaimChest(period)) return;
            Game.MarkDirty();
            var list = new List<GrantedReward> { new GrantedReward { Kind = RewardKind.Crystals, Amount = Sim.Quests.ChestCrystals(period), Id = "" } };
            Game.Ui.Reward.Show("chest", L.Get("ui.quests.title"), L.Get(period == QuestPeriod.Daily ? "ui.quests.chest_daily" : "ui.quests.chest_weekly"), L.Get("ui.quests.chest_text"), UiTheme.Gold, list, true);
        }

        private void CallGiant()
        {
            if (Sim.Worlds.StartFinale()) { Close(); Game.Ui.CloseSheet(); }
            else Game.Ui.Toasts.Hint("lock", L.Get("ui.quests.finale_locked"));
        }
    }

    /// <summary>Достижения: по одной карточке на каждое дело, ступени открываются по порядку.</summary>
    public sealed class AchievementsModal : ListModal
    {
        private const float CardHeight = 192f;
        private static readonly string[] Roman = { "", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X" };
        private readonly GameText _count;
        private readonly UiBar _bar;
        private readonly UiButton _all;
        private readonly List<string> _order = new List<string>();

        public AchievementsModal(GameManager game, UiLayer layer) : base(game, layer, "Achievements", "ui.achievements.title", 980f, 1620f, null, 112f, 0f)
        {
            _count = Ui.Title("Count", Head, "", 36f, UiTheme.White, TextAnchor.MiddleLeft).Place(Ui.TopLeft, 6f, -2f, 470f, 50f);
            _count.Shrink = true;
            _bar = Ui.Bar("Bar", Head).Place(Ui.TopLeft, 4f, -60f, 470f, 40f);
            _bar.Paint(UiTheme.Hex(0xFFE27A), UiTheme.GoldDark);
            _all = Ui.TextButton("All", Head, UiTheme.ButtonGreen(), "", 34f, ClaimAll).Place(Ui.TopRight, -4f, -2f, 400f, 104f);
            _all.Sound = "";
            _all.Label.Shrink = true;
        }

        protected override void Fill()
        {
            AchievementManager a = Sim.Achievements;
            // Сначала награды, которые можно забрать, потом почти готовые, в конце — пройденные до последней ступени.
            _order.Clear();
            foreach (string metric in a.Metrics) _order.Add(metric);
            _order.Sort((x, y) =>
            {
                int c = Weight(y).CompareTo(Weight(x));
                return c != 0 ? c : string.CompareOrdinal(x, y);
            });
            for (int i = 0; i < _order.Count; i++)
            {
                string metric = _order[i];
                Flow.Add("Achievement", CardHeight, root =>
                {
                    RowCard card = null;
                    card = new RowCard(root, CardHeight, Art.Count(metric), 226f, () => Claim(metric, card));
                    AchievementDefinition shown = null;
                    return () =>
                    {
                        AchievementDefinition d = Sim.Achievements.Next(metric);
                        if (d != shown)
                        {
                            shown = d;
                            card.Name.Text = L.Get(d.NameKey) + " " + Roman[Mathf.Min(Roman.Length - 1, d.tier)];
                            card.Text.Text = L.Get(d.DescriptionKey, L.Num(d.target)) + "\n<crystal> " + d.crystals;
                        }
                        bool claimed = Sim.Achievements.IsClaimed(d), done = Sim.Achievements.IsDone(d);
                        double value = Sim.Achievements.Progress(d);
                        card.ShowBar((float)Math.Min(1d, value / d.target), L.Num(Math.Min(d.target, Math.Floor(value))) + " / " + L.Num(d.target));
                        card.SetButton(claimed ? ButtonLook.Done : done ? ButtonLook.Green : ButtonLook.None, "", L.Get("ui.claim"));
                    };
                });
            }
        }

        private double Weight(string metric)
        {
            AchievementManager a = Sim.Achievements;
            AchievementDefinition d = a.Next(metric);
            if (a.IsClaimed(d)) return -1d;
            return a.IsDone(d) ? 2d : Math.Min(1d, a.Progress(d) / d.target);
        }

        protected override void Refresh()
        {
            int all = Sim.Database.achievements.Count, done = Sim.Achievements.DoneCount, ready = Sim.Achievements.Ready;
            _count.Text = L.Get("ui.achievements.count", done, all);
            _bar.Value = done / (float)all;
            Ui.Show(_all, ready > 0);
            _all.Label.Text = L.Get("ui.claim_all", ready);
        }

        private void Claim(string metric, RowCard card)
        {
            if (!Sim.Achievements.Claim(Sim.Achievements.Next(metric))) return;
            Game.MarkDirty();
            card.Button.Celebrate();
            Paid(4);
        }

        private void ClaimAll()
        {
            if (Sim.Achievements.ClaimAll() <= 0) { _all.Refuse(); return; }
            Game.MarkDirty();
            Paid(9);
            Refill(true);
        }

        private void Paid(int crystals)
        {
            AudioManager.Play("reward");
            Haptics.Medium();
            Game.Ui.Flight.Launch("crystal", Window.TransformPoint(Window.rect.center), Game.Ui.Hud.CrystalTarget, crystals, 56f, Game.Ui.Hud.PulseCrystals);
        }
    }

    /// <summary>Коллекция: карточки всех покупателей, секреты и наборы по редкости.</summary>
    public sealed class CollectionModal : ListModal
    {
        private const int Columns = 4;
        private readonly GameText _count;
        private readonly UiBar _bar;

        public CollectionModal(GameManager game, UiLayer layer)
            : base(game, layer, "Collection", "ui.collection.title", 1000f, 1660f, new[] { "ui.collection.guests", "ui.collection.sets", "ui.collection.secrets" }, 84f, 0f)
        {
            _count = Ui.Title("Count", Head, "", 32f, UiTheme.White).Row(6f, 0f, 6f, 42f);
            _count.Shrink = true;
            _bar = Ui.Bar("Bar", Head).Row(6f, 46f, 6f, 32f);
            _bar.Paint(UiTheme.Hex(0xC9A7FF), UiTheme.Neon);
        }

        protected override void Fill()
        {
            if (Tab == 0) Guests();
            else if (Tab == 1) Sets();
            else Secrets();
        }

        private void Guests()
        {
            List<CustomerDefinition> all = Sim.Database.customers;
            for (int from = 0; from < all.Count; from += Columns)
            {
                int start = from;
                Flow.Add("Row", 292f, row =>
                {
                    var tiles = new List<Action>();
                    for (int i = start; i < start + Columns && i < all.Count; i++) tiles.Add(Guest(row, i - start, all[i]));
                    return () => { for (int k = 0; k < tiles.Count; k++) tiles[k](); };
                });
            }
        }

        private Action Guest(RectTransform row, int column, CustomerDefinition c)
        {
            var tile = new Tile(row, column, Columns, 292f, "customer_" + c.id, () => Game.Ui.GuestCard.Open(c));
            return () =>
            {
                long visits = Sim.Stats.Visits(c.id);
                // Кто такой секретный гость, до встречи не говорим: виден только силуэт.
                bool met = visits > 0, secret = c.rarity == Rarity.Secret, open = c.requiredShopLevel <= Sim.Building.ShopLevel;
                tile.Paint(Art.Of(c.rarity), false, !met);
                tile.Darken(!met);
                tile.Name.Text = met || open && !secret ? L.Get(c.NameKey) : "???";
                tile.SetFoot(ButtonLook.None, met ? "<star> " + Sim.Collections.Stars(c) + " / 5" : secret ? Art.NameOf(c.rarity) : open ? L.Get("ui.collection.soon") : "<lock> <shop> " + c.requiredShopLevel);
            };
        }

        private void Sets()
        {
            Flow.Note(L.Get("ui.collection.sets_about", NumberFormatter.Percent(Sim.Config.collections.setProfit)), 29f, UiTheme.Hex(0xE3D7FF), TextAnchor.UpperCenter);
            for (Rarity r = Rarity.Common; r <= Rarity.Secret; r++)
            {
                Rarity rarity = r;
                int total = 0;
                string icon = "";
                foreach (CustomerDefinition c in Sim.Database.customers) if (c.rarity == rarity) { total++; icon = "customer_" + c.id; }
                if (total == 0) continue;
                Flow.Add("Set", 164f, root =>
                {
                    var card = new RowCard(root, 164f, icon, 150f, null);
                    ShapeStyle s = UiTheme.Card();
                    s.line = Art.Of(rarity);
                    card.Shape.Style = s;
                    card.Name.Text = Art.NameOf(rarity);
                    card.Name.Gradient(UiTheme.White, Art.Of(rarity));
                    card.Text.Text = L.Get("ui.collection.set_bonus", NumberFormatter.Percent(Sim.Config.collections.setProfit));
                    return () =>
                    {
                        int met = 0;
                        foreach (CustomerDefinition c in Sim.Database.customers) if (c.rarity == rarity && Sim.Stats.Visits(c.id) > 0) met++;
                        card.ShowBar(met / (float)total, met + " / " + total);
                        card.SetButton(met >= total ? ButtonLook.Done : ButtonLook.None, "", "");
                    };
                });
            }
        }

        private void Secrets()
        {
            Flow.Note(L.Get("ui.collection.secrets_about"), 29f, UiTheme.Hex(0xE3D7FF), TextAnchor.UpperCenter);
            foreach (EggDefinition egg in Sim.Database.eggs)
            {
                EggDefinition e = egg;
                Flow.Add("Secret", 164f, root =>
                {
                    RowCard card = new RowCard(root, 164f, "", 150f, null);
                    bool? shown = null;
                    return () =>
                    {
                        bool found = Sim.Eggs.IsFound(e);
                        if (shown == found) return;
                        shown = found;
                        card.SetLocked(!found);
                        card.Icon.Icon = found ? Art.Egg(e) : "question";
                        card.Icon.Overlay = UiTheme.Clear;
                        card.Icon.color = found ? Color.white : (Color)UiTheme.Hex(0x8B7BC0);
                        card.Name.Text = found ? L.Get(e.NameKey) : L.Get("ui.collection.secret", e.number);
                        card.Text.Text = L.Get(e.HintKey);
                        card.SetButton(found ? ButtonLook.Done : ButtonLook.None, "", "");
                    };
                });
            }
        }

        protected override void Refresh()
        {
            int have = Tab == 0 ? Sim.Collections.MetCount : Tab == 1 ? Sim.Collections.SetsComplete : Sim.Eggs.FoundCount;
            int all = Tab == 0 ? Sim.Database.customers.Count : Tab == 1 ? 7 : Sim.Database.eggs.Count;
            _count.Text = L.Get("ui.collection.count", have, all);
            _bar.Value = have / (float)all;
        }
    }

    /// <summary>Карточка покупателя: внешность, способность, любимые товары, визиты и звёзды.</summary>
    public sealed class GuestCardModal : Modal
    {
        private readonly UiShape _frame, _badge;
        private readonly UiIcon _face;
        private readonly GameText _rarity, _name, _text, _ability, _visits, _next, _loves;
        private readonly GameText[] _stats = new GameText[4];
        private readonly UiIcon[] _stars = new UiIcon[5], _goods = new UiIcon[5];
        private readonly UiBar _bar;
        private CustomerDefinition _guest;

        public GuestCardModal(GameManager game, UiLayer layer) : base(game, layer, "GuestCard", 880f, 1370f, true)
        {
            _frame = Ui.Panel("Frame", Window, UiTheme.CardGold()).Place(Ui.TopLeft, 36f, -76f, 330f, 380f);
            _face = Ui.Icon("Face", _frame.transform, "").Stretch(14f, 10f, 14f, 64f);
            _face.Shadow = 0.05f;
            _badge = Ui.Panel("Rarity", _frame.transform, UiTheme.Badge(UiTheme.Violet)).Place(Ui.Bottom, 0f, 12f, 290f, 52f);
            _rarity = Ui.Title("Text", _badge.transform, "", 27f, UiTheme.White).Stretch(8f, 0f, 8f, 0f);
            _rarity.Shrink = true;
            _name = Ui.Title("Name", Window, "", 44f, UiTheme.White, TextAnchor.UpperLeft).Row(392f, 84f, 36f, 104f);
            _name.Wrap = true;
            _name.Shrink = true;
            _text = Ui.Label("Text", Window, "", 29f, UiTheme.Hex(0xE3D7FF), TextAnchor.UpperLeft).Row(394f, 192f, 36f, 264f);
            _text.Wrap = true;
            _text.Shrink = true;
            for (int i = 0; i < _stars.Length; i++) _stars[i] = Ui.Icon("Star" + i, Window, "star").Place(Ui.Top, (i - 2) * 92f, -480f, 82f, 82f);
            _bar = Ui.Bar("Bar", Window).Row(60f, 576f, 60f, 50f);
            _bar.Paint(UiTheme.Hex(0xFFE27A), UiTheme.GoldDark);
            _visits = Ui.Title("Visits", _bar.transform, "", 28f, UiTheme.White).Stretch(8f, 0f, 8f, 0f);
            _visits.Shrink = true;
            _next = Ui.Label("Next", Window, "", 27f, UiTheme.Muted, TextAnchor.MiddleCenter).Row(40f, 632f, 40f, 40f);
            _next.Shrink = true;
            UiShape ability = Ui.Panel("Ability", Window, UiTheme.Card()).Row(36f, 688f, 36f, 128f);
            Ui.Icon("Icon", ability.transform, "bolt").Place(Ui.Left, 14f, 0f, 96f, 96f);
            _ability = Ui.Label("Text", ability.transform, "", 31f, UiTheme.White).Stretch(124f, 8f, 20f, 8f);
            _ability.Wrap = true;
            _ability.Shrink = true;
            string[] icons = { "speed", "clock", "coin", "basket" };
            for (int i = 0; i < _stats.Length; i++)
            {
                UiShape cell = Ui.Panel("Stat" + i, Window, UiTheme.Slot(24f));
                RectTransform rt = cell.rectTransform;
                rt.anchorMin = new Vector2(i % 2 * 0.5f, 1f);
                rt.anchorMax = new Vector2(i % 2 * 0.5f + 0.5f, 1f);
                rt.pivot = Ui.Top;
                float top = 834f + i / 2 * 98f;
                rt.offsetMin = new Vector2(i % 2 == 0 ? 36f : 7f, -top - 86f);
                rt.offsetMax = new Vector2(i % 2 == 0 ? -7f : -36f, -top);
                Ui.Icon("Icon", cell.transform, icons[i]).Place(Ui.Left, 12f, 0f, 60f, 60f);
                _stats[i] = Ui.Label("Text", cell.transform, "", 28f, UiTheme.White).Stretch(82f, 0f, 10f, 0f);
                _stats[i].Wrap = true;
                _stats[i].Shrink = true;
            }
            _loves = Ui.Label("Loves", Window, "", 29f, UiTheme.Muted, TextAnchor.MiddleCenter).Row(40f, 1036f, 40f, 40f);
            for (int i = 0; i < _goods.Length; i++)
            {
                UiShape slot = Ui.Panel("Good" + i, Window, UiTheme.Slot(26f)).Place(Ui.Top, 0f, -1084f, 146f, 146f);
                _goods[i] = Ui.Icon("Icon", slot.transform, "").Stretch(6f, 6f, 6f, 6f);
            }
        }

        public void Open(CustomerDefinition guest)
        {
            _guest = guest;
            Appear();
        }

        public override void Relocalize()
        {
            if (_guest == null) return;
            CustomerDefinition c = _guest;
            GameSimulation sim = Game.Sim;
            long visits = sim.Stats.Visits(c.id);
            bool met = visits > 0, secret = !met && c.rarity == Rarity.Secret;
            SetTitle(L.Get("ui.collection.card"));
            Color32 color = Art.Of(c.rarity);
            ShapeStyle s = UiTheme.CardGold();
            s.line = color;
            s.shadow = new Color32(color.r, color.g, color.b, 80);
            _frame.Style = s;
            _badge.Style = UiTheme.Badge(Color32.Lerp(color, UiTheme.Ink, 0.3f));
            _face.Icon = "customer_" + c.id;
            _face.Overlay = met ? UiTheme.Clear : UiTheme.Hex(0x160B33, 240);
            _rarity.Text = Art.NameOf(c.rarity);
            _name.Text = secret ? "???" : L.Get(c.NameKey);
            _text.Text = met ? L.Get(c.DescriptionKey) : secret ? L.Get("ui.collection.secret_guest") : c.requiredShopLevel <= sim.Building.ShopLevel ? L.Get("ui.collection.not_met") : L.Get("ui.unlock_at_shop", c.requiredShopLevel);
            int stars = sim.Collections.Stars(c), goal = sim.Collections.NextGoal(c);
            for (int i = 0; i < _stars.Length; i++) { _stars[i].Grey = i < stars ? 0f : 1f; _stars[i].color = i < stars ? Color.white : new Color(1f, 1f, 1f, 0.35f); }
            _bar.Value = goal == 0 ? 1f : visits / (float)goal;
            _visits.Text = goal == 0 ? L.Plural("ui.visits", visits) : L.Num(visits) + " / " + goal;
            int[] crystals = sim.Config.collections.visitCrystals;
            _next.Text = goal == 0 ? L.Get("ui.collection.all_stars") : crystals[Mathf.Min(stars, crystals.Length - 1)] > 0 ? L.Get("ui.collection.next_star", "<crystal> " + crystals[stars]) : L.Get("ui.collection.first_star");
            _ability.Text = met ? L.Get(c.AbilityKey, L.Num(c.AbilityValue)) : L.Get("ui.collection.ability_hidden");
            _stats[0].Text = L.Get("ui.guest.speed") + " <#FFFFFF>" + Grade(c.speed, 1.15f, 1.65f, 2.1f) + "</>";
            _stats[1].Text = L.Get("ui.guest.patience") + " <#FFFFFF>" + Grade(c.patience, 50f, 85f, 125f) + "</>";
            _stats[2].Text = L.Get("ui.guest.budget") + " <#FFFFFF>" + Grade(c.budget, 1f, 1.35f, 1.8f) + "</>";
            _stats[3].Text = L.Get("ui.guest.basket") + " " + (c.basketMin == c.basketMax ? c.basketMin.ToString() : c.basketMin + "–" + c.basketMax);
            int n = 0;
            foreach (ProductDefinition p in sim.Database.products)
            {
                if (n >= _goods.Length || Array.IndexOf(p.lovedBy, c.id) < 0) continue;
                _goods[n].Icon = "product_" + p.id;
                _goods[n].Overlay = met ? UiTheme.Clear : UiTheme.Hex(0x160B33, 240);
                n++;
            }
            _loves.Text = L.Get(n > 0 ? "ui.guest.loves" : "ui.guest.loves_all");
            for (int i = 0; i < _goods.Length; i++)
            {
                Transform slot = _goods[i].transform.parent;
                Ui.Show(slot, i < n);
                if (i < n) ((RectTransform)slot).anchoredPosition = new Vector2((i - (n - 1) * 0.5f) * 158f, -1084f);
            }
            SetHeight(n > 0 ? 1270f : 1110f);
        }

        private static string Grade(float v, float a, float b, float c) { return L.Get(v < a ? "ui.grade.low" : v < b ? "ui.grade.normal" : v < c ? "ui.grade.high" : "ui.grade.top"); }

        public override void Tick(float dt)
        {
            if (_guest == null) return;
            _face.rectTransform.localScale = Vector3.one * (1f + 0.015f * Mathf.Sin(Time.unscaledTime * 2.4f));
            if (_guest.rarity != Rarity.Secret) return;
            ShapeStyle s = _frame.Style;
            s.line = Art.Of(Rarity.Secret);
            _frame.Style = s;
        }
    }
}
