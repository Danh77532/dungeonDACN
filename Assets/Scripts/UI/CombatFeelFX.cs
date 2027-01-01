using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonDACN.UI
{
    public enum DamageNumberKind
    {
        Physical, // White
        Magic,    // Cyan-Violet
        Crit,     // Big bouncing Gold
        Heal,     // Emerald Green
        Mana      // Bright Blue
    }

    /// <summary>
    /// Global Game Feel manager: floating colored Damage Numbers, Screen Shake, and Hitstop.
    /// </summary>
    public class CombatFeelFX : MonoBehaviour
    {
        public static CombatFeelFX Instance { get; private set; }

        class FloatingNum
        {
            public Vector3 worldPos;
            public Vector3 velocity;
            public string text;
            public Color color;
            public float elapsed;
            public float duration;
            public bool isCrit;
        }

        readonly List<FloatingNum> _numbers = new();
        GUIStyle _normalStyle, _critStyle;

        float _shakeTimer;
        float _shakeDuration;
        float _shakeIntensity;
        Vector3 _camShakeOffset;
        Transform _lastCam;

        bool _inHitstop;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("CombatFeelFX");
            go.AddComponent<CombatFeelFX>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public static void SpawnNumber(Vector3 worldPos, int amount, DamageNumberKind kind)
        {
            if (Instance == null || amount <= 0) return;
            string prefix = (kind == DamageNumberKind.Heal || kind == DamageNumberKind.Mana) ? "+" : "";
            string suffix = kind == DamageNumberKind.Crit ? "!" : "";
            Color col = kind switch
            {
                DamageNumberKind.Physical => Color.white,
                DamageNumberKind.Magic    => new Color(0.55f, 0.85f, 1.00f, 1f),
                DamageNumberKind.Crit     => new Color(1.00f, 0.86f, 0.22f, 1f),
                DamageNumberKind.Heal     => new Color(0.32f, 0.95f, 0.48f, 1f),
                DamageNumberKind.Mana     => new Color(0.28f, 0.72f, 1.00f, 1f),
                _ => Color.white
            };

            Instance._numbers.Add(new FloatingNum
            {
                worldPos = worldPos + new Vector3(Random.Range(-0.28f, 0.28f), Random.Range(0.25f, 0.55f), 0f),
                velocity = new Vector3(Random.Range(-0.6f, 0.6f), kind == DamageNumberKind.Crit ? 3.4f : 2.3f, 0f),
                text = $"{prefix}{amount}{suffix}",
                color = col,
                elapsed = 0f,
                duration = kind == DamageNumberKind.Crit ? 0.95f : 0.72f,
                isCrit = kind == DamageNumberKind.Crit
            });
        }

        public static void Shake(float intensity = 0.22f, float duration = 0.20f)
        {
            if (Instance == null) return;
            Instance._shakeIntensity = Mathf.Max(Instance._shakeIntensity, intensity);
            Instance._shakeDuration = Mathf.Max(duration, 0.05f);
            Instance._shakeTimer = Mathf.Max(Instance._shakeTimer, duration);
        }

        public static void Hitstop(float duration = 0.06f)
        {
            if (Instance == null || Instance._inHitstop || Time.timeScale <= 0f) return;
            Instance.StartCoroutine(Instance.CoHitstop(Mathf.Clamp(duration, 0.02f, 0.16f)));
        }

        IEnumerator CoHitstop(float dur)
        {
            _inHitstop = true;
            float prev = Time.timeScale;
            Time.timeScale = 0.04f;
            yield return new WaitForSecondsRealtime(dur);
            if (Time.timeScale < 0.1f && !PauseMenuUI.BlocksGameplay)
                Time.timeScale = prev <= 0f ? 1f : prev;
            _inHitstop = false;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = _numbers.Count - 1; i >= 0; i--)
            {
                var n = _numbers[i];
                n.elapsed += dt;
                n.worldPos += n.velocity * dt;
                n.velocity.y -= (n.isCrit ? 5.2f : 3.5f) * dt;
                if (n.elapsed >= n.duration)
                    _numbers.RemoveAt(i);
            }
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            Transform ct = cam.transform;

            // Remove previous frame's offset so we never drift the camera
            if (_lastCam == ct && _camShakeOffset != Vector3.zero)
            {
                ct.position -= _camShakeOffset;
                _camShakeOffset = Vector3.zero;
            }
            _lastCam = ct;

            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.unscaledDeltaTime;
                float fade = Mathf.Clamp01(_shakeTimer / Mathf.Max(0.01f, _shakeDuration));
                _camShakeOffset = new Vector3(
                    Random.Range(-1f, 1f) * _shakeIntensity * fade,
                    Random.Range(-1f, 1f) * _shakeIntensity * fade,
                    0f);
                ct.position += _camShakeOffset;
                if (_shakeTimer <= 0f) _shakeIntensity = 0f;
            }
        }

        void EnsureStyles()
        {
            if (_normalStyle != null) return;
            _normalStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            _critStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 28,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
        }

        void OnGUI()
        {
            if (_numbers.Count == 0) return;
            if (PauseMenuUI.BlocksGameplay || DungeonDACN.Inventory.GridInventoryUI.BlocksInput) return;
            if (DungeonDACN.Level.RestRoomShopUI.Instance?.IsOpen == true || DungeonDACN.Level.ItemCraftBookUI.Instance?.IsOpen == true) return;
            if (SaveSlotUI.Instance?.IsOpen == true || DungeonDACN.Core.AcademyRelicSystem.Instance?.IsDraftOpen == true) return;
            var cam = Camera.main;
            if (cam == null) return;
            EnsureStyles();
            GUI.depth = -50;

            for (int i = 0; i < _numbers.Count; i++)
            {
                var n = _numbers[i];
                Vector3 sp = cam.WorldToScreenPoint(n.worldPos);
                if (sp.z < 0f) continue;

                float x = sp.x;
                float y = Screen.height - sp.y;
                float t = Mathf.Clamp01(n.elapsed / n.duration);
                float alpha = 1f - t * t;
                var style = n.isCrit ? _critStyle : _normalStyle;
                float w = n.isCrit ? 120f : 90f;
                float h = n.isCrit ? 42f : 28f;
                Rect r = new Rect(x - w * 0.5f, y - h * 0.5f, w, h);

                var old = GUI.color;
                // Crisp black drop shadow
                GUI.color = new Color(0f, 0f, 0f, alpha * 0.9f);
                GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), n.text, style);
                // Foreground colored number
                GUI.color = new Color(n.color.r, n.color.g, n.color.b, alpha);
                GUI.Label(r, n.text, style);
                GUI.color = old;
            }
        }
    }
}
