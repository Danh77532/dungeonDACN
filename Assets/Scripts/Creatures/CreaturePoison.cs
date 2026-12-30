using UnityEngine;

// Re-entering the smoke refreshes a single timer instead of stacking coroutines.
public sealed class CreaturePoison : MonoBehaviour
{
    Health victim;
    CreatureArt art;
    int amount;
    float until, nextTick, nextMote;

    public static void Infect(Health victim,CreatureArt art,int damage)
    {
        if(!victim.TryGetComponent(out CreaturePoison status))
        {
            status=victim.gameObject.AddComponent<CreaturePoison>();
            status.victim=victim;
            status.art=art;
            status.nextTick=Time.time+.55f;
        }
        status.amount=Mathf.Max(status.amount,damage);
        status.until=Time.time+4.2f;
    }

    void Update()
    {
        if(!victim || victim.Current<=0 || Time.time>=until){Destroy(this);return;}
        if(Time.time>=nextMote)
        {
            nextMote=Time.time+.38f;
            var p=transform.position+new Vector3(.37f*Mathf.Sin(Time.time*7),.62f);
            CreatureEffect.Flash(art,p,Color.white,.41f,CreatureFx.Poison,.52f);
        }
        if(Time.time<nextTick)return;
        nextTick=Time.time+1;
        if(!victim.IsInvincible)
        {
            victim.TakeDamage(new DamageInfo{Source=gameObject,Amount=amount,IsPoison=true});
            CreatureEffect.Flash(art,transform.position+Vector3.up,Color.green,.7f);
        }
    }
}
