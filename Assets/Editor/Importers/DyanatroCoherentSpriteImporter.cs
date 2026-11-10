using UnityEditor;

public sealed class DyanatroCoherentSpriteImporter : AssetPostprocessor
{
    public override uint GetVersion()=>5;
    void OnPreprocessTexture()
    {
        bool attack = assetPath.StartsWith("Assets/Resources/Sprites/Player/Dyanatro20261109Attacks/");
        if (!attack && !assetPath.StartsWith("Assets/Resources/Sprites/Player/Dyanatro20261105Coherencia/")) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.isReadable = true;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.filterMode = UnityEngine.FilterMode.Point;
        importer.wrapMode = UnityEngine.TextureWrapMode.Clamp;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = attack ? 4096 : 2048;
    }

}
