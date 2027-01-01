using MonsterMart.Core;
#if MM_LIGHT
using UnityEngine;
#endif

namespace MonsterMart.Game
{
    /// <summary>
    /// Добровольное напоминание о готовом ежедневном подарке. Телефон показывает его сам, сервер не нужен.
    /// Разрешение спрашивается, только когда игрок включает уведомления в настройках.
    /// </summary>
    public static class Reminders
    {
#if MM_LIGHT
        /// <summary>Умеет ли это устройство: в приложении — да, на странице в браузере — нет.</summary>
        public static bool Supported { get { return PreviewDevice.NoticeState() > 0; } }
        /// <summary>Телефон разрешает показывать уведомления игры.</summary>
        public static bool Allowed { get { return PreviewDevice.NoticeState() == 2; } }
        public static void Ask() { PreviewDevice.NoticeAsk(); }
        private static void Set(double seconds, string title, string text) { PreviewDevice.Notice(seconds, title, text); }
#else
        // В сборке через Unity для этого нужен пакет Mobile Notifications; пока его нет, строка в настройках скрыта.
        public static bool Supported { get { return false; } }
        public static bool Allowed { get { return false; } }
        public static void Ask() { }
        private static void Set(double seconds, string title, string text) { }
#endif

        /// <summary>Игру сворачивают: напомнить, когда подарок будет готов.</summary>
        public static void OnLeave(GameSimulation sim, GameSettings settings)
        {
            if (!Supported) return;
            double left = sim.Daily.SecondsToNext;
            if (settings.Notifications && Allowed && !sim.Tutorial.IsActive && left > 60d) Set(left, L.Get("ui.notice.title"), L.Get("ui.notice.text"));
            else Cancel();
        }

        public static void Cancel() { if (Supported) Set(0d, "", ""); }
    }
}
