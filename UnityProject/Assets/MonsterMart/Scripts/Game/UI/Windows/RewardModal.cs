using System;
using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>
    /// Окно с наградами: подарок вздрагивает, раскрывается, и вещи выскакивают по одной.
    /// Показывает и состав ещё не полученного подарка. Несколько окон идут по очереди.
    /// </summary>
    public sealed class RewardModal : Modal
    {
        private const int Columns = 4, Rows = 3;
        private const float Top = 470f, Step = 206f, Opening = 1.0f;

        private sealed class Page
        {
            public string Icon, Title, Name, Text;
            public Color32 Color = new Color32(255, 212, 71, 255);
            public bool Gift, Preview;
            public readonly List<string> Icons = new List<string>();
            public readonly List<string> Labels = new List<string>();
            public long Coins, Crystals;
            public Action Done;
        }

        private readonly Queue<Page> _pages = new Queue<Page>();
        private readonly UiRays _rays, _rays2;
        private readonly UiIcon _icon;
        private readonly GameText _name, _text;
        private readonly UiShape[] _slots = new UiShape[Columns * Rows];
        private readonly UiIcon[] _icons = new UiIcon[Columns * Rows];
        private readonly GameText[] _labels = new GameText[Columns * Rows];
        private readonly UiButton _ok;
        private Page _page;
        private float _time, _pause;
        private bool _opened;

        public RewardModal(GameManager game, UiLayer layer) : base(game, layer, "Reward", 880f, 1200f, true)
        {
            _rays = Rays(Behind, 1600f, 12);
            _rays2 = Rays(Behind, 1300f, 9);
            _icon = Ui.Icon("Icon", Window, "").Place(Ui.Top, Ui.Centre, 0f, -186f, 250f, 250f);
            _icon.Shadow = 0.05f;
            _name = Ui.Title("Name", Window, "", 54f, UiTheme.White).Row(40f, 312f, 40f, 70f);
            _name.Shrink = true;
            _text = Ui.Label("Text", Window, "", 31f, UiTheme.Hex(0xE3D7FF), TextAnchor.MiddleCenter).Row(50f, 384f, 50f, 76f);
            _text.Wrap = true;
            _text.Shrink = true;
            for (int i = 0; i < _slots.Length; i++)
            {
                _slots[i] = Ui.Panel("Reward" + i, Window, UiTheme.Slot(34f)).Place(Ui.Top, 0f, -Top, 188f, 194f);
                _icons[i] = Ui.Icon("Icon", _slots[i].transform, "").Place(Ui.Top, 0f, -6f, 116f, 116f);
                _labels[i] = Ui.Title("Text", _slots[i].transform, "", 26f, UiTheme.White).Place(Ui.Bottom, 0f, 6f, 180f, 66f);
                _labels[i].Shrink = true;
                _labels[i].Wrap = true;
                _labels[i].LineSpacing = 1.02f;
            }
            _ok = Ui.TextButton("Ok", Window, UiTheme.ButtonGreen(), "", 44f, Close).Place(Ui.Bottom, 0f, 36f, 460f, 124f);
            _ok.Label.Shrink = true;
        }

        internal static UiRays Rays(Transform parent, float size, int count)
        {
            RectTransform rt = Ui.Node("Rays", parent);
            rt.gameObject.AddComponent<CanvasRenderer>();
            var rays = rt.gameObject.AddComponent<UiRays>();
            rays.raycastTarget = false;
            rays.Count = count;
            return rays.Place(Ui.Centre, 0f, 180f, size, size);
        }

        /// <summary>Показать полученные награды. gift — сначала раскрывается подарок.</summary>
        public void Show(string icon, string title, string name, string text, Color32 color, IList<GrantedReward> rewards, bool gift, Action done = null)
        {
            if (rewards == null || rewards.Count == 0) return;
            var p = new Page { Icon = icon, Title = title, Name = name, Text = text, Color = color, Gift = gift, Done = done };
            bool compensated = false;
            // Одинаковые награды складываются: десять раз по пять кристаллов показываются как пятьдесят.
            var sum = new List<GrantedReward>();
            for (int i = 0; i < rewards.Count; i++)
            {
                GrantedReward r = rewards[i];
                if (r.Duplicate) compensated = true;
                bool thing = r.Kind == RewardKind.Cosmetic || r.Kind == RewardKind.Decor || r.Kind == RewardKind.Guest;
                int at = -1;
                if (!thing) for (int k = 0; k < sum.Count; k++) if (sum[k].Kind == r.Kind) { at = k; break; }
                if (at < 0) { sum.Add(r); continue; }
                GrantedReward s = sum[at];
                s.Amount = s.Amount + r.Amount;
                s.Seconds += r.Seconds;
                sum[at] = s;
            }
            GameSimulation sim = Game.Sim;
            for (int i = 0; i < sum.Count && p.Icons.Count < _slots.Length; i++)
            {
                p.Icons.Add(Art.Reward(sim.Database, sum[i].Kind, sum[i].Id));
                p.Labels.Add(Art.Amount(sim, sum[i]));
                if (sum[i].Kind == RewardKind.Coins) p.Coins = 1;
                if (sum[i].Kind == RewardKind.Crystals) p.Crystals = 1;
            }
            if (compensated) p.Text = text.Length > 0 ? text + "\n" + L.Get("ui.reward.duplicate") : L.Get("ui.reward.duplicate");
            Enqueue(p);
        }

        /// <summary>Показать, что лежит внутри, не выдавая ничего.</summary>
        public void Contents(string icon, string title, string name, string text, Color32 color, IList<RewardItem> rewards)
        {
            var p = new Page { Icon = icon, Title = title, Name = name, Text = text, Color = color, Preview = true };
            GameSimulation sim = Game.Sim;
            for (int i = 0; i < rewards.Count && i < _slots.Length; i++)
            {
                p.Icons.Add(Art.Reward(sim.Database, rewards[i].kind, rewards[i].id));
                p.Labels.Add(Art.Amount(sim, rewards[i]));
            }
            Enqueue(p);
        }

        private void Enqueue(Page p)
        {
            _pages.Enqueue(p);
            if (!Visible) Next();
        }

        private void Next()
        {
            if (_pages.Count == 0) return;
            _page = _pages.Dequeue();
            _time = 0f;
            _pause = _page.Preview ? 0f : _page.Gift ? Opening + 0.3f : 0.35f;
            _opened = !_page.Gift;
            Appear();
            SetHeight(Top + ((_page.Icons.Count + Columns - 1) / Columns) * Step + 178f);
            if (!_opened) return;
            Burst();
        }

        private void Burst()
        {
            _opened = true;
            _icon.Icon = _page.Icon;
            if (_page.Preview) return;
            AudioManager.Play(_page.Gift ? "gift" : "reward");
            Haptics.Heavy();
        }

        public override void Close()
        {
            // Случайное касание в первый миг не должно закрыть награду, которую игрок ещё не увидел.
            if (_pause > 0f) return;
            if (Visible && _page != null && !_page.Preview)
            {
                Vector2 from = Window.TransformPoint(Window.rect.center);
                if (_page.Coins > 0) Game.Ui.Flight.Launch("coin", from, Game.Ui.Hud.CoinTarget, 9, 60f, Game.Ui.Hud.PulseCoins);
                if (_page.Crystals > 0) Game.Ui.Flight.Launch("crystal", from, Game.Ui.Hud.CrystalTarget, 6, 56f, Game.Ui.Hud.PulseCrystals);
            }
            base.Close();
        }

        protected override void OnClosed()
        {
            Action done = _page != null ? _page.Done : null;
            _page = null;
            if (done != null) done();
            if (!Visible) Next();
        }

        public override void Relocalize()
        {
            if (_page == null) return;
            SetTitle(_page.Title);
            _icon.Icon = _opened ? _page.Icon : "gift";
            _name.Text = _page.Name;
            _name.Gradient(UiTheme.White, _page.Color);
            _text.Text = _page.Text;
            _ok.Label.Text = L.Get(_page.Preview ? "ui.close" : "ui.great");
            _ok.Shape.Style = _page.Preview ? UiTheme.ButtonViolet() : UiTheme.ButtonGreen();
            Ui.Show(_rays, !_page.Preview);
            Ui.Show(_rays2, !_page.Preview);
            _rays.color = new Color32(_page.Color.r, _page.Color.g, _page.Color.b, 110);
            _rays2.color = new Color32(255, 255, 255, 60);
            int n = _page.Icons.Count, rows = (n + Columns - 1) / Columns;
            for (int i = 0; i < _slots.Length; i++)
            {
                Ui.Show(_slots[i], i < n);
                if (i >= n) continue;
                _icons[i].Icon = _page.Icons[i];
                _labels[i].Text = _page.Labels[i];
                int row = i / Columns, inRow = row == rows - 1 ? n - row * Columns : Columns;
                _slots[i].rectTransform.anchoredPosition = new Vector2((i % Columns - (inRow - 1) * 0.5f) * 202f, -Top - row * Step);
            }
        }

        public override void Tick(float dt)
        {
            if (_page == null) return;
            _time += dt;
            _pause -= dt;
            _rays.transform.localRotation = Quaternion.Euler(0f, 0f, _time * 14f);
            _rays2.transform.localRotation = Quaternion.Euler(0f, 0f, -_time * 22f);
            float start = _page.Gift ? Opening : 0f;
            if (_page.Gift && _time < Opening)
            {
                float k = _time / Opening;
                _icon.transform.localScale = Vector3.one * (1f + 0.25f * k * k);
                _icon.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_time * 46f) * 11f * k);
            }
            else
            {
                if (!_opened)
                {
                    _icon.transform.localRotation = Quaternion.identity;
                    Burst();
                }
                float k = Mathf.Clamp01((_time - start) * 2.2f);
                _icon.transform.localScale = Vector3.one * Mathf.Max(0.001f, Tween.Evaluate(_page.Preview ? Ease.OutCubic : Ease.OutElastic, k) * (1f + 0.03f * Mathf.Sin(_time * 3f)));
            }
            for (int i = 0; i < _slots.Length; i++)
                _slots[i].transform.localScale = Vector3.one * Mathf.Max(0.001f, Tween.Evaluate(Ease.OutBack, Mathf.Clamp01((_time - start - (_page.Preview ? 0f : 0.22f) - i * 0.06f) * 4.5f)));
        }
    }
}
