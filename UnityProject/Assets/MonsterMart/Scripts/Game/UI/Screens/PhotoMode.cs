using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>
    /// Фоторежим. Кнопки игры уходят, камеру можно двигать, рамку — менять. От нажатия на затвор все монстры поворачиваются
    /// к камере и позируют, а кадр замирает: его можно рассмотреть, снять заново или отдать в системное окно «Поделиться».
    /// В снимок попадает всё, что выше нижней полосы с кнопками.
    /// </summary>
    public sealed class PhotoMode
    {
        private enum Step { Off, Aim, Pose, Shot }

        private const float BarHeight = 236f, PoseTime = 0.9f;
        private static readonly Color32 Paper = new Color32(253, 251, 255, 255), Newsprint = new Color32(244, 234, 211, 255), Clear = new Color32(253, 251, 255, 0);

        private readonly GameManager _game;
        private readonly UiLayer _layer;
        private readonly RectTransform _root, _picture, _bar, _aim, _shot;
        private readonly RectTransform[] _frames = new RectTransform[4];
        private readonly CanvasGroup _flash, _hint;
        private readonly GameText _hintText, _cleanPlace, _cardName, _cardPlace, _neonPlace, _newsName, _newsHead, _newsLine;
        private readonly UiButton _share;
        private Step _step;
        private int _frame;
        private float _time, _sway;
        private bool _party;

        public PhotoMode(GameManager game, UiLayer layer)
        {
            _game = game;
            _layer = layer;
            _root = Ui.Node("PhotoMode", layer.Full).Stretch();
            _picture = Ui.Node("Picture", _root).Stretch();

            // Простая подпись внизу.
            RectTransform f = _frames[0] = Ui.Node("Clean", _picture).Stretch();
            Shade(f, 330f, 225);
            Ui.Icon("Logo", f, "logo").Place(Ui.BottomLeft, 34f, 30f, 150f, 150f);
            Ui.Title("Name", f, "MONSTER MART", 66f, UiTheme.White, TextAnchor.MiddleLeft).Place(Ui.BottomLeft, 204f, 94f, 820f, 80f);
            _cleanPlace = Line(Ui.Label("Place", f, "", 36f, UiTheme.Hex(0xD9CCFF))).Place(Ui.BottomLeft, 206f, 42f, 820f, 50f);

            // Открытка: белые поля и подпись от руки магазина.
            f = _frames[1] = Ui.Node("Card", _picture).Stretch();
            Border(f, Paper, 34f, 268f, 40f);
            Ui.Icon("Logo", f, "logo").Place(Ui.BottomRight, -44f, 44f, 176f, 176f);
            _cardName = Line(Ui.Title("Name", f, "", 70f, UiTheme.Hex(0x2B1B52), TextAnchor.MiddleLeft)).Place(Ui.BottomLeft, 56f, 118f, 760f, 92f);
            _cardName.Outline(Clear, 0f).Shadow(Clear, 0f, 0f);
            _cardPlace = Line(Ui.Label("Place", f, "", 38f, UiTheme.Hex(0x7A5FC4))).Place(Ui.BottomLeft, 58f, 62f, 760f, 54f);

            // Неоновая вывеска.
            f = _frames[2] = Ui.Node("Neon", _picture).Stretch();
            Shade(f, 420f, 235);
            Ring(f, UiTheme.Hex(0x8B5CF6, 70), 12f, 40f, 78f);
            Ring(f, UiTheme.Hex(0xA855F7, 150), 22f, 22f, 68f);
            Ring(f, UiTheme.Hex(0xF3E8FF, 255), 30f, 7f, 60f);
            Ui.Title("Name", f, "MONSTER MART", 92f, UiTheme.White).Place(Ui.Bottom, 0f, 128f, 940f, 112f).Gradient(UiTheme.Hex(0xB7FF9E), UiTheme.Hex(0x38E1FF)).Outline(UiTheme.Hex(0x5B21B6), 9f);
            _neonPlace = Line(Ui.Title("Place", f, "", 42f, UiTheme.White)).Place(Ui.Bottom, 0f, 70f, 900f, 56f);
            Ui.Icon("Star1", f, "star").Place(Ui.TopLeft, Ui.Centre, 62f, -62f, 120f, 120f).transform.localRotation = Quaternion.Euler(0f, 0f, 16f);
            Ui.Icon("Star2", f, "star").Place(Ui.TopRight, Ui.Centre, -62f, -62f, 120f, 120f).transform.localRotation = Quaternion.Euler(0f, 0f, -16f);

            // Первая полоса газеты.
            f = _frames[3] = Ui.Node("News", _picture).Stretch();
            Border(f, Newsprint, 34f, 282f, 6f);
            UiShape head = Band(Ui.Panel("Head", f, UiTheme.Flat(Newsprint, 0f)), true, 196f);
            _newsName = Line(Ui.Title("Name", head.transform, "", 104f, UiTheme.Hex(0x1E1338))).Row(40f, 40f, 40f, 124f);
            _newsName.Outline(Clear, 0f).Shadow(Clear, 0f, 0f);
            Ui.Panel("Rule1", head.transform, UiTheme.Flat(UiTheme.Hex(0x1E1338), 0f)).Row(44f, 168f, 44f, 6f);
            Ui.Panel("Rule2", head.transform, UiTheme.Flat(UiTheme.Hex(0x1E1338), 0f)).Row(44f, 178f, 44f, 2f);
            _newsHead = Line(Ui.Title("Headline", f, "", 62f, UiTheme.Hex(0x1E1338))).Place(Ui.Bottom, 0f, 128f, 990f, 120f);
            _newsHead.Outline(Clear, 0f).Shadow(Clear, 0f, 0f);
            _newsLine = Line(Ui.Label("Line", f, "", 36f, UiTheme.Hex(0x5A4A3A), TextAnchor.MiddleCenter)).Place(Ui.Bottom, 0f, 54f, 990f, 60f);

            UiShape flash = Ui.Panel("Flash", _picture, UiTheme.Flat(UiTheme.White, 0f)).Stretch();
            _flash = Ui.Group(flash);
            UiShape plate = Ui.Panel("Hint", layer.Safe, UiTheme.Pill()).Place(Ui.Top, 0f, -40f, 760f, 84f);
            plate.transform.SetParent(_root, true);
            _hintText = Ui.Label("Text", plate.transform, "", 34f, UiTheme.White, TextAnchor.MiddleCenter).Stretch(24f, 0f, 24f, 0f);
            _hintText.Shrink = true;
            _hint = Ui.Group(plate);

            UiShape bar = Band(Ui.Panel("Bar", _root, new ShapeStyle { top = UiTheme.Hex(0x33206B), bottom = UiTheme.Hex(0x171027) }, true), false, BarHeight);
            _bar = (RectTransform)bar.transform;
            Ui.Panel("Line", _bar, UiTheme.Flat(UiTheme.Hex(0x8B5CF6), 0f)).Row(0f, 0f, 0f, 5f);
            _aim = Ui.Node("Aim", _bar).Place(Ui.Top, 0f, -20f, 1000f, 200f);
            UiButton frame = Ui.IconButton("Frame", _aim, UiTheme.Round(UiTheme.ButtonViolet(), 132f), "palette", 82f, NextFrame);
            frame.Place(Ui.Left, 40f, 0f, 132f, 132f);
            ShapeStyle round = UiTheme.Round(UiTheme.ButtonGreen(), 184f);
            round.line = UiTheme.White;
            round.border = 9f;
            UiButton shutter = Ui.IconButton("Shutter", _aim, round, "camera", 104f, Shoot);
            shutter.Place(Ui.Centre, 0f, 0f, 184f, 184f);
            shutter.Sound = "";
            _shot = Ui.Node("Shot", _bar).Place(Ui.Top, 0f, -20f, 1000f, 200f);
            Ui.IconButton("Again", _shot, UiTheme.Round(UiTheme.ButtonViolet(), 132f), "camera", 78f, Again).Place(Ui.Left, 40f, 0f, 132f, 132f);
            _share = Ui.TextButton("Share", _shot, UiTheme.ButtonGreen(), "", 54f, Share).Place(Ui.Centre, 0f, 0f, 560f, 150f);
            _share.Label.Shrink = true;
            Ui.IconButton("Exit", _bar, UiTheme.Round(UiTheme.ButtonRed(), 132f), "close", 62f, () => _game.Ui.SetPhotoMode(false)).Place(Ui.TopRight, -80f, -54f, 132f, 132f);
            Ui.Show(_root, false);
            CharacterRig.Posing = false;
        }

        public bool Active { get { return _step != Step.Off; } }
        /// <summary>Гости замерли и позируют: игра не идёт дальше.</summary>
        public bool Still { get { return _step == Step.Pose || _step == Step.Shot; } }
        /// <summary>Снимок сделан: в кадре не движется ничего.</summary>
        public bool Frozen { get { return _step == Step.Shot; } }

        private static GameText Line(GameText t)
        {
            t.Shrink = true;
            return t;
        }

        /// <summary>Полоса во всю ширину у верхнего или нижнего края.</summary>
        private static T Band<T>(T c, bool top, float height) where T : Component
        {
            var r = (RectTransform)c.transform;
            float y = top ? 1f : 0f;
            r.anchorMin = new Vector2(0f, y);
            r.anchorMax = new Vector2(1f, y);
            r.pivot = new Vector2(0.5f, y);
            r.offsetMin = new Vector2(0f, top ? -height : 0f);
            r.offsetMax = new Vector2(0f, top ? 0f : height);
            return c;
        }

        /// <summary>Затемнение у нижнего края: подпись читается поверх любой картинки.</summary>
        private static void Shade(RectTransform parent, float height, byte alpha)
        {
            Band(Ui.Panel("Shade", parent, new ShapeStyle { top = new Color32(23, 16, 39, 0), bottom = new Color32(23, 16, 39, alpha) }), false, height);
        }

        /// <summary>Поля вокруг снимка: одинаковые с трёх сторон и широкое снизу. Края рамки уходят за экран.</summary>
        private static void Border(RectTransform parent, Color32 paper, float side, float bottom, float radius)
        {
            const float Thick = 96f;
            var hole = paper;
            hole.a = 0;
            Ui.Panel("Border", parent, new ShapeStyle { top = hole, bottom = hole, line = paper, border = Thick, radius = Thick + radius }).Stretch(side - Thick, side - Thick, side - Thick, bottom - Thick);
            Band(Ui.Panel("Field", parent, UiTheme.Flat(paper, 0f)), false, bottom - Thick + 60f);
        }

        private static void Ring(RectTransform parent, Color32 c, float inset, float thick, float radius)
        {
            var hole = c;
            hole.a = 0;
            Ui.Panel("Ring", parent, new ShapeStyle { top = hole, bottom = hole, line = c, border = thick, radius = radius }).Stretch(inset, inset, inset, inset);
        }

        // Ход съёмки -----------------------------------------------------------------------

        public void Begin()
        {
            float full = Mathf.Max(1f, _layer.Size.y), height = BarHeight + _layer.Safe.anchorMin.y * full;
            Band(_bar, false, height);
            _picture.Stretch(0f, 0f, 0f, height);
            _game.Camera.SetCover(height / full);
            Write();
            Ui.Show(_root, true);
            _flash.alpha = 0f;
            Pick(_frame);
            Aim();
            Hint(L.Get("ui.photo.aim"), 3f);
            Tween.Run(_bar, 2, 0.3f, Ease.OutCubic, k => _bar.anchoredPosition = new Vector2(0f, (k - 1f) * height));
        }

        public void End()
        {
            _step = Step.Off;
            CharacterRig.Posing = false;
            Ui.Show(_root, false);
            _game.Camera.SetCover(0f);
            _game.Lens.Return();
        }

        /// <summary>Назад: от готового снимка — к съёмке, от съёмки — в игру.</summary>
        public bool Back()
        {
            if (_step != Step.Shot) return false;
            Again();
            return true;
        }

        private void Aim()
        {
            _step = Step.Aim;
            CharacterRig.Posing = false;
            Ui.Show(_aim, true);
            Ui.Show(_shot, false);
        }

        private void Again()
        {
            AudioManager.Play("button", 0.6f);
            Aim();
            Hint(L.Get("ui.photo.aim"), 2f);
        }

        private void NextFrame()
        {
            Pick((_frame + 1) % _frames.Length);
            RectTransform f = _frames[_frame];
            Tween.Run(f, 1, 0.22f, Ease.OutBack, k => f.localScale = Vector3.one * (1.05f - 0.05f * k));
        }

        private void Pick(int index)
        {
            _frame = index;
            for (int i = 0; i < _frames.Length; i++) Ui.Show(_frames[i], i == index);
        }

        private void Shoot()
        {
            if (_step != Step.Aim) return;
            _step = Step.Pose;
            _time = 0f;
            _party = false;
            CharacterRig.Posing = true;
            _game.World.Byte.Feel(ByteMood.Laugh, 6f);
            AudioManager.Play("byte_happy", 0.7f);
            Haptics.Medium();
            Hint(L.Get("ui.photo.pose"), PoseTime);
        }

        private void Snap()
        {
            _step = Step.Shot;
            _hint.alpha = 0f;
            AudioManager.Play("shutter");
            Haptics.Heavy();
            _flash.alpha = 1f;
            Tween.Fade(_flash, 0f, 0.45f);
            Write();
            Ui.Show(_aim, false);
            Ui.Show(_shot, true);
            Ui.Show(_share, PhotoShare.Available);
            _share.Label.Text = "<share> " + L.Get("ui.photo.share");
            _game.Sim.Stats.Count(Metric.Photos, 1d);
            if (!PhotoShare.Available) Hint(L.Get("ui.photo.screenshot"), 4f);
        }

        private void Share()
        {
            // В снимок попадёт кадр, который рисуется прямо сейчас: вспышка и подсказка в нём не нужны.
            Tween.Kill(_flash, 3);
            Tween.Kill(_hint, 3);
            _flash.alpha = _hint.alpha = 0f;
            int bar = Mathf.RoundToInt(_bar.rect.height * _layer.Canvas.scaleFactor);
            PhotoShare.Share(_game, bar, L.Get("ui.photo.words", _game.Sim.Building.ShopLevel), result =>
            {
                if (_step != Step.Shot) return;
                if (result == ShareResult.Saved) Hint(L.Get("ui.photo.saved"), 3f);
                else if (result == ShareResult.Failed) Hint(L.Get("ui.photo.screenshot"), 4f);
            });
        }

        /// <summary>Касание в фоторежиме: монстр под пальцем отзывается, но магазин не работает.</summary>
        public void Tap(Vector2 screen)
        {
            if (_step != Step.Aim) return;
            object found;
            WorldTarget target = _game.World.Pick(_game.Camera.Camera.ScreenPointToRay(screen), false, out found);
            if (target == WorldTarget.Byte) _game.World.Byte.Feel(ByteMood.Joy, 1.6f);
            else if (target == WorldTarget.Customer) ((CustomerView)found).Poke();
            else if (target == WorldTarget.Employee) ((EmployeeView)found).Poke();
        }

        private void Hint(string text, float seconds)
        {
            _hintText.Text = text;
            _hint.alpha = 1f;
            Tween.Fade(_hint, 0f, 0.3f).Delay(seconds);
        }

        private void Write()
        {
            GameSimulation sim = _game.Sim;
            int level = sim.Building.ShopLevel;
            string world = L.Get(sim.Worlds.Definition.NameKey), shop = L.Get(sim.Database.ShopTitleKey(level));
            _cleanPlace.Text = _neonPlace.Text = L.Get("ui.photo.place", shop, level);
            _cardName.Text = shop;
            _cardPlace.Text = shop == world ? L.Get("ui.goal", level) : L.Get("ui.photo.place", world, level);
            _newsName.Text = L.Get("ui.photo.paper");
            long served = sim.Stats.CustomersServed;
            _newsHead.Text = _game.World.Events.Giant.Active ? L.Get("ui.photo.news_giant") : served < 20 ? L.Get("ui.photo.news_first") : L.Get("ui.photo.news", L.Num(served));
            _newsLine.Text = L.Get("ui.photo.quote");
        }

        public void Tick(float dt)
        {
            if (_step != Step.Pose) return;
            _time += dt;
            if (!_party && _time > 0.22f)
            {
                // Конфетти застывает в воздухе вместе со всеми.
                _party = true;
                ShopPlan plan = _game.World.Plan;
                FxSystem.Confetti(new Vector3(plan.Width * 0.3f, 1.7f, plan.Depth * 0.62f), 34);
                FxSystem.Confetti(new Vector3(plan.Width * 0.7f, 1.7f, plan.Depth * 0.3f), 34);
            }
            if (_time >= PoseTime) Snap();
        }
    }
}
