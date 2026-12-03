using KraftForm.Core;
using UnityEngine;

namespace KraftForm.Game
{
    /// <summary>
    /// Loads and writes the player's progress: <c>kraftform.v1.json</c> in the app's data folder, with a backup and a
    /// kept .broken copy (locked 2026-12-01: main, then backup, then a fresh start; a damaged save is never deleted
    /// and the player is told).
    /// </summary>
    public sealed class SaveService
    {
        public enum Issue { None, Restored, Reset }

        public const string FileName = "kraftform.v1.json";

        readonly SafeFileStore _store;
        public Progress Data { get; private set; }
        /// <summary>What happened at load, shown once the UI is up (then set back to None).</summary>
        public Issue LoadIssue { get; set; }

        public SaveService(string directory)
        {
            _store = new SafeFileStore(directory, FileName);
        }

        public static int NewSeed() => Random.Range(0, int.MaxValue);

        public void Load()
        {
            var r = _store.Load(SaveCodec.IsValid);
            Data = r.Text != null ? SaveCodec.FromJson(r.Text) : null;
            LoadIssue = r.Source == SafeFileStore.LoadSource.Backup ? Issue.Restored
                : r.Source == SafeFileStore.LoadSource.Fresh && r.HadDamage ? Issue.Reset : Issue.None;
            if (Data == null) Data = Progress.Fresh(NewSeed());
            // rewrite the main copy (from the backup, or the fresh start); the damaged copy stays in .broken
            if (LoadIssue != Issue.None) Persist();
        }

        public void Persist()
        {
            try { _store.Save(SaveCodec.ToJson(Data)); }
            catch (System.Exception e) { Debug.LogWarning("[Save] could not write: " + e.Message); }
        }

        /// <summary>Settings > Reset progress: a fresh start that keeps the settings.</summary>
        public void ResetProgress()
        {
            Data = Progress.ResetKeepingSettings(Data, NewSeed());
            Persist();
        }
    }
}
