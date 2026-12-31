using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Attaches and animates the 2D pixel-art Witch spritesheets (Run + Jump, 432x144, 48x48 cells)
/// on the Player's SpriteRenderer. Supports both Inspector assignment and automatic Resources loading.
/// </summary>
[ExecuteAlways]
public class PlayerSpriteAnimator : MonoBehaviour
{
    const int CellWidth = 48;
    const int CellHeight = 48;
    const int FrameCount = 9;

    [Header("Tham chieu (co the de trong de tu dong tim)")]
    [SerializeField] SpriteRenderer targetRenderer;
    [SerializeField] Texture2D runSpriteSheet;
    [SerializeField] Texture2D jumpSpriteSheet;
    [SerializeField] Texture2D attackSpriteSheet;

    [Header("Cau hinh hien thi")]
    [SerializeField, Range(16f, 96f)] float pixelsPerUnit = 38f;
    [SerializeField, Range(0f, 1f)] float pivotY = 0.5f;
    [SerializeField] int sortingOrder = 10;
    [SerializeField] float baseRunFps = 12f;
    [SerializeField] float attackFps = 26f;
    [SerializeField] bool useUnlitMaterial = true;
    [SerializeField] Color spriteTint = Color.white;

    static Material _unlitSpriteMaterial;

    PlayerMovement _movement;
    MeleeAttack _melee;
    Sprite _idleSprite;
    Sprite[] _runSprites;
    Sprite[] _jumpSprites;
    Sprite[] _attackSprites;
    float _runTimer;
    int _runFrame;
    float _attackTimer;
    bool _isAttacking;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoAttach()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        AttachToPlayer();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AttachToPlayer();
    }

    public static void AttachToPlayer()
    {
        var player = GameObject.Find("Player");
        if (player == null) return;

        if (player.GetComponent<PlayerSpriteAnimator>() == null)
            player.AddComponent<PlayerSpriteAnimator>();
    }

    void Awake()
    {
        InitReferences();
        RebuildSprites();
        ApplyIdleSprite();
    }

    void OnEnable()
    {
        InitReferences();
        if (_idleSprite == null)
            RebuildSprites();
        ApplyIdleSprite();
        if (Application.isPlaying && _melee != null)
            _melee.OnAttack += HandleAttack;
    }

    void OnDisable()
    {
        if (_melee != null)
            _melee.OnAttack -= HandleAttack;
    }

    void HandleAttack()
    {
        if (_attackSprites == null || _attackSprites.Length == 0) return;
        _isAttacking = true;
        _attackTimer = 0f;
    }

    void OnValidate()
    {
        InitReferences();
        RebuildSprites();
        ApplyIdleSprite();
    }

    void InitReferences()
    {
        if (_movement == null)
            _movement = GetComponent<PlayerMovement>();

        if (_melee == null)
            _melee = GetComponent<MeleeAttack>();

        if (targetRenderer == null)
            targetRenderer = GetComponent<SpriteRenderer>() ?? GetComponentInChildren<SpriteRenderer>();

        if (runSpriteSheet == null)
            runSpriteSheet = Resources.Load<Texture2D>("Player/witch_run");

        if (jumpSpriteSheet == null)
            jumpSpriteSheet = Resources.Load<Texture2D>("Player/witch_jump");

        if (attackSpriteSheet == null)
            attackSpriteSheet = Resources.Load<Texture2D>("Player/witch_attack");

        if (Application.isPlaying)
        {
            var legacyAnimator = GetComponentInChildren<Animator>();
            if (legacyAnimator != null)
                legacyAnimator.enabled = false;

            var legacyPlayerAnim = GetComponent<PlayerAnimation>();
            if (legacyPlayerAnim != null)
                legacyPlayerAnim.enabled = false;
        }
    }

    public void RebuildSprites()
    {
        if (runSpriteSheet == null) return;

        runSpriteSheet.filterMode = FilterMode.Point;
        runSpriteSheet.wrapMode = TextureWrapMode.Clamp;

        Vector2 pivot = new Vector2(0.5f, pivotY);
        float density=pixelsPerUnit;
        // The witch occupies 32 pixels of the 48-pixel frame in every scene.
        if (TryGetComponent<CapsuleCollider2D>(out var shape) && shape.size.y > 0)
        {
            density = 32f / shape.size.y;
            pivot -= shape.offset * density / CellHeight;
        }
        int row0Y = runSpriteSheet.height - CellHeight;
        int row1Y = runSpriteSheet.height - CellHeight * 2;

        // Row 0, Col 2 = East idle
        _idleSprite = Sprite.Create(
            runSpriteSheet,
            new Rect(2 * CellWidth, row0Y, CellWidth, CellHeight),
            pivot,
            density);
        _idleSprite.name = "Witch_Idle";

        // Row 1, Col 0..8 = East run
        _runSprites = SliceRow(runSpriteSheet, row1Y, pivot, density, "Witch_Run");

        // Jump sheet Row 1, Col 0..8 = East jump
        if (jumpSpriteSheet != null)
        {
            jumpSpriteSheet.filterMode = FilterMode.Point;
            jumpSpriteSheet.wrapMode = TextureWrapMode.Clamp;
            int jumpRow1Y = jumpSpriteSheet.height - CellHeight * 2;
            _jumpSprites = SliceRow(jumpSpriteSheet, jumpRow1Y, pivot, density, "Witch_Jump");
        }
        else
        {
            _jumpSprites = _runSprites;
        }

        // Attack sheet Row 1, Col 0..8 = East staff thrust with red energy pulse
        if (attackSpriteSheet != null)
        {
            attackSpriteSheet.filterMode = FilterMode.Point;
            attackSpriteSheet.wrapMode = TextureWrapMode.Clamp;
            int atkRow1Y = attackSpriteSheet.height - CellHeight * 2;
            _attackSprites = SliceRow(attackSpriteSheet, atkRow1Y, pivot, density, "Witch_Attack");
        }
    }

    Sprite[] SliceRow(Texture2D tex, int y, Vector2 pivot, float density, string prefix)
    {
        var arr = new Sprite[FrameCount];
        for (int col = 0; col < FrameCount; col++)
        {
            arr[col] = Sprite.Create(
                tex,
                new Rect(col * CellWidth, y, CellWidth, CellHeight),
                pivot,
                density);
            arr[col].name = $"{prefix}_{col}";
        }
        return arr;
    }

    void ApplyIdleSprite()
    {
        if (targetRenderer == null || _idleSprite == null) return;
        targetRenderer.sprite = _idleSprite;
        targetRenderer.color = spriteTint;
        targetRenderer.enabled = true;
        if (targetRenderer.sortingOrder < sortingOrder)
            targetRenderer.sortingOrder = sortingOrder;

        if (useUnlitMaterial)
            ApplyUnlitMaterial();

        if (Application.isPlaying)
            EnsurePlayerLighting();
    }

    void ApplyUnlitMaterial()
    {
        if (targetRenderer == null) return;
        if (_unlitSpriteMaterial == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")
                         ?? Shader.Find("Sprites/Default");
            if (shader != null)
            {
                _unlitSpriteMaterial = new Material(shader)
                {
                    name = "Player_SpriteUnlit_Runtime"
                };
            }
        }
        if (_unlitSpriteMaterial != null && targetRenderer.sharedMaterial != _unlitSpriteMaterial)
            targetRenderer.sharedMaterial = _unlitSpriteMaterial;
    }

    void EnsurePlayerLighting()
    {
        var light2d = GetComponentInChildren<Light2D>();
        if (light2d == null)
        {
            var lightGo = new GameObject("WitchGlowLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.25f, 0f);
            light2d = lightGo.AddComponent<Light2D>();
            light2d.lightType = Light2D.LightType.Point;
            light2d.color = new Color(0.95f, 0.96f, 1f, 1f);
            light2d.intensity = 1.45f;
            light2d.pointLightOuterRadius = 3.2f;
            light2d.pointLightInnerRadius = 0.6f;
        }
        else if (light2d.intensity < 1.35f)
        {
            light2d.intensity = 1.35f;
            light2d.pointLightOuterRadius = Mathf.Max(light2d.pointLightOuterRadius, 3.0f);
        }
    }

    void LateUpdate()
    {
        if (!Application.isPlaying) return;
        if (targetRenderer == null || _movement == null || _runSprites == null || _idleSprite == null) return;

        if (_movement.IsDashing)
        {
            _isAttacking = false;
            targetRenderer.sprite = _runSprites[4];
            return;
        }

        if (_isAttacking && _attackSprites != null && _attackSprites.Length > 0)
        {
            _attackTimer += Time.deltaTime * Mathf.Max(1f, attackFps);
            int atkIdx = Mathf.FloorToInt(_attackTimer);
            if (atkIdx >= _attackSprites.Length)
            {
                _isAttacking = false;
            }
            else
            {
                targetRenderer.sprite = _attackSprites[atkIdx];
                return;
            }
        }

        Vector2 vel = _movement.Velocity;
        bool effectivelyGrounded = _movement.IsGrounded || Mathf.Abs(vel.y) < 0.05f;

        if (!effectivelyGrounded && _jumpSprites != null)
        {
            int jumpIdx;
            if (vel.y > 0.5f)
            {
                float t = Mathf.InverseLerp(15f, 0.5f, vel.y);
                jumpIdx = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(1f, 4f, t)), 1, 4);
            }
            else if (vel.y >= -0.5f)
            {
                jumpIdx = 4;
            }
            else
            {
                float t = Mathf.InverseLerp(-0.5f, -14f, vel.y);
                jumpIdx = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(5f, 8f, t)), 5, 8);
            }

            targetRenderer.sprite = _jumpSprites[jumpIdx];
            return;
        }

        float absSpeed = Mathf.Abs(vel.x);
        if (absSpeed >= 0.25f)
        {
            float fps = baseRunFps * Mathf.Clamp(absSpeed / 8f, 0.7f, 1.6f);
            _runTimer += Time.deltaTime * fps;
            if (_runTimer >= 1f)
            {
                int advance = Mathf.FloorToInt(_runTimer);
                _runTimer -= advance;
                _runFrame = (_runFrame + advance) % FrameCount;
            }
            targetRenderer.sprite = _runSprites[_runFrame];
        }
        else
        {
            _runTimer = 0f;
            _runFrame = 0;
            targetRenderer.sprite = _idleSprite;
        }
    }
}
