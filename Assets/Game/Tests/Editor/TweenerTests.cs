using NUnit.Framework;
using StudioTemplate.Game;

namespace StudioTemplate.Tests
{
    public class TweenerTests
    {
        [Test]
        public void DoneThatStartsTheNextTween_DoesNotSkipOtherTweens()
        {
            var tw = new Tweener();
            var owner = new object();
            int chained = 0, other = 0;
            float otherLast = 0f;
            tw.Run(0.1f, _ => { }, () => tw.Run(0.1f, _ => chained++, null, owner), owner);
            tw.Run(1f, p => { other++; otherLast = p; });
            tw.Tick(0.2f);   // first finishes, its Done starts the chained one
            tw.Tick(1f);
            Assert.AreEqual(1f, otherLast);
            Assert.AreEqual(3, other);   // step(0) on Run + two ticks
            Assert.GreaterOrEqual(chained, 2);
            Assert.AreEqual(0, tw.Count);
        }
    }
}
