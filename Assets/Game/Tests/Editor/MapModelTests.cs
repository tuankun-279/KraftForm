using System.Collections.Generic;
using System.IO;
using KraftForm.Core;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace KraftForm.Tests
{
    /// <summary>The level map must match Map2 of the HTML5 reference v9.1. Vectors: Tools/Golden/map_export.js.</summary>
    public class MapModelTests
    {
        static JObject _g;
        static JObject G => _g ??= JObject.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Game/Tests/Golden/kraftform-v91-map.json")));

        [Test]
        public void Regions_MatchTheReference_ForEverySeed()
        {
            foreach (var c in G["cases"])
            {
                var m = new MapModel();
                m.Build((int)c["total"], (int)c["seed"]);
                var zones = (JArray)c["zones"];
                Assert.AreEqual(zones.Count, m.Zones.Count, "seed " + c["seed"] + " total " + c["total"]);
                for (int i = 0; i < zones.Count; i++)
                {
                    Assert.AreEqual((string)zones[i]["id"], m.Zones[i].Kind, "zone " + i);
                    Assert.AreEqual((double)zones[i]["a"], m.Zones[i].A, 1e-9);
                    Assert.AreEqual((double)zones[i]["b"], m.Zones[i].B, 1e-9);
                }
            }
        }

        [Test]
        public void Regions_StartAtTheVillage_AndNeverRepeatTwiceInARow()
        {
            var m = new MapModel();
            m.Build(200, 424242);
            Assert.AreEqual("village", m.Zones[0].Kind);
            for (int i = 1; i < m.Zones.Count; i++) Assert.AreNotEqual(m.Zones[i - 1].Kind, m.Zones[i].Kind);
        }

        [Test]
        public void Crane_WaitsOnTheClearedLevel_TakesOffByItself_AndLands()
        {
            var m = new MapModel();
            m.Build(20, 7);
            m.Open(unlocked: 3, flyFrom: 2, t: 10);
            Assert.AreEqual(MapModel.ButtonPhase.Wait, m.Buttons);
            bool Cleared(int i) => i < 3;
            Assert.AreEqual(MapModel.NodeState.Next, m.StateOf(2, Cleared, 3, 10), "cleared level stays current until take-off");
            Assert.AreEqual(MapModel.NodeState.Locked, m.StateOf(3, Cleared, 3, 10), "the next one waits for the crane");
            Assert.AreEqual(MapModel.Tick.None, m.Update(10.5));
            Assert.AreEqual(MapModel.Tick.TookOff, m.Update(10.6));
            Assert.AreEqual(MapModel.ButtonPhase.Fly, m.Buttons);
            Assert.AreEqual(1.5, m.ScaleOf(2, MapModel.NodeState.Next, 10.6), 1e-9);
            Assert.AreEqual(1.0, m.ScaleOf(2, MapModel.NodeState.Next, 11.0), 1e-9, "old node back to 1x after 0.4 s");
            m.Crane(10.6 + 0.85, 3, out double x, out double y, out double h, out _, out _, out double e);
            Assert.AreEqual(0.5, e, 1e-9, "halfway in time is halfway on the path (ease in-out)");
            Assert.AreEqual((MapModel.NodeX(2) + MapModel.NodeX(3)) / 2, x, 1e-9);
            Assert.AreEqual(26 + 55, h, 1e-9, "highest at the middle");
            Assert.AreEqual(MapModel.Tick.None, m.Update(12.2));
            Assert.AreEqual(MapModel.Tick.Landed, m.Update(12.3));
            Assert.AreEqual(MapModel.ButtonPhase.Land, m.Buttons);
            Assert.AreEqual(MapModel.NodeState.Next, m.StateOf(3, Cleared, 3, 12.3));
            Assert.AreEqual(1.0, m.ScaleOf(3, MapModel.NodeState.Next, 12.3), 1e-9, "pop starts at 1x");
            Assert.AreEqual(1.5, m.ScaleOf(3, MapModel.NodeState.Next, 12.3 + 0.45), 1e-9, "and settles at 1.5x");
        }

        [Test]
        public void Go_FliesFirst_WhenTheCraneIsWaiting()
        {
            var m = new MapModel();
            m.Build(20, 7);
            m.Open(3, 2, 0);
            Assert.IsTrue(m.Go(0.1));
            Assert.IsTrue(m.FlyThenPlay);
            m.Open(3, -1, 0);
            Assert.IsFalse(m.Go(0.1), "no crane waiting: play at once");
        }

        [Test]
        public void Scroll_HasInertia_AndStaysInBounds()
        {
            var m = new MapModel { ViewH = 500 };
            m.Build(20, 7);
            m.Scroll = m.FocusY(5);
            m.Vel = 20;
            double s0 = m.Scroll;
            m.StepScroll(0, false);
            Assert.AreEqual(s0 + 20, m.Scroll, 1e-9);
            Assert.AreEqual(20 * 0.93, m.Vel, 1e-9);
            m.Vel = 1e6;
            m.StepScroll(0, false);
            Assert.AreEqual(m.MaxScroll, m.Scroll, 1e-9);
            Assert.AreEqual(0, m.Vel);
        }

        [Test]
        public void Trail_PassesThroughEveryNode()
        {
            var m = new MapModel();
            m.Build(20, 7);
            var xs = new List<double>(); var ys = new List<double>();
            m.Trail(xs, ys);
            for (int i = 0; i < 20; i++)
            {
                int k = (i + 1) * 16;   // segment start points are the nodes
                Assert.AreEqual(MapModel.NodeX(i), xs[k], 1e-9);
                Assert.AreEqual(MapModel.NodeY(i), ys[k], 1e-9);
            }
        }
    }
}
