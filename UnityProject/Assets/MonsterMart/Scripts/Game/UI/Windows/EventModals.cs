using System;
using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>События: что идёт сейчас, какие уже случались, и какой сезон на дворе.</summary>
    public sealed class EventsModal : ListModal
    {
        private int _signature = -1;

        public EventsModal(GameManager game, UiLayer layer) : base(game, layer, "Events", "ui.events.title", 980f, 1620f, null, 0f, 0f) { }

        protected override void Fill()
        {
            _signature = Signature();
            SeasonDefinition season = Sim.Seasons.Current;
            if (season != null)
            {
                Flow.Add("Season", 176f, root =>
                {
                    var card = new RowCard(root, 176f, Art.Season(season.id), 230f, () => Game.Ui.Season.Open());
                    ShapeStyle s = UiTheme.CardGold();
                    s.line = UiTheme.Parse(season.color);
                    card.Shape.Style = s;
                    card.Button.Sound = "button";
                    card.Name.Text = L.Get("season." + season.id);
                    return () =>
                    {
                        int ready = Sim.Seasons.Ready;
                        card.Text.Text = L.Get("ui.season.left", Sim.Seasons.DaysLeft);
                        card.ShowBar(Sim.Seasons.StepsOpen / (float)season.road.Count, Sim.Seasons.StepsOpen + " / " + season.road.Count);
                        card.SetButton(ready > 0 ? ButtonLook.Green : ButtonLook.Violet, "", ready > 0 ? L.Get("ui.claim") : L.Get("ui.open"));
                    };
                });
            }
            Flow.Heading(L.Get("ui.events.now"));
            if (Sim.Events.Active.Count == 0) Flow.Note(L.Get("ui.events.none"), 29f, UiTheme.Muted, TextAnchor.UpperCenter);
            foreach (ShopEvent active in Sim.Events.Active)
            {
                ShopEvent e = active;
                bool riot = e.Id == EventManager.Riot;
                Flow.Add("Active", 232f, root =>
                {
                    var card = new RowCard(root, 232f, Art.Event(e.Id), riot ? 240f : 0f, () => { Close(); Game.Ui.Wires.Open(); });
                    card.Gild();
                    card.Name.Text = L.Get(e.Def.NameKey);
                    card.Text.Text = Describe(e.Def);
                    if (riot) card.SetButton(ButtonLook.Green, "", L.Get("ui.events.repair"));
                    return () => card.ShowBar(e.Left01, NumberFormatter.Time(e.TimeLeft) + (e.Goal > 0 ? "   ·   " + e.Score + " / " + e.Goal : ""));
                });
            }
            Flow.Heading(L.Get("ui.events.all"));
            foreach (EventDefinition definition in Sim.Database.events)
            {
                EventDefinition d = definition;
                Flow.Add("Event", 166f, root =>
                {
                    var card = new RowCard(root, 166f, Art.Event(d.id), 0f, null);
                    bool seen = Sim.Events.Seen(d.id), open = d.requiredShopLevel <= Sim.Building.ShopLevel;
                    card.SetLocked(!seen);
                    card.Name.Text = seen ? L.Get(d.NameKey) : "???";
                    card.Text.Text = seen ? Describe(d) : open ? L.Get("ui.events.unseen") : L.Get("ui.unlock_at_shop", d.requiredShopLevel);
                    return null;
                });
            }
        }

        /// <summary>Описание события: у нашествия зомби в нём есть число.</summary>
        public static string Describe(EventDefinition d) { return d.id == EventManager.Zombies ? L.Get(d.DescriptionKey, 8) : L.Get(d.DescriptionKey); }

        private int Signature()
        {
            int s = Sim.Events.Active.Count * 100;
            foreach (EventDefinition d in Sim.Database.events) if (Sim.Events.Seen(d.id)) s++;
            return s;
        }

        protected override void Refresh() { if (Visible && Signature() != _signature) Refill(false); }
    }

    /// <summary>Бунт роботов: повернуть провода, чтобы ток дошёл от батареи до робота.</summary>
    public sealed class WiresModal : Modal
    {
        private const float Cell = 172f;
        private static readonly Color32 Dead = UiTheme.Hex(0x5B4794), Live = UiTheme.Hex(0x73FF57);

        private sealed class Tube
        {
            public RectTransform Turn;
            public UiShape Slot, Hub;
            public readonly UiShape[] Arms = new UiShape[4];
            public int Links = -1;
            public bool Powered;
        }

        private readonly Tube[] _tubes = new Tube[16];
        private readonly UiIcon _battery, _robot;
        private readonly GameText _text, _timer;
        private readonly RectTransform _board;
        private WirePuzzle _puzzle;
        private float _closing;

        public WiresModal(GameManager game, UiLayer layer) : base(game, layer, "Wires", 980f, 1120f, true)
        {
            _text = Ui.Label("Text", Window, "", 31f, UiTheme.Hex(0xE3D7FF), TextAnchor.MiddleCenter).Row(50f, 76f, 50f, 84f);
            _text.Wrap = true;
            _text.Shrink = true;
            _timer = Ui.Title("Timer", Window, "", 44f, UiTheme.White).Place(Ui.Bottom, 0f, 34f, 400f, 60f);
            _board = Ui.Node("Board", Window).Place(Ui.Top, 0f, -184f, Cell * 4f, Cell * 4f);
            for (int i = 0; i < _tubes.Length; i++)
            {
                int cell = i;
                var t = new Tube();
                UiButton b = Ui.Button("Cell" + i, _board, UiTheme.Slot(24f), () => Turn(cell));
                b.Place(Ui.BottomLeft, 5f + i % 4 * Cell, 5f + i / 4 * Cell, Cell - 10f, Cell - 10f);
                b.Sound = "";
                b.Content.Stretch();
                t.Slot = b.Shape;
                t.Turn = Ui.Node("Turn", b.Content).Place(Ui.Centre, 0f, 0f, Cell - 10f, Cell - 10f);
                for (int k = 0; k < 4; k++)
                {
                    // Рукав провода: 0 — вверх, 1 — вправо, 2 — вниз, 3 — влево.
                    UiShape arm = Ui.Panel("Arm" + k, t.Turn, UiTheme.Flat(Dead, 0f));
                    bool upright = k % 2 == 0;
                    float half = (Cell - 10f) * 0.5f;
                    arm.Place(Ui.Centre, k == 0 ? Ui.Bottom : k == 1 ? Ui.Left : k == 2 ? Ui.Top : Ui.Right, 0f, 0f, upright ? 30f : half, upright ? half : 30f);
                    t.Arms[k] = arm;
                }
                t.Hub = Ui.Panel("Hub", t.Turn, UiTheme.Badge(Dead)).Place(Ui.Centre, 0f, 0f, 56f, 56f);
                _tubes[i] = t;
            }
            _battery = Ui.Icon("Battery", _board, "bolt").Place(Ui.BottomLeft, Ui.Centre, -62f, 0f, 110f, 110f);
            _robot = Ui.Icon("Robot", _board, "employee_bip").Place(Ui.BottomRight, Ui.Centre, 66f, 0f, 124f, 124f);
        }

        public void Open()
        {
            _puzzle = Game.Sim.Events.Puzzle;
            if (_puzzle == null || !Game.Sim.Events.Is(EventManager.Riot)) return;
            _closing = 0f;
            for (int i = 0; i < _tubes.Length; i++) _tubes[i].Links = -1;
            Appear();
            Paint();
        }

        public override void Relocalize()
        {
            SetTitle(L.Get("ui.wires.title"));
            _text.Text = L.Get("ui.wires.text");
        }

        private void Turn(int cell)
        {
            if (_puzzle == null || _puzzle.Solved) return;
            Game.Sim.Events.RotateWire(cell);
            AudioManager.PlayVaried("scan", 0.6f, 0.1f);
            Haptics.Light();
            Paint();
            RectTransform turn = _tubes[cell].Turn;
            Tween.Run(turn, 7, 0.16f, Ease.OutCubic, k => turn.localRotation = Quaternion.Euler(0f, 0f, 90f * (1f - k)));
            if (!_puzzle.Solved) return;
            _closing = 1.3f;
            _robot.transform.localScale = Vector3.one;
            Tween.Punch(_robot.transform, 0.4f, 0.8f);
            AudioManager.Play("reward");
            Haptics.Heavy();
        }

        private void Paint()
        {
            _battery.rectTransform.anchoredPosition = new Vector2(-62f, (_puzzle.StartRow + 0.5f) * Cell);
            _robot.rectTransform.anchoredPosition = new Vector2(66f, (_puzzle.EndRow + 0.5f) * Cell);
            _robot.Grey = _puzzle.Solved ? 0f : 0.9f;
            for (int i = 0; i < _tubes.Length; i++)
            {
                Tube t = _tubes[i];
                int links = _puzzle.Links(i);
                bool powered = _puzzle.Powered(i);
                if (t.Links == links && t.Powered == powered) continue;
                t.Links = links;
                t.Powered = powered;
                Color32 c = powered ? Live : Dead;
                for (int k = 0; k < 4; k++)
                {
                    Ui.Show(t.Arms[k], (links & (1 << k)) != 0);
                    t.Arms[k].Style = UiTheme.Flat(c, 0f);
                }
                t.Hub.Style = UiTheme.Badge(c);
            }
        }

        public override void Tick(float dt)
        {
            ShopEvent riot = Game.Sim.Events.Get(EventManager.Riot);
            if (_closing > 0f)
            {
                _closing -= dt;
                if (_closing <= 0f) Close();
                return;
            }
            if (riot == null) { Close(); return; }
            _timer.Text = NumberFormatter.Time(riot.TimeLeft);
        }
    }

    /// <summary>«КОДЫ»: своя клавиатура, поэтому окно одинаково работает на телефоне и в браузере.</summary>
    public sealed class CodesModal : Modal
    {
        private const int MaxLength = 20;
        private static readonly string[] Lines = { "1234567890", "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM" };
        private readonly UiShape _field;
        private readonly GameText _code, _answer;
        private readonly UiButton _go, _close;
        private readonly UiIcon _key;
        private string _typed = "";
        private float _time;

        public CodesModal(GameManager game, UiLayer layer) : base(game, layer, "Codes", 1000f, 1090f, true)
        {
            _key = Ui.Icon("Key", Window, "key").Place(Ui.Top, 0f, -62f, 170f, 170f);
            _field = Ui.Panel("Field", Window, UiTheme.Slot(30f)).Row(50f, 246f, 50f, 112f);
            _code = Ui.Title("Code", _field.transform, "", 56f, UiTheme.White).Stretch(20f, 0f, 20f, 0f);
            _code.Shrink = true;
            _answer = Ui.Label("Answer", Window, "", 32f, UiTheme.Muted, TextAnchor.MiddleCenter).Row(40f, 364f, 40f, 56f);
            _answer.Shrink = true;
            for (int line = 0; line < Lines.Length; line++)
            {
                string keys = Lines[line];
                for (int i = 0; i < keys.Length; i++)
                {
                    char c = keys[i];
                    UiButton b = Ui.TextButton("Key" + c, Window, KeyStyle(), c.ToString(), 42f, () => Type(c));
                    b.Place(Ui.Top, (i - (keys.Length - 1) * 0.5f) * 93f - (line == 3 ? 50f : 0f), -430f - line * 114f, 85f, 104f);
                    b.Sound = "tap";
                    b.Content.Stretch(0f, 0f, 0f, 8f);
                }
            }
            UiButton erase = Ui.IconButton("Erase", Window, KeyStyle(), "left", 54f, Erase);
            erase.Place(Ui.Top, 336f, -430f - 3 * 114f, 156f, 104f);
            erase.Sound = "tap";
            erase.Repeat = () => { Erase(); return _typed.Length > 0; };
            _close = Ui.TextButton("Cancel", Window, UiTheme.ButtonViolet(), "", 38f, Close).Place(Ui.BottomLeft, 50f, 32f, 400f, 120f);
            _go = Ui.TextButton("Activate", Window, UiTheme.ButtonGreen(), "", 38f, Activate).Place(Ui.BottomRight, -50f, 32f, 470f, 120f);
            _go.Sound = "";
            _go.Label.Shrink = _close.Label.Shrink = true;
        }

        private static ShapeStyle KeyStyle()
        {
            ShapeStyle s = UiTheme.Radius(UiTheme.ButtonViolet(), 20f);
            s.edgeHeight = 8f;
            s.shadow = UiTheme.Clear;
            s.shadowBlur = 0f;
            return s;
        }

        public void Open()
        {
            _typed = "";
            Appear();
            Answer("ui.codes.hint", UiTheme.Muted);
        }

        public override void Relocalize()
        {
            SetTitle(L.Get("ui.codes.title"));
            _go.Label.Text = L.Get("ui.codes.activate");
            _close.Label.Text = L.Get("ui.close");
            PaintCode();
        }

        private void Type(char c)
        {
            if (_typed.Length >= MaxLength) { _code.transform.localScale = Vector3.one; Tween.Punch(_code.transform, 0.04f, 0.2f); return; }
            _typed += c;
            PaintCode();
            Answer("ui.codes.hint", UiTheme.Muted);
        }

        private void Erase()
        {
            if (_typed.Length == 0) return;
            _typed = _typed.Substring(0, _typed.Length - 1);
            PaintCode();
        }

        private void PaintCode()
        {
            bool empty = _typed.Length == 0;
            _code.Text = empty ? L.Get("ui.codes.enter") : _typed;
            _code.color = empty ? UiTheme.Hex(0x8B7BC0) : UiTheme.White;
        }

        private void Answer(string key, Color32 color)
        {
            _answer.Text = L.Get(key);
            _answer.color = color;
        }

        private void Activate()
        {
            if (_typed.Length == 0) { _go.Refuse(); return; }
            string code = _typed;
            Game.Sim.PromoCodes.Activate(code, (result, given) =>
            {
                switch (result)
                {
                    case PromoResult.Success:
                        Game.SaveNow();
                        _typed = "";
                        PaintCode();
                        Answer("ui.codes.ok", UiTheme.Green);
                        Game.Ui.Reward.Show("key", L.Get("ui.codes.title"), code, L.Get("ui.codes.ok"), UiTheme.Neon, given, true);
                        break;
                    case PromoResult.AlreadyUsed: Fail("ui.codes.used"); break;
                    case PromoResult.NoInternet: Fail("ui.codes.offline"); break;
                    default: Fail("ui.codes.not_found"); break;
                }
            });
        }

        private void Fail(string key)
        {
            Answer(key, UiTheme.Hex(0xFF7A8F));
            _go.Refuse();
            Haptics.Medium();
        }

        public override void Tick(float dt)
        {
            _time += dt;
            _key.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_time * 1.8f) * 7f);
            // На компьютере код можно набрать обычной клавиатурой.
            for (int line = 0; line < Lines.Length; line++)
                for (int i = 0; i < Lines[line].Length; i++)
                {
                    char c = Lines[line][i];
                    if (Input.GetKeyDown(c >= 'A' ? KeyCode.A + (c - 'A') : KeyCode.Alpha0 + (c - '0'))) Type(c);
                }
            if (Input.GetKeyDown(KeyCode.Backspace)) Erase();
            if (Input.GetKeyDown(KeyCode.Return)) Activate();
        }
    }
}
