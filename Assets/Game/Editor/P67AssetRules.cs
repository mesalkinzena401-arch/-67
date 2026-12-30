using UnityEditor;
using UnityEngine;

namespace P67.EditorTools
{
    /// <summary>Правила импорта для папки Assets/Game.</summary>
    public class P67AssetRules : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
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
