using System;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>«Сотрудники»: вся команда, наём, обучение и рабочие места.</summary>
    public sealed class StaffSheet : Sheet
    {
        private const float CardHeight = 226f;
        private readonly UiFlow _flow;
        private readonly BuyModeBar _mode;
        private UiButton _first;
        private int _shown = -1;

        public StaffSheet(GameManager game, UiLayer layer) : base(game, layer, SheetKind.Staff, "ui.staff.title", "employee_octavia", 0.72f, 76f)
        {
            _mode = new BuyModeBar(Head, () => _flow.Tick(true));
            _mode.Rect.Stretch(0f, 0f, 0f, 2f);
            _flow = new UiFlow(Scroll);
        }

        /// <summary>Кнопка первого кассира: на неё показывает обучение.</summary>
        public RectTransform BuyRect { get { return _first != null ? (RectTransform)_first.transform : Scroll.View; } }

        protected override void OnShown() { _mode.Sync(); }

        public override void Relocalize()
        {
            base.Relocalize();
            _mode.Sync();
            if (Visible) Fill();
        }

        private bool IsOpen(EmployeeState e) { return e.Hired || Sim.Building.ShopLevel >= e.Def.requiredShopLevel; }

        private void Fill()
        {
            _shown = Sim.Building.ShopLevel;
            _first = null;
            _flow.Clear();
            _flow.Add("Summary", 92f, Summary);
            int locked = 0;
            foreach (EmployeeState e in Sim.Employees.All)
            {
                // Из тех, кто придёт позже, видны только ближайшие.
                if (!IsOpen(e) && ++locked > 4) continue;
                EmployeeState worker = e;
                _flow.Add("Employee_" + e.Def.id, CardHeight, root => Card(root, worker));
            }
            _flow.Layout();
        }

        public override void Refresh()
        {
            if (_shown != Sim.Building.ShopLevel) Fill();
            _flow.Tick(true);
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            _flow.Tick(false);
        }

        private Action Summary(RectTransform root)
        {
            UiShape card = Ui.Panel("Card", root, UiTheme.CardGold()).Stretch();
            Ui.Icon("Icon", card.transform, "users").Place(Ui.Left, Ui.Centre, 52f, 0f, 54f, 54f);
            GameText team = Ui.Title("Team", card.transform, "", 32f, UiTheme.White, TextAnchor.MiddleLeft).Stretch(96f, 0f, 500f, 0f);
            team.Shrink = true;
            GameText income = Ui.Label("Income", card.transform, "", 28f, UiTheme.Green, TextAnchor.MiddleRight).Stretch(470f, 0f, 26f, 0f);
            income.Shrink = true;
            return () =>
            {
                team.Text = L.Get("ui.staff.team", Sim.Employees.HiredCount, Sim.Employees.All.Count);
                income.Text = L.Get("ui.staff.auto", "<coin> " + NumberFormatter.PerSecond(Sim.Economy.AutomatedPerSecond) + L.Get("ui.per_second"));
            };
        }

        private Action Card(RectTransform root, EmployeeState e)
        {
            UiShape card = Ui.Panel("Card", root, UiTheme.Card()).Stretch();
            Transform t = card.transform;
            Color32 color = UiTheme.Parse(e.Def.color);
            ShapeStyle slotStyle = UiTheme.Slot(30f);
            slotStyle.line = color;
            UiShape slot = Ui.Panel("Slot", t, slotStyle).Place(Ui.Left, 14f, 6f, 176f, 190f);
            UiIcon icon = Ui.Icon("Portrait", slot.transform, "employee_" + e.Def.id).Place(Ui.Centre, 0f, 4f, 184f, 184f);
            UiShape badge = Ui.Panel("Level", t, UiTheme.Badge(UiTheme.Violet)).Place(Ui.Left, Ui.Centre, 102f, -88f, 132f, 42f);
            GameText level = Ui.Title("Text", badge.transform, "", 26f, UiTheme.White).Stretch(6f, 0f, 6f, 0f);
            level.Shrink = true;
            UiIcon padlock = Ui.Icon("Lock", slot.transform, "lock").Place(Ui.Centre, 0f, 0f, 70f, 70f);
            GameText name = Ui.Title("Name", t, L.Get(e.Def.NameKey), 36f, UiTheme.White, TextAnchor.MiddleLeft).Row(208f, 10f, 296f, 44f);
            name.Shrink = true;
            GameText role = Ui.Label("Role", t, L.Get("ui.role." + e.Def.role.ToString().ToLowerInvariant()), 27f, Color32.Lerp(color, UiTheme.White, 0.35f), TextAnchor.MiddleLeft).Row(208f, 54f, 296f, 34f);
            role.Shrink = true;
            GameText text = Ui.Label("Text", t, L.Get(e.Def.DescriptionKey), 25f, UiTheme.Hex(0xE3D7FF), TextAnchor.UpperLeft).Row(208f, 90f, 296f, 64f);
            text.Wrap = true;
            text.Shrink = true;
            GameText effect = Ui.Label("Effect", t, "", 27f, UiTheme.White, TextAnchor.MiddleLeft).Row(208f, 160f, 296f, 48f);
            effect.Shrink = true;

            UiButton place = Ui.Button("Place", t, UiTheme.Radius(UiTheme.ButtonViolet(), 24f), () => Game.Ui.Workplace.Open(e));
            place.Place(Ui.TopRight, -16f, -14f, 268f, 74f);
            place.Content.Stretch();
            GameText where = Ui.Title("Text", place.Content, "", 27f, UiTheme.White).Stretch(12f, 0f, 12f, 8f);
            where.Shrink = true;

            UiButton buy = null;
            buy = Ui.Button("Buy", t, UiTheme.ButtonGreen(), () => { if (!Act(e, buy)) buy.Refuse(); });
            buy.Place(Ui.BottomRight, -16f, 14f, 268f, 118f);
            buy.Sound = "";
            buy.Repeat = () => e.Hired && Act(e, buy);
            GameText top = Ui.Label("Top", buy.Content, "", 26f, UiTheme.White, TextAnchor.MiddleCenter).Row(4f, 8f, 4f, 36f);
            top.Shrink = true;
            GameText cost = Ui.Title("Cost", buy.Content, "", 39f, UiTheme.White).Row(2f, 42f, 2f, 54f);
            cost.Shrink = true;
            if (e == Sim.Employees.All[0]) _first = buy;
            int state = -1;
            return () =>
            {
                bool open = IsOpen(e), green;
                if (!open)
                {
                    green = false;
                    text.Text = L.Get("ui.unlock_at_shop", e.Def.requiredShopLevel);
                    effect.Text = "";
                }
                else if (!e.Hired)
                {
                    green = Sim.Employees.CheckHire(e) == BuyResult.Ok;
                    text.Text = L.Get(e.Def.DescriptionKey);
                    top.Text = L.Get("ui.staff.hire");
                    cost.Text = "<coin> " + L.Num(e.Def.hireCost);
                    effect.Text = Effect(e, 1, 0);
                }
                else
                {
                    UpgradeQuote q = Sim.Employees.Quote(e, BuyModeBar.Mode);
                    green = q.Affordable && !q.MaxedOut;
                    top.Text = q.MaxedOut ? "" : L.Get("ui.plus_levels", q.Levels);
                    cost.Text = q.MaxedOut ? L.Get("ui.max") : "<coin> " + L.Num(q.Cost);
                    effect.Text = Effect(e, e.Level, q.MaxedOut ? 0 : Math.Min(e.Def.maxLevel, e.Level + Math.Max(1, q.Levels)));
                    level.Text = L.Get("ui.level_short", e.Level);
                    if (WorkplaceModal.Has(e)) where.Text = WorkplaceModal.Describe(Sim, e);
                }
                int now = (open ? 1 : 0) | (e.Hired ? 2 : 0) | (green ? 4 : 0);
                if (now == state) return;
                state = now;
                card.Style = !open ? UiTheme.CardLocked() : e.Hired ? UiTheme.Card() : UiTheme.CardGold();
                icon.Overlay = open ? UiTheme.Clear : UiTheme.Hex(0x160B33, 235);
                name.Solid(open ? UiTheme.White : UiTheme.Muted);
                Ui.Show(padlock, !open);
                Ui.Show(badge, e.Hired);
                Ui.Show(buy, open);
                Ui.Show(place, WorkplaceModal.Has(e));
                buy.Shape.Style = green ? UiTheme.ButtonGreen() : UiTheme.ButtonGrey();
            };
        }

        private bool Act(EmployeeState e, UiButton button)
        {
            if (!e.Hired)
            {
                BuyResult result = Sim.Employees.Hire(e);
                if (result != BuyResult.Ok) { Shopping.Explain(Game, result, false, e.Def.requiredShopLevel); return false; }
                Refresh();
                return true;
            }
            if (!Sim.Employees.Upgrade(e, BuyModeBar.Mode))
            {
                Game.Ui.Toasts.Hint("coin", L.Get(e.Level >= e.Def.maxLevel ? "ui.max" : "ui.need_coins"));
                return false;
            }
            Game.OnUpgraded(null);
            button.Celebrate();
            _flow.Tick(true);
            return true;
        }

        /// <summary>Чем полезен сотрудник на этом уровне и что даст следующий.</summary>
        private static string Effect(EmployeeState e, int level, int next)
        {
            string line = L.Get("ui.work.effect." + e.Def.role.ToString().ToLowerInvariant()) + "  <#FFFFFF>" + Value(e, level) + "</>";
            return next > level ? line + " <next> <#73FF57>" + Value(e, next) + "</>" : line;
        }

        private static string Value(EmployeeState e, int level)
        {
            switch (e.Def.role)
            {
                case EmployeeRole.Cashier: return L.Get("ui.value.per_second", NumberFormatter.Decimal(e.WorkRateAt(level), 2));
                case EmployeeRole.Loader:
                case EmployeeRole.RobotHelper:
                case EmployeeRole.Teleporter: return L.Get("ui.value.units", e.CarryAt(level));
                case EmployeeRole.Courier:
                case EmployeeRole.Drone:
                case EmployeeRole.Engineer:
                case EmployeeRole.StoreAdmin:
                case EmployeeRole.Scientist: return "+" + NumberFormatter.Percent(e.BonusAt(level));
                default: return "×" + NumberFormatter.Decimal(e.WorkRateAt(level) / e.WorkRateAt(1), 2);
            }
        }
    }
}
