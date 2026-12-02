using UnityEditor;
using UnityEngine;

namespace VascoRunner.EditorTools
{
    /// <summary>
    /// Configura sozinho qualquer imagem colocada em Assets/_Project/Art como pixel art:
    ///   - Sprite (pronta para UI);
    ///   - Filter Mode "Point": sem borrão ao ampliar (pixel continua quadradinho);
    ///   - sem compressão e sem mipmaps: cores exatas, sem artefatos.
    /// Assim o pessoal da arte só arrasta o PNG para a pasta e ele já entra certo.
    /// </summary>
    public class PixelArtImporter : AssetPostprocessor
    {
        public const string ArtFolder = "Assets/_Project/Art/";
        private const int MaxSize = 8192;

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtFolder)) return;

            var importer = (TextureImporter)assetImporter;
            Apply(importer);
        }

        /// <summary>Aplica as configurações de pixel art. Retorna true se algo mudou.</summary>
        public static bool Apply(TextureImporter importer)
        {
            bool changed =
                importer.textureType != TextureImporterType.Sprite ||
                importer.filterMode != FilterMode.Point ||
                importer.textureCompression != TextureImporterCompression.Uncompressed ||
                importer.mipmapEnabled ||
                importer.maxTextureSize < MaxSize;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            // Faixas de animação podem ser largas (oceano: 24 quadros × 96 px = 2304 px).
            // O padrão da Unity (2048) reduziria a imagem e estragaria os pixels.
            importer.maxTextureSize = Mathf.Max(importer.maxTextureSize, MaxSize);
            return changed;
        }
    }
}
