using System.IO;
using NUnit.Framework;
using StudioTemplate.Core;

namespace StudioTemplate.Tests
{
    public class SafeFileStoreTests
    {
        string _dir;
        SafeFileStore _store;
        static bool Valid(string s) => s.StartsWith("{\"v\":");

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), "st-save-" + System.Guid.NewGuid().ToString("N"));
            _store = new SafeFileStore(_dir, "save.json");
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        [Test]
        public void NoFile_IsAFreshStart()
        {
            var r = _store.Load(Valid);
            Assert.AreEqual(SafeFileStore.LoadSource.Fresh, r.Source);
            Assert.IsNull(r.Text);
            Assert.IsFalse(r.HadDamage);
        }

        [Test]
        public void Save_ThenLoad_ReadsTheMainCopy()
        {
            _store.Save("{\"v\":1}");
            var r = _store.Load(Valid);
            Assert.AreEqual(SafeFileStore.LoadSource.Main, r.Source);
            Assert.AreEqual("{\"v\":1}", r.Text);
            Assert.IsTrue(File.Exists(_store.BackupPath));
        }

        [Test]
        public void BrokenMain_UsesTheBackup_KeepsTheBrokenCopy_AndRepairsMain()
        {
            _store.Save("{\"v\":2}");
            File.WriteAllText(_store.MainPath, "garbage");
            var r = _store.Load(Valid);
            Assert.AreEqual(SafeFileStore.LoadSource.Backup, r.Source);
            Assert.IsTrue(r.HadDamage);
            Assert.AreEqual("garbage", File.ReadAllText(_store.BrokenPath));
            Assert.AreEqual("{\"v\":2}", File.ReadAllText(_store.MainPath));
        }

        [Test]
        public void BothBroken_IsAFreshStart_WithDamage_AndNothingDeleted()
        {
            _store.Save("{\"v\":3}");
            File.WriteAllText(_store.MainPath, "bad main");
            File.WriteAllText(_store.BackupPath, "bad backup");
            var r = _store.Load(Valid);
            Assert.AreEqual(SafeFileStore.LoadSource.Fresh, r.Source);
            Assert.IsTrue(r.HadDamage);
            Assert.AreEqual("bad main", File.ReadAllText(_store.BrokenPath));
            Assert.IsTrue(File.Exists(_store.BackupPath));
        }

        [Test]
        public void ValidatorThatThrows_CountsAsBroken()
        {
            _store.Save("{\"v\":4}");
            var r = _store.Load(_ => throw new System.FormatException());
            Assert.AreEqual(SafeFileStore.LoadSource.Fresh, r.Source);
        }
    }
}
