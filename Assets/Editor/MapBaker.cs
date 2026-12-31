using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

public static partial class MapBaker
{
    const string Campaign="Assets/Scenes/Level_01_GOTY.unity";
    const string Menu="Tools/DungeonDACN/Bake Map/";
    static string PathFor(string name)=>"Assets/Scenes/"+name+".unity";
    static bool Safe()
    {
        if(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling &&
            PrefabStageUtility.GetCurrentPrefabStage()==null &&
            EditorSceneManager.GetSceneManagerSetup().All(s=>!string.IsNullOrEmpty(s.path) &&
            !SceneManager.GetSceneByPath(s.path).isDirty)) return true;
        Debug.LogWarning("Thoat Play va Prefab Mode, luu cac scene truoc khi bake.");
        return false;
    }

    [MenuItem(Menu+"Bake 5 map va chien dich")]
    public static void BakeAll()
    {
        if(!Safe()) return;
        var setup=EditorSceneManager.GetSceneManagerSetup();
        try
        {
            foreach(string path in RealmLayout.Scenes.Select(PathFor).Append(Campaign))
                Bake(EditorSceneManager.OpenScene(path));
        }
        finally { EditorSceneManager.RestoreSceneManagerSetup(setup); }
    }

    [MenuItem(Menu+"Bake scene dang mo")]
    static void Current()
    {
        if(Safe()) Bake(SceneManager.GetActiveScene());
    }

    static void Bake(Scene scene)
    {
        int id=Array.IndexOf(RealmLayout.Scenes,scene.name);
        if(scene.path!=Campaign && (id<0 || scene.path!=PathFor(scene.name)))
        {
            Debug.LogWarning("Chi ho tro 5 map va Level_01_GOTY.");
            return;
        }
        var roots=scene.GetRootGameObjects();
        if(roots.Any(r=>r.GetComponentInChildren<BakedRealm>(true) || r.GetComponentInChildren<BakedFloor>(true)))
        {
            Debug.Log("BAKE SKIP "+scene.name+" da bake, giu nguyen chinh sua.");
            return;
        }
        if(id<0) BakeCampaign(roots.Single(r=>r.name=="GOTY_5_Zones"));
        else BakeRealm(roots.SelectMany(r=>r.GetComponentsInChildren<RealmMap>(true)).Single(),id);
        if(!EditorSceneManager.SaveScene(scene)) throw new Exception("Khong luu duoc "+scene.path);
        Debug.Log("BAKE SAVED "+scene.path);
    }

    static Transform Node(Transform parent,string name,float x=0,float y=0)
    {
        var t=new GameObject(name).transform;
        t.SetParent(parent,false);
        t.position=new Vector3(x,y);
        return t;
    }

    static BoxCollider2D Box(Transform t,float width,float height,float offset=0)
    {
        t.gameObject.layer=LayerMask.NameToLayer("Ground");
        var c=t.gameObject.AddComponent<BoxCollider2D>();
        c.size=new Vector2(width,height);
        c.offset=new Vector2(0,offset);
        return c;
    }

    static GameObject Put(Transform folder,GameObject source,float x,float y,bool active=true)
    {
        var go=EditorUtility.IsPersistent(source)
            ? (GameObject)PrefabUtility.InstantiatePrefab(source,folder)
            : Object.Instantiate(source,folder);
        go.name=source.name;
        go.transform.position=new Vector3(x,y);
        go.SetActive(active);
        if(PrefabUtility.IsPartOfPrefabInstance(go))
        {
            PrefabUtility.RecordPrefabInstancePropertyModifications(go);
            PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
        }
        return go;
    }

