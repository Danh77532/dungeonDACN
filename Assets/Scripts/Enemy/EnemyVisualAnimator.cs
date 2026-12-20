using UnityEngine;

// Dieu khien Animator tren object con Visual ma khong can sua code AI hay Hitbox goc
public class EnemyVisualAnimator : MonoBehaviour
{
    [Header("Tham chieu (tu dong tim neu de trong)")]
    [SerializeField] Rigidbody2D targetRb;
    [SerializeField] SpriteRenderer targetSprite;
    [SerializeField] Animator animator;

    static readonly int SpeedHash = Animator.StringToHash("Speed");
    static readonly int AttackHash = Animator.StringToHash("Attack");
    static readonly int MeleeHash = Animator.StringToHash("Melee");

    bool _hasSpeed;
    bool _hasAttack;
    bool _hasMelee;
    bool _wasTelegraphing;

    void Awake()
    {
        if (targetRb == null) targetRb = GetComponentInParent<Rigidbody2D>();
        if (targetSprite == null) targetSprite = GetComponent<SpriteRenderer>();
        if (animator == null) animator = GetComponent<Animator>();

        if (animator != null)
        {
            foreach (var p in animator.parameters)
            {
                if (p.nameHash == SpeedHash) _hasSpeed = true;
                else if (p.nameHash == AttackHash) _hasAttack = true;
                else if (p.nameHash == MeleeHash) _hasMelee = true;
            }
        }
    }

    void Update()
    {
        if (animator == null) return;

        if (_hasSpeed && targetRb != null)
            animator.SetFloat(SpeedHash, Mathf.Abs(targetRb.linearVelocity.x));

        if (targetSprite == null) return;

        Color c = targetSprite.color;
        bool isCyan = c.b > 0.85f && c.g > 0.85f && c.r < 0.2f;
        bool isYellow = c.r > 0.85f && c.g > 0.85f && c.b < 0.2f;
        bool telegraph = isCyan || isYellow;

        if (telegraph && !_wasTelegraphing)
        {
            if (isCyan && _hasMelee)
                animator.SetTrigger(MeleeHash);
            else if (_hasAttack)
                animator.SetTrigger(AttackHash);
        }

        _wasTelegraphing = telegraph;
    }
}
