using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

[RequireComponent(typeof(Collider2D))]
public class ZoneAtmosphereTrigger : MonoBehaviour
{
    public enum ZonePreset
    {
        Custom,
        Zone1_EntranceRuins,
        Zone2_CrystalAbyss,
        Zone3_CombatTower,
        Zone4_BossCathedral
    }

    [Header("Chon mau khu vuc theo Concept Art")]
    [SerializeField] ZonePreset preset = ZonePreset.Zone1_EntranceRuins;
    [SerializeField] Color targetAmbientColor = new Color(0.32f, 0.28f, 0.36f, 1f);
    [Range(0.05f, 1.5f)] [SerializeField] float targetIntensity = 0.24f;
    [SerializeField] float transitionDuration = 1.1f;

    [Header("Tham chieu (tu dong tim Global Light 2D neu de trong)")]
    [SerializeField] Light2D globalLight;
    [SerializeField] LayerMask playerLayer;

    [Header("Tieu de khi buoc vao vung")]
    public string zoneTitle;

    static ZoneAtmosphereTrigger _activeZone;
    Coroutine _transitionRoutine;

    void Reset()
    {
        var col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;

        int pLayer = LayerMask.NameToLayer("Player");
        if (pLayer >= 0) playerLayer = 1 << pLayer;

        ApplyPresetValues();
    }

    void OnValidate()
    {
        if (preset != ZonePreset.Custom)
            ApplyPresetValues();
    }

    void Awake()
    {
        if (preset != ZonePreset.Custom)
            ApplyPresetValues();

        if (playerLayer.value == 0)
        {
            int pLayer = LayerMask.NameToLayer("Player");
            if (pLayer >= 0) playerLayer = 1 << pLayer;
        }

        if (globalLight == null)
            globalLight = FindGlobalLight();
    }

    public void ApplyPresetValues()
    {
        switch (preset)
        {
            case ZonePreset.Zone1_EntranceRuins:
                // Phe tich loi vao: toi diu am ap, ton duoc cam va be hoi sinh xanh
                targetAmbientColor = new Color(0.34f, 0.30f, 0.38f, 1f);
                targetIntensity = 0.26f;
                break;

            case ZonePreset.Zone2_CrystalAbyss:
                // Vuc pha le: xanh lam lanh sau, ton pha le cyan va vuc gai
                targetAmbientColor = new Color(0.18f, 0.35f, 0.52f, 1f);
                targetIntensity = 0.22f;
                break;

            case ZonePreset.Zone3_CombatTower:
                // Thap chien dau & Be chia khoa: tuong phan manh, ton anh vang be Key
                targetAmbientColor = new Color(0.30f, 0.26f, 0.32f, 1f);
                targetIntensity = 0.23f;
                break;

            case ZonePreset.Zone4_BossCathedral:
                // Thanh duong Boss: anh do tham kich tinh ket hop xanh dien Portal
                targetAmbientColor = new Color(0.38f, 0.16f, 0.20f, 1f);
                targetIntensity = 0.20f;
                break;
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other == null) return;
        if (playerLayer.value != 0 && (playerLayer.value & (1 << other.gameObject.layer)) == 0)
            return;

        if (other.GetComponentInParent<PlayerInputReader>() == null && playerLayer.value == 0) return;
        ActivateAtmosphere();
    }

    public void ActivateAtmosphere()
    {
        if (TryGetComponent(out CameraZoneTrigger zoom) && zoom.isActiveAndEnabled)
            zoom.Enter();
        if (_activeZone != this && ZoneTitleBanner.Instance != null)
            ZoneTitleBanner.Instance.Show(zoneTitle);

        if (globalLight == null)
            globalLight = FindGlobalLight();
        if (globalLight == null) return;

        if (_activeZone != null && _activeZone != this && _activeZone._transitionRoutine != null)
        {
            _activeZone.StopCoroutine(_activeZone._transitionRoutine);
            _activeZone._transitionRoutine = null;
        }

        if (_transitionRoutine != null)
            StopCoroutine(_transitionRoutine);

        _activeZone = this;
        _transitionRoutine = StartCoroutine(TransitionRoutine());
    }

    IEnumerator TransitionRoutine()
    {
        Color startColor = globalLight.color;
        float startIntensity = globalLight.intensity;
        float duration = Mathf.Max(0.05f, transitionDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (globalLight == null) yield break;
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            globalLight.color = Color.Lerp(startColor, targetAmbientColor, t);
            globalLight.intensity = Mathf.Lerp(startIntensity, targetIntensity, t);
            yield return null;
        }

        if (globalLight != null)
        {
            globalLight.color = targetAmbientColor;
            globalLight.intensity = targetIntensity;
        }

        _transitionRoutine = null;
    }

    static Light2D FindGlobalLight()
    {
        var lights = FindObjectsByType<Light2D>(FindObjectsInactive.Exclude);
        foreach (var l in lights)
        {
            if (l != null && l.lightType == Light2D.LightType.Global)
                return l;
        }
        return null;
    }
}
