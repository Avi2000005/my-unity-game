using System.Collections.Generic;
using UnityEngine;

namespace Echoes.Painterly.Level2
{
    /// <summary>
    /// FrostBarrier - Creates and controls the ice barrier perimeter around combat clearings.
    /// Safely prevents locking the player out: if Close() is called while Ari is still
    /// outside the clearing, the barrier stays open until Ari actually steps inside.
    /// Once closed, it creates an impenetrable physical boundary that stops Ari and enemies
    /// from passing through until the combat encounter is cleared.
    /// </summary>
    [AddComponentMenu("Echoes/Level 2/Frost Barrier")]
    public class FrostBarrier : MonoBehaviour
    {
        public static readonly List<FrostBarrier> ActiveBarriers = new List<FrostBarrier>();

        [SerializeField] private float radius = 15f;
        [SerializeField] private float wallHeight = 6f;
        [SerializeField] private bool closeOnStart = false;
        [SerializeField] private Collider wallCollider;
        [SerializeField] private Renderer wallRenderer;

        public float Radius => radius;
        public bool IsClosed { get; private set; }

        private GameObject _barrierRoot;
        private Transform _player;
        private bool _wantsClosed;

        private void OnEnable()
        {
            if (!ActiveBarriers.Contains(this))
            {
                ActiveBarriers.Add(this);
            }
        }

        private void OnDisable()
        {
            ActiveBarriers.Remove(this);
        }

        private void Awake()
        {
            if (wallCollider == null) wallCollider = GetComponentInChildren<Collider>();
            if (wallRenderer == null) wallRenderer = GetComponentInChildren<Renderer>();

            if (wallCollider == null && wallRenderer == null)
            {
                BuildBarrierPerimeter();
            }

            if (closeOnStart) Close();
            else Open();
        }

        private void Start()
        {
            FindPlayer();
        }

        private void FindPlayer()
        {
            if (_player == null)
            {
                GameObject ari = GameObject.Find("Ari");
                if (ari != null) _player = ari.transform;
            }
        }

        private void Update()
        {
            FindPlayer();

            // Smart lock protection:
            // If the barrier wants to be closed, but Ari is still outside,
            // wait until Ari actually enters the clearing (<= radius - 1.5f), then close and LOCK!
            if (_wantsClosed && !IsClosed && _player != null)
            {
                float distToAri = Vector3.Distance(transform.position, _player.position);
                if (distToAri <= (radius - 1.5f))
                {
                    SetBarrierVisuals(true);
                    IsClosed = true;
                }
            }

            // Impenetrable barrier enforcement while closed:
            if (IsClosed)
            {
                // Contain player inside
                if (_player != null)
                {
                    Vector3 offset = _player.position - transform.position;
                    offset.y = 0f;
                    float dist = offset.magnitude;
                    float maxR = radius - 0.7f;
                    if (dist > maxR && dist > 0.001f)
                    {
                        _player.position = transform.position + offset.normalized * maxR + Vector3.up * _player.position.y;
                    }
                }

                // Contain InkCrawlers inside
                var crawlers = FindObjectsByType<InkCrawlerL2AI>(FindObjectsSortMode.None);
                if (crawlers != null)
                {
                    for (int i = 0; i < crawlers.Length; i++)
                    {
                        var c = crawlers[i];
                        if (c == null || c.IsDead) continue;
                        Vector3 cOffset = c.transform.position - transform.position;
                        cOffset.y = 0f;
                        float cDist = cOffset.magnitude;
                        float maxCrawlerR = radius - 0.9f;
                        if (cDist > maxCrawlerR && cDist > 0.001f)
                        {
                            c.transform.position = transform.position + cOffset.normalized * maxCrawlerR + Vector3.up * c.transform.position.y;
                        }
                    }
                }
            }
        }

        private void BuildBarrierPerimeter()
        {
            if (_barrierRoot != null) Destroy(_barrierRoot);

            _barrierRoot = new GameObject("FrostBarrierPerimeter");
            _barrierRoot.transform.SetParent(transform, false);

            int segments = 24;
            float angleStep = 360f / segments;
            float segmentWidth = 2f * radius * Mathf.Sin(Mathf.PI / segments) + 1.2f;

            Shader s = Shader.Find("Universal Render Pipeline/Lit") ??
                       Shader.Find("Standard") ??
                       Shader.Find("Sprites/Default");
            Material mat = new Material(s);
            mat.color = new Color(0.6f, 0.88f, 1f, 0.65f);

            for (int i = 0; i < segments; i++)
            {
                float rad = i * angleStep * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Sin(rad) * radius, wallHeight * 0.5f, Mathf.Cos(rad) * radius);
                Quaternion rot = Quaternion.Euler(0f, i * angleStep, 0f);

                GameObject seg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                seg.name = $"IceSegment_{i}";
                seg.layer = LayerMask.NameToLayer("Default");
                seg.transform.SetParent(_barrierRoot.transform, false);
                seg.transform.localPosition = pos;
                seg.transform.localRotation = rot;
                seg.transform.localScale = new Vector3(segmentWidth, wallHeight, 1.6f);

                BoxCollider box = seg.GetComponent<BoxCollider>();
                if (box != null)
                {
                    box.isTrigger = false;
                }

                Renderer r = seg.GetComponent<Renderer>();
                if (r != null) r.material = mat;
            }
        }

        public void Close()
        {
            _wantsClosed = true;
            FindPlayer();

            // If Ari is already inside, close immediately; otherwise Update() will close once Ari enters
            if (_player == null || Vector3.Distance(transform.position, _player.position) <= (radius - 2.0f))
            {
                SetBarrierVisuals(true);
                IsClosed = true;
            }
            else
            {
                // Player is outside: remain open until Ari enters
                SetBarrierVisuals(false);
                IsClosed = false;
            }
        }

        public void Open()
        {
            _wantsClosed = false;
            IsClosed = false;
            SetBarrierVisuals(false);

            // Shattering ice FX
            BrushStrokeFx.Spawn(transform.position, Vector3.up, 2.0f);
        }

        private void SetBarrierVisuals(bool active)
        {
            if (wallCollider != null) wallCollider.enabled = active;
            if (wallRenderer != null) wallRenderer.enabled = active;
            if (_barrierRoot != null) _barrierRoot.SetActive(active);
        }
    }
}
