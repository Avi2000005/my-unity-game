using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Echoes.Painterly;
using Echoes.Painterly.Level2;
using Echoes.Painterly.Level3;

namespace Echoes.Painterly.EditorTools
{
    [InitializeOnLoad]
    public static class Level3SubgameBuilder
    {
        private const string ScenePath = "Assets/Scenes/Level3.unity";
        private const string ConfigPath = "Assets/Resources/Level3Config.asset";
        private const string ScreenMatPath = "Assets/Art/Level3/Materials/M_TerminalScreen.mat";

        static Level3SubgameBuilder()
        {
        }

        [MenuItem("Echoes/Build Level 3 Terminal Subgame", priority = 13)]
        [MenuItem("Tools/Echoes/Build Level 3 Terminal Subgame", priority = 13)]
        public static void BuildTerminalSubgame()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            Debug.Log("[Echoes] === Starting Level 3 Terminal Subgame Construction ===");

            // 1. Open Scene
            Scene scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            // 2. Ensure Level3Config Asset exists in Resources
            Level3Config config = EnsureConfigAsset();

            // 3. Clear previous subgame hierarchy if exists to avoid duplicates
            GameObject prevRoot = GameObject.Find("TERMINAL_SUBGAME_SYSTEM");
            if (prevRoot != null) UnityEngine.Object.DestroyImmediate(prevRoot);

            GameObject prevStage = GameObject.Find("MINIGAME_ISOLATED_STAGE");
            if (prevStage != null) UnityEngine.Object.DestroyImmediate(prevStage);

            // 4. Setup Ari Character
            GameObject ari = EnsureAriCharacter();

            // 5. Setup Mono Companion
            GameObject mono = EnsureMonoCompanion(ari.transform);

            // 6. Setup Camera
            EnsureMainCamera(ari.transform);

            // 7. Create Subgame System Root
            GameObject systemRoot = new GameObject("TERMINAL_SUBGAME_SYSTEM");
            systemRoot.transform.position = Vector3.zero;

            // 8. Build Minigame Isolated Area (at high coordinates: 1000, 1000, 0)
            Vector3 minigameOrigin = new Vector3(1000f, 1000f, 0f);
            var minigameComponents = BuildMinigameIsolatedStage(minigameOrigin, config);

            // 9. Build In-World Ruined Terminal on Sandbar
            Vector3 terminalPos = new Vector3(0f, 0.55f, 4.5f);
            var terminalComponents = BuildInWorldTerminal(systemRoot.transform, terminalPos, config);

            // 10. Coastal Sparkles Particle Effect
            ParticleSystem sparkles = CreateCoastalSparkles(systemRoot.transform, terminalPos);

            // 11. Add Scene Controllers to System Root
            MiniGameScreen screen = systemRoot.AddComponent<MiniGameScreen>();
            ModeSwitcher modeSwitcher = systemRoot.AddComponent<ModeSwitcher>();
            Level3WaveSpawner waveSpawner = systemRoot.AddComponent<Level3WaveSpawner>();
            OceanRestoreController restoreController = systemRoot.AddComponent<OceanRestoreController>();

            // 12. Wire Screen
            screen.SetReferences(
                minigameComponents.Camera,
                minigameComponents.Shooter,
                terminalComponents.ScreenRenderer,
                null // HUD uses OnGUI overlay rect
            );

            // 13. Wire Terminal
            SerializedObject termSO = new SerializedObject(terminalComponents.Interactable);
            termSO.FindProperty("bubbleShooter").objectReferenceValue = minigameComponents.Shooter;
            termSO.FindProperty("modeSwitcher").objectReferenceValue = modeSwitcher;
            termSO.FindProperty("waveSpawner").objectReferenceValue = waveSpawner;
            termSO.FindProperty("terminalMarker").objectReferenceValue = terminalComponents.Marker;
            termSO.ApplyModifiedProperties();

