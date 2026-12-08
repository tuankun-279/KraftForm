namespace KraftForm.UI
{
    /// <summary>
    /// Input is ignored while a screen or popup transition runs. Each transition takes a lock and gives it back when it
    /// ends; the transition canvas shows its blocker while <see cref="Blocked"/>, and the board and map skip input.
    /// </summary>
    public static class InputGate
    {
        public static int Locks { get; private set; }
        public static bool Blocked => Locks > 0;

        public static void Lock() => Locks++;

        public static void Unlock()
        {
            if (Locks > 0) Locks--;
        }

        /// <summary>Drop every lock (a scene reload or a test).</summary>
        public static void Reset() => Locks = 0;
    }
}
