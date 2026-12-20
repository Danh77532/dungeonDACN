using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Rendering.Universal;

public class TorchFlicker2D : MonoBehaviour
{
    [Header("Tham chieu Light 2D")]
    [SerializeField] Light2D targetLight;

    [Header("Cau hinh nhap nhay")]
    [SerializeField] float minIntensity = 1.05f;
    [SerializeField] float maxIntensity = 1.55f;
    [FormerlySerializedAs("flickerSpeed")]
    [SerializeField, Min(0f)] float speed = 6.5f;
    [Range(0f, 0.35f)] [SerializeField] float radiusVariation = 0.08f;

    float _baseOuterRadius = 3.5f;
    float _noiseSeed;

    void Awake()
    {
        if (targetLight == null)
            targetLight = GetComponent<Light2D>();

        _noiseSeed = Random.Range(0f, 100f);

        if (targetLight != null)
            _baseOuterRadius = targetLight.pointLightOuterRadius;
    }

    public void SetBaseValues(float baseIntensity, float newOuterRadius)
    {
        minIntensity = Mathf.Max(0.05f, baseIntensity * 0.85f);
        maxIntensity = Mathf.Max(minIntensity, baseIntensity * 1.15f);
        _baseOuterRadius = newOuterRadius;

        if (targetLight != null)
        {
            targetLight.intensity = baseIntensity;
            targetLight.pointLightOuterRadius = newOuterRadius;
        }
    }

    void Update()
    {
        if (targetLight == null || !targetLight.isActiveAndEnabled) return;

        float t = Time.time * speed;
        float noiseInt = Mathf.PerlinNoise(_noiseSeed, t);
        float noiseRad = Mathf.PerlinNoise(_noiseSeed + 31.7f, t * 0.7f) * 2f - 1f;

        float lo = Mathf.Min(minIntensity, maxIntensity);
        float hi = Mathf.Max(minIntensity, maxIntensity);
        targetLight.intensity = Mathf.Lerp(lo, hi, noiseInt);

        if (targetLight.lightType == Light2D.LightType.Point)
            targetLight.pointLightOuterRadius = Mathf.Max(targetLight.pointLightInnerRadius, _baseOuterRadius * (1f + noiseRad * radiusVariation));
    }
}
