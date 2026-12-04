using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Echoes.Painterly.Level2
{
    /// <summary>
    /// MasterPaintingCanvas - The central base frame situated in the level.
    /// Displays the master easel where Ari brings the 3 broken puzzle image parts.
    /// When Ari places each piece, it swoops into the frame and clicks into place.
    /// When all 3 fragments are joined at this easel:
    ///   1. The full master painting is restored and shines with vibrant radiant light.
    ///   2. The entire world's color is restored (materials, lighting, fog, and saturation transition to full color).
    ///   3. Level 2 is finished: displays victory dialogue, shows the LEVEL 2 COMPLETE celebration screen,
    ///      updates the mission text, and saves progression.
    /// </summary>
    [AddComponentMenu("Echoes/Level 2/Master Painting Canvas")]
    public class MasterPaintingCanvas : MonoBehaviour, Echoes.Painterly.IInteractable
    {
        public static MasterPaintingCanvas Instance { get; private set; }

        [Header("Settings")]
        [SerializeField] private float interactRange = 4.0f;
        [SerializeField] private Vector2 canvasWorldSize = new Vector2(2.4f, 3.6f);

        [Header("State")]
        public int PiecesPlaced = 0;
        public bool IsComplete => PiecesPlaced >= 3;
        public bool WorldColorRestored { get; private set; } = false;

        public static event System.Action<int> OnPiecePlaced;
        public static event System.Action OnPaintingCompleted;
        public static event System.Action OnWorldColorRestored;

        // IInteractable
        public string Prompt
        {
            get
            {
                if (IsComplete) return "Master Painting [Restored Full Color ✓]";
                int held = FragmentPickup.FragmentsCollected;
                if (held > PiecesPlaced)
                {
                    return $"[E] Place Puzzle Piece {PiecesPlaced + 1}/3 into Master Canvas";
                }
                return $"Master Canvas ({PiecesPlaced}/3 Pieces Assembled)";
            }
        }

        public float Range => interactRange;
        public Transform At => transform;
        public bool CanInteract => !IsComplete && (FragmentPickup.FragmentsCollected > PiecesPlaced);

        public void Interact(Echoes.Painterly.AriMover by) => TryPlaceNextPiece();

        private Renderer _baseRenderer;
        private readonly Renderer[] _pieceRenderers = new Renderer[3];
        private Transform _canvasTransform;
        private Light _canvasGlow;
        private Transform _player;
        private bool _isPlacingAnimation;

        private void Awake()
        {
            Instance = this;
            ClearEncroachingVegetation();
            Build3DEaselAndCanvas();
        }

        /// <summary>
        /// Ensures trees, branches and foliage do not clip through the master painting or easel.
        /// Pushes any vegetation within 5.8m back to the clearing perimeter.
        /// </summary>
        private void ClearEncroachingVegetation()
        {
            Vector3 myPos = transform.position;
            var transforms = Object.FindObjectsByType<Transform>();
            foreach (var t in transforms)
            {
                if (t == null || t == transform || t.IsChildOf(transform)) continue;
                string tName = t.name;
                if (tName.StartsWith("Pine_") || tName.StartsWith("CommonTree_") || tName.StartsWith("Rock_"))
                {
                    float d = Vector2.Distance(new Vector2(t.position.x, t.position.z), new Vector2(myPos.x, myPos.z));
                    if (d < 5.8f)
                    {
                        Vector2 dir = new Vector2(t.position.x - myPos.x, t.position.z - myPos.z);
                        if (dir.sqrMagnitude < 0.01f) dir = new Vector2(-1f, 0f);
                        dir.Normalize();
                        t.position = new Vector3(myPos.x + dir.x * 7.5f, t.position.y, myPos.z + dir.y * 7.5f);
                    }
                }
            }
        }

        private void Start()
        {
            GameObject ari = GameObject.Find("Ari");
            if (ari != null) _player = ari.transform;
            EnsureColorRestoreTargets();
        }

        private void EnsureColorRestoreTargets()
        {
            string[] envNames = new string[] { "ForestGround", "--- ENVIRONMENT ---", "PointsOfInterest" };
            foreach (var name in envNames)
            {
                GameObject go = GameObject.Find(name);
                if (go != null && go.GetComponent<Echoes.Painterly.ColorRestoreTarget>() == null)
                {
                    go.AddComponent<Echoes.Painterly.ColorRestoreTarget>();
                }
            }

            Echoes.Painterly.ColorRestoreTarget.SetSealed(true);
            Echoes.Painterly.ColorRestoreTarget.SetAllImmediate(0f);

            Material[] loadedMats = Resources.FindObjectsOfTypeAll<Material>();
            foreach (var m in loadedMats)
            {
                if (m != null && m.HasProperty("_ColorRestore"))
                {
                    m.SetFloat("_ColorRestore", 0f);
                }
            }
        }

        private void Build3DEaselAndCanvas()
        {
            // 1. Easel Frame Legs
            GameObject easel = new GameObject("EaselSupport");
            easel.transform.SetParent(transform, false);

            Material woodMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            woodMat.color = new Color(0.25f, 0.18f, 0.12f);

            CreateEaselBeam(easel.transform, new Vector3(-1.1f, 1.8f, 0.2f), new Vector3(0.12f, 3.8f, 0.12f), Quaternion.Euler(6f, 0f, 6f), woodMat);
            CreateEaselBeam(easel.transform, new Vector3(1.1f, 1.8f, 0.2f), new Vector3(0.12f, 3.8f, 0.12f), Quaternion.Euler(6f, 0f, -6f), woodMat);
            CreateEaselBeam(easel.transform, new Vector3(0f, 1.8f, -0.9f), new Vector3(0.12f, 3.7f, 0.12f), Quaternion.Euler(-18f, 0f, 0f), woodMat);
            CreateEaselBeam(easel.transform, new Vector3(0f, 0.65f, 0.08f), new Vector3(2.6f, 0.14f, 0.25f), Quaternion.Euler(6f, 0f, 0f), woodMat);

            // 2. Master Canvas Root
            GameObject canvasObj = new GameObject("MasterCanvas");
            canvasObj.transform.SetParent(transform, false);
            canvasObj.transform.localPosition = new Vector3(0f, 2.35f, 0.05f);
            canvasObj.transform.localRotation = Quaternion.Euler(-6f, 180f, 0f);
            _canvasTransform = canvasObj.transform;

            Shader unlitTransparent = Shader.Find("Sprites/Default") ??
                                     Shader.Find("Universal Render Pipeline/Unlit") ??
                                     Shader.Find("Standard");

            // 3. Base Frame Quad
            GameObject baseQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            baseQuad.name = "BaseFrameQuad";
            baseQuad.transform.SetParent(_canvasTransform, false);
            baseQuad.transform.localScale = new Vector3(canvasWorldSize.x, canvasWorldSize.y, 1f);
            Destroy(baseQuad.GetComponent<Collider>());

            Texture2D baseTex = Resources.Load<Texture2D>("Painting/painting_base_frame");
            Material baseMat = new Material(unlitTransparent);
            if (baseTex != null) baseMat.mainTexture = baseTex;
            baseMat.color = new Color(0.85f, 0.9f, 1.0f, 1f);
            _baseRenderer = baseQuad.GetComponent<Renderer>();
            _baseRenderer.material = baseMat;

            // 4. Three Puzzle Piece Overlays
            for (int i = 0; i < 3; i++)
            {
                int pieceNum = i + 1;
                GameObject pieceQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                pieceQuad.name = $"PuzzlePiece_{pieceNum}_Overlay";
                pieceQuad.transform.SetParent(_canvasTransform, false);
                pieceQuad.transform.localPosition = new Vector3(0f, 0f, -0.005f * pieceNum);
                pieceQuad.transform.localScale = new Vector3(canvasWorldSize.x, canvasWorldSize.y, 1f);
                Destroy(pieceQuad.GetComponent<Collider>());

                Texture2D pieceTex = Resources.Load<Texture2D>($"Painting/puzzle_piece_{pieceNum}");
                Material pieceMat = new Material(unlitTransparent);
                if (pieceTex != null) pieceMat.mainTexture = pieceTex;
                pieceMat.color = Color.white;

                Renderer r = pieceQuad.GetComponent<Renderer>();
                r.material = pieceMat;
                pieceQuad.SetActive(false);

                _pieceRenderers[i] = r;
            }

            // 5. Canvas Lighting
            GameObject lightObj = new GameObject("CanvasLight");
            lightObj.transform.SetParent(_canvasTransform, false);
            lightObj.transform.localPosition = new Vector3(0f, 0f, -1.0f);
            _canvasGlow = lightObj.AddComponent<Light>();
            _canvasGlow.type = LightType.Point;
            _canvasGlow.color = new Color(0.3f, 0.75f, 1f);
            _canvasGlow.range = 5.0f;
            _canvasGlow.intensity = 2.0f;

            // Interaction collider trigger
            BoxCollider col = gameObject.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 1.5f, 0f);
            col.size = new Vector3(interactRange * 2f, 3.5f, interactRange * 2f);
        }

        private void CreateEaselBeam(Transform parent, Vector3 pos, Vector3 scale, Quaternion rot, Material mat)
        {
            GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cube);
            beam.name = "Beam";
            beam.transform.SetParent(parent, false);
            beam.transform.localPosition = pos;
            beam.transform.localRotation = rot;
            beam.transform.localScale = scale;
            Destroy(beam.GetComponent<Collider>());
            beam.GetComponent<Renderer>().material = mat;
        }

        private void Update()
        {
            if (IsComplete || _isPlacingAnimation) return;

            if (_player == null)
            {
                GameObject ari = GameObject.Find("Ari");
                if (ari != null) _player = ari.transform;
            }

            if (_player != null && Vector3.Distance(transform.position, _player.position) <= interactRange)
            {
                if (FragmentPickup.FragmentsCollected > PiecesPlaced)
                {
                    if (Keyboard.current != null && (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.fKey.wasPressedThisFrame))
                    {
                        TryPlaceNextPiece();
                    }
                }
            }
        }

        public void TryPlaceNextPiece()
        {
            if (IsComplete || _isPlacingAnimation) return;
            if (FragmentPickup.FragmentsCollected <= PiecesPlaced) return;

            int nextIndex = PiecesPlaced;
            StartCoroutine(PlacePieceAnimationRoutine(nextIndex));
        }

        private IEnumerator PlacePieceAnimationRoutine(int pieceIndex)
        {
            _isPlacingAnimation = true;

            int pieceNumber = pieceIndex + 1;
            Vector3 startPos = _player != null ? (_player.position + Vector3.up * 1.2f) : (transform.position + Vector3.up * 1.5f + Vector3.back * 2f);
            Vector3 targetPos = _canvasTransform.position;

            // Spawn flying puzzle piece proxy
            GameObject flyingPiece = GameObject.CreatePrimitive(PrimitiveType.Quad);
            flyingPiece.name = "FlyingPuzzlePiece";
            flyingPiece.transform.position = startPos;
            flyingPiece.transform.localScale = new Vector3(canvasWorldSize.x * 0.4f, canvasWorldSize.y * 0.4f, 1f);
            flyingPiece.transform.rotation = Quaternion.LookRotation(Camera.main != null ? Camera.main.transform.forward : Vector3.forward);
            Destroy(flyingPiece.GetComponent<Collider>());

            Texture2D cropTex = Resources.Load<Texture2D>($"Painting/puzzle_piece_{pieceNumber}_crop") ??
                               Resources.Load<Texture2D>($"Painting/puzzle_piece_{pieceNumber}");
            Material flyMat = new Material(Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit"));
            if (cropTex != null) flyMat.mainTexture = cropTex;
            flyingPiece.GetComponent<Renderer>().material = flyMat;

            // Fly smoothly towards canvas over 0.85s
            float elapsed = 0f;
            float duration = 0.85f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                Vector3 currentPos = Vector3.Lerp(startPos, targetPos, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.6f;
                flyingPiece.transform.position = currentPos;
                flyingPiece.transform.localScale = Vector3.Lerp(new Vector3(canvasWorldSize.x * 0.4f, canvasWorldSize.y * 0.4f, 1f),
                                                               new Vector3(canvasWorldSize.x, canvasWorldSize.y, 1f), t);
                flyingPiece.transform.rotation = Quaternion.Slerp(flyingPiece.transform.rotation, _canvasTransform.rotation, t);
                yield return null;
            }

            Destroy(flyingPiece);

            // Snap piece into master canvas
            if (pieceIndex >= 0 && pieceIndex < _pieceRenderers.Length && _pieceRenderers[pieceIndex] != null)
            {
                _pieceRenderers[pieceIndex].gameObject.SetActive(true);
            }

            PiecesPlaced++;

            // Snap burst VFX
            Echoes.Painterly.BrushStrokeFx.Spawn(targetPos, Vector3.up, 2.2f);
            Debug.Log($"[Echoes] Puzzle Piece {pieceNumber}/3 snapped into Master Canvas! Total in place: {PiecesPlaced}/3");

            OnPiecePlaced?.Invoke(PiecesPlaced);

            if (PiecesPlaced >= 3)
            {
                CompleteMasterPainting();
            }

            _isPlacingAnimation = false;
        }

        private void CompleteMasterPainting()
        {
            Debug.Log("[Echoes] ALL 3 PUZZLE PIECES ASSEMBLED AT THE MASTER EASEL! Starting World Color Restoration!");

            // Radiant golden completion glow
            if (_canvasGlow != null)
            {
                _canvasGlow.color = new Color(1f, 0.88f, 0.35f);
                _canvasGlow.intensity = 5.0f;
                _canvasGlow.range = 10.0f;
            }

            Echoes.Painterly.BrushStrokeFx.Spawn(_canvasTransform.position, Vector3.up, 4.5f);
            OnPaintingCompleted?.Invoke();

            // Trigger World Color Restoration and Level Completion Sequence
            StartCoroutine(RestoreWorldAndCompleteLevelRoutine());
        }

        private IEnumerator RestoreWorldAndCompleteLevelRoutine()
        {
            // 1. Unseal color restoration across all ColorRestoreTargets
            ColorRestoreTarget.SetSealed(false);

            // Start majestic panoramic camera flyaround showcasing the whole restored forest
            if (AriFollowCamera.Instance != null)
            {
                AriFollowCamera.Instance.StartVictoryCinematic(transform.position, 22f, 26f, 10f);
            }

            // 2. Notify any systems waiting for world restoration
            if (MangoTreeRoots.Instance != null)
            {
                MangoTreeRoots.Instance.UnlockRootSocket();
            }

            // Find Stylized Nature materials to smoothly restore their color channel
            List<Material> natureMats = new List<Material>();
            Material[] loadedMats = Resources.FindObjectsOfTypeAll<Material>();
            foreach (var m in loadedMats)
            {
                if (m != null && m.HasProperty("_ColorRestore"))
                {
                    natureMats.Add(m);
                }
            }

            float duration = 4.5f;
            float elapsed = 0f;

            Color initFog = RenderSettings.fogColor;
            Color targetFog = new Color(0.28f, 0.52f, 0.38f, 1f);

            Color initAmbient = RenderSettings.ambientLight;
            Color targetAmbient = new Color(0.48f, 0.52f, 0.44f, 1f);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                // Lerp material _ColorRestore from 0 to 1
                for (int i = 0; i < natureMats.Count; i++)
                {
                    if (natureMats[i] != null)
                    {
                        natureMats[i].SetFloat("_ColorRestore", t);
                    }
                }

                // Smoothly restore all active ColorRestoreTargets in scene
                ColorRestoreTarget.SetAllImmediate(t);

                // Lerp atmosphere & lighting to lush vibrant green
                RenderSettings.fogColor = Color.Lerp(initFog, targetFog, t);
                RenderSettings.ambientLight = Color.Lerp(initAmbient, targetAmbient, t);

                // Post-process greyscale effect fade out
                if (WorldGreyscaleEffect.Instance != null)
                {
                    WorldGreyscaleEffect.Instance.saturation = t;
                }

                yield return null;
            }

            // Ensure full saturation
            for (int i = 0; i < natureMats.Count; i++)
            {
                if (natureMats[i] != null) natureMats[i].SetFloat("_ColorRestore", 1.0f);
            }
            ColorRestoreTarget.SetAllImmediate(1.0f);
            RenderSettings.fogColor = targetFog;
            RenderSettings.ambientLight = targetAmbient;
            if (WorldGreyscaleEffect.Instance != null)
            {
                WorldGreyscaleEffect.Instance.saturation = 1.0f;
            }

            OnWorldColorRestored?.Invoke();
            Debug.Log("[Echoes] World Color Fully Restored! All 3 fragments united!");

            // Stop snow/ice particles
            ParticleSystem[] particles = Object.FindObjectsByType<ParticleSystem>();
            foreach (var p in particles)
            {
                if (p.gameObject.name.ToLowerInvariant().Contains("snow"))
                {
                    p.Stop();
                }
            }

            // Save completion progress
            PlayerPrefs.SetInt("GreenUnlocked", 1);
            PlayerPrefs.SetInt("Level2Completed", 1);
            PlayerPrefs.SetInt("HighestUnlockedLevel", 3);
            PlayerPrefs.Save();

            WorldColorRestored = true;

            // 1. Update top objective banner to "LEVEL 2 COMPLETE"
            if (ObjectiveManager.Instance != null)
            {
                ObjectiveManager.Instance.SetStep(ObjectiveStep.S9_Restore);
            }

            // 2. Fire Level2Completed event
            MangoTreeRoots.TriggerLevel2Completed();
            GameSaveManager.UnlockLevel(3);
            GameSaveManager.HasGreenColor = true;

            // 3. DIRECTLY SHOW THE LEVEL 2 COMPLETE SCREEN AND MENU!
            Debug.Log("[Echoes] LEVEL 2 COMPLETED SUCCESSFULLY! Showing Victory Screen & Menu.");
            if (Level2HUD.Instance != null)
            {
                Level2HUD.Instance.ShowVictory();
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.9f, 0.7f, 0.2f, 0.4f);
            Gizmos.DrawWireSphere(transform.position, interactRange);
        }
    }
}
