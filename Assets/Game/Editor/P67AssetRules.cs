using UnityEditor;
using UnityEngine;

namespace P67.EditorTools
{
    /// <summary>Правила импорта для папки Assets/Game.</summary>
    public class P67AssetRules : AssetPostprocessor
    {
        // При смене числа Unity сама заново импортирует текстуры
        public override uint GetVersion() => 2;

        void OnPreprocessTexture()
        {
            if (assetPath.StartsWith("Assets/Game/Textures/") || assetPath.StartsWith("Assets/Characters/"))
            {
                // Сильное сжатие на диске: игра весит в несколько раз меньше, разрешение то же
                var c = (TextureImporter)assetImporter;
                c.textureCompression = TextureImporterCompression.Compressed;
                c.crunchedCompression = true;
                c.compressionQuality = 80;
            }
            if (!assetPath.StartsWith("Assets/Game/Textures/")) return;
            var t = (TextureImporter)assetImporter;
            t.wrapMode = TextureWrapMode.Repeat;
            t.anisoLevel = 4;
            if (assetPath.EndsWith("_N.png")) { t.textureType = TextureImporterType.NormalMap; return; }
            if (assetPath.Contains("GrassTuft") || assetPath.Contains("Twigs") || assetPath.Contains("Fern") || assetPath.Contains("/Bush") || assetPath.Contains("Blood") || assetPath.Contains("Hands") || assetPath.Contains("Papers") || assetPath.Contains("Cobweb") || assetPath.Contains("PineBranch") || assetPath.Contains("Writing"))
            {
                t.alphaIsTransparency = true;
                t.mipMapsPreserveCoverage = true;
                t.alphaTestReferenceValue = 0.4f;
                t.wrapMode = TextureWrapMode.Clamp;
            }
        }

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/Game/Models/")) return;
            var m = (ModelImporter)assetImporter;
            m.importAnimation = false;
            m.animationType = ModelImporterAnimationType.None;
            m.isReadable = true;
        }
    }
}
