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
        int closedFrame=-1, lastToggle=-10;
        bool hallKeyDown;
        void Toggle()
        {
            if(Time.frameCount-lastToggle<=1) return;
            lastToggle=Time.frameCount;
            SetOpen(!IsOpen);
        }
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
        static readonly Color Gold=new Color32(126,59,14,255), Mint=new Color32(12,86,77,255),
            Paper=new Color32(49,29,47,255), Muted=new Color32(83,54,48,255),
            Edge=new Color32(167,117,70,255), Ink=new Color32(251,232,193,255),
            Panel=new Color32(237,209,163,255), Lilac=new Color32(94,44,119,255);
        Texture2D book;

        // Ve bia da, cac lop giay va day danh dau mot lan khi mo sach.
        static Texture2D MakeBook()
        {
            const int w=560,h=350,fold=275;
            var pixels=new Color32[w*h];
            var leather=new Color32(59,32,74,255);
            var brass=new Color32(221,158,71,255);
            var light=new Color32(255,226,137,255);
            void Dot(int x,int y,Color32 c)=>pixels[(h-1-y)*w+x]=c;
            void Star(int x,int y,int size,Color32 c)
            {
                for(int i=-size;i<=size;i++)
                for(int j=-size;j<=size;j++)
                    if(Mathf.Abs(i)+Mathf.Abs(j)+Mathf.Min(Mathf.Abs(i),Mathf.Abs(j))*2<=size)
                        Dot(x+i,y+j,c);
            }

            for(int x=0;x<w;x++)
            for(int y=3;y<h;y++)
            {
                int dx=Mathf.Min(x,w-1-x),dy=Mathf.Min(y-3,h-1-y);
                int rim=Mathf.Min(Mathf.Min(dx,dy),dx+dy-8);
                if(rim>=0) Dot(x,y,rim<2?new Color32(29,15,36,255):
                    rim==3||dx+dy<21?brass:leather);
            }

            var grain=new System.Random(27);
            for(int layer=4;layer>=0;layer--)
            for(int x=15-layer*2;x<=544+layer*2;x++)
            {
                int dist=Mathf.Abs(x-fold);
                float t=dist/(x<fold?260f:269f);
                int curve=Mathf.RoundToInt(13*(1-t)-9*Mathf.Sin(t*Mathf.PI));
                int top=12+curve+layer*2,bottom=328+curve+layer*2;
                int edge=Mathf.Min(x-15,544-x)+layer*2;
                for(int y=top;y<=bottom;y++)
                {
                    int margin=Mathf.Min(edge,Mathf.Min(y-top,bottom-y));
                    if(margin==0){Dot(x,y,new Color32(124,73,43,255));continue;}
                    if(layer>0){Dot(x,y,brass);continue;}
                    int shade=grain.Next(-4,5)+Mathf.Max(0,10-margin)*3+
                        Mathf.RoundToInt(105*Mathf.Exp(-dist*.16f));
                    Dot(x,y,new Color32((byte)(250-shade),(byte)(230-shade),
                        (byte)(189-shade),255));
                }
            }
            for(int y=58;y<320;y+=64)
            for(int x=-5;x<=5;x++)
            {
                Dot(fold+x,y,leather);
                Dot(fold+x,y+1,light);
                Dot(fold+x,y+2,brass);
                Dot(fold+x,y+3,leather);
            }
            for(int x=30;x<530;x++)
                if(Mathf.Abs(x-fold)>8){Dot(x,53,Edge);Dot(x,301,Edge);}
            for(int x=-11;x<=11;x++)
            for(int y=1;y<40+Mathf.Abs(x)/2;y++)
                Dot(228+x,y,Mathf.Abs(x)==9?brass:leather);
            Star(228,26,8,light);
            Star(228,26,3,Lilac);
            for(int x=-13;x<=13;x++)
            for(int y=-13;y<=13;y++)
                if(x*x+y*y<=156 && (x-5)*(x-5)+(y+4)*(y+4)>108)
                    Dot(46+x,36+y,leather);
            Star(51,32,6,Gold);
            Star(60,40,3,Lilac);
            Star(305,36,7,Lilac);
            Star(316,31,3,Gold);
            var texture=new Texture2D(w,h,TextureFormat.RGBA32,false)
                {filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            texture.SetPixels32(pixels);
            texture.Apply(false,true);
            return texture;
        }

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
            if(book) Destroy(book);
            if(Instance!=this) return;
            SetOpen(false, false);
            if(GridInventoryManager.Instance) GridInventoryManager.Instance.ProcTriggered-=Notify;
            Instance=null;
        }

        void Notify(string value){notice=value;until=Time.unscaledTime+2.5f;}

        void Update()
        {
            var kb=Keyboard.current;
            if(kb==null || DungeonDACN.UI.MainMenuUI.Instance?.IsOpen==true ||
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == MainMenuManager.Story) return;
            if(!IsOpen && ((GameManager.Instance && GameManager.Instance.IsPausedOrEnded) ||
                (RealmSession.Instance && RealmSession.Instance.IsPausedOrEnded))) return;
            if(GameSettings.WasPressedThisFrame(GameSettings.Inventory)) Toggle();
            else if(IsOpen && kb.escapeKey.wasPressedThisFrame) SetOpen(false);
            if(IsOpen && held!=null && kb.rKey.wasPressedThisFrame) Rotate();
        }

        public void SetOpen(bool open) => SetOpen(open, true);

        public void SetOpen(bool open, bool dropPendingOnClose)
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
                paused=DungeonDACN.Networking.P2PNetworkManager.Instance?.IsOnline!=true;
                GameplayClock.Refresh();
                if(!RestHall.Active && paused)
                    foreach(var canvas in FindObjectsByType<Canvas>())
                    {
                        if(!canvas.enabled || !canvas.isRootCanvas || canvas.renderMode==RenderMode.WorldSpace) continue;
                        hidden.Add(canvas);
                        canvas.enabled=false;
                    }
            }
            else
            {
                if(dropPendingOnClose) DropPendingItems();
                closedFrame=Time.frameCount;
                foreach(var canvas in hidden) if(canvas) canvas.enabled=true;
                hidden.Clear();
                GameplayClock.Refresh();
                if(reader) reader.enabled=inputEnabled && !RestHall.Active;
            }
        }

        static bool InRestRoom => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == HubProgressionManager.Room;

        void DropPendingItems()
        {
            // Vat pham cho xep trong phong nghi phai di theo nguoi choi qua cong.
            if (InRestRoom) return;
            var grid=GridInventoryManager.Instance;
            if(!grid) return;
            var pending=grid.ExtractPendingItems();
            if(pending.Count==0) return;

            var hero=GameObject.Find("Player");
            Vector3 origin=hero?hero.transform.position+Vector3.up*0.4f:Vector3.zero;
            for(int i=0;i<pending.Count;i++)
            {
                var item=pending[i];
                if(item?.Def==null) continue;
                float spread=(i-(pending.Count-1)*0.5f)*1.1f;
                Vector2 pop=new Vector2(spread+Random.Range(-0.4f,0.4f),Random.Range(3.6f,5.0f));
                BagItemDrop.Spawn(item.Def,origin,pop,item.Level);
            }
            Notify($"Đã thả {pending.Count} vật phẩm xuống đất");
        }

        static string Kind(BagItemDefinition d)=>d.Category switch{
            BagItemCategory.Weapon=>"Vũ khí",BagItemCategory.Charm=>"Bùa",_=>"Di vật"};
        static Color Tint(BagItemDefinition d)=>InventoryBalance.ColorFor(d.Grade);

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
            text.fontSize=Mathf.Max(size,18);
            text.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            text.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            text.normal.textColor=text.hover.textColor=text.active.textColor=text.focused.textColor=color;
            var content=new GUIContent(value);
            // Giu dau tieng Viet trong khung khi chu dai hoac phong chu thay doi.
            while(text.fontSize>15 && text.CalcHeight(content,r.width)>r.height+.1f)
                text.fontSize--;
            GUI.Label(r,content,text);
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
            // Nhan phim ca khi Game View dang dung thoi gian.
            var keyEvent=Event.current;
            if(RestHall.Active && keyEvent.keyCode==KeyCode.I)
            {
                if(keyEvent.type==EventType.KeyUp) hallKeyDown=false;
                if(keyEvent.type==EventType.KeyDown && !hallKeyDown)
                {
                    hallKeyDown=true;
                    Toggle();
                    keyEvent.Use();
                }
            }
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
            float scale=Mathf.Min(Screen.width/(W+60f),Screen.height/(H+58f));
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-W*scale)/2,(Screen.height-H*scale)/2),Quaternion.identity,Vector3.one*scale);
            try{Draw(grid);}
            finally{GUI.matrix=previous;}
        }

        void Draw(GridInventoryManager grid)
        {
            var evt=Event.current;
            var mouse=evt.mousePosition;
            hover=null;
            if(!book) book=MakeBook();
            GUI.DrawTexture(new Rect(-30,-29,1120,700),book);
            Label(new Rect(105,15,307,58),"Túi đồ phù thủy",30,Lilac,true);
            Label(new Rect(622,16,321,58),$"Trượng +{RestHall.Power}     •     {wallet?.Coins??0} vàng",20,Gold,true,true);
            if(Button(new Rect(957,26,73,37),"Đóng",Muted)){SetOpen(false);return;}
            foreach(var item in grid.AllItems) if(!item.IsInBag) stash.Add(item);
            Label(new Rect(32,84,250,42),$"Chờ xếp   /   {stash.Count}",22,Paper,true);
            Label(new Rect(283,85,222,42),InRestRoom ? "Giữ đồ khi đóng túi" : "Đóng sẽ rơi xuống đất",16,Muted);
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
                Fill(row,over||item==held?new Color32(224,196,221,255):Ink);
                Fill(new Rect(0,row.y,7,55),tint);
                Icon(new Rect(13,row.y+5,45,45),d);
                Label(new Rect(69,row.y,237,55),item.Name,19,Paper,true);
                Label(new Rect(309,row.y,130,55),$"{InventoryBalance.Names[(int)d.Grade]} · {d.BaseShape.Length} ô",16,Paper);
                if(GUI.Button(row,GUIContent.none,GUIStyle.none))
                {
                    if(item==held) held=null; else Pick(item);
                }
            }
            if(stash.Count==0) Label(new Rect(0,64,435,76),"Không có vật phẩm chờ xếp.\nHạ quái và nhấn E để nhặt đồ.",18,Muted,false,true);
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
            string tip=Time.unscaledTime<until?notice:held!=null?
                "Chuột trái  Đặt đồ   •   Bấm lại vật phẩm để hủy":
                "Chuột trái  Chọn / đặt   •   Chuột phải  Tháo";
            Label(new Rect(28,576,476,42),tip,17,Gold,true,true);
            Label(new Rect(535,576,495,42),held!=null?
                "R / chuột phải  Xoay   •   I / Esc  Đóng sách":
                "R  Xoay   •   I / Esc  Đóng sách",17,Gold,true,true);
            if(held!=null)
            {
                if(Button(new Rect(914,354,108,38),"Hủy cầm",Muted)) held=null;
                else Icon(new Rect(947,237,44,44),held.Def);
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
                Frame(r,item!=null && item==hover?Paper:tint,item!=null?Color.Lerp(Panel,tint,.18f):special?new Color32(255,202,92,255):Panel,2);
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
            Label(new Rect(907,177,123,66),"+50% chỉ số cơ bản",16,Muted,false,true);
            Label(new Rect(905,282,125,66),held!=null?$"Góc xoay\n{rotation*90}°":"Đặt đồ vào lưới để dùng",17,Mint,true,true);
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
            Fill(new Rect(46,402,15,17),Tint(d));
            Label(new Rect(68,394,420,34),item.Name+"  /  "+Kind(d)+"  /  "+InventoryBalance.Names[(int)d.Grade],19,Paper,true);
            Label(new Rect(46,428,442,44),d.Description,16,Paper);
            var parts=new List<string>();
            if(d.BonusDamage>0 || item.Level>0) parts.Add($"+{d.BonusDamage+2*item.Level} sát thương");
            if(d.BonusMaxHp>0) parts.Add($"+{d.BonusMaxHp} máu");
            if(d.BonusMoveSpeed>0) parts.Add($"+{d.BonusMoveSpeed:0.#} tốc chạy");
            if(d.AttackSpeedPercent>0) parts.Add($"+{d.AttackSpeedPercent:0}% tốc đánh");
            if(d.CritChancePercent>0) parts.Add($"+{d.CritChancePercent:0}% chí mạng");
            if(d.KnockbackBonus>0) parts.Add($"+{d.KnockbackBonus:0.#} đẩy lùi");
            if(d.OnHitValue>0) parts.Add((d.OnHitEffect switch {
                OnHitEffectType.Burn=>"Đốt ",OnHitEffectType.LifeSteal=>"Hút máu ",_=>"Sét lan "})+d.OnHitValue);
            if(d.ProcValue>0) parts.Add((d.ProcEffect==ProcEffectType.HealingPulse?"Hồi máu ":"Sóng ")+$"{d.ProcValue}/{d.ProcCooldown:0.#} giây");
            Label(new Rect(46,470,442,43),string.Join("  ·  ",parts),16,Mint,true);
            Label(new Rect(46,513,442,43),d.SynergyNote??"",16,Gold);
        }

        void Stats(BagComputedStats s)
        {
            Frame(new Rect(534,450,496,108),Edge,Panel);
            Label(new Rect(548,453,465,32),$"Chỉ số cộng thêm     •     {s.ActiveSynergiesCount} cộng hưởng",18,Gold,true);
            Label(new Rect(548,486,465,30),$"Sát thương +{s.BonusDamage}     Máu +{s.BonusMaxHp}     Chí mạng +{s.CritChancePercent:0}%",17,Paper);
            Label(new Rect(548,517,465,30),$"Tốc chạy +{s.BonusMoveSpeed:0.#}   Tốc đánh +{s.AttackSpeedPercent:0}%   Đẩy lùi +{s.KnockbackBonus:0.#}",16,Muted);
        }
    }
}
