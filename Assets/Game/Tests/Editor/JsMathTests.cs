using NUnit.Framework;
using StudioTemplate.Core;

namespace StudioTemplate.Tests
{
    /// <summary>Golden vectors produced by Node 22 from the HTML5 prototypes' own functions.</summary>
    public class JsMathTests
    {
        [TestCase(0, new uint[] { 1144304738u, 1416247u, 958946056u, 627933444u, 2007157716u })]
        [TestCase(1, new uint[] { 2693262067u, 11749833u, 2265367787u, 4213581821u, 4159151403u })]
        [TestCase(42, new uint[] { 2581720956u, 1925393290u, 3661312704u, 2876485805u, 750819978u })]
        [TestCase(123456789, new uint[] { 1107202814u, 4169434471u, 3372958138u, 885470128u, 1301683845u })]
        [TestCase(-7, new uint[] { 1860010037u, 1397564179u, 2337619704u, 2062400319u, 209248909u })]
        [TestCase(2147483647, new uint[] { 1842962257u, 546041740u, 1654754255u, 1702490205u, 513796057u })]
        public void Mulberry32_MatchesJavaScript(int seed, uint[] expected)
        {
            var rng = new Mulberry32(seed);
            for (int i = 0; i < expected.Length; i++) Assert.AreEqual(expected[i], rng.NextUint(), "value " + i);
        }

        [Test]
        public void Mulberry32_Next_IsTheUintOver2Pow32()
        {
            var a = new Mulberry32(42);
            var b = new Mulberry32(42);
            Assert.AreEqual(a.NextUint() / 4294967296.0, b.Next());
        }

        [TestCase(2147483647, 3, 2147483645)]
        [TestCase(-123456, 654321, 824525248)]
        [TestCase(unchecked((int)2654435769u), unchecked((int)2246822507u), -1055991213)]
        public void Imul_MatchesJavaScript(int a, int b, int expected) => Assert.AreEqual(expected, JsMath.Imul(a, b));

        [TestCase(0.5, 1)]
        [TestCase(1.5, 2)]
        [TestCase(2.5, 3)]
        [TestCase(-0.5, 0)]
        [TestCase(-1.5, -1)]
        [TestCase(-2.5, -2)]
        [TestCase(2.4999, 2)]
        public void Round_MatchesJavaScript(double x, double expected) => Assert.AreEqual(expected, JsMath.Round(x));

        [TestCase(7, 2, 3)]
        [TestCase(-7, 2, -4)]
        [TestCase(7, -2, -4)]
        [TestCase(-8, 2, -4)]
        public void FloorDiv(int a, int b, int expected) => Assert.AreEqual(expected, JsMath.FloorDiv(a, b));

        [TestCase(-1, 10, 9)]
        [TestCase(11, 10, 1)]
        public void PosMod(int a, int b, int expected) => Assert.AreEqual(expected, JsMath.PosMod(a, b));

        [Test]
        public void Ushr_IsLogical() => Assert.AreEqual(0x7FFFFFFFu, JsMath.Ushr(-1, 1));
    }
}
