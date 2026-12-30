using System;
using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>«Сотрудники»: наём и обучение кассира, знакомые покупатели.</summary>
    public sealed class StaffSheet : Sheet
    {
        private const float StaffHeight = 300f, GuestHeight = 168f;

        private sealed class Guest
        {
            public CustomerDefinition Def;
            public UiShape Shape;
            public UiIcon Icon;
            public GameText Name, Ability, Visits;
            public UiIcon[] Loves;
        }

        private readonly EmployeeState _staff;
        private readonly UiShape _card;
        private readonly GameText _name, _role, _text, _effect, _top, _cost, _level, _guestsTitle;
        private readonly UiButton _buy;
        private readonly UiShape _badge;
        private readonly BuyModeBar _mode;
        private readonly List<Guest> _guests = new List<Guest>();
        private bool _green = true;

        public StaffSheet(GameManager game, UiLayer layer) : base(game, layer, SheetKind.Staff, "ui.staff.title", "employee_octavia", 0.63f, 76f)
        {
            _mode = new BuyModeBar(Head, Refresh);
            _mode.Rect.Stretch(0f, 0f, 0f, 2f);
            _staff = Sim.Employees.All[0];
            _card = Ui.Panel("Employee", Scroll.Content, UiTheme.CardGold()).Row(8f, 4f, 8f, StaffHeight);
            Transform t = _card.transform;
            UiShape slot = Ui.Panel("Slot", t, UiTheme.Slot(32f)).Place(Ui.Left, 18f, 0f, 236f, 260f);
            Ui.Icon("Portrait", slot.transform, "employee_" + _staff.Def.id).Place(Ui.Centre, 0f, 6f, 246f, 246f);
            _badge = Ui.Panel("Level", t, UiTheme.Badge(UiTheme.Violet)).Place(Ui.Left, Ui.Centre, 136f, -118f, 150f, 48f);
            _level = Ui.Title("Text", _badge.transform, "", 29f, UiTheme.White).Stretch(6f, 0f, 6f, 0f);
            _name = Ui.Title("Name", t, "", 42f, UiTheme.White, TextAnchor.MiddleLeft).Row(276f, 16f, 20f, 52f);
            _role = Ui.Label("Role", t, "", 27f, UiTheme.Gold, TextAnchor.MiddleLeft).Row(276f, 66f, 20f, 34f);
            _text = Ui.Label("Text", t, "", 26f, UiTheme.Hex(0xE3D7FF), TextAnchor.UpperLeft).Row(276f, 104f, 22f, 72f);
            _text.Wrap = true;
            _text.Shrink = true;
            _effect = Ui.Label("Effect", t, "", 27f, UiTheme.White, TextAnchor.MiddleLeft).Row(276f, 190f, 296f, 88f);
            _effect.Wrap = true;
            _effect.Shrink = true;
            _buy = Ui.Button("Buy", t, UiTheme.ButtonGreen(), () => { if (!Buy()) _buy.Refuse(); });
            _buy.Place(Ui.BottomRight, -18f, 16f, 268f, 110f);
            _buy.Sound = "";
            _buy.Repeat = () => _staff.Hired && Buy();
            _top = Ui.Label("Top", _buy.Content, "", 26f, UiTheme.White, TextAnchor.MiddleCenter).Row(4f, 6f, 4f, 34f);
            _top.Shrink = true;
            _cost = Ui.Title("Cost", _buy.Content, "", 38f, UiTheme.White).Row(2f, 38f, 2f, 52f);
            _cost.Shrink = true;

            float y = 4f + StaffHeight + 18f;
            _guestsTitle = Ui.Title("GuestsTitle", Scroll.Content, "", 36f, UiTheme.White, TextAnchor.MiddleLeft).Row(24f, y, 24f, 50f);
            y += 60f;
            foreach (CustomerDefinition d in Sim.Database.customers)
            {
                Guest g = Create(d);
                g.Shape.Row(8f, y, 8f, GuestHeight);
                y += GuestHeight + CardGap;
                _guests.Add(g);
            }
            Scroll.SetHeight(y);
        }

        public RectTransform BuyRect { get { return (RectTransform)_buy.transform; } }

        private Guest Create(CustomerDefinition d)
        {
            var g = new Guest { Def = d, Shape = Ui.Panel("Guest_" + d.id, Scroll.Content, UiTheme.Card()) };
            Transform t = g.Shape.transform;
            UiShape slot = Ui.Panel("Slot", t, UiTheme.Slot()).Place(Ui.Left, 16f, 0f, 138f, 138f);
            g.Icon = Ui.Icon("Icon", slot.transform, "customer_" + d.id).Stretch(2f, 2f, 2f, 2f);
            g.Name = Ui.Title("Name", t, "", 32f, UiTheme.White, TextAnchor.MiddleLeft).Row(174f, 12f, 250f, 44f);
            g.Name.Shrink = true;
            g.Ability = Ui.Label("Ability", t, "", 26f, UiTheme.Hex(0xE3D7FF), TextAnchor.UpperLeft).Row(174f, 58f, 250f, 96f);
            g.Ability.Wrap = true;
            g.Ability.Shrink = true;
            g.Visits = Ui.Label("Visits", t, "", 25f, UiTheme.Muted, TextAnchor.MiddleRight).Place(Ui.TopRight, -20f, -14f, 226f, 40f);
            g.Visits.Shrink = true;
            var loves = new List<string>();
            foreach (ProductDefinition p in Sim.Database.products)
                foreach (string who in p.lovedBy) if (who == d.id) loves.Add(p.id);
            g.Loves = new UiIcon[Mathf.Min(3, loves.Count)];
            for (int i = 0; i < g.Loves.Length; i++) g.Loves[i] = Ui.Icon("Love" + i, t, "product_" + loves[i]).Place(Ui.BottomRight, -18f - i * 74f, 14f, 78f, 78f);
            return g;
        }

        private bool Buy()
        {
            if (!_staff.Hired)
            {
                BuyResult result = Sim.Employees.Hire(_staff);
                if (result != BuyResult.Ok) { Game.Ui.Toasts.Hint("coin", L.Get("ui.need_coins")); return false; }
                Refresh();
                return true;
            }
            if (!Sim.Employees.Upgrade(_staff, BuyModeBar.Mode)) { Game.Ui.Toasts.Hint("coin", L.Get("ui.need_coins")); return false; }
            Game.OnUpgraded(null);
            _buy.Celebrate();
            Refresh();
            return true;
        }

        protected override void OnShown() { _mode.Sync(); }

        public override void Relocalize()
        {
            base.Relocalize();
            _mode.Sync();
            _guestsTitle.Text = L.Get("ui.staff.guests");
            _name.Text = L.Get(_staff.Def.NameKey);
            _role.Text = L.Get("ui.role.cashier");
            _text.Text = L.Get(_staff.Def.DescriptionKey);
        }

        public override void Refresh()
        {
            Ui.Show(_badge, _staff.Hired);
            _level.Text = L.Get("ui.level_short", _staff.Level);
            bool green;
            if (!_staff.Hired)
            {
                BigNumber cost = BigNumber.FromDouble(_staff.Def.hireCost);
                green = Sim.Employees.CheckHire(_staff) == BuyResult.Ok;
                _top.Text = L.Get("ui.staff.hire");
                _cost.Text = "<coin> " + L.Num(cost);
                _effect.Text = L.Get("ui.staff.speed") + "\n<#73FF57>" + Rate(_staff.WorkRateAt(1)) + "</>";
            }
            else
            {
                UpgradeQuote q = Sim.Employees.Quote(_staff, BuyModeBar.Mode);
                green = q.Affordable && !q.MaxedOut;
                string now = Rate(_staff.WorkRateAt(_staff.Level));
                _top.Text = q.MaxedOut ? "" : L.Get("ui.plus_levels", q.Levels);
                _cost.Text = q.MaxedOut ? L.Get("ui.max") : "<coin> " + L.Num(q.Cost);
                _effect.Text = L.Get("ui.staff.speed") + "\n<#FFFFFF>" + now + "</>" + (q.MaxedOut ? "" : " <next> <#73FF57>" + Rate(_staff.WorkRateAt(_staff.Level + Math.Max(1, q.Levels))) + "</>");
            }
            if (green != _green)
            {
                _green = green;
                _buy.Shape.Style = green ? UiTheme.ButtonGreen() : UiTheme.ButtonGrey();
            }
            foreach (Guest g in _guests)
            {
                long visits = Sim.Stats.Visits(g.Def.id);
                bool known = visits > 0;
                g.Icon.Overlay = known ? UiTheme.Clear : UiTheme.Hex(0x160B33, 245);
                g.Shape.Style = known ? UiTheme.Card() : UiTheme.CardLocked();
                g.Name.Text = known ? L.Get(g.Def.NameKey) : "???";
                bool later = Sim.Building.ShopLevel < g.Def.requiredShopLevel;
                g.Ability.Text = known ? L.Get(g.Def.AbilityKey, L.Num(g.Def.AbilityValue)) : later ? L.Get("ui.guest_at_shop", g.Def.requiredShopLevel) : L.Get("ui.guest_soon");
                g.Visits.Text = known ? L.Plural("ui.visits", visits) : "";
                foreach (UiIcon icon in g.Loves) Ui.Show(icon, known);
            }
        }

        private static string Rate(float perSecond) { return L.Get("ui.value.per_second", NumberFormatter.Decimal(perSecond, 2)); }
    }
}
