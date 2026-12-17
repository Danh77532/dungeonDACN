using System.Collections;
using UnityEngine;

public class DamageFlash : MonoBehaviour
{
    [Header("Cau hinh nhay mau khi trung don")]
    [SerializeField] SpriteRenderer spriteRenderer;
    [SerializeField] Color flashColor = Color.white;
    [SerializeField] float flashDuration = 0.08f;

    static Material _sharedFlashMat;

    Health _health;
    Material _originalMat;
    Color _originalColor = Color.white;
    Coroutine _flashRoutine;

    void Awake()
    {
        _health = GetComponent<Health>();

        if (spriteRenderer == null)
            spriteRenderer = FindVisibleRenderer();

        if (spriteRenderer != null)
        {
            _originalMat = spriteRenderer.sharedMaterial;
            _originalColor = spriteRenderer.color;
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

        RestoreOriginal();
    }

    void OnDamaged(DamageInfo info)
    {
        if (_health != null && _health.Current <= 0) return;
        Flash();
    }

    public void Flash()
    {
        if (spriteRenderer == null || !isActiveAndEnabled) return;

        if (_flashRoutine == null)
        {
            if (spriteRenderer.sharedMaterial != _sharedFlashMat)
                _originalMat = spriteRenderer.sharedMaterial;

            Color c = spriteRenderer.color;
            bool isTempHurtRed = c.r > 0.9f && c.g < 0.05f && c.b < 0.05f;
            _originalColor = isTempHurtRed ? Color.white : c;
        }
        else
        {
            StopCoroutine(_flashRoutine);
        }

        _flashRoutine = StartCoroutine(FlashRoutine());
    }

    IEnumerator FlashRoutine()
    {
        EnsureFlashMaterial();

        if (spriteRenderer != null)
        {
            if (_sharedFlashMat != null)
                spriteRenderer.sharedMaterial = _sharedFlashMat;
            spriteRenderer.color = flashColor;
        }

        yield return new WaitForSecondsRealtime(flashDuration);

        RestoreOriginal();
    }

    void RestoreOriginal()
    {
        _flashRoutine = null;
        if (spriteRenderer == null) return;

        if (_originalMat != null)
            spriteRenderer.sharedMaterial = _originalMat;

        if (spriteRenderer.color == flashColor)
            spriteRenderer.color = new Color(_originalColor.r, _originalColor.g, _originalColor.b, spriteRenderer.color.a);
    }

    SpriteRenderer FindVisibleRenderer()
    {
        var all = GetComponentsInChildren<SpriteRenderer>();
        foreach (var sr in all)
        {
            if (sr != null && sr.sprite != null)
                return sr;
        }
        return GetComponentInChildren<SpriteRenderer>();
    }

    static void EnsureFlashMaterial()
    {
        if (_sharedFlashMat != null) return;
        Shader sh = Shader.Find("GUI/Text Shader");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        if (sh != null)
        {
            _sharedFlashMat = new Material(sh)
            {
                name = "DamageFlashWhiteMat",
                hideFlags = HideFlags.HideAndDontSave
            };
        }
    }
}
