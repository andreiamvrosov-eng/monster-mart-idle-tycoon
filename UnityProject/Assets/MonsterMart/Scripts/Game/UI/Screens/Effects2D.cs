using System;
using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Всплывающие числа над кассой и предметами.</summary>
    public sealed class FloatingTexts
    {
        private sealed class Item { public GameText Text; public Vector3 World; public float Time, Length, Side, Half, Lift, LiftTo; public bool Big, OnScreen; }

        private const int Capacity = 22;
        private readonly GameManager _game;
        private readonly UiLayer _layer;
        private readonly RectTransform _root;
        private readonly List<Item> _active = new List<Item>();
        private readonly Stack<Item> _free = new Stack<Item>();
        private int _side;

        public FloatingTexts(GameManager game, UiLayer layer)
        {
            _game = game;
            _layer = layer;
            _root = Ui.Node("Floats", layer.Full).Stretch();
        }

        public void SetVisible(bool visible) { Ui.Show(_root, visible); }

        /// <summary>Крупная надпись в точке макета, а не мира: комбо, TURBO.</summary>
        public void Announce(Vector2 at, string text, Color32 top, Color32 bottom, float size, float seconds)
        {
            // Новая надпись вытесняет прежнюю, если та ещё висит на том же месте.
            foreach (Item other in _active)
                if (other.OnScreen && ((Vector2)other.World - at).sqrMagnitude < 300f * 300f) other.Time = Mathf.Max(other.Time, other.Length * 0.88f);
            Show(at, text, top, bottom, size, seconds, true);
            _active[_active.Count - 1].OnScreen = true;
        }

        /// <summary>Новое число появляется снизу, а те, что уже висят на этом месте, поднимаются на строку выше.</summary>
        private void MakeRoom(Vector3 world, float size)
        {
            for (int i = 0; i < _active.Count; i++)
            {
                Item other = _active[i];
                if (other.Big || other.OnScreen || (other.World - world).sqrMagnitude > 0.7f) continue;
                other.LiftTo += (size + other.Text.Size) * 0.48f;
                // Длинный столбик не нужен: верхние строки гаснут раньше.
                if (other.LiftTo > 190f) other.Time = Mathf.Max(other.Time, other.Length * 0.7f);
            }
        }

        public void Show(Vector3 world, string text, Color32 top, Color32 bottom, float size, float seconds, bool big)
        {
            if (!big) MakeRoom(world, size);
            Item item;
            if (_active.Count >= Capacity)
            {
                item = _active[0];
                _active.RemoveAt(0);
            }
            else if (_free.Count > 0) item = _free.Pop();
            else item = new Item { Text = Ui.Title("Float", _root, "", size, UiTheme.White).Place(Ui.BottomLeft, Ui.Centre, 0f, 0f, 720f, 150f) };
            item.Text.Size = size;
            item.Text.Gradient(top, bottom);
            item.Text.Outline(UiTheme.Ink, Mathf.Clamp(size * 0.09f, 3f, 8f));
            item.Text.Text = text;
            item.Half = Mathf.Min(item.Text.MeasureWidth(), 720f) * 0.5f + 18f;
            item.World = world;
            item.Time = 0f;
            item.Length = seconds;
            item.Big = big;
            item.OnScreen = false;
            item.Lift = item.LiftTo = 0f;
            // Лёгкий разброс в стороны, чтобы столбик чисел не выглядел таблицей.
            _side = (_side + 1) % 5;
            item.Side = big ? 0f : (_side - 2) * 12f;
            item.Text.transform.SetAsLastSibling();
            Ui.Show(item.Text, true);
            _active.Add(item);
        }

        public void Money(Vector3 world, BigNumber amount, double multiplier)
        {
            bool strong = multiplier >= 3d;
            float size = multiplier >= 5d ? 74f : strong ? 66f : multiplier > 1d ? 58f : 52f;
            Show(world, "+" + L.Num(amount) + "$", strong ? UiTheme.Hex(0xFFF7D6) : UiTheme.Hex(0xE9FFE2), strong ? UiTheme.GoldDark : UiTheme.Hex(0x55E63C), size, 0.95f, false);
        }

        public void Tick(float dt)
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                Item item = _active[i];
                item.Time += dt;
                float k = item.Time / item.Length;
                if (k >= 1f)
                {
                    _active.RemoveAt(i);
                    Ui.Show(item.Text, false);
                    _free.Push(item);
                    continue;
                }
                float rise = 1f - (1f - k) * (1f - k);
                item.Lift = Mathf.Lerp(item.Lift, item.LiftTo, 1f - Mathf.Exp(-dt * 20f));
                Vector2 at = item.OnScreen ? (Vector2)item.World : _layer.FromScreen(_game.Camera.ToScreen(item.World));
                // Крупная надпись у края экрана сдвигается внутрь, чтобы её было видно целиком.
                float x = Mathf.Clamp(at.x + item.Side * rise, item.Half, Mathf.Max(item.Half, _layer.Size.x - item.Half));
                item.Text.rectTransform.anchoredPosition = new Vector2(x, at.y + item.Lift + rise * (item.Big ? 90f : 130f));
                float pop = Mathf.Min(1f, item.Time / 0.18f);
                float scale = Tween.Evaluate(Ease.OutBack, pop) * (item.Big ? 1f + 0.03f * Mathf.Sin(item.Time * 20f) : 1f);
                item.Text.transform.localScale = new Vector3(scale, scale, 1f);
                Color tint = item.Text.color;
                tint.a = k > 0.7f ? (1f - k) / 0.3f : 1f;
                item.Text.color = tint;
            }
        }
    }

    /// <summary>Облачко с репликой Байта: держится рядом с ним и не выходит за экран.</summary>
    public sealed class SpeechBubble
    {
        private const float MaxWidth = 560f;
        private readonly GameManager _game;
        private readonly UiLayer _layer;
        private readonly RectTransform _root;
        private readonly UiShape _plate, _tail;
        private readonly GameText _text;
        private readonly CanvasGroup _group;
        private float _show;
        private bool _visible;
        private Vector2 _size;

        public SpeechBubble(GameManager game, UiLayer layer)
        {
            _game = game;
            _layer = layer;
            _root = Ui.Node("Speech", layer.Full).Place(Ui.BottomLeft, Ui.Bottom, 0f, 0f, 100f, 100f);
            _group = Ui.Group(_root);
            _group.blocksRaycasts = false;
            _group.alpha = 0f;
            var style = new ShapeStyle { top = UiTheme.Hex(0xFFFFFF), bottom = UiTheme.Hex(0xE9DFFF), line = UiTheme.Hex(0x6BE04E), radius = 34f, border = 5f, shadow = new Color32(8, 3, 22, 140), shadowBlur = 18f, shadowDrop = 6f };
            _tail = Ui.Panel("Tail", _root, new ShapeStyle { top = UiTheme.Hex(0xE9DFFF), bottom = UiTheme.Hex(0xE9DFFF), line = UiTheme.Hex(0x6BE04E), radius = 6f, border = 5f });
            _tail.Place(Ui.Bottom, Ui.Centre, 0f, 14f, 34f, 34f);
            _tail.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            _plate = Ui.Panel("Plate", _root, style).Stretch(0f, 0f, 0f, 14f);
            _text = Ui.Label("Text", _plate.transform, "", 35f, UiTheme.Hex(0x2B1660), TextAnchor.MiddleCenter).Stretch(26f, 14f, 26f, 16f);
            _text.Wrap = true;
            game.World.Byte.Spoke += Say;
            game.World.Byte.Hushed += () => _visible = false;
        }

        private void Say(string text, float seconds)
        {
            _text.Wrap = false;
            _text.Text = text;
            float w = _text.MeasureWidth();
            _text.Wrap = true;
            float inner = Mathf.Min(MaxWidth, w + 4f);
            // Длинная фраза переносится на строки примерно равной длины.
            if (w > MaxWidth) inner = Mathf.Clamp(w / Mathf.Ceil(w / MaxWidth) * 1.18f, 320f, MaxWidth);
            float h = _text.MeasureHeight(inner);
            _size = new Vector2(inner + 52f, h + 46f);
            _root.sizeDelta = _size;
            _visible = true;
            _show = Mathf.Min(_show, 0.2f);
        }

        public void Tick(float dt)
        {
            _show = Mathf.MoveTowards(_show, _visible ? 1f : 0f, dt * (_visible ? 5f : 7f));
            _group.alpha = Mathf.Clamp01(_show * 2f);
            if (_show <= 0f) return;
            Vector2 screen = _layer.Size, head = _layer.FromScreen(_game.Camera.ToScreen(_game.World.Byte.Head));
            float half = _size.x * 0.5f, x = Mathf.Clamp(head.x, half + 20f, screen.x - half - 20f);
            float top = screen.y - 300f - (screen.y - _layer.Safe.rect.height) * 0.5f;
            float y = Mathf.Min(head.y + 12f, top - _size.y);
            _root.anchoredPosition = new Vector2(x, y);
            ((RectTransform)_tail.transform).anchoredPosition = new Vector2(Mathf.Clamp(head.x - x, -half + 46f, half - 46f), 16f);
            float k = Tween.Evaluate(Ease.OutBack, _show);
            _root.localScale = new Vector3(k, k, 1f);
        }
    }

    /// <summary>Короткие сообщения сверху: новый покупатель, доставка, нехватка монет.</summary>
    public sealed class Toasts
    {
        private struct Message { public string Icon, Title, Text; public Color32 Color; public float Seconds; }

        private readonly RectTransform _root;
        private readonly UiShape _plate;
        private readonly UiIcon _icon;
        private readonly GameText _title, _text;
        private readonly CanvasGroup _group;
        private readonly Queue<Message> _queue = new Queue<Message>();
        private float _left, _show;
        private string _current = "";

        /// <summary>Отступ сверху: над открытой панелью сообщение поднимается, чтобы не закрыть её заголовок.</summary>
        public float Top = Normal;
        public const float Normal = 290f;

        public Toasts(UiLayer layer)
        {
            _root = Ui.Node("Toast", layer.Safe).Place(Ui.Top, 0f, -Normal, 700f, 132f);
            _group = Ui.Group(_root);
            _group.blocksRaycasts = false;
            _group.alpha = 0f;
            _plate = Ui.Panel("Plate", _root, Style(UiTheme.Violet)).Stretch();
            _icon = Ui.Icon("Icon", _plate.transform, "").Place(Ui.Left, 14f, 0f, 108f, 108f);
            _title = Ui.Title("Title", _plate.transform, "", 34f, UiTheme.White, TextAnchor.MiddleLeft);
            _title.Shrink = true;
            _text = Ui.Label("Text", _plate.transform, "", 28f, UiTheme.Hex(0xE3D7FF), TextAnchor.UpperLeft);
            _text.Wrap = true;
            _text.Shrink = true;
        }

        private static ShapeStyle Style(Color32 line)
        {
            ShapeStyle s = UiTheme.Panel(36f);
            s.line = line;
            s.border = 5f;
            s.dots = 0f;
            s.shadowBlur = 24f;
            return s;
        }

        public void Show(string icon, string title, string text, Color32 color, float seconds)
        {
            if (_left > 0f && _current == title + text) { _left = Mathf.Max(_left, 1.2f); return; }
            foreach (Message m in _queue) if (m.Title == title && m.Text == text) return;
            if (_queue.Count >= 4) return;
            _queue.Enqueue(new Message { Icon = icon, Title = title, Text = text, Color = color, Seconds = seconds });
        }

        /// <summary>Короткое пояснение отказа: заменяет текущее сообщение сразу.</summary>
        public void Hint(string icon, string title)
        {
            _queue.Clear();
            if (_current == title && _left > 0f) { _left = 1.4f; return; }
            Apply(new Message { Icon = icon, Title = title, Text = "", Color = UiTheme.Red, Seconds = 1.6f });
        }

        public void Clear() { _queue.Clear(); _left = 0f; }

        private void Apply(Message m)
        {
            _current = m.Title + m.Text;
            _icon.Icon = m.Icon;
            _title.Text = m.Title;
            _text.Text = m.Text;
            _plate.Style = Style(m.Color);
            bool single = m.Text.Length == 0;
            float w = Mathf.Clamp(Mathf.Max(_title.MeasureWidth(), Mathf.Min(560f, _text.MeasureWidth())) + 170f, 380f, 860f);
            _root.sizeDelta = new Vector2(w, single ? 104f : 136f);
            _icon.Place(Ui.Left, 14f, 0f, single ? 80f : 108f, single ? 80f : 108f);
            if (single) _title.Stretch(108f, 0f, 24f, 0f);
            else
            {
                _title.Row(136f, 14f, 24f, 46f);
                _text.Stretch(136f, 62f, 24f, 8f);
            }
            _left = m.Seconds;
            _show = 0f;
        }

        public void Tick(float dt)
        {
            if (_left > 0f) _left -= dt;
            else if (_show <= 0f && _queue.Count > 0) Apply(_queue.Dequeue());
            _show = Mathf.MoveTowards(_show, _left > 0f ? 1f : 0f, dt * 5f);
            _group.alpha = _show;
            if (_show <= 0f) return;
            float k = _left > 0f ? Tween.Evaluate(Ease.OutBack, _show) : _show;
            _root.anchoredPosition = new Vector2(0f, -Top + (1f - k) * 90f);
            _root.localScale = Vector3.one * (0.85f + 0.15f * k);
        }
    }

    /// <summary>Монеты и кристаллы летят к счётчику.</summary>
    public sealed class CoinFlight
    {
        private sealed class Coin { public UiIcon Icon; public Vector2 From, Bend, To; public float Time, Length, Size; public Action Done; }

        private const int Capacity = 26;
        private readonly UiLayer _layer;
        private readonly RectTransform _root;
        private readonly List<Coin> _active = new List<Coin>();
        private readonly Stack<Coin> _free = new Stack<Coin>();

        public CoinFlight(UiLayer layer)
        {
            _layer = layer;
            _root = Ui.Node("Flight", layer.Full).Stretch();
        }

        /// <summary>Координаты — в точках экрана.</summary>
        public void Launch(string icon, Vector2 from, Vector2 to, int count, float size, Action arrived)
        {
            from = _layer.FromScreen(from);
            to = _layer.FromScreen(to);
            for (int i = 0; i < count && _active.Count < Capacity; i++)
            {
                Coin c = _free.Count > 0 ? _free.Pop() : new Coin { Icon = Ui.Icon("Coin", _root, icon).Place(Ui.BottomLeft, Ui.Centre, 0f, 0f, size, size) };
                c.Icon.Icon = icon;
                c.From = from;
                c.To = to;
                float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                c.Bend = from + new Vector2(Mathf.Cos(a) * 150f, Mathf.Sin(a) * 90f + 60f);
                c.Time = -i * 0.045f;
                c.Length = UnityEngine.Random.Range(0.50f, 0.66f);
                c.Size = size;
                c.Done = arrived;
                Ui.Show(c.Icon, false);
                _active.Add(c);
            }
        }

        public void Tick(float dt)
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                Coin c = _active[i];
                c.Time += dt;
                if (c.Time < 0f) continue;
                float k = c.Time / c.Length;
                if (k >= 1f)
                {
                    _active.RemoveAt(i);
                    Ui.Show(c.Icon, false);
                    _free.Push(c);
                    if (c.Done != null) c.Done();
                    continue;
                }
                Ui.Show(c.Icon, true);
                float e = k * k * (3f - 2f * k), u = 1f - e;
                c.Icon.rectTransform.anchoredPosition = c.From * (u * u) + c.Bend * (2f * u * e) + c.To * (e * e);
                float s = c.Size * (k < 0.2f ? 0.5f + k * 2.5f : 1f - (k - 0.2f) * 0.35f);
                c.Icon.rectTransform.sizeDelta = new Vector2(s, s);
            }
        }
    }

    /// <summary>Режим снимка: рамка с логотипом, касание возвращает интерфейс.</summary>
    public sealed class PhotoFrame
    {
        private readonly RectTransform _root;
        private readonly CanvasGroup _hint;
        private readonly GameText _hintText;

        public PhotoFrame(GameManager game, UiLayer layer)
        {
            _root = Ui.Node("Photo", layer.Safe).Stretch();
            UiTouchArea area = Ui.Area("Exit", _root).Stretch();
            area.gameObject.AddComponent<UiClick>().Clicked = () => game.Ui.SetPhotoMode(false);
            RectTransform brand = Ui.Node("Brand", _root).Place(Ui.Bottom, 0f, 40f, 620f, 130f);
            Ui.Icon("Logo", brand, "logo").Place(Ui.Left, 0f, 0f, 124f, 124f);
            Ui.Title("Name", brand, "MONSTER MART", 56f, UiTheme.White, TextAnchor.LowerLeft).Place(Ui.TopLeft, 138f, -8f, 480f, 66f).Gradient(UiTheme.White, UiTheme.Green);
            Ui.Label("Studio", brand, "NOVA Games", 28f, UiTheme.Muted, TextAnchor.UpperLeft).Place(Ui.TopLeft, 140f, -76f, 460f, 40f);
            UiShape plate = Ui.Panel("Hint", _root, UiTheme.Pill()).Place(Ui.Top, 0f, -40f, 640f, 76f);
            _hintText = Ui.Label("Text", plate.transform, "", 30f, UiTheme.White, TextAnchor.MiddleCenter).Stretch(20f, 0f, 20f, 0f);
            _hintText.Shrink = true;
            _hint = Ui.Group(plate);
            Ui.Show(_root, false);
        }

        public void Show(bool on)
        {
            Ui.Show(_root, on);
            if (!on) return;
            _hintText.Text = L.Get("ui.photo_hint");
            _hint.alpha = 1f;
            Tween.After(_hint, 1.6f, () => Tween.Fade(_hint, 0f, 0.5f));
        }
    }
}
