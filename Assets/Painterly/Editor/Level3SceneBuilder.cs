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
    public static class Level3SceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/Level3.unity";

        static Level3SceneBuilder()
        {
            EditorApplication.delayCall += EnsureLevel3Exists;
        }

        public static void EnsureLevel3Exists()
        {
            EnsureInBuildSettings();
            if (!File.Exists(ScenePath))
            {
                BuildLevel3Scene();
            }
        }

        public static void EnsureInBuildSettings()
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (!scenes.Any(s => s.path == ScenePath))
            {
                scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
                Debug.Log("[Echoes] Added Level3.unity to EditorBuildSettings!");
            }
        }

        [MenuItem("Tools/Echoes/Build Level 3 Scene", priority = 30)]
        public static void BuildLevel3Scene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            Debug.Log("[Echoes] Building Level 3 Scene...");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Sun light
            GameObject sunObj = new GameObject("Sun_DirectionalLight");
            sunObj.transform.rotation = Quaternion.Euler(45f, -40f, 0f);
            Light light = sunObj.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(0.95f, 0.98f, 1.0f);
            light.intensity = 1.3f;
            light.shadows = LightShadows.Soft;

            // 2. Ground
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "RuinsFloor";
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(12f, 1f, 12f);
            Material groundMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Painterly/Materials/L2_SnowGround.mat");
            if (groundMat != null) ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            // 3. Ari Player
            GameObject ari = new GameObject("Ari");
            ari.transform.position = new Vector3(0f, 0f, -5f);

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

            ari.AddComponent<AriMover>();
            var hp = ari.AddComponent<HealthSystem>();
            hp.SetMaxHealth(100);
            ari.AddComponent<BlueBrushShooter>();

            // 4. Mono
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

            // 5. Camera
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 1000f;
            camObj.AddComponent<AudioListener>();
            AriFollowCamera follow = camObj.AddComponent<AriFollowCamera>();
            // follow finds Ari automatically

            // 6. Level 3 HUD
            GameObject hud = new GameObject("Level3HUD");
            hud.AddComponent<Level3HUD>();

            // Save Scene
            if (!Directory.Exists("Assets/Scenes")) Directory.CreateDirectory("Assets/Scenes");
            bool ok = EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[Echoes] Saved Level3 scene: {ok}");

            EnsureInBuildSettings();
            AssetDatabase.Refresh();
        }
    }
}
