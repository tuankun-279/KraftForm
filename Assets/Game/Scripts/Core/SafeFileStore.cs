using System;
using System.IO;
using System.Text;

namespace StudioTemplate.Core
{
    /// <summary>
    /// A save file that survives a crash in the middle of a write and a damaged copy. Each save writes a temp file,
    /// then replaces the main file and the backup. On load: main, then backup, then a fresh start. A copy that cannot
    /// be read is never deleted: it is kept as <c>&lt;name&gt;.broken</c> so it can be looked at later, and the result
    /// says what happened so the game can tell the player.
    /// The caller decides what "valid" means (parse plus version and field checks) through the validate callback.
    /// Plain C#: pass <c>Application.persistentDataPath</c> from the game.
    /// </summary>
    public sealed class SafeFileStore
    {
        public enum LoadSource { Main, Backup, Fresh }

        public readonly struct LoadResult
        {
            public readonly string Text;
            public readonly LoadSource Source;
            /// <summary>True when a damaged copy was found (and kept as .broken).</summary>
            public readonly bool HadDamage;

            public LoadResult(string text, LoadSource source, bool hadDamage)
            {
                Text = text;
                Source = source;
                HadDamage = hadDamage;
            }
        }

        static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);

        public string MainPath { get; }
        public string BackupPath => MainPath + ".bak";
        public string BrokenPath => MainPath + ".broken";
        string TempPath => MainPath + ".tmp";

        public SafeFileStore(string directory, string fileName)
        {
            if (string.IsNullOrEmpty(directory)) throw new ArgumentException("directory is empty", nameof(directory));
            if (string.IsNullOrEmpty(fileName)) throw new ArgumentException("fileName is empty", nameof(fileName));
            MainPath = Path.Combine(directory, fileName);
        }

        /// <summary>Write <paramref name="text"/> to the main file and the backup. Throws on I/O errors.</summary>
        public void Save(string text)
        {
            string dir = Path.GetDirectoryName(MainPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(TempPath, text ?? "", Utf8);
            if (File.Exists(MainPath)) File.Copy(MainPath, BackupPath, true);   // the last good copy stays the backup until the new main is in
            if (File.Exists(MainPath)) File.Delete(MainPath);
            File.Move(TempPath, MainPath);
            File.Copy(MainPath, BackupPath, true);
        }

        /// <summary>
        /// Read the save. <paramref name="isValid"/> gets the raw text and returns true when it can be used.
        /// Returns the first valid copy (main, then backup); Fresh with null text when neither is valid or none exists.
        /// </summary>
        public LoadResult Load(Func<string, bool> isValid)
        {
            if (isValid == null) throw new ArgumentNullException(nameof(isValid));
            bool damage = false;
            string main = TryRead(MainPath);
            if (main != null)
            {
                if (Valid(main, isValid)) return new LoadResult(main, LoadSource.Main, false);
                KeepBroken(main);
                damage = true;
            }
            string bak = TryRead(BackupPath);
            if (bak != null)
            {
                if (Valid(bak, isValid))
                {
                    TryWrite(MainPath, bak);   // repair the main copy from the backup
                    return new LoadResult(bak, LoadSource.Backup, damage);
                }
                if (!damage) KeepBroken(bak);
                damage = true;
            }
            return new LoadResult(null, LoadSource.Fresh, damage);
        }

        /// <summary>Delete the main file and the backup (a player's "reset progress"). The .broken copy stays.</summary>
        public void Delete()
        {
            if (File.Exists(MainPath)) File.Delete(MainPath);
            if (File.Exists(BackupPath)) File.Delete(BackupPath);
            if (File.Exists(TempPath)) File.Delete(TempPath);
        }

        static bool Valid(string text, Func<string, bool> isValid)
        {
            try { return isValid(text); }
            catch (Exception) { return false; }
        }

        void KeepBroken(string text) => TryWrite(BrokenPath, text);

        static string TryRead(string path)
        {
            try { return File.Exists(path) ? File.ReadAllText(path, Utf8) : null; }
            catch (Exception) { return null; }
        }

        static void TryWrite(string path, string text)
        {
            try { File.WriteAllText(path, text, Utf8); }
            catch (Exception) { }
        }
    }
}
