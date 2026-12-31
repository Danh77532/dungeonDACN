using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Health), typeof(Rigidbody2D))]
public class PlayerReaction : MonoBehaviour
{
    [SerializeField] PlayerMovement movement;
    [SerializeField] MeleeAttack melee;
    [SerializeField] SpriteRenderer sprite;
    [SerializeField] float stunTime = 0.25f;

    Health _health;
    Rigidbody2D _rb;

    void Awake()
    {
        _health = GetComponent<Health>();
        _rb = GetComponent<Rigidbody2D>();
        if (sprite == null) sprite = GetComponentInChildren<SpriteRenderer>();
    }

    void OnEnable()
    {
        _health.Damaged += OnDamaged;
        _health.Died += OnDied;
    }

    void OnDisable()
    {
        _health.Damaged -= OnDamaged;
        _health.Died -= OnDied;
    }

    void OnDamaged(DamageInfo info)
    {
        if (info.IsPoison) return; // Poison must not interrupt jumps or reset velocity.
        movement.Stun(stunTime);
        _rb.linearVelocity = info.Knockback;
        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.DoHitstop(0.05f);
            GameFeelManager.Instance.DoCameraShake(0.35f);
        }
        StartCoroutine(Blink(_health.InvincibleTime));
    }

    IEnumerator Blink(float duration)
    {
        float end = Time.time + duration;
        while (Time.time < end)
        {
            sprite.enabled = !sprite.enabled;
            yield return new WaitForSeconds(0.1f);
        }
        sprite.enabled = true;
    }

    void OnDied()
    {
        StopAllCoroutines();
        sprite.enabled = true;
        sprite.color = Color.gray;
        movement.enabled = false;
        melee.enabled = false;
        _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
    }
}
