using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DungeonDACN.Inventory
{
    /// <summary>
    /// World drop for a BagItemDefinition. Falls onto the ground when spawned,
    /// shows a "[E]" pickup prompt when the player is nearby, and lets the player
    /// pick it up by pressing E.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class BagItemDrop : MonoBehaviour
    {
        public BagItemDefinition Definition { get; private set; }

        public int Level { get; private set; }
        [SerializeField] float pickupRadius = 2.0f;
        [SerializeField] float bobAmplitude = 0.08f;
        [SerializeField] float bobFrequency = 3.0f;

        Vector3 _basePos;
        bool _isPopping;
        bool _pickedUp;
        float _phaseOffset;
        bool _inRange;
        Transform _player;
        SpriteRenderer _sr;

        static readonly List<BagItemDrop> ActiveDrops = new();
        static readonly Dictionary<string, Sprite> SpriteCache = new();
        static int _lastPickupFrame = -1;
        static GUIStyle _promptStyle;

        public static BagItemDrop Spawn(BagItemDefinition def, Vector3 position, Vector2? popVelocity = null, int level = 0)
        {
            if (def == null) return null;

            var go = new GameObject($"BagItemDrop_{def.Id}");
            go.transform.position = position;

            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.45f;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 15;
            sr.sprite = GetOrCreateSprite(def);
            sr.color = Color.white;

            // Keep world icon reasonably sized regardless of source texture resolution
            if (sr.sprite != null)
            {
                float maxDim = Mathf.Max(sr.sprite.bounds.size.x, sr.sprite.bounds.size.y);
                if (maxDim > 0.001f)
                {
                    float targetSize = 0.7f;
                    go.transform.localScale = Vector3.one * (targetSize / maxDim);
                }
            }

            var drop = go.AddComponent<BagItemDrop>();
            drop.Definition = def;
            drop.Level = Mathf.Clamp(level, 0, BagItemInstance.MaxLevel);
            var rim = new GameObject("Vien do hiem").AddComponent<SpriteRenderer>();
            rim.transform.SetParent(go.transform, false);
            rim.sprite = sr.sprite;
            rim.transform.localScale = Vector3.one * 1.18f;
            rim.color = InventoryBalance.ColorFor(def.Grade);
            rim.sortingOrder = sr.sortingOrder - 1;
            drop._sr = sr;
            drop._basePos = position;

            Vector2 vel = popVelocity ?? new Vector2(Random.Range(-1.8f, 1.8f), Random.Range(4.0f, 5.5f));
            drop.StartCoroutine(drop.PopRoutine(vel));
            return drop;
        }

        static Sprite GetOrCreateSprite(BagItemDefinition def)
        {
            if (SpriteCache.TryGetValue(def.Id, out var cached) && cached != null)
                return cached;

            var tex = Resources.Load<Texture2D>("InventoryIcons/" + def.Id);
            if (tex != null)
            {
                var sp = Sprite.Create(
                    tex,
                    new Rect(0, 0, tex.width, tex.height),
                    new Vector2(0.5f, 0.5f),
                    Mathf.Max(tex.width, tex.height));
                SpriteCache[def.Id] = sp;
                return sp;
            }

            // Fallback colored diamond/square icon
            var fallback = new Texture2D(16, 16, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point
            };
            var c = def.AccentColor;
            var border = new Color(c.r * 0.45f, c.g * 0.45f, c.b * 0.45f, 1f);
            for (int y = 0; y < 16; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    bool edge = x == 0 || y == 0 || x == 15 || y == 15;
                    fallback.SetPixel(x, y, edge ? border : c);
                }
            }
            fallback.Apply();
            var fallbackSprite = Sprite.Create(fallback, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
            SpriteCache[def.Id] = fallbackSprite;
            return fallbackSprite;
        }

        void OnEnable()
        {
            if (!ActiveDrops.Contains(this))
                ActiveDrops.Add(this);
        }

        void OnDisable()
        {
            ActiveDrops.Remove(this);
        }

        void Awake()
        {
            _phaseOffset = Random.Range(0f, Mathf.PI * 2f);
            _basePos = transform.position;
        }

        IEnumerator PopRoutine(Vector2 vel)
        {
            _isPopping = true;
            int groundLayer = LayerMask.NameToLayer("Ground");
            int groundMask = groundLayer >= 0 ? (1 << groundLayer) : 0;
            float gravity = 18f;
            float elapsed = 0f;

            while (elapsed < 0.6f)
            {
                float dt = Time.deltaTime;
                vel.y -= gravity * dt;
                Vector3 step = (Vector3)(vel * dt);

                if (vel.y < 0f && groundMask != 0)
                {
                    var hit = Physics2D.Raycast(transform.position, Vector2.down, Mathf.Abs(step.y) + 0.3f, groundMask);
                    if (hit.collider != null)
                    {
                        transform.position = new Vector3(transform.position.x, hit.point.y + 0.35f, transform.position.z);
                        break;
                    }
                }

                transform.position += step;
                elapsed += dt;
                yield return null;
            }

            _basePos = transform.position;
            _isPopping = false;
        }

        void Update()
        {
            if (_pickedUp || Definition == null) return;

            if (!_isPopping)
            {
                float offsetY = Mathf.Sin(Time.time * bobFrequency + _phaseOffset) * bobAmplitude;
                transform.position = new Vector3(_basePos.x, _basePos.y + offsetY, _basePos.z);
            }

            if (_player == null)
            {
                var p = GameObject.Find("Player");
                if (p != null) _player = p.transform;
            }

            if (_player == null)
            {
                _inRange = false;
                return;
            }

            float dist = Vector2.Distance(transform.position, _player.position);
            _inRange = dist <= pickupRadius;

            if (!_inRange) return;
            if (GridInventoryUI.BlocksInput) return;
            if (GameManager.Instance != null && GameManager.Instance.IsPausedOrEnded) return;

            if (GameSettings.WasPressedThisFrame(GameSettings.Interact) && _lastPickupFrame != Time.frameCount)
            {
                // Only pick up the closest drop in range
                if (IsClosestInRange())
                {
                    _lastPickupFrame = Time.frameCount;
                    TryPickup();
                }
            }
        }

        bool IsClosestInRange()
        {
            float myDist = Vector2.Distance(transform.position, _player.position);
            for (int i = 0; i < ActiveDrops.Count; i++)
            {
                var other = ActiveDrops[i];
                if (other == null || other == this || other._pickedUp || !other._inRange || other._player == null)
                    continue;
                float otherDist = Vector2.Distance(other.transform.position, other._player.position);
                if (otherDist < myDist - 0.001f)
                    return false;
            }
            return true;
        }

        void TryPickup()
        {
            if (_pickedUp || Definition == null) return;
            var mgr = GridInventoryManager.Instance;
            if (mgr == null) return;

            _pickedUp = true;
            mgr.PickupItem(Definition, out bool autoPlaced, Level);

            if (!autoPlaced && GridInventoryUI.Instance != null)
            {
                GridInventoryUI.Instance.SetOpen(true);
            }

            Destroy(gameObject);
        }

        void OnGUI()
        {
            if (!_inRange || _pickedUp || Definition == null) return;
            if (GridInventoryUI.BlocksInput) return;
            if (GameManager.Instance != null && GameManager.Instance.IsPausedOrEnded) return;
            if (_player == null || !IsClosestInRange()) return;

            var cam = Camera.main;
            if (cam == null) return;

            Vector3 worldPos = transform.position + Vector3.up * 0.7f;
            Vector3 screenPos = cam.WorldToScreenPoint(worldPos);
            if (screenPos.z < 0f) return;

            _promptStyle ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 15
            };

            string label = $"[{GameSettings.GetKeyDisplayName(GameSettings.GetKey(GameSettings.Interact))}] {Definition.DisplayName}{(Level > 0 ? $" +{Level}" : "")}  ·  {InventoryBalance.Names[(int)Definition.Grade]}";
            var content = new GUIContent(label);
            Vector2 size = _promptStyle.CalcSize(content);
            float w = Mathf.Max(110f, size.x + 18f);
            float h = 26f;
            Rect r = new Rect(screenPos.x - w * 0.5f, Screen.height - screenPos.y - h, w, h);

            var oldColor = GUI.color;
            GUI.color = new Color(0.12f, 0.07f, 0.16f, 0.88f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = InventoryBalance.ColorFor(Definition.Grade);
            GUI.Label(r, content, _promptStyle);
            GUI.color = oldColor;
        }
    }
}
