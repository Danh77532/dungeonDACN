using UnityEngine;

public sealed class GuardHealthStrip : MonoBehaviour
{
    Health hp;
    bool elite;
    float width,shownUntil,lag=1;
    readonly Color gold = new Color32(255,195,74,255);
    LineRenderer frame,back,loss,life,crest;

    public void Bind(Health health,bool captain)
    {
        hp = health;
        elite = captain;
        width = elite ? 1.95f : 1.55f;
        frame = Bar("Vien",elite ? gold : new Color32(177,184,206,255),.19f,11);
        back = Bar("Nen",new Color32(24,13,32,255),.145f,12);
        loss = Bar("Mau mat",Color.white,.094f,13);
        life = Bar("Sinh luc",new Color32(245,55,80,255),.094f,14);
        life.endColor = elite ? new Color32(255,134,46,255) : new Color32(255,98,113,255);
        if (elite) crest = Bar("Huy hieu",gold,.13f,15);
        hp.Changed += Changed;
    }

    void OnDestroy()
    {
        if (hp) hp.Changed -= Changed;
    }

    LineRenderer Bar(string label,Color tint,float height,int order)
    {
        var go = new GameObject(label);
        go.transform.SetParent(transform,false);
        var line = go.AddComponent<LineRenderer>();
        line.sharedMaterial = GetComponent<SpriteRenderer>().sharedMaterial;
        line.useWorldSpace = true;
        line.positionCount = 2;
        line.startColor = line.endColor = tint;
        line.startWidth = line.endWidth = height;
        line.sortingOrder = order;
        line.enabled = false;
        return line;
    }

    void Changed(int current,int max) => shownUntil = Time.time+4;

    void LateUpdate()
    {
        if (!hp || !frame) return;
        bool show = hp.Current > 0 && (Time.time < shownUntil || (elite && hp.Current < hp.Max));
        frame.enabled = back.enabled = loss.enabled = life.enabled = show;
        if (crest) crest.enabled = show;
        if (!show) return;
        float ratio = hp.Current/(float)hp.Max;
        lag = Mathf.MoveTowards(lag,ratio,Time.deltaTime*.78f);
        var p = transform.position + Vector3.up*(elite ? 1.68f : 1.39f) - Vector3.right*width*.5f;
        void Draw(LineRenderer line,float pad,float fraction)
        {
            line.SetPosition(0,p-Vector3.right*pad);
            line.SetPosition(1,p+Vector3.right*(width*fraction+pad));
        }
        Draw(frame,.055f,1);
        Draw(back,.033f,1);
        Draw(loss,0,lag);
        Draw(life,0,ratio);
        if (crest)
        {
            crest.SetPosition(0,p+new Vector3(-.21f,-.06f));
            crest.SetPosition(1,p+new Vector3(-.09f,.06f));
        }
    }
}