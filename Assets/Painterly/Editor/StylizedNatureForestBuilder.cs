using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Echoes.Painterly;
using Echoes.Painterly.Level2;

namespace Echoes.Painterly.EditorTools
{
    [InitializeOnLoad]
    public static class StylizedNatureForestBuilder
    {
        private const string FlagFile = "Temp/build_forest.flag";
        private const string TexturesPath = "Assets/Art/StylizedNature/Textures";
        private const string MaterialsPath = "Assets/Art/StylizedNature/Materials";
        private const string ModelsPath = "Assets/Art/StylizedNature/Models";

        static StylizedNatureForestBuilder()
        {
            EditorApplication.delayCall += CheckFlag;
        }

        private static void CheckFlag()
        {
            if (File.Exists(FlagFile))
            {
                if (EditorApplication.isPlaying)
                {
                    EditorApplication.isPlaying = false;
                    return;
                }
                try { File.Delete(FlagFile); } catch {}
                BuildStylizedForest();
            }
        }

        [MenuItem("Echoes/Build Stylized Nature Forest (Level 2)", priority = 10)]
        [MenuItem("Tools/Echoes/Build Stylized Nature Forest (Level 2)", priority = 10)]
        public static void BuildStylizedForest()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            Debug.Log("[Echoes] === Building Stylized Nature Forest in Level 2 ===");

            // 1. Ensure Level2 scene is active
            Scene scene = EditorSceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/Level2.unity")
            {
                scene = EditorSceneManager.OpenScene("Assets/Scenes/Level2.unity", OpenSceneMode.Single);
            }

            // 2. Setup Texture Importers
            ConfigureTextureImporters();

            // 3. Create or Update All Materials
            Dictionary<string, Material> mats = CreateAllMaterials();

            // 4. Update Forest Ground
            SetupForestGround(mats["M_ForestGround"]);

            // 5. Setup Lighting and Environment Ambiance
            SetupLightingAndAmbiance();

            // 6. Ensure Ari & Mono are grounded and centered
            EnsureAriAndMonoGrounded();

            // 7. Remove any previous forest environment roots to prevent duplicates
            ClearPreviousEnvironment();

            // 8. Build Forest Environment
            BuildEnvironmentHierarchy(mats);

