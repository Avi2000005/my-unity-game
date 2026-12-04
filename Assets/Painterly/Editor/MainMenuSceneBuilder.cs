using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace Echoes.Painterly.Editor
{
    [InitializeOnLoad]
    public static class MainMenuSceneBuilder
    {
        private const string MENU_SCENE_PATH = "Assets/Scenes/MainMenu.unity";

        static MainMenuSceneBuilder()
        {
            EditorApplication.delayCall += EnsureMainMenuSetup;
        }

        [MenuItem("Echoes/Build Main Menu Scene", priority = 10)]
        public static void EnsureMainMenuSetup()
        {
            CreateMainMenuSceneIfNotExists();
            EnsureInBuildSettings();
        }

        public static void CreateMainMenuSceneIfNotExists()
        {
            if (System.IO.File.Exists(MENU_SCENE_PATH))
            {
                return;
            }

            Scene activeSceneBefore = SceneManager.GetActiveScene();
            string activePathBefore = activeSceneBefore.path;

            // Create new scene
            Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Main Camera
            GameObject camObj = new GameObject("Main Camera");
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.10f, 0.14f);
            cam.orthographic = true;
            cam.transform.position = new Vector3(0, 0, -10);
            camObj.tag = "MainCamera";
            camObj.AddComponent<AudioListener>();

            // 2. Main Menu Controller
            GameObject menuObj = new GameObject("MainMenuController");
            MainMenuManager menuManager = menuObj.AddComponent<MainMenuManager>();
            AssignBackgroundTexture(menuManager);

            // 3. Event System
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<StandaloneInputModule>();

            // Save scene
            System.IO.Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(newScene, MENU_SCENE_PATH);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Echoes] Created MainMenu.unity successfully at " + MENU_SCENE_PATH);

            // Restore previous scene if one was open
            if (!string.IsNullOrEmpty(activePathBefore) && System.IO.File.Exists(activePathBefore))
            {
                EditorSceneManager.OpenScene(activePathBefore, OpenSceneMode.Single);
            }
        }

        private static void AssignBackgroundTexture(MainMenuManager menuManager)
        {
            if (menuManager == null) return;
            Texture2D bgTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/UI/MainMenuBg.jpg");
            if (bgTex == null)
                bgTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/UI/MainMenuBg.jpg");
            if (bgTex != null)
            {
                menuManager.BackgroundTexture = bgTex;
            }

            Texture2D cov1 = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/UI/village.png");
            if (cov1 == null) cov1 = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/UI/village.png");
            if (cov1 != null) menuManager.Level1Cover = cov1;

            Texture2D cov2 = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/UI/forest.png");
            if (cov2 == null) cov2 = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/UI/forest.png");
            if (cov2 != null) menuManager.Level2Cover = cov2;

            Texture2D cov3 = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/UI/ocean.png");
            if (cov3 == null) cov3 = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/UI/ocean.png");
            if (cov3 != null) menuManager.Level3Cover = cov3;

            EditorUtility.SetDirty(menuManager);
        }

        public static void EnsureInBuildSettings()
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);

            int existingIndex = scenes.FindIndex(s => s.path == MENU_SCENE_PATH);
            if (existingIndex == 0)
            {
                return; // Already index 0
            }

            if (existingIndex > 0)
            {
                // Move to 0
                EditorBuildSettingsScene menuScene = scenes[existingIndex];
                scenes.RemoveAt(existingIndex);
                scenes.Insert(0, menuScene);
            }
            else
            {
                // Add at index 0
                scenes.Insert(0, new EditorBuildSettingsScene(MENU_SCENE_PATH, true));
            }

            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("[Echoes] MainMenu registered at index 0 in EditorBuildSettings.");
        }
    }
}
