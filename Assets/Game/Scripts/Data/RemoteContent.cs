using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace StudioTemplate.Game
{
    /// <summary>
    /// The small header file of a content publish (manifest.json). A game keeps whatever else it needs in the files
    /// the manifest lists and reads them as text or bytes with <see cref="RemoteContent.ReadText"/>.
    /// </summary>
    [Serializable]
    public class ContentManifest
    {
        /// <summary>Grows with every publish. A bigger number than the one on the device means new content.</summary>
        public int contentVersion;
        /// <summary>Lowest app version (Application.version, dotted) that can play this content. Empty = any.</summary>
        public string minApp = "";
        /// <summary>Optional base URL of an immutable copy of this publish; files are read from here instead of the base URL.</summary>
        public string cdn = "";
        /// <summary>Paths of the files to download, relative to the base URL (for example "levels/0001.json").</summary>
        public string[] files = new string[0];
    }

    /// <summary>
    /// Remote content with a built-in fallback. Files are read from the download cache first
    /// (persistentDataPath/cdn, filled by <see cref="Sync"/>), then from the copy shipped in the build
    /// (Resources/&lt;<see cref="BuiltInRoot"/>&gt;, as TextAssets). The game never waits on the network: anything that
    /// fails keeps the files already on the device. Run <see cref="Sync"/> at start, then again every few minutes
    /// and when the game comes back to the front, so a publish reaches players who have the game open.
    ///
    /// Set <see cref="BaseUrl"/> to the folder that holds manifest.json (replace the placeholder
    /// "&lt;CONTENT_BASE_URL&gt;"). The content comes back as text or bytes; parsing it is the game's job.
    /// </summary>
    public static class RemoteContent
    {
        public const string BaseUrlPlaceholder = "<CONTENT_BASE_URL>";

        /// <summary>Folder that holds manifest.json. Until the game replaces the placeholder, nothing is downloaded.</summary>
        public static string BaseUrl = BaseUrlPlaceholder;

        /// <summary>Resources folder of the built-in copy (with a trailing slash). Files there lose their extension.</summary>
        public static string BuiltInRoot = "GameContent/";

        public const string ManifestFile = "manifest.json";

        public static string CacheRoot => Path.Combine(Application.persistentDataPath, "cdn");

        /// <summary>The manifest in use (cached copy, else built-in copy, else null).</summary>
        public static ContentManifest Manifest { get; private set; }

        public static bool Busy { get; private set; }

        /// <summary>
        /// The published content needs a newer game (manifest minApp above Application.version). The device keeps
        /// the content it has and the game asks the player to update.
        /// </summary>
        public static bool NeedsUpdate { get; private set; }

        /// <summary>The last sync brought a new publish (a different contentVersion from the one the game had).</summary>
        public static bool LastChanged { get; private set; }

        /// <summary>Compares dotted versions ("1.2.10" &gt; "1.2.9"); missing parts count as 0, other text is ignored.</summary>
        public static int CompareVersions(string a, string b)
        {
            var x = (a ?? "").Split('.');
            var y = (b ?? "").Split('.');
            for (int i = 0; i < Mathf.Max(x.Length, y.Length); i++)
            {
                int p = i < x.Length ? Lead(x[i]) : 0, q = i < y.Length ? Lead(y[i]) : 0;
                if (p != q) return p < q ? -1 : 1;
            }
            return 0;
        }

        static int Lead(string part)
        {
            int n = 0;
            foreach (char c in part) { if (c < '0' || c > '9') break; n = n * 10 + (c - '0'); }
            return n;
        }

        /// <summary>Load the manifest. When the build ships newer content than the downloaded copy, the downloads are cleared first.</summary>
        public static void Init()
        {
            ClearStaleCache();
            Reload();
        }

        /// <summary>Read the manifest again from the cache or the built-in copy.</summary>
        public static void Reload()
        {
            Manifest = ParseManifest(ReadText(ManifestFile));
        }

        static ContentManifest ParseManifest(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            try { return JsonUtility.FromJson<ContentManifest>(text); }
            catch (Exception) { return null; }
        }

        static void ClearStaleCache()
        {
            try
            {
                string cached = Path.Combine(CacheRoot, ManifestFile);
                if (!File.Exists(cached)) return;
                var ta = Resources.Load<TextAsset>(BuiltInPath(ManifestFile));
                if (ta == null) return;
                var bundled = ParseManifest(ta.text);
                var have = ParseManifest(File.ReadAllText(cached));
                if (bundled == null || have == null || bundled.contentVersion <= have.contentVersion) return;
                Directory.Delete(CacheRoot, true);
                Debug.Log("[RemoteContent] The build has content v" + bundled.contentVersion + ", newer than the downloaded v" + have.contentVersion + ": downloads cleared.");
            }
            catch (Exception e) { Debug.LogWarning("[RemoteContent] Could not compare the downloaded content: " + e.Message); }
        }

        static string BuiltInPath(string rel)
        {
            int dot = rel.LastIndexOf('.');
            int slash = rel.LastIndexOf('/');
            string noExt = dot > slash ? rel.Substring(0, dot) : rel;
            return BuiltInRoot + noExt;
        }

        /// <summary>True when the file exists in the cache or in the built-in copy.</summary>
        public static bool Has(string rel)
        {
            try { if (File.Exists(Path.Combine(CacheRoot, rel))) return true; }
            catch (IOException) { }
            return Resources.Load<TextAsset>(BuiltInPath(rel)) != null;
        }

        /// <summary>A content file as text: the downloaded copy, else the built-in copy, else null.</summary>
        public static string ReadText(string rel)
        {
            try
            {
                string p = Path.Combine(CacheRoot, rel);
                if (File.Exists(p)) return File.ReadAllText(p);
            }
            catch (IOException) { }
            var ta = Resources.Load<TextAsset>(BuiltInPath(rel));
            return ta != null ? ta.text : null;
        }

        /// <summary>A content file as bytes: the downloaded copy, else the built-in copy, else null.</summary>
        public static byte[] ReadBytes(string rel)
        {
            try
            {
                string p = Path.Combine(CacheRoot, rel);
                if (File.Exists(p)) return File.ReadAllBytes(p);
            }
            catch (IOException) { }
            var ta = Resources.Load<TextAsset>(BuiltInPath(rel));
            return ta != null ? ta.bytes : null;
        }

        static bool HasBaseUrl => !string.IsNullOrEmpty(BaseUrl) && !BaseUrl.TrimStart().StartsWith("<", StringComparison.Ordinal);

        /// <summary>
        /// Keep the cache in step with the server: fetch manifest.json, and when this game can play it, every file it
        /// lists that is missing (or all of them when the publish is new). <paramref name="extraFiles"/> may add paths the
        /// game derives from the manifest (for example only the levels near the player). Run it as a coroutine.
        /// </summary>
        /// <param name="done">Called when the sync ends, whether or not anything was downloaded.</param>
        /// <param name="extraFiles">Optional: more relative paths to fetch, given the new manifest.</param>
        public static IEnumerator Sync(Action done = null, Func<ContentManifest, IEnumerable<string>> extraFiles = null)
        {
            if (!HasBaseUrl || Busy) { done?.Invoke(); yield break; }
            Busy = true;
            LastChanged = false;
            string baseUrl = BaseUrl.TrimEnd('/') + "/";
            string root = CacheRoot;
            int before = Manifest != null ? Manifest.contentVersion : 0;

            // the new manifest lands next to the old one and replaces it only when this game can play it
            bool ok = false;
            yield return Fetch(baseUrl, ManifestFile, root, r => ok = r, "manifest.new.json");
            ContentManifest m = null;
            string staged = Path.Combine(root, "manifest.new.json");
            if (ok)
            {
                try { m = ParseManifest(File.ReadAllText(staged)); } catch (Exception) { m = null; }
                NeedsUpdate = m != null && !string.IsNullOrEmpty(m.minApp) && CompareVersions(m.minApp, Application.version) > 0;
                if (m == null || NeedsUpdate)
                {
                    if (NeedsUpdate) Debug.Log("[RemoteContent] Content needs app " + m.minApp + ", this is " + Application.version + ": keeping the old content.");
                    try { File.Delete(staged); } catch (IOException) { }
                    ok = false;
                }
                else ok = Replace(staged, Path.Combine(root, ManifestFile));
            }
            if (ok)
            {
                LastChanged = m.contentVersion != before;
                if (!string.IsNullOrEmpty(m.cdn)) baseUrl = m.cdn.TrimEnd('/') + "/";
                var wanted = new List<string>();
                if (m.files != null)
                    foreach (var rel in m.files)
                        if (!string.IsNullOrEmpty(rel) && (LastChanged || !File.Exists(Path.Combine(root, rel)))) wanted.Add(rel);
                if (extraFiles != null)
                {
                    IEnumerable<string> more = null;
                    try { more = extraFiles(m); } catch (Exception e) { Debug.LogWarning("[RemoteContent] extraFiles failed: " + e.Message); }
                    if (more != null)
                        foreach (var rel in more)
                            if (!string.IsNullOrEmpty(rel) && !wanted.Contains(rel) && (LastChanged || !File.Exists(Path.Combine(root, rel)))) wanted.Add(rel);
                }
                yield return FetchMany(baseUrl, wanted, root);
            }
            Reload();
            Busy = false;
            done?.Invoke();
        }

        static bool Replace(string from, string to)
        {
            try
            {
                if (File.Exists(to)) File.Delete(to);
                File.Move(from, to);
                return true;
            }
            catch (IOException) { return false; }
        }

        /// <param name="saveAs">Where to keep the file under <paramref name="root"/> (default: the same relative path).</param>
        static IEnumerator Fetch(string baseUrl, string rel, string root, Action<bool> result, string saveAs = null)
        {
            using (var req = UnityWebRequest.Get(baseUrl + rel))
            {
                req.timeout = 10;
                yield return req.SendWebRequest();
                bool ok = Save(req, Path.Combine(root, saveAs ?? rel));   // save first: result may be null
                result?.Invoke(ok);
            }
        }

        const int Parallel = 8;   // requests in flight at once; a CDN serves small files, so the wait is mostly latency

        /// <summary>Downloads the files a batch at a time; a file that fails keeps the copy already on the device.</summary>
        static IEnumerator FetchMany(string baseUrl, List<string> rels, string root)
        {
            var batch = new List<UnityWebRequest>(Parallel);
            for (int i = 0; i < rels.Count; i += Parallel)
            {
                batch.Clear();
                for (int j = i; j < rels.Count && j < i + Parallel; j++)
                {
                    var req = UnityWebRequest.Get(baseUrl + rels[j]);
                    req.timeout = 10;
                    req.SendWebRequest();
                    batch.Add(req);
                }
                while (batch.Exists(r => !r.isDone)) yield return null;
                for (int k = 0; k < batch.Count; k++)
                {
                    Save(batch[k], Path.Combine(root, rels[i + k]));
                    batch[k].Dispose();
                }
            }
        }

        static bool Save(UnityWebRequest req, string path)
        {
            if (req.result != UnityWebRequest.Result.Success) return false;
            var data = req.downloadHandler.data;
            if (data == null || data.Length == 0) return false;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string tmp = path + ".tmp";
                File.WriteAllBytes(tmp, data);
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
                return true;
            }
            catch (IOException) { return false; }
        }
    }
}
