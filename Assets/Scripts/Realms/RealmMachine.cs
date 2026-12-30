using UnityEngine;
public sealed class RealmMachine : MonoBehaviour
{
    [SerializeField] internal RealmLayout.Device type;
    [Min(1)] public int size=3;
    void OnDrawGizmos()
    {
        Gizmos.color=Color.cyan;
        Gizmos.DrawWireCube(transform.position+Vector3.right*size*.5f,new Vector3(size,.4f,.1f));
    }
}
