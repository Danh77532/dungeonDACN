using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PendulumTrap : MonoBehaviour
{
    [Header("Chuyen dong con lac (Mathf.Sin)")]
    [SerializeField] float maxAngle = 55f;
    [SerializeField] float swingSpeed = 2.4f;
    [SerializeField] float phaseOffset;

    [Header("Sat thuong & Hat vang")]
    [SerializeField] int damage = 18;
    [SerializeField] float knockbackX = 7.5f;
    [SerializeField] float knockbackY = 4.5f;
    [SerializeField] float damageCooldown = 0.75f;
    [SerializeField] LayerMask targetLayers;

    [Header("Chi de ve Gizmo trong Scene")]
    [SerializeField] float gizmoArmLength = 2.5f;

    readonly Dictionary<IDamageable, float> _nextHitTimes = new Dictionary<IDamageable, float>();
    Rigidbody2D _rb;
    float _startAngleZ;

    void Reset()
    {
        ConfigureKinematicBody();
        int pLayer = LayerMask.NameToLayer("Player");
        if (pLayer >= 0) targetLayers = 1 << pLayer;
    }

    void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        ConfigureKinematicBody();
        _startAngleZ = transform.eulerAngles.z;

        if (targetLayers.value == 0)
        {
            int pLayer = LayerMask.NameToLayer("Player");
            if (pLayer >= 0) targetLayers = 1 << pLayer;
        }
    }

    void ConfigureKinematicBody()
    {
        var rb = GetComponent<Rigidbody2D>();
        if (rb == null) return;
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
    }

    void FixedUpdate()
    {
        float angle = _startAngleZ + Mathf.Sin(Time.fixedTime * swingSpeed + phaseOffset) * maxAngle;
        if (_rb != null)
            _rb.MoveRotation(angle);
        else
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    void OnTriggerEnter2D(Collider2D other) => TryDealDamage(other);
    void OnTriggerStay2D(Collider2D other) => TryDealDamage(other);

    void TryDealDamage(Collider2D other)
    {
        if (other == null) return;
        if (targetLayers.value != 0 && (targetLayers.value & (1 << other.gameObject.layer)) == 0)
            return;

        var health = other.GetComponentInParent<Health>();
        if (health != null && (health.Current <= 0 || health.IsInvincible))
            return;

        var target = other.GetComponentInParent<IDamageable>();
        if (target == null) return;

        if (_nextHitTimes.TryGetValue(target, out float readyTime) && Time.time < readyTime)
            return;

        _nextHitTimes[target] = Time.time + damageCooldown;

        float swingVelocityDir = Mathf.Cos(Time.time * swingSpeed + phaseOffset);
        float pushDir = Mathf.Abs(other.transform.position.x - transform.position.x) > 0.1f
            ? Mathf.Sign(other.transform.position.x - transform.position.x)
            : (swingVelocityDir >= 0f ? 1f : -1f);

        target.TakeDamage(new DamageInfo
        {
            Amount = damage,
            Knockback = new Vector2(pushDir * knockbackX, knockbackY),
            Source = gameObject
        });
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Vector3 pivot = transform.position;
        Quaternion leftRot = Quaternion.Euler(0f, 0f, -maxAngle);
        Quaternion rightRot = Quaternion.Euler(0f, 0f, maxAngle);
        Vector3 leftTip = pivot + (leftRot * Vector3.down) * gizmoArmLength;
        Vector3 rightTip = pivot + (rightRot * Vector3.down) * gizmoArmLength;
        Vector3 centerTip = pivot + Vector3.down * gizmoArmLength;

        Gizmos.DrawLine(pivot, leftTip);
        Gizmos.DrawLine(pivot, rightTip);
        Gizmos.DrawLine(leftTip, centerTip);
        Gizmos.DrawLine(centerTip, rightTip);
        Gizmos.DrawWireSphere(centerTip, 0.3f);
    }
}
