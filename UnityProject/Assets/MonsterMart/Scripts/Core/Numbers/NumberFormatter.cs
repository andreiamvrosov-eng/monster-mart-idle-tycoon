using System;
using System.Globalization;

namespace MonsterMart.Core
{
    /// <summary>Сокращённая запись чисел для интерфейса: 1.25K, 3.4M, 1Qa … 1Dc, дальше — 1.5e36.</summary>
    public static class NumberFormatter
    {
        private static readonly string[] Suffixes =
        {
            "", "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc", "UDc", "DDc", "TDc", "QaDc", "QiDc", "SxDc", "SpDc", "OcDc", "NoDc", "Vg"
        };

        /// <summary>Десятичный разделитель текущего языка. Меняет его LocalizationManager.</summary>
        public static char DecimalSeparator = '.';

        public static string Short(BigNumber value)
        {
            if (value.IsZero) return "0";
            if (value.IsNegative) return "-" + Short(-value);
            if (value.Exponent < 3) return Small(value.ToDouble());

            long group = value.Exponent / 3;
            int rest = (int)(value.Exponent % 3);
            double scaled = value.Mantissa * Math.Pow(10d, rest);

            // Защита от показа «1000K»: после округления переходим к следующей группе.
            int decimals = rest == 0 ? 2 : rest == 1 ? 1 : 0;
            double rounded = Floor(scaled, decimals);
            if (rounded >= 1000d) { rounded /= 1000d; group++; decimals = 2; }

            if (group >= Suffixes.Length)
                return Trim(Floor(value.Mantissa, 2), 2) + "e" + value.Exponent.ToString(CultureInfo.InvariantCulture);
            return Trim(rounded, decimals) + Suffixes[group];
        }

        /// <summary>Для маленьких величин вроде «прибыль в секунду»: показывает один знак после запятой.</summary>
        public static string PerSecond(BigNumber value)
        {
            if (value.Exponent >= 2) return Short(value);
            return Trim(Math.Round(value.ToDouble(), 1), 1);
        }

        public static string Multiplier(double value)
        {
            return "x" + Trim(Math.Round(value, 2), 2);
        }

        public static string Percent(double fraction)
        {
            return Trim(Math.Round(fraction * 100d, 1), 1) + "%";
        }

        public static string Decimal(double value, int decimals)
        {
            return Trim(Math.Round(value, decimals), decimals);
        }

        public static string Time(double seconds)
        {
            if (seconds < 0) seconds = 0;
            long total = (long)Math.Ceiling(seconds);
            long h = total / 3600, m = total / 60 % 60, s = total % 60;
            return h > 0
                ? h.ToString("00", CultureInfo.InvariantCulture) + ":" + m.ToString("00", CultureInfo.InvariantCulture) + ":" + s.ToString("00", CultureInfo.InvariantCulture)
                : m.ToString("00", CultureInfo.InvariantCulture) + ":" + s.ToString("00", CultureInfo.InvariantCulture);
        }

        private static string Small(double v)
        {
            // 32.9999999997 из-за двоичной арифметики должно показываться как 33.
            double nearest = Math.Round(v);
            if (Math.Abs(v - nearest) < 1e-6 || v >= 100d) return Math.Floor(v + 1e-6).ToString("0", CultureInfo.InvariantCulture);
            return Trim(Floor(v, 1), 1);
        }

        private static double Floor(double v, int decimals)
        {
            double k = decimals == 0 ? 1d : decimals == 1 ? 10d : 100d;
            return Math.Floor(v * k + 1e-6) / k;
        }

        private static string Trim(double v, int decimals)
        {
            string s = v.ToString(decimals <= 0 ? "0" : decimals == 1 ? "0.#" : "0.##", CultureInfo.InvariantCulture);
            return DecimalSeparator == '.' ? s : s.Replace('.', DecimalSeparator);
        }
    }
}
