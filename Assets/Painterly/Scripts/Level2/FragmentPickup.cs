using UnityEngine;
using UnityEngine.InputSystem;

namespace Echoes.Painterly.Level2
{
    /// <summary>
    /// FragmentPickup - Represents a floating 3D Painting Puzzle Piece in the world.
    /// Displays the actual jigsaw puzzle image fragment with glowing aura and beacon.
    /// When Ari collects it, it adds to inventory and can be slotted into the Master Canvas!
    /// Exactly 3 fragments exist in Level 2:
    ///   Fragment 1: Rewarded after defeating Ambush 1 (Ink Crawlers)
    ///   Fragment 2: Rewarded after defeating Ambush 2 (Smudge Bats)
    ///   Fragment 3: Hidden in the western clearing near the Master Painting Ruins
    /// </summary>
    [RequireComponent(typeof(SphereCollider))]
    [AddComponentMenu("Echoes/Level 2/Fragment Pickup")]
    public class FragmentPickup : MonoBehaviour, Echoes.Painterly.IInteractable
    {
        [SerializeField] private int fragmentIndex = 1; // 1, 2, or 3
        [SerializeField] private float pickupRange = 3.2f;

        // Static counter shown in HUD
        public static int FragmentsCollected { get; set; } = 0;
        public static event System.Action<int> OnFragmentCollected;

        public static void ResetCollected()
        {
            FragmentsCollected = 0;
        }

        // IInteractable implementation
        public string Prompt => $"[E] Collect Painting Puzzle Piece {fragmentIndex}/3";
        public float Range => pickupRange;
        public Transform At => transform;
        public bool CanInteract => !IsCollected && gameObject.activeInHierarchy;

        public void Interact(Echoes.Painterly.AriMover by) => Collect();

        // State
        public int Index => fragmentIndex;
        public bool IsCollected { get; private set; }

        private GameObject _beacon;
        private Transform _player;
        private float _baseY;
        private Transform _shardVisual;
        private SphereCollider _col;

        private void Awake()
        {
            // Reset state on awake for clean restart/play
            IsCollected = false;
            EnsureCollider();
        }

        private void EnsureCollider()
        {
            if (_col == null)
            {
                _col = GetComponent<SphereCollider>();
                if (_col == null)
                {
                    _col = gameObject.AddComponent<SphereCollider>();
                }
            }
            if (_col != null)
            {
                _col.isTrigger = true;
                _col.radius = pickupRange;
            }
        }

        private void Start()
        {
            _baseY = transform.position.y;
            GameObject ari = GameObject.Find("Ari");
            if (ari != null) _player = ari.transform;
            BuildVisuals();
        }

        private void BuildVisuals()
        {
            // Root for the floating shard
            GameObject shardObj = new GameObject("PuzzlePiece_Visual");
            shardObj.transform.SetParent(transform, false);
            shardObj.transform.localPosition = Vector3.up * 0.9f;
            _shardVisual = shardObj.transform;

            // Load Puzzle Piece Texture
            Texture2D pieceTex = Resources.Load<Texture2D>($"Painting/puzzle_piece_{fragmentIndex}_crop") ??
                                 Resources.Load<Texture2D>($"Painting/puzzle_piece_{fragmentIndex}");

            float aspect = (pieceTex != null && pieceTex.width > 0) ? ((float)pieceTex.height / pieceTex.width) : 0.65f;
            float quadW = 1.35f;
            float quadH = quadW * aspect;

            Shader unlitShader = Shader.Find("Sprites/Default") ??
                                 Shader.Find("Universal Render Pipeline/Unlit") ??
                                 Shader.Find("Standard");

            Material shardMat = new Material(unlitShader);
            if (pieceTex != null) shardMat.mainTexture = pieceTex;
            shardMat.color = Color.white;

            // Front Quad
            GameObject frontQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            frontQuad.name = "PieceQuad_Front";
            frontQuad.transform.SetParent(_shardVisual, false);
            frontQuad.transform.localScale = new Vector3(quadW, quadH, 1f);
            Destroy(frontQuad.GetComponent<Collider>());
            frontQuad.GetComponent<Renderer>().material = shardMat;

            // Back Quad (faces opposite direction so piece is double-sided when spinning)
            GameObject backQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            backQuad.name = "PieceQuad_Back";
            backQuad.transform.SetParent(_shardVisual, false);
            backQuad.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            backQuad.transform.localScale = new Vector3(quadW, quadH, 1f);
            Destroy(backQuad.GetComponent<Collider>());
            backQuad.GetComponent<Renderer>().material = shardMat;

            // Glowing rim light
            GameObject glowLight = new GameObject("ShardGlow");
            glowLight.transform.SetParent(_shardVisual, false);
            glowLight.transform.localPosition = Vector3.zero;
            Light l = glowLight.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = (fragmentIndex == 1) ? new Color(0.2f, 0.85f, 1f) :
                      (fragmentIndex == 2) ? new Color(1f, 0.75f, 0.2f) :
                                             new Color(0.3f, 1f, 0.6f);
            l.range = 3.5f;
            l.intensity = 2.5f;

            // Sky-beacon pillar (thin cyan/gold column)
            _beacon = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _beacon.name = "FragmentBeacon";
            _beacon.transform.SetParent(transform, false);
            _beacon.transform.localPosition = new Vector3(0f, 9f, 0f);
            _beacon.transform.localScale = new Vector3(0.22f, 9f, 0.22f);
            Destroy(_beacon.GetComponent<Collider>());

            Renderer bR = _beacon.GetComponent<Renderer>();
            if (bR != null)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
                if (s != null)
                {
                    bR.material = new Material(s);
                    bR.material.color = new Color(0.25f, 0.85f, 1f, 0.45f);
                }
            }

            EnsureCollider();
        }

        private void Update()
        {
            if (IsCollected) return;

            float bob = Mathf.Sin(Time.time * 2.2f) * 0.12f;
            Vector3 p = transform.position;
            p.y = _baseY + bob;
            transform.position = p;

            if (_shardVisual != null)
            {
                _shardVisual.Rotate(0f, 45f * Time.deltaTime, 0f, Space.World);
            }

            if (_player == null)
            {
                GameObject ari = GameObject.Find("Ari");
                if (ari != null) _player = ari.transform;
            }

            if (_player != null && Vector3.Distance(transform.position, _player.position) <= pickupRange)
            {
                if (Keyboard.current != null && (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.fKey.wasPressedThisFrame))
                {
                    Collect();
                }
            }
        }

        public void Collect()
        {
            if (IsCollected) return;
            IsCollected = true;

            FragmentsCollected++;
            Debug.Log($"[Echoes] Collected Painting Puzzle Piece {fragmentIndex}/3! Total: {FragmentsCollected}/3. Bring to Master Canvas!");

            Echoes.Painterly.BrushStrokeFx.Spawn(transform.position + Vector3.up * 0.8f, Vector3.up, 2.5f);

            OnFragmentCollected?.Invoke(fragmentIndex);

            gameObject.SetActive(false);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.2f, 0.85f, 1f, 0.4f);
            Gizmos.DrawWireSphere(transform.position, pickupRange);
        }
    }
}
