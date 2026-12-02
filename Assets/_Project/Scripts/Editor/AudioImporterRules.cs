using UnityEditor;
using UnityEngine;

namespace VascoRunner.EditorTools
{
    /// <summary>
    /// Configura sozinho os áudios colocados em Assets/_Project/Audio:
    ///   - Music/ (trilhas longas): comprimidas (Vorbis) e carregadas em segundo plano,
    ///     para não travar a abertura da cena nem pesar na memória.
    ///   - Resto (efeitos curtos): descomprimidos ao carregar, para tocar sem atraso.
    /// "Compressed In Memory" funciona no Windows e no WebGL (o WebGL não aceita "Streaming").
    /// </summary>
    public class AudioImporterRules : AssetPostprocessor
    {
        public const string AudioFolder = "Assets/_Project/Audio/";
        private const string MusicFolder = AudioFolder + "Music/";

        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(AudioFolder)) return;

            var importer = (AudioImporter)assetImporter;
            bool isMusic = assetPath.StartsWith(MusicFolder);

            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = isMusic ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = isMusic ? 0.6f : 0.8f;
            importer.defaultSampleSettings = settings;
            importer.loadInBackground = isMusic;
        }
    }
}
