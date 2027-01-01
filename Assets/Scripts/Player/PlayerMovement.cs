using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] PlayerInputReader input;
    [SerializeField] Transform groundCheck;
    [SerializeField] Vector2 groundCheckSize = new(0.4f, 0.06f);
    [SerializeField] LayerMask groundLayer;

    [Header("Move")]
    [SerializeField] float moveSpeed = 8f;
    [SerializeField] float acceleration = 90f;

    [Header("Jump")]
    [SerializeField] float jumpSpeed = 15f;
    [SerializeField] float coyoteTime = 0.1f;
    [SerializeField] float jumpBufferTime = 0.1f;

    Rigidbody2D _rb;
    Collider2D _col;
    float _coyote, _jumpBuffer;
    bool _cutJump;
    float _stunUntil;
    internal TowerAscentManager climb;
    Vector3 _baseScale;
    public int FacingDirection { get; private set; } = 1;
    public bool IsGrounded { get; private set; }
    public bool IsDashing { get; set; }
    public Vector2 Velocity => _rb != null ? _rb.linearVelocity : Vector2.zero;

    void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _col = GetComponent<Collider2D>();
        if (!TryGetComponent<PlayerPotions>(out _)) gameObject.AddComponent<PlayerPotions>();
        if (input == null) input = GetComponent<PlayerInputReader>();
        _baseScale = transform.localScale; // nho Scale da dat trong Editor
    }

    void OnEnable()
    {
        if (input == null) input = GetComponent<PlayerInputReader>();
        if (input != null)
        {
            input.JumpPressed += OnJumpPressed;
            input.JumpReleased += OnJumpReleased;
        }
    }
    void OnDisable()
    {
        if (input != null)
        {
            input.JumpPressed -= OnJumpPressed;
            input.JumpReleased -= OnJumpReleased;
        }
    }

    void OnJumpPressed()  => _jumpBuffer = jumpBufferTime;
    void OnJumpReleased() => _cutJump = true;
    internal void ResetAtLanding()
    {
        _stunUntil = _jumpBuffer = _coyote = 0;
        _cutJump = false;
    }
    public void Stun(float duration) => _stunUntil = Time.time + duration;

    public void ConsumeJumpForDrop(float downwardSpeed = -4.5f)
    {
        _jumpBuffer = 0f;
        _coyote = 0f;
        _cutJump = false;
        if (_rb != null)
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, Mathf.Min(_rb.linearVelocity.y, downwardSpeed));
    }
    void FixedUpdate()
    {
        if (IsDashing || Time.time < _stunUntil) return;
        float dt = Time.fixedDeltaTime;
        Vector2 v = _rb.linearVelocity;

        int mask = groundLayer.value != 0 ? groundLayer.value : ~LayerMask.GetMask("Player", "Ignore Raycast");
        bool grounded = false;
        if (v.y <= 0.1f)
        {
            if (groundCheck != null &&
                Physics2D.OverlapBox(groundCheck.position, groundCheckSize, 0f, mask))
            {
                grounded = true;
            }
            else if (_col != null)
            {
                // Always check right below the exact Collider2D bounds so resizing CapsuleCollider2D
                // or standing on OneWay bridges never breaks ground detection or jumping.
                Vector2 boxCenter = new Vector2(_col.bounds.center.x, _col.bounds.min.y - 0.04f);
                Vector2 boxSize = new Vector2(Mathf.Max(0.2f, _col.bounds.size.x * 0.9f), 0.18f);
                grounded = Physics2D.OverlapBox(boxCenter, boxSize, 0f, mask) != null;

                if (!grounded && Mathf.Abs(v.y) < 0.05f && groundLayer.value != 0)
                    grounded = _col.IsTouchingLayers(groundLayer);
            }
        }
        if (climb) grounded = v.y <= .1f && climb.OnPlatform;
        IsGrounded = grounded;

        _coyote = grounded ? coyoteTime : _coyote - dt;
        _jumpBuffer -= dt;

        // Di chuyen ngang
        float bonusSpeed = DungeonDACN.Inventory.GridInventoryManager.Instance != null
            ? DungeonDACN.Inventory.GridInventoryManager.Instance.Stats.BonusMoveSpeed
            : 0f;
        v.x = Mathf.MoveTowards(v.x, input.Move * (moveSpeed + bonusSpeed), acceleration * dt);

        // Nhay
        if (climb && !grounded && climb.WallJump(ref v, _jumpBuffer > 0f))
        {
            _coyote = _jumpBuffer = 0;
            _cutJump = false;
        }
        if (_jumpBuffer > 0f && _coyote > 0f)
        {
            v.y = jumpSpeed;
            AudioManager.Instance?.PlaySfx("02_jump");
            _jumpBuffer = 0f;
            _coyote = 0f;
        }
        if (_cutJump && v.y > 0f) v.y *= 0.5f;
        _cutJump = false;

        if (climb) climb.GuideJump(ref v);
        _rb.linearVelocity = v;

        // Quay mat
        if (Mathf.Abs(input.Move) > 0.01f)
        {
            FacingDirection = input.Move > 0 ? 1 : -1;
            transform.localScale = new Vector3(
                 Mathf.Abs(_baseScale.x) * FacingDirection,
                _baseScale.y,
                _baseScale.z);
        }
    }

    void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(groundCheck.position, groundCheckSize);
    }
}
