using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Ежедневный подарок: календарь на 30 дней, отсчёт до следующего подарка. Нужен интернет — время берётся с сервера.</summary>
    public sealed class DailyModal : ListModal
    {
        private const int Columns = 5;
        private readonly GameText _speech, _timer, _hint;
        private readonly UiIcon _byte, _gift;
        private readonly UiButton _claim;
        private int _next = -1;
        private bool _ready;
        private float _time;

        public DailyModal(GameManager game, UiLayer layer) : base(game, layer, "Daily", "ui.daily.title", 980f, 1660f, null, 330f, 0f)
        {
            UiShape plate = Ui.Panel("Plate", Head, UiTheme.CardGold()).Stretch();
            _byte = Ui.Icon("Byte", plate.transform, "look_byte_classic").Place(Ui.TopLeft, 12f, -8f, 190f, 190f);
            _gift = Ui.Icon("Gift", plate.transform, "gift").Place(Ui.TopRight, -14f, -10f, 180f, 180f);
            _gift.Shadow = 0.05f;
            _speech = Ui.Title("Speech", plate.transform, "", 36f, UiTheme.White, TextAnchor.MiddleCenter).Row(206f, 14f, 200f, 92f);
            _speech.Wrap = true;
            _speech.Shrink = true;
            _timer = Ui.Title("Timer", plate.transform, "", 62f, UiTheme.White).Row(206f, 104f, 200f, 76f);
            _timer.Shrink = true;
            _claim = Ui.TextButton("Claim", plate.transform, UiTheme.ButtonGreen(), "", 42f, Claim).Place(Ui.Bottom, 0f, 18f, 560f, 116f);
            _claim.Sound = "";
            _claim.Label.Shrink = true;
            _hint = Ui.Label("Hint", plate.transform, "", 28f, UiTheme.Hex(0xE3D7FF), TextAnchor.MiddleCenter).Row(24f, 206f, 24f, 104f);
            _hint.Wrap = true;
            _hint.Shrink = true;
        }

        protected override void Fill()
        {
            DailyRewardManager daily = Sim.Daily;
            List<RewardStep> steps = Sim.Database.dailyCalendar;
            Flow.Note(L.Get("ui.daily.about"), 27f, UiTheme.Muted, TextAnchor.UpperCenter);
            // Последний день — отдельная большая плитка.
            int last = steps.Count - 1;
            for (int from = 0; from < last; from += Columns)
            {
                int start = from;
                Flow.Add("Week" + from / Columns, 212f, row =>
                {
                    var days = new List<Day>();
                    for (int i = start; i < start + Columns && i < last; i++) days.Add(new Day(this, row, i - start, steps[i]));
                    return () => { for (int k = 0; k < days.Count; k++) days[k].Refresh(); };
                });
            }
            Flow.Add("Final", 330f, root =>
            {
                RewardStep step = steps[last];
                UiShape card = Ui.Panel("Card", root, UiTheme.CardGold()).Stretch();
                GameText title = Ui.Title("Title", card.transform, L.Get("ui.daily.final"), 42f, UiTheme.White).Row(20f, 14f, 20f, 56f);
                title.Gradient(UiTheme.White, UiTheme.Gold);
                title.Shrink = true;
                GameText day = Ui.Label("Day", card.transform, L.Get("ui.daily.day", step.number), 28f, UiTheme.Hex(0xE3D7FF), TextAnchor.MiddleCenter).Row(20f, 70f, 20f, 36f);
                RectTransform row = Ui.Node("Rewards", card.transform).Row(10f, 112f, 10f, 200f);
                var strip = new RewardStrip(row, step.rewards.Count, 166f, 190f, 0.5f);
                strip.Show(Sim, step.rewards);
                return () => day.color = daily.Next == step.number ? UiTheme.Green : UiTheme.Hex(0xE3D7FF);
            });
        }

        private sealed class Day
        {
            private readonly DailyModal _owner;
            private readonly RewardStep _step;
            private readonly Tile _tile;

            public Day(DailyModal owner, RectTransform row, int column, RewardStep step)
            {
                _owner = owner;
                _step = step;
                GameSimulation sim = owner.Sim;
                RewardItem main = step.rewards[step.rewards.Count - 1];
                _tile = new Tile(row, column, Columns, 212f, Art.Reward(sim.Database, main.kind, main.id), () => owner.Look(step));
                _tile.Slot.Row(8f, 46f, 8f, 106f);
                _tile.Name.Row(6f, 6f, 6f, 40f);
                _tile.Name.Size = 24f;
                _tile.Name.Text = L.Get("ui.daily.day", step.number);
                string more = "";
                for (int i = 0; i < step.rewards.Count - 1; i++) more += "<" + Art.Reward(sim.Database, step.rewards[i].kind, step.rewards[i].id) + "> ";
                _tile.SetFoot(ButtonLook.None, more.Length > 0 ? more + " " + Short(sim, main) : Short(sim, main));
                _tile.Label.Size = 23f;
            }

            private static string Short(GameSimulation sim, RewardItem r)
            {
                return r.kind == RewardKind.Cosmetic || r.kind == RewardKind.Decor || r.kind == RewardKind.Guest ? L.Get("ui.daily.thing") : Art.Amount(sim, r);
            }

            public void Refresh()
            {
                DailyRewardManager daily = _owner.Sim.Daily;
                bool past = _step.number < daily.Next, current = _step.number == daily.Next;
                _tile.Paint(current ? UiTheme.Gold : UiTheme.Hex(0x8B68EE), current, past);
                _tile.Icon.Grey = past ? 0.9f : 0f;
                _tile.ShowMark(past ? "check" : null, UiTheme.Green);
            }
        }

        private void Look(RewardStep step)
        {
            RewardItem main = step.rewards[step.rewards.Count - 1];
            Game.Ui.Reward.Contents(Art.Reward(Sim.Database, main.kind, main.id), L.Get("ui.contents"), L.Get("ui.daily.day", step.number), "", UiTheme.Gold, step.rewards);
        }

        protected override void Refresh()
        {
            DailyRewardManager daily = Sim.Daily;
            if (_next != daily.Next && _next > 0 && Visible) { _next = daily.Next; Refill(false); return; }
            _next = daily.Next;
            CosmeticDefinition look = Sim.Cosmetics.Selected(CosmeticKind.ByteLook);
            _byte.Icon = "look_" + look.id;
            bool offline = daily.NeedsInternet;
            _ready = daily.CanClaim;
            Ui.Show(_claim, _ready);
            Ui.Show(_timer, !_ready && !offline);
            Ui.Show(_hint, !_ready);
            _speech.Text = L.Get(_ready ? "ui.daily.speech" : offline ? "ui.daily.offline_title" : "ui.daily.next");
            _claim.Label.Text = L.Get("ui.daily.claim", daily.Next);
            if (!offline) _timer.Text = NumberFormatter.Time(daily.SecondsLeft);
            _hint.Text = L.Get(offline ? "ui.daily.offline" : "ui.daily.wait");
        }

        private void Claim()
        {
            RewardStep step = Sim.Daily.NextStep;
            List<GrantedReward> given = Sim.Daily.Claim();
            if (given == null) { _claim.Refuse(); return; }
            Game.MarkDirty();
            Game.World.Byte.Say(L.Get("byte.gift"), ByteMood.Joy, 4f, 1);
            Game.Ui.Reward.Show("look_" + Sim.Cosmetics.Selected(CosmeticKind.ByteLook).id, L.Get("ui.daily.title"), L.Get("ui.daily.day", step.number), L.Get("ui.daily.speech"), UiTheme.Gold, given, true);
            Refresh();
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            _time += dt;
            float beat = _ready ? Mathf.Abs(Mathf.Sin(_time * 3.2f)) : 0f;
            _gift.transform.localScale = Vector3.one * (1f + 0.08f * beat);
            _gift.transform.localRotation = Quaternion.Euler(0f, 0f, _ready ? Mathf.Sin(_time * 9f) * 6f * beat : 0f);
            _byte.rectTransform.anchoredPosition = new Vector2(12f, -8f + Mathf.Sin(_time * 2.1f) * 6f);
        }

        protected override void OnClosed()
        {
            base.OnClosed();
            _next = -1;
        }
    }

    /// <summary>Дорога уровней: награда за каждый уровень профиля, все бесплатные.</summary>
    public sealed class RoadModal : ListModal
    {
        private const float StepHeight = 168f;
        private readonly GameText _level, _xpText;
        private readonly UiBar _xp;
        private readonly UiButton _all;

        public RoadModal(GameManager game, UiLayer layer) : base(game, layer, "Road", "ui.road.title", 980f, 1660f, null, 118f, 0f)
        {
            _level = Ui.Title("Level", Head, "", 40f, UiTheme.White, TextAnchor.MiddleLeft).Place(Ui.TopLeft, 6f, -2f, 460f, 52f);
            _level.Shrink = true;
            _xp = Ui.Bar("Xp", Head).Place(Ui.TopLeft, 4f, -60f, 470f, 46f);
            _xp.Paint(UiTheme.Hex(0xC9A7FF), UiTheme.Neon);
            _xpText = Ui.Title("Text", _xp.transform, "", 27f, UiTheme.White).Stretch(8f, 0f, 8f, 0f);
            _xpText.Shrink = true;
            _all = Ui.TextButton("All", Head, UiTheme.ButtonGreen(), "", 34f, ClaimAll).Place(Ui.TopRight, -4f, -2f, 410f, 108f);
            _all.Sound = "";
            _all.Label.Shrink = true;
        }

        protected override void Fill()
        {
            List<RewardStep> steps = Sim.Database.levelRoad;
            for (int i = 0; i < steps.Count; i++)
            {
                RewardStep step = steps[i];
                bool big = step.number % 25 == 0 || step.number == 10 || step.number == 30;
                Flow.Add("Step" + step.number, StepHeight, root =>
                {
                    // Сама дорога — полоса слева, пройденная часть светится.
                    UiShape line = Ui.Panel("Line", root, UiTheme.Flat(UiTheme.Hex(0x2C1B5E), 0f));
                    line.Place(Ui.Left, Ui.Centre, 66f, 0f, 22f, StepHeight + 16f);
                    UiShape node = Ui.Panel("Node", root, UiTheme.Badge(UiTheme.Violet)).Place(Ui.Left, Ui.Centre, 66f, 0f, big ? 128f : 104f, big ? 92f : 74f);
                    GameText number = Ui.Title("Number", node.transform, L.Num(step.number), big ? 44f : 36f, UiTheme.White).Stretch(6f, 0f, 6f, 0f);
                    number.Shrink = true;
                    UiShape card = Ui.Panel("Card", root, big ? UiTheme.CardGold() : UiTheme.Card()).Stretch(146f, 4f, 0f, 4f);
                    var strip = new RewardStrip(Ui.Node("Rewards", card.transform).Stretch(16f, 0f, 220f, 0f), 4, 128f, 138f, 0f);
                    strip.Show(Sim, step.rewards);
                    UiButton take = Ui.TextButton("Take", card.transform, UiTheme.ButtonGreen(), L.Get("ui.claim"), 32f, () => Claim(step)).Place(Ui.Right, -14f, 0f, 200f, 100f);
                    take.Sound = "";
                    take.Label.Shrink = true;
                    UiIcon mark = Ui.Icon("Mark", card.transform, "lock").Place(Ui.Right, Ui.Centre, -112f, 0f, 62f, 62f);
                    int state = -1;
                    return () =>
                    {
                        int now = Sim.LevelRoad.IsClaimed(step) ? 2 : Sim.LevelRoad.CanClaim(step) ? 1 : 0;
                        if (now == state) return;
                        state = now;
                        bool reached = now > 0;
                        line.Style = UiTheme.Flat(reached ? UiTheme.Violet : UiTheme.Hex(0x2C1B5E), 0f);
                        node.Style = UiTheme.Badge(now == 2 ? UiTheme.GreenDark : reached ? UiTheme.Violet : UiTheme.Hex(0x4A3A78));
                        Ui.Show(take, now == 1);
                        Ui.Show(mark, now != 1);
                        mark.Icon = now == 2 ? "check" : "lock";
                        mark.color = now == 2 ? UiTheme.Green : UiTheme.Hex(0x8B7BC0);
                        strip.Fade(now == 2);
                    };
                });
            }
        }

        public override void Relocalize()
        {
            base.Relocalize();
            if (Visible) JumpToLevel();
        }

        /// <summary>Открыть дорогу на первой незабранной награде или на текущем уровне.</summary>
        private void JumpToLevel()
        {
            List<RewardStep> steps = Sim.Database.levelRoad;
            int target = 0;
            for (int i = 0; i < steps.Count; i++)
            {
                if (steps[i].number > Sim.Experience.Level + 1) break;
                target = i;
                if (Sim.LevelRoad.CanClaim(steps[i])) break;
            }
            Flow.JumpTo(Flow.Blocks[Mathf.Max(0, target - 2)]);
        }

        protected override void Refresh()
        {
            ExperienceManager xp = Sim.Experience;
            _level.Text = L.Get("ui.level", xp.Level) + " · " + L.Get(xp.Rank.NameKey);
            _xp.Value = xp.Progress01;
            _xpText.Text = xp.IsMaxLevel ? L.Get("ui.max") : L.Num(xp.Xp) + " / " + L.Num(xp.Required);
            int ready = Sim.LevelRoad.Ready;
            Ui.Show(_all, ready > 0);
            _all.Label.Text = L.Get("ui.claim_all", ready);
        }

        private void Claim(RewardStep step)
        {
            List<GrantedReward> given = Sim.LevelRoad.Claim(step);
            if (given == null) return;
            Celebrate(given, step.number);
        }

        private void ClaimAll()
        {
            List<GrantedReward> given = Sim.LevelRoad.ClaimAll();
            if (given.Count == 0) { _all.Refuse(); return; }
            Celebrate(given, Sim.Experience.Level);
        }

        private void Celebrate(List<GrantedReward> given, int level)
        {
            Game.MarkDirty();
            Game.Ui.Reward.Show("road", L.Get("ui.road.title"), L.Get("ui.level", level), "", UiTheme.Neon, given, false);
            Refresh();
        }
    }

    /// <summary>Сезон: гости, бесплатная дорога наград и сколько дней осталось.</summary>
    public sealed class SeasonModal : ListModal
    {
        private readonly UiShape _plate;
        private readonly UiIcon _icon;
        private readonly GameText _name, _left, _points;
        private readonly UiBar _bar;

        public SeasonModal(GameManager game, UiLayer layer) : base(game, layer, "Season", "ui.season.title", 960f, 1560f, null, 220f, 0f)
        {
            _plate = Ui.Panel("Plate", Head, UiTheme.Card()).Stretch();
            _icon = Ui.Icon("Icon", _plate.transform, "").Place(Ui.Left, 16f, 0f, 188f, 188f);
            _name = Ui.Title("Name", _plate.transform, "", 46f, UiTheme.White, TextAnchor.MiddleLeft).Row(226f, 14f, 24f, 62f);
            _name.Shrink = true;
            _left = Ui.Label("Left", _plate.transform, "", 29f, UiTheme.Hex(0xE3D7FF)).Row(228f, 78f, 24f, 40f);
            _left.Shrink = true;
            _bar = Ui.Bar("Bar", _plate.transform).Row(226f, 134f, 24f, 48f);
            _points = Ui.Title("Points", _bar.transform, "", 27f, UiTheme.White).Stretch(8f, 0f, 8f, 0f);
            _points.Shrink = true;
        }

        protected override void Fill()
        {
            SeasonDefinition season = Sim.Seasons.Current;
            if (season == null) return;
            ShapeStyle style = UiTheme.Card();
            style.line = UiTheme.Parse(season.color);
            _plate.Style = style;
            _icon.Icon = Art.Season(season.id);
            _name.Text = L.Get("season." + season.id);
            _name.Gradient(UiTheme.White, UiTheme.Parse(season.color));
            _bar.Paint(Color32.Lerp(UiTheme.Parse(season.color), UiTheme.White, 0.35f), UiTheme.Parse(season.color));

            Flow.Heading(L.Get("ui.season.guests"));
            Flow.Add("Guests", 210f, root =>
            {
                for (int i = 0; i < season.guests.Length; i++)
                {
                    CustomerDefinition c = Sim.Database.Customer(season.guests[i]);
                    var card = new RowCardHalf(root, i, season.guests.Length, "customer_" + c.id, L.Get(c.NameKey), L.Get("ui.season.guest_points"));
                    card.Paint(Art.Of(c.rarity));
                }
                return null;
            });
            Flow.Heading(L.Get("ui.season.road"));
            for (int i = 0; i < season.road.Count; i++)
            {
                RewardStep step = season.road[i];
                Flow.Add("Step" + step.number, 164f, root =>
                {
                    var card = new RowCard(root, 164f, "", 230f, () => Claim(step));
                    RewardItem main = step.rewards[0];
                    card.Icon.Icon = Art.Reward(Sim.Database, main.kind, main.id);
                    card.Name.Text = main.kind == RewardKind.Cosmetic || main.kind == RewardKind.Guest || main.kind == RewardKind.Decor
                        ? Art.Name(Sim.Database, main.kind, main.id) : Art.Amount(Sim, main);
                    return () =>
                    {
                        double need = step.number * SeasonManager.PointsPerStep;
                        bool claimed = Sim.Seasons.IsClaimed(step), ready = Sim.Seasons.CanClaim(step);
                        card.Text.Text = L.Get("ui.season.step", step.number);
                        card.ShowBar((float)(Sim.Seasons.Points / need), L.Num(System.Math.Min(need, System.Math.Floor(Sim.Seasons.Points))) + " / " + L.Num(need));
                        card.SetButton(claimed ? ButtonLook.Done : ready ? ButtonLook.Green : ButtonLook.None, "", L.Get("ui.claim"));
                    };
                });
            }
            Flow.Note(L.Get("ui.season.about"));
        }

        protected override void Refresh()
        {
            SeasonManager s = Sim.Seasons;
            if (s.Current == null) return;
            _left.Text = L.Get("ui.season.left", s.DaysLeft);
            int max = s.Current.road.Count * SeasonManager.PointsPerStep;
            _bar.Value = (float)(s.Points / max);
            _points.Text = L.Get("ui.season.points", L.Num(System.Math.Floor(s.Points)), L.Num(max));
        }

        private void Claim(RewardStep step)
        {
            SeasonDefinition season = Sim.Seasons.Current;
            List<GrantedReward> given = Sim.Seasons.Claim(step);
            if (given == null) return;
            Game.MarkDirty();
            Game.Ui.Reward.Show(Art.Season(season.id), L.Get("ui.season.title"), L.Get("season." + season.id), L.Get("ui.season.step", step.number), UiTheme.Parse(season.color), given, false);
        }
    }

    /// <summary>Половинная карточка: картинка слева, название и строка справа. Несколько таких стоят в ряд.</summary>
    public sealed class RowCardHalf
    {
        private readonly UiShape _shape;
        public readonly GameText Name, Text;
        public readonly UiIcon Icon;

        public RowCardHalf(RectTransform row, int column, int columns, string icon, string name, string text)
        {
            _shape = Ui.Panel("Half" + column, row, UiTheme.Card());
            RectTransform rt = _shape.rectTransform;
            rt.anchorMin = new Vector2(column / (float)columns, 0f);
            rt.anchorMax = new Vector2((column + 1) / (float)columns, 1f);
            rt.offsetMin = new Vector2(column == 0 ? 0f : 7f, 0f);
            rt.offsetMax = new Vector2(column == columns - 1 ? 0f : -7f, 0f);
            float height = Mathf.Max(100f, row.sizeDelta.y);
            float size = Mathf.Min(150f, height - 30f);
            Icon = Ui.Icon("Icon", _shape.transform, icon).Place(Ui.Left, 12f, 0f, size, size);
            Icon.Shadow = 0.04f;
            Name = Ui.Title("Name", _shape.transform, name, 30f, UiTheme.White, TextAnchor.LowerLeft).Stretch(size + 24f, 10f, 14f, height * 0.5f);
            Name.Wrap = true;
            Name.Shrink = true;
            Name.LineSpacing = 1.05f;
            Text = Ui.Label("Text", _shape.transform, text, 26f, UiTheme.Hex(0xE3D7FF), TextAnchor.UpperLeft).Stretch(size + 24f, height * 0.5f + 6f, 14f, 10f);
            Text.Wrap = true;
            Text.Shrink = true;
        }

        public void Paint(Color32 line)
        {
            ShapeStyle s = UiTheme.Card();
            s.line = new Color32(line.r, line.g, line.b, 230);
            _shape.Style = s;
        }
    }
}
