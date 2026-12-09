using System.Collections;
using UnityEngine;

public enum PickupType { HealthPotion, Key, Coin }

[RequireComponent(typeof(Collider2D))]
public class PickupItem : MonoBehaviour
{
    [Header("Cau hinh vat pham")]
    [SerializeField] PickupType itemType = PickupType.Coin;
    [SerializeField] int amount = 1;
    [SerializeField] LayerMask playerLayer;

    [Header("Hieu ung nhap nho & nam cham")]
    [SerializeField] float bobAmplitude = 0.12f;
    [SerializeField] float bobFrequency = 3.5f;
    [SerializeField] float magnetRadius = 1.8f;
    [SerializeField] float magnetSpeed = 9f;

    Vector3 _basePos;
    Transform _magnetTarget;
    bool _isPopping;
    bool _collected;
    float _pickupReadyTime;
    float _phaseOffset;

    void Reset()
    {
        var col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;

        int pLayer = LayerMask.NameToLayer("Player");
        if (pLayer >= 0) playerLayer = 1 << pLayer;
    }

    void Awake()
    {
        _basePos = transform.position;
        _phaseOffset = Random.Range(0f, Mathf.PI * 2f);
        if (playerLayer.value == 0)
        {
            int pLayer = LayerMask.NameToLayer("Player");
            if (pLayer >= 0) playerLayer = 1 << pLayer;
        }
    }

    void Update()
    {
        if (_collected || _isPopping) return;

        if (Time.time >= _pickupReadyTime && magnetRadius > 0f)
        {
            if (_magnetTarget == null)
            {
                var hit = Physics2D.OverlapCircle(transform.position, magnetRadius, playerLayer);
                if (hit != null) _magnetTarget = hit.transform;
            }

            if (_magnetTarget != null)
            {
                transform.position = Vector3.MoveTowards(
                    transform.position, _magnetTarget.position, magnetSpeed * Time.deltaTime);
                return;
            }
        }

        float offsetY = Mathf.Sin(Time.time * bobFrequency + _phaseOffset) * bobAmplitude;
        transform.position = new Vector3(_basePos.x, _basePos.y + offsetY, _basePos.z);
    }

    public void LaunchPop(Vector2 initialVelocity)
    {
        _pickupReadyTime = Time.time + 0.25f;
        StartCoroutine(PopRoutine(initialVelocity));
    }

    IEnumerator PopRoutine(Vector2 vel)
    {
        _isPopping = true;
        int groundMask = 1 << LayerMask.NameToLayer("Ground");
        float gravity = 18f;
        float elapsed = 0f;

        while (elapsed < 0.45f)
        {
            float dt = Time.deltaTime;
            vel.y -= gravity * dt;
            Vector3 step = (Vector3)(vel * dt);

            if (vel.y < 0f && groundMask != 0)
            {
                var hit = Physics2D.Raycast(transform.position, Vector2.down, Mathf.Abs(step.y) + 0.25f, groundMask);
                if (hit.collider != null)
                {
                    transform.position = new Vector3(transform.position.x, hit.point.y + 0.35f, transform.position.z);
                    break;
                }
            }

            transform.position += step;
            elapsed += dt;
            yield return null;
        }

        _basePos = transform.position;
        _isPopping = false;
    }

    void OnTriggerEnter2D(Collider2D other) => TryPickup(other);
    void OnTriggerStay2D(Collider2D other) => TryPickup(other);

    void TryPickup(Collider2D other)
    {
        if (_collected || Time.time < _pickupReadyTime || other == null) return;
        if (playerLayer.value != 0 && (playerLayer.value & (1 << other.gameObject.layer)) == 0)
            return;

        switch (itemType)
        {
            case PickupType.HealthPotion:
                var health = other.GetComponentInParent<Health>();
                if (health == null) return;
                health.Heal(amount);
                break;

            case PickupType.Key:
                var invKey = GetOrAddInventory(other);
                invKey.AddKey(amount);
                break;

            case PickupType.Coin:
                var invCoin = GetOrAddInventory(other);
                invCoin.AddCoins(amount);
                break;
        }

        _collected = true;
        Destroy(gameObject);
    }

    static PlayerInventory GetOrAddInventory(Collider2D playerCol)
    {
        var inv = playerCol.GetComponentInParent<PlayerInventory>();
        if (inv != null) return inv;

        var rb = playerCol.attachedRigidbody;
        GameObject root = rb != null ? rb.gameObject : playerCol.gameObject;
        return root.AddComponent<PlayerInventory>();
    }
}
