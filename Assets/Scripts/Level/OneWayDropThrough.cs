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
    [SerializeField] float ignoreCollisionTime = 0.35f;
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

    void OnDisable()
    {
        StopAllCoroutines();
        RestoreAllIgnoredPlatforms();
    }

    void Update()
    {
        // Phong truong hop khong co PlayerInputReader thi van bat phim Space truc tiep
        if (_input == null && IsDownHeld() && IsJumpPressedFallback())
            TryDropThrough();
    }

    public bool TryConsumeJump() => isActiveAndEnabled && IsDownHeld() && TryDropThrough();

    public bool TryDropThrough()
    {
        if (_playerCollider == null || _ignoredPlatforms.Count > 0) return false;
        if (_movement != null && _movement.IsDashing) return false;
        if (GameManager.Instance != null && GameManager.Instance.IsPausedOrEnded) return false;

        int mask = groundLayer.value != 0 ? groundLayer.value : ~0;
        var platformsToIgnore = new List<Collider2D>();

        // 1. Check direct contacts first (most reliable for Tilemap CompositeCollider2D)
        var contactBuffer = new List<Collider2D>();
        var filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(mask);
        int contactCount = _playerCollider.GetContacts(filter, contactBuffer);
        for (int i = 0; i < contactCount; i++)
            TryAddOneWayPlatform(contactBuffer[i], platformsToIgnore);

        // 2. Also overlap-check just below the exact collider bottom
        if (platformsToIgnore.Count == 0)
        {
            Bounds b = _playerCollider.bounds;
            Vector2 checkCenter = new Vector2(b.center.x, b.min.y - 0.05f);
            Vector2 boxSize = new Vector2(Mathf.Max(checkBoxSize.x, b.size.x * 0.9f), Mathf.Max(checkBoxSize.y, 0.35f));

            var hits = Physics2D.OverlapBoxAll(checkCenter, boxSize, 0f, mask);
            foreach (var hit in hits)
                TryAddOneWayPlatform(hit, platformsToIgnore);
        }

        if (platformsToIgnore.Count == 0)
            return false;

        if (_movement != null)
            _movement.ConsumeJumpForDrop(dropDownSpeed);

        StartCoroutine(IgnorePlatformsRoutine(platformsToIgnore));
        return true;
    }

    void TryAddOneWayPlatform(Collider2D col, List<Collider2D> targetList)
    {
        if (col == null || col == _playerCollider || col.isTrigger || !col.usedByEffector) return;
        if (targetList.Contains(col) || Physics2D.GetIgnoreCollision(_playerCollider, col)) return;

        var effector = col.GetComponent<PlatformEffector2D>();
        if (effector == null && col.attachedRigidbody != null)
            effector = col.attachedRigidbody.GetComponent<PlatformEffector2D>();

        if (effector != null && effector.isActiveAndEnabled && effector.useOneWay)
            targetList.Add(col);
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
