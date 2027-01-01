using System;
using System.Globalization;
using MonsterMart.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace MonsterMart.Game
{
    /// <summary>
    /// Проверка связи. Раз в несколько минут спрашивает у сервера точное время: оно нужно ежедневному подарку,
    /// чтобы перевод часов телефона его не ускорял. Об игре и игроке ничего не передаётся, без связи всё остальное работает.
    /// </summary>
    public sealed class NetworkLink : IDisposable
    {
        /// <summary>Пустой ответ сервера Google, по которому телефоны проверяют интернет.</summary>
        private const string Clock = "https://www.google.com/generate_204";
        private const float Patience = 10f;

        private readonly GameSimulation _sim;
        private UnityWebRequest _request;
        private float _waited, _look;
        private bool _hasNetwork;

        public NetworkLink(GameSimulation sim)
        {
            _sim = sim;
            sim.Network.CheckRequested += Ask;
        }

        public void Dispose()
        {
            _sim.Network.CheckRequested -= Ask;
            Forget();
        }

        /// <summary>Игру свернули и открыли снова: секундомер мог стоять, время нужно узнать заново.</summary>
        public void OnReturn()
        {
            Forget();
            _sim.Clock.ForgetServerTime();
            _sim.Network.CheckSoon();
        }

        public void Tick(float real)
        {
            _look -= real;
            if (_look <= 0f)
            {
                _look = 1f;
                _hasNetwork = Application.internetReachability != NetworkReachability.NotReachable;
            }
            _sim.Network.Tick(real, _hasNetwork);
            if (_request == null) return;
            _waited += real;
            if (!_request.isDone)
            {
                if (_waited < Patience) return;
                Forget();
                _sim.Network.ReportFailure(true);
                return;
            }
            bool answered = _request.result == UnityWebRequest.Result.Success, silent = _request.result == UnityWebRequest.Result.ConnectionError;
            double time = answered ? Seconds(_request.GetResponseHeader("Date")) : 0d;
            Forget();
            if (time > 0d) _sim.Clock.SetServerTime(time);
            if (answered) _sim.Network.ReportSuccess(_waited); else _sim.Network.ReportFailure(silent);
        }

        private void Ask()
        {
            if (_request != null) return;
            _waited = 0f;
            _request = UnityWebRequest.Head(Clock);
            _request.timeout = (int)Patience;
            _request.SendWebRequest();
        }

        private void Forget()
        {
            if (_request == null) return;
            _request.Dispose();
            _request = null;
        }

        private static double Seconds(string date)
        {
            DateTime at;
            if (string.IsNullOrEmpty(date) || !DateTime.TryParse(date, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out at)) return 0d;
            return (at - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
        }
    }
}
