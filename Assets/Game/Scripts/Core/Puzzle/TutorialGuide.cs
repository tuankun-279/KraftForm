using System.Collections.Generic;

namespace KraftForm.Core
{
    /// <summary>
    /// The text-free level-1 guide (studio FTUE rules, 2026-12-08), as pure rules. Steps:
    /// 0: a hand glides the first piece of shape 1 onto its outlined cells;
    /// 1: the outline pulses around the remaining piece of shape 1 and its empty cells;
    /// 2: the pieces of the finished shape fly back to the tray, then the hand drags one of them to shape 2.
    /// Each finished step is reported once (the <c>tutorial_step</c> event, step 0, 1, 2). The guide ends when the
    /// player places a piece during step 2; the clock then starts at the next piece touch (rule of 2026-11-28).
    /// The session's <see cref="LevelSession.Tutorial"/> flag keeps the clock and the hint off while it runs.
    /// </summary>
    public sealed class TutorialGuide
    {
        /// <summary>The current step 0..2, or -1 when the guide is off or over.</summary>
        public int Step { get; private set; } = -1;
        public bool Active => Step >= 0;

        /// <summary>Steps finished by the last <see cref="OnPlaced"/> call, in order.</summary>
        public readonly List<int> JustDone = new List<int>(3);

        public void Begin() { Step = 0; JustDone.Clear(); }

        public void Stop() { Step = -1; JustDone.Clear(); }

        /// <summary>
        /// A piece was placed (or swapped) on the board. Moves the guide on and fills <see cref="JustDone"/>.
        /// Returns true when the guide just ended.
        /// </summary>
        public bool OnPlaced(LevelSession s)
        {
            JustDone.Clear();
            if (!Active || s.Level == null) return false;
            if (Step == 2)
            {
                JustDone.Add(2);
                Step = -1;
                return true;
            }
            if (Step == 0 && (s.Done[0] || s.TutorialPlaced() > 0)) { JustDone.Add(0); Step = 1; }
            if (Step == 1 && s.Done[0]) { JustDone.Add(1); Step = 2; }
            return false;
        }

        /// <summary>
        /// Where the guide points now: step 0 and 1, the next piece of shape 1 not yet in place; step 2, a piece that
        /// came back from shape 1 and where it goes in shape 2 (else the first piece of shape 2 not yet in place).
        /// Null when there is nothing to show.
        /// </summary>
        public Placement? Target(LevelSession s)
        {
            if (!Active || s.Level == null) return null;
            if (Step < 2) return s.TutorialNext();
            var t0 = s.Level.Targets[0].Sol;
            var t1 = s.Level.Targets[1].Sol;
            Placement? any = null;
            foreach (var p in t1)
            {
                var piece = s.Pieces[p.Pid];
                if (piece.OnBoard && piece.OnR == p.R && piece.OnC == p.C) continue;
                foreach (var q in t0) if (q.Pid == p.Pid) return p;
                if (any == null) any = p;
            }
            return any;
        }
    }
}
