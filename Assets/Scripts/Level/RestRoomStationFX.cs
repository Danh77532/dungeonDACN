using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DungeonDACN.Level
{
    public enum RestRoomStationKind
    {
        PurplePortal,
        OwlShop,
        FountainHeal,
        GoldPortal
    }

    /// <summary>
    /// Adds subtle atmospheric Light2D pulse and procedural particle effects
    /// to each landmark in the Rest Room (Owl Shop, Fountain Heal, Purple & Gold Portals).
    /// </summary>
    public class RestRoomStationFX : MonoBehaviour
    {
        [SerializeField] RestRoomStationKind kind = RestRoomStationKind.OwlShop;
        [SerializeField] Color fxColor = new Color(1f, 0.78f, 0.30f, 1f);
        [SerializeField] float baseIntensity = 1.25f;
        [SerializeField] float outerRadius = 3.8f;
        [SerializeField] float pulseSpeed = 2.2f;
        [SerializeField] float pulseAmount = 0.18f;

        Light2D _light;
        float _phase;

        static Material _particleMat;

        public void Configure(RestRoomStationKind stationKind)
        {
            kind = stationKind;
            switch (kind)
            {
                case RestRoomStationKind.PurplePortal:
                    fxColor = new Color(0.72f, 0.40f, 1.00f, 1f);
                    baseIntensity = 1.35f;
                    outerRadius = 3.4f;
                    pulseSpeed = 2.6f;
                    pulseAmount = 0.25f;
                    break;
                case RestRoomStationKind.OwlShop:
                    fxColor = new Color(1.00f, 0.76f, 0.34f, 1f);
                    baseIntensity = 1.40f;
                    outerRadius = 4.6f;
                    pulseSpeed = 3.8f;
                    pulseAmount = 0.14f;
                    break;
                case RestRoomStationKind.FountainHeal:
                    fxColor = new Color(0.32f, 0.88f, 0.94f, 1f);
                    baseIntensity = 1.30f;
                    outerRadius = 3.6f;
                    pulseSpeed = 2.0f;
                    pulseAmount = 0.20f;
                    break;
                case RestRoomStationKind.GoldPortal:
                    fxColor = new Color(1.00f, 0.84f, 0.32f, 1f);
                    baseIntensity = 1.40f;
                    outerRadius = 3.6f;
                    pulseSpeed = 2.8f;
                    pulseAmount = 0.24f;
                    break;
            }
        }

        void Awake()
        {
            _phase = Random.Range(0f, Mathf.PI * 2f);
            EnsureLight();
            EnsureParticles();
        }

        void EnsureLight()
        {
            _light = GetComponentInChildren<Light2D>();
            if (_light == null)
            {
                var lGo = new GameObject("StationLight");
                lGo.transform.SetParent(transform, false);
                lGo.transform.localPosition = new Vector3(0f, 1.0f, 0f);
                _light = lGo.AddComponent<Light2D>();
                _light.lightType = Light2D.LightType.Point;
            }
            _light.color = fxColor;
            _light.intensity = baseIntensity;
            _light.pointLightOuterRadius = outerRadius;
            _light.pointLightInnerRadius = outerRadius * 0.25f;
        }

        void EnsureParticles()
        {
            if (GetComponentInChildren<ParticleSystem>() != null) return;

            var pGo = new GameObject("StationParticles");
            pGo.transform.SetParent(transform, false);
            pGo.transform.localPosition = new Vector3(0f, 0.4f, 0f);

            var ps = pGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new Color(fxColor.r, fxColor.g, fxColor.b, 0.85f);
            main.maxParticles = 28;

            var emission = ps.emission;
            var shape = ps.shape;

            switch (kind)
            {
                case RestRoomStationKind.PurplePortal:
                case RestRoomStationKind.GoldPortal:
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 0.9f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
                    emission.rateOverTime = 12f;
                    shape.shapeType = ParticleSystemShapeType.Circle;
                    shape.radius = 0.9f;
                    pGo.transform.localPosition = new Vector3(0f, 1.15f, 0f);
                    break;

                case RestRoomStationKind.OwlShop:
                    main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.65f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.14f);
                    main.gravityModifier = -0.06f;
                    emission.rateOverTime = 8f;
                    shape.shapeType = ParticleSystemShapeType.Box;
                    shape.scale = new Vector3(2.4f, 0.4f, 0.1f);
                    pGo.transform.localPosition = new Vector3(0f, 0.8f, 0f);
                    break;

                case RestRoomStationKind.FountainHeal:
                    main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.9f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 1.0f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.16f);
                    main.gravityModifier = -0.08f;
                    emission.rateOverTime = 14f;
                    shape.shapeType = ParticleSystemShapeType.Box;
                    shape.scale = new Vector3(1.5f, 0.3f, 0.1f);
                    pGo.transform.localPosition = new Vector3(0f, 0.7f, 0f);
                    break;
            }

            var colorOverLife = ps.colorOverLifetime;
            colorOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(fxColor, 0f), new GradientColorKey(Color.white, 0.45f), new GradientColorKey(fxColor, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.25f), new GradientAlphaKey(0f, 1f) });
            colorOverLife.color = grad;

            var renderer = pGo.GetComponent<ParticleSystemRenderer>();
            renderer.sortingOrder = 6;
            if (_particleMat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
                if (shader != null)
                    _particleMat = new Material(shader);
            }
            if (_particleMat != null)
                renderer.sharedMaterial = _particleMat;
        }

        void Update()
        {
            if (_light == null) return;
            float wave = Mathf.Sin(Time.time * pulseSpeed + _phase);
            _light.intensity = baseIntensity + wave * pulseAmount;
        }
    }
}
