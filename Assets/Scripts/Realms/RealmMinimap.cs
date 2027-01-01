using UnityEngine;
using UnityEngine.UI;
using static RealmLayout;

// A local cross-section, always centred on the current wing or battle room.
public sealed class RealmMinimap : MaskableGraphic
{
    RealmLayout map;
    Transform hero;
    Text title,mission;
    Vector2 pos;
    int collected=-1,previous=-1;
    bool[] locks;
    float start;
    static readonly Color32 Gold=new(255,209,119,255), Mint=new(113,255,212,255),
        Red=new(252,92,99,255), Ink=new(12,11,29,224), Fog=new(159,171,195,255);

    internal static RealmMinimap Create(RealmLayout map,Transform hero,Transform canvas)
    {
        var node=new GameObject("Bản đồ",typeof(RectTransform),typeof(CanvasRenderer));
        var rect=(RectTransform)node.transform;
        rect.SetParent(canvas,false);
        rect.SetAsFirstSibling();
        rect.pivot=rect.anchorMin=rect.anchorMax=Vector2.one;
        rect.anchoredPosition=new Vector2(-28,-26);
        rect.sizeDelta=new Vector2(392,205);
        var ui=node.AddComponent<RealmMinimap>();
        ui.raycastTarget=false;
        ui.map=map;
        ui.hero=hero;
        Text Label(string name,int y,int size,Color32 tint)
        {
            var label=new GameObject(name,typeof(RectTransform)).AddComponent<Text>();
            label.transform.SetParent(rect,false);
            label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize=size;
            label.fontStyle=FontStyle.Bold;
            label.alignment=TextAnchor.MiddleCenter;
            label.color=tint;
            label.raycastTarget=false;
            label.rectTransform.sizeDelta=new Vector2(385,36);
            label.rectTransform.anchoredPosition=new Vector2(0,y);
            return label;
        }
        ui.title=Label("Khu vực",81,18,Gold);
        ui.mission=Label("Mục tiêu",-81,18,Mint);
        return ui;
    }

    internal void Refresh(int seals,bool[] closed,int fight,int wave,int total,bool incoming,float recall,string bossTitle)
    {
        float x=hero.position.x;
        int wing=x<69?0:1;
        int pair=seals>>(2*wing)&3;
        int room=x>138 ? 4 : x>79 ? 3 : x>=68 ? 2 : x>=48 ? 1 : 0;
        bool done=!closed[3];
        int state=room*10000+seals*100+wave*10+(incoming?1:0)+(fight+1)*2+(done?6:0);
        Vector2 next=new(Mathf.Round(x*5),Mathf.Round(hero.position.y*4));
        if(next==pos && previous==state && recall==0 && !recalling) return;
        pos=next;locks=closed;collected=seals;
        start=Mathf.Clamp(Mathf.Floor(x)-34,0,Width-68);
        if(previous!=state || recall>0 || recalling)
        {
            previous=state;recalling=recall>0;
            string section=room==2 ? "Trạm nghỉ" : room==4 ? "Đại sảnh" : room==1 ? "Tiền điện" : Wings[map.id,map.order[wing]];
            title.text=$"0{map.id+1}   {Titles[map.id]}   /   {section}";
            bool hasBoss=fight==1 && !string.IsNullOrEmpty(bossTitle);
            string task=hasBoss && wave==total ? "Hạ "+bossTitle :
                hasBoss && incoming && wave+1==total ? "Sắp tới · "+bossTitle :
                incoming ? "Chuẩn bị đợt tiếp theo" :
                fight==1 && map.id==4 && !hasBoss ? "Hạ thủ vệ nhật thực" :
                $"Dọn phòng   ·   Đợt {wave}/{(hasBoss?total-1:total)}";
            mission.text=recalling ? $"Về đầu khu   {Mathf.CeilToInt(100*recall/1.2f)}%" :
                done ? "Cổng đã mở   ·   Nhấn E tại cổng" :
                fight>=0 ? task :
                room==2 ? "Hồi máu tại trạm   ·   Đi tiếp sang phải" :
                room==1 && !closed[1] ? "Đã dọn phòng   ·   Tới trạm nghỉ" :
                pair==0 ? "Chạm 1 ấn vàng   ·   Giữ R về đầu khu" :
                pair==3 ? "Đủ 2 ấn   ·   Rương thưởng cạnh cửa" :
                "Đã mở khóa   ·   Thêm 1 ấn để lấy rương";
        }
        SetVerticesDirty();
    }
    bool recalling;

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if(map==null || locks==null)return;
        void Bar(float x,float y,float w,float h,Color32 c)
        {
            x-=392; y-=205; int i=vh.currentVertCount;
            vh.AddVert(new Vector3(x,y),c,Vector2.zero); vh.AddVert(new Vector3(x,y+h),c,Vector2.zero);
            vh.AddVert(new Vector3(x+w,y+h),c,Vector2.zero); vh.AddVert(new Vector3(x+w,y),c,Vector2.zero);
            vh.AddTriangle(i,i+1,i+2); vh.AddTriangle(i,i+2,i+3);
        }
        float X(float x)=>26+(x-start)*5;
        float Y(float y)=>86+4*y;
        bool Visible(float x)=>x>=start&&x<=start+68;
        Bar(0,0,392,205,Ink);
        Bar(0,203,392,2,Gold); Bar(0,0,392,2,Gold);
        Bar(16,40,360,1,new Color32(112,79,93,255));
        Bar(16,166,360,1,new Color32(112,79,93,255));
        foreach(var (a,b,y,deck) in map.spans)
        {
            float l=Mathf.Max(start,a),r=Mathf.Min(start+68,b);
            if(l<r) Bar(X(l),Y(y),(r-l)*5,deck?2:4,deck ? new Color32(206,143,91,255) : Fog);
        }
        foreach(var d in map.devices)
            if(Visible(d.x)) Bar(X(d.x),Y(d.y)+3,6,4,d.type==Device.Spring || d.type==Device.Ferry?Mint:Red);
        foreach(var (x,y) in map.spikes) if(Visible(x)) Bar(X(x),Y(y)+4,5,4,Red);
        for(int i=0;i<4;i++)
        {
            float gx=map.doorX[i];
            if(Visible(gx)) Bar(X(gx)-2,89,4,locks[i]?29:6,locks[i]?Red:Mint);
            var p=map.seals[i];
            if((collected&(1<<i))!=0 || !Visible(p.x))continue;
            for(int j=-5;j<=5;j++) Bar(X(p.x)-5+Mathf.Abs(j),Y(p.y)+j+2,11-2*Mathf.Abs(j),1,Gold);
        }
        foreach(var p in map.stations) if(Visible(p.x)) Bar(X(p.x)-3,Y(p.y)+5,6,10,Mint);
        float left=X(pos.x/5);
        Bar(left-6,82+pos.y,12,12,Ink); Bar(left-4,84+pos.y,8,8,Color.white);
    }
}
