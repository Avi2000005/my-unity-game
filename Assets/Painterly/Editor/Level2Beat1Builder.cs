using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Echoes.Painterly;
using Echoes.Painterly.Level2;

namespace Echoes.Painterly.EditorTools
{
    [InitializeOnLoad]
    public static class Level2Beat1Builder
    {
        private const string FlagFile = "Temp/build_step1.flag";

        static Level2Beat1Builder()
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
                BuildStep1();
            }
        }

        [MenuItem("Echoes/Step 1 - Build Baseline Ground, Ari & Mono", priority = 1)]
        [MenuItem("Tools/Echoes/Step 1 - Build Baseline Ground, Ari & Mono", priority = 1)]
        public static void BuildStep1()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            Debug.Log("[Echoes] Building Step 1: Clean Snowy Floor, Ari Player, and Mono Companion...");

            // 1. Create a fresh scene
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 2. Setup Lighting
            CreateSunLight();

            // 3. Setup Snowy Floor
            Material snowMat = GetOrCreateSnowMaterial();
            CreateSnowGround(snowMat);

            // 4. Setup Ari Player
            GameObject ari = CreateAriPlayer(Vector3.zero);

            // 5. Setup Mono Companion
            CreateMonoCompanion(ari.transform);

            // 6. Setup Camera
            CreateMainCamera(ari.transform);

            // 7. Setup HUD Manager
            CreateHUDManager();

            // 8. Save Scene
            if (!Directory.Exists("Assets/Scenes"))
                Directory.CreateDirectory("Assets/Scenes");

            bool ok = EditorSceneManager.SaveScene(scene, "Assets/Scenes/Level2.unity");
            Debug.Log($"[Echoes] Step 1 build complete! Saved Level2.unity: {ok}");

            AssetDatabase.Refresh();
        }

        private static void CreateSunLight()
        {
            GameObject sunObj = new GameObject("Sun_DirectionalLight");
            sunObj.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            Light light = sunObj.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1.0f, 0.96f, 0.90f);
            light.intensity = 1.25f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.75f;
        }

        private static Material GetOrCreateSnowMaterial()
        {
            const string matPath = "Assets/Painterly/Materials/L2_SnowGround.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader shader = Shader.Find("Echoes/PainterlyLit") ?? Shader.Find("Universal Render Pipeline/Lit");

            if (mat == null)
            {
                mat = new Material(shader);
                if (!Directory.Exists("Assets/Painterly/Materials"))
                    Directory.CreateDirectory("Assets/Painterly/Materials");
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = shader;
            }

            mat.SetColor("_BaseColor", new Color(0.92f, 0.95f, 0.98f, 1f));
            Texture2D noise = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Village/Textures/T_Noise_Terrain.png");
            if (noise != null)
            {
                mat.SetTexture("_BaseMap", noise);
                mat.SetTextureScale("_BaseMap", new Vector2(20f, 20f));
            }
            mat.SetFloat("_Smoothness", 0.12f);
            EditorUtility.SetDirty(mat);

            return mat;
        }

        private static void CreateSnowGround(Material snowMat)
        {
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "SnowFloor";
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(15f, 1f, 15f); // 150m x 150m flat snowy ground

            MeshRenderer rend = ground.GetComponent<MeshRenderer>();
            if (rend != null) rend.sharedMaterial = snowMat;

            MeshCollider col = ground.GetComponent<MeshCollider>();
            if (col == null) col = ground.AddComponent<MeshCollider>();
        }

        private static GameObject CreateAriPlayer(Vector3 spawnPos)
        {
            GameObject ari = new GameObject("Ari");
            ari.transform.position = spawnPos;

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

        private static void CreateMonoCompanion(Transform ari)
        {
            GameObject monoFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/L1/Mono.fbx");
            RuntimeAnimatorController monoCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Art/L1/Mono.controller");
            Material monoMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Painterly/Materials/Cast_Mono.mat");

            // Visible companion position: +1.4m to Ari's right, +0.4m slightly forward
            Vector3 spawnPos = ari.position + new Vector3(1.4f, 0f, 0.4f);

            GameObject mono;
            if (monoFbx != null)
            {
                mono = (GameObject)PrefabUtility.InstantiatePrefab(monoFbx);
                mono.name = "Mono";
                mono.transform.position = spawnPos;
                mono.transform.rotation = Quaternion.identity;
                mono.transform.localScale = new Vector3(0.72f, 0.72f, 0.72f);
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
                mono.transform.localScale = new Vector3(0.72f, 0.72f, 0.72f);
            }

            // Set to Layer 2 (Ignore Raycast) so it NEVER interferes with raycasts or camera
            mono.layer = 2;
            foreach (Transform child in mono.GetComponentsInChildren<Transform>(true))
            {
                child.gameObject.layer = 2;
            }

            // Remove any collider that could cause self-climbing or block player
            var cols = mono.GetComponentsInChildren<Collider>(true);
            foreach (var c in cols)
            {
                UnityEngine.Object.DestroyImmediate(c);
            }

            MonoGuideL2 guide = mono.GetComponent<MonoGuideL2>();
            if (guide == null) guide = mono.AddComponent<MonoGuideL2>();
        }

        private static void CreateMainCamera(Transform ari)
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.position = new Vector3(0f, 2.2f, -4.5f);
            camObj.transform.rotation = Quaternion.Euler(15f, 0f, 0f);

            Camera cam = camObj.AddComponent<Camera>();
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 500f;
            camObj.AddComponent<AudioListener>();

            AriFollowCamera follow = camObj.AddComponent<AriFollowCamera>();
            FieldInfo field = typeof(AriFollowCamera).GetField("target", BindingFlags.NonPublic | BindingFlags.Instance);
            if (field != null) field.SetValue(follow, ari);
        }

        private static void CreateHUDManager()
        {
            GameObject hudObj = new GameObject("HUDManager");
            hudObj.AddComponent<Level2HUD>();
        }
    }
}
