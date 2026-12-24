using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DungeonDACN.Inventory
{
    public class GridInventoryUI : MonoBehaviour
    {
        public static GridInventoryUI Instance { get; private set; }
        public bool IsOpen { get; private set; }
        public static bool BlocksInput => Instance && (Instance.IsOpen || Instance.closedFrame==Time.frameCount);
        int closedFrame=-1;
        float previousTime;
        bool inputEnabled, paused;
        PlayerInventory wallet;
        PlayerInputReader reader;
        BagItemInstance held,hover;
        int rotation;
        Vector2 scroll;
        string notice;
        float until;
        readonly Dictionary<string,Texture2D> icons=new();
        readonly List<BagItemInstance> stash=new();
        readonly List<Canvas> hidden=new();
        GUIStyle text;
        const int W=1060,H=642,Step=60,GX=538,GY=143;
        static readonly Color Gold=new Color32(255,210,125,255), Mint=new Color32(118,235,212,255),
            Paper=new Color32(245,240,227,255), Muted=new Color32(191,197,221,255),
            Edge=new Color32(84,83,121,255), Ink=new Color32(18,17,35,255),
            Panel=new Color32(34,33,57,255), Lilac=new Color32(204,175,255,255);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if(!Instance) new GameObject("GridInventoryUI").AddComponent<GridInventoryUI>();
        }

        void Awake()
        {
            if(Instance && Instance!=this){Destroy(gameObject);return;}
            Instance=this;
            DontDestroyOnLoad(gameObject);
        }

        void Start()
        {
            if(GridInventoryManager.Instance) GridInventoryManager.Instance.ProcTriggered+=Notify;
        }

        void OnDestroy()
        {
            if(Instance!=this) return;
            if(GridInventoryManager.Instance) GridInventoryManager.Instance.ProcTriggered-=Notify;
            Instance=null;
        }

        void Notify(string value){notice=value;until=Time.unscaledTime+2.5f;}

        void Update()
        {
            var kb=Keyboard.current;
            if(kb==null || DungeonDACN.UI.MainMenuUI.Instance?.IsOpen==true) return;
            if(!IsOpen && GameManager.Instance && GameManager.Instance.IsPausedOrEnded) return;
            if(kb.iKey.wasPressedThisFrame) SetOpen(!IsOpen);
            else if(IsOpen && kb.escapeKey.wasPressedThisFrame) SetOpen(false);
            if(IsOpen && held!=null && kb.rKey.wasPressedThisFrame) Rotate();
        }

        public void SetOpen(bool open)
        {
            if(IsOpen==open) return;
            IsOpen=open;
            held=hover=null;
            until=0;
            if(open)
            {
                var hero=GameObject.Find("Player");
                wallet=hero?hero.GetComponent<PlayerInventory>():null;
                reader=hero?hero.GetComponent<PlayerInputReader>():null;
                inputEnabled=reader && reader.enabled;
                if(reader) reader.enabled=false;
                previousTime=Time.timeScale;
                paused=DungeonDACN.Networking.P2PNetworkManager.Instance?.IsOnline!=true;
                if(paused) Time.timeScale=0;
                if(!RestHall.Active && paused)
                    foreach(var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                    {
                        if(!canvas.enabled || !canvas.isRootCanvas || canvas.renderMode==RenderMode.WorldSpace) continue;
                        hidden.Add(canvas);
                        canvas.enabled=false;
                    }
            }
            else
            {
                closedFrame=Time.frameCount;
                foreach(var canvas in hidden) if(canvas) canvas.enabled=true;
                hidden.Clear();
                if(paused) Time.timeScale=RestHall.Active?0:previousTime;
                if(reader) reader.enabled=inputEnabled && !RestHall.Active;
            }
        }

        static string Kind(BagItemDefinition d)=>d.Category switch{
            BagItemCategory.Weapon=>"Vũ khí",BagItemCategory.Charm=>"Bùa",_=>"Di vật"};
        static Color Tint(BagItemDefinition d)=>d.Category switch{
            BagItemCategory.Weapon=>Gold,BagItemCategory.Charm=>Mint,_=>Lilac};

        void Pick(BagItemInstance item)
        {
            held=item;
            rotation=item.Rotation;
            until=0;
        }
        void Rotate()=>rotation=(rotation+1)%4;
        void Cell(GridInventoryManager grid,int x,int y,int button)
        {
            var item=grid.GetItemAt(x,y);
            if(held!=null)
            {
                if(button==1) Rotate();
                else if(grid.PlaceItem(held,x,y,rotation)){held=null;until=0;}
                else Notify("Không đủ ô trống. Hãy xoay hoặc chọn vị trí khác.");
            }
            else if(item!=null)
            {
                if(button==1) grid.MoveToStash(item);
                else Pick(item);
            }
        }

        static void Fill(Rect r,Color color)
        {
            var old=GUI.color;
            GUI.color=color;
            GUI.DrawTexture(r,Texture2D.whiteTexture);
            GUI.color=old;
        }
        static void Frame(Rect r,Color edge,Color color,float border=1)
        {
            Fill(r,edge);
            Fill(new Rect(r.x+border,r.y+border,r.width-2*border,r.height-2*border),color);
        }
        void Label(Rect r,string value,int size,Color color,bool bold=false,bool center=false)
        {
            text.fontSize=size;
            text.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            text.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            text.normal.textColor=color;
            GUI.Label(r,value,text);
        }
        bool Button(Rect r,string value,Color tint)
        {
            bool over=r.Contains(Event.current.mousePosition);
            Frame(r,tint,over?tint:Panel);
            Label(r,value,17,over?Ink:tint,true,true);
            return GUI.Button(r,GUIContent.none,GUIStyle.none);
        }
        void Icon(Rect r,BagItemDefinition d)
        {
            if(!icons.TryGetValue(d.Id,out var icon))
                icons[d.Id]=icon=Resources.Load<Texture2D>("InventoryIcons/"+d.Id);
            if(icon) GUI.DrawTexture(r,icon,ScaleMode.ScaleToFit);
            else Label(r,d.DisplayName.Substring(0,1),21,Tint(d),true,true);
        }

        void OnGUI()
        {
            var grid=GridInventoryManager.Instance;
            if(!grid || (!IsOpen && Time.unscaledTime>=until)) return;
            text??=new GUIStyle(GUI.skin.label){wordWrap=true,clipping=TextClipping.Clip,padding=new RectOffset()};
            if(!IsOpen)
            {
                if(RestHall.Active) return;
                Rect toast=new Rect(Screen.width*.5f-193,Screen.height*.76f,386,40);
                Frame(toast,Gold,Ink);
                Label(toast,notice,17,Gold,true,true);
                return;
            }
            GUI.depth=-200;
            Fill(new Rect(0,0,Screen.width,Screen.height),new Color(.035f,.025f,.08f,.81f));
            var previous=GUI.matrix;
            float scale=Mathf.Min(Screen.width/(W+22f),Screen.height/(H+22f));
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-W*scale)/2,(Screen.height-H*scale)/2),Quaternion.identity,Vector3.one*scale);
            try{Draw(grid);}
            finally{GUI.matrix=previous;}
        }

        void Draw(GridInventoryManager grid)
        {
            var evt=Event.current;
            var mouse=evt.mousePosition;
            hover=null;
            Frame(new Rect(0,0,W,H),Gold,Ink,2);
            Frame(new Rect(7,7,W-14,H-14),Edge,Ink);
            Fill(new Rect(18,16,W-36,58),Panel);
            Fill(new Rect(18,16,5,58),Gold);
            Label(new Rect(39,15,440,58),"Túi đồ phù thủy",30,Gold,true);
            Label(new Rect(635,16,340,58),$"Trượng +{RestHall.Power}     •     {wallet?.Coins??0} vàng",20,Gold,true,true);
            if(Button(new Rect(957,26,73,37),"Đóng",Muted)){SetOpen(false);return;}
            foreach(var item in grid.AllItems) if(!item.IsInBag) stash.Add(item);
            Label(new Rect(32,84,240,42),$"Kho đồ   /   {stash.Count}",22,Paper,true);
            Label(new Rect(290,85,215,42),"Chọn vật phẩm để cầm",16,Muted);
            var box=new Rect(30,135,475,240);
            Frame(box,Edge,Panel);
            scroll=GUI.BeginScrollView(new Rect(34,139,467,232),scroll,new Rect(0,0,440,Mathf.Max(232,stash.Count*58)));
            for(int i=0;i<stash.Count;i++)
            {
                var item=stash[i];
                var d=item.Def;
                var row=new Rect(0,i*58,440,55);
                bool over=row.Contains(evt.mousePosition) && box.Contains(mouse);
                if(over) hover=item;
                var tint=Tint(d);
                Fill(row,over||item==held?new Color32(68,61,94,255):Ink);
                Fill(new Rect(0,row.y,4,55),tint);
                Icon(new Rect(13,row.y+5,45,45),d);
                Label(new Rect(69,row.y,266,55),d.DisplayName,19,Paper,true);
                Label(new Rect(333,row.y,105,55),$"{Kind(d)} · {d.BaseShape.Length} ô",16,tint);
                if(GUI.Button(row,GUIContent.none,GUIStyle.none))
                {
                    if(item==held) held=null; else Pick(item);
                }
            }
            if(stash.Count==0) Label(new Rect(0,64,435,76),"Kho trống. Hạ quái để nhặt thêm vật phẩm.",18,Muted,false,true);
            GUI.EndScrollView();
            stash.Clear();
            Label(new Rect(535,84,286,42),$"Trang bị   /   {grid.UnlockedCount} trên 30 ô",21,Paper,true);
            if(grid.CanExpandSlot())
            {
                if(Button(new Rect(830,87,199,35),$"Mở ô  ·  {GridInventoryManager.ExpandSlotCost} vàng",Gold))
                    Notify(wallet && grid.TryExpandNextSlot()?"Đã mở thêm một ô.":"Bạn chưa đủ vàng.");
            }
            else Label(new Rect(830,87,199,35),"Đã mở hết ô",17,Mint,true,true);
            DrawGrid(grid,evt,mouse);
            Details(held??hover);
            Stats(grid.Stats);
            Fill(new Rect(28,573,1004,1),Edge);
            string tip=Time.unscaledTime<until?notice:held!=null?
                "Chuột trái  Đặt vật phẩm     •     R / chuột phải  Xoay     •     Bấm lại vật phẩm để hủy":
                "Chuột trái  Chọn / đặt     •     Chuột phải  Tháo     •     R  Xoay     •     I / Esc  Đóng túi";
            Label(new Rect(16,578,W-32,49),tip,18,Gold,true,true);
            if(held!=null)
            {
                if(Button(new Rect(914,354,108,38),"Hủy cầm",Muted)) held=null;
                else if(!new Rect(GX,GY,360,300).Contains(mouse)) Icon(new Rect(mouse.x+15,mouse.y+12,42,42),held.Def);
            }
        }

        static Rect Slot(int x,int y)=>new Rect(GX+Step*x,GY+Step*y,Step-4,Step-4);
        void DrawGrid(GridInventoryManager grid,Event evt,Vector2 mouse)
        {
            int col=Mathf.FloorToInt((mouse.x-GX)/Step),row=Mathf.FloorToInt((mouse.y-GY)/Step);
            bool inside=col>=0 && col<6 && row>=0 && row<5;
            if(inside)
            {
                hover=grid.GetItemAt(col,row);
                if(evt.type==EventType.MouseDown && evt.button<=1)
                {
                    Cell(grid,col,row,evt.button);
                    evt.Use();
                }
            }
            for(int y=0;y<5;y++)
            for(int x=0;x<6;x++)
            {
                var r=Slot(x,y);
                var item=grid.GetItemAt(x,y);
                bool special=grid.IsSynergyTile(x,y);
                if(!grid.IsCellUnlocked(x,y))
                {
                    Frame(r,Panel,Ink);
                    Fill(new Rect(r.x+20,r.y+25,16,12),Edge);
                    Frame(new Rect(r.x+23,r.y+18,10,10),Edge,Ink,2);
                    continue;
                }
                Color tint=item!=null?Tint(item.Def):special?Gold:Edge;
                Frame(r,item!=null && item==hover?Paper:tint,item!=null?Color.Lerp(Panel,tint,.18f):Panel,2);
                if(item!=null)
                {
                    if(item.GetCells()[0]+new Vector2Int(item.GridX,item.GridY)==new Vector2Int(x,y))
                        Icon(new Rect(r.x+5,r.y+5,46,46),item.Def);
                    if(grid.GetItemAt(x-1,y)==item) Fill(new Rect(r.x-6,r.y+9,10,38),Color.Lerp(Panel,tint,.18f));
                    if(grid.GetItemAt(x,y-1)==item) Fill(new Rect(r.x+9,r.y-6,38,10),Color.Lerp(Panel,tint,.18f));
                }
                if(special) Label(new Rect(r.x+34,r.y,21,21),"+",19,Gold,true,true);
            }
            if(held!=null && inside)
            {
                Color tint=grid.CanPlaceItem(held,col,row,rotation)?Mint:new Color32(255,116,119,255);
                foreach(var cell in held.Def.GetRotatedCells(rotation))
                {
                    int x=col+cell.x,y=row+cell.y;
                    if(x<6 && y<5) Frame(Slot(x,y),tint,Color.Lerp(Ink,tint,.3f),3);
                }
            }
            Label(new Rect(906,146,125,32),"Ô vàng  +",18,Gold,true,true);
            Label(new Rect(907,177,123,66),"Tăng 50% chỉ số cơ bản",16,Muted,false,true);
            Label(new Rect(905,255,125,80),held!=null?$"Góc xoay\n{rotation*90}°":"Đặt đồ vào lưới để dùng",17,Mint,true,true);
        }

        void Details(BagItemInstance item)
        {
            Frame(new Rect(30,389,475,169),Edge,Panel);
            if(item==null)
            {
                Label(new Rect(47,400,438,40),"Chi tiết vật phẩm",21,Gold,true);
                Label(new Rect(47,439,438,96),"Di chuột lên vật phẩm để xem chỉ số. Đặt những món phù hợp cạnh nhau để kích hoạt cộng hưởng.",18,Muted);
                return;
            }
            var d=item.Def;
            Label(new Rect(46,394,442,34),d.DisplayName+"   /   "+Kind(d),19,Tint(d),true);
            Label(new Rect(46,428,442,44),d.Description,16,Paper);
            var parts=new List<string>();
            if(d.BonusDamage>0) parts.Add($"+{d.BonusDamage} sát thương");
            if(d.BonusMaxHp>0) parts.Add($"+{d.BonusMaxHp} máu");
            if(d.BonusMoveSpeed>0) parts.Add($"+{d.BonusMoveSpeed:0.#} tốc chạy");
            if(d.AttackSpeedPercent>0) parts.Add($"+{d.AttackSpeedPercent:0}% tốc đánh");
            if(d.CritChancePercent>0) parts.Add($"+{d.CritChancePercent:0}% chí mạng");
            if(d.KnockbackBonus>0) parts.Add($"+{d.KnockbackBonus:0.#} đẩy lùi");
            if(d.OnHitValue>0) parts.Add((d.OnHitEffect switch {
                OnHitEffectType.Burn=>"Đốt ",OnHitEffectType.LifeSteal=>"Hút máu ",_=>"Sét lan "})+d.OnHitValue);
            if(d.ProcValue>0) parts.Add((d.ProcEffect==ProcEffectType.HealingPulse?"Hồi máu ":"Sóng ")+$"{d.ProcValue}/{d.ProcCooldown:0.#} giây");
            Label(new Rect(46,471,442,40),string.Join("  ·  ",parts),16,Mint,true);
            Label(new Rect(46,511,442,42),d.SynergyNote??"",16,Gold);
        }

        void Stats(BagComputedStats s)
        {
            Frame(new Rect(534,450,496,108),Edge,Panel);
            Label(new Rect(548,453,465,32),$"Chỉ số cộng thêm     •     {s.ActiveSynergiesCount} cộng hưởng",18,Gold,true);
            Label(new Rect(548,486,465,30),$"Sát thương +{s.BonusDamage}     Máu +{s.BonusMaxHp}     Chí mạng +{s.CritChancePercent:0}%",17,Paper);
            Label(new Rect(548,517,465,30),$"Tốc chạy +{s.BonusMoveSpeed:0.#}    Tốc đánh +{s.AttackSpeedPercent:0}%    Đẩy lùi +{s.KnockbackBonus:0.#}",16,Muted);
        }
    }
}