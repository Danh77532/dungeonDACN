using UnityEngine;

[RequireComponent(typeof(PlayerMovement))]
public class PlayerAnimation : MonoBehaviour
{
    [SerializeField] Animator animator;
    [SerializeField] MeleeAttack melee;

    PlayerMovement _movement;

    static readonly int SpeedHash = Animator.StringToHash("Speed");
    static readonly int IsGroundHash = Animator.StringToHash("IsGround");
    static readonly int YVelocityHash = Animator.StringToHash("yVelocity");
    static readonly int AttackHash = Animator.StringToHash("Attack");

    bool _hasIsGround;
    bool _hasYVelocity;

    void Awake()
    {
        _movement = GetComponent<PlayerMovement>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (melee == null) melee = GetComponent<MeleeAttack>();

        if (animator != null)
        {
            foreach (var p in animator.parameters)
            {
                if (p.nameHash == IsGroundHash) _hasIsGround = true;
                else if (p.nameHash == YVelocityHash) _hasYVelocity = true;
            }
        }
    }

    void OnEnable()
    {
        if (melee != null) melee.OnAttack += TriggerAttack;
    }

    void OnDisable()
    {
        if (melee != null) melee.OnAttack -= TriggerAttack;
    }

    void Update()
    {
        if (animator == null || _movement.IsDashing) return;

        // Van toc ngang (dung cho Walk / Run)
        float speed = Mathf.Abs(_movement.Velocity.x);
        animator.SetFloat(SpeedHash, speed);

        // Trang thai cham dat
        if (_hasIsGround)
            animator.SetBool(IsGroundHash, _movement.IsGrounded);

        // Van toc doc (phan biet Jump va Fall)
        if (_hasYVelocity)
            animator.SetFloat(YVelocityHash, _movement.Velocity.y);
    }

    void TriggerAttack()
    {
        if (animator != null && !_movement.IsDashing)
            animator.SetTrigger(AttackHash);
    }
}
