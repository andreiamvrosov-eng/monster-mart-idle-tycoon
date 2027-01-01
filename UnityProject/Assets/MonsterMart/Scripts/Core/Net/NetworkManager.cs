using System;

namespace MonsterMart.Core
{
    public enum ConnectionState { Offline, Connecting, Limited, ServerUnavailable, Online }

    /// <summary>
    /// Состояние связи. Наличие Wi-Fi ещё не означает интернет, поэтому «есть связь» ставится только после ответа сервера.
    /// Потеря интернета никогда не останавливает игру.
    /// </summary>
    public sealed class NetworkManager
    {
        private float _next;
        private int _failures;

        /// <summary>Пора проверить связь. Слой приложения отправляет короткий запрос и сообщает результат.</summary>
        public event Action CheckRequested;
        public event Action<ConnectionState> Changed;
        /// <summary>Связь восстановилась: можно обновить время сервера, коды и магазин.</summary>
        public event Action Restored;

        public ConnectionState State { get; private set; }
        public bool IsOnline { get { return State == ConnectionState.Online; } }
        /// <summary>Имитация отсутствия сети в проверочной сборке.</summary>
        public bool SimulateOffline;

        public void Tick(float realDelta, bool hasNetworkInterface)
        {
            if (!hasNetworkInterface || SimulateOffline)
            {
                Set(ConnectionState.Offline);
                _next = Math.Min(_next, 2f);
                _failures = 0;
                return;
            }
            _next -= realDelta;
            if (_next > 0f) return;
            _next = 30f;
            // О повторных попытках не сообщаем: значок связи не должен мигать.
            if (State != ConnectionState.Online && _failures == 0) Set(ConnectionState.Connecting);
            if (CheckRequested != null) CheckRequested();
        }

        /// <summary>Сервер ответил: время в секундах и задержка.</summary>
        public void ReportSuccess(float delaySeconds)
        {
            if (SimulateOffline) return;
            _failures = 0;
            // Пока связь хорошая, проверяем редко, чтобы не тратить заряд.
            _next = 300f;
            bool restored = !IsOnline && State != ConnectionState.Limited;
            Set(delaySeconds > 4f ? ConnectionState.Limited : ConnectionState.Online);
            if (restored && Restored != null) Restored();
        }

        /// <summary>Запрос не удался. silent — ответа не было вовсе, то есть интернета нет; иначе сервер ответил ошибкой.</summary>
        public void ReportFailure(bool silent = false)
        {
            _failures++;
            _next = Math.Min(300f, 15f * (1 << Math.Min(4, _failures)));
            Set(_failures == 1 && IsOnline ? ConnectionState.Limited : silent ? ConnectionState.Offline : ConnectionState.ServerUnavailable);
        }
        /// <summary>Проверить прямо сейчас: игрок открыл подарки или вернулся в игру.</summary>
        public void CheckSoon() { _next = 0f; }

        private void Set(ConnectionState state)
        {
            if (State == state) return;
            State = state;
            if (Changed != null) Changed(state);
        }
    }
}
