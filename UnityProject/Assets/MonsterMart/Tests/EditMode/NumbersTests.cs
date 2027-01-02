using System;
using MonsterMart.Core;
using NUnit.Framework;

namespace MonsterMart.Tests
{
    public class NumbersTests
    {
        [SetUp]
        public void SetUp() { NumberFormatter.DecimalSeparator = '.'; }

        [Test]
        public void Arithmetic_MatchesDouble_ForOrdinaryNumbers()
        {
            var rng = new Rng(7);
            for (int i = 0; i < 2000; i++)
            {
                double a = Math.Round(rng.Range(-1e6f, 1e6f)), b = Math.Round(rng.Range(1f, 1e5f));
                Assert.AreEqual(a + b, (BigNumber.FromDouble(a) + b).ToDouble(), 1e-6 * Math.Max(1, Math.Abs(a + b)));
                Assert.AreEqual(a - b, (BigNumber.FromDouble(a) - b).ToDouble(), 1e-6 * Math.Max(1, Math.Abs(a - b)));
                Assert.AreEqual(a * b, (BigNumber.FromDouble(a) * b).ToDouble(), 1e-9 * Math.Max(1, Math.Abs(a * b)));
                Assert.AreEqual(a / b, (BigNumber.FromDouble(a) / b).ToDouble(), 1e-9 * Math.Max(1, Math.Abs(a / b)));
                Assert.AreEqual(a.CompareTo(b), BigNumber.FromDouble(a).CompareTo(b));
            }
        }

        [Test]
        public void HugeNumbers_DoNotOverflow()
        {
            BigNumber v = 9.5;
            for (int i = 0; i < 5000; i++) v *= 1e30;
            Assert.IsTrue(v.IsPositive);
            Assert.AreEqual(150000, v.Exponent);
            BigNumber max = new BigNumber(9.9, BigNumber.MaxExponent);
            Assert.AreEqual(BigNumber.MaxExponent, (max * max).Exponent);
            Assert.IsFalse(double.IsInfinity(max.ToDouble()));
        }

        [Test]
        public void InvalidValues_BecomeSafe()
        {
            Assert.IsTrue(BigNumber.FromDouble(double.NaN).IsZero);
            Assert.IsTrue((BigNumber.One / BigNumber.Zero).IsZero);
            Assert.AreEqual(BigNumber.MaxExponent, BigNumber.FromDouble(double.PositiveInfinity).Exponent);
        }

        [Test]
        public void SaveText_RoundTripsExactly()
        {
            var rng = new Rng(3);
            for (int i = 0; i < 1000; i++)
            {
                var v = new BigNumber(rng.Range(-9.99f, 9.99f), rng.Range(-20, 4000));
                BigNumber back;
                Assert.IsTrue(BigNumber.TryParse(v.ToString(), out back));
                Assert.AreEqual(v, back);
            }
            BigNumber bad;
            Assert.IsFalse(BigNumber.TryParse("abc", out bad));
            Assert.IsFalse(BigNumber.TryParse("1e", out bad));
        }

        [TestCase(0, "0")]
        [TestCase(25, "25")]
        [TestCase(999, "999")]
        [TestCase(1000, "1K")]
        [TestCase(1250, "1.25K")]
        [TestCase(12500, "12.5K")]
        [TestCase(999999, "999K")]
        [TestCase(1e6, "1M")]
        [TestCase(1e9, "1B")]
        [TestCase(1e12, "1T")]
        [TestCase(1e15, "1Qa")]
        [TestCase(1e18, "1Qi")]
        [TestCase(1e21, "1Sx")]
        [TestCase(1e24, "1Sp")]
        [TestCase(1e27, "1Oc")]
        [TestCase(1e30, "1No")]
        [TestCase(1e33, "1Dc")]
        [TestCase(1.5e36, "1.5UDc")]
        [TestCase(4e39, "4DDc")]
        [TestCase(1e63, "1Vg")]
        [TestCase(1.5e66, "1.5e66")]
        [TestCase(-1500, "-1.5K")]
        public void ShortFormat(double value, string expected)
        {
            Assert.AreEqual(expected, NumberFormatter.Short(value));
        }

        [Test]
        public void IntegerSums_AreShownExactly()
        {
            BigNumber sum = 0;
            for (int i = 1; i <= 999; i++)
            {
                sum += 1;
                Assert.AreEqual(i.ToString(), NumberFormatter.Short(sum));
            }
        }

        [Test]
        public void TimeFormat()
        {
            Assert.AreEqual("23:59:59", NumberFormatter.Time(86399));
            Assert.AreEqual("01:05", NumberFormatter.Time(65));
            Assert.AreEqual("00:00", NumberFormatter.Time(-5));
        }
    }

    public class JsonTests
    {
        [Test]
        public void RoundTrip_PreservesValuesAndOrder()
        {
            JsonNode n = JsonNode.Object().Set("z", 1).Set("a", "Привет \"босс\"\n").Set("f", 0.1)
                .Set("list", JsonNode.Array().Add(JsonNode.Of(true)).Add(JsonNode.Of((string)null)));
            JsonNode back;
            Assert.IsTrue(JsonNode.TryParse(n.ToString(), out back));
            Assert.AreEqual(n.ToString(), back.ToString());
            Assert.AreEqual("Привет \"босс\"\n", back["a"].AsString());
            Assert.AreEqual(0.1, back["f"].AsDouble());
        }

        [TestCase("")]
        [TestCase("{")]
        [TestCase("{\"a\":}")]
        [TestCase("[1,2")]
        [TestCase("{\"a\":1} хвост")]
        [TestCase("\"не закрыта")]
        [TestCase("{\"a\":1e}")]
        public void BrokenText_IsRejected(string text)
        {
            JsonNode n;
            Assert.IsFalse(JsonNode.TryParse(text, out n));
        }

        [Test]
        public void DeepNesting_DoesNotCrash()
        {
            JsonNode n;
            Assert.IsFalse(JsonNode.TryParse(new string('[', 100000), out n));
        }

        [Test]
        public void MissingFields_ReturnDefaults()
        {
            JsonNode n = JsonNode.Object();
            Assert.AreEqual(5, n["нет"]["вообще"].AsInt(5));
            Assert.AreEqual(0, n["нет"].Items.Count);
        }
    }
}
