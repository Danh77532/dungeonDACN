using UnityEngine;
using UnityEngine.Rendering.Universal;

public class TorchFlicker2D : MonoBehaviour
{
    [Header("Tham chieu Light 2D (tu dong tim neu de trong)")]
    [SerializeField] Light2D targetLight;

    [Header("Do nhap nhay tu nhien")]
    [SerializeField] float flickerSpeed = 7.5f;
    [Range(0f, 0.6f)] [SerializeField] float intensityVariation = 0.22f;
    [Range(0f, 0.4f)] [SerializeField] float radiusVariation = 0.08f;

    float _baseIntensity = 1f;
    float _baseOuterRadius = 3f;
    float _noiseSeed;
    bool _initialized;

    void Awake()
    {
        if (targetLight == null)
            targetLight = GetComponent<Light2D>();

        _noiseSeed = Random.Range(0f, 100f);
        CacheBaseValues();
    }

    void CacheBaseValues()
    {
        if (targetLight == null) return;
        _baseIntensity = targetLight.intensity;
        _baseOuterRadius = targetLight.pointLightOuterRadius;
        _initialized = true;
    }

    public void SetBaseValues(float newIntensity, float newOuterRadius)
    {
        _baseIntensity = newIntensity;
        _baseOuterRadius = newOuterRadius;
        _initialized = true;

        if (targetLight != null)
        {
            targetLight.intensity = newIntensity;
            targetLight.pointLightOuterRadius = newOuterRadius;
        }
    }

    void Update()
    {
        if (targetLight == null) return;
        if (!_initialized) CacheBaseValues();

        float t = Time.time * flickerSpeed;
        float n1 = Mathf.PerlinNoise(_noiseSeed, t) * 2f - 1f;
        float n2 = Mathf.PerlinNoise(_noiseSeed + 37.1f, t * 0.7f) * 2f - 1f;

        targetLight.intensity = Mathf.Max(0.05f, _baseIntensity * (1f + n1 * intensityVariation));

        if (targetLight.lightType == Light2D.LightType.Point)
            targetLight.pointLightOuterRadius = Mathf.Max(0.1f, _baseOuterRadius * (1f + n2 * radiusVariation));
    }
}
