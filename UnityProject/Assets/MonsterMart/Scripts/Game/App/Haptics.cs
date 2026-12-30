using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>
    /// Лёгкая вибрация. На Android используется системный отклик на касание —
    /// он не требует разрешений и учитывает настройку телефона.
    /// </summary>
    public static class Haptics
    {
        public static bool Enabled = true;
        private static float _next;

        /// <summary>Короткий щелчок (нажатие на кассу).</summary>
        public static void Light() { Perform(3, 0.05f); }
        /// <summary>Заметный отклик (покупка, новая ступень комбо).</summary>
        public static void Medium() { Perform(1, 0.12f); }
        /// <summary>Сильный отклик (TURBO, новый уровень).</summary>
        public static void Heavy() { Perform(0, 0.2f); }

        private static void Perform(int constant, float pause)
        {
            if (!Enabled || Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + pause;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (_activity == null)
                    using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                        _activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                _activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
                {
                    using (AndroidJavaObject window = _activity.Call<AndroidJavaObject>("getWindow"))
                    using (AndroidJavaObject view = window.Call<AndroidJavaObject>("getDecorView"))
                        view.Call<bool>("performHapticFeedback", constant);
                }));
            }
            catch (System.Exception e)
            {
                Enabled = false;
                Debug.LogWarning("Вибрация недоступна: " + e.Message);
            }
#elif MM_LIGHT
            // Сборка без Unity: отклик выполняет оболочка приложения.
            PreviewDevice.Haptic(constant);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidJavaObject _activity;
#endif
    }
}
