#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Echoes.Painterly;
using Echoes.Painterly.Level2;

namespace Echoes.Painterly.EditorTools
{
    [InitializeOnLoad]
    public static class Level4TempleSetup
    {
        public const float GrandTempleScale = 2.5f;

        private const string FlagFile = "Temp/setup_temple.flag";
        private const string ScaleFlagFile = "Temp/apply_temple_scale.flag";
        private const string ReportPath = "Temp/level4_temple_setup_report.txt";

        private const string RootFolder = "Assets/Art/Level4/Temple";
        private const string TexturesFolder = "Assets/Art/Level4/Temple/Textures";
        private const string MaterialsFolder = "Assets/Art/Level4/Temple/Materials";
        private const string FbxPath = "Assets/Art/Level4/Temple/Temple_Environment.fbx";
        private const string PrefabPath = "Assets/Art/Level4/Temple/Temple_Environment.prefab";
        private const string ScenePath = "Assets/Scenes/Level4.unity";

        static Level4TempleSetup()
        {
            EditorApplication.delayCall += CheckFlag;
        }

        private static void CheckFlag()
        {
            if (File.Exists(ScaleFlagFile))
            {
                try { File.Delete(ScaleFlagFile); } catch { }
                ApplyScale(GrandTempleScale);
            }

            bool sceneExists = File.Exists(ScenePath);
            bool flagExists = File.Exists(FlagFile);

            if (flagExists || !sceneExists)
            {
                try { if (flagExists) File.Delete(FlagFile); } catch { }
                RunFullSetup();
            }
        }

        [MenuItem("Echoes/Level 4/Set Temple Scale: 2.5x (Grand - Recommended)", priority = 1)]
        public static void SetScaleGrand()
        {
            ApplyScale(2.5f);
        }

        [MenuItem("Echoes/Level 4/Set Temple Scale: 3.0x (Colossal / Huge)", priority = 2)]
        public static void SetScaleColossal()
        {
            ApplyScale(3.0f);
        }

        [MenuItem("Echoes/Level 4/Set Temple Scale: 2.0x (Medium)", priority = 3)]
        public static void SetScaleMedium()
        {
            ApplyScale(2.0f);
        }

        [MenuItem("Echoes/Level 4/Set Temple Scale: 1.0x (Default Small)", priority = 4)]
        public static void SetScaleDefault()
        {
            ApplyScale(1.0f);
        }

        public static void ApplyScale(float scale)
        {
            // 1. Update Prefab on disk
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab != null)
            {
                string path = AssetDatabase.GetAssetPath(prefab);
                using (var edit = new PrefabUtility.EditPrefabContentsScope(path))
                {
                    edit.prefabContentsRoot.transform.localScale = Vector3.one * scale;
                }
                Debug.Log($"[Level4TempleSetup] Updated Prefab root scale to {scale}x");
            }

            // 2. Update active scene instance
            GameObject inScene = GameObject.Find("Temple_Environment");
            if (inScene != null)
            {
                Undo.RecordObject(inScene.transform, "Scale Temple");
                inScene.transform.localScale = Vector3.one * scale;
                EditorSceneManager.MarkSceneDirty(inScene.scene);
                Debug.Log($"[Level4TempleSetup] Updated open scene Temple_Environment scale to {scale}x");
            }

            // 3. Adjust Ari stepHeight so Ari smoothly ascends the grand stairs
            GameObject ari = GameObject.Find("Ari");
            if (ari != null)
            {
                AriMover mover = ari.GetComponent<AriMover>();
                if (mover != null)
                {
                    SerializedObject so = new SerializedObject(mover);
                    SerializedProperty sp = so.FindProperty("stepHeight");
                    if (sp != null)
                    {
                        sp.floatValue = 0.35f * Mathf.Max(1.0f, scale * 0.7f);
                        so.ApplyModifiedProperties();
                    }
                }
                EditorSceneManager.MarkSceneDirty(ari.scene);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[Level4TempleSetup] Finished applying Temple Scale: {scale}x");
        }

