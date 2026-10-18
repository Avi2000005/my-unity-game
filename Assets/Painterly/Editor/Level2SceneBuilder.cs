using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Echoes.Painterly.Level2;

namespace Echoes.Painterly.EditorTools
{
        public static class Level2SceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/Level2.unity";
        private const string FlagFile = "Temp/build_level2.flag";
        private const string ReportFile = "Temp/level2_build_report.txt";



        [MenuItem("Tools/Echoes/Build Level 2 Scene (Full)", priority = 10)]
        [MenuItem("Echoes/Build Level 2 Scene (Full)", priority = 10)]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            var sb = new StringBuilder();
            sb.AppendLine("[Echoes] Building Level 2 Scene with URP Shaders, Natural Pine Forest & Visible Mono...");

            try
            {
                EnsureDirectories();
                var config = GetOrCreateConfig(sb);
                var materials = SetupMaterials(sb);
                var batPrefab = SetupBatPrefab(materials, sb);
                var crawlerPrefab = SetupCrawlerPrefab(sb);

                BuildSceneHierarchy(config, materials, batPrefab, crawlerPrefab, sb);
                RegisterSceneInBuildSettings(sb);

                if (File.Exists(FlagFile)) File.Delete(FlagFile);
                sb.AppendLine("[Echoes] Level 2 Scene build SUCCEEDED!");
            }
            catch (Exception ex)
            {
                sb.AppendLine("[Echoes] Level 2 Scene build FAILED with exception:");
                sb.AppendLine(ex.ToString());
                Debug.LogError("[Echoes] Level 2 build error: " + ex);
            }

