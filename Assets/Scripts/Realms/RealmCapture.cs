using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

internal sealed partial class RealmArt
{
    // Tach tung phan cua lop dia hinh thanh sprite rieng, giu moc o mat san.
    internal readonly List<(string kind, int x,int y,int width,SpriteRenderer image)> pieces=new();
    internal Transform SkyLayer=>sky;
    internal Transform MiddleLayer=>middle;
    internal Transform ForegroundLayer=>curtain;
    internal List<SpriteRenderer> Lamps=>lamps;
    internal List<SpriteRenderer> Wheels=>wheels;
    internal List<(Transform line,int x,int y,int length)> Streams=>streams;

    void CutPiece(string kind,int x,int y,int width=0)
    {
        if(!capture) return;
        if(kind=="OneWay") Rails(x,x+width,y);
        int l=W,r=-1,b=H,t=-1;
        int lo=Max(0,X+x*P-128),hi=Min(W,X+(x+width)*P+128);
        for(int j=0;j<H;j++)
        for(int i=lo;i<hi;i++)
        {
            if(pixels[j*W+i].a==0) continue;
            l=Min(l,i);r=Max(r,i);b=Min(b,j);t=Max(t,j);
        }
        int w=r-l+1,h=t-b+1;
        if(w<=0 || h<=0) throw new System.InvalidOperationException(kind);
        var data=new Color32[w*h];
        for(int j=0;j<h;j++)
            System.Array.Copy(pixels,(b+j)*W+l,data,j*w,w);
        var sr=Show(kind,SpriteOf(data,w,h,false),(l-X)/(float)P,(b-Y)/(float)P,
            kind=="OneWay"?-5:kind=="Ground"?-7:-6);
        pieces.Add((kind,x,y,width,sr));
        System.Array.Clear(pixels,0,pixels.Length);
    }
}