        [MenuItem("Echoes/Level 4/Setup Temple Assets & Build Scene", priority = 10)]
        public static void RunFullSetup()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("=== LEVEL 4 TEMPLE ASSET IMPORT & SETUP ===");
            sb.AppendLine($"Timestamp: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");

            try
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                // 1. Configure Textures
                sb.AppendLine("\n[1] Configuring Textures...");
                SetupTextures(sb);

                // 2. Setup Materials
                sb.AppendLine("\n[2] Setting up Materials...");
                Dictionary<string, Material> materials = SetupMaterials(sb);

                // 3. Configure Model Importer
                sb.AppendLine("\n[3] Configuring FBX Model Importer...");
                SetupModelImporter(sb, materials);

                // 4. Create Environment Prefab (with GrandTempleScale)
                sb.AppendLine("\n[4] Creating Environment Prefab...");
                GameObject templePrefab = CreateTemplePrefab(sb, materials);

                // 5. Build Level 4 Scene
                sb.AppendLine("\n[5] Building Level 4 Scene...");
                BuildLevel4SceneInternal(sb, templePrefab);

                sb.AppendLine("\nSUCCESS: Temple assets and Level 4 scene built successfully!");
            }
            catch (Exception ex)
            {
                sb.AppendLine($"\nERROR: {ex}");
                Debug.LogException(ex);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            try
            {
                Directory.CreateDirectory("Temp");
                File.WriteAllText(ReportPath, sb.ToString());
            }
            catch { }

            Debug.Log($"[Level4TempleSetup] Complete. Report saved to {ReportPath}\n{sb}");
        }

        private static void SetupTextures(StringBuilder sb)
        {
            string[] textureGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { TexturesFolder });
            sb.AppendLine($"Found {textureGuids.Length} textures in {TexturesFolder}");

