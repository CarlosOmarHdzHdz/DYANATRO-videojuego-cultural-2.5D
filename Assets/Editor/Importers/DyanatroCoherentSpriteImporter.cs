using UnityEditor;
using UnityEngine;
using System.Collections.Generic;

public sealed class DyanatroCoherentSpriteImporter : AssetPostprocessor
{
    public override uint GetVersion()=>3;
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/Sprites/Player/Dyanatro20261029/")
            && !assetPath.StartsWith("Assets/Resources/Sprites/Player/Dyanatro20261103/")
            && !assetPath.StartsWith("Assets/Resources/Sprites/Player/Dyanatro20261103Revision/")
            && !assetPath.StartsWith("Assets/Resources/Sprites/Player/Dyanatro20261105Coherencia/")) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.isReadable = true;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Point;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 2048;
    }

    void OnPostprocessTexture(Texture2D texture)
    {
        if(!assetPath.EndsWith("/Dyanatro20261029/WalkCycle.png"))return;
        // Repair only tiny enclosed alpha pinholes in the clothing. Exterior
        // silhouettes, spaces between limbs and the source PNG remain untouched.
        Color32[] pixels=texture.GetPixels32();bool changed=false;
        for(int row=0;row<5;row++)for(int col=0;col<8;col++)
        {
            var visited=new bool[128*128];var region=new List<int>();
            int originX=col*128,originY=row*128;
            for(int start=0;start<visited.Length;start++)
            {
                int Index(int p)=>(originY+p/128)*texture.width+originX+p%128;
                if(visited[start]||pixels[Index(start)].a!=0)continue;
                region.Clear();region.Add(start);visited[start]=true;bool exterior=false;
                for(int cursor=0;cursor<region.Count;cursor++)
                {
                    int p=region[cursor],x=p%128,y=p/128;
                    if(x==0||x==127||y==0||y==127)exterior=true;
                    foreach(int step in new[]{-1,1,-128,128})
                    {
                        int next=p+step;if(next<0||next>=visited.Length||Mathf.Abs(next%128-x)+Mathf.Abs(next/128-y)!=1)continue;
                        if(!visited[next]&&pixels[Index(next)].a==0){visited[next]=true;region.Add(next);}
                    }
                }
                if(exterior||region.Count>4)continue;
                foreach(int p in region)
                {
                    int x=p%128,y=p/128;
                    if(x<35||x>95||y<38||y>85)continue;
                    foreach(int step in new[]{-1,1,-128,128})
                    {
                        Color32 neighbor=pixels[Index(p+step)];
                        if(neighbor.a==255){pixels[Index(p)]=neighbor;changed=true;break;}
                    }
                }
            }
        }
        if(changed){texture.SetPixels32(pixels);texture.Apply(false,false);}
    }
}
