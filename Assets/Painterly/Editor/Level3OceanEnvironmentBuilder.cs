using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Echoes.Painterly;
using Echoes.Painterly.Level3;

namespace Echoes.Painterly.EditorTools
{
    [InitializeOnLoad]
    public static class Level3OceanEnvironmentBuilder
    {
        private const string FlagFile = "Temp/build_level3_ocean.flag";
        private const string Pack1Path = "Assets/Art/Level3/SeaAssets/Pack1";
        private const string Pack2Path = "Assets/Art/Level3/SeaAssets/Pack2";
        private const string NatureModelsPath = "Assets/Art/StylizedNature/Models";
        private const string MaterialsPath = "Assets/Art/Level3/Materials";

        static Level3OceanEnvironmentBuilder()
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
                try { File.Delete(FlagFile); } catch { }
                BuildLevel3Ocean();
            }
        }

        [MenuItem("Echoes/Build Level 3 Ocean Environment", priority = 12)]
        [MenuItem("Tools/Echoes/Build Level 3 Ocean Environment", priority = 12)]
        public static void BuildLevel3Ocean()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            Debug.Log("[Echoes] === Starting Level 3 Ocean Environment Construction ===");

            // 1. Open Level3.unity scene
            Scene scene = EditorSceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/Level3.unity")
            {
                scene = EditorSceneManager.OpenScene("Assets/Scenes/Level3.unity", OpenSceneMode.Single);
            }

            // 2. Configure Textures
            ConfigureTextures();

            // 3. Create Materials
            var mats = CreateMaterials();

            // 4. Setup Ocean Lighting and Coastal Atmosphere
            SetupOceanLightingAndAtmosphere();

            // 5. Clear Previous Environment GameObjects (avoid duplicate spawning)
            ClearPreviousOceanEnvironment();

            // 6. Build the Ocean World Hierarchy
            BuildOceanWorld(mats);

            // 7. Ensure Ari character model & Camera are properly positioned
            SetupAriCharacterModel();
            PositionAriAndCamera();

            // 8. Update HUD
            UpdateLevel3HUD();

            // 9. Save Scene
            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene, "Assets/Scenes/Level3.unity");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[Echoes] === Level 3 Ocean Environment Built & Saved Successfully! Saved: {saved} ===");
        }

        private static void ConfigureTextures()
        {
            string[] texPaths = new string[]
            {
                $"{Pack1Path}/Texture_BlackTeam1.png",
                $"{Pack1Path}/Texture_RedTeam1.png",
                $"{Pack2Path}/ocean_assets_texture.png"
            };

            bool changed = false;
            foreach (var p in texPaths)
            {
                if (!File.Exists(p)) continue;
                TextureImporter importer = AssetImporter.GetAtPath(p) as TextureImporter;
                if (importer != null)
                {
                    bool mod = false;
                    if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; mod = true; }
                    if (!importer.sRGBTexture) { importer.sRGBTexture = true; mod = true; }
                    if (importer.wrapMode != TextureWrapMode.Repeat) { importer.wrapMode = TextureWrapMode.Repeat; mod = true; }
                    if (mod)
                    {
                        importer.SaveAndReimport();
                        changed = true;
                    }
                }
            }
            if (changed) AssetDatabase.Refresh();
        }

        private static Dictionary<string, Material> CreateMaterials()
        {
            if (!Directory.Exists(MaterialsPath)) Directory.CreateDirectory(MaterialsPath);

            var dict = new Dictionary<string, Material>();

            Shader pLit = Shader.Find("Echoes/PainterlyLit") ?? Shader.Find("Universal Render Pipeline/Lit");
            Shader waterShader = Shader.Find("Echoes/StylizedOceanWater") ?? Shader.Find("Universal Render Pipeline/Lit");

            // 1. Ocean Water Material
            string waterMatPath = $"{MaterialsPath}/M_StylizedOceanWater.mat";
            Material waterMat = AssetDatabase.LoadAssetAtPath<Material>(waterMatPath);
            if (waterMat == null)
            {
                waterMat = new Material(waterShader);
                AssetDatabase.CreateAsset(waterMat, waterMatPath);
            }
            else
            {
                waterMat.shader = waterShader;
            }
            waterMat.SetColor("_ShallowColor", new Color(0.48f, 0.50f, 0.52f, 0.88f));
            waterMat.SetColor("_DeepColor", new Color(0.22f, 0.23f, 0.25f, 0.98f));
            waterMat.SetColor("_FoamColor", new Color(0.58f, 0.60f, 0.62f, 0.70f));
            waterMat.SetFloat("_WaveSpeed", 1.25f);
            waterMat.SetFloat("_WaveFrequency", 0.22f);
            waterMat.SetFloat("_WaveHeight", 0.15f);
            waterMat.SetFloat("_Smoothness", 0.94f);
            dict["Water"] = waterMat;

            // Helper for PBR Lit
            Material GetOrCreateLitMat(string name, Texture2D tex, Color baseColor, float smoothness = 0.2f, float metallic = 0.0f)
            {
                string path = $"{MaterialsPath}/{name}.mat";
                Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null)
                {
                    m = new Material(pLit);
                    AssetDatabase.CreateAsset(m, path);
                }
                else
                {
                    m.shader = pLit;
                }
                if (tex != null) m.SetTexture("_BaseMap", tex);
                m.SetColor("_BaseColor", baseColor);
                m.SetFloat("_Smoothness", smoothness);
                m.SetFloat("_Metallic", metallic);
                m.SetFloat("_ColorRestore", 0.0f);
                m.SetFloat("_RestoreBoost", 1.0f);
                EditorUtility.SetDirty(m);
                return m;
            }

            // 2. Sea Assets Texture (Pack 2: Corals, Kelp, Submarine, Chests)
            Texture2D seaAssetsTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Pack2Path}/ocean_assets_texture.png");
            dict["Pack2_Assets"] = GetOrCreateLitMat("M_OceanAssets_Pack2", seaAssetsTex, Color.white, 0.25f);

            // 3. Galleon Ship Textures (Pack 1: Black & Red teams)
            Texture2D blackTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Pack1Path}/Texture_BlackTeam1.png");
            Texture2D redTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Pack1Path}/Texture_RedTeam1.png");
            dict["Pack1_GalleonBlack"] = GetOrCreateLitMat("M_Galleon_Black", blackTex, Color.white, 0.3f);
            dict["Pack1_GalleonRed"] = GetOrCreateLitMat("M_Galleon_Red", redTex, Color.white, 0.3f);

            // 4. Tropical Sand Material (Warm golden beach sand)
            dict["TropicalSand"] = GetOrCreateLitMat("M_TropicalSand", null, new Color(0.86f, 0.76f, 0.58f, 1.0f), 0.15f);

            // 5. Seabed Deep Sand / Coral Rock Material
            dict["OceanRock"] = GetOrCreateLitMat("M_OceanRock", null, new Color(0.42f, 0.50f, 0.52f, 1.0f), 0.2f);

            // 6. Vibrant Coral Highlights
            dict["CoralPink"] = GetOrCreateLitMat("M_CoralPink", null, new Color(0.98f, 0.42f, 0.58f, 1.0f), 0.35f);
            dict["CoralCyan"] = GetOrCreateLitMat("M_CoralCyan", null, new Color(0.25f, 0.88f, 0.85f, 1.0f), 0.4f);

            return dict;
        }

        private static void SetupOceanLightingAndAtmosphere()
        {
            // Main Directional Sun
            GameObject sunObj = GameObject.Find("Sun_DirectionalLight");
            if (sunObj == null)
            {
                sunObj = new GameObject("Sun_DirectionalLight");
                sunObj.AddComponent<Light>();
            }
            sunObj.transform.rotation = Quaternion.Euler(38f, -45f, 0f);
            sunObj.transform.position = new Vector3(0f, 50f, 0f);

            Light sun = sunObj.GetComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.95f, 0.88f, 1.0f); // Warm coastal golden sunlight
            sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;

            // RenderSettings: Coastal / Ocean Fog & Sky (starts grey / desaturated)
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.45f, 0.46f, 0.48f, 1.0f); // Desaturated mist
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0035f;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.38f, 0.40f, 0.42f, 1.0f);
            RenderSettings.ambientEquatorColor = new Color(0.32f, 0.33f, 0.35f, 1.0f);
            RenderSettings.ambientGroundColor = new Color(0.28f, 0.28f, 0.29f, 1.0f);
            RenderSettings.ambientIntensity = 1.0f;
            RenderSettings.skybox = null;

            GameObject cam = GameObject.Find("Main Camera");
            if (cam != null)
            {
                Camera c = cam.GetComponent<Camera>();
                if (c != null)
                {
                    c.clearFlags = CameraClearFlags.SolidColor;
                    c.backgroundColor = new Color(0.42f, 0.44f, 0.46f, 1.0f); // Starts desaturated grey
                }
            }
        }

        private static void ClearPreviousOceanEnvironment()
        {
            GameObject prevEnv = GameObject.Find("OCEAN_ENVIRONMENT");
            if (prevEnv != null) UnityEngine.Object.DestroyImmediate(prevEnv);

            GameObject prevGround = GameObject.Find("RuinsGround");
            if (prevGround != null) UnityEngine.Object.DestroyImmediate(prevGround);
        }

        private static void BuildOceanWorld(Dictionary<string, Material> mats)
        {
            GameObject root = new GameObject("OCEAN_ENVIRONMENT");
            root.transform.position = Vector3.zero;

            // -------------------------------------------------------------
            // A. OCEAN WATER SURFACE (Expansive 300x300 plane)
            // -------------------------------------------------------------
            GameObject waterObj = GameObject.CreatePrimitive(PrimitiveType.Plane);
            waterObj.name = "Ocean_Water_Plane";
            waterObj.transform.parent = root.transform;
            waterObj.transform.position = new Vector3(0f, 0.45f, 0f);
            waterObj.transform.localScale = new Vector3(35f, 1f, 35f); // 350m x 350m water surface

            // Remove default collider so Ari doesn't bump into water
            Collider waterCol = waterObj.GetComponent<Collider>();
            if (waterCol != null) UnityEngine.Object.DestroyImmediate(waterCol);

            MeshRenderer waterRend = waterObj.GetComponent<MeshRenderer>();
            waterRend.sharedMaterial = mats["Water"];
            waterRend.shadowCastingMode = ShadowCastingMode.Off;

            // -------------------------------------------------------------
            // B. ISLAND & SEABED (Walkable tropical sandbars & ocean bottom)
            // -------------------------------------------------------------
            GameObject islandRoot = new GameObject("Tropical_Islands_And_Seabed");
            islandRoot.transform.parent = root.transform;

            // 1. Main Island Sandbar (Ari's starting haven: dry sand above water)
            CreateSandbar("Main_Island_Sandbar", new Vector3(0f, 0.55f, 0f), new Vector3(4.5f, 1f, 4.5f), islandRoot.transform, mats["TropicalSand"]);
            CreateSandbar("East_Sand_Spit", new Vector3(22f, 0.52f, 8f), new Vector3(2.5f, 1f, 2.0f), islandRoot.transform, mats["TropicalSand"]);
            CreateSandbar("North_Lookout_Sandbar", new Vector3(-12f, 0.54f, 28f), new Vector3(2.8f, 1f, 2.5f), islandRoot.transform, mats["TropicalSand"]);
            CreateSandbar("South_Reef_Islet", new Vector3(14f, 0.50f, -24f), new Vector3(2.2f, 1f, 2.0f), islandRoot.transform, mats["TropicalSand"]);

            // 2. Wide Seabed Ocean Bottom (Under water, Y = -1.2f)
            GameObject seabed = GameObject.CreatePrimitive(PrimitiveType.Plane);
            seabed.name = "Ocean_Seabed_Floor";
            seabed.transform.parent = islandRoot.transform;
            seabed.transform.position = new Vector3(0f, -1.2f, 0f);
            seabed.transform.localScale = new Vector3(30f, 1f, 30f);
            seabed.GetComponent<MeshRenderer>().sharedMaterial = mats["OceanRock"];

            // -------------------------------------------------------------
            // C. SEA ROCKS & REEF BARRIERS (From StylizedNature Models)
            // -------------------------------------------------------------
            GameObject rocksRoot = new GameObject("Reef_Rocks_And_SeaCliffs");
            rocksRoot.transform.parent = root.transform;

            SpawnNatureRock("Rock_Medium_1", new Vector3(28f, 0.5f, 14f), Quaternion.Euler(0, 45, 10), new Vector3(2.2f, 2.0f, 2.2f), rocksRoot.transform, mats["OceanRock"]);
            SpawnNatureRock("Rock_Medium_2", new Vector3(-26f, 0.5f, 16f), Quaternion.Euler(0, 115, -5), new Vector3(2.4f, 2.2f, 2.4f), rocksRoot.transform, mats["OceanRock"]);
            SpawnNatureRock("Rock_Medium_3", new Vector3(12f, 0.4f, 38f), Quaternion.Euler(5, 70, 0), new Vector3(2.6f, 2.4f, 2.6f), rocksRoot.transform, mats["OceanRock"]);
            SpawnNatureRock("Rock_Medium_1", new Vector3(-20f, 0.4f, 40f), Quaternion.Euler(0, 200, 15), new Vector3(2.8f, 2.5f, 2.8f), rocksRoot.transform, mats["OceanRock"]);
            SpawnNatureRock("Rock_Medium_2", new Vector3(36f, 0.4f, 30f), Quaternion.Euler(10, -30, 0), new Vector3(2.6f, 2.4f, 2.6f), rocksRoot.transform, mats["OceanRock"]);

            // -------------------------------------------------------------
            // D. FLEET & SHIPWRECKS (Pack 1 Galleons & Pack 2 Ships)
            // -------------------------------------------------------------
            GameObject fleetRoot = new GameObject("Fleet_And_Shipwrecks");
            fleetRoot.transform.parent = root.transform;

            // 1. The Crashed Sunken Galleon (Lootable Landmark on the East Reef)
            GameObject destroyedGalleon = SpawnFbx($"{Pack1Path}/Galleon1Destroyed.fbx", new Vector3(24f, 0.25f, 22f), Quaternion.Euler(14f, -48f, 15f), new Vector3(0.42f, 0.42f, 0.42f), fleetRoot.transform, mats["Pack1_GalleonBlack"]);
            if (destroyedGalleon != null) destroyedGalleon.name = "Sunken_Galleon_Shipwreck";

            // 2. The Sunken Ancient Ship (Pack 2) on the West Reef
            GameObject crashedShip2 = SpawnFbx($"{Pack2Path}/crashed_ship.fbx", new Vector3(-25f, 0.25f, 20f), Quaternion.Euler(10f, 135f, -12f), new Vector3(0.50f, 0.50f, 0.50f), fleetRoot.transform, mats["Pack2_Assets"]);
            if (crashedShip2 != null) crashedShip2.name = "Ancient_Reef_Shipwreck";

            // 3. Majestic Sailing Pirate Galleon Anchored in Deep Blue Bay (with water bobbing!)
            GameObject sailingGalleon = SpawnFbx($"{Pack1Path}/Galleon1.fbx", new Vector3(45f, 0.5f, 70f), Quaternion.Euler(0f, 215f, 0f), new Vector3(0.60f, 0.60f, 0.60f), fleetRoot.transform, mats["Pack1_GalleonBlack"]);
            if (sailingGalleon != null)
            {
                sailingGalleon.name = "Anchored_Pirate_Flagship";
                sailingGalleon.AddComponent<OceanWaterBobbing>();
            }

            // 4. Distant Pirate Sloop (Pack 2)
            GameObject pirateShip2 = SpawnFbx($"{Pack2Path}/pirate_ship.fbx", new Vector3(-50f, 0.45f, 65f), Quaternion.Euler(0f, 75f, 0f), new Vector3(0.50f, 0.50f, 0.50f), fleetRoot.transform, mats["Pack2_Assets"]);
            if (pirateShip2 != null)
            {
                pirateShip2.name = "Distant_Pirate_Sloop";
                pirateShip2.AddComponent<OceanWaterBobbing>();
            }

            // 5. Shore Rowboat (Moored by the beach)
            GameObject rowboat1 = SpawnFbx($"{Pack1Path}/RowBoat1.fbx", new Vector3(-8f, 0.52f, 8f), Quaternion.Euler(0f, 95f, 2f), new Vector3(0.42f, 0.42f, 0.42f), fleetRoot.transform, mats["Pack1_GalleonRed"]);
            if (rowboat1 != null)
            {
                rowboat1.name = "Shore_Rowboat";
                rowboat1.AddComponent<OceanWaterBobbing>();
            }

            // -------------------------------------------------------------
            // E. PACK 2 ASSETS: UNDERWATER REEFS, CORALS, KELP & SUBMARINE
            // -------------------------------------------------------------
            GameObject underwaterRoot = new GameObject("Coral_Reefs_And_Underwater_Sanctuary");
            underwaterRoot.transform.parent = root.transform;

            // 1. Submarine Exploration Vessel (docked at the north reef)
            GameObject submarine = SpawnFbx($"{Pack2Path}/submarine.fbx", new Vector3(-16f, 0.48f, 28f), Quaternion.Euler(0f, 130f, 0f), new Vector3(0.48f, 0.48f, 0.48f), underwaterRoot.transform, mats["Pack2_Assets"]);
            if (submarine != null)
            {
                submarine.name = "Research_Submarine";
                submarine.AddComponent<OceanWaterBobbing>();
            }

            // 2. Ancient Underwater Pedestals / Submerged Habitat Base (Out in deep waters)
            SpawnFbx($"{Pack2Path}/base.fbx", new Vector3(18f, -0.2f, 32f), Quaternion.Euler(0, -30, 0), new Vector3(0.60f, 0.60f, 0.60f), underwaterRoot.transform, mats["Pack2_Assets"]);

            // 3. Coral Gardens & Anemones
            Vector3[] coralPositions = new Vector3[]
            {
                new Vector3(6f, 0.2f, 8f),
                new Vector3(14f, 0.25f, 14f),
                new Vector3(-8f, 0.2f, 12f),
                new Vector3(-15f, 0.15f, 22f),
                new Vector3(20f, 0.2f, 15f),
                new Vector3(3f, 0.15f, 22f)
            };

            for (int i = 0; i < coralPositions.Length; i++)
            {
                var pos = coralPositions[i];
                float rot = i * 55f;
                SpawnFbx($"{Pack2Path}/small_coral.fbx", pos, Quaternion.Euler(0, rot, 0), new Vector3(0.50f, 0.50f, 0.50f), underwaterRoot.transform, mats["Pack2_Assets"]);
                SpawnFbx($"{Pack2Path}/anemonie.fbx", pos + new Vector3(0.9f, 0f, 0.6f), Quaternion.Euler(0, rot + 40f, 0), new Vector3(0.40f, 0.40f, 0.40f), underwaterRoot.transform, mats["Pack2_Assets"]);
                string plantPath = File.Exists($"{Pack2Path}/long_plant.obj") ? $"{Pack2Path}/long_plant.obj" : $"{Pack2Path}/long_plant.fbx";
                SpawnFbx(plantPath, pos + new Vector3(-1.0f, 0f, -0.4f), Quaternion.Euler(0, rot + 90f, 0), new Vector3(0.55f, 0.70f, 0.55f), underwaterRoot.transform, mats["Pack2_Assets"]);
            }

            // -------------------------------------------------------------
            // F. TREASURE CHESTS (Exploration Points)
            // -------------------------------------------------------------
            GameObject treasureRoot = new GameObject("Sunken_Treasure_Chests");
            treasureRoot.transform.parent = root.transform;

            // 1. Sunken Shipwreck Chest (Near Galleon wreck)
            GameObject chest1 = SpawnFbx($"{Pack2Path}/chest.fbx", new Vector3(21f, 0.58f, 18f), Quaternion.Euler(0, -65, 0), new Vector3(0.5f, 0.5f, 0.5f), treasureRoot.transform, mats["Pack2_Assets"]);
            if (chest1 != null) chest1.name = "Chest_Shipwreck_Loot";

            // 2. Ancient Coral Sanctuary Chest (North Lookout)
            GameObject chest2 = SpawnFbx($"{Pack2Path}/chest.fbx", new Vector3(-12f, 0.60f, 26f), Quaternion.Euler(0, 180, 0), new Vector3(0.5f, 0.5f, 0.5f), treasureRoot.transform, mats["Pack2_Assets"]);
            if (chest2 != null) chest2.name = "Chest_Coral_Sanctuary";

            // 3. Hidden Reef Chest (East Sand Spit)
            GameObject chest3 = SpawnFbx($"{Pack2Path}/chest.fbx", new Vector3(10f, 0.56f, 16f), Quaternion.Euler(0, 45, 0), new Vector3(0.5f, 0.5f, 0.5f), treasureRoot.transform, mats["Pack2_Assets"]);
            if (chest3 != null) chest3.name = "Chest_Sunken_Reef";
        }

        private static void SetupAriCharacterModel()
        {
            GameObject ari = GameObject.Find("Ari");
            if (ari == null) return;

            string ariOceanMatPath = $"{MaterialsPath}/M_Ari_Ocean.mat";
            Material ariMat = AssetDatabase.LoadAssetAtPath<Material>(ariOceanMatPath);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Echoes/PainterlyLit");
            if (ariMat == null)
            {
                ariMat = new Material(urpLit);
                AssetDatabase.CreateAsset(ariMat, ariOceanMatPath);
            }
            ariMat.shader = urpLit;
            Texture2D ariTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Ari/Textures/Ari_basecolor.png");
            if (ariTex != null) ariMat.SetTexture("_BaseMap", ariTex);
            ariMat.SetColor("_BaseColor", Color.white);
            ariMat.SetFloat("_Smoothness", 0.35f);
            EditorUtility.SetDirty(ariMat);

            Transform existingModel = ari.transform.Find("Model");
            if (existingModel == null)
            {
                GameObject ariFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Ari/Models/Ari_character.fbx");
                RuntimeAnimatorController controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Art/Ari/Ari.controller");

                if (ariFbx != null)
                {
                    GameObject modelInst = UnityEngine.Object.Instantiate(ariFbx);
                    modelInst.name = "Model";
                    modelInst.transform.parent = ari.transform;
                    modelInst.transform.localPosition = Vector3.zero;
                    modelInst.transform.localRotation = Quaternion.identity;
                    modelInst.transform.localScale = Vector3.one;

                    Animator anim = modelInst.GetComponent<Animator>();
                    if (anim == null) anim = modelInst.AddComponent<Animator>();
                    if (controller != null) anim.runtimeAnimatorController = controller;

                    // Wire up AriMover animators
                    AriMover mover = ari.GetComponent<AriMover>();
                    if (mover != null)
                    {
                        SerializedObject so = new SerializedObject(mover);
                        SerializedProperty animProp = so.FindProperty("_animator");
                        if (animProp != null) animProp.objectReferenceValue = anim;
                        so.ApplyModifiedProperties();
                    }

                    foreach (var smr in modelInst.GetComponentsInChildren<SkinnedMeshRenderer>())
                    {
                        smr.sharedMaterial = ariMat;
                        EditorUtility.SetDirty(smr);
                    }

                    EditorUtility.SetDirty(ari);
                }
            }
            else
            {
                // Update material on existing model
                foreach (var smr in existingModel.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    smr.sharedMaterial = ariMat;
                    EditorUtility.SetDirty(smr);
                }
                EditorUtility.SetDirty(ari);
            }
        }

        private static GameObject CreateSandbar(string name, Vector3 pos, Vector3 scale, Transform parent, Material sandMat)
        {
            GameObject sandbar = GameObject.CreatePrimitive(PrimitiveType.Plane);
            sandbar.name = name;
            sandbar.transform.parent = parent;
            sandbar.transform.position = pos;
            sandbar.transform.localScale = scale;

            MeshRenderer rend = sandbar.GetComponent<MeshRenderer>();
            rend.sharedMaterial = sandMat;

            // Sandbar has standard MeshCollider for Ari to walk on
            return sandbar;
        }

        private static GameObject SpawnFbx(string fbxPath, Vector3 pos, Quaternion rot, Vector3 scale, Transform parent, Material mat)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[Echoes] Could not load FBX: {fbxPath}");
                return null;
            }

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.transform.position = pos;
            inst.transform.rotation = rot;
            inst.transform.localScale = scale;
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            // Assign Material to all renderers
            Renderer[] renderers = inst.GetComponentsInChildren<Renderer>();
            foreach (var r in renderers)
            {
                Material[] newMats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < newMats.Length; i++) newMats[i] = mat;
                r.sharedMaterials = newMats;
            }

            // Add mesh colliders for walkable props (e.g. shipwrecks, bases)
            if (fbxPath.Contains("Galleon") || fbxPath.Contains("ship") || fbxPath.Contains("base") || fbxPath.Contains("chest"))
            {
                MeshFilter[] mfs = inst.GetComponentsInChildren<MeshFilter>();
                foreach (var mf in mfs)
                {
                    if (mf.sharedMesh != null && mf.gameObject.GetComponent<Collider>() == null)
                    {
                        var mc = mf.gameObject.AddComponent<MeshCollider>();
                        mc.convex = false;
                    }
                }
            }

            return inst;
        }

        private static GameObject SpawnNatureRock(string modelName, Vector3 pos, Quaternion rot, Vector3 scale, Transform parent, Material rockMat)
        {
            string path = $"{NatureModelsPath}/{modelName}.fbx";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) return null;

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.name = modelName;
            inst.transform.position = pos;
            inst.transform.rotation = rot;
            inst.transform.localScale = scale;
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            Renderer[] rends = inst.GetComponentsInChildren<Renderer>();
            foreach (var r in rends)
            {
                Material[] newMats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < newMats.Length; i++) newMats[i] = rockMat;
                r.sharedMaterials = newMats;
            }

            MeshFilter mf = inst.GetComponentInChildren<MeshFilter>();
            if (mf != null && mf.gameObject.GetComponent<Collider>() == null)
            {
                var mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.convex = false;
            }

            return inst;
        }

        private static void PositionAriAndCamera()
        {
            GameObject ari = GameObject.Find("Ari");
            if (ari != null)
            {
                ari.transform.position = new Vector3(0f, 0.65f, 0f); // Center of the Main Island Sandbar
                ari.transform.rotation = Quaternion.Euler(0f, 0f, 0f); // Face forward towards the ocean bay (+Z)
            }

            GameObject cam = GameObject.Find("Main Camera");
            if (cam != null)
            {
                cam.transform.position = new Vector3(0f, 3.2f, -6.5f);
                cam.transform.rotation = Quaternion.Euler(14f, 0f, 0f);

                AriFollowCamera follow = cam.GetComponent<AriFollowCamera>();
                if (follow != null && ari != null)
                {
                    SerializedObject so = new SerializedObject(follow);
                    SerializedProperty targetProp = so.FindProperty("target");
                    if (targetProp != null)
                    {
                        targetProp.objectReferenceValue = ari.transform;
                        so.ApplyModifiedProperties();
                    }
                }
            }
        }

        private static void UpdateLevel3HUD()
        {
            Level3HUD hud = UnityEngine.Object.FindAnyObjectByType<Level3HUD>();
            if (hud == null)
            {
                GameObject hudObj = GameObject.Find("Level3HUD");
                if (hudObj == null) hudObj = new GameObject("Level3HUD");
                hud = hudObj.AddComponent<Level3HUD>();
            }
        }
    }
}
