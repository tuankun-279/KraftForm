namespace KraftForm.Core
{
    /// <summary>Where one piece goes in a target's known solution. <see cref="Pid"/> is the index into <see cref="Level.Pool"/>.</summary>
    public readonly struct Placement
    {
        public readonly int Pid, R, C;
        public Placement(int pid, int r, int c) { Pid = pid; R = r; C = c; }
    }

    /// <summary>One silhouette on the board.</summary>
    public sealed class Target
    {
        /// <summary>Board keys r * 10 + c, in the prototype's Set insertion order (the order matters for parity).</summary>
        public int[] Keys;
        /// <summary>The generator's solution: which pool pieces fill it and where (used by hints and the tutorial).</summary>
        public Placement[] Sol;
        /// <summary>Number of tilings with the whole pool, capped at 99.</summary>
        public int Solutions;

        public bool Contains(int key)
        {
            for (int i = 0; i < Keys.Length; i++) if (Keys[i] == key) return true;
            return false;
        }
    }

    /// <summary>A generated level: a tray of shape ids and three targets (super easy, easy, hard).</summary>
    public sealed class Level
    {
        /// <summary>0-based level number; -1 for the daily.</summary>
        public int Num;
        public int Batch;
        public int Idx;
        public int Tier;
        public uint Seed;
        /// <summary>yyyymmdd for the daily, 0 otherwise.</summary>
        public int DailyKey;
        /// <summary>Shape ids in the tray, in tray order.</summary>
        public int[] Pool;
        public Target[] Targets;

        public bool IsDaily => DailyKey != 0;

        /// <summary>The save key: the level number, or "d" + day key for the daily (as the prototype's lv.key).</summary>
        public string Key => IsDaily ? "d" + DailyKey : Num.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
}
