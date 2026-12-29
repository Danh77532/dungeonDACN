using UnityEngine;

[DisallowMultipleComponent]
public class DestructibleProp : MonoBehaviour, IDamageable
{
    [Header("Do ben va hieu ung vo")]
    [SerializeField, Range(1, 2)] int hitsToBreak = 1;
    [SerializeField] GameObject breakVfxPrefab;
    [SerializeField, Min(0.1f)] float vfxLifetime = 2f;

    int _hits;
    int _lastHitFrame = -1;

    public void TakeDamage(DamageInfo info)
    {
        if (!isActiveAndEnabled || info.Amount <= 0 || info.Source == null) return;
        if (info.Source.GetComponentInParent<PlayerInputReader>() == null) return;

        // Mot nhat chem co the cham nhieu collider cua cung mot vat.
        if (_lastHitFrame == Time.frameCount || _hits >= hitsToBreak) return;
        _lastHitFrame = Time.frameCount;
        if (++_hits < hitsToBreak) return;

        if (breakVfxPrefab != null)
            Destroy(Instantiate(breakVfxPrefab, transform.position, Quaternion.identity), vfxLifetime);
        if (TryGetComponent(out LootDrop loot))
            loot.DropLoot();
        Destroy(gameObject);
    }
}
