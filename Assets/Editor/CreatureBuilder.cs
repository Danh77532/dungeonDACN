using UnityEditor;
using UnityEngine;
using static CreatureKind;

// Run explicitly with -executeMethod CreatureBuilder.Build. Existing prefabs
// retain their Inspector tuning when the art is rebuilt.
public static class CreatureBuilder
{
    const string Folder="Assets/Prefabs/Creatures/";
    const string Path=Folder+"CreatureArt.asset";
    public static void Build()
    {
        var art=AssetDatabase.LoadAssetAtPath<CreatureArt>(Path);
        if(!art)
        {
            art=ScriptableObject.CreateInstance<CreatureArt>();
            AssetDatabase.CreateAsset(art,Path);
            art.poses=new Sprite[28];
            art.effects=new Sprite[13];
        }
        art.ink=AssetDatabase.LoadAssetAtPath<Material>("Assets/Prefabs/RealmInk.mat");
        if(!art.ink)throw new System.InvalidOperationException("RealmInk missing");
        for(int k=0;k<7;k++)
        for(int f=0;f<4;f++)
        {
            var kind=(CreatureKind)k;
            int size=k<5?64:112;
            Draw(ref art.poses[k*4+f],kind+"_"+f,size,new CreaturePixels(size).Draw(kind,f));
        }
        foreach(CreatureFx icon in System.Enum.GetValues(typeof(CreatureFx)))
            Draw(ref art.effects[(int)icon],icon.ToString(),32,new CreaturePixels(32).Effect(icon));
        EditorUtility.SetDirty(art);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(Path);
        art=AssetDatabase.LoadAssetAtPath<CreatureArt>(Path);
        Make(Thornback,   "01_NhimGai",       1.36f,48,14,2.35f,9,1,.45f,1,8);
        Make(TwinReaper,  "02_SongLiem",      1.00f,64,12,1.85f,9.5f,2,.68f,11,8);
        Make(PlagueCap,   "03_NamDoc",        1.16f,52,3,1.55f,9,3.5f,.75f,7,7);
        Make(IronRoller,  "04_TeTeSat",       1.28f,72,18,2.1f,10,2.1f,.72f,8,13);
        Make(DuskOwl,     "05_CuPhapSu",      1.04f,50,10,2.25f,9,2.2f,.65f,7,7.5f);
        Make(Caldera,     "Boss_01_HoaSon",   2.62f,420,19,1.4f,12,1.85f,.94f,5.4f,8);
        Make(FurnaceDrake,"Boss_02_LongMay",  2.55f,470,16,1.8f,11,1.9f,.86f,7.5f,8);
        Debug.Log("CreatureBuilder complete");

        void Make(CreatureKind kind,string name,float width,int health,int damage,float speed,
            float sight,float cooldown,float warning,float reach,float attackSpeed)
        {
            string path=Folder+name+".prefab";
            if(AssetDatabase.LoadAssetAtPath<GameObject>(path))return;
            var go=new GameObject(name){layer=LayerMask.NameToLayer("Enemy")};
            try
            {
                bool boss=kind==Caldera || kind==FurnaceDrake;
                float height=boss?2.5625f:kind==DuskOwl?1.5625f:1.3125f;
                var rb=go.AddComponent<Rigidbody2D>();
                rb.gravityScale=3;
                rb.mass=boss?12:3;
                rb.freezeRotation=true;
                rb.interpolation=RigidbodyInterpolation2D.Interpolate;
                rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
                var box=go.AddComponent<BoxCollider2D>();
                box.size=new Vector2(width,height);
                box.offset=Vector2.up*height*.5f;
                var hp=new SerializedObject(go.AddComponent<Health>());
                hp.FindProperty("maxHealth").intValue=health;
                hp.ApplyModifiedPropertiesWithoutUndo();
                var ai=go.AddComponent<CreatureEnemy>();
                ai.kind=kind;ai.art=art;ai.maxHealth=health;ai.damage=damage;
                ai.moveSpeed=speed;ai.sight=sight;ai.cooldown=cooldown;
                ai.warning=warning;ai.reach=reach;ai.attackSpeed=attackSpeed;
                ai.visual=Part("Body",art.Pose(kind,0),6,Color.white);
                ai.visual.transform.localPosition=Vector3.up*height*.5f;
                Sprite dot=art.effects[(int)CreatureFx.Dot];
                ai.frame=Part("Border",dot,13,new Color(.09f,.04f,.14f));
                ai.trail=Part("Damage",dot,14,new Color(1,.72f,.24f));
                ai.life=Part("Life",dot,15,new Color(.96f,.14f,.23f));
                ai.emblem=Part("Rage",art.effects[(int)CreatureFx.Ember],16,Color.white);
                ai.emblem.transform.localPosition=new Vector3(-2.03f,height+.55f,0);
                ai.emblem.transform.localScale=Vector3.one*.46f;
                if(!PrefabUtility.SaveAsPrefabAsset(go,path))throw new System.InvalidOperationException(path);
                SpriteRenderer Part(string label,Sprite sprite,int order,Color color)
                {
                    var child=new GameObject(label);
                    child.transform.SetParent(go.transform,false);
                    var sr=child.AddComponent<SpriteRenderer>();
                    sr.sprite=sprite;sr.sharedMaterial=art.ink;sr.sortingOrder=order;
                    sr.color=color;sr.enabled=order==6;
                    return sr;
                }
            }
            finally { Object.DestroyImmediate(go); }
        }
    }

    static void Draw(ref Sprite sprite,string label,int size,Color32[] pixels)
    {
        var tex=sprite?sprite.texture:new Texture2D(size,size,TextureFormat.RGBA32,false)
        { name=label+"_pixels", filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp };
        tex.SetPixels32(pixels);
        tex.Apply(false);
        if(!sprite)
        {
            AssetDatabase.AddObjectToAsset(tex,Path);
            sprite=Sprite.Create(tex,new Rect(0,0,size,size),Vector2.one*.5f,32,0,SpriteMeshType.FullRect);
            sprite.name=label;
            AssetDatabase.AddObjectToAsset(sprite,Path);
        }
        EditorUtility.SetDirty(tex);
        EditorUtility.SetDirty(sprite);
    }
}