            // 14. Wire Wave Spawner
            SerializedObject waveSO = new SerializedObject(waveSpawner);
            waveSO.FindProperty("config").objectReferenceValue = config;
            waveSO.FindProperty("terminalTransform").objectReferenceValue = terminalComponents.Interactable.transform;
            waveSO.FindProperty("ariRespawnPoint").objectReferenceValue = terminalComponents.RespawnPoint;
            waveSO.FindProperty("crawlerPrefab").objectReferenceValue = Resources.Load<GameObject>("InkCrawlerL2");
            waveSO.FindProperty("batPrefab").objectReferenceValue = Resources.Load<GameObject>("SmudgeBatL2");
            waveSO.ApplyModifiedProperties();

            // 15. Wire Ocean Restore
            Material waterMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Level3/Materials/M_StylizedOceanWater.mat");
            SerializedObject restoreSO = new SerializedObject(restoreController);
            restoreSO.FindProperty("config").objectReferenceValue = config;
            restoreSO.FindProperty("oceanWaterMaterial").objectReferenceValue = waterMat;
            restoreSO.FindProperty("coastalSparkles").objectReferenceValue = sparkles;
            restoreSO.ApplyModifiedProperties();

            // 16. Ensure Level3HUD exists
            EnsureHUD();

            // 17. Save Scene
            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[Echoes] === Level 3 Terminal Subgame Built & Saved! (Saved: {saved}) ===");
        }

        private static Level3Config EnsureConfigAsset()
        {
            if (!Directory.Exists("Assets/Resources")) Directory.CreateDirectory("Assets/Resources");

            Level3Config cfg = AssetDatabase.LoadAssetAtPath<Level3Config>(ConfigPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<Level3Config>();
                AssetDatabase.CreateAsset(cfg, ConfigPath);
                AssetDatabase.SaveAssets();
                Debug.Log($"[Echoes] Created Level3Config asset at {ConfigPath}");
            }
            return cfg;
        }

