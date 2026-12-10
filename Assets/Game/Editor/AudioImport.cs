using UnityEditor;
using UnityEngine;

namespace KraftForm.EditorTools
{
    /// <summary>
    /// Import rules for Assets/Game/Audio (2026-12-10): sound cues (sfx_*) decompress on load as mono, short and played
    /// at once; music (music_*) streams from disk, so the 2-3 minute track never sits decoded in memory.
    /// </summary>
    public sealed class AudioImport : AssetPostprocessor
    {
        public const string Folder = "Assets/Game/Audio";
        public const string MusicPath = Folder + "/music_hot_springs_town.ogg";

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Folder + "/")) return;
            var imp = (AudioImporter)assetImporter;
            string file = System.IO.Path.GetFileName(assetPath);
            var s = imp.defaultSampleSettings;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            if (file.StartsWith("music_"))
            {
                s.loadType = AudioClipLoadType.Streaming;
                s.quality = 0.6f;
                imp.forceToMono = false;
                imp.loadInBackground = true;
            }
            else if (file.StartsWith("sfx_"))
            {
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                s.quality = 0.7f;
                imp.forceToMono = true;
                imp.loadInBackground = false;
            }
            else return;
            imp.defaultSampleSettings = s;
        }

        /// <summary>The clip of one cue, Assets/Game/Audio/sfx_&lt;name&gt;.ogg.</summary>
        public static AudioClip Cue(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(Folder + "/sfx_" + name + ".ogg");
    }
}
