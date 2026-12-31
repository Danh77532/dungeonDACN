using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Nen lon dung PNG rieng, cac manh nho dung chung mot atlas khong nen mat net.
internal sealed class MapSpriteBake
{
    readonly string folder;
    readonly Dictionary<Sprite,Sprite> sprites=new();
    internal MapSpriteBake(RealmArt art,string scene)
    {
        string root="Assets/BakedMaps";
        if(!AssetDatabase.IsValidFolder(root)) AssetDatabase.CreateFolder("Assets","BakedMaps");
        folder=AssetDatabase.GenerateUniqueAssetPath(root+"/"+scene);
        AssetDatabase.CreateFolder(root,Path.GetFileName(folder));
        Layer(art.SkyLayer,"Sky");
        Layer(art.MiddleLayer,"Landmarks");
        Layer(art.ForegroundLayer,"Foreground");
        var list=art.pieces.Select(p=>p.image.sprite)
            .Concat(art.Lamps.Select(l=>l.sprite)).Concat(art.Wheels.Select(w=>w.sprite))
            .Concat(art.Streams.Select(s=>s.line.GetComponent<SpriteRenderer>().sprite)).Distinct().ToArray();
        var atlas=new Texture2D(4,4,TextureFormat.RGBA32,false);
        try
        {
            var rects=atlas.PackTextures(list.Select(s=>s.texture).ToArray(),4,4096);
            Import(atlas,"Terrain",list,rects.Select(r=>new Rect(Mathf.Round(r.x*atlas.width),Mathf.Round(r.y*atlas.height),
                Mathf.Round(r.width*atlas.width),Mathf.Round(r.height*atlas.height))).ToArray());
        }
        finally { Object.DestroyImmediate(atlas); }

    }
    void Import(Texture2D tex,string name,Sprite[] source,Rect[] bounds)
    {
        var path=folder+"/"+name+".png";
        File.WriteAllBytes(path,tex.EncodeToPNG());
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var config=(TextureImporter)AssetImporter.GetAtPath(path);
        config.textureType=TextureImporterType.Sprite;
        var settings=new TextureImporterSettings();
        config.ReadTextureSettings(settings);
        settings.spriteMeshType=SpriteMeshType.FullRect;
        settings.spriteGenerateFallbackPhysicsShape=false;
        config.SetTextureSettings(settings);
        config.spriteImportMode=SpriteImportMode.Multiple;
        config.spritePixelsPerUnit=16;
        config.npotScale=TextureImporterNPOTScale.None;
        config.maxTextureSize=4096;
        config.textureCompression=TextureImporterCompression.Uncompressed;
        config.filterMode=FilterMode.Point;
        config.wrapMode=TextureWrapMode.Clamp;
        config.mipmapEnabled=false;
        var factory=new SpriteDataProviderFactories();
        factory.Init();
        var provider=factory.GetSpriteEditorDataProviderFromObject(config);
        provider.InitSpriteEditorDataProvider();
        var frames=new SpriteRect[source.Length];
        for(int i=0;i<source.Length;i++)
        {
            var src=source[i];
            if(src.rect.size!=bounds[i].size) throw new System.Exception("Atlas khong du cho");
            frames[i]=new SpriteRect{
                name=name+"_"+i, spriteID=GUID.Generate(), rect=bounds[i],
                alignment=SpriteAlignment.Custom,pivot=src.pivot/src.rect.size
            };
        }
        provider.SetSpriteRects(frames);
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(
            frames.Select(f=>new SpriteNameFileIdPair(f.name,f.spriteID)).ToList());
        provider.Apply();
        config.SaveAndReimport();
        var imported=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s=>s.name);
        for(int i=0;i<source.Length;i++) sprites.Add(source[i],imported[frames[i].name]);
    }

    void Layer(Transform t,string key)
    {
        var src=t.GetComponent<SpriteRenderer>().sprite;
        Import(src.texture,key,new[]{src},new[]{src.rect});
    }
    internal SpriteRenderer Copy(SpriteRenderer src,Transform parent)
    {
        var dst=new GameObject(src.name).AddComponent<SpriteRenderer>();
        dst.transform.SetParent(parent,false);
        dst.transform.position=src.transform.position;
        dst.transform.localScale=src.transform.localScale;
        dst.sprite=sprites[src.sprite];
        dst.sharedMaterial=src.sharedMaterial;
        dst.sortingOrder=src.sortingOrder;
        dst.color=src.color;
        return dst;
    }
}
