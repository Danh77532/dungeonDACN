using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Collider2D))]
public class OneWayDropThrough : MonoBehaviour
{
    [Header("Tut xuong san One-Way (S / Down + Space)")]
    [SerializeField] float ignoreCollisionTime = 0.28f;
    [SerializeField] float dropDownSpeed = -4.5f;
    [SerializeField] Transform groundCheck;
    [SerializeField] Vector2 checkBoxSize = new Vector2(0.5f, 0.2f);
    [SerializeField] LayerMask groundLayer;

    readonly List<Collider2D> _ignoredPlatforms = new List<Collider2D>();
    Collider2D _playerCollider;
    PlayerMovement _movement;
    PlayerInputReader _input;

    void Awake()
    {
        _playerCollider = GetComponent<Collider2D>();
        _movement = GetComponent<PlayerMovement>();
        _input = GetComponent<PlayerInputReader>();

        if (groundCheck == null)
        {
            var gc = transform.Find("GroundCheck");
            if (gc != null) groundCheck = gc;
        }

        if (groundLayer.value == 0)
        {
            int gLayer = LayerMask.NameToLayer("Ground");
            if (gLayer >= 0) groundLayer = 1 << gLayer;
        }
    }

    void OnEnable()
    {
        if (_input != null)
            _input.JumpPressed += OnJumpPressed;
    }

    void OnDisable()
    {
        if (_input != null)
            _input.JumpPressed -= OnJumpPressed;

        RestoreAllIgnoredPlatforms();
    }

    void Update()
    {
        // Phong truong hop khong co PlayerInputReader thi van bat phim Space truc tiep
        if (_input == null && IsDownHeld() && IsJumpPressedFallback())
            TryDropThrough();
    }

    void OnJumpPressed()
    {
        if (IsDownHeld())
            TryDropThrough();
    }

    public bool TryDropThrough()
    {
        if (_playerCollider == null) return false;
        if (GameManager.Instance != null && GameManager.Instance.IsPausedOrEnded) return false;

        Vector2 checkCenter = groundCheck != null
            ? (Vector2)groundCheck.position
            : new Vector2(_playerCollider.bounds.center.x, _playerCollider.bounds.min.y);

        var hits = Physics2D.OverlapBoxAll(checkCenter, checkBoxSize, 0f, groundLayer);
        var platformsToIgnore = new List<Collider2D>();

        foreach (var hit in hits)
        {
            if (hit == null || hit == _playerCollider) continue;

            bool isOneWay = hit.usedByEffector && hit.GetComponent<PlatformEffector2D>() != null;
            if (!isOneWay && hit.attachedRigidbody != null)
                isOneWay = hit.attachedRigidbody.GetComponent<PlatformEffector2D>() != null;

            if (isOneWay && !platformsToIgnore.Contains(hit))
                platformsToIgnore.Add(hit);
        }

        if (platformsToIgnore.Count == 0)
            return false;

        if (_movement != null)
            _movement.ConsumeJumpForDrop(dropDownSpeed);

        StartCoroutine(IgnorePlatformsRoutine(platformsToIgnore));
        return true;
    }

    IEnumerator IgnorePlatformsRoutine(List<Collider2D> platforms)
    {
        foreach (var col in platforms)
        {
            if (col == null || _playerCollider == null) continue;
            Physics2D.IgnoreCollision(_playerCollider, col, true);
            if (!_ignoredPlatforms.Contains(col))
                _ignoredPlatforms.Add(col);
        }

        yield return new WaitForSeconds(ignoreCollisionTime);

        foreach (var col in platforms)
        {
            if (col != null && _playerCollider != null)
                Physics2D.IgnoreCollision(_playerCollider, col, false);
            _ignoredPlatforms.Remove(col);
        }
    }

    void RestoreAllIgnoredPlatforms()
    {
        if (_playerCollider != null)
        {
            foreach (var col in _ignoredPlatforms)
            {
                if (col != null)
                    Physics2D.IgnoreCollision(_playerCollider, col, false);
            }
        }
        _ignoredPlatforms.Clear();
    }

    static bool IsDownHeld()
    {
#if ENABLE_INPUT_SYSTEM
        bool kbDown = Keyboard.current != null &&
            (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed);
        bool gpDown = Gamepad.current != null &&
            (Gamepad.current.dpad.down.isPressed || Gamepad.current.leftStick.ReadValue().y < -0.5f);
        return kbDown || gpDown;
#else
        return Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
#endif
    }

    static bool IsJumpPressedFallback()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Space);
#endif
    }
}
