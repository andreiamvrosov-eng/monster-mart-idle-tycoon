using System;
using UnityEngine;

namespace MonsterMart.Game
{
    public enum GraphicsQuality { Low, Medium, High }

    /// <summary>Настройки игрока. Хранятся отдельно от прогресса: сброс игры их не трогает.</summary>
    public sealed class GameSettings
    {
        public float Master = 1f, Sound = 1f, Music = 0.7f;
        public bool Vibration = true;
        public string Language = "";
        public GraphicsQuality Quality = GraphicsQuality.High;
        /// <summary>Предел кадров в секунду: 30 или 60.</summary>
        public int FpsLimit = 60;
        public bool Shadows = true, Particles = true, ReducedEffects, CameraShake = true, ByteHints = true;
        /// <summary>Напоминать о готовом ежедневном подарке. Включает сам игрок.</summary>
        public bool Notifications;
        /// <summary>Размер интерфейса: 0.85, 1 или 1.12.</summary>
        public float UiScale = 1f;

        public event Action Changed;

        /// <summary>Применить изменение без записи на диск: пока игрок ведёт ползунок.</summary>
        public void Preview() { if (Changed != null) Changed(); }

        /// <summary>Применить и запомнить изменения.</summary>
        public void Apply()
        {
            Save();
            if (Changed != null) Changed();
        }

        public static GameSettings Load()
        {
            var s = new GameSettings();
            s.Quality = PerformanceManager.SuggestQuality();
            s.FpsLimit = s.Quality == GraphicsQuality.Low ? 30 : 60;
            if (!PlayerPrefs.HasKey("set.version")) return s;
            s.Master = PlayerPrefs.GetFloat("set.master", s.Master);
            s.Sound = PlayerPrefs.GetFloat("set.sound", s.Sound);
            s.Music = PlayerPrefs.GetFloat("set.music", s.Music);
            s.Vibration = Flag("set.vibration", s.Vibration);
            s.Language = PlayerPrefs.GetString("set.language", "");
            s.Quality = (GraphicsQuality)Mathf.Clamp(PlayerPrefs.GetInt("set.quality", (int)s.Quality), 0, 2);
            s.FpsLimit = PlayerPrefs.GetInt("set.fps", s.FpsLimit) <= 30 ? 30 : 60;
            s.Shadows = Flag("set.shadows", s.Shadows);
            s.Particles = Flag("set.particles", s.Particles);
            s.ReducedEffects = Flag("set.reduced", s.ReducedEffects);
            s.CameraShake = Flag("set.shake", s.CameraShake);
            s.ByteHints = Flag("set.hints", s.ByteHints);
            s.Notifications = Flag("set.notifications", s.Notifications);
            s.UiScale = Mathf.Clamp(PlayerPrefs.GetFloat("set.uiscale", s.UiScale), 0.8f, 1.2f);
            return s;
        }

        private void Save()
        {
            PlayerPrefs.SetInt("set.version", 1);
            PlayerPrefs.SetFloat("set.master", Master);
            PlayerPrefs.SetFloat("set.sound", Sound);
            PlayerPrefs.SetFloat("set.music", Music);
            PlayerPrefs.SetInt("set.vibration", Vibration ? 1 : 0);
            PlayerPrefs.SetString("set.language", Language);
            PlayerPrefs.SetInt("set.quality", (int)Quality);
            PlayerPrefs.SetInt("set.fps", FpsLimit);
            PlayerPrefs.SetInt("set.shadows", Shadows ? 1 : 0);
            PlayerPrefs.SetInt("set.particles", Particles ? 1 : 0);
            PlayerPrefs.SetInt("set.reduced", ReducedEffects ? 1 : 0);
            PlayerPrefs.SetInt("set.shake", CameraShake ? 1 : 0);
            PlayerPrefs.SetInt("set.hints", ByteHints ? 1 : 0);
            PlayerPrefs.SetInt("set.notifications", Notifications ? 1 : 0);
            PlayerPrefs.SetFloat("set.uiscale", UiScale);
            PlayerPrefs.Save();
        }

        private static bool Flag(string key, bool fallback) { return PlayerPrefs.GetInt(key, fallback ? 1 : 0) != 0; }
    }
}
