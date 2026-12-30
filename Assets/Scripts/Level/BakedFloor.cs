using UnityEngine;
using UnityEngine.Tilemaps;

// Thu tu mang linh cung la ma trong ban luu va goi tin co-op.
[DisallowMultipleComponent]
public sealed class BakedFloor : MonoBehaviour
{
    [Range(0,4)] public int index;
    public Tilemap ground,wood;
    public Transform boss,exit;
    public Transform architecture;
    public Health[] guards;
    public BoxCollider2D arena;
    public GameObject leftDoor,rightDoor;
    public bool Valid => ground && wood && boss && exit && guards!=null && guards.Length==16 && arena && leftDoor && rightDoor;

    void OnDrawGizmos()
    {
        if(Application.isPlaying) return;
        Gizmos.color=Color.red;
        if(boss) Gizmos.DrawWireCube(boss.position,new Vector3(2,3,1));
        Gizmos.color=Color.cyan;
        if(exit) Gizmos.DrawWireCube(exit.position,new Vector3(2,3,1));
    }
}
