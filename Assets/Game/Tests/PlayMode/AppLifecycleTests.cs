using System.Collections;
using NUnit.Framework;
using StudioTemplate.Game;
using UnityEngine;
using UnityEngine.TestTools;

namespace StudioTemplate.Tests
{
    public class AppLifecycleTests
    {
        [UnityTest]
        public IEnumerator Boot_Sets60Fps_AndBackgroundEventsFire()
        {
            yield return null;
            Assert.AreEqual(AppLifecycle.TargetFrameRate, Application.targetFrameRate);
            int away = 0, back = 0;
            void A() => away++;
            void B() => back++;
            AppLifecycle.WentToBackground += A;
            AppLifecycle.CameBack += B;
            try
            {
                AppLifecycle.SimulateForTests(true);
                AppLifecycle.SimulateForTests(true);   // repeated state: one event only
                AppLifecycle.SimulateForTests(false);
                Assert.AreEqual(1, away);
                Assert.AreEqual(1, back);
            }
            finally
            {
                AppLifecycle.WentToBackground -= A;
                AppLifecycle.CameBack -= B;
            }
        }
    }
}