        private static GameObject EnsureAriCharacter()
        {
            GameObject ari = GameObject.Find("Ari");
            if (ari == null)
            {
                ari = new GameObject("Ari");
            }

            ari.tag = "Player";
            ari.transform.position = new Vector3(0f, 0.65f, 0f);
            ari.transform.rotation = Quaternion.identity;
            ari.transform.localScale = Vector3.one;

            // Character Controller
            var cc = ari.GetComponent<CharacterController>();
            if (cc == null) cc = ari.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.slopeLimit = 45f;
            cc.stepOffset = 0.35f;

            // Capsule Collider
            var col = ari.GetComponent<CapsuleCollider>();
            if (col == null) col = ari.AddComponent<CapsuleCollider>();
            col.height = 1.8f;
            col.radius = 0.3f;
            col.center = new Vector3(0f, 0.9f, 0f);

            // Model Child
            Transform model = ari.transform.Find("Model");
            if (model == null)
            {
                GameObject ariFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Ari/Models/Ari_character.fbx");
                if (ariFbx != null)
                {
                    GameObject modelInst = (GameObject)PrefabUtility.InstantiatePrefab(ariFbx, ari.transform);
                    modelInst.name = "Model";
                    modelInst.transform.localPosition = Vector3.zero;
                    modelInst.transform.localRotation = Quaternion.identity;
                    modelInst.transform.localScale = Vector3.one;
                    PrefabUtility.UnpackPrefabInstance(modelInst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    model = modelInst.transform;
                }
            }

            // Clean up any Animator on child Model to avoid conflict with root Animator!
            if (model != null)
            {
                var childAnim = model.GetComponent<Animator>();
                if (childAnim != null) UnityEngine.Object.DestroyImmediate(childAnim);
            }

            // Material
            Material ariMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Level3/Materials/M_Ari_Ocean.mat")
                           ?? AssetDatabase.LoadAssetAtPath<Material>("Assets/Painterly/Materials/Ari_Painterly.mat");
            if (model != null && ariMat != null)
            {
                foreach (var r in model.GetComponentsInChildren<Renderer>(true))
                {
                    r.sharedMaterial = ariMat;
                }
            }

            // Animator on Root
            var anim = ari.GetComponent<Animator>();
            if (anim == null) anim = ari.AddComponent<Animator>();
            anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Art/Ari/Ari.controller");
            anim.avatar = AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Ari/Models/Ari_character.fbx")
                .OfType<Avatar>().FirstOrDefault(a => a.isValid);
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            // AriMover
            var mover = ari.GetComponent<AriMover>();
            if (mover == null) mover = ari.AddComponent<AriMover>();
            SerializedObject moverSO = new SerializedObject(mover);
            moverSO.FindProperty("walkSpeed").floatValue = 3.2f;
            moverSO.FindProperty("runSpeed").floatValue = 6.5f;
            moverSO.FindProperty("turnRate").floatValue = 720f;
            moverSO.FindProperty("groundProbe").floatValue = 2.0f;
            moverSO.FindProperty("groundMask").FindPropertyRelative("m_Bits").intValue = -1; // Everything
            moverSO.FindProperty("wallMask").FindPropertyRelative("m_Bits").intValue = -1;
            moverSO.FindProperty("minGroundSlope").floatValue = 0.5f;
            moverSO.FindProperty("soleOffset").floatValue = 0.0f;
            moverSO.FindProperty("groundFollow").floatValue = 6.0f;
            moverSO.FindProperty("jumpHeight").floatValue = 1.3f;
            moverSO.FindProperty("gravity").floatValue = 18f;
            moverSO.FindProperty("airControl").floatValue = 0.6f;
            moverSO.FindProperty("collideWithWalls").boolValue = true;
            moverSO.FindProperty("bodyRadius").floatValue = 0.3f;
            moverSO.FindProperty("bodyHeight").floatValue = 1.8f;
            moverSO.FindProperty("stepHeight").floatValue = 0.35f;
            moverSO.FindProperty("speedParameter").stringValue = "Speed";
            moverSO.FindProperty("jumpParameter").stringValue = "Jump";
            moverSO.FindProperty("groundedParameter").stringValue = "Grounded";
            moverSO.FindProperty("swingParameter").stringValue = "Swing";
            moverSO.FindProperty("swingingParameter").stringValue = "Swinging";
            moverSO.ApplyModifiedProperties();

            // HealthSystem
            var hp = ari.GetComponent<HealthSystem>();
            if (hp == null) hp = ari.AddComponent<HealthSystem>();
            hp.SetMaxHealth(100);

            // BlueBrushShooter
            if (ari.GetComponent<BlueBrushShooter>() == null)
            {
                ari.AddComponent<BlueBrushShooter>();
            }

            // AriInteract
            if (ari.GetComponent<AriInteract>() == null)
            {
                var interact = ari.AddComponent<AriInteract>();
                SerializedObject intSO = new SerializedObject(interact);
                intSO.FindProperty("searchRadius").floatValue = 4.5f;
                intSO.FindProperty("ari").objectReferenceValue = mover;
                intSO.ApplyModifiedProperties();
            }

            EditorUtility.SetDirty(ari);
            return ari;
        }

        private static GameObject EnsureMonoCompanion(Transform ariTarget)
        {
            GameObject mono = GameObject.Find("Mono");
            if (mono != null) UnityEngine.Object.DestroyImmediate(mono);

            GameObject monoFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/L1/Mono.fbx");
            RuntimeAnimatorController monoCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Art/L1/Mono.controller");
            Material monoMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Painterly/Materials/Cast_Mono.mat")
                            ?? AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/L1/Materials/Cast_Mono.mat");

            Vector3 monoPos = new Vector3(1.4f, 0.65f, 0.4f);
            if (monoFbx != null)
            {
                mono = (GameObject)PrefabUtility.InstantiatePrefab(monoFbx);
                mono.name = "Mono";
                mono.transform.position = monoPos;
                mono.transform.localScale = Vector3.one * 0.72f;
                PrefabUtility.UnpackPrefabInstance(mono, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

                Animator anim = mono.GetComponent<Animator>();
                if (anim == null) anim = mono.AddComponent<Animator>();
                if (monoCtrl != null) anim.runtimeAnimatorController = monoCtrl;
                anim.avatar = AssetDatabase.LoadAllAssetsAtPath("Assets/Art/L1/Mono.fbx")
                    .OfType<Avatar>().FirstOrDefault(a => a.isValid);
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                if (monoMat != null)
                {
                    foreach (var r in mono.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = monoMat;
                }
            }
            else
            {
                mono = new GameObject("Mono");
                mono.transform.position = monoPos;
            }

            mono.layer = 2; // Ignore Raycast

            var cc = mono.GetComponent<CharacterController>();
            if (cc == null) cc = mono.AddComponent<CharacterController>();
            cc.height = 1.0f;
            cc.radius = 0.25f;
            cc.center = new Vector3(0f, 0.5f, 0f);

            var guide = mono.GetComponent<MonoGuideL2>();
            if (guide == null) guide = mono.AddComponent<MonoGuideL2>();
            SerializedObject guideSO = new SerializedObject(guide);
            guideSO.FindProperty("walkSpeed").floatValue = 2.8f;
            guideSO.FindProperty("runSpeed").floatValue = 6.5f;
            guideSO.FindProperty("sprintCatchupSpeed").floatValue = 11.0f;
            guideSO.FindProperty("sideOffset").floatValue = 1.4f;
            guideSO.FindProperty("forwardOffset").floatValue = 0.4f;
            guideSO.FindProperty("groundMask").FindPropertyRelative("m_Bits").intValue = -1;
            guideSO.ApplyModifiedProperties();

            EditorUtility.SetDirty(mono);
            return mono;
        }

        private static void EnsureMainCamera(Transform ariTarget)
        {
            GameObject camObj = GameObject.Find("Main Camera") ?? GameObject.FindWithTag("MainCamera");
            if (camObj == null)
            {
                camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                camObj.AddComponent<Camera>();
                camObj.AddComponent<AudioListener>();
            }

            camObj.transform.position = new Vector3(0f, 2.8f, -4.5f);
            camObj.transform.rotation = Quaternion.Euler(14f, 0f, 0f);

            Camera cam = camObj.GetComponent<Camera>();
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 1000f;

            var follow = camObj.GetComponent<AriFollowCamera>();
            if (follow == null) follow = camObj.AddComponent<AriFollowCamera>();
            SerializedObject camSO = new SerializedObject(follow);
            SerializedProperty targetProp = camSO.FindProperty("target");
            if (targetProp != null)
            {
                targetProp.objectReferenceValue = ariTarget;
                camSO.ApplyModifiedProperties();
            }

            EditorUtility.SetDirty(camObj);
        }

        private struct MinigameStageResult
        {
            public Camera Camera;
            public BubbleShooterController Shooter;
            public BubbleGridView GridView;
        }

        private static MinigameStageResult BuildMinigameIsolatedStage(Vector3 origin, Level3Config config)
        {
            GameObject stageRoot = new GameObject("MINIGAME_ISOLATED_STAGE");
            stageRoot.transform.position = origin;

            // 1. Minigame Camera
            GameObject camObj = new GameObject("MinigameCamera");
            camObj.transform.parent = stageRoot.transform;
            camObj.transform.localPosition = new Vector3(0f, 0f, -10f);

            Camera cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6.2f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 30f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.015f, 0.04f, 0.08f, 1f);

            // 2. Play Area Backplane (Sleek dark gradient glass aesthetic)
            GameObject backplane = GameObject.CreatePrimitive(PrimitiveType.Quad);
            backplane.name = "Playfield_Backplane";
            backplane.transform.parent = stageRoot.transform;
            backplane.transform.localPosition = new Vector3(0f, 0.3f, 1f);
            backplane.transform.localScale = new Vector3(7.4f, 12.0f, 1f);

            Material bgMat = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color"));
            bgMat.SetColor("_BaseColor", new Color(0.02f, 0.06f, 0.12f, 1f));
            backplane.GetComponent<MeshRenderer>().sharedMaterial = bgMat;
            UnityEngine.Object.DestroyImmediate(backplane.GetComponent<Collider>());

            // 3. Side Wall Rails (Left and Right)
            float halfW = config.evenColumns * config.bubbleDiameter * 0.5f;
            CreateWallRail("LeftWall_Border", new Vector3(-halfW, 0.3f, 0.5f), new Vector3(0.12f, 12f, 1f), stageRoot.transform);
            CreateWallRail("RightWall_Border", new Vector3(halfW, 0.3f, 0.5f), new Vector3(0.12f, 12f, 1f), stageRoot.transform);

            // 4. Ceiling Rail
            CreateWallRail("Ceiling_Border", new Vector3(0f, 5.35f, 0.5f), new Vector3(halfW * 2f + 0.2f, 0.14f, 1f), stageRoot.transform);

            // 5. Grid View and Shooter Controller
            GameObject boardObj = new GameObject("BubbleGameBoard");
            boardObj.transform.parent = stageRoot.transform;
            boardObj.transform.localPosition = Vector3.zero;

            BubbleGridView gridView = boardObj.AddComponent<BubbleGridView>();
            BubbleShooterController shooter = boardObj.AddComponent<BubbleShooterController>();

            return new MinigameStageResult
            {
                Camera = cam,
                Shooter = shooter,
                GridView = gridView
            };
        }

        private static void CreateWallRail(string name, Vector3 localPos, Vector3 localScale, Transform parent)
        {
            GameObject rail = GameObject.CreatePrimitive(PrimitiveType.Quad);
            rail.name = name;
            rail.transform.parent = parent;
            rail.transform.localPosition = localPos;
            rail.transform.localScale = localScale;

            Material railMat = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color"));
            railMat.SetColor("_BaseColor", new Color(0.25f, 0.85f, 1.0f, 0.85f));
            rail.GetComponent<MeshRenderer>().sharedMaterial = railMat;
            UnityEngine.Object.DestroyImmediate(rail.GetComponent<Collider>());
        }

        private struct TerminalResult
        {
            public TerminalInteractable Interactable;
            public MeshRenderer ScreenRenderer;
            public Transform Marker;
            public Transform RespawnPoint;
        }

        private static TerminalResult BuildInWorldTerminal(Transform parent, Vector3 worldPos, Level3Config config)
        {
            GameObject termRoot = new GameObject("Ruined_Ancient_Terminal");
            termRoot.transform.parent = parent;
            termRoot.transform.position = worldPos;
            termRoot.transform.rotation = Quaternion.identity; // World orientation

            Material rockMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Level3/Materials/M_OceanRock.mat");
            Material blackMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Level3/Materials/M_Galleon_Black.mat");

            // 1. Ancient Stone Pedestal
            GameObject baseStep = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            baseStep.name = "Pedestal_BaseStep";
            baseStep.transform.parent = termRoot.transform;
            baseStep.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            baseStep.transform.localScale = new Vector3(1.8f, 0.15f, 1.8f);
            if (rockMat != null) baseStep.GetComponent<Renderer>().sharedMaterial = rockMat;

            GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pillar.name = "Pedestal_Pillar";
            pillar.transform.parent = termRoot.transform;
            pillar.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            pillar.transform.localScale = new Vector3(0.9f, 0.5f, 0.9f);
            if (rockMat != null) pillar.GetComponent<Renderer>().sharedMaterial = rockMat;

            // 2. Terminal Monitor Frame (facing south towards Ari at Z < 4.5)
            GameObject consoleBox = GameObject.CreatePrimitive(PrimitiveType.Cube);
            consoleBox.name = "Console_Housing";
            consoleBox.transform.parent = termRoot.transform;
            consoleBox.transform.localPosition = new Vector3(0f, 1.45f, 0f);
            consoleBox.transform.localRotation = Quaternion.Euler(-15f, 0f, 0f); // Tilted back slightly towards Ari
            consoleBox.transform.localScale = new Vector3(2.0f, 1.6f, 0.28f);
            if (blackMat != null) consoleBox.GetComponent<Renderer>().sharedMaterial = blackMat;

            // 3. Monitor Screen Quad (Front face, facing Ari towards -Z)
            GameObject screenQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            screenQuad.name = "Terminal_Screen_Display";
            screenQuad.transform.parent = consoleBox.transform;
            screenQuad.transform.localPosition = new Vector3(0f, 0f, -0.51f);
            screenQuad.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // Face towards -Z (towards Ari)
            screenQuad.transform.localScale = new Vector3(0.92f, 0.92f, 1f);
            UnityEngine.Object.DestroyImmediate(screenQuad.GetComponent<Collider>());

            // Screen Material
            if (!Directory.Exists("Assets/Art/Level3/Materials")) Directory.CreateDirectory("Assets/Art/Level3/Materials");
            Material screenMat = AssetDatabase.LoadAssetAtPath<Material>(ScreenMatPath);
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Texture");
            if (screenMat == null)
            {
                screenMat = new Material(unlitShader);
                AssetDatabase.CreateAsset(screenMat, ScreenMatPath);
            }
            else
            {
                screenMat.shader = unlitShader;
            }
            screenMat.SetColor("_BaseColor", Color.white);
            MeshRenderer screenRend = screenQuad.GetComponent<MeshRenderer>();
            screenRend.sharedMaterial = screenMat;

            // 4. Map Marker
            GameObject markerObj = new GameObject("Terminal_MapMarker");
            markerObj.transform.parent = termRoot.transform;
            markerObj.transform.localPosition = new Vector3(0f, 2.6f, 0f);

            // 5. Respawn Checkpoint Point (in front of terminal)
            GameObject respawnObj = new GameObject("Ari_Terminal_RespawnPoint");
            respawnObj.transform.parent = termRoot.transform;
            respawnObj.transform.localPosition = new Vector3(0f, 0f, -2.5f);

            // 6. Beacon Light Beam (visible from across the island)
            GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beam.name = "Terminal_BeaconBeam";
            beam.transform.parent = termRoot.transform;
            beam.transform.localPosition = new Vector3(0f, 6.0f, 0f);
            beam.transform.localScale = new Vector3(0.35f, 5.0f, 0.35f);
            UnityEngine.Object.DestroyImmediate(beam.GetComponent<Collider>());
            Material beamMat = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color"));
            beamMat.SetColor("_BaseColor", new Color(0.2f, 0.85f, 1.0f, 0.45f));
            beam.GetComponent<MeshRenderer>().sharedMaterial = beamMat;

            // 7. Terminal Interactable Component
            TerminalInteractable interactable = termRoot.AddComponent<TerminalInteractable>();

            return new TerminalResult
            {
                Interactable = interactable,
                ScreenRenderer = screenRend,
                Marker = markerObj.transform,
                RespawnPoint = respawnObj.transform
            };
        }

        private static ParticleSystem CreateCoastalSparkles(Transform parent, Vector3 pos)
        {
            GameObject sparklesObj = new GameObject("Coastal_Restoration_Sparkles");
            sparklesObj.transform.parent = parent;
            sparklesObj.transform.position = pos + new Vector3(0f, 0.2f, 0f);

            ParticleSystem ps = sparklesObj.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = 3.5f;
            main.startSpeed = 1.8f;
            main.startSize = 0.25f;
            main.startColor = new Color(0.25f, 0.95f, 1.0f, 0.85f);
            main.maxParticles = 80;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 12f;

            var emission = ps.emission;
            emission.rateOverTime = 25f;

            return ps;
        }

        private static void EnsureHUD()
        {
            var hud = UnityEngine.Object.FindAnyObjectByType<Level3HUD>();
            if (hud == null)
            {
                GameObject hudObj = new GameObject("Level3HUD");
                hudObj.AddComponent<Level3HUD>();
            }
        }
    }
}
