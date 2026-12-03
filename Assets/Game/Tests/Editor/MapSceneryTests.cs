using System.IO;
using KraftForm.Core;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace KraftForm.Tests
{
    /// <summary>
    /// The map scenery must match Map2.build() of the HTML5 reference v9.1 value for value (same random stream, same
    /// order). Vectors: Tools/Golden/map_scenery_export.js, cut from index.html itself.
    /// </summary>
    public class MapSceneryTests
    {
        static JObject _g;
        static JObject G => _g ??= JObject.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Game/Tests/Golden/kraftform-v91-scenery.json")));
        const double Eps = 1e-6;

        static MapScenery Build(JToken c)
        {
            var m = new MapModel();
            m.Build((int)c["total"], (int)c["seed"]);
            return m.Scenery;
        }

        static string Tag(JToken c, string what, int i) => "seed " + c["seed"] + " total " + c["total"] + " " + what + " " + i;

        [Test]
        public void Props_MatchTheReference()
        {
            foreach (var c in G["cases"])
            {
                var s = Build(c);
                var g = (JArray)c["props"];
                Assert.AreEqual(g.Count, s.Props.Count, Tag(c, "prop count", 0));
                for (int i = 0; i < g.Count; i++)
                {
                    var o = s.Props[i];
                    Assert.AreEqual((string)g[i][0], o.Type, Tag(c, "prop type", i));
                    Assert.AreEqual((double)g[i][1], o.X, Eps, Tag(c, "prop x", i));
                    Assert.AreEqual((double)g[i][2], o.Y, Eps, Tag(c, "prop y", i));
                    Assert.AreEqual((double)g[i][4], o.S, Eps, Tag(c, "prop s", i));
                    Assert.AreEqual((bool)g[i][5], o.Thatch, Tag(c, "prop thatch", i));
                    Assert.AreEqual((bool)g[i][6], o.Chimney, Tag(c, "prop chimney", i));
                    Assert.AreEqual((bool)g[i][7], o.Snow, Tag(c, "prop snow", i));
                }
            }
        }

        [Test]
        public void Animals_Water_Ground_AndClouds_MatchTheReference()
        {
            foreach (var c in G["cases"])
            {
                var s = Build(c);
                var an = (JArray)c["animals"];
                Assert.AreEqual(an.Count, s.Animals.Count, Tag(c, "animal count", 0));
                for (int i = 0; i < an.Count; i++)
                {
                    Assert.AreEqual((string)an[i][0], s.Animals[i].Type, Tag(c, "animal", i));
                    Assert.AreEqual((double)an[i][1], s.Animals[i].X, Eps, Tag(c, "animal x", i));
                    Assert.AreEqual((double)an[i][2], s.Animals[i].Y, Eps, Tag(c, "animal y", i));
                    Assert.AreEqual((bool)an[i][4], s.Animals[i].Flip, Tag(c, "animal flip", i));
                    Assert.AreEqual((bool)an[i][5], s.Animals[i].Pen, Tag(c, "animal pen", i));
                }
                Assert.AreEqual(((JArray)c["paddies"]).Count, s.Paddies.Count, Tag(c, "paddies", 0));
                for (int i = 0; i < s.Paddies.Count; i++) Assert.AreEqual((bool)c["paddies"][i][2], s.Paddies[i].Ripe, Tag(c, "paddy ripe", i));
                Assert.AreEqual(((JArray)c["fences"]).Count, s.Fences.Count, Tag(c, "fences", 0));
                Assert.AreEqual(((JArray)c["patches"]).Count, s.Patches.Count, Tag(c, "patches", 0));
                for (int i = 0; i < s.Patches.Count; i++) Assert.AreEqual((double)c["patches"][i][2], s.Patches[i].Rx, Eps, Tag(c, "patch rx", i));
                var fl = (JArray)c["flowers"];
                Assert.AreEqual(fl.Count, s.Flowers.Count, Tag(c, "flowers", 0));
                for (int i = 0; i < fl.Count; i++) Assert.AreEqual((string)fl[i][2], MapScenery.FlowerColours[s.Flowers[i].Colour], Tag(c, "flower colour", i));
                var w = (JArray)c["waters"];
                Assert.AreEqual(w.Count, s.Waters.Count, Tag(c, "waters", 0));
                for (int i = 0; i < w.Count; i++)
                {
                    Assert.AreEqual((string)w[i][0], s.Waters[i].Kind, Tag(c, "water kind", i));
                    Assert.AreEqual((double)w[i][6], s.Waters[i].Ys[s.Waters[i].Ys.Count - 1], Eps, Tag(c, "water end", i));
                }
                Assert.AreEqual(((JArray)c["ponds"]).Count, s.Ponds.Count, Tag(c, "ponds", 0));
                Assert.AreEqual(((JArray)c["reeds"]).Count, s.ReedX.Count, Tag(c, "reeds", 0));
                Assert.AreEqual(((JArray)c["ducks"]).Count, s.Ducks.Count, Tag(c, "ducks", 0));
                Assert.AreEqual(((JArray)c["boats"]).Count, s.Boats.Count, Tag(c, "boats", 0));
                var p = (JArray)c["puffs"];
                Assert.AreEqual(p.Count, s.Puffs.Count, Tag(c, "puffs", 0));
                for (int i = 0; i < p.Count; i++) Assert.AreEqual((double)p[i][0], s.Puffs[i].X, Eps, Tag(c, "puff x", i));
            }
        }
    }
}
