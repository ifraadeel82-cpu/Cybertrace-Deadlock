using UnityEditor;
using UnityEngine;

namespace Cybertrace.EditorTools
{
    /// <summary>
    /// Runs automatically whenever Unity imports a texture under Assets/Art/Textures or a sound
    /// under Assets/Audio, and sets the right import options so nobody has to tick boxes.
    /// Textures (from the Poly Haven file name):
    ///   *_diff_*            colour (sRGB)
    ///   *_nor_gl_*          normal map (OpenGL style, which is what Unity expects)
    ///   *_rough_*, *_ao_*   data (linear, not sRGB)
    ///   *_smoothness_*      data with alpha (made by Make Material from the roughness map)
    ///   HDRI/*.hdr          sky panorama (no mipmaps, wraps sideways)
    /// Audio (from the folder):
    ///   Audio/Ambience/, Audio/Music/  long loops: streamed from disk, Vorbis (small, low memory)
    ///   Audio/Voice/  character lines: compressed in memory, Vorbis
    ///   Audio/UI, Audio/SFX short sounds: decompressed on load (no delay when they play)
    /// (Course concept: an AssetPostprocessor is an editor callback in the import pipeline.)
    /// </summary>
    public class AssetImportRules : AssetPostprocessor
    {
        public const string TextureRoot = "Assets/Art/Textures/";
        public const string AudioRoot = "Assets/Audio/";

        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(AudioRoot) || !assetImporter.importSettingsMissing) return;
            ApplyAudioSettings((AudioImporter)assetImporter, assetPath);
        }

        /// <summary>Also called by the Environment Assets installer to enforce the settings.</summary>
        public static void ApplyAudioSettings(AudioImporter importer, string path)
        {
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            if (path.StartsWith(AudioRoot + "Ambience/") || path.StartsWith(AudioRoot + "Music/"))
            {
                settings.loadType = AudioClipLoadType.Streaming;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = 0.6f;
                importer.loadInBackground = true;
            }
            else if (path.StartsWith(AudioRoot + "Voice/"))
            {
                // Spoken lines: a few seconds each, kept compressed in memory (small on Android).
                settings.loadType = AudioClipLoadType.CompressedInMemory;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = 0.7f;
                importer.loadInBackground = true;
            }
            else
            {
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.ADPCM;
                importer.loadInBackground = false;
            }
            importer.forceToMono = false;
            importer.defaultSampleSettings = settings;
        }

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(TextureRoot)) return;
            TextureImporter importer = (TextureImporter)assetImporter;
            string file = System.IO.Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();

            if (assetPath.ToLowerInvariant().EndsWith(".hdr") || assetPath.ToLowerInvariant().EndsWith(".exr"))
            {
                importer.textureType = TextureImporterType.Default;
                importer.textureShape = TextureImporterShape.Texture2D;
                importer.mipmapEnabled = false;          // mipmaps cause a seam line on panoramic skies
                importer.wrapModeU = TextureWrapMode.Repeat;
                importer.wrapModeV = TextureWrapMode.Clamp;
                importer.maxTextureSize = 2048;
                importer.textureCompression = TextureImporterCompression.CompressedHQ; // BC6H on PC
                return;
            }

            // Only touch first imports, so later manual changes in the Inspector are kept.
            if (!importer.importSettingsMissing) return;

            importer.maxTextureSize = 2048;
            importer.mipmapEnabled = true;
            importer.anisoLevel = 8;                     // floors stay sharp at grazing angles
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;

            // Poly Haven names end with the map type, e.g. marble_01_rough_2k.
            string[] parts = file.Split('_');

            if (Has(parts, "nor") || Has(parts, "normal"))
            {
                importer.textureType = TextureImporterType.NormalMap;
            }
            else if (Has(parts, "smoothness"))
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = false;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = false;
            }
            else if (Has(parts, "rough") || Has(parts, "ao") || Has(parts, "disp") || Has(parts, "arm") || Has(parts, "metal"))
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = false;
            }
            else
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
            }
        }

        private static bool Has(string[] parts, string token) => System.Array.IndexOf(parts, token) >= 0;
    }
}
