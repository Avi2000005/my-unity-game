using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Echoes.Painterly.Level3
{
    [AddComponentMenu("Echoes/Level 3/Bubble Shooter Controller")]
    public class BubbleShooterController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private BubbleGridView gridView;
        [SerializeField] private Level3Config config;

        [Header("Shooter Position & Aim")]
        [SerializeField] private Vector2 shooterPos = new Vector2(0f, -4.5f);
        [SerializeField] private Vector2 nextPreviewOffset = new Vector2(-1.8f, 0f);
        [SerializeField] private float minAimAngle = 18f;
        [SerializeField] private float maxAimAngle = 162f;

        private BubbleGameCore _core;
        private BubbleColor _currentLoadedColor = BubbleColor.None;
        private BubbleColor _nextColor = BubbleColor.None;
        private GameObject _loadedBubbleObj;
        private GameObject _nextBubbleObj;
        private LineRenderer _aimLine;

        private Vector2 _minigameMousePos;
        private bool _isAiming;
        private bool _isFiring;
        private float _rowPushTimer;
        private bool _isGameActive;

        public BubbleGameCore Core => _core;
        public BubbleGridView GridView => gridView;
        public Level3Config Config => config != null ? config : Level3Config.Instance;
        public bool IsGameActive => _isGameActive;

        public event System.Action<int> OnAriDamagedByDanger;
        public event System.Action OnPuzzleCleared;

        private void Awake()
        {
            if (config == null) config = Level3Config.Instance;
            if (gridView == null) gridView = GetComponentInChildren<BubbleGridView>() ?? GetComponent<BubbleGridView>();
            CreateAimLine();
        }

        private void Start()
        {
            if (_core == null)
            {
                InitializeGame();
            }
        }

        public void InitializeGame()
        {
            _core = new BubbleGameCore(
                evenCols: Config.evenColumns,
                oddCols: Config.oddColumns,
                maxRows: Config.maxRows,
                dangerRow: Config.dangerRow);

            _core.TargetPopCount = Config.targetPopCount;
            _core.InitializeBoard(Config.startingRows);

            if (gridView != null)
            {
                gridView.BindCore(_core);
            }

            _core.OnDangerPenalty += HandleDangerPenalty;
            _core.OnGameWon += HandleGameWon;

            _rowPushTimer = Config.rowPushInterval;
            _isGameActive = true;

            // Pick initial bubbles
            _currentLoadedColor = GetValidShooterColor();
            _nextColor = GetValidShooterColor();
            UpdateShooterBubbleVisuals();
        }

        private BubbleColor GetValidShooterColor()
        {
            if (_core == null) return BubbleColor.Blue;
            var activeColors = _core.GetColorsOnBoard();
            if (activeColors.Count > 0)
            {
                return activeColors[Random.Range(0, activeColors.Count)];
            }
            return _core.GetRandomColor();
        }

        private void CreateAimLine()
        {
            GameObject lineObj = new GameObject("AimTrajectory");
            lineObj.transform.parent = transform;
            lineObj.transform.localPosition = Vector3.zero;

            _aimLine = lineObj.AddComponent<LineRenderer>();
            _aimLine.useWorldSpace = false;
            _aimLine.startWidth = 0.08f;
            _aimLine.endWidth = 0.04f;
            _aimLine.material = new Material(Shader.Find("Sprites/Default"));
            _aimLine.startColor = new Color(1f, 1f, 1f, 0.75f);
            _aimLine.endColor = new Color(1f, 1f, 1f, 0.2f);
            _aimLine.positionCount = 3;
            _aimLine.enabled = false;
        }

        private void Update()
        {
            if (!_isGameActive || _core == null) return;

            // Row push timer counts down only when NOT finishing (< 12 bubbles remaining stops adding rows)
            if (_core.TotalBubblesRemaining > 12)
            {
                _rowPushTimer -= Time.deltaTime;
                if (_rowPushTimer <= 0f)
                {
                    _rowPushTimer = Config.rowPushInterval;
                    _core.PushRow();
                    if (gridView != null) gridView.AnimateRowPush();
                }
            }

            // Update aim line if aiming in puzzle mode
            if (_isAiming && !_isFiring)
            {
                UpdateAimTrajectory();
            }
            else if (_aimLine != null && _aimLine.enabled)
            {
                _aimLine.enabled = false;
            }
        }

        public void SetMinigameMousePosition(Vector2 localPos, bool isPuzzleMode)
        {
            _minigameMousePos = localPos;
            _isAiming = isPuzzleMode && _isGameActive;
        }

        public void TryShootBubble()
        {
            if (!_isGameActive || _isFiring || _currentLoadedColor == BubbleColor.None) return;

            Vector2 diff = _minigameMousePos - shooterPos;
            if (diff.sqrMagnitude < 0.001f) diff = Vector2.up;

            float angle = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;
            angle = Mathf.Clamp(angle, minAimAngle, maxAimAngle);
            Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));

            StartCoroutine(ShootProjectileRoutine(dir));
        }

        private void UpdateAimTrajectory()
        {
            if (_aimLine == null || gridView == null) return;

            Vector2 diff = _minigameMousePos - shooterPos;
            if (diff.sqrMagnitude < 0.001f) diff = Vector2.up;

            float angle = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;
            angle = Mathf.Clamp(angle, minAimAngle, maxAimAngle);
            Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));

            _aimLine.enabled = true;
            float leftX = gridView.LeftWallX + (Config.bubbleDiameter * 0.5f);
            float rightX = gridView.RightWallX - (Config.bubbleDiameter * 0.5f);
            float ceilY = gridView.CeilingY;

            Vector2 p0 = shooterPos;
            Vector2 p1;
            Vector2 p2;

            // Calculate bounce on side wall
            float tWall = dir.x < 0f ? (leftX - p0.x) / dir.x : (rightX - p0.x) / dir.x;
            float yWall = p0.y + dir.y * tWall;

            if (tWall > 0f && yWall < ceilY)
            {
                p1 = new Vector2(dir.x < 0f ? leftX : rightX, yWall);
                Vector2 reflectedDir = new Vector2(-dir.x, dir.y);
                float tCeil = (ceilY - p1.y) / reflectedDir.y;
                p2 = p1 + reflectedDir * tCeil;
                _aimLine.positionCount = 3;
                _aimLine.SetPosition(0, p0);
                _aimLine.SetPosition(1, p1);
                _aimLine.SetPosition(2, p2);
            }
            else
            {
                float tCeil = (ceilY - p0.y) / dir.y;
                p1 = p0 + dir * tCeil;
                _aimLine.positionCount = 2;
                _aimLine.SetPosition(0, p0);
                _aimLine.SetPosition(1, p1);
            }
        }

        private IEnumerator ShootProjectileRoutine(Vector2 initialDir)
        {
            _isFiring = true;
            if (_aimLine != null) _aimLine.enabled = false;

            BubbleColor colorToShoot = _currentLoadedColor;
            if (_loadedBubbleObj != null) Destroy(_loadedBubbleObj);

            // Create moving projectile
            GameObject proj = new GameObject("FiredBubble");
            proj.transform.parent = transform;
            proj.transform.localPosition = shooterPos;
            proj.transform.localScale = Vector3.one * Config.bubbleDiameter;

            var sr = proj.AddComponent<SpriteRenderer>();
            sr.sprite = BubbleGridView.GetBubbleSprite();
            sr.color = Config.GetColor(colorToShoot);
            sr.sortingOrder = 20;

            Vector2 pos = shooterPos;
            Vector2 dir = initialDir.normalized;
            float speed = Config.shootSpeed;

            float leftX = gridView.LeftWallX + (Config.bubbleDiameter * 0.5f);
            float rightX = gridView.RightWallX - (Config.bubbleDiameter * 0.5f);
            float ceilY = gridView.CeilingY;

            bool hit = false;
            GridPos snapPos = default;

            while (!hit)
            {
                float dt = Time.deltaTime;
                pos += dir * speed * dt;

                // Bounce off left/right walls
                if (pos.x <= leftX)
                {
                    pos.x = leftX;
                    dir.x = -dir.x;
                }
                else if (pos.x >= rightX)
                {
                    pos.x = rightX;
                    dir.x = -dir.x;
                }

                // Check collision with ceiling
                if (pos.y >= ceilY)
                {
                    pos.y = ceilY;
                    snapPos = gridView.WorldToClosestGridPos(pos);
                    snapPos.Row = 0; // Snap directly to row 0
                    hit = true;
                }
                else
                {
                    // Check proximity with existing bubbles on board (find closest hit)
                    float minBubbleDist = float.MaxValue;
                    GridPos closestBubble = new GridPos(-1, -1);

                    for (int r = 0; r < _core.MaxRows; r++)
                    {
                        int cols = _core.GetColumnCount(r);
                        for (int c = 0; c < cols; c++)
                        {
                            if (_core.GetBubble(r, c) != BubbleColor.None)
                            {
                                Vector2 bPos = gridView.GridToWorldPos(r, c);
                                float dist = Vector2.Distance(pos, bPos);
                                if (dist <= Config.bubbleDiameter * 0.90f && dist < minBubbleDist)
                                {
                                    minBubbleDist = dist;
                                    closestBubble = new GridPos(r, c);
                                }
                            }
                        }
                    }

                    if (closestBubble.Row >= 0)
                    {
                        snapPos = FindBestEmptyNeighbor(closestBubble.Row, closestBubble.Col, pos);
                        hit = true;
                    }
                }

                proj.transform.localPosition = pos;
                yield return null;
            }

            Destroy(proj);

            // Snap into core and evaluate matches
            if (_core.TryPlaceBubble(snapPos.Row, snapPos.Col, colorToShoot, out var matched, out var dropped))
            {
                if (matched.Count > 0 || dropped.Count > 0)
                {
                    gridView.PlayPopAnimations(matched, dropped);
                }
                else
                {
                    gridView.SpawnBubbleObject(snapPos, colorToShoot, animateIn: true);
                }
            }

            // Cycle loaded bubbles
            _currentLoadedColor = _nextColor;
            _nextColor = GetValidShooterColor();

            var activeBoardColors = _core.GetColorsOnBoard();
            if (activeBoardColors.Count > 0)
            {
                if (!activeBoardColors.Contains(_currentLoadedColor))
                {
                    _currentLoadedColor = activeBoardColors[Random.Range(0, activeBoardColors.Count)];
                }
                if (!activeBoardColors.Contains(_nextColor))
                {
                    _nextColor = activeBoardColors[Random.Range(0, activeBoardColors.Count)];
                }
            }

            UpdateShooterBubbleVisuals();

            _isFiring = false;
        }

        private GridPos FindBestEmptyNeighbor(int hitRow, int hitCol, Vector2 projectilePos)
        {
            var neighbors = _core.GetNeighbors(hitRow, hitCol);
            GridPos bestPos = new GridPos(-1, -1);
            float bestDist = float.MaxValue;

            foreach (var n in neighbors)
            {
                if (_core.GetBubble(n) == BubbleColor.None)
                {
                    Vector2 nPos = gridView.GridToWorldPos(n);
                    float d = Vector2.Distance(projectilePos, nPos);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        bestPos = n;
                    }
                }
            }

            // If direct neighbors are full, fallback to closest empty cell on the entire grid
            if (bestPos.Row < 0)
            {
                for (int r = 0; r < _core.MaxRows; r++)
                {
                    int cols = _core.GetColumnCount(r);
                    for (int c = 0; c < cols; c++)
                    {
                        if (_core.GetBubble(r, c) == BubbleColor.None)
                        {
                            Vector2 cellPos = gridView.GridToWorldPos(r, c);
                            float d = Vector2.Distance(projectilePos, cellPos);
                            if (d < bestDist)
                            {
                                bestDist = d;
                                bestPos = new GridPos(r, c);
                            }
                        }
                    }
                }
            }

            return bestPos.Row >= 0 ? bestPos : new GridPos(hitRow, hitCol);
        }

        private void UpdateShooterBubbleVisuals()
        {
            if (_loadedBubbleObj != null) Destroy(_loadedBubbleObj);
            if (_nextBubbleObj != null) Destroy(_nextBubbleObj);

            if (_currentLoadedColor != BubbleColor.None)
            {
                _loadedBubbleObj = new GameObject("LoadedBubble");
                _loadedBubbleObj.transform.parent = transform;
                _loadedBubbleObj.transform.localPosition = (Vector3)shooterPos + Vector3.forward * 0.05f;
                _loadedBubbleObj.transform.localScale = Vector3.one * Config.bubbleDiameter;

                var sr = _loadedBubbleObj.AddComponent<SpriteRenderer>();
                sr.sprite = BubbleGridView.GetBubbleSprite();
                sr.color = Config.GetColor(_currentLoadedColor);
                sr.sortingOrder = 18;
            }

            if (_nextColor != BubbleColor.None)
            {
                _nextBubbleObj = new GameObject("NextBubblePreview");
                _nextBubbleObj.transform.parent = transform;
                _nextBubbleObj.transform.localPosition = (Vector3)(shooterPos + nextPreviewOffset) + Vector3.forward * 0.05f;
                _nextBubbleObj.transform.localScale = Vector3.one * (Config.bubbleDiameter * 0.7f);

                var sr = _nextBubbleObj.AddComponent<SpriteRenderer>();
                sr.sprite = BubbleGridView.GetBubbleSprite();
                sr.color = Config.GetColor(_nextColor);
                sr.sortingOrder = 18;
            }
        }

        private void HandleDangerPenalty()
        {
            OnAriDamagedByDanger?.Invoke(Config.dangerDamage);
            if (gridView != null) gridView.RebuildVisuals();
        }

        private void HandleGameWon()
        {
            _isGameActive = false;
            if (_aimLine != null) _aimLine.enabled = false;
            OnPuzzleCleared?.Invoke();
        }

        public void RestartGame()
        {
            if (_loadedBubbleObj != null) Destroy(_loadedBubbleObj);
            if (_nextBubbleObj != null) Destroy(_nextBubbleObj);
            _isFiring = false;
            InitializeGame();
            if (gridView != null) gridView.RebuildVisuals();
        }
    }
}
