using UnityEngine;

public class LootDrop : MonoBehaviour
{
    [Header("Danh sach Prefab co the rot")]
    [SerializeField] GameObject[] lootPrefabs;
    [Range(0f, 1f)] [SerializeField] float dropChance = 0.8f;
    [SerializeField] int minCount = 1;
    [SerializeField] int maxCount = 3;

    [Header("Luc vang vat pham")]
    [SerializeField] float popSpreadX = 2.5f;
    [SerializeField] float popForceY = 5.5f;

    Health _health;
    bool _dropped;

    void Awake() => _health = GetComponent<Health>();

    void OnEnable()
    {
        if (_health != null)
            _health.Died += DropLoot;
    }

    void OnDisable()
    {
        if (_health != null)
            _health.Died -= DropLoot;
    }

    public void DropLoot()
    {
        if (_dropped || lootPrefabs == null || lootPrefabs.Length == 0) return;
        _dropped = true;

        if (Random.value > dropChance) return;

        int count = Random.Range(minCount, Mathf.Max(minCount, maxCount) + 1);
        for (int i = 0; i < count; i++)
        {
            var prefab = lootPrefabs[Random.Range(0, lootPrefabs.Length)];
            if (prefab == null) continue;

            var itemObj = Instantiate(prefab, transform.position + Vector3.up * 0.25f, Quaternion.identity);
            Vector2 popVel = new Vector2(Random.Range(-popSpreadX, popSpreadX), popForceY + Random.Range(0f, 1.5f));

            if (itemObj.TryGetComponent(out PickupItem pickup))
            {
                pickup.LaunchPop(popVel);
            }
            else if (itemObj.TryGetComponent(out Rigidbody2D rb))
            {
                rb.linearVelocity = popVel;
            }
        }
    }
}