            File.WriteAllText(ReportFile, sb.ToString());
            Debug.Log(sb.ToString());
        }

        [MenuItem("Echoes/Play Level 2 Directly", priority = 1)]
        [MenuItem("Tools/Echoes/Play Level 2 Directly", priority = 1)]
        public static void PlayLevel2Directly()
        {
            if (!File.Exists(ScenePath))
            {
                Run();
            }

            EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.isPlaying = true;
        }

        private static void EnsureDirectories()
        {
            string[] dirs = new string[]
            {
                "Assets/Scenes",
                "Assets/Painterly/Prefabs",
                "Assets/Painterly/Materials",
                "Assets/Resources"
            };
            foreach (var d in dirs)
            {
                if (!Directory.Exists(d)) Directory.CreateDirectory(d);
            }
        }

        private static Level2Config GetOrCreateConfig(StringBuilder sb)
        {
            string configPath = "Assets/Resources/Level2Config.asset";
            var config = AssetDatabase.LoadAssetAtPath<Level2Config>(configPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<Level2Config>();
                AssetDatabase.CreateAsset(config, configPath);
                AssetDatabase.SaveAssets();
                sb.AppendLine("Created Level2Config asset at " + configPath);
            }
            return config;
        }

        public class L2Materials
        {
            public Material SnowGround;
            public Material ForestBark;
            public Material ForestLeaves;
            public Material ForestGround;
            public Material MangoTrunk;
            public Material MangoLeaves;
            public Material PaintingBackground;
            public Material PaintingGardener;
            public Material PaintingFireflies;
            public Material BatBody;
            public Material IceBarrier;
            public Material SnowParticle;
        }

        private static L2Materials SetupMaterials(StringBuilder sb)
        {
            var mats = new L2Materials();

            // Native URP Shader for the project (eliminates ALL pink issues in Unity 6 URP)
            Shader urpLit = Shader.Find("Echoes/PainterlyLit")
                ?? Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Standard");

            Shader urpUnlit = Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Sprites/Default")
                ?? Shader.Find("Unlit/Texture");

            Shader pShader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                ?? Shader.Find("Sprites/Default")
                ?? Shader.Find("Particles/Standard Unlit");

            Shader desatShader = Shader.Find("Painterly/DesaturateUnlit") ?? urpUnlit;

            // 1. Snow Ground
            string snowPath = "Assets/Painterly/Materials/L2_SnowGround.mat";
            mats.SnowGround = AssetDatabase.LoadAssetAtPath<Material>(snowPath);
            if (mats.SnowGround == null)
            {
                mats.SnowGround = new Material(urpLit);
                AssetDatabase.CreateAsset(mats.SnowGround, snowPath);
            }
            else mats.SnowGround.shader = urpLit;
            mats.SnowGround.SetColor("_BaseColor", new Color(0.88f, 0.94f, 1f));
            if (mats.SnowGround.HasProperty("_Smoothness")) mats.SnowGround.SetFloat("_Smoothness", 0.08f);
            EditorUtility.SetDirty(mats.SnowGround);

            // 2. Forest Bark (Tree trunks)
            string barkPath = "Assets/Painterly/Materials/L2_ForestBark.mat";
            mats.ForestBark = AssetDatabase.LoadAssetAtPath<Material>(barkPath);
            if (mats.ForestBark == null)
            {
                mats.ForestBark = new Material(urpLit);
                AssetDatabase.CreateAsset(mats.ForestBark, barkPath);
            }
            else mats.ForestBark.shader = urpLit;

            Texture2D barkTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Level2/Environment/Forest/textures/bca9eaed0a17233bdf19af2dec67c1e5.jpeg")
                ?? AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Level2/Environment/Forest/textures/bca9eaed0a17233bdf19af2dec67c1e5.jpg");
            if (barkTex != null) mats.ForestBark.SetTexture("_BaseMap", barkTex);
            Texture2D barkNorm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Level2/Environment/Forest/textures/NormalMap (2).png")
                ?? AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Level2/Environment/Forest/textures/NormalMap.png");
            if (barkNorm != null)
            {
                mats.ForestBark.SetTexture("_BumpMap", barkNorm);
                mats.ForestBark.EnableKeyword("_NORMALMAP");
            }
            mats.ForestBark.SetColor("_BaseColor", new Color(0.85f, 0.85f, 0.85f));
            EditorUtility.SetDirty(mats.ForestBark);

            // 3. Forest Leaves (CRUCIAL: Alpha Cutout mode on URP Lit so needles are crisp with ZERO pink)
            string leavesPath = "Assets/Painterly/Materials/L2_ForestLeaves.mat";
            mats.ForestLeaves = AssetDatabase.LoadAssetAtPath<Material>(leavesPath);
            if (mats.ForestLeaves == null)
            {
                mats.ForestLeaves = new Material(urpLit);
                AssetDatabase.CreateAsset(mats.ForestLeaves, leavesPath);
            }
            else mats.ForestLeaves.shader = urpLit;

            Texture2D leafTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Level2/Environment/Forest/textures/113_20260812112021.png")
                ?? AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Level2/Environment/Forest/textures/forest_leaves.png");
            if (leafTex != null) mats.ForestLeaves.SetTexture("_BaseMap", leafTex);
            mats.ForestLeaves.SetColor("_BaseColor", new Color(0.40f, 0.70f, 0.45f));

            // Enable URP Cutout Alpha Testing
            mats.ForestLeaves.SetFloat("_AlphaClip", 1.0f);
            mats.ForestLeaves.SetFloat("_Cutoff", 0.45f);
            mats.ForestLeaves.EnableKeyword("_ALPHATEST_ON");
            mats.ForestLeaves.renderQueue = 2450;
            EditorUtility.SetDirty(mats.ForestLeaves);

            // 4. Forest Ground
            string fgPath = "Assets/Painterly/Materials/L2_ForestGround.mat";
            mats.ForestGround = AssetDatabase.LoadAssetAtPath<Material>(fgPath);
            if (mats.ForestGround == null)
            {
                mats.ForestGround = new Material(urpLit);
                AssetDatabase.CreateAsset(mats.ForestGround, fgPath);
            }
            else mats.ForestGround.shader = urpLit;
            Texture2D fgTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Level2/Environment/Forest/textures/загруженное.png");
            if (fgTex != null) mats.ForestGround.SetTexture("_BaseMap", fgTex);
            mats.ForestGround.SetColor("_BaseColor", new Color(0.88f, 0.94f, 1f));
            EditorUtility.SetDirty(mats.ForestGround);

            // 5. Mango Trunk
            string trunkPath = "Assets/Painterly/Materials/L2_MangoTrunk.mat";
            mats.MangoTrunk = AssetDatabase.LoadAssetAtPath<Material>(trunkPath);
            if (mats.MangoTrunk == null)
            {
                mats.MangoTrunk = new Material(urpLit);
                AssetDatabase.CreateAsset(mats.MangoTrunk, trunkPath);
            }
            else mats.MangoTrunk.shader = urpLit;
            Texture2D trunkTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Level2/Environment/MangoTree/textures/Trunk_albedo.png");
            if (trunkTex != null) mats.MangoTrunk.SetTexture("_BaseMap", trunkTex);
            EditorUtility.SetDirty(mats.MangoTrunk);

            // 6. Mango Leaves
            string mLeavesPath = "Assets/Painterly/Materials/L2_MangoLeaves.mat";
            mats.MangoLeaves = AssetDatabase.LoadAssetAtPath<Material>(mLeavesPath);
            if (mats.MangoLeaves == null)
            {
                mats.MangoLeaves = new Material(urpLit);
                AssetDatabase.CreateAsset(mats.MangoLeaves, mLeavesPath);
            }
            else mats.MangoLeaves.shader = urpLit;
            Texture2D mLeafTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Level2/Environment/MangoTree/textures/mango_diffuse.png")
                ?? AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Level2/Environment/MangoTree/textures/mango-leaf.png");
            if (mLeafTex != null) mats.MangoLeaves.SetTexture("_BaseMap", mLeafTex);
            mats.MangoLeaves.SetColor("_BaseColor", new Color(0.35f, 0.78f, 0.42f));
            mats.MangoLeaves.SetFloat("_AlphaClip", 1.0f);
            mats.MangoLeaves.SetFloat("_Cutoff", 0.4f);
            mats.MangoLeaves.EnableKeyword("_ALPHATEST_ON");
            mats.MangoLeaves.renderQueue = 2450;
            EditorUtility.SetDirty(mats.MangoLeaves);

            // 7. Painting Background
            string bgPath = "Assets/Painterly/Materials/L2_Painting_Background.mat";
            mats.PaintingBackground = AssetDatabase.LoadAssetAtPath<Material>(bgPath);
            if (mats.PaintingBackground == null)
            {
                mats.PaintingBackground = new Material(desatShader);
                AssetDatabase.CreateAsset(mats.PaintingBackground, bgPath);
            }
            Texture2D bgTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Level2/Painting/Background.png");
            if (bgTex != null) mats.PaintingBackground.mainTexture = bgTex;
            EditorUtility.SetDirty(mats.PaintingBackground);

            // 8. Painting Gardener
            string gardPath = "Assets/Painterly/Materials/L2_Painting_Gardener.mat";
            mats.PaintingGardener = AssetDatabase.LoadAssetAtPath<Material>(gardPath);
            if (mats.PaintingGardener == null)
            {
                mats.PaintingGardener = new Material(desatShader);
                AssetDatabase.CreateAsset(mats.PaintingGardener, gardPath);
            }
            Texture2D gardTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Level2/Painting/Gardener.png");
            if (gardTex != null) mats.PaintingGardener.mainTexture = gardTex;
            EditorUtility.SetDirty(mats.PaintingGardener);

            // 9. Painting Fireflies
            string ffPath = "Assets/Painterly/Materials/L2_Painting_Fireflies.mat";
            mats.PaintingFireflies = AssetDatabase.LoadAssetAtPath<Material>(ffPath);
            if (mats.PaintingFireflies == null)
            {
                mats.PaintingFireflies = new Material(desatShader);
                AssetDatabase.CreateAsset(mats.PaintingFireflies, ffPath);
            }
            Texture2D ffTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Level2/Painting/Fireflies.png");
            if (ffTex != null) mats.PaintingFireflies.mainTexture = ffTex;
            EditorUtility.SetDirty(mats.PaintingFireflies);

            // 10. Bat Body Material
            string batPath = "Assets/Painterly/Materials/L2_BatBody.mat";
            mats.BatBody = AssetDatabase.LoadAssetAtPath<Material>(batPath);
            if (mats.BatBody == null)
            {
                mats.BatBody = new Material(urpLit);
                AssetDatabase.CreateAsset(mats.BatBody, batPath);
            }
            else mats.BatBody.shader = urpLit;
            mats.BatBody.SetColor("_BaseColor", new Color(0.10f, 0.12f, 0.20f));
            if (mats.BatBody.HasProperty("_Smoothness")) mats.BatBody.SetFloat("_Smoothness", 0.4f);
            EditorUtility.SetDirty(mats.BatBody);

            // 11. Ice Barrier Material
            string icePath = "Assets/Painterly/Materials/L2_IceBarrier.mat";
            mats.IceBarrier = AssetDatabase.LoadAssetAtPath<Material>(icePath);
            if (mats.IceBarrier == null)
            {
                mats.IceBarrier = new Material(urpUnlit);
                AssetDatabase.CreateAsset(mats.IceBarrier, icePath);
            }
            mats.IceBarrier.color = new Color(0.55f, 0.85f, 1f, 0.45f);
            EditorUtility.SetDirty(mats.IceBarrier);

            // 12. Snow Particle Material (FIXES PINK SQUARES IN URP)
            string particlePath = "Assets/Painterly/Materials/L2_SnowParticle.mat";
            mats.SnowParticle = AssetDatabase.LoadAssetAtPath<Material>(particlePath);
            if (mats.SnowParticle == null)
            {
                mats.SnowParticle = new Material(pShader);
                AssetDatabase.CreateAsset(mats.SnowParticle, particlePath);
            }
            else mats.SnowParticle.shader = pShader;
            mats.SnowParticle.color = new Color(0.92f, 0.96f, 1f, 0.75f);
            EditorUtility.SetDirty(mats.SnowParticle);

            AssetDatabase.SaveAssets();
            sb.AppendLine("Materials prepared successfully with URP Shaders.");
            return mats;
        }

        private static GameObject SetupBatPrefab(L2Materials mats, StringBuilder sb)
        {
            string prefabPath = "Assets/Painterly/Prefabs/SmudgeBat.prefab";
            string resPath = "Assets/Resources/SmudgeBat.prefab";

            if (File.Exists(prefabPath)) AssetDatabase.DeleteAsset(prefabPath);
            if (File.Exists(resPath)) AssetDatabase.DeleteAsset(resPath);

            GameObject root = new GameObject("SmudgeBat");
            var hp = root.AddComponent<HealthSystem>();
            hp.SetMaxHealth(20);

            root.AddComponent<SmudgeBatAnimator>();
            root.AddComponent<SmudgeBatAI>();

            SphereCollider sc = root.AddComponent<SphereCollider>();
            sc.radius = 0.85f;
            sc.center = Vector3.zero;

            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;

            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Level2/Enemies/smudge_bats.fbx");
            if (fbx != null)
            {
                GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbx, root.transform);
                model.name = "Model";
                model.transform.localPosition = Vector3.zero;
                model.transform.localScale = Vector3.one * 1.0f;
                PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

                foreach (var r in root.GetComponentsInChildren<Renderer>())
                {
                    r.sharedMaterial = mats.BatBody;
                }
            }

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.SaveAsPrefabAsset(root, resPath);
            UnityEngine.Object.DestroyImmediate(root);

            sb.AppendLine("Created SmudgeBat prefab with smudge_bats.fbx at " + prefabPath);
            return prefab;
        }

        private static GameObject SetupCrawlerPrefab(StringBuilder sb)
        {
            string prefabPath = "Assets/Painterly/Prefabs/InkCrawlerL2.prefab";
            string resPath = "Assets/Resources/InkCrawlerL2.prefab";

            if (File.Exists(prefabPath)) AssetDatabase.DeleteAsset(prefabPath);
            if (File.Exists(resPath)) AssetDatabase.DeleteAsset(resPath);

            GameObject root = new GameObject("InkCrawlerL2");
            var hp = root.AddComponent<HealthSystem>();
            hp.SetMaxHealth(30);

            root.AddComponent<InkCrawlerL2AI>();

            CharacterController cc = root.AddComponent<CharacterController>();
            cc.height = 1.2f;
            cc.radius = 0.6f;
            cc.center = new Vector3(0f, 0.6f, 0f);

            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/L1/InkCrawler.fbx");
            RuntimeAnimatorController ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Art/L1/InkCrawler.controller");
            Material crawlerMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Painterly/Materials/Cast_InkCrawler.mat");

            if (fbx != null)
            {
                GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbx, root.transform);
                model.name = "Model";
                model.transform.localPosition = Vector3.zero;
                PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

                Animator anim = root.AddComponent<Animator>();
                if (ctrl != null) anim.runtimeAnimatorController = ctrl;

                Avatar avatar = AssetDatabase.LoadAllAssetsAtPath("Assets/Art/L1/InkCrawler.fbx").OfType<Avatar>().FirstOrDefault(a => a.isValid);
                if (avatar != null) anim.avatar = avatar;

                if (crawlerMat != null)
                {
                    foreach (var r in root.GetComponentsInChildren<Renderer>())
                    {
                        r.sharedMaterial = crawlerMat;
                    }
                }
            }

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.SaveAsPrefabAsset(root, resPath);
            UnityEngine.Object.DestroyImmediate(root);

            sb.AppendLine("Created InkCrawlerL2 prefab with model and animator at " + prefabPath);
            return prefab;
        }

        private static void BuildSceneHierarchy(Level2Config config, L2Materials mats, GameObject batPrefab, GameObject crawlerPrefab, StringBuilder sb)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            SetupLightingAndFog();

            GameObject envRoot = new GameObject("Environment");

            // 1. Build Natural Pine Forest Environment (Cleanly aligned along the 800m path, zero pink boxes)
            BuildForestEnvironment(envRoot, mats, sb);

            // 2. Snow Particles with valid material (no pink squares)
            CreateSnowParticles(envRoot, mats);

            CreateStartClearing(envRoot);

            // 3. Ambush 1 (3 Ink Crawlers)
            FrostBarrier barrier1 = CreateFrostBarrier("FrostBarrier_Ambush1", new Vector3(0f, 0f, 168f), 14f, mats.IceBarrier, envRoot);
            FragmentPickup frag1 = CreateFragmentPickup("Fragment_1", 1, new Vector3(0f, 0.4f, 150f), envRoot);
            frag1.gameObject.SetActive(false);

            GameObject amb1Obj = new GameObject("Encounter_Ambush1");
            amb1Obj.transform.SetParent(envRoot.transform);
            amb1Obj.transform.position = config.ambush1Pos;
            EncounterZone enc1 = amb1Obj.AddComponent<EncounterZone>();
            SetSerializedField(enc1, "crawlerPrefab", crawlerPrefab);
            SetSerializedField(enc1, "crawlerCount", 3);
            SetSerializedField(enc1, "batPrefab", batPrefab);
            SetSerializedField(enc1, "batCount", 0);
            SetSerializedField(enc1, "triggerRadius", 15f);
            SetSerializedField(enc1, "barrier", barrier1);
            SetSerializedField(enc1, "rewardFragment", frag1);
            SetSerializedField(enc1, "checkpointIndex", 1);

            // 4. Ambush 2 (2 Ink Crawlers + 2 Flying Smudge Bats)
            FrostBarrier barrier2 = CreateFrostBarrier("FrostBarrier_Ambush2", new Vector3(40f, 0f, 385f), 15f, mats.IceBarrier, envRoot);
            FragmentPickup frag2 = CreateFragmentPickup("Fragment_2", 2, new Vector3(60f, 0.4f, 350f), envRoot);
            frag2.gameObject.SetActive(false);

            GameObject amb2Obj = new GameObject("Encounter_Ambush2");
            amb2Obj.transform.SetParent(envRoot.transform);
            amb2Obj.transform.position = config.ambush2Pos;
            EncounterZone enc2 = amb2Obj.AddComponent<EncounterZone>();
            SetSerializedField(enc2, "crawlerPrefab", crawlerPrefab);
            SetSerializedField(enc2, "crawlerCount", 2);
            SetSerializedField(enc2, "batPrefab", batPrefab);
            SetSerializedField(enc2, "batCount", 2);
            SetSerializedField(enc2, "triggerRadius", 16f);
            SetSerializedField(enc2, "barrier", barrier2);
            SetSerializedField(enc2, "rewardFragment", frag2);
            SetSerializedField(enc2, "checkpointIndex", 2);

            // 5. Ancient Ruins & Living Painting
            FragmentPickup frag3 = CreateFragmentPickup("Fragment_3", 3, new Vector3(-50f, 0.8f, 531f), envRoot);
            frag3.gameObject.SetActive(false);
            PaintingPuzzle paintingPuzzle = CreateAncientRuinsPainting(config.paintingRuinsPos, mats, frag3, envRoot);

            // 6. Mango Tree Grove
            FrostBarrier groveBarrier = CreateFrostBarrier("FrostBarrier_MangoGrove", new Vector3(18f, 0f, 750f), 16f, mats.IceBarrier, envRoot);
            MangoTreeRoots mangoRoots = CreateMangoTreeGrove(config.mangoGrovePos, mats, envRoot);

            GameObject batMgrObj = new GameObject("BatWaveManager");
            batMgrObj.transform.SetParent(envRoot.transform);
            batMgrObj.transform.position = config.mangoGrovePos + Vector3.up * 5f;
            BatWaveManager batWaveMgr = batMgrObj.AddComponent<BatWaveManager>();
            SetSerializedField(batWaveMgr, "mangoTree", mangoRoots.transform);
            SetSerializedField(batWaveMgr, "batPrefab", batPrefab);
            SetSerializedField(batWaveMgr, "arenaRadius", 25f);

            // 7. Player Ari
            GameObject ari = CreateAriPlayer(config.startClearingPos);

            // 8. Mono Guide (spawned visibly beside Ari, animated walking & talking)
            CreateMonoGuide(ari.transform);

            // 9. Camera with WorldGreyscaleEffect (starts in full monochrome greyscale)
            CreateMainCamera(ari.transform);

            // 10. Managers (State Machine S0 - S9)
            GameObject mgrRoot = new GameObject("Managers");
            ObjectiveManager objMgr = mgrRoot.AddComponent<ObjectiveManager>();
            SetSerializedField(objMgr, "config", config);
            SetSerializedField(objMgr, "ambush1Zone", enc1);
            SetSerializedField(objMgr, "ambush2Zone", enc2);
            SetSerializedField(objMgr, "paintingPuzzle", paintingPuzzle);
            SetSerializedField(objMgr, "batWaveManager", batWaveMgr);
            SetSerializedField(objMgr, "mangoGroveBarrier", groveBarrier);
            SetSerializedField(objMgr, "mangoRoots", mangoRoots);

            mgrRoot.AddComponent<CheckpointManagerL2>();
            mgrRoot.AddComponent<DialogueUIL2>();
            mgrRoot.AddComponent<Level2HUD>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            sb.AppendLine("Saved scene to " + ScenePath);
        }

        private static void SetupLightingAndFog()
        {
            GameObject sunObj = new GameObject("Sun_DirectionalLight");
            Light sun = sunObj.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(0.85f, 0.92f, 1f);
            sun.intensity = 1.15f;
            sun.shadows = LightShadows.Soft;
            sunObj.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.68f, 0.78f, 0.92f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.65f, 0.76f, 0.88f);
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.008f;
        }

        private static void BuildForestEnvironment(GameObject parent, L2Materials mats, StringBuilder sb)
        {
            GameObject forestRoot = new GameObject("Forest_Environment");
            forestRoot.transform.SetParent(parent.transform);

            // Clean, continuous snowy ground floor (no forest models, no pink tiles)
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "SnowyGround_Floor";
            ground.transform.SetParent(forestRoot.transform);
            ground.transform.position = new Vector3(0f, -0.5f, 400f);
            ground.transform.localScale = new Vector3(250f, 1f, 950f);
            ground.GetComponent<Renderer>().sharedMaterial = mats.SnowGround;

            // Forest environment completely removed as requested. We will rebuild it cleanly.
            sb.AppendLine("Forest environment models removed completely. Clean snowy floor active.");

            // Invisible Boundary Colliders
            CreateInvisibleBoundary("Boundary_Left", new Vector3(-90f, 5f, 400f), new Vector3(10f, 30f, 950f), forestRoot);
            CreateInvisibleBoundary("Boundary_Right", new Vector3(90f, 5f, 400f), new Vector3(10f, 30f, 950f), forestRoot);
            CreateInvisibleBoundary("Boundary_South", new Vector3(0f, 5f, -35f), new Vector3(250f, 30f, 10f), forestRoot);
            CreateInvisibleBoundary("Boundary_North", new Vector3(18f, 5f, 830f), new Vector3(250f, 30f, 10f), forestRoot);
        }

        private static void CreateInvisibleBoundary(string name, Vector3 pos, Vector3 size, GameObject parent)
        {
            GameObject box = new GameObject(name);
            box.transform.SetParent(parent.transform);
            box.transform.position = pos;
            BoxCollider bc = box.AddComponent<BoxCollider>();
            bc.size = size;
        }

        private static void CreateSnowParticles(GameObject parent, L2Materials mats)
        {
            GameObject snowObj = new GameObject("SnowParticleSystem");
            snowObj.transform.SetParent(parent.transform);
            snowObj.transform.position = new Vector3(0f, 15f, 400f);

            ParticleSystem ps = snowObj.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 9f;
            main.startSpeed = 2.5f;
            main.startSize = 0.08f;
            main.maxParticles = 3000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 250f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(180f, 1f, 850f);

            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.y = new ParticleSystem.MinMaxCurve(-2.5f);
            velocity.x = new ParticleSystem.MinMaxCurve(-0.8f, 0.8f);

            ParticleSystemRenderer rend = snowObj.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = mats.SnowParticle;
        }

        private static void CreateStartClearing(GameObject parent)
        {
            GameObject clearing = new GameObject("StartClearing_Decor");
            clearing.transform.SetParent(parent.transform);
            clearing.transform.position = new Vector3(0f, 0f, 0f);
        }

        private static FrostBarrier CreateFrostBarrier(string name, Vector3 pos, float width, Material iceMat, GameObject parent)
        {
            GameObject barrierObj = new GameObject(name);
            barrierObj.transform.SetParent(parent.transform);
            barrierObj.transform.position = pos;

            FrostBarrier barrier = barrierObj.AddComponent<FrostBarrier>();

            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "IceWall_Mesh";
            wall.transform.SetParent(barrierObj.transform);
            wall.transform.localPosition = new Vector3(0f, 3.5f, 0f);
            wall.transform.localScale = new Vector3(width, 7f, 1.2f);
            wall.GetComponent<Renderer>().sharedMaterial = iceMat;

            SetSerializedField(barrier, "wallCollider", wall.GetComponent<Collider>());
            SetSerializedField(barrier, "wallRenderer", wall.GetComponent<Renderer>());

            return barrier;
        }

        private static FragmentPickup CreateFragmentPickup(string name, int fragmentId, Vector3 pos, GameObject parent)
        {
            GameObject fragObj = new GameObject(name);
            fragObj.transform.SetParent(parent.transform);
            fragObj.transform.position = pos;

            SphereCollider sc = fragObj.AddComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.radius = 1.2f;

            FragmentPickup fp = fragObj.AddComponent<FragmentPickup>();
            SetSerializedField(fp, "fragmentId", fragmentId);

            GameObject gem = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            gem.name = "GemMesh";
            gem.transform.SetParent(fragObj.transform);
            gem.transform.localPosition = Vector3.up * 0.4f;
            gem.transform.localScale = Vector3.one * 0.45f;
            Collider c = gem.GetComponent<Collider>();
            if (c != null) UnityEngine.Object.DestroyImmediate(c);

            Shader s = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            if (s != null)
            {
                Material m = new Material(s);
                m.color = new Color(0.2f, 0.75f, 1f, 1f);
                gem.GetComponent<Renderer>().sharedMaterial = m;
            }

            return fp;
        }

        private static PaintingPuzzle CreateAncientRuinsPainting(Vector3 pos, L2Materials mats, FragmentPickup rewardFragment, GameObject parent)
        {
            GameObject ruins = new GameObject("AncientStoneRuins");
            ruins.transform.SetParent(parent.transform);
            ruins.transform.position = pos;

            GameObject frameObj = new GameObject("LivingPaintingFrame");
            frameObj.transform.SetParent(ruins.transform);
            frameObj.transform.localPosition = new Vector3(0f, 1.8f, 0f);

            GameObject bgQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            bgQuad.name = "Layer_Background";
            bgQuad.transform.SetParent(frameObj.transform);
            bgQuad.transform.localPosition = new Vector3(0f, 0f, 0f);
            bgQuad.transform.localScale = new Vector3(3.4f, 5.1f, 1f);
            bgQuad.GetComponent<Renderer>().sharedMaterial = mats.PaintingBackground;
            var c1 = bgQuad.GetComponent<Collider>();
            if (c1 != null) UnityEngine.Object.DestroyImmediate(c1);

            GameObject gardQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            gardQuad.name = "Layer_Gardener";
            gardQuad.transform.SetParent(frameObj.transform);
            gardQuad.transform.localPosition = new Vector3(0f, 0f, -0.05f);
            gardQuad.transform.localScale = new Vector3(3.4f, 5.1f, 1f);
            gardQuad.GetComponent<Renderer>().sharedMaterial = mats.PaintingGardener;
            var c2 = gardQuad.GetComponent<Collider>();
            if (c2 != null) UnityEngine.Object.DestroyImmediate(c2);

            GameObject ffQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            ffQuad.name = "Layer_Fireflies";
            ffQuad.transform.SetParent(frameObj.transform);
            ffQuad.transform.localPosition = new Vector3(0f, 0f, -0.1f);
            ffQuad.transform.localScale = new Vector3(3.4f, 5.1f, 1f);
            ffQuad.GetComponent<Renderer>().sharedMaterial = mats.PaintingFireflies;
            var c3 = ffQuad.GetComponent<Collider>();
            if (c3 != null) UnityEngine.Object.DestroyImmediate(c3);

            LivingPainting lp = frameObj.AddComponent<LivingPainting>();
            SetSerializedField(lp, "backgroundLayer", bgQuad.GetComponent<Renderer>());
            SetSerializedField(lp, "gardenerLayer", gardQuad.GetComponent<Renderer>());
            SetSerializedField(lp, "fireflyLayer", ffQuad.GetComponent<Renderer>());

            GameObject ffPs = new GameObject("FireflyParticles");
            ffPs.transform.SetParent(frameObj.transform);
            ffPs.transform.localPosition = new Vector3(0f, 0f, -0.2f);
            ParticleSystem ps = ffPs.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 3.5f;
            main.startSpeed = 1.2f;
            main.startSize = 0.12f;
            main.startColor = new Color(1f, 0.9f, 0.3f, 1f);
            var rend = ffPs.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = mats.SnowParticle;
            SetSerializedField(lp, "fireflySparks", ps);

            GameObject puzObj = new GameObject("PaintingPuzzleManager");
            puzObj.transform.SetParent(ruins.transform);
            puzObj.transform.localPosition = Vector3.zero;
            PaintingPuzzle puzzle = puzObj.AddComponent<PaintingPuzzle>();

            GameObject sock1 = new GameObject("Socket1");
            sock1.transform.SetParent(puzObj.transform);
            sock1.transform.localPosition = new Vector3(-1.2f, 1.2f, 0.4f);

            GameObject sock2 = new GameObject("Socket2");
            sock2.transform.SetParent(puzObj.transform);
            sock2.transform.localPosition = new Vector3(1.2f, 1.2f, 0.4f);

            SetSerializedField(puzzle, "socket1", sock1.transform);
            SetSerializedField(puzzle, "socket2", sock2.transform);
            SetSerializedField(puzzle, "livingPainting", lp);
            SetSerializedField(puzzle, "fragment3Prefab", rewardFragment);

            return puzzle;
        }

        private static MangoTreeRoots CreateMangoTreeGrove(Vector3 pos, L2Materials mats, GameObject parent)
        {
            GameObject grove = new GameObject("MangoTreeGrove");
            grove.transform.SetParent(parent.transform);
            grove.transform.position = pos;

            GameObject treeFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Level2/Environment/MangoTree/source/tree3.fbx");
            GameObject treeObj;
            if (treeFbx != null)
            {
                treeObj = (GameObject)PrefabUtility.InstantiatePrefab(treeFbx, grove.transform);
                treeObj.name = "AncientMangoTree_Model";
                treeObj.transform.localPosition = Vector3.zero;
                treeObj.transform.localScale = Vector3.one * 2.2f;
                PrefabUtility.UnpackPrefabInstance(treeObj, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

                foreach (var r in treeObj.GetComponentsInChildren<Renderer>())
                {
                    string n = r.name.ToLowerInvariant();
                    if (n.Contains("leaf") || n.Contains("leaves")) r.sharedMaterial = mats.MangoLeaves;
                    else r.sharedMaterial = mats.MangoTrunk;
                }
            }
            else
            {
                treeObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                treeObj.name = "AncientMangoTree_Trunk";
                treeObj.transform.SetParent(grove.transform);
                treeObj.transform.localPosition = new Vector3(0f, 4f, 0f);
                treeObj.transform.localScale = new Vector3(3f, 8f, 3f);
                treeObj.GetComponent<Renderer>().sharedMaterial = mats.MangoTrunk;
            }

            CapsuleCollider cc = grove.AddComponent<CapsuleCollider>();
            cc.radius = 2.5f;
            cc.height = 12f;
            cc.center = new Vector3(0f, 6f, 0f);

            GameObject sockObj = new GameObject("MangoRootSocket");
            sockObj.transform.SetParent(grove.transform);
            sockObj.transform.localPosition = new Vector3(0f, 0.5f, -3.2f);

            MangoTreeRoots roots = grove.AddComponent<MangoTreeRoots>();
            SetSerializedField(roots, "rootSocket", sockObj.transform);
            SetSerializedField(roots, "treeRenderer", treeObj.GetComponentInChildren<Renderer>());

            return roots;
        }

        private static GameObject CreateAriPlayer(Vector3 spawnPos)
        {
            GameObject ari = new GameObject("Ari");
            ari.transform.position = spawnPos;

            CharacterController cc = ari.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);

            GameObject ariFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Ari/Models/Ari_character.fbx");
            RuntimeAnimatorController ariCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Art/Ari/Ari.controller");
            Material ariMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Painterly/Materials/Ari_Painterly.mat");

            if (ariFbx != null)
            {
                GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(ariFbx, ari.transform);
                model.name = "Model";
                model.transform.localPosition = Vector3.zero;
                PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

                Animator anim = ari.AddComponent<Animator>();
                if (ariCtrl != null) anim.runtimeAnimatorController = ariCtrl;

                Avatar avatar = AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Ari/Models/Ari_character.fbx").OfType<Avatar>().FirstOrDefault(a => a.isValid && a.isHuman);
                if (avatar != null) anim.avatar = avatar;

                if (ariMat != null)
                {
                    foreach (var r in model.GetComponentsInChildren<Renderer>())
                    {
                        r.sharedMaterial = ariMat;
                    }
                }
            }

            ari.AddComponent<AriMover>();
            var hp = ari.AddComponent<HealthSystem>();
            hp.SetMaxHealth(100);

            ari.AddComponent<BlueBrushShooter>();

            return ari;
        }

        private static void CreateMonoGuide(Transform ari)
        {
            GameObject monoFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/L1/Mono.fbx");
            RuntimeAnimatorController monoCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Art/L1/Mono.controller");
            Material monoMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Painterly/Materials/Cast_Mono.mat");

            // Spawn Mono clearly in front and to the right of Ari (fully visible on screen)
            Vector3 spawnPos = ari.position + new Vector3(2.0f, 0f, 1.2f);

            GameObject mono;
            if (monoFbx != null)
            {
                mono = (GameObject)PrefabUtility.InstantiatePrefab(monoFbx);
                mono.name = "Mono";
                mono.transform.position = spawnPos;
                mono.transform.rotation = Quaternion.LookRotation(Vector3.forward);
                PrefabUtility.UnpackPrefabInstance(mono, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

                Animator anim = mono.GetComponent<Animator>();
                if (anim == null) anim = mono.AddComponent<Animator>();
                if (monoCtrl != null) anim.runtimeAnimatorController = monoCtrl;
                anim.applyRootMotion = false;

                if (monoMat != null)
                {
                    foreach (var r in mono.GetComponentsInChildren<Renderer>())
                    {
                        r.sharedMaterial = monoMat;
                    }
                }
            }
            else
            {
                mono = new GameObject("Mono");
                mono.transform.position = spawnPos;
            }

            CharacterController cc = mono.GetComponent<CharacterController>();
            if (cc == null) cc = mono.AddComponent<CharacterController>();
            cc.height = 1.4f;
            cc.radius = 0.4f;
            cc.center = new Vector3(0f, 0.7f, 0f);

            var guide = mono.GetComponent<MonoGuideL2>() ?? mono.AddComponent<MonoGuideL2>();
        }

        private static void CreateMainCamera(Transform ari)
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 600f;
            camObj.AddComponent<AudioListener>();

            AriFollowCamera follow = camObj.AddComponent<AriFollowCamera>();
            SetSerializedField(follow, "target", ari);

            camObj.AddComponent<WorldGreyscaleEffect>();
        }

        private static void RegisterSceneInBuildSettings(StringBuilder sb)
        {
            var existingScenes = EditorBuildSettings.scenes.ToList();
            if (!existingScenes.Any(s => s.path == ScenePath))
            {
                existingScenes.Add(new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = existingScenes.ToArray();
                sb.AppendLine("Registered " + ScenePath + " in EditorBuildSettings.");
            }
        }

        private static void SetSerializedField(Component comp, string fieldName, object value)
        {
            if (comp == null) return;
            SerializedObject so = new SerializedObject(comp);
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop != null)
            {
                if (value is UnityEngine.Object uo) prop.objectReferenceValue = uo;
                else if (value is int i) prop.intValue = i;
                else if (value is float f) prop.floatValue = f;
                else if (value is bool b) prop.boolValue = b;
                else if (value is string s) prop.stringValue = s;
                else if (value is Vector3 v) prop.vector3Value = v;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
