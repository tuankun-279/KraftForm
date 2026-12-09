using System;
using System.Collections.Generic;
using KraftForm.Core;
using KraftForm.Game;
using NUnit.Framework;

namespace KraftForm.Tests
{
    /// <summary>
    /// The shared Firebase dependency check (2026-12-09): Remote Config, Analytics and Crashlytics ask for it, it runs
    /// once, and everyone hears the same result, whether they asked before or after it ended.
    /// </summary>
    public class OnceGateTests
    {
        [Test]
        public void StartsOnce_EveryCallerHearsTheResult()
        {
            Action<string> finish = null;
            var gate = new OnceGate(done => finish = done);
            var heard = new List<string>();

            gate.Request(p => heard.Add("rc:" + (p ?? "ok")));         // Remote Config at start
            gate.Request(p => heard.Add("crash:" + (p ?? "ok")));      // after consent, check still running
            gate.Request(p => heard.Add("analytics:" + (p ?? "ok")));
            Assert.AreEqual(1, gate.Starts, "one dependency check");
            Assert.IsEmpty(heard, "nobody goes on before the check ends");

            finish(null);
            CollectionAssert.AreEqual(new[] { "rc:ok", "crash:ok", "analytics:ok" }, heard);

            gate.Request(p => heard.Add("late:" + (p ?? "ok")));
            Assert.AreEqual("late:ok", heard[3], "a caller after the end hears it at once");
            Assert.AreEqual(1, gate.Starts);
        }

        [Test]
        public void AProblemReachesEveryone_AndIsKept()
        {
            Action<string> finish = null;
            var gate = new OnceGate(done => finish = done);
            string a = "unset", b = "unset";
            gate.Request(p => a = p);
            finish("dependencies UnavailableOther");
            gate.Request(p => b = p);
            Assert.AreEqual("dependencies UnavailableOther", a);
            Assert.AreEqual("dependencies UnavailableOther", b);
        }

        [Test]
        public void AThrowingStart_IsAProblemNotACrash()
        {
            var gate = new OnceGate(_ => throw new InvalidOperationException("no config"));
            string got = null;
            gate.Request(p => got = p);
            Assert.AreEqual("no config", got);
            Assert.IsTrue(gate.Done);
        }

        [Test]
        public void ASecondFinish_IsIgnored()
        {
            Action<string> finish = null;
            var gate = new OnceGate(done => finish = done);
            int calls = 0;
            gate.Request(_ => calls++);
            finish(null);
            finish("late error");
            Assert.AreEqual(1, calls);
            Assert.IsNull(gate.Problem);
        }

        [Test]
        public void FirebaseBoot_InTheEditor_AnswersAtOnce()
        {
            FirebaseBoot.ResetForTests();
            string got = null;
            FirebaseBoot.WhenReady(p => got = p);
            Assert.AreEqual("editor", got, "no Firebase in the editor: callers fall back straight away");
            FirebaseBoot.ResetForTests();
        }
    }
}
