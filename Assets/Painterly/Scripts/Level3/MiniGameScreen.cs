using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace Echoes.Painterly.Level3
{
    [AddComponentMenu("Echoes/Level 3/MiniGame Screen")]
    public class MiniGameScreen : MonoBehaviour
    {
        public static MiniGameScreen Instance { get; private set; }

        [Header("Render Texture Setup")]
        [SerializeField] private int textureWidth = 512;
        [SerializeField] private int textureHeight = 512;
        [SerializeField] private Camera minigameCamera;
        [SerializeField] private BubbleShooterController shooterController;

        [Header("Displays")]
        [SerializeField] private Renderer inWorldScreenRenderer;
        [SerializeField] private string texturePropertyName = "_BaseMap";
        [SerializeField] private RawImage hudOverlayImage;
        [SerializeField] private RectTransform hudOverlayRect;

        private RenderTexture _renderTexture;
        private Material _screenMaterialInstance;
        private bool _isPuzzleMode;

        public RenderTexture TargetTexture => _renderTexture;
        public BubbleShooterController Shooter => shooterController;

        private void Awake()
        {
            Instance = this;
            EnsureRenderTexture();
        }

        private void Start()
        {
            SetupCameraAndDisplays();
        }

        private void EnsureRenderTexture()
        {
            if (_renderTexture != null) return;

            _renderTexture = new RenderTexture(textureWidth, textureHeight, 16, RenderTextureFormat.ARGB32)
            {
                name = "RT_BubbleShooterMinigame",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            _renderTexture.Create();
        }

        public void SetupCameraAndDisplays()
        {
            EnsureRenderTexture();

            if (minigameCamera != null)
            {
                minigameCamera.targetTexture = _renderTexture;
            }

            // Assign to in-world 3D terminal screen mesh
            if (inWorldScreenRenderer != null)
            {
                _screenMaterialInstance = Application.isPlaying ? inWorldScreenRenderer.material : inWorldScreenRenderer.sharedMaterial;
                if (_screenMaterialInstance != null)
                {
                    if (_screenMaterialInstance.HasProperty(texturePropertyName))
                    {
                        _screenMaterialInstance.SetTexture(texturePropertyName, _renderTexture);
                    }
                    else if (_screenMaterialInstance.HasProperty("_MainTex"))
                    {
                        _screenMaterialInstance.SetTexture("_MainTex", _renderTexture);
                    }
                }
            }

            // Assign to HUD RawImage overlay
            if (hudOverlayImage != null)
            {
                hudOverlayImage.texture = _renderTexture;
            }
        }

        public void SetReferences(Camera cam, BubbleShooterController shooter, Renderer worldScreen, RawImage hudOverlay)
        {
            minigameCamera = cam;
            shooterController = shooter;
            inWorldScreenRenderer = worldScreen;
            hudOverlayImage = hudOverlay;
            if (hudOverlayImage != null) hudOverlayRect = hudOverlayImage.rectTransform;
            SetupCameraAndDisplays();
        }

        public void SetMode(bool isPuzzleMode)
        {
            _isPuzzleMode = isPuzzleMode;
        }

        private Rect _guiOverlayRect;
        public Rect GuiOverlayRect
        {
            get => _guiOverlayRect;
            set => _guiOverlayRect = value;
        }

        private void Update()
        {
            if (shooterController == null || minigameCamera == null) return;

            Vector2 screenMouse = Vector2.zero;
            if (Mouse.current != null)
            {
                screenMouse = Mouse.current.position.ReadValue();
            }
            else
            {
                try { screenMouse = Input.mousePosition; } catch { }
            }

            bool mouseClick = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            try { if (!mouseClick && Input.GetMouseButtonDown(0)) mouseClick = true; } catch { }

            if (_isPuzzleMode)
            {
                float u = 0.5f;
                float v = 0.7f;
                bool hasValidAim = false;

                // 1. Try OnGUI overlay rect if set
                if (_guiOverlayRect.width > 0f && _guiOverlayRect.height > 0f)
                {
                    float guiMouseX = screenMouse.x;
                    float guiMouseY = Screen.height - screenMouse.y;

                    // Compute normalized coords relative to the puzzle box
                    u = Mathf.Clamp01((guiMouseX - _guiOverlayRect.x) / _guiOverlayRect.width);
                    v = Mathf.Clamp01(1f - ((guiMouseY - _guiOverlayRect.y) / _guiOverlayRect.height));
                    hasValidAim = true;
                }
                else if (hudOverlayRect != null && hudOverlayRect.gameObject.activeInHierarchy)
                {
                    if (RectTransformUtility.ScreenPointToLocalPointInRectangle(hudOverlayRect, screenMouse, null, out Vector2 localPt))
                    {
                        Rect r = hudOverlayRect.rect;
                        if (r.width > 0f && r.height > 0f)
                        {
                            u = Mathf.Clamp01((localPt.x - r.xMin) / r.width);
                            v = Mathf.Clamp01((localPt.y - r.yMin) / r.height);
                            hasValidAim = true;
                        }
                    }
                }
                else
                {
                    u = Mathf.Clamp01(screenMouse.x / Mathf.Max(1f, Screen.width));
                    v = Mathf.Clamp01(screenMouse.y / Mathf.Max(1f, Screen.height));
                    hasValidAim = true;
                }

                if (hasValidAim)
                {
                    float camHeight = minigameCamera.orthographicSize * 2f;
                    float camWidth = camHeight * minigameCamera.aspect;
                    Vector3 camPos = minigameCamera.transform.position;

                    float worldX = camPos.x + (u - 0.5f) * camWidth;
                    float worldY = camPos.y + (v - 0.5f) * camHeight;

                    Vector3 localToShooter = shooterController.transform.InverseTransformPoint(new Vector3(worldX, worldY, shooterController.transform.position.z));
                    shooterController.SetMinigameMousePosition(new Vector2(localToShooter.x, localToShooter.y), true);

                    if (mouseClick)
                    {
                        shooterController.TryShootBubble();
                    }
                    return;
                }
            }

            // Not aiming at overlay
            shooterController.SetMinigameMousePosition(Vector2.zero, false);
        }

        private void OnDestroy()
        {
            if (_renderTexture != null)
            {
                _renderTexture.Release();
                Destroy(_renderTexture);
            }
            if (_screenMaterialInstance != null)
            {
                Destroy(_screenMaterialInstance);
            }
        }
    }
}
