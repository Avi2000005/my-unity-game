using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Echoes.Painterly.Level2
{
    [AddComponentMenu("Echoes/Level 2/Map System L2")]
    public class MapSystemL2 : MonoBehaviour
    {
        public static MapSystemL2 Instance { get; private set; }

        [Header("Minimap Camera Settings")]
        [SerializeField] private float minimapOrthographicSize = 40f;
        [SerializeField] private int renderTextureResolution = 256;
        [SerializeField] private LayerMask minimapCullingMask = ~0;

        private Camera _minimapCam;
        private RenderTexture _minimapRT;
        private Texture2D _circleMaskTex;
        private Texture2D _whiteTex;

        private Transform _player;
        private bool _isFullMapOpen;

        // Tactical Forest Map World Bounds
        private const float MapMinX = -85f;
        private const float MapMaxX = 85f;
        private const float MapMinZ = -30f;
        private const float MapMaxZ = 95f;

        private GUIStyle _hudTextStyle;
        private GUIStyle _hudBoldStyle;
        private GUIStyle _screenEdgeStyle;
        private int _cachedScreenHeight = -1;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            FindPlayer();
            SetupMinimapCamera();
            GenerateCircularTextures();
        }

        private void FindPlayer()
        {
            if (_player == null)
            {
                GameObject ari = GameObject.Find("Ari");
                if (ari != null) _player = ari.transform;
            }
        }

        private void SetupMinimapCamera()
        {
            GameObject camObj = new GameObject("MinimapCamera_TopDown");
            camObj.transform.SetParent(transform);

            _minimapCam = camObj.AddComponent<Camera>();
            _minimapCam.orthographic = true;
            _minimapCam.orthographicSize = minimapOrthographicSize;
            _minimapCam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            _minimapCam.clearFlags = CameraClearFlags.SolidColor;
            _minimapCam.backgroundColor = new Color(0.10f, 0.16f, 0.12f, 1f);
            _minimapCam.cullingMask = minimapCullingMask;
            _minimapCam.depth = -10;

            _minimapRT = new RenderTexture(renderTextureResolution, renderTextureResolution, 16, RenderTextureFormat.ARGB32);
            _minimapRT.Create();
            _minimapCam.targetTexture = _minimapRT;
        }

        private void GenerateCircularTextures()
        {
            int res = 256;
            _circleMaskTex = new Texture2D(res, res, TextureFormat.RGBA32, false);
            _whiteTex = new Texture2D(1, 1);
            _whiteTex.SetPixel(0, 0, Color.white);
            _whiteTex.Apply();

            float center = res * 0.5f;
            float radius = center - 3f;
            float radiusInner = radius - 2f;

            Color[] pixels = new Color[res * res];
            for (int y = 0; y < res; y++)
            {
                for (int x = 0; x < res; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    if (d <= radiusInner)
                    {
                        pixels[y * res + x] = Color.white;
                    }
                    else if (d <= radius)
                    {
                        float alpha = Mathf.Clamp01(1f - (d - radiusInner) / (radius - radiusInner));
                        pixels[y * res + x] = new Color(1f, 1f, 1f, alpha);
                    }
                    else
                    {
                        pixels[y * res + x] = Color.clear;
                    }
                }
            }

            _circleMaskTex.SetPixels(pixels);
            _circleMaskTex.Apply();
        }

        private void OnDestroy()
        {
            if (_minimapRT != null)
            {
                _minimapRT.Release();
                Destroy(_minimapRT);
            }
            if (_circleMaskTex != null) Destroy(_circleMaskTex);
            if (_whiteTex != null) Destroy(_whiteTex);
        }

        private void LateUpdate()
        {
            FindPlayer();

            if (_player != null && _minimapCam != null)
            {
                _minimapCam.transform.position = new Vector3(_player.position.x, 90f, _player.position.z);
            }

            if (Keyboard.current != null)
            {
                if (Keyboard.current.mKey.wasPressedThisFrame)
                {
                    _isFullMapOpen = !_isFullMapOpen;
                }
                else if (Keyboard.current.escapeKey.wasPressedThisFrame && _isFullMapOpen)
                {
                    _isFullMapOpen = false;
                }
            }
        }

        private void EnsureStyles()
        {
            if (_hudTextStyle == null || _cachedScreenHeight != Screen.height)
            {
                _cachedScreenHeight = Screen.height;
                float scale = Mathf.Clamp(Screen.height / 1080f, 0.7f, 1.4f);

                _hudTextStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = Mathf.RoundToInt(11f * scale),
                    alignment = TextAnchor.MiddleCenter
                };
                _hudTextStyle.normal.textColor = Color.white;

                _hudBoldStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = Mathf.RoundToInt(12f * scale),
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _hudBoldStyle.normal.textColor = Color.white;

                _screenEdgeStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = Mathf.RoundToInt(13f * scale),
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _screenEdgeStyle.normal.textColor = new Color(1f, 0.95f, 0.35f);
            }
        }

        private void OnGUI()
        {
            if (_whiteTex == null || _circleMaskTex == null) return;
            EnsureStyles();

            // 1. Screen-Edge Objective Arrow with Distance
            DrawScreenEdgeObjectiveArrow();

            // 2. Circular Minimap
            DrawCircularMinimap();

            // 3. Full Map Overlay
            if (_isFullMapOpen)
            {
                DrawFullMapOverlay();
            }
        }

        private void DrawCircularMinimap()
        {
            if (_minimapRT == null || _player == null) return;

            float scale = Mathf.Clamp(Screen.height / 1080f, 0.7f, 1.4f);
            float radius = 72f * scale;
            float cx = Screen.width - radius - 24f * scale;
            float cy = Screen.height - radius - 24f * scale;

            Rect mapRect = new Rect(cx - radius, cy - radius, radius * 2f, radius * 2f);

            // Circular Minimap Backdrop
            Color prev = GUI.color;
            GUI.color = new Color(0.06f, 0.1f, 0.08f, 0.95f);
            GUI.DrawTexture(mapRect, _circleMaskTex);

            // Draw Top-down orthographic camera view
            GUI.color = Color.white;
            GUI.DrawTexture(mapRect, _minimapRT);

            // Outer Glowing Circular Ring
            GUI.color = new Color(0.25f, 0.75f, 1f, 0.85f);
            DrawCircleWire(cx, cy, radius, 2.5f);
            GUI.color = new Color(0.15f, 0.45f, 0.7f, 0.4f);
            DrawCircleWire(cx, cy, radius - 4f, 1f);

            // Compass Cardinal N indicator
            float northY = cy - radius + 10f;
            GUI.color = new Color(1f, 0.35f, 0.35f);
            GUI.Label(new Rect(cx - 8f, northY - 8f, 16f, 16f), "N", _hudBoldStyle);

            // Objective Marker on Minimap
            if (ObjectiveManager.Instance != null && ObjectiveManager.Instance.HasActiveMarker)
            {
                Vector3 target = ObjectiveManager.Instance.CurrentTargetPosition;
                Vector3 offset = target - _player.position;

                float worldScale = (radius - 12f) / minimapOrthographicSize;
                Vector2 rel = new Vector2(offset.x * worldScale, -offset.z * worldScale);
                float maxDist = radius - 14f;

                Vector2 markerPos;
                bool isClamped = false;
                if (rel.magnitude > maxDist)
                {
                    markerPos = new Vector2(cx, cy) + rel.normalized * maxDist;
                    isClamped = true;
                }
                else
                {
                    markerPos = new Vector2(cx, cy) + rel;
                }

                float pulse = (Mathf.Sin(Time.time * 6f) + 1f) * 0.5f;
                Color objCol = Color.Lerp(new Color(1f, 0.85f, 0.1f), new Color(1f, 0.3f, 0.1f), pulse);
                GUI.color = objCol;

                // Pulsing marker
                float markerSize = (isClamped ? 12f : 14f) + pulse * 4f;
                GUI.DrawTexture(new Rect(markerPos.x - markerSize * 0.5f, markerPos.y - markerSize * 0.5f, markerSize, markerSize), _whiteTex);
            }

            // Player Arrow in Center
            DrawPlayerArrow(cx, cy, _player.eulerAngles.y, 14f * scale);

            // Hotkey prompt badge
            GUI.color = new Color(0.05f, 0.08f, 0.12f, 0.85f);
            Rect badge = new Rect(cx - 40f * scale, cy + radius + 4f, 80f * scale, 20f * scale);
            GUI.DrawTexture(badge, _whiteTex);
            GUI.color = new Color(0.3f, 0.75f, 1f, 0.7f);
            GUI.DrawTexture(new Rect(badge.x, badge.y, badge.width, 1f), _whiteTex);
            GUI.DrawTexture(new Rect(badge.x, badge.y + badge.height - 1f, badge.width, 1f), _whiteTex);
            GUI.Label(badge, "[M] MAP", _hudTextStyle);

            GUI.color = prev;
        }

        private void DrawPlayerArrow(float cx, float cy, float yaw, float size)
        {
            Color prev = GUI.color;
            GUI.color = new Color(0.2f, 1f, 0.5f, 1f);

            Matrix4x4 m = GUI.matrix;
            GUIUtility.RotateAroundPivot(yaw, new Vector2(cx, cy));

            // Sharp chevron arrow pointing North (0 deg)
            GUI.DrawTexture(new Rect(cx - 2f, cy - size, 4f, size * 1.4f), _whiteTex);
            GUI.DrawTexture(new Rect(cx - size * 0.5f, cy + size * 0.2f, size, 3f), _whiteTex);

            GUI.matrix = m;
            GUI.color = prev;
        }

        private void DrawScreenEdgeObjectiveArrow()
        {
            if (ObjectiveManager.Instance == null || !ObjectiveManager.Instance.HasActiveMarker || Camera.main == null || _player == null) return;

            Vector3 targetPos = ObjectiveManager.Instance.CurrentTargetPosition;
            float distMeters = Vector3.Distance(_player.position, targetPos);

            Vector3 viewPt = Camera.main.WorldToViewportPoint(targetPos);
            Vector2 screenPt = new Vector2(viewPt.x * Screen.width, (1f - viewPt.y) * Screen.height);

            float margin = 48f;
            bool isBehind = viewPt.z <= 0f;
            bool isOffScreen = isBehind || screenPt.x < margin || screenPt.x > (Screen.width - margin) || screenPt.y < margin || screenPt.y > (Screen.height - margin);

            Color prev = GUI.color;
            float pulse = (Mathf.Sin(Time.time * 5f) + 1f) * 0.5f;
            Color markColor = Color.Lerp(new Color(1f, 0.9f, 0.2f), new Color(1f, 0.45f, 0.1f), pulse);

            if (!isOffScreen)
            {
                // In-World Screen Badge
                GUI.color = markColor;
                float sz = 16f + pulse * 4f;
                GUI.DrawTexture(new Rect(screenPt.x - sz * 0.5f, screenPt.y - sz * 0.5f, sz, sz), _whiteTex);

                // Distance label below marker
                GUI.color = new Color(0.05f, 0.08f, 0.14f, 0.9f);
                Rect textBg = new Rect(screenPt.x - 45f, screenPt.y + 14f, 90f, 22f);
                GUI.DrawTexture(textBg, _whiteTex);

                GUI.color = markColor;
                GUI.DrawTexture(new Rect(textBg.x, textBg.y, textBg.width, 1.5f), _whiteTex);
                GUI.Label(textBg, string.Format("{0}m", Mathf.RoundToInt(distMeters)), _screenEdgeStyle);
            }
            else
            {
                // Clamped Screen-Edge Indicator
                Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
                Vector2 dir = screenPt - center;
                if (isBehind) dir = -dir;
                if (dir.sqrMagnitude < 0.001f) dir = Vector2.up;

                // Clamp to screen edge rect [margin, Screen.width - margin]
                float slope = dir.y / (dir.x != 0f ? dir.x : 0.0001f);
                float halfW = (Screen.width * 0.5f) - margin;
                float halfH = (Screen.height * 0.5f) - margin;

                Vector2 edgePos;
                if (Mathf.Abs(dir.x) * halfH > Mathf.Abs(dir.y) * halfW)
                {
                    // Intersects vertical edge
                    float ex = dir.x > 0f ? halfW : -halfW;
                    float ey = ex * slope;
                    edgePos = center + new Vector2(ex, ey);
                }
                else
                {
                    // Intersects horizontal edge
                    float ey = dir.y > 0f ? halfH : -halfH;
                    float ex = ey / slope;
                    edgePos = center + new Vector2(ex, ey);
                }

                // Draw edge arrow rotated toward objective
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

                Matrix4x4 m = GUI.matrix;
                GUIUtility.RotateAroundPivot(angle, edgePos);

                GUI.color = markColor;
                // Triangular arrow head
                GUI.DrawTexture(new Rect(edgePos.x - 12f, edgePos.y - 12f, 24f, 24f), _whiteTex);

                GUI.matrix = m;

                // Distance tag badge offset inward
                Vector2 tagPos = edgePos - dir.normalized * 32f;
                Rect tagBg = new Rect(tagPos.x - 38f, tagPos.y - 12f, 76f, 24f);

                GUI.color = new Color(0.06f, 0.08f, 0.14f, 0.95f);
                GUI.DrawTexture(tagBg, _whiteTex);

                GUI.color = markColor;
                GUI.DrawTexture(new Rect(tagBg.x, tagBg.y, tagBg.width, 1.5f), _whiteTex);
                GUI.DrawTexture(new Rect(tagBg.x, tagBg.y + tagBg.height - 1.5f, tagBg.width, 1.5f), _whiteTex);
                GUI.Label(tagBg, string.Format("> {0}m", Mathf.RoundToInt(distMeters)), _screenEdgeStyle);
            }

            GUI.color = prev;
        }

        private void DrawFullMapOverlay()
        {
            float scale = Mathf.Clamp(Screen.height / 1080f, 0.7f, 1.4f);
            float mapW = Mathf.Min(Screen.width * 0.88f, 960f * scale);
            float mapH = Mathf.Min(Screen.height * 0.86f, 680f * scale);
            float mx = (Screen.width - mapW) * 0.5f;
            float my = (Screen.height - mapH) * 0.5f;

            Color prev = GUI.color;

            // Fullscreen Dimmer
            GUI.color = new Color(0.02f, 0.04f, 0.03f, 0.75f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _whiteTex);

            // Dark Glass Map Window
            Rect windowRect = new Rect(mx, my, mapW, mapH);
            GUI.color = new Color(0.06f, 0.09f, 0.12f, 0.96f);
            GUI.DrawTexture(windowRect, _whiteTex);

            // Glowing Border
            GUI.color = new Color(0.25f, 0.7f, 0.95f, 0.85f);
            GUI.DrawTexture(new Rect(mx, my, mapW, 2f), _whiteTex);
            GUI.DrawTexture(new Rect(mx, my + mapH - 2f, mapW, 2f), _whiteTex);
            GUI.DrawTexture(new Rect(mx, my, 2f, mapH), _whiteTex);
            GUI.DrawTexture(new Rect(mx + mapW - 2f, my, 2f, mapH), _whiteTex);

            // Header Title Bar
            float headerH = 46f * scale;
            Rect headerRect = new Rect(mx, my, mapW, headerH);
            GUI.color = new Color(0.08f, 0.14f, 0.2f, 0.9f);
            GUI.DrawTexture(headerRect, _whiteTex);
            GUI.color = new Color(0.35f, 0.85f, 1f);
            GUI.Label(headerRect, "FOREST TACTICAL MAP  -  POINTS OF INTEREST", _hudBoldStyle);

            // Map Canvas Area
            float pad = 24f * scale;
            float canvasX = mx + pad;
            float canvasY = my + headerH + 12f;
            float canvasW = mapW - pad * 2f;
            float canvasH = mapH - headerH - 58f * scale;

            // Canvas Grid Backdrop
            GUI.color = new Color(0.04f, 0.06f, 0.09f, 0.9f);
            Rect canvasRect = new Rect(canvasX, canvasY, canvasW, canvasH);
            GUI.DrawTexture(canvasRect, _whiteTex);

            // Draw Trail lines
            DrawTrailLine(canvasX, canvasY, canvasW, canvasH, 0f, 0f, 0f, 32f);
            DrawTrailLine(canvasX, canvasY, canvasW, canvasH, 0f, 32f, 20f, 50f);
            DrawTrailLine(canvasX, canvasY, canvasW, canvasH, 0f, 32f, -22f, 42f);
            DrawTrailLine(canvasX, canvasY, canvasW, canvasH, 0f, 32f, 4f, 62f);
            DrawTrailLine(canvasX, canvasY, canvasW, canvasH, 4f, 62f, 4f, 68f);

            // Draw POI Markers
            MapMarker[] markers = FindObjectsByType<MapMarker>();
            foreach (var marker in markers)
            {
                if (marker == null) continue;
                Vector3 mPos = marker.transform.position;
                Vector2 pt = WorldToCanvas(canvasX, canvasY, canvasW, canvasH, mPos.x, mPos.z);

                bool isObj = marker.isCurrentObjective;
                bool discovered = marker.isDiscovered;

                float pulse = isObj ? (Mathf.Sin(Time.time * 5f) + 1f) * 0.5f : 0f;
                float pinSize = (isObj ? 14f : 10f) + pulse * 6f;

                Color pinColor = isObj 
                    ? Color.Lerp(new Color(1f, 0.85f, 0.1f), new Color(1f, 0.35f, 0.1f), pulse)
                    : (discovered ? new Color(0.3f, 0.95f, 0.45f) : new Color(0.5f, 0.6f, 0.7f, 0.6f));

                GUI.color = pinColor;
                GUI.DrawTexture(new Rect(pt.x - pinSize * 0.5f, pt.y - pinSize * 0.5f, pinSize, pinSize), _whiteTex);

                // Label
                string labelText = discovered ? marker.poiName : "? Undiscovered Site";
                if (_player != null)
                {
                    float d = Vector3.Distance(_player.position, mPos);
                    labelText += string.Format(" ({0}m)", Mathf.RoundToInt(d));
                }

                GUIStyle s = new GUIStyle(_hudTextStyle) { alignment = TextAnchor.MiddleLeft };
                s.normal.textColor = pinColor;
                GUI.Label(new Rect(pt.x + 12f, pt.y - 10f, 240f, 20f), labelText, s);
            }

            // Draw Player on Full Map
            if (_player != null)
            {
                Vector2 playerPt = WorldToCanvas(canvasX, canvasY, canvasW, canvasH, _player.position.x, _player.position.z);

                GUI.color = new Color(0.2f, 1f, 0.5f, 0.3f);
                GUI.DrawTexture(new Rect(playerPt.x - 14f, playerPt.y - 14f, 28f, 28f), _whiteTex);

                GUI.color = new Color(0.2f, 1f, 0.5f, 1f);
                GUI.DrawTexture(new Rect(playerPt.x - 6f, playerPt.y - 6f, 12f, 12f), _whiteTex);

                // Heading line
                Vector3 fwd = _player.forward * 18f;
                Vector2 headPt = WorldToCanvas(canvasX, canvasY, canvasW, canvasH, _player.position.x + fwd.x, _player.position.z + fwd.z);
                DrawCanvasLine(playerPt, headPt, new Color(0.2f, 1f, 0.5f, 0.8f));

                GUIStyle ps = new GUIStyle(_hudBoldStyle) { alignment = TextAnchor.MiddleLeft };
                ps.normal.textColor = new Color(0.2f, 1f, 0.5f);
                GUI.Label(new Rect(playerPt.x + 10f, playerPt.y - 12f, 100f, 20f), "ARI (YOU)", ps);
            }

            // Bottom Legend
            float botH = 34f * scale;
            Rect botRect = new Rect(mx, my + mapH - botH, mapW, botH);
            GUI.color = new Color(0.05f, 0.08f, 0.12f, 0.95f);
            GUI.DrawTexture(botRect, _whiteTex);
            GUI.color = new Color(0.6f, 0.8f, 0.95f);
            GUI.Label(botRect, "[ARI (YOU)]   [* ACTIVE OBJECTIVE (PULSING)]   [O DISCOVERED POI]   |   PRESS [M] OR [ESC] TO CLOSE", _hudTextStyle);

            GUI.color = prev;
        }

        private Vector2 WorldToCanvas(float cx, float cy, float cw, float ch, float wx, float wz)
        {
            float nx = Mathf.Clamp01((wx - MapMinX) / (MapMaxX - MapMinX));
            // Invert Z so North is up
            float nz = Mathf.Clamp01(1f - ((wz - MapMinZ) / (MapMaxZ - MapMinZ)));
            return new Vector2(cx + nx * cw, cy + nz * ch);
        }

        private void DrawTrailLine(float cx, float cy, float cw, float ch, float x1, float z1, float x2, float z2)
        {
            Vector2 p1 = WorldToCanvas(cx, cy, cw, ch, x1, z1);
            Vector2 p2 = WorldToCanvas(cx, cy, cw, ch, x2, z2);
            DrawCanvasLine(p1, p2, new Color(0.35f, 0.6f, 0.85f, 0.35f));
        }

        private void DrawCanvasLine(Vector2 from, Vector2 to, Color color)
        {
            Color prev = GUI.color;
            GUI.color = color;

            Vector2 dir = to - from;
            float len = dir.magnitude;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

            Matrix4x4 m = GUI.matrix;
            GUIUtility.RotateAroundPivot(angle, from);
            GUI.DrawTexture(new Rect(from.x, from.y - 1f, len, 2f), _whiteTex);
            GUI.matrix = m;

            GUI.color = prev;
        }

        private void DrawCircleWire(float cx, float cy, float r, float thickness)
        {
            int segments = 36;
            float angleStep = 360f / segments;

            for (int i = 0; i < segments; i++)
            {
                float a1 = i * angleStep * Mathf.Deg2Rad;
                float a2 = (i + 1) * angleStep * Mathf.Deg2Rad;
                Vector2 p1 = new Vector2(cx + Mathf.Cos(a1) * r, cy + Mathf.Sin(a1) * r);
                Vector2 p2 = new Vector2(cx + Mathf.Cos(a2) * r, cy + Mathf.Sin(a2) * r);

                Vector2 dir = p2 - p1;
                float len = dir.magnitude;
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

                Matrix4x4 m = GUI.matrix;
                GUIUtility.RotateAroundPivot(angle, p1);
                GUI.DrawTexture(new Rect(p1.x, p1.y - thickness * 0.5f, len, thickness), _whiteTex);
                GUI.matrix = m;
            }
        }
    }
}
