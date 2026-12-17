using System.Collections;
using UnityEngine;

public class DamageFlash : MonoBehaviour
{
    [Header("Cau hinh nhay mau khi trung don")]
    [SerializeField] SpriteRenderer spriteRenderer;
    [SerializeField] Color flashColor = Color.white;
    [SerializeField] float flashDuration = 0.08f;

    static Material _sharedFlashMat;

    Material _originalMat;
    Color _originalColor;
    Coroutine _flashRoutine;

    void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = FindVisibleRenderer();
    }

    void OnDisable()
    {
        if (_flashRoutine == null) return;
        StopCoroutine(_flashRoutine);
        RestoreOriginal();
    }

    public void Flash()
    {
        if (!isActiveAndEnabled || spriteRenderer == null) return;

        EnsureFlashMaterial();
        if (_flashRoutine == null || spriteRenderer.sharedMaterial != _sharedFlashMat)
            _originalMat = spriteRenderer.sharedMaterial;

        if (_flashRoutine == null || !HasFlashColor())
            _originalColor = spriteRenderer.color;

        if (_flashRoutine != null)
            StopCoroutine(_flashRoutine);

        if (_sharedFlashMat != null)
            spriteRenderer.sharedMaterial = _sharedFlashMat;
        SetRgb(flashColor);
        _flashRoutine = StartCoroutine(FlashRoutine());
    }

    IEnumerator FlashRoutine()
    {
        yield return new WaitForSecondsRealtime(flashDuration);
        RestoreOriginal();
    }

    void SetRgb(Color color)
    {
        // Dash co the thay doi alpha ngay trong luc nhay mau.
        color.a = spriteRenderer.color.a;
        spriteRenderer.color = color;
    }

    bool HasFlashColor()
    {
        Color current = spriteRenderer.color;
        current.a = flashColor.a;
        return current == flashColor;
    }

    void RestoreOriginal()
    {
        _flashRoutine = null;
        if (spriteRenderer == null) return;

        if (_sharedFlashMat != null && spriteRenderer.sharedMaterial == _sharedFlashMat)
            spriteRenderer.sharedMaterial = _originalMat;

        // Giu mau moi neu Boss da doi pha hoac bat dau ra don.
        if (HasFlashColor())
            SetRgb(_originalColor);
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
