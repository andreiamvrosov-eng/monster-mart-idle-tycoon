using System;
using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>
    /// Карта миров: тропа поднимается от гаража к измерению бесконечности. Внизу — рассказ о выбранном мире,
    /// переезд проходит через портал.
    /// </summary>
    public sealed class WorldsSheet : Sheet
    {
        private const float Step = 300f, InfoHeight = 420f;
        private const int Dots = 5;

        private sealed class Node
        {
            public WorldDefinition Def;
            public UiButton Button;
            public UiShape Ring;
            public UiIcon Icon, Lock, Medal;
            public GameText Name, Level;
            public UiShape[] Path;
            public Vector2 At;
            public int Look = -1;
        }

        private readonly List<Node> _nodes = new List<Node>();
        private readonly UiShape _info;
        private readonly UiIcon _byte;
        private readonly GameText _name, _text, _bonus, _quests, _goodsTitle;
        private readonly UiIcon[] _goods = new UiIcon[5], _guests = new UiIcon[5];
        private readonly UiBar _questBar;
        private readonly UiButton _go, _tasks;
        private int _selected = 1;
        private float _time;

        public WorldsSheet(GameManager game, UiLayer layer) : base(game, layer, SheetKind.Worlds, "ui.worlds.title", "planet", 0.86f, 0f)
        {
            RectTransform view = Scroll.View;
            view.offsetMin = new Vector2(view.offsetMin.x, 18f + InfoHeight + 12f);
            int count = Sim.Database.worlds.Count;
            float height = count * Step + 90f;
            for (int i = 0; i < count; i++) Backdrop(i, count, height);
            for (int i = 0; i < count; i++) _nodes.Add(Create(Sim.Database.worlds[i], height));
            for (int i = 1; i < count; i++) Path(_nodes[i - 1], _nodes[i]);
            foreach (Node n in _nodes) n.Button.transform.SetAsLastSibling();
            _byte = Ui.Icon("Byte", Scroll.Content, "byte").Place(Ui.Top, Ui.Centre, 0f, 0f, 104f, 104f);
            _byte.Shadow = 0.08f;
            Scroll.SetHeight(height);

            _info = Ui.Panel("Info", view.parent, UiTheme.CardGold());
            RectTransform rt = _info.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = Ui.Bottom;
            rt.offsetMin = new Vector2(20f, 18f);
            rt.offsetMax = new Vector2(-20f, 18f + InfoHeight);
            _name = Ui.Title("Name", rt, "", 42f, UiTheme.White, TextAnchor.MiddleLeft).Row(28f, 12f, 28f, 54f);
            _name.Shrink = true;
            _text = Ui.Label("Text", rt, "", 27f, UiTheme.Hex(0xE3D7FF), TextAnchor.UpperLeft).Row(28f, 66f, 28f, 68f);
            _text.Wrap = true;
            _text.Shrink = true;
            _bonus = Ui.Label("Bonus", rt, "", 28f, UiTheme.Green, TextAnchor.MiddleLeft).Row(28f, 136f, 28f, 38f);
            _bonus.Shrink = true;
            _goodsTitle = Ui.Label("GoodsTitle", rt, "", 25f, UiTheme.Muted, TextAnchor.MiddleLeft).Row(28f, 178f, 28f, 32f);
            _goodsTitle.Shrink = true;
            for (int i = 0; i < 5; i++)
            {
                _goods[i] = Ui.Icon("Product" + i, rt, "").Place(Ui.TopLeft, 24f + i * 92f, -210f, 86f, 86f);
                _guests[i] = Ui.Icon("Guest" + i, rt, "").Place(Ui.TopRight, -24f - (4 - i) * 92f, -210f, 86f, 86f);
            }
            _questBar = Ui.Bar("Quests", rt);
            _questBar.Place(Ui.BottomLeft, 26f, 36f, 330f, 46f);
            _quests = Ui.Title("Text", _questBar.transform, "", 25f, UiTheme.White).Stretch(8f, 0f, 8f, 0f);
            _quests.Shrink = true;
            _tasks = Ui.IconButton("Tasks", rt, UiTheme.Round(UiTheme.ButtonViolet(), 96f), "quests", 76f, () => Game.Ui.Quests.Open(2));
            _tasks.Place(Ui.BottomLeft, 372f, 14f, 96f, 96f);
            _go = Ui.TextButton("Go", rt, UiTheme.ButtonGreen(), "", 42f, Travel).Place(Ui.BottomRight, -22f, 16f, 480f, 100f);
            _go.Label.Shrink = true;
            _go.Sound = "";
        }

        /// <summary>Цвет неба плавно переходит от мира к миру.</summary>
        private void Backdrop(int i, int count, float height)
        {
            List<WorldDefinition> worlds = Sim.Database.worlds;
            Color32 here = UiTheme.Parse(worlds[i].color), above = UiTheme.Parse(worlds[Math.Min(count - 1, i + 1)].color), dark = UiTheme.Hex(0x120A2C);
            var style = new ShapeStyle { top = Color32.Lerp(above, dark, 0.66f), bottom = Color32.Lerp(here, dark, 0.66f) };
            Ui.Panel("Sky" + i, Scroll.Content, style).Row(0f, height - (i + 1.5f) * Step - 20f, 0f, Step + 1f);
            if (i == 0) Ui.Panel("Ground", Scroll.Content, UiTheme.Flat(Color32.Lerp(here, dark, 0.66f), 0f)).Row(0f, height - 0.5f * Step - 20f, 0f, 0.5f * Step + 20f);
            if (i == count - 1) Ui.Panel("Space", Scroll.Content, UiTheme.Flat(Color32.Lerp(above, dark, 0.66f), 0f)).Row(0f, 0f, 0f, height - (i + 1.5f) * Step - 19f);
            // Редкие звёзды: чем выше, тем их больше.
            for (int k = 0; k < 2 + i; k++)
            {
                float x = Mathf.Repeat(k * 0.37f + i * 0.21f, 1f) * 2f - 1f, y = Mathf.Repeat(k * 0.61f + i * 0.13f, 1f);
                UiIcon star = Ui.Icon("Star", Scroll.Content, "star_flat").Place(Ui.Top, Ui.Centre, x * 480f, -(height - (i + 0.5f + y) * Step), 16f + k % 3 * 8f, 16f + k % 3 * 8f);
                star.color = new Color32(255, 255, 255, (byte)(70 + k * 37 % 90));
            }
        }

        private Node Create(WorldDefinition w, float height)
        {
            var n = new Node { Def = w };
            n.At = new Vector2(Mathf.Sin((w.number - 1) * 1.35f) * 250f, -(height - (w.number - 0.5f) * Step - 10f));
            n.Button = Ui.Button("World" + w.number, Scroll.Content, UiTheme.Round(UiTheme.ButtonViolet(), 190f), () => Select(w.number));
            n.Button.Place(Ui.Top, Ui.Centre, n.At.x, n.At.y, 190f, 190f);
            n.Button.Content.Stretch();
            Transform t = n.Button.Content;
            n.Ring = Ui.Panel("Ring", t, new ShapeStyle()).Stretch(-14f, -14f, -14f, -14f);
            n.Icon = Ui.Icon("Icon", t, Art.World(w.number)).Place(Ui.Centre, 0f, 8f, 176f, 176f);
            n.Icon.Shadow = 0.05f;
            n.Lock = Ui.Icon("Lock", t, "lock").Place(Ui.Centre, 0f, 4f, 76f, 76f);
            n.Medal = Ui.Icon("Medal", t, "medal").Place(Ui.TopRight, Ui.Centre, -16f, -18f, 84f, 84f);
            // Подпись — с той стороны, где больше места.
            bool right = n.At.x <= 0f;
            UiShape plate = Ui.Panel("Plate", t, UiTheme.Radius(UiTheme.Pill(), 30f)).Place(right ? Ui.Right : Ui.Left, right ? Ui.Left : Ui.Right, right ? 16f : -16f, 0f, 330f, 112f);
            n.Name = Ui.Title("Name", plate.transform, "", 31f, UiTheme.White).Row(14f, 8f, 14f, 58f);
            n.Name.Shrink = true;
            n.Name.Wrap = true;
            n.Name.LineSpacing = 1f;
            n.Level = Ui.Title("Level", plate.transform, "", 26f, UiTheme.Gold).Row(14f, 68f, 14f, 36f);
            n.Level.Shrink = true;
            return n;
        }

        private void Path(Node a, Node b)
        {
            b.Path = new UiShape[Dots];
            for (int i = 0; i < Dots; i++)
            {
                float k = (i + 1f) / (Dots + 1f);
                Vector2 p = Vector2.Lerp(a.At, b.At, Mathf.Lerp(0.16f, 0.84f, (k - 0.166f) / 0.667f));
                b.Path[i] = Ui.Panel("Dot" + i, Scroll.Content, UiTheme.Badge(UiTheme.Violet)).Place(Ui.Top, Ui.Centre, p.x, p.y, 26f, 26f);
            }
        }

        protected override void OnShown()
        {
            WorldDefinition fresh = Sim.Worlds.NextUnvisited;
            Select(fresh != null ? fresh.number : Sim.Worlds.Current);
            Node n = _nodes[_selected - 1];
            Scroll.JumpTo(-n.At.y - Scroll.View.rect.height * 0.5f);
        }

        public override void Relocalize()
        {
            base.Relocalize();
            foreach (Node n in _nodes) { n.Look = -1; n.Name.Text = L.Get(n.Def.NameKey); }
            _goodsTitle.Text = L.Get("ui.worlds.goods");
            ShowInfo();
        }

        private void Select(int number)
        {
            _selected = number;
            foreach (Node n in _nodes) n.Look = -1;
            ShowInfo();
            Refresh();
        }

        private void ShowInfo()
        {
            WorldDefinition w = Sim.Database.World(_selected);
            bool open = Sim.Worlds.IsOpen(w);
            Color32 c = UiTheme.Parse(w.color);
            ShapeStyle s = UiTheme.Card();
            s.line = c;
            s.top = Color32.Lerp(c, UiTheme.Ink, 0.55f);
            s.bottom = Color32.Lerp(c, UiTheme.Ink, 0.82f);
            s.border = 5f;
            _info.Style = s;
            _name.Text = w.number + ". " + L.Get(w.NameKey);
            _name.Gradient(UiTheme.White, Color32.Lerp(c, UiTheme.White, 0.45f));
            _text.Text = L.Get(w.DescriptionKey);
            _bonus.Text = "<star> " + L.Get("ui.worlds.bonus." + w.bonus.ToString().ToLowerInvariant(), NumberFormatter.Percent(w.bonusFactor - 1d));
            int n = 0;
            foreach (ProductDefinition p in Sim.Database.products)
                if (p.world == w.number && n < 5) { _goods[n].Icon = "product_" + p.id; _goods[n].Overlay = open ? UiTheme.Clear : UiTheme.Hex(0x160B33, 235); n++; }
            for (; n < 5; n++) _goods[n].Icon = "";
            n = 0;
            foreach (CustomerDefinition g in Sim.Database.customers)
                if (g.world == w.number && n < 5) { _guests[n].Icon = "customer_" + g.id; _guests[n].Overlay = Sim.Stats.Visits(g.id) > 0 ? UiTheme.Clear : UiTheme.Hex(0x160B33, 235); n++; }
            for (; n < 5; n++) _guests[n].Icon = "";
        }

        private void Travel()
        {
            WorldManager worlds = Sim.Worlds;
            WorldDefinition w = Sim.Database.World(_selected);
            if (_selected == worlds.Current)
            {
                // Здесь уже стоит магазин: кнопка зовёт великана, если он ждёт.
                if (!worlds.FinaleReady) { Game.Ui.Quests.Open(2); return; }
                if (worlds.StartFinale()) Game.Ui.CloseSheet();
                else { _go.Refuse(); Game.Ui.Toasts.Hint("clock", L.Get("ui.worlds.busy")); }
                return;
            }
            if (!worlds.IsOpen(w)) { _go.Refuse(); Game.Ui.Toasts.Hint("lock", L.Get("ui.need_shop", w.requiredShopLevel)); return; }
            if (Sim.Events.Giant != null || Sim.Tutorial.IsActive) { _go.Refuse(); Game.Ui.Toasts.Hint("clock", L.Get("ui.worlds.busy")); return; }
            int number = _selected;
            Game.Ui.CloseSheet();
            Game.Ui.Portal.Play(UiTheme.Parse(w.color), Art.World(number), L.Get(w.NameKey), () =>
            {
                worlds.Travel(number);
                Game.SaveNow();
            });
        }

        public override void Refresh()
        {
            WorldManager worlds = Sim.Worlds;
            foreach (Node n in _nodes)
            {
                int number = n.Def.number;
                bool open = worlds.IsOpen(n.Def), here = number == worlds.Current, done = worlds.IsCompleted(number), selected = number == _selected;
                int look = (open ? 1 : 0) | (here ? 2 : 0) | (done ? 4 : 0) | (selected ? 8 : 0) | (worlds.IsVisited(number) ? 16 : 0);
                if (look == n.Look) continue;
                n.Look = look;
                Color32 c = UiTheme.Parse(n.Def.color);
                ShapeStyle s = UiTheme.Round(open ? UiTheme.ButtonViolet() : UiTheme.ButtonGrey(), 190f);
                if (open) { s.top = Color32.Lerp(c, UiTheme.White, 0.2f); s.bottom = Color32.Lerp(c, UiTheme.Ink, 0.45f); s.line = Color32.Lerp(c, UiTheme.White, 0.55f); }
                n.Button.Shape.Style = s;
                n.Ring.Style = selected ? new ShapeStyle { line = here ? UiTheme.Green : UiTheme.Gold, radius = 109f, border = 9f, shadow = new Color32(255, 212, 71, 110), shadowBlur = 24f } : new ShapeStyle();
                n.Icon.Overlay = open ? UiTheme.Clear : UiTheme.Hex(0x160B33, 225);
                Ui.Show(n.Lock, !open);
                Ui.Show(n.Medal, done);
                n.Level.Text = here ? "<#73FF57>" + L.Get("ui.worlds.here") + "</>" : done ? L.Get("ui.worlds.done") : open ? L.Get(worlds.IsVisited(number) ? "ui.worlds.open" : "ui.worlds.new") : "<shop> " + n.Def.requiredShopLevel;
                if (n.Path != null)
                    for (int i = 0; i < n.Path.Length; i++) n.Path[i].Style = UiTheme.Badge(open ? UiTheme.Gold : UiTheme.Hex(0x4C4070));
            }
            WorldDefinition w = Sim.Database.World(_selected);
            bool now = _selected == worlds.Current;
            Ui.Show(_questBar, now);
            Ui.Show(_tasks, now);
            if (now)
            {
                int done = 0, all = Sim.Quests.WorldQuests.Count;
                foreach (ActiveQuest q in Sim.Quests.WorldQuests) if (q.Done) done++;
                bool finished = worlds.IsCompleted(_selected);
                _questBar.Value = finished ? 1f : all > 0 ? done / (float)all : 0f;
                _quests.Text = finished ? L.Get("ui.worlds.done") : L.Get("ui.worlds.tasks", done, all);
                _go.Label.Text = worlds.FinaleReady ? L.Get("ui.quests.call") : L.Get(finished ? "ui.worlds.here" : "ui.worlds.to_tasks");
                _go.Shape.Style = worlds.FinaleReady ? UiTheme.ButtonGold() : finished ? UiTheme.ButtonGrey() : UiTheme.ButtonViolet();
                return;
            }
            bool can = worlds.IsOpen(w);
            _go.Label.Text = can ? "<#FFFFFF>" + L.Get("ui.worlds.go") + "</>" : "<lock> " + L.Get("ui.need_shop", w.requiredShopLevel);
            _go.Shape.Style = can ? UiTheme.ButtonGreen() : UiTheme.ButtonGrey();
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            _time += dt;
            // Байт парит над миром, в котором стоит магазин.
            Node here = _nodes[Sim.Worlds.Current - 1];
            _byte.rectTransform.anchoredPosition = here.At + new Vector2(0f, 128f + Mathf.Sin(_time * 2.4f) * 9f);
            string look = "look_" + Sim.Cosmetics.Selected(CosmeticKind.ByteLook).id;
            if (_byte.Icon != look) _byte.Icon = look;
            Node chosen = _nodes[_selected - 1];
            for (int i = 0; i < _nodes.Count; i++) _nodes[i].Icon.transform.localScale = Vector3.one * (_nodes[i] == chosen ? 1.06f + 0.04f * Mathf.Sin(_time * 3f) : 1f);
        }
    }

    /// <summary>Переход через портал: воронка закрывает экран, за ней меняется мир, и она раскрывается обратно.</summary>
    public sealed class PortalCurtain
    {
        private readonly RectTransform _root;
        private readonly UiShape _circle, _touch;
        private readonly UiRays _rays, _back;
        private readonly UiIcon _portal, _world;
        private readonly GameText _name;
        private readonly CanvasGroup _group;
        private float _time = -1f, _size;
        private Action _middle;

        private const float In = 0.55f, Hold = 0.95f, Out = 0.6f;

        public PortalCurtain(UiLayer layer)
        {
            _root = Ui.Node("Portal", layer.Full).Stretch();
            _group = Ui.Group(_root);
            _touch = Ui.Panel("Touch", _root, new ShapeStyle(), true).Stretch();
            _circle = Ui.Panel("Circle", _root, new ShapeStyle()).Place(Ui.Centre, 0f, 0f, 100f, 100f);
            _back = RewardModal.Rays(_root, 2600f, 14);
            _back.Place(Ui.Centre, 0f, 0f, 2600f, 2600f);
            _rays = RewardModal.Rays(_root, 1700f, 9);
            _rays.Place(Ui.Centre, 0f, 0f, 1700f, 1700f);
            _portal = Ui.Icon("Portal", _root, "portal").Place(Ui.Centre, 0f, 60f, 620f, 620f);
            _world = Ui.Icon("World", _root, "").Place(Ui.Centre, 0f, 60f, 330f, 330f);
            _world.Shadow = 0.05f;
            _name = Ui.Title("Name", _root, "", 74f, UiTheme.White).Place(Ui.Centre, 0f, -360f, 980f, 110f);
            _name.Shrink = true;
            Ui.Show(_root, false);
        }

        public bool Playing { get { return _time >= 0f; } }

        public void Play(Color32 color, string icon, string name, Action middle)
        {
            if (Playing) return;
            _middle = middle;
            _time = 0f;
            Rect r = _root.rect;
            _size = Mathf.Sqrt(r.width * r.width + r.height * r.height) * 1.08f;
            Color32 dark = UiTheme.Hex(0x120A2C);
            _circle.Style = new ShapeStyle { top = Color32.Lerp(color, dark, 0.45f), bottom = Color32.Lerp(color, dark, 0.8f), line = Color32.Lerp(color, UiTheme.White, 0.5f), radius = 5000f, border = 14f };
            _rays.color = new Color32(color.r, color.g, color.b, 120);
            _back.color = new Color32(255, 255, 255, 30);
            _world.Icon = icon;
            _name.Text = name;
            _name.Gradient(UiTheme.White, Color32.Lerp(color, UiTheme.White, 0.4f));
            Ui.Show(_root, true);
            _root.SetAsLastSibling();
            AudioManager.Play("turbo_start", 0.8f, 0.7f);
            Haptics.Medium();
            Paint();
        }

        public void Tick(float dt)
        {
            if (_time < 0f) return;
            bool before = _time < In;
            // Смена мира занимает мгновение: длинный кадр не должен съесть саму анимацию.
            _time += Mathf.Min(dt, 0.05f);
            if (before && _time >= In && _middle != null)
            {
                Action middle = _middle;
                _middle = null;
                middle();
                AudioManager.Play("levelup", 0.7f);
            }
            if (_time >= In + Hold + Out)
            {
                _time = -1f;
                Ui.Show(_root, false);
                return;
            }
            Paint();
        }

        private void Paint()
        {
            float cover = _time < In ? Tween.Evaluate(Ease.InCubic, _time / In) : _time < In + Hold ? 1f : 1f - Tween.Evaluate(Ease.InCubic, (_time - In - Hold) / Out);
            float size = Mathf.Max(2f, _size * cover);
            _circle.rectTransform.sizeDelta = new Vector2(size, size);
            float inside = Mathf.Clamp01((cover - 0.55f) / 0.45f), spin = _time * 130f;
            _rays.transform.localRotation = Quaternion.Euler(0f, 0f, spin);
            _back.transform.localRotation = Quaternion.Euler(0f, 0f, -spin * 0.5f);
            _rays.transform.localScale = _back.transform.localScale = Vector3.one * Mathf.Max(0.001f, inside);
            _portal.transform.localRotation = Quaternion.Euler(0f, 0f, -spin * 1.6f);
            _portal.transform.localScale = Vector3.one * Mathf.Max(0.001f, cover * (1f + 0.05f * Mathf.Sin(_time * 9f)));
            float show = Mathf.Clamp01((_time - In * 0.9f) / 0.35f) * inside;
            _world.transform.localScale = Vector3.one * Mathf.Max(0.001f, Tween.Evaluate(Ease.OutBack, show));
            _name.transform.localScale = Vector3.one * Mathf.Max(0.001f, Tween.Evaluate(Ease.OutBack, show));
            _group.blocksRaycasts = cover > 0.05f;
        }
    }
}
