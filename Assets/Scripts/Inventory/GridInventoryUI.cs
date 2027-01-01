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
        int activeTab; // 0 = Tui do, 1 = Ki nang
        SpellDefinition draggedSpell, hoverSpell;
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
            var notices = new GameObject("Gameplay notices",typeof(RectTransform));
            notices.transform.SetParent(transform,false);
            notices.AddComponent<DungeonDACN.UI.GameplayNotice>();
        }

        void Start()
        {
            if(GridInventoryManager.Instance) GridInventoryManager.Instance.ProcTriggered+=PickupNotice;
        }

        void OnDestroy()
        {
            if(book) Destroy(book);
            if(Instance!=this) return;
            SetOpen(false, false);
            if(GridInventoryManager.Instance) GridInventoryManager.Instance.ProcTriggered-=PickupNotice;
            Instance=null;
        }

        void PickupNotice(string value) => DungeonDACN.UI.GameplayNotice.Show(value);
        void Notify(string value)
        {
            if(!IsOpen) { PickupNotice(value); return; }
            notice=value;until=Time.unscaledTime+2.5f;
        }

        void Update()
        {
            var kb=Keyboard.current;
            if(kb==null || DungeonDACN.UI.MainMenuUI.Instance?.IsOpen==true ||
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == MainMenuManager.Story) return;
            if(!IsOpen && DungeonDACN.UI.PauseMenuUI.BlocksGameplay) return;
            if(GameSettings.WasPressedThisFrame(GameSettings.Inventory)) Toggle();
            else if(IsOpen && kb.escapeKey.wasPressedThisFrame) SetOpen(false);
            if(IsOpen && activeTab==0 && held!=null && kb.rKey.wasPressedThisFrame) Rotate();
            if(IsOpen && kb.qKey.wasPressedThisFrame){activeTab=0;draggedSpell=null;}
            if(IsOpen && kb.eKey.wasPressedThisFrame && held==null){activeTab=1;held=null;}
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
                BagItemDrop.Spawn(item.Def,origin,pop);
            }
            Notify($"Đã thả {pending.Count} vật phẩm xuống đất");
        }

        static string Kind(BagItemDefinition d)=>d.Category switch{
            BagItemCategory.Weapon=>"Vũ khí",BagItemCategory.Charm=>"Bùa",_=>"Di vật"};
        static int ItemTier(BagItemDefinition d)
        {
            if (d == null) return 0;
            int score = d.BonusDamage * 4 + d.BonusMaxHp + Mathf.RoundToInt(d.CritChancePercent * 3f + d.AttackSpeedPercent * 2f + d.BonusMoveSpeed * 12f)
                      + (d.OnHitValue > 0 ? 18 : 0) + (d.ProcValue > 0 ? 18 : 0);
            if (score >= 42) return 3; // Vàng (Legendary)
            if (score >= 28) return 2; // Xanh dương (Rare)
            if (score >= 16) return 1; // Xanh lục (Uncommon)
            return 0;                  // Trắng (Common)
        }

        static Color Tint(BagItemDefinition d)=>ItemTier(d) switch{
            3=>new Color32(198,136,24,255),
            2=>new Color32(42,108,188,255),
            1=>new Color32(36,136,78,255),
            _=>new Color32(118,108,102,255)};

        static Color FillTint(BagItemDefinition d)=>ItemTier(d) switch{
            3=>new Color32(236,196,112,255),
            2=>new Color32(150,190,226,255),
            1=>new Color32(152,208,168,255),
            _=>new Color32(212,196,174,255)};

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
            if(!grid || !IsOpen) return;
            text??=new GUIStyle(GUI.skin.label){wordWrap=true,clipping=TextClipping.Clip,padding=new RectOffset()};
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
            DrawInventoryTabBar();
            if(Button(new Rect(957,26,73,37),"Đóng",Muted)){SetOpen(false);return;}
            if(activeTab==1)
            {
                DrawSpellsTab(evt, mouse);
                return;
            }
            Label(new Rect(622,16,321,58),$"Trượng +{RestHall.Power}     •     {wallet?.Coins??0} vàng",20,Gold,true,true);
            foreach(var item in grid.AllItems) if(!item.IsInBag) stash.Add(item);
            Label(new Rect(32,84,250,42),$"Chờ xếp   /   {stash.Count}",22,Paper,true);
            Label(new Rect(283,85,222,42),InRestRoom ? "Giữ đồ khi đóng túi" : "Đóng sẽ rơi xuống đất",16,Muted);
            var box=new Rect(30,135,475,240);
            Frame(box,held!=null && held.IsInBag?Mint:Edge,Panel);
            if(held!=null && held.IsInBag && evt.type==EventType.MouseDown && evt.button==0 && box.Contains(mouse))
            {
                grid.MoveToStash(held);
                held=null;
                until=0;
                Notify("Đã tháo vật phẩm về Chờ xếp.");
                evt.Use();
            }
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
                Fill(new Rect(0,row.y,4,55),tint);
                Icon(new Rect(13,row.y+5,45,45),d);
                Label(new Rect(69,row.y,237,55),d.DisplayName,19,Paper,true);
                Label(new Rect(309,row.y,130,55),$"{Kind(d)} · {d.BaseShape.Length} ô",16,tint);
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
                if(held.IsInBag && Button(new Rect(914,354,108,38),"Tháo ra",Mint))
                {
                    grid.MoveToStash(held);
                    held=null;
                    until=0;
                    Notify("Đã tháo vật phẩm về Chờ xếp.");
                }
                else if(!held.IsInBag && Button(new Rect(914,354,108,38),"Hủy cầm",Muted)) held=null;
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
            // Pass 1: Empty / locked cells and solid fills for occupied cells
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
                if(item==null)
                {
                    Frame(r,special?Gold:Edge,special?new Color32(255,202,92,255):Panel,2);
                    if(special) Label(new Rect(r.x+34,r.y,21,21),"+",19,Gold,true,true);
                    continue;
                }
                Color fillCol=FillTint(item.Def);
                Fill(r,fillCol);
            }

            // Pass 2: Seamless bridges between adjacent cells of the SAME item (zero seam lines cutting across)
            for(int y=0;y<5;y++)
            for(int x=0;x<6;x++)
            {
                if(!grid.IsCellUnlocked(x,y)) continue;
                var item=grid.GetItemAt(x,y);
                if(item==null) continue;
                var r=Slot(x,y);
                Color fillCol=FillTint(item.Def);
                bool sameRight = x<5 && grid.IsCellUnlocked(x+1,y) && grid.GetItemAt(x+1,y)==item;
                bool sameDown  = y<4 && grid.IsCellUnlocked(x,y+1) && grid.GetItemAt(x,y+1)==item;
                bool sameDiag  = x<5 && y<4 && grid.IsCellUnlocked(x+1,y+1) && grid.GetItemAt(x+1,y+1)==item;

                if(sameRight)
                {
                    var rr=Slot(x+1,y);
                    Fill(new Rect(r.xMax-1f, r.y, rr.x-r.xMax+2f, r.height), fillCol);
                }
                if(sameDown)
                {
                    var rd=Slot(x,y+1);
                    Fill(new Rect(r.x, r.yMax-1f, r.width, rd.y-r.yMax+2f), fillCol);
                }
                if(sameRight && sameDown && sameDiag)
                {
                    var rr=Slot(x+1,y);
                    var rd=Slot(x,y+1);
                    Fill(new Rect(r.xMax-1f, r.yMax-1f, rr.x-r.xMax+2f, rd.y-r.yMax+2f), fillCol);
                }
            }

            // Pass 3: Outer borders ONLY on exposed perimeter edges (no interior dividing lines)
            const float bw = 2.5f;
            for(int y=0;y<5;y++)
            for(int x=0;x<6;x++)
            {
                if(!grid.IsCellUnlocked(x,y)) continue;
                var item=grid.GetItemAt(x,y);
                if(item==null) continue;
                var r=Slot(x,y);
                Color border=item==hover?Paper:Tint(item.Def);

                bool sameLeft  = x>0 && grid.IsCellUnlocked(x-1,y) && grid.GetItemAt(x-1,y)==item;
                bool sameRight = x<5 && grid.IsCellUnlocked(x+1,y) && grid.GetItemAt(x+1,y)==item;
                bool sameUp    = y>0 && grid.IsCellUnlocked(x,y-1) && grid.GetItemAt(x,y-1)==item;
                bool sameDown  = y<4 && grid.IsCellUnlocked(x,y+1) && grid.GetItemAt(x,y+1)==item;

                float exL = sameLeft ? (r.x - Slot(x-1,y).xMax) : 0f;
                float exR = sameRight ? (Slot(x+1,y).x - r.xMax) : 0f;
                float exU = sameUp ? (r.y - Slot(x,y-1).yMax) : 0f;
                float exD = sameDown ? (Slot(x,y+1).y - r.yMax) : 0f;

                if(!sameUp)    Fill(new Rect(r.x - exL, r.y, r.width + exL + exR, bw), border);
                if(!sameDown)  Fill(new Rect(r.x - exL, r.yMax - bw, r.width + exL + exR, bw), border);
                if(!sameLeft)  Fill(new Rect(r.x, r.y - exU, bw, r.height + exU + exD), border);
                if(!sameRight) Fill(new Rect(r.xMax - bw, r.y - exU, bw, r.height + exU + exD), border);

                if(grid.IsSynergyTile(x,y)) Label(new Rect(r.x+34,r.y,21,21),"+",19,Gold,true,true);
            }

            // Pass 4: Draw each unique item icon centered inside its full bounding box
            var drawnItems = new HashSet<BagItemInstance>();
            for(int y=0;y<5;y++)
            for(int x=0;x<6;x++)
            {
                if(!grid.IsCellUnlocked(x,y)) continue;
                var item=grid.GetItemAt(x,y);
                if(item==null || !drawnItems.Add(item)) continue;

                float minX=float.MaxValue, minY=float.MaxValue, maxX=float.MinValue, maxY=float.MinValue;
                foreach(var c in item.GetCells())
                {
                    var cr = Slot(item.GridX+c.x, item.GridY+c.y);
                    if(cr.xMin<minX) minX=cr.xMin;
                    if(cr.yMin<minY) minY=cr.yMin;
                    if(cr.xMax>maxX) maxX=cr.xMax;
                    if(cr.yMax>maxY) maxY=cr.yMax;
                }
                float boxW = maxX - minX;
                float boxH = maxY - minY;
                float iconSize = Mathf.Clamp(Mathf.Min(boxW, boxH) - 14f, 44f, 84f);
                Rect iconRect = new Rect(minX + (boxW - iconSize) * 0.5f, minY + (boxH - iconSize) * 0.5f, iconSize, iconSize);
                Icon(iconRect, item.Def);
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
            Label(new Rect(46,394,442,34),d.DisplayName+"   /   "+Kind(d),19,Tint(d),true);
            Label(new Rect(46,428,442,44),d.Description,16,Paper);
            var parts=new List<string>();
            if(d.BonusDamage>0) parts.Add($"+{d.BonusDamage} sát thương");
            if(d.BonusMaxHp>0) parts.Add($"+{d.BonusMaxHp} máu");
            if(d.PotionHealPercent!=0) parts.Add($"Bình máu +{d.PotionHealPercent:0.#}%");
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

        void DrawInventoryTabBar()
        {
            Rect bar = new Rect(32, 18, 460, 44);
            Fill(bar, new Color32(42, 32, 46, 235));
            Fill(new Rect(bar.x, bar.yMax - 2, bar.width, 2), Edge);
            Label(new Rect(bar.x + 8, bar.y, 44, bar.height), "[Q]", 16, Ink, true, true);
            Label(new Rect(bar.xMax - 52, bar.y, 44, bar.height), "[E]", 16, Ink, true, true);

            Rect t0 = new Rect(bar.x + 62, bar.y + 4, 160, bar.height - 8);
            Rect t1 = new Rect(bar.x + 236, bar.y + 4, 160, bar.height - 8);

            if (activeTab == 0) { Fill(t0, Lilac); Fill(new Rect(t0.x, t0.yMax - 3, t0.width, 3), Ink); }
            if (activeTab == 1) { Fill(t1, Lilac); Fill(new Rect(t1.x, t1.yMax - 3, t1.width, 3), Ink); }

            Label(t0, "Túi đồ", 20, activeTab == 0 ? Ink : new Color32(210, 196, 178, 255), activeTab == 0, true);
            Label(t1, "Kĩ năng", 20, activeTab == 1 ? Ink : new Color32(210, 196, 178, 255), activeTab == 1, true);

            if (GUI.Button(t0, GUIContent.none, GUIStyle.none)) { activeTab = 0; draggedSpell = null; }
            if (GUI.Button(t1, GUIContent.none, GUIStyle.none)) { activeTab = 1; held = null; }
        }

        void DrawSpellsTab(Event evt, Vector2 mouse)
        {
            var sys = PlayerSkillSystem.Instance;
            if (!sys)
            {
                Label(new Rect(60, 200, 900, 60), "Chưa khởi tạo hệ thống kĩ năng.", 22, Paper, true, true);
                return;
            }

            hoverSpell = null;
            Label(new Rect(560, 16, 380, 58), $"Điểm kĩ năng: {sys.SkillPoints} SP   (Mua ở Shop Cú)", 19, Gold, true, true);

            // Left page: Elemental Spell Grid (3x3 styled after reference)
            Frame(new Rect(34, 92, 466, 360), Edge, new Color32(26, 20, 32, 255), 2);
            Label(new Rect(50, 98, 434, 34), "Bảng kĩ năng phép thuật (Kéo xuống để trang bị)", 17, Ink, true);

            const float cellS = 104f;
            const float gap = 20f;
            float gx = 82f, gy = 144f;

            for (int i = 0; i < sys.Catalog.Count; i++)
            {
                var sp = sys.Catalog[i];
                int col = i % 3;
                int row = i / 3;
                Rect r = new Rect(gx + col * (cellS + gap), gy + row * (cellS - 4f + 12f), cellS, cellS - 10f);
                bool unlocked = sys.IsUnlocked(sp.Id);
                bool over = r.Contains(mouse);
                if (over) hoverSpell = sp;

                Color border = unlocked ? sp.Color : new Color(0.45f, 0.42f, 0.48f, 1f);
                Color bg = unlocked ? new Color(0.14f, 0.11f, 0.18f, 1f) : new Color(0.09f, 0.08f, 0.11f, 1f);
                Frame(r, over ? Ink : border, bg, over ? 3 : 2);

                var icon = sys.GetIcon(sp);
                if (icon)
                {
                    var oldC = GUI.color;
                    GUI.color = unlocked ? Color.white : new Color(0.45f, 0.45f, 0.45f, 0.55f);
                    GUI.DrawTexture(new Rect(r.x + (r.width - 42) * 0.5f, r.y + 8, 42, 42), icon, ScaleMode.ScaleToFit);
                    GUI.color = oldC;
                }

                Label(new Rect(r.x + 4, r.y + 50, r.width - 8, 22), sp.Name, 13, unlocked ? Ink : new Color32(165, 160, 170, 255), true, true);
                Label(new Rect(r.x + 4, r.y + 70, r.width - 8, 20), unlocked ? "Đã học" : $"Học: {sp.UnlockCost} SP", 12, unlocked ? Mint : Gold, true, true);

                if (evt.type == EventType.MouseDown && evt.button == 0 && over)
                {
                    if (unlocked)
                    {
                        draggedSpell = sp;
                    }
                    else
                    {
                        if (sys.TryUnlockSkill(sp.Id, out string msg))
                            Notify(msg);
                        else
                            Notify(msg);
                    }
                    evt.Use();
                }
            }

            // Right page: Spell details
            var infoSpell = draggedSpell ?? hoverSpell;
            Frame(new Rect(536, 92, 488, 360), Edge, Panel, 2);
            if (infoSpell != null)
            {
                bool unlocked = sys.IsUnlocked(infoSpell.Id);
                var icon = sys.GetIcon(infoSpell);
                if (icon) GUI.DrawTexture(new Rect(560, 118, 68, 68), icon, ScaleMode.ScaleToFit);
                Label(new Rect(642, 118, 360, 36), infoSpell.Name, 24, Paper, true);
                Label(new Rect(642, 154, 360, 28), $"Hệ: {infoSpell.Element}   •   Hồi chiêu: {infoSpell.Cooldown:0.#}s", 16, Gold, true);
                Label(new Rect(560, 206, 440, 68), infoSpell.Description, 18, Paper);
                Label(new Rect(560, 282, 440, 32), $"Sát thương: {infoSpell.Damage}   •   Số tia: {infoSpell.ProjectileCount}   •   Xuyên: {infoSpell.PierceCount}", 17, Mint, true);

                if (!unlocked)
                {
                    if (Button(new Rect(560, 362, 240, 44), $"Học kĩ năng ({infoSpell.UnlockCost} SP)", Gold))
                    {
                        sys.TryUnlockSkill(infoSpell.Id, out string msg);
                        Notify(msg);
                    }
                }
                else
                {
                    Label(new Rect(560, 362, 440, 44), "Kéo xuống 3 ô bên dưới để trang bị (Phím 1 / 2 / 3).", 17, Lilac, true);
                }
            }
            else
            {
                Label(new Rect(560, 180, 440, 80), "Di chuột lên phép thuật để xem chi tiết.\nBấm phép đã khoá để học bằng SP.\nKéo phép đã học xuống 3 ô trang bị bên dưới.", 18, Muted, false, true);
            }

            // Bottom: 3 Equipped Skill Slots (drop target!)
            Frame(new Rect(34, 468, 990, 96), Edge, new Color32(34, 24, 40, 255), 2);
            Label(new Rect(52, 474, 340, 30), "3 KĨ NĂNG TRANG BỊ (PHÍM 1 / 2 / 3)", 16, Ink, true);

            for (int i = 0; i < PlayerSkillSystem.EquippedSlotsCount; i++)
            {
                Rect slotRect = new Rect(430 + i * 190, 478, 170, 76);
                var eq = sys.GetById(sys.EquippedIds[i]);
                bool over = slotRect.Contains(mouse);
                Frame(slotRect, over && draggedSpell != null ? Ink : (eq != null ? eq.Color : Edge), new Color(0.11f, 0.08f, 0.14f, 1f), 2);

                Label(new Rect(slotRect.x + 8, slotRect.y + 4, 52, 22), $"[{i + 1}]", 15, Gold, true);
                if (eq != null)
                {
                    var icon = sys.GetIcon(eq);
                    if (icon) GUI.DrawTexture(new Rect(slotRect.x + 14, slotRect.y + 24, 42, 42), icon, ScaleMode.ScaleToFit);
                    Label(new Rect(slotRect.x + 62, slotRect.y + 22, 102, 42), eq.Name, 14, Ink, true);
                }
                else
                {
                    Label(slotRect, "Trống", 15, new Color32(150, 140, 155, 255), false, true);
                }

                // Handle drop (MouseUp while dragging)
                if (draggedSpell != null && evt.type == EventType.MouseUp && evt.button == 0 && over)
                {
                    sys.EquipSkill(i, draggedSpell.Id);
                    Notify($"Đã trang bị {draggedSpell.Name} vào ô [{i + 1}]!");
                    draggedSpell = null;
                    evt.Use();
                }
            }

            // Cancel drag if released outside slots
            if (draggedSpell != null)
            {
                var dIcon = sys.GetIcon(draggedSpell);
                if (dIcon) GUI.DrawTexture(new Rect(mouse.x - 24, mouse.y - 24, 48, 48), dIcon, ScaleMode.ScaleToFit);
                if (evt.type == EventType.MouseUp && evt.button == 0)
                {
                    draggedSpell = null;
                    evt.Use();
                }
            }

            string tip = Time.unscaledTime < until ? notice : "Q / E  Đổi tab   •   Kéo phép từ bảng xuống ô [1][2][3]   •   Esc  Đóng";
            Label(new Rect(28, 576, 996, 42), tip, 17, Gold, true, true);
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
