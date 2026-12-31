using UnityEngine;
using DungeonDACN.Networking;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public sealed class RestHall : MonoBehaviour
{
    public static bool Active {get; private set;}
    public static int Power {get; internal set;}
    DungeonRun map;
    PlayerInventory bag;
    Health hp;
    Texture2D room,witch;
    float x,until;
    PlayerInputReader reader;
    P2PNetworkManager Net => P2PNetworkManager.Instance;
    bool Online => Net && Net.IsOnline;
    bool walking,left,wasEnabled;
    string message;
    readonly List<Canvas> hidden=new();
    internal int ClosedFrame {get;private set;}=-1;
    int opened;
    internal static int Price => 15 + Power * 10;

    internal static string UpgradeStaff(PlayerInventory wallet)
    {
        if (Power >= 10) return "Trượng đã đạt cấp tối đa";
        if (!wallet || !wallet.SpendCoins(Price)) return "Không đủ vàng";
        Power++;
        return "Đã nâng trượng   +3 sát thương";
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetState(){ Active=false; Power=0; }

    void Awake()
    {
        map=GetComponent<DungeonRun>();
        if (!map || !map.hero) return;
        reader=map.hero.GetComponent<PlayerInputReader>();
        bag=map.hero.GetComponent<PlayerInventory>();
        hp=map.hero.GetComponent<Health>();
        room=Resources.Load<Texture2D>("AcademyHall");
        witch=Resources.Load<Texture2D>("Player/witch_run");
    }

    internal void Open()
    {
        if(Active || !room || !witch || !reader || !hp || !bag) return;
        Active=true;
        opened=Time.frameCount;
        foreach(var canvas in FindObjectsByType<Canvas>())
        {
            if(canvas.GetComponent<DungeonDACN.UI.PauseMenuUI>()) continue;
            if(!canvas.enabled || !canvas.isRootCanvas || canvas.renderMode==RenderMode.WorldSpace) continue;
            hidden.Add(canvas);
            canvas.enabled=false;
        }
        GameplayClock.Refresh();
        if (Online) Net.HallChanged();
        x=.17f;
        left=walking=false;
        until=0;
        wasEnabled=reader.enabled;
        reader.enabled=false;
    }

    internal void Close()
    {
        if (!Active) return;
        DungeonDACN.Inventory.GridInventoryUI.Instance?.SetOpen(false);
        ClosedFrame=Time.frameCount;
        Active=false;
        RestoreCanvas();
        if (Online) Net.HallChanged();
        GameplayClock.Refresh();
        if (reader) reader.enabled=wasEnabled;
    }

    void RestoreCanvas()
    {
        foreach(var canvas in hidden) if(canvas) canvas.enabled=true;
        hidden.Clear();
    }

    void OnDestroy(){ RestoreCanvas(); Active=false; GameplayClock.Refresh(); }
    void Notify(string text){message=text;until=Time.unscaledTime+1.6f;}

    void HealAtSpring()
    {
        hp.Heal(hp.Max);
        PlayerPotions.Refill(hp);

        Notify("Đã hồi đầy máu");
    }

    static int Station(float pos)=>pos<.205f ? 0 : pos<.41f ? 1 : pos>.795f ? 3 : pos>.56f ? 2 : -1;
    internal void Use(float pos)
    {
        if(!Active || DungeonDACN.Inventory.GridInventoryUI.BlocksInput) return;
        switch(Station(pos))
        {
            case 0:
                if (!Online || Net.IsHost) Close();
                else Notify("Chủ phòng điều khiển cổng trở lại");
                break;
            case 1:
                Notify(UpgradeStaff(bag));
                break;
            case 2: HealAtSpring(); break;
            case 3:
                if (Online) Net.SetReady(!Net.LocalReady);
                else { Close(); map.Advance(); }
                break;
        }
    }

    void Update()
    {
        if (GameManager.Instance?.IsPausedOrEnded == true) return;
        var k=Keyboard.current;
        if(k==null) return;
        if(!Active || DungeonDACN.Inventory.GridInventoryUI.BlocksInput) return;
        if(Time.frameCount==opened) return;
        int dir=(k.dKey.isPressed || k.rightArrowKey.isPressed?1:0)-(k.aKey.isPressed || k.leftArrowKey.isPressed?1:0);
        walking=dir!=0;
        if(walking) left=dir<0;
        x=Mathf.Clamp(x+dir*.36f*Time.unscaledDeltaTime,.085f,.92f);
        if(PlayerInputReader.TryInteract(true)) Use(x);
    }

    void OnGUI()
    {
        if(!Active || !room || !witch || GameManager.Instance?.IsPausedOrEnded == true) return;
        if(Event.current.type!=EventType.Repaint) return;
        GUI.depth=-100;
        GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.blackTexture);
        float w=Mathf.Min(Screen.width,Screen.height*16f/9), h=w*9/16;
        GUI.BeginGroup(new Rect((Screen.width-w)/2,(Screen.height-h)/2,w,h));
        GUI.DrawTexture(new Rect(0,0,w,h),room);
        int col=walking?(int)(Time.unscaledTime*10)%9:2;
        float size=h*.24f;
        GUI.DrawTextureWithTexCoords(new Rect(w*x-size/2,h*.778f-size,size,size),witch,
            new Rect((col+(left?1:0))/9f,walking?1f/3:2f/3,(left?-1:1)/9f,1f/3));
        var style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,fontSize=Mathf.Max(10,(int)(h*.032f))};
        style.normal.textColor=new Color(1,.86f,.53f);
        for(int i=1;i<=DungeonRun.Floor;i++) GUI.Label(new Rect(w*(.405f+i*.048f)-h*.03f,h*.045f,h*.06f,h*.06f),"✦",style);
        GUI.Label(new Rect(0,h*.77f,w,h*.06f),$"Tầng {DungeonRun.Floor+1}/5     •     {bag.Coins} vàng     •     Trượng +{Power}     •     HP {hp.Current}/{hp.Max}",style);
        string prompt=Station(x) switch{
            0=>"E   Trở lại tầng vừa qua",
            1=>Power==10?"Trượng tối đa":$"E   Nâng trượng  +3 sát thương    ·    {Price} vàng",
            2=>"E   Hồi đầy máu",
            3=>DungeonRun.Floor==4?"E   Leo Tháp":"E   "+DungeonRun.Titles[DungeonRun.Floor+1],
            _=>"Giáo sư Cú    ←       →    Suối Ma Thuật"};
        if (Online && Station(x)==3)
            prompt=Net.LocalReady ? "Đã sẵn sàng • Chờ đồng đội • E hủy" : "E   Sẵn sàng qua cổng cùng đội";
        if (Online && Station(x)==0 && Net.IsClient) prompt="Chủ phòng điều khiển cổng trở lại";
        style.normal.textColor=Color.white;
        GUI.Label(new Rect(0,h*.837f,w,h*.07f),Time.unscaledTime<until?message:prompt,style);
        style.fontSize=(int)(h*.024f);
        GUI.Label(new Rect(0,h*.91f,w,h*.05f),"A / D   Di chuyển      •      E   Tương tác      •      I   Túi đồ",style);
        GUI.EndGroup();
    }
}
