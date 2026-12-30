using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>
    /// Качество графики и частота кадров. На слабом телефоне сама уменьшает количество
    /// декоративных эффектов, если кадры не успевают; механики игры при этом не меняются.
    /// </summary>
    public sealed class PerformanceManager
    {
        private readonly GameSettings _settings;
        private float _time;
        private int _frames;
        private float _auto = 1f;
        private int _slowWindows, _fastWindows;
        private int _baseWidth, _baseHeight;

        public static PerformanceManager Instance { get; private set; }

        public PerformanceManager(GameSettings settings)
        {
            Instance = this;
            _settings = settings;
            _baseWidth = Screen.width;
            _baseHeight = Screen.height;
            settings.Changed += Apply;
            Apply();
        }

        /// <summary>Доля декоративных частиц: 0..1.</summary>
        public float EffectScale
        {
            get
            {
                if (!_settings.Particles) return 0f;
                float k = _settings.Quality == GraphicsQuality.High ? 1f : _settings.Quality == GraphicsQuality.Medium ? 0.7f : 0.4f;
                return k * _auto * (_settings.ReducedEffects ? 0.35f : 1f);
            }
        }

        /// <summary>Средняя частота кадров за последнее окно измерения.</summary>
        public float MeasuredFps { get; private set; }

        public static GraphicsQuality SuggestQuality()
        {
            int memory = SystemInfo.systemMemorySize, cores = SystemInfo.processorCount;
            if (memory < 3000 || cores < 6) return GraphicsQuality.Low;
            return memory < 5000 ? GraphicsQuality.Medium : GraphicsQuality.High;
        }

        private void Apply()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = _settings.FpsLimit;
            bool low = _settings.Quality == GraphicsQuality.Low;
            if (low) Shader.EnableKeyword("MM_LOW"); else Shader.DisableKeyword("MM_LOW");
            QualitySettings.antiAliasing = _settings.Quality == GraphicsQuality.High ? 4 : _settings.Quality == GraphicsQuality.Medium ? 2 : 0;
#if UNITY_ANDROID && !UNITY_EDITOR
            // На слабых телефонах картинка рисуется в уменьшенном разрешении и растягивается экраном.
            float k = low ? Mathf.Min(1f, 720f / _baseWidth) : 1f;
            int w = Mathf.RoundToInt(_baseWidth * k), h = Mathf.RoundToInt(_baseHeight * k);
            if (Screen.width != w || Screen.height != h) Screen.SetResolution(w, h, true);
#endif
            _auto = 1f;
            _slowWindows = _fastWindows = 0;
        }

        public void Tick(float unscaledDt)
        {
            _time += unscaledDt;
            _frames++;
            if (_time < 4f) return;
            MeasuredFps = _frames / _time;
            _time = 0f;
            _frames = 0;
            float target = _settings.FpsLimit;
            if (MeasuredFps < target * 0.8f) { _slowWindows++; _fastWindows = 0; }
            else if (MeasuredFps > target * 0.94f) { _fastWindows++; _slowWindows = 0; }
            if (_slowWindows >= 2) { _auto = Mathf.Max(0.25f, _auto * 0.6f); _slowWindows = 0; }
            if (_fastWindows >= 8) { _auto = Mathf.Min(1f, _auto * 1.25f); _fastWindows = 0; }
        }
    }
}
