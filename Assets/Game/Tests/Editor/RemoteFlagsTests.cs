using System.Collections.Generic;
using NUnit.Framework;
using StudioTemplate.Game;

namespace StudioTemplate.Tests
{
    public class RemoteFlagsTests
    {
        [SetUp] public void SetUp() => RemoteFlags.ResetForTests();
        [TearDown] public void TearDown() => RemoteFlags.ResetForTests();

        [Test]
        public void EditorUsesDefaults_AndFiresReady()
        {
            RemoteFlags.SetDefaults(new Dictionary<string, object> { { "ads_enabled", false }, { "ad_first_level", 10L }, { "ad_min_gap_sec", 90.0 } });
            bool ready = false;
            RemoteFlags.Ready += () => ready = true;
            RemoteFlags.Init();
            Assert.IsTrue(ready);
            Assert.IsFalse(RemoteFlags.Bool("ads_enabled"));
            Assert.AreEqual(10L, RemoteFlags.Long("ad_first_level"));
            Assert.AreEqual(90.0, RemoteFlags.Double("ad_min_gap_sec"));
            Assert.AreEqual(0L, RemoteFlags.Long("missing"));
        }

        [Test]
        public void Override_WinsOverDefaults()
        {
            RemoteFlags.SetDefaults(new Dictionary<string, object> { { "ads_enabled", false } });
            RemoteFlags.Override("ads_enabled", true);
            Assert.IsTrue(RemoteFlags.Bool("ads_enabled"));
            RemoteFlags.Override("ads_enabled", null);
            Assert.IsFalse(RemoteFlags.Bool("ads_enabled"));
        }
    }
}