    static void BakeRealm(RealmMap owner,int id)
    {
        var layout=new RealmLayout(id,77532);
        owner.enabled=false;
        var root=Node(owner.transform,"Map - "+RealmLayout.Titles[id]);
        var data=root.gameObject.AddComponent<BakedRealm>();
        data.firstWing=layout.order[0];
        var layers=Node(root,"01 - Phong canh");
        data.terrain=Node(root,"02 - San va buc");
        var doors=Node(root,"03 - Cua va phong an");
        var props=Node(root,"04 - Ruong va den");
        var traps=Node(root,"05 - Bay");
        data.hazards=Node(traps,"Gai");
        var patrol=Node(root,"06 - Tuan tra");
        var rooms=new[]{Node(root,"07 - Dau truong 1"),Node(root,"08 - Dau truong 2")};
        data.gates=new BoxCollider2D[4];
        data.seals=new Transform[4];
        data.checkpoints=new Transform[2];
        data.rewards=new GameObject[4];
        var shrine=owner.transform.Find("Checkpoint_02");
        data.checkpoints[0]=shrine;
        data.checkpoints[1]=Put(props,shrine.gameObject,134,.6f).transform;
        data.checkpoints[1].name="Checkpoint cuoi";
        owner.boss.transform.position=new Vector3(151,1);
        if(PrefabUtility.IsPartOfPrefabInstance(owner.boss))
            PrefabUtility.RecordPrefabInstancePropertyModifications(owner.boss.transform);

        var art=new RealmArt(owner.transform,layout,owner.unlit,null,true);
        try
        {
            var atlas=new MapSpriteBake(art,owner.gameObject.scene.name);
            Transform Layer(Transform src)
            {
                var t=Node(layers,src.name);
                atlas.Copy(src.GetComponent<SpriteRenderer>(),t);
                return t;
            }
            data.sky=Layer(art.SkyLayer);
            data.middle=Layer(art.MiddleLayer);
            data.foreground=Layer(art.ForegroundLayer);
            data.wheels=art.Wheels.Select(w=>atlas.Copy(w,data.middle)).ToArray();
            data.streams=art.Streams.Select(s=>{
                var line=atlas.Copy(s.line.GetComponent<SpriteRenderer>(),data.middle).transform;
                line.localPosition=new Vector3(s.x/16f,s.y/16f);
                return new BakedRealm.Stream{line=line,length=s.length};
            }).ToArray();
            var lights=Node(layers,"Anh sang");
            data.lamps=art.Lamps.Select(l=>atlas.Copy(l,l.transform.parent==owner.transform ? lights : data.middle)).ToArray();
            int station=0,door=0,seal=0;
            foreach(var p in art.pieces)
            {
                Transform anchor;
                switch(p.kind)
                {
                    case "Ground":
                    case "OneWay":
                        bool deck=p.kind=="OneWay";
                        anchor=Node(data.terrain,p.kind+" "+p.x,p.x+p.width*.5f,p.y);
                        float h=deck?.32f:p.y+17;
                        var box=Box(anchor,p.width,h,-h/2);
                        if(deck)
                        {
                            var effect=anchor.gameObject.AddComponent<PlatformEffector2D>();
                            effect.surfaceArc=160;
                            effect.useOneWay=box.usedByEffector=true;
                        }
                        break;
                    case "Station":
                        anchor=data.checkpoints[station++];
                        break;
                    case "Gate":
                        anchor=Node(doors,"Cua "+(door+1),p.x);
                        data.gates[door++]=Box(anchor,.65f,24,11);
                        break;
                    case "Seal":
                        anchor=Node(doors,"An "+(seal+1),p.x,p.y+1.2f);
                        data.seals[seal++]=anchor;
                        break;
                    case "Exit": data.exit=anchor=Node(doors,"Cong ve RestRoom",p.x); break;
                    default: anchor=Node(layers,p.kind,p.x,p.y); break;
                }
                atlas.Copy(p.image,anchor);
            }
        }
        finally { art.Dispose(); }

        Box(Node(root,"Bien trai",-.5f,5),1,50);
        Box(Node(root,"Bien phai",RealmLayout.Width+.5f,5),1,50);
        foreach(var p in layout.chests) Put(props,owner.chest,p.x,p.y+.51f);
        foreach(var p in layout.spikes) Put(data.hazards,owner.spikes,p.x+.5f,p.y+.5f);
        foreach(var p in layout.swings) Put(traps,owner.pendulum,p.x,p.y+5);
        foreach(var d in layout.devices)
        {
            var m=Node(traps,d.type.ToString(),d.x,d.y).gameObject.AddComponent<RealmMachine>();
            m.type=d.type; m.size=d.size;
        }
        void Guard(int a,int b,int y,bool archer,bool elite=false,int wing=-1,int wave=1)
        {
            var unit=Put(wing<0?patrol:rooms[wing],archer?owner.bow:owner.sword,(a+b)*.5f,y+.53f,wing<0);
            var g=unit.AddComponent<RealmGuard>();
            g.wing=wing; g.wave=wave; g.radius=(b-a)*.5f; g.elite=elite;
            if(wing>=0) unit.name="Dot "+wave+" - "+unit.name;
            PrefabUtility.RecordPrefabInstancePropertyModifications(unit);
        }
        foreach(var p in layout.patrols) Guard(p.left,p.right,p.y,p.archer);
        for(int i=0;i<2;i++)
        {
            int a=RealmLayout.Gates[i],b=RealmLayout.Ends[i];
            data.rewards[i]=Put(rooms[i],owner.chest,a-3,.52f,false);
            if(i==1 && id==4) continue;
            data.rewards[i+2]=Put(rooms[i],owner.chest,b-2,.51f,false);
            for(int w=1;w<=RealmMap.WaveCount(id,i);w++)
            {
                Guard(b-9,b-3,0,false,w>1 || id>=2 || i==1,i,w);
                if(id+i>0) Guard(b-6,b-4,3,true,false,i,w);
                if((id==4 || i==1 && id>=2) && w==1) Guard(a+7,b-7,0,false,false,i,w);
            }
        }
        if(!data.Valid) throw new Exception("Thieu du lieu "+root.name);
        owner.enabled=true;
    }
}
