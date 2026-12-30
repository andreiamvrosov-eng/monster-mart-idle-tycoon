using System;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>
    /// Заставка студии: тёмный экран, фиолетовая звезда вспыхивает и превращается в логотип NOVA GAMES.
    /// Пока она идёт, загружается магазин. Длится меньше двух секунд.
    /// </summary>
    public sealed class SplashScreen
    {
        public const float Length = 1.55f;
        private const float FadeOut = 0.35f;
        private const string Name = "NOVA GAMES";

        private readonly GameObject _root;
        private readonly UiLayer _layer;
        private readonly CanvasGroup _group;
        private readonly UiShape _glow;
        private readonly UiRays _rays;
        private readonly UiIcon _star, _core;
        private readonly RectTransform _logo;
        private readonly GameText[] _letters = new GameText[Name.Length];
        private readonly GameText _slogan;
        private float _time, _leaving;

        public SplashScreen(Transform parent)
        {
            _layer = new UiLayer("Splash", parent, 100, true);
            _layer.Fit(1f);
            _root = _layer.Canvas.gameObject;
            _group = Ui.Group(_layer.Full);
            Ui.Panel("Back", _layer.Full, new ShapeStyle { top = UiTheme.Hex(0x1B1238), bottom = UiTheme.Hex(0x0B0619) }, true).Stretch(-20f, -20f, -20f, -20f);
            _glow = Ui.Panel("Glow", _layer.Full, new ShapeStyle { top = UiTheme.Clear, bottom = UiTheme.Clear, shadow = UiTheme.Hex(0x8B5CF6, 150), shadowBlur = 260f, radius = 200f }).Place(Ui.Centre, 0f, 90f, 60f, 60f);
            RectTransform rays = Ui.Node("Rays", _layer.Full);
            rays.gameObject.AddComponent<CanvasRenderer>();
            _rays = rays.gameObject.AddComponent<UiRays>().Place(Ui.Centre, 0f, 90f, 1100f, 1100f);
            _rays.raycastTarget = false;
            _rays.Count = 10;
            _star = Ui.Icon("Star", _layer.Full, "spark").Place(Ui.Centre, 0f, 90f, 420f, 420f);
            _star.color = UiTheme.Neon;
            _core = Ui.Icon("Core", _layer.Full, "spark").Place(Ui.Centre, 0f, 90f, 220f, 220f);
            _logo = Ui.Node("Logo", _layer.Full).Place(Ui.Centre, 0f, -190f, 900f, 130f);
            float x = 0f;
            var widths = new float[Name.Length];
            for (int i = 0; i < Name.Length; i++)
            {
                _letters[i] = Ui.Title("L" + i, _logo, Name[i].ToString(), 104f, UiTheme.White).Place(Ui.Centre, 0f, 0f, 160f, 130f);
                _letters[i].Gradient(UiTheme.White, UiTheme.Hex(0xC9A7FF));
                widths[i] = Name[i] == ' ' ? 40f : _letters[i].MeasureWidth() + 8f;
                x += widths[i];
            }
            float at = -x * 0.5f;
            for (int i = 0; i < Name.Length; i++)
            {
                _letters[i].rectTransform.anchoredPosition = new Vector2(at + widths[i] * 0.5f, 0f);
                at += widths[i];
            }
            _slogan = Ui.Label("Slogan", _layer.Full, "Small Studio. Big Worlds.", 40f, UiTheme.Muted, TextAnchor.MiddleCenter).Place(Ui.Centre, 0f, -290f, 900f, 60f);
            Tick(0f, false);
        }

        /// <summary>Возвращает true, когда заставка закончилась. ready — игра загружена.</summary>
        public bool Tick(float dt, bool ready)
        {
            _time += dt;
            float pop = Mathf.Clamp01(_time / 0.42f), rise = Tween.Evaluate(Ease.InOut, Mathf.Clamp01((_time - 0.3f) / 0.4f));
            float star = Tween.Evaluate(Ease.OutBack, pop), flash = Mathf.Clamp01(1f - Mathf.Abs(_time - 0.42f) / 0.25f);
            Vector2 place = new Vector2(0f, Mathf.Lerp(0f, 110f, rise));
            float size = Mathf.Lerp(470f, 330f, rise) * star;
            _star.rectTransform.anchoredPosition = _core.rectTransform.anchoredPosition = _glow.rectTransform.anchoredPosition = _rays.rectTransform.anchoredPosition = place;
            _star.rectTransform.sizeDelta = Vector2.one * size;
            _core.rectTransform.sizeDelta = Vector2.one * (size * (0.42f + 0.25f * flash));
            _star.transform.localRotation = Quaternion.Euler(0f, 0f, 90f * (1f - Tween.Evaluate(Ease.OutCubic, pop)) + Mathf.Sin(_time * 2f) * 3f);
            _core.transform.localRotation = _star.transform.localRotation;
            _glow.color = new Color(1f, 1f, 1f, Mathf.Clamp01(pop * 0.8f + flash * 0.4f));
            _rays.color = new Color32(168, 85, 247, (byte)(70f * pop + 80f * flash));
            _rays.transform.localRotation = Quaternion.Euler(0f, 0f, _time * 16f);
            for (int i = 0; i < _letters.Length; i++)
            {
                float k = Mathf.Clamp01((_time - 0.5f - i * 0.028f) / 0.3f);
                _letters[i].color = new Color(1f, 1f, 1f, k);
                _letters[i].transform.localScale = Vector3.one * Mathf.Max(0.001f, Tween.Evaluate(Ease.OutBack, k));
            }
            _slogan.color = new Color(0.78f, 0.71f, 0.94f, Mathf.Clamp01((_time - 0.95f) / 0.25f));
            if (_time < Length || !ready) return false;
            _leaving += dt;
            _group.alpha = 1f - Mathf.Clamp01(_leaving / FadeOut);
            if (_leaving < FadeOut) return false;
            UnityEngine.Object.Destroy(_root);
            return true;
        }

        /// <summary>Логотип начал растворяться: пора оживлять магазин.</summary>
        public bool Leaving { get { return _leaving > 0f; } }
    }
}
