using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace EndlessHallway.EditorTools
{
    /// <summary>
    /// Fixed import settings for the downloaded horror audio under Assets/HorrorAssets/Audio.
    /// Short stingers decompress on load so they fire on the same frame as their visual;
    /// mid-length clips stay compressed in memory; long beds and loops stream.
    /// Channel layout is decided when the game copy is made (mono for 3D sources), so it is not forced here.
    /// Settings are chosen in OnPreprocessAudio (from the WAV header) so every import is deterministic.
    /// </summary>
    public sealed class HorrorAudioImportPostprocessor : AssetPostprocessor
    {
        public const string Root = "Assets/HorrorAssets/Audio/";
        public const float StreamAboveSeconds = 20f;
        public const float DecompressBelowSeconds = 5f;

        // Bump when the rules below change, so Unity does not reuse cached imports made by older rules.
        public override uint GetVersion() => 2;

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Root, StringComparison.Ordinal)) return;
            var importer = (AudioImporter)assetImporter;
            // Only write values that differ: rewriting identical settings during import
            // makes Unity report "inconsistent result" for the asset.
            if (importer.loadInBackground) importer.loadInBackground = false;
            if (importer.ambisonic) importer.ambisonic = false;

            float seconds = ReadWavSeconds(assetPath);
            var current = importer.defaultSampleSettings;
            var s = current;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            if (seconds > StreamAboveSeconds)
            {
                s.loadType = AudioClipLoadType.Streaming;
                s.quality = 0.6f;
                s.preloadAudioData = false;
            }
            else if (seconds >= 0f && seconds < DecompressBelowSeconds)
            {
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                s.quality = 0.8f;
                s.preloadAudioData = true;
            }
            else
            {
                s.loadType = AudioClipLoadType.CompressedInMemory;
                s.quality = 0.7f;
                s.preloadAudioData = true;
            }
            if (s.loadType != current.loadType || s.compressionFormat != current.compressionFormat
                || !Mathf.Approximately(s.quality, current.quality) || s.preloadAudioData != current.preloadAudioData)
                importer.defaultSampleSettings = s;
        }

        /// <summary>Duration of a PCM WAV from its header, or -1 when it can't be read.</summary>
        public static float ReadWavSeconds(string path)
        {
            try
            {
                using (var br = new BinaryReader(File.OpenRead(path)))
                {
                    if (new string(br.ReadChars(4)) != "RIFF") return -1f;
                    br.ReadInt32();
                    if (new string(br.ReadChars(4)) != "WAVE") return -1f;
                    int byteRate = 0;
                    while (br.BaseStream.Position + 8 <= br.BaseStream.Length)
                    {
                        string id = new string(br.ReadChars(4));
                        int size = br.ReadInt32();
                        if (id == "fmt ")
                        {
                            br.ReadInt16(); br.ReadInt16(); br.ReadInt32();
                            byteRate = br.ReadInt32();
                            br.BaseStream.Position += size - 12;
                        }
                        else if (id == "data")
                        {
                            return byteRate > 0 ? size / (float)byteRate : -1f;
                        }
                        else br.BaseStream.Position += size + (size & 1);
                    }
                }
            }
            catch (Exception) { }
            return -1f;
        }

        [MenuItem("Endless Hallway/Horror/Reimport Horror Audio")]
        static void ReimportAll()
        {
            AssetDatabase.ImportAsset(Root.TrimEnd('/'), ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
        }
    }
}
