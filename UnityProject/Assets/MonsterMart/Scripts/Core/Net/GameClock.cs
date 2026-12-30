using System;
using System.Diagnostics;

namespace MonsterMart.Core
{
    /// <summary>
    /// Время игры. Часы телефона годятся для заданий и дохода за отсутствие (назад они игру не вернут),
    /// а ежедневный подарок считается только по времени сервера.
    /// </summary>
    public sealed class GameClock
    {
        public const double SecondsPerDay = 86400d;
        private static readonly DateTime Epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        /// <summary>Часы телефона, секунды с 1970 года (UTC). Тесты подставляют свои.</summary>
        public Func<double> LocalSource = () => (DateTime.UtcNow - Epoch).TotalSeconds;
        /// <summary>Секундомер, на который не влияет перевод часов.</summary>
        public Func<double> SteadySource = () => Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;

        private double _serverAt;
        private double _steadyAt;

        public double Now { get { return LocalSource(); } }
        public long Day { get { return (long)Math.Floor(Now / SecondsPerDay); } }
        /// <summary>Номер недели; неделя начинается в понедельник.</summary>
        public long Week { get { return (Day + 3) / 7; } }

        /// <summary>Известно ли время сервера.</summary>
        public bool HasServerTime { get; private set; }
        public double ServerNow { get { return HasServerTime ? _serverAt + (SteadySource() - _steadyAt) : 0d; } }

        public void SetServerTime(double unixSeconds)
        {
            if (unixSeconds < 1.6e9 || unixSeconds > 1e11) return;
            _serverAt = unixSeconds;
            _steadyAt = SteadySource();
            HasServerTime = true;
        }

        /// <summary>После долгой паузы секундомер мог стоять: время сервера нужно узнать заново.</summary>
        public void ForgetServerTime() { HasServerTime = false; }
    }
}
