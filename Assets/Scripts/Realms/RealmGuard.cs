using UnityEngine;

[RequireComponent(typeof(Health))]
public sealed class RealmGuard : MonoBehaviour
{
    [Header("Khu vuc -1 la tuan tra, 0 va 1 la dau truong")]
    [Range(-1,1)] public int wing=-1;
    [Min(1)] public int wave=1;
    [Min(.1f)] public float radius=2;
    public bool elite;

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        if(!Application.isPlaying) RealmSpawnAnchor.Draw(transform.position-Vector3.up*.53f,
            elite ? RealmSpawnAnchor.Role.Elite : RealmSpawnAnchor.Role.Ground);
    }
#endif

    internal Health Activate(Health hero,Projectile ammo)
    {
        float x=transform.position.x;
        gameObject.SetActive(true);
        NightGuard.Assign(gameObject,elite,x-radius,x+radius,hero,ammo);
        return GetComponent<Health>();
    }
}
