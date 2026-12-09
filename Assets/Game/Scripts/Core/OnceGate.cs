using System;
using System.Collections.Generic;

namespace KraftForm.Core
{
    /// <summary>
    /// Runs a start-up step once and tells every caller how it went. The first <see cref="Request"/> starts the step;
    /// callers that arrive while it runs wait, callers that arrive after it ended hear the result at once. The result
    /// is null when the step worked, otherwise why it did not. Pure, so the order can be tested without Firebase.
    /// </summary>
    public sealed class OnceGate
    {
        readonly Action<Action<string>> _start;
        readonly List<Action<string>> _waiting = new List<Action<string>>();
        bool _started;

        public bool Done { get; private set; }
        public string Problem { get; private set; }
        public int Starts { get; private set; }

        /// <param name="start">The step; it calls the given action once with null (worked) or a reason.</param>
        public OnceGate(Action<Action<string>> start) { _start = start; }

        public void Request(Action<string> done)
        {
            if (Done) { done?.Invoke(Problem); return; }
            if (done != null) _waiting.Add(done);
            if (_started) return;
            _started = true;
            Starts++;
            try { _start(Complete); }
            catch (Exception e) { Complete(e.Message ?? "failed"); }
        }

        void Complete(string problem)
        {
            if (Done) return;
            Done = true;
            Problem = problem;
            var all = _waiting.ToArray();
            _waiting.Clear();
            foreach (var w in all) w(problem);
        }
    }
}
