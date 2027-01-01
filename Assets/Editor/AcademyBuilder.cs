using UnityEditor;
using UnityEngine;
using static CreatureKind;

public static class AcademyBuilder
{
    public const string Folder="Assets/Prefabs/Creatures/HocVien/";
    const string Path=Folder+"HocVien.asset";

    [MenuItem("Tools/DungeonDACN/Quai hoc vien/Tao prefab con thieu")]
    public static void Build()
    {
        var source=AssetDatabase.LoadAssetAtPath<CreatureArt>("Assets/Prefabs/Creatures/CreatureArt.asset");
        if(!source || !source.ink)throw new System.InvalidOperationException("Thieu CreatureArt hoac RealmInk");
        if(!AssetDatabase.IsValidFolder(Folder.TrimEnd('/')))
            AssetDatabase.CreateFolder("Assets/Prefabs/Creatures","HocVien");
        var art=AssetDatabase.LoadAssetAtPath<CreatureArt>(Path);
        if(!art)
        {
            art=ScriptableObject.CreateInstance<CreatureArt>();
            AssetDatabase.CreateAsset(art,Path);
        }
        art.ink=source.ink;
        art.effects=source.effects;
        System.Array.Resize(ref art.poses,((int)Eclipse+1)*4);
        source.poses.CopyTo(art.poses,0);
        for(int k=(int)Pike;k<=(int)Eclipse;k++)
        for(int frame=0;frame<4;frame++)
        {
            var kind=(CreatureKind)k;
            int size=CreatureEnemy.IsBoss(kind)?112:64;
            var pixels=new CreaturePixels(size).Academy(kind,frame);
            CreatureBuilder.Draw(ref art.poses[4*k+frame],kind+"_"+frame,size,pixels,Path);
        }
        EditorUtility.SetDirty(art);
        AssetDatabase.SaveAssetIfDirty(art);
        AssetDatabase.ImportAsset(Path);
        art=AssetDatabase.LoadAssetAtPath<CreatureArt>(Path);
        // Giu nguyen cac thong so da chinh tay tren prefab co san.
        CreatureBuilder.Make(art,Folder,Pike,"06_ThuongVe",0.9f,63,14,2.8f,9f,1.55f,0.56f,3.1f,8f);
        CreatureBuilder.Make(art,Folder,AshBow,"07_CungTro",0.82f,44,9,1.8f,11f,2f,0.61f,11f,11f);
        CreatureBuilder.Make(art,Folder,Bell,"08_ChuongDong",1.18f,84,15,1.45f,8f,2.3f,0.75f,7f,6f);
        CreatureBuilder.Make(art,Folder,Grimoire,"09_SachCam",0.96f,49,13,1.5f,10f,2.3f,0.85f,9f,8f);
        CreatureBuilder.Make(art,Folder,Duelist,"10_SongDao",0.88f,65,12,3.4f,8f,1.55f,0.48f,2.15f,8f);
        CreatureBuilder.Make(art,Folder,Jailer,"11_NgucTot",1.02f,86,16,1.8f,9f,2.65f,0.83f,6f,8f);
        CreatureBuilder.Make(art,Folder,Firepot,"12_DenLua",0.9f,47,12,1.6f,10f,2.8f,0.6f,9f,8f);
        CreatureBuilder.Make(art,Folder,Mantis,"13_BoNgua",1f,60,15,2.5f,9f,1.82f,0.57f,5.5f,11f);
        CreatureBuilder.Make(art,Folder,Scarab,"14_BoNgoc",1.13f,59,9,1.95f,9f,2.2f,0.67f,9f,7f);
        CreatureBuilder.Make(art,Folder,Prism,"15_LangKinh",0.84f,51,17,1.4f,12f,2.5f,1.02f,12f,8f);
        CreatureBuilder.Make(art,Folder,BriarKing,"Boss_03_LocVuong",2.02f,450,19,2.42f,13f,1.42f,0.82f,8f,10f);
        CreatureBuilder.Make(art,Folder,MoonMoth,"Boss_04_NgaiTrang",1.86f,410,14,2.1f,13f,1.58f,0.86f,12f,7f);
        CreatureBuilder.Make(art,Folder,Forge,"Boss_05_ThoRenKhongLo",2.34f,565,22,1.9f,12f,1.72f,0.97f,9f,7f);
        CreatureBuilder.Make(art,Folder,Clock,"Boss_06_ThoDongHo",1.72f,485,17,2.6f,14f,1.42f,0.77f,10f,12f);
        CreatureBuilder.Make(art,Folder,Eclipse,"Boss_07_HieuTruongHacNguyet",1.94f,635,18,2.25f,15f,1.52f,0.92f,14f,8f);
    }
}
