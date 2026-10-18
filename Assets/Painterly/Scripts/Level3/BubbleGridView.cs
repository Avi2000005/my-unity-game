using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Echoes.Painterly.Level3
{
    [AddComponentMenu("Echoes/Level 3/Bubble Grid View")]
    public class BubbleGridView : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private Level3Config config;

        [Header("Board Dimensions")]
        [SerializeField] private float ceilingY = 5.2f;
        [SerializeField] private float boardWidth = 6.8f;
        [SerializeField] private float boardHeight = 10.5f;

        private static Sprite _cachedBubbleSprite;
        private BubbleGameCore _core;
        private readonly Dictionary<GridPos, GameObject> _bubbleObjects = new Dictionary<GridPos, GameObject>();
        private LineRenderer _dangerLineRend;
        private GameObject _popEffectsContainer;

        public Level3Config Config => config != null ? config : Level3Config.Instance;
        public float BubbleDiameter => Config.bubbleDiameter;
        public float RowHeight => BubbleDiameter * 0.8660254f; // sqrt(3)/2 for regular hex packing
        public float CeilingY => ceilingY;
        public float BoardWidth => boardWidth;
        public float LeftWallX => -boardWidth * 0.5f;
        public float RightWallX => boardWidth * 0.5f;

        private void Awake()
        {
            if (config == null) config = Level3Config.Instance;
            EnsureBubbleSprite();
            CreateDangerLine();
            _popEffectsContainer = new GameObject("PopEffectsPool");
            _popEffectsContainer.transform.parent = transform;
        }

        public void BindCore(BubbleGameCore core)
        {
            _core = core;
            RebuildVisuals();
        }

        public static Sprite GetBubbleSprite()
        {
            EnsureBubbleSprite();
            return _cachedBubbleSprite;
        }

        public static void EnsureBubbleSprite()
        {
            if (_cachedBubbleSprite != null) return;

            int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float radius = (size * 0.5f) - 3f;
            Vector2 highlightPos = center + new Vector2(-radius * 0.35f, radius * 0.35f);
            float highlightRadius = radius * 0.32f;

            Color[] colors = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 pos = new Vector2(x, y);
                    float dist = Vector2.Distance(pos, center);
                    int idx = y * size + x;

                    if (dist > radius + 1f)
                    {
                        colors[idx] = Color.clear;
                    }
                    else
                    {
                        // Antialiased edge
                        float edgeAlpha = Mathf.Clamp01(radius + 1f - dist);

                        // Base sphere gradient: darker rim, lighter core
                        float normDist = dist / radius;
                        float bodyLight = Mathf.Lerp(1.0f, 0.65f, normDist * normDist);

                        // Specular glass highlight
                        float hlDist = Vector2.Distance(pos, highlightPos);
                        float hlFactor = Mathf.Clamp01(1.0f - (hlDist / highlightRadius));
                        hlFactor = Mathf.Pow(hlFactor, 2.2f) * 0.85f;

                        // Outer glass rim shine
                        float rimFactor = Mathf.Pow(Mathf.Clamp01(normDist), 4.0f) * 0.45f;

                        float luminance = Mathf.Clamp01(bodyLight + hlFactor + rimFactor);
                        colors[idx] = new Color(luminance, luminance, luminance, edgeAlpha);
                    }
                }
            }

            tex.SetPixels(colors);
            tex.Apply();

            _cachedBubbleSprite = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                size / 1.0f);
        }

        public Vector2 GridToWorldPos(int row, int col)
        {
            bool isOffset = _core != null ? _core.IsRowOffset(row) : (row % 2 != 0);
            int cols = isOffset ? Config.oddColumns : Config.evenColumns;

            float x = (col - (cols - 1) * 0.5f) * BubbleDiameter;
            float y = ceilingY - (row * RowHeight);
            return new Vector2(x, y);
        }

        public Vector2 GridToWorldPos(GridPos pos) => GridToWorldPos(pos.Row, pos.Col);

        public GridPos WorldToClosestGridPos(Vector2 worldPos)
        {
            float relY = ceilingY - worldPos.y;
            int row = Mathf.Clamp(Mathf.RoundToInt(relY / RowHeight), 0, Config.maxRows - 1);

            bool isOffset = _core != null ? _core.IsRowOffset(row) : (row % 2 != 0);
            int cols = isOffset ? Config.oddColumns : Config.evenColumns;

            float relX = worldPos.x + ((cols - 1) * 0.5f * BubbleDiameter);
            int col = Mathf.Clamp(Mathf.RoundToInt(relX / BubbleDiameter), 0, cols - 1);

            return new GridPos(row, col);
        }

        public void RebuildVisuals()
        {
            // Clear existing
            foreach (var kvp in _bubbleObjects)
            {
                if (kvp.Value != null) Destroy(kvp.Value);
            }
            _bubbleObjects.Clear();

            if (_core == null) return;

            for (int r = 0; r < _core.MaxRows; r++)
            {
                int cols = _core.GetColumnCount(r);
                for (int c = 0; c < cols; c++)
                {
                    BubbleColor color = _core.GetBubble(r, c);
                    if (color != BubbleColor.None)
                    {
                        SpawnBubbleObject(new GridPos(r, c), color);
                    }
                }
            }
        }

        public GameObject SpawnBubbleObject(GridPos pos, BubbleColor color, bool animateIn = false)
        {
            if (_bubbleObjects.TryGetValue(pos, out var existing) && existing != null)
            {
                Destroy(existing);
                _bubbleObjects.Remove(pos);
            }

            GameObject obj = new GameObject($"Bubble_{pos.Row}_{pos.Col}");
            obj.transform.parent = transform;
            obj.transform.localPosition = (Vector3)GridToWorldPos(pos) + Vector3.forward * 0.1f;
            obj.transform.localScale = Vector3.one * BubbleDiameter;

            var sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = GetBubbleSprite();
            sr.color = Config.GetColor(color);
            sr.sortingOrder = 10;

            _bubbleObjects[pos] = obj;

            if (animateIn)
            {
                StartCoroutine(PopInRoutine(obj.transform));
            }

            return obj;
        }

        public void PlayPopAnimations(List<GridPos> matched, List<GridPos> dropped)
        {
            if (matched != null)
            {
                foreach (var pos in matched)
                {
                    if (_bubbleObjects.TryGetValue(pos, out var obj) && obj != null)
                    {
                        _bubbleObjects.Remove(pos);
                        StartCoroutine(PopBurstRoutine(obj));
                    }
                }
            }

            if (dropped != null)
            {
                foreach (var pos in dropped)
                {
                    if (_bubbleObjects.TryGetValue(pos, out var obj) && obj != null)
                    {
                        _bubbleObjects.Remove(pos);
                        StartCoroutine(DropOrphanRoutine(obj));
                    }
                }
            }
        }

        public void AnimateRowPush()
        {
            // Refresh visuals to match updated core positions
            RebuildVisuals();
        }

        private IEnumerator PopInRoutine(Transform tr)
        {
            float elapsed = 0f;
            float dur = 0.15f;
            Vector3 targetScale = Vector3.one * BubbleDiameter;
            tr.localScale = Vector3.zero;

            while (elapsed < dur)
            {
                if (tr == null) yield break;
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                tr.localScale = Vector3.LerpUnclamped(Vector3.zero, targetScale, 1f + Mathf.Sin(t * Mathf.PI * 0.5f) * 0.2f);
                yield return null;
            }
            if (tr != null) tr.localScale = targetScale;
        }

        private IEnumerator PopBurstRoutine(GameObject obj)
        {
            if (obj == null) yield break;

            SpriteRenderer sr = obj.GetComponent<SpriteRenderer>();
            Color baseColor = sr != null ? sr.color : Color.white;
            Transform tr = obj.transform;

            // Spawn 6 small particle droplets
            for (int i = 0; i < 6; i++)
            {
                float angle = i * 60f * Mathf.Deg2Rad;
                Vector3 vel = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * Random.Range(3f, 5f);
                StartCoroutine(ParticleDropletRoutine(tr.position, vel, baseColor));
            }

            float elapsed = 0f;
            float dur = 0.16f;
            Vector3 startScale = tr.localScale;

            while (elapsed < dur)
            {
                if (obj == null) yield break;
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                tr.localScale = Vector3.Lerp(startScale, startScale * 1.35f, t);
                if (sr != null) sr.color = new Color(baseColor.r, baseColor.g, baseColor.b, 1f - t);
                yield return null;
            }

            Destroy(obj);
        }

        private IEnumerator ParticleDropletRoutine(Vector3 startPos, Vector3 velocity, Color color)
        {
            GameObject drop = new GameObject("Droplet");
            drop.transform.parent = _popEffectsContainer.transform;
            drop.transform.position = startPos;
            drop.transform.localScale = Vector3.one * (BubbleDiameter * 0.25f);

            var sr = drop.AddComponent<SpriteRenderer>();
            sr.sprite = GetBubbleSprite();
            sr.color = color;
            sr.sortingOrder = 15;

            float elapsed = 0f;
            float life = 0.35f;
            Vector3 pos = startPos;

            while (elapsed < life)
            {
                if (drop == null) yield break;
                elapsed += Time.deltaTime;
                float dt = Time.deltaTime;
                velocity.y -= 15f * dt; // gravity
                pos += velocity * dt;
                drop.transform.position = pos;
                drop.transform.localScale = Vector3.one * ((BubbleDiameter * 0.25f) * (1f - (elapsed / life)));
                yield return null;
            }

            Destroy(drop);
        }

        private IEnumerator DropOrphanRoutine(GameObject obj)
        {
            if (obj == null) yield break;

            Transform tr = obj.transform;
            SpriteRenderer sr = obj.GetComponent<SpriteRenderer>();
            Color c = sr != null ? sr.color : Color.white;

            Vector3 vel = new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(0.5f, 2.0f), 0f);
            float elapsed = 0f;
            float life = 0.65f;

            while (elapsed < life)
            {
                if (obj == null) yield break;
                elapsed += Time.deltaTime;
                float dt = Time.deltaTime;
                vel.y -= 22f * dt; // rapid gravity drop
                tr.position += vel * dt;
                tr.Rotate(0f, 0f, 180f * dt);

                if (sr != null)
                {
                    sr.color = new Color(c.r, c.g, c.b, Mathf.Clamp01(1f - (elapsed / life)));
                }
                yield return null;
            }

            Destroy(obj);
        }

        private void CreateDangerLine()
        {
            GameObject lineObj = new GameObject("DangerLine");
            lineObj.transform.parent = transform;
            lineObj.transform.localPosition = Vector3.zero;

            _dangerLineRend = lineObj.AddComponent<LineRenderer>();
            _dangerLineRend.positionCount = 2;
            _dangerLineRend.useWorldSpace = false;
            _dangerLineRend.startWidth = 0.06f;
            _dangerLineRend.endWidth = 0.06f;
            _dangerLineRend.material = new Material(Shader.Find("Sprites/Default"));
            _dangerLineRend.startColor = new Color(1.0f, 0.2f, 0.2f, 0.75f);
            _dangerLineRend.endColor = new Color(1.0f, 0.2f, 0.2f, 0.75f);

            float dangerY = ceilingY - (Config.dangerRow * RowHeight);
            _dangerLineRend.SetPosition(0, new Vector3(LeftWallX, dangerY, 0f));
            _dangerLineRend.SetPosition(1, new Vector3(RightWallX, dangerY, 0f));
            _dangerLineRend.sortingOrder = 5;
        }

        private void Update()
        {
            if (_dangerLineRend != null)
            {
                // Subtle warning pulsation on danger line
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 4f);
                Color c = new Color(1.0f, 0.25f, 0.25f, Mathf.Lerp(0.4f, 0.9f, pulse));
                _dangerLineRend.startColor = c;
                _dangerLineRend.endColor = c;
            }
        }
    }
}
