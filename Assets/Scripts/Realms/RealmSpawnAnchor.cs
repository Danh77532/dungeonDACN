using UnityEngine;

// Place this marker at floor level, or at the bottom of the flying enemy.
[DisallowMultipleComponent]
public sealed class RealmSpawnAnchor : MonoBehaviour
{
    public enum Role { Ground, Air, Elite, Spikes, Item }
    public Role role;
    [Tooltip("Trong đấu trường, chọn đợt xuất hiện. Ngoài cửa là điểm tuần tra.")]
    [Min(1)] public int wave=1;
    [Min(0)] public float patrolRadius=1.5f;

    internal static void Draw(Vector3 feet,Role role)
    {
        Color c=role switch {
            Role.Air=>Color.cyan,Role.Elite=>new Color(1,.5f,.05f),
            Role.Spikes=>Color.red,Role.Item=>Color.yellow,_=>new Color(.27f,1,.46f)};
        Gizmos.color=c;
        Gizmos.DrawWireSphere(feet+Vector3.up*.18f,.18f);
        Gizmos.DrawLine(feet-Vector3.right*.65f,feet+Vector3.right*.65f);
#if UNITY_EDITOR
        UnityEditor.Handles.Label(feet+Vector3.up*.45f,role.ToString());
#endif
    }
    void OnDrawGizmos(){if(!Application.isPlaying) Draw(transform.position,role);}
}
