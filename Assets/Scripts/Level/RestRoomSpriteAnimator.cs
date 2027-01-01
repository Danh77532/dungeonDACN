using UnityEngine;

namespace DungeonDACN.Level
{
    /// <summary>
    /// Slices and plays a looping grid sprite sheet (e.g. 7x4 = 28 frames, 14 fps,
    /// left-to-right, top-to-bottom) on a SpriteRenderer for the Rest Room landmarks.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class RestRoomSpriteAnimator : MonoBehaviour
    {
        [SerializeField] string resourcePath;
        [SerializeField] int columns = 7;
        [SerializeField] int rows = 4;
        [SerializeField] int frameCount = 28;
        [SerializeField] float fps = 14f;
        [SerializeField] float targetHeightWorld = 4.2f;
        [SerializeField] Vector2 pivot = new Vector2(0.5f, 0.0f);

        SpriteRenderer _sr;
        Sprite[] _frames;
        float _timer;
        int _index;

        public void Configure(string path, int cols, int rowCount, int totalFrames, float animFps, float worldHeight, Vector2 spritePivot)
        {
            resourcePath = path;
            columns = cols;
            rows = rowCount;
            frameCount = totalFrames;
            fps = animFps;
            targetHeightWorld = worldHeight;
            pivot = spritePivot;
            SliceFrames();
        }

        void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            SliceFrames();
        }

        void SliceFrames()
        {
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            if (string.IsNullOrEmpty(resourcePath)) return;

            var tex = Resources.Load<Texture2D>(resourcePath);
            if (tex == null)
            {
                Debug.LogWarning($"[RestRoomSpriteAnimator] Không tìm thấy Resources/{resourcePath}");
                return;
            }

            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            int frameW = tex.width / Mathf.Max(1, columns);
            int frameH = tex.height / Mathf.Max(1, rows);
            float ppu = frameH / Mathf.Max(0.1f, targetHeightWorld);

            int total = Mathf.Min(frameCount, columns * rows);
            _frames = new Sprite[total];

            int idx = 0;
            // left-to-right, top-to-bottom (Unity texture Y=0 is bottom)
            for (int r = 0; r < rows && idx < total; r++)
            {
                int y = (rows - 1 - r) * frameH;
                for (int c = 0; c < columns && idx < total; c++)
                {
                    var rect = new Rect(c * frameW, y, frameW, frameH);
                    _frames[idx++] = Sprite.Create(tex, rect, pivot, ppu);
                }
            }

            if (_frames.Length > 0)
            {
                _index = 0;
                _sr.sprite = _frames[0];
            }
        }

        void Update()
        {
            if (_frames == null || _frames.Length <= 1 || fps <= 0f) return;

            _timer += Time.deltaTime;
            float interval = 1f / fps;
            if (_timer >= interval)
            {
                _timer -= interval;
                _index = (_index + 1) % _frames.Length;
                _sr.sprite = _frames[_index];
            }
        }
    }
}
