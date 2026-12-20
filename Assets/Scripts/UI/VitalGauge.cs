using UnityEngine;
using UnityEngine.UI;

// Ve khung vat goc va mat ngoc truc tiep tren Canvas.
public sealed class VitalGauge : MaskableGraphic
{
    static readonly Color32 Shadow = new(12,10,26,255), Gold = new(231,173,78,255), Light = new(255,235,169,255);
    bool boss;
    float ratio=1,lag=1,hold;
    public float Fraction => ratio;

    public void SetLife(int current,int max,bool guardian)
    {
        boss = guardian;
        raycastTarget = false;
        float value = Mathf.Clamp01(current/(float)Mathf.Max(1,max));
        if (value<ratio) hold = Time.unscaledTime+.21f;
        ratio = value;
        lag = Mathf.Max(lag,ratio);
        SetVerticesDirty();
    }

    void Update()
    {
        if (lag<=ratio || Time.unscaledTime<hold) return;
        lag = Mathf.MoveTowards(lag,ratio,Time.unscaledDeltaTime*.82f);
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = rectTransform.rect;
        float w=rect.width, h=rect.height;
        if (w<70 || h<10) return;
        float y = rect.center.y;
        Color32 accent = boss ? new Color32(255,78,74,255) : new Color32(72,239,255,255);
        Color32 steel = boss ? Gold : new Color32(113,189,213,255);
        void Quad(float left,float right,float lo,float hi,float slant,Color32 bottom,Color32 top)
        {
            if (right<=left) return;
            int i=mesh.currentVertCount;
            mesh.AddVert(new Vector3(rect.xMin+left,y+lo),bottom,Vector2.zero);
            mesh.AddVert(new Vector3(rect.xMin+left+slant,y+hi),top,Vector2.zero);
            mesh.AddVert(new Vector3(rect.xMin+right+slant,y+hi),top,Vector2.zero);
            mesh.AddVert(new Vector3(rect.xMin+right,y+lo),bottom,Vector2.zero);
            mesh.AddTriangle(i,i+1,i+2);
            mesh.AddTriangle(i,i+2,i+3);
        }
        void Gem(float x,float r,Color32 shade,Color32 shine)
        {
            int i=mesh.currentVertCount;
            float a=rect.xMin+x;
            mesh.AddVert(new Vector3(a-r,y),shade,Vector2.zero);
            mesh.AddVert(new Vector3(a,y+r),shine,Vector2.zero);
            mesh.AddVert(new Vector3(a+r,y),shade,Vector2.zero);
            mesh.AddVert(new Vector3(a,y-r),shade,Vector2.zero);
            mesh.AddTriangle(i,i+1,i+2);
            mesh.AddTriangle(i,i+2,i+3);
        }
        float half=h*.5f;
        Quad(7,w-14,-half,half,7,Shadow,Shadow);
        Quad(9,w-16,2-half,half-2,7,steel,Light);
        Quad(11,w-18,4-half,half-4,7,Shadow,new Color32(56,27,50,255));
        float x0=23, length=w-46, top=half-7;
        float end=x0+length*ratio;
        Quad(x0,x0+length*lag,-top,top,0,new Color32(186,89,42,255),Light);
        Quad(x0,end,-top,top,0,new Color32(130,9,46,255),new Color32(253,64,78,255));
        Quad(x0,end,top-3,top,0,new Color32(249,78,79,255),new Color32(255,159,113,255));
        if (ratio>0) Quad(Mathf.Max(x0,end-2),end,-top,top,0,Gold,Light);
        int count=boss ? 10 : 5;
        for (int i=1;i<count;i++)
        {
            float x=x0+length*i/count;
            Quad(x-1,x+1,-top,-top+5,1,Shadow,Gold);
            if (boss && i==5) Gem(x,4,Gold,Light);
        }
        for (int i=0;i<2;i++)
        {
            float x=i==0 ? 12 : w-12;
            float r=boss || i==0 ? half+3 : half*.67f;
            Gem(x,r,Shadow,Shadow);
            Gem(x,r-2,steel,Light);
            Gem(x,r-5,Shadow,Shadow);
            Gem(x,r-8,accent,Color.white);
        }
    }
}