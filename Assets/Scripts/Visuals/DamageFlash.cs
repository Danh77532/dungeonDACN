using UnityEngine;

public class DamageFlash : MonoBehaviour
{
    [Header("Cau hinh nhay trang khi trung don")]
    [SerializeField] SpriteRenderer[] targetRenderers;
    [SerializeField] Color flashColor = Color.white;
    [SerializeField] float flashDuration = 0.08f;

    static Material _sharedFlashMaterial;

    Health _health;
    Material[] _originalMaterials;
    Color[] _restoreColors;
    float _flashTimer;
    bool _isFlashing;

    void Awake()
    {
        _health = GetComponent<Health>();

        if (targetRenderers == null || targetRenderers.Length == 0)
            targetRenderers = GetComponentsInChildren<SpriteRenderer>(true);

        _originalMaterials = new Material[targetRenderers.Length];
        _restoreColors = new Color[targetRenderers.Length];
        for (int i = 0; i < targetRenderers.Length; i++)
        {
            if (targetRenderers[i] != null)
            {
                _originalMaterials[i] = targetRenderers[i].sharedMaterial;
                _restoreColors[i] = targetRenderers[i].color;
            }
        }

        EnsureFlashMaterial();
    }

    void OnEnable()
    {
        if (_health != null)
            _health.Damaged += OnDamaged;
    }

    void OnDisable()
    {
        if (_health != null)
            _health.Damaged -= OnDamaged;

        RestoreMaterials();
    }

    void OnDamaged(DamageInfo info)
    {
        if (_health != null && _health.Current <= 0) return;
        TriggerFlash();
    }

    public void TriggerFlash()
    {
        if (targetRenderers == null || targetRenderers.Length == 0) return;
        EnsureFlashMaterial();

        if (!_isFlashing)
        {
            for (int i = 0; i < targetRenderers.Length; i++)
            {
                var sr = targetRenderers[i];
                if (sr == null) continue;
                if (sr.sharedMaterial != _sharedFlashMaterial)
                    _originalMaterials[i] = sr.sharedMaterial;

                Color cur = sr.color;
                bool isHurtRed = cur.r > 0.9f && cur.g < 0.05f && cur.b < 0.05f;
                _restoreColors[i] = isHurtRed ? Color.white : cur;
            }
        }

        _isFlashing = true;
        _flashTimer = flashDuration;
    }

    void LateUpdate()
    {
        if (!_isFlashing) return;

        // Dung unscaledDeltaTime khi Hitstop (Time.timeScale == 0 nhung game khong bi ket vinh vien)
        float dt = Time.timeScale > 0f ? Time.deltaTime : Time.unscaledDeltaTime;
        _flashTimer -= dt;

        if (_flashTimer <= 0f)
        {
            RestoreMaterials();
            return;
        }

        if (_sharedFlashMaterial == null) return;

        for (int i = 0; i < targetRenderers.Length; i++)
        {
            var sr = targetRenderers[i];
            if (sr == null || sr.sprite == null) continue;
            sr.sharedMaterial = _sharedFlashMaterial;
            Color c = sr.color;
            sr.color = new Color(flashColor.r, flashColor.g, flashColor.b, Mathf.Max(0.85f, c.a));
        }
    }

    void RestoreMaterials()
    {
        if (!_isFlashing) return;
        _isFlashing = false;
        _flashTimer = 0f;

        if (targetRenderers == null || _originalMaterials == null) return;

        for (int i = 0; i < targetRenderers.Length; i++)
        {
            var sr = targetRenderers[i];
            if (sr == null) continue;
            if (_originalMaterials[i] != null)
                sr.sharedMaterial = _originalMaterials[i];

            // Khoi phuc mau trang mac dinh neu khong o trang thai bao don Vang/Xanh hoac Enrage Do
            Color c = sr.color;
            if (Mathf.Approximately(c.r, flashColor.r) &&
                Mathf.Approximately(c.g, flashColor.g) &&
                Mathf.Approximately(c.b, flashColor.b))
            {
                Color rc = i < _restoreColors.Length ? _restoreColors[i] : Color.white;
                sr.color = new Color(rc.r, rc.g, rc.b, c.a);
            }
        }
    }

    static void EnsureFlashMaterial()
    {
        if (_sharedFlashMaterial != null) return;
        Shader shader = Shader.Find("GUI/Text Shader");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            _sharedFlashMaterial = new Material(shader)
            {
                name = "RuntimeWhiteFlashMat",
                hideFlags = HideFlags.HideAndDontSave
            };
        }
    }
}
