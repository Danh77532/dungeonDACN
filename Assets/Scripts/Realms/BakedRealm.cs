using UnityEngine;
using System.Linq;
using static UnityEngine.Mathf;

[assembly:System.Runtime.CompilerServices.InternalsVisibleTo("Assembly-CSharp-Editor")]

[DisallowMultipleComponent]
public sealed class BakedRealm : MonoBehaviour
{
    [Header("Dia hinh va vat can")]
    public Transform terrain, exit;
    public BoxCollider2D[] gates;
    public Transform[] seals, checkpoints;
    public GameObject[] rewards;
    public Transform hazards;
    [Header("Boss rieng cua dai sanh")]
    public CreatureEnemy finalBoss;
    public string bossTitle;
    [Header("Cac lop canh")]
    public Transform sky, middle, foreground;
    public SpriteRenderer[] lamps, wheels;
    [System.Serializable]
    public struct Stream { public Transform line; public int length; }
    public Stream[] streams;
    [HideInInspector] public int firstWing;

    internal RealmLayout Read(int id)
    {
        var map = new RealmLayout(id, 77532, firstWing);
        foreach(var c in terrain.GetComponentsInChildren<BoxCollider2D>())
        {
            Vector2 a=c.transform.TransformPoint(c.offset-c.size*.5f);
            Vector2 b=c.transform.TransformPoint(c.offset+c.size*.5f);
            map.spans.Add((RoundToInt(Min(a.x,b.x)),RoundToInt(Max(a.x,b.x)),RoundToInt(Max(a.y,b.y)),c.usedByEffector));
        }
        foreach(var t in seals) map.seals.Add(t.position);
        for(int i=0;i<4;i++) map.doorX[i]=gates[i].transform.position.x;
        map.portal=exit.position;
        map.stations=checkpoints.Append(exit).Select(t=>(Vector2)t.position).ToArray();
        foreach(var d in GetComponentsInChildren<RealmMachine>())
        {
            var p=d.transform.position;
            map.devices.Add((d.type,p.x,p.y,d.size));
        }
        foreach(Transform t in hazards)
            if(t.gameObject.activeSelf) map.spikes.Add((FloorToInt(t.position.x),FloorToInt(t.position.y)));
        return map;
    }

    internal bool Valid => terrain && exit && sky && middle && foreground && hazards &&
        gates.Length==4 && gates.All(g=>g) && seals.Length==4 && seals.All(s=>s) &&
        checkpoints.Length==2 && checkpoints.All(c=>c) && rewards.Length==4;
}