            // 9. Save Scene
            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene, "Assets/Scenes/Level2.unity");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[Echoes] === Stylized Forest Construction Completed! Scene Saved: {saved} ===");
        }

        private static void ConfigureTextureImporters()
        {
            if (!Directory.Exists(TexturesPath)) return;

            string[] files = Directory.GetFiles(TexturesPath, "*.png");
            bool reimportedAny = false;

            foreach (string file in files)
            {
                string assetPath = file.Replace('\\', '/');
                TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null) continue;

                bool modified = false;
                if (assetPath.EndsWith("_Normal.png"))
                {
                    if (importer.textureType != TextureImporterType.NormalMap)
                    {
                        importer.textureType = TextureImporterType.NormalMap;
                        modified = true;
                    }
                }
                else
                {
                    if (importer.textureType != TextureImporterType.Default)
                    {
                        importer.textureType = TextureImporterType.Default;
                        modified = true;
                    }
                    if (!importer.sRGBTexture)
                    {
                        importer.sRGBTexture = true;
                        modified = true;
                    }
                    // For leaves, grass, flowers
                    if (assetPath.Contains("Leaf") || assetPath.Contains("Leaves") || 
                        assetPath.Contains("Flowers") || assetPath.Contains("Grass"))
                    {
                        if (!importer.alphaIsTransparency)
                        {
                            importer.alphaIsTransparency = true;
                            modified = true;
                        }
                    }
                }

                if (modified)
                {
                    importer.SaveAndReimport();
                    reimportedAny = true;
                }
            }

            if (reimportedAny)
            {
                AssetDatabase.Refresh();
            }
        }

        private static Dictionary<string, Material> CreateAllMaterials()
        {
            if (!Directory.Exists(MaterialsPath))
                Directory.CreateDirectory(MaterialsPath);

            Shader shader = Shader.Find("Echoes/PainterlyLit") ?? Shader.Find("Universal Render Pipeline/Lit");
            Debug.Log($"[Echoes] Using shader: {shader.name}");

            var mats = new Dictionary<string, Material>();

            Material GetOrCreateMat(string matName)
            {
                string path = $"{MaterialsPath}/{matName}.mat";
                Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null)
                {
                    m = new Material(shader);
                    AssetDatabase.CreateAsset(m, path);
                }
                else
                {
                    m.shader = shader;
                }
                m.SetFloat("_ColorRestore", 1.0f);
                m.SetFloat("_RestoreBoost", 1.0f);
                m.SetFloat("_Metallic", 0.0f);
                m.SetFloat("_Smoothness", 0.15f);
                m.SetFloat("_ReceiveShadows", 1.0f);
                m.SetFloat("_SpecularHighlights", 1.0f);
                m.SetFloat("_EnvironmentReflections", 1.0f);
                return m;
            }

            void SetOpaque(Material m, Texture2D baseTex, Texture2D normalTex = null, Color? baseColor = null)
            {
                m.SetFloat("_Surface", 0.0f);
                m.SetFloat("_Blend", 0.0f);
                m.SetFloat("_AlphaClip", 0.0f);
                m.SetFloat("_Cull", 2.0f);
                m.DisableKeyword("_ALPHATEST_ON");
                m.renderQueue = (int)RenderQueue.Geometry;

                if (baseTex != null) m.SetTexture("_BaseMap", baseTex);
                if (normalTex != null)
                {
                    m.SetTexture("_BumpMap", normalTex);
                    m.SetFloat("_BumpScale", 1.0f);
                }
                m.SetColor("_BaseColor", baseColor ?? Color.white);
                EditorUtility.SetDirty(m);
            }

            void SetCutout(Material m, Texture2D baseTex, Color? baseColor = null, float cutoff = 0.5f)
            {
                m.SetFloat("_Surface", 0.0f);
                m.SetFloat("_Blend", 0.0f);
                m.SetFloat("_AlphaClip", 1.0f);
                m.SetFloat("_Cutoff", cutoff);
                m.SetFloat("_Cull", 0.0f);
                m.EnableKeyword("_ALPHATEST_ON");
                m.renderQueue = (int)RenderQueue.AlphaTest;

                if (baseTex != null) m.SetTexture("_BaseMap", baseTex);
                m.SetColor("_BaseColor", baseColor ?? Color.white);
                EditorUtility.SetDirty(m);
            }

            Texture2D barkNormal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesPath}/Bark_NormalTree.png");
            Texture2D barkNormalN = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesPath}/Bark_NormalTree_Normal.png");
            Texture2D barkDead = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesPath}/Bark_DeadTree.png");
            Texture2D barkDeadN = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesPath}/Bark_DeadTree_Normal.png");
            Texture2D barkTwisted = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesPath}/Bark_TwistedTree.png");
            Texture2D barkTwistedN = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesPath}/Bark_TwistedTree_Normal.png");

            Texture2D leafPineC = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesPath}/Leaf_Pine_C.png");
            Texture2D leavesNormalC = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesPath}/Leaves_NormalTree_C.png");
            Texture2D leavesNormal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesPath}/Leaves_NormalTree.png");
            Texture2D leavesTwistedC = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesPath}/Leaves_TwistedTree_C.png");
            Texture2D leavesFoliage = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesPath}/Leaves.png");

            Texture2D flowers = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesPath}/Flowers.png");
            Texture2D grass = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesPath}/Grass.png");
            Texture2D mushrooms = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesPath}/Mushrooms.png");
            Texture2D rocks = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesPath}/Rocks_Diffuse.png");
            Texture2D pathRocks = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesPath}/PathRocks_Diffuse.png");
            Texture2D terrainNoise = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Village/Textures/T_Noise_Terrain.png");

            // Bark
            Material mBarkNormal = GetOrCreateMat("M_Bark_NormalTree");
            SetOpaque(mBarkNormal, barkNormal, barkNormalN);
            mats["Bark_NormalTree"] = mBarkNormal;

            Material mBarkDead = GetOrCreateMat("M_Bark_DeadTree");
            SetOpaque(mBarkDead, barkDead, barkDeadN);
            mats["Bark_DeadTree"] = mBarkDead;

            Material mBarkTwisted = GetOrCreateMat("M_Bark_TwistedTree");
            SetOpaque(mBarkTwisted, barkTwisted, barkTwistedN);
            mats["Bark_TwistedTree"] = mBarkTwisted;

            // Foliage
            Material mLeavesPine = GetOrCreateMat("M_Leaves_Pine");
            SetCutout(mLeavesPine, leafPineC, Color.white, 0.45f);
            mats["Leaves_Pine"] = mLeavesPine;

            Material mLeavesNormal = GetOrCreateMat("M_Leaves_NormalTree");
            SetCutout(mLeavesNormal, leavesNormalC, Color.white, 0.45f);
            mats["Leaves_NormalTree"] = mLeavesNormal;

            Material mLeavesAutumn = GetOrCreateMat("M_Leaves_Autumn_Orange");
            SetCutout(mLeavesAutumn, leavesNormal, new Color(1.0f, 0.50f, 0.08f, 1.0f), 0.45f);
            mats["Leaves_Autumn_Orange"] = mLeavesAutumn;

            Material mLeavesTwisted = GetOrCreateMat("M_Leaves_TwistedTree");
            SetCutout(mLeavesTwisted, leavesTwistedC, Color.white, 0.45f);
            mats["Leaves_TwistedTree"] = mLeavesTwisted;

            Material mLeavesFoliageMat = GetOrCreateMat("M_Leaves_Foliage");
            SetCutout(mLeavesFoliageMat, leavesFoliage, Color.white, 0.45f);
            mats["Leaves"] = mLeavesFoliageMat;

            // Flower & Grass
            Material mFlowers = GetOrCreateMat("M_Flowers");
            SetCutout(mFlowers, flowers, Color.white, 0.45f);
            mats["Flowers"] = mFlowers;

            Material mGrass = GetOrCreateMat("M_Grass");
            SetCutout(mGrass, grass, new Color(0.42f, 0.78f, 0.22f, 1.0f), 0.45f);
            mats["Grass"] = mGrass;

            Material mGrassGolden = GetOrCreateMat("M_Grass_Golden");
            SetCutout(mGrassGolden, grass, new Color(0.88f, 0.72f, 0.25f, 1.0f), 0.45f);
            mats["Grass_Golden"] = mGrassGolden;

            // Props & Rocks
            Material mMushrooms = GetOrCreateMat("M_Mushrooms");
            SetOpaque(mMushrooms, mushrooms);
            mats["Mushrooms"] = mMushrooms;

            Material mRocks = GetOrCreateMat("M_Rocks");
            SetOpaque(mRocks, rocks);
            mats["Rocks"] = mRocks;

            Material mPathRocks = GetOrCreateMat("M_PathRocks");
            SetOpaque(mPathRocks, pathRocks);
            mats["PathRocks"] = mPathRocks;

            // Forest Ground
            Material mGround = GetOrCreateMat("M_ForestGround");
            SetOpaque(mGround, terrainNoise, null, new Color(0.36f, 0.54f, 0.22f, 1.0f));
            if (terrainNoise != null) mGround.SetTextureScale("_BaseMap", new Vector2(25f, 25f));
            mGround.SetFloat("_Smoothness", 0.08f);
            mats["M_ForestGround"] = mGround;

            return mats;
        }

        private static void SetupForestGround(Material groundMat)
        {
            GameObject ground = GameObject.Find("SnowFloor") ?? GameObject.Find("ForestGround");
            if (ground == null)
            {
                ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            }
            ground.name = "ForestGround";
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(15f, 1f, 15f);

            MeshRenderer rend = ground.GetComponent<MeshRenderer>();
            if (rend != null) rend.sharedMaterial = groundMat;

            MeshCollider col = ground.GetComponent<MeshCollider>();
            if (col == null) col = ground.AddComponent<MeshCollider>();
        }

        private static void SetupLightingAndAmbiance()
        {
            GameObject sun = GameObject.Find("Sun_DirectionalLight");
            if (sun == null)
            {
                sun = new GameObject("Sun_DirectionalLight");
                sun.AddComponent<Light>();
            }
            sun.transform.rotation = Quaternion.Euler(42f, -35f, 0f);

            Light light = sun.GetComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1.0f, 0.96f, 0.88f);
            light.intensity = 1.35f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.75f;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.65f, 0.80f, 0.95f);
            RenderSettings.ambientEquatorColor = new Color(0.48f, 0.60f, 0.40f);
            RenderSettings.ambientGroundColor = new Color(0.28f, 0.36f, 0.20f);
        }

        private static void EnsureAriAndMonoGrounded()
        {
            GameObject ari = GameObject.Find("Ari");
            if (ari != null)
            {
                ari.transform.position = Vector3.zero;
                AriMover mover = ari.GetComponent<AriMover>();
                if (mover != null)
                {
                    var field = typeof(AriMover).GetField("soleOffset", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    if (field != null) field.SetValue(mover, 0f);
                }
            }

            GameObject mono = GameObject.Find("Mono");
            if (mono != null)
            {
                mono.transform.position = new Vector3(1.4f, 0f, 0.4f);
                mono.transform.localScale = new Vector3(0.72f, 0.72f, 0.72f);
            }
        }

        private static void ClearPreviousEnvironment()
        {
            GameObject prev = GameObject.Find("--- ENVIRONMENT ---");
            if (prev != null)
            {
                UnityEngine.Object.DestroyImmediate(prev);
            }
        }

        private static readonly Dictionary<string, string[]> ModelSubmeshMap = new Dictionary<string, string[]>()
        {
            { "Bush_Common", new string[] { "Leaves_TwistedTree" } },
            { "Bush_Common_Flowers", new string[] { "Leaves_NormalTree", "Flowers" } },
            { "Clover_1", new string[] { "Leaves" } },
            { "Clover_2", new string[] { "Leaves" } },
            { "CommonTree_1", new string[] { "Bark_NormalTree", "Leaves_NormalTree" } },
            { "CommonTree_2", new string[] { "Bark_NormalTree", "Leaves_NormalTree" } },
            { "CommonTree_3", new string[] { "Bark_NormalTree", "Leaves_NormalTree" } },
            { "CommonTree_4", new string[] { "Bark_NormalTree", "Leaves_NormalTree" } },
            { "CommonTree_5", new string[] { "Bark_NormalTree", "Leaves_NormalTree" } },
            { "DeadTree_1", new string[] { "Bark_DeadTree" } },
            { "DeadTree_2", new string[] { "Bark_DeadTree" } },
            { "DeadTree_3", new string[] { "Bark_DeadTree" } },
            { "DeadTree_4", new string[] { "Bark_DeadTree" } },
            { "DeadTree_5", new string[] { "Bark_DeadTree" } },
            { "Fern_1", new string[] { "Leaves" } },
            { "Flower_3_Group", new string[] { "Leaves", "Flowers" } },
            { "Flower_3_Single", new string[] { "Leaves", "Flowers" } },
            { "Flower_4_Group", new string[] { "Leaves", "Flowers" } },
            { "Flower_4_Single", new string[] { "Leaves", "Flowers" } },
            { "Grass_Common_Short", new string[] { "Grass" } },
            { "Grass_Common_Tall", new string[] { "Grass" } },
            { "Grass_Wispy_Short", new string[] { "Grass" } },
            { "Grass_Wispy_Tall", new string[] { "Grass" } },
            { "Mushroom_Common", new string[] { "Mushrooms" } },
            { "Mushroom_Laetiporus", new string[] { "Mushrooms" } },
            { "Pebble_Round_1", new string[] { "PathRocks" } },
            { "Pebble_Round_2", new string[] { "PathRocks" } },
            { "Pebble_Round_3", new string[] { "PathRocks" } },
            { "Pebble_Round_4", new string[] { "PathRocks" } },
            { "Pebble_Round_5", new string[] { "PathRocks" } },
            { "Pebble_Square_1", new string[] { "PathRocks" } },
            { "Pebble_Square_2", new string[] { "PathRocks" } },
            { "Pebble_Square_3", new string[] { "PathRocks" } },
            { "Pebble_Square_4", new string[] { "PathRocks" } },
            { "Pebble_Square_5", new string[] { "PathRocks" } },
            { "Pebble_Square_6", new string[] { "PathRocks" } },
            { "Petal_1", new string[] { "Flowers" } },
            { "Petal_2", new string[] { "Flowers" } },
            { "Petal_3", new string[] { "Flowers" } },
            { "Petal_4", new string[] { "Flowers" } },
            { "Petal_5", new string[] { "Flowers" } },
            { "Pine_1", new string[] { "Bark_NormalTree", "Leaves_Pine" } },
            { "Pine_2", new string[] { "Bark_NormalTree", "Leaves_Pine" } },
            { "Pine_3", new string[] { "Bark_NormalTree", "Leaves_Pine" } },
            { "Pine_4", new string[] { "Bark_NormalTree", "Leaves_Pine" } },
            { "Pine_5", new string[] { "Bark_NormalTree", "Leaves_Pine" } },
            { "Plant_1", new string[] { "Leaves" } },
            { "Plant_1_Big", new string[] { "Leaves" } },
            { "Plant_7", new string[] { "Leaves" } },
            { "Plant_7_Big", new string[] { "Leaves" } },
            { "RockPath_Round_Small_1", new string[] { "PathRocks" } },
            { "RockPath_Round_Small_2", new string[] { "PathRocks" } },
            { "RockPath_Round_Small_3", new string[] { "PathRocks" } },
            { "RockPath_Round_Thin", new string[] { "PathRocks" } },
            { "RockPath_Round_Wide", new string[] { "PathRocks" } },
            { "RockPath_Square_Small_1", new string[] { "PathRocks" } },
            { "RockPath_Square_Small_2", new string[] { "PathRocks" } },
            { "RockPath_Square_Small_3", new string[] { "PathRocks" } },
            { "RockPath_Square_Thin", new string[] { "PathRocks" } },
            { "RockPath_Square_Wide", new string[] { "PathRocks" } },
            { "Rock_Medium_1", new string[] { "Rocks" } },
            { "Rock_Medium_2", new string[] { "Rocks" } },
            { "Rock_Medium_3", new string[] { "Rocks" } },
            { "TwistedTree_1", new string[] { "Bark_TwistedTree", "Leaves_TwistedTree" } },
            { "TwistedTree_2", new string[] { "Bark_TwistedTree", "Leaves_TwistedTree" } },
            { "TwistedTree_3", new string[] { "Bark_TwistedTree", "Leaves_TwistedTree" } },
            { "TwistedTree_4", new string[] { "Bark_TwistedTree", "Leaves_TwistedTree" } },
            { "TwistedTree_5", new string[] { "Bark_TwistedTree", "Leaves_TwistedTree" } },
        };

        private static GameObject SpawnAsset(string modelName, Vector3 pos, Quaternion rot, Vector3 scale, 
                                             Transform parent, Dictionary<string, Material> mats, 
                                             bool autumnLeaves = false, bool goldenGrass = false,
                                             bool addCollider = false)
        {
            string fbxPath = $"{ModelsPath}/{modelName}.fbx";
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbx == null)
            {
                Debug.LogWarning($"[Echoes] Could not load model: {fbxPath}");
                return null;
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(fbx, parent);
            instance.name = modelName;
            instance.transform.position = pos;
            instance.transform.rotation = rot;
            instance.transform.localScale = scale;
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            if (ModelSubmeshMap.TryGetValue(modelName, out string[] slotNames))
            {
                Renderer[] rends = instance.GetComponentsInChildren<Renderer>();
                foreach (Renderer rend in rends)
                {
                    Material[] assigned = new Material[slotNames.Length];
                    for (int i = 0; i < slotNames.Length; i++)
                    {
                        string slot = slotNames[i];
                        if (autumnLeaves && slot == "Leaves_NormalTree")
                        {
                            assigned[i] = mats["Leaves_Autumn_Orange"];
                        }
                        else if (goldenGrass && slot == "Grass")
                        {
                            assigned[i] = mats["Grass_Golden"];
                        }
                        else if (mats.TryGetValue(slot, out Material m))
                        {
                            assigned[i] = m;
                        }
                    }
                    rend.sharedMaterials = assigned;
                }
            }

            if (addCollider)
            {
                if (modelName.StartsWith("Rock_Medium"))
                {
                    MeshFilter mf = instance.GetComponentInChildren<MeshFilter>();
                    if (mf != null)
                    {
                        MeshCollider mc = instance.AddComponent<MeshCollider>();
                        mc.sharedMesh = mf.sharedMesh;
                    }
                }
                else if (modelName.Contains("Tree") || modelName.StartsWith("Pine"))
                {
                    CapsuleCollider cc = instance.AddComponent<CapsuleCollider>();
                    cc.center = new Vector3(0f, 4f, 0f);
                    cc.radius = 0.55f;
                    cc.height = 8f;
                }
            }

            return instance;
        }

        private static void BuildEnvironmentHierarchy(Dictionary<string, Material> mats)
        {
            GameObject envRoot = new GameObject("--- ENVIRONMENT ---");

            Transform tPath = new GameObject("Path_Cobblestone").transform;
            tPath.SetParent(envRoot.transform);

            Transform tPines = new GameObject("Trees_Pines").transform;
            tPines.SetParent(envRoot.transform);

            Transform tDeciduous = new GameObject("Trees_Deciduous").transform;
            tDeciduous.SetParent(envRoot.transform);

            Transform tAutumn = new GameObject("Trees_Autumn").transform;
            tAutumn.SetParent(envRoot.transform);

            Transform tRocks = new GameObject("Rocks_Boulders").transform;
            tRocks.SetParent(envRoot.transform);

            Transform tBushes = new GameObject("Bushes").transform;
            tBushes.SetParent(envRoot.transform);

            Transform tGrass = new GameObject("Grass_Foliage").transform;
            tGrass.SetParent(envRoot.transform);

            Transform tFlowers = new GameObject("Flowers").transform;
            tFlowers.SetParent(envRoot.transform);

            Transform tMushrooms = new GameObject("Mushrooms").transform;
            tMushrooms.SetParent(envRoot.transform);

            Transform tFerns = new GameObject("Ferns_Plants").transform;
            tFerns.SetParent(envRoot.transform);

            System.Random rng = new System.Random(42);

            float PathX(float z) => 2.2f * Mathf.Sin(z * 0.08f);

            // 1. Cobblestone / Paver Path (from z = -22 to z = +48)
            string[] pathTiles = {
                "RockPath_Round_Wide", "RockPath_Round_Thin", 
                "RockPath_Round_Small_1", "RockPath_Round_Small_2", "RockPath_Round_Small_3",
                "Pebble_Round_1", "Pebble_Round_2", "Pebble_Round_3", "Pebble_Round_4"
            };

            for (float z = -22f; z <= 48f; z += 1.6f)
            {
                float px = PathX(z) + ((float)rng.NextDouble() - 0.5f) * 0.4f;
                float py = 0.02f + (float)rng.NextDouble() * 0.03f;
                string tile = pathTiles[rng.Next(pathTiles.Length)];
                float yaw = (float)rng.NextDouble() * 360f;
                float scaleF = 0.9f + (float)rng.NextDouble() * 0.35f;

                SpawnAsset(tile, new Vector3(px, py, z), Quaternion.Euler(0f, yaw, 0f), 
                           Vector3.one * scaleF, tPath, mats);

                if (rng.NextDouble() < 0.45)
                {
                    float pebbleOffset = (((float)rng.NextDouble() > 0.5f) ? 1f : -1f) * (0.8f + (float)rng.NextDouble() * 0.8f);
                    string pebble = $"Pebble_Round_{rng.Next(1, 6)}";
                    SpawnAsset(pebble, new Vector3(px + pebbleOffset, 0.02f, z + (float)rng.NextDouble()), 
                               Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), 
                               Vector3.one * (0.7f + (float)rng.NextDouble() * 0.5f), tPath, mats);
                }
            }

            // 2. Large Pine Trees
            string[] pineModels = { "Pine_1", "Pine_2", "Pine_3", "Pine_4", "Pine_5" };
            for (int i = 0; i < 22; i++)
            {
                float z = -20f + (float)rng.NextDouble() * 65f;
                float x = -9f - (float)rng.NextDouble() * 18f;
                // Exclude easel clearing (-22, 42)
                if (Vector2.Distance(new Vector2(x, z), new Vector2(-22f, 42f)) < 6.5f) continue;
                float yaw = (float)rng.NextDouble() * 360f;
                float s = 1.3f + (float)rng.NextDouble() * 0.85f;
                string model = pineModels[rng.Next(pineModels.Length)];

                SpawnAsset(model, new Vector3(x, 0f, z), Quaternion.Euler(0f, yaw, 0f), 
                           Vector3.one * s, tPines, mats, addCollider: true);
            }
            for (int i = 0; i < 22; i++)
            {
                float z = -18f + (float)rng.NextDouble() * 65f;
                float x = 9f + (float)rng.NextDouble() * 18f;
                float yaw = (float)rng.NextDouble() * 360f;
                float s = 1.3f + (float)rng.NextDouble() * 0.85f;
                string model = pineModels[rng.Next(pineModels.Length)];

                SpawnAsset(model, new Vector3(x, 0f, z), Quaternion.Euler(0f, yaw, 0f), 
                           Vector3.one * s, tPines, mats, addCollider: true);
            }

            // 3. Leafy Green Deciduous Trees
            string[] commonTreeModels = { "CommonTree_1", "CommonTree_2", "CommonTree_3", "CommonTree_4", "CommonTree_5" };
            for (int i = 0; i < 24; i++)
            {
                float z = -15f + (float)rng.NextDouble() * 55f;
                float side = (rng.NextDouble() > 0.5f) ? 1f : -1f;
                float x = side * (6.5f + (float)rng.NextDouble() * 14f);
                // Exclude easel clearing (-22, 42)
                if (Vector2.Distance(new Vector2(x, z), new Vector2(-22f, 42f)) < 6.5f) continue;
                float yaw = (float)rng.NextDouble() * 360f;
                float s = 1.1f + (float)rng.NextDouble() * 0.6f;
                string model = commonTreeModels[rng.Next(commonTreeModels.Length)];

                SpawnAsset(model, new Vector3(x, 0f, z), Quaternion.Euler(0f, yaw, 0f), 
                           Vector3.one * s, tDeciduous, mats, addCollider: true);
            }

            // 4. Vibrant Golden Autumn Birch Trees (Preview 1 & 2 backdrop)
            for (int i = 0; i < 20; i++)
            {
                float z = 24f + (float)rng.NextDouble() * 32f;
                float x = -16f + (float)rng.NextDouble() * 32f;
                if (Mathf.Abs(x - PathX(z)) < 3.5f) x += (x >= PathX(z) ? 3.5f : -3.5f);

                float yaw = (float)rng.NextDouble() * 360f;
                float s = 1.25f + (float)rng.NextDouble() * 0.7f;
                string model = commonTreeModels[rng.Next(commonTreeModels.Length)];

                SpawnAsset(model, new Vector3(x, 0f, z), Quaternion.Euler(0f, yaw, 0f), 
                           Vector3.one * s, tAutumn, mats, autumnLeaves: true, addCollider: true);
            }

            // 5. Stylized Boulders & Rock Outcroppings
            string[] rockModels = { "Rock_Medium_1", "Rock_Medium_2", "Rock_Medium_3" };
            // Left rocky cliff ridge
            for (int i = 0; i < 14; i++)
            {
                float z = -8f + i * 2.8f + ((float)rng.NextDouble() - 0.5f) * 1.5f;
                float x = -7.5f - (float)rng.NextDouble() * 5f;
                float yaw = (float)rng.NextDouble() * 360f;
                float pitch = ((float)rng.NextDouble() - 0.5f) * 10f;
                float s = 1.8f + (float)rng.NextDouble() * 1.6f;
                string model = rockModels[rng.Next(rockModels.Length)];

                SpawnAsset(model, new Vector3(x, -0.2f, z), Quaternion.Euler(pitch, yaw, 0f), 
                           Vector3.one * s, tRocks, mats, addCollider: true);
            }
            // Right boulders
            for (int i = 0; i < 10; i++)
            {
                float z = -5f + i * 3.5f + ((float)rng.NextDouble() - 0.5f) * 2f;
                float x = 7.5f + (float)rng.NextDouble() * 4.5f;
                float yaw = (float)rng.NextDouble() * 360f;
                float s = 1.5f + (float)rng.NextDouble() * 1.2f;
                string model = rockModels[rng.Next(rockModels.Length)];

                SpawnAsset(model, new Vector3(x, -0.1f, z), Quaternion.Euler(0f, yaw, 0f), 
                           Vector3.one * s, tRocks, mats, addCollider: true);
            }

            // 6. Bushes & Flowering Bushes
            string[] bushModels = { "Bush_Common", "Bush_Common_Flowers" };
            for (int i = 0; i < 30; i++)
            {
                float z = -14f + (float)rng.NextDouble() * 55f;
                float side = (rng.NextDouble() > 0.5f) ? 1f : -1f;
                float x = PathX(z) + side * (3.0f + (float)rng.NextDouble() * 6.5f);
                float yaw = (float)rng.NextDouble() * 360f;
                Vector3 bushScale = new Vector3(0.48f, 0.35f, 0.48f) * (0.9f + (float)rng.NextDouble() * 0.2f);
                string model = bushModels[rng.Next(bushModels.Length)];

                SpawnAsset(model, new Vector3(x, 0f, z), Quaternion.Euler(0f, yaw, 0f), 
                           bushScale, tBushes, mats);
            }

            // 7. Lush Grass Patches
            string[] grassModels = { "Grass_Common_Tall", "Grass_Common_Short", "Grass_Wispy_Short", "Grass_Wispy_Tall" };
            for (int i = 0; i < 110; i++)
            {
                float z = -18f + (float)rng.NextDouble() * 60f;
                float side = (rng.NextDouble() > 0.5f) ? 1f : -1f;
                float x = PathX(z) + side * (1.2f + (float)rng.NextDouble() * 5.5f);
                float yaw = (float)rng.NextDouble() * 360f;
                string model = grassModels[rng.Next(grassModels.Length)];
                bool isGolden = model.Contains("Wispy") && (rng.NextDouble() < 0.4);

                Vector3 grassScale;
                if (model.Contains("Common_Tall")) grassScale = new Vector3(0.35f, 0.18f, 0.35f);
                else if (model.Contains("Wispy_Tall")) grassScale = new Vector3(0.35f, 0.20f, 0.35f);
                else if (model.Contains("Common_Short")) grassScale = new Vector3(0.38f, 0.24f, 0.38f);
                else grassScale = new Vector3(0.40f, 0.28f, 0.40f);

                SpawnAsset(model, new Vector3(x, 0f, z), Quaternion.Euler(0f, yaw, 0f), 
                           grassScale, tGrass, mats, goldenGrass: isGolden);
            }

            // 8. Wildflowers (scaled to waist height ~0.5m - 0.65m)
            string[] flowerModels = { "Flower_3_Group", "Flower_4_Group", "Flower_3_Single", "Flower_4_Single" };
            for (int i = 0; i < 45; i++)
            {
                float z = -14f + (float)rng.NextDouble() * 52f;
                float side = (rng.NextDouble() > 0.5f) ? 1f : -1f;
                float x = PathX(z) + side * (1.4f + (float)rng.NextDouble() * 4.5f);
                float yaw = (float)rng.NextDouble() * 360f;
                Vector3 flowerScale = new Vector3(0.28f, 0.25f, 0.28f) * (0.9f + (float)rng.NextDouble() * 0.2f);
                string model = flowerModels[rng.Next(flowerModels.Length)];

                SpawnAsset(model, new Vector3(x, 0f, z), Quaternion.Euler(0f, yaw, 0f), 
                           flowerScale, tFlowers, mats);
            }

            // 9. Mushrooms
            for (int i = 0; i < 30; i++)
            {
                float z = -12f + (float)rng.NextDouble() * 50f;
                float side = (rng.NextDouble() > 0.5f) ? 1f : -1f;
                float x = PathX(z) + side * (2.2f + (float)rng.NextDouble() * 5.0f);
                float yaw = (float)rng.NextDouble() * 360f;
                float s = 0.85f + (float)rng.NextDouble() * 0.5f;

                SpawnAsset("Mushroom_Common", new Vector3(x, 0f, z), Quaternion.Euler(0f, yaw, 0f), 
                           Vector3.one * s, tMushrooms, mats);
            }

            // 10. Ferns & Leafy Plants (scaled to waist height ~0.5m - 0.65m)
            string[] fernModels = { "Fern_1", "Plant_1", "Plant_7", "Clover_1", "Clover_2" };
            for (int i = 0; i < 40; i++)
            {
                float z = -15f + (float)rng.NextDouble() * 55f;
                float side = (rng.NextDouble() > 0.5f) ? 1f : -1f;
                float x = PathX(z) + side * (1.8f + (float)rng.NextDouble() * 5.5f);
                float yaw = (float)rng.NextDouble() * 360f;
                string model = fernModels[rng.Next(fernModels.Length)];

                Vector3 plantScale;
                if (model.Contains("Fern")) plantScale = new Vector3(0.25f, 0.22f, 0.25f);
                else if (model.Contains("Plant_1")) plantScale = new Vector3(0.55f, 0.45f, 0.55f);
                else if (model.Contains("Clover")) plantScale = new Vector3(0.60f, 0.50f, 0.60f);
                else plantScale = Vector3.one * (0.5f + (float)rng.NextDouble() * 0.2f);

                SpawnAsset(model, new Vector3(x, 0f, z), Quaternion.Euler(0f, yaw, 0f), 
                           plantScale, tFerns, mats);
            }

            Debug.Log("[Echoes] Forest hierarchy spawned successfully!");
        }
    }
}