            foreach (string guid in textureGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string fileName = Path.GetFileName(path);

                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                bool modified = false;

                if (fileName.Contains("_Normal_"))
                {
                    if (importer.textureType != TextureImporterType.NormalMap)
                    {
                        importer.textureType = TextureImporterType.NormalMap;
                        importer.wrapMode = TextureWrapMode.Repeat;
                        modified = true;
                        sb.AppendLine($"  Configured NormalMap: {fileName}");
                    }
                }
                else if (fileName.Contains("_Mixed_AO") || fileName.Contains("_Roughness") || fileName.Contains("_Opacity"))
                {
                    if (importer.sRGBTexture)
                    {
                        importer.sRGBTexture = false;
                        modified = true;
                        sb.AppendLine($"  Configured Linear data texture (sRGB=off): {fileName}");
                    }
                }
                else if (fileName.Contains("_Base_color"))
                {
                    if (!importer.sRGBTexture)
                    {
                        importer.sRGBTexture = true;
                        modified = true;
                    }
                    if (fileName.Contains("Branches") || fileName.Contains("Leaves"))
                    {
                        if (!importer.alphaIsTransparency)
                        {
                            importer.alphaIsTransparency = true;
                            importer.alphaSource = TextureImporterAlphaSource.FromInput;
                            modified = true;
                            sb.AppendLine($"  Configured Alpha transparency: {fileName}");
                        }
                    }
                }

                if (modified)
                {
                    importer.SaveAndReimport();
                }
            }
        }

        private static Dictionary<string, Material> SetupMaterials(StringBuilder sb)
        {
            Dictionary<string, Material> materials = new Dictionary<string, Material>();

            Shader shader = Shader.Find("Echoes/PainterlyLit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Lit");
                sb.AppendLine("  Note: Falling back to Universal Render Pipeline/Lit");
            }
            else
            {
                sb.AppendLine($"  Using shader: {shader.name}");
            }

            string[] matNames = new[]
            {
                "M_Branches",
                "M_Leaves",
                "M_Rock",
                "M_Stone_Wall",
                "M_Tiled_Roof",
                "M_Tree_Bark"
            };

            if (!Directory.Exists(MaterialsFolder))
            {
                Directory.CreateDirectory(MaterialsFolder);
                AssetDatabase.Refresh();
            }

            foreach (string name in matNames)
            {
                string matPath = $"{MaterialsFolder}/{name}.mat";
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);

                if (mat == null)
                {
                    mat = new Material(shader);
                    mat.name = name;
                    AssetDatabase.CreateAsset(mat, matPath);
                    sb.AppendLine($"  Created new material: {name}");
                }
                else
                {
                    if (mat.shader != shader) mat.shader = shader;
                    sb.AppendLine($"  Updating existing material: {name}");
                }

                Texture2D baseMap = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesFolder}/{name}_Base_color.png");
                Texture2D normalMap = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesFolder}/{name}_Normal_OpenGL.png");
                Texture2D aoMap = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesFolder}/{name}_Mixed_AO.png");

                if (baseMap != null)
                {
                    mat.SetTexture("_BaseMap", baseMap);
                    mat.SetTexture("_MainTex", baseMap);
                }

                if (normalMap != null)
                {
                    mat.SetTexture("_BumpMap", normalMap);
                    mat.EnableKeyword("_NORMALMAP");
                    mat.SetFloat("_BumpScale", 1.0f);
                }

                if (aoMap != null)
                {
                    mat.SetTexture("_OcclusionMap", aoMap);
                    mat.SetFloat("_OcclusionStrength", 1.0f);
                }

                float smoothness = 0.25f;
                if (name == "M_Tiled_Roof") smoothness = 0.35f;
                if (name == "M_Rock") smoothness = 0.15f;
                mat.SetFloat("_Smoothness", smoothness);
                mat.SetFloat("_Metallic", 0.0f);

                if (mat.HasProperty("_ColorRestore"))
                {
                    mat.SetFloat("_ColorRestore", 1.0f);
                    mat.SetFloat("_RestoreBoost", 1.0f);
                }

                if (name == "M_Branches" || name == "M_Leaves")
                {
                    mat.SetFloat("_AlphaClip", 1.0f);
                    mat.SetFloat("_Cutoff", 0.35f);
                    mat.SetFloat("_Cull", 0.0f); // Double-sided
                    mat.EnableKeyword("_ALPHATEST_ON");
                    mat.SetOverrideTag("RenderType", "TransparentCutout");
                    mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
                    sb.AppendLine($"    Configured {name} as Double-Sided AlphaCutout (Cutoff=0.35)");
                }
                else
                {
                    mat.SetFloat("_AlphaClip", 0.0f);
                    mat.SetFloat("_Cull", 2.0f);
                    mat.DisableKeyword("_ALPHATEST_ON");
                    mat.SetOverrideTag("RenderType", "Opaque");
                    mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry;
                }

                EditorUtility.SetDirty(mat);
                materials[name] = mat;
            }

            return materials;
        }

        private static void SetupModelImporter(StringBuilder sb, Dictionary<string, Material> materials)
        {
            ModelImporter importer = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
            if (importer == null)
            {
                sb.AppendLine($"  WARNING: Could not find ModelImporter at {FbxPath}");
                return;
            }

            importer.importCameras = false;
            importer.importLights = false;
            importer.generateSecondaryUV = true;
            importer.addCollider = false;

            importer.SaveAndReimport();
            sb.AppendLine("  FBX importer configured with lightmap UV generation, cameras/lights disabled.");
        }

        private static GameObject CreateTemplePrefab(StringBuilder sb, Dictionary<string, Material> materials)
        {
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            if (fbx == null)
            {
                sb.AppendLine($"  ERROR: Could not load FBX GameObject at {FbxPath}");
                return null;
            }

            GameObject instance = UnityEngine.Object.Instantiate(fbx);
            instance.name = "Temple_Environment";
            instance.transform.localScale = Vector3.one * GrandTempleScale;

            int rendererCount = 0;
            int colliderCount = 0;

            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer r in renderers)
            {
                rendererCount++;
                Material[] currentMats = r.sharedMaterials;
                bool updated = false;

                for (int i = 0; i < currentMats.Length; i++)
                {
                    string mName = currentMats[i] != null ? currentMats[i].name : "";
                    foreach (var kvp in materials)
                    {
                        if (mName.IndexOf(kvp.Key, StringComparison.OrdinalIgnoreCase) >= 0 ||
                            r.gameObject.name.IndexOf(kvp.Key, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            currentMats[i] = kvp.Value;
                            updated = true;
                            break;
                        }
                    }
                }

                if (updated)
                {
                    r.sharedMaterials = currentMats;
                }

                MeshFilter mf = r.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    string goName = r.gameObject.name.ToLowerInvariant();
                    bool isFoliage = goName.Contains("leaf") || goName.Contains("leaves") || goName.Contains("branch");

                    if (!isFoliage)
                    {
                        MeshCollider mc = r.gameObject.GetComponent<MeshCollider>();
                        if (mc == null)
                        {
                            mc = r.gameObject.AddComponent<MeshCollider>();
                        }
                        mc.sharedMesh = mf.sharedMesh;
                        colliderCount++;
                    }
                }
            }

            sb.AppendLine($"  Processed {rendererCount} renderers and configured {colliderCount} MeshColliders.");

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
            UnityEngine.Object.DestroyImmediate(instance);

            if (prefab != null)
            {
                sb.AppendLine($"  Created ready-to-use prefab at {GrandTempleScale}x scale: {PrefabPath}");
            }
            else
            {
                sb.AppendLine($"  ERROR: Failed to save prefab to {PrefabPath}");
            }

            return prefab;
        }

        [MenuItem("Echoes/Level 4/Build Level 4 Scene", priority = 11)]
        public static void BuildLevel4Scene()
        {
            StringBuilder sb = new StringBuilder();
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            BuildLevel4SceneInternal(sb, prefab);
            Debug.Log($"[Level4TempleSetup] Scene build log:\n{sb}");
        }

        private static void BuildLevel4SceneInternal(StringBuilder sb, GameObject templePrefab)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            sb.AppendLine("  Building Level 4 Sunrise Temple Scene...");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Sun light - Warm sunrise dawn
            GameObject sunObj = new GameObject("Sun_SunriseDirectionalLight");
            sunObj.transform.rotation = Quaternion.Euler(32f, -38f, 0f);
            Light light = sunObj.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1.0f, 0.92f, 0.82f);
            light.intensity = 1.4f;
            light.shadows = LightShadows.Soft;

            // 2. Temple Environment (2.5x Grand scale)
            GameObject templeObj = null;
            if (templePrefab != null)
            {
                templeObj = (GameObject)PrefabUtility.InstantiatePrefab(templePrefab);
            }
            else
            {
                GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
                if (fbx != null) templeObj = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            }

            if (templeObj != null)
            {
                templeObj.name = "Temple_Environment";
                templeObj.transform.position = Vector3.zero;
                templeObj.transform.rotation = Quaternion.identity;
                templeObj.transform.localScale = Vector3.one * GrandTempleScale;
            }

            // 3. Ari Player
            GameObject ari = new GameObject("Ari");
            ari.transform.position = new Vector3(0f, 2.5f, 0f);

            GameObject ariFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Ari/Models/Ari_character.fbx");
            RuntimeAnimatorController ariCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Art/Ari/Ari.controller");
            Material ariMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Painterly/Materials/Ari_Painterly.mat");

            if (ariFbx != null)
            {
                GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(ariFbx, ari.transform);
                model.name = "Model";
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

                Animator anim = ari.AddComponent<Animator>();
                if (ariCtrl != null) anim.runtimeAnimatorController = ariCtrl;
                anim.applyRootMotion = false;

                Avatar avatar = AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Ari/Models/Ari_character.fbx")
                    .OfType<Avatar>().FirstOrDefault(a => a.isValid && a.isHuman);
                if (avatar != null) anim.avatar = avatar;

                if (ariMat != null)
                {
                    foreach (var r in model.GetComponentsInChildren<Renderer>())
                    {
                        r.sharedMaterial = ariMat;
                    }
                }
            }

            AriMover mover = ari.AddComponent<AriMover>();
            if (mover != null)
            {
                SerializedObject so = new SerializedObject(mover);
                SerializedProperty sp = so.FindProperty("stepHeight");
                if (sp != null)
                {
                    sp.floatValue = 0.60f; // Scale step climbing so stairs are smooth
                    so.ApplyModifiedProperties();
                }
            }

            var hp = ari.AddComponent<HealthSystem>();
            if (hp != null) hp.SetMaxHealth(100);
            ari.AddComponent<BlueBrushShooter>();

            // 4. Mono Companion
            GameObject monoFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/L1/Mono.fbx");
            RuntimeAnimatorController monoCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Art/L1/Mono.controller");
            Material monoMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Painterly/Materials/Cast_Mono.mat");

            Vector3 monoPos = ari.transform.position + new Vector3(1.4f, 0f, 0.4f);
            GameObject mono;
            if (monoFbx != null)
            {
                mono = (GameObject)PrefabUtility.InstantiatePrefab(monoFbx);
                mono.name = "Mono";
                mono.transform.position = monoPos;
                mono.transform.localScale = Vector3.one * 0.72f;
                PrefabUtility.UnpackPrefabInstance(mono, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

                Animator anim = mono.GetComponent<Animator>() ?? mono.AddComponent<Animator>();
                if (monoCtrl != null) anim.runtimeAnimatorController = monoCtrl;
                if (monoMat != null)
                {
                    foreach (var r in mono.GetComponentsInChildren<Renderer>()) r.sharedMaterial = monoMat;
                }
            }
            else
            {
                mono = new GameObject("Mono");
                mono.transform.position = monoPos;
            }
            mono.layer = 2;

            // 5. Main Camera with follow
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 1000f;
            camObj.AddComponent<AudioListener>();
            camObj.AddComponent<AriFollowCamera>();

            // 6. Save Scene
            if (!Directory.Exists("Assets/Scenes")) Directory.CreateDirectory("Assets/Scenes");
            bool ok = EditorSceneManager.SaveScene(scene, ScenePath);
            sb.AppendLine($"  Saved scene to {ScenePath}: {ok}");

            // 7. Ensure in Build Settings
            EnsureInBuildSettings();
        }

        public static void EnsureInBuildSettings()
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (!scenes.Any(s => s.path == ScenePath))
            {
                scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
                Debug.Log($"[Echoes] Added {ScenePath} to EditorBuildSettings!");
            }
        }

        [MenuItem("Echoes/Level 4/Toggle Materials Color Restore (0 or 1)", priority = 20)]
        public static void ToggleColorRestore()
        {
            string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { MaterialsFolder });
            if (matGuids.Length == 0) return;

            string firstPath = AssetDatabase.GUIDToAssetPath(matGuids[0]);
            Material firstMat = AssetDatabase.LoadAssetAtPath<Material>(firstPath);
            float currentVal = firstMat != null && firstMat.HasProperty("_ColorRestore") ? firstMat.GetFloat("_ColorRestore") : 1.0f;
            float targetVal = currentVal > 0.5f ? 0.0f : 1.0f;

            foreach (string guid in matGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat != null && mat.HasProperty("_ColorRestore"))
                {
                    mat.SetFloat("_ColorRestore", targetVal);
                    EditorUtility.SetDirty(mat);
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[Level4TempleSetup] Toggled temple materials _ColorRestore to: {targetVal} (0 = Greyscale, 1 = Full Colour)");
        }
    }
}
#endif
