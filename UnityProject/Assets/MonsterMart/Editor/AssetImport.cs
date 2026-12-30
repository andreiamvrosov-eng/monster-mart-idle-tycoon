using UnityEditor;
using UnityEngine;

namespace MonsterMart.EditorTools
{
    /// <summary>
    /// Правила импорта картинок и звуков игры. Настраивать файлы вручную не нужно:
    /// положите новый файл в папку Resources, и он получит правильные параметры.
    /// </summary>
    internal sealed class AssetImport : AssetPostprocessor
    {
        private const string Root = "Assets/MonsterMart/";

        /// <summary>Увеличьте число после изменения правил: Unity переимпортирует файлы сама.</summary>
        public override uint GetVersion() { return 3; }

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root)) return;
            var t = (TextureImporter)assetImporter;
            bool inGame = assetPath.StartsWith(Root + "Resources/"), font = assetPath.Contains("/Fonts/");
            t.textureType = TextureImporterType.Default;
            t.npotScale = TextureImporterNPOTScale.None;
            t.isReadable = false;
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = inGame ? FilterMode.Trilinear : FilterMode.Bilinear;
            t.mipmapEnabled = inGame;
            t.sRGBTexture = !font;
            t.alphaSource = font ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput;
            t.alphaIsTransparency = !font;
            t.textureCompression = TextureImporterCompression.Uncompressed;
            t.maxTextureSize = 4096;
            if (font) Force(t, TextureImporterFormat.R8);
            else if (assetPath.EndsWith("/icons.png") || assetPath.EndsWith("/fx.png")) Force(t, TextureImporterFormat.ASTC_4x4);
        }

        private static void Force(TextureImporter importer, TextureImporterFormat format)
        {
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "Android",
                overridden = true,
                maxTextureSize = 4096,
                format = format,
                compressionQuality = 100
            });
        }

        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Root)) return;
            var a = (AudioImporter)assetImporter;
            // Музыка и шум улицы читаются с диска по мере игры, короткие звуки лежат в памяти распакованными.
            bool stream = assetPath.EndsWith(".ogg");
            a.forceToMono = false;
            a.loadInBackground = stream;
            AudioImporterSampleSettings s = a.defaultSampleSettings;
            s.loadType = stream ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = stream ? 0.65f : 0.85f;
            s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            s.preloadAudioData = !stream;
            a.defaultSampleSettings = s;
        }
    }
}
