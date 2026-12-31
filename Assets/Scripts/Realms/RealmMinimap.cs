using UnityEngine;
using UnityEngine.UI;

// One graphic on the persistent player HUD. Scene references are rebound with the health bar.
public sealed class RealmMinimap : MaskableGraphic
{
    const int W=224, H=112;
    static readonly Color32 Gold=new(255,209,119,255), Mint=new(113,255,212,255),
        Red=new(252,92,99,255), Ink=new(12,11,29,222), Stone=new(158,175,200,255);
    Transform hero;
    RealmMap realm;
    RealmLayout layout;
    HubStation[] stations;
    Text objective;
    bool[] closed;
    int collected;
    Vector2 center, position;
    float nextScan;
    readonly RaycastHit2D[] hits=new RaycastHit2D[16];
    ContactFilter2D ground;

    internal static RealmMinimap Create(Transform canvas)
    {
        var node=new GameObject("Minimap",typeof(RectTransform),typeof(CanvasRenderer));
        var rect=(RectTransform)node.transform;
        rect.SetParent(canvas,false);
        rect.pivot=rect.anchorMin=rect.anchorMax=Vector2.one;
        rect.anchoredPosition=new Vector2(-16,-14);
        rect.sizeDelta=new Vector2(W,H);
        var ui=node.AddComponent<RealmMinimap>();
        ui.raycastTarget=false;
        ui.ground.SetLayerMask(LayerMask.GetMask("Ground"));
        ui.ground.useTriggers=false;
        var label=new GameObject("Mục tiêu",typeof(RectTransform)).AddComponent<Text>();
        label.transform.SetParent(rect,false);
        label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize=13;
        label.alignment=TextAnchor.MiddleCenter;
        label.color=Gold;
        label.raycastTarget=false;
        label.rectTransform.sizeDelta=new Vector2(W-8,20);
        label.rectTransform.anchoredPosition=new Vector2(0,44);
        ui.objective=label;
        return ui;
    }

    internal void Bind(Transform player)
    {
        hero=player;
        realm=FindFirstObjectByType<RealmMap>();
        stations=FindObjectsByType<HubStation>();
        layout=null;
        objective.text="";
        nextScan=0;
        SetVerticesDirty();
    }

    void LateUpdate()
    {
        if(!hero || Time.unscaledTime<nextScan) return;
        nextScan=Time.unscaledTime+.1f;
        position=hero.position;
        center=position;
        if(realm) realm.UpdateMinimap(this);
        SetVerticesDirty();
    }

    internal void Refresh(RealmLayout map,int seals,bool[] locks,int fight,int wave,int total,bool incoming,float recall)
    {
        layout=map;
        closed=locks;
        collected=seals;
        center.x=Mathf.Clamp(position.x,26,RealmLayout.Width-26);
        int pair=(seals>>(position.x<69?0:2))&3;
        objective.text=recall>0 ? $"Về đầu khu  {Mathf.CeilToInt(100*recall/1.2f)}%" :
            !locks[3] ? "Cổng đã mở" :
            fight>=0 ? (incoming ? "Chuẩn bị đợt tiếp" : $"Dọn phòng  {wave}/{total}") :
            position.x>=68 && position.x<79 ? "Đi tiếp sang phải" :
            pair==0 ? "Tìm ấn vàng  ·  Giữ R để về" :
            pair==3 ? "Rương thưởng cạnh cửa" : "Đã mở khóa  ·  Còn 1 ấn";
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if(!hero)return;
        void Bar(float x,float y,float w,float h,Color32 c)
        {
            x-=W; y-=H;
            int i=vh.currentVertCount;
            vh.AddVert(new Vector3(x,y),c,Vector2.zero);
            vh.AddVert(new Vector3(x,y+h),c,Vector2.zero);
            vh.AddVert(new Vector3(x+w,y+h),c,Vector2.zero);
            vh.AddVert(new Vector3(x+w,y),c,Vector2.zero);
            vh.AddTriangle(i,i+1,i+2); vh.AddTriangle(i,i+2,i+3);
        }
        float X(float x)=>W/2+(x-center.x)*4;
        float Y(float y)=>(layout==null?56:40)+(y-center.y)*4;
        void Mark(Vector2 p,Color32 color)
        {
            float x=X(p.x),y=Y(p.y);
            if(x<6 || x>W-6 || y<5 || y>H-(layout==null?7:25))return;
            Bar(x-4,y-4,8,8,Ink);
            Bar(x-3,y-3,6,6,color);
        }
        Bar(0,0,W,H,Ink);
        Bar(0,H-2,W,2,Gold);
        if(layout!=null)
        {
            foreach(var (a,b,y,deck) in layout.spans)
            {
                float left=Mathf.Max(6,X(a)),right=Mathf.Min(W-6,X(b));
                if(left<right && Y(y)>4 && Y(y)<H-24)
                    Bar(left,Y(y),right-left,deck?1:3,Stone);
            }
            for(int i=0;i<4;i++)
            {
                if(closed[i]) Mark(new Vector2(layout.doorX[i],1),Red);
                if((collected&(1<<i))==0) Mark(layout.seals[i],Gold);
            }
            Mark(layout.portal,Mint);
        }
        else
        {
            // Sample walkable surfaces, including moving platforms in the tower.
            for(int x=8;x<W-8;x+=4)
            {
                Vector2 origin=center+new Vector2((x-W/2)/4f,12);
                int count=Physics2D.Raycast(origin,Vector2.down,ground,hits,24);
                for(int i=0;i<count;i++)
                    if(hits[i].fraction>0 && hits[i].normal.y>.5f)
                        Bar(x,Y(hits[i].point.y),4,2,Stone);
            }
            foreach(var station in stations)
                if(station && station.isActiveAndEnabled) Mark(station.transform.position,station is RestRoomShrine?Gold:Mint);
        }
        Mark(position,Color.white);
    }
}
