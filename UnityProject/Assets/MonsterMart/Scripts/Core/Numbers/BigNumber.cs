using System;
using System.Globalization;

namespace MonsterMart.Core
{
    /// <summary>
    /// Большое число вида «мантисса × 10^порядок». Мантисса хранится в диапазоне [1; 10).
    /// Не переполняется, не превращается в NaN/Infinity: любое некорректное значение приводится
    /// к нулю или к максимуму, поэтому баланс игрока нельзя «сломать» арифметикой.
    /// </summary>
    public readonly struct BigNumber : IComparable<BigNumber>, IEquatable<BigNumber>
    {
        public const long MaxExponent = 1000000000000L;
        private const int PrecisionDigits = 17;

        private static readonly double[] Pow10Table = BuildPow10();

        public static readonly BigNumber Zero = default(BigNumber);
        public static readonly BigNumber One = new BigNumber(1d, 0L);

        private readonly double _mantissa;
        private readonly long _exponent;

        public BigNumber(double mantissa, long exponent)
        {
            Normalize(mantissa, exponent, out _mantissa, out _exponent);
        }

        public double Mantissa { get { return _mantissa; } }
        public long Exponent { get { return _exponent; } }
        public bool IsZero { get { return _mantissa == 0d; } }
        public bool IsNegative { get { return _mantissa < 0d; } }
        public bool IsPositive { get { return _mantissa > 0d; } }

        private static double[] BuildPow10()
        {
            var t = new double[309];
            for (int i = 0; i < t.Length; i++)
                t[i] = double.Parse("1e" + i.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
            return t;
        }

        private static void Normalize(double m, long e, out double mantissa, out long exponent)
        {
            if (double.IsNaN(m) || m == 0d)
            {
                mantissa = 0d;
                exponent = 0L;
                return;
            }

            if (double.IsInfinity(m))
            {
                mantissa = m > 0 ? 9.99d : -9.99d;
                exponent = MaxExponent;
                return;
            }

            double abs = Math.Abs(m);
            int shift = (int)Math.Floor(Math.Log10(abs));
            if (shift > 0) m /= Pow10Table[Math.Min(shift, 308)];
            else if (shift < 0) m *= Pow10Table[Math.Min(-shift, 308)];

            abs = Math.Abs(m);
            if (abs >= 10d) { m /= 10d; shift++; }
            else if (abs < 1d && abs > 0d) { m *= 10d; shift--; }

            // Денормализованные числа могут остаться вне диапазона — считаем их нулём.
            if (Math.Abs(m) < 1d || e + shift < -MaxExponent)
            {
                mantissa = 0d;
                exponent = 0L;
                return;
            }

            if (e > MaxExponent - shift)
            {
                mantissa = m > 0 ? 9.99d : -9.99d;
                exponent = MaxExponent;
                return;
            }

            mantissa = m;
            exponent = e + shift;
        }

        public static BigNumber FromDouble(double value)
        {
            return new BigNumber(value, 0L);
        }

        public static implicit operator BigNumber(double value) { return new BigNumber(value, 0L); }
        public static implicit operator BigNumber(int value) { return new BigNumber(value, 0L); }
        public static implicit operator BigNumber(long value) { return new BigNumber(value, 0L); }

        /// <summary>Преобразование в double с насыщением: вместо Infinity вернётся double.MaxValue.</summary>
        public double ToDouble()
        {
            if (_mantissa == 0d) return 0d;
            if (_exponent > 307) return _mantissa > 0 ? double.MaxValue : double.MinValue;
            if (_exponent < -307) return 0d;
            return _exponent >= 0 ? _mantissa * Pow10Table[_exponent] : _mantissa / Pow10Table[-_exponent];
        }

        /// <summary>Десятичный логарифм (для положительных чисел).</summary>
        public double Log10()
        {
            return _mantissa <= 0d ? double.NegativeInfinity : Math.Log10(_mantissa) + _exponent;
        }

        public static BigNumber operator +(BigNumber a, BigNumber b)
        {
            if (a._mantissa == 0d) return b;
            if (b._mantissa == 0d) return a;
            long diff = a._exponent - b._exponent;
            if (diff > PrecisionDigits) return a;
            if (diff < -PrecisionDigits) return b;
            return diff >= 0
                ? new BigNumber(a._mantissa + b._mantissa / Pow10Table[diff], a._exponent)
                : new BigNumber(a._mantissa / Pow10Table[-diff] + b._mantissa, b._exponent);
        }

        public static BigNumber operator -(BigNumber a)
        {
            return new BigNumber(-a._mantissa, a._exponent);
        }

        public static BigNumber operator -(BigNumber a, BigNumber b)
        {
            return a + -b;
        }

        public static BigNumber operator *(BigNumber a, BigNumber b)
        {
            if (a._mantissa == 0d || b._mantissa == 0d) return Zero;
            return new BigNumber(a._mantissa * b._mantissa, a._exponent + b._exponent);
        }

        /// <summary>Деление на ноль возвращает ноль: в экономике это безопаснее исключения.</summary>
        public static BigNumber operator /(BigNumber a, BigNumber b)
        {
            if (a._mantissa == 0d || b._mantissa == 0d) return Zero;
            return new BigNumber(a._mantissa / b._mantissa, a._exponent - b._exponent);
        }

        public static bool operator <(BigNumber a, BigNumber b) { return a.CompareTo(b) < 0; }
        public static bool operator >(BigNumber a, BigNumber b) { return a.CompareTo(b) > 0; }
        public static bool operator <=(BigNumber a, BigNumber b) { return a.CompareTo(b) <= 0; }
        public static bool operator >=(BigNumber a, BigNumber b) { return a.CompareTo(b) >= 0; }
        public static bool operator ==(BigNumber a, BigNumber b) { return a.Equals(b); }
        public static bool operator !=(BigNumber a, BigNumber b) { return !a.Equals(b); }

        public static BigNumber Max(BigNumber a, BigNumber b) { return a >= b ? a : b; }
        public static BigNumber Min(BigNumber a, BigNumber b) { return a <= b ? a : b; }

        /// <summary>Возведение положительного числа в вещественную степень.</summary>
        public static BigNumber Pow(double value, double power)
        {
            if (value <= 0d || double.IsNaN(value) || double.IsNaN(power)) return Zero;
            double log = Math.Log10(value) * power;
            if (double.IsInfinity(log) || log > MaxExponent) return new BigNumber(9.99d, MaxExponent);
            if (log < -MaxExponent) return Zero;
            double whole = Math.Floor(log);
            return new BigNumber(Math.Pow(10d, log - whole), (long)whole);
        }

        /// <summary>Округление до целого для чисел меньше 10^15; бóльшие числа уже целые в пределах точности.</summary>
        public BigNumber Round()
        {
            if (_exponent >= 15) return this;
            return new BigNumber(Math.Round(ToDouble(), MidpointRounding.AwayFromZero), 0L);
        }

        public int CompareTo(BigNumber other)
        {
            int signA = Math.Sign(_mantissa);
            int signB = Math.Sign(other._mantissa);
            if (signA != signB) return signA.CompareTo(signB);
            if (signA == 0) return 0;
            if (_exponent != other._exponent)
                return signA * _exponent.CompareTo(other._exponent);
            return _mantissa.CompareTo(other._mantissa);
        }

        public bool Equals(BigNumber other)
        {
            return _mantissa == other._mantissa && _exponent == other._exponent;
        }

        public override bool Equals(object obj)
        {
            return obj is BigNumber && Equals((BigNumber)obj);
        }

        public override int GetHashCode()
        {
            unchecked { return (_mantissa.GetHashCode() * 397) ^ _exponent.GetHashCode(); }
        }

        /// <summary>Точная запись для сохранений: «2.5e1», «0».</summary>
        public override string ToString()
        {
            if (_mantissa == 0d) return "0";
            return _mantissa.ToString("R", CultureInfo.InvariantCulture) + "e" +
                   _exponent.ToString(CultureInfo.InvariantCulture);
        }

        public static bool TryParse(string text, out BigNumber value)
        {
            value = Zero;
            if (string.IsNullOrEmpty(text)) return false;
            text = text.Trim();
            int split = text.IndexOfAny(new[] { 'e', 'E' });
            double m;
            if (split < 0)
            {
                if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out m)) return false;
                if (double.IsNaN(m) || double.IsInfinity(m)) return false;
                value = new BigNumber(m, 0L);
                return true;
            }

            long e;
            if (!double.TryParse(text.Substring(0, split), NumberStyles.Float, CultureInfo.InvariantCulture, out m)) return false;
            if (!long.TryParse(text.Substring(split + 1), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out e)) return false;
            if (double.IsNaN(m) || double.IsInfinity(m)) return false;
            value = new BigNumber(m, e);
            return true;
        }
    }
}
